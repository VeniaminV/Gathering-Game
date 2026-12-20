# 3D models

## v0.39: low-poly redo
148 world objects were rebuilt as flat-coloured, chunky low-poly models (the clean look of the blocky houses, oak trees
and old furniture) and replace their CellCog versions under the same names, so the game code didn't change. They're
built in Blender from code: `docs/tools/lowpoly/` (see its README). Most are 100-1,500 triangles (CellCog: 3k-15k),
the folder went from 343 MB to ~140 MB, and they all share one palette texture (`Textures/Palette.png`) and one material.

**Low-poly now:** Anvil, ApartmentRuin, Backyard, Barrel, Barricade, BaseballBat, Bed, Bench, BerryBush, Bookshelf, Boxcar, BunkBeds, BusStop, CampCabin, Campfire, CaravanWagon, CargoPlane, CashCounter, CaveEntrance, Checkpoint, CityBuilding, Coal, CompoundBow, Container, CookingPot, CopperOre, Crate, Crater, CrystalLampPost, CrystalNode, CrystalRock, CrystalSpire, CrystalSword, CrystalTree, Dagger, Desk, Dock, DogBed, Doghouse, DrinksCooler, ElectricFence, ExpeditionTable, FallenLog, Farmhouse, Fence, FiberBush, FighterAxe, FishingBoat, FlagPole, Flowers, Footlocker, Forge, Fridge, GasPump, GasStation, GatePosts, Generator, GoldOre, GrassTuft, GrottoArch, GunsmithStall, HarborHouse, HeartPillar, Hospital, HunterCabin, HuntingBow, Hydrant, IceHole, IceWall, IcyRock, IronAxe, IronOre, IronPickaxe, JunkStack, KitchenCabinet, Lab, LampPost, Lighthouse, Locker, Longbow, LootCrate, Machete, Mailbox, MedFridge, MedShelf, MetalBat, MetroEntrance, MineEntrance, MossBoulder, Mushrooms, NailBat, NetShed, Nightstand, PantryShelf, PickupTruck, PicnicTable, Pier, Pistol, Planter, Quarry, RadarDome, RadioMast, RadioStation, RangerCabin, Reeds, RockCluster, Rubble, RuinedHouse, RustyCar, SatDish, Scarecrow, ScrapAxe, ScrapPickaxe, ScrapPile, ShipWreck, ShopShelf, Signpost, Snowman, SnowPile, SolarPanel, SpikeTrap, StairsDown, Stash, StoneAxe, StoneNode, StonePickaxe, StormRift, StreetLamp, Stump, SupplyDrop, Sword, TanningRack, TargetBoard, Tent, Toolbox, TrafficLight, TravelTower, TrophyShelf, Turret, VaultDoor, VeggieGarden, VineStreetlight, Wall, Wardrobe, WarSpear, Well, WolfDen, WoodenBow, WoodPile, Workshop, WorkshopRuined, WorkshopUpgraded

