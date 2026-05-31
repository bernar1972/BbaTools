using System.Text.Json;
using LogIntelligence.Core.Contracts;

namespace LogIntelligence.Core.Export;

/// <summary>
/// Writes canonical diagnostic records as NDJSON for local export workflows.
/// </summary>
public sealed class NdjsonDiagnosticRecordWriter
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };
    private readonly ExportPolicy policy;

    /// <summary>
    /// Initializes a new instance of the <see cref="NdjsonDiagnosticRecordWriter"/> class with default export settings.
    /// </summary>
    public NdjsonDiagnosticRecordWriter()
        : this(new ExportPolicy())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NdjsonDiagnosticRecordWriter"/> class.
    /// </summary>
    /// <param name="policy">The export policy used for newline and flushing behavior.</param>
    public NdjsonDiagnosticRecordWriter(ExportPolicy policy)
    {
        this.policy = policy ?? throw new ArgumentNullException(nameof(policy));
        this.policy.Validate();
    }

    /// <summary>
    /// Writes a single canonical diagnostic record as one NDJSON line.
    /// </summary>
    /// <param name="writer">The text writer that receives the serialized record.</param>
    /// <param name="record">The canonical record to export.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the record is written.</returns>
    public async Task WriteRecordAsync(TextWriter writer, CanonicalDiagnosticRecord record, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(record);

        cancellationToken.ThrowIfCancellationRequested();

        var payload = JsonSerializer.Serialize(record, SerializerOptions);

        await writer.WriteAsync(payload.AsMemory(), cancellationToken);
        await writer.WriteAsync(policy.NewLine.AsMemory(), cancellationToken);

        if (policy.FlushEachRecord)
        {
            await writer.FlushAsync();
        }
    }
}
