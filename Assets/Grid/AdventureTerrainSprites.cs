using System.Collections.Generic;
using UnityEngine;

// Quarter-tile composition covers all cardinal and diagonal cases, including narrow strips.
public static class AdventureTerrainSprites
{
    private static Texture2D source;
    private static readonly Dictionary<int,Sprite> cache=new Dictionary<int,Sprite>();
    public static Sprite Grass {
        get { Load();if(source==null)return null; if(!cache.TryGetValue(-1,out var sprite)||sprite==null){sprite=Sprite.Create(source,new Rect(0,0,16,16),Vector2.one*.5f,16);cache[-1]=sprite;}return sprite; }
    }
    private static void Load(){if(source==null)source=Resources.Load<Texture2D>("StrategyTerrain/terrain-source");}
    public static Sprite Get(GridStat tile)
    {
        Load();if(source==null)return null;
        int mask=0,bit=0;
        foreach(var offset in new[]{Vector2Int.up,Vector2Int.right,Vector2Int.down,Vector2Int.left,new Vector2Int(-1,1),new Vector2Int(1,1),new Vector2Int(1,-1),new Vector2Int(-1,-1)}) {
            var next=tile.grid.GetTile(tile.x+offset.x,tile.y+offset.y);if(next!=null&&next.tileType==tile.tileType)mask|=1<<bit;bit++;
        }
        int row=tile.tileType==GridStat.TileType.Forest?0:tile.tileType==GridStat.TileType.Water?1:2,key=mask+row*256;
        if(cache.TryGetValue(key,out var sprite)&&sprite!=null)return sprite;
        var texture=new Texture2D(16,16,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        for(int x=0;x<16;x++)for(int y=0;y<16;y++) {
            bool west=x<8,north=y>=8;
            bool vertical=(mask&(north?1:4))!=0,horizontal=(mask&(west?8:2))!=0;
            int edge=0;
            if(!vertical&&!horizontal)edge=north?(west?5:6):(west?8:7);
            else if(!vertical)edge=north?1:3;
            else if(!horizontal)edge=west?4:2;
            int diagonal=north?(west?16:32):(west?128:64);
            if(row==2&&vertical&&horizontal&&(mask&diagonal)!=0)edge=9;
            if(row==0&&mask==0)edge=9;
            Color color=source.GetPixel(edge*16+x,source.height-16-row*16+y);
            // Diagonal gaps are explicit: don't leave a square center tile across a missing corner.
            int dx=west?x:15-x,dy=north?15-y:y;
            if(row!=2&&vertical&&horizontal&&(mask&diagonal)==0&&dx*dx+dy*dy<20)color=source.GetPixel(x,y);
            texture.SetPixel(x,y,color);
        }
        texture.Apply();sprite=Sprite.Create(texture,new Rect(0,0,16,16),Vector2.one*.5f,16);sprite.name=(row==0?"Forest ":row==1?"Water ":"Road ")+mask;cache[key]=sprite;return sprite;
    }
}
