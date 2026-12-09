using System.Collections.Generic;
using UnityEngine;

// Clearings and neutral reward sites are designed first, then connected through terrain.
public sealed class HeroesZoneGenerationStrategy : IMapGenerationStrategy
{
    private readonly int teams;
    public HeroesZoneGenerationStrategy(int teamCount = 4) { teams = Mathf.Clamp(teamCount, 2, 4); }
    public MapGenerationPlan Generate(int width, int height, int castles, int seed)
    {
        var plan = new MapGenerationPlan(width, height);
        var random = new System.Random(seed);
        plan.ConnectCastles(castles); // Retain the established, separated castle anchors.
        for (int x = 0; x < width; x++) for (int y = 0; y < height; y++) plan.terrain[x,y] = GridStat.TileType.Forest;
        var footprints = new HashSet<Vector2Int>();
        foreach (Vector2Int castle in plan.castles)
            for (int dx = 0; dx < 3; dx++) for (int dy = 0; dy < 3; dy++)
                if (dx != 1 || dy != 0) footprints.Add(castle + new Vector2Int(dx,dy));
        // Coherent lakes and rocky ridges occupy the wilderness between clearings.
        Ellipse(plan, new Vector2Int(width * 3 / 4 + random.Next(-2,3), height / 3), Mathf.Max(2,width/10), Mathf.Max(2,height/8), GridStat.TileType.Water);
        random.Next(-2,3); // Keep the established seed stream; rocky regions are disabled at the user's request.
        Vector2Int hub = new Vector2Int(width/2 + random.Next(-1,2), height/2 + random.Next(-1,2));
        plan.neutralCenters.Add(hub);
        int radius = Mathf.Max(6, width / 5);
        Ellipse(plan, hub, radius, radius, GridStat.TileType.Grass);
        // Separate neutral side clearings create destinations off the main road network.
        plan.neutralCenters.Add(new Vector2Int(width/2, 3));
        plan.neutralCenters.Add(new Vector2Int(width/2, height-4));
        foreach (Vector2Int center in plan.neutralCenters)
            Ellipse(plan, center, Mathf.Max(4,width/10), Mathf.Max(3,height/12), GridStat.TileType.Grass);
        foreach (Vector2Int castle in plan.castles)
            Ellipse(plan, castle + new Vector2Int(1,-1), Mathf.Max(5,width/7), Mathf.Max(5,height/8), GridStat.TileType.Grass);
        var used = new HashSet<Vector2Int>();
        for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)used.Add(hub+new Vector2Int(x,y));
        foreach(var castle in plan.castles)
            for(int x=-2;x<=4;x++)for(int y=-2;y<=4;y++)used.Add(castle+new Vector2Int(x,y));
        // Reserve all large destinations before any road is carved.
        for(int team=0;team<teams;team++) {
            Vector2Int castle=plan.castles[team];
            int direction=castle.x<width/2?1:-1;
            AddSite(plan,castle+new Vector2Int(direction*5,-1),MapGenerationPlan.SiteKind.Mine,used,footprints,random,team,0,1);
            Vector2Int weak=castle+new Vector2Int(direction*6,castle.y<height/2?5:-6);
            AddSite(plan,weak,team%2==0?MapGenerationPlan.SiteKind.Treasure:MapGenerationPlan.SiteKind.Cache,
                used,footprints,random,-1,14+random.Next(4),1);
        }
        int siteCount=Mathf.Max(5,teams+width/16);
        var kinds=new[]{MapGenerationPlan.SiteKind.Mine,MapGenerationPlan.SiteKind.Artifact,MapGenerationPlan.SiteKind.Treasure,MapGenerationPlan.SiteKind.Cache,MapGenerationPlan.SiteKind.Shrine,MapGenerationPlan.SiteKind.Well};
        for(int i=0;i<siteCount;i++) {
            float angle=i*Mathf.PI*2/siteCount+.35f;
            Vector2Int desired=hub+new Vector2Int(Mathf.RoundToInt(Mathf.Cos(angle)*(radius-1)),Mathf.RoundToInt(Mathf.Sin(angle)*(radius-1)));
            bool strong=i%3==1;
            AddSite(plan,desired,kinds[i%kinds.Length],used,footprints,random,-1,(strong?48:29)+random.Next(7)+(width-32)/8,strong?3:2);
        }
        for(int i=1;i<plan.neutralCenters.Count;i++)
            AddSite(plan,plan.neutralCenters[i]+Vector2Int.right*2,i==1?MapGenerationPlan.SiteKind.Mine:MapGenerationPlan.SiteKind.Shrine,
                used,footprints,random,-1,36+random.Next(6)+(width-32)/8,2);
        // Roads connect castles and neutral regions, never a structure's doorway/guard apron.
        var roadBlocked=new HashSet<Vector2Int>(footprints);
        foreach(var site in plan.sites) {
            roadBlocked.Add(site.position);roadBlocked.Add(site.guardPosition);roadBlocked.Add(site.guardPosition+Vector2Int.down);
            plan.Paint(site.position.x,site.position.y,GridStat.TileType.Grass);
            plan.Paint(site.guardPosition.x,site.guardPosition.y,GridStat.TileType.Grass);
        }
        foreach(var castle in plan.castles)Connect(plan,castle+Vector2Int.right,hub,roadBlocked);
        foreach(var center in plan.neutralCenters)if(!roadBlocked.Contains(center))Connect(plan,center,hub,roadBlocked);
        RepairRoadConnections(plan,roadBlocked);
        foreach(var site in plan.sites)CarveGrassApproach(plan,site.guardPosition,footprints);
        for(int pass=0;pass<2;pass++) {
            var thin=new List<Vector2Int>();
            for(int x=1;x<width-1;x++)for(int y=1;y<height-1;y++)if(plan.terrain[x,y]==GridStat.TileType.Forest){
                int mask=0,count=0;
                for(int i=0;i<4;i++)if(plan.terrain[x+Directions[i].x,y+Directions[i].y]==GridStat.TileType.Forest){mask|=1<<i;count++;}
                if(count<=1||mask==5||mask==10)thin.Add(new Vector2Int(x,y));
            }
            foreach(var p in thin)plan.Paint(p.x,p.y,GridStat.TileType.Grass);
        }
        var isolated=new List<Vector2Int>();
        for(int x=1;x<width-1;x++)for(int y=1;y<height-1;y++) {
            var type=plan.terrain[x,y];if(type!=GridStat.TileType.Mountain&&type!=GridStat.TileType.Water)continue;
            bool connected=false;foreach(var d in Directions)if(plan.terrain[x+d.x,y+d.y]==type)connected=true;
            if(!connected)isolated.Add(new Vector2Int(x,y));
        }
        foreach(var p in isolated)plan.Paint(p.x,p.y,GridStat.TileType.Grass);
        return plan;
    }
    private static void CarveGrassApproach(MapGenerationPlan plan,Vector2Int start,HashSet<Vector2Int> blocked)
    {
        var open=new SortedDictionary<int,Queue<Vector2Int>>();var costs=new Dictionary<Vector2Int,int>();var parent=new Dictionary<Vector2Int,Vector2Int>();
        open[0]=new Queue<Vector2Int>();open[0].Enqueue(start);costs[start]=0;Vector2Int end=start;bool found=false;
        while(open.Count>0){int priority=0;Queue<Vector2Int> bucket=null;foreach(var pair in open){priority=pair.Key;bucket=pair.Value;break;}
            var point=bucket.Dequeue();if(bucket.Count==0)open.Remove(priority);if(costs[point]!=priority)continue;
            if(plan.terrain[point.x,point.y]==GridStat.TileType.Road){end=point;found=true;break;}
            foreach(var d in Directions){var next=point+d;if(next.x<1||next.y<1||next.x>=plan.Width-1||next.y>=plan.Height-1||blocked.Contains(next))continue;
                var type=plan.terrain[next.x,next.y];int value=priority+(type==GridStat.TileType.Grass||type==GridStat.TileType.Road?1:type==GridStat.TileType.Water?30:8);
                if(costs.TryGetValue(next,out int old)&&old<=value)continue;costs[next]=value;parent[next]=point;if(!open.TryGetValue(value,out var q)){q=new Queue<Vector2Int>();open[value]=q;}q.Enqueue(next);
            }
        }
        if(!found)throw new System.InvalidOperationException("No grass approach for objective");
        for(var point=end;point!=start;point=parent[point])if(plan.terrain[point.x,point.y]!=GridStat.TileType.Road)plan.Paint(point.x,point.y,GridStat.TileType.Grass);
        plan.Paint(start.x,start.y,GridStat.TileType.Grass);
    }
    private static readonly Vector2Int[] Directions={Vector2Int.up,Vector2Int.right,Vector2Int.down,Vector2Int.left};
    private static void RepairRoadConnections(MapGenerationPlan plan,HashSet<Vector2Int> blocked)
    {
        // Usually the straight segments already join. Repair only an isolated branch.
        while(true){
            var connected=new HashSet<Vector2Int>();var queue=new Queue<Vector2Int>();
            Vector2Int root=plan.castles[0]+Vector2Int.right;connected.Add(root);queue.Enqueue(root);
            while(queue.Count>0){var p=queue.Dequeue();foreach(var d in Directions){var n=p+d;if(n.x>=0&&n.y>=0&&n.x<plan.Width&&n.y<plan.Height&&plan.terrain[n.x,n.y]==GridStat.TileType.Road&&connected.Add(n))queue.Enqueue(n);}}
            Vector2Int isolated=new Vector2Int(-1,-1);
            for(int x=0;x<plan.Width&&isolated.x<0;x++)for(int y=0;y<plan.Height;y++)
                if(plan.terrain[x,y]==GridStat.TileType.Road&&!connected.Contains(new Vector2Int(x,y))){isolated=new Vector2Int(x,y);break;}
            if(isolated.x<0)return;
            // Direction is part of the state: bends cost extra, so repairs stay straight.
            var open=new SortedDictionary<int,Queue<Vector3Int>>();
            var costs=new Dictionary<Vector3Int,int>();var parent=new Dictionary<Vector3Int,Vector3Int>();
            Vector3Int start=new Vector3Int(isolated.x,isolated.y,4),end=start;
            open[0]=new Queue<Vector3Int>();open[0].Enqueue(start);costs[start]=0;bool found=false;
            while(open.Count>0){
                int priority=0;Queue<Vector3Int> bucket=null;
                foreach(var pair in open){priority=pair.Key;bucket=pair.Value;break;}
                var state=bucket.Dequeue();if(bucket.Count==0)open.Remove(priority);
                if(costs[state]!=priority)continue;
                if(connected.Contains(new Vector2Int(state.x,state.y))){end=state;found=true;break;}
                for(int i=0;i<4;i++){
                    var point=new Vector2Int(state.x,state.y)+Directions[i];
                    if(point.x<1||point.y<1||point.x>=plan.Width-1||point.y>=plan.Height-1||blocked.Contains(point))continue;
                    var next=new Vector3Int(point.x,point.y,i);
                    int cost=priority+(plan.terrain[point.x,point.y]==GridStat.TileType.Road?1:10)+(state.z!=4&&state.z!=i?40:0);
                    if(costs.TryGetValue(next,out int previous)&&previous<=cost)continue;
                    costs[next]=cost;parent[next]=state;
                    if(!open.TryGetValue(cost,out var q)){q=new Queue<Vector3Int>();open[cost]=q;}q.Enqueue(next);
                }
            }
            if(!found)throw new System.InvalidOperationException("Cannot connect approved straight road branch.");
            for(var state=end;state!=start;state=parent[state]){
                var point=new Vector2Int(state.x,state.y);
                foreach(var d in Directions){var n=point+d;if(!blocked.Contains(n)&&plan.terrain[n.x,n.y]!=GridStat.TileType.Road)plan.Paint(n.x,n.y,GridStat.TileType.Grass);}
                plan.Paint(point.x,point.y,GridStat.TileType.Road);
            }
        }
    }
    private static void Ellipse(MapGenerationPlan plan, Vector2Int center, int rx, int ry, GridStat.TileType type)
    {
        for (int x=-rx;x<=rx;x++) for (int y=-ry;y<=ry;y++)
            if ((float)x*x/(rx*rx)+(float)y*y/(ry*ry)<=1f) plan.Paint(center.x+x,center.y+y,type);
    }
    private static void Connect(MapGenerationPlan plan, Vector2Int from, Vector2Int to, HashSet<Vector2Int> footprints)
    {
        // Straight orthogonal segments: one road tile wide, with a grass verge.
        var path = new List<Vector2Int>();
        Vector2Int point=from;
        path.Add(point);
        // Castle/object entrances first step south, outside their footprint.
        if(footprints.Contains(point+Vector2Int.up)) { point+=Vector2Int.down;path.Add(point); }
        int roadY=point.y;
        bool horizontalBlocked=false;
        for(int x=Mathf.Min(point.x,to.x);x<=Mathf.Max(point.x,to.x);x++)
            if(footprints.Contains(new Vector2Int(x,roadY)))horizontalBlocked=true;
        if(horizontalBlocked) {
            int candidate=roadY;
            for(int offset=1;offset<plan.Height;offset++) {
                bool found=false;
                foreach(int y in new[]{roadY-offset,roadY+offset}) {
                    if(y<1||y>=plan.Height-1)continue;
                    bool clear=true;
                    for(int x=Mathf.Min(point.x,to.x);x<=Mathf.Max(point.x,to.x);x++)if(footprints.Contains(new Vector2Int(x,y)))clear=false;
                    for(int row=Mathf.Min(point.y,y);row<=Mathf.Max(point.y,y);row++)if(footprints.Contains(new Vector2Int(point.x,row)))clear=false;
                    if(clear){candidate=y;found=true;break;}
                }
                if(found)break;
            }
            while(point.y!=candidate){point.y+=System.Math.Sign(candidate-point.y);path.Add(point);}
        }
        int routeX=to.x;
        bool columnBlocked=false;
        for(int y=Mathf.Min(point.y,to.y);y<=Mathf.Max(point.y,to.y);y++)if(footprints.Contains(new Vector2Int(routeX,y)))columnBlocked=true;
        if(columnBlocked) {
            for(int offset=1;offset<plan.Width;offset++) {
                bool found=false;
                foreach(int candidate in new[]{to.x-offset,to.x+offset}) {
                    if(candidate<1||candidate>=plan.Width-1)continue;
                    bool clear=true;
                    for(int y=Mathf.Min(point.y,to.y);y<=Mathf.Max(point.y,to.y);y++)if(footprints.Contains(new Vector2Int(candidate,y)))clear=false;
                    for(int x=Mathf.Min(point.x,candidate);x<=Mathf.Max(point.x,candidate);x++)if(footprints.Contains(new Vector2Int(x,point.y)))clear=false;
                    for(int x=Mathf.Min(to.x,candidate);x<=Mathf.Max(to.x,candidate);x++)if(footprints.Contains(new Vector2Int(x,to.y)))clear=false;
                    if(clear){routeX=candidate;found=true;break;}
                }
                if(found)break;
            }
        }
        while(point.x!=routeX){point.x+=System.Math.Sign(routeX-point.x);path.Add(point);}
        while(point.y!=to.y){point.y+=System.Math.Sign(to.y-point.y);path.Add(point);}
        while(point.x!=to.x){point.x+=System.Math.Sign(to.x-point.x);path.Add(point);}
        foreach(Vector2Int p in path) {
            foreach(Vector2Int d in new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right})
                if(!footprints.Contains(p+d) && plan.terrain[p.x+d.x,p.y+d.y]!=GridStat.TileType.Road) plan.Paint(p.x+d.x,p.y+d.y,GridStat.TileType.Grass);
        }
        foreach(Vector2Int p in path) if(!footprints.Contains(p)) plan.Paint(p.x,p.y,GridStat.TileType.Road);
    }

    private static void AddSite(MapGenerationPlan plan,Vector2Int desired,MapGenerationPlan.SiteKind kind,
        HashSet<Vector2Int> used,HashSet<Vector2Int> blocked,System.Random random,int startingTeam,int strength,int tier)
    {
        Vector2Int size=new Vector2Int(3,3);
        // Search deterministically for space for the structure, its entrance and guard apron.
        for(int radius=0;radius<plan.Width;radius++)for(int dx=-radius;dx<=radius;dx++)for(int dy=-radius;dy<=radius;dy++) {
            if(Mathf.Abs(dx)+Mathf.Abs(dy)!=radius)continue;
            Vector2Int entrance=desired+new Vector2Int(dx,dy),origin=entrance-Vector2Int.right,guard=entrance+Vector2Int.down;
            if(origin.x<1||origin.y<2||origin.x+size.x>=plan.Width-1||origin.y+size.y>=plan.Height-1)continue;
            bool free=true;
            for(int x=-1;x<=size.x;x++)for(int y=-1;y<=size.y;y++)if(used.Contains(origin+new Vector2Int(x,y)))free=false;
            for(int x=-1;x<=size.x;x++)for(int y=-1;y<=size.y;y++) {
                var type=plan.terrain[origin.x+x,origin.y+y];
                if(type==GridStat.TileType.Water||type==GridStat.TileType.Mountain)free=false;
            }
            if(!free)continue;
            for(int x=-1;x<=size.x;x++)for(int y=-1;y<=size.y;y++) {
                var point=origin+new Vector2Int(x,y);used.Add(point);plan.Paint(point.x,point.y,GridStat.TileType.Grass);
            }
            for(int x=0;x<size.x;x++)for(int y=0;y<size.y;y++) {
                var point=origin+new Vector2Int(x,y);if(point!=entrance)blocked.Add(point);
            }
            plan.sites.Add(new MapGenerationPlan.Site {position=entrance,guardPosition=guard,bottomLeft=origin,size=size,
                kind=kind,strength=strength,tier=tier,startingTeam=startingTeam});
            return;
        }
        throw new System.InvalidOperationException("No free footprint for "+kind+" at "+desired);
    }
}
