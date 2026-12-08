using System;
using System.Collections.Generic;
using UnityEngine;

public class AttackUnitCommand : IBattleCommand
{
    private readonly MonoBehaviour runner;
    private readonly BattleUnit attacker;
    private readonly BattleUnit target;
    private readonly List<GameObject> movePath;
    private readonly Vector2Int? moveTargetCoords;

    public AttackUnitCommand(
        MonoBehaviour runner,
        BattleUnit attacker,
        BattleUnit target,
        List<GameObject> movePath = null,
        Vector2Int? moveTargetCoords = null)
    {
        this.runner = runner;
        this.attacker = attacker;
        this.target = target;
        this.movePath = movePath;
        this.moveTargetCoords = moveTargetCoords;
    }

    public void Execute(Action onComplete)
    {
        if (runner == null || attacker == null || target == null)
        {
            onComplete?.Invoke();
            return;
        }

        if (movePath != null && moveTargetCoords.HasValue && movePath.Count > 0)
        {
            runner.StartCoroutine(attacker.MoveAlongPath(movePath, moveTargetCoords.Value, () =>
            {
                attacker.PerformAttack(target, onComplete);
            }));
        }
        else
        {
            attacker.PerformAttack(target, onComplete);
        }
    }
}