using LogIntelligence.Core.Contracts;

namespace LogIntelligence.Core.Queue;

internal sealed class BoundedDiagnosticQueue<T> : IDiagnosticQueue<T>
    where T : notnull
{
    private readonly Queue<T> items = new();
    private readonly object syncRoot = new();
    private readonly QueuePolicy policy;
    private readonly SemaphoreSlim availableItems = new(0);

    public BoundedDiagnosticQueue(QueuePolicy policy)
    {
        this.policy = policy ?? throw new ArgumentNullException(nameof(policy));
        this.policy.Validate();
    }

    public int Count
    {
        get
        {
            lock (syncRoot)
            {
                return items.Count;
            }
        }
    }

    public async ValueTask<bool> EnqueueAsync(T item, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(item);

        try
        {
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                lock (syncRoot)
                {
                    if (items.Count < policy.Capacity)
                    {
                        items.Enqueue(item);
                        availableItems.Release();
                        return true;
                    }

                    if (policy.OverflowStrategy is QueueOverflowStrategy.DropNewest)
                    {
                        return false;
                    }

                    if (policy.OverflowStrategy is QueueOverflowStrategy.DropOldest)
                    {
                        items.Dequeue();
                        items.Enqueue(item);
                        return true;
                    }
                }

                await Task.Delay(policy.WaitRetryDelay, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    public async ValueTask<T?> DequeueAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await availableItems.WaitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return default;
        }

        lock (syncRoot)
        {
            return items.Count > 0 ? items.Dequeue() : default;
        }
    }
}
