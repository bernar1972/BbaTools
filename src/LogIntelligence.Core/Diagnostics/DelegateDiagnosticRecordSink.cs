using LogIntelligence.Core.Contracts;

namespace LogIntelligence.Core.Diagnostics;

/// <summary>
/// Adapts a callback into a canonical diagnostic sink.
/// </summary>
public sealed class DelegateDiagnosticRecordSink : IDiagnosticRecordSink
{
    private readonly Func<CanonicalDiagnosticRecord, CancellationToken, ValueTask> callback;

    /// <summary>
    /// Initializes a new instance of the <see cref="DelegateDiagnosticRecordSink"/> class.
    /// </summary>
    /// <param name="callback">The callback invoked for every emitted record.</param>
    public DelegateDiagnosticRecordSink(Func<CanonicalDiagnosticRecord, CancellationToken, ValueTask> callback)
    {
        this.callback = callback ?? throw new ArgumentNullException(nameof(callback));
    }

    /// <inheritdoc />
    public ValueTask OnRecordAsync(CanonicalDiagnosticRecord record, CancellationToken cancellationToken = default)
    {
        return callback(record, cancellationToken);
    }
}
