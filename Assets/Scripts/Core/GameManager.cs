using System;
using System.Collections.Generic;
using UnityEngine;

// boots itself when you press Play in ANY scene, then builds the whole game from code
public class GameManager : MonoBehaviour
{
    public static GameManager I;
    public const string Version = "0.46 (Dec 20 2026)"; // shown in the pause menu + character screen so you can tell which build you're running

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
    public Raids raids;
    public Tasks tasks;
    public Achievements achievements;
    public SideQuests sideQuests;
    public Expeditions expeditions;
    public Climate climate;
    public Farm farm;
    public Factions factions;
    public Music music;
    public Weather weather;
    public Store store;
    public CloudSync cloud;
    public Collections collections;
    public Arena arena;
    public Dog dog;
    public Tutorial tutorial;
    public SupplyDrops drops;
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
        Diagnostics.Hook(); // first, so errors from the start are caught too
        Debug.Log("Survival Craft " + Version);
        Application.targetFrameRate = 60;
        QualitySettings.shadowDistance = 70f;
        Sfx.Init(gameObject);
        Settings.Load();
        S = SaveSystem.Load();
        if (S.stashVer < 1) { FitStash(); S.stashVer = 1; } // v0.36: a save from before the Stash limit keeps room for what it holds
        newGame = !HasFlag("intro");

