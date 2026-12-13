# Wayfarer’s Wake

**[Game design handbook](docs/Wayfarers-Wake.md)** · [Original Alden concept sheet](docs/Art/Alden-Wayfarer.png)

The handbook records the game vision, playable systems, long-term plans, open decisions and the history of Alden Wayfarer.

Thornwake is the internal project name and the original save folder. Alden Wayfarer, the first explorer, is our playable character during development. He will not be a playable character in the finished game.

[Read the development journal](https://badsadcode.github.io/Thornwake2/). Only the devlog and its Pages workflow are published on the public repository’s main branch. The local pages branch tracks the website’s separate history.

Run **dist/WayfarersWake.exe** to play the standalone Windows build. The executable contains its assets and .NET runtime. For development, run **Play.bat** on this PC. It uses .NET 10, the local Godot 4.8 Mono packages in NuGet.Config and the engine in F:\Godot4.8. The first launch includes an asset import. You can also open project.godot in the Mono editor and press F5.

## Project layout

- **docs/** holds the internal design handbook and concept art.
- **Game/** contains Core, World, Building, UI, Wildlife and Exploration.
- **Assets/** contains character models, face textures and shaders.
- **Tests/** contains the scripted game checks. Editor captures go to **Artifacts/Captures/**. Exported test runs use the verification folder under the game's user data.
- **dist/** stores the local release. **devlog/** is kept separate from the game.
- **Content/** holds the game's data: `pieces.json` (workshop pieces), `items.json` (things you carry and what gathering yields) and `recipes.json` (crafting). Add a piece by adding an entry: its category, cost, behaviour (deck, panel, post or beam; rise; height; opening) and shape, either a recipe of boxes or one of the original hand-made builders. The format is explained at the top of each file. `Tests/ContentTests.cs` checks the files on every test run.

## New worlds and debug flight

Choose **Settle a new world** to try the latest geography, the Wake. It keeps the Headwaters drainage and adds a climate that follows elevation, so snow and firs belong to the mountains, habitats blend into each other, rivers widen from narrow creeks to broad channels as their catchment grows, and beaches form only on gentle shores. Existing Headwaters saves keep their original geography. Headwaters traces downhill drainage, erodes valleys and keeps the larger, deeper lakes. Rivers end at the shore and can resume downstream. F6 then J cycles through a river, basin, confluence and high summit selected from the central region. If a feature is missing, the tour falls back to the summit.

The older Headwaters, Divide and Atlas terrain remains available through saved worlds. Reroll the seed for another landscape. **Continue** returns to the last played world, preserving its original generation. Saves with the prefixes `wake`, `headwaters`, `divide`, `atlas`, `valley`, `wild` and `reach` remain separate. The title backdrop uses the original valley. Headwaters, Atlas and Divide worlds choose a dry starting site by surveying their own landscape.

The following fixed coordinates apply only to the earlier river highlands (`reach`).

Walk south from the opening meadow to follow the river uphill. The water forks near Z 86 and runs over a rocky shelf near Z 186. The upper lake sits at Z 436, 55 m above the lower lake. Swimmers drift downstream, faster through whitewater. The current is a gameplay approximation. Water levels follow the generated terrain profile and do not yet respond to digging.

In the highlands, press **F6**, then **J** repeatedly to visit the rapids, upper lake, confluence and lower lake. Press **F6** again to return to your original position.

Press **F6** in play to enter a free camera. WASD moves horizontally, the mouse looks around, Space or E ascends and Ctrl or Q descends. Hold Shift to speed up or Alt to slow down. **T** cycles daylight, dusk, night and morning (on foot too). **M** opens the chart. **H** hides the flight overlay. **K** previews the one monument to Alden in this world. On foot, approach the front and press **E** to read the inscription and earn his mountain seal on the map. Press **E** again or **Esc** to step back. F6 returns you to Alden. Flight pauses the survival clock and preserves the grounded position even if you save and quit from the pause menu.

Follow the river north toward the lake near X −44, Z −296. The flight overlay and map name each region. Redrock has sandstone terraces, flat-topped trees and lizards. Look for pale willows, herons and frogs in the Fen. The Frostfell has snow-covered firs, owls and white hares. The Sunmeadow has wildflowers and kestrels. Watch for deer among the birches and maples of Amberwood and the evergreens of Pinewood.

## Timber workshop

Press **B** for a live preview. **Tab** frees the cursor to pick a category and click a picture. **V** cycles the current category. **X** cycles the piece's material where it has several (roofs come in tile, thatch and slate). **Ctrl + wheel** zooms while building. Outside the workshop, use the wheel alone. Zoom all the way in for first person. Page Up and Page Down also adjust zoom. You can look vertically up or down.

The original quick keys are available when the cursor is captured. Choose **1** floor, **2** post, **3** beam, **4** wall, **5** doorway, **6** window, **7** stairs, or **8** roof. **9** and **0** switch to the campfire and lean-to. Pieces cost wood or stone, shown on each catalogue card, with your stock below; a felled tree gives 5 wood. Dismantling refunds a piece in full. **F7** creative mode doubles your reach and makes building free for the session; pieces built in creative mode, or before costs existed, refund nothing.

Aim at a corner or edge. The ring marks the joint. Turn with the wheel in 22.5° steps, or hold Alt for 2.5° steps. **Q / E** change the point on the new piece, **Ctrl + Q / E** change the point on the existing piece. Hold **Shift** to ignore snapping. Reselect a piece to restore automatic snapping and rotation. Left click places repeatedly, middle click dismantles the timber piece under the dot, and right click or **B** closes the workshop.

**Iron ore and crafted goods.** Rust-streaked boulders hold iron ore (**E**   Mine iron ore: 2 ore and a stone); they are common high in the mountains and rare in the lowlands. Finished pieces cost crafted goods while rough ones stay on wood and stone: slats and shutters take planks; doors, chairs and tables take planks and nails; roofs start as thatch (branches and fibre), with tile (shingles) and slate as upgrades; masonry takes lime; a lantern takes nails and charcoal. A content test makes sure everything a piece costs can be gathered or crafted.

**Camp, stations and crafting.** The workshop's Camp category holds a campfire and a lean-to, then the crafting stations: workbench, carpenter's bench, cooking station, hearth oven, kiln and forge; set one on the ground or a floor. A campfire glows, warms you while you stand near it (slowly restoring vitality) and cooks the catch (**E**). Crawl into a lean-to and press **R** to sleep until dawn; the nearest lean-to is where you wake if you collapse, unless you have a quick camp. Pieces get these behaviours from data flags: `"warm": true` and `"rest": 9` in `Content/pieces.json`. The quick camps (keys **1**/**2**, upgraded with **U**) still work alongside them. Walk up to it and press **E** to see its recipes, a number key to craft, **Esc** to close. **C** crafts by hand anywhere (rope from plant fibre). Recipes live in `Content/recipes.json`.

