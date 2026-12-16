using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class TurnManager : MonoBehaviour
{
    public List<BattleUnit> allUnits = new List<BattleUnit>();
    public List<BattleUnit> registeredUnits = new List<BattleUnit>();
    public BattleUnit activeUnit;
    private int currentUnitIndex = 0;

    public BattleResultUI resultUI;
    public string playerHeroName;

    private bool isSurrendered = false;
    public BattleInputHandler inputHandler;

    private IBattleState currentState;
    public IBattleState CurrentState => currentState;

    public void SetState(IBattleState newState)
    {
        string from = currentState != null ? currentState.GetType().Name : "none";
        string to = newState != null ? newState.GetType().Name : "none";
        Debug.Log($"[State] {from} -> {to}");

        if (currentState != null)
        {
            currentState.Exit(this);
        }

        currentState = newState;

        if (currentState != null)
        {
            currentState.Enter(this);
        }
    }

    public void ScheduleEndTurn(float delay)
    {
        CancelInvoke(nameof(EndTurn));
        Invoke(nameof(EndTurn), delay);
    }

    public void StartBattle()
    {
        registeredUnits = new List<BattleUnit>(allUnits);
        SortUnitsBySpeed();
        currentUnitIndex = 0;
        isSurrendered = false;
        StartTurn();
    }

    public void StartTurn()
    {
        // Бій уже закінчено (перемога, поразка або здача): нові ходи не починаємо
        if (currentState is BattleEndedState) return;

        if (CheckBattleEnd()) return;

        if (currentUnitIndex >= allUnits.Count)
        {
            allUnits.RemoveAll(u => u == null || u.stackSize <= 0);

            if (CheckBattleEnd()) return;

            currentUnitIndex = 0;
            SortUnitsBySpeed();

            foreach (var u in allUnits)
            {
                if (u != null) u.ResetRoundData();
            }
        }

        if (allUnits[currentUnitIndex] == null || allUnits[currentUnitIndex].stackSize <= 0)
        {
            EndTurn();
            return;
        }

        activeUnit = allUnits[currentUnitIndex];

        if (inputHandler == null)
            inputHandler = FindAnyObjectByType<BattleInputHandler>();

        if (activeUnit.teamId == 1)
        {
            SetState(new AITurnState());
        }
        else
        {
            SetState(new PlayerTurnState());
            if (inputHandler != null)
            {
                inputHandler.ForceRefreshTurnHighlight();
            }
        }
    }

    public void EndTurn()
    {
        currentUnitIndex++;
        StartTurn();
    }

    private void SortUnitsBySpeed()
    {
        allUnits = allUnits.OrderByDescending(u => u.data.speed).ToList();
    }

    private bool CheckBattleEnd()
    {
        int team0Count = allUnits.Count(u => u != null && u.teamId == 0 && u.stackSize > 0);
        int team1Count = allUnits.Count(u => u != null && u.teamId == 1 && u.stackSize > 0);

        if (isSurrendered || team0Count == 0 || team1Count == 0)
        {
            BattleOutcome outcome = isSurrendered
                ? BattleOutcome.Surrender
                : (team1Count == 0 ? BattleOutcome.Victory : BattleOutcome.Defeat);

            SetState(new BattleEndedState(outcome));
            return true;
        }

        return false;
    }

    public void Surrender()
    {
        if (activeUnit == null) return;

        isSurrendered = true;

        foreach (var unit in allUnits)
        {
            if (unit != null && unit.teamId == 0)
            {
                unit.stackSize = 0;
                unit.UpdateStackText();
            }
        }

        CheckBattleEnd();
    }

    public void WaitCurrentUnit()
    {
        if (activeUnit == null || activeUnit.hasWaited) return;

        activeUnit.hasWaited = true;

        allUnits.RemoveAt(currentUnitIndex);
        allUnits.Add(activeUnit);

        StartTurn();
    }

    public void RestoreActiveUnit(BattleUnit targetActiveUnit)
    {
        // Зупиняємо все, що відбувалося до завантаження: рух, атаки, хід ШІ, запланований EndTurn
        CancelInvoke(nameof(EndTurn));
        isSurrendered = false;

        if (registeredUnits != null)
        {
            foreach (var u in registeredUnits)
            {
                if (u != null) u.StopAllCoroutines();
            }
        }

        foreach (var ai in FindObjectsByType<AIUnit>(FindObjectsSortMode.None))
        {
            if (ai != null) ai.StopAllCoroutines();
        }

        if (inputHandler == null)
            inputHandler = FindAnyObjectByType<BattleInputHandler>();
        if (inputHandler != null)
            inputHandler.StopAllCoroutines();

        allUnits.RemoveAll(u => u == null || u.stackSize <= 0);

        if (registeredUnits != null)
        {
            foreach (var regUnit in registeredUnits)
            {
                if (regUnit != null && regUnit.stackSize > 0 && !allUnits.Contains(regUnit))
                {
                    allUnits.Add(regUnit);
                }
            }
        }

        SortUnitsBySpeed();

        if (allUnits.Count == 0)
        {
            activeUnit = null;
            currentUnitIndex = 0;
            return;
        }

        if (targetActiveUnit != null && targetActiveUnit.stackSize > 0)
        {
            if (!allUnits.Contains(targetActiveUnit))
            {
                allUnits.Add(targetActiveUnit);
            }
            currentUnitIndex = Mathf.Max(0, allUnits.IndexOf(targetActiveUnit));
            activeUnit = allUnits[currentUnitIndex];
        }
        else
        {
            currentUnitIndex = 0;
            activeUnit = allUnits[0];
        }

        if (activeUnit.teamId == 1)
        {
            SetState(new AITurnState());
        }
        else
        {
            SetState(new PlayerTurnState());
        }
    }
}