using System.Linq;
using UnityEngine;

// every fifth night (once the forest is open) something attacks the camp - you're told the evening before, again in
// the morning, and at dusk. The first few are small (v0.36 playtest: raids were too hard and too often at the start).
// each raid has a type (who shows up) and sometimes a twist. raiders go for your stash, your buildings and
// your walls - but if you're close, you're the main target.
public class Raids : MonoBehaviour
{
    public enum Kind { Swarm, WolfPack, Gang, Siege, Storm }
    public static readonly string[] KindNames = { "Mutant swarm", "Crazed wolf pack", "Raider gang", "Siege", "Crystal storm" };
    public static readonly string[] KindTips =
    {
        "lots of mutants - bows and guns work best",
        "fast wolves that go for you first",
        "thieves for your stash, archers and a brute with a sledgehammer",
        "brutes and bombers that smash buildings - walls buy you time",
        "crystal crawlers and bombers pouring out of the dark",
    };
    public static readonly string[] TwistNames = { "", "from two sides", "armored", "frenzied", "extra wave" };

    public bool Active { get; private set; }
    public Kind Type { get; private set; }
    public int Twist { get; private set; }
    public int Remaining => toSpawn + Alive;
    int toSpawn, wavesLeft, waveNo, stolen, lost;
    float waveT, smokeT;
    bool warned, warnedEarly, warnedMorning, wasNight, toldAway;

    GameManager G => GameManager.I;

    public bool Unlocked => G.S.quest >= 11;
    int Every => G.factions != null ? G.factions.RaidEvery : 5; // a truce with the raiders spaces raids out, a feud brings them closer
    public bool RaidTonight => Unlocked && (G.S.nights + 1) % Every == 0;
    public int NightsUntil => Unlocked ? (Every - (G.S.nights + 1) % Every) % Every : -1;
    int Done => G.S.Stat("raids");

    int Alive
    {
        get { int n = 0; foreach (var e in Enemy.All) if (e.raid) n++; return n; }
    }

    void Start() { wasNight = G.dayNight.IsNight; }

    // picked at dusk so the warning can say what's coming
    public void Pick()
    {
        int z = G.S.zonesUnlocked;
        var options = new System.Collections.Generic.List<Kind> { Kind.Swarm };
        if (z >= 2) options.Add(Kind.WolfPack);
        bool truce = G.factions != null && G.factions.Truce; // no raider gangs during a truce
        if (z >= 3 && !truce) { options.Add(Kind.Gang); options.Add(Kind.Gang); }
        if (z >= 3 && Done >= 3 && !truce) options.Add(Kind.Siege);
        if (z >= 4) options.Add(Kind.Storm);
        var k = options[Random.Range(0, options.Count)];
        int twist = Done >= 2 && Random.value < 0.5f ? Random.Range(1, TwistNames.Length) : 0; // no twists on your first two
        G.S.nextRaid = (int)k * 10 + twist;
    }

    public string NextText()
    {
        if (G.S.nextRaid < 0) return "";
        var k = G.S.nextRaid / 10; int t = G.S.nextRaid % 10;
        return KindNames[k] + (t > 0 ? $" ({TwistNames[t]})" : "");
    }

