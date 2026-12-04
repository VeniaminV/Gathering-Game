# Steam setup

The game already talks to Steam when the **Steamworks.NET** package is in the project (`Gameplay/Achievements.cs`, behind the `HAS_STEAMWORKS` define). Nothing changes on mobile.

## Steps

1. Make the app in Steamworks (you get an **App ID**).
2. In Unity: Package Manager → **Add package from git URL** → `https://github.com/rlabrecque/Steamworks.NET.git?path=/com.rlabrecque.steamworks.net`.
3. Player Settings → Other Settings → **Scripting Define Symbols**: add `HAS_STEAMWORKS` (Standalone only).
4. Put a file called `steam_appid.txt` with your App ID next to the project folder (for testing in the editor) and next to the built `.exe`. Don't ship it in the final Steam depot.
5. In Steamworks → **Stats & Achievements**, add every achievement below with exactly the same **API name**. Upload icons (64x64 unlocked + locked). Publish the changes.
6. Run the game with Steam open: achievements you've already earned unlock on Steam the first time it starts.

Controllers: Steam Input works out of the box (the game reads any pad through Unity's Input System, Xbox layout). In Steamworks, set **Controller support: Full** once you've checked the menus with a pad.

## Achievements (39)

| API name | Name | Description | Gold in game |
| --- | --- | --- | --- |
| `first_wood` | Timber! | Gather your first wood | 2 |
| `gather_500` | Busy Hands | Gather 500 resources | 6 |
| `gather_5000` | Industrious | Gather 5,000 resources | 25 |
| `all_res` | Collector | Discover every resource | 8 |
| `first_craft` | Tinkerer | Craft your first item | 2 |
| `craft_50` | Master Crafter | Craft 50 items | 15 |
| `cook_10` | Camp Chef | Cook 10 meals | 8 |
| `kills_50` | Monster Hunter | Defeat 50 enemies | 10 |
| `mutants_25` | Crystal Breaker | Defeat 25 crystal creatures | 10 |
| `boss_alpha` | Top Dog | Defeat the Alpha Wolf | 12 |
| `boss_brick` | Brick by Brick | Defeat Brick, the raider boss | 12 |
| `boss_brute` | Shatterer | Defeat the Crystal Brute | 12 |
| `boss_stalker` | Cold Blooded | Defeat the Frost Stalker | 12 |
| `boss_heart` | Heartbreaker | Destroy the Crystal Heart | 38 |
| `raid_1` | Hold the Line | Survive a raid | 8 |
| `flawless_3` | Not One Crumb | Repel 3 raids without losing anything | 20 |
| `architect` | Architect | Rebuild every building at camp | 20 |
| `master_builder` | Master Builder | Get the Workbench and Stash to level 3 | 15 |
| `full_house` | Full House | Recruit every survivor | 20 |
| `robots_3` | Robot Army | Build 3 robots | 15 |
| `explorer` | Explorer | Open the way to every zone | 12 |
| `archivist` | Archivist | Read all 5 research notes | 10 |
| `decorator` | Decorator | Place 10 decorations or defenses | 8 |
| `regular` | Regular | Log in 7 days in a row | 12 |
| `good_neighbor` | Good Neighbor | Finish every side quest | 20 |
| `rich` | Treasure Hoard | Have 1,000 gold at once | 0 |
| `savior` | Savior | Finish the story | 50 |
| `scavenger` | Scavenger | Search 30 cupboards, fridges and shelves | 10 |
| `dear_diary` | Dear Diary | Find all 6 pages of Ellie's diary | 15 |
| `good_boy` | Good Boy | Rescue Scout in the Deep Woods | 10 |
| `digger` | Treasure Hound | Dig up 10 things Scout found | 10 |
| `storm_10` | Storm Chaser | Clear 10 waves of the Crystal Storm | 15 |
| `storm_20` | Eye of the Storm | Clear 20 waves of the Crystal Storm | 30 |
| `curator` | Curator | Have 10 things in your collection | 10 |
| `museum` | Museum Piece | Find every old-world relic | 30 |
| `again` | Once More, With Feeling | Start a New Game+ | 20 |
| `loop_3` | Groundhog Summer | Reach loop 3 of New Game+ | 30 |
| `hard_heart` | Tough as Nails | Destroy the Crystal Heart on Hard | 25 |
| `picked_clean` | Picked Clean | Search every building top to bottom | 25 |
