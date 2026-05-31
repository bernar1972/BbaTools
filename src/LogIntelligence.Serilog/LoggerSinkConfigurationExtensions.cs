using LogIntelligence.Core.Diagnostics;
using Serilog;
using Serilog.Configuration;
using Serilog.Events;

namespace LogIntelligence.Serilog;

/// <summary>
/// Provides Serilog sink registration helpers for log intelligence.
/// </summary>
public static class LoggerSinkConfigurationExtensions
{
    /// <summary>
    /// Registers the log intelligence sink.
    /// </summary>
    /// <param name="sinkConfiguration">The Serilog sink configuration.</param>
    /// <param name="processor">The shared diagnostic processor.</param>
    /// <param name="restrictedToMinimumLevel">The minimum event level captured by the sink.</param>
    /// <param name="formatProvider">The value format provider.</param>
    /// <param name="utcNowProvider">The UTC clock used for capture timestamps.</param>
    /// <returns>The logger configuration.</returns>
    public static LoggerConfiguration LogIntelligence(
        this LoggerSinkConfiguration sinkConfiguration,
        LogIntelligenceProcessor processor,
        LogEventLevel restrictedToMinimumLevel = LevelAlias.Minimum,
        IFormatProvider? formatProvider = null,
        Func<DateTimeOffset>? utcNowProvider = null)
    {
        ArgumentNullException.ThrowIfNull(sinkConfiguration);
        ArgumentNullException.ThrowIfNull(processor);

        return sinkConfiguration.Sink(
            new LogIntelligenceSink(processor, formatProvider, utcNowProvider),
            restrictedToMinimumLevel);
    }
}
