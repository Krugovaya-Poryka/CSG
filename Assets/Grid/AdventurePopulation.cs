using System.Collections.Generic;
using UnityEngine;

public partial class GridBehavior
{
    private HashSet<Vector2Int> Reachable(Vector2Int start)
    {
        var result = new HashSet<Vector2Int> { start };
        var queue = new Queue<Vector2Int>(); queue.Enqueue(start);
        while (queue.Count > 0)
        {
            Vector2Int point = queue.Dequeue();
            // Ignore hero occupancy while calculating the generated terrain's component.
            foreach (Vector2Int direction in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            {
                Vector2Int next = point + direction;
                GridStat tile = GetTile(next.x, next.y);
                if (tile != null && tile.walkable && result.Add(next)) queue.Enqueue(next);
            }
        }
        return result;
    }

    private T AddObject<T>(GridStat tile, string name, Sprite sprite) where T : MapObject
    {
        GameObject obj = new GameObject(name, typeof(SpriteRenderer));
        obj.transform.SetParent(tile.transform, false);
        SpriteRenderer renderer = obj.GetComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.sortingOrder = 10;
        T mapObject = obj.AddComponent<T>();
        mapObject.gridPosition = new Vector2Int(tile.x, tile.y);
        return mapObject;
    }

    private void PopulateAdventure()
    {
        var random = new System.Random(seed ^ 777);
        var occupied = new HashSet<Vector2Int>();
        foreach (CastleInfo castle in castleInfos)
            for (int x = -1; x <= castleWidth; x++)
                for (int y = -2; y <= castleHeight; y++) occupied.Add(castle.bottomLeft + new Vector2Int(x, y));
        var reachable = Reachable(castleInfos[0].entrance + Vector2Int.down);
        // Scan order is fixed; never depend on HashSet enumeration for seeded placement.
        var candidates = new List<GridStat>();
        for (int x = 1; x < columns - 1; x++)
            for (int y = 1; y < rows - 1; y++)
            {
                var point = new Vector2Int(x, y);
                GridStat tile = GetTile(x, y);
                if (reachable.Contains(point) && !occupied.Contains(point) && tile.tileType == GridStat.TileType.Grass)
                    candidates.Add(tile);
            }
        // Keep collectible blockers separated so they cannot form a wall across a route.
        System.Action<GridStat> reserve = tile => {
            for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++)
                occupied.Add(new Vector2Int(tile.x + dx, tile.y + dy));
        };
        // Each starting zone receives the same essentials, including a free equipment pickup.
        for (int i = 0; i < teamCount; i++)
        {
            Vector2Int start = castleInfos[i].entrance + Vector2Int.down;
            for (int j = 0; j < 6; j++)
            {
                GridStat nearest = null; float distance = float.MaxValue;
                foreach (GridStat tile in candidates)
                {
                    var pos = new Vector2Int(tile.x, tile.y);
                    if (occupied.Contains(pos)) continue;
                    float d = Vector2Int.Distance(pos, start);
                    if (d < distance) { distance = d; nearest = tile; }
                }
                if (nearest == null) continue;
                reserve(nearest);
                if (j < 3) AddResource(nearest, (ResourceType)j, random);
                else if (j == 3) AddReward(nearest, AdventureReward.RewardKind.ArtifactPickup, 2);
                else if (j == 4) AddReward(nearest, AdventureReward.RewardKind.Experience, 150);
                else AddMine(nearest, (ResourceType)(i % ResourceCatalog.Count));
            }
        }
        // Fisher-Yates: reproducible useful objects across neutral areas.
        for (int i = candidates.Count - 1; i > 0; i--)
        { int j = random.Next(i + 1); GridStat temp = candidates[i]; candidates[i] = candidates[j]; candidates[j] = temp; }
        int placed = 0;
        foreach (GridStat tile in candidates)
        {
            var position = new Vector2Int(tile.x, tile.y);
            if (occupied.Contains(position)) continue;
            reserve(tile);
            float distance = float.MaxValue;
            for (int i = 0; i < teamCount; i++) distance = Mathf.Min(distance, Vector2Int.Distance(position, castleInfos[i].entrance));
            MapObject reward;
            if (placed % 6 == 0) reward = AddMine(tile, (ResourceType)(placed / 6 % ResourceCatalog.Count));
            else if (placed % 3 == 0) reward = AddResource(tile, (ResourceType)random.Next(ResourceCatalog.Count), random);
            else {
                var kind = (AdventureReward.RewardKind)(placed % 5);
                int value = kind == AdventureReward.RewardKind.ArtifactPickup ? 2 + (int)distance / 10 : 100 + (int)distance * 20;
                reward = AddReward(tile, kind, value);
            }
            if (distance > 9 && placed % 2 == 0)
                foreach (Vector2Int offset in new[] { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left })
                {
                    Vector2Int point = position + offset;
                    GridStat guardTile = GetTile(point.x, point.y);
                    if (guardTile == null || !guardTile.IsTraversable || guardTile.castle != null ||
                        guardTile.tileType != GridStat.TileType.Grass || guardTile.GetComponentInChildren<MapObject>() != null) continue;
                    NeutralArmy guard = AddObject<NeutralArmy>(guardTile, "Neutral guard", AdventureSprites.Get("guard"));
                    guard.strength = 8 + (int)distance;
                    reward.guard = guard;
                    reserve(guardTile);
                    break;
                }
            if (++placed >= rows * columns / 65) break;
        }
    }

    private ResourceObject AddResource(GridStat tile, ResourceType type, System.Random random)
    {
        var obj = Instantiate(resourcePrefab, tile.transform.position, Quaternion.identity, tile.transform).GetComponent<ResourceObject>();
        obj.gridPosition = new Vector2Int(tile.x, tile.y);
        obj.Configure(type, ResourceCatalog.GetPickupAmount(type, random));
        return obj;
    }
    private Mine AddMine(GridStat tile, ResourceType type)
    {
        Mine mine = AddObject<Mine>(tile, type + " mine", AdventureSprites.Get("mine"));
        mine.teamId = -1; mine.resourceType = type;
        mine.income = type == ResourceType.Gold ? 250 : type == ResourceType.Wood || type == ResourceType.Ore ? 2 : 1;
        // Resource emblem identifies the mine type while the building tint identifies ownership.
        var emblem = new GameObject("Resource emblem", typeof(SpriteRenderer)); emblem.transform.SetParent(mine.transform, false);
        emblem.transform.localScale = Vector3.one * .4f; emblem.transform.localPosition = new Vector3(.3f, .3f, 0);
        var renderer = emblem.GetComponent<SpriteRenderer>(); renderer.sprite = ResourceCatalog.GetSprite(type); renderer.sortingOrder = 11;
        TeamColors.Tint(mine.gameObject, -1);
        return mine;
    }
    private AdventureReward AddReward(GridStat tile, AdventureReward.RewardKind kind, int value)
    {
        AdventureReward reward = AddObject<AdventureReward>(tile, kind.ToString(), AdventureSprites.Get(kind.ToString()));
        reward.kind = kind; reward.value = value; return reward;
    }
}
