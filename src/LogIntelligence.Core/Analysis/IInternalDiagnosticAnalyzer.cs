using LogIntelligence.Core.Contracts;

namespace LogIntelligence.Core.Analysis;

internal interface IInternalDiagnosticAnalyzer
{
    ValueTask<DiagnosticInsight?> AnalyzeAsync(DiagnosticEnvelope envelope, CancellationToken cancellationToken);
}
