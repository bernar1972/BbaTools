namespace LogIntelligence.Core.Contracts;

/// <summary>
/// Normalizes adapter payloads into the canonical diagnostic envelope.
/// </summary>
public static class DiagnosticEnvelopeFactory
{
    private static readonly string[] CorrelationKeys =
    [
        "correlationid",
        "correlation-id",
        "correlation_id"
    ];

    public static DiagnosticEnvelope Create(
        string? eventId,
        DateTimeOffset occurredAtUtc,
        string severity,
        string? messageTemplate,
        string? renderedMessage,
        string? exceptionSummary,
        string? correlationId,
        IReadOnlyDictionary<string, string?>? properties)
    {
        var sourceProperties = properties ??
            new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var resolvedCorrelationId = ResolveCorrelationId(sourceProperties, correlationId);
        var normalizedProperties = NormalizeProperties(properties);

        return new DiagnosticEnvelope(
            eventId: ResolveEventId(eventId),
            occurredAtUtc: occurredAtUtc,
            severity: DiagnosticSeverity.Normalize(severity),
            messageTemplate: ResolveMessageTemplate(messageTemplate, renderedMessage),
            exceptionSummary: exceptionSummary,
            correlationId: resolvedCorrelationId,
            sanitizedProperties: normalizedProperties);
    }

    public static string? ResolveCorrelationId(
        IReadOnlyDictionary<string, string?> properties,
        string? correlationId = null)
    {
        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            return correlationId;
        }

        foreach (var pair in properties)
        {
            if (CorrelationKeys.Contains(pair.Key, StringComparer.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(pair.Value))
            {
                return pair.Value;
            }
        }

        return null;
    }

    private static string ResolveEventId(string? eventId)
    {
        return string.IsNullOrWhiteSpace(eventId) ? "log-entry" : eventId.Trim();
    }

    private static string ResolveMessageTemplate(string? messageTemplate, string? renderedMessage)
    {
        if (!string.IsNullOrWhiteSpace(messageTemplate))
        {
            return messageTemplate.Trim();
        }

        if (!string.IsNullOrWhiteSpace(renderedMessage))
        {
            return renderedMessage.Trim();
        }

        return "Log event captured.";
    }

    private static IReadOnlyDictionary<string, string?> NormalizeProperties(IReadOnlyDictionary<string, string?>? properties)
    {
        if (properties is null || properties.Count == 0)
        {
            return new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        }

        var normalized = new Dictionary<string, string?>(properties.Count, StringComparer.OrdinalIgnoreCase);

        foreach (var pair in properties)
        {
            if (ShouldSkipProperty(pair.Key))
            {
                continue;
            }

            normalized[pair.Key] = pair.Value;
        }

        return normalized;
    }

    private static bool ShouldSkipProperty(string key)
    {
        return key.Equals("{OriginalFormat}", StringComparison.OrdinalIgnoreCase) ||
               key.Equals("EventId", StringComparison.OrdinalIgnoreCase) ||
               CorrelationKeys.Contains(key, StringComparer.OrdinalIgnoreCase);
    }
}
