using System.Text.Json;
using LogIntelligence.Core.Contracts;
using LogIntelligence.Core.Export;
using LogIntelligence.Core.Processing;
using LogIntelligence.Core.Queue;
using LogIntelligence.Core.Sanitization;
using Xunit;

namespace LogIntelligence.Core.Tests;

public sealed class CoreContractsTests
{
    [Fact]
    public void DiagnosticEnvelope_Constructor_WhenGivenCanonicalValues_PreservesPayload()
    {
        var occurredAtUtc = new DateTimeOffset(2026, 5, 28, 12, 30, 0, TimeSpan.Zero);
        var properties = new Dictionary<string, string?>
        {
            ["operation"] = "sync",
            ["region"] = "eu-west"
        };

        var envelope = new DiagnosticEnvelope(
            eventId: "APP-1001",
            occurredAtUtc: occurredAtUtc,
            severity: "Error",
            messageTemplate: "Order processing failed for {OrderId}",
            exceptionSummary: "InvalidOperationException: operation failed.",
            correlationId: "corr-123",
            sanitizedProperties: properties);

        Assert.Equal("APP-1001", envelope.EventId);
        Assert.Equal(occurredAtUtc, envelope.OccurredAtUtc);
        Assert.Equal("Error", envelope.Severity);
        Assert.Equal("corr-123", envelope.CorrelationId);
        Assert.Equal("eu-west", envelope.SanitizedProperties["region"]);
    }

    [Fact]
    public void DiagnosticInsight_Constructor_WhenGivenCanonicalValues_PreservesPayload()
    {
        var analyzedAtUtc = new DateTimeOffset(2026, 5, 28, 12, 35, 0, TimeSpan.Zero);

        var insight = new DiagnosticInsight(
            summary: "Downstream dependency timed out.",
            probableCause: "The remote API exceeded its latency budget.",
            suggestedFix: "Review dependency health and retry configuration.",
            confidence: 0.87d,
            fingerprint: "fp-123",
            provider: "internal-openai-boundary",
            analyzedAtUtc: analyzedAtUtc);

        Assert.Equal("Downstream dependency timed out.", insight.Summary);
        Assert.Equal("The remote API exceeded its latency budget.", insight.ProbableCause);
        Assert.Equal("Review dependency health and retry configuration.", insight.SuggestedFix);
        Assert.Equal(0.87d, insight.Confidence);
        Assert.Equal("fp-123", insight.Fingerprint);
        Assert.Equal("internal-openai-boundary", insight.Provider);
        Assert.Equal(analyzedAtUtc, insight.AnalyzedAtUtc);
    }

    [Fact]
    public void DiagnosticSanitizer_Sanitize_WhenSensitiveValuesPresent_RedactsUnsafeContent()
    {
        var sanitizer = new DiagnosticSanitizer(new SanitizationPolicy());
        var envelope = new DiagnosticEnvelope(
            eventId: "SEC-7",
            occurredAtUtc: DateTimeOffset.UtcNow,
            severity: "Error",
            messageTemplate: "User jane.doe@contoso.com failed with Password=hunter2 and Bearer abc123",
            exceptionSummary: "Authorization header was Bearer xyz789",
            correlationId: "corr-789",
            sanitizedProperties: new Dictionary<string, string?>
            {
                ["password"] = "hunter2",
                ["apiKey"] = "abc123",
                ["email"] = "jane.doe@contoso.com",
                ["traceId"] = "trace-1"
            });

        var sanitized = sanitizer.Sanitize(envelope);

        Assert.DoesNotContain("hunter2", sanitized.MessageTemplate, StringComparison.Ordinal);
        Assert.DoesNotContain("abc123", sanitized.ExceptionSummary, StringComparison.Ordinal);
        Assert.Equal("[REDACTED]", sanitized.SanitizedProperties["password"]);
        Assert.Equal("[REDACTED]", sanitized.SanitizedProperties["apiKey"]);
        Assert.Equal("[REDACTED_EMAIL]", sanitized.SanitizedProperties["email"]);
        Assert.Equal("trace-1", sanitized.SanitizedProperties["traceId"]);
    }

