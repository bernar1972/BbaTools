using System.Collections.ObjectModel;

namespace LogIntelligence.Core.Contracts;

/// <summary>
/// Represents a sanitized diagnostic event that can move through policy evaluation, analysis, and export.
/// </summary>
public sealed record DiagnosticEnvelope
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DiagnosticEnvelope"/> class.
    /// </summary>
    /// <param name="eventId">A stable identifier emitted by the source application.</param>
    /// <param name="occurredAtUtc">The UTC timestamp for the source event.</param>
    /// <param name="severity">The normalized severity level.</param>
    /// <param name="messageTemplate">The sanitized message template or rendered message summary.</param>
    /// <param name="exceptionSummary">The sanitized exception summary, when available.</param>
    /// <param name="correlationId">The correlation identifier propagated with the event, when available.</param>
    /// <param name="sanitizedProperties">The sanitized structured properties attached to the event.</param>
    public DiagnosticEnvelope(
        string eventId,
        DateTimeOffset occurredAtUtc,
        string severity,
        string messageTemplate,
        string? exceptionSummary,
        string? correlationId,
        IReadOnlyDictionary<string, string?>? sanitizedProperties)
    {
        EventId = ValidateRequired(eventId, nameof(eventId));
        OccurredAtUtc = occurredAtUtc;
        Severity = ValidateRequired(severity, nameof(severity));
        MessageTemplate = ValidateRequired(messageTemplate, nameof(messageTemplate));
        ExceptionSummary = exceptionSummary;
        CorrelationId = correlationId;
        SanitizedProperties = CopyProperties(sanitizedProperties);
    }

    /// <summary>
    /// Gets the source event identifier.
    /// </summary>
    public string EventId { get; }

    /// <summary>
    /// Gets the UTC timestamp for the source event.
    /// </summary>
    public DateTimeOffset OccurredAtUtc { get; }

    /// <summary>
    /// Gets the normalized severity level.
    /// </summary>
    public string Severity { get; }

    /// <summary>
    /// Gets the sanitized message template or rendered message summary.
    /// </summary>
    public string MessageTemplate { get; }

    /// <summary>
    /// Gets the sanitized exception summary, when available.
    /// </summary>
    public string? ExceptionSummary { get; }

    /// <summary>
    /// Gets the correlation identifier propagated with the event, when available.
    /// </summary>
    public string? CorrelationId { get; }

    /// <summary>
    /// Gets the sanitized structured properties attached to the event.
    /// </summary>
    public IReadOnlyDictionary<string, string?> SanitizedProperties { get; }

    /// <summary>
    /// Creates a copy of the envelope with the supplied sanitized properties.
    /// </summary>
    /// <param name="sanitizedProperties">The replacement properties.</param>
    /// <returns>A copied envelope instance.</returns>
    public DiagnosticEnvelope WithSanitizedProperties(IReadOnlyDictionary<string, string?> sanitizedProperties)
    {
        return new DiagnosticEnvelope(
            eventId: EventId,
            occurredAtUtc: OccurredAtUtc,
            severity: Severity,
            messageTemplate: MessageTemplate,
            exceptionSummary: ExceptionSummary,
            correlationId: CorrelationId,
            sanitizedProperties: sanitizedProperties);
    }

    private static IReadOnlyDictionary<string, string?> CopyProperties(IReadOnlyDictionary<string, string?>? sanitizedProperties)
    {
        if (sanitizedProperties is null || sanitizedProperties.Count == 0)
        {
            return new ReadOnlyDictionary<string, string?>(new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase));
        }

        var copy = new Dictionary<string, string?>(sanitizedProperties.Count, StringComparer.OrdinalIgnoreCase);

        foreach (var pair in sanitizedProperties)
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
