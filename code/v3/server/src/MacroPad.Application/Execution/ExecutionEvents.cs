namespace MacroPad.Application.Execution;

public interface IExecutionEventPublisher
{
    void Publish(ExecutionRecord record);
}

public interface IExecutionEventSubscriber
{
    IDisposable Subscribe(Func<ExecutionRecord, Task> handler);
}

public sealed class ExecutionEventHub : IExecutionEventPublisher, IExecutionEventSubscriber
{
    private readonly object _lock = new();
    private readonly List<Func<ExecutionRecord, Task>> _handlers = [];

    public void Publish(ExecutionRecord record)
    {
        List<Func<ExecutionRecord, Task>> targets;
        lock (_lock)
        {
            targets = [.. _handlers];
        }

        foreach (var handler in targets)
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    await handler(record);
                }
                catch
                {
                    // Ignore subscriber failures to prevent breaking publisher
                }
            });
        }
    }

    public IDisposable Subscribe(Func<ExecutionRecord, Task> handler)
    {
        lock (_lock)
        {
            _handlers.Add(handler);
        }

        return new Unsubscriber(() =>
        {
            lock (_lock)
            {
                _handlers.Remove(handler);
            }
        });
    }

    private sealed class Unsubscriber(Action unsubscribe) : IDisposable
    {
        private Action? _unsubscribe = unsubscribe;

        public void Dispose()
        {
            Interlocked.Exchange(ref _unsubscribe, null)?.Invoke();
        }
    }
}
