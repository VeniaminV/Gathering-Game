using System;
using UnityEngine;

// basic survivors = workers you assign to a resource. special survivors run a station at your base.
// robots: role 0 = worker, 1 = hauler (follows you, walks full loads home), 2 = guard (patrols camp, shoots raiders)
// state: 0 = not recruited yet, 1 = recruited, 2 = (special only) moved into their station
public class Survivor : Interactable
{
    public string id, displayName, stationId, taskText;
    public bool special, robot;
    public StationType station;
    public string[] intro;
    public Func<bool> taskMet;
    public Action taskPay;
    public Vector3 foundPos;
    public Color shirtColor, skinColor;

    Models.Rig rig;
    ResourceNode target;
    float retarget, prodAcc, animT, actionCd, sitBlend;
    bool working, sitting;

    public SurvivorSave Save => G.GetSurvivor(id);
    public bool Recruited => Save.state >= 1;
    public int Role => robot ? Save.role : 0;
    public bool IsWorker => !special && Recruited && Role == 0 && !Away;
    public bool Away => !robot && G.expeditions != null && G.expeditions.Away(id); // out on an expedition
    public bool Met => G.HasFlag("met_" + id);                                     // came home with a team: no task needed
    public string TaskText => Met ? "Welcome them to camp" : taskText;
    public bool TaskDone => Met || taskMet();
    public string Perk => Data.Perks.TryGetValue(id ?? "", out var p) ? p : null;
    public bool Bonus => G.HasFlag("bonus_" + id);

    public override string Prompt
    {
        get
        {
            var s = Save;
            if (s.state == 0) return $"Talk to {displayName}";
            if (special && s.state == 2 && G.Wrecked(Data.StationBuilding(station))) return $"{displayName}: repair the {Data.Buildings[Data.StationBuilding(station)].title} (wrecked!)";
            if (special) return s.state == 1 ? $"Talk to {displayName}" : $"Talk / trade with {displayName}";
            if (Broken) return G.Has(Item.SpareParts) ? $"Fix the {displayName} (1 Spare Parts)" : $"{displayName} is broken - needs Spare Parts";
            if (robot && Role != 0) return displayName;
            return $"Manage {displayName}";
        }
    }

    public override void Interact(Player p) { if (Broken) FixHauler(); else G.hud.OpenSurvivor(this); }
    // robots are managed from Ruvim's Workshop, so they never steal the E prompt from crates. A broken hauler you fix on the spot.
    public override bool Available => (!robot || Broken) && !Away;

    public void BuildModel(Models.Rig r)
    {
        rig = r; range = 2.6f;
        string key = robot ? new[] { "HelperRobot", "HaulerRobot", "GuardRobot" }[Mathf.Clamp(GameManager.I.GetSurvivor(id).role, 0, 2)]
            : id == "ilse" ? "DrIlse" : id == "ada" ? "Ruvim" : char.ToUpper(id[0]) + id.Substring(1); // the engineer's id is still "ada"
        NewArt.Apply(r.root, key, follow: r.body);
        pup = Puppet.Of(r);
    }
    Puppet pup; float workT;

    public void PlaceFromSave()
    {
        var s = Save;
        if (robot)
        {
            if (s.state == 0) s.state = 1;
            // a hauler that was mid-trip when you quit: it got home. A broken one is still where it broke.
            if (Role == 1 && s.haul == HBroken) transform.position = new Vector3(s.hx, 0, s.hz);
            else if (Role == 1 && s.haul != HFollow)
            {
                if (s.cargo != null) for (int i = 0; i < s.cargo.Length && i < Data.ResCount; i++) { int put = Mathf.Min(s.cargo[i], G.StashRoom((Res)i)); G.S.stored[i] += put; s.cargo[i] -= put; } // v0.36: a full Stash leaves the rest on them for next time
                s.haul = HFollow;
            }
            return;
        }
        if (special && s.state == 1 && G.Built(stationId)) s.state = 2;
        if (special && s.state == 2) transform.position = G.world.Spot(stationId);
        else if (!special && s.state >= 1) transform.position = HomeSpot;
        else if (Met) transform.position = G.world.Spot("scout") + new Vector3(1.8f, 0, -1.2f); // waiting by the expedition table
        else transform.position = foundPos;
    }

