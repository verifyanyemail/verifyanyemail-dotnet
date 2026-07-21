using System;
using System.Net.Http;

namespace VerifyAnyEmail
{
    /// <summary>
    /// Configuration for <see cref="VerifyAnyEmailClient"/>.
    /// </summary>
    public sealed class VerifyAnyEmailOptions
    {
        /// <summary>
        /// API base URL. Defaults to <c>https://api.verifyany.email</c>.
        /// </summary>
        public string BaseUrl { get; set; } = "https://api.verifyany.email";

        /// <summary>
        /// Request timeout. Defaults to 60 seconds. Ignored when <see cref="HttpClient"/> is injected
        /// (configure the timeout on your own client in that case).
        /// </summary>
        public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(60);

        /// <summary>
        /// An optional pre-configured <see cref="HttpClient"/> to use. When supplied, the SDK does not
        /// own or dispose it. When null, the client creates and owns an internal <see cref="HttpClient"/>.
        /// </summary>
        public HttpClient? HttpClient { get; set; }
    }

    /// <summary>
    /// Per-request options for a single verification.
    /// </summary>
    public sealed class VerifyOptions
    {
        /// <summary>Set false to skip the live SMTP probe (DNS-only). Defaults to true server-side.</summary>
        public bool? SmtpProbe { get; set; }

        /// <summary>Set false to skip catch-all detection. Defaults to true server-side.</summary>
        public bool? CatchAllDetection { get; set; }

        /// <summary>Optional value sent as the <c>X-VAE-Source</c> header to tag where the verification came from.</summary>
        public string? Source { get; set; }
    }

    /// <summary>
    /// Options for submitting a batch.
    /// </summary>
    public sealed class BatchOptions
    {
        /// <summary>Optional human-readable name for the batch (max 200 chars).</summary>
        public string? Name { get; set; }

        /// <summary>Optional URL to receive a signed <c>batch.completed</c> callback.</summary>
        public string? WebhookUrl { get; set; }
    }
}
