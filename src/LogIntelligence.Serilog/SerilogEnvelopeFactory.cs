using LogIntelligence.Core.Contracts;
using Serilog.Events;

namespace LogIntelligence.Serilog;

internal static class SerilogEnvelopeFactory
{
    public static DiagnosticEnvelope Create(
        LogEvent logEvent,
        IFormatProvider? formatProvider,
        Func<DateTimeOffset> utcNowProvider)
    {
        var properties = new Dictionary<string, string?>(logEvent.Properties.Count, StringComparer.OrdinalIgnoreCase);

        foreach (var pair in logEvent.Properties)
        {
            properties[pair.Key] = ToStringValue(pair.Value, formatProvider);
        }

        return DiagnosticEnvelopeFactory.Create(
            eventId: ResolveEventId(properties),
            occurredAtUtc: utcNowProvider(),
            severity: logEvent.Level.ToString(),
            messageTemplate: logEvent.MessageTemplate.Text,
            renderedMessage: logEvent.RenderMessage(formatProvider),
            exceptionSummary: logEvent.Exception?.ToString(),
            correlationId: null,
            properties: properties);
    }

    private static string? ResolveEventId(IReadOnlyDictionary<string, string?> properties)
    {
        return properties.TryGetValue("EventId", out var eventId) && !string.IsNullOrWhiteSpace(eventId)
            ? eventId
            : null;
    }

    private static string? ToStringValue(LogEventPropertyValue value, IFormatProvider? formatProvider)
    {
        return value switch
        {
            ScalarValue scalar => scalar.Value?.ToString(),
            _ => value.ToString(null, formatProvider)
        };
    }
}