        dayNight = gameObject.AddComponent<DayNight>();
        factions = gameObject.AddComponent<Factions>(); // before the world: it hands the caravan and envoy over
        world = gameObject.AddComponent<World>();
        try { world.Build(); }
        catch (Exception e) { Debug.LogException(e); } // keep going so one bad prop can't stop the whole game
        try { MapNodes.Build(); } catch (Exception e) { Debug.LogException(e); } // v0.22 world map pins
        try { world.BatchStatic(); }
        catch (Exception e) { Debug.LogWarning("Couldn't merge scenery: " + e.Message); } // v0.20: fewer draw calls on phones
        player = new GameObject("Player").AddComponent<Player>();
        SetupCamera();
        zones = gameObject.AddComponent<ZoneManager>();
        quests = gameObject.AddComponent<QuestManager>();
        spawner = gameObject.AddComponent<Spawner>();
        ads = gameObject.AddComponent<Ads>();
        cutscene = gameObject.AddComponent<Cutscene>();
        hud = gameObject.AddComponent<HUD>();
        mobile = gameObject.AddComponent<MobileControls>();
        raids = gameObject.AddComponent<Raids>();
        tasks = gameObject.AddComponent<Tasks>();
        achievements = gameObject.AddComponent<Achievements>();
        sideQuests = gameObject.AddComponent<SideQuests>();
        expeditions = gameObject.AddComponent<Expeditions>();
        climate = gameObject.AddComponent<Climate>();
        farm = gameObject.AddComponent<Farm>();
        music = gameObject.AddComponent<Music>();
        weather = gameObject.AddComponent<Weather>();
        store = gameObject.AddComponent<Store>();
        cloud = gameObject.AddComponent<CloudSync>();
        collections = gameObject.AddComponent<Collections>();
        arena = gameObject.AddComponent<Arena>();
        tutorial = gameObject.AddComponent<Tutorial>();
        gameObject.AddComponent<Ambience>();
        drops = gameObject.AddComponent<SupplyDrops>();
        gameObject.AddComponent<Diagnostics>();
        dog = new GameObject(Dog.Name).AddComponent<Dog>();
        dog.transform.SetParent(world.Root);
        dog.Place();
        Settings.Apply();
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
        c.nearClipPlane = 1f; // the camera sits ~18m away: a bigger near plane = much better depth precision (no flicker)
        c.allowHDR = false;
        cam = c.gameObject.GetComponent<CameraRig>();
        if (cam == null) cam = c.gameObject.AddComponent<CameraRig>();
        if (c.gameObject.GetComponent<Occlusion>() == null) c.gameObject.AddComponent<Occlusion>();
        cam.target = player.transform;
        cam.Snap();
    }

    void Start()
    {
        tasks.OnLogin();
        GiveOfflineEarnings();
        if (newGame)
        {
            SetFlag("intro");
            cutscene.Intro();
        }
        else if (S.ngLoop > 0 && !HasFlag("ngintro_" + S.ngLoop))
        {
            SetFlag("ngintro_" + S.ngLoop);
            cutscene.Scene("NEW GAME+", $"Loop {S.ngLoop + 1}", new[] {
                "Maple Street again. The cold fire, the empty pack. You remember all of it.",
                "Your hands remember how to build everything you built before.",
                "The wild remembers you too. Everything out there hits harder this time." }, World.CraterCenter);
        }
    }

    void Update()
    {
        UpdateJobs();
        if (S.genFuel > 0 && HasDecor(Data.Generator)) S.genFuel = Mathf.Max(0, S.genFuel - Time.deltaTime);
        saveTimer += Time.unscaledDeltaTime;
        if (saveTimer > 20f) { saveTimer = 0; Save(); }
    }

    void OnApplicationPause(bool paused) { if (paused) Save(); }
    void OnApplicationQuit() { Save(); }

    public void Save()
    {
        if (resetting) return;
        // in the Crystal Storm the arena kit is in your hands: save the story as it was when you went in
        if (arena != null && arena.Active) { arena.WithStory(() => SaveSystem.Save(S)); return; }
        if (player != null)
        {
            S.px = player.transform.position.x;
            S.pz = player.transform.position.z;
            S.health = player.dead ? player.maxHealth : player.health;
        }
        SaveSystem.Save(S);
    }

    // difficulty + New Game+ --------------------------------------------
    public static readonly string[] DifficultyNames = { "Cozy", "Normal", "Hard" };
    public float EnemyHpMult => (1f + 0.4f * S.ngLoop) * new[] { 0.7f, 1f, 1.35f }[Mathf.Clamp(S.difficulty, 0, 2)];
    public float EnemyDmgMult => (1f + 0.25f * S.ngLoop) * new[] { 0.6f, 1f, 1.3f }[Mathf.Clamp(S.difficulty, 0, 2)];
    public float LootMult => 1f + 0.25f * S.ngLoop;
    public bool InArena => arena != null && arena.Active;
    public bool StoryDone => HasFlag("talk_ilse_twin");

    // flags that belong to you rather than to one run through the story
    static readonly string[] KeepFlags = { "ach_", "iap_", "seen_", "storm_", "dog_", "tut_", "customized", "intro", "starter", "goldoutfit", "ngintro_" };

    // start the story over, keeping what you've learned: recipes, collections, Scout, achievements, gold and looks
    public SaveData NewGamePlusSave()
    {
        var o = S;
        var n = SaveData.Fresh();
        n.ngLoop = o.ngLoop + 1;
        n.lastSaveTicks = DateTime.UtcNow.Ticks;
        n.coins = o.coins; n.adFree = o.adFree;
        n.skin = o.skin; n.shirt = o.shirt; n.pants = o.pants; n.hair = o.hair; n.body = o.body;
        n.difficulty = o.difficulty;
        n.collection = new List<string>(o.collection);
        n.dogState = o.dogState > 0 ? 1 : 0;
        n.ngLevels = new List<KV>();
        foreach (var kv in o.ngLevels) n.Set(n.ngLevels, kv.k, kv.v);
        foreach (var id in Data.Buildings.Keys) { int l = BLevel(id); if (l > n.Get(n.ngLevels, id)) n.Set(n.ngLevels, id, l); }
        foreach (var f in o.flags) foreach (var k in KeepFlags) if (f.StartsWith(k)) { n.flags.Add(f); break; }
        foreach (var st in new[] { "storm_best", "dive_best", "ng_runs", "dog" }) if (o.Stat(st) > 0) n.Set(n.stats, st, o.Stat(st));
        n.AddStat("ng_runs");
        n.dailyKey = o.dailyKey; n.weeklyKey = o.weeklyKey; n.lastLogin = o.lastLogin; n.streak = o.streak; n.loginClaimed = o.loginClaimed;
        return n;
    }

    public void StartNewGamePlus()
    {
        if (!StoryDone) return;
        LoadOther(NewGamePlusSave());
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

    // switch to another save slot: save this one, then restart with that one (an empty slot starts a new game)
    public void SwitchSlot(int slot)
    {
        if (slot == SaveSystem.Slot) return;
        if (InArena) arena.Leave();
        Save();
        SaveSystem.Slot = slot;
        resetting = true;
        Destroy(world.Root.gameObject);
        Destroy(player.gameObject);
        new GameObject("Rebooter").AddComponent<GameRebooter>();
        Destroy(gameObject);
    }

    // load a save from a transfer code / the cloud and restart with it
    public void LoadOther(SaveData d)
    {
        resetting = true;
        SaveSystem.WriteRaw(d);
        Destroy(world.Root.gameObject);
        Destroy(player.gameObject);
        new GameObject("Rebooter").AddComponent<GameRebooter>();
        Destroy(gameObject);
    }

    // flags & buildings -------------------------------------------------
    public bool HasFlag(string f) => S.flags.Contains(f);

    // v0.21: vault and supply-drop flags are per period ("vault_x_12", "drop_37"); old ones are never read again.
    // Tidy them once a day so the flag list (checked every frame by doors) stays short.
    int prunedFor = -1;
    public void PruneFlags()
    {
        if (prunedFor == S.nights) return;
        prunedFor = S.nights;
        int period = S.nights / 3;
        S.flags.RemoveAll(f =>
        {
            int us = f.LastIndexOf('_');
            if (us < 0 || !int.TryParse(f.Substring(us + 1), out int n)) return false;
            if (f.StartsWith("drop_") || f.StartsWith("dropg_")) return f.IndexOf('_') == us && n < S.nights - 1;
            if (f.StartsWith("vault_") || f.StartsWith("cvault_")) return n < period - 1;
            return false;
        });
        // loot nobody came back for (Sinkhole runs make new crates every time)
        S.chests.RemoveAll(c => c.items.Count == 0 || c.night < S.nights - 12);
    }
    public void SetFlag(string f) { if (!S.flags.Contains(f)) S.flags.Add(f); }
    public bool Built(string id) => S.built.Contains(id);

    // level 0 = not built. stash + campfire exist from the start
    public int BLevel(string id)
    {
        bool exists = id == "stash" || id == "campfire" || Built(id);
        return exists ? Mathf.Max(1, S.Get(S.levels, id)) : 0;
    }

    public int StationLevel(StationType st) => BLevel(Data.StationBuilding(st));

    public bool CanUpgrade(string id, out int[] cost)
    {
        cost = null;
        if (!Data.Buildings.TryGetValue(id, out var def)) return false;
        int lvl = BLevel(id);
        if (lvl <= 0 || lvl >= def.maxLevel) return false;
        cost = def.upCost[lvl - 1];
        return true;
    }

    public void Upgrade(string id, Vector3 where)
    {
        if (!CanUpgrade(id, out var cost)) return;
        // v0.46 (deep check): upgrading a wrecked building raised its max health past the damage, so it stopped counting as
        // wrecked without a repair (and kept looking like a ruin until the next raid)
        if (Wrecked(id)) { Toast("Repair it first"); return; }
        if (!CanAfford(cost)) { Toast("Need " + Data.CostText(cost)); return; }
        Pay(cost);
        int lvl = BLevel(id) + 1;
        S.Set(S.levels, id, lvl);
        S.AddStat("upgrades");
        Fx.Burst(where + Vector3.up, new Color(1f, 0.85f, 0.4f), 26, 5f);
        cam.Shake(0.25f);
        Sfx.Play(Sfx.Build, 0.8f);
        Toast($"{Data.Buildings[id].title} upgraded to level {lvl}!");
        world.RefreshBuilding(id);
        RefreshRuin(id);
    }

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
            S.AddStat("gather", n);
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
        int n = 0; string full = null;
        for (int i = 0; i < Data.ResCount; i++)
        {
            int put = Mathf.Min(S.carried[i], StashRoom((Res)i)); // v0.36: what doesn't fit stays in your backpack
            if (put < S.carried[i]) full = Data.ResNames[i];
            n += put; S.stored[i] += put; S.carried[i] -= put;
        }
        if (full != null && Time.unscaledTime - stashFullToast > 8f) { stashFullToast = Time.unscaledTime; Toast($"The Stash is full of {full}. Build a Storage Crate for more room."); }
        if (n > 0)
        {
            SetFlag("deposited");
            S.AddStat("deposited", n);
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

    // a lower tier counts as owned once you have a better one in its chain (a Metal Axe "has" a Stone Axe)
    public bool Has(Item i)
    {
        if (S.items[(int)i] > 0) return true;
        var ch = Data.ChainOf(i, out int k);
        if (ch != null) for (int j = k + 1; j < ch.Length; j++) if (S.items[(int)ch[j]] > 0) return true;
        return false;
    }

    // v0.42: any tool or armour piece you get follows the same rule as crafting and loading a save: one per chain.
    // A better one replaces what you had; a worse one than you already own isn't kept. (Loading a save already did
    // this, so before, a Stone Axe taken from a chest next to a Metal Axe vanished on the next load.)
    public void Gain(Item it, int n = 1)
    {
        if (it == Item.None || n <= 0) return;
        S.items[(int)it] += n;
        KeepBest(it);
    }
    public void KeepBest(Item it)
    {
        var ch = Data.ChainOf(it, out int k);
        if (ch == null || S.items[(int)it] <= 0) return;
        for (int j = k + 1; j < ch.Length; j++)
            if (S.items[(int)ch[j]] > 0) { S.items[(int)it] = 0; return; } // you already have better
        UpgradeChain(it);
    }

    // crafting the next tier replaces the one you had (and you keep wearing it if you were)
    public void UpgradeChain(Item it)
    {
        var ch = Data.ChainOf(it, out int k);
        if (ch == null) return;
        for (int j = 0; j < k; j++)
        {
            int id = (int)ch[j];
            if (S.items[id] <= 0) continue;
            S.items[id] = 0;
            for (int sl = 0; sl < S.gear.Length; sl++) if (S.gear[sl] == id) S.gear[sl] = (int)it;
        }
    }

    float stashFullToast = -99f;
    // 400 of each, +300 per Stash level above 1, +300 per Storage Crate (and whatever an old save already had)
    public int StashCap { get { int c = 0; foreach (var d in S.decor) if (d.type == Data.StorageCrate) c++; return Data.StashBase + Data.StashPerCrate * (c + Mathf.Max(0, BLevel("stash") - 1)) + S.stashBonus; } }
    // saves from before the limit: room for everything they hold, plus 300
    public void FitStash()
    {
        int most = 0; foreach (var v in S.stored) most = Mathf.Max(most, v);
        int over = most - StashCap; // with the bonus it has now
        if (over > -Data.StashPerCrate) S.stashBonus += Mathf.CeilToInt((over + Data.StashPerCrate) / (float)Data.StashPerCrate) * Data.StashPerCrate; // only ever grows
    }
    public int StashRoom(Res r) => Mathf.Max(0, StashCap - S.stored[(int)r]);

    public bool HasIngredients(Recipe r)
    {
        if (r.needCount > 0 && S.items[(int)r.needItem] < r.needCount) return false;
        if (r.needCount2 > 0 && S.items[(int)r.needItem2] < r.needCount2) return false;
        return CanAfford(r.cost);
    }

    // New Game+: once a station is rebuilt, everything you'd unlocked on it in an earlier loop is there again
    public bool Unlocked(Recipe r)
    {
        int lvl = StationLevel(r.station);
        return lvl >= r.minLevel || (lvl >= 1 && S.Get(S.ngLevels, Data.StationBuilding(r.station)) >= r.minLevel);
    }
    public int AxeTier => Has(Item.IronAxe) ? 3 : Has(Item.MetalAxe) ? 2 : Has(Item.StoneAxe) ? 1 : 0;
    public int PickTier => Has(Item.IronPickaxe) ? 3 : Has(Item.MetalPickaxe) ? 2 : Has(Item.StonePickaxe) ? 1 : 0;

    // crafting ----------------------------------------------------------
    public CraftJob JobAt(StationType st)
    {
        foreach (var j in S.jobs) if (Data.Recipes[j.recipe].station == st) return j;
        return null;
    }

    // v0.44 playtest ("let me pick how many to craft... like Last Day on Earth"): how many of a recipe you could make right now
    public int MaxCraft(Recipe r, int cap = 99)
    {
        if (r.single) return HasIngredients(r) && !(r.item != Item.None && Has(r.item)) ? 1 : 0;
        int n = cap;
        for (int i = 0; i < Data.ResCount; i++) if (r.cost[i] > 0) n = Mathf.Min(n, Total((Res)i) / r.cost[i]);
        if (r.needCount > 0) n = Mathf.Min(n, S.items[(int)r.needItem] / r.needCount);
        if (r.needCount2 > 0) n = Mathf.Min(n, S.items[(int)r.needItem2] / r.needCount2);
        return Mathf.Max(0, n);
    }

    // pay for all of them up front; a timed recipe then makes them one after another at the station (also while you're away)
    public void Craft(int index, int amount = 1)
    {
        var r = Data.Recipes[index];
        if (r.single && r.item != Item.None && Has(r.item)) { Toast("You already have one"); return; }
        if (!Unlocked(r)) { Toast($"Upgrade this station to level {r.minLevel} first"); return; }
        if (Wrecked(Data.StationBuilding(r.station) ?? "")) { Toast("This station is wrecked. Repair it first (Build menu, B)."); return; }
        if (r.single) amount = 1;
        amount = Mathf.Min(Mathf.Max(1, amount), MaxCraft(r));
        if (amount <= 0 || !HasIngredients(r)) { Toast("Missing ingredients"); return; }
        float time = CraftTime(r);
        if (time > 0 && JobAt(r.station) != null) { Toast("This station is busy"); return; }
        for (int k = 0; k < amount; k++)
        {
            Pay(r.cost);
            if (r.needCount > 0) S.items[(int)r.needItem] -= r.needCount;
            if (r.needCount2 > 0) S.items[(int)r.needItem2] -= r.needCount2;
        }
        if (time > 0)
        {
            S.jobs.Add(new CraftJob { recipe = index, endTicks = DateTime.UtcNow.AddSeconds(time).Ticks, left = amount - 1, each = time });
            Toast(amount > 1 ? $"Crafting {amount} x {r.name}... ({FormatTime(time * amount)})" : $"Crafting {r.name}...");
        }
        else
        {
            for (int k = 0; k < amount; k++) Give(r, k < amount - 1);
            if (amount > 1) Toast($"Crafted {amount} x {r.name}!");
        }
    }

    static string FormatTime(float s) => s >= 60f ? $"{Mathf.FloorToInt(s / 60f)}m {Mathf.CeilToInt(s % 60f)}s" : $"{Mathf.CeilToInt(s)}s";

    public float CraftTime(Recipe r)
    {
        if (r.time <= 0) return 0;
        float t = r.station == StationType.Workbench && StationLevel(StationType.Workbench) >= 3 ? r.time * 0.7f : r.time;
        if (Powered && (r.station == StationType.Workshop || r.station == StationType.Forge)) t *= 0.75f; // power tools
        return t;
    }

    // camp power: a generator with coal in it, or solar panels while the sun's up
    public bool HasDecor(int type) { foreach (var p in Placed.All) if (p.Type == type) return true; return false; }
    public bool Powered => (S.genFuel > 0 && HasDecor(Data.Generator)) || (HasDecor(Data.SolarPanel) && dayNight != null && !dayNight.IsNight);
    public string PowerText => Powered ? (S.genFuel > 0 && HasDecor(Data.Generator) ? $"ON (generator: {Mathf.CeilToInt(S.genFuel / 60f)} min of coal)" : "ON (solar)") : HasDecor(Data.Generator) || HasDecor(Data.SolarPanel) ? "OFF" : "none built";
    public bool FuelGenerator()
    {
        if (Total(Res.Coal) < 3) { Toast("Needs 3 Coal"); return false; }
        if (S.genFuel >= 3600f) { Toast("The generator is full (1 hour)"); return false; }
        Pay(Data.C(coal: 3));
        S.genFuel = Mathf.Min(3600f, S.genFuel + 900f);
        Toast($"Generator running: {Mathf.CeilToInt(S.genFuel / 60f)} min of power");
        Sfx.Play(Sfx.Build, 0.5f);
        return true;
    }

    int CraftCount(Recipe r) => r.station == StationType.Gunsmith && (r.item == Item.Arrow || r.item == Item.Bullet) && StationLevel(StationType.Gunsmith) >= 2 ? Mathf.CeilToInt(r.count * 1.5f) : r.count;

    void Give(Recipe r, bool quiet = false)
    {
        int count = CraftCount(r);
        // v0.44 (random play): a lower tier finishing at one station after a better one came out of another left you with
        // both, and the next load dropped one. The same one-per-chain rule as everything else.
        if (r.item != Item.None) { S.items[(int)r.item] += count; KeepBest(r.item); }
        var gd = r.item != Item.None && S.items[(int)r.item] > 0 ? Data.GearOf(r.item) : null;
        if (gd != null) { var cur = Data.GearOf((Item)S.gear[gd.slot]); if (cur == null || cur.tier < gd.tier) Equip(r.item); }
        S.AddStat("crafted");
        if (r.station == StationType.Campfire) S.AddStat("cooked");
        r.onCraft?.Invoke();
        if (quiet) return;
        Sfx.Play(Sfx.Craft);
        Toast($"Crafted {r.name}!");
    }

    // the whole batch: this one + the rest
    public static float Remaining(CraftJob j) => Mathf.Max(0f, (float)TimeSpan.FromTicks(j.endTicks - DateTime.UtcNow.Ticks).TotalSeconds) + Mathf.Max(0, j.left) * j.each;
    public static float RemainingThis(CraftJob j) => Mathf.Max(0f, (float)TimeSpan.FromTicks(j.endTicks - DateTime.UtcNow.Ticks).TotalSeconds);
    public static int SkipCost(CraftJob j) => Mathf.Max(1, Mathf.CeilToInt(Remaining(j) / 10f));

    public void Skip(CraftJob j)
    {
        int c = SkipCost(j);
        if (S.coins < c) { Toast("Not enough gold coins"); hud.Open(HUD.Win.Shop); return; }
        S.coins -= c;
        j.endTicks = 0; j.each = 0f; // the rest come out right away too
    }

    void UpdateJobs()
    {
        long now = DateTime.UtcNow.Ticks;
        for (int i = S.jobs.Count - 1; i >= 0; i--)
        {
            if (now < S.jobs[i].endTicks) continue;
            var j = S.jobs[i];
            var r = Data.Recipes[j.recipe];
            int made = 0;
            // a batch: one comes out each time its timer runs down (several at once if you were away)
            while (j.left > 0 && now >= j.endTicks)
            {
                Give(r, true); made++;
                j.left--;
                j.endTicks += TimeSpan.FromSeconds(Mathf.Max(0f, j.each)).Ticks;
            }
            if (now < j.endTicks)
            {
                if (made > 0 && world != null) { Sfx.Play(Sfx.Craft, 0.5f); hud?.Popup(world.Spot(Data.StationBuilding(r.station) ?? ""), $"+{CraftCount(r) * made} {r.name}", new Color(1f, 0.85f, 0.45f)); }
                continue;
            }
            S.jobs.RemoveAt(i);
            made++;
            Give(r, made > 1);
            if (made > 1) { Sfx.Play(Sfx.Craft); Toast($"Crafted {r.name} x{made} - the batch is done!"); }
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

    public int HousingSlots => 1 + (Built("house1") ? BLevel("house1") + 1 : 0) + (Built("house2") ? BLevel("house2") + 1 : 0) + Bunks;
    public int Bunks { get { int n = 0; foreach (var p in Placed.All) if (p.Type == Data.BunkBed) n++; return n; } }

    // camp mood (0-100): a shared meal lately, comfy homes, a pretty camp, nothing wrecked.
    // happy workers gather a bit faster, gloomy ones slower. nobody ever leaves.
    public int MoodFood => S.nights - S.fedNight <= 1 ? 30 : 0;
    public int MoodComfort => Mathf.Min(20, 10 * ((Built("house1") ? BLevel("house1") : 0) + (Built("house2") ? BLevel("house2") : 0)));
    public int MoodDecor { get { int n = 0; foreach (var p in Placed.All) if (!Data.IsDefenseOrPower(p.Type)) n++; return Mathf.Min(25, n * 3); } }
    public int MoodSafe { get { foreach (var b in RaidableBuildings) if (Wrecked(b)) return 0; return 15; } }
    public int Mood => 10 + MoodFood + MoodComfort + MoodDecor + MoodSafe;
    public string MoodName => Mood >= 70 ? "Happy" : Mood >= 40 ? "Okay" : "Gloomy";
    public float MoodMult => Mood >= 70 ? 1.15f : Mood >= 40 ? 1f : 0.8f;

    // perks from the survivors who joined from v0.12 on (see Data.Perks)
    public bool HasPerk(string id) { var s = world != null ? world.SurvivorById(id) : null; return s != null && s.Recruited; }
    public float DefenseMult => HasPerk("dana") ? 1.25f : 1f;

    // armor: what's equipped takes a share off every hit (up to 60%), boots make you a bit faster
    public float ArmorReduction { get { float r = 0; foreach (var id in S.gear) { var g = Data.GearOf((Item)id); if (g != null && Has(g.item)) r += g.reduce; } return Mathf.Min(0.6f, r); } }
    public float GearSpeed { get { var g = Data.GearOf((Item)S.gear[2]); return g != null && Has(g.item) ? g.speed : 0f; } }
    public void Equip(Item it)
    {
        // v0.43: a better piece of the same chain counts as having this one, but the one you actually have is the one you
        // put on (wearing a Wool Cap you'd upgraded to a Leather Cap swapped back to leather on the next load)
        var ch = Data.ChainOf(it, out int k);
        if (ch != null) for (int j = ch.Length - 1; j > k; j--) if (S.items[(int)ch[j]] > 0) { it = ch[j]; break; }
        var g = Data.GearOf(it);
        if (g == null || !Has(it)) return;
        S.gear[g.slot] = (int)it;
        Toast($"Wearing the {Data.Name(it)}");
    }
    public void Unequip(int slot) { S.gear[slot] = 0; }
    public float FoodBuffMult => HasPerk("nell") ? 1.5f : 1f;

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
    public float WorkerMult => (1f + 0.25f * (S.workerLevel - 1)) * (Boosted ? 2f : 1f) * (S.fedTime > 0 ? 1.4f : 1f) * MoodMult;
    public float OfflineCapSeconds => 7200f + 3600f * (BLevel("stash") - 1); // 2h, up to 4h with a level 3 stash

    public void Boost(float minutes)
    {
        long start = Math.Max(DateTime.UtcNow.Ticks, S.boostEndTicks);
        S.boostEndTicks = start + TimeSpan.FromMinutes(minutes).Ticks;
        Toast($"Workers boosted x2 for {minutes:0} minutes!");
    }

    public static readonly string[] RobotNames = { "Helper Robot", "Hauler Bot", "Guard Bot" };

    public static readonly int[] MaxRobots = { 3, 1, 3 };
    public int RobotCount(int role)
    {
        int n = 0;
        foreach (var sv in survivors) if (sv.robot && sv.Role == role) n++;
        return n;
    }

    public void AddRobot(int role)
    {
        if (RobotCount(role) >= MaxRobots[role]) { Toast($"You already have {MaxRobots[role]} {RobotNames[role]}{(MaxRobots[role] > 1 ? "s" : "")}"); return; }
        S.robots++;
        string id = "robot" + S.robots;
        var sv = GetSurvivor(id);
        sv.state = 1;
        sv.role = role;
        world.SpawnRobot(id);
        S.AddStat("robots");
        Toast(role == 0 ? "A Helper Robot is ready! Assign it from its menu." : role == 1 ? "Hauler Bot online - it follows you and walks full loads home." : "Guard Bot online - it patrols camp.");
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
            if (sv.special || save.state < 1 || save.assigned < 0 || (sv.robot && save.role != 0) || sv.Away) continue;
            float bonus = HasFlag("bonus_" + sv.id) ? 1.5f : 1f;
            // away = 30% of the live rate (they slack off without you), and the stash only holds so much
            int amt = Mathf.FloorToInt(Data.WorkerRate[save.assigned] / 60f * s * 0.3f * bonus * (1f + 0.25f * (S.workerLevel - 1)) * (sv.robot ? 1.5f : 1f));
            amt = Mathf.Min(amt, 60 + 40 * (BLevel("stash") - 1));
            if (amt <= 0) continue;
            got[save.assigned] += amt;
            any = true;
        }
        if (any) hud.ShowOffline(got, (float)secs);
    }

    // raid damage on camp buildings ----------------------------------------
    public static readonly string[] RaidableBuildings = { "workbench", "house1", "house2", "gunsmith", "workshop", "radio", "lab" };
    public static float BuildingRadius(string id) => id.StartsWith("house") ? 3.2f : id == "lab" ? 3f : id == "workshop" || id == "gunsmith" ? 2.4f : 1.8f;
    public float BuildingMaxHp(string id) => 400f + 150f * (BLevel(id) - 1);
    public float BuildingDamage(string id) => S.Get(S.bdmg, id);
    public bool Wrecked(string id) => Built(id) && BuildingDamage(id) >= BuildingMaxHp(id);

    public void DamageBuilding(string id, float d)
    {
        if (!Built(id) || Wrecked(id)) return;
        int dmg = Mathf.Min(Mathf.CeilToInt(BuildingMaxHp(id)), Mathf.CeilToInt(BuildingDamage(id) + d));
        S.Set(S.bdmg, id, dmg);
        if (!Wrecked(id)) return;
        RefreshRuin(id);
        Toast($"Raiders wrecked your {Data.Buildings[id].title}! Repair it in the Build menu (B) or walk up to it and press E.");
        Sfx.Play(Sfx.Hurt, 0.7f);
        Fx.Burst(world.Spot(id) + Vector3.up * 1.5f, new Color(0.35f, 0.32f, 0.3f), 30, 5f);
        raids.OnStructureLost();
    }

    void RefreshRuin(string id) { foreach (var it in Interactable.All) if (it is RuinBuilding rb && rb.id == id) rb.Refresh(); }

    public int[] RepairCost(string id)
    {
        float f = BuildingDamage(id) / BuildingMaxHp(id);
        return Data.C(wood: Mathf.CeilToInt(20 * f), stone: Mathf.CeilToInt(14 * f), scrap: Mathf.CeilToInt(10 * f));
    }

    public void Repair(string id)
    {
        var c = RepairCost(id);
        if (!CanAfford(c)) { Toast("Need " + Data.CostText(c)); return; }
        Pay(c);
        S.Set(S.bdmg, id, 0);
        RefreshRuin(id);
        Sfx.Play(Sfx.Build, 0.7f);
        Fx.Burst(world.Spot(id) + Vector3.up, new Color(0.82f, 0.72f, 0.55f), 24, 4f);
        Toast(Data.Buildings[id].title + " repaired!");
    }

    // share a meal with the camp: workers gather 40% faster for a while
    public bool FeedWorkers(Item it)
    {
        int secs = Data.FeedSeconds(it) * (HasPerk("jonah") ? 2 : 1), n = Data.FeedCount(it);
        float cap = HasPerk("jonah") ? 7200f : 3600f;
        if (secs <= 0) return false;
        bool any = false;
        foreach (var sv in survivors) if (sv.IsWorker) any = true;
        if (!any) { Toast("No workers at camp to feed yet"); return false; }
        if (S.items[(int)it] < n) { Toast($"Need {n} {Data.Name(it)}"); return false; }
        if (S.fedTime >= cap) { Toast($"Your workers are stuffed! (max {cap / 3600f:0} hour{(cap > 3600f ? "s" : "")})"); return false; }
        S.items[(int)it] -= n;
        S.fedTime = Mathf.Min(cap, S.fedTime + secs);
        S.fedNight = S.nights; // a shared meal keeps the camp mood up for a day or so
        S.AddStat("fed");
        Sfx.Play(Sfx.Heal, 0.6f);
        Toast($"Workers are well fed: +40% gathering for {Mathf.CeilToInt(S.fedTime / 60f)} min");
        return true;
    }

    // weapon upgrade parts: only drop while you still need them, one at a time
    public bool GivePart(Item part, float chance, Vector3 at)
    {
        if (!Data.PartNeeded(part) || S.items[(int)part] > 0 || UnityEngine.Random.value > chance) return false;
        S.items[(int)part]++;
        bool bat = System.Array.IndexOf(Data.BatParts, part) >= 0;
        Toast($"Found a {Data.Name(part)}! Upgrade your {(bat ? Data.BatTiers[Data.BatTier] : Data.BowTiers[Data.BowTier])} at the {(bat ? "Workbench" : "Gunsmith")}.");
        hud.Popup(at, Data.Name(part), new Color(0.75f, 0.9f, 1f));
        Sfx.Play(Sfx.Quest, 0.6f);
        return true;
    }

    // misc --------------------------------------------------------------
    public void Toast(string msg) { if (hud != null) hud.Toast(msg); }

    public void OnEnemyKilled(EnemyKind k)
    {
        if (InArena) return;
        S.stepKills++;
        S.AddStat("kills");
        S.AddStat("kill_" + k);
        if (k == EnemyKind.Mutant || k == EnemyKind.MutantBoar || k == EnemyKind.Crawler) S.AddStat("mutantKills");
        if (Data.Enemy(k).boss) S.AddStat("bosses");
    }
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
