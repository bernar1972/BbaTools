namespace LogIntelligence.Core.Queue;

internal interface IDiagnosticQueue<T>
    where T : notnull
{
    int Count { get; }

    ValueTask<bool> EnqueueAsync(T item, CancellationToken cancellationToken = default);

    ValueTask<T?> DequeueAsync(CancellationToken cancellationToken = default);
}