    int Hash => Mathf.Abs((id ?? "x").GetHashCode());

    Vector3 HomeSpot
    {
        get
        {
            float a = (Hash % 360) * Mathf.Deg2Rad;
            return World.BaseCenter + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 5f;
        }
    }

    Vector3 Seat
    {
        get
        {
            float a = (Hash % 12) * 30f * Mathf.Deg2Rad;
            return World.BaseCenter + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 2.6f;
        }
    }

    // called from the survivor window once the task is done
    public bool TryRecruit()
    {
        if (!TaskDone) { G.Toast("You don't have that yet"); return false; }
        if (!special && !robot && G.UsedHousing >= G.HousingSlots)
        {
            G.Toast("No room at camp! Rebuild or upgrade a House first.");
            return false;
        }
        if (!Met) taskPay();
        Save.state = 1;
        G.S.AddStat("recruited");
        if (id == "jonah") { G.S.items[(int)Item.Carrot] += 3; G.S.items[(int)Item.Potato] += 2; G.Toast("Jonah brought carrots and seed potatoes. Plant them on the farm plots at camp!"); }
        G.Toast($"{displayName} joined your camp!");
        Sfx.Play(Sfx.Quest, 0.7f);
        Fx.Burst(transform.position + Vector3.up, Models.GoldC, 16, 3f);
        if (special)
        {
            if (G.Built(stationId)) MoveToStation();
            else G.Toast($"{displayName} will wait here until you build their station.");
        }
        else transform.position = HomeSpot;
        return true;
    }

    void MoveToStation()
    {
        Save.state = 2;
        transform.position = G.world.Spot(stationId);
        G.Toast($"{displayName} moved into the base!");
    }

    public void Assign(int res)
    {
        Save.assigned = res;
        target = null;
        retarget = 0;
        G.Toast(res < 0 ? $"{displayName} is taking a break" : $"{displayName} will gather {Data.ResNames[res]}");
    }

    public float RatePerMin(int res) => Data.WorkerRate[res] * G.WorkerMult * (robot ? 1.5f : 1f) * (Bonus ? 1.5f : 1f);

    void Update()
    {
        if (rig == null || G.player == null) return;
        bool away = Away;
        if (rig.root.gameObject.activeSelf == away) rig.root.gameObject.SetActive(!away);
        if (away) return;
        var s = Save;
        float dt = G.Blocked ? 0 : Time.deltaTime;
        animT += dt;
        working = false;
        sitting = false;
        actionCd -= dt;

        if (special && s.state == 1 && G.Built(stationId)) MoveToStation();

        Vector3 vel = Vector3.zero;
        bool talking = G.hud.TalkingTo == this;
        if (talking)
        {
            Face(G.player.transform.position - transform.position);
        }
        else if (robot && Role == 1) vel = HaulerUpdate();
        else if (robot && Role == 2) vel = GuardUpdate();
        else if (IsWorker && s.assigned >= 0)
        {
            // they only bring stuff in during the day (at night they're resting by the fire)
            if (!G.dayNight.IsNight || robot) prodAcc += RatePerMin(s.assigned) / 60f * dt;
            if (prodAcc >= 1f)
            {
                int n = Mathf.FloorToInt(prodAcc);
                prodAcc -= n;
                G.AddStored((Res)s.assigned, n);
            }

            if (G.dayNight.IsNight && !robot) vel = GoSit();
            else
            {
                retarget -= dt;
                if (target == null || !target.Active || retarget <= 0)
                {
                    target = ResourceNode.Nearest(HomeSpot, (Res)s.assigned, G.S.zonesUnlocked - 1);
                    retarget = 10f;
                }
                if (target != null)
                {
                    Vector3 to = target.transform.position - transform.position; to.y = 0;
                    float stop = target.radius + 1.0f;
                    if (to.magnitude > stop) vel = to.normalized * 3.5f;
                    else { working = true; Face(to); }
                }
            }
        }
        else if (IsWorker || (special && s.state == 2))
        {
            if (G.dayNight.IsNight && !robot && !special) vel = GoSit();
            else if (!special)
            {
                Vector3 to = HomeSpot - transform.position; to.y = 0;
                if (to.magnitude > 0.5f) vel = to.normalized * 3f;
            }
            else
            {
                Vector3 to = G.player.transform.position - transform.position; to.y = 0;
                if (to.magnitude < 6f) Face(to);
            }
        }
        else
        {
            // waiting: face the player if close
            Vector3 to = G.player.transform.position - transform.position; to.y = 0;
            if (to.magnitude < 6f) Face(to);
        }

        if (vel.sqrMagnitude > 0.01f)
        {
            transform.position = Obstacles.Resolve(transform.position + vel * dt, 0.35f);
            Face(vel);
        }
        sitBlend = Mathf.MoveTowards(sitBlend, sitting ? 1f : 0f, dt * 3f);
        Animate(vel.magnitude > 0.1f, talking);
    }

