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
    public string talkTo, talkButton, talkLine; // "go talk to X" steps
    public Action skip; // dev menu: makes this step count as done without playing it
    public QuestStep Skip(Action a) { skip = a; return this; }
}

// the main story chain. side quests live in SideQuests.cs
public class QuestManager : MonoBehaviour
{
    public const int NorthPassStep = 26, HollowGateStep = 32, HeartStep = 35;
    public readonly List<QuestStep> steps = new List<QuestStep>();
    GameManager G => GameManager.I;
    Enemy heart;

    public QuestStep Current => G.S.quest < steps.Count ? steps[G.S.quest] : null;

    void Awake()
    {
        var w = G.world;
        var S = G.S;
        Func<string, Func<Vector3?>> at = id => () => w.Spot(id);
        Func<string, Func<Vector3?>> who = id => () => { var s = w.SurvivorById(id); return s != null ? s.transform.position : (Vector3?)null; };

        // act 1: the suburb
        Add("Gather 10 Wood", "Walk up to a tree and hold Space / click it (or hold the Gather button).", () => S.gathered[(int)Res.Wood] >= 10, null).Skip(() => DevTools.Gathered(Res.Wood, 10));
        Add("Collect 8 Stone", "Rocks are all over the suburb. A pickaxe makes it faster.", () => S.gathered[(int)Res.Stone] >= 8, null).Skip(() => DevTools.Gathered(Res.Stone, 8));
        Add("Drop off at the Stash", "Your backpack has a limit. Walk to the crate in camp.", () => G.HasFlag("deposited"), at("stash")).Skip(() => G.SetFlag("deposited"));
        Add("Rebuild the Workbench", "Interact with the broken workbench in camp (E / Use).", () => G.Built("workbench"), at("workbench")).Skip(() => DevTools.Build("workbench"));
        Add("Craft a Stone Axe", "Use the Workbench. Fiber comes from the tall grass bushes.", () => G.Has(Item.StoneAxe), at("workbench")).Skip(() => DevTools.Give(Item.StoneAxe));
        Add("Search the crashed car", "Something's glowing next to the blue car up the road.", () => G.HasFlag("note1"), at("note1")).Skip(() => G.SetFlag("note1"));
        Add("Help the survivor", "Someone is waving at you on the west side of the suburb.", () => w.SurvivorById("mara").Recruited, who("mara")).Skip(() => DevTools.Recruit("mara"));
        Add("Give Mara a job", "Talk to Mara at camp and assign her to a resource.", () => w.SurvivorById("mara").Save.assigned >= 0, who("mara")).Skip(() => { var m = w.SurvivorById("mara"); if (m.Save.assigned < 0) m.Save.assigned = 0; });
        Add("Craft a Bat", "Wolves are getting closer. A bat hits much harder than fists.", () => G.Has(Item.Bat), at("workbench")).Skip(() => DevTools.Give(Item.Bat));
        Add("Defeat 3 wild animals", "Wolves roam the north end of the suburb. Left click / right stick to attack.", () => S.stepKills >= 3, null);
        Add("Clear the road to the Forest", "The Alpha Wolf guards the fallen trees. Beat it to clear the road.", () => S.zonesUnlocked >= 2, at("gate1"), true).Skip(() => DevTools.OpenGate(1));

        // act 2: forest
        Add("Explore the Forest", "Head north past the fallen trees.", () => G.zones.Current >= 1, at("gate1"));
        Add("Find the gunsmith", "Someone's camping in the north-west of the forest.", () => w.SurvivorById("rook").Recruited, who("rook")).Skip(() => DevTools.Recruit("rook"));
        Add("Rebuild the Gunsmith Stand", "Rook needs a stand at your camp.", () => G.Built("gunsmith"), at("gunsmith")).Skip(() => DevTools.Build("gunsmith"));
        Add("Craft a Bow", "Upgrade the Workbench to level 2 (walk up, press E), then craft a Bow.", () => G.Has(Item.Bow), at("workbench")).Skip(() => { DevTools.Level("workbench", 2); DevTools.Give(Item.Bow); });
        Add("Get 10 Arrows from Rook", "Rook crafts ammo if you bring the materials.", () => S.items[(int)Item.Arrow] >= 10, at("gunsmith")).Skip(() => DevTools.Give(Item.Arrow, 10));
        Add("Find the ranger's log", "There's an old ranger shack on the west side of the forest.", () => G.HasFlag("note2"), at("note2"), true).Skip(() => G.SetFlag("note2"));
        Add("Rebuild the Radio Mast", "Maybe someone in the city is still broadcasting...", () => G.Built("radio"), at("radio")).Skip(() => DevTools.Build("radio"));
        Add("Get into the City Ruins", "Brick, the raider boss, guards the rubble. Step out of the red circles!", () => S.zonesUnlocked >= 3, at("gate2"), true).Skip(() => DevTools.OpenGate(2));

        // act 3: city
        Add("Explore the City Ruins", "Watch out for raiders. Mutants hate arrows.", () => G.zones.Current >= 2, at("gate2"));
        Add("Find the engineer", "The radio signal came from the west side of the city.", () => w.SurvivorById("ada").Recruited, who("ada")).Skip(() => DevTools.Recruit("ada"));
        Add("Rebuild the Workshop", "Ruvim needs a workshop at camp.", () => G.Built("workshop"), at("workshop")).Skip(() => DevTools.Build("workshop"));
        Add("Craft a Metal Pickaxe", "Workbench level 2. You'll need lots of scrap.", () => G.Has(Item.MetalPickaxe), at("workbench")).Skip(() => DevTools.Give(Item.MetalPickaxe));
        Add("Mine 5 Alien Crystal", "The crater is at the far end of the city.", () => S.gathered[(int)Res.Crystal] >= 5, () => World.CraterCenter).Skip(() => DevTools.Gathered(Res.Crystal, 5));
        var log = Add("Read the research log", "Someone left notes right by the crater.", () => G.HasFlag("note3"), at("note3"), true).Skip(() => G.SetFlag("note3"));
        log.onDone = () => G.cutscene.Midpoint();

        // act 4: north
        var talk = Add("Tell Ruvim what you found", "Ruvim is at his Workshop in camp.", () => G.HasFlag("talk_ada_heart"), who("ada")).Skip(() => G.SetFlag("talk_ada_heart"));
        talk.talkTo = "ada"; talk.talkButton = "Show Ruvim the research log";
        talk.talkLine = "'It feeds on warmth'... so the cold north is where it's hiding. There's a crystal wall past the crater. Something big guards it. Break through and find the station.";
        Add("Break through the crystal wall", "A Crystal Brute guards the wall at the far end of the city.", () => S.zonesUnlocked >= 4, at("gate3"), true).Skip(() => DevTools.OpenGate(3));
        Add("Explore the Frozen Research Station", "Go north through the broken crystal wall.", () => G.zones.Current >= 3, at("gate3"));
        Add("Find the scientist", "Someone is sheltering on the west side of the station. Bring cooked meat (cook raw meat at your campfire).", () => w.SurvivorById("ilse").Recruited, who("ilse")).Skip(() => DevTools.Recruit("ilse"));
        Add("Rebuild the Lab", "Dr. Ilse needs a lab at camp - it's the white ruin behind the radio mast.", () => G.Built("lab"), at("lab")).Skip(() => DevTools.Build("lab"));
        Add("Read the station log", "Ilse's research notes are inside the station.", () => G.HasFlag("note4"), at("note4")).Skip(() => G.SetFlag("note4"));
        Add("Craft a Crystal Lantern", "Dr. Ilse can make one at the Lab.", () => G.Has(Item.CrystalLantern), at("lab")).Skip(() => DevTools.Give(Item.CrystalLantern));
        Add("Melt the ice wall", "Use the lantern on the ice wall north of the station. Something is waiting there...", () => S.zonesUnlocked >= 5, at("gate4"), true).Skip(() => DevTools.OpenGate(4));

        // act 5: the hollow
        Add("Enter the Crystal Hollow", "Past the ice wall. Stay close to the lantern light.", () => G.zones.Current >= 4, at("gate4"));
        Add("Read Ilse's final log", "Near the old hospital.", () => G.HasFlag("note5"), at("note5")).Skip(() => G.SetFlag("note5"));
        var boss = Add("Destroy the Crystal Heart", "The Heart sits in the middle of the Hollow. Crystal weapons do extra damage.", () => G.HasFlag("boss_Heart"), () => World.HeartCenter, true).Skip(() => { G.SetFlag("boss_Heart"); G.SetFlag("ending"); });
        boss.onDone = () => G.cutscene.Ending();
        Add("Free play", "You saved the world! Keep building, finish side quests and hunt achievements.", () => false, null);
    }

