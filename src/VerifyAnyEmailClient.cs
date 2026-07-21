using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace VerifyAnyEmail
{
    /// <summary>
    /// Client for the VerifyAnyEmail API (https://api.verifyany.email).
    /// </summary>
    /// <remarks>
    /// Create one instance and reuse it for the lifetime of your application. When the client owns
    /// its underlying <see cref="HttpClient"/> (i.e. you did not inject one), dispose it when done.
    /// </remarks>
    public sealed class VerifyAnyEmailClient : IDisposable
    {
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
        };

        private readonly HttpClient _http;
        private readonly bool _ownsHttpClient;
        private readonly string _apiKey;
        private readonly Uri _baseUri;
        private bool _disposed;

        /// <summary>
        /// Creates a new client.
        /// </summary>
        /// <param name="apiKey">Your API key (starts with <c>vae_</c>). Sent as a Bearer token.</param>
        /// <param name="options">Optional configuration (base URL, timeout, injected HttpClient).</param>
        public VerifyAnyEmailClient(string apiKey, VerifyAnyEmailOptions? options = null)
        {
            if (string.IsNullOrWhiteSpace(apiKey))
                throw new ArgumentException("An API key is required.", nameof(apiKey));

            options ??= new VerifyAnyEmailOptions();
            _apiKey = apiKey;

            var baseUrl = string.IsNullOrWhiteSpace(options.BaseUrl)
                ? "https://api.verifyany.email"
                : options.BaseUrl;
            _baseUri = new Uri(baseUrl.TrimEnd('/') + "/", UriKind.Absolute);

            if (options.HttpClient != null)
            {
                _http = options.HttpClient;
                _ownsHttpClient = false;
            }
            else
            {
                _http = new HttpClient { Timeout = options.Timeout };
                _ownsHttpClient = true;
            }
        }

        /// <summary>
        /// Verifies a single email address. Spends 1 credit (0 credits for
        /// <c>&lt;status&gt;@test.verifyany.email</c> test addresses).
        /// </summary>
        public async Task<VerificationResult> VerifyAsync(
            string email,
            VerifyOptions? opts = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("An email address is required.", nameof(email));

            var payload = new Dictionary<string, object>
            {
                ["email"] = email,
            };
            if (opts?.SmtpProbe is bool probe) payload["smtpProbe"] = probe;
            if (opts?.CatchAllDetection is bool catchAll) payload["catchAllDetection"] = catchAll;

            var headers = opts?.Source is string src && src.Length > 0
                ? new (string, string)[] { ("X-VAE-Source", src) }
                : null;

            var env = await SendAsync<VerifyEnvelope>(
                HttpMethod.Post, "v1/verify", payload, headers, cancellationToken).ConfigureAwait(false);

            if (env?.Result == null)
                throw new VerifyAnyEmailException("The API returned an empty verification result.", 0);

            return env.Result;
        }

        /// <summary>
        /// Submits a batch of addresses for asynchronous verification. Returns immediately with a
        /// batch id; poll <see cref="GetBatchAsync"/> or receive a signed <c>batch.completed</c> webhook.
        /// </summary>
        public async Task<Batch> VerifyBatchAsync(
            IEnumerable<string> emails,
            BatchOptions? opts = null,
            CancellationToken cancellationToken = default)
        {
            if (emails == null) throw new ArgumentNullException(nameof(emails));

            var list = new List<string>(emails);
            if (list.Count == 0)
                throw new ArgumentException("At least one email address is required.", nameof(emails));

            var payload = new Dictionary<string, object>
            {
                ["emails"] = list,
            };
            if (!string.IsNullOrEmpty(opts?.Name)) payload["name"] = opts!.Name!;
            if (!string.IsNullOrEmpty(opts?.WebhookUrl)) payload["webhookUrl"] = opts!.WebhookUrl!;

            var env = await SendAsync<BatchEnvelope>(
                HttpMethod.Post, "v1/verify/batch", payload, null, cancellationToken).ConfigureAwait(false);

            if (env?.Batch == null)
                throw new VerifyAnyEmailException("The API returned an empty batch response.", 0);

            return env.Batch;
        }

        /// <summary>
        /// Gets the status and summary of a batch.
        /// </summary>
        public async Task<Batch> GetBatchAsync(string id, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("A batch id is required.", nameof(id));

            var env = await SendAsync<BatchEnvelope>(
                HttpMethod.Get,
                "v1/verify/batch/" + Uri.EscapeDataString(id),
                null, null, cancellationToken).ConfigureAwait(false);

            if (env?.Batch == null)
                throw new VerifyAnyEmailException("Batch not found or empty response.", 0);

            return env.Batch;
        }

        /// <summary>
        /// Gets a page of results for a completed (or in-progress) batch.
        /// </summary>
        public async Task<BatchResults> GetBatchResultsAsync(
            string id,
            int page = 1,
            int pageSize = 100,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("A batch id is required.", nameof(id));
            if (page < 1) throw new ArgumentOutOfRangeException(nameof(page), "page must be >= 1.");
            if (pageSize < 1 || pageSize > 1000)
                throw new ArgumentOutOfRangeException(nameof(pageSize), "pageSize must be between 1 and 1000.");

            var path = string.Format(
                CultureInfo.InvariantCulture,
                "v1/verify/batch/{0}/results?page={1}&pageSize={2}",
                Uri.EscapeDataString(id), page, pageSize);

            var results = await SendAsync<BatchResults>(
                HttpMethod.Get, path, null, null, cancellationToken).ConfigureAwait(false);

            return results ?? new BatchResults();
        }

        /// <summary>
        /// Verifies a signed <c>batch.completed</c> webhook using the <c>X-VAE-Signature</c> header.
        /// </summary>
        /// <param name="rawBody">The exact raw request body bytes as received (do not re-serialize).</param>
        /// <param name="signatureHeader">
        /// The <c>X-VAE-Signature</c> header value, e.g. <c>sha256=&lt;hex&gt;</c>. The <c>sha256=</c> prefix is tolerated.
        /// </param>
        /// <param name="secret">Your webhook secret from dashboard Settings.</param>
        /// <returns>True if the signature is valid.</returns>
        public static bool VerifyWebhookSignature(byte[] rawBody, string signatureHeader, string secret)
        {
            if (rawBody == null) throw new ArgumentNullException(nameof(rawBody));
            if (string.IsNullOrEmpty(signatureHeader) || string.IsNullOrEmpty(secret))
                return false;

            var provided = signatureHeader.Trim();
            const string prefix = "sha256=";
            if (provided.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                provided = provided.Substring(prefix.Length);

            byte[] providedBytes;
            try
            {
                providedBytes = FromHex(provided);
            }
            catch (FormatException)
            {
                return false;
            }

            byte[] expectedBytes;
            using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret)))
            {
                expectedBytes = hmac.ComputeHash(rawBody);
            }

            return FixedTimeEquals(expectedBytes, providedBytes);
        }

        /// <summary>
        /// Convenience overload that hashes the UTF-8 bytes of a string body.
        /// </summary>
        public static bool VerifyWebhookSignature(string rawBody, string signatureHeader, string secret)
        {
            if (rawBody == null) throw new ArgumentNullException(nameof(rawBody));
            return VerifyWebhookSignature(Encoding.UTF8.GetBytes(rawBody), signatureHeader, secret);
        }

        private async Task<T?> SendAsync<T>(
            HttpMethod method,
            string relativePath,
            object? body,
            (string Name, string Value)[]? extraHeaders,
            CancellationToken cancellationToken)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(VerifyAnyEmailClient));

            using var request = new HttpRequestMessage(method, new Uri(_baseUri, relativePath));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            if (extraHeaders != null)
            {
                foreach (var (name, value) in extraHeaders)
                    request.Headers.TryAddWithoutValidation(name, value);
            }

            if (body != null)
            {
                var json = JsonSerializer.Serialize(body, JsonOptions);
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            }

            HttpResponseMessage response;
            try
            {
                response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new VerifyAnyEmailException("Network error calling the VerifyAnyEmail API: " + ex.Message, 0, ex);
            }

            using (response)
            {
                var text = response.Content == null
                    ? string.Empty
                    : await response.Content.ReadAsStringAsync().ConfigureAwait(false);

                if (!response.IsSuccessStatusCode)
                    throw BuildException((int)response.StatusCode, text);

                if (string.IsNullOrWhiteSpace(text))
                    return default;

                try
                {
                    return JsonSerializer.Deserialize<T>(text, JsonOptions);
                }
                catch (JsonException ex)
                {
                    throw new VerifyAnyEmailException(
                        "Failed to parse the API response: " + ex.Message,
                        (int)response.StatusCode, ex);
                }
            }
        }

        private static VerifyAnyEmailException BuildException(int statusCode, string body)
        {
            string? code = null;
            string message = "The VerifyAnyEmail API returned HTTP " + statusCode + ".";

            if (!string.IsNullOrWhiteSpace(body))
            {
                try
                {
                    var err = JsonSerializer.Deserialize<ApiError>(body, JsonOptions);
                    if (err != null)
                    {
                        code = err.Error;
                        if (!string.IsNullOrEmpty(err.Message)) message = err.Message!;
                        else if (!string.IsNullOrEmpty(err.Error)) message = err.Error!;
                    }
                }
                catch (JsonException)
                {
                    // Non-JSON body; keep the default message.
                }
            }

            return new VerifyAnyEmailException(message, statusCode, code, body);
        }

        private static byte[] FromHex(string hex)
        {
            if (hex.Length % 2 != 0)
                throw new FormatException("Signature hex has an odd length.");

            var bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
            {
                bytes[i] = byte.Parse(
                    hex.Substring(i * 2, 2),
                    NumberStyles.HexNumber,
                    CultureInfo.InvariantCulture);
            }
            return bytes;
        }

        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
#if NET8_0_OR_GREATER
            return CryptographicOperations.FixedTimeEquals(a, b);
#else
            // Constant-time comparison independent of length differences.
            int diff = a.Length ^ b.Length;
            for (int i = 0; i < a.Length; i++)
            {
                diff |= a[i] ^ (i < b.Length ? b[i] : 0);
            }
            return diff == 0;
#endif
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_ownsHttpClient)
                _http.Dispose();
        }
    }
}
