using System.Collections.Generic;

// v0.29: CellCog models come out turned a little (or a lot) on their footprint. This is how far each one is turned,
// measured from the model files (tools: docs/MODELS.md); NewArt turns it back before sizing it, so furniture and
// buildings sit square with their walls instead of skewed. Characters, animals, held things and natural shapes
// (trees, rocks, bushes) aren't in here: there "square" doesn't mean anything.
public static partial class NewArt
{
    static readonly Dictionary<string, float> Straighten = new Dictionary<string, float>
    {
        ["Anvil"] = -22.25f,
        ["Barricade"] = 26f,
        ["Campfire"] = 23.25f,
        ["CargoPlane"] = -35.25f,
        ["CashCounter"] = -41.5f,
        ["CityBuilding"] = 3.75f,
        ["DrinksCooler"] = -42.5f,
        ["ElectricFence"] = -2.25f,
        ["FlagPole"] = 12.5f,
        ["Footlocker"] = -21.25f,
        ["Fridge"] = 44.75f,
        ["GrottoArch"] = 20f,
        ["HeartPillar"] = 38.5f,
        ["Hydrant"] = -9.25f,
        ["IceHole"] = 28f,
        ["Lighthouse"] = -22.75f,
        ["Locker"] = 38.75f,
        ["MedFridge"] = 31.5f,
        ["NetShed"] = -3f,
        ["Nightstand"] = -34.75f,
        ["PantryShelf"] = 21f,
        ["Pharmacy"] = -45f,
        ["PicnicTable"] = -27.75f,
        ["Pier"] = 7.75f,
        ["Planter"] = -29.5f,
        ["RadarDome"] = 33f,
        ["ResearchHut"] = 9f,
        ["Signpost"] = 15.5f,
        ["SpikeTrap"] = 3f,
        ["StairsDown"] = -20.5f,
        ["Stash"] = -29.5f,
        ["StormRift"] = 16.5f,
        ["Toolbox"] = 25.5f,
        ["TrafficLight"] = 27.5f,
        ["TrophyShelf"] = -28.75f,
        ["Turret"] = 30.25f,
        ["VeggieGarden"] = 4.5f,
        ["VineStreetlight"] = -9f,
        ["Wardrobe"] = 26.75f,
        ["WolfDen"] = -11.75f,
        ["WorkbenchLv3"] = 7.75f
    };
}
