using System.Collections.Generic;
using UnityEngine;

// Mountain cells form one rock mass. Cardinal edges and diagonal notches reveal grass.
public static class MountainTerrainSprites
{
    private static readonly Dictionary<int,Sprite> cache=new Dictionary<int,Sprite>();
    private static Texture2D rock,grass;
    public static Sprite Get(GridStat tile)
    {
        if(rock==null)rock=Resources.Load<Texture2D>("StrategyTerrain/mountain-rock");
        if(grass==null)grass=Resources.Load<Texture2D>("StrategyTerrain/mountain-grass");
        if(rock==null||grass==null)return tile.grassSprites!=null&&tile.grassSprites.Length>0?tile.grassSprites[0]:null;
        int mask=0,index=0;
        foreach(Vector2Int direction in new[]{Vector2Int.up,Vector2Int.right,Vector2Int.down,Vector2Int.left,
            new Vector2Int(-1,1),new Vector2Int(1,1),new Vector2Int(1,-1),new Vector2Int(-1,-1)}) {
            GridStat next=tile.grid!=null?tile.grid.GetTile(tile.x+direction.x,tile.y+direction.y):null;
            if(next!=null&&next.tileType==GridStat.TileType.Mountain)mask|=1<<index;
            index++;
        }
        int variant=(tile.x&1)+2*(tile.y&1),key=mask+variant*256;
        if(cache.TryGetValue(key,out Sprite sprite)&&sprite!=null)return sprite;
        var texture=new Texture2D(32,32,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        for(int x=0;x<32;x++)for(int y=0;y<32;y++) {
            bool stone=Inside(x,y,mask);
            Color color=stone?rock.GetPixel((variant%2)*32+x,(variant/2)*32+y):grass.GetPixel(x,y);
            if(stone&&(!Inside(x-1,y,mask)||!Inside(x+1,y,mask)||!Inside(x,y-1,mask)||!Inside(x,y+1,mask)))color*=new Color(.66f,.67f,.64f,1);
            texture.SetPixel(x,y,color);
        }
        texture.Apply();sprite=Sprite.Create(texture,new Rect(0,0,32,32),Vector2.one*.5f,32);sprite.name="Mountain "+key;cache[key]=sprite;return sprite;
    }
    private static bool Inside(int x,int y,int mask)
    {
        // Outside the current cell continues seamlessly through a connected edge.
        bool n=(mask&1)!=0,e=(mask&2)!=0,s=(mask&4)!=0,w=(mask&8)!=0;
        int jitterX=(Mathf.Abs(x*7+3)%11)<4?1:0,jitterY=(Mathf.Abs(y*7+3)%11)<4?1:0;
        if(!n&&y>26-jitterX||!s&&y<5+jitterX||!e&&x>26-jitterY||!w&&x<5+jitterY)return false;
        // Rounded convex corners and concave diagonal cut-ins, like a terrain autotile.
        if(!n&&!w&&x<10&&y>21&&(x-10)*(x-10)+(y-21)*(y-21)>49)return false;
        if(!n&&!e&&x>21&&y>21&&(x-21)*(x-21)+(y-21)*(y-21)>49)return false;
        if(!s&&!w&&x<10&&y<10&&(x-10)*(x-10)+(y-10)*(y-10)>49)return false;
        if(!s&&!e&&x>21&&y<10&&(x-21)*(x-21)+(y-10)*(y-10)>49)return false;
        if(n&&w&&(mask&16)==0&&x<6&&y>25&&x*x+(31-y)*(31-y)<25)return false;
        if(n&&e&&(mask&32)==0&&x>25&&y>25&&(31-x)*(31-x)+(31-y)*(31-y)<25)return false;
        if(s&&e&&(mask&64)==0&&x>25&&y<6&&(31-x)*(31-x)+y*y<25)return false;
        if(s&&w&&(mask&128)==0&&x<6&&y<6&&x*x+y*y<25)return false;
        return true;
    }
}
