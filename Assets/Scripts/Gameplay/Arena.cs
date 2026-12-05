using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// the Crystal Storm (v0.18): an endless-waves mode in its own arena. You pick a kit, fight until you drop,
// and your best wave is saved. It never touches your story: your real backpack, gear and spot in the world are
// put aside when you go in and handed back when you come out, and nothing in there counts for quests or stats.
public class Arena : MonoBehaviour
{
    public static readonly string[] KitNames = { "Brawler", "Ranger", "Gunner" };
    public static readonly string[] KitDesc =
    {
        "Crystal Sword, iron armor, plenty of meat and medkits. Get in close.",
        "Compound Bow with fire and poison arrows, scope and grip, leather armor, a spiked bat as backup.",
        "Pistol and Crystal Rifle with crystal rounds, padded clothes, stew and a tonic.",
    };
    public static readonly int[] Milestones = { 5, 10, 15, 20, 25, 30 };
    public static int MilestoneGold(int w) => w * 2;

    public bool Active { get; private set; }  // you're in there, kit on
    public bool Running => Active && !over;
    public int Wave { get; private set; }
    public int Kit { get; private set; }
    public float BreakLeft => breakT;
    public int Left => queue.Count + alive;
    public int Kills { get; private set; }
    // results of the last run (for the window)
    public int lastCleared = -1, lastKills; public bool lastBest; public int lastGold;
    public bool ShowResults;

    bool over, cleared, exiting;
    float breakT, spawnT, strikeT, flashT, overT;
    int alive;
    readonly List<EnemyKind> queue = new List<EnemyKind>();
    readonly List<(Telegraph t, Vector3 p, float at)> strikes = new List<(Telegraph, Vector3, float)>();
    Light flash;

    GameManager G => GameManager.I;
    Area area;
    Area A => area ?? (area = World.Areas.Find(a => a.id == "arena"));
    public int Best => G.S.Stat("storm_best");
    public bool Unlocked => G.HasFlag("storm_unlocked") || G.HasFlag("boss_Heart");

    public string WhyNot
    {
        get
        {
            if (!Unlocked) return "Destroy the Crystal Heart to unlock the Crystal Storm.";
            if (Active) return "You're already in the storm.";
            if (G.player.dead) return "Wait until you're back on your feet.";
            if (G.raids != null && G.raids.Active) return "Not during a raid! Your camp needs you.";
            if (Enemy.BossFightNear(G.player.transform.position)) return "Finish the boss fight first.";
            return null;
        }
    }

    // ---------------------------------------------------------------------------------------------
    // what gets put aside while you're in there
    class Snap
    {
        public int[] items, carried, gear;
        public int weapon, batTier, bowTier, arrowType, bulletType;
        public float health, bSprint, bDmg, bGather, px, pz;
    }
    Snap story;

    Snap Take()
    {
        var S = G.S;
        return new Snap
        {
            items = (int[])S.items.Clone(), carried = (int[])S.carried.Clone(), gear = (int[])S.gear.Clone(),
            weapon = S.weapon, batTier = S.batTier, bowTier = S.bowTier, arrowType = S.arrowType, bulletType = S.bulletType,
            health = G.player.health, bSprint = S.buffSprint, bDmg = S.buffDmg, bGather = S.buffGather,
            px = G.player.transform.position.x, pz = G.player.transform.position.z,
        };
    }

    void Put(Snap s)
    {
        var S = G.S;
        S.items = (int[])s.items.Clone(); S.carried = (int[])s.carried.Clone(); S.gear = (int[])s.gear.Clone();
        S.weapon = s.weapon; S.batTier = s.batTier; S.bowTier = s.bowTier; S.arrowType = s.arrowType; S.bulletType = s.bulletType;
        S.buffSprint = s.bSprint; S.buffDmg = s.bDmg; S.buffGather = s.bGather;
    }

