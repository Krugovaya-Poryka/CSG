using System;

public class SurrenderCommand : IBattleCommand
{
    private readonly TurnManager turnManager;

    public SurrenderCommand(TurnManager turnManager)
    {
        this.turnManager = turnManager;
    }

    public void Execute(Action onComplete)
    {
        if (turnManager != null)
        {
            turnManager.Surrender();
        }
        onComplete?.Invoke();
    }
}