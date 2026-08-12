namespace MacroPad.Domain.Execution;

public enum ExecutionState
{
    Pending,
    Running,
    Completed,
    Failed,
    Cancelled
}

public sealed class ExecutionStateMachine
{
    public ExecutionStateMachine(ExecutionState currentState = ExecutionState.Pending)
    {
        CurrentState = currentState;
    }

    public ExecutionState CurrentState { get; private set; }

    public bool TryTransitionTo(ExecutionState nextState)
    {
        if (!IsValidTransition(CurrentState, nextState))
        {
            return false;
        }

        CurrentState = nextState;
        return true;
    }

    private static bool IsValidTransition(ExecutionState currentState, ExecutionState nextState)
    {
        return currentState switch
        {
            ExecutionState.Pending => nextState is ExecutionState.Running or ExecutionState.Cancelled,
            ExecutionState.Running => nextState is ExecutionState.Completed or ExecutionState.Failed or ExecutionState.Cancelled,
            _ => false
        };
    }
}
