using TMPro;
using UnityEngine;

public class GridStat : MonoBehaviour
{
    public int visited = -1;
    public int x;
    public int y;
    public bool walkable = true;
    public TMP_Text coordinateText;
    public GridBehavior grid;
    public int movementCost;
    public bool canCastleSpawn = false;
    public GameObject castlePrefab;
    // Runtime link from the walkable entrance to the castle at the footprint centre.
    [System.NonSerialized] public Castle castle;
    [System.NonSerialized] public ResourceObject resource;
    [SerializeField] public MapObject blockingObject;
    [SerializeField] public MapObject objective;
    [SerializeField] public AdventureReward pickup;
    public bool IsTraversable => walkable && (resource == null || resource.IsCollected) && blockingObject == null;

    public enum TileType
    {
        Grass,
        Road,
        Mountain,
        Desert,
        Swamp,
        Snow,
        Forest,
        Water
    }

    public enum Objective
    {
        Castle
    }

    public Sprite castleSprite;
    
    public TileType tileType;
    
    public Sprite[] grassSprites;
    
    public Sprite roadCenter;    
    public Sprite roadTop;
    public Sprite roadBottom;
    public Sprite roadLeft;
    public Sprite roadRight;
    public Sprite roadTopLeft;
    public Sprite roadTopRight;
    public Sprite roadBottomLeft;
    public Sprite roadBottomRight;
    public Sprite roadBottomLeftRight;
    public Sprite roadTopLeftRight;
    public Sprite roadBottomTopRight;
    public Sprite roadBottomTopLeft;
    public Sprite roadBottomTopLeftRight;
    
    public Sprite forestCenter;
    public Sprite forestTop;
    public Sprite forestBottom;
    public Sprite forestLeft;
    public Sprite forestRight;
    public Sprite forestTopLeft;
    public Sprite forestTopRight;
    public Sprite forestBottomLeft;
    public Sprite forestBottomRight;
    public Sprite forestTree;
    
    public Sprite[] swampSprites;
    
    public Sprite waterCenter;    
    public Sprite waterTop;
    public Sprite waterBottom;
    public Sprite waterLeft;
    public Sprite waterRight;
    public Sprite waterTopLeft;
    public Sprite waterTopRight;
    public Sprite waterBottomLeft;
    public Sprite waterBottomRight;
    public Sprite waterDiagonalBottomRight;
    public Sprite waterDiagonalBottomLeft;
    public Sprite waterDiagonalTopRight;
    public Sprite waterDiagonalTopLeft;




    private SpriteRenderer spriteRenderer;
    
    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private int Variation(int count)
    {
        uint value = unchecked((uint)((grid != null ? grid.seed : 0) * 73856093 ^ x * 19349663 ^ y * 83492791));
        return (int)(value % (uint)count);
    }

    public void ApplyTileType()
    {
        switch (tileType)
        {
            case TileType.Grass:
                walkable = true;
                movementCost = 2;
                canCastleSpawn = true;
                if (grassSprites.Length > 0)
                    spriteRenderer.sprite =
                        AdventureTerrainSprites.Grass != null ? AdventureTerrainSprites.Grass : grassSprites[0];

                break;

            case TileType.Road:
                walkable = true;
                movementCost = 1;
                break;

            case TileType.Swamp:
                walkable = true;
                movementCost = 4;

                if (swampSprites.Length > 0)
                    spriteRenderer.sprite = swampSprites[Variation(swampSprites.Length)];

                break;

            case TileType.Water:
                walkable = false;
                movementCost = 999;
                break;

            case TileType.Forest:
                walkable = false;
                movementCost = 999;
                break;

            case TileType.Mountain:
                walkable = false;
                movementCost = 999;
                spriteRenderer.sprite = MountainTerrainSprites.Get(this);
                break;

            case TileType.Desert:
                walkable = true;
                movementCost = 3;
                break;

            case TileType.Snow:
                walkable = true;
                movementCost = 3;
                break;
        }
    }

    public GameObject BuildCastle()
    {
        if (castlePrefab == null)
            return null;

        return Instantiate(castlePrefab, transform.position, Quaternion.identity, transform);
    }

    public void UpdateSpriteByNeighbours()
    {
        if(spriteRenderer==null)spriteRenderer=GetComponent<SpriteRenderer>();
        if(tileType==TileType.Mountain)spriteRenderer.sprite=MountainTerrainSprites.Get(this);
        else if(tileType==TileType.Forest||tileType==TileType.Water||tileType==TileType.Road)spriteRenderer.sprite=AdventureTerrainSprites.Get(this);
    }

    public bool CheckTile(int checkX, int checkY, TileType tile)
    {
        GridStat neighbour = grid.GetTile(checkX, checkY);
        
        if(neighbour == null)
            return true;
        
        return neighbour.tileType != tile;
    }
    
    
    public void UpdateText()
    {
        //coordinateText.text = x + ", " + y + "\n" + tileType.ToString();
    }
}
