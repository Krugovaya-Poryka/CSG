using System.Collections.Generic;
using UnityEngine;

public class HeroController : MonoBehaviour
{
    public GridBehavior grid;

    public GameObject pathMarkerPrefab;

    private GridStat previewTarget;
    private ResourceObject pendingResource;
    private MapObject pendingInteraction;

    public int experience;

    public bool IsMoving => moving;

    public bool CanAct =>
        HeroSelectionManager.Instance != null &&
        HeroSelectionManager.Instance.currentTeamId == teamId &&
        (TeamManager.Instance == null ||
         TeamManager.Instance.winningTeamId < 0) &&
        grid != null &&
        grid.MatchStarted;

    public int teamId;


    [Header("Hero composition")]
    public HeroStats stats = new HeroStats();

    public HeroInventory inventory =
        new HeroInventory();

    public HeroArmy army;


    public int Attack =>
        (stats != null
            ? stats.attack
            : 0)
        +
        (inventory != null
            ? inventory.AttackBonus
            : 0);


    public int Defense =>
        (stats != null
            ? stats.defense
            : 0)
        +
        (inventory != null
            ? inventory.DefenseBonus
            : 0);


    private void Awake()
    {
        if (stats == null)
        {
            stats =
                new HeroStats();
        }

        if (inventory == null)
        {
            inventory =
                new HeroInventory();
        }

        if (army == null)
        {
            army =
                GetComponentInChildren<
                    HeroArmy>(true);
        }
    }


    [Header("Movement")]
    public int maxMovementPoints = 30;

    public int movementPoints = 30;

    public float moveSpeed = 4f;


    [Header("Grid Position")]
    public int gridX;

    public int gridY;

    public bool selected;


    private List<GridStat> currentPath;

    private int pathIndex;

    private bool moving;


    [SerializeField]
    private List<GameObject> pathMarkers =
        new List<GameObject>();


    private void OnEnable()
    {
        if (grid == null ||
            !grid.MatchStarted)
        {
            return;
        }

        transform.position =
            new Vector3(
                grid.leftBottomLocation.x +
                gridX * grid.scale,

                grid.leftBottomLocation.y +
                gridY * grid.scale,

                transform.position.z
            );

        CancelPreview();
    }


    private void Start()
    {
        TeamManager.EnsureExists();

        if (TeamManager.Instance != null)
        {
            TeamManager.Instance
                .RegisterHero(this);
        }

        HeroDetailsPanel.EnsureExists();

        UpdateGridPosition();
    }


    private void OnDestroy()
    {
        if (TeamManager.Instance != null)
        {
            TeamManager.Instance
                .UnregisterHero(this);
        }
    }


    private void Update()
    {
        if (moving)
        {
            MoveAlongPath();
        }
    }


