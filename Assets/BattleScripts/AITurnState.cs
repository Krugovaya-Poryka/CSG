using UnityEngine;

public class AITurnState : IBattleState
{
    public void Enter(TurnManager manager)
    {
        if (manager == null || manager.activeUnit == null) return;

        if (BattleLogUI.Instance != null)
        {
            BattleLogUI.Instance.LogTurn(manager.activeUnit);
        }

        AIUnit aiLogic = manager.activeUnit.GetComponent<AIUnit>();
        if (aiLogic != null && aiLogic.IsAlive())
        {
            aiLogic.MakeAutonomousDecision(manager.allUnits, () =>
            {
                manager.ScheduleEndTurn(0.5f);
            });
        }
        else
        {
            manager.EndTurn();
        }
    }

    public void Exit(TurnManager manager)
    {
        manager.CancelInvoke(nameof(TurnManager.EndTurn));
    }
}