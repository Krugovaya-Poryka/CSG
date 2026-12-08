using UnityEngine;

public class PlayerTurnState : IBattleState
{
    public void Enter(TurnManager manager)
    {
        if (manager == null || manager.activeUnit == null) return;

        if (BattleLogUI.Instance != null)
        {
            BattleLogUI.Instance.LogTurn(manager.activeUnit);
        }
    }

    public void Exit(TurnManager manager)
    {
    }
}