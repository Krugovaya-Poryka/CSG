using System.Collections.Generic;
using UnityEngine;

// Only the entrance is navigable. The visual can span the blocked footprint above it.
public class MapObjectiveFootprint : MonoBehaviour
{
    public Vector2Int bottomLeft,size,entrance;
    public GridBehavior grid;
    public MapObject objective;
    [SerializeField] private List<GridStat> tiles=new List<GridStat>();
    public void Bind(GridBehavior map,MapObject owner,Vector2Int origin,Vector2Int dimensions,Vector2Int doorway)
    {
        grid=map;objective=owner;bottomLeft=origin;size=dimensions;entrance=doorway;tiles.Clear();
        for(int x=0;x<size.x;x++)for(int y=0;y<size.y;y++) {
            var tile=grid.GetTile(origin.x+x,origin.y+y);tiles.Add(tile);
            tile.objective=owner;
            tile.walkable=new Vector2Int(tile.x,tile.y)==entrance;
            if(!tile.walkable)tile.blockingObject=owner;
        }
    }
    private void OnEnable(){foreach(var tile in tiles)if(tile!=null){tile.objective=objective;tile.walkable=new Vector2Int(tile.x,tile.y)==entrance;if(!tile.walkable)tile.blockingObject=objective;}}
    private void OnDisable(){
        foreach(var tile in tiles)if(tile!=null){
            if(tile.objective==objective)tile.objective=null;
            if(tile.blockingObject==objective)tile.blockingObject=null;
            // Consumed treasure locations leave traversable ground, never invisible blockers.
            tile.walkable=tile.tileType==GridStat.TileType.Grass||tile.tileType==GridStat.TileType.Road;
        }
    }
}
