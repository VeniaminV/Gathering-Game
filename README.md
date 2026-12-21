# Survival Craft (working title)

A cozy post-apocalyptic gathering + building game for mobile and Steam, made in Unity.
A meteor brought a living alien crystal to Earth. You wake up alone in an overgrown suburb, gather, rebuild a camp, recruit survivors and slowly find out what the crystal is.

This repo is a **playable prototype of the full story** (5 zones, a few hours). Everything (world, characters, UI, music) is built from code out of simple shapes, so there are no scenes or prefabs to set up.

## How to open and play

1. Install **Unity 6** (6000.0 LTS or newer) with Unity Hub.
2. Clone this repo.
3. Unity Hub → **Add** → **Add project from disk** → pick the cloned `Gathering-Game` folder. If Hub asks for an editor version, choose your Unity 6 install.
4. Wait for the first import, then press **Play**. It works in any scene, even an empty one. The game builds itself on Play.

Progress saves automatically (every 20s and on quit). To start over: **Menu → New game**.

## Updating to the latest version

Unity edits `Packages/manifest.json` when it opens the project, and that local change can make `git pull` refuse to update. Close Unity, then in the project folder:

```
git checkout -- Packages/manifest.json
git pull
```

(GitHub Desktop: right-click the changed files → **Discard changes**, then **Pull origin**.)

Reopen the project and check the version at the bottom of the pause menu (Esc). If it still looks old, open the **Console** and look for red errors.

## Controls

| Action | PC | Mobile | Controller |
| --- | --- | --- | --- |
| Move | WASD / arrows | left joystick (anywhere on the left half) | left stick |
| Sprint (a few seconds, then you need a breather) | hold Shift | push the joystick past the outer ring (the knob turns orange) | hold RB or click the left stick |
| Aim | mouse | right joystick | right stick |
| Attack | left click | drag the right joystick | RT |
| Gather | hold Space, or click a tree/rock | hold the green Gather button | hold X |
| Use / talk / rebuild / upgrade / search | E | blue Use button | A |
| Close a menu | E or Esc | X button | B |
| Build mode: rotate / place / leave | R / green button or click / Esc | Rotate / Place it / Done buttons | Y / A / B |
| Swap weapon / ammo | Q / mouse wheel / 1-6, X | Swap button, tap the weapon again | Y, LB |
| Heal (food, meds) | F | Heal button | B |
| Bag, Build, Map, Journal, Tasks, Shop, Menu | I, B, M, J, T, G, Esc | buttons in the top right | D-pad up, down, View/Back, left, right; Start |

With a controller, menus get a gold outline: move it with the D-pad or left stick, press A. Just pick up a pad and press a button; moving the mouse switches back.

**F9** opens the password-locked developer menu (also the small "dev" button at the bottom of the pause menu). **F1** turns on touch controls in the editor so you can test the mobile layout with the mouse (touch mode also turns on the placeholder ads). **H** hides the controls hint.

## What's in the game

- **5 zones** that unlock in story order: Overgrown Suburb → Whispering Forest → City Ruins → Frozen Research Station → Crystal Hollow. Each gate is guarded by a **boss** (Alpha Wolf, Brick the raider boss, Crystal Brute, Frost Stalker) and the story ends at the Crystal Heart. Each outer zone has a ruined **travel tower**: rebuild it (after the Radio Mast at camp) and you can travel to every place you've found in that zone from the world map.
- **Walk-in buildings:** 7 houses on Maple Street, a ranger's and a hunter's cabin in the forest, a corner store and a pharmacy in the city, a research hut in the snow, and the two houses you rebuild at camp. Walk through the door and the roof and upper walls turn see-through so you can see the furnished rooms. Fridges, cupboards, wardrobes, nightstands, shelves, lockers and tills can be **searched once** (press E and stay close for a second). Searched spots stay searched forever, unlike trees that grow back. A pill at the top shows how many spots are left in the building, and the minimap marks buildings that still have loot.
- **Ellie's diary:** six pages hidden in the Maple Street houses tell what happened when the meteor fell. They're collected in the Journal.
- **See-through trees and buildings:** anything big between the camera and you fades out, so you never lose your character behind a tree or a tower.
- **Gathering:** wood, stone, scrap, fiber, crystal, the four ores (iron, copper, coal, gold), plus berries and raw meat from animals. Only discovered resources show up. The backpack has a cap, so you drop things off at the Stash.
- **Base:** one main camp, laid out in districts: a plaza round the campfire, a crafting row to the west (Workshop, Workbench, Forge, Gunsmith), homes and the tent to the east, the Lab and Radio Mast to the north, storage and farm plots to the south, with dirt paths between them. Ruins get rebuilt (Workbench, 2 Houses, Gunsmith Stand, Workshop, Forge, Radio Mast, Lab) and then **upgraded** to level 2-3 (walk up and press E). Upgrades unlock recipes, beds, faster crafting and longer offline gathering, and the buildings visibly grow.
- **Build mode (B):** pick a campfire, fence, lamp, planter, bench, picnic table, veggie garden, well, scarecrow or a **defense** (wall, spike trap, turret). A see-through copy follows your mouse (on phones it sits in front of you): green fits, red doesn't, and the bar says why. Press the green button to set it down, rotate with R. **Demolish mode** takes things down for 80% of their cost, and can repair damaged things (turrets need a Spare Part). Enemies leave you alone while you're in build mode, so it only works inside camp.
- **Tree variety:** oaks, birches, apple trees, autumn maples and bushy trees in the suburb; pines, tall spruces, layered firs and young pines in the forest; three kinds of snowy pine and three kinds of dead tree. Each spot always grows the same kind.
- **Workshops:** the workbench has a tool board, vise, drawers and a clamp lamp, gains a forge, anvil and grindstone at level 2 and crystal tools plus a banner at level 3. The gunsmith stall has a weapon rack, ammo boxes and an arrow barrel; Ruvim's workshop has a blueprint board, gears, a robot head and a little tesla coil.
- **Nicer world:** detailed cars, apartment blocks with window grids and rooftop water tanks, a lattice radio tower, a striped-awning gunsmith/workshop stall, a workbench with a pegboard, sidewalks, street lamps, power lines, a bus stop, traffic lights, butterflies, and chimney smoke at camp.
- **Night raids:** every third night (after the forest opens). At dusk you're told what's coming:
  - **Mutant swarm**, **Crazed wolf pack**, **Raider gang** (thieves, archers, a sledgehammer brute), **Siege** (brutes and Crystal Bombers that smash buildings), **Crystal storm**. Raids can have a twist (from two sides, armored, frenzied, extra wave) and get tougher the more you survive.
  - Raiders go for the stash, your walls, turrets and **camp buildings**. If you're close, you're their main target. A wrecked building smokes and can't be used until you repair it (walk up, press E).
  - Nothing stolen or broken pays out gold and crystal.