    Vector3 GoSit()
    {
        Vector3 to = Seat - transform.position; to.y = 0;
        if (to.magnitude > 0.3f) return to.normalized * 3.2f;
        sitting = true;
        Face(World.BaseCenter - transform.position);
        return Vector3.zero;
    }

    // hauler bot: follows you. When your backpack is full it takes the whole load and WALKS it home,
    // rests at camp for a bit, then walks back to you. Now and then it breaks down on the way and
    // needs Spare Parts (Ruvim's Workshop) before it can move again.
    public const int HFollow = 0, HHome = 1, HRest = 2, HBack = 3, HBroken = 4;
    public const float RestTime = 20f, BreakChance = 0.15f;
    public bool Broken => robot && Role == 1 && Save.haul == HBroken;
    float breakAt = -1f, tripStart, haulT, progressT, bestDist;

    Vector3 HaulerUpdate()
    {
        var s = Save;
        var p = G.player;
        if (s.cargo == null || s.cargo.Length < Data.ResCount) System.Array.Resize(ref s.cargo, Data.ResCount);
        haulT += Time.deltaTime;
        switch (s.haul)
        {
            case HBroken:
                if (UnityEngine.Random.value < Time.deltaTime * 3f) Fx.Burst(transform.position + Vector3.up * 1.2f, new Color(0.3f, 0.3f, 0.3f), 1, 1f);
                rig.root.localEulerAngles = new Vector3(0, rig.root.localEulerAngles.y, 12f); // slumped over
                return Vector3.zero;

            case HHome:
            {
                Vector3 to = World.BaseCenter - transform.position; to.y = 0;
                if (to.magnitude < 3f)
                {
                    int n = 0;
                    for (int i = 0; i < Data.ResCount; i++) { G.AddStored((Res)i, s.cargo[i]); n += s.cargo[i]; s.cargo[i] = 0; }
                    G.S.AddStat("deposited", n);
                    if (n > 0) G.hud.Popup(transform.position, $"Hauler dropped off {n}", new Color(0.4f, 0.95f, 1f));
                    Sfx.Play(Sfx.Coin, 0.35f);
                    s.haul = HRest; haulT = 0f;
                    return Vector3.zero;
                }
                // a chance to break down somewhere along the way
                if (breakAt > 0 && haulT > breakAt && !World.InBase(transform.position, 4f)) { BreakDown(); return Vector3.zero; }
                return Walk(to, 4.6f);
            }

            case HRest:
                if (haulT > RestTime) { s.haul = HBack; haulT = 0f; bestDist = float.MaxValue; progressT = 0; }
                Vector3 seat = World.BaseCenter + new Vector3(-2.2f, 0, -1.6f) - transform.position; seat.y = 0;
                if (seat.magnitude > 0.5f) return seat.normalized * 2.5f;
                Face(World.BaseCenter - transform.position);
                return Vector3.zero;

            case HBack:
            {
                Vector3 to = p.transform.position - transform.position; to.y = 0;
                if (to.magnitude < 3f) { s.haul = HFollow; G.hud.ToastOnce("Your Hauler Bot is back"); return Vector3.zero; }
                return Walk(to, 5.2f);
            }
        }

        // following (but not into the Crystal Storm: that's a separate game)
        if (G.InArena) return Vector3.zero;
        Vector3 behind = p.transform.position - p.aimDir * 2.2f + new Vector3(1.2f, 0, 0);
        Vector3 tf = behind - transform.position; tf.y = 0;
        if (tf.magnitude > 30f && !p.dead) { transform.position = behind; return Vector3.zero; } // got left behind (fast travel etc.)
        if (G.BagFull && !p.dead && !World.InBase(p.transform.position, 2f))
        {
            int n = 0;
            for (int i = 0; i < Data.ResCount; i++) { s.cargo[i] += G.S.carried[i]; n += G.S.carried[i]; G.S.carried[i] = 0; }
            s.haul = HHome; haulT = 0f; bestDist = float.MaxValue; progressT = 0;
            // decide now if (and when) this trip goes wrong
            float trip = Vector3.Distance(transform.position, World.BaseCenter) / 4.6f;
            breakAt = UnityEngine.Random.value < BreakChance * (G.HasFlag("hauler_tough") ? 0.35f : 1f) && trip > 8f ? trip * UnityEngine.Random.Range(0.3f, 0.8f) : -1f;
            G.hud.Popup(transform.position, $"Hauler took {n} home", new Color(0.4f, 0.95f, 1f));
            G.Toast("Backpack full - your Hauler Bot is walking the load home. It'll be back soon.");
            Sfx.Play(Sfx.Coin, 0.35f);
            return Vector3.zero;
        }
        if (tf.magnitude < 1.2f) { Face(p.transform.position - transform.position); return Vector3.zero; }
        return tf.normalized * Mathf.Min(8f, tf.magnitude * 2.5f);
    }

