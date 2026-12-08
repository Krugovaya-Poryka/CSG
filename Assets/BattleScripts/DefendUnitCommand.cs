using System;

public class DefendUnitCommand : IBattleCommand
{
    private readonly TurnManager turnManager;

    public DefendUnitCommand(TurnManager turnManager)
    {
        this.turnManager = turnManager;
    }

    public void Execute(Action onComplete)
    {
        if (turnManager != null && turnManager.activeUnit != null)
        {
            turnManager.activeUnit.ApplyDefenseBuff();
        }

        onComplete?.Invoke();
    }
}