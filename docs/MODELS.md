# 3D models

All 218 CellCog models are in `Assets/Resources/Models/<Name>.fbx` (image-to-3D from the Gemini reference sheets, trimmed in Blender, one mesh each, texture embedded; front facing +Z in Unity, the same way the blocky versions face). `World/NewArt.cs` swaps a model in wherever the code asks for its name; anything not asked for yet keeps its blocks. 1 m = 1 unit, base at the origin.

- Characters and creatures: 18k triangles, 1K texture (Player, PlayerGirl and bosses: 2K).
- World objects: 3k-15k triangles depending on size, 1K texture (hand-held items and furniture: 512).
- `Assets/Models/Scripted/` - the 111 earlier Blender models (backup, not used by the game).
- Preview renders: `docs/model-previews/<Name>_preview.png`.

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