    // caves are only connected through their doors: head for the door, step through it
    Vector3 Route(Vector3 to)
    {
        Vector3 here = transform.position, dest = here + to;
        var a = World.AreaAt(here);
        bool inCave = a != null && a.cave, destCave = World.InCave(dest);
        if (inCave && (!destCave || World.AreaAt(dest) != a))
        {
            if (Vector3.Distance(here, a.inside) < 2f) { transform.position = a.outside; bestDist = float.MaxValue; return Vector3.zero; }
            return a.inside - here;
        }
        if (!inCave && destCave)
        {
            var b = World.AreaAt(dest);
            if (Vector3.Distance(here, b.outside) < 2f) { transform.position = b.inside; bestDist = float.MaxValue; return Vector3.zero; }
            return b.outside - here;
        }
        return to;
    }

    // walking a long way: slide around buildings, and hop forward if stuck for long while nobody's looking
    Vector3 Walk(Vector3 to, float speed)
    {
        to = Route(to); to.y = 0;
        if (to.sqrMagnitude < 0.0001f) return Vector3.zero;
        float d = to.magnitude;
        if (d < bestDist - 0.5f) { bestDist = d; progressT = 0; }
        else progressT += Time.deltaTime;
        if (progressT > 6f && Vector3.Distance(transform.position, G.player.transform.position) > 25f)
        {
            transform.position = Obstacles.Resolve(transform.position + to.normalized * Mathf.Min(8f, d), 0.4f);
            progressT = 0;
        }
        return to.normalized * speed;
    }

    void BreakDown()
    {
        var s = Save;
        s.haul = HBroken;
        s.hx = transform.position.x; s.hz = transform.position.z;
        breakAt = -1f;
        Fx.Burst(transform.position + Vector3.up, new Color(1f, 0.7f, 0.3f), 14, 3f);
        Sfx.Play(Sfx.Hurt, 0.5f);
        G.Toast("Ruvim: \"Your Hauler Bot broke down out there! Bring it Spare Parts - I can make them at the Workshop.\"");
        G.S.AddStat("haulerBroke");
    }

