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
    public override string Prompt => $"Stash (level {G.BLevel("stash")})";
    public override void Interact(Player p) { G.DepositAll(); G.hud.OpenBuilding("stash"); }

    void Update()
    {
        // walking up to the stash with stuff auto-deposits, less tapping on mobile
        var p = G.player;
        if (p == null || G.CarriedCount == 0) return;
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
    float readyAt;
    public override bool Available => Time.time >= readyAt;
    public override string Prompt => "Search supply crate";

    public override void Interact(Player p)
    {
        readyAt = Time.time + 150f;
        var rng = UnityEngine.Random.value;
        string got;
        if (G.GivePart(Item.Nails, 0.1f, transform.position)) return;
        if (rng < 0.35f) { int n = UnityEngine.Random.Range(1, 3); G.S.items[(int)Item.CannedFood] += n; got = $"{n} Canned Food"; }
        else if (rng < 0.55f) { G.S.items[(int)Item.Bandage] += 1; got = "a Bandage"; }
        else if (rng < 0.7f && G.Has(Item.Bow)) { G.S.items[(int)Item.Arrow] += 5; got = "5 Arrows"; }
        else if (rng < 0.8f && G.Has(Item.Pistol)) { G.S.items[(int)Item.Bullet] += 5; got = "5 Bullets"; }
        else if (rng < 0.86f) { G.S.coins += 3; got = "3 gold"; }
        else { int n = UnityEngine.Random.Range(3, 7); G.AddCarried(Res.Scrap, n, false); got = $"{n} Scrap"; }
        G.S.AddStat("crates");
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
        else { G.Toast("Got your stuff back!"); Sfx.Play(Sfx.Coin); Destroy(gameObject); }
    }

    void Update()
    {
        transform.GetChild(0).localPosition = new Vector3(0, 0.4f + Mathf.Sin(Time.time * 3f) * 0.1f, 0);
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

// walls + fences: raiders have to chew through these
public class Barrier : MonoBehaviour
{
    public static readonly List<Barrier> All = new List<Barrier>();
    public DecorSave save;
    public float hp, maxHp, halfLen = 1f;
    float shake;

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

    public void Damage(float d)
    {
        hp -= d;
        shake = 0.25f;
        if (hp > 0) return;
        Fx.Burst(transform.position + Vector3.up * 0.6f, Models.Wood, 18, 4f);
        Sfx.Play(Sfx.Hit, 0.6f);
        if (save != null) GameManager.I.S.decor.Remove(save);
        GameManager.I.Toast("A wall was destroyed!");
        Destroy(gameObject);
    }

    public void Repair() { hp = maxHp; }

    Vector3 home;
    void Start() { home = transform.position; }

    void Update()
    {
        if (shake <= 0) return;
        shake -= Time.deltaTime;
        var o = UnityEngine.Random.insideUnitSphere * 0.06f * Mathf.Max(0, shake / 0.25f);
        o.y = 0;
        transform.position = shake > 0 ? home + o : home;
    }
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
        Projectile.Spawn(head.position + head.forward * 0.7f, d.normalized, 32f, 12f, Range + 2, Art.Hex("#FF9A3C"));
        Sfx.Play(Sfx.Shoot, 0.25f);
    }
}
