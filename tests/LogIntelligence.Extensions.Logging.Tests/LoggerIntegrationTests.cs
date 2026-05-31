using LogIntelligence.Core.Contracts;
using LogIntelligence.Core.Diagnostics;
using LogIntelligence.Serilog;
using LogIntelligence.Testing;
using Microsoft.Extensions.Logging;
using Serilog;
using Xunit;

namespace LogIntelligence.Extensions.Logging.Tests;

public sealed class LoggerIntegrationTests
{
    [Fact]
    public async Task LoggerFactory_WhenErrorLogged_EmitsCanonicalRecord()
    {
        var clock = new DateTimeOffset(2026, 5, 29, 18, 0, 0, TimeSpan.Zero);
        var sink = new RecordingDiagnosticRecordSink();
        using var processor = new LogIntelligenceProcessor(recordSinks: [sink], utcNowProvider: () => clock);
        using var loggerFactory = LoggerFactory.Create(builder => builder.AddLogIntelligence(processor, () => clock));
        var logger = loggerFactory.CreateLogger("Orders.Worker");

        using (logger.BeginScope(new Dictionary<string, object?> { ["CorrelationId"] = "corr-100" }))
        {
            logger.LogError(
                new EventId(7, "OrderFailed"),
                new InvalidOperationException("Payment token=abc"),
                "Order failed for {OrderId}",
                123);
        }

        var record = await sink.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal("OrderFailed", record.Envelope.EventId);
        Assert.Equal(clock, record.Envelope.OccurredAtUtc);
        Assert.Equal("Error", record.Envelope.Severity);
        Assert.Equal("corr-100", record.Envelope.CorrelationId);
        Assert.Equal("123", record.Envelope.SanitizedProperties["OrderId"]);
        Assert.Equal("Orders.Worker", record.Envelope.SanitizedProperties["sourceContext"]);
        Assert.DoesNotContain("token=abc", record.Envelope.ExceptionSummary, StringComparison.Ordinal);
        Assert.Equal("completed", record.ProcessingMetadata["analysisStatus"]);
    }

    [Fact]
    public async Task LoggerFactory_WhenAnalyzerFails_RemainsFailOpenAndRecordsFault()
    {
        var sink = new RecordingDiagnosticRecordSink();
        using var processor = new LogIntelligenceProcessor(
            insightProvider: new ThrowingInsightProvider(),
            recordSinks: [sink]);
        using var loggerFactory = LoggerFactory.Create(builder => builder.AddLogIntelligence(processor));
        var logger = loggerFactory.CreateLogger("Orders.Worker");

        logger.LogError(
            new EventId(0, "ProviderFailure"),
            new InvalidOperationException("secret=abc"),
            "Provider failed for {OrderId}",
            999);

        var record = await sink.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Null(record.Insight);
        Assert.Equal("failed", record.ProcessingMetadata["analysisStatus"]);
        Assert.Equal("InvalidOperationException", record.ProcessingMetadata["analysisErrorType"]);
        Assert.True(processor.TryDequeueFault(out var fault));
        Assert.NotNull(fault);
        Assert.Equal("analysis", fault!.Stage);
    }

    [Fact]
    public async Task MicrosoftLoggerAndSerilog_WhenGivenEquivalentEvents_EmitEquivalentCanonicalPayloads()
    {
        var clock = new DateTimeOffset(2026, 5, 29, 18, 5, 0, TimeSpan.Zero);
        var loggerSink = new RecordingDiagnosticRecordSink();
        var serilogSink = new RecordingDiagnosticRecordSink();
        using var loggerProcessor = new LogIntelligenceProcessor(recordSinks: [loggerSink], utcNowProvider: () => clock);
        using var serilogProcessor = new LogIntelligenceProcessor(recordSinks: [serilogSink], utcNowProvider: () => clock);
        using var loggerFactory = LoggerFactory.Create(builder => builder.AddLogIntelligence(loggerProcessor, () => clock));
        var logger = loggerFactory.CreateLogger("Orders.Worker");

        using (logger.BeginScope(new Dictionary<string, object?> { ["CorrelationId"] = "corr-200" }))
        {
            logger.LogError(
                new EventId(0, "OrderFailed"),
                new InvalidOperationException("Payment token=abc"),
                "Order failed for {OrderId}",
                321);
        }

        using var serilogLogger = new LoggerConfiguration()
            .Enrich.WithProperty("EventId", "OrderFailed")
            .Enrich.WithProperty("CorrelationId", "corr-200")
            .Enrich.WithProperty("sourceContext", "Orders.Worker")
            .WriteTo.LogIntelligence(serilogProcessor, utcNowProvider: () => clock)
            .CreateLogger();

        serilogLogger.Error(new InvalidOperationException("Payment token=abc"), "Order failed for {OrderId}", 321);

        var microsoftRecord = await loggerSink.WaitAsync(TimeSpan.FromSeconds(5));
        var serilogRecord = await serilogSink.WaitAsync(TimeSpan.FromSeconds(5));

        AssertEquivalentRecords(microsoftRecord, serilogRecord);
    }

    private static void AssertEquivalentRecords(CanonicalDiagnosticRecord expected, CanonicalDiagnosticRecord actual)
    {
        Assert.Equal(expected.RecordId, actual.RecordId);
        Assert.Equal(expected.Envelope.EventId, actual.Envelope.EventId);
        Assert.Equal(expected.Envelope.OccurredAtUtc, actual.Envelope.OccurredAtUtc);
        Assert.Equal(expected.Envelope.Severity, actual.Envelope.Severity);
        Assert.Equal(expected.Envelope.MessageTemplate, actual.Envelope.MessageTemplate);
        Assert.Equal(expected.Envelope.ExceptionSummary, actual.Envelope.ExceptionSummary);
        Assert.Equal(expected.Envelope.CorrelationId, actual.Envelope.CorrelationId);
        Assert.Equal(expected.Envelope.SanitizedProperties, actual.Envelope.SanitizedProperties);
        Assert.Equal(expected.Insight, actual.Insight);
        Assert.Equal(expected.ProcessingMetadata, actual.ProcessingMetadata);
    }
}
