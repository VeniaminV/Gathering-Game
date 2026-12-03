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

| Action | PC | Mobile |
| --- | --- | --- |
| Move | WASD / arrows | left joystick (anywhere on the left half) |
| Sprint (a few seconds, then you need a breather) | hold Shift | push the joystick past the outer ring (the knob turns orange) |
| Aim | mouse | right joystick |
| Attack | left click | drag the right joystick |
| Gather | hold Space, or click a tree/rock | hold the green Gather button |
| Use / talk / rebuild / upgrade / search | E | blue Use button |
| Close a menu | E or Esc | X button |
| Swap weapon | Q / mouse wheel / 1-6 | Swap button |
| Heal (food, meds) | F | Heal button |
| Bag, Build, Map, Journal, Tasks, Shop, Menu | I, B, M, J, T, G, Esc | buttons in the top right |

**F9** opens the password-locked developer menu (also the small "dev" button at the bottom of the pause menu). **F1** turns on touch controls in the editor so you can test the mobile layout with the mouse (touch mode also turns on the placeholder ads). **H** hides the controls hint.

## What's in the game

- **5 zones** that unlock in story order: Overgrown Suburb → Whispering Forest → City Ruins → Frozen Research Station → Crystal Hollow. Each gate is guarded by a **boss** (Alpha Wolf, Brick the raider boss, Crystal Brute, Frost Stalker) and the story ends at the Crystal Heart. A map with fast travel unlocks once you rebuild the Radio Mast.
- **Walk-in buildings:** 7 houses on Maple Street, a ranger's and a hunter's cabin in the forest, a corner store and a pharmacy in the city, a research hut in the snow, and the two houses you rebuild at camp. Walk through the door and the roof and upper walls turn see-through so you can see the furnished rooms. Fridges, cupboards, wardrobes, nightstands, shelves, lockers and tills can be **searched once** (press E and stay close for a second). Searched spots stay searched forever, unlike trees that grow back. A pill at the top shows how many spots are left in the building, and the minimap marks buildings that still have loot.
- **Ellie's diary:** six pages hidden in the Maple Street houses tell what happened when the meteor fell. They're collected in the Journal.
- **See-through trees and buildings:** anything big between the camera and you fades out, so you never lose your character behind a tree or a tower.
- **Gathering:** wood, stone, scrap, fiber, crystal, plus berries and raw meat from animals. Only discovered resources show up. The backpack has a cap, so you drop things off at the Stash.
- **Base:** one main camp. Ruins get rebuilt (Workbench, 2 Houses, Gunsmith Stand, Workshop, Radio Mast, Lab) and then **upgraded** to level 2-3 (walk up and press E). Upgrades unlock recipes, beds, faster crafting and longer offline gathering, and the buildings visibly grow.
- **Build menu:** campfire, picket fences, hanging-lantern lamps, flower planters, benches, picnic table, veggie garden, water well, scarecrow, plus **defenses** (palisade walls, spike traps, turrets).
- **Tree variety:** oaks, birches, apple trees, autumn maples and bushy trees in the suburb; pines, tall spruces, layered firs and young pines in the forest; three kinds of snowy pine and three kinds of dead tree. Each spot always grows the same kind.
- **Workshops:** the workbench has a tool board, vise, drawers and a clamp lamp, gains a forge, anvil and grindstone at level 2 and crystal tools plus a banner at level 3. The gunsmith stall has a weapon rack, ammo boxes and an arrow barrel; Ruvim's workshop has a blueprint board, gears, a robot head and a little tesla coil.
- **Nicer world:** detailed cars, apartment blocks with window grids and rooftop water tanks, a lattice radio tower, a striped-awning gunsmith/workshop stall, a workbench with a pegboard, sidewalks, street lamps, power lines, a bus stop, traffic lights, butterflies, and chimney smoke at camp.
- **Night raids:** every third night (after the forest opens) crystal-crazed mutants attack camp and try to steal from the Stash. Walls, traps, turrets and Guard Bots help. A clean defense pays out gold and crystal.
- **Cooking:** raw meat → Cooked Meat, meat + berries → Hearty Stew at the campfire.
- **Survivors:**
  - Basic workers (Mara, Tobi, Lena) gather any resource you assign them, also while you're offline (capped).
  - Special survivors (Rook the gunsmith, Ruvim the engineer, Dr. Ilse the scientist) wait where you find them until you build their station.
  - Ruvim builds **robots with jobs**: Helper (worker), Hauler (follows you and beams your backpack home), Guard (patrols camp and shoots).
  - Each survivor has a **side-quest chain** with its own reward.
