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
    public override string Prompt => $"Stash (level {G.BLevel("stash")}, holds {G.StashCap} of each)";
    public override void Interact(Player p) { G.DepositAll(); G.hud.OpenBuilding("stash"); }

    void Update()
    {
        // walking up to the stash with stuff auto-deposits, less tapping on mobile
        var p = G.player;
        if (p == null || G.CarriedCount == 0) return;
        bool room = false; for (int i = 0; i < Data.ResCount; i++) if (G.S.carried[i] > 0 && G.StashRoom((Res)i) > 0) room = true;
        if (!room) return; // everything you carry is full at the Stash: leave it in the backpack
        Vector3 d = p.transform.position - transform.position; d.y = 0;
        if (d.magnitude < (G.BLevel("stash") >= 3 ? 4f : 2.2f)) G.DepositAll();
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

    public override string Prompt
    {
        get
        {
            if (IsBuilt && G.Wrecked(id)) return $"Repair {title} (wrecked!)";
            if (IsBuilt) return hasStation ? $"Use {title} (Lv {G.BLevel(id)})" : $"{title} (Lv {G.BLevel(id)})";
            if (canBuild != null && !canBuild()) return $"{title} (ruined) - {lockedReason}";
            return $"Rebuild {title}: {Data.CostText(cost)}";
        }
    }

    public override void Interact(Player p)
    {
        if (IsBuilt) { G.hud.OpenBuilding(id); return; }
        if (canBuild != null && !canBuild()) { G.Toast(lockedReason); return; }
        if (!G.CanAfford(cost)) { G.Toast("Need " + Data.CostText(cost)); return; }
        G.Pay(cost);
        G.S.built.Add(id);
        G.S.AddStat("built");
        Refresh();
        G.world.RefreshBuilding(id);
        G.cam.Shake(0.25f);
        Fx.Burst(transform.position + Vector3.up * 0.5f, new Color(0.82f, 0.72f, 0.55f), 30, 5f);
        Sfx.Play(Sfx.Build, 0.7f);
        G.Toast($"{title} rebuilt!");
        onBuilt?.Invoke();
    }

    // v0.44 playtest ("Ruvim's hut is destroyed from a raid... the first graphics of the hut"): a wrecked station looks wrecked
    // (its ruin) until you repair it. Not the walk-in houses: their walls, roof and the things inside stay put.
    public bool WreckLook => IsBuilt && G.Wrecked(id) && builtVis.transform.GetComponentInChildren<WalkIn>(true) == null;
    public void Refresh()
    {
        bool w = WreckLook;
        ruinVis.SetActive(!IsBuilt || w);
        builtVis.SetActive(IsBuilt && !w);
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
        if (first) { G.Toast("Note added to your journal"); G.S.AddStat("notes"); }
    }

    void Update()
    {
        transform.GetChild(0).localPosition = new Vector3(0, 0.6f + Mathf.Sin(Time.time * 2f) * 0.1f, 0);
        transform.GetChild(0).Rotate(0, 60 * Time.deltaTime, 0, Space.World);
    }
}

// side-quest item lying in the world, only shows while the quest wants it
public class QuestItem : Interactable
{
    public string id, title;
    public override bool Available => G.sideQuests != null && G.sideQuests.WantsPickup(id);
    public override string Prompt => "Pick up: " + title;

    public override void Interact(Player p)
    {
        G.SetFlag("pick_" + id);
        Sfx.Play(Sfx.Quest, 0.6f);
        Fx.Burst(transform.position + Vector3.up, Models.GoldC, 14, 3f);
        G.Toast("Found " + title + "!");
    }

    void Update()
    {
        bool on = Available;
        var v = transform.GetChild(0);
        if (v.gameObject.activeSelf != on) v.gameObject.SetActive(on);
        if (transform.childCount > 1 && transform.GetChild(1).gameObject.activeSelf != on) transform.GetChild(1).gameObject.SetActive(on);
        if (!on) return;
        v.localPosition = new Vector3(0, 0.6f + Mathf.Sin(Time.time * 2.5f) * 0.12f, 0);
        v.Rotate(0, 90 * Time.deltaTime, 0, Space.World);
    }
}

