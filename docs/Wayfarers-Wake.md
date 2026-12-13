# Wayfarer’s Wake

**Game design handbook · 12 December 2026 · Internal project name Thornwake**

> A world to live in, not a world to beat.

Follow a river because you wonder where it goes. Stay because there is a good place for a house above the bend. Come back from a difficult voyage and recognise your own window through the rain. Someone else might spend those same weeks building a trade in books, rebuilding a bridge or drawing maps. All of them are playing the game properly.

This is the record of our design conversations. **Playable** describes the current Windows prototype. **Direction** records what we want to protect as the game grows. **Ideas** are proposals worth remembering. **Open** means there is still a decision to make. The old project is a source of ideas and lessons. The current conversation takes precedence where the two disagree.

[Play and controls](../README.md) · [Land and exploration](#land-and-exploration) · [Water and sailing](#water-and-sailing) · [Survival](#survival) · [Building](#building) · [Settlements and factions](#settlements-and-factions) · [Knowledge and craft](#knowledge-and-craft) · [Alden](#alden-wayfarer) · [Development and devlog](#development-and-devlog) · [Playtest questions](#playtest-questions)

## What a good evening feels like

A traveller follows the noise of rapids and spots a calmer stretch downstream. There are tracks near the trees, berries along the bank, and a village on the far shore. They gather enough timber for a rough shelter. By the next rain they have added a roof and a little covered porch. Weeks later the same site has stairs down to a jetty, a smoking chimney, a dry place for maps, and a spare bed for a friend.

The settlement across the water has been busy too. A missing caravan has made supplies scarce. Someone has put up a notice about a damaged bridge. The player can help, sell timber, explore the hills or go fishing. The town should have a future even if the player sails away.

That is a target experience. Several parts of it are still ahead of the prototype.

## Land and exploration

**Direction.** Geography should make sense at walking speed, from a boat and from a mountaintop. Different seeds should offer different lives. The same seed, world size and generator version should return you to the same places. A home, a felled tree and eventually a dug channel are changes the world remembers.

| World property | Design intent |
| --- | --- |
| Size | Square worlds from 8 through 4,096 km per side, doubling each step. The largest covers 16,777,216 km². |
| Landforms | Recognisable mountain chains, high passes, wooded foothills, eroded valleys, floodplains, cliffs, islands, irregular lakes, deltas and sheltered coves. Leave enough attractive, accessible land for building. |
| Drainage | Relief should explain where water goes. Tributaries converge, channels grow downstream, lakes occupy basins and rivers find outlets. |
| Starting places | Choose a viable dry site in the generated landscape. Preserve room for surprise. Avoid putting the same village, fork and two lakes beside every new character. |
| Travel | Let distant silhouettes, water, smoke, windows, wildlife and roads suggest destinations. A player should be able to give directions by landmarks. |
| Persistence | Save world changes independently of streamed scenery. Keep older geography available when changing the generator. |
| Performance | A continuous walk from an open ridge into dense woodland matters more than a spectacular still image. Check frame times, streaming, collisions and visible changes between detail levels. |

### How the terrain experiments relate

The save prefix identifies the landscape a player settled. These development labels need not become final lore.

| Save family | What it preserves |
| --- | --- |
| `valley` | Original playable valley in this project. |
| `wild` | Wider wilderness and regional variety. |
| `reach` | River highlands with a known starter river, fork, rapids, upper lake and lower lake. Useful for repeatable tests. |
| `atlas` | Seed-dependent starting sites, broad folds, coasts, distant landscapes and varied woodland. The repeating watershed layout remained a weakness. |
| `divide` | Previous terrain experiment. Shape uplands and shelves first, find outlets, accumulate runoff, cut valleys and route the water again. Sample the resulting landscape as the player travels. |
| `headwaters` | Uses the original Thornwake approach to drainage and erosion on the Divide's regional terrain. Its geography is frozen by a fingerprint test. |
| `wake` | Default for new worlds since 12 December 2026. Headwaters drainage with a climate that follows elevation, blended habitats, rivers sized by catchment and beaches only on gentle shores. |

**Why the rivers changed.** The Divide sometimes carved the path of runoff through flooded basins, leaving narrow channels inside larger bodies of water. Headwaters counts the water flowing through a lake but stops carving at the shore. Where tributaries meet, they share one riverbed.

**How it works.** Flood inland from sea level to find outlets, route water down the steepest of eight slopes and erode for ten passes. Rank basins by volume, keeping lakes at least four cells in area and eight metres deep within a 3% land budget. Fill smaller hollows with sediment. Trace and smooth streams between sources, junctions and shores. The upstream area needed for a stream is scaled to about 0.30 km² for these 8.192 km regions. The original game's continent generator remains separate.

**Wake climate.** Temperature is the regional heat field minus about 0.2 per 100 m of elevation. A floor keeps snowfields off ground below about 33 m. Ground near water is wetter. Each plant reads the climate with a small random shift, so habitats mingle across a border instead of meeting at a line, and cliff stone and soils fade between Redrock and grey rock. River half-width grows with the square root of catchment, from about 1.8 m at the first stream to about 12 m in an 8 km region's main river.

**Open.** Headwaters and the Divide use regional maps with deep water at their boundaries. This makes generation practical at large scales but can still produce repeating geography. Look for artificial channels, abrupt joins, excessive lakes, terrain that is too steep to inhabit and places where the distant coastline disagrees with the near shore. Keep the ability to compare old and new worlds. The goal is geographic plausibility. Determinism only answers whether a world repeats reliably.

### Art direction and habitats

Use Valheim as a visual reference for the way light, fog and atmosphere give simple forms emotional weight. Develop our own models, construction pieces, scenery and shaders. The lower panorama in [Alden’s original concept sheet](Art/Alden-Wayfarer.png) is a particularly useful target. Look for stacked mountain silhouettes, islands receding into haze, a thread of river, low cloud, colourful forest, long shadows and warm low sun.

**Playable.** Godot Forward+ renders a stylised low-poly landscape with a changing sky, sunlight, rain, wind in foliage, water, fog and warm village lights. Since 12 December 2026 the image uses AgX tonemapping, ambient light and reflections taken from the sky, and aerial perspective that tints distance toward the sky colour. Height fog follows the local valley floor and gathers into morning mist that clears by mid-morning. High detail adds short-range volumetric fog for light shafts and screen-space bounce light. Judge changes on the reference shots (`-- test look wake`).

**Far forests.** Beyond the detailed tiles (about 670 m) the distant landscape grows its own trees out to about 2 km in High detail: small solid clumps, a cone for conifers and a crown for broadleaf trees, tinted per habitat. They follow the near-forest rules (forest noise, habitat, treeline, no trees on steep ground or by water), thinned to about a third and drawn larger, one batch per shape per 256 m sector, without shadows. Inside the detailed ring they hide and the full trees take over. Texture impostors were rejected: alpha-cut cards and overdraw were the old project's tree problem, and flat pictures would not suit the faceted style.

**Lights of home.** Windows are dark glass by day and glow warm from dusk, at night and early in storms. Hearths and window light switch with them. The player's own home throws area light from its side windows onto the ground in High detail; village windows use cheaper spotlights. Moonlight takes over from the sun at night, nights are a little brighter to the eye and colour fades in moonlight. A lit window should be recognisable from across a valley in the rain.

**Terrain surface.** In Wake worlds the ground colour is computed at every corner of the terrain squares, near and far, and blends across each facet while the facet keeps its flat lighting. The landscape stays low-poly without reading as a grid. The terrain shader turns steep facets to rock one face at a time, adds gentle colour breakup tied to the world, and darkens ground with a sheen in rain. Under heavy overcast the sun disc, sharp glints and unshaded spray follow the light. Headwaters, Atlas and the Divide use a coarser distant landscape beyond the detailed tiles. F3 trades some range and rendering detail for performance.

| Habitat | Recognisable cues |
| --- | --- |
| Pinewood | Evergreen canopy, birch, fern, shade, deer and hares. |
| Sunmeadow | Open grassy slopes, wildflowers, scattered trees and kestrels. |
| Fen | Wet banks, willows, reeds, frogs and herons. |
| Redrock | Rust-coloured stone, layered outcrops, sparse flat-topped trees and lizards. |
| Frostfell | Snow, pale fir branches, owls and white hares. |
| Amberwood | Gold and copper foliage, woodland clearings and deer. |

**Direction.** Let elevation, exposure, moisture and water explain these communities. Mix species at borders. Vary tree age, density, silhouettes and understory. Keep bare rock on steep faces and preserve clearings, paths and views. Animals should graze, flee, forage and belong to their habitats. Further work includes believable routines and persistence beyond the immediate player area.

## Water and sailing

Water is a major reason to explore. Sailing is a long-term priority. A river should already be worth following on foot.

**Playable.** Since 12 December 2026 the bed shows through shallow water and fades to deep teal with depth. The water body takes sunlight and shadow, and the sky and sun reflect from the surface. Foam laps wherever the water is thin, at banks, rocks and posts. Streaks drift with the current and rapids churn white. Foam comes from three of the old project's water masks, made seamless and packed into one streamed texture (`Assets/Textures/Water/foam.png`). The light model follows the earlier River project. Alden swims and can drift in a current. Some reaches have steep drops and spray. Generated water levels are an approximation. There are no playable sailing boats or player-dug waterways yet.

**Direction for rivers.** The surface should tell the player what the current will do. Show the bed in the shallows, darker water in deep pools, warm reflections at sunset, ripples travelling downstream, foam collecting at rocks and lapping against the bank. Current should split around islands, speed up in narrows and leave quiet water behind obstacles. Include calm stretches, eddies, whitewater, falls, mist and eventually an underwater view.

**Direction for oceans.** A calm morning, a stiff breeze and a storm should change both the view and how a captain sails. Give weather time to build. Open oceans can have enormous rolling waves, shorter wind chop, white crests, spray and poor visibility. Headlands, islands, bays and harbours should offer shelter. The test is whether reaching the lights of home feels like a relief.

**Implementation idea.** Move the actual sea surface with animated vertex displacement. Use the same wave parameters and clock for visible crests and vessel buoyancy. Sample the bow, stern and both sides for pitch and roll. Shaders can add smaller ripples, glints, reflections, depth and foam. Boat classes, controls, navigation, crew roles and consequences of wrecks remain open.

**Terraforming.** Preserve the pleasure of reshaping land and seeing water respond. Dig, raise, level and eventually cut a channel or make a harbour. Water needs to respect changed banks and connected levels. A convincing local response is the goal. The exact model, tools, ownership boundaries, costs and performance limits remain open. Save edits and revisit them after travelling away.

## Survival

**Direction.** Keep attention on the landscape. Hunger, cold, rain and fatigue should create reasons to prepare, eat and seek shelter without constant meter maintenance. A warm room should visibly and practically matter. Older notes describe harsher needs, sickness and injuries. Treat those as options to evaluate against the simpler brief.

**Playable.** One vitality bar, meals, berries, gathered wood and stone, catching hares, cooking, trading with Mara, shelter upgrades, rest and porch harvesting. Rain and sprinting cost more energy. Exhaustion currently returns the character to shelter or the starting place. The campfire, lean-to, cabin and homestead are a temporary progression alongside the modular workshop.

**Ideas.** Regrowth, growing food, fishing, hunting, tracking, drying or smoking food, spoilage, better storage and repairs. Let weather, daylight, tools and skill affect work where players can understand why. A future sandbox could offer different rates or severity. Permanent death and inheritance remain open.

## Building

> If someone in the world built it, the player should be able to build it too.

This is the guiding rule for ordinary architecture, from a cottage or kennel to a bridge, market or harbour. A visitor should be able to walk around a beautiful village house, understand how the roof is carried and build their own interpretation. Alden’s one memorial is a deliberate exception.

**Playable.** The workshop offers 19 pieces with permissive overlap. Since 12 December 2026 every piece needs support (the "simple chain" rule below) and costs wood or stone (`Game/Building/Materials.cs`, moving to a content file next). Dismantling refunds in full; only pieces that were paid for refund.

**Support, decided 12 December 2026.** A piece stands if one of its joint points touches the ground (within 35 cm), or if it touches a piece that stands, by a shared joint or by resting inside it. There are no span limits, so bold piers and overhangs are fine. The workshop refuses a piece without support and says why. Dismantling a piece that others rest on is refused ("Remove the pieces resting on this first"), so nothing is lost by accident. Creative mode ignores support. Pieces from saves made before the rule stay, but do not count as support. Code: `Game/Building/Support.cs`; checks: `Tests/SupportTests.cs`. A window, shutter or doorway piece describes a shape today. Working hinges, shelter detection and furnishing systems are separate work.

| Category | Pieces |
| --- | --- |
| Floors | Plank floor, slatted floor, flagstone floor, stairs |
| Framing | Post, beam, cross frame, portico |
| Walls | Wall, half wall, railing, masonry wall |
| Openings | Doorway, window, shutter |
| Roofing | Roof panel, thatch, slate, gable |

### What should feel effortless

- Aim at an edge, face or corner. A transparent preview and visible joint explain the proposed connection. Show why a placement fails.
- Keep automatic alignment, manual selection of both ends of a connection, free placement and intentional overlap for architectural tricks. Preserve fine rotation and non-square buildings.
- Allow a player standing on a dock to choose the top end of a support and extend it downward. Avoid forcing them to swim underneath.
- Zoom into first person and look straight up to install a beam or floor overhead. The preview should agree with what one click places.
- Keep placing the same piece without reopening a menu. Dismantle the exact piece under the cursor. Recover materials when costs exist.
- Preserve the old menu’s useful qualities. Categories, pictures of actual pieces, keyboard and mouse selection, material variants, costs beside available stock and legible snap feedback. The full material selector and cost display are future work.

**Current shortcuts.** B opens the workshop. Tab releases the pointer for picture selection. V cycles a category. Q/E cycle the new piece’s connection point, Ctrl with Q/E changes the target point. Shift ignores snapping. Wheel turns 22.5°, Alt with wheel turns 2.5°, Ctrl with wheel zooms. Page Up and Page Down also zoom. Left click places, middle click dismantles, right click closes. F7 doubles reach and waives legacy camp costs. See the [control guide](../README.md#timber-workshop) for quick slots.

### From shelter to home

**Direction.** Build around the landscape. Use raised timber supports, stone footings and a terrace to make a hillside livable. Leave the slope and the view intact. Expand into half and angled sections, posts and braces, arches, roof pitches, corners, ridges and overhangs. Add operable doors, windows and shutters, chimneys, balconies, storage, fireplaces, beds, tables, shelves and lanterns. Let players upgrade, maintain, damage and repair individual pieces. Structural feedback should make intuitive sense.

A first complete test home is a timber cottage on a riverbank with a working fireplace, a covered porch and a jetty. Sit on the porch during a thunderstorm. Check that the roof keeps the rain out, the chimney draws smoke, light escapes through windows, the jetty reaches usable water and the house survives a full trip away and back.

**Decided.** Dismantling returns all of a piece's materials (Tom, 12 December 2026).

**Direction: data-driven content.** Building pieces, items and recipes belong in content files that are loaded at startup, so a new piece, item or recipe does not need new code. Every building element from the original Thornwake gets an equivalent here.

**Playable data.** Since 12 December 2026 the 19 workshop pieces and their costs live in `Content/pieces.json` and items in `Content/items.json`. A piece's behaviour (deck, panel, post or beam; rise; height; opening; gable outline) decides its joints, collision and snapping. Shapes start as recipes of boxes (Tom's choice); the original hand-made meshes remain as named builders, and GLB models can be added later where a piece needs them. Saves store pieces by id, and older saves that stored numbers still load.

**Added from the original Thornwake (batch A, 12 December 2026).** Half and quarter floors, a log foundation and a foundation on stilts (legs that count as touching the ground), a narrow and a quarter wall, a narrow rail, steep stairs and steps, steep tile, thatch and slate roofs, and a low gable. Pieces now take a width, depth, surface (floor, stairs or roof), rise, lift and legs from the data, and the catalogue fits any number of categories and pieces.

**Added (batch B, 12 December 2026).** Triangle floors, half, quarter and triangle foundations, diagonal walls (full, half height, window, doorway), a diagonal fence, and steep and low peaks. Recipes gained polygon prisms and a yaw turn. Deck edges now know their outward direction, so snapping works at any angle: a triangle's long edge takes a diagonal wall or another deck. This also fixed floors and stairs snapped to a floor's left or right edge, which used to land on top of it. Categories: Floors, Foundations, Stairs, Framing, Walls, Fences, Openings, Roofs, Gables.

**Added (batch C, 12 December 2026).** Ridges, outer (hip) and inner (valley) corners and roof peaks, each low (26.6°) and steep (45°), and a flat roof you can walk on. Roof decks take a profile (slope, ridge, outer, inner, peak) that gives their height at any point, so collision and joints follow the real surface. A deck snapped to another deck now keeps the host's orientation when it has an edge facing the host: floors keep their planks' direction, roofs continue their slope sideways or downhill, and ridges extend along their line. Decks without a facing edge, such as a triangle meeting a triangle's long edge, still turn to reach across.

**Materials (13 December 2026).** A piece can come in several materials, defined in `Content/pieces.json`: a material overrides palette colours, and a piece can give a material its own cost or shape. X cycles materials in the workshop and placed pieces remember theirs. Every roof shape comes in tile, thatch and slate. The separate thatch and slate roofs are now materials of the roof, and their old ids still load as aliases.

**Stations and recipes (13 December 2026).** Stations are workshop pieces of a new fixture type, set where you aim on the ground or a floor and held up by the same support rule: workbench, carpenter's bench, cooking station, hearth oven, kiln and forge. Recipes live in `Content/recipes.json` (station or "hand", inputs, outputs). E at a station opens its list, C crafts by hand. The first chain: plant fibre into rope by hand, wood into planks at the workbench, planks into shingles at the carpenter's bench, raw meat into meals at the cooking station, wood into charcoal and stone into lime at the kiln. Station costs use crafted goods: the carpenter's bench needs rope, the forge needs lime. **Open:** the forge's nails need iron ore, and nothing yields ore yet. Clay and ore deposits are a natural next step for the land.

**Camp pieces (13 December 2026).** The last of v2's building list: a campfire and a lean-to join the workshop, in a Camp category that also holds the stations (a separate eleventh category would have had no number key). Behaviour comes from two new data flags: `warm` (stand near it to slowly restore vitality) and `rest` (R sleeps here until dawn for that much vitality, and the nearest one is home when you collapse). Cooking at the campfire is just a recipe at the "campfire" station, so no special code. The older quick camps (1/2, upgraded with U to cabin and homestead) are kept alongside; whether to retire them is Tom's call.

**Iron ore and crafted goods in costs (13 December 2026).** Closes the forge's dead end: iron-bearing rocks (skin 25, a grey boulder with rust lumps) replace some ordinary rocks, chosen by hash and elevation: about a quarter of rocks above 90 m, one in eleven above 45 m, one in fifty below (about 6% across a mountainous test area). Gathering one ("iron_rock" in the gather table) gives 2 iron ore and a stone. Costs now follow a simple rule: rough pieces (frames, walls, floors, foundations) stay on raw wood and stone so early building is unchanged; finished pieces take crafted goods: slats and shutters planks, doors, chairs and tables planks and nails, tile roofs shingles, masonry lime, lantern nails and charcoal. A content test walks the gather table and recipes and fails if any cost is unreachable. Thatch is now the default roof material (Tom's call), so a first roof costs branches and fibre; tile (shingles) and slate are upgrades. Roofs saved before materials existed carry no material and load as tile, as they were.

