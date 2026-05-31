namespace LogIntelligence.Core.Contracts;

/// <summary>
/// Aggregates the policies that govern sanitization, admission control, queueing, and export behavior.
/// </summary>
public sealed class LogIntelligenceOptions
{
    /// <summary>
    /// Gets or sets the sanitization policy.
    /// </summary>
    public SanitizationPolicy Sanitization { get; init; } = new();

    /// <summary>
    /// Gets or sets the deduplication policy.
    /// </summary>
    public DeduplicationPolicy Deduplication { get; init; } = new();

    /// <summary>
    /// Gets or sets the sampling policy.
    /// </summary>
    public SamplingPolicy Sampling { get; init; } = new();

    /// <summary>
    /// Gets or sets the rate-limiting policy.
    /// </summary>
    public RateLimitingPolicy RateLimiting { get; init; } = new();

    /// <summary>
    /// Gets or sets the bounded queue policy.
    /// </summary>
    public QueuePolicy Queue { get; init; } = new();

    /// <summary>
    /// Gets or sets the export policy.
    /// </summary>
    public ExportPolicy Export { get; init; } = new();

    /// <summary>
    /// Validates the configured policies.
    /// </summary>
    public void Validate()
    {
        Sanitization.Validate();
        Deduplication.Validate();
        Sampling.Validate();
        RateLimiting.Validate();
        Queue.Validate();
        Export.Validate();
    }
}

/// <summary>
/// Controls how outbound and exported content is sanitized.
/// </summary>
public sealed class SanitizationPolicy
{
    /// <summary>
    /// Gets or sets a value indicating whether sanitization is enabled.
    /// </summary>
    public bool Enabled { get; init; } = true;

    /// <summary>
    /// Gets or sets the generic token used to redact secret values.
    /// </summary>
    public string RedactionToken { get; init; } = "[REDACTED]";

    /// <summary>
    /// Gets or sets the token used to redact email addresses.
    /// </summary>
    public string EmailRedactionToken { get; init; } = "[REDACTED_EMAIL]";

    /// <summary>
    /// Gets or sets the maximum retained length for sanitized text values.
    /// </summary>
    public int MaxValueLength { get; init; } = 2048;

    /// <summary>
    /// Gets or sets the field names that always redact their values.
    /// </summary>
    public IReadOnlyCollection<string> SensitiveFieldNames { get; init; } =
    [
        "password",
        "pwd",
        "secret",
        "token",
        "apiKey",
        "authorization",
        "cookie",
        "set-cookie",
        "connectionString",
        "clientSecret",
        "privateKey",
        "sas"
    ];

    /// <summary>
    /// Validates the policy.
    /// </summary>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(RedactionToken))
        {
            throw new ArgumentException("Redaction token cannot be null, empty, or whitespace.", nameof(RedactionToken));
        }

        if (string.IsNullOrWhiteSpace(EmailRedactionToken))
        {
            throw new ArgumentException("Email redaction token cannot be null, empty, or whitespace.", nameof(EmailRedactionToken));
        }

        if (MaxValueLength <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(MaxValueLength), MaxValueLength, "Max value length must be greater than zero.");
        }
    }
}

/// <summary>
/// Controls duplicate suppression for recurring failures.
/// </summary>
public sealed class DeduplicationPolicy
{
    /// <summary>
    /// Gets or sets a value indicating whether deduplication is enabled.
    /// </summary>
    public bool Enabled { get; init; } = true;

    /// <summary>
    /// Gets or sets the duplicate suppression window.
    /// </summary>
    public TimeSpan Window { get; init; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Validates the policy.
    /// </summary>
    public void Validate()
    {
        if (Window <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(Window), Window, "Window must be greater than zero.");
        }
    }
}

/// <summary>
/// Controls frequency-based sampling for recurring failures.
/// </summary>
public sealed class SamplingPolicy
{
    /// <summary>
    /// Gets or sets a value indicating whether sampling is enabled.
    /// </summary>
    public bool Enabled { get; init; }