public class LootCrate : Interactable
{
    public Transform lid;
    string id;
    string Id => id ??= $"crate_{Mathf.RoundToInt(transform.position.x)}_{Mathf.RoundToInt(transform.position.z)}";
    // refills every night (v0.26: saved, so it doesn't refill just by reloading)
    bool Ready => !G.S.caches.Exists(k => k.k == Id) || G.S.nights > G.S.Get(G.S.caches, Id);
    public override bool Available => Ready || Chests.HasLoot(Id);
    public override string Prompt => Ready ? "Search supply crate" : "Open supply crate";

    public override void Interact(Player p)
    {
        if (Ready) Fill();
        if (Chests.HasLoot(Id)) G.hud.OpenChest(this, Id, "Supply crate");
    }

    void Fill()
    {
        G.S.Set(G.S.caches, Id, G.S.nights);
        var c = Chests.Fresh(Id);
        G.S.AddStat("crates");
        Sfx.Play(Sfx.Coin);
        if (G.GivePart(Item.Nails, 0.1f, transform.position)) return;
        var rng = UnityEngine.Random.value;
        if (rng < 0.35f) Chests.Put(c, Chests.K(Item.CannedFood), UnityEngine.Random.Range(1, 3));
        else if (rng < 0.55f) Chests.Put(c, Chests.K(Item.Bandage), 1);
        else if (rng < 0.7f && G.Has(Item.Bow)) Chests.Put(c, Chests.K(Item.Arrow), 5);
        else if (rng < 0.8f && G.Has(Item.Pistol)) Chests.Put(c, Chests.K(Item.Bullet), 5);
        else if (rng < 0.86f) Chests.Put(c, Chests.GoldKey, 3);
        else Chests.Put(c, Chests.K(Res.Scrap), UnityEngine.Random.Range(3, 7));
        if (UnityEngine.Random.value < 0.4f) Chests.Put(c, Chests.K(Item.Berries), UnityEngine.Random.Range(2, 5));
    }

    void Update()
    {
        if (lid != null) lid.localEulerAngles = Available && Ready ? Vector3.zero : new Vector3(-60, 0, 0);
    }
}

public class LootBag : Interactable
{
    public int[] res = new int[Data.ResCount];
    public int arrows, bullets;
    public BagSave save;
    public override string Prompt => "Pick up your dropped loot";

    public override void Interact(Player p)
    {
        G.S.items[(int)Item.Arrow] += arrows;
        G.S.items[(int)Item.Bullet] += bullets;
        arrows = bullets = 0;
        if (save != null) save.arrows = save.bullets = 0;
        bool left = false;
        for (int i = 0; i < Data.ResCount; i++)
        {
            int room = Mathf.Max(0, G.S.backpackCap - G.CarriedCount); // v0.33: an over-full backpack made this negative and took loot out of it
            int take = Mathf.Min(room, res[i]);
            G.S.carried[i] += take;
            res[i] -= take;
            if (res[i] > 0) left = true;
        }
        if (left) G.Toast("Backpack full - some loot is still in the bag");
        else { G.Toast("Got your stuff back!"); Sfx.Play(Sfx.Coin); if (save != null) G.S.bags.Remove(save); Destroy(gameObject); }
    }

    void Update()
    {
        if (transform.childCount > 0) transform.GetChild(0).localPosition = new Vector3(0, 0.4f + Mathf.Sin(Time.time * 3f) * 0.1f, 0);
    }
}

// blocked road between zones. once the story allows it, interacting wakes its boss; beat the boss and it opens.
public class ZoneGate : Interactable
{
    public int index;           // gate into zone `index`
    public int requiredQuest;   // quest step that has to be reached
    public string blockedText, openText, extraReqText;
    public Func<bool> extraReq;
    public GameObject blocker;
    public EnemyKind boss;
    Enemy bossAlive;

    public bool Open => G.S.zonesUnlocked > index;
    string BossFlag => "boss_" + boss;
    public bool BossBeaten => G.HasFlag(BossFlag);
    public override bool Available => !Open && bossAlive == null;

    public override string Prompt
    {
        get
        {
            if (G.S.quest < requiredQuest) return blockedText;
            if (extraReq != null && !extraReq()) return extraReqText;
            return openText;
        }
    }

    public override void Interact(Player p)
    {
        if (G.S.quest < requiredQuest) { G.Toast(blockedText); return; }
        if (extraReq != null && !extraReq()) { G.Toast(extraReqText); return; }
        if (!BossBeaten)
        {
            var pos = World.ClampToZone(transform.position + new Vector3(UnityEngine.Random.Range(-6f, 6f), 0, -9f), index - 1);
            bossAlive = G.world.SpawnBoss(boss, pos);
            bossAlive.bossFlag = BossFlag;
            G.cam.Shake(0.5f);
            Sfx.Play(Sfx.Hurt, 0.8f);
            G.Toast($"{Data.Enemy(boss).name} appears!");
            return;
        }
        OpenGate();
    }

