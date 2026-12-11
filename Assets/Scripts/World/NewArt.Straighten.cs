using System.Collections.Generic;

// v0.29: CellCog models come out turned a little (or a lot) on their footprint. This is how far each one is turned,
// measured from the model files (tools: docs/MODELS.md); NewArt turns it back before sizing it, so furniture and
// buildings sit square with their walls instead of skewed. Characters, animals, held things and natural shapes
// (trees, rocks, bushes) aren't in here: there "square" doesn't mean anything.
// v0.39: the low-poly models (lp/ in docs/tools) are built square, so only the CellCog ones still listed need a turn.
public static partial class NewArt
{
    static readonly Dictionary<string, float> Straighten = new Dictionary<string, float>
    {
        ["Pharmacy"] = -45f,
        ["ResearchHut"] = 9f,
        ["WorkbenchLv3"] = 7.75f
    };
}
