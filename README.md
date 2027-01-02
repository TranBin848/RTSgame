# ThroneBound

[**Play on itch.io**](https://tranbin848.itch.io/rtsgame) · [Run in Unity](#run-in-unity) · [Technical documentation](Docs/TechnicalOverview.md)

ThroneBound is a single-player, pixel-art real-time strategy game built with Unity DOTS. Build a village by day, survive raids at night, and conquer four rival strongholds. Assign villagers to chop wood, mine gold, and gather food. Every worker you send to build a barracks is one fewer gathering supplies before nightfall.

![Village defenders holding the road from daylight through dusk to night](Marketing/Thronebound/combat.gif)

## Build your defense

![Warrior, Lancer, Archer, and Monk](Marketing/Thronebound/ranks.gif)

Put Warriors and Lancers on the front line, with Archers behind them and Monks close enough to heal wounded units. Leave a group to guard the road back to the Town Hall when your army marches on a rival stronghold.

## Four Rivals campaign

Each map is generated from a seed. Replay a seed to try a different gathering route or attack the strongholds in a different order. Each faction scouts and defends its territory differently. Raiding parties already on the road can still reach your village after their stronghold falls.

| Faction | What to watch for |
| --- | --- |
| Wildfang Clan | Spiders scout for an undefended Town Hall while your main army is away. |
| Ironmaw Dominion | Thieves scout your base while part of the army stays behind to guard the mines. |
| Reedhaven Alliance | The Alliance guards its supply lines and waits for an advantage before sending out troops. |
| Ashen Crown | Research 12 technologies to reach Siege II and destroy the Relic Shrine to bring down the stronghold's shield. |

| Wildfang Clan | Ironmaw Dominion |
| --- | --- |
| ![Bear with Spider, Snake, and Lizard](Marketing/Thronebound/rival-1.gif) | ![Troll with Gnoll, Thief, and Gnome](Marketing/Thronebound/rival-2.gif) |
| **Reedhaven Alliance** | **Ashen Crown** |
| ![Turtle with PaddleFish, HarpoonFish, and Panda](Marketing/Thronebound/rival-3.gif) | ![Minotaur with Skull, SpearSentinel, and Shaman](Marketing/Thronebound/rival-4.gif) |

The patrol clips were staged in Unity to showcase each faction's units. Stronghold locations and battles vary with the map and your decisions.

## Tech tree

Press **T** to explore 50 technologies across Economy, Military, and Expansion. Triple Shot lets Archers fire a spread of arrows, while Arrow Rain targets groups of enemies. You can choose one synergy upgrade per match.

![The in-game tech tree and its upgrade branches](Marketing/Thronebound/tech-tree.png)

## Controls

| Input | Action |
| --- | --- |
| Click a unit or drag a selection box | Select one or more units |
| Click terrain, a resource, or an enemy | Move, gather, or attack based on the target |
| WASD or arrow keys | Pan the camera |
| Mouse wheel | Zoom in or out |
| T | Open the tech tree |
| Esc | Close the current panel or open the menu |

## Run in Unity

1. Open the project folder in Unity Hub with **Unity 6000.3.11f1** and wait for packages to resolve. The project uses URP 2D.
2. Open the main menu scene, enter Play Mode, and select **New Game** to follow the release flow. [MainMenu.unity](Assets/Scenes/MainMenu.unity) · [ProceduralGame.unity](Assets/Scenes/ProceduralGame.unity)
3. Select a Worker and assign them to gather resources. Check that the resource totals change, open the tech tree with **T**, and watch for the first rival's arrival.

To test enemy and projectile simulation in isolation, open the Swarm Simulation scene. Its benchmark results cover the simulation exercised by that scene. [SwarmSimulation.unity](Assets/Scenes/SwarmSimulation.unity) · [Tests and benchmarks](Docs/Modules/DOTS/Usage.md)

## Architecture and thesis documentation

ThroneBound is a graduation thesis project. The `RTS.DOTS` module handles units, enemies, projectiles, resources, construction, and training. GameObjects and prefabs provide authoring, visuals, and selection. The integration layer connects the UI with ECS entities. [Integration code](Assets/Game/DOTS/Integration)

The linked technical documentation is primarily in Vietnamese.

- [Technical overview](Docs/TechnicalOverview.md) · [Documentation index](Docs/README.md) · [Project conventions](AGENTS.md)
- [DOTS development guide](Docs/Modules/DOTS/DevelopmentGuide.md) · [Inspect entities and views](Docs/Modules/DOTSGameplay/Usage.md)
- [Procedural map generation](Docs/Modules/ProceduralGeneration/Architecture.md) · [Rival arrivals and scouting](Docs/Modules/Conquest/FourRivals-Arrivals.md) · [Campaign balance](Docs/Modules/Conquest/FourRivals-Day15-Balance.md)
- [Tech tree design](Docs/Modules/Progression/EvolutionTree.md) · [Research UI](Docs/Modules/Progression/ResearchTreeUI.md)
- [WebGL build and release](Docs/Modules/GameExperience/ItchWeb.md) · [itch.io artwork and layout](Marketing/Thronebound/README.md)
