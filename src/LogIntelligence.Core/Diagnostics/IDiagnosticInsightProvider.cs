using LogIntelligence.Core.Contracts;

namespace LogIntelligence.Core.Diagnostics;

/// <summary>
/// Represents the internal analyzer boundary used by the canonical processing pipeline.
/// </summary>
public interface IDiagnosticInsightProvider
{
    /// <summary>
    /// Analyzes a sanitized envelope and returns an optional diagnostic insight.
    /// </summary>
    /// <param name="envelope">The sanitized diagnostic envelope.</param>
    /// <param name="fingerprint">The stable fingerprint for the envelope.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The produced insight, when available.</returns>
    ValueTask<DiagnosticInsight?> AnalyzeAsync(
        DiagnosticEnvelope envelope,
        string fingerprint,
        CancellationToken cancellationToken = default);
}
