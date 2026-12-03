using System;
using System.Collections.Generic;
using UnityEngine;

// farming: plant one of a crop on a plot, it ripens over real time (also while the game is closed),
// harvest a few back. Watering (needs a Water Well) or rain makes it grow 50% faster; seasons speed it up or slow it down.
// With Jonah at camp the plots look after themselves.
public class Farm : MonoBehaviour
{
    GameManager G => GameManager.I;
    SaveData S => G.S;
    float tick, tend;
    public const float WaterSeconds = 600f;

    public PlotSave Get(string id)
    {
        foreach (var p in S.plots) if (p.id == id) return p;
        var n = new PlotSave { id = id };
        S.plots.Add(n);
        return n;
    }

    public static bool HasWell() { foreach (var p in Placed.All) if (p.Type == 10) return true; return false; }
    public float SeasonMult => Data.SeasonGrow[G.climate != null ? G.climate.Season : 1];
    public bool Wet(PlotSave p) => p.wet > 0 || (G.climate != null && G.climate.Raining);
    public float RatePerSec(PlotSave p) => p.crop < 0 ? 0 : 1f / (Data.Crops[p.crop].minutes * 60f) * (Wet(p) ? 1.5f : 1f) * SeasonMult;
    public static bool Ripe(PlotSave p) => p.crop >= 0 && p.grow >= 1f;
    public float SecondsLeft(PlotSave p) { float r = RatePerSec(p); return r <= 0 ? 0 : (1f - p.grow) / r; }

    void Start() { ApplyOffline(); }

    // crops kept growing while you were away (at the plain rate, up to 8 hours)
    public void ApplyOffline()
    {
        if (S.lastSaveTicks <= 0) return;
        double secs = TimeSpan.FromTicks(DateTime.UtcNow.Ticks - S.lastSaveTicks).TotalSeconds;
        Grow((float)Math.Min(secs, 8 * 3600), false);
    }

    public void Grow(float secs, bool live)
    {
        if (secs <= 0) return;
        foreach (var p in S.plots)
        {
            if (p.crop < 0 || p.crop >= Data.Crops.Length) continue;
            float rate = live ? RatePerSec(p) : 1f / (Data.Crops[p.crop].minutes * 60f) * SeasonMult;
            p.grow = Mathf.Min(1f, p.grow + rate * secs);
            p.wet = Mathf.Max(0, p.wet - secs);
        }
    }

    void Update()
    {
        if (G == null || S == null || G.Blocked) return;
        tick += Time.deltaTime;
        if (tick >= 0.5f) { Grow(tick, true); tick = 0; }
        tend -= Time.deltaTime;
        if (tend <= 0) { tend = 5f; if (G.HasPerk("jonah")) JonahTends(); }
    }

    // Jonah: picks what's ripe (into your bag), replants the same thing if there's seed stock, waters if there's a well
    void JonahTends()
    {
        var got = new Dictionary<Item, int>();
        foreach (var p in S.plots)
        {
            if (p.crop < 0 || !PlotExists(p.id)) continue;
            int crop = p.crop;
            if (Ripe(p))
            {
                int n = Harvest(p, true);
                var it = Data.Crops[crop].item;
                got[it] = (got.TryGetValue(it, out var k) ? k : 0) + n;
                if (S.items[(int)it] > 0) Plant(p, crop, true);
            }
            if (p.crop >= 0 && p.wet <= 0 && HasWell()) p.wet = WaterSeconds;
        }
        if (got.Count == 0) return;
        var parts = new List<string>();
        foreach (var kv in got) parts.Add($"{kv.Value} {Data.Name(kv.Key)}");
        G.Toast("Jonah brought in the harvest: " + string.Join(", ", parts));
    }

    static bool PlotExists(string id) { foreach (var f in FarmPlot.All) if (f.id == id) return true; return false; }

    public bool Plant(PlotSave p, int crop, bool quiet = false)
    {
        var it = Data.Crops[crop].item;
        if (p.crop >= 0) return false;
        if (S.items[(int)it] <= 0) { if (!quiet) G.Toast($"You need a {Data.Name(it)} to plant"); return false; }
        S.items[(int)it]--;
        p.crop = crop; p.grow = 0;
        S.AddStat("planted");
        if (!quiet) { G.Toast($"Planted {Data.Name(it)}. Ripe in about {Mathf.CeilToInt(SecondsLeft(p) / 60f)} min."); Sfx.Play(Sfx.Build, 0.4f); }
        return true;
    }

    public int Harvest(PlotSave p, bool quiet = false)
    {
        if (!Ripe(p)) return 0;
        var c = Data.Crops[p.crop];
        int n = UnityEngine.Random.Range(c.yMin, c.yMax + 1) + (G.climate != null && G.climate.Season == 1 ? 1 : 0); // summer harvests are bigger
        S.items[(int)c.item] += n;
        S.AddStat("harvested", n);
        p.crop = -1; p.grow = 0;
        if (!quiet) { G.Toast($"Harvested {n} {Data.Name(c.item)}!"); Sfx.Play(Sfx.Quest, 0.5f); }
        return n;
    }

    public bool Water(PlotSave p)
    {
        if (p.crop < 0) return false;
        if (!HasWell()) { G.Toast("Build a Water Well in camp to water your plots (rain waters them too)"); return false; }
        p.wet = WaterSeconds;
        S.AddStat("watered");
        G.Toast("Watered! Grows 50% faster for 10 minutes.");
        Sfx.Play(Sfx.Click, 0.5f);
        return true;
    }
}

// one farm plot in the world (the three at camp, plus any you build)
public class FarmPlot : Interactable
{
    public new static readonly List<FarmPlot> All = new List<FarmPlot>();
    public string id;
    public Renderer soil;
    Transform plants;
    int shownCrop = -2, shownStage = -1;
    bool shownWet;

    public PlotSave P => G.farm.Get(id);
    protected override void OnEnable() { base.OnEnable(); All.Add(this); }
    protected override void OnDisable() { base.OnDisable(); All.Remove(this); }

    public override string Prompt
    {
        get
        {
            var p = P;
            if (p.crop < 0) return "Plant something";
            string name = Data.Name(Data.Crops[p.crop].item);
            if (Farm.Ripe(p)) return $"Harvest {name}";
            string pct = $"{Mathf.FloorToInt(p.grow * 100)}%";
            return G.farm.Wet(p) ? $"{name} growing ({pct})" : $"Water the {name} ({pct})";
        }
    }

    public override void Interact(Player pl)
    {
        var p = P;
        if (p.crop < 0) G.hud.OpenPlant(this);
        else if (Farm.Ripe(p)) G.farm.Harvest(p);
        else if (!G.farm.Wet(p)) G.farm.Water(p);
        else G.Toast($"Ripe in about {Mathf.CeilToInt(G.farm.SecondsLeft(p) / 60f)} min.");
    }

    void Update()
    {
        if (G == null || G.farm == null) return;
        var p = P;
        int stage = p.crop < 0 ? -1 : Farm.Ripe(p) ? 4 : Mathf.Min(3, Mathf.FloorToInt(p.grow * 4));
        bool wet = p.crop >= 0 && G.farm.Wet(p);
        if (stage == shownStage && p.crop == shownCrop && wet == shownWet) return;
        shownStage = stage; shownCrop = p.crop; shownWet = wet;
        if (soil != null) soil.sharedMaterial = Art.Mat(wet ? Art.Hex("#3E2D1F") : Art.Hex("#5E4630"));
        if (plants != null) Destroy(plants.gameObject);
        plants = null;
        if (p.crop >= 0) plants = Models.CropPlants(transform, p.crop, stage);
    }
}