    // saving while in the arena: the file gets the story as it was when you went in
    public void WithStory(Action a)
    {
        if (!Active || story == null) { a(); return; }
        var kit = Take();
        Put(story);
        var S = G.S;
        float hp = S.health, x = S.px, z = S.pz;
        S.health = story.health; S.px = story.px; S.pz = story.pz;
        try { a(); }
        finally { Put(kit); S.health = hp; S.px = x; S.pz = z; }
    }

    // ---------------------------------------------------------------------------------------------
    public void Begin(int kit)
    {
        var why = WhyNot;
        if (why != null) { G.Toast(why); return; }
        G.SetFlag("storm_unlocked");
        G.Save(); // the story, safe on disk
        story = Take();
        Kit = Mathf.Clamp(kit, 0, 2);
        G.hud.win = HUD.Win.None;
        ShowResults = false;
        G.hud.FadeThrough(() =>
        {
            Active = true; over = false; cleared = true; exiting = false;
            Wave = 0; Kills = 0; breakT = 5f; queue.Clear(); strikes.Clear();
            GiveKit();
            G.player.Heal(999);
            G.player.Teleport(A.inside);
            G.Toast($"The Crystal Storm! Kit: {KitNames[Kit]}. First wave in 5 seconds...");
        });
    }

    void GiveKit()
    {
        var S = G.S;
        S.items = new int[Data.ItemCount];
        S.carried = new int[Data.ResCount];
        S.gear = new int[3];
        S.buffSprint = S.buffDmg = S.buffGather = 0;
        S.arrowType = S.bulletType = 0;
        void Give(Item i, int n = 1) => S.items[(int)i] += n;
        void Wear(params Item[] g) { foreach (var it in g) { Give(it); var d = Data.GearOf(it); if (d != null) S.gear[d.slot] = (int)it; } }
        switch (Kit)
        {
            case 0:
                Give(Item.Bat); S.batTier = Data.BatTiers.Length - 1; S.weapon = (int)Item.Bat;
                Wear(Item.IronHelmet, Item.IronChestplate, Item.IronBoots);
                Give(Item.CookedMeat, 8); Give(Item.Medkit, 3); Give(Item.MeatSkewer, 2);
                break;
            case 1:
                Give(Item.Bow); S.bowTier = Data.BowTiers.Length - 1; S.weapon = (int)Item.Bow;
                Give(Item.Bat); S.batTier = 1;
                Give(Item.Arrow, 150); Give(Item.FireArrow, 40); Give(Item.PoisonArrow, 40); Give(Item.Scope); Give(Item.Grip);
                Wear(Item.LeatherCap, Item.LeatherVest, Item.LeatherBoots);
                Give(Item.CookedMeat, 6); Give(Item.Bandage, 3); Give(Item.Medkit, 2);
                break;
            default:
                Give(Item.Pistol); Give(Item.CrystalRifle); S.weapon = (int)Item.Pistol;
                Give(Item.Bullet, 200); Give(Item.CrystalBullet, 40); Give(Item.CrystalCell, 60); Give(Item.Grip);
                Wear(Item.WoolCap, Item.PaddedJacket, Item.WrappedBoots);
                Give(Item.Stew, 4); Give(Item.Medkit, 2); Give(Item.Tonic, 1);
                break;
        }
    }

    // between waves: a little top-up so long runs stay possible
    void Resupply()
    {
        var S = G.S;
        G.player.Heal(G.player.maxHealth * 0.25f);
        if (Kit == 1) { S.items[(int)Item.Arrow] += 40; S.items[(int)Item.FireArrow] += 6; S.items[(int)Item.PoisonArrow] += 6; }
        if (Kit == 2) { S.items[(int)Item.Bullet] += 50; S.items[(int)Item.CrystalCell] += 12; S.items[(int)Item.CrystalBullet] += 6; }
        if (Wave % 2 == 0) S.items[(int)(Kit == 2 ? Item.Stew : Item.CookedMeat)] += 1;
        if (Wave % 5 == 0) S.items[(int)Item.Medkit] += 1;
    }

