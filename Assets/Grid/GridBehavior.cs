using System.Collections.Generic;
using UnityEngine;

public partial class GridBehavior : MonoBehaviour
{
    public int castleWidth = 3;
    public int castleHeight = 3;
    public int nextTeamId = 0;
    public GameObject heroPrefab;
    public GameObject resourcePrefab;
    
    [System.Serializable]
    public class CastleInfo
    {
        public Vector2Int bottomLeft;
        public Vector2Int entrance;
    }

    public List<CastleInfo> castleInfos = new List<CastleInfo>();
    [Header("Map")]
    public int seed = 1;
    public int rows = 10;
    public int columns = 10;
    public int scale = 1;
    public int castles = 2;
    
    public GameObject gridPrefab;
    public Vector2 leftBottomLocation = Vector2.zero;

    public GameObject[,] gridArray;

    [Header("Generation")]
    public float noiseScale = 0.05f;

#if UNITY_EDITOR
    // Recover cleared Inspector references in Play Mode without editing the scene.
    private void LoadDefaultPrefabs()
    {
        if (gridPrefab == null)
            gridPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Grid/Atile.prefab");
        if (heroPrefab == null)
            heroPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Grid/Player.prefab");
        if (resourcePrefab == null)
            resourcePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Grid/gold.prefab");
    }

    private void Reset()
    {
        LoadDefaultPrefabs();
    }
#endif

    private void Awake()
    {
#if UNITY_EDITOR
        LoadDefaultPrefabs();
#endif
        HeroDetailsPanel.EnsureExists();
        StrategyHUD.EnsureExists();
        TeamManager.EnsureExists();
        // Menu owns match settings; no scene reload or duplicate game systems.
    }

    public enum GenerationMode { HeroesZones, Simple }
    public GenerationMode generationMode;
    public int teamCount = 2;
    [SerializeField] private bool matchStarted;
    public bool MatchStarted { get => matchStarted; private set => matchStarted = value; }
    public IMapGenerationStrategy Strategy => generationMode == GenerationMode.Simple
        ? (IMapGenerationStrategy)new SimpleMapGenerationStrategy() : new HeroesZoneGenerationStrategy(teamCount);

    public void StartMatch(int size, int teams, int castleCount, int mapSeed)
    {
        if (MatchStarted) return;
        rows = columns = Mathf.Clamp(size, 32, 64);
        teamCount = Mathf.Clamp(teams, 2, 4);
        castles = Mathf.Clamp(castleCount, teamCount, 8);
        seed = mapSeed;
        if (gridPrefab == null || heroPrefab == null || resourcePrefab == null ||
            gridPrefab.GetComponent<GridStat>() == null || heroPrefab.GetComponent<HeroController>() == null ||
            resourcePrefab.GetComponent<ResourceObject>() == null || gridPrefab.GetComponent<GridStat>().castlePrefab == null)
        { Debug.LogError("Assign Grid, Hero and Resource prefabs before starting."); return; }
        TeamManager.Instance.teams.Clear();
        nextTeamId = 0;
        gridArray = new GameObject[columns, rows];
        GenerateGrid();
        MatchStarted = true;
        TeamManager.Instance.BeginMatch();
    }

    public void ReturnToMenu()
    {
        if (HeroSelectionManager.Instance != null) HeroSelectionManager.Instance.SelectHero(null);
        foreach (HeroController hero in FindObjectsByType<HeroController>(FindObjectsSortMode.None))
            if (hero.grid == this) { hero.gameObject.SetActive(false); Destroy(hero.gameObject); }
        foreach (Transform child in transform) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
        castleInfos.Clear();
        gridArray = null;
        MatchStarted = false;
        TeamManager.Instance.teams.Clear();
        TeamManager.Instance.winningTeamId = -1;
    }

    private void OnEnable()
    {
        // Unity does not serialize multidimensional arrays during an Editor script reload.
        // Rebind the live tiles instead of regenerating the map and its objects.
        if (!Application.isPlaying || gridArray != null || columns <= 0 || rows <= 0)
            return;
        gridArray = new GameObject[columns, rows];
        foreach (GridStat tile in GetComponentsInChildren<GridStat>(true))
            if (tile.grid == this && tile.x >= 0 && tile.x < columns && tile.y >= 0 && tile.y < rows)
                gridArray[tile.x, tile.y] = tile.gameObject;
    }

    private void GenerateGrid()
    {
        MapGenerationPlan plan = Strategy.Generate(columns, rows, castles, seed);
        for (int x = 0; x < columns; x++)
            for (int y = 0; y < rows; y++)
            {
                Vector2 position = leftBottomLocation + new Vector2(scale * x, scale * y);
                GameObject obj = Instantiate(gridPrefab, position, Quaternion.identity, transform);
                GridStat tile = obj.GetComponent<GridStat>();
                tile.x = x; tile.y = y; tile.grid = this;
                tile.tileType = plan.terrain[x, y];
                tile.ApplyTileType();
                gridArray[x, y] = obj;
            }
        for (int i = 0; i < plan.castles.Count; i++)
        {
            Vector2Int position = plan.castles[i];
            PlaceCastle(position.x, position.y, i < teamCount ? i : -1);
            if (i < teamCount) SpawnHero(castleInfos[i], i);
        }
        PopulateAdventure();
        UpdateAllTileSprites();
    }