    [Fact]
    public async Task NdjsonDiagnosticRecordWriter_WriteRecordAsync_WhenRecordProvided_WritesSingleLineJson()
    {
        var record = new CanonicalDiagnosticRecord(
            schemaVersion: "1.0",
            recordId: "rec-001",
            envelope: new DiagnosticEnvelope(
                eventId: "APP-1001",
                occurredAtUtc: new DateTimeOffset(2026, 5, 28, 12, 30, 0, TimeSpan.Zero),
                severity: "Error",
                messageTemplate: "Order processing failed for {OrderId}",
                exceptionSummary: "InvalidOperationException",
                correlationId: "corr-123",
                sanitizedProperties: new Dictionary<string, string?> { ["region"] = "eu-west" }),
            insight: new DiagnosticInsight(
                summary: "Downstream dependency timed out.",
                probableCause: "The remote API exceeded its latency budget.",
                suggestedFix: "Review retry policy.",
                confidence: 0.77d,
                fingerprint: "fp-123",
                provider: "internal-openai-boundary",
                analyzedAtUtc: new DateTimeOffset(2026, 5, 28, 12, 35, 0, TimeSpan.Zero)),
            processingMetadata: new Dictionary<string, string?> { ["suppressed"] = "false" });

        var writer = new NdjsonDiagnosticRecordWriter();
        using var textWriter = new StringWriter();

        await writer.WriteRecordAsync(textWriter, record, CancellationToken.None);

        var serialized = textWriter.ToString();
        var lines = serialized.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        Assert.Single(lines);

        using var document = JsonDocument.Parse(lines[0]);
        Assert.Equal("1.0", document.RootElement.GetProperty("schemaVersion").GetString());
        Assert.Equal("rec-001", document.RootElement.GetProperty("recordId").GetString());
        Assert.Equal("APP-1001", document.RootElement.GetProperty("envelope").GetProperty("eventId").GetString());
        Assert.Equal("fp-123", document.RootElement.GetProperty("insight").GetProperty("fingerprint").GetString());
    }

    [Fact]
    public async Task BoundedDiagnosticQueue_EnqueueAsync_WhenQueueIsFullAndDropNewest_ReturnsFalse()
    {
        var queue = new BoundedDiagnosticQueue<string>(new QueuePolicy
        {
            Capacity = 1,
            OverflowStrategy = QueueOverflowStrategy.DropNewest
        });

        var firstAccepted = await queue.EnqueueAsync("first");
        var secondAccepted = await queue.EnqueueAsync("second");
        var dequeued = await queue.DequeueAsync(CancellationToken.None);

        Assert.True(firstAccepted);
        Assert.False(secondAccepted);
        Assert.Equal("first", dequeued);
    }

    [Fact]
    public void DiagnosticProcessingGovernor_Evaluate_WhenDuplicateDetected_SuppressesRepeatedEnvelope()
    {
        var options = new LogIntelligenceOptions
        {
            Deduplication = new DeduplicationPolicy
            {
                Enabled = true,
                Window = TimeSpan.FromMinutes(5)
            },
            Sampling = new SamplingPolicy
            {
                Enabled = false
            },
            RateLimiting = new RateLimitingPolicy
            {
                Enabled = false
            }
        };

        var governor = new DiagnosticProcessingGovernor(options);
        var envelope = new DiagnosticEnvelope(
            eventId: "APP-1001",
            occurredAtUtc: DateTimeOffset.UtcNow,
            severity: "Error",
            messageTemplate: "Order processing failed for {OrderId}",
            exceptionSummary: "InvalidOperationException",
            correlationId: "corr-123",
            sanitizedProperties: new Dictionary<string, string?>());

        var firstDecision = governor.Evaluate(envelope, new DateTimeOffset(2026, 5, 28, 12, 0, 0, TimeSpan.Zero));
        var secondDecision = governor.Evaluate(envelope, new DateTimeOffset(2026, 5, 28, 12, 1, 0, TimeSpan.Zero));

        Assert.True(firstDecision.ShouldProcess);
        Assert.False(secondDecision.ShouldProcess);
        Assert.Equal("duplicate", secondDecision.SuppressionReason);
    }
}
