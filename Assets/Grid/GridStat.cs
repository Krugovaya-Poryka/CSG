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
                        grassSprites[Variation(grassSprites.Length)];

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
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (tileType == TileType.Mountain) spriteRenderer.sprite = MountainTerrainSprites.Get(this);
        if (tileType == TileType.Water)
        {
            UpdateWaterSprite();
        }

        if (tileType == TileType.Forest)
        {
            UpdateForestSprite();
        }
        if (tileType == TileType.Road)
        {
            UpdateRoadSprite();
        }
        
    }
    
    private void UpdateRoadSprite()
    {
        int mask = (Same(x, y + 1, TileType.Road) ? 1 : 0) |
            (Same(x + 1, y, TileType.Road) ? 2 : 0) |
            (Same(x, y - 1, TileType.Road) ? 4 : 0) |
            (Same(x - 1, y, TileType.Road) ? 8 : 0);
        switch (mask) {
            case 1: case 4: case 5: spriteRenderer.sprite = roadTop; break;
            case 2: case 8: case 10: case 0: spriteRenderer.sprite = roadCenter; break;
            case 3: spriteRenderer.sprite = roadTopRight; break;
            case 6: spriteRenderer.sprite = roadBottomRight; break;
            case 9: spriteRenderer.sprite = roadTopLeft; break;
            case 12: spriteRenderer.sprite = roadBottomLeft; break;
            case 7: spriteRenderer.sprite = roadBottomTopRight; break;
            case 11: spriteRenderer.sprite = roadTopLeftRight; break;
            case 13: spriteRenderer.sprite = roadBottomTopLeft; break;
            case 14: spriteRenderer.sprite = roadBottomLeftRight; break;
            case 15: spriteRenderer.sprite = roadBottomTopLeftRight; break;
        }
    }

    private bool Same(int checkX, int checkY, TileType type)
    {
        GridStat neighbour = grid != null ? grid.GetTile(checkX, checkY) : null;
        return neighbour != null && neighbour.tileType == type;
    }

    private void UpdateWaterSprite()
    {
        bool grassTop = CheckTile(x, y + 1, TileType.Water);
        bool grassBottom = CheckTile(x, y - 1, TileType.Water);
        bool grassLeft = CheckTile(x - 1, y, TileType.Water);
        bool grassRight = CheckTile(x + 1, y, TileType.Water);
        bool grassTopRight = CheckTile(x + 1, y + 1, TileType.Water);
        bool grassTopLeft = CheckTile(x - 1, y + 1, TileType.Water);
        bool grassBottomRight = CheckTile(x + 1, y - 1, TileType.Water);
        bool grassBottomLeft = CheckTile(x - 1, y - 1, TileType.Water);




        if (grassTop && grassLeft)
        {
            spriteRenderer.sprite = waterTopLeft;
            return;
        }

        if (grassTop && grassRight)
        {
            spriteRenderer.sprite = waterTopRight;
            return;
        }

        if (grassBottom && grassLeft)
        {
            spriteRenderer.sprite = waterBottomLeft;
            return;
        }

        if (grassBottom && grassRight)
        {
            spriteRenderer.sprite = waterBottomRight;
            return;
        }

        if (grassTop)
        {
            spriteRenderer.sprite = waterTop;
            return;
        }

        if (grassBottom)
        {
            spriteRenderer.sprite = waterBottom;
            return;
        }

        if (grassLeft)
        {
            spriteRenderer.sprite = waterLeft;
            return;
        }

        if (grassRight)
        {
            spriteRenderer.sprite = waterRight;
            return;
        }
        if (grassTopRight)
        {
            spriteRenderer.sprite = waterDiagonalTopRight;
            return;
        }

        if (grassTopLeft)
        {
            spriteRenderer.sprite = waterDiagonalTopLeft;
            return;
        }

        if (grassBottomRight)
        {
            spriteRenderer.sprite = waterDiagonalBottomRight;
            return;
        }

        if (grassBottomLeft)
        {
            spriteRenderer.sprite = waterDiagonalBottomLeft;
            return;
        }
        
        spriteRenderer.sprite = waterCenter;
    }
    
    
    private void UpdateForestSprite()
    {
        bool emptyTop = CheckTile(x, y + 1, TileType.Forest);
        bool emptyBottom = CheckTile(x, y - 1, TileType.Forest);
        bool emptyLeft = CheckTile(x - 1, y, TileType.Forest);
        bool emptyRight = CheckTile(x + 1, y, TileType.Forest);

        if (emptyRight && emptyBottom && emptyLeft && emptyTop)
        {
            spriteRenderer.sprite = forestTree;
            return;
        }
        
        if (emptyTop && emptyRight)
        {
            spriteRenderer.sprite = forestTopRight;
            return;
        }

        if (emptyBottom && emptyRight)
        {
            spriteRenderer.sprite = forestBottomRight;
            return;
        }

        if (emptyTop && emptyLeft)
        {
            spriteRenderer.sprite = forestTopLeft;
            return;
        }

        if (emptyBottom && emptyLeft)
        {
            spriteRenderer.sprite =  forestBottomLeft;
            return;
        }

        if (emptyTop)
        {
            spriteRenderer.sprite = forestTop;
            return;
        }

        if (emptyBottom)
        {
            spriteRenderer.sprite = forestBottom;
            return;
        }

        if (emptyLeft)
        {
            spriteRenderer.sprite = forestLeft;
            return;
        }

        if (emptyRight)
        {
            spriteRenderer.sprite = forestRight;
            return;
        }



        spriteRenderer.sprite = forestCenter;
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
