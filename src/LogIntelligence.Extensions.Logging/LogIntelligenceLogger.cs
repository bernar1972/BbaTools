using LogIntelligence.Core.Diagnostics;
using Microsoft.Extensions.Logging;

namespace LogIntelligence.Extensions.Logging;

internal sealed class LogIntelligenceLogger : Microsoft.Extensions.Logging.ILogger
{
    private readonly string categoryName;
    private readonly LogIntelligenceProcessor processor;
    private readonly Func<IExternalScopeProvider?> scopeProviderAccessor;
    private readonly Func<DateTimeOffset> utcNowProvider;

    public LogIntelligenceLogger(
        string categoryName,
        LogIntelligenceProcessor processor,
        Func<IExternalScopeProvider?> scopeProviderAccessor,
        Func<DateTimeOffset> utcNowProvider)
    {
        this.categoryName = string.IsNullOrWhiteSpace(categoryName) ? "UnknownCategory" : categoryName;
        this.processor = processor ?? throw new ArgumentNullException(nameof(processor));
        this.scopeProviderAccessor = scopeProviderAccessor ?? throw new ArgumentNullException(nameof(scopeProviderAccessor));
        this.utcNowProvider = utcNowProvider ?? throw new ArgumentNullException(nameof(utcNowProvider));
    }

    public IDisposable BeginScope<TState>(TState state)
        where TState : notnull
    {
        return scopeProviderAccessor()?.Push(state) ?? NullScope.Instance;
    }

    public bool IsEnabled(LogLevel logLevel)
    {
        return logLevel != LogLevel.None;
    }

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(logLevel))
        {
            return;
        }

        ArgumentNullException.ThrowIfNull(formatter);

        var envelope = MicrosoftLoggerEnvelopeFactory.Create(
            categoryName,
            logLevel,
            eventId,
            state,
            exception,
            formatter,
            scopeProviderAccessor(),
            utcNowProvider);

        var enqueueTask = processor.EnqueueAsync(envelope);

        if (!enqueueTask.IsCompletedSuccessfully)
        {
            _ = AwaitEnqueueAsync(enqueueTask);
        }
    }

    private static async Task AwaitEnqueueAsync(ValueTask<bool> enqueueTask)
    {
        await enqueueTask.ConfigureAwait(false);
    }

    private sealed class NullScope : IDisposable
    {
        public static NullScope Instance { get; } = new();

        public void Dispose()
        {
        }
    }
}