    public void PreviewPath(
        GridStat target)
    {
        if (target == null ||
            grid == null ||
            moving ||
            !CanAct)
        {
            return;
        }


        if (target.objective != null &&
            target.objective
                .GetComponent<
                    MapObjectiveFootprint>() != null)
        {
            if (target.objective.IsGuarded)
            {
                StrategyHUD.Notify(
                    "Defeat the guard in front of this objective first."
                );

                return;
            }

            target =
                grid.GetTile(
                    target.objective
                        .gridPosition.x,

                    target.objective
                        .gridPosition.y
                );
        }


        Debug.Log(
            "PREVIEW: " +
            target.x +
            ", " +
            target.y
        );


        UpdateGridPosition();


        if (target.pickup != null &&
            target.pickup.InReach(this))
        {
            MapObject pickup =
                target.pickup;

            CancelPreview();

            pickup.Interact(this);

            return;
        }


        MapObject encounter =
            target.blockingObject;


        if (encounter != null &&
            encounter.gameObject ==
            gameObject)
        {
            return;
        }


        if (encounter != null &&
            pendingInteraction ==
            encounter &&
            previewTarget ==
            target &&
            encounter.InReach(this))
        {
            CancelPreview();

            encounter.Interact(this);

            return;
        }


        ResourceObject resource =
            target.resource;


        if (resource != null &&
            resource.IsGuarded)
        {
            StrategyHUD.Notify(
                "Defeat the nearby guard first."
            );

            return;
        }


        if (resource != null &&
            resource.CanCollect(this))
        {
            ClearPathMarkers();

            previewTarget = null;
            currentPath = null;
            pendingResource = null;

            MapObject interaction =
                resource;

            interaction.Interact(this);

            return;
        }


        if (previewTarget == target &&
            currentPath != null)
        {
            ClearPathMarkers();

            currentPath =
                TrimPathByMovementPoints(
                    currentPath
                );

            previewTarget = null;

            ConfirmMove();

            return;
        }


        ClearPathMarkers();

        previewTarget = null;
        currentPath = null;
        pendingResource = null;

        pendingInteraction =
            encounter;


        List<GridStat> path =
            encounter != null
                ? FindInteractionApproachPath(
                    encounter
                )
                : resource != null &&
                  !resource.IsCollected
                    ? FindResourceApproachPath(
                        resource
                    )
                    : Pathfinder.FindPath(
                        grid,
                        gridX,
                        gridY,
                        target.x,
                        target.y
                    );


        Debug.Log(
            "PATH COUNT: " +
            (path == null
                ? -1
                : path.Count)
        );


        if (path == null)
            return;


        if (encounter != null &&
            path.Count == 0)
        {
            previewTarget =
                target;


            if (encounter is NeutralArmy neutral)
            {
                StrategyHUD.Notify(
                    neutral.ArmyDescription +
                    ". Click again to fight."
                );
            }
            else
            {
                StrategyHUD.Notify(
                    "Click enemy hero again to fight."
                );
            }

            return;
        }


        if (path.Count == 0)
            return;


        previewTarget =
            target;

        currentPath =
            path;

        pendingResource =
            resource;


        if (encounter is NeutralArmy guard)
        {
            StrategyHUD.Notify(
                guard.ArmyDescription +
                ". Click again to approach and fight."
            );
        }


        int points =
            movementPoints;


        GridStat previous =
            grid.GetTile(
                gridX,
                gridY
            );


        for (int i = 0;
             i < path.Count;
             i++)
        {
            GridStat tile =
                path[i];


            if (tile.x == gridX &&
                tile.y == gridY)
            {
                previous =
                    tile;

                continue;
            }


            int cost =
                GetMovementCost(
                    previous,
                    tile
                );


            if (pathMarkerPrefab == null)
            {
                previous =
                    tile;

                continue;
            }


            GameObject marker =
                Instantiate(
                    pathMarkerPrefab,
                    tile.transform.position,
                    Quaternion.identity
                );


            pathMarkers.Add(
                marker
            );


            PathMaker pathMaker =
                marker.GetComponent<
                    PathMaker>();


            if (pathMaker == null)
            {
                previous =
                    tile;

                continue;
            }


            bool isEnd =
                i == path.Count - 1;


            if (points >= cost)
            {
                if (isEnd)
                {
                    pathMaker
                        .SetGreenEnd();
                }
                else
                {
                    pathMaker
                        .SetGreen();
                }
            }
            else
            {
                if (isEnd)
                {
                    pathMaker
                        .SetRedEnd();
                }
                else
                {
                    pathMaker
                        .SetRed();
                }
            }


            points -= cost;


            if (i < path.Count - 1)
            {
                GridStat next =
                    path[i + 1];


                int dx =
                    next.x -
                    tile.x;

                int dy =
                    next.y -
                    tile.y;


                float angle =
                    0;


                if (dx == 0 &&
                    dy > 0)
                    angle = 0;

                else if (dx > 0 &&
                         dy > 0)
                    angle = -45;

                else if (dx > 0 &&
                         dy == 0)
                    angle = -90;

                else if (dx > 0 &&
                         dy < 0)
                    angle = -135;

                else if (dx == 0 &&
                         dy < 0)
                    angle = 180;

                else if (dx < 0 &&
                         dy < 0)
                    angle = 135;

                else if (dx < 0 &&
                         dy == 0)
                    angle = 90;

                else if (dx < 0 &&
                         dy > 0)
                    angle = 45;


                marker.transform.rotation =
                    Quaternion.Euler(
                        0,
                        0,
                        angle
                    );
            }


            previous =
                tile;
        }
    }


    public void CancelPreview()
    {
        ClearPathMarkers();

        previewTarget = null;
        currentPath = null;

        pendingResource = null;
        pendingInteraction = null;

        moving = false;
    }


    private List<GridStat>
        FindInteractionApproachPath(
            MapObject interaction)
    {
        if (interaction.InReach(this))
        {
            return new List<GridStat>();
        }


        GridStat target =
            grid.GetTile(
                interaction.gridPosition.x,
                interaction.gridPosition.y
            );


        if (target == null)
            return null;


        List<GridStat> best =
            null;


        int bestCost =
            int.MaxValue;


        foreach (
            GridStat approach
            in grid.GetNeighbours(target))
        {
            if (!approach.IsTraversable)
                continue;


            List<GridStat> path =
                Pathfinder.FindPath(
                    grid,
                    gridX,
                    gridY,
                    approach.x,
                    approach.y
                );


            if (path == null)
                continue;


            int cost =
                0;


            GridStat previous =
                grid.GetTile(
                    gridX,
                    gridY
                );


            foreach (
                GridStat step
                in path)
            {
                cost +=
                    GetMovementCost(
                        previous,
                        step
                    );

                previous =
                    step;
            }


            if (cost < bestCost)
            {
                best =
                    path;

                bestCost =
                    cost;
            }
        }


        return best;
    }


