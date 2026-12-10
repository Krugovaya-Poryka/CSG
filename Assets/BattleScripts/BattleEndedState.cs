using UnityEngine;

public class BattleEndedState : IBattleState
{
    private readonly BattleOutcome outcome;


    public BattleEndedState(
        BattleOutcome outcome)
    {
        this.outcome = outcome;
    }


    public void Enter(
        TurnManager manager)
    {
        if (manager == null)
            return;

        manager.activeUnit = null;


        if (manager.registeredUnits != null)
        {
            foreach (
                BattleUnit unit
                in manager.registeredUnits)
            {
                if (unit == null)
                    continue;

                BattleArmyBinding binding =
                    unit.GetComponent<
                        BattleArmyBinding>();

                if (binding != null)
                {
                    binding.SaveResult(
                        unit
                    );
                }
            }
        }


        BattleSession.FinishBattle(
            outcome
        );


        if (manager.resultUI != null)
        {
            manager.resultUI.ShowResults(
                outcome,
                manager.registeredUnits,
                manager.playerHeroName
            );
        }
    }


    public void Exit(
        TurnManager manager)
    {
    }
}