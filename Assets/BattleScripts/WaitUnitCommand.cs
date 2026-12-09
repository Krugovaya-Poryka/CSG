using System;

public class WaitUnitCommand : IBattleCommand
{
    private readonly TurnManager turnManager;

    public WaitUnitCommand(TurnManager turnManager)
    {
        this.turnManager = turnManager;
    }

    public void Execute(Action onComplete)
    {
        if (turnManager != null)
        {
            turnManager.WaitCurrentUnit();
        }
        onComplete?.Invoke();
    }
}