- **Combat:** fists, bat, bow, pistol, crystal blade, crystal rifle. Ranged weapons need ammo. Melee is weak against mutants (except crystal weapons). Walls block hits both ways: animals, raiders and bosses can't hit you through a wall, and you can't hit them.
- **Weapon upgrades:** the bat and the bow level up, and every step needs a special part:
  - Bat → Spiked Bat (Box of Nails) → Metal Bat (Steel Pipe) → Fighter Axe (Axe Head) → Sword (Old Sword Blade), at the Workbench.
  - Bow → Hunting Bow (Wolf Sinew) → Longbow (Yew Stave) → Compound Bow (Pulley Set, which Ruvim builds), at the Gunsmith.
  - Each part has one sure spot (the ranger's toolbox, Brick, the hunter's footlocker, the Frost Stalker, the Alpha Wolf...) plus a small random chance from searching, crates, enemies or chopping forest trees. Parts only drop while you still need them. The Bag shows your next upgrade and where to look.
- **Journal (J):** story progress and found notes, people bios, a bestiary, resource tips, achievements and side quests.
- **Daily/weekly tasks + 7-day login calendar (T)** with gold rewards.
- **Balance:** gathering by hand takes a few swings per resource (tools still speed it up a lot), workers only bring in about 30% of their live rate while you're away, with a cap of 2 hours (plus 1 hour per Stash level) and a per-worker limit. Gold is kept rare: big story moments, bosses, raids, tasks and the login calendar pay small amounts, and the shop is where gold matters.
- **Developer menu (F9, password-locked):** jump to any step of the story (everything before it gets built, recruited and unlocked), add any amount of resources, gold, ammo, food and gear, max out the bat/bow and buildings, god mode, change the time of day, start a raid, and teleport to any zone or the current quest marker. It locks again every time the game starts. The password lives in `Gameplay/DevTools.cs`.
- **30 achievements**, with Steam hookup ready (see below).
- **Settings:** music/sound volume, graphics quality, UI size, screen shake, minimap, touch controls, and a save-transfer code to move progress between phone and PC.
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
- **Steam achievements** (`Gameplay/Achievements.cs`): install **Steamworks.NET** (`com.rlabrecque.steamworks.net`) and create achievements with the same IDs in Steamworks. The code turns on by itself once the package is there.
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
| `Gameplay/QuestManager.cs`, `SideQuests.cs`, `Cutscene.cs` | main story, side quests, cutscenes |
| `Gameplay/DevTools.cs`, `UI/HUD.Dev.cs` | developer menu: story jumps, loot, god mode, teleport |
| `Gameplay/Raids.cs`, `Tasks.cs`, `Achievements.cs` | night raids, daily/weekly tasks + login calendar, achievements |
| `UI/HUD.cs`, `MobileControls.cs` | all UI (IMGUI) and the Brawl Stars-style touch controls |

## Tests (run the game code without Unity)

`Tests/` runs the real game scripts on a small stand-in for the Unity engine (real vector math, transforms and components; no rendering). You need the .NET 8 SDK.

```
cd Tests
dotnet run            # builds every walk-in building: walls, doors, furniture inside the walls, fading, searching (~250 checks)
dotnet run -- sim     # boots the whole game, checks where buildings landed, then simulates ~5000 frames (~3600 checks, including sprint, walls blocking hits, weapon upgrades and the dev menu)
```

## Notes for building to a device

- The art uses runtime materials (`Shader.Find`). For builds, add **Standard** (Built-in) or **Universal Render Pipeline/Lit** (URP) to *Project Settings → Graphics → Always Included Shaders*, or the world renders pink. This also keeps the see-through roof variant in the build.
- URP is optional. The code detects whichever pipeline is active.
- Mobile: *File → Build Profiles* → switch to Android/iOS. Touch controls turn on automatically on phones.
- Old saves keep working: new content is added on top.
