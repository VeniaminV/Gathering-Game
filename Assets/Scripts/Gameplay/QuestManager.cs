using System;
using System.Collections.Generic;
using UnityEngine;

public class QuestStep
{
    public string title, hint;
    public Func<bool> done;
    public Func<Vector3?> target;
    public bool major;
    public Action onDone;
}

// the main story chain. side quests = the survivors' own tasks.
public class QuestManager : MonoBehaviour
{
    public readonly List<QuestStep> steps = new List<QuestStep>();
    GameManager G => GameManager.I;

    public QuestStep Current => G.S.quest < steps.Count ? steps[G.S.quest] : null;

    void Awake()
    {
        var w = G.world;
        var S = G.S;
        Func<string, Func<Vector3?>> at = id => () => w.Spot(id);
        Func<string, Func<Vector3?>> who = id => () => { var s = w.SurvivorById(id); return s != null ? s.transform.position : (Vector3?)null; };

        Add("Gather 10 Wood", "Walk up to a tree and hold Space / click it (or hold the Gather button).", () => S.gathered[(int)Res.Wood] >= 10, null);
        Add("Collect 8 Stone", "Rocks are all over the suburb. A pickaxe makes it faster.", () => S.gathered[(int)Res.Stone] >= 8, null);
        Add("Drop off at the Stash", "Your backpack has a limit. Walk to the crate in camp.", () => G.HasFlag("deposited"), at("stash"));
        Add("Rebuild the Workbench", "Interact with the broken workbench in camp (E / Use).", () => G.Built("workbench"), at("workbench"));
        Add("Craft a Stone Axe", "Use the Workbench. Fiber comes from the tall grass bushes.", () => G.Has(Item.StoneAxe), at("workbench"));
        Add("Search the crashed car", "Something's glowing next to the blue car up the road.", () => G.HasFlag("note1"), at("note1"));
        Add("Help the survivor", "Someone is waving at you on the west side of the suburb.", () => w.SurvivorById("mara").Recruited, who("mara"));
        Add("Give Mara a job", "Talk to Mara at camp and assign her to a resource.", () => w.SurvivorById("mara").Save.assigned >= 0, who("mara"));
        Add("Craft a Bat", "Wolves are getting closer. A bat hits much harder than fists.", () => G.Has(Item.Bat), at("workbench"));
        Add("Defeat 3 wild animals", "Wolves roam the north end of the suburb. Left click / right stick to attack.", () => S.stepKills >= 3, null);
        Add("Clear the road to the Forest", "Chop through the fallen trees at the end of the road.", () => S.zonesUnlocked >= 2, at("gate1"), true);
        Add("Explore the Forest", "Head north past the fallen trees.", () => G.zones.Current >= 1, at("gate1"));
        Add("Find the gunsmith", "Someone's camping in the north-west of the forest.", () => w.SurvivorById("rook").Recruited, who("rook"));
        Add("Rebuild the Gunsmith Stand", "Rook needs a stand at your camp.", () => G.Built("gunsmith"), at("gunsmith"));
        Add("Craft a Bow", "Workbench. Takes a little while to craft.", () => G.Has(Item.Bow), at("workbench"));
        Add("Get 10 Arrows from Rook", "Rook crafts ammo if you bring the materials.", () => S.items[(int)Item.Arrow] >= 10, at("gunsmith"));
        Add("Find the ranger's log", "There's an old ranger shack on the west side of the forest.", () => G.HasFlag("note2"), at("note2"), true);
        Add("Rebuild the Radio Mast", "Maybe someone in the city is still broadcasting...", () => G.Built("radio"), at("radio"));
        Add("Get into the City Ruins", "Clear the rubble at the north end of the forest.", () => S.zonesUnlocked >= 3, at("gate2"), true);
        Add("Explore the City Ruins", "Watch out for raiders. Mutants hate arrows.", () => G.zones.Current >= 2, at("gate2"));
        Add("Find the engineer", "The radio signal came from the west side of the city.", () => w.SurvivorById("ada").Recruited, who("ada"));
        Add("Rebuild the Workshop", "Ada needs a workshop at camp.", () => G.Built("workshop"), at("workshop"));
        Add("Craft a Metal Pickaxe", "Workbench. You'll need lots of scrap.", () => G.Has(Item.MetalPickaxe), at("workbench"));
        Add("Mine 5 Alien Crystal", "The crater is at the far end of the city.", () => S.gathered[(int)Res.Crystal] >= 5, () => World.CraterCenter);
        var last = Add("Read the research log", "Someone left notes right by the crater.", () => G.HasFlag("note3"), at("note3"), true);
        last.onDone = () => G.cutscene.Ending();
        Add("To be continued...", "Demo complete! Keep upgrading your camp, recruit everyone and build robots.", () => false, null);
    }

    QuestStep Add(string title, string hint, Func<bool> done, Func<Vector3?> target, bool major = false)
    {
        var q = new QuestStep { title = title, hint = hint, done = done, target = target, major = major };
        steps.Add(q);
        return q;
    }

    void Update()
    {
        var c = Current;
        if (c == null || G.Blocked) return;
        if (!c.done()) return;
        G.S.quest++;
        G.S.stepKills = 0;
        G.Toast("Quest complete: " + c.title);
        Sfx.Play(Sfx.Quest, 0.7f);
        c.onDone?.Invoke();
        if (c.major) G.ads.Interstitial();
        G.Save();
    }
}
