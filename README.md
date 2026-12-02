# Survival Craft (working title)

A cozy post-apocalyptic gathering + building game for mobile and Steam, made in Unity.
A meteor brought a living alien crystal to Earth. You wake up alone in an overgrown suburb, gather, rebuild a camp, recruit survivors and slowly find out what happened.

This repo is a **playable prototype of the demo** (3 zones, ~1-2 hours). Everything (world, characters, UI) is built from code out of simple shapes, so there are no scenes or prefabs to set up.

## How to open and play

1. Install **Unity 6** (6000.0 LTS or newer) with Unity Hub.
2. Clone this repo.
3. Unity Hub → **Add** → **Add project from disk** → pick the cloned `Gathering-Game` folder. If Hub asks for an editor version, choose your Unity 6 install.
4. Wait for the first import, then press **Play**. It works in any scene, even an empty one. The game builds itself on Play.

Progress saves automatically (every 20s and on quit). To start over: **Menu → New game**.

## Controls

| Action | PC | Mobile |
| --- | --- | --- |
| Move | WASD / arrows | left joystick (anywhere on the left half) |
| Aim | mouse | right joystick |
| Attack | left click | drag the right joystick |
| Gather | hold Space, or click a tree/rock | hold the green Gather button |
| Use / talk / rebuild | E | blue Use button |
| Swap weapon | Q / mouse wheel / 1-5 | Swap button |
| Heal (food, meds) | F | Heal button |
| Bag, Build, Map, Shop, Menu | I, B, M, G, Esc | buttons in the top right |

**F1** turns on touch controls in the editor so you can test the mobile layout with the mouse. Touch mode also turns on the placeholder ads. **H** hides the controls hint. Sound can be muted from the Menu.

The HUD has a minimap (bottom-right), a weapon hotbar (click a slot or press 1-5), a quest card with a marker pointing where to go, and pop-up toasts. Sound effects are generated in code (`Core/Sfx.cs`), so there are no audio files to import; swap in real clips whenever you like.

## What's in the demo

- **3 zones** that unlock in story order: Overgrown Suburb → Whispering Forest → City Ruins. A permanent map with fast travel unlocks once you rebuild the Radio Mast.
- **Gathering:** wood, stone, scrap, fiber, alien crystal, plus berries. The resource panel only shows what you've discovered. The backpack has a cap, so you drop resources off at the camp Stash (walking up to it auto-deposits). Better tools and higher skill levels make gathering faster.
- **Base:** one main camp. Ruins get rebuilt (Workbench, 2 Houses, Gunsmith Stand, Workshop, Radio Mast), and decor is placed freely (campfire heals you, lamps light up at night, fences, planters, benches).
- **Crafting** at stations. Simple items are instant; special items take real time, and gold coins skip the wait.
- **Survivors:**
  - Basic workers (Mara, Tobi, Lena): you do a small task to recruit them, they need a bed, then you assign them to any resource. Valuable resources come in slower. They keep gathering while you're offline, up to a cap, and you can upgrade or boost them.
  - Special survivors (Rook the gunsmith, Ada the engineer): they wait where you found them until you build their station, then move in. Rook crafts ammo and trades. Ada builds Helper Robots, which work like extra workers.
- **Combat:** fists, bat, bow, pistol and crystal blade. Bows and guns need ammo crafted by Rook. Melee is weak against mutants (except the crystal blade). Enemies are wolves, boars, raiders, mutated people and mutated boars. Nights are dangerous: more enemies, and mutants come out.
- **Death:** you drop the resources you were carrying and half your ammo in a loot bag you can go back for. Tools and weapons are never lost.
- **Story:** a 26-step main quest chain with a quest marker, survivor side quests, 3 found notes, and short intro and ending cutscenes.
- **Monetization placeholders:**
  - Gold coins, a test shop (coin packs, starter pack, ad-free pass, resource crates, worker boost, a cosmetic outfit).
  - Forced ads on mobile only, on zone change (with a 3-minute cooldown) and after major story events.
  - Rewarded ads (double offline earnings, worker boost, +10 gold).
  - Nothing is real yet. See "Plugging in real ads/IAP" below.

## Code map (`Assets/Scripts`)

| File | What it does |
| --- | --- |
| `Core/GameManager.cs` | boots the game on Play, holds the save, resources, crafting, workers, offline earnings |
| `Core/Data.cs` | items, recipes, weapon stats, worker rates. **Tune the balance here.** |
| `Core/SaveData.cs` | save format (JSON in `Application.persistentDataPath`) |
| `Core/GameInput.cs` | input for old Input Manager *and* new Input System, plus touch |
| `Core/DayNight.cs`, `CameraRig.cs`, `Ads.cs`, `Art.cs` | lighting cycle, follow camera, ad placeholder, material/primitive helpers |
| `World/World.cs` | builds the zones, base, ruins, survivors, notes, gates |
| `World/Models.cs` | every chunky model (characters, trees, cars, buildings...) |
| `World/Interactables.cs`, `ResourceNode.cs` | stash, ruins, notes, crates, gates, gatherable nodes |
| `Gameplay/Player.cs`, `Enemy.cs`, `Survivor.cs` | the player, enemies + spawner + projectiles, survivors/workers/robots |
| `Gameplay/QuestManager.cs`, `Cutscene.cs` | the main story chain and cutscenes |
| `UI/HUD.cs`, `MobileControls.cs` | all UI (IMGUI) and the Brawl Stars-style touch controls |

## Plugging in real ads/IAP later

- Ads: replace `Ads.Show()` in `Core/Ads.cs` with Unity LevelPlay (or Unity Ads) calls. The cooldown and ad-free rules are already in place.
- IAP: replace `HUD.Buy()` in `UI/HUD.cs` with Unity IAP purchase callbacks.

## Notes for building to a device

- The art uses runtime materials (`Shader.Find`). For builds, add **Standard** (Built-in) or **Universal Render Pipeline/Lit** (URP) to *Project Settings → Graphics → Always Included Shaders*, or the world renders pink.
- URP is optional. The code detects whichever pipeline is active.
- Mobile: *File → Build Profiles* → switch to Android/iOS. Touch controls turn on automatically on phones.
