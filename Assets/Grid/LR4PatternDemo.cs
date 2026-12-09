using UnityEngine;

// Manual pattern demonstration without changing the current match or Unity Random state.
public class LR4PatternDemo : MonoBehaviour
{
    [ContextMenu("LR4/Compare generation strategies")]
    public void CompareStrategies()
    {
        IMapGenerationStrategy[] strategies = { new SimpleMapGenerationStrategy(), new HeroesZoneGenerationStrategy() };
        foreach (IMapGenerationStrategy strategy in strategies)
        {
            MapGenerationPlan plan = strategy.Generate(32, 32, 4, 12345);
            int water = 0, forest = 0, road = 0;
            foreach (GridStat.TileType tile in plan.terrain)
            { if (tile == GridStat.TileType.Water) water++; if (tile == GridStat.TileType.Forest) forest++; if (tile == GridStat.TileType.Road) road++; }
            Debug.Log($"LR4 Strategy: {strategy.GetType().Name}, seed 12345: castles={plan.castles.Count}, water={water}, forest={forest}, roads={road}");
        }
    }
}