    QuestStep Add(string title, string hint, Func<bool> done, Func<Vector3?> target, bool major = false)
    {
        var q = new QuestStep { title = title, hint = hint, done = done, target = target, major = major };
        steps.Add(q);
        return q;
    }

    // dev menu: fast-forward (or rewind) the story to step k
    public void JumpTo(int k)
    {
        k = Mathf.Clamp(k, 0, steps.Count - 1);
        for (int i = 0; i < k; i++) steps[i].skip?.Invoke();
        G.S.quest = k;
        G.S.stepKills = 0;
        G.Save();
    }

    // survivor window asks this to show a quest button
    public QuestStep TalkStepFor(string survivorId)
    {
        var c = Current;
        return c != null && c.talkTo == survivorId ? c : null;
    }

    public void CompleteTalk(QuestStep q)
    {
        G.SetFlag("talk_" + q.talkTo + "_heart");
    }

    void Update()
    {
        var c = Current;
        if (c == null || G.Blocked) return;

        // the Heart wakes up when you get close
        if (G.S.quest == HeartStep && heart == null && !G.HasFlag("boss_Heart") && G.zones.Current == 4 &&
            Vector3.Distance(G.player.transform.position, World.HeartCenter) < 24f)
        {
            heart = G.world.SpawnBoss(EnemyKind.Heart, World.HeartCenter + Vector3.up * 0.3f);
            heart.bossFlag = "boss_Heart";
            G.cam.Shake(0.8f);
            G.Toast("The Crystal Heart awakens!");
            Sfx.Play(Sfx.Hurt, 0.9f);
        }

        if (!c.done()) return;
        G.S.quest++;
        G.S.stepKills = 0;
        G.Toast("Quest complete: " + c.title);
        Sfx.Play(Sfx.Quest, 0.7f);
        if (c.major) G.S.coins += 5; // gold is the premium currency: only big story moments pay it
        c.onDone?.Invoke();
        if (c.major) G.ads.Interstitial();
        G.Save();
    }
}