    public void FixHauler()
    {
        if (!G.Has(Item.SpareParts)) { G.Toast("You need Spare Parts to fix it. Ruvim makes them at the Workshop."); return; }
        G.S.items[(int)Item.SpareParts]--;
        Save.haul = HHome;
        haulT = 0; bestDist = float.MaxValue; progressT = 0;
        breakAt = -1f;
        rig.root.localEulerAngles = new Vector3(0, rig.root.localEulerAngles.y, 0);
        Fx.Burst(transform.position + Vector3.up, new Color(0.4f, 0.95f, 1f), 14, 3f);
        Sfx.Play(Sfx.Build, 0.6f);
        G.Toast("Hauler Bot fixed! It's taking the load home.");
    }

    Vector3 GuardUpdate()
    {
        var e = Enemy.NearestTo(transform.position, 14f);
        if (e != null && World.InBase(e.transform.position, 12f))
        {
            Vector3 d = e.transform.position - transform.position; d.y = 0;
            Face(d);
            if (actionCd <= 0)
            {
                actionCd = 1.1f;
                Projectile.Spawn(transform.position + Vector3.up * 1.05f + d.normalized * 0.6f, d.normalized, 30f, 14f * G.DefenseMult, 16f, Art.Hex("#FF5A3C"));
                Sfx.Play(Sfx.Shoot, 0.3f);
            }
            return d.magnitude > 7f ? d.normalized * 3f : Vector3.zero;
        }
        float a = animT * 0.25f + Hash % 6;
        Vector3 post = World.BaseCenter + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 9f;
        Vector3 to = post - transform.position; to.y = 0;
        return to.magnitude > 0.4f ? to.normalized * 2.4f : Vector3.zero;
    }

    void Face(Vector3 dir)
    {
        dir.y = 0;
        if (dir.sqrMagnitude < 0.001f) return;
        rig.root.rotation = Quaternion.Slerp(rig.root.rotation, Quaternion.LookRotation(dir), 8f * Time.deltaTime);
    }

    readonly Gait gait = new Gait { radPerMeter = 3.4f };

    void Animate(bool moving, bool talking)
    {
        gait.Tick(transform.position, Time.deltaTime, 3.2f);
        float sw = gait.Swing * 30f;
        float sit = sitBlend;
        rig.legL.localEulerAngles = new Vector3(Mathf.Lerp(sw, -80f, sit), 0, 0);
        rig.legR.localEulerAngles = new Vector3(Mathf.Lerp(-sw, -80f, sit), 0, 0);
        rig.armL.localEulerAngles = new Vector3(Mathf.Lerp(-sw, -30f, sit), 0, 0);
        if (working) rig.armR.localEulerAngles = new Vector3(-60 - Mathf.Abs(Mathf.Sin(animT * 6f)) * 70f, 0, 0);
        else if (talking) rig.armR.localEulerAngles = new Vector3(-40 + Mathf.Sin(animT * 5f) * 15f, 0, 10);
        else if (Save.state == 0) rig.armR.localEulerAngles = new Vector3(0, 0, 140 + Mathf.Sin(animT * 6f) * 20f); // waving
        else rig.armR.localEulerAngles = new Vector3(Mathf.Lerp(sw, -30f, sit), 0, 0);
        float bob = pup != null ? 0f : gait.Bob * 0.06f + Mathf.Sin(animT * 2f) * 0.012f * (1f - gait.blend); // the model steps by itself
        if (pup != null && working && (workT -= Time.deltaTime) <= 0f) { workT = 0.9f; pup.Attack(Puppet.Move.Swing, 0.25f, 0.4f, false); } // hammering away
        if (talking && !robot && rig.head != null) rig.head.localPosition = new Vector3(0, 1.28f + Mathf.Abs(Mathf.Sin(animT * 9f)) * 0.03f, 0);
        rig.root.localPosition = new Vector3(0, bob - 0.32f * sit, 0);
    }
}
