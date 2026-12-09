#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
[InitializeOnLoad]
public static class ApprovedTerrainValidation
{
    private const string Running="CSG.ApprovedTerrainValidation";
    private static int ticks,configuration,stage,checks;
    private static readonly int[] seeds={11,12345,-37};
    private static readonly List<string> results=new List<string>();
    static ApprovedTerrainValidation(){if(SessionState.GetBool(Running,false))EditorApplication.update+=Tick;}
    public static void Run(){SessionState.SetBool(Running,true);EditorSceneManager.OpenScene("Assets/Scenes/Map.unity");EditorApplication.update-=Tick;EditorApplication.update+=Tick;EditorApplication.EnterPlaymode();}
    private static void Check(bool condition,string message){if(!condition)throw new Exception(message);checks++;}
    private static void Tick(){
        if(!EditorApplication.isPlaying||EditorApplication.isCompiling||++ticks<12)return;ticks=0;
        try {
            var grid=UnityEngine.Object.FindAnyObjectByType<GridBehavior>();
            if(stage==0){
                if(checks==0) ValidatePlans();
                if(configuration==9){Finish(null);return;}
                grid.StartMatch(new[]{32,48,64}[configuration/3],2+configuration/3,2+configuration/3,seeds[configuration%3]);stage=1;return;
            }
            int roads=0,mountains=0;
            GridStat first=null;
            for(int x=0;x<grid.columns;x++)for(int y=0;y<grid.rows;y++){
                GridStat tile=grid.GetTile(x,y);
                if(tile.tileType==GridStat.TileType.Road){roads++;if(first==null)first=tile;Check(tile.walkable&&tile.movementCost==1,"Road walkability/cost");Check(tile.GetComponent<SpriteRenderer>().sprite!=null,"Road texture");}
                if(tile.tileType==GridStat.TileType.Mountain){mountains++;Check(!tile.walkable&&!tile.IsTraversable,"Mountain blocks movement");Check(tile.GetComponent<SpriteRenderer>().sprite.name.StartsWith("Mountain "),"Mountain uses neighbor-based texture");}
            }
            Check(mountains>0&&roads>0,"Generated both terrain types");
            var reached=new HashSet<GridStat>{first};var queue=new Queue<GridStat>();queue.Enqueue(first);
            while(queue.Count>0){var tile=queue.Dequeue();foreach(var next in grid.GetRoadNeighbours(tile))if(next.tileType==GridStat.TileType.Road&&reached.Add(next))queue.Enqueue(next);}
            Check(reached.Count==roads,"Single connected cardinal road network");
            foreach(var castle in grid.castleInfos)Check(reached.Contains(grid.GetTile(castle.entrance.x,castle.entrance.y)),"Castle entrance connected");
            // No staircase: every two-connection bend must join straight segments, not alternate at every tile.
            int stairSteps=0;
            foreach(var tile in reached){int horizontal=0,vertical=0;foreach(var next in grid.GetRoadNeighbours(tile))if(reached.Contains(next)){if(next.x==tile.x)vertical++;else horizontal++;}
                if(horizontal==1&&vertical==1){foreach(var next in grid.GetRoadNeighbours(tile))if(reached.Contains(next)){int h=0,v=0;foreach(var other in grid.GetRoadNeighbours(next))if(reached.Contains(other)){if(other.x==next.x)v++;else h++;}if(h==1&&v==1)stairSteps++;}}}
            Check(stairSteps==0,"No alternating stair-step bends");
            Capture(grid,"overview",new Vector3((grid.columns-1)*.5f,(grid.rows-1)*.5f,-10),grid.rows*.5f+1,1024,1024);
            Capture(grid,"mountains",new Vector3(grid.columns/3f,grid.rows*2/3f,-10),6,1280,800);
            ValidateMountainEdges(grid);
            string result=$"size={grid.rows}, teams={grid.teamCount}, seed={grid.seed}, roads={roads}, mountains={mountains}, connected=true";results.Add(result);Debug.Log(result);
            grid.ReturnToMenu();configuration++;stage=0;
        }catch(Exception e){Finish(e.ToString());}
    }
    private static void ValidatePlans(){
        foreach(int size in new[]{32,48,64})foreach(int count in new[]{2,3,4,5,6,7,8})foreach(int seed in seeds){
            var plan=new HeroesZoneGenerationStrategy(Mathf.Min(count,4)).Generate(size,size,count,seed);
            var roads=new HashSet<Vector2Int>();
            for(int x=0;x<size;x++)for(int y=0;y<size;y++)if(plan.terrain[x,y]==GridStat.TileType.Road)roads.Add(new Vector2Int(x,y));
            var reached=new HashSet<Vector2Int>();var queue=new Queue<Vector2Int>();var start=plan.castles[0]+Vector2Int.right;queue.Enqueue(start);reached.Add(start);
            while(queue.Count>0){var point=queue.Dequeue();foreach(var d in new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right})if(roads.Contains(point+d)&&reached.Add(point+d))queue.Enqueue(point+d);}
            Check(reached.Count==roads.Count,$"Plan roads connected: size={size}, castles={count}, seed={seed}");
            foreach(var castle in plan.castles)Check(reached.Contains(castle+Vector2Int.right),"Planned castle connected");
        }
    }
    private static void ValidateMountainEdges(GridBehavior grid){
        GridStat tile=grid.GetTile(2,2),east=grid.GetTile(3,2),north=grid.GetTile(2,3),diagonal=grid.GetTile(3,3);
        foreach(var cell in new[]{tile,east,north,diagonal}){cell.tileType=GridStat.TileType.Mountain;cell.ApplyTileType();}
        tile.UpdateSpriteByNeighbours();var connected=tile.GetComponent<SpriteRenderer>().sprite;
        east.tileType=GridStat.TileType.Grass;east.ApplyTileType();tile.UpdateSpriteByNeighbours();
        Check(connected!=tile.GetComponent<SpriteRenderer>().sprite,"Texture changes when adjacent mountain is removed");
        east.tileType=GridStat.TileType.Mountain;east.ApplyTileType();diagonal.tileType=GridStat.TileType.Grass;diagonal.ApplyTileType();tile.UpdateSpriteByNeighbours();
        Check(connected!=tile.GetComponent<SpriteRenderer>().sprite,"Diagonal notch changes with corner neighbor");
    }
    private static void Capture(GridBehavior grid,string label,Vector3 position,float zoom,int width,int height){
        Camera cam=Camera.main;var saved=cam.transform.position;float oldZoom=cam.orthographicSize,oldAspect=cam.aspect;
        var rt=new RenderTexture(width,height,24);rt.Create();cam.transform.position=position;cam.orthographicSize=zoom;cam.aspect=(float)width/height;
        RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});
        var previous=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(width,height,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
        string folder=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"ApprovedCaptures");Directory.CreateDirectory(folder);File.WriteAllBytes(Path.Combine(folder,$"map-{grid.rows}-seed-{grid.seed}-{label}.png"),image.EncodeToPNG());
        RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(image);rt.Release();UnityEngine.Object.DestroyImmediate(rt);cam.transform.position=saved;cam.orthographicSize=oldZoom;cam.aspect=oldAspect;
    }
    private static void Finish(string error){SessionState.SetBool(Running,false);EditorApplication.update-=Tick;string result=error==null?$"PASS: {checks} assertions, nine rendered Play Mode maps, approved straight roads and adaptive mountain terrain.":"FAIL: "+error;
        File.WriteAllText(Path.Combine(Directory.GetParent(Application.dataPath).FullName,"ApprovedTerrain-validation.txt"),result+"\n"+string.Join("\n",results));Debug.Log(result);EditorApplication.Exit(error==null?0:1);}
}
#endif