**Doors and decor.** A door snaps into a doorway; walk up and press **E** to open or close it. The Decor category holds a chair, table, planter, painting (hangs where you aim on a wall), lantern (lights up at dusk) and rug (you can walk over it).

Try building a pier. Lay a floor at the shoreline, look toward its far edge and click to extend. Select a post with **2**, press **Q** once to use the top end, and aim at a deck corner to extend it downward. Place stairs on the shoreward edge to walk up from below. Every piece needs support: it must touch the ground or a piece that does, through any chain of joints, so start a pier on the bank. A red ghost explains a missing support, and a piece that carries others cannot be dismantled until they are removed. **F7** creative mode ignores support. Overlaps are still allowed.

## Your first evening

In the previous river highlands, start with seed 1729. The village is downstream in view across the river. Walk to the trees left of the meadow and use **E** to gather wood. A single tree gives the five logs needed for a lean-to. Come back to open ground and face north using **M** to check your heading. Press **2** outside the workshop, then click when the preview turns green. The entrances face south. **R** beside the shelter takes you to sunrise.

| Input | Action |
| --- | --- |
| WASD, mouse, wheel | Move, orbit and zoom |
| Shift, Ctrl, Space | Run, stalk quietly, jump |
| E | Gather, catch a nearby hare, cook or trade |
| F | Eat a meal |
| B, 1, 2 | Timber workshop, campfire, lean-to (outside the workshop) |
| Left click or E, right click | Confirm or cancel a campfire or lean-to |
| U | Upgrade the closest shelter or cabin |
| R, G | Sleep, harvest a homestead planter once per day |
| M, H | Local chart, toggle control hints |
| F3, F5 | Toggle performance mode, save now |
| Esc | Cancel the active overlay or pause |

Stay close to a hare while holding Ctrl to catch it. Stags graze and flee. A fire takes two wood and two stone. A cabin takes nine wood and four stone, then twelve wood and six stone for the homestead. Mara trades four logs and three stones for two meals. Rain and sprinting cost extra vitality. Warmth restores it and exhaustion sends you back to your last shelter.

## Saves and testing

