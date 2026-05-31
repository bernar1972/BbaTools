using LogIntelligence.Core.Diagnostics;
using Serilog.Core;
using Serilog.Events;

namespace LogIntelligence.Serilog;

/// <summary>
/// Captures Serilog events and forwards them to the canonical diagnostic processor.
/// </summary>
public sealed class LogIntelligenceSink : ILogEventSink
{
    private readonly LogIntelligenceProcessor processor;
    private readonly IFormatProvider? formatProvider;
    private readonly Func<DateTimeOffset> utcNowProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="LogIntelligenceSink"/> class.
    /// </summary>
    /// <param name="processor">The shared diagnostic processor.</param>
    /// <param name="formatProvider">The format provider used for rendering values.</param>
    /// <param name="utcNowProvider">The UTC clock used for capture timestamps.</param>
    public LogIntelligenceSink(
        LogIntelligenceProcessor processor,
        IFormatProvider? formatProvider = null,
        Func<DateTimeOffset>? utcNowProvider = null)
    {
        this.processor = processor ?? throw new ArgumentNullException(nameof(processor));
        this.formatProvider = formatProvider;
        this.utcNowProvider = utcNowProvider ?? (() => DateTimeOffset.UtcNow);
    }

    /// <inheritdoc />
    public void Emit(LogEvent logEvent)
    {
        ArgumentNullException.ThrowIfNull(logEvent);

        var envelope = SerilogEnvelopeFactory.Create(logEvent, formatProvider, utcNowProvider);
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
}
