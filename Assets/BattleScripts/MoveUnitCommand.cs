using System;
using System.Collections.Generic;
using UnityEngine;

public class MoveUnitCommand : IBattleCommand
{
    private readonly MonoBehaviour runner;
    private readonly BattleUnit unit;
    private readonly List<GameObject> path;
    private readonly Vector2Int targetCoords;

    public MoveUnitCommand(MonoBehaviour runner, BattleUnit unit, List<GameObject> path, Vector2Int targetCoords)
    {
        this.runner = runner;
        this.unit = unit;
        this.path = path;
        this.targetCoords = targetCoords;
    }

    public void Execute(Action onComplete)
    {
        if (runner == null || unit == null)
        {
            onComplete?.Invoke();
            return;
        }

        runner.StartCoroutine(unit.MoveAlongPath(path, targetCoords, onComplete));
    }
}