**Doors and decor (13 December 2026).** A door fits a doorway's opening, opens and closes with E, swings on its hinge, blocks the way only when closed, and stays open across saves. Decor pieces are fixtures: chair, table, planter, painting, lantern and rug. Content flags give them behaviour without code: `mount: wall` hangs a painting on the wall face you look at, `light` gives a lantern a lamp that switches with the lights of home, and `solid: false` lets you walk over a rug.

**Still to add from the original Thornwake.** Camp pieces (campfire, lean-to) in the workshop. Crafted goods (planks, shingles, nails) are not yet used by building costs, and the forge needs an ore source.

**Open.** How should moving terrain affect foundations, water and neighbours? Which options belong in creative mode and which should be available everywhere?

## Settlements and factions

**Playable.** Villages, lit houses and Mara’s basic exchange give the world signs of life. The current houses are assembled separately from player construction. NPCs should stand still when idle, with no side-to-side movement suggesting that they are walking. Use regular walk and run animations.

**Direction.** Build settlement blueprints out of the same individual pieces and placement rules used by players. A blueprint describes how to assemble a building. Adapt it to terrain, culture, local resources and prosperity. A fishing cottage, merchant warehouse, mountain home, dog shelter and harbour should belong to the same construction system. Distant buildings could be batched for rendering while each piece retains its own saved state.

