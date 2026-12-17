using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ШІ-юніт: приймає автономні рішення в покроковому бою на гексовій сітці.
/// ЛР1: власні дані (ім'я, складність), Initialize, OnDestroy, «чиста» логіка UC-22/UC-23.
/// ЛР2: належить AIPlayer (композиція); пороги відступу беруться з AIProfile.
/// ЛР3: вибір цілі та готовність відступати делегуються стратегії (поліморфізм).
/// ЛР4: прийняття рішення в бою проходить через Chain of Responsibility (AIManager.EvaluateDecision).
/// </summary>
public class AIUnit : MonoBehaviour
{
    // ---------- ЛР1 / ЛР4: власні дані об'єкта ----------
    public string UnitName { get; private set; }
    public string OwnerPlayerName { get; private set; }
    public AIManager.AIDifficulty Difficulty { get; private set; }

    // ЛР3: поточна стратегія (агрегація: належить не юніту, а його гравцеві)
    public AIStrategy Strategy { get; private set; } = new ClosestEnemyStrategy();

    // ---------- Залежності від колег (юніти та карта) ----------
    private BattleUnit myUnit;
    private HexGridManager gridManager;
    private int battleTurnCounter = 0;

    private void Awake()
    {
        ResolveMyUnit();
        gridManager = FindAnyObjectByType<HexGridManager>();
    }

    public void BindBattleUnit(BattleUnit unit)
    {
        if (unit != null)
        {
            myUnit = unit;
        }
    }

    private void ResolveMyUnit()
    {
        if (myUnit != null && myUnit.data != null) return;

        BattleUnit[] units = GetComponents<BattleUnit>();
        foreach (var u in units)
        {
            if (u != null && u.data != null)
            {
                myUnit = u;
                return;
            }
        }

        if (myUnit == null && units.Length > 0)
        {
            myUnit = units[0];
        }
    }

    // Заміна конструктора для MonoBehaviour: викликається менеджером після AddComponent
    public void Initialize(string unitName, AIManager.AIDifficulty difficulty)
    {
        UnitName = unitName;
        Difficulty = difficulty;
    }

    public void SetOwner(string playerName)
    {
        OwnerPlayerName = playerName;
    }

    public void SetStrategy(AIStrategy strategy)
    {
        Strategy = strategy ?? new ClosestEnemyStrategy();
    }

    // ЛР3: ПОЛІМОРФНИЙ виклик: результат залежить від того, який нащадок AIStrategy стоїть у Strategy
    public TargetCandidate ChooseTarget(List<TargetCandidate> candidates)
    {
        return Strategy.ChooseTarget(candidates);
    }

    // Знищення: аналог деструктора
    private void OnDestroy()
    {
        Debug.Log($"[-] AIUnit '{UnitName}' OnDestroy called");
    }

    public bool IsAlive()
    {
        ResolveMyUnit();
        return myUnit != null && myUnit.stackSize > 0;
    }

    // ---------- UC-22: оцінити співвідношення сил ----------
    public float EvaluateForceRatio(int myPower, int enemyPower)
    {
        if (enemyPower <= 0) return float.PositiveInfinity;
        return (float)myPower / enemyPower;
    }

    // ---------- UC-23: відступити (extend від UC-22, якщо ворог сильніший) ----------
    public bool ShouldRetreat(int myPower, int enemyPower)
    {
        // ЛР2: базовий поріг береться з AIProfile; ЛР3: рішення ухвалює стратегія (поліморфізм)
        float ratio = EvaluateForceRatio(myPower, enemyPower);
        return Strategy.ShouldRetreat(ratio, AIProfile.GetRetreatThreshold(Difficulty));
    }