    void Update()
    {
        // the gate opens by itself right after its boss goes down
        if (!Open && BossBeaten && bossAlive == null && G.S.quest >= requiredQuest && (extraReq == null || extraReq())) OpenGate();
    }

    void OpenGate()
    {
        G.S.zonesUnlocked = Mathf.Max(G.S.zonesUnlocked, index + 1);
        Refresh();
        G.cam.Shake(0.4f);
        Fx.Burst(transform.position + new Vector3(0, 0.5f, 2f), new Color(0.6f, 0.45f, 0.3f), 40, 6f);
        Sfx.Play(Sfx.Build, 0.8f);
        G.Toast($"The way to the {World.ZoneNames[index]} is open!");
    }

    public void Refresh() { blocker.SetActive(!Open); }
}

public class Campfire : Interactable
{
    public Light fireLight;
    public bool station;     // the main camp fire doubles as the cooking station
    public override bool Available => station;
    public override string Prompt => $"Cook at the Campfire (Lv {G.BLevel("campfire")})";
    public override void Interact(Player p) { G.hud.OpenBuilding("campfire"); }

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

// walls + fences: raiders have to chew through these (the health lives on the Placed container)
public class Barrier : MonoBehaviour
{
    public static readonly List<Barrier> All = new List<Barrier>();
    public Placed placed;
    public float halfLen = 1f;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    // distance from a point to this wall's line segment
    public float Distance(Vector3 p)
    {
        Vector3 a = transform.position - transform.right * halfLen, b = transform.position + transform.right * halfLen;
        Vector3 ab = b - a; ab.y = 0;
        Vector3 ap = p - a; ap.y = 0;
        float t = Mathf.Clamp01(Vector3.Dot(ap, ab) / Mathf.Max(0.001f, ab.sqrMagnitude));
        Vector3 c = a + ab * t; c.y = p.y;
        return Vector3.Distance(c, p);
    }

    public void Damage(float d) { if (placed != null) placed.Damage(d); }
}

public class SpikeTrap : MonoBehaviour
{
    public static readonly List<SpikeTrap> All = new List<SpikeTrap>();
    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }
    public bool Touching(Vector3 p) { p.y = 0; var c = transform.position; c.y = 0; return (p - c).magnitude < 1.1f; }
}

public class Turret : MonoBehaviour
{
    public Transform head;
    float cd;
    const float Range = 13f;

    void Update()
    {
        var g = GameManager.I;
        if (g.Blocked) return;
        cd -= Time.deltaTime;
        Enemy target = Enemy.NearestTo(transform.position, Range);
        if (target == null) { head.Rotate(0, 20 * Time.deltaTime, 0); return; }
        Vector3 d = target.transform.position - transform.position; d.y = 0;
        if (d.sqrMagnitude > 0.01f) head.rotation = Quaternion.Slerp(head.rotation, Quaternion.LookRotation(d), 10f * Time.deltaTime);
        if (cd > 0) return;
        cd = 0.9f;
        Projectile.Spawn(head.position + head.forward * 0.7f, d.normalized, 32f, 12f * GameManager.I.DefenseMult, Range + 2, Art.Hex("#FF9A3C"));
        Sfx.Play(Sfx.Shoot, 0.25f);
    }
}

// the coal generator: walk up and feed it coal to keep the camp powered
public class GeneratorBox : Interactable
{
    public override string Prompt => G.S.genFuel > 0 ? $"Generator: {Mathf.CeilToInt(G.S.genFuel / 60f)} min of power (add 3 Coal)" : "Generator is out of fuel (add 3 Coal)";
    public override void Interact(Player p) { G.FuelGenerator(); }
}

// an electric fence segment: while the camp has power it zaps enemies that come close
public class ElectricFence : MonoBehaviour
{
    float t;
    void Update()
    {
        var g = GameManager.I;
        if (g == null || g.Blocked) return;
        t -= Time.deltaTime;
        if (t > 0) return;
        t = 0.5f;
        if (!g.Powered) return;
        foreach (var e in Enemy.All.ToArray())
        {
            var d = e.transform.position - transform.position; d.y = 0;
            if (d.magnitude > 1.6f + e.radius) continue;
            e.Damage(6f * g.DefenseMult, false, true);
            Fx.Burst(e.transform.position + Vector3.up, new Color(0.6f, 0.85f, 1f), 6, 3f);
            Sfx.Play(Sfx.Zap, 0.35f);
        }
    }
}

