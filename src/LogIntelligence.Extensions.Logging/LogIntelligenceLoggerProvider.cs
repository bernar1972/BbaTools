using LogIntelligence.Core.Diagnostics;
using Microsoft.Extensions.Logging;

namespace LogIntelligence.Extensions.Logging;

/// <summary>
/// Captures Microsoft.Extensions.Logging events and forwards them to the canonical diagnostic processor.
/// </summary>
public sealed class LogIntelligenceLoggerProvider : ILoggerProvider, ISupportExternalScope
{
    private readonly LogIntelligenceProcessor processor;
    private readonly Func<DateTimeOffset> utcNowProvider;
    private IExternalScopeProvider? externalScopeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="LogIntelligenceLoggerProvider"/> class.
    /// </summary>
    /// <param name="processor">The shared diagnostic processor.</param>
    /// <param name="utcNowProvider">The UTC clock for log capture timestamps.</param>
    public LogIntelligenceLoggerProvider(
        LogIntelligenceProcessor processor,
        Func<DateTimeOffset>? utcNowProvider = null)
    {
        this.processor = processor ?? throw new ArgumentNullException(nameof(processor));
        this.utcNowProvider = utcNowProvider ?? (() => DateTimeOffset.UtcNow);
    }

    /// <inheritdoc />
    public Microsoft.Extensions.Logging.ILogger CreateLogger(string categoryName)
    {
        return new LogIntelligenceLogger(
            categoryName,
            processor,
            () => externalScopeProvider,
            utcNowProvider);
    }

    /// <inheritdoc />
    public void Dispose()
    {
    }

    /// <inheritdoc />
    public void SetScopeProvider(IExternalScopeProvider scopeProvider)
    {
        externalScopeProvider = scopeProvider ?? throw new ArgumentNullException(nameof(scopeProvider));
    }
}
