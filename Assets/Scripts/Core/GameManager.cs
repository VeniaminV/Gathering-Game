using System;
using System.Collections.Generic;
using UnityEngine;

// boots itself when you press Play in ANY scene, then builds the whole game from code
public class GameManager : MonoBehaviour
{
    public static GameManager I;

    public SaveData S;
    public Player player;
    public CameraRig cam;
    public HUD hud;
    public DayNight dayNight;
    public QuestManager quests;
    public ZoneManager zones;
    public Ads ads;
    public Spawner spawner;
    public World world;
    public Cutscene cutscene;
    public MobileControls mobile;
    public readonly List<Survivor> survivors = new List<Survivor>();

    float saveTimer;
    bool newGame;

    public bool Blocked => (hud != null && hud.Modal) || (cutscene != null && cutscene.Playing);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (I == null) new GameObject("Game").AddComponent<GameManager>();
    }

    void Awake()
    {
        I = this;
        Application.targetFrameRate = 60;
        QualitySettings.shadowDistance = 70f;
        Sfx.Init(gameObject);
        S = SaveSystem.Load();
        newGame = !HasFlag("intro");

        dayNight = gameObject.AddComponent<DayNight>();
        world = gameObject.AddComponent<World>();
        try { world.Build(); }
        catch (Exception e) { Debug.LogException(e); } // keep going so one bad prop can't stop the whole game
        player = new GameObject("Player").AddComponent<Player>();
        SetupCamera();
        zones = gameObject.AddComponent<ZoneManager>();
        quests = gameObject.AddComponent<QuestManager>();
        spawner = gameObject.AddComponent<Spawner>();
        ads = gameObject.AddComponent<Ads>();
        cutscene = gameObject.AddComponent<Cutscene>();
        hud = gameObject.AddComponent<HUD>();
        mobile = gameObject.AddComponent<MobileControls>();
    }

    void SetupCamera()
    {
        var c = Camera.main;
        if (c == null)
        {
            c = new GameObject("Main Camera").AddComponent<Camera>();
            c.tag = "MainCamera";
            c.gameObject.AddComponent<AudioListener>();
        }
        c.clearFlags = CameraClearFlags.SolidColor;
        c.fieldOfView = 45f;
        c.farClipPlane = 250f;
        cam = c.gameObject.GetComponent<CameraRig>();
        if (cam == null) cam = c.gameObject.AddComponent<CameraRig>();
        cam.target = player.transform;
        cam.Snap();
    }

    void Start()
    {
        GiveOfflineEarnings();
        if (newGame)
        {
            SetFlag("intro");
            cutscene.Intro();
        }
    }

    void Update()
    {
        UpdateJobs();
        saveTimer += Time.unscaledDeltaTime;
        if (saveTimer > 20f) { saveTimer = 0; Save(); }
    }

    void OnApplicationPause(bool paused) { if (paused) Save(); }
    void OnApplicationQuit() { Save(); }

    public void Save()
    {
        if (resetting) return;
        if (player != null)
        {
            S.px = player.transform.position.x;
            S.pz = player.transform.position.z;
            S.health = player.dead ? player.maxHealth : player.health;
        }
        SaveSystem.Save(S);
    }

    public static bool resetting;

    // wipe the save and rebuild everything from scratch (no scene reload needed)
    public void NewGame()
    {
        resetting = true;
        SaveSystem.Delete();
        Destroy(world.Root.gameObject);
        Destroy(player.gameObject);
        new GameObject("Rebooter").AddComponent<GameRebooter>();
        Destroy(gameObject);
    }

    // flags & buildings -------------------------------------------------
    public bool HasFlag(string f) => S.flags.Contains(f);
    public void SetFlag(string f) { if (!S.flags.Contains(f)) S.flags.Add(f); }
    public bool Built(string id) => S.built.Contains(id);

    // resources ---------------------------------------------------------
    public int Total(Res r) => S.stored[(int)r] + S.carried[(int)r];

    public int CarriedCount
    {
        get { int n = 0; foreach (var c in S.carried) n += c; return n; }
    }

    public bool BagFull => CarriedCount >= S.backpackCap;

    public bool AddCarried(Res r, int n, bool countAsGathered = true)
    {
        int room = S.backpackCap - CarriedCount;
        if (room <= 0) return false;
        n = Mathf.Min(n, room);
        S.carried[(int)r] += n;
        Discover(r);
        if (countAsGathered)
        {
            S.gathered[(int)r] += n;
            int before = Level(r);
            S.xp[(int)r] += n;
            if (Level(r) > before) Toast($"{Data.ResNames[(int)r]} skill is now level {Level(r)}!");
        }
        return true;
    }

    public void AddStored(Res r, int n)
    {
        S.stored[(int)r] += n;
        Discover(r);
    }

    void Discover(Res r)
    {
        if (S.discovered[(int)r]) return;
        S.discovered[(int)r] = true;
        Toast($"New resource discovered: {Data.ResNames[(int)r]}");
        Sfx.Play(Sfx.Quest, 0.5f);
    }

    public void DepositAll()
    {
        int n = 0;
        for (int i = 0; i < Data.ResCount; i++) { n += S.carried[i]; S.stored[i] += S.carried[i]; S.carried[i] = 0; }
        if (n > 0)
        {
            SetFlag("deposited");
            Sfx.Play(Sfx.Coin, 0.5f);
            Toast($"Dropped off {n} resources at the Stash");
        }
    }

    public int Level(Res r) => 1 + Mathf.FloorToInt(Mathf.Sqrt(S.xp[(int)r] / 8f));

    public bool CanAfford(int[] cost)
    {
        for (int i = 0; i < Data.ResCount; i++) if (Total((Res)i) < cost[i]) return false;
        return true;
    }

    public void Pay(int[] cost)
    {
        for (int i = 0; i < Data.ResCount; i++)
        {
            int need = cost[i];
            int fromStore = Mathf.Min(need, S.stored[i]);
            S.stored[i] -= fromStore;
            S.carried[i] -= need - fromStore;
        }
    }

    public bool Has(Item i) => S.items[(int)i] > 0;
    public int AxeTier => Has(Item.MetalAxe) ? 2 : Has(Item.StoneAxe) ? 1 : 0;
    public int PickTier => Has(Item.MetalPickaxe) ? 2 : Has(Item.StonePickaxe) ? 1 : 0;

    // crafting ----------------------------------------------------------
    public CraftJob JobAt(StationType st)
    {
        foreach (var j in S.jobs) if (Data.Recipes[j.recipe].station == st) return j;
        return null;
    }

    public void Craft(int index)
    {
        var r = Data.Recipes[index];
        if (r.single && r.item != Item.None && Has(r.item)) { Toast("You already have one"); return; }
        if (!CanAfford(r.cost)) { Toast("Need " + Data.CostText(r.cost)); return; }
        if (r.time > 0)
        {
            if (JobAt(r.station) != null) { Toast("This station is busy"); return; }
            Pay(r.cost);
            S.jobs.Add(new CraftJob { recipe = index, endTicks = DateTime.UtcNow.AddSeconds(r.time).Ticks });
            Toast($"Crafting {r.name}...");
        }
        else
        {
            Pay(r.cost);
            Give(r);
        }
    }

    void Give(Recipe r)
    {
        if (r.item != Item.None) S.items[(int)r.item] += r.count;
        r.onCraft?.Invoke();
        Sfx.Play(Sfx.Craft);
        Toast($"Crafted {r.name}!");
    }

    public static float Remaining(CraftJob j) => Mathf.Max(0f, (float)TimeSpan.FromTicks(j.endTicks - DateTime.UtcNow.Ticks).TotalSeconds);
    public static int SkipCost(CraftJob j) => Mathf.Max(1, Mathf.CeilToInt(Remaining(j) / 10f));

    public void Skip(CraftJob j)
    {
        int c = SkipCost(j);
        if (S.coins < c) { Toast("Not enough gold coins"); hud.Open(HUD.Win.Shop); return; }
        S.coins -= c;
        j.endTicks = 0;
    }

    void UpdateJobs()
    {
        long now = DateTime.UtcNow.Ticks;
        for (int i = S.jobs.Count - 1; i >= 0; i--)
        {
            if (now < S.jobs[i].endTicks) continue;
            var j = S.jobs[i];
            S.jobs.RemoveAt(i);
            Give(Data.Recipes[j.recipe]);
        }
    }

    // survivors / workers -----------------------------------------------
    public SurvivorSave GetSurvivor(string id)
    {
        foreach (var s in S.survivors) if (s.id == id) return s;
        var n = new SurvivorSave { id = id };
        S.survivors.Add(n);
        return n;
    }

    public int HousingSlots => 1 + (Built("house1") ? 2 : 0) + (Built("house2") ? 2 : 0);

    public int UsedHousing
    {
        get
        {
            int n = 0;
            foreach (var s in survivors) if (!s.special && !s.robot && s.Save.state >= 1) n++;
            return n;
        }
    }

    public bool Boosted => DateTime.UtcNow.Ticks < S.boostEndTicks;
    public float WorkerMult => (1f + 0.5f * (S.workerLevel - 1)) * (Boosted ? 2f : 1f);
    public float OfflineCapSeconds => 3600f * (1 + S.workerLevel);

    public void Boost(float minutes)
    {
        long start = Math.Max(DateTime.UtcNow.Ticks, S.boostEndTicks);
        S.boostEndTicks = start + TimeSpan.FromMinutes(minutes).Ticks;
        Toast($"Workers boosted x2 for {minutes:0} minutes!");
    }

    public void AddRobot()
    {
        S.robots++;
        string id = "robot" + S.robots;
        GetSurvivor(id).state = 1;
        world.SpawnRobot(id);
        Toast("A Helper Robot is ready! Assign it from its menu.");
    }

    void GiveOfflineEarnings()
    {
        if (S.lastSaveTicks <= 0) return;
        double secs = TimeSpan.FromTicks(DateTime.UtcNow.Ticks - S.lastSaveTicks).TotalSeconds;
        if (secs < 60) return;
        float s = Mathf.Min((float)secs, OfflineCapSeconds);
        var got = new int[Data.ResCount];
        bool any = false;
        foreach (var sv in survivors)
        {
            var save = sv.Save;
            if (sv.special || save.state < 1 || save.assigned < 0) continue;
            int amt = Mathf.FloorToInt(Data.WorkerRate[save.assigned] / 60f * s * 0.5f * (1f + 0.5f * (S.workerLevel - 1)));
            if (amt <= 0) continue;
            got[save.assigned] += amt;
            any = true;
        }
        if (any) hud.ShowOffline(got, (float)secs);
    }

    // misc --------------------------------------------------------------
    public void Toast(string msg) { if (hud != null) hud.Toast(msg); }

    public void OnEnemyKilled(EnemyKind k) { S.stepKills++; }
}

// used by New Game: waits a frame for the old stuff to be destroyed, then boots a fresh game
public class GameRebooter : MonoBehaviour
{
    int frames;
    void Update()
    {
        if (++frames < 2) return;
        GameManager.resetting = false;
        new GameObject("Game").AddComponent<GameManager>();
        Destroy(gameObject);
    }
}