- **Farming:** the three plots at camp (and any **Farm Plot** you build) grow carrots, potatoes, corn, pumpkins, cotton, flax and healing herbs. Plant one of a crop and you get a few back after 8-24 minutes of real time (it keeps growing while the game is closed). Water it from a **Water Well** for +50% speed; rain waters it for free. Seed stock comes from the Old Farmhouse, the Lakeside Campground and the Abandoned Mall (expeditions) and from Jonah, who also harvests, replants and waters for you once he lives at camp. New recipes: **Veggie Soup** and **Pumpkin Pie** (great for feeding workers), **Herbal Tea**, **Cloth** from cotton or flax, **Herbal Bandages**, and Priya's **Herbal Tonic**.
- **Armor (3 slots: head, body, feet):** Cloth at the Workbench (from cotton/flax cloth), Leather at the **Tanning Rack** (wolves sometimes and boars always drop hides; 2 hides tan into leather), Iron at the Forge, Crystal at the Lab. Each piece takes a share off every hit (up to 48% with a full crystal set), boots also make you faster. New pieces go on automatically if they're better; swap them in the Bag. Armor shows on your character.
- **Special ammo and weapon mods:** Rook makes Fire Arrows (burn), Poison Arrows (slow + damage over time) and, at level 2, Crystal Bullets (+30%, full damage to mutants). Switch with **X** or by tapping the selected weapon on the hotbar again. Mods: **Scope** (+35% range) and **Steady Grip** (fires 20% faster) from Ruvim, **Crystal Edge** (melee counts as crystal, +10%) from the Lab.
- **Bigger backpacks:** after the Workbench upgrades, a Leather Backpack (+30) at the Tanning Rack and an Iron-frame Pack (+40) at the Forge.
- **Camp power:** build a **Generator** (feed it 3 Coal for 15 minutes) or **Solar Panels** (daytime). With power: lamps shine brighter, the Workshop and Forge craft 25% faster, and **Electric Fences** zap enemies that come close.
- **Fishing:** craft a Fishing Rod at the Workbench and fish at the ponds in the Old Orchard and Deep Woods, the ice hole on the Glacier Field, or the dock at the Lakeside Campground. Stand still for a few seconds: Fish, sometimes a Big Fish (or an old boot). Cook Grilled Fish or Fish Stew.
- **Act VI: The Coast** (after the Crystal Heart, v0.16): Ruvim picks up a ship's beacon, and a **Coast Road** opens at the north end of the Hollow. The Coast is a ruined harbor town with a lighthouse, a beached research ship (the *Albatross*), boats, a pier out to an old jetty, crabs and sea mutants, fishing off the pier, and **Marisol** the lighthouse keeper (perk: every fish comes with a second one, plus two quests). The story: the crystal that fell on the city had a **twin** that sank in the bay and is still asleep. Go down three dark levels under the lighthouse (find the key on each level, a **Drowned Sentinel** guards the bottom), then the **Flooded Lab** under the harbor hatch, then fight the **Tide Warden**, a giant crystal crab, at the end of the pier. Saves that were already in the Aftermath stay there (it's now Act VII).
- **Dungeons (Last Day on Earth style bunkers):** every level is a 3x3 grid of dark rooms with a winding way through, a key for the stairs down, supply crates, and a guardian with a hoard at the bottom. Most levels also have a **vault** behind a keycard door (red in the Lighthouse Cellar, blue in the Flooded Lab, green in the Mall Basement): keycards turn up in crates and on enemies down there, get used up, and the vault lockers hold double loot. Crates refill and vaults lock again every 3 nights; enemies come back while you're away.
- **Mall Basement:** service stairs in the Abandoned Mall (expedition place) lead down three levels of raiders and mutants to a huge Raider Brute guarding its hoard.
- **The Sinkhole (event):** one day in five a sinkhole opens near camp; go down from the Expedition Table. A fresh random layout every time, each level darker, busier and richer than the last (elites every third level, gold for every third level reached), with your best depth remembered. Climb out whenever you like.
- **Backpack, chests and quick slots, Last Day on Earth style (v0.27):**
  - **Containers open a chest window.** Supply crates, site caches, hidden stashes, dungeon and vault crates, supply drops and house furniture all show their contents next to your backpack. Tap a stack to take it, tap one of your resource stacks to leave it in the container, or press **Take all**. Items and gold always fit. Resources fill the backpack as far as it has room, and whatever doesn't fit stays in the container (saved) until you come back or it refills.
  - **The backpack screen (Tab / I / the Bag button)** shows you in your armour (head, body, feet, with the weapon in your hand and your tools underneath) on the left, everything you carry in a grid in the middle, and what's selected on the right with what you can do with it (eat, equip, wear / take off, put on a quick slot, use for F). The old list view is the "List" tab.
  - **Quick slots:** 5 slots along the bottom (keys 1-5, or tap). Put weapons, food or meds there. New weapons go on the bar by themselves the first time. Take one off and it stays off.
  - **F eats the food you pick** ("Eat this with F", or tap the F slot with a food selected). Every food is its own stack. If your F food runs out, F eats something else and tells you. The phone Heal button shows what it will eat.
- **Your truck (v0.37):**
  - An old pickup waits on a gravel pad just north of camp, by the road. **Fix it** with 4 Spare Parts, 2 Copper Wire, 30 Scrap and 10 Wood. Spare Parts come from the Workshop, parked cars and the junkyard; Copper Wire comes from the Forge.
  - **Fuel:** 1 Coal = a quarter of a tank, and a full tank goes about 4 km. Use the truck with Coal in your bag to fill it up. The gas station pump gives Coal.
  - **Driving:** walk up and press E / Use to get in. Push WASD or the stick where you want to go and the truck turns that way, slowing into sharp turns. Pull back hard from a stop to reverse. Heal/F honks. E / Use again gets you out beside it.
  - It stops at walls, buildings, trees and zones you haven't opened yet. Running into enemies hurts them (more the faster you go), but bosses barely budge.
  - Map travel while driving brings the truck along. Going into a cave, a dungeon or the Crystal Storm leaves it parked outside. Getting knocked out throws you out of it.
  - It stays where you park it, through saves. The prompt shows fuel and speed while you drive.
- **Playtest round 3: icons, upgrades, raids, houses, world, minimap (v0.36):**
  - **Icons:** all 143 hand-painted icons from the Gemini sheets are in (`Assets/Resources/Icons`, cut by `docs/tools/crop_icons.py`). Resources, items, every weapon tier, armour, food, ammo, keycards, relics, decor and gold use them in the backpack, chest, quick slots, cost chips, crafting lists and the Build menu.
  - **Tooltips:** hover (PC) or press and hold (phone) anything in the backpack, a chest, a cost chip, a recipe or a decor piece to see its picture, name and what it's for.
  - **Upgrade in place:** axes, pickaxes and each armour slot are one item that gets better. Crafting the next tier replaces the one you have (it says "Upgrade: ..."), and you keep wearing it. Old saves keep only their best of each.
  - **Storage:** the Stash holds 400 of each resource. Each **Storage Crate** (new in the Build menu, 20 wood + 8 scrap) adds 300. What doesn't fit stays in your backpack, and the Stash shows red when it's full. Quest rewards are never lost to the limit.
  - **Raids:** every 5th night instead of every 3rd (truce every 7th, feud every 3rd). You're warned the evening before, again in the morning, and at dusk, and the HUD says "raid tomorrow night". The first two raids are two small waves of slightly weaker enemies, with no twists. Sieges come from the 4th raid on.
  - **Your house:** a little walk-in house between the camp houses (where the tent was). Sleep in your bed at night.
  - **Camp houses** are back to the old block style, with more outside detail: a doormat, stepping stones, a downspout and rain barrel, a log pile, a flower bed, a washing line.
  - **The Abandoned Mall** is rebuilt in the same style: shop bays with striped awnings and signs, smashed windows, a glass entrance under a canopy with a big MALL sign, rooftop AC units, planters and benches. The way down to the Mall Basement is a real stairwell with railings, hazard stripes, a rolled-up shutter, signs and a lamp.
  - **Radio Mast ruin:** the toppled lattice tower lies in the grass with its red and white bands, next to the broken dish, the radio shack and its cables.
  - **Build outside camp:** anywhere in the Overgrown Suburb round the camp (not in side areas, on the road, next to houses or sites, or on things you gather). Things you gather never grow back under something you built. Enemies only leave you alone in build mode inside camp.
  - **Side areas:** walk in anywhere along their edge (it used to be one 7 m gap).
  - **Roads:** Maple Street houses have stone paths to the road, and most have a gravel driveway. The gas station sits on an asphalt forecourt with a curb and parking bays.
- **Hand-laid Suburb (v0.38):** Maple Street is one row of houses each side of the main road, all facing it, none behind another (even numbers west, odd east), with deep front yards and no trees, rocks or wrecks in them. A dirt lane leaves the road just north of camp and runs behind the west row: the Old Mine's truck pad is at its south end, an old shed with a crate halfway, and one more house at its north end facing south. The Old Gas Station sits on a gravel spur east of the truck pad. The street between the last houses and the gate is kept open for the Alpha Wolf fight. Trees, rocks and clutter still go to random spots, but only outside the streets, yards, lanes and pads. The rules are checked by `dotnet run -- layout` (also part of `sim`).
- **Hand-laid world (v0.40):** every zone now has fixed lots for its buildings, sites, towers, dens and truck pads, with lanes joining them to the road; trees, rocks and clutter still go to random spots, but stay off road shoulders, lanes, front yards, pads, the gate bosses' clearings and the edges where side areas open.
  - **Forest:** hunter's cabin east and ranger's cabin west, both facing the road on short paths; the Old Quarry on a dirt track; the tower and its pad by the way in; the dens at (22, 130) and (-19, 84).
  - **City:** a front row of blocks on the avenue (store west, pharmacy east), a back street on the west with a second row on it, cross streets to the Metro (with a truck pad) and the Rail Yard, the Junkyard on its own lane; the avenue runs through the crater with no rocks on it; raider camps at (-26.5, 188) and (24, 191).
  - **Frozen:** the research hut faces the road on a path to its door; the domes, dish and containers sit behind it, off the road; the Crashed Cargo Plane has its own track.
  - **Hollow:** the tower by the way in, the Crystal Grotto on a path, a road and truck pad at the Crystal Mine.
  - **Coast:** the two rows of harbor houses face each other across Harbor Street; a road runs from the way in to the pier, and lanes lead to the lighthouse cellar and the wreck.
  - **Expedition maps:** a dirt trail loops from the truck up the middle to the main place, across, and back down the east side.
  - Old saves: a player saved where a wall now stands steps out of it on load.