The world size doubles from 8 through 4096 km per side. Reroll the seed for another valley. Each seed and size has its own save. Use **Cycle saved worlds** followed by **Open this world** to revisit an older one. Continue loads the most recent save. Saves are under `%APPDATA%\Godot\app_userdata\Thornwake`. The game saves every 28 seconds during play, on building, sleeping, pausing and normal exit.

The engine generates a 21 by 21 grid of 64 m tiles around the player with three detail levels. Headwaters, the Divide and Atlas also stream a lower-detail landscape beyond those tiles. It samples the same heights and water levels, with atmospheric visibility up to about 1.9 km in clear weather. F3 reduces this to about 1.2 km. Other world types retain their previous terrain range. Distant regions are regenerated from the seed. Buildings and resource changes are recorded separately. Animals and traders resume local behavior when loaded. Individual roaming paths are transient.

Export with the Godot 4.8 Mono console using `--headless --path . --export-release "Windows Desktop" dist/WayfarersWake.exe`. The preset uses the official 4.8 Mono Windows x64 release template under `.godot/templates/`. After clearing this cache, extract `templates/windows_release_x86_64.exe` from the official Mono template archive into `.godot/` again. The Windows runtime packages must be restored from NuGet on a fresh machine.

Run the Godot console executable with `--path . -- test` after building for a scripted render and persistence check. This uses a separate verification save directory. The movement benchmarks follow scripted paths and bypass player collision. Use `--path . -- test headwaters` for six drainage checks, a landing and reload test, and a return to the old seed 911 confluence camera. The Divide checks cover drainage on six seeds, landing, save reload, continental coordinates and a traversal on seed 1729. The Atlas run traverses 174 m west of the seed 911 landing on high settings. It logs the total time for 300 frames and the longest interval between samples. These measurements include frame pacing and depend on the machine and display settings.

**GC stress.** Add `gcstress` to any test run (for example `-- test bench gcstress`) to force a full .NET garbage collection every frame. It flushes out engine objects that are freed while still in use, a class of rare crash this project has had once. Godot keeps its last 30 logs in `%APPDATA%\Godot\app_userdata\Thornwake\logs`, so a rare error's full trace survives.

**The Isles (v2's terrain).** On the title screen, the right half of the last button, **Settle the Isles**, makes a world from the original Thornwake's terrain generator (`Game/WorldGen`, copied verbatim from ThornwakeNEW), retuned from continents to a 32 km world: islands with mountain spines, meandering rivers with sandbars and side channels, forks, lakes and coves, 0-300 m. v3's climate, biomes, plants, grass and look sit on top. Saves are `isles-<seed>-32.json`; Wake worlds are unchanged. `-- test look isles` shoots the board; `-- test v2probe` measures the generator and draws overhead maps.

**Look debug (F8).** In play or flight, F8 shows the live atmosphere values (time, rain, mist, twilight, fog distance and curve, height fog, volumetric fog, distance haze, exposure) along the bottom; further presses switch off fog, height fog, volumetric fog, distance haze and bloom in turn, named on screen, and the last returns to normal. Take a screenshot when a view looks wrong so it carries the numbers.

**Reference shots.** `--path . -- test look wake` (or `headwaters`) flies to the same eight views of seeds 911 and 1729, including a lake shore, a riverside and golden hour, and saves them to `Artifacts/Captures/view<family>-<seed>-<view>.png`. Add `pieces` to lay out every workshop piece and save the catalogue's icon sheet (`viewPieceIcons.png`), or `night` (`-- test look wake night`) for the lights-of-home views: a homestead by the landing and the nearest village at blue hour, at night and in night rain. Compare families or before and after a visual change.

**Frame-time benchmark.** Run `--path . -- test bench` after building. It walks, flies fast, skims 5 m above a lake, approaches a lit village and homestead at night, and circles the densest nearby forest at canopy height on Wake seed 911. Each leg also reports average draw calls, objects and triangles (the water leg must stay at least 60% over water and saves its last frame as `viewBenchWater.png`), records every frame, and prints average, p50, p95, p99, worst frame and hitches over 33 ms. It exits 1 if a leg breaks its budget (`BenchBudget` in `Tests/Benchmark.cs`: p95 within 12 ms, no frame over 33 ms). The result goes to `Artifacts/Logs/bench-latest.txt`. Baselines are kept in `Tests/Baselines/`. Run it before and after anything that touches terrain, vegetation, lighting or streaming.

Alden and the trader are exports from BadCharacters Studio. Alden uses the Wayfarer preset with back and prop set to none. Wildlife, structures, vegetation, sounds, and shaders are made for this project.
