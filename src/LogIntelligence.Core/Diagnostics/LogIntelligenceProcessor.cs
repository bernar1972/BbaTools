using System.Collections.Concurrent;
using System.Globalization;
using LogIntelligence.Core.Contracts;
using LogIntelligence.Core.Processing;
using LogIntelligence.Core.Queue;
using LogIntelligence.Core.Sanitization;

namespace LogIntelligence.Core.Diagnostics;

/// <summary>
/// Processes diagnostic envelopes asynchronously through sanitization, policy evaluation, analysis, and callbacks.
/// </summary>
public sealed class LogIntelligenceProcessor : IDisposable, IAsyncDisposable
{
    private const string SchemaVersion = "1.0";

    private readonly Func<DateTimeOffset> utcNowProvider;
    private readonly IDiagnosticQueue<DiagnosticEnvelope> queue;
    private readonly DiagnosticSanitizer sanitizer;
    private readonly DiagnosticProcessingGovernor governor;
    private readonly IDiagnosticInsightProvider insightProvider;
    private readonly IDiagnosticRecordSink[] sinks;
    private readonly ConcurrentQueue<DiagnosticProcessingFault> faults = new();
    private readonly CancellationTokenSource disposalCts = new();
    private readonly Task processingLoop;
    private bool disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="LogIntelligenceProcessor"/> class.
    /// </summary>
    /// <param name="options">The processing options.</param>
    /// <param name="insightProvider">The analyzer boundary implementation.</param>
    /// <param name="recordSinks">The callback sinks that receive canonical records.</param>
    /// <param name="utcNowProvider">The UTC clock used for processing metadata.</param>
    public LogIntelligenceProcessor(
        LogIntelligenceOptions? options = null,
        IDiagnosticInsightProvider? insightProvider = null,
        IEnumerable<IDiagnosticRecordSink>? recordSinks = null,
        Func<DateTimeOffset>? utcNowProvider = null)
    {
        var resolvedOptions = options ?? new LogIntelligenceOptions();
        resolvedOptions.Validate();

        this.utcNowProvider = utcNowProvider ?? (() => DateTimeOffset.UtcNow);
        queue = new BoundedDiagnosticQueue<DiagnosticEnvelope>(resolvedOptions.Queue);
        sanitizer = new DiagnosticSanitizer(resolvedOptions.Sanitization);
        governor = new DiagnosticProcessingGovernor(resolvedOptions);
        this.insightProvider = insightProvider ?? new DefaultDiagnosticInsightProvider(this.utcNowProvider);
        sinks = recordSinks?.ToArray() ?? Array.Empty<IDiagnosticRecordSink>();
        processingLoop = Task.Run(ProcessLoopAsync);
    }

    /// <summary>
    /// Gets the number of pending envelopes in the bounded queue.
    /// </summary>
    public int PendingCount => queue.Count;

    /// <summary>
    /// Enqueues a source envelope for asynchronous processing.
    /// </summary>
    /// <param name="envelope">The source envelope.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><see langword="true"/> when the envelope was accepted; otherwise <see langword="false"/>.</returns>
    public ValueTask<bool> EnqueueAsync(DiagnosticEnvelope envelope, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(envelope);
        return EnqueueCoreAsync(envelope, cancellationToken);
    }

