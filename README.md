# Wayfarer’s Wake

Thornwake is the internal project name and the original save folder. Alden Wayfarer, the first explorer, is our playable character during development. He will not be a playable character in the finished game.

[Read the development journal](https://badsadcode.github.io/Thornwake2/). Only the devlog and its Pages workflow are published on the public repository’s main branch. The local pages branch tracks the website’s separate history.

Run **Play.bat** on this PC. It uses .NET 10, the local Godot 4.8 Mono packages in NuGet.Config and the engine in F:\Godot4.8. The first launch includes an asset import. You can also open project.godot in the Mono editor and press F5.

## River highlands and debug flight

Choose **Settle the river highlands** for the newest geography. The **Continue** button returns to the last played world. The three save generations use separate prefixes (`valley`, `wild`, `reach`) so even the same seed and size can have separate homes.

Walk south from the opening meadow to follow the river uphill. The water forks near Z 86 and runs over a rocky shelf near Z 186. The upper lake sits at Z 436, 55 m above the lower lake. Swimmers drift downstream, faster through whitewater. The current is a gameplay approximation. Water levels follow the generated terrain profile and do not yet respond to digging.

In the highlands, press **F6**, then **J** repeatedly to visit the rapids, upper lake, confluence and lower lake. Press **F6** again to return to your original position.

Press **F6** in play to enter a free camera. WASD moves horizontally, the mouse looks around, Space or E ascends and Ctrl or Q descends. Hold Shift to speed up or Alt to slow down. **T** cycles daylight, dusk, night and morning. **M** opens the chart. **H** hides the flight overlay. F6 returns you to Alden. Flight pauses the survival clock and preserves the grounded position even if you save and quit from the pause menu.

Follow the river north toward the lake near X −44, Z −296. The flight overlay and map name each region. Redrock has sandstone terraces, flat-topped trees and lizards. Look for pale willows, herons and frogs in the Fen. The Frostfell has snow-covered firs, owls and white hares. The Sunmeadow has wildflowers and kestrels. Watch for deer among the birches and maples of Amberwood and the evergreens of Pinewood.

## Your first evening

Start with seed 1729. The village is downstream in view across the river. Walk to the trees left of the meadow and use **E** to gather wood. A single tree gives the five logs needed for a lean-to. Come back to open ground and face north using **M** to check your heading. Press **B**, then click when the preview turns green. The entrances face south. **R** beside the shelter takes you to sunrise.

| Input | Action |
| --- | --- |
| WASD, mouse, wheel | Move, orbit and zoom |
| Shift, Ctrl, Space | Run, stalk quietly, jump |
| E | Gather, catch a nearby hare, cook or trade |
| F | Eat a meal |
| B, 1, 2 | Build mode, fire, lean-to |
| Left click or E, right click | Confirm or cancel placement |
| U | Upgrade the closest shelter or cabin |
| R, G | Sleep, harvest a homestead planter once per day |
| M, H | Local chart, toggle control hints |
| F3, F5 | Toggle performance mode, save now |
| Esc | Cancel the active overlay or pause |

Stay close to a hare while holding Ctrl to catch it. Stags graze and flee. A fire takes two wood and two stone. A cabin takes nine wood and four stone, then twelve wood and six stone for the homestead. Mara trades four logs and three stones for two meals. Rain and sprinting cost extra vitality. Warmth restores it and exhaustion sends you back to your last shelter.

## Saves and testing

The world size doubles from 8 through 4096 km per side. Reroll the seed for another valley. Each seed and size has its own save. Use **Cycle saved worlds** followed by **Open this world** to revisit an older one. Continue loads the most recent save. Saves are under `%APPDATA%\Godot\app_userdata\Thornwake`. The game saves every 28 seconds during play, on building, sleeping, pausing and normal exit.

The engine generates a 21 by 21 grid of 64 m tiles around the player with three detail levels. Distant regions are regenerated from the seed. Buildings and resource changes are recorded separately. Animals and traders resume local behavior when loaded. Individual roaming paths are transient.

Run the Godot console executable with `--path . -- test` after building for a scripted render and persistence check. This uses a separate verification save directory. The movement benchmark follows a scripted path and bypasses player collision.

Alden and the trader are exports from BadCharacters Studio. Alden uses the Wayfarer preset with back and prop set to none. Wildlife, structures, vegetation, sounds, and shaders are made for this project.
