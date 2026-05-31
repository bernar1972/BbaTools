using System.Collections.ObjectModel;

namespace LogIntelligence.Core.Contracts;

/// <summary>
/// Represents the canonical, versioned record exported for downstream consumers and local diagnostics review.
/// </summary>
public sealed record CanonicalDiagnosticRecord
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CanonicalDiagnosticRecord"/> class.
    /// </summary>
    /// <param name="schemaVersion">The canonical schema version.</param>
    /// <param name="recordId">The unique record identifier.</param>
    /// <param name="envelope">The sanitized source envelope.</param>
    /// <param name="insight">The optional analyzer insight.</param>
    /// <param name="processingMetadata">Additional processing metadata for export and diagnostics.</param>
    public CanonicalDiagnosticRecord(
        string schemaVersion,
        string recordId,
        DiagnosticEnvelope envelope,
        DiagnosticInsight? insight,
        IReadOnlyDictionary<string, string?>? processingMetadata)
    {
        SchemaVersion = ValidateRequired(schemaVersion, nameof(schemaVersion));
        RecordId = ValidateRequired(recordId, nameof(recordId));
        Envelope = envelope ?? throw new ArgumentNullException(nameof(envelope));
        Insight = insight;
        ProcessingMetadata = CopyProperties(processingMetadata);
    }

    /// <summary>
    /// Gets the canonical schema version.
    /// </summary>
    public string SchemaVersion { get; }

    /// <summary>
    /// Gets the unique record identifier.
    /// </summary>
    public string RecordId { get; }

    /// <summary>
    /// Gets the sanitized source envelope.
    /// </summary>
    public DiagnosticEnvelope Envelope { get; }

    /// <summary>
    /// Gets the optional analyzer insight.
    /// </summary>
    public DiagnosticInsight? Insight { get; }

    /// <summary>
    /// Gets additional processing metadata for export and diagnostics.
    /// </summary>
    public IReadOnlyDictionary<string, string?> ProcessingMetadata { get; }

    private static IReadOnlyDictionary<string, string?> CopyProperties(IReadOnlyDictionary<string, string?>? processingMetadata)
    {
        if (processingMetadata is null || processingMetadata.Count == 0)
        {
            return new ReadOnlyDictionary<string, string?>(new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase));
        }

        var copy = new Dictionary<string, string?>(processingMetadata.Count, StringComparer.OrdinalIgnoreCase);

        foreach (var pair in processingMetadata)
        {
            copy[pair.Key] = pair.Value;
        }

        return new ReadOnlyDictionary<string, string?>(copy);
    }

    private static string ValidateRequired(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value cannot be null, empty, or whitespace.", parameterName);
        }

        return value;
    }
}