    void Update()
    {
        if (G.Blocked) return;
        bool night = G.dayNight.IsNight;
        float T = G.S.time;

        // the evening before: a heads-up, so there's a whole day to get ready
        if (!night && T > 0.6f && T < 0.78f && !warnedEarly && Unlocked && NightsUntil == 1)
        {
            warnedEarly = true;
            G.Toast("Scouts spotted raiders heading for camp. They'll hit tomorrow night!");
        }
        // the morning of: what's coming
        if (!night && T > 0.22f && T < 0.5f && !warnedMorning && RaidTonight)
        {
            warnedMorning = true;
            if (G.S.nextRaid < 0) Pick();
            G.Toast($"Raid tonight: {NextText()}. You have the day to build defenses.");
        }
        if (!night && T > 0.68f && T < 0.78f && !warned && RaidTonight)
        {
            warned = true;
            if (G.S.nextRaid < 0) Pick();
            G.Toast($"Raid tonight: {NextText()}! {KindTips[G.S.nextRaid / 10]}.");
            G.Toast("Build walls, spike traps and turrets - raiders will attack your buildings too.");
            Sfx.Play(Sfx.Hurt, 0.5f);
        }
        if (night && !wasNight)
        {
            G.S.nights++;
            if (Unlocked && G.S.nights % Every == 0) StartRaid();
        }
        if (!night && wasNight)
        {
            warned = warnedEarly = warnedMorning = false;
            if (Active) EndRaid();
        }
        wasNight = night;

        // wrecked buildings smoke until you fix them
        smokeT -= Time.deltaTime;
        if (smokeT <= 0)
        {
            smokeT = 0.4f;
            foreach (var id in GameManager.RaidableBuildings)
                if (G.Wrecked(id)) Fx.Burst(G.world.Spot(id) + new Vector3(Random.Range(-1f, 1f), 2.2f, Random.Range(-1f, 1f)), new Color(0.3f, 0.28f, 0.27f), 2, 1.2f);
        }

        if (!Active) return;
        waveT -= Time.deltaTime;
        if (wavesLeft > 0 && waveT <= 0) SpawnWave();
        if (!toldAway && G.zones.Current > 0)
        {
            toldAway = true;
            G.Toast("Your camp is under attack! Get back home!");
        }
        if (wavesLeft == 0 && toSpawn == 0 && Alive == 0) EndRaid();
    }

    public void StartRaid()
    {
        if (Active) return;
        if (G.S.nextRaid < 0) Pick();
        Type = (Kind)(G.S.nextRaid / 10);
        Twist = G.S.nextRaid % 10;
        G.S.nextRaid = -1;
        Active = true;
        wavesLeft = (Done < 2 ? 2 : 3) + (Done >= 5 ? 1 : 0) + (Twist == 4 ? 1 : 0); // the first two raids are two waves
        waveNo = 0;
        waveT = 3f;
        stolen = lost = 0;
        toldAway = false;
        G.factions?.OnRaidStart();
        G.Toast($"RAID: {KindNames[(int)Type]}{(Twist > 0 ? " - " + TwistNames[Twist] : "")}! Defend the camp!");
        Sfx.Play(Sfx.Hurt, 0.8f);
        G.cam.Shake(0.4f);
    }

    EnemyKind Roll(int i, int n)
    {
        int z = G.S.zonesUnlocked;
        float r = Random.value;
        switch (Type)
        {
            case Kind.WolfPack:
                if (r < 0.2f) return EnemyKind.MutantBoar;
                return z >= 4 && r < 0.6f ? EnemyKind.FrostWolf : EnemyKind.Wolf;
            case Kind.Gang:
                if (i == 0 && waveNo >= 2) return EnemyKind.RaiderBrute;
                if (r < 0.1f && z >= 4) return EnemyKind.Bomber;
                if (r < 0.42f) return EnemyKind.RaiderArcher;
                return EnemyKind.Raider;
            case Kind.Siege:
                if (r < 0.3f) return EnemyKind.RaiderBrute;
                if (r < 0.6f) return EnemyKind.Bomber;
                if (r < 0.8f) return EnemyKind.RaiderArcher;
                return EnemyKind.Raider;
            case Kind.Storm:
                if (r < 0.4f) return EnemyKind.Crawler;
                if (r < 0.7f) return EnemyKind.Mutant;
                if (r < 0.85f) return EnemyKind.MutantBoar;
                return EnemyKind.Bomber;
            default: // swarm
                if (r < 0.3f) return EnemyKind.MutantBoar;
                if (r < 0.55f && z >= 4) return EnemyKind.Crawler;
                if (r < 0.65f && waveNo >= 3) return EnemyKind.Bomber;
                return EnemyKind.Mutant;
        }
    }