    /// <summary>
    /// UC-11..UC-15, UC-22, UC-23: головний метод прийняття рішення ШІ для покрокового бою HoMM3
    /// </summary>
    public void MakeAutonomousDecision(List<BattleUnit> allUnits, Action onTurnComplete)
    {
        ResolveMyUnit();

        if (!IsAlive() || myUnit == null || myUnit.data == null)
        {
            onTurnComplete?.Invoke();
            return;
        }

        if (gridManager == null) gridManager = FindAnyObjectByType<HexGridManager>();

        // 1. Аналіз сил на полі бою та пошук ворожих юнітів (UC-12, UC-22)
        int myTeamPower = 0;
        int enemyTeamPower = 0;
        List<BattleUnit> enemies = new List<BattleUnit>();

        foreach (var u in allUnits)
        {
            if (u == null || u.stackSize <= 0) continue;

            if (u.teamId == myUnit.teamId)
            {
                myTeamPower += u.stackSize;
            }
            else
            {
                enemyTeamPower += u.stackSize;
                enemies.Add(u);
            }
        }

        // 2. ЛР4: прогін контексту через патерн Chain of Responsibility
        battleTurnCounter++;
        AIDecisionContext context = new AIDecisionContext(
            OwnerPlayerName,
            UnitName,
            Difficulty,
            Strategy,
            myPower: myTeamPower,
            enemyPower: enemyTeamPower,
            canRecruit: false,
            availableGold: 0,
            unitCost: 0,
            targets: BuildCandidates(enemies)
        );

        AIDecisionResult decision = AIManager.Instance.EvaluateDecision(battleTurnCounter, context);

        // 3. Виконання ухваленого рішення
        if (decision == null || decision.ActionType == AIActionType.Retreat || decision.ActionType == AIActionType.ExploreOrWait)
        {
            if (decision != null && decision.ActionType == AIActionType.Retreat)
            {
                Debug.Log($"[AI] '{UnitName}' відступає / пропускає хід: {decision.Description}");
            }
            onTurnComplete?.Invoke();
            return;
        }

        BattleUnit target = decision.SelectedTarget != null ? decision.SelectedTarget.Unit : null;
        if (target == null)
        {
            onTurnComplete?.Invoke();
            return;
        }

        int distance = HexUtils.GetHexDistance(myUnit.hexCoords, target.hexCoords);
        bool isEnemyAdjacent = CheckIfEnemyIsAdjacent(allUnits);

        // --- ПОЛІМОРФНА АТАКА БЕЗ ПЕРЕМІЩЕННЯ (стрільба або удар впритул через базовий клас) ---
        if (myUnit.CanAttackWithoutMoving(target, distance, isEnemyAdjacent))
        {
            myUnit.PerformAttack(target, () => onTurnComplete?.Invoke());
            return;
        }

        // --- АТАКА З ПЕРЕМІЩЕННЯМ ПО ГЕКСАХ ---
        ExecuteMoveAndAttack(target, allUnits, onTurnComplete);
    }

    private void ExecuteMoveAndAttack(BattleUnit target, List<BattleUnit> allUnits, Action onTurnComplete)
    {
        ResolveMyUnit();
        if (myUnit == null || myUnit.data == null)
        {
            onTurnComplete?.Invoke();
            return;
        }

        if (gridManager == null) gridManager = FindAnyObjectByType<HexGridManager>();
        int columns = gridManager != null ? gridManager.columns : 15;
        int rows = gridManager != null ? gridManager.rows : 11;

        HashSet<Vector2Int> blockedHexes = GetBlockedHexes(allUnits);

        // Пошук досяжних гексів з урахуванням швидкості, типу юніта та розмірів сітки
        var pathMap = HexPathfinding.FindReachableArea(
            myUnit.hexCoords,
            myUnit.data.speed,
            myUnit.data.isFlyer,
            blockedHexes,
            columns,
            rows
        );

        Vector2Int? bestAttackCoords = GetBestAttackHex(target, pathMap, blockedHexes);

        if (bestAttackCoords.HasValue)
        {
            // Рух до сусіднього з ворогом гекса + поліморфний удар
            Vector2Int targetCoords = bestAttackCoords.Value;
            List<Vector2Int> pathCoords = HexPathfinding.ReconstructPath(
                myUnit.hexCoords, targetCoords, pathMap, myUnit.data.isFlyer
            );

            List<GameObject> pathHexes = ConvertCoordsToGameObjects(pathCoords);

            bool chargeAttack = myUnit is MeleeBattleUnit
                && myUnit.attackApproachMode == AttackApproachMode.AttackWhileMoving
                && myUnit.HasAnimation(myUnit.GetAttackAnimationForTarget(target));
            UnitAnim? approachAnimation = chargeAttack
                ? (UnitAnim?)myUnit.GetAttackAnimationForTarget(target)
                : null;

            StartCoroutine(myUnit.MoveAlongPath(pathHexes, targetCoords, () =>
            {
                if (chargeAttack)
                    myUnit.PerformAttackAfterCharge(target, () => onTurnComplete?.Invoke());
                else
                    myUnit.PerformAttack(target, () => onTurnComplete?.Invoke());
            }, approachAnimation));
        }
        else
        {
            // Якщо ворог за межами ходу — робимо крок якомога ближче до нього
            Vector2Int? bestStep = GetBestStepTowards(target, pathMap, blockedHexes);
            if (bestStep.HasValue && bestStep.Value != myUnit.hexCoords)
            {
                Vector2Int targetCoords = bestStep.Value;
                List<Vector2Int> pathCoords = HexPathfinding.ReconstructPath(
                    myUnit.hexCoords, targetCoords, pathMap, myUnit.data.isFlyer
                );

                List<GameObject> pathHexes = ConvertCoordsToGameObjects(pathCoords);

                StartCoroutine(myUnit.MoveAlongPath(pathHexes, targetCoords, () => onTurnComplete?.Invoke()));
            }
            else
            {
                // Немає шляху або юніт заблокований — пропускаємо хід
                onTurnComplete?.Invoke();
            }
        }
    }

