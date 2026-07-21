using System;

namespace VerifyAnyEmail
{
    /// <summary>
    /// Thrown when the VerifyAnyEmail API returns a non-success HTTP status.
    /// </summary>
    /// <remarks>
    /// Common status codes:
    /// <list type="bullet">
    /// <item><description>400 — invalid input (bad email, malformed request).</description></item>
    /// <item><description>401 — missing or invalid API key.</description></item>
    /// <item><description>402 — insufficient credits.</description></item>
    /// <item><description>403 — feature not on your plan (e.g. batch).</description></item>
    /// <item><description>413 — batch too large for your plan.</description></item>
    /// <item><description>429 — rate limited or concurrent-batch limit reached.</description></item>
    /// </list>
    /// </remarks>
    public class VerifyAnyEmailException : Exception
    {
        /// <summary>The HTTP status code returned by the API (0 if unknown).</summary>
        public int StatusCode { get; }

        /// <summary>The machine-readable error code from the JSON body's <c>error</c> field, if any.</summary>
        public string? Code { get; }

        /// <summary>The raw response body, if one was available.</summary>
        public string? ResponseBody { get; }

        public VerifyAnyEmailException(string message, int statusCode, string? code = null, string? responseBody = null)
            : base(message)
        {
            StatusCode = statusCode;
            Code = code;
            ResponseBody = responseBody;
        }

        public VerifyAnyEmailException(string message, int statusCode, Exception innerException)
            : base(message, innerException)
        {
            StatusCode = statusCode;
        }
    }
}
