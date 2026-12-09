#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Batch: Unity -batchmode -nographics -projectPath ... -executeMethod LR4Validation.Run -logFile ...
[InitializeOnLoad]
public static class LR4Validation
{
    private const string Running = "CSG.LR4.Validation";
    private const string ReloadPending = "CSG.LR4.ReloadPending";
    private static int ticks;
    private static int stage;
    private static int configuration;
    private static int checks;
    private static Vector2Int expectedPosition;
    private static int expectedBalance;
    private static ResourceType collectedType;
    static LR4Validation()
    {
        if (SessionState.GetBool(Running, false)) {
            if (SessionState.GetBool(ReloadPending, false)) { stage = 5; checks = SessionState.GetInt("CSG.LR4.Checks", 0); }
            EditorApplication.update += Tick;
        }
    }
    public static void Run()
    {
        SessionState.SetBool(Running, true);
        SessionState.SetBool(ReloadPending, false);
        EditorSceneManager.OpenScene("Assets/Scenes/Map.unity");
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }
    private static void Assert(bool value, string message)
    { if (!value) throw new Exception(message); checks++; }
    private static int Hash(MapGenerationPlan plan)
    {
        int hash = 17;
        foreach (var tile in plan.terrain) hash = unchecked(hash * 31 + (int)tile);
        return hash;
    }
    private static void Tick()
    {
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling || ++ticks < 12) return;
        ticks = 0;
        try
        {
            GridBehavior grid = UnityEngine.Object.FindAnyObjectByType<GridBehavior>();
            Assert(grid != null, "Map scene missing GridBehavior");
            if (stage == 0)
            {
                Assert(!grid.MatchStarted, "Menu must precede generation");
                Assert(StrategyHUD.BlocksMapInput(Vector2.zero), "Menu blocks map input");
                foreach (IMapGenerationStrategy strategy in new IMapGenerationStrategy[] { new SimpleMapGenerationStrategy(), new HeroesZoneGenerationStrategy() })
                    foreach (int size in new[] { 32, 48, 64 })
                        foreach (int castles in new[] { 2, 4, 8 })
                            foreach (int seed in new[] { 1, -37, int.MaxValue })
                            {
                                var plan = strategy.Generate(size, size, castles, seed);
                                Assert(Hash(plan) == Hash(strategy.Generate(size, size, castles, seed)), "Seed determinism");
                                Assert(Hash(plan) != Hash(strategy.Generate(size, size, castles, seed ^ 33)), "Seed changes terrain");
                                Assert(plan.castles.Count == castles, "Castle count");
                            }
                stage = 1;
            }
            if (stage == 5)
            {
                Assert(grid.MatchStarted && grid.gridArray != null, "Grid restored across script reload");
                Assert(TeamManager.Instance.teams.Count == 4 && HeroSelectionManager.Instance.currentTeamId == 2, "Team state restored across script reload");
                HeroController hero = TeamManager.Instance.GetTeam(2).heroes[0];
                Assert(!hero.IsMoving && hero.transform.position == grid.GetTile(hero.gridX, hero.gridY).transform.position, "Reload snaps to paid tile");
                Assert(hero.inventory.AttackBonus == 3 && HeroSelectionManager.Instance.selectedHero == hero, "Equipment and selection restored");
                foreach (ResourceObject resource in grid.GetComponentsInChildren<ResourceObject>()) Assert(resource.Tile.resource == resource, "Resource binding restored");
                foreach (Castle castle in grid.GetComponentsInChildren<Castle>()) Assert(castle.entrance.castle == castle, "Castle binding restored");
                Assert(UnityEngine.Object.FindObjectsByType<PathMaker>(FindObjectsSortMode.None).Length == 0, "Reload removes preview markers");
                Finish(null); return;
            }
            if (stage == 1)
            {
                if (configuration == 12) {
                    grid.StartMatch(32, 4, 4, 42);
                    TeamManager.Instance.EndTurn(); TeamManager.Instance.EndTurn();
                    HeroController hero = TeamManager.Instance.GetTeam(2).heroes[0];
                    HeroSelectionManager.Instance.SelectHero(hero);
                    Item item = new Item { itemName = "Reload blade", slot = EquipmentSlot.Weapon, attackBonus = 3 };
                    hero.inventory.AddItem(item); hero.inventory.EquipItem(item);
                    hero.PreviewPath(grid.GetTile(hero.gridX + 1, hero.gridY));
                    hero.PreviewPath(grid.GetTile(hero.gridX + 1, hero.gridY));
                    Assert(hero.IsMoving, "Movement active before script reload");
                    SessionState.SetBool(ReloadPending, true); SessionState.SetInt("CSG.LR4.Checks", checks);
                    stage = 6; EditorUtility.RequestScriptReload(); return;
                }
                int size = new[] { 32, 48, 64 }[configuration % 3];
                grid.generationMode = configuration >= 9 ? GridBehavior.GenerationMode.Simple : GridBehavior.GenerationMode.HeroesZones;
                grid.StartMatch(size, 2 + configuration % 3, configuration % 2 == 0 ? 8 : 2 + configuration % 3, 12345 + configuration);
                Assert(grid.MatchStarted, "Menu start");
                stage = 2; return;
            }
            if (stage == 2)
            {
                HeroController hero = TeamManager.Instance.GetTeam(0).heroes[0];
                HeroSelectionManager.Instance.SelectHero(hero);
                var target = grid.GetTile(hero.gridX + 1, hero.gridY);
                Assert(target.IsTraversable, "Starting route open");
                expectedPosition = new Vector2Int(target.x, target.y);
                int movement = hero.movementPoints;
                hero.PreviewPath(target);
                Assert(!hero.IsMoving && hero.movementPoints == movement, "First click previews only");
                hero.moveSpeed = 100;
                hero.PreviewPath(target);
                Assert(hero.IsMoving, "Second click confirms");
                TeamManager.Instance.EndTurn();
                Assert(HeroSelectionManager.Instance.currentTeamId == 0, "No turn change during movement");
                stage = 3; return;
            }
            if (stage == 3)
            {
                HeroController hero = TeamManager.Instance.GetTeam(0).heroes[0];
                if (hero.IsMoving) return;
                Assert(new Vector2Int(hero.gridX, hero.gridY) == expectedPosition, "Movement completes on confirmed tile");
                Assert(hero.movementPoints < hero.maxMovementPoints, "Movement spends points");
                var resource = Array.Find(grid.GetComponentsInChildren<ResourceObject>(), r => !r.IsGuarded && !r.CanCollect(hero));
                Assert(resource != null, "Resource approach target exists");
                collectedType = resource.resourceType;
                expectedBalance = TeamManager.Instance.GetTeam(0).GetResource(collectedType) + resource.amount;
                hero.movementPoints = 1000; hero.moveSpeed = 500;
                hero.PreviewPath(resource.Tile);
                Assert(!hero.IsMoving && !resource.IsCollected, "Resource click previews approach");
                hero.PreviewPath(resource.Tile);
                Assert(hero.IsMoving, "Resource second click confirms approach");
                stage = 4; return;
            }
            if (stage == 4)
            {
                HeroController hero = TeamManager.Instance.GetTeam(0).heroes[0];
                if (hero.IsMoving) return;
                Assert(TeamManager.Instance.GetTeam(0).GetResource(collectedType) == expectedBalance, "Resource approach path collects on arrival");
                Assert(StrategyHUD.BlocksMapInput(new Vector2(Screen.width - 4, Screen.height / 2)), "Sidebar blocks map clicks");
                Assert(StrategyHUD.BlocksMapInput(new Vector2(Screen.width / 2, Screen.height - 4)), "Top bar blocks map clicks");
                ValidateMatch(grid);
                grid.ReturnToMenu(); configuration++; stage = 1;
            }
        }
        catch (Exception error) { Finish(error.ToString()); }
    }
    private static void ValidateMatch(GridBehavior grid)
    {
        var manager = TeamManager.Instance;
        var selection = HeroSelectionManager.Instance;
        Assert(manager.teams.Count == grid.teamCount, "No neutral/duplicate teams");
        Assert(grid.castleInfos.Count == grid.castles, "Requested castles spawned");
        Assert(selection.currentTeamId == 0, "Team zero starts");
        foreach (Team team in manager.teams)
        { Assert(team.heroes.Count == 1, "Each team has a hero"); Assert(team.castles.Count == 1, "Each team has a starting castle"); }
        HeroController hero = manager.GetTeam(0).heroes[0];
        HeroController enemy = manager.GetTeam(1).heroes[0];
        selection.SelectHero(hero); selection.SelectHero(enemy);
        Assert(selection.selectedHero == hero, "Opponent selection rejected");
        int oldMovement = enemy.movementPoints;
        enemy.PreviewPath(grid.GetTile(enemy.gridX + 1, enemy.gridY));
        Assert(enemy.movementPoints == oldMovement && !enemy.IsMoving, "Inactive hero cannot move");
        var reachable = new HashSet<GridStat>(); var queue = new Queue<GridStat>();
        GridStat root = grid.GetTile(hero.gridX, hero.gridY); reachable.Add(root); queue.Enqueue(root);
        while (queue.Count > 0)
        {
            GridStat tile = queue.Dequeue();
            foreach (GridStat next in grid.GetRoadNeighbours(tile))
                if (next.walkable && reachable.Add(next)) queue.Enqueue(next);
        }
        foreach (Castle castle in UnityEngine.Object.FindObjectsByType<Castle>(FindObjectsSortMode.None))
            Assert(reachable.Contains(castle.entrance), "Castle entrance reachable");
        foreach (MapObject obj in grid.GetComponentsInChildren<MapObject>())
        {
            var tile = grid.GetTile(obj.gridPosition.x, obj.gridPosition.y);
            Assert(reachable.Contains(tile), "Object terrain reachable: " + obj.name);
        }
        var resources = grid.GetComponentsInChildren<ResourceObject>();
        Assert(resources.Length >= grid.teamCount * 3, "Starting resources exist");
        ResourceObject resource = Array.Find(resources, r => !r.IsGuarded);
        MoveBeside(hero, resource);
        int balance = manager.GetTeam(0).GetResource(resource.resourceType);
        int amount = resource.amount;
        resource.Interact(hero);
        Assert(resource.IsCollected && manager.GetTeam(0).GetResource(resource.resourceType) == balance + amount, "Resource pickup");
        var mine = Array.Find(grid.GetComponentsInChildren<Mine>(), m => !m.IsGuarded);
        MoveBeside(hero, mine); mine.Interact(hero);
        Assert(mine.teamId == 0 && manager.GetTeam(0).mines.Contains(mine), "Mine capture registered");
        int gold = manager.GetTeam(0).GetResource(mine.resourceType);
        hero.movementPoints = 0; selection.SelectHero(hero);
        manager.EndTurn();
        Assert(selection.currentTeamId == 1 && selection.selectedHero == null, "End Turn clears selection and rotates");
        for (int i = 1; i < grid.teamCount; i++) { Assert(selection.currentTeamId == i, "Team order"); manager.EndTurn(); }
        Assert(selection.currentTeamId == 0 && hero.movementPoints == hero.maxMovementPoints && manager.turnNumber == 2, "New round movement");
        Assert(manager.GetTeam(0).GetResource(mine.resourceType) == gold + mine.income, "Mine pays once at owner turn start");
        AdventureReward artifact = Array.Find(grid.GetComponentsInChildren<AdventureReward>(), x => x.kind == AdventureReward.RewardKind.ArtifactPickup && !x.IsGuarded);
        MoveBeside(hero, artifact); int attack = hero.Attack; artifact.Interact(hero);
        Item item = hero.inventory.items[hero.inventory.items.Count - 1];
        Assert(hero.inventory.EquipItem(item) && hero.Attack == attack + item.attackBonus, "Artifact equipment bonus");
        Assert(hero.inventory.UnequipItem(item) && hero.Attack == attack, "Unequip restores statistics");
        NeutralArmy guard = grid.GetComponentInChildren<NeutralArmy>();
        Assert(guard != null, "Guard spawned");
        MoveBeside(hero, guard);
        MapObject guarded = Array.Find(grid.GetComponentsInChildren<MapObject>(), obj => obj.guard == guard);
        Assert(guarded != null, "Guard links to objective");
        int beforeItems = hero.inventory.items.Count, beforeExperience = hero.experience, beforeKnowledge = hero.stats.knowledge;
        int beforeGold = manager.GetTeam(0).gold;
        MoveBeside(hero, guarded); guarded.Interact(hero);
        Assert(hero.inventory.items.Count == beforeItems && hero.experience == beforeExperience && hero.stats.knowledge == beforeKnowledge && manager.GetTeam(0).gold == beforeGold,
            "Guard prevents reward effects");
        if (guarded is ResourceObject guardedResource) Assert(!guardedResource.IsCollected, "Guard prevents resource pickup");
        if (guarded is Mine guardedMine) Assert(guardedMine.teamId == -1, "Guard prevents mine capture");
        MoveBeside(hero, guard);
        guard.strength = int.MaxValue; guard.Interact(hero);
        Assert(!guard.Defeated && hero.movementPoints == 0, "Loss retreats safely");
        hero.ResetMovement(); guard.strength = 1; guard.Interact(hero);
        Assert(guard.Defeated, "Victory removes guard");
        HeroEncounter defender = enemy.GetComponent<HeroEncounter>();
        MoveBeside(hero, defender); hero.ResetMovement();
        hero.experience += 1000;
        defender.Interact(hero);
        Assert(!enemy.gameObject.activeSelf && !manager.GetTeam(1).heroes.Contains(enemy), "Enemy hero defeated through MapObject");
        Castle enemyCastle = manager.GetTeam(1).castles[0];
        MoveBeside(hero, enemyCastle); enemyCastle.Interact(hero);
        Assert(manager.GetTeam(0).castles.Contains(enemyCastle) && !manager.GetTeam(1).castles.Contains(enemyCastle), "Castle capture transfers membership");
        foreach (Team team in manager.teams)
            if (team.id != 0)
            {
                foreach (Castle castle in team.castles.ToArray()) { castle.teamId = 0; manager.RegisterCastle(castle); }
                foreach (HeroController other in team.heroes.ToArray()) { manager.UnregisterHero(other); other.gameObject.SetActive(false); UnityEngine.Object.Destroy(other.gameObject); }
            }
        manager.CheckVictory(); Assert(manager.winningTeamId == 0, "Last surviving team wins");
        Debug.Log("LR4 runtime configuration passed: " + configuration);
    }
    private static void MoveBeside(HeroController hero, MapObject target)
    {
        GridStat tile = hero.grid.GetTile(target.gridPosition.x, target.gridPosition.y);
        foreach (GridStat next in hero.grid.GetRoadNeighbours(tile))
            if (next.IsTraversable) {
                hero.transform.position = next.transform.position; hero.gridX = next.x; hero.gridY = next.y;
                hero.GetComponent<HeroEncounter>().BindPosition(); return;
            }
        throw new Exception("No approach to " + target.name);
    }
    private static void Finish(string error)
    {
        SessionState.SetBool(Running, false); SessionState.SetBool(ReloadPending, false); EditorApplication.update -= Tick;
        string result = error == null ? "PASS: " + checks + " assertions, 12 Play Mode matches plus live script reload, 54 deterministic plan configurations." : "FAIL: " + error;
        File.WriteAllText(Path.Combine(Directory.GetParent(Application.dataPath).FullName, "LR4-validation.txt"), result);
        Debug.Log(result); EditorApplication.Exit(error == null ? 0 : 1);
    }
}
#endif
