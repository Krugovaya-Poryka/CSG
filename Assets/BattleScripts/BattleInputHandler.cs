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

    private Dictionary<SpriteRenderer, Color> originalColors =
        new Dictionary<SpriteRenderer, Color>();

    private Camera battleCamera;
    private EventSystem battleEventSystem;


    [Header("Кольори підсвічування")]
    public Color moveHighlightColor =
        new Color(0.3f, 1f, 0.3f, 0.6f);

    public Color activePlayerColor =
        new Color(0.2f, 1f, 0.2f, 0.8f);

    public Color enemyTargetColor =
        new Color(1f, 0.2f, 0.2f, 0.7f);


    private void Awake()
    {
        FindBattleReferences();
    }


    private void Start()
    {
        FindBattleReferences();
    }


    private void FindBattleReferences()
    {
        if (turnManager == null)
        {
            TurnManager[] managers =
                FindObjectsByType<TurnManager>(
                    FindObjectsSortMode.None
                );

            foreach (TurnManager manager in managers)
            {
                if (manager == null)
                    continue;

                if (manager.gameObject.scene ==
                    gameObject.scene)
                {
                    turnManager =
                        manager;

                    break;
                }
            }
        }


        if (gridManager == null)
        {
            HexGridManager[] grids =
                FindObjectsByType<HexGridManager>(
                    FindObjectsSortMode.None
                );

            foreach (HexGridManager grid in grids)
            {
                if (grid == null)
                    continue;

                if (grid.gameObject.scene ==
                    gameObject.scene)
                {
                    gridManager =
                        grid;

                    break;
                }
            }
        }


        FindBattleCamera();

        FindBattleEventSystem();
    }


    private void FindBattleCamera()
    {
        battleCamera =
            null;


        Camera[] cameras =
            FindObjectsByType<Camera>(
                FindObjectsSortMode.None
            );


        foreach (Camera camera in cameras)
        {
            if (camera == null)
                continue;


            if (camera.gameObject.scene !=
                gameObject.scene)
            {
                continue;
            }


            if (!camera.enabled)
                continue;


            battleCamera =
                camera;

            break;
        }


        if (battleCamera == null)
        {
            Debug.LogWarning(
                "BattleInputHandler: battle camera not found.",
                this
            );
        }
    }


    private void FindBattleEventSystem()
    {
        battleEventSystem =
            null;


        EventSystem[] systems =
            FindObjectsByType<EventSystem>(
                FindObjectsSortMode.None
            );


        foreach (EventSystem system in systems)
        {
            if (system == null)
                continue;


            if (system.gameObject.scene !=
                gameObject.scene)
            {
                continue;
            }


            battleEventSystem =
                system;

            break;
        }


        if (battleEventSystem == null)
        {
            Debug.LogWarning(
                "BattleInputHandler: battle EventSystem not found.",
                this
            );
        }
    }


    private void Update()
    {
        if (turnManager == null ||
            gridManager == null)
        {
            FindBattleReferences();

            if (turnManager == null ||
                gridManager == null)
            {
                return;
            }
        }


        if (battleCamera == null ||
            !battleCamera.enabled)
        {
            FindBattleCamera();
        }


        if (turnManager.activeUnit == null ||
            turnManager.allUnits.Count == 0)
        {
            if (currentPathMap != null ||
                currentActiveUnit != null)
            {
                currentPathMap =
                    null;

                currentActiveUnit =
                    null;

                ClearHighlights();
            }

            return;
        }


        if (turnManager.activeUnit !=
                currentActiveUnit &&
            !isProcessingAction)
        {
            currentActiveUnit =
                turnManager.activeUnit;

            HighlightMoveArea();
        }


        if (isProcessingAction)
            return;


        if (Keyboard.current != null &&
            turnManager.activeUnit != null &&
            turnManager.activeUnit.teamId == 0)
        {
            if (Keyboard.current
                .wKey
                .wasPressedThisFrame)
            {
                if (!turnManager
                    .activeUnit
                    .hasWaited)
                {
                    ExecuteAction(
                        () =>
                        {
                            new WaitUnitCommand(
                                turnManager
                            ).Execute(
                                () =>
                                {
                                    isProcessingAction =
                                        false;
                                }
                            );
                        }
                    );

                    return;
                }
                else
                {
                    if (BattleLogUI.Instance != null)
                    {
                        BattleLogUI.Instance
                            .LogCustomMessage(
                                "Цей юніт вже відкладав хід у цьому раунді!"
                            );
                    }
                }
            }


            if (Keyboard.current
                .spaceKey
                .wasPressedThisFrame)
            {
                DispatchCommand(
                    new DefendUnitCommand(
                        turnManager
                    )
                );

                return;
            }
        }


        // AI turn.
        if (turnManager.activeUnit.teamId != 0)
            return;


        if (Mouse.current == null ||
            !Mouse.current
                .leftButton
                .wasPressedThisFrame)
        {
            return;
        }


        if (battleEventSystem != null &&
            battleEventSystem.enabled &&
            battleEventSystem
                .IsPointerOverGameObject())
        {
            return;
        }


        if (battleCamera == null)
        {
            Debug.LogWarning(
                "BattleInputHandler: no battle camera.",
                this
            );

            return;
        }


        Vector2 screenPos =
            Mouse.current
                .position
                .ReadValue();


        Vector3 worldPosition =
            battleCamera
                .ScreenToWorldPoint(
                    new Vector3(
                        screenPos.x,
                        screenPos.y,
                        Mathf.Abs(
                            battleCamera
                                .transform
                                .position.z
                        )
                    )
                );


        Vector2 mousePos =
            new Vector2(
                worldPosition.x,
                worldPosition.y
            );


        RaycastHit2D[] hits =
            Physics2D.RaycastAll(
                mousePos,
                Vector2.zero
            );


        BattleUnit clickedUnit =
            null;

        BattleHex clickedHex =
            null;


        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null)
                continue;


            if (hit.collider.gameObject.scene !=
                gameObject.scene)
            {
                continue;
            }


            if (clickedUnit == null)
            {
                clickedUnit =
                    hit.collider
                        .GetComponentInParent<
                            BattleUnit>();
            }


            if (clickedHex == null)
            {
                clickedHex =
                    hit.collider
                        .GetComponent<
                            BattleHex>();


                if (clickedHex == null)
                {
                    clickedHex =
                        hit.collider
                            .GetComponentInParent<
                                BattleHex>();
                }
            }
        }


        if (clickedUnit == null &&
            clickedHex != null)
        {
            Vector2Int hexCoords =
                new Vector2Int(
                    clickedHex.x,
                    clickedHex.y
                );


            clickedUnit =
                GetUnitAtHex(
                    hexCoords
                );
        }


        // Enemy click.
        if (clickedUnit != null &&
            clickedUnit.teamId !=
            turnManager.activeUnit.teamId &&
            clickedUnit.stackSize > 0)
        {
            BattleUnit attacker =
                turnManager.activeUnit;


            int distance =
                HexUtils.GetHexDistance(
                    attacker.hexCoords,
                    clickedUnit.hexCoords
                );


            bool isEnemyAdjacent =
                CheckIfEnemyIsAdjacent(
                    attacker
                );


            if (attacker
                .CanAttackWithoutMoving(
                    clickedUnit,
                    distance,
                    isEnemyAdjacent
                ))
            {
                DispatchCommand(
                    new AttackUnitCommand(
                        this,
                        attacker,
                        clickedUnit
                    )
                );
            }
            else
            {
                Vector2Int? attackHexCoords =
                    GetBestAttackHex(
                        attacker,
                        clickedUnit
                    );


                if (attackHexCoords.HasValue)
                {
                    Vector2Int targetCoords =
                        attackHexCoords.Value;


                    List<Vector2Int> pathCoords =
                        HexPathfinding
                            .ReconstructPath(
                                attacker.hexCoords,
                                targetCoords,
                                currentPathMap,
                                attacker.data.isFlyer
                            );


                    List<GameObject> pathHexes =
                        ConvertCoordsToGameObjects(
                            pathCoords
                        );


                    DispatchCommand(
                        new AttackUnitCommand(
                            this,
                            attacker,
                            clickedUnit,
                            pathHexes,
                            targetCoords
                        )
                    );
                }
            }


            return;
        }


        // Empty hex click.
        if (clickedHex != null &&
            clickedHex.walkable)
        {
            Vector2Int targetCoords =
                new Vector2Int(
                    clickedHex.x,
                    clickedHex.y
                );


            if (!IsHexOccupied(
                    targetCoords) &&
                currentPathMap != null &&
                currentPathMap.ContainsKey(
                    targetCoords
                ) &&
                targetCoords !=
                turnManager.activeUnit.hexCoords)
            {
                List<Vector2Int> pathCoords =
                    HexPathfinding
                        .ReconstructPath(
                            turnManager.activeUnit
                                .hexCoords,
                            targetCoords,
                            currentPathMap,
                            turnManager.activeUnit
                                .data
                                .isFlyer
                        );


                List<GameObject> pathHexes =
                    ConvertCoordsToGameObjects(
                        pathCoords
                    );


                DispatchCommand(
                    new MoveUnitCommand(
                        this,
                        turnManager.activeUnit,
                        pathHexes,
                        targetCoords
                    )
                );
            }
        }
    }


    private bool IsInsideGrid(
        Vector2Int coords)
    {
        return
            gridManager != null &&
            gridManager.gridArray != null &&
            coords.x >= 0 &&
            coords.x < gridManager.columns &&
            coords.y >= 0 &&
            coords.y < gridManager.rows;
    }


    private void DispatchCommand(
        IBattleCommand command)
    {
        if (command == null)
            return;


        ExecuteAction(
            () =>
                command.Execute(
                    OnActionComplete
                )
        );
    }


    public BattleUnit GetUnitAtHex(
        Vector2Int coords)
    {
        if (turnManager == null)
            return null;


        foreach (BattleUnit unit
                 in turnManager.allUnits)
        {
            if (unit != null &&
                unit.stackSize > 0 &&
                unit.hexCoords == coords)
            {
                return unit;
            }
        }


        return null;
    }


    private List<GameObject>
        ConvertCoordsToGameObjects(
            List<Vector2Int> coordsList)
    {
        List<GameObject> hexes =
            new List<GameObject>();


        if (coordsList == null)
            return hexes;


        foreach (Vector2Int coord
                 in coordsList)
        {
            if (!IsInsideGrid(coord))
                continue;


            GameObject hex =
                gridManager
                    .gridArray[
                        coord.x,
                        coord.y
                    ];


            if (hex != null)
                hexes.Add(hex);
        }


        return hexes;
    }


    private Vector2Int?
        GetBestAttackHex(
            BattleUnit attacker,
            BattleUnit target)
    {
        if (attacker == null ||
            target == null ||
            !IsInsideGrid(
                target.hexCoords))
        {
            return null;
        }


        List<Vector2Int> neighbors =
            HexPathfinding
                .GetNeighbors(
                    target.hexCoords
                );


        Vector2Int? bestHex =
            null;


        int minDistance =
            int.MaxValue;


        foreach (Vector2Int hexCoords
                 in neighbors)
        {
            if (!IsInsideGrid(
                    hexCoords))
            {
                continue;
            }


            if (currentPathMap == null ||
                !currentPathMap
                    .ContainsKey(
                        hexCoords
                    ))
            {
                continue;
            }


            GameObject hexObj =
                gridManager
                    .gridArray[
                        hexCoords.x,
                        hexCoords.y
                    ];


            if (hexObj == null)
                continue;


            BattleHex stat =
                hexObj.GetComponent<
                    BattleHex>();


            if (stat == null ||
                !stat.walkable ||
                IsHexOccupied(
                    hexCoords))
            {
                continue;
            }


            int distToAttacker =
                HexUtils.GetHexDistance(
                    attacker.hexCoords,
                    hexCoords
                );


            if (distToAttacker <
                minDistance)
            {
                minDistance =
                    distToAttacker;

                bestHex =
                    hexCoords;
            }
        }


        return bestHex;
    }


    private void HighlightMoveArea()
    {
        ClearHighlights();


        if (currentActiveUnit == null ||
            currentActiveUnit.teamId == 1 ||
            currentActiveUnit.stackSize <= 0)
        {
            return;
        }


        HashSet<Vector2Int> blockedHexes =
            new HashSet<Vector2Int>();


        BattleHex[] allHexes =
            FindObjectsByType<BattleHex>(
                FindObjectsSortMode.None
            );


        foreach (BattleHex hex in allHexes)
        {
            if (hex == null)
                continue;


            if (hex.gameObject.scene !=
                gameObject.scene)
            {
                continue;
            }


            if (!hex.walkable)
            {
                blockedHexes.Add(
                    new Vector2Int(
                        hex.x,
                        hex.y
                    )
                );
            }
        }


        foreach (BattleUnit unit
                 in turnManager.allUnits)
        {
            if (unit != null &&
                unit.stackSize > 0)
            {
                blockedHexes.Add(
                    unit.hexCoords
                );
            }
        }


        Vector2Int start =
            currentActiveUnit.hexCoords;


        bool isFlyer =
            currentActiveUnit.data.isFlyer;


        int speed =
            currentActiveUnit.data.speed;


        currentPathMap =
            HexPathfinding
                .FindReachableArea(
                    start,
                    speed,
                    isFlyer,
                    blockedHexes,
                    gridManager.columns,
                    gridManager.rows
                );


        foreach (BattleHex hex in allHexes)
        {
            if (hex == null)
                continue;


            if (hex.gameObject.scene !=
                gameObject.scene)
            {
                continue;
            }


            Vector2Int hexCoords =
                new Vector2Int(
                    hex.x,
                    hex.y
                );


            if (!hex.walkable ||
                IsHexOccupied(
                    hexCoords))
            {
                continue;
            }


            if (currentPathMap.ContainsKey(
                    hexCoords) &&
                hexCoords != start)
            {
                SetHexColor(
                    hex.gameObject,
                    moveHighlightColor
                );
            }
        }


        if (IsInsideGrid(start))
        {
            GameObject activeHex =
                gridManager
                    .gridArray[
                        start.x,
                        start.y
                    ];


            SetHexColor(
                activeHex,
                activePlayerColor
            );
        }


        List<BattleUnit> attackableTargets =
            GetAttackableTargets(
                currentActiveUnit
            );


        foreach (BattleUnit target
                 in attackableTargets)
        {
            if (target == null ||
                !IsInsideGrid(
                    target.hexCoords))
            {
                continue;
            }


            GameObject targetHex =
                gridManager
                    .gridArray[
                        target.hexCoords.x,
                        target.hexCoords.y
                    ];


            SetHexColor(
                targetHex,
                enemyTargetColor
            );
        }
    }


    private List<BattleUnit>
        GetAttackableTargets(
            BattleUnit attacker)
    {
        List<BattleUnit> targets =
            new List<BattleUnit>();


        if (attacker == null ||
            attacker.stackSize <= 0)
        {
            return targets;
        }


        bool isBlockedByEnemy =
            CheckIfEnemyIsAdjacent(
                attacker
            );


        foreach (BattleUnit enemy
                 in turnManager.allUnits)
        {
            if (enemy == null ||
                enemy.stackSize <= 0 ||
                enemy.teamId ==
                attacker.teamId ||
                !IsInsideGrid(
                    enemy.hexCoords))
            {
                continue;
            }


            int distance =
                HexUtils.GetHexDistance(
                    attacker.hexCoords,
                    enemy.hexCoords
                );


            if (attacker
                    .CanAttackWithoutMoving(
                        enemy,
                        distance,
                        isBlockedByEnemy
                    )
                ||
                GetBestAttackHex(
                    attacker,
                    enemy
                ) != null)
            {
                targets.Add(
                    enemy
                );
            }
        }


        return targets;
    }


    private void SetHexColor(
        GameObject hexObj,
        Color color)
    {
        if (hexObj == null)
            return;


        SpriteRenderer sr =
            null;


        Transform innerTile =
            hexObj.transform.Find(
                "InnerTile"
            );


        if (innerTile != null)
        {
            sr =
                innerTile
                    .GetComponent<
                        SpriteRenderer>();
        }


        if (sr == null)
        {
            sr =
                hexObj.GetComponent<
                    SpriteRenderer>();
        }


        if (sr == null)
            return;


        if (!originalColors
            .ContainsKey(sr))
        {
            originalColors[sr] =
                sr.color;
        }


        sr.color =
            color;
    }


    private void ClearHighlights()
    {
        foreach (
            KeyValuePair<SpriteRenderer, Color>
                pair
            in originalColors)
        {
            if (pair.Key != null)
            {
                pair.Key.color =
                    pair.Value;
            }
        }


        originalColors.Clear();
    }


    private bool IsHexOccupied(
        Vector2Int coords)
    {
        return
            GetUnitAtHex(coords) != null;
    }


    private void ExecuteAction(
        System.Action action)
    {
        if (action == null)
            return;


        isProcessingAction =
            true;


        ClearHighlights();


        action.Invoke();
    }


    private void OnActionComplete()
    {
        isProcessingAction =
            false;


        if (turnManager != null)
        {
            turnManager.EndTurn();
        }
    }


    private bool CheckIfEnemyIsAdjacent(
        BattleUnit unit)
    {
        if (unit == null ||
            turnManager == null)
        {
            return false;
        }


        foreach (BattleUnit other
                 in turnManager.allUnits)
        {
            if (other == null)
                continue;


            if (other.teamId ==
                unit.teamId)
            {
                continue;
            }


            if (other.stackSize <= 0)
                continue;


            if (HexUtils
                    .GetHexDistance(
                        unit.hexCoords,
                        other.hexCoords
                    ) == 1)
            {
                return true;
            }
        }


        return false;
    }


    public void RefreshAfterLoad()
    {
        isProcessingAction =
            false;


        currentActiveUnit =
            null;


        currentPathMap =
            null;


        ClearHighlights();


        FindBattleReferences();


        if (turnManager != null &&
            gridManager != null &&
            turnManager.activeUnit != null &&
            turnManager.activeUnit.stackSize > 0)
        {
            currentActiveUnit =
                turnManager.activeUnit;


            HighlightMoveArea();
        }
    }


    public void ForceRefreshTurnHighlight()
    {
        currentActiveUnit =
            null;


        currentPathMap =
            null;


        ClearHighlights();


        FindBattleReferences();


        if (turnManager != null &&
            gridManager != null &&
            turnManager.activeUnit != null &&
            turnManager.activeUnit.stackSize > 0 &&
            !isProcessingAction)
        {
            currentActiveUnit =
                turnManager.activeUnit;


            HighlightMoveArea();
        }
    }
}