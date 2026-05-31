using System.Globalization;
using LogIntelligence.Core.Contracts;
using Microsoft.Extensions.Logging;

namespace LogIntelligence.Extensions.Logging;

internal static class MicrosoftLoggerEnvelopeFactory
{
    public static DiagnosticEnvelope Create<TState>(
        string categoryName,
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter,
        IExternalScopeProvider? scopeProvider,
        Func<DateTimeOffset> utcNowProvider)
    {
        var properties = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["sourceContext"] = categoryName
        };

        var messageTemplate = ReadScopeProperties(scopeProvider, properties);
        var stateMessageTemplate = ReadStateProperties(state, properties);
        var renderedMessage = formatter(state, exception);

        return DiagnosticEnvelopeFactory.Create(
            eventId: ResolveEventId(eventId),
            occurredAtUtc: utcNowProvider(),
            severity: logLevel.ToString(),
            messageTemplate: stateMessageTemplate ?? messageTemplate,
            renderedMessage: renderedMessage,
            exceptionSummary: exception?.ToString(),
            correlationId: null,
            properties: properties);
    }

    private static string? ReadScopeProperties(
        IExternalScopeProvider? scopeProvider,
        IDictionary<string, string?> properties)
    {
        var collector = new ScopeCollector(properties);
        scopeProvider?.ForEachScope(ProcessScope, collector);
        return collector.Template;
    }

    private static string? ReadStateProperties<TState>(TState state, IDictionary<string, string?> properties)
    {
        if (state is IEnumerable<KeyValuePair<string, object?>> structuredState)
        {
            string? messageTemplate = null;

            foreach (var pair in structuredState)
            {
                if (pair.Key.Equals("{OriginalFormat}", StringComparison.OrdinalIgnoreCase))
                {
                    messageTemplate = pair.Value?.ToString();
                    continue;
                }

                properties[pair.Key] = pair.Value?.ToString();
            }

            return messageTemplate;
        }

        if (state is not null)
        {
            properties["state"] = state.ToString();
        }

        return null;
    }

    private static string? ResolveEventId(EventId eventId)
    {
        if (!string.IsNullOrWhiteSpace(eventId.Name))
        {
            return eventId.Name;
        }

        return eventId.Id > 0 ? eventId.Id.ToString(CultureInfo.InvariantCulture) : null;
    }

    private static void ProcessScope(object? scope, ScopeCollector collector)
    {
        if (scope is IEnumerable<KeyValuePair<string, object?>> structuredScope)
        {
            foreach (var pair in structuredScope)
            {
                if (pair.Key.Equals("{OriginalFormat}", StringComparison.OrdinalIgnoreCase))
                {
                    collector.Template ??= pair.Value?.ToString();
                    continue;
                }

                collector.Properties[pair.Key] = pair.Value?.ToString();
            }

            return;
        }

        collector.Properties[$"scope{collector.Index++}"] = scope?.ToString();
    }

    private sealed class ScopeCollector
    {
        public ScopeCollector(IDictionary<string, string?> properties)
        {
            Properties = properties;
        }

        public IDictionary<string, string?> Properties { get; }

        public int Index { get; set; }

        public string? Template { get; set; }
    }
}