The world should keep living beyond sight of the player. [BadFactions](https://github.com/badsadcode/BadFactions) is Tom’s separate simulation library, begun after the original Thornwake. The intended relationship is that factions can live, trade, disagree and fight while the game shows the consequences. Integration is future work. The original Thornwake documents do not define its interface.

**Ideas for visible consequences**

- A trading route fails. The shelves empty, prices move and a tavern rumour points toward a damaged wagon.
- A village with enough supplies adds houses, repairs its bridge or replaces a timber storehouse with masonry.
- A neglected settlement decays. A player can salvage, restore or help resupply it. A small fishing village may grow into a port.
- Villagers should have routines, homes and work. A settlement needs to look occupied at different times of day and in different weather.
- Players can participate without needing to direct every event. Trade, travel, domestic life and exploration should be viable choices alongside conflict.

**Multiplayer direction.** Eventually friends should settle the same world, work on a shared house, exchange goods and knowledge, and return to what they built. Keep simulation, persistent identity and ownership in mind when designing world edits. Authority, hosting, time while offline, land claims, permissions, grief protection and conflict rules are open. The prototype is single-player.

## Knowledge and craft

> Learn by doing. Discover by exploring. Improve through practice. Share knowledge through teaching and writing. Leave something behind.

**Direction.** Separate **skill**, the ability to do a job well, from **knowledge**, the techniques and recipes a person has learned. An inexperienced carpenter can know the design of a fine chair. A skilled carpenter might still want to learn how a particular mountain village builds a roof.

These are design intentions for the new game. The old prototype had some basic skill advancement. It did not establish the full system described here.

| Question | Preferred answer |
| --- | --- |
| Who can learn? | Anyone. Backgrounds, cultures or traits could offer a head start. Let people change professions. |
| How does practice help? | Better quality, speed, efficiency, reliability and material use. Avoid turning every basic job into a level gate. |
| What makes an item valuable? | The maker’s skill, tools, material, technique and perhaps a little luck. Quality can affect durability, performance and trade value. |
| What makes exploration useful? | New ingredients, local techniques, a rare manual, a teacher, a ruined workshop, or a particularly clever roof joint. |
| How does knowledge travel? | Demonstration, teaching, books, journals, recipes, maps and the work of scribes. |

**Ideas.** Use a common way of describing work through inputs, tools, a station, time, conditions and results. A sawmill, kitchen, tannery, forge or brewery can draw on the same rules. Felling a tree should feel like a small achievement with a few satisfying actions. Avoid turning routine jobs into chores. Let players discover properties through experimentation, record useful recipes and sell the knowledge. Trade could support explorers, architects, craftspeople, cartographers, scholars and travelling booksellers.

### Books as teachers

The older design proposed books written in the voices of people in the world. Start with one or two practical guides. Find, buy, copy or trade other volumes. Let the author have opinions, jokes and local wisdom. A margin note should still give the player plain instructions. Optional hints can help anyone who gets stuck.

One example from the original notes is *Notes on Felling, by Old Berta of the Marsh Woods*.

> “Never fell into the wind, lad. The wind decides where a tree lands, not you.”

That line describes a proposed mechanic. Books in a released build must give advice that works in that build. Some books might teach a small amount of skill or a technique. Rare master works could explain more. Architecture could be learned by examining a building, buying a manual, experimenting or studying under an NPC or another player.

### Journals and legacy

**Idea from the original design.** Writing is voluntary. A journal takes paper, ink, light and time. Writing updates a record of what the character knows and some of their practical experience. If a character dies permanently, someone who finds the book could learn back a share of that experience by reading it.

The journal is a physical object. Leave it on a shelf, carry it on a dangerous trip, lose it with a body, copy it for a friend, sell it, steal it or watch it burn. A scribe could make a living from copies. An old diary in a ruin can carry a stranger’s story as well as a lesson.

The old notes mention 50% recorded skill as an example and configurable automatic inheritance from 0 to 100%. These numbers are uncommitted. Whether permanent death exists in the standard game, what transfers automatically, who can read a journal and whether multiple copies stack are open.

**Other possibilities from the old notes.** Hand-drawn maps, player-written recipe collections and, if magic belongs in the game, grimoires, runes and spell components learned through exploration. Magic, its costs and the possibility of mistakes or backfires are optional ideas. No magic system has been agreed for this build.

## Alden Wayfarer

**The First Explorer.** Alden began as a test character, a little blocky traveller in a green tunic, brown trousers and boots. Tom and Noor named him on 5 October 2026 according to the original Hall of Fame. He acquired a personality and a place in the history of the world. He has walked through versions of the landscape that nobody else can ever visit.

Alden remains playable through development. Use the regular walk and run clips and keep the playable model free of staff and backpack. In the final game he should belong to the world’s history. Players will have their own characters.

![Original Alden Wayfarer concept sheet, including the explorer, monument, belongings and mountain panorama](Art/Alden-Wayfarer.png)

The historical artwork carries the working title Thornwake. The public game title is **Wayfarer’s Wake**. Preserve the artwork as drawn.

### The words on the concept sheet

> Before there were towns, roads, kingdoms, monsters, or stories, one man wandered the world simply because someone had to test it.
>
> He climbed the first mountains. Crossed the first rivers. Stood upon lands that no longer exist.
>
> Day One Explorer.

### One statue in each world

**Direction and prototype.** Exactly one monument per generated world, from the smallest to the largest. It belongs somewhere worth reaching, with an outlook over the world. Keep it unmarked. Visiting should feel like a personal discovery. Preserve its location through saves. Protect it from construction, destruction and future terrain edits. A player may recreate ordinary village architecture. This monument remains unique.

The stone explorer carries his staff and backpack. Keep his blocky silhouette, mountain emblem, moss, wildflowers, worn steps, lantern, travel pack, bedroll, mug, map or field notes, and the small **EXPLORE · TEST · BREAK · REPEAT** detail.

> **ALDEN WAYFARER**  
> THE FIRST EXPLORER
>
> He went first  
> because somebody had to.

**Playable.** Approach the inscription on foot and press E. The camera moves close enough to read it. The current keepsake is a gold mountain seal on the local chart. It gives no location pin. F6 then K is a development shortcut for inspection. Flying there does not count as discovery.

**Open.** Decide on the final prize, whether a discovery is personal or shared in multiplayer, and how much help a traveller should get. Possible clues include old paintings, journals, manuscripts, rumours and folklore. Keep the mystery intact when writing public updates.

**Idea.** Alden’s scattered journals could carry sketches, practical discoveries, weather complaints and the occasional piece of questionable advice. A draft example from our conversation follows.

> “Day 47. Discovered that the berries are edible. Further research is required to establish whether they should be eaten.”

## Development and devlog

**Technology.** Godot 4.8 Mono, C#, .NET 10 and Forward+. Keep absolute world coordinates precise and render nearby scenery around a moving local origin. Stream the nearby world, simplify distant geometry and store changes separately. Test the smallest and largest maps. Preserve the ability to load previous worlds when the generator changes. Keep a standalone Windows EXE available for playtesting.

**Workflow.** Study what the earlier projects did well and write new implementations. Leave the character and animal generators unchanged. Keep code, assets, tests, captures, release builds and public stories organised separately. The [README](../README.md) contains controls, paths and build instructions.

| Reference | Why it matters |
| --- | --- |
| `F:\Codex\ThornwakeNEW\` | Original Thornwake. Study landforms, water, terraforming, building, menu previews and design history. It has known flaws and is not the final specification. |
| `docs/GAMEPLAY_DESIGN.md` in the old project | Agreed historical notes on professions, books, journals, practical skills, crafting and death. More specific than the old design bible. |
| `Persistent_Fantasy_Life_RPG_Game_Design_Bible_v0.1.md` in the old project | Broader reference and possibilities. Reassess them against the present game. |
| `docs/HALL_OF_FAME.md` in the old project | Alden’s naming, original role and mountain panorama art direction. |
| `F:\Sage\BadCharacterStudio\` and [BadZoo](https://github.com/badsadcode/Badzoo) | Character animation and animal generation references. |
| `D:\Sage\Riverborn\` | Canoe movement, flow and shared visual and physical waves. |
| `E:\Claude\Projects\River\` | River flow, branching currents, depth, whitewater, falls, eddies, underwater effects and raft buoyancy. Riverborn’s water shader credits an earlier version of this project. |
| [BadFactions](https://github.com/badsadcode/BadFactions) | Separately developed living-world simulation. |
| [Thornwake2](https://github.com/badsadcode/Thornwake2) | Project repository name. Keep the game source and private design notes separate from public website deployment. |

### The public journal

[Wayfarer’s Wake on GitHub Pages](https://badsadcode.github.io/Thornwake2/) uses GitHub Actions for deployment. Give it the atmosphere of a field journal. Use a welcoming layout, real in-game pictures, everyday language and occasional dry humour. Tell readers what changed for the person walking the trail. Explain a river by describing what happened to Alden when he tried to swim across it. Save the engineering details for development notes.

The first three entries are *The first explorer*, *Six reasons to get lost* and *A light across the water*. Possible later stories include the first crooked dock, following rain from the mountains to the coast and coming home under sail. Publish features as playable only when they are. This handbook is internal and contains spoilers.

## Playtest questions

These are practical ways to judge the vision, rather than a promised release schedule.

1. **The land.** Fly over two seeds and identify a ridge, headwaters, tributaries, a lake outlet, a broad valley, a good building site and a route to the coast. Do the water and slopes agree? Does each place have its own silhouette?
2. **The walk.** Walk down an open ridge into dense trees at dusk. Watch the far treeline, ground cover, shadows, fog and frame times. Can you see a warm window and actually walk there?
3. **The home.** Build a raised cottage and pier using the same joints a village would use. Reach the underside from above and the roof from below. Leave, quit, reopen the world and inspect every connection.
4. **The current.** Predict what a river will do from the surface, then swim it. Later repeat the experiment in a boat and in a storm. Can an inexperienced sailor recognise shelter?
5. **The living world.** Leave a village short of supplies. Return after a few days. Can the player infer what happened by looking and talking to people?
6. **The craft.** Learn an unfamiliar joint from someone else, use it at home and leave an instruction book for a friend. Is there a reason to value a skilled carpenter?
7. **The explorer.** Let someone discover Alden without a waypoint. Do they understand who he was and why this particular view mattered to him?

When a decision changes, update the relevant section. Keep experiments, future ambitions and what a player can do today distinguishable.



**Grass like v2 (13 December 2026).** Tom asked for v2's grass distribution and density. Near (LOD 0) tiles now carry short tufts, v2's five-blade shape, at up to ~1.3 per m² on open ground, a third of that under forest, none in water, on beaches, snow or pale sand, sparse on red rock and dry ground, and thinning on slopes from ~35° to ~45° (measured over 8 m, so v3's fine 2 m bumps do not count; v3's hills are steeper than v2's, so v2's 26-35° cutoff left them bare). Built off the main thread from the tile's own mesh grid (heights follow the drawn triangles), coloured halfway between the ground and v2's green, dark at the root; drawn within ~75 m, so the benchmark barely moved (walk 2.60 to 2.65 ms). Floors, foundations and stairs hide the grass under them; building or dismantling one re-mounts its tile.

**The Isles: v2's terrain in v3 (13 December 2026).** Tom asked whether v3 could use the original Thornwake's terrain generation, "really, really good". v2's Game/WorldGen is a pure, deterministic, thread-safe library (37 files, no Godot), copied verbatim. Its scale is continental (512-2048 km, mountains to 3.8 km, volcanoes 9-16 km wide), so the Isles profile retunes it: 32 km, three landmasses at the largest radius v2 allows, lowland 55 m, mountains 230 m, rivers from 1.2 km² of catchment, landform modules at 15% size (full-size volcanoes made a 1 km plateau). Plan 0.6 s at world start, ~1 us a sample; a full view streams in 1.1-1.8 s (Wake 0.9-1.0 s). The adapter (Game/World/Isles.cs) answers Wake's SampleDivide from v2's samples: signed bank from v2's river widths, lake distance and a 3.5% sea shore; flow and rapids from the nearest reach's direction and fall. The landing, summit and lookouts are surveyed from v2's plan (Wake's pickers search near the map centre, which can be sea, and loop until they find land). **Open:** too many small wetland ponds at this scale; v2's rock kit, cliffs and its own biome colours are v2 rendering, not ported (v3's look is used); volcanoes and fjords only at small size.