(v0.44: Ruvim's Workshop and its upgraded/ruined looks redone low-poly; IceWall is new.)

**Still CellCog:** the characters, creatures, bosses and robots; PineTree, SnowyPine; the six zone hills and Cliff;
Pharmacy, ResearchHut, CornerStore (not used); CrystalBlade, CrystalLantern,
CrystalRifle, FarmPlot, FishingRod, MinersLamp, TwinDaggers (not used). Still blocks on purpose: see `Blocky` in NewArt.cs.

Previews of every model: `docs/model-previews/<Name>_preview.png` (low-poly renders for the redone ones).

## Earlier: CellCog

All 218 CellCog models are in `Assets/Resources/Models/<Name>.fbx` (image-to-3D from the Gemini reference sheets, trimmed in Blender, one mesh each, texture embedded; front facing +Z in Unity, the same way the blocky versions face). `World/NewArt.cs` swaps a model in wherever the code asks for its name; anything not asked for yet keeps its blocks. 1 m = 1 unit, base at the origin.

- Characters and creatures: 18k triangles, 1K texture (Player, PlayerGirl and bosses: 2K).
- World objects: 3k-15k triangles depending on size, 1K texture (hand-held items and furniture: 512).
- `Assets/Models/Scripted/` - the 111 earlier Blender models (backup, not used by the game).
- Preview renders: `docs/model-previews/<Name>_preview.png`.
- Textures: `Assets/Resources/Models/Textures/<Name>.jpg`. Unity can't use the texture inside the FBX (every file names it "Image_0" with no extension), so the game paints each model with its JPG at runtime (`NewArt.Paint`). A new model needs its texture saved there too.
- Straightening: `docs/tools/measure_models.py` measures how far each model is turned on its footprint and saves the textures. Run it with Blender's Python (`pip install bpy`): `python measure_models.py Assets/Resources/Models <texture folder> measure.json`, then copy the turns you want into `World/NewArt.Straighten.cs`.

## Done with CellCog: all 218
**Characters, creatures, bosses, robots (38):** Player, Mara, Tobi, Lena, Rook, Ruvim, DrIlse, Nell, Priya, Kai, Jonah, Dana, Raider, Marisol, Vex, Wayfarer, Boar, FrostWolf, RaiderBomber, RaiderArcher, Wolf, CaveBat, Crab, Crawler, Mutant, PlayerGirl, SeaMutant, RaiderBrute, ScoutDog, AlphaWolf, Brick, CrystalBrute, FrostStalker, TideWarden, DrownedSentinel, HelperRobot, GuardRobot, HaulerRobot

**World objects and items (180):** IronOre, CopperOre, PineTree, StoneNode, ScrapPile, OakTree, Coal, GoldOre, FiberBush, BerryBush, FallenLog, Campfire, Forge, CrystalNode, Workbench, Tent, GunsmithStall, Lab, BunkBeds, Stash, RadioMast, ExpeditionTable, TanningRack, HouseRuined, HillSuburb, HouseUpgraded, WorkshopRuined, HillForest, HouseRebuilt, HillFrozen, Workshop, WorkshopUpgraded, HillCoast, HillCity, SnowyPine, HillHollow, Cliff, CrystalTree, CrystalSpire, MossBoulder, CrystalRock, DeadTree, IronAxe, BaseballBat, IcyRock, IronPickaxe, NailBat, CrystalSword, WoodenBow, StoneAxe, CompoundBow, Pistol, CrystalRifle, MetalBat, Machete, FishingRod, FighterAxe, TwinDaggers, WarSpear, Sword, HuntingBow, Longbow, CrystalBlade, ScrapAxe, StonePickaxe, ScrapPickaxe, CrystalLantern, MinersLamp, Fence, LampPost, Wall, Turret, SpikeTrap, FarmPlot, RustyCar, GasPump, ApartmentRuin, Lighthouse, Pier, ShipWreck, RuinedHouse, VineStreetlight, VaultDoor, SupplyDrop, StairsDown, CaveEntrance, TrophyShelf, LootCrate, TravelTower, ElectricFence, Planter, Bench, SolarPanel, Well, Generator, DogBed, GasStation, HunterCabin, Quarry, RangerCabin, WolfDen, Pharmacy, Backyard, CornerStore, Crater, Boxcar, Hospital, MetroEntrance, ResearchHut, CityBuilding, RadarDome, CargoPlane, SatDish, IceHole, JunkStack, GrottoArch, HeartPillar, MineEntrance, NetShed, HarborHouse, FishingBoat, Dock, CampCabin, Farmhouse, MallFront, RadioStation, PickupTruck, Checkpoint, StormRift, WorkbenchLv2, WorkbenchLv3, CaravanWagon, CookingPot, Anvil, PicnicTable, Scarecrow, VeggieGarden, TargetBoard, FlagPole, GatePosts, CrystalLampPost, StreetLamp, PowerPole, Hydrant, TrafficLight, Doghouse, BusStop, Signpost, Mailbox, Barricade, Barrel, Rubble, Stump, Container, WoodPile, Mushrooms, Crate, Flowers, RockCluster, SnowPile, GrassTuft, Snowman, AppleTree, Reeds, Bed, Nightstand, Bookshelf, Desk, KitchenCabinet, Fridge, PantryShelf, ShopShelf, DrinksCooler, MedFridge, Footlocker, Locker, MedShelf, Toolbox, Wardrobe, CashCounter

Every model the game needs now has a CellCog version. The scripted models stay as a backup.

## Notes
- PlayerGirl is the girl version of the player (choose boy/girl at the start of a new game - not wired up in code yet).
- The Crystal Heart stays the scripted crystal core (`Scripted/CrystalHeart.fbx`).
- TwinDaggers is one model of both daggers crossed; split it into two for the hands when hooking up.
- Models are not rigged yet: characters need a skeleton before they can walk/attack (or keep the current code animation by splitting limbs).
- Walk-in buildings (v0.26): the model is only the outside; inside you see the blocky room. For this to line up, each walk-in model needs its wall box measured (width, depth, middle, wall height, chimney) in the `Shapes` table in `World/NewArt.cs`. Done: HouseRuined, HouseRebuilt, HouseUpgraded. A new walk-in model (CornerStore, Pharmacy, RangerCabin, ResearchHut...) needs measuring and a line in `World.cs`/`Houses.cs`, not just the FBX drop; the door also has to be where the room's door is (Maple Street doors are off-center).
