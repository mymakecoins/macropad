using System.Threading.Channels;
using MacroPad.Application.Abstractions;
using MacroPad.Application.Execution;

namespace MacroPad.Infrastructure.Execution;

public sealed class BoundedSerialExecutionQueue : IExecutionQueue, IAsyncEnumerable<ExecutionJob>, IDisposable
{
    private readonly Channel<ExecutionJob> channel;

    public int Capacity { get; }
    public int Count => channel.Reader.Count;
    public bool IsFull => Count >= Capacity;

    public BoundedSerialExecutionQueue(int capacity = 100)
    {
        if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
        Capacity = capacity;
        channel = Channel.CreateBounded<ExecutionJob>(new BoundedChannelOptions(capacity)
        {
            SingleReader = true,
            SingleWriter = false,
            FullMode = BoundedChannelFullMode.Wait
        });
    }

    public ValueTask<bool> EnqueueAsync(ExecutionJob job, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return ValueTask.FromResult(channel.Writer.TryWrite(job));
    }

    public IAsyncEnumerator<ExecutionJob> GetAsyncEnumerator(CancellationToken cancellationToken = default) =>
        channel.Reader.ReadAllAsync(cancellationToken).GetAsyncEnumerator(cancellationToken);

    public void Dispose() => channel.Writer.TryComplete();
}
