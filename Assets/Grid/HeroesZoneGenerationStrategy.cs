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
        Ellipse(plan, new Vector2Int(width / 3, height * 2 / 3 + random.Next(-2,3)), Mathf.Max(2,width/11), Mathf.Max(3,height/7), GridStat.TileType.Mountain);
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
        foreach (Vector2Int castle in plan.castles)
            Connect(plan, castle + new Vector2Int(1,0), hub, footprints);
        foreach (Vector2Int center in plan.neutralCenters) Connect(plan, center, hub, footprints);
        // A deterministic ring of distinct guarded sites, rather than uniform scatter.
        var used = new HashSet<Vector2Int>(footprints);
        foreach (Vector2Int castle in plan.castles)
            for (int dx=-3; dx<=5; dx++) for (int dy=-3; dy<=5; dy++) used.Add(castle+new Vector2Int(dx,dy));
        int siteCount = Mathf.Max(5, teams + width/16);
        for (int i=0; i<siteCount; i++)
        {
            float angle = (i * Mathf.PI * 2 / siteCount) + .35f;
            Vector2Int desired = hub + new Vector2Int(Mathf.RoundToInt(Mathf.Cos(angle)*(radius-2)), Mathf.RoundToInt(Mathf.Sin(angle)*(radius-2)));
            AddSite(plan, desired, (MapGenerationPlan.SiteKind)(i%4), hub, used, footprints, random, i);
        }
        // Reward pockets in the side clearings give a reason to take the side roads.
        for (int i=1;i<plan.neutralCenters.Count;i++)
            AddSite(plan, plan.neutralCenters[i]+Vector2Int.right*2, i==1 ? MapGenerationPlan.SiteKind.Mine : MapGenerationPlan.SiteKind.Artifact,
                hub, used, footprints, random, siteCount+i);
        RepairRoadConnections(plan,footprints);
        return plan;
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
        // Castle entrances must first step south, outside their footprint.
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

    private static void AddSite(MapGenerationPlan plan, Vector2Int desired, MapGenerationPlan.SiteKind kind, Vector2Int hub,
        HashSet<Vector2Int> used, HashSet<Vector2Int> footprints, System.Random random, int index)
    {
        // Search a free pocket with room for the objective and its guard immediately south.
        for(int radius=0;radius<plan.Width;radius++) for(int dx=-radius;dx<=radius;dx++) for(int dy=-radius;dy<=radius;dy++) {
            if(Mathf.Abs(dx)+Mathf.Abs(dy)!=radius)continue;
            Vector2Int position=desired+new Vector2Int(dx,dy), guard=position+Vector2Int.down;
            if(position.x<2||position.y<3||position.x>=plan.Width-2||position.y>=plan.Height-2||used.Contains(position)||used.Contains(guard))continue;
            // Avoid footprints and leave the existing main roads unobstructed.
            if(footprints.Contains(position)||footprints.Contains(guard)||plan.terrain[position.x,position.y]==GridStat.TileType.Road||plan.terrain[guard.x,guard.y]==GridStat.TileType.Road)continue;
            // A reward pocket must never erase a previously connected road segment.
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)
                if(plan.terrain[position.x+x,position.y+y]!=GridStat.TileType.Road)
                    plan.Paint(position.x+x,position.y+y,GridStat.TileType.Grass);
            var blocked = new HashSet<Vector2Int>(footprints) { position };
            Connect(plan,guard,hub,blocked);
            plan.Paint(position.x,position.y,GridStat.TileType.Grass);
            plan.Paint(guard.x,guard.y,GridStat.TileType.Grass);
            float distance=float.MaxValue;
            for(int team=0;team<Mathf.Min(4,plan.castles.Count);team++)distance=Mathf.Min(distance,Vector2Int.Distance(position,plan.castles[team]));
            int tier=Mathf.Max(1,Mathf.RoundToInt(distance/6f));
            plan.sites.Add(new MapGenerationPlan.Site { position=position,guardPosition=guard,kind=kind,tier=tier,strength=10+tier*3+random.Next(3) });
            for(int x=-2;x<=2;x++)for(int y=-2;y<=2;y++)used.Add(position+new Vector2Int(x,y));
            return;
        }
    }
}