    // the player went down, or chose to leave
    public void PlayerDown() { if (Running) Finish(); }
    public void Leave()
    {
        if (!Active || exiting) return;
        if (!over) Finish();
        Exit();
    }

    void Finish()
    {
        over = true;
        overT = 2.5f;
        int clearedWaves = Mathf.Max(0, cleared ? Wave : Wave - 1);
        lastCleared = clearedWaves; lastKills = Kills; lastGold = 0;
        lastBest = clearedWaves > Best;
        if (lastBest) G.S.Set(G.S.stats, "storm_best", clearedWaves);
        G.S.AddStat("storm_runs");
        foreach (var m in Milestones)
            if (clearedWaves >= m && !G.HasFlag("storm_w" + m)) { G.SetFlag("storm_w" + m); G.S.coins += MilestoneGold(m); lastGold += MilestoneGold(m); }
        foreach (var e in Enemy.All.ToArray()) if (A.Contains(e.transform.position)) e.hunt = false;
        foreach (var s in strikes) if (s.t != null) Destroy(s.t.gameObject);
        strikes.Clear();
        queue.Clear();
    }

    void Exit()
    {
        exiting = true;
        foreach (var e in Enemy.All.ToArray()) if (A.Contains(e.transform.position)) Destroy(e.gameObject);
        if (Enemy.ActiveBoss != null && A.Contains(Enemy.ActiveBoss.transform.position)) Enemy.ActiveBoss = null;
        G.hud.FadeThrough(() =>
        {
            var s = story;
            Put(s);
            Active = false; exiting = false; story = null;
            G.player.Revive(s.health > 1 ? s.health : G.player.maxHealth);
            G.player.Teleport(new Vector3(s.px, 0, s.pz));
            ShowResults = true;
            G.hud.Open(HUD.Win.Storm);
            G.Save();
        });
    }

    // ---------------------------------------------------------------------------------------------
    public void OnKill(Enemy e) { Kills++; }

    void Update()
    {
        if (!Active) return;
        float dt = Time.deltaTime;
        Storm(dt);
        if (exiting) return;
        if (over)
        {
            if (G.Blocked) return;
            overT -= dt;
            if (overT <= 0) Exit();
            return;
        }
        if (G.Blocked) return;

        alive = 0;
        var c = World.ArenaCenter;
        foreach (var e in Enemy.All)
            if (A.Contains(e.transform.position))
            {
                alive++; e.hunt = true;
                // the arena is round but the area is a square: keep everything inside the ring of pillars
                var d = e.transform.position - c; d.y = 0;
                if (d.magnitude > World.ArenaR - 1f) e.transform.position = c + d.normalized * (World.ArenaR - 1f);
            }

        if (queue.Count == 0 && alive == 0)
        {
            if (!cleared)
            {
                cleared = true;
                breakT = 7f;
                Resupply();
                G.Toast($"Wave {Wave} cleared! Next wave in 7 seconds. (+25% health, supplies)");
                Sfx.Play(Sfx.Quest, 0.6f);
                if (Wave > Best) G.hud.ToastOnce("New best!");
            }
            breakT -= dt;
            if (breakT <= 0) StartWave(Wave + 1);
            return;
        }

        // drop the next one in through a rift, a few at a time
        spawnT -= dt;
        if (queue.Count > 0 && spawnT <= 0 && alive < 14)
        {
            spawnT = Mathf.Max(0.25f, 0.7f - Wave * 0.02f);
            SpawnOne(queue[0]);
            queue.RemoveAt(0);
        }

        // later waves: crystal shards come down out of the storm. step out of the circles!
        if (Wave >= 4)
        {
            strikeT -= dt;
            if (strikeT <= 0)
            {
                strikeT = Mathf.Max(2.2f, 6.5f - Wave * 0.18f);
                var pp = G.player.transform.position + new Vector3(UnityEngine.Random.Range(-2.5f, 2.5f), 0, UnityEngine.Random.Range(-2.5f, 2.5f));
                strikes.Add((Telegraph.Circle(pp, 2.2f, 1.1f), pp, Time.time + 1.1f));
            }
        }
        for (int i = strikes.Count - 1; i >= 0; i--)
        {
            if (Time.time < strikes[i].at) continue;
            var s = strikes[i];
            strikes.RemoveAt(i);
            if (s.t != null) Destroy(s.t.gameObject);
            Fx.Burst(s.p + Vector3.up * 0.4f, Models.Crystal, 18, 5f);
            Sfx.Play(Sfx.Thunder, 0.35f);
            flashT = 0.15f;
            Vector3 d = G.player.transform.position - s.p; d.y = 0;
            if (d.magnitude < 2.2f) G.player.Damage(10f + Wave * 0.8f);
        }
    }

