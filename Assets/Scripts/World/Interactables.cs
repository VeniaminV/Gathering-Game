using System;
using System.Collections.Generic;
using UnityEngine;

public abstract class Interactable : MonoBehaviour
{
    public static readonly List<Interactable> All = new List<Interactable>();
    public float range = 2.6f;

    protected GameManager G => GameManager.I;

    protected virtual void OnEnable() { All.Add(this); }
    protected virtual void OnDisable() { All.Remove(this); }

    public abstract string Prompt { get; }
    public virtual bool Available => true;
    public abstract void Interact(Player p);
}

public class Stash : Interactable
{
    public override string Prompt => "Drop off resources";
    public override void Interact(Player p) { G.DepositAll(); }

    void Update()
    {
        // walking up to the stash with stuff auto-deposits, less tapping on mobile
        var p = G.player;
        if (p == null || G.CarriedCount == 0) return;
        Vector3 d = p.transform.position - transform.position; d.y = 0;
        if (d.magnitude < 2.2f) G.DepositAll();
    }
}

public class RuinBuilding : Interactable
{
    public string id, title;
    public int[] cost;
    public bool hasStation;
    public StationType station;
    public string needsSurvivor;
    public Func<bool> canBuild;
    public string lockedReason;
    public Action onBuilt;
    public GameObject ruinVis, builtVis;

    public bool IsBuilt => G.Built(id);
    public override bool Available => !IsBuilt || hasStation;

    public override string Prompt
    {
        get
        {
            if (IsBuilt) return "Use " + title;
            if (canBuild != null && !canBuild()) return $"{title} (ruined) - {lockedReason}";
            return $"Rebuild {title}: {Data.CostText(cost)}";
        }
    }

    public override void Interact(Player p)
    {
        if (IsBuilt)
        {
            if (!hasStation) return;
            if (!string.IsNullOrEmpty(needsSurvivor))
            {
                var s = G.world.SurvivorById(needsSurvivor);
                if (s == null || s.Save.state < 2) { G.Toast($"Nobody's running the {title} yet"); return; }
                G.hud.OpenSurvivor(s);
                return;
            }
            G.hud.OpenCraft(station, title);
            return;
        }
        if (canBuild != null && !canBuild()) { G.Toast(lockedReason); return; }
        if (!G.CanAfford(cost)) { G.Toast("Need " + Data.CostText(cost)); return; }
        G.Pay(cost);
        G.S.built.Add(id);
        Refresh();
        G.cam.Shake(0.25f);
        Fx.Burst(transform.position + Vector3.up * 0.5f, new Color(0.82f, 0.72f, 0.55f), 30, 5f);
        Sfx.Play(Sfx.Build, 0.7f);
        G.Toast($"{title} rebuilt!");
        onBuilt?.Invoke();
    }

    public void Refresh()
    {
        ruinVis.SetActive(!IsBuilt);
        builtVis.SetActive(IsBuilt);
    }
}

public class NotePickup : Interactable
{
    public string id, title;
    [TextArea] public string body;
    public override string Prompt => G.HasFlag(id) ? $"Read again: {title}" : $"Read: {title}";

    public override void Interact(Player p)
    {
        bool first = !G.HasFlag(id);
        G.SetFlag(id);
        G.hud.OpenNote(title, body);
        if (first) G.Toast("Note added to your journal");
    }

    void Update()
    {
        transform.GetChild(0).localPosition = new Vector3(0, 0.6f + Mathf.Sin(Time.time * 2f) * 0.1f, 0);
        transform.GetChild(0).Rotate(0, 60 * Time.deltaTime, 0, Space.World);
    }
}

public class LootCrate : Interactable
{
    public Transform lid;
    float readyAt;
    public override bool Available => Time.time >= readyAt;
    public override string Prompt => "Search supply crate";

