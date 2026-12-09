# LR4 — Strategy and the adventure map

Open `Assets/Scenes/Map.unity` and enter Play Mode. The existing StrategyHUD now opens a setup menu before generating the map. Choose Small/Medium/Large (32/48/64), 2–4 teams, 2–8 castles (never fewer than teams), an integer seed and a generation strategy. No additional scene setup is needed.

## The real Strategy pattern

`IMapGenerationStrategy.Generate` is the algorithm contract. `SimpleMapGenerationStrategy` retains the original Perlin terrain recipe; `HeroesZoneGenerationStrategy` creates smaller terrain groves, safe starting zones and connected roads. Both return a `MapGenerationPlan`. `GridBehavior` is the context: its `Strategy` property chooses an implementation and it asks that object to generate a plan. GridBehavior then builds the plan using the project's existing tile, hero, resource and castle prefabs.

The two algorithms can change independently of movement, ownership, inventory and UI. Adding another generator requires implementing the interface and exposing the choice, rather than copying GridBehavior or adding terrain decisions to the movement code. This is Strategy, not Facade or Singleton: the important relationship is one context using interchangeable algorithm objects through an interface.

The terrain implementations share a small plan helper for clearing starts and carving roads. All placement uses local `System.Random(seed)` streams; tile sprite variants use a coordinate/seed hash. Changing Unity's global Random state does not change the generated map. The seed controls terrain, object placement, resources and guard/reward strength. Determinism is intended within the same Unity version.

`lr4_class_diagram.puml` shows the Strategy relationship and the existing Grid, HeroController, HeroArmy, Team, MapObject and inventory relationships. `AdventurePopulation.cs` is another part of GridBehavior, not a second map manager.

## Small manual pattern demo

Add `LR4PatternDemo` to an empty GameObject in a scratch scene, then use its component context menu **LR4 / Compare generation strategies**. The same interface variable receives each concrete implementation with size 32, four castles and seed 12345. Console messages show different terrain counts with the same contract. It does not change the live match. Repeat it to demonstrate stable results.

In the actual menu, generate a Heroes zones map with seed 12345, then finish a match and return to the menu, or restart Play Mode, and choose Simple / Perlin with the same seed. GridBehavior and its movement/HUD code remain the same.

## What to show at the defense

1. Show the interface, two implementations and the one `Strategy.Generate(...)` call in GridBehavior. Explain context → interface → concrete algorithm.
2. Run the pattern demo and point out that swapping the algorithm changes terrain without replacing GridBehavior.
3. Start a Small, four-team map with at least four castles. Each team has a castle, hero, nearby resource pickups, mine, experience and an unequipped artifact.
4. Select Team 0's hero; try selecting/moving Team 1's hero. Preview a path, then click the same tile to confirm. Movement uses existing costs and diagonal rules. Collect a resource from an approach tile.
5. Walk to the blade, press H, equip/unequip it and show Attack and encounter strength changing. Items stay in the existing HeroInventory.
6. Capture a mine. End Turn passes 0 → 1 → 2 → 3 → 0, clears selection, refills the new team's movement and pays that team's mines. The HUD and minimap use team colors. End Turn waits while movement is running.
7. Click a guard twice from beside it (or preview/confirm an approach path). A stronger guard causes a safe retreat with zero movement; sufficient strength removes it and unlocks the protected objective. Notifications show the result.
8. Capture enemy castles, then encounter enemy heroes. A team with no heroes and no castles is eliminated; the last survivor gets a victory panel with Return to menu.

## Encounter scope and rules

BattleSetup needs configured combat-scene armies, grid and turn manager and has no overworld return/results contract. The map therefore uses an isolated deterministic fallback and leaves teammates' tactical battle and AI scripts untouched. Strength = count of units in valid existing HeroArmy slots + 3×Attack + 2×Defense + floor(experience/50). Equal strength favors the attacker. Neutral guards store their own strength, block their tile and use MapObject.Interact. Winning grants experience; losing consumes the remaining movement and preserves the hero and guard. Hero-versus-hero encounters remove the losing hero, allowing elimination. Empty starting armies are supported by the existing hero's base stats, artifacts and experience.

A protected resource, mine or adventure reward refuses interaction while its linked guard lives, regardless of which side the hero approaches from. Free starting artifacts/experience let heroes grow before facing strong neutral guards. Mines use the seven existing ResourceType values and Team.mines; income is paid once at the beginning of the owner's next turn. No initial income is paid for unowned mines.

Adventure objects are a small set: treasure chest (gold), artifact blade (equipment), mana well (reusable when mana is below maximum), shrine (one-use knowledge increase), experience reward. ResourceObject remains the resource-cache implementation. Chests/artifacts/shrines/experience are consumed exactly once. Mana regeneration is two points at the start of a team's turn, capped by existing HeroStats.MaxMana.

## Verification

`Assets/Grid/Editor/LR4Validation.cs` provides an executable Unity Editor Play Mode smoke test. Run with `-batchmode -nographics -projectPath <project> -executeMethod LR4Validation.Run -logFile <log>`. It opens Map, enters real Play Mode and writes `LR4-validation.txt` in that project root. It checks deterministic plan generation over sizes/seeds/castle counts, then twelve actual matches including menu startup, 2–4 teams, both generators, ownership, resource collection, turn order, income, equipment, guard outcomes, castle capture, terrain reachability and victory. It also checks actual two-click movement, resource approach/collection, HUD input regions and a live script reload (including grid/resource/castle links, selected team, equipment and preview cleanup). It exits Unity after the checks.

Verified on 2026-12-08 with Unity 6000.6.0f1 in an isolated project copy: **PASS — 1,748 assertions, twelve Play Mode matches plus live script reload, 54 deterministic plan configurations**. This was actual headless Play Mode; visual layout, real mouse/keyboard interaction and a standalone player build were not verified. The Editor logged internal QuickSearch indexing exceptions from the copied Library cache; these did not originate from adventure gameplay scripts or prevent the checks. Run in a disposable copy or after saving your Editor work.

For visual/input QA in the Editor, also test: different window sizes; invalid/negative seeds; changing team count raises the minimum castles; top bar, sidebar, minimap, menu and H panel clicks do not move a hero; two-click path preview and truncation by movement; diagonal corner blocking; guarded pickup rejection before victory; minimap camera clicking; team changes with no heroes but a remaining castle; script reload during Play Mode; menu return and a second match. Automated interaction calls do not replace these visual checks.

## Known prototype limits

No tactical battle handoff, recruitment UI, spells, saving/loading, fog of war, AI turns or balance tuning are added. This is hot-seat only. Object icons are original code-native 32×32 pixel sprites; the seven existing licensed resource sprites and credits are retained. The HUD uses the existing runtime Canvas and a compact IMGUI setup/victory panel. Starting castle footprints remain 3×3. The generator guarantees useful-object terrain connectivity by placing objects in the starting component and explicitly connecting starts; isolated decorative terrain pockets may remain. Fortified castles and animated ownership flags are outside this lab.
