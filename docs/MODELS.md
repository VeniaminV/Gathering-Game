# 3D models

All models live in `Assets/Models/`. Nothing in code uses them yet: the game still draws its primitive versions until the models are hooked in.

- `Generated/` - CellCog models (image-to-3D from the Gemini reference sheets), trimmed in Blender, one mesh each, texture embedded in the FBX. 1 m = 1 unit, feet/base at the origin, facing -Z in Unity.
  - Characters and creatures: 18k triangles, 1K texture (Player, PlayerGirl and bosses: 2K).
  - World objects: 3k-15k triangles depending on size, 1K texture (hand-held items: 512).
- `Scripted/` - the 111 earlier Blender models built from code. Stand-ins for anything that doesn't have a CellCog version yet.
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