    void SpawnWave()
    {
        wavesLeft--;
        waveNo++;
        waveT = 20f;
        int n = Mathf.Min(13, 2 + G.S.zonesUnlocked + Done / 2);
        if (Type == Kind.Siege) n = Mathf.CeilToInt(n * 0.75f);
        if (Type == Kind.WolfPack || Type == Kind.Storm) n += 2;
        if (Done < 2) n = Mathf.Min(n, 3 + waveNo); // a gentle start: 4 then 5, whatever kind of raid it is
        float baseAngle = Random.Range(0f, 360f);
        float hpMult = (Done == 0 ? 0.75f : Done == 1 ? 0.85f : Mathf.Min(1.5f, 0.9f + 0.05f * Done)) * (Twist == 2 ? 1.4f : 1f);
        for (int i = 0; i < n; i++)
        {
            float side = Twist == 1 && i % 2 == 1 ? 180f : 0f;
            float a = (baseAngle + side + Random.Range(-45f, 45f)) * Mathf.Deg2Rad;
            var p = World.BaseCenter + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 27f;
            p = World.ClampToZone(p, 0);
            var e = Enemy.Spawn(Roll(i, n), p, 0, false);
            e.raid = true;
            e.hp = e.maxHp = e.maxHp * hpMult;
            if (Twist == 3) e.speed *= 1.12f; // frenzied (was 1.25: a frenzied crawler ran as fast as you)
            if (G.climate != null && G.climate.Stormy) { e.hp = e.maxHp = e.maxHp * 1.2f; e.dmg *= 1.15f; } // storms make them bolder
        }
        if (waveNo > 1) G.Toast($"Wave {waveNo} incoming!");
    }

    public void OnSteal() { stolen++; }
    public void OnRecovered() { if (stolen > 0) stolen--; }
    public const float March = 0.75f; // raiders walk to their targets at 3/4 speed (they still run at you)
    public static Target StashTarget() => new Target { stash = true, pos = GameManager.I.world.Spot("stash"), radius = 1.6f };
    public void OnStructureLost() { if (Active) lost++; }

    void EndRaid()
    {
        Active = false;
        G.factions?.OnRaidEnd();
        foreach (var e in Enemy.All.ToArray()) if (e.raid) Destroy(e.gameObject);
        G.S.AddStat("raids");
        int bonus = Type == Kind.Siege || Type == Kind.Storm ? 4 : 0;
        if (stolen == 0 && lost == 0)
        {
            G.S.coins += 12 + bonus;
            G.AddStored(Res.Crystal, 3);
            G.S.AddStat("flawless");
            if (G.HasFlag("boss_Heart")) G.SetFlag("flawless_after_heart");
            G.Toast($"Raid repelled - nothing stolen or broken! +{12 + bonus} gold, +3 crystal");
        }
        else
        {
            G.S.coins += 4;
            string what = (stolen > 0 ? $"{stolen} got into the stash" : "") + (stolen > 0 && lost > 0 ? ", " : "") + (lost > 0 ? $"{lost} things got broken" : "");
            G.Toast($"The raid is over: {what}. +4 gold" + (GameManager.RaidableBuildings.Any(b => G.Wrecked(b)) ? " Repair wrecked buildings in the Build menu (B)." : ""));
        }
        Sfx.Play(Sfx.Quest, 0.8f);
    }

    // who/what a raider goes for -----------------------------------------------------
    public struct Target
    {
        public Placed placed;
        public string building;
        public Vector3 pos;
        public float radius;
        public bool stash;
        public bool Valid => stash || (placed != null && placed.hp > 0) || (building != null && !GameManager.I.Wrecked(building));
    }

    public static Target PickTarget(Enemy e, bool buildingsFirst)
    {
        var G = GameManager.I;
        Vector3 from = e.transform.position;
        var best = new Target();
        float bestScore = buildingsFirst ? 80f : 14f;
        foreach (var p in Placed.All)
        {
            if (p.hp <= 0) continue;
            float s = Vector3.Distance(from, p.Pos) * (buildingsFirst && (p.Type == 5 || p.Type == 7) ? 0.7f : 1f);
            if (s < bestScore) { bestScore = s; best = new Target { placed = p, pos = p.Pos, radius = p.Radius }; }
        }
        foreach (var id in GameManager.RaidableBuildings)
        {
            if (!G.Built(id) || G.Wrecked(id)) continue;
            var sp = G.world.Spot(id);
            float s = Vector3.Distance(from, sp) * (buildingsFirst ? 0.6f : 1f);
            if (s < bestScore) { bestScore = s; best = new Target { building = id, pos = sp, radius = GameManager.BuildingRadius(id) }; }
        }
        if (best.placed == null && best.building == null) best = StashTarget();
        return best;
    }

    public static void Hit(Target t, float dmg)
    {
        if (t.placed != null) t.placed.Damage(dmg);
        else if (t.building != null) GameManager.I.DamageBuilding(t.building, dmg);
    }
}