    /// <summary>
    /// Gets or sets the number of initial occurrences always processed.
    /// </summary>
    public int FirstN { get; init; } = 1;

    /// <summary>
    /// Gets or sets the interval for subsequent sampled occurrences.
    /// </summary>
    public int EveryNth { get; init; } = 10;

    /// <summary>
    /// Validates the policy.
    /// </summary>
    public void Validate()
    {
        if (FirstN < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(FirstN), FirstN, "FirstN cannot be negative.");
        }

        if (EveryNth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(EveryNth), EveryNth, "EveryNth must be greater than zero.");
        }
    }
}

/// <summary>
/// Controls admission rate for analysis attempts.
/// </summary>
public sealed class RateLimitingPolicy
{
    /// <summary>
    /// Gets or sets a value indicating whether rate limiting is enabled.
    /// </summary>
    public bool Enabled { get; init; } = true;

    /// <summary>
    /// Gets or sets the maximum accepted analyses within the rate window.
    /// </summary>
    public int MaxAcceptedPerWindow { get; init; } = 25;

    /// <summary>
    /// Gets or sets the rate window.
    /// </summary>
    public TimeSpan Window { get; init; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Validates the policy.
    /// </summary>
    public void Validate()
    {
        if (MaxAcceptedPerWindow <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(MaxAcceptedPerWindow), MaxAcceptedPerWindow, "Max accepted per window must be greater than zero.");
        }

        if (Window <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(Window), Window, "Window must be greater than zero.");
        }
    }
}

/// <summary>
/// Controls bounded queue behavior for asynchronous processing.
/// </summary>
public sealed class QueuePolicy
{
    /// <summary>
    /// Gets or sets the bounded queue capacity.
    /// </summary>
    public int Capacity { get; init; } = 256;

    /// <summary>
    /// Gets or sets the overflow behavior when the queue is full.
    /// </summary>
    public QueueOverflowStrategy OverflowStrategy { get; init; } = QueueOverflowStrategy.DropNewest;

    /// <summary>
    /// Gets or sets the polling delay used by the wait strategy.
    /// </summary>
    public TimeSpan WaitRetryDelay { get; init; } = TimeSpan.FromMilliseconds(25);

    /// <summary>
    /// Validates the policy.
    /// </summary>
    public void Validate()
    {
        if (Capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(Capacity), Capacity, "Capacity must be greater than zero.");
        }

        if (WaitRetryDelay <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(WaitRetryDelay), WaitRetryDelay, "Wait retry delay must be greater than zero.");
        }
    }
}

/// <summary>
/// Controls canonical export behavior.
/// </summary>
public sealed class ExportPolicy
{
    /// <summary>
    /// Gets or sets a value indicating whether canonical export is enabled.
    /// </summary>
    public bool Enabled { get; init; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the writer should flush after each record.
    /// </summary>
    public bool FlushEachRecord { get; init; } = true;

    /// <summary>
    /// Gets or sets the newline separator used for NDJSON output.
    /// </summary>
    public string NewLine { get; init; } = "\n";

    /// <summary>
    /// Validates the policy.
    /// </summary>
    public void Validate()
    {
        if (string.IsNullOrEmpty(NewLine))
        {
            throw new ArgumentException("NewLine cannot be null or empty.", nameof(NewLine));
        }
    }
}

/// <summary>
/// Describes how the bounded queue behaves when capacity is reached.
/// </summary>
public enum QueueOverflowStrategy
{
    /// <summary>
    /// Reject the newest item when the queue is full.
    /// </summary>
    DropNewest = 0,

    /// <summary>
    /// Evict the oldest item and accept the newest item.
    /// </summary>
    DropOldest = 1,

    /// <summary>
    /// Wait for capacity to become available.
    /// </summary>
    Wait = 2
}