    /// <summary>
    /// Attempts to dequeue the next recorded processing fault.
    /// </summary>
    /// <param name="fault">The fault, when available.</param>
    /// <returns><see langword="true"/> when a fault was available; otherwise <see langword="false"/>.</returns>
    public bool TryDequeueFault(out DiagnosticProcessingFault? fault)
    {
        var success = faults.TryDequeue(out var nextFault);
        fault = nextFault;
        return success;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        disposalCts.Cancel();
        _ = processingLoop.ContinueWith(
            static (_, state) => ((CancellationTokenSource)state!).Dispose(),
            disposalCts,
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        disposalCts.Cancel();
        await processingLoop.ConfigureAwait(false);
        disposalCts.Dispose();
    }

    private async ValueTask<bool> EnqueueCoreAsync(DiagnosticEnvelope envelope, CancellationToken cancellationToken)
    {
        var accepted = await queue.EnqueueAsync(envelope, cancellationToken).ConfigureAwait(false);

        if (!accepted)
        {
            faults.Enqueue(new DiagnosticProcessingFault(
                Stage: "queue",
                Message: "Envelope was dropped before processing.",
                ExceptionType: nameof(InvalidOperationException),
                OccurredAtUtc: utcNowProvider(),
                CorrelationId: envelope.CorrelationId,
                RecordId: null));
        }

        return accepted;
    }

    private async Task ProcessLoopAsync()
    {
        while (!disposalCts.IsCancellationRequested)
        {
            var envelope = await queue.DequeueAsync(disposalCts.Token).ConfigureAwait(false);

            if (envelope is null)
            {
                continue;
            }

            try
            {
                var record = await BuildRecordAsync(envelope, disposalCts.Token).ConfigureAwait(false);

                if (record is not null)
                {
                    await PublishAsync(record, disposalCts.Token).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (disposalCts.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                faults.Enqueue(new DiagnosticProcessingFault(
                    Stage: "processing",
                    Message: exception.Message,
                    ExceptionType: exception.GetType().Name,
                    OccurredAtUtc: utcNowProvider(),
                    CorrelationId: envelope.CorrelationId,
                    RecordId: null));
            }
        }
    }

    private async ValueTask<CanonicalDiagnosticRecord?> BuildRecordAsync(
        DiagnosticEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var sanitizedEnvelope = sanitizer.Sanitize(envelope);
        var now = utcNowProvider();
        var decision = governor.Evaluate(sanitizedEnvelope, now);

        if (!decision.ShouldProcess)
        {
            return null;
        }

        var analysis = await AnalyzeAsync(sanitizedEnvelope, decision.Fingerprint, cancellationToken).ConfigureAwait(false);
        var recordId = CreateRecordId(decision.Fingerprint, sanitizedEnvelope.OccurredAtUtc);
        var metadata = CreateMetadata(decision, analysis);

        return new CanonicalDiagnosticRecord(
            schemaVersion: SchemaVersion,
            recordId: recordId,
            envelope: sanitizedEnvelope,
            insight: analysis.Insight,
            processingMetadata: metadata);
    }

    private async ValueTask<AnalysisOutcome> AnalyzeAsync(
        DiagnosticEnvelope envelope,
        string fingerprint,
        CancellationToken cancellationToken)
    {
        try
        {
            var insight = await insightProvider.AnalyzeAsync(envelope, fingerprint, cancellationToken).ConfigureAwait(false);
            return new AnalysisOutcome(insight, "completed", null);
        }
        catch (Exception exception)
        {
            faults.Enqueue(new DiagnosticProcessingFault(
                Stage: "analysis",
                Message: exception.Message,
                ExceptionType: exception.GetType().Name,
                OccurredAtUtc: utcNowProvider(),
                CorrelationId: envelope.CorrelationId,
                RecordId: null));

            return new AnalysisOutcome(null, "failed", exception.GetType().Name);
        }
    }

    private static IReadOnlyDictionary<string, string?> CreateMetadata(
        DiagnosticProcessingDecision decision,
        AnalysisOutcome analysis)
    {
        return new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["analysisStatus"] = analysis.Status,
            ["analysisErrorType"] = analysis.ErrorType,
            ["fingerprint"] = decision.Fingerprint,
            ["occurrenceCount"] = decision.OccurrenceCount.ToString(CultureInfo.InvariantCulture),
            ["suppressed"] = bool.FalseString.ToLowerInvariant()
        };
    }

    private static string CreateRecordId(string fingerprint, DateTimeOffset occurredAtUtc)
    {
        return $"{fingerprint[..12]}-{occurredAtUtc.UtcDateTime.Ticks}";
    }

    private async Task PublishAsync(CanonicalDiagnosticRecord record, CancellationToken cancellationToken)
    {
        foreach (var sink in sinks)
        {
            try
            {
                await sink.OnRecordAsync(record, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                faults.Enqueue(new DiagnosticProcessingFault(
                    Stage: "dispatch",
                    Message: exception.Message,
                    ExceptionType: exception.GetType().Name,
                    OccurredAtUtc: utcNowProvider(),
                    CorrelationId: record.Envelope.CorrelationId,
                    RecordId: record.RecordId));
            }
        }
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
    }

    private readonly record struct AnalysisOutcome(
        DiagnosticInsight? Insight,
        string Status,
        string? ErrorType);
}
