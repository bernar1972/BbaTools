using System.Threading.Channels;
using LogIntelligence.Core.Contracts;
using LogIntelligence.Core.Diagnostics;

namespace LogIntelligence.Testing;

public sealed class RecordingDiagnosticRecordSink : IDiagnosticRecordSink
{
    private readonly Channel<CanonicalDiagnosticRecord> channel = Channel.CreateUnbounded<CanonicalDiagnosticRecord>();

    public ValueTask OnRecordAsync(CanonicalDiagnosticRecord record, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(record);
        return channel.Writer.WriteAsync(record, cancellationToken);
    }

    public async Task<CanonicalDiagnosticRecord> WaitAsync(TimeSpan timeout)
    {
        using var timeoutCts = new CancellationTokenSource(timeout);
        return await channel.Reader.ReadAsync(timeoutCts.Token).ConfigureAwait(false);
    }
}