    // ЛР3: перетворює ворогів на прості дані для стратегії
    private List<TargetCandidate> BuildCandidates(List<BattleUnit> enemies)
    {
        List<TargetCandidate> list = new List<TargetCandidate>();

        foreach (var enemy in enemies)
        {
            int dist = HexUtils.GetHexDistance(myUnit.hexCoords, enemy.hexCoords);
            bool ranged = enemy.data != null && enemy.data.isRanged;
            list.Add(new TargetCandidate(enemy, enemy.gameObject.name, dist, enemy.stackSize, ranged));
        }
        return list;
    }

    private HashSet<Vector2Int> GetBlockedHexes(List<BattleUnit> allUnits)
    {
        HashSet<Vector2Int> blocked = new HashSet<Vector2Int>();

        if (gridManager != null && gridManager.gridArray != null)
        {
            foreach (GameObject hexObj in gridManager.gridArray)
            {
                if (hexObj == null) continue;

                BattleHex hex = hexObj.GetComponent<BattleHex>();
                if (hex != null && !hex.walkable) blocked.Add(hex.Coords);
            }
        }

        foreach (var u in allUnits)
        {
            if (u != null && u.stackSize > 0) blocked.Add(u.hexCoords);
        }

        return blocked;
    }

    private Vector2Int? GetBestAttackHex(BattleUnit target, Dictionary<Vector2Int, Vector2Int> pathMap, HashSet<Vector2Int> blockedHexes)
    {
        List<Vector2Int> neighbors = HexPathfinding.GetNeighbors(target.hexCoords);
        Vector2Int? best = null;
        int minDist = int.MaxValue;

        foreach (var coords in neighbors)
        {
            if (!pathMap.ContainsKey(coords) || blockedHexes.Contains(coords)) continue;

            int dist = HexUtils.GetHexDistance(myUnit.hexCoords, coords);
            if (dist < minDist)
            {
                minDist = dist;
                best = coords;
            }
        }
        return best;
    }

    private Vector2Int? GetBestStepTowards(BattleUnit target, Dictionary<Vector2Int, Vector2Int> pathMap, HashSet<Vector2Int> blockedHexes)
    {
        Vector2Int? best = null;
        int minDist = int.MaxValue;

        foreach (var pair in pathMap)
        {
            if (pair.Key != myUnit.hexCoords && blockedHexes.Contains(pair.Key)) continue;

            int dist = HexUtils.GetHexDistance(pair.Key, target.hexCoords);
            if (dist < minDist)
            {
                minDist = dist;
                best = pair.Key;
            }
        }
        return best;
    }

    private List<GameObject> ConvertCoordsToGameObjects(List<Vector2Int> coordsList)
    {
        List<GameObject> list = new List<GameObject>();
        if (gridManager == null || gridManager.gridArray == null) return list;

        foreach (var c in coordsList)
        {
            if (c.x >= 0 && c.x < gridManager.columns && c.y >= 0 && c.y < gridManager.rows)
            {
                list.Add(gridManager.gridArray[c.x, c.y]);
            }
        }
        return list;
    }

    private bool CheckIfEnemyIsAdjacent(List<BattleUnit> allUnits)
    {
        foreach (var u in allUnits)
        {
            if (u != null && u.stackSize > 0 && u.teamId != myUnit.teamId)
            {
                if (HexUtils.GetHexDistance(myUnit.hexCoords, u.hexCoords) == 1) return true;
            }
        }
        return false;
    }
}