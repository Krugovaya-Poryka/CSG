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
public static class AdventureMapValidation
{
    private const string Running="CSG.AdventureMapValidation";
    private static int ticks,configuration,stage,checks;
    private static readonly int[] seeds={11,12345,-37};
    private static readonly List<string> summaries=new List<string>();
    private static Vector2Int expected;
    private static int remaining;
    static AdventureMapValidation(){if(SessionState.GetBool(Running,false))EditorApplication.update+=Tick;}
    public static void Run(){SessionState.SetBool(Running,true);EditorSceneManager.OpenScene("Assets/Scenes/Map.unity");EditorApplication.update-=Tick;EditorApplication.update+=Tick;EditorApplication.EnterPlaymode();}
    private static void Check(bool condition,string message){if(!condition)throw new Exception(message);checks++;}
    private static void Tick(){
        if(!EditorApplication.isPlaying||EditorApplication.isCompiling||++ticks<12)return;ticks=0;
        try {
            var grid=UnityEngine.Object.FindAnyObjectByType<GridBehavior>();
            if(stage==0){
                if(configuration==10){Finish(null);return;}
                int group=configuration==9?0:configuration/3;
                grid.generationMode=configuration==9?GridBehavior.GenerationMode.Simple:GridBehavior.GenerationMode.HeroesZones;
                grid.StartMatch(new[]{32,48,64}[group],2+group,2+group,seeds[configuration%3]);stage=1;return;
            }
            var hero=TeamManager.Instance.GetTeam(0).heroes[0];
            if(stage==1){
                ValidateMap(grid);
                HeroSelectionManager.Instance.SelectHero(hero);
                GridStat target=null;foreach(var next in grid.GetRoadNeighbours(grid.GetTile(hero.gridX,hero.gridY)))if(next.IsTraversable){target=next;break;}
                Check(target!=null,"Starting hero can leave castle");
                expected=new Vector2Int(target.x,target.y);remaining=hero.movementPoints-target.movementCost;
                hero.PreviewPath(target);Check(!hero.IsMoving,"First click previews");hero.moveSpeed=100;hero.PreviewPath(target);Check(hero.IsMoving,"Second click starts movement");stage=2;return;
            }
            if(stage==2){
                if(hero.IsMoving)return;
                Check(new Vector2Int(hero.gridX,hero.gridY)==expected&&hero.movementPoints==remaining,"Preview/confirm movement preserved");
                ValidateGuards(grid,hero);
                grid.ReturnToMenu();configuration++;stage=0;return;
            }
        }catch(Exception e){Finish(e.ToString());}
    }
    private static void ValidateMap(GridBehavior grid){
        var guards=grid.GetComponentsInChildren<NeutralArmy>();var structures=grid.GetComponentsInChildren<MapObjectiveFootprint>();
        int expectedGuards=new[]{9,11,14}[configuration==9?0:configuration/3];
        Check(guards.Length==expectedGuards,$"Guard count actual={guards.Length}, expected={expectedGuards}");
        Check(structures.Length==guards.Length+grid.teamCount,"Free mine and guarded structures");
        Check(TeamManager.Instance.teams.Count==grid.teamCount&&grid.castleInfos.Count==grid.teamCount,"Starting teams/castles");
        foreach(var team in TeamManager.Instance.teams){
            Check(team.heroes.Count==1,"One starting hero");var army=team.heroes[0].army;
            Check(army!=null&&army.slots.Length==7&&army.slots[0].unitData==grid.startingMeleeUnit&&army.slots[0].count==8&&army.slots[1].unitData==grid.startingRangedUnit&&army.slots[1].count==4,"Existing HeroArmy: eight spearmen and four archers");
            Check(!string.IsNullOrEmpty(GridHeroArmyView.GetSlotText(army,0)),"Army visible through existing UI view");
            Check(team.heroes[0].transform.Find("Hero artwork").GetComponent<SpriteRenderer>().sprite==grid.heroMapSprite,"User's existing hero sprite replaces circle");
            Check(team.castles[0].GetComponent<OwnershipMarker>()!=null,"Castle ownership banner");
            var prefab=grid.gridPrefab.GetComponent<GridStat>().castlePrefab;
            Check(team.castles[0].GetComponent<SpriteRenderer>().sprite==prefab.GetComponent<SpriteRenderer>().sprite&&team.castles[0].transform.localScale==prefab.transform.localScale,"Original castle sprite and scale preserved");
        }
        var coordinates=new HashSet<Vector2Int>();int linked=0,weak=0,medium=0,strong=0;
        foreach(var structure in structures){
            Check(structure.size==new Vector2Int(3,3),"Large 3x3 objective");
            Check(structure.GetComponent<SpriteRenderer>().sprite!=null&&structure.GetComponent<SpriteRenderer>().color==Color.white,"Objective artwork present and not team tinted");
            for(int x=0;x<3;x++)for(int y=0;y<3;y++){
                var point=structure.bottomLeft+new Vector2Int(x,y);var tile=grid.GetTile(point.x,point.y);
                Check(coordinates.Add(point),"No overlapping footprints");Check(tile.objective==structure.objective,"Tile links to objective");
                if(point==structure.entrance)Check(tile.walkable,"Dedicated walkable entrance");
                else Check(!tile.IsTraversable&&!tile.walkable&&tile.tileType!=GridStat.TileType.Road,"Footprint blocks and excludes roads");
            }
            Check(structure.transform.Find("Ground shadow")==null,"No resource-style shadow on objectives");
            Check(grid.GetTile(structure.entrance.x,structure.entrance.y).tileType!=GridStat.TileType.Road,"No road into objective entrance");
            if(structure.objective.guard!=null){linked++;Check(structure.objective.guard.gridPosition==structure.entrance+Vector2Int.down,"Guard stands in front of sole entrance");Check(structure.GetComponent<GuardedObjectiveLink>()!=null,"Visible guard link");}
        }
        Check(linked==guards.Length,"Every generated guard linked explicitly");
        foreach(var guard in guards){
            var tile=grid.GetTile(guard.gridPosition.x,guard.gridPosition.y);Check(tile.blockingObject==guard&&!tile.IsTraversable&&tile.walkable,"Guard blocks otherwise usable terrain");
            Check(!coordinates.Contains(guard.gridPosition),"Guard outside objective footprint");
            var stack=guard.DisplayStack;Check(stack.unitData!=null&&stack.count>0,"Guard has existing HeroArmy data");
            var render=guard.transform.Find("Existing unit artwork").GetComponent<SpriteRenderer>();
            Check(render.enabled&&render.sprite==stack.unitData.idleSprite,"Encounter creature matches EXACT existing UnitData sprite");
            float oldScale=Mathf.Min(.95f/stack.unitData.idleSprite.bounds.size.x,1.1f/stack.unitData.idleSprite.bounds.size.y);
            Check(Mathf.Abs(render.transform.localScale.x-oldScale*2f)<.001f,"Encounter artwork exactly twice the previous scale");
            Check(guard.GetComponentInChildren<GroundShadow>()==null,"No oval shadow on encounters");
            if(guard.strength<25)weak++;else if(guard.strength<45)medium++;else strong++;
        }
        Check(weak==grid.teamCount&&medium>0&&strong>0,"Weak, medium and strong encounters");
        Check(NeutralArmy.HeroStrength(TeamManager.Instance.GetTeam(0).heroes[0])>=17&&NeutralArmy.HeroStrength(TeamManager.Instance.GetTeam(0).heroes[0])<45,"Starting army beats weak but not every guard");
        foreach(var resource in grid.GetComponentsInChildren<ResourceObject>())Check(resource.transform.Find("Ground shadow")!=null,"Pickup shadow");
        int forests=0,water=0,mountains=0,roads=0;
        for(int x=0;x<grid.columns;x++)for(int y=0;y<grid.rows;y++){
            var tile=grid.GetTile(x,y);var sprite=tile.GetComponent<SpriteRenderer>().sprite;Check(sprite!=null,"Every tile visible");
            if(tile.tileType==GridStat.TileType.Forest){forests++;Check(sprite.name.StartsWith("Forest ")&&!tile.IsTraversable,"Forest autotile and blocking");}
            if(tile.tileType==GridStat.TileType.Water){water++;Check(sprite.name.StartsWith("Water ")&&!tile.IsTraversable,"Water autotile and blocking");}
            if(tile.tileType==GridStat.TileType.Mountain){mountains++;Check(!tile.IsTraversable,"Mountain blocks");}
            if(tile.tileType==GridStat.TileType.Road){roads++;Check(tile.walkable&&tile.movementCost==1,"Road cost/walkability");}
        }
        Check(forests>0&&roads>0&&(configuration==9||water>0)&&mountains==0,"Forest/water/roads present and rocky patches removed");grid.VerifyAdventureReachability();
        string message=$"size={grid.rows}, teams={grid.teamCount}, seed={grid.seed}, guards={guards.Length} (weak {weak}, medium {medium}, strong {strong}), large objectives={structures.Length}, roads={roads}, forest={forests}, water={water}, mountain={mountains}";
        summaries.Add(message);Debug.Log(message);
        Capture(grid,"overview",new Vector3((grid.columns-1)/2f,(grid.rows-1)/2f,-10),grid.rows/2f+1,1024,1024);
        var strongGuard=Array.Find(guards,g=>g.DisplayStack.unitData==grid.neutralEliteUnit);
        Capture(grid,"angel-encounter",strongGuard.transform.position+new Vector3(0,1,-10),5,1280,800);
        var hero=TeamManager.Instance.GetTeam(0).heroes[0];Capture(grid,"start",hero.transform.position+new Vector3(2,2,-10),7,1280,800);
    }
    private static void ValidateGuards(GridBehavior grid,HeroController hero){
        var structures=grid.GetComponentsInChildren<MapObjectiveFootprint>();
        // Test every kind while its own guard is alive, standing at the exact entrance.
        foreach(var structure in structures)if(structure.objective.IsGuarded){
            Place(hero,structure.entrance);int gold=TeamManager.Instance.GetTeam(0).gold,items=hero.inventory.items.Count,xp=hero.experience,knowledge=hero.stats.knowledge;
            structure.objective.Interact(hero);
            Check(gold==TeamManager.Instance.GetTeam(0).gold&&items==hero.inventory.items.Count&&xp==hero.experience&&knowledge==hero.stats.knowledge,"Guarded objective refuses use");
            if(structure.objective is Mine mine)Check(mine.teamId==-1,"Guarded mine refuses capture");
        }
        var guards=grid.GetComponentsInChildren<NeutralArmy>();var weak=Array.Find(guards,g=>g.strength<25);var strong=Array.Find(guards,g=>g.strength>=45);
        Place(hero,strong.gridPosition+Vector2Int.down);hero.ResetMovement();strong.Interact(hero);Check(!strong.Defeated&&strong.gameObject.activeSelf&&hero.movementPoints==0,"Loss leaves guard and state intact");
        Place(hero,weak.gridPosition+Vector2Int.down);hero.ResetMovement();weak.Interact(hero);Check(weak.Defeated&&!weak.gameObject.activeSelf,"Winning removes actual neutral unit");
        var protectedSite=Array.Find(structures,f=>f.objective.guard==weak);Check(!protectedSite.objective.IsGuarded,"Explicit link unlocks objective");
        Place(hero,protectedSite.entrance);protectedSite.objective.Interact(hero);
        var freeMine=Array.Find(grid.GetComponentsInChildren<Mine>(),m=>m.guard==null);
        Place(hero,freeMine.gridPosition);freeMine.Interact(hero);Check(freeMine.teamId==0&&TeamManager.Instance.GetTeam(0).mines.Contains(freeMine),"Mine capture integrates existing team");
        var banner=freeMine.transform.Find("Ownership banner").GetComponent<SpriteRenderer>();Check(banner.color==TeamColors.Get(0)&&freeMine.GetComponent<SpriteRenderer>().color==Color.white,"Immediate ownership color without recoloring artwork");
    }
    private static void Place(HeroController hero,Vector2Int point){hero.CancelPreview();hero.gridX=point.x;hero.gridY=point.y;hero.transform.position=hero.grid.GetTile(point.x,point.y).transform.position;hero.GetComponent<HeroEncounter>().BindPosition();}
    private static void Capture(GridBehavior grid,string name,Vector3 position,float zoom,int width,int height){
        Camera cam=Camera.main;var saved=cam.transform.position;float oldZoom=cam.orthographicSize,oldAspect=cam.aspect;
        var rt=new RenderTexture(width,height,24);rt.Create();cam.transform.position=position;cam.orthographicSize=zoom;cam.aspect=(float)width/height;
        RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});
        var previous=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(width,height,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
        string folder=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"AdventureCaptures");Directory.CreateDirectory(folder);File.WriteAllBytes(Path.Combine(folder,$"map-{grid.rows}-seed-{grid.seed}-{name}.png"),image.EncodeToPNG());
        RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(image);rt.Release();UnityEngine.Object.DestroyImmediate(rt);cam.transform.position=saved;cam.orthographicSize=oldZoom;cam.aspect=oldAspect;
    }
    private static void Finish(string error){SessionState.SetBool(Running,false);EditorApplication.update-=Tick;string result=error==null?$"PASS: {checks} assertions across nine Heroes maps plus one Simple map in real rendered Play Mode.":"FAIL: "+error;
        File.WriteAllText(Path.Combine(Directory.GetParent(Application.dataPath).FullName,"AdventureMap-validation.txt"),result+"\n"+string.Join("\n",summaries));Debug.Log(result);EditorApplication.Exit(error==null?0:1);}
}
#endif