// a place to fish: stand still with a rod for a few seconds
public class FishingSpot : Interactable
{
    float timer, cooldown;
    Vector3 standAt;
    bool fishing;
    Transform bobber;

    public override string Prompt => fishing ? "Fishing... (stay still)" : cooldown > 0 ? "The fish are hiding for a moment" : G.Has(Item.FishingRod) ? "Fish here" : "Fish here (needs a Fishing Rod)";

    public override void Interact(Player p)
    {
        if (fishing || cooldown > 0) return;
        if (!G.Has(Item.FishingRod)) { G.Toast("Craft a Fishing Rod at the Workbench first"); return; }
        fishing = true;
        timer = UnityEngine.Random.Range(3f, 6f);
        standAt = p.transform.position;
        bobber = Art.P(PrimitiveType.Sphere, transform, Vector3.up * 0.15f, Vector3.one * 0.16f, Art.Hex("#E8432F")).transform;
        Sfx.Play(Sfx.Swing, 0.4f);
        Sfx.Play(Sfx.Splash, 0.3f);
    }

    void Update()
    {
        if (cooldown > 0) cooldown -= Time.deltaTime;
        if (!fishing || G.Blocked) return;
        var p = G.player;
        if (bobber != null) bobber.localPosition = new Vector3(0, 0.12f + Mathf.Sin(Time.time * 6f) * 0.04f, 0);
        if ((p.transform.position - standAt).magnitude > 0.8f) { Stop(); G.Toast("You moved - the fish got away"); return; }
        timer -= Time.deltaTime;
        if (timer > 0) return;
        Stop();
        cooldown = 8f;
        float r = UnityEngine.Random.value;
        Sfx.Play(Sfx.Splash, 0.6f);
        if (r < 0.1f) { G.AddCarried(Res.Scrap, 2, false); G.Toast("Caught... an old boot full of scrap. +2 Scrap"); }
        else if (r < 0.3f) { G.S.items[(int)Item.BigFish]++; G.Toast("A Big Fish!"); }
        else { int n = G.HasPerk("marisol") ? 2 : 1; G.S.items[(int)Item.Fish] += n; G.Toast(n > 1 ? "Caught a Fish - and Marisol's trick hooks a second one!" : "Caught a Fish!"); }
        G.S.AddStat("fish");
        Sfx.Play(Sfx.Quest, 0.5f);
        Fx.Burst(transform.position + Vector3.up * 0.3f, new Color(0.6f, 0.8f, 1f), 10, 2.5f);
    }

    void Stop() { fishing = false; if (bobber != null) Destroy(bobber.gameObject); bobber = null; }
}

// the Wayfarer caravan (only at camp every 4th day)
public class TraderStall : Interactable
{
    public override string Prompt => "Trade with the Wayfarers";
    public override void Interact(Player p) { G.hud.Open(HUD.Win.Trade); }
}

// the raider envoy at the south gate: hear the demand
public class EnvoyNPC : Interactable
{
    public override string Prompt => "Talk to the raider envoy";
    public override void Interact(Player p) { G.hud.Open(HUD.Win.Envoy); }
}

// v0.31: sleep in the camp tent to skip the night (not while raiders or animals are close)
public class SleepSpot : Interactable
{
    public override bool Available => G.dayNight.IsNight;
    public override string Prompt => G.raids.Active ? "Can't sleep - the camp is under attack!" : Danger() ? "Can't sleep - something is close by" : "Sleep until morning";

    bool Danger()
    {
        foreach (var e in Enemy.All)
            if (e != null && (e.transform.position - transform.position).sqrMagnitude < 18f * 18f) return true;
        return false;
    }

    public override void Interact(Player p)
    {
        if (!G.dayNight.IsNight) return;
        if (G.raids.Active || Danger()) { G.Toast(Prompt); return; }
        G.hud.FadeThrough(() =>
        {
            if (!G.dayNight.IsNight || G.raids.Active) return;
            G.S.time = 0.24f; // just after dawn
            p.Heal(p.maxHealth * 0.5f);
            G.S.AddStat("slept");
            G.Toast("You wake up rested. Good morning!");
            G.Save();
        });
    }
}
