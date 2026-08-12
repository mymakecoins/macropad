using MacroPad.Domain.Execution;

namespace MacroPad.Domain.Tests;

public sealed class ExecutionStateTests
{
    [Theory]
    [InlineData(ExecutionState.Pending, ExecutionState.Running)]
    [InlineData(ExecutionState.Pending, ExecutionState.Cancelled)]
    [InlineData(ExecutionState.Running, ExecutionState.Completed)]
    [InlineData(ExecutionState.Running, ExecutionState.Failed)]
    [InlineData(ExecutionState.Running, ExecutionState.Cancelled)]
    public void TryTransitionTo_allows_a_valid_transition(ExecutionState current, ExecutionState next)
    {
        var machine = new ExecutionStateMachine(current);

        var transitioned = machine.TryTransitionTo(next);

        Assert.True(transitioned);
        Assert.Equal(next, machine.CurrentState);
    }

    [Theory]
    [InlineData(ExecutionState.Pending, ExecutionState.Completed)]
    [InlineData(ExecutionState.Pending, ExecutionState.Failed)]
    [InlineData(ExecutionState.Running, ExecutionState.Pending)]
    [InlineData(ExecutionState.Running, ExecutionState.Running)]
    public void TryTransitionTo_rejects_an_invalid_transition_without_changing_the_current_state(ExecutionState current, ExecutionState next)
    {
        var machine = new ExecutionStateMachine(current);

        var transitioned = machine.TryTransitionTo(next);

        Assert.False(transitioned);
        Assert.Equal(current, machine.CurrentState);
    }

    [Theory]
    [InlineData(ExecutionState.Completed)]
    [InlineData(ExecutionState.Failed)]
    [InlineData(ExecutionState.Cancelled)]
    public void TryTransitionTo_preserves_a_terminal_state(ExecutionState terminalState)
    {
        var machine = new ExecutionStateMachine(terminalState);

        var transitioned = machine.TryTransitionTo(ExecutionState.Running);

        Assert.False(transitioned);
        Assert.Equal(terminalState, machine.CurrentState);
    }
}