    void StartWave(int n)
    {
        Wave = n;
        cleared = false;
        queue.Clear();
        var pool = new List<EnemyKind> { EnemyKind.Wolf, EnemyKind.Boar };
        if (n >= 3) pool.Add(EnemyKind.Raider);
        if (n >= 4) { pool.Add(EnemyKind.Mutant); pool.Add(EnemyKind.RaiderArcher); }
        if (n >= 6) { pool.Add(EnemyKind.FrostWolf); pool.Add(EnemyKind.Crawler); pool.Add(EnemyKind.Crawler); pool.Add(EnemyKind.Bomber); }
        if (n >= 8) { pool.Add(EnemyKind.MutantBoar); pool.Add(EnemyKind.SeaMutant); pool.Remove(EnemyKind.Wolf); }
        if (n >= 11) { pool.Add(EnemyKind.RaiderBrute); pool.Remove(EnemyKind.Boar); }
        int count = Mathf.Min(26, 3 + n + n / 3);
        bool bossWave = n % 5 == 0;
        if (bossWave)
        {
            var bosses = new[] { EnemyKind.AlphaWolf, EnemyKind.RaiderBoss, EnemyKind.CrystalBrute, EnemyKind.FrostStalker, EnemyKind.TideWarden, EnemyKind.DrownedSentinel };
            queue.Add(bosses[(n / 5 - 1) % bosses.Length]);
            count /= 2;
        }
        var r = new System.Random(n * 131 + G.S.Stat("storm_runs"));
        for (int i = 0; i < count; i++) queue.Add(pool[r.Next(pool.Count)]);
        spawnT = 0.5f;
        Sfx.Play(Sfx.Horn, 0.7f);
        G.Toast(bossWave ? $"Wave {n}: something big is coming through!" : $"Wave {n}!");
    }

    void SpawnOne(EnemyKind k)
    {
        var portal = World.ArenaPortals[UnityEngine.Random.Range(0, 4)];
        var p = A.Clamp(portal + new Vector3(UnityEngine.Random.Range(-1.2f, 1.2f), 0, UnityEngine.Random.Range(-1.2f, 1.2f)), 2f);
        Enemy.NoScale = true;
        Enemy e;
        try { e = Enemy.Spawn(k, p, 0, false); }
        finally { Enemy.NoScale = false; }
        e.hunt = true;
        float hpM = e.boss ? 0.55f + 0.05f * Wave : 1f + 0.09f * (Wave - 1);
        e.hp = e.maxHp = e.maxHp * hpM;
        e.dmg *= 1f + 0.04f * (Wave - 1);
        Fx.Burst(p + Vector3.up * 0.8f, Art.Hex("#C77DFF"), 12, 4f);
    }

    // the sky: purple, flickering, thunder now and then
    void Storm(float dt)
    {
        if (flash == null)
        {
            flash = Art.PointLight(G.world.Root, World.ArenaCenter + new Vector3(0, 18f, 0), Art.Hex("#E6B3FF"), 70f, 0f);
        }
        flashT -= dt;
        if (UnityEngine.Random.value < dt * 0.12f) { flashT = 0.25f; Sfx.Play(Sfx.Thunder, 0.45f); }
        flash.intensity = flashT > 0 ? 3.5f * Mathf.Clamp01(flashT / 0.25f) : 0f;
    }
}