    private void SpawnHero(CastleInfo castle, int teamId)
    {
        if (heroPrefab == null)
        {
            Debug.LogWarning("Hero Prefab is not assigned!");
            return;
        }

        GridStat spawnTile = GetTile(
            castle.entrance.x,
            castle.entrance.y - 1
        );

        if (spawnTile == null)
            return;

        GameObject heroObject = Instantiate(
            heroPrefab,
            spawnTile.transform.position,
            Quaternion.identity
        );

        HeroController hero =
            heroObject.GetComponent<HeroController>();

        if (hero == null)
        {
            Debug.LogError("Hero prefab has no HeroController!");
            return;
        }

        hero.grid = this;
        hero.teamId = teamId;
        hero.gridX = spawnTile.x; hero.gridY = spawnTile.y;
        heroObject.AddComponent<HeroEncounter>().BindPosition();
        heroObject.GetComponent<SpriteRenderer>().color = TeamColors.Get(teamId);
        HeroInventoryDemo demo = heroObject.GetComponent<HeroInventoryDemo>();
        if (demo != null) demo.enabled = false;
        if (hero.army != null) hero.army.heroName = "Hero " + (teamId + 1);
        if (TeamManager.Instance != null)
            TeamManager.Instance.RegisterHero(hero);
    }
    
    private void PlaceCastle(int startX, int startY, int teamId)
    {
        Vector2Int entrance = new Vector2Int(startX + castleWidth / 2, startY);

        for (int x = 0; x < castleWidth; x++)
        {
            for (int y = 0; y < castleHeight; y++)
            {
                GridStat tile = GetTile(startX + x, startY + y);
                tile.canCastleSpawn = false;
                tile.tileType = tile.x == entrance.x && tile.y == entrance.y ? GridStat.TileType.Road : GridStat.TileType.Grass; tile.ApplyTileType();

                if (tile.x == entrance.x && tile.y == entrance.y)
                {
                    tile.walkable = true;
                }
                else
                {
                    tile.walkable = false;
                }
            }
        }

        CastleInfo info = new CastleInfo
        {
            bottomLeft = new Vector2Int(startX, startY),
            entrance = entrance
        };

        castleInfos.Add(info);
        GridStat center = GetTile(startX + castleWidth / 2, startY + castleHeight / 2);

        GameObject castleObject = center.BuildCastle();

        if (castleObject == null)
            return;

        Castle castle = castleObject.GetComponent<Castle>();

        if (castle != null)
        {
            castle.teamId = teamId;
            TeamColors.Tint(castle.gameObject, teamId);
            castle.gridPosition = entrance;
            castle.entrance = GetTile(entrance.x, entrance.y);
            if (castle.entrance != null)
                castle.entrance.castle = castle;
            if (TeamManager.Instance != null)
                TeamManager.Instance.RegisterCastle(castle);
        }
        else
            Debug.LogError("Castle prefab has no Castle component!", castleObject);
    }
    
    
    private void UpdateAllTileSprites()
    {
        
        for (int x = 0; x < columns; x++)
        {
            for (int y = 0; y < rows; y++)
            {
                GridStat tile = GetTile(x, y);
                
                if (tile != null)
                    tile.UpdateSpriteByNeighbours();


            }
        }
    }
    
    public List<GridStat> GetRoadNeighbours(GridStat tile)
    {
        List<GridStat> neighbours = new List<GridStat>();

        GridStat up = GetTile(tile.x, tile.y + 1);
        GridStat down = GetTile(tile.x, tile.y - 1);
        GridStat left = GetTile(tile.x - 1, tile.y);
        GridStat right = GetTile(tile.x + 1, tile.y);

        if (up != null) neighbours.Add(up);
        if (down != null) neighbours.Add(down);
        if (left != null) neighbours.Add(left);
        if (right != null) neighbours.Add(right);

        return neighbours;
    }

    public GridStat GetTile(int x, int y)
    {
        if (gridArray == null || x < 0 || x >= columns || y < 0 || y >= rows)
        {
            return null;
        }

        if (gridArray[x, y] == null)
        {
            return null;
        }

        return gridArray[x, y].GetComponent<GridStat>();
    }

    public List<GridStat> GetNeighbours(GridStat tile)
    {
        List<GridStat> neighbours = new List<GridStat>();

        for (int offsetX = -1; offsetX <= 1; offsetX++)
        {
            for (int offsetY = -1; offsetY <= 1; offsetY++)
            {
                if (offsetX == 0 && offsetY == 0)
                    continue;

                int neighbourX = tile.x + offsetX;
                int neighbourY = tile.y + offsetY;

                GridStat neighbour =
                    GetTile(neighbourX, neighbourY);

                if (neighbour == null)
                    continue;

                if (offsetX != 0 && offsetY != 0)
                {
                    GridStat horizontal = GetTile(tile.x + offsetX, tile.y);

                    GridStat vertical = GetTile(tile.x, tile.y + offsetY);

                    if (horizontal == null || vertical == null || !horizontal.IsTraversable || !vertical.IsTraversable)
                    {
                        continue;
                    }
                }

                neighbours.Add(neighbour);
            }
        }

        return neighbours;
    }

    public Vector2Int WorldToGrid(Vector3 worldPosition)
    {
        int x = Mathf.RoundToInt(
            (worldPosition.x - leftBottomLocation.x) / scale
        );

        int y = Mathf.RoundToInt(
            (worldPosition.y - leftBottomLocation.y) / scale
        );

        return new Vector2Int(x, y);
    }
}
