using LogIntelligence.Core.Contracts;

namespace LogIntelligence.Core.Diagnostics;

internal sealed class DefaultDiagnosticInsightProvider : IDiagnosticInsightProvider
{
    private readonly Func<DateTimeOffset> utcNowProvider;

    public DefaultDiagnosticInsightProvider(Func<DateTimeOffset> utcNowProvider)
    {
        this.utcNowProvider = utcNowProvider ?? throw new ArgumentNullException(nameof(utcNowProvider));
    }

    public ValueTask<DiagnosticInsight?> AnalyzeAsync(
        DiagnosticEnvelope envelope,
        string fingerprint,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var insight = new DiagnosticInsight(
            summary: BuildSummary(envelope),
            probableCause: envelope.ExceptionSummary ?? envelope.MessageTemplate,
            suggestedFix: BuildSuggestedFix(envelope),
            confidence: 0.35d,
            fingerprint: fingerprint,
            provider: "internal-openai-boundary",
            analyzedAtUtc: utcNowProvider());

        return ValueTask.FromResult<DiagnosticInsight?>(insight);
    }

    private static string BuildSummary(DiagnosticEnvelope envelope)
    {
        return envelope.ExceptionSummary is null
            ? $"{envelope.Severity} event captured for diagnostic review."
            : $"{envelope.Severity} failure captured for diagnostic review.";
    }

    private static string BuildSuggestedFix(DiagnosticEnvelope envelope)
    {
        return string.IsNullOrWhiteSpace(envelope.CorrelationId)
            ? "Inspect the sanitized payload and reproduce the issue locally."
            : "Trace the correlation identifier across the failing operation and inspect the first error.";
    }
}
