using UnityEngine;

// every third night (once the forest is open) crystal-crazed mutants attack the camp.
// they walk to the campfire and steal from the stash unless you, your walls, turrets and guard bots stop them.
public class Raids : MonoBehaviour
{
    public bool Active { get; private set; }
    public int Remaining => toSpawn + Alive;
    int toSpawn, wavesLeft, stolen, killedAtStart;
    float waveT;
    bool warned, wasNight, toldAway;

    GameManager G => GameManager.I;

    public bool Unlocked => G.S.quest >= 11;
    public bool RaidTonight => Unlocked && (G.S.nights + 1) % 3 == 0;
    public int NightsUntil => Unlocked ? (3 - (G.S.nights + 1) % 3) % 3 : -1;

    int Alive
    {
        get { int n = 0; foreach (var e in Enemy.All) if (e.raid) n++; return n; }
    }

    void Start() { wasNight = G.dayNight.IsNight; }

    void Update()
    {
        if (G.Blocked) return;
        bool night = G.dayNight.IsNight;
        float T = G.S.time;

        if (!night && T > 0.68f && T < 0.78f && !warned && RaidTonight)
        {
            warned = true;
            G.Toast("The crystals are humming... raiders will attack camp tonight!");
            G.Toast("Tip: build walls, spike traps and turrets (Build menu).");
            Sfx.Play(Sfx.Hurt, 0.5f);
        }
        if (night && !wasNight)
        {
            G.S.nights++;
            if (Unlocked && G.S.nights % 3 == 0) StartRaid();
        }
        if (!night && wasNight)
        {
            warned = false;
            if (Active) EndRaid();
        }
        wasNight = night;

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
        Active = true;
        wavesLeft = 3;
        waveT = 3f;
        stolen = 0;
        toldAway = false;
        killedAtStart = G.S.Stat("kills");
        G.Toast("RAID! Defend the camp!");
        Sfx.Play(Sfx.Hurt, 0.8f);
        G.cam.Shake(0.4f);
    }

    void SpawnWave()
    {
        wavesLeft--;
        waveT = 22f;
        int n = 2 + G.S.zonesUnlocked;
        float baseAngle = Random.Range(0f, 360f);
        for (int i = 0; i < n; i++)
        {
            float a = (baseAngle + Random.Range(-50f, 50f)) * Mathf.Deg2Rad;
            var p = World.BaseCenter + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 27f;
            p = World.ClampToZone(p, 0);
            float r = Random.value;
            EnemyKind k = EnemyKind.Mutant;
            if (r < 0.25f) k = EnemyKind.MutantBoar;
            else if (r < 0.45f && G.S.zonesUnlocked >= 3) k = EnemyKind.Raider;
            else if (r < 0.6f && G.S.zonesUnlocked >= 5) k = EnemyKind.Crawler;
            var e = Enemy.Spawn(k, p, 0, false);
            e.raid = true;
        }
    }

    public void OnSteal() { stolen++; }

    void EndRaid()
    {
        Active = false;
        foreach (var e in Enemy.All.ToArray()) if (e.raid) Destroy(e.gameObject);
        G.S.AddStat("raids");
        if (stolen == 0)
        {
            G.S.coins += 12;
            G.AddStored(Res.Crystal, 3);
            G.S.AddStat("flawless");
            G.Toast("Raid repelled - nothing stolen! +12 gold, +3 crystal");
        }
        else
        {
            G.S.coins += 4;
            G.Toast($"The raid is over. {stolen} raiders got into the stash. +4 gold");
        }
        Sfx.Play(Sfx.Quest, 0.8f);
    }
}
