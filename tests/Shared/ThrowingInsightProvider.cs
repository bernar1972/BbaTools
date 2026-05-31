using LogIntelligence.Core.Contracts;
using LogIntelligence.Core.Diagnostics;

namespace LogIntelligence.Testing;

public sealed class ThrowingInsightProvider : IDiagnosticInsightProvider
{
    public ValueTask<DiagnosticInsight?> AnalyzeAsync(
        DiagnosticEnvelope envelope,
        string fingerprint,
        CancellationToken cancellationToken = default)
    {
        throw new InvalidOperationException("Simulated provider failure.");
    }
}
