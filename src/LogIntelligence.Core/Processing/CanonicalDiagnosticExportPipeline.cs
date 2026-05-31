using LogIntelligence.Core.Contracts;
using LogIntelligence.Core.Export;
using LogIntelligence.Core.Queue;

namespace LogIntelligence.Core.Processing;

internal sealed class CanonicalDiagnosticExportPipeline
{
    private readonly IDiagnosticQueue<CanonicalDiagnosticRecord> queue;
    private readonly NdjsonDiagnosticRecordWriter writer;

    public CanonicalDiagnosticExportPipeline(
        IDiagnosticQueue<CanonicalDiagnosticRecord> queue,
        NdjsonDiagnosticRecordWriter writer)
    {
        this.queue = queue ?? throw new ArgumentNullException(nameof(queue));
        this.writer = writer ?? throw new ArgumentNullException(nameof(writer));
    }

    public ValueTask<bool> EnqueueAsync(CanonicalDiagnosticRecord record, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(record);
        return queue.EnqueueAsync(record, cancellationToken);
    }

    public async ValueTask<bool> ExportNextAsync(TextWriter textWriter, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(textWriter);

        var record = await queue.DequeueAsync(cancellationToken);

        if (record is null)
        {
            return false;
        }

        await writer.WriteRecordAsync(textWriter, record, cancellationToken);
        return true;
    }
}