- **Deep check (v0.41):** models measured from the files (Blender) and run through the game's fitting with stand-ins of their real size (`SIZES=<tsv> dotnet run -- modelcount`, now also printing where each model's ground line and front end up):
  - Low-poly models built partly sunk into the ground (foundations, rock and scrap-pile bottoms, pilings: 20 of them) stood on their lowest point and hovered up to 0.7 m. `NewArt.Apply` now stands them on their own ground line (the origin).
  - The camp Lab (2.2 m), the radar domes (2.5-3.5 m) and every tent (1.6 m) stood underground: their block shapes reach below the ground (a half-buried sphere, the tent's end diamonds), and the model was stood on their bottom. They're now fitted to a box on the ground.
  - The crystal grotto arch (0.5 m) and the cargo plane (0.15 m) hovered: they got a ground patch. The beach boats sat half a metre in the sand.
  - The pier sections were squashed to half height and doubled in width; the boxcars and the hospital are now scaled evenly instead of stretched.
  - The low-poly models' front is +z; the expedition barn and radio station, the hospital, the lighthouse, the gas station and the containers had blocks facing -z, so the model showed its back to the path; one campground cabin and (since v0.40) all the harbor houses faced away from their street. Turned round (`Yaw` in NewArt.cs); the forge's fire glow moved to the model's firebox.
  - Old saves: a loot bag dropped where a wall or block stands now is pushed out to where you can reach it.
- **Second check (v0.42):**
  - **Device builds:** the game makes every material in code, so a phone/Steam build could leave out the Standard shader (pink or missing world), its glow and see-through variants, and the fog variants (fog is switched on in code). `Assets/Editor/BuildShaderKeep.cs` makes small reference materials in `Assets/Resources/ShaderKeep` and keeps Linear fog in Graphics settings, on Editor load and before every build.
  - **One tool / armour piece per chain everywhere:** loot from chests, the caravan and searches now follows the same rule as crafting and loading (`G.Gain`, `G.KeepBest`); before, a lower tier picked up next to a better one vanished on the next load.
  - Consistent American spelling in the game's text.
  - New checks: every map pin lands you somewhere walkable (`sweep`), the truck can drive from the road to every truck and tower pad (`layout`), every asset the game asks for has a file (printed after `sim`, `chaos` and `modelcount`).
- **Deep check (v0.46):**
  - **Flicker:** flat things that sat at exactly the same height and overlapped fought over the same pixels, a shimmer that comes and goes as the camera moves: the beach and the harbor road (and the lanes to the lighthouse and the wreck), the middle of every pond, the metro's track bed and the crystal pools against the cave floor, and streets against parking and pads in the city. Each now sits a hair above the other. A new check finds any such pair (`sweep`).
  - **Lights:** 130 crystal clusters past the Hollow's edges each had a light of their own; about one in eight keeps it (the glow stays). Things near them were lit by a crowd of lights swapping in and out, which shows as popping and costs the GPU a pass per light.
  - **Caves you can see into:** the camera looks north from above, so the 3.2 m rock on the south side of a tunnel hid you and whatever was biting you. The rock mass is 1 m tall now and the walls on the camera's side are low rubble; the far walls stay tall.
  - **See-through edges:** pines, trees and containers on the south edge of the side areas and expedition maps fade when they're between the camera and you, like other trees and buildings.
  - **Old saves:** a save from before v0.45 could put you (or a loot bag you dropped) where the new cave rock or a solid edge stands now. You and your bags are moved to the nearest spot with room, in caves, side areas, expeditions and along the road zones' new edges.
  - **Repairs:** upgrading a wrecked building raised its health past the damage, so it stopped being wrecked without a repair and kept looking like a ruin. Wrecked buildings can't be upgraded until they're repaired.
  - **Raiders' paths** are worked out with a heap and reused arrays (a big raid could hitch a frame), and each raider only looks a few steps ahead for a shortcut.
  - **Smaller things:** the metro's yellow platform edge is a painted line (it was a 0.5 m kerb you walked through); a finished batch of arrows or bullets shows the right count with the Gunsmith's bonus; two compiler warnings gone; the aim-assist test can no longer be thrown by a roaming wolf near the line.
- **Caves, bunkers and edges (v0.45):**
  - **Caves are rooms and tunnels** instead of one round room in a ring of boulders: each cave is carved on a grid with solid dark rock round it, so the walkable shape is chambers joined by passages, with dead ends and loops (`World/WorldCaves.cs`).
  - **The Old Mine is a working mine (LDoE style):** timber frames along the tunnels with hanging lamps and rails, a headframe with a lift cage, the foreman's shack with a table outside, scaffolding on a wall, a conveyor and ore hopper, a generator with a cable of bulbs running off into the tunnels, a TNT store, ore carts, barrels with a lantern, crates with a pick, and a cave-in you have to go round.
  - **The Metro Tunnels are a station:** tracks along a platform, tiled pillars with lamps, benches, ticket gates and a ticket machine, a station sign, a maintenance room with lockers and pipes, and a service tunnel. The **Crystal Mine** has crystals growing out of the walls, glowing pools and a ring of crystal round a geode in the middle.
  - **Bunker rooms are furnished:** every dungeon room gets a theme (barracks, store room, mess hall, office, generator room, infirmary, armory or workshop) and the furniture that goes with it along its walls: bunk beds and lockers, shelving and crates, tables, a stove and fridge, desks with computers and a notice board, generators and a control panel, beds and a medicine shelf, a gun rack and ammo crates, a workbench and tyres. Stairs, doors and crates stay clear.
  - **Not every place is a square:** the Old Orchard, Deep Woods, Rail Yard and Glacier Field have a solid, wavy edge with nooks and bulges instead of running straight to an invisible wall (hedges, boulders and fruit trees; big pines, logs and undergrowth; containers, scrap and barricades; ice walls and snow drifts). The five expedition maps get the same kind of edge, themed to the place, and the main road zones get it wherever nothing else is along their sides (`World/WorldEdges.cs`).
  - **Raiders find their way round buildings:** in camp they follow a path round walls and buildings (`Gameplay/CampNav.cs`) instead of walking into the nearest wall, thieves that get stuck smash through what's in the way, and fleeing thieves route round things too.
  - New checks: every cave's nodes, crates, enemies and exit on open floor with a clear way out, side-area and expedition things off the edge (`sweep`, `layout`); bunker desks and furniture solid (`modelcount`). `CAVEMAP=<folder> dotnet run -- layout` writes a map of every cave, side area and expedition for a picture.
- **Playtest fixes (v0.44):**
  - **Repairs:** a raided building looks wrecked (its ruin shows) until you fix it. Every damaged building has a Repair row at the top of the Build menu (B), and Ruvim, Rook and Dr. Ilse (who stand in front of their stations, so E talks to them) show the Repair button in their own window, with an E prompt that says the station needs fixing.
  - **Ruvim's workshop** is low-poly now (built, upgraded and ruined), like the other camp buildings.
  - **No more sinking into things:** the meteor crater is low with a solid middle, the campground dock sits at deck height, and dens, tents, beds, bunk beds, wood piles, rubble, picnic tables, snowmen and the workshop ruin are solid. Hills past the side-area edges no longer reach into the Old Orchard, Deep Woods, Rail Yard or Glacier Field. A 5 m gap at the south corners of camp (you could walk out into the edge scenery) is closed.
  - **Enemies follow you over zone and area lines** (bosses too, so leaving the biome is no longer a free escape). Get far enough away for a few seconds, or drag them too far from home, and they give up, walk back and heal.
  - **Raids:** raiders walk to their targets at 3/4 speed (they still run at you); "frenzied" is +12% instead of +25%. Thieves go to the actual stash (not the campfire, where they used to vanish), grab a sack and run for it: kill them before they get away and the loot goes back.
  - **Crafting in batches (LDoE style):** every non-tool recipe has - n + / Max. Craft xN pays up front; a timed recipe makes them one after another at the station, also while you're away, and the station card shows how many are left and the total time.
  - **Crates:** crates at fixed places in the world (explore sites like the gas station, the shed, parked pickups, hidden stashes) are searched once and stay empty. Den hoards still refill after a few nights, supply crates out in the zones every night, and crates in caves, dungeons and side areas with their place (4 hours).
  - **The Coast:** the sea, the land round it and the beach no longer fight over the same height (the flickering stripes); dunes stay out of the water; the lighthouse light is softer and always lit per pixel (it blinked); fishing boats are full size; the old jetty (where the Tide Warden comes up later) has a crane, crates, nets, a sign and a glow at its edge. New: lighter shallows, wet sand, waves that wash up the beach and slide back, swells rolling in, bobbing buoys, gulls, shells, starfish and weed.
  - **Flashes:** things the camera sees through keep their shadow (big shadows used to blink off and on as you walked past trees and buildings); more per-pixel lights per object (lamps no longer swap on and off a thing as you move; Graphics quality sets 2/4/8).
  - **Smaller things:** the Frozen ice wall is faceted ice (a new `IceWall` model) instead of plain cubes; boulders no longer crowd the way out of the Old Mine, Metro and Crystal Mine; the aim line, dot and crosshair turn red on snow; the camera follows smoothly from where it was (it followed the shaken position, which made shakes drift); kill sounds and shakes only near you; "+1 Wood" pops keep counting for slow bare-hand swings.
  - New checks: a model you'd sink into (`modelcount` with `SIZES`), a clear way out of every cave and no hill past an edge reaching into a walkable place (`sweep`), repair buttons in the Build menu and the keepers' windows, raid thieves, chasing over zone lines and giving up, batch crafting, the red aim line, see-through things keeping their shadow, one-time crates (`sim`).
- **Game feel and character animation (v0.43):**
  - **Gathering:** trees, rocks and bushes lean away from each hit and spring back, a chip of what you hit hops into your backpack, and the "+1 Wood" pops add up into one counting "+4 Wood". The count on the backpack card pops when it goes up; a full backpack shakes its row red with a dull bonk every swing.
  - **Running a node dry:** trees topple over away from you (dust and leaves where the crown lands, a small thud), rocks and deposits crumble into the ground, bushes puff and pop. They stop blocking you straight away; only the picture plays out.
  - **Fights:** the camera nudges the way your melee hit lands; kills get a bigger burst, a low thump and a little shake when they're near you.
  - **Camera shake** is a smooth wobble that fades out (it jumped to a new random spot every frame before).
  - **Sound:** each sound gets its own source (8), so a new sound's pitch no longer bends the ones still playing. Cosmetic randomness (particles, pops, pitch) has its own random numbers, so it can't change gameplay rolls.
  - **Arms and legs:** the 24 humanoid characters (you, the survivors, traders, raiders, mutants and the bosses Brick, the Crystal Brute and the Drowned Sentinel) now have a skeleton (`docs/tools/rig`). `Limbs.cs` puts the game's existing swings on it: legs step with knees that bend, arms swing opposite the legs with bent elbows, the chest twists with a swing, the hips turn with the steps, feet stay level, the head steadies, sitting bends the knees. Held weapons and tools sit in the model's hand and point along the forearm. The models' own props (Brick's wrench, the brute's club, Marisol's lantern, the sentinel's anchor, the archer's bow) move with the hand.
