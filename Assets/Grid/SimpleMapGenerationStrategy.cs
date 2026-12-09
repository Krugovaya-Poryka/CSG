using UnityEngine;

// Retains the original Perlin terrain recipe as an interchangeable alternative.
public sealed class SimpleMapGenerationStrategy : IMapGenerationStrategy
{
    public MapGenerationPlan Generate(int width, int height, int castles, int seed)
    {
        var plan = new MapGenerationPlan(width, height);
        var random = new System.Random(seed);
        int ox = random.Next(-100000, 100000), oy = random.Next(-100000, 100000);
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
            {
                float value = Mathf.PerlinNoise((x + ox) * .05f, (y + oy) * .05f);
                plan.terrain[x, y] = value < .35f ? GridStat.TileType.Water :
                    value < .65f ? GridStat.TileType.Grass : GridStat.TileType.Forest;
            }
        plan.ConnectCastles(castles);
        return plan;
    }
}
