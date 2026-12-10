using System.Collections.Generic;
using UnityEngine;

public partial class GridBehavior
{
    private static readonly Vector2Int[] Cardinal =
    {
        Vector2Int.up,
        Vector2Int.right,
        Vector2Int.down,
        Vector2Int.left
    };


    private T AddMapObject<T>(
        GridStat tile,
        string name,
        Sprite sprite)
        where T : MapObject
    {
        GameObject obj =
            new GameObject(
                name,
                typeof(SpriteRenderer)
            );


        obj.transform.SetParent(
            tile.transform,
            false
        );


        SpriteRenderer renderer =
            obj.GetComponent<
                SpriteRenderer>();


        renderer.sprite =
            sprite;

        renderer.sortingOrder =
            12;


        T mapObject =
            obj.AddComponent<T>();


        mapObject.gridPosition =
            new Vector2Int(
                tile.x,
                tile.y
            );


        return mapObject;
    }


    private void PopulateAdventure(
        MapGenerationPlan plan)
    {
        System.Random random =
            new System.Random(
                seed ^ 777
            );


        if (plan.sites.Count == 0)
        {
            plan =
                new HeroesZoneGenerationStrategy(
                    teamCount
                ).Generate(
                    columns,
                    rows,
                    castles,
                    seed
                );
        }


        foreach (
            MapGenerationPlan.Site site
            in plan.sites)
        {
            GridStat entrance =
                GetTile(
                    site.position.x,
                    site.position.y
                );


            MapObject objective;


            switch (site.kind)
            {
                case MapGenerationPlan
                    .SiteKind.Mine:
                {
                    Mine mine =
                        AddMapObject<Mine>(
                            entrance,
                            "Mine",
                            Resources.Load<Sprite>(
                                "StrategyObjects/mine"
                            )
                        );


                    mine.teamId =
                        -1;


                    mine.resourceType =
                        (ResourceType)(
                            (
                                site.startingTeam >= 0
                                    ? site.startingTeam
                                    : site.tier +
                                      plan.sites.IndexOf(
                                          site
                                      )
                            )
                            %
                            ResourceCatalog.Count
                        );


                    mine.income =
                        mine.resourceType ==
                        ResourceType.Gold
                            ? 250
                            : mine.resourceType ==
                              ResourceType.Wood ||
                              mine.resourceType ==
                              ResourceType.Ore
                                ? 2
                                : 1;


                    OwnershipMarker.Set(
                        mine.gameObject,
                        -1
                    );


                    objective =
                        mine;


                    GameObject emblem =
                        new GameObject(
                            "Mine resource",
                            typeof(SpriteRenderer)
                        );


                    emblem.transform.SetParent(
                        mine.transform,
                        false
                    );


                    emblem.transform.localPosition =
                        new Vector3(
                            0.9f,
                            0.2f,
                            -0.02f
                        );


                    emblem.transform.localScale =
                        Vector3.one *
                        0.65f;


                    SpriteRenderer emblemRenderer =
                        emblem.GetComponent<
                            SpriteRenderer>();


                    emblemRenderer.sprite =
                        ResourceCatalog.GetSprite(
                            mine.resourceType
                        );


                    emblemRenderer.sortingOrder =
                        24;

                    break;
                }


                default:
                {
                    bool shrine =
                        site.kind ==
                        MapGenerationPlan
                            .SiteKind.Shrine
                        ||
                        site.kind ==
                        MapGenerationPlan
                            .SiteKind.Well;


                    AdventureReward reward =
                        AddMapObject<
                            AdventureReward>(
                            entrance,
                            site.kind.ToString(),
                            Resources.Load<Sprite>(
                                "StrategyObjects/" +
                                (
                                    shrine
                                        ? "shrine"
                                        : "treasure-location"
                                )
                            )
                        );


                    reward.kind =
                        site.kind ==
                        MapGenerationPlan
                            .SiteKind.Artifact
                            ? AdventureReward
                                .RewardKind
                                .ArtifactPickup

                            : site.kind ==
                              MapGenerationPlan
                                  .SiteKind.Shrine
                                ? AdventureReward
                                    .RewardKind
                                    .Shrine

                            : site.kind ==
                              MapGenerationPlan
                                  .SiteKind.Well
                                ? AdventureReward
                                    .RewardKind
                                    .ManaWell

                            : site.kind ==
                              MapGenerationPlan
                                  .SiteKind.Cache
                                ? AdventureReward
                                    .RewardKind
                                    .ResourceCache

                                : AdventureReward
                                    .RewardKind
                                    .TreasureChest;


                    reward.value =
                        reward.kind ==
                        AdventureReward
                            .RewardKind
                            .ArtifactPickup
                            ? 2 +
                              site.tier

                            : reward.kind ==
                              AdventureReward
                                  .RewardKind
                                  .ResourceCache
                                ? 5 +
                                  site.tier *
                                  3

                                : 350 +
                                  site.tier *
                                  300;


                    reward.resourceType =
                        (ResourceType)(
                            3 +
                            plan.sites.IndexOf(
                                site
                            )
                            %
                            4
                        );


                    objective =
                        reward;

                    break;
                }
            }


            objective.transform.localPosition =
                new Vector3(
                    0,
                    1f,
                    -0.02f
                );


            MapObjectiveFootprint footprint =
                objective.gameObject
                    .AddComponent<
                        MapObjectiveFootprint>();


            footprint.Bind(
                this,
                objective,
                site.bottomLeft,
                site.size,
                site.position
            );


            if (site.strength > 0)
            {
                GridStat guardTile =
                    GetTile(
                        site.guardPosition.x,
                        site.guardPosition.y
                    );


                if (!guardTile.IsTraversable)
                {
                    throw new
                        System.InvalidOperationException(
                            "Guard position occupied: " +
                            site.guardPosition
                        );
                }


                UnitData unit =
                    site.strength < 25
                        ? startingMeleeUnit

                        : site.strength < 45
                            ? startingRangedUnit

                            : neutralEliteUnit;


                NeutralArmy guard =
                    AddMapObject<
                        NeutralArmy>(
                        guardTile,
                        "Neutral guard " +
                        site.strength,
                        null
                    );


                objective.guard =
                    guard;


                guard.army =
                    guard.gameObject
                        .AddComponent<
                            HeroArmy>();


                guard.army.heroName =
                    unit.unitName +
                    " guard";


                guard.army.slots =
                    new ArmySlot[7];


                int unitCount =
                    Mathf.Max(
                        1,
                        site.strength /
                        (
                            site.strength < 25
                                ? 2
                                : site.strength < 45
                                    ? 3
                                    : 25
                        )
                    );


                guard.army.slots[0] =
                    new ArmySlot
                    {
                        unitData = unit,
                        count = unitCount
                    };


                unit =
                    guard.DisplayStack
                        .unitData;


                SpriteRenderer guardRenderer =
                    guard.GetComponent<
                        SpriteRenderer>();


                guardRenderer.enabled =
                    false;


                GameObject visual =
                    new GameObject(
                        "Existing unit artwork",
                        typeof(SpriteRenderer)
                    );


                visual.transform.SetParent(
                    guard.transform,
                    false
                );


                SpriteRenderer unitRenderer =
                    visual.GetComponent<
                        SpriteRenderer>();


                unitRenderer.sprite =
                    unit.idleSprite;


                unitRenderer.sortingOrder =
                    20;


                if (unit.idleSprite != null)
                {
                    Vector2 bounds =
                        unit.idleSprite
                            .bounds.size;


                    visual.transform.localScale =
                        Vector3.one *
                        2f *
                        Mathf.Min(
                            0.95f /
                            Mathf.Max(
                                0.01f,
                                bounds.x
                            ),

                            1.1f /
                            Mathf.Max(
                                0.01f,
                                bounds.y
                            )
                        );
                }


                GameObject label =
                    new GameObject(
                        "Army count",
                        typeof(TextMesh)
                    );


                label.transform.SetParent(
                    guard.transform,
                    false
                );


                label.transform.localPosition =
                    new Vector3(
                        0,
                        1.05f,
                        -0.03f
                    );


                label.transform.localScale =
                    Vector3.one *
                    0.06f;


                TextMesh text =
                    label.GetComponent<
                        TextMesh>();


                text.text =
                    guard.DisplayStack
                        .unitData
                        .unitName +
                    " x" +
                    guard.DisplayStack
                        .count;


                text.fontSize =
                    36;


                text.anchor =
                    TextAnchor.MiddleCenter;


                text.color =
                    new Color(
                        1f,
                        0.88f,
                        0.5f
                    );


                MeshRenderer labelRenderer =
                    label.GetComponent<
                        MeshRenderer>();


                labelRenderer.sortingOrder =
                    35;


                GuardedObjectiveLink.Attach(
                    objective
                );
            }
        }


        HashSet<Vector2Int> reserved =
            new HashSet<Vector2Int>();


        foreach (
            var castle
            in castleInfos)
        {
            for (int x = -1;
                 x <= 3;
                 x++)
            {
                for (int y = -2;
                     y <= 3;
                     y++)
                {
                    reserved.Add(
                        castle.bottomLeft +
                        new Vector2Int(
                            x,
                            y
                        )
                    );
                }
            }
        }


        for (int team = 0;
             team < teamCount;
             team++)
        {
            Vector2Int start =
                castleInfos[team]
                    .entrance +
                Vector2Int.down;


            for (int i = 0;
                 i < 5;
                 i++)
            {
                GridStat best =
                    null;


                int bestDistance =
                    int.MaxValue;


                for (int x = 1;
                     x < columns - 1;
                     x++)
                {
                    for (int y = 1;
                         y < rows - 1;
                         y++)
                    {
                        Vector2Int pos =
                            new Vector2Int(
                                x,
                                y
                            );


                        GridStat tile =
                            GetTile(
                                x,
                                y
                            );


                        if (reserved.Contains(pos) ||
                            !tile.IsTraversable ||
                            tile.objective != null ||
                            tile.tileType !=
                            GridStat
                                .TileType
                                .Grass)
                        {
                            continue;
                        }


                        int distance =
                            Mathf.Abs(
                                x -
                                start.x
                            )
                            +
                            Mathf.Abs(
                                y -
                                start.y
                            );


                        if (distance <
                            bestDistance)
                        {
                            bestDistance =
                                distance;

                            best =
                                tile;
                        }
                    }
                }


                if (best == null)
                {
                    throw new
                        System.InvalidOperationException(
                            "No starting pickup space"
                        );
                }


                for (int x = -1;
                     x <= 1;
                     x++)
                {
                    for (int y = -1;
                         y <= 1;
                         y++)
                    {
                        reserved.Add(
                            new Vector2Int(
                                best.x + x,
                                best.y + y
                            )
                        );
                    }
                }


                if (i < 3)
                {
                    ResourceObject resource =
                        Instantiate(
                            resourcePrefab,
                            best.transform.position,
                            Quaternion.identity,
                            best.transform
                        ).GetComponent<
                            ResourceObject>();


                    resource.Configure(
                        (ResourceType)i,
                        ResourceCatalog
                            .GetPickupAmount(
                                (ResourceType)i,
                                random
                            )
                    );
                }
                else
                {
                    AdventureReward.RewardKind kind =
                        i == 3
                            ? AdventureReward
                                .RewardKind
                                .ArtifactPickup

                            : AdventureReward
                                .RewardKind
                                .Experience;


                    AdventureReward pickup =
                        AddMapObject<
                            AdventureReward>(
                            best,
                            kind.ToString(),
                            Resources.Load<Sprite>(
                                "StrategyObjects/" +
                                (
                                    i == 3
                                        ? "artifact-blade"
                                        : "experience-book"
                                )
                            )
                        );


                    pickup.kind =
                        kind;


                    pickup.value =
                        i == 3
                            ? 2
                            : 150;


                    pickup.BindPickup();
                }
            }
        }


        VerifyAdventureReachability();
    }


    public void VerifyAdventureReachability()
    {
        foreach (
            var castle
            in castleInfos)
        {
            GridStat start =
                GetTile(
                    castle.entrance.x,
                    castle.entrance.y - 1
                );


            HashSet<GridStat> reached =
                new HashSet<GridStat>
                {
                    start
                };


            Queue<GridStat> queue =
                new Queue<GridStat>();


            queue.Enqueue(
                start
            );


            while (queue.Count > 0)
            {
                GridStat tile =
                    queue.Dequeue();


                foreach (
                    GridStat next
                    in GetRoadNeighbours(
                        tile))
                {
                    if (next.walkable &&
                        reached.Add(next))
                    {
                        queue.Enqueue(
                            next
                        );
                    }
                }
            }


            foreach (
                MapObjectiveFootprint footprint
                in GetComponentsInChildren<
                    MapObjectiveFootprint>())
            {
                GridStat entrance =
                    GetTile(
                        footprint.entrance.x,
                        footprint.entrance.y
                    );


                if (!reached.Contains(
                        entrance))
                {
                    throw new
                        System.InvalidOperationException(
                            "Unreachable objective entrance " +
                            footprint.entrance +
                            " from " +
                            castle.entrance
                        );
                }
            }
        }
    }
}