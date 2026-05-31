using LogIntelligence.Core.Contracts;

namespace LogIntelligence.Core.Diagnostics;

/// <summary>
/// Receives canonical diagnostic records after analysis completes.
/// </summary>
public interface IDiagnosticRecordSink
{
    /// <summary>
    /// Receives a canonical record.
    /// </summary>
    /// <param name="record">The canonical record.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the sink processes the record.</returns>
    ValueTask OnRecordAsync(CanonicalDiagnosticRecord record, CancellationToken cancellationToken = default);
}
