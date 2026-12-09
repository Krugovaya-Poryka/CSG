using UnityEngine;

public class BattleEndedState : IBattleState
{
    private readonly BattleOutcome outcome;

    public BattleEndedState(BattleOutcome outcome)
    {
        this.outcome = outcome;
    }

    public void Enter(TurnManager manager)
    {
        if (manager == null) return;

        manager.activeUnit = null;

        if (manager.resultUI != null)
        {
            manager.resultUI.ShowResults(outcome, manager.registeredUnits, manager.playerHeroName);
        }
    }

    public void Exit(TurnManager manager)
    {
    }
}