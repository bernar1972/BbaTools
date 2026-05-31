using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using LogIntelligence.Core.Contracts;

namespace LogIntelligence.Core.Processing;

internal sealed class DiagnosticProcessingGovernor
{
    private readonly ConcurrentDictionary<string, ProcessingState> states = new(StringComparer.Ordinal);
    private readonly LogIntelligenceOptions options;

    public DiagnosticProcessingGovernor(LogIntelligenceOptions options)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.options.Validate();
    }

    public DiagnosticProcessingDecision Evaluate(DiagnosticEnvelope envelope, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(envelope);

        var fingerprint = DiagnosticFingerprint.Create(envelope);
        var state = states.GetOrAdd(fingerprint, static _ => new ProcessingState());

        lock (state.SyncRoot)
        {
            state.OccurrenceCount++;

            if (options.Deduplication.Enabled &&
                state.LastAcceptedAtUtc is { } lastAcceptedAtUtc &&
                now - lastAcceptedAtUtc < options.Deduplication.Window)
            {
                return new DiagnosticProcessingDecision(false, fingerprint, "duplicate", state.OccurrenceCount);
            }

            if (options.RateLimiting.Enabled)
            {
                if (state.WindowStartedAtUtc is not { } windowStartedAtUtc ||
                    now - windowStartedAtUtc >= options.RateLimiting.Window)
                {
                    state.WindowStartedAtUtc = now;
                    state.AcceptedCountInWindow = 0;
                }

                if (state.AcceptedCountInWindow >= options.RateLimiting.MaxAcceptedPerWindow)
                {
                    return new DiagnosticProcessingDecision(false, fingerprint, "rate-limit", state.OccurrenceCount);
                }
            }

            if (options.Sampling.Enabled &&
                state.OccurrenceCount > options.Sampling.FirstN)
            {
                var overflowCount = state.OccurrenceCount - options.Sampling.FirstN;

                if (overflowCount % options.Sampling.EveryNth != 0)
                {
                    return new DiagnosticProcessingDecision(false, fingerprint, "sampled", state.OccurrenceCount);
                }
            }

            state.LastAcceptedAtUtc = now;

            if (options.RateLimiting.Enabled)
            {
                state.AcceptedCountInWindow++;
            }

            return new DiagnosticProcessingDecision(true, fingerprint, null, state.OccurrenceCount);
        }
    }

    private sealed class ProcessingState
    {
        public object SyncRoot { get; } = new();

        public long OccurrenceCount { get; set; }

        public int AcceptedCountInWindow { get; set; }

        public DateTimeOffset? LastAcceptedAtUtc { get; set; }

        public DateTimeOffset? WindowStartedAtUtc { get; set; }
    }
}

internal readonly record struct DiagnosticProcessingDecision(
    bool ShouldProcess,
    string Fingerprint,
    string? SuppressionReason,
    long OccurrenceCount);

internal static class DiagnosticFingerprint
{
    public static string Create(DiagnosticEnvelope envelope)
    {
        var builder = new StringBuilder()
            .Append(envelope.EventId)
            .Append('|')
            .Append(envelope.Severity)
            .Append('|')
            .Append(envelope.MessageTemplate)
            .Append('|')
            .Append(envelope.ExceptionSummary);

        foreach (var pair in envelope.SanitizedProperties.OrderBy(static pair => pair.Key, StringComparer.OrdinalIgnoreCase))
        {
            builder.Append('|').Append(pair.Key).Append('=').Append(pair.Value);
        }

        var bytes = Encoding.UTF8.GetBytes(builder.ToString());
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash);
    }
}