    private List<GridStat>
        FindResourceApproachPath(
            ResourceObject resource)
    {
        if (resource.Tile == null)
            return null;


        List<GridStat> best =
            null;


        int bestCost =
            int.MaxValue;


        foreach (
            GridStat approach
            in grid.GetNeighbours(
                resource.Tile))
        {
            if (!approach.IsTraversable ||
                !resource.CanCollectFrom(
                    approach))
            {
                continue;
            }


            List<GridStat> path =
                Pathfinder.FindPath(
                    grid,
                    gridX,
                    gridY,
                    approach.x,
                    approach.y
                );


            if (path == null ||
                path.Count == 0)
            {
                continue;
            }


            int cost =
                0;


            GridStat previous =
                grid.GetTile(
                    gridX,
                    gridY
                );


            foreach (
                GridStat step
                in path)
            {
                cost +=
                    GetMovementCost(
                        previous,
                        step
                    );

                previous =
                    step;
            }


            if (cost < bestCost)
            {
                best =
                    path;

                bestCost =
                    cost;
            }
        }


        return best;
    }


    private void CollectPendingResource()
    {
        MapObject interaction =
            pendingResource != null
                ? (MapObject)pendingResource
                : pendingInteraction;


        pendingResource =
            null;

        pendingInteraction =
            null;


        if (interaction != null)
        {
            interaction.Interact(
                this
            );
        }
    }


    private void ClearPathMarkers()
    {
        foreach (
            GameObject marker
            in pathMarkers)
        {
            if (marker != null)
            {
                Destroy(
                    marker
                );
            }
        }


        pathMarkers.Clear();
    }


    public void ConfirmMove()
    {
        if (!CanAct ||
            currentPath == null ||
            currentPath.Count == 0)
        {
            return;
        }


        pathIndex =
            0;

        moving =
            true;
    }


    private List<GridStat>
        TrimPathByMovementPoints(
            List<GridStat> path)
    {
        List<GridStat> availablePath =
            new List<GridStat>();


        int remaining =
            movementPoints;


        GridStat previous =
            grid.GetTile(
                gridX,
                gridY
            );


        foreach (
            GridStat tile
            in path)
        {
            if (tile == null ||
                !tile.IsTraversable)
            {
                break;
            }


            int cost =
                GetMovementCost(
                    previous,
                    tile
                );


            if (remaining < cost)
                break;


            remaining -=
                cost;


            availablePath.Add(
                tile
            );


            previous =
                tile;
        }


        return availablePath;
    }


    private int GetMovementCost(
        GridStat from,
        GridStat to)
    {
        if (to == null)
            return 0;


        int cost =
            to.movementCost;


        bool diagonal =
            from != null &&
            from.x != to.x &&
            from.y != to.y;


        if (diagonal)
        {
            cost =
                Mathf.CeilToInt(
                    cost * 1.4f
                );
        }


        return cost;
    }


    private void MoveAlongPath()
    {
        if (grid == null ||
            currentPath == null ||
            pathIndex >= currentPath.Count)
        {
            moving =
                false;

            UpdateGridPosition();

            return;
        }


        GridStat targetTile =
            currentPath[pathIndex];


        if (targetTile == null ||
            !targetTile.IsTraversable)
        {
            pendingResource =
                null;

            moving =
                false;

            return;
        }


        Vector3 target =
            targetTile.transform.position;


        transform.position =
            Vector3.MoveTowards(
                transform.position,
                target,
                moveSpeed *
                Time.deltaTime
            );


        if (Vector3.Distance(
                transform.position,
                target) < 0.01f)
        {
            GridStat previous =
                grid.GetTile(
                    gridX,
                    gridY
                );


            int cost =
                GetMovementCost(
                    previous,
                    targetTile
                );


            movementPoints -=
                cost;


            transform.position =
                target;


            gridX =
                targetTile.x;

            gridY =
                targetTile.y;


            GetComponent<
                HeroEncounter>()
                ?.BindPosition();


            MapObject mapObject =
                targetTile.castle;


            if (mapObject == null)
            {
                mapObject =
                    targetTile.objective;
            }


            if (mapObject == null)
            {
                mapObject =
                    targetTile
                        .GetComponentInChildren<
                            MapObject>();
            }


            if (mapObject != null)
            {
                mapObject.Interact(
                    this
                );
            }


            pathIndex++;


            if (pathIndex >=
                currentPath.Count)
            {
                moving =
                    false;

                CollectPendingResource();
            }
        }
    }


    private void UpdateGridPosition()
    {
        if (grid == null)
            return;


        Vector2Int position =
            grid.WorldToGrid(
                transform.position
            );


        gridX =
            position.x;

        gridY =
            position.y;


        GetComponent<
            HeroEncounter>()
            ?.BindPosition();


        Debug.Log(
            "HERO GRID: " +
            gridX +
            ", " +
            gridY
        );
    }


    public void ResetMovement()
    {
        movementPoints =
            maxMovementPoints;
    }
}