- **Low-poly models (v0.39):** 148 world objects (vehicles, stalls, furniture, camp stations, cabins, places, rocks, ores, plants, held tools) are flat-coloured low-poly models built in Blender from code (`docs/tools/lowpoly`), in the clean chunky style of the houses and trees. They share one palette texture, so they draw fast and the models folder went from 343 MB to about 140 MB. Characters, creatures, pines, hills and the workshop are still the CellCog models (see `docs/MODELS.md`).
  - **Searchable cars:** the pickups on the driveways can be searched for scrap and spare parts.
  - **Minimap:** each zone and side area in its own shade, and the roads, paths, driveways and forecourt on top.
- **Places stay cleared for 4 hours (v0.35):**
  - Caves, dungeon levels, vaults and side areas keep their own clock. Once you fight or loot there, what you killed stays dead and the crates you emptied stay empty until **4 real hours after you last fought or looted there**. Then it all comes back at once, guardians included (but never while you're standing in it).
  - That works through reloads and while the game is closed. Walking into a cleared place tells you how long until it's back.
  - Beating a dungeon's guardian keeps its way out open for good. The guardian itself comes back with the rest.
  - **Your loot bag is saved:** the bag you drop when knocked out now stays put through a reload (it used to vanish), so you can go back for it.
  - Open-world crates still refill after 3 nights, and dens still come back after 2 nights.
- **Stuck in the Mall Basement + look fixes (v0.34):**
  - **Mall guardian exit:** beating the Mall Basement's guardian (a raider brute) didn't count, because only "boss" enemies saved the win, so "Climb out" stayed locked. Any guardian counts now. If your save was stuck, the guardian is back once; beat it again and the way out opens.
  - **Travel from anywhere:** the map's fast travel works from inside caves, dungeons and vaults too (it used to say "Walk out of here first"). It still won't go with enemies right on you or in a boss fight.
  - **Nothing on the stairs:** wall decor (barrels, crates, shelves) keeps clear of stairs, exits and crates.
  - **Dungeons and vaults look lived-in:** pipes, cables, wall lamps, posters and warning signs, shelves with boxes, lockers, barrels and crates in the corners, stains and junk on the floor.
  - **Vault doors slide open** instead of disappearing.
  - **Cave walls** use the CellCog hill rock. **Crystal crater** is much flatter, so you don't vanish inside it. **Map table** is sized to a person.
  - **Old shed, workbench and dead trees** are back (the CellCog files stay in the project).
  - **Rail yard:** two real tracks with ties and rails, the boxcars standing on them, and a buffer stop at the end.
- **Bug check (v0.33):** a full test pass plus random play on six seeds found and fixed:
  - **Free Workbench Lv 2:** an upgrade meant for very old saves ran on every load, so any save past story step 14 with a level 1 workbench got level 2 for free. It now runs once, only for saves from before workbench levels.
  - **Loot bag with an over-full backpack:** picking up your dropped bag while carrying more than your backpack holds took loot *out* of your backpack. Now it just takes nothing until there's room.
  - **Dead buttons after an error:** if something went wrong mid-draw while a window was open, every button could stay dead (the "don't click through the window" guard from v0.30 wasn't reset). It resets every frame now.
  - **Shader safety:** if the new model shader can't run on a device, models fall back to the old material instead of showing pink.
  - **Small things:** new games start with 5 empty quick slots (a reloaded save had 5, a new one 0); mossy boulders no longer show up as stone in the snow, the Hollow or caves; the minimap shows the camp as a rectangle; a compiler warning about TravelTower.All is gone; the wolf animation test no longer flips when the wolf bites in the middle of it.
- **Playtest fixes, round 1 (v0.32):**
  - **How the models look:** a new matte shader for the CellCog models (`Resources/Shaders/Model.shader`): no plastic shine, and both sides of every face are drawn, so the holes and flipped faces in the generated meshes no longer show up as gaps (the car, the scrap piles). Every texture was cleaned up (less noise and crust, a little more colour), and `Assets/Editor/ModelImport.cs` gives them sharper import settings (Kaiser mip maps, anisotropic filtering, high quality compression).
  - **Fixed models:** the bed faces the right way (it was turned sideways, then squashed into the bed's box), long shop/medicine shelves and kitchen counters are two models side by side instead of one stretched one, the upgraded camp house's porch no longer spills onto the path, and the cave entrances (Old Mine, Metro, Crystal Mine) were facing away from the road (a bug since v0.11), now they open toward it.
  - **Back to the blocks:** power poles (the model came with loose cut wires, the blocky ones have the wire between them), the oak and apple trees, and the vine street lamp.
  - **Variety:** rocks, scrap piles, bushes, pine trees and rubble each pick a look from where they stand: a different model (stone nodes are a mix of three rock models), a recoloured texture (blue or yellow painted scrap, sandstone or slate rocks), a mirror image, their own turn and size.
  - **Junk rings:** the piles round the explore sites and stashes are made of models now (rubble, scrap heaps, stacked logs, snow drifts, crystal rocks) instead of blocks.
  - **The camp:** rectangular instead of round, and no fence at the start. Build one yourself from the Build menu: **Fence the camp** / **Wall the camp** puts pieces all the way round in one go (the road stays open), as far as your materials go.
  - **Sleep:** at night, use the tent at camp to sleep until morning (heals half your health). Not during a raid or with an enemy close by.
  - **Aiming:** turns smoothly instead of snapping, the aim line is wider, aim assist reaches a bit further.
  - **Zone edges:** the ground fades from one zone's colour into the next, and the road changes width and surface gradually.
  - **Bigger side areas:** the Old Orchard, Deep Woods, Rail Yard and Glacier Field are 10 m deeper and 10-16 m longer.
  - **Dens:** fewer animals wander around. Instead every zone has two dens (wolves, a raider camp, frost wolves, a crawler nest): the pack stays put until you come close, then all of it comes for you; run away and they go back. Clear one for its hoard (better loot than a normal crate). They move back in two nights later.
  - **The explore sites do something now,** once a day after you've cleared a way in: the gas station's old pump has fuel (counts as coal for the generator), the quarry has a loose rock face (stone, iron, copper), the junkyard a car crusher (scrap, spare parts), the cargo plane an emergency locker (medkit, bandages, ammo), and the grotto a crystal spring that heals you all the way and gives crystal.
  - Game view tip: if the HUD looks cut off at the edges in the Unity editor, check that the Game view's Scale slider is at 1x.
- **Animation: you can see every hit coming (v0.31):** the CellCog characters are one solid mesh, so the whole body acts now (`Gameplay/Puppet.cs`):
  - **Wind-ups:** before an enemy hits, it shows it. Raiders turn their shoulders and lean back, wolves and boars rear back and crouch, brutes rise up, archers draw and stand still. Its colour warms up to red as the hit gets close. Then it lunges into the blow and a **slash** shows where it lands (a dust ring for slams).
  - **Bosses:** slams rise up and come down with a dust shockwave, charges crouch and then stretch out into the dash, volleys rear back and glow (crystal or ice) for half a second before they fire, and big ones tremble before they let go. At half health a boss roars.
  - **Getting hit:** enemies, the player, Scout and survivors flinch away from the blow, squash and flash white. Dying enemies are knocked back, topple over (animals on their side, people backwards), lie still a moment and sink away.
  - **Walking:** steps bob, lean into the walk, bank into turns, lean back when stopping, and breathe when standing still. Four-legged ones rock front to back instead of waddling, bats hover. Enemies speed up and slow down over a moment instead of starting and stopping dead, and turn more slowly while they're swinging.
  - **The player** twists into swings and gathering, kicks back when shooting, and flinches away from where a hit came from. Survivors working at stations hammer away.
  - **Fix:** characters used to hang off the blocky body cube, whose odd scale squashed the models (wolves came out long and flat, people thin). They now hang off their own node and keep their real shape.
- **Take all fix (v0.30):** with a full backpack, Take all can only move items and gold, and the "Backpack full" message was drawn behind the chest window, so it looked like the button did nothing. Messages now show on top of windows, the button reads **Backpack full** when that's the case, and buttons on the play screen under an open window can't take its clicks any more. (Tests now click the real button, and the test engine hands a click to the first button under it like Unity does.)
- **Model colours and straight furniture (v0.29):**
  - **The models had no colour in Unity (all white).** Every CellCog FBX carries its texture inside under the same name ("Image_0", no file extension), so Unity couldn't import it. The textures are now separate files in `Assets/Resources/Models/Textures/<Name>.jpg` (one per model, 27 MB) and `NewArt.Paint` puts them on the model when it's placed. Models look white in the Scene and Project views until you press Play; in Play mode they have their colours.
  - **Crooked furniture:** the CellCog models come out turned a little on their footprint (the wardrobe 27 degrees, the nightstand 11), so stretching them to fit a bed or cupboard spot skewed them. 41 models (furniture, shelves, counters, fridges, signs, traffic lights, the lighthouse and more) are now turned square before they're sized: the `Straighten` table in `World/NewArt.Straighten.cs`, measured from the model files with `docs/tools/measure_models.py` (Blender).
  - If something now faces sideways or backwards, add its name and a turn (90 / 180) to the `Yaw` table in `NewArt.cs`.
- **Every model in the world (v0.28):** all 218 CellCog models are now used. What changed:
  - **Scenery:** hills and cliffs by zone along the edges, moss boulders and rock clusters, crystal trees/rocks/spires in the Crystal Hollow, icy rocks, fallen logs, reeds, apple trees, ruined houses, apartment ruins, mine entrances, gas pumps, vine street lamps, crystal lamp posts on the Hollow road, a meteor crater, hill dunes and a ship wreck on the coast.
  - **Props:** benches, barrels, wood piles, signposts, planters, wells, scarecrows, street lamps, power poles, hydrants, bus stops, traffic lights, barricades, flags, snowmen, generators, solar panels, fences (tiled per post), containers, wagons, boxcars, trucks, the radar dome, hospital, supply drops, trophy shelf and more.
  - **Places:** the farmhouse, campground cabins and dock, the mall front, checkpoint, radio station, pier, harbor houses and net shed, fishing boats, vault doors, cave and metro entrances, camp gates, the travel tower, Heart arena pillars, the storm rift, and the five explore sites (gas station, quarry, junk stack, cargo plane, grotto).
  - **Furniture:** beds, nightstands, wardrobes, fridges, kitchen cabinets, bookshelves, desks, footlockers, toolboxes, lockers, shop and medicine shelves, coolers, cash counters, pantry shelves, medicine fridges and bunk beds. When you search one, its blocky door or drawer swings open over the model so you can still see what you opened. Loot crates have a real lid that opens.
  - **Weapons in hand:** every held weapon model was straightened in Blender (handle down, blade up) so it sits in the hand instead of sticking out sideways. New Dagger model.
  - **Boy or girl:** Character → Survivor: Boy / Girl picks the player model (`body` in the save, kept in New Game+).
  - **Characters move:** player and companions waddle, lean and sway as they walk (`Wiggle` in `World/NewArt.cs`).
  - **Log cabins:** the ranger's and hunter's cabins show their CellCog model from outside, like the camp houses. Their door moved to the middle of the front wall so it lines up with the model's door.
  - Still blocky on purpose: Maple Street houses, the corner store, pharmacy and research hut (their models' doors don't line up with the rooms without stretching them badly), plus couches, tables, stoves, TVs and cots (no models yet).
- **3D models (v0.25, beta):** the CellCog models are in the game. They're in `Assets/Resources/Models/` (one FBX per thing, texture inside), and `World/NewArt.cs` swaps each one in for the blocky version of the same thing: sized and placed like the blocks were, blocks hidden, the blocks' colliders kept (so gameplay is the same). 91 of the 116 are in use: the player, every survivor, the trader and Vex, enemies and bosses (not the Heart or the mutant boar yet), robots, Scout, resource nodes, trees, rocks, crystals, cars, camp buildings, lamps, fences, walls, spikes, turrets, the tent, bunk beds, the lighthouse, and every weapon and tool you hold.
  - **Settings → "3D models"** switches between the new models and the blocks (takes effect next time the game starts).
  - **Walk-in houses (v0.26):** the two camp houses show their CellCog model from outside (ruined, rebuilt, then upgraded with the porch). Walk through the door and the model steps aside: you're in the same room as before (furniture, beds, roof faded so you can see), and walking out brings the model back. The model's walls are lined up with the room's walls, so the door you see is the door you walk through. Other walk-in buildings: the log cabins have models since v0.28; Maple Street, the shops and the research hut keep their blocks. How it works: `NewArt.Outside` and the `Exterior` component in `World/NewArt.cs`.
  - Not in yet: hills and cliffs past the edges, the girl player (no boy/girl choice yet), and a few props. Anything without a model keeps its blocks.
  - The models are single meshes with no skeleton, so characters slide and turn but don't swing their arms and legs yet. Armour pieces are hidden when you're wearing the model.
  - If a model faces the wrong way in game, add its name and a turn in degrees to the `Yaw` table in `NewArt.cs`.
  - The Blender versions of the models are in `Assets/Models/Scripted/` (not used by the game). `docs/MODELS.md` lists what's done and what's still to make; previews are in `docs/model-previews/`.
- **Bug hunt (v0.24):** a new random-play test (`chaos`) and a reload-anywhere test (`loadspots`) found these:
  - Clicking a button that changes the menu (a tab, using the last of an item, closing a window) made Unity throw "Getting control N's position in a group..." errors on that click. Harmless to play, but it spammed the console and the error log that goes with bug reports. The menu now ends that draw pass cleanly.
  - **Save bug:** a brand-new game's save started at "version 0", like a save from before v0.8. The first time it was loaded from disk (next launch, or moving it with a transfer code), the old-save upgrades ran on it: past the Crystal Heart, the quest skipped the whole Coast act, and a bat at tier 3+ got swapped for a different weapon. New saves now start up to date. (Old saves still upgrade.)
  - Quitting inside the Sinkhole loaded you over empty space next time (the Sinkhole is rebuilt every run). You now wake up at camp.
  - A boss you ran from, or that knocked you out, stays at its gate, and that blocked map travel and the Crystal Storm everywhere ("Not in the middle of a boss fight!"). Now only a boss within 30 m counts.
  - Junk piles made of low pieces (the log piles) could be stepped over in real Unity (the character climbs anything up to 0.4 m). Every pile now has one solid block 1.2 m tall. The sweep test now treats anything up to 0.4 m as climbable, and checks every pile and gate is solid.
  - The map's travel animation ran 2-3x too fast in Unity (it counted UI events, not frames).
  - Two screen fades at once dropped the first one's action (for the Storm's exit, that's the one that revives you). Not seen in normal play, but both actions run now.
- **Playtest fixes (v0.23):**
  - Fixed falling through the world at the Wayfarer caravan (the ground behind camp had no collider). The two end-of-world walls now span the whole width, so you can't walk round them into the void either. If you ever do slip through the ground, you pop back to the last spot you stood on. The sweep test now checks there's solid ground under every walkable spot.
  - Sprinting is slower (1.35x instead of 1.6x).
  - Bare hands gather a bit faster: wood and stone a little, fiber and berries a lot.
  - **Sites and hidden stashes have no fences anymore.** They're ringed with junk piles (rubble, scrap heaps, logs, wrecks, ice or crystal by zone). Every pile can be cleared with the right tool and gives a few materials, and clearing any one of them opens a way in. Scrap heaps take an axe or a pickaxe.
  - Scout no longer digs out in the sea on the Coast.
- **World map (v0.22, M or the Map button):** an illustrated map of the whole world with a pin on every place: camp, Maple Street, the sites, caves, side areas, every boss gate, the Coast (harbor, pier, lighthouse, the *Albatross*), the Crystal Heart, the five expedition places and the Sinkhole. The picture is `Assets/Resources/WorldMap.jpg` (swap it for a new one any time; if it's missing the map draws plain zone bands and the pins still work).
  - **Pin colour = danger for you right now:** green is easy for where you are in the game, yellow is a fair fight, red is dangerous. It changes as you open more of the map (the Suburb starts yellow and turns green). Grey pins with "?" are places you haven't reached. A checkmark means it's cleared (boss beaten, dungeon done).
  - **A soft green glow = you can travel there right now.**
  - **Tap a pin:** what's there, what you'll find (resource icons), the boss or the people there, and buttons: **Travel** (a little walk along a dotted line, tap to skip, then you're there), **Walk there** (puts a blue marker in the world with the distance; it clears when you arrive), or for expeditions **Go yourself / Send a team**, and **Go down** for the Sinkhole on the days it's open. If you can't travel, it tells you why.
  - **Travel rules:** you have to find a place on foot once, its zone's stop has to be rebuilt (the Radio Mast for the Suburb, the zone's travel tower for the others, the Hollow's tower for the Coast), and you can't travel from inside a cave or dungeon, during a raid or boss fight, or with enemies on you. You can travel from anywhere outside, not only from towers anymore.
  - "YOU ARE HERE" marks the pin nearest you, and a red flag shows where today's supply drop landed.
  - Developer menu → **Pin editing**: drag pins on the map to line them up with a new picture, then **Copy pins** puts the numbers on the clipboard (they live in `Gameplay/MapNodes.cs`).
- **Bug sweep + feedback (v0.21):**
  - **Send a note to the dev** (Settings, or Feedback in the menu): pick Suggestion / Issue / Note, type it, and press Send. Your email app opens with it filled in (to `HUD.DevEmail` in `UI/HUD.Feedback.cs`, change it to whatever address you want). It can add the version, device, where you are in the game and the last few errors the game caught. Every note is also saved in `feedback.txt` next to the save, and Copy puts it on the clipboard.
  - The game now remembers the last 10 errors it hits (Developer menu, and in bug reports), can show an FPS counter (Settings), and on phones lowers the graphics one step by itself if it keeps running under ~24 fps.
  - **Fixed:** one of the City Ruins supply crates was inside an apartment block (impossible to open); opening the Crystal Storm from up north counted as "entering the Suburb" (toast, stat, and a phone ad) going in and coming out; Scout could dig on the other side of a dungeon wall; Scout started fights with peaceful animals (now he only joins fights); he'd "point" at crates behind locked doors; supply-drop guards came back if you reloaded the game on a drop day; supply drops could land inside a walled site; enemies could get knocked outside the Crystal Storm's ring.
  - **Faster:** wall checks (used by every enemy, every frame) only look at nearby walls now. In big fights that's about 3x less work for enemies. Picking what you can interact with checks distance first. Old vault/drop flags get tidied daily. Scenery merging skips meshes Unity can't read instead of warning about them.
  - **New tests:** `dotnet run -- sweep` floods the whole world at the player's size (real collider shapes) and checks that every crate, door, person, node and gate can be reached and picked, that every door lands you somewhere you can stand, and that 40 supply drops and 150 of Scout's digs all land somewhere reachable. `dotnet run -- profile` shows which scripts cost the most per frame.
- **Extras (v0.20):**
  - **Cave vaults:** the Old Mine (red), the Metro Tunnels (green) and the Crystal Mine (blue) each have a steel vault door in the far wall. Keycards turn up in the cave's crates and on the creatures down there; a card (used up) opens the door until the next 3-night reset, and the little room behind it has two lockers of double loot.
  - **Supply drops** (event, like LDoE airdrops): one day in four a crate on a parachute comes down somewhere up the road you've opened. It's marked on the map and minimap (and the Expedition Table says when the next one comes), a few guards turn up for it, and it holds resources, ammo, a medkit, a bit of gold, often spare parts, sometimes a keycard, a weapon part or a relic.
  - **Faster on phones:** everything in the world that never moves gets merged into static batches when the game starts (Settings → Merge scenery, on by default).
  - **Settings:** camera distance (near / normal / far) and damage numbers on/off.
  - **Release checklist** in `docs/RELEASE.md`: playtesting, phone performance, store pages and art sizes for Google Play, the App Store and Steam.
- **Polish (v0.19):**
  - **Guided start:** one small tip at a time (walking, gathering, the stash, crafting, fighting, healing, building, night, the map, the journal), only when it's useful and gone as soon as you've done it. Tips match keyboard, touch or controller. Turn them off or show them again in Settings.
  - **Controller support** (any pad, Xbox layout) for playing and for every menu, see Controls.
  - **Difficulty** (Settings, per save, change any time): **Cozy** (enemies 30% less health, 40% less damage, getting knocked out costs nothing), **Normal**, **Hard** (+35% health, +30% damage). Destroying the Heart on Hard has its own achievement.
  - **Three save slots** (Settings): separate games side by side. Your old save is slot 1.
  - **More sound:** footsteps, splashes when fishing, the Alpha's howl, the electric fence zap, crunchy food, a menu whoosh, ambient birds by day, crickets at night, waves on the Coast, wind up north and in storms, drips in caves, and two new music moods (a lilting one on the Coast by day, a low droning one in caves).
  - **Steam:** the full achievement list with API names and setup steps is in `docs/STEAM.md`.
- **Replay (v0.18):**
  - **New Game+:** once the story is done (after you tell Ilse about the twin), **Menu → New Game+** starts the story over as loop 2, 3... You keep your gold, every recipe and decor you unlocked (rebuild a station and everything you had on it is there again), your collection, Scout, achievements, your best Crystal Storm and Sinkhole runs and your looks. Everything else starts over. Each loop enemies have +40% health and +25% damage (stacking), crates hold 25% more and bosses pay 5 more gold.
  - **The Crystal Storm** (Menu → Crystal Storm, after the Crystal Heart): an endless-waves arena out in a purple storm. Pick a kit (**Brawler**: Crystal Sword + iron armor; **Ranger**: Compound Bow, fire/poison arrows, scope + grip, leather; **Gunner**: pistol + Crystal Rifle, crystal rounds). Enemies drop in through four rifts, every 5th wave a boss comes through, from wave 4 crystal shards fall out of the sky (step out of the red circles), and you get a heal and some supplies between waves. Your best wave is saved and milestones (waves 5-30) pay gold once. It never touches the story: your own backpack, gear and spot in the world are put aside and handed back, saving in there saves the story as it was, the world's clock stops, and nothing counts for quests or stats.
  - **Scout the dog:** a hurt dog in the **Deep Woods**. Bring 2 Cooked Meat and a Bandage and he follows you everywhere (through doors too). He bites whatever comes for you, every minute or two he digs something up (resources, food, ammo, sometimes a weapon part or a relic) or runs to a crate that's ready to search, and if he gets hurt he limps home and rests for 90 seconds. Send him home from the Bag; walk up to him to take him along again. Build him a **Dog Bed** (Build menu) so he has a spot at camp.
  - **Collections:** a **trophy** for every boss and dungeon guardian, depth 7 in the Sinkhole, waves 10 and 20 in the Storm, and your first New Game+ (13 in all), plus 14 rare **old-world relics** (a Walkman, a wind-up robot, a snow globe, a rubber duck...) from crates, vaults, hidden stashes and Scout's digs. Build **Trophy Shelves** at camp to show them off (6 per shelf, in the order you found them); **Menu → Collection** lists everything, with hints for what's missing.
  - 8 new achievements for all of the above.
- **The Wayfarer caravan and the raiders (factions):** every 4th day a scavenger caravan stops by the south gate for the day. **Buy** a rotating stock (seeds, parts, arrows, iron, a missing weapon part...), **sell** bundles of resources and goods for a little gold, and do the Wayfarers' **jobs** (supplies, clearing raiders off the road, a medicine run). On other days a **raider envoy** (Vex, from Brick's old crew) waits at the gate with a demand: pay and the raiders like you more (the Wayfarers a bit less), refuse and the opposite. Reputation runs from -100 to 100: Wayfarers at 40+ send two fighters to help in raids and at 50/100 give 10%/20% off; a raider truce (30+) spaces raids out to every 4th night with no gangs or sieges, a feud (-60 or worse) brings them every other night. Both bars show in the trade and envoy windows.
- **Seasons and weather:** spring, summer, autumn and winter, 4 days each. Crops grow fastest in spring (x1.25) and slowest in winter (x0.5), summer harvests give one extra. Trees and grass turn orange in autumn and frosty in winter. Each half-day rolls its weather: clear, rain (darker, waters crops), fog (closes in), snow (winter), or a crystal storm at night (lightning, and raiders who come in a storm are tougher). The clock pill shows the season and weather.
- **Expeditions:** rebuild the **Expedition Table** next to the plaza. Pick a place (Old Farmhouse, Lakeside Campground, Abandoned Mall, Military Checkpoint, Hilltop Radio Station; they open as you go further up the road), pick up to 3 workers and send them off. Trips take 20-90 minutes of real time (also while the game is closed), the team doesn't gather while away, and they come back with resources, items, a line about how it went, and sometimes a new survivor. More people bring more back. Upgrade the table to send two teams at once. Or press **Go yourself**: you're dropped into that place to explore, fight and loot it, and the truck takes you back to camp.
- **Side areas:** gaps in the edge of the map lead off the main road into four extra areas: the **Old Orchard** (right next to camp: berry bushes, fruit trees, fiber), the **Deep Woods** (huge pines, iron rocks, a wolf den), the **Rail Yard** (rusty train cars, scrap and copper, raiders) and the **Glacier Field** (ice, iron and coal, frost wolves). Each has its own ground, path, signpost, a cache and things to gather.
- **Caves:** the **Old Mine** (west of camp), the **Metro Tunnels** (City Ruins) and the **Crystal Mine** (Crystal Hollow). Walk up to the entrance and press E: the screen fades and you're inside a dark cave of rooms and tunnels: the Old Mine with timber frames, a lift, a shack, a conveyor and a generator; the Metro with its platform, pillars and ticket gates; the Crystal Mine with crystal walls and glowing pools (v0.45). Your character carries a small light; the **Miner's Lamp** lights much further. Cave Bats and crawlers live down there. Ore veins take 2 (coal), 3 (iron, copper) or 5 (gold) nights to come back. Workers don't go caving, but the Hauler Bot follows you in and out.
- **Ores and the Forge:** a pickaxe mines iron, copper and coal; gold needs the Metal Pickaxe. Once you've found iron, rebuild the **Forge** in camp: it smelts Iron Bars, Copper Wire and Gold Ingots, and makes the **Iron Axe** and **Iron Pickaxe** (the best tools, at Forge level 2) and the **Miner's Lamp**. Copper wire also makes Spare Parts cheaper (x3 at the Workshop), and gold ingots sell at the Gunsmith for gold coins.
- **Past the edges:** hills, rocks, ponds, a river, a frozen lake and rows of trees all the way out, so the world doesn't stop at a wall.
- **Blocked areas:** every explore site is ringed with junk piles, and each zone has two small junk rings with a **hidden stash** inside. Clear any pile with the right tool to get in (press E and stay close for a few seconds): junk heaps need an axe or a pickaxe, fallen logs an axe, rubble a pickaxe, wrecks and ice a Metal Pickaxe, crystal growth a Metal Pickaxe plus the Crystal Lantern. Clearing gives some materials back and stays cleared.
- **Act 6: Aftermath** (after the Crystal Heart, also for finished saves): rebuild a travel tower, find all five sites, clear the way into every one, find 5 hidden stashes, forge the Crystal Sword, build the Compound Bow, repel a raid without losing anything, and max out your camp. Plus new side quests (Clear the Path, Hidden Stashes, Spare Parts Drive, Junkyard Run, Mapping the Land).
- **Food:** cook at the campfire: Cooked Meat, Hearty Stew (+30% gathering), Berry Juice (sprint twice as long), Meat Skewer (+25% damage), Berry Pie (heals over time). In the Bag every food has **Eat**, **Feed** (workers gather 40% faster for a while) and, for raw meat and berries, **Bait** (wolves and boars go eat it instead of chasing you). Active buffs show under your status card.
- **Survivors:**
  - Basic workers (Mara, Tobi, Lena) gather any resource you assign them during the day (they rest at night), also while you're offline (capped).
  - Special survivors (Rook the gunsmith, Ruvim the engineer, Dr. Ilse the scientist) wait where you find them until you build their station.
  - Ruvim builds **robots with jobs**: Helper (worker), Hauler, Guard (patrols camp and shoots). Robots need **Spare Parts**, which Ruvim makes at the Workshop. You can have up to 3 Helpers, 1 Hauler and 3 Guards, and you manage them from the Workshop window (robots don't take the E prompt in camp).
  - The **Hauler Bot** follows you. When your backpack is full it takes the whole load and walks it home, rests at camp for a bit, then walks back to you. Sometimes it breaks down on the way: a red marker and a banner tell you where, and one Spare Part gets it going again.
  - **Five more survivors** (v0.12), each with a camp perk and two personal quests: **Nell** the diner cook (in the Old Orchard; food buffs last longer), **Kai** the mapmaker (Deep Woods; expeditions are shorter), **Priya** the nurse (Metro Tunnels; you heal slowly in camp), **Jonah** the farmer (Old Farmhouse expedition; feeding workers lasts twice as long) and **Dana** the soldier (Military Checkpoint expedition; turrets and guard robots hit harder).
  - **Camp mood:** a shared meal in the last day or so, upgraded houses, decor, and no wrecked buildings make the camp happy (+15% gathering); a gloomy camp gathers 20% slower. Nobody leaves. The breakdown is in any House window.
  - **Bunk Beds** (Build menu, after the first house) give one more bed each.
  - Each survivor has a **side-quest chain** with its own reward.
- **Combat:** fists, bat line, bow line, pistol, crystal blade, crystal rifle. Ranged weapons need ammo. Melee is weak against mutants (except crystal weapons). A crosshair and a faint aim line show where you'll hit, and shots bend a little toward an enemy close to the line. Walls block hits both ways. Bosses resist arrows and bullets, charge at you if you snipe them from far away, and get faster below half health.
- **Weapon upgrades:** the bat and the bow level up, and every step needs a special part:
  - Bat → Spiked Bat (Box of Nails) → Metal Bat (Steel Pipe) → Machete (Saw Blade) → Fighter Axe (Axe Head) → Twin Daggers (Hunting Knife) → War Spear (Steel Rod) → Sword (Old Sword Blade) → Crystal Sword (Crystal Core), at the Workbench.
  - Bow → Hunting Bow (Wolf Sinew) → Longbow (Yew Stave) → Compound Bow (Pulley Set, which Ruvim builds), at the Gunsmith.
  - Each part has one sure spot (the ranger's toolbox, Brick, the hunter's footlocker, the Frost Stalker, the Alpha Wolf...) plus a small random chance from searching, crates, enemies or chopping forest trees. Parts only drop while you still need them. The Bag shows your next upgrade and where to look.
- **Journal (J):** story progress and found notes, people bios, a bestiary, resource tips, achievements and side quests.
- **Daily/weekly tasks + 7-day login calendar (T)** with gold rewards.
- **Balance:** gathering by hand takes a few swings per resource. **Stone, scrap and crystal deposits take two nights (crystal: four) to come back once mined out**, so you have to go further out. Each zone has an **explore site** (Old Gas Station, Old Quarry, Junkyard, Crashed Cargo Plane, Crystal Grotto) with rich deposits and caches that refill every 3 nights; found sites show on the map. Workers bring in a few resources a minute by day, and gold is kept rare.
- **Developer menu (F9, password-locked):** jump to any step of the story (everything before it gets built, recruited and unlocked), add any amount of resources, gold, ammo, food and gear, max out the bat/bow and buildings, god mode, change the time of day, start a raid, and teleport to any zone or the current quest marker. It locks again every time the game starts. The password lives in `Gameplay/DevTools.cs`.
- **39 achievements**, with Steam hookup ready (see below).
- **Settings:** music/sound volume, graphics quality, UI size, screen shake, minimap, touch controls, difficulty, tips on/off (and show them again), the controls for whatever you're playing with, three save slots, and a save-transfer code to move progress between phone and PC.
- **Story scenes:** letterbox bars, a chapter title card, text that types itself out while the camera slowly circles the scene (Space / tap finishes a line, again to move on). There's a prologue, a scene at the crater, the epilogue, and a short chapter scene the first time you reach each zone plus one for the Aftermath.
- **Look:** three-tone ambient light so the sides of things are shaded, a warmer sun, darker worn dirt at camp. The UI has soft gradient panels, drawn icons on the menu buttons and the weapon hotbar, the current act on the quest card, and a crosshair.
- **Music** composed in code with day, night, danger and eerie moods that crossfade, plus weather (snow up north, crystal motes in the Hollow, fireflies at night).

## Adding real 3D art

Every major prop can be swapped for a real model without touching code. Put a prefab at
`Assets/Resources/SurvivalCraft/<key>.prefab` and it replaces the built-in shape version (keep the pivot at the base, about the same size).

Keys: `RoundTree`, `PineTree`, `SnowPine`, `DeadTree`, `Rock`, `SnowRock`, `ScrapPile`, `FiberBush`, `BerryBush`, `CrystalCluster`, `Car`, `Building`, `Spire`, `Dome`, `Container`, `Hospital`.

The walk-in buildings are built piece by piece (`World/Houses.cs`) so their roofs can fade; they don't use the override.

Good free sources for a matching low-poly style: Kenney, Quaternius and Synty (paid).

## Ads, IAP, Steam and cloud save (what still needs your accounts)

These run as **test versions** right now so the whole game is playable. Going live needs your own accounts and IDs:

- **Ads** (`Core/Ads.cs`): placeholder ads with the real rules already in place (mobile only, zone-change cooldown, after big events, ad-free pass, rewarded ads). Next step: install the **Ads Mediation (LevelPlay)** package, make an app in the LevelPlay dashboard and swap in its App Key / ad unit IDs.
- **In-app purchases** (`Core/Store.cs`): a test store with product IDs `coins_100`, `coins_550`, `coins_1200`, `starter_pack`, `ad_free`. Next step: install **Unity IAP 5**, create the same IDs in Google Play / App Store Connect, and set `TestMode = false`.
- **Steam achievements** (`Gameplay/Achievements.cs`): install **Steamworks.NET** (`com.rlabrecque.steamworks.net`), add the `HAS_STEAMWORKS` define and create achievements with the same IDs in Steamworks. Step-by-step plus the full list of API names: `docs/STEAM.md`.
- **Cloud save** (`Core/CloudSync.cs`): works today as a copy/paste save code. Unity Cloud Save can plug in later using the same save data.

## Code map (`Assets/Scripts`)

| File | What it does |
| --- | --- |
| `Core/GameManager.cs` | boots the game, holds the save, resources, crafting, building levels, workers, offline earnings |
| `Core/Data.cs` | items, recipes, buildings, weapons, enemies, decor, bios. **Tune the balance here.** |
| `Core/SaveData.cs` | save format (JSON in `Application.persistentDataPath`) + transfer codes |
| `Core/GameInput.cs` | input for old Input Manager *and* new Input System, plus touch |
| `Core/Settings.cs`, `Music.cs`, `Sfx.cs` | settings menu values, generated music and sound effects |
| `Core/Store.cs`, `Ads.cs`, `CloudSync.cs` | store, ads and save transfer (test mode) |
| `World/World.cs`, `Models.cs` | builds the 5 zones, camp, ruins, survivors; every chunky model + art override hook |
| `World/Interactables.cs`, `ResourceNode.cs`, `Weather.cs` | stash, ruins, gates, crates, defenses, gatherable nodes, ambient particles |
| `World/Houses.cs` | walk-in buildings (walls split into an always-visible low part and a fading upper part) + all the furniture |
| `World/Buildings.cs` | roof/tree fading, walk-in detection, searchable furniture + loot tables, wall avoidance for enemies, the diary |
| `World/Ambient.cs` | chimney smoke, butterflies |
| `Gameplay/Player.cs`, `Enemy.cs`, `Survivor.cs` | player, enemies + bosses + projectiles, survivors/workers/robots |
| `Gameplay/Puppet.cs`, `Limbs.cs`, `Gait.cs` | whole-body acting (wind-ups, flinches, walk bob) and the skeleton's arms and legs (v0.43) |
| `Gameplay/QuestManager.cs`, `SideQuests.cs`, `Cutscene.cs` | main story, side quests, cutscenes |
| `Gameplay/DevTools.cs`, `UI/HUD.Dev.cs` | developer menu: story jumps, loot, god mode, raids by type, teleport |
| `UI/HUD.Build.cs`, `World/Placed.cs` | build mode (preview, place, demolish, repair) and placed things with health |
| `World/WorldAreas.cs` | side areas, caves (and the cave doors), expedition places, edge walls with openings, scenery past the edges |
| `World/WorldCaves.cs`, `World/WorldEdges.cs` | cave layouts (rooms + tunnels on a grid, rock walls, mine structures, metro fittings, crystal dressing); wavy solid edges for side areas, expeditions and the road zones |
| `World/WorldCoast.cs` | the Coast, the Coast Road, the dungeon level builder (maze, keys, vaults, stairs, guardians), the Sinkhole |
| `Gameplay/Arena.cs`, `World/WorldArena.cs` | the Crystal Storm: kits, waves, falling shards, putting your real stuff aside and back; the arena itself |
| `World/WorldVaults.cs`, `World/SupplyDrop.cs` | cave vault rooms + their doors, the supply drop event (crate, guards, loot) |
| `Gameplay/Tutorial.cs`, `UI/HUD.Polish.cs`, `UI/HUD.Pad.cs`, `Core/Ambience.cs` | tip system, save slots + controls pages, controller navigation in menus, ambient sounds |
| `Gameplay/Dog.cs`, `Gameplay/Collections.cs`, `UI/HUD.Replay.cs` | Scout and his dig spots; trophies, relics and Trophy Shelves; the Storm / Collection / New Game+ windows |
| `Gameplay/Factions.cs`, `UI/HUD.Trade.cs` | the caravan (stock, selling, jobs), the raider envoy, reputation, raid spacing and Wayfarer allies |
| `UI/HUD.Gear.cs` | armor slots and mods in the Bag (gear data in `Core/Data.cs`, generator / electric fence / fishing spots in `World/Interactables.cs`) |
| `Gameplay/Farm.cs`, `World/Climate.cs`, `UI/HUD.Farm.cs` | farm plots and crops, seasons + weather (and the seasonal colours), the planting window |
| `Gameplay/Expeditions.cs`, `UI/HUD.Expeditions.cs` | timed survivor trips, going yourself, the Expedition Table window and the camp mood card |
| `World/Sites.cs`, `Gameplay/Bait.cs` | explore sites + caches, travel towers, thrown bait |
| `Gameplay/MapNodes.cs`, `UI/HUD.WorldMap.cs` | world map pins (where each place is on the picture and in the world), map screen, travel, walk-there marker |
| `Gameplay/Raids.cs`, `Tasks.cs`, `Achievements.cs` | night raids, daily/weekly tasks + login calendar, achievements |
| `Gameplay/CampNav.cs` | raider paths round the camp's walls and buildings (A* on a 1 m grid) |
| `UI/HUD.cs`, `MobileControls.cs` | all UI (IMGUI) and the Brawl Stars-style touch controls |

## Tests (run the game code without Unity)

`Tests/` runs the real game scripts on a small stand-in for the Unity engine (real vector math, transforms and components; no rendering). You need the .NET 8 SDK.

```
cd Tests
dotnet run            # builds every walk-in building: walls, doors, furniture inside the walls, fading, searching (~250 checks)
dotnet run -- sim     # boots the whole game, checks where buildings landed, then simulates ~55000 frames (~6800 checks: every system, act and version)
dotnet run -- sweep   # opens every zone and checks everything can be reached and used, with real collider shapes (~200 checks, ~1 min)
dotnet run -- profile # which scripts cost the most per frame at camp, in a fight, and in a raid
dotnet run -- loadspots       # quits and reloads inside every cave, dungeon level, vault, expedition, the Coast and the Sinkhole (~1 min)
SIZES=../docs/tools/model_sizes.tsv dotnet run -- modelcount   # models at their real sizes: stretching, ground line, facing, and models you'd sink into
dotnet run -- chaos 7 700     # plays at random (seed 7, 700 steps): clicks every menu button, keys, walking, fights, travel,
                              # knockouts, story jumps, slot switches; checks the game stays sane after every step (~20 min)
```

The stand-in behaves like Unity where it matters for bugs: buttons fire on mouse-up, layout buttons get real rects, the
Layout pass is checked against the next event (Unity's "Getting control N's position" errors), saves really serialize
like JsonUtility, and each test run gets a fresh save folder.

## Notes for building to a device

- The art uses runtime materials (`Shader.Find`). For builds, add **Standard** (Built-in) or **Universal Render Pipeline/Lit** (URP) to *Project Settings → Graphics → Always Included Shaders*, or the world renders pink. This also keeps the see-through roof variant in the build.
- URP is optional. The code detects whichever pipeline is active.
- Mobile: *File → Build Profiles* → switch to Android/iOS. Touch controls turn on automatically on phones.
- Old saves keep working: new content is added on top.
