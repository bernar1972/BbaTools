using LogIntelligence.Core.Diagnostics;
using LogIntelligence.Testing;
using Serilog;
using Xunit;

namespace LogIntelligence.Serilog.Tests;

public sealed class SerilogIntegrationTests
{
    [Fact]
    public async Task SerilogSink_WhenErrorLogged_EmitsCanonicalRecord()
    {
        var clock = new DateTimeOffset(2026, 5, 29, 18, 10, 0, TimeSpan.Zero);
        var sink = new RecordingDiagnosticRecordSink();
        using var processor = new LogIntelligenceProcessor(recordSinks: [sink], utcNowProvider: () => clock);
        using var logger = new LoggerConfiguration()
            .Enrich.WithProperty("EventId", "OrderFailed")
            .Enrich.WithProperty("CorrelationId", "corr-300")
            .Enrich.WithProperty("sourceContext", "Payments.Worker")
            .WriteTo.LogIntelligence(processor, utcNowProvider: () => clock)
            .CreateLogger();

        logger.Error(new InvalidOperationException("Bearer abc123"), "Payment failed for {OrderId}", 77);

        var record = await sink.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal("OrderFailed", record.Envelope.EventId);
        Assert.Equal(clock, record.Envelope.OccurredAtUtc);
        Assert.Equal("Error", record.Envelope.Severity);
        Assert.Equal("corr-300", record.Envelope.CorrelationId);
        Assert.Equal("77", record.Envelope.SanitizedProperties["OrderId"]);
        Assert.Equal("Payments.Worker", record.Envelope.SanitizedProperties["sourceContext"]);
        Assert.DoesNotContain("abc123", record.Envelope.ExceptionSummary, StringComparison.Ordinal);
        Assert.Equal("completed", record.ProcessingMetadata["analysisStatus"]);
    }

    [Fact]
    public async Task SerilogSink_WhenAnalyzerFails_RemainsFailOpenAndRecordsFault()
    {
        var sink = new RecordingDiagnosticRecordSink();
        using var processor = new LogIntelligenceProcessor(
            insightProvider: new ThrowingInsightProvider(),
            recordSinks: [sink]);
        using var logger = new LoggerConfiguration()
            .Enrich.WithProperty("EventId", "ProviderFailure")
            .Enrich.WithProperty("CorrelationId", "corr-301")
            .WriteTo.LogIntelligence(processor)
            .CreateLogger();

        logger.Error(new InvalidOperationException("secret=abc"), "Provider failed for {OrderId}", 88);

        var record = await sink.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Null(record.Insight);
        Assert.Equal("failed", record.ProcessingMetadata["analysisStatus"]);
        Assert.True(processor.TryDequeueFault(out var fault));
        Assert.NotNull(fault);
        Assert.Equal("analysis", fault!.Stage);
    }
}
