using System.Collections.Concurrent;
using MacroPad.Application.Abstractions;

namespace MacroPad.Infrastructure.Execution;

public sealed class FakeExecutionSink : IExecutionSink
{
    private readonly ConcurrentQueue<InputExecutionMetadata> calls = new();

    public IReadOnlyCollection<InputExecutionMetadata> Calls => calls.ToArray();

    public Task SendAsync(InputExecutionMetadata metadata, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        calls.Enqueue(metadata);
        return Task.CompletedTask;
    }
}
