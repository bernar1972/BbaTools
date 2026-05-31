using LogIntelligence.Core.Diagnostics;
using Microsoft.Extensions.Logging;

namespace LogIntelligence.Extensions.Logging;

/// <summary>
/// Provides registration helpers for the log intelligence logger provider.
/// </summary>
public static class LoggingBuilderExtensions
{
    /// <summary>
    /// Adds the log intelligence provider to the logging pipeline.
    /// </summary>
    /// <param name="builder">The logging builder.</param>
    /// <param name="processor">The shared diagnostic processor.</param>
    /// <param name="utcNowProvider">The UTC clock for log capture timestamps.</param>
    /// <returns>The logging builder.</returns>
    public static ILoggingBuilder AddLogIntelligence(
        this ILoggingBuilder builder,
        LogIntelligenceProcessor processor,
        Func<DateTimeOffset>? utcNowProvider = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(processor);

        _ = builder.AddProvider(new LogIntelligenceLoggerProvider(processor, utcNowProvider));
        return builder;
    }
}
