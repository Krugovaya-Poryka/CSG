using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class BattleInputHandler : MonoBehaviour
{
    public TurnManager turnManager;
    public HexGridManager gridManager;

    private bool isProcessingAction = false;
    private BattleUnit currentActiveUnit;
    private Dictionary<Vector2Int, Vector2Int> currentPathMap;
    private Dictionary<SpriteRenderer, Color> originalColors = new Dictionary<SpriteRenderer, Color>();

    [Header("Кольори підсвічування")]
    public Color moveHighlightColor = new Color(0.3f, 1f, 0.3f, 0.6f);
    public Color activePlayerColor = new Color(0.2f, 1f, 0.2f, 0.8f);
    public Color enemyTargetColor = new Color(1f, 0.2f, 0.2f, 0.7f);

    private void Awake()
    {
        if (turnManager == null) turnManager = FindAnyObjectByType<TurnManager>();
        if (gridManager == null) gridManager = FindAnyObjectByType<HexGridManager>();
    }

    void Update()
    {
        if (turnManager == null || gridManager == null) return;

        if (turnManager.activeUnit == null || turnManager.allUnits.Count == 0)
        {
            if (currentPathMap != null || currentActiveUnit != null)
            {
                currentPathMap = null;
                currentActiveUnit = null;
                ClearHighlights();
            }
            return;
        }

        if (turnManager.activeUnit != currentActiveUnit && !isProcessingAction)
        {
            currentActiveUnit = turnManager.activeUnit;
            HighlightMoveArea();
        }

        if (isProcessingAction) return;

        // ОБРОБКА КЛАВІАТУРИ
        if (Keyboard.current != null && turnManager.activeUnit != null && turnManager.activeUnit.teamId == 0)
        {
            if (Keyboard.current.wKey.wasPressedThisFrame)
            {
                if (!turnManager.activeUnit.hasWaited)
                {
                    ExecuteAction(() =>
                    {
                        new WaitUnitCommand(turnManager).Execute(() =>
                        {
                            isProcessingAction = false;
                        });
                    });
                    return;
                }
                else
                {
                    if (BattleLogUI.Instance != null)
                    {
                        BattleLogUI.Instance.LogCustomMessage("Цей юніт вже відкладав хід у цьому раунді!");
                    }
                }
            }

            if (Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                DispatchCommand(new DefendUnitCommand(turnManager));
                return;
            }
        }

        // Під час ходу ШІ гравець не може керувати мишею
        if (turnManager.activeUnit.teamId != 0) return;

        // Обробка кліку миші
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            Vector2 screenPos = Mouse.current.position.ReadValue();
            Vector2 mousePos = Camera.main.ScreenToWorldPoint(screenPos);

            RaycastHit2D[] hits = Physics2D.RaycastAll(mousePos, Vector2.zero);

            BattleUnit clickedUnit = null;
            BattleHex clickedHex = null;

            foreach (var hit in hits)
            {
                if (clickedUnit == null) clickedUnit = hit.collider.GetComponentInParent<BattleUnit>();
                if (clickedHex == null) clickedHex = hit.collider.GetComponent<BattleHex>();
            }

            if (clickedUnit == null && clickedHex != null)
            {
                Vector2Int hexCoords = new Vector2Int(clickedHex.x, clickedHex.y);
                clickedUnit = GetUnitAtHex(hexCoords);
            }

            // --- КЛІК ПО ВОРОГУ (ПОВНІСТЮ ПОЛІМОРФНИЙ ПІДХІД) ---
            if (clickedUnit != null && clickedUnit.teamId != turnManager.activeUnit.teamId && clickedUnit.stackSize > 0)
            {
                BattleUnit attacker = turnManager.activeUnit;
                int distance = HexUtils.GetHexDistance(attacker.hexCoords, clickedUnit.hexCoords);
                bool isEnemyAdjacent = CheckIfEnemyIsAdjacent(attacker);

                // Атака безпосередньо з поточного місця
                if (attacker.CanAttackWithoutMoving(clickedUnit, distance, isEnemyAdjacent))
                {
                    DispatchCommand(new AttackUnitCommand(this, attacker, clickedUnit));
                }
                // Атака з підходом по сітці
                else
                {
                    Vector2Int? attackHexCoords = GetBestAttackHex(attacker, clickedUnit);

                    if (attackHexCoords.HasValue)
                    {
                        Vector2Int targetCoords = attackHexCoords.Value;

                        List<Vector2Int> pathCoords = HexPathfinding.ReconstructPath(
                            attacker.hexCoords,
                            targetCoords,
                            currentPathMap,
                            attacker.data.isFlyer
                        );

                        List<GameObject> pathHexes = ConvertCoordsToGameObjects(pathCoords);

                        DispatchCommand(new AttackUnitCommand(this, attacker, clickedUnit, pathHexes, targetCoords));
                    }
                }
            }
            // --- ПЕРЕМІЩЕННЯ НА ПОРОЖНІЙ ГЕКС ---
            else if (clickedHex != null && clickedHex.walkable)
            {
                Vector2Int targetCoords = new Vector2Int(clickedHex.x, clickedHex.y);

                if (!IsHexOccupied(targetCoords) && currentPathMap != null && currentPathMap.ContainsKey(targetCoords) && targetCoords != turnManager.activeUnit.hexCoords)
                {
                    List<Vector2Int> pathCoords = HexPathfinding.ReconstructPath(
                        turnManager.activeUnit.hexCoords,
                        targetCoords,
                        currentPathMap,
                        turnManager.activeUnit.data.isFlyer
                    );

                    List<GameObject> pathHexes = ConvertCoordsToGameObjects(pathCoords);

                    DispatchCommand(new MoveUnitCommand(this, turnManager.activeUnit, pathHexes, targetCoords));
                }
            }
        }
    }

    private bool IsInsideGrid(Vector2Int coords)
    {
        return gridManager != null
            && gridManager.gridArray != null
            && coords.x >= 0 && coords.x < gridManager.columns
            && coords.y >= 0 && coords.y < gridManager.rows;
    }

    private void DispatchCommand(IBattleCommand command)
    {
        if (command == null) return;
        ExecuteAction(() => command.Execute(OnActionComplete));
    }

    public BattleUnit GetUnitAtHex(Vector2Int coords)
    {
        foreach (var unit in turnManager.allUnits)
        {
            if (unit != null && unit.stackSize > 0 && unit.hexCoords == coords)
                return unit;
        }
        return null;
    }

    private List<GameObject> ConvertCoordsToGameObjects(List<Vector2Int> coordsList)
    {
        List<GameObject> hexes = new List<GameObject>();
        if (coordsList == null) return hexes;

        foreach (var coord in coordsList)
        {
            if (IsInsideGrid(coord))
            {
                hexes.Add(gridManager.gridArray[coord.x, coord.y]);
            }
        }
        return hexes;
    }

    private Vector2Int? GetBestAttackHex(BattleUnit attacker, BattleUnit target)
    {
        if (attacker == null || target == null || !IsInsideGrid(target.hexCoords)) return null;

        List<Vector2Int> neighbors = HexPathfinding.GetNeighbors(target.hexCoords);
        Vector2Int? bestHex = null;
        int minDistance = int.MaxValue;

        foreach (var hexCoords in neighbors)
        {
            if (!IsInsideGrid(hexCoords)) continue;

            if (currentPathMap == null || !currentPathMap.ContainsKey(hexCoords)) continue;

            GameObject hexObj = gridManager.gridArray[hexCoords.x, hexCoords.y];
            if (hexObj == null) continue;

            BattleHex stat = hexObj.GetComponent<BattleHex>();
            if (stat == null || !stat.walkable || IsHexOccupied(hexCoords)) continue;

            int distToAttacker = HexUtils.GetHexDistance(attacker.hexCoords, hexCoords);
            if (distToAttacker < minDistance)
            {
                minDistance = distToAttacker;
                bestHex = hexCoords;
            }
        }

        return bestHex;
    }

    private void HighlightMoveArea()
    {
        ClearHighlights();
        if (currentActiveUnit == null || currentActiveUnit.teamId == 1 || currentActiveUnit.stackSize <= 0) return;

        HashSet<Vector2Int> blockedHexes = new HashSet<Vector2Int>();

        BattleHex[] allHexes = FindObjectsByType<BattleHex>(FindObjectsSortMode.None);
        foreach (var hex in allHexes)
        {
            if (!hex.walkable) blockedHexes.Add(new Vector2Int(hex.x, hex.y));
        }

        foreach (var unit in turnManager.allUnits)
        {
            if (unit != null && unit.stackSize > 0)
            {
                blockedHexes.Add(unit.hexCoords);
            }
        }

        Vector2Int start = currentActiveUnit.hexCoords;
        bool isFlyer = currentActiveUnit.data.isFlyer;
        int speed = currentActiveUnit.data.speed;

        currentPathMap = HexPathfinding.FindReachableArea(
            start,
            speed,
            isFlyer,
            blockedHexes,
            gridManager.columns,
            gridManager.rows
        );

        foreach (var hex in allHexes)
        {
            Vector2Int hexCoords = new Vector2Int(hex.x, hex.y);

            if (!hex.walkable || IsHexOccupied(hexCoords)) continue;

            if (currentPathMap.ContainsKey(hexCoords) && hexCoords != start)
            {
                SetHexColor(hex.gameObject, moveHighlightColor);
            }
        }

        if (IsInsideGrid(start))
        {
            GameObject activeHex = gridManager.gridArray[start.x, start.y];
            SetHexColor(activeHex, activePlayerColor);
        }

        List<BattleUnit> attackableTargets = GetAttackableTargets(currentActiveUnit);
        foreach (var target in attackableTargets)
        {
            if (target == null || !IsInsideGrid(target.hexCoords)) continue;

            GameObject targetHex = gridManager.gridArray[target.hexCoords.x, target.hexCoords.y];
            SetHexColor(targetHex, enemyTargetColor);
        }
    }

    private List<BattleUnit> GetAttackableTargets(BattleUnit attacker)
    {
        List<BattleUnit> targets = new List<BattleUnit>();
        if (attacker == null || attacker.stackSize <= 0) return targets;

        bool isBlockedByEnemy = CheckIfEnemyIsAdjacent(attacker);

        foreach (var enemy in turnManager.allUnits)
        {
            if (enemy == null || enemy.stackSize <= 0 || enemy.teamId == attacker.teamId || !IsInsideGrid(enemy.hexCoords))
                continue;

            int dist = HexUtils.GetHexDistance(attacker.hexCoords, enemy.hexCoords);

            if (attacker.CanAttackWithoutMoving(enemy, dist, isBlockedByEnemy) || GetBestAttackHex(attacker, enemy) != null)
            {
                targets.Add(enemy);
            }
        }

        return targets;
    }

    private void SetHexColor(GameObject hexObj, Color color)
    {
        if (hexObj == null) return;

        SpriteRenderer sr = null;
        Transform innerTile = hexObj.transform.Find("InnerTile");
        if (innerTile != null)
        {
            sr = innerTile.GetComponent<SpriteRenderer>();
        }
        if (sr == null)
        {
            sr = hexObj.GetComponent<SpriteRenderer>();
        }

        if (sr != null)
        {
            if (!originalColors.ContainsKey(sr))
            {
                originalColors[sr] = sr.color;
            }
            sr.color = color;
        }
    }

    private void ClearHighlights()
    {
        foreach (var pair in originalColors)
        {
            if (pair.Key != null)
            {
                pair.Key.color = pair.Value;
            }
        }
        originalColors.Clear();
    }

    private bool IsHexOccupied(Vector2Int coords)
    {
        return GetUnitAtHex(coords) != null;
    }

    private void ExecuteAction(System.Action action)
    {
        isProcessingAction = true;
        ClearHighlights();
        action.Invoke();
    }

    private void OnActionComplete()
    {
        isProcessingAction = false;
        turnManager.EndTurn();
    }

    private bool CheckIfEnemyIsAdjacent(BattleUnit unit)
    {
        foreach (var other in turnManager.allUnits)
        {
            if (other != null && other.teamId != unit.teamId && other.stackSize > 0)
            {
                if (HexUtils.GetHexDistance(unit.hexCoords, other.hexCoords) == 1) return true;
            }
        }
        return false;
    }

    public void RefreshAfterLoad()
    {
        isProcessingAction = false;
        currentActiveUnit = null;
        currentPathMap = null;
        ClearHighlights();

        if (turnManager != null && gridManager != null && turnManager.activeUnit != null && turnManager.activeUnit.stackSize > 0)
        {
            currentActiveUnit = turnManager.activeUnit;
            HighlightMoveArea();
        }
    }

    public void ForceRefreshTurnHighlight()
    {
        currentActiveUnit = null;
        currentPathMap = null;
        ClearHighlights();

        if (turnManager != null && gridManager != null && turnManager.activeUnit != null && turnManager.activeUnit.stackSize > 0 && !isProcessingAction)
        {
            currentActiveUnit = turnManager.activeUnit;
            HighlightMoveArea();
        }
    }
}