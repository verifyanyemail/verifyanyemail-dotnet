using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace VerifyAnyEmail
{
    /// <summary>
    /// The overall verdict for an address.
    /// </summary>
    public static class VerificationStatus
    {
        public const string Deliverable = "deliverable";
        public const string Undeliverable = "undeliverable";
        public const string Risky = "risky";
        public const string Unknown = "unknown";
    }

    /// <summary>
    /// Per-check breakdown of a verification.
    /// </summary>
    public sealed class Checks
    {
        [JsonPropertyName("syntax")]
        public bool Syntax { get; set; }

        [JsonPropertyName("hasMxRecords")]
        public bool HasMxRecords { get; set; }

        /// <summary>Domain publishes a Null MX (RFC 7505) — accepts no email.</summary>
        [JsonPropertyName("nullMx")]
        public bool NullMx { get; set; }

        [JsonPropertyName("smtpConnectable")]
        public bool? SmtpConnectable { get; set; }

        [JsonPropertyName("mailboxExists")]
        public bool? MailboxExists { get; set; }

        [JsonPropertyName("catchAll")]
        public bool? CatchAll { get; set; }

        [JsonPropertyName("roleBased")]
        public bool RoleBased { get; set; }

        [JsonPropertyName("disposable")]
        public bool Disposable { get; set; }

        [JsonPropertyName("freeProvider")]
        public bool FreeProvider { get; set; }

        [JsonPropertyName("possibleTypo")]
        public bool PossibleTypo { get; set; }

        [JsonPropertyName("gibberish")]
        public bool Gibberish { get; set; }
    }

    /// <summary>
    /// The full result of verifying a single address.
    /// </summary>
    public sealed class VerificationResult
    {
        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("normalized")]
        public string Normalized { get; set; } = string.Empty;

        [JsonPropertyName("account")]
        public string Account { get; set; } = string.Empty;

        [JsonPropertyName("domain")]
        public string Domain { get; set; } = string.Empty;

        /// <summary>One of <see cref="VerificationStatus"/>: deliverable, undeliverable, risky, unknown.</summary>
        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        /// <summary>
        /// Finer-grained reason, e.g. valid_mailbox, mailbox_not_found, null_mx, catch_all,
        /// role_based, disposable, greylisted, smtp_unavailable, possible_typo.
        /// </summary>
        [JsonPropertyName("subStatus")]
        public string? SubStatus { get; set; }

        /// <summary>Confidence score from 0 to 100.</summary>
        [JsonPropertyName("score")]
        public int Score { get; set; }

        [JsonPropertyName("checks")]
        public Checks Checks { get; set; } = new Checks();

        /// <summary>"Did you mean" domain correction, if any.</summary>
        [JsonPropertyName("suggestion")]
        public string? Suggestion { get; set; }

        [JsonPropertyName("safeToSend")]
        public bool SafeToSend { get; set; }

        [JsonPropertyName("durationMs")]
        public int DurationMs { get; set; }

        [JsonPropertyName("checkedAt")]
        public DateTimeOffset? CheckedAt { get; set; }
    }

    /// <summary>
    /// Aggregate counts for a batch.
    /// </summary>
    public sealed class BatchSummary
    {
        [JsonPropertyName("deliverable")]
        public int Deliverable { get; set; }

        [JsonPropertyName("undeliverable")]
        public int Undeliverable { get; set; }

        [JsonPropertyName("risky")]
        public int Risky { get; set; }

        [JsonPropertyName("unknown")]
        public int Unknown { get; set; }
    }

    /// <summary>
    /// A batch verification job and its status/summary.
    /// </summary>
    public sealed class Batch
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        /// <summary>queued, processing, completed, or failed.</summary>
        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        [JsonPropertyName("total")]
        public int Total { get; set; }

        [JsonPropertyName("processed")]
        public int Processed { get; set; }

        [JsonPropertyName("summary")]
        public BatchSummary? Summary { get; set; }

        [JsonPropertyName("createdAt")]
        public DateTimeOffset? CreatedAt { get; set; }

        [JsonPropertyName("completedAt")]
        public DateTimeOffset? CompletedAt { get; set; }
    }

    /// <summary>
    /// A single row in paginated batch results.
    /// </summary>
    public sealed class BatchResultRow
    {
        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("normalized")]
        public string Normalized { get; set; } = string.Empty;

        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        [JsonPropertyName("subStatus")]
        public string? SubStatus { get; set; }

        [JsonPropertyName("score")]
        public int Score { get; set; }

        [JsonPropertyName("suggestion")]
        public string? Suggestion { get; set; }

        [JsonPropertyName("createdAt")]
        public DateTimeOffset? CreatedAt { get; set; }
    }

    /// <summary>
    /// A page of batch results.
    /// </summary>
    public sealed class BatchResults
    {
        [JsonPropertyName("page")]
        public int Page { get; set; }

        [JsonPropertyName("pageSize")]
        public int PageSize { get; set; }

        [JsonPropertyName("total")]
        public int Total { get; set; }

        [JsonPropertyName("results")]
        public List<BatchResultRow> Results { get; set; } = new List<BatchResultRow>();
    }

    // ---- Internal envelope shapes for deserialization ----

    internal sealed class VerifyEnvelope
    {
        [JsonPropertyName("ok")]
        public bool Ok { get; set; }

        [JsonPropertyName("result")]
        public VerificationResult? Result { get; set; }
    }

    internal sealed class BatchEnvelope
    {
        [JsonPropertyName("ok")]
        public bool Ok { get; set; }

        [JsonPropertyName("batch")]
        public Batch? Batch { get; set; }

        [JsonPropertyName("message")]
        public string? Message { get; set; }
    }

    internal sealed class ApiError
    {
        [JsonPropertyName("error")]
        public string? Error { get; set; }

        [JsonPropertyName("message")]
        public string? Message { get; set; }
    }
}
