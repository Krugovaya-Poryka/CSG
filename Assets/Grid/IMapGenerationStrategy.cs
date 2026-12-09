using System;
using System.Collections.Generic;
using UnityEngine;

public interface IMapGenerationStrategy
{
    MapGenerationPlan Generate(int width, int height, int castles, int seed);
}

// Pure generation data: independent of scene objects, global Random and UI.
public sealed class MapGenerationPlan
{
    public readonly GridStat.TileType[,] terrain;
    public enum SiteKind { Mine, Artifact, Treasure, Cache, Passage, Shrine, Well }
    public struct Site {
        public Vector2Int position, guardPosition, bottomLeft, size;
        public int startingTeam;
        public SiteKind kind;
        public int strength, tier;
    }
    public readonly List<Site> sites = new List<Site>();
    public readonly List<Vector2Int> neutralCenters = new List<Vector2Int>();
    public readonly List<Vector2Int> castles = new List<Vector2Int>();
    public int Width => terrain.GetLength(0);
    public int Height => terrain.GetLength(1);
    public MapGenerationPlan(int width, int height) { terrain = new GridStat.TileType[width, height]; }
    public void Paint(int x, int y, GridStat.TileType type)
    { if (x >= 0 && y >= 0 && x < Width && y < Height) terrain[x, y] = type; }
    public void Clear(Vector2Int point, int radius)
    {
        for (int x = point.x - radius; x <= point.x + radius; x++)
            for (int y = point.y - radius; y <= point.y + radius; y++) Paint(x, y, GridStat.TileType.Grass);
    }
    public void Road(Vector2Int from, Vector2Int to)
    {
        while (from.x != to.x) { Paint(from.x, from.y, GridStat.TileType.Road); from.x += Math.Sign(to.x - from.x); }
        while (from.y != to.y) { Paint(from.x, from.y, GridStat.TileType.Road); from.y += Math.Sign(to.y - from.y); }
        Paint(to.x, to.y, GridStat.TileType.Road);
    }
    public void ConnectCastles(int count)
    {
        Vector2Int[] anchors = {
            new Vector2Int(4, 5), new Vector2Int(Width - 8, Height - 8),
            new Vector2Int(4, Height - 8), new Vector2Int(Width - 8, 5),
            new Vector2Int(Width / 2 - 1, 5), new Vector2Int(Width / 2 - 1, Height - 8),
            new Vector2Int(4, Height / 2), new Vector2Int(Width - 8, Height / 2)
        };
        for (int i = 0; i < Mathf.Clamp(count, 2, anchors.Length); i++)
        {
            castles.Add(anchors[i]);
            Clear(anchors[i] + Vector2Int.one, 5);
        }
        foreach (Vector2Int castle in castles)
        {
            Vector2Int entrance = castle + Vector2Int.right;
            Paint(entrance.x, entrance.y, GridStat.TileType.Road);
            Road(entrance + Vector2Int.down, new Vector2Int(Width / 2, Height / 2 - 2));
        }
    }
}