    public override void Interact(Player p)
    {
        readyAt = Time.time + 150f;
        var rng = UnityEngine.Random.value;
        string got;
        if (rng < 0.4f) { int n = UnityEngine.Random.Range(1, 3); G.S.items[(int)Item.CannedFood] += n; got = $"{n} Canned Food"; }
        else if (rng < 0.65f) { G.S.items[(int)Item.Bandage] += 1; got = "a Bandage"; }
        else if (rng < 0.8f && G.Has(Item.Bow)) { G.S.items[(int)Item.Arrow] += 5; got = "5 Arrows"; }
        else if (rng < 0.9f && G.Has(Item.Pistol)) { G.S.items[(int)Item.Bullet] += 5; got = "5 Bullets"; }
        else { int n = UnityEngine.Random.Range(3, 7); G.AddCarried(Res.Scrap, n, false); got = $"{n} Scrap"; }
        G.Toast("Found " + got + "!");
        Sfx.Play(Sfx.Coin);
        if (lid != null) lid.localEulerAngles = new Vector3(-60, 0, 0);
    }

    void Update()
    {
        if (lid != null && Available) lid.localEulerAngles = Vector3.zero;
    }
}

public class LootBag : Interactable
{
    public int[] res = new int[Data.ResCount];
    public int arrows, bullets;
    public override string Prompt => "Pick up your dropped loot";

    public override void Interact(Player p)
    {
        G.S.items[(int)Item.Arrow] += arrows;
        G.S.items[(int)Item.Bullet] += bullets;
        arrows = bullets = 0;
        bool left = false;
        for (int i = 0; i < Data.ResCount; i++)
        {
            int room = G.S.backpackCap - G.CarriedCount;
            int take = Mathf.Min(room, res[i]);
            G.S.carried[i] += take;
            res[i] -= take;
            if (res[i] > 0) left = true;
        }
        if (left) G.Toast("Backpack full - some loot is still in the bag");
        else { G.Toast("Got your stuff back!"); Destroy(gameObject); }
    }

    void Update()
    {
        transform.GetChild(0).localPosition = new Vector3(0, 0.4f + Mathf.Sin(Time.time * 3f) * 0.1f, 0);
    }
}

public class ZoneGate : Interactable
{
    public int index;           // gate into zone `index`
    public int requiredQuest;   // quest step that has to be reached
    public string blockedText, openText;
    public GameObject blocker;

    public bool Open => G.S.zonesUnlocked > index;
    public override bool Available => !Open;
    public override string Prompt => G.S.quest >= requiredQuest ? openText : blockedText;

    public override void Interact(Player p)
    {
        if (G.S.quest < requiredQuest) { G.Toast(blockedText); return; }
        G.S.zonesUnlocked = Mathf.Max(G.S.zonesUnlocked, index + 1);
        Refresh();
        G.cam.Shake(0.4f);
        Fx.Burst(transform.position + new Vector3(0, 0.5f, 2f), new Color(0.6f, 0.45f, 0.3f), 40, 6f);
        Sfx.Play(Sfx.Build, 0.8f);
        G.Toast($"The way to the {World.ZoneNames[index]} is open!");
    }

    public void Refresh() { blocker.SetActive(!Open); }
}

public class Campfire : MonoBehaviour
{
    public Light fireLight;
    void Update()
    {
        if (fireLight != null) fireLight.intensity = 2.2f + Mathf.PerlinNoise(Time.time * 3f, transform.position.x) * 0.8f;
        var p = GameManager.I.player;
        if (p == null || p.dead) return;
        Vector3 d = p.transform.position - transform.position; d.y = 0;
        if (d.magnitude < 3.5f) p.Heal(3f * Time.deltaTime);
    }
}

public class Blinker : MonoBehaviour
{
    void Update()
    {
        transform.localScale = Vector3.one * (Mathf.Repeat(Time.time, 1.5f) < 0.75f ? 0.3f : 0.15f);
    }
}
