using System.Collections.Generic;
using UnityEngine;

// v0.37 playtest ("make the drivable car"): an old pickup parked just north of camp. Fix it up with parts, fill it
// with coal, and drive it anywhere you could walk. Steering works like walking: push the stick (or WASD) where you
// want to go and the truck turns that way; pull back hard to reverse. Ramming things hurts them.
public class Vehicle : Interactable
{
    public static Vehicle I;
    public const float TankSize = 100f, FuelPerCoal = 25f, MetresPerFuel = 40f, MaxSpeed = 13f, ReverseSpeed = 5f;
    public static readonly Vector3 HomeSpot = new Vector3(7.5f, 0, 36.5f);
    public static readonly int[] RepairCost = Data.C(scrap: 30, wood: 10);
    public const int RepairParts = 4, RepairWire = 2; // Spare Parts, Copper Wire

    public Player driver;
    public float speed;      // forward m/s (negative = reversing)
    public Vector2? steer;   // tests drive with this instead of the stick
    float yaw, saveT, lean, honkCd;
    Transform body;
    CharacterController cc;
    readonly Dictionary<Enemy, float> rammed = new Dictionary<Enemy, float>();

    GameManager G => GameManager.I;
    SaveData S => G.S;
    public bool Driving => driver != null;
    public Vector3 Seat => transform.position + Vector3.up * 0.05f;
    public Vector3 Forward => Quaternion.Euler(0, yaw, 0) * Vector3.forward;

    public static Vehicle Make(Transform root)
    {
        var S = GameManager.I.S;
        var start = S.carX != 0 || S.carZ != 0 ? new Vector3(S.carX, 0, S.carZ) : HomeSpot;
        if (World.AreaAt(start) != null && World.AreaAt(start).cave) start = HomeSpot; // never parked inside a cave
        // v0.38: the Suburb was laid out again; a truck left where a house or shed stands now goes back to its pad
        if (start != HomeSpot && (World.InsideBuilding(start, 1.2f) || (Obstacles.Resolve(start, 1.1f) - start).sqrMagnitude > 0.01f)) { start = HomeSpot; S.carX = S.carZ = 0; }
        var t = Art.Node("Truck", root, start);
        var v = t.gameObject.AddComponent<Vehicle>();
        v.yaw = S.carX != 0 || S.carZ != 0 ? S.carYaw : 0f; // parked facing up the road, out of camp
        t.localEulerAngles = new Vector3(0, v.yaw, 0);
        v.range = 3.2f;
        v.BuildBody();
        v.cc = t.gameObject.AddComponent<CharacterController>();
        v.cc.height = 1.6f; v.cc.radius = 1.15f; v.cc.center = new Vector3(0, 0.9f, 0); v.cc.stepOffset = 0.35f;
        I = v;
        return v;
    }

    void BuildBody()
    {
        if (body != null) Destroy(body.gameObject);
        body = Art.Node("body", transform, Vector3.zero);
        if (S.carFixed)
        {
            Models.Car(body, Vector3.zero, 0, Art.Hex("#3E6E8E"), "PickupTruck");
            // headlights, so you can see it's alive
            Art.P(PrimitiveType.Cube, body, new Vector3(-0.6f, 0.75f, 2.05f), new Vector3(0.28f, 0.16f, 0.05f), Art.Hex("#FFF1B8"), false, 1.4f);
            Art.P(PrimitiveType.Cube, body, new Vector3(0.6f, 0.75f, 2.05f), new Vector3(0.28f, 0.16f, 0.05f), Art.Hex("#FFF1B8"), false, 1.4f);
        }
        else
        {
            Models.Car(body, Vector3.zero, 0, Art.Hex("#7A5A48"), "PickupTruck");
            // the broken-down look: a wheel off, the bonnet up, junk round it
            Art.P(PrimitiveType.Cylinder, body, new Vector3(1.7f, 0.12f, 1.4f), new Vector3(0.75f, 0.12f, 0.75f), Art.Hex("#262626"));
            Art.P(PrimitiveType.Cube, body, new Vector3(0, 1.35f, 1.6f), new Vector3(1.7f, 0.06f, 1.0f), new Vector3(-55, 0, 0), Art.Hex("#6A4A3A"));
            Art.P(PrimitiveType.Cube, body, new Vector3(-1.6f, 0.15f, -0.4f), new Vector3(0.5f, 0.3f, 0.4f), Art.Hex("#B5533C")); // a toolbox
        }
        // the truck is one moving thing: its own controller does the bumping, so no fixed wall box or solid parts of its own
        Obstacles.Remove(body);
        foreach (var c in body.GetComponentsInChildren<Collider>(true)) if (!(c is CharacterController)) Destroy(c);
    }

    // ---- on foot: repair, refuel, get in --------------------------------------------------------------
    public override bool Available => !Driving;
    public override string Prompt
    {
        get
        {
            if (!S.carFixed) return $"Fix the truck ({RepairParts} Spare Parts, {RepairWire} Copper Wire, {Data.CostText(RepairCost)})";
            if (S.carFuel < 1f) return G.Total(Res.Coal) > 0 ? "Fill the truck up (Coal)" : "The truck is out of fuel (needs Coal)";
            return $"Drive the truck (fuel {Mathf.RoundToInt(S.carFuel)}%)";
        }
    }

    public override void Interact(Player p)
    {
        if (!S.carFixed) { Fix(); return; }
        if (S.carFuel < TankSize - FuelPerCoal + 0.5f && G.Total(Res.Coal) > 0 && (S.carFuel < 1f || p == null)) { Refuel(); if (S.carFuel < 1f) return; }
        if (S.carFuel < 1f) { G.Toast("The tank is empty. Bring Coal (the gas station pump gives some)."); return; }
        if (p != null) Enter(p);
    }

    public bool Fix()
    {
        if (S.carFixed) return true;
        if (S.items[(int)Item.SpareParts] < RepairParts || S.items[(int)Item.CopperWire] < RepairWire || !G.CanAfford(RepairCost))
        {
            G.Toast($"To fix it: {RepairParts} Spare Parts, {RepairWire} Copper Wire and {Data.CostText(RepairCost)}. (Spare Parts: the Workshop, parked cars or the junkyard. Copper Wire: the Forge.)");
            return false;
        }
        S.items[(int)Item.SpareParts] -= RepairParts;
        S.items[(int)Item.CopperWire] -= RepairWire;
        G.Pay(RepairCost);
        S.carFixed = true;
        S.carFuel = Mathf.Max(S.carFuel, FuelPerCoal); // a little left in the tank
        BuildBody();
        Sfx.Play(Sfx.Build, 0.7f); Sfx.Play(Sfx.Horn, 0.5f);
        Fx.Burst(transform.position + Vector3.up, Art.Hex("#C9C2B0"), 24, 4f);
        G.Toast("The truck runs! Get in and drive (fill it with Coal when it runs dry).");
        G.Save();
        return true;
    }

    // tops the tank up, one coal at a time, until it's full or you're out
    public void Refuel()
    {
        int used = 0;
        while (S.carFuel <= TankSize - FuelPerCoal + 0.01f && G.Total(Res.Coal) > 0)
        {
            G.Pay(Data.C(coal: 1));
            S.carFuel = Mathf.Min(TankSize, S.carFuel + FuelPerCoal);
            used++;
        }
        if (used > 0) { G.Toast($"Filled up with {used} Coal (fuel {Mathf.RoundToInt(S.carFuel)}%)."); Sfx.Play(Sfx.Splash, 0.4f); }
    }

    public void Enter(Player p)
    {
        if (Driving || p.dead || !S.carFixed) return;
        driver = p;
        speed = 0;
        p.SetDriving(this, true);
        Sfx.Play(Sfx.Horn, 0.35f);
        G.hud.ToastOnce("Drive with WASD or the stick. Press E / Use again to get out.");
    }

    // out on the driver's side (or wherever there's room)
    public void Exit()
    {
        if (!Driving) return;
        var p = driver;
        driver = null;
        speed = 0;
        Vector3 side = Quaternion.Euler(0, yaw, 0) * -Vector3.right;
        Vector3 spot = transform.position + side * 1.9f;
        foreach (var d in new[] { side, -side, -Forward, Forward })
        {
            var c = transform.position + d * 2.4f;
            if ((Obstacles.Resolve(c, 0.4f) - c).sqrMagnitude < 0.0001f && !World.InsideBuilding(c, 0.3f)) { spot = c; break; }
        }
        p.SetDriving(this, false);
        p.Teleport(spot);
        SaveSpot();
    }

    // map travel / respawn while driving: the truck comes along
    public void MoveTo(Vector3 p)
    {
        var at = Obstacles.Resolve(p, 1.2f);
        bool was = cc != null && cc.enabled;
        if (cc != null) cc.enabled = false;
        transform.position = new Vector3(at.x, 0, at.z);
        if (cc != null) cc.enabled = was;
        speed = 0;
        SaveSpot();
    }

    void SaveSpot() { S.carX = transform.position.x; S.carZ = transform.position.z; S.carYaw = yaw; }

    // ---- driving -----------------------------------------------------------------------------------
    void Update()
    {
        float dt = Time.deltaTime;
        if (!Driving)
        {
            speed = Mathf.MoveTowards(speed, 0, 20f * dt);
            lean = Mathf.Lerp(lean, 0, 6f * dt);
            if (body != null) body.localEulerAngles = new Vector3(0, 0, lean);
            return;
        }
        if (driver.dead) { Exit(); return; }
        bool blocked = G.Blocked;
        Vector2 mv = blocked ? Vector2.zero : steer ?? GameInput.Move;
        float mag = Mathf.Clamp01(mv.magnitude);
        float turn = 0;
        float target = 0;
        if (S.carFuel <= 0f) { mag = 0; if (Mathf.Abs(speed) < 0.2f) G.hud.ToastOnce("Out of fuel! Get out and fill it with Coal."); }
        if (mag > 0.15f)
        {
            float want = Mathf.Atan2(mv.x, mv.y) * Mathf.Rad2Deg;
            float diff = Mathf.DeltaAngle(yaw, want);
            if (Mathf.Abs(diff) > 135f && speed < 2f)
            {
                // pulling straight back: reverse, steering the tail toward the stick
                target = -ReverseSpeed * mag;
                turn = Mathf.DeltaAngle(yaw + 180f, want); // turning the truck turns its tail the same way
            }
            else
            {
                target = MaxSpeed * mag * Mathf.Lerp(1f, 0.45f, Mathf.Abs(diff) / 135f); // slow down into sharp turns
                turn = Mathf.Clamp(diff, -90f, 90f);
            }
        }
        float accel = target > speed ? (speed < 0 ? 14f : 7f) : 11f;
        speed = Mathf.MoveTowards(speed, target, accel * dt);
        // turning needs a rolling truck
        float grip = Mathf.Clamp01(Mathf.Abs(speed) / 3f);
        float maxTurn = 150f * grip * dt;
        float dy = Mathf.Clamp(turn, -maxTurn, maxTurn);
        yaw += dy;
        transform.localEulerAngles = new Vector3(0, yaw, 0);
        lean = Mathf.Lerp(lean, -dy / Mathf.Max(dt, 0.0001f) * 0.02f * grip, 5f * dt);
        lean = Mathf.Clamp(lean, -5f, 5f);
        if (body != null) body.localEulerAngles = new Vector3(Mathf.Clamp(-(target - speed) * 0.25f, -3f, 3f), 0, lean);

        // move, stopping at walls, buildings, trees and closed zones
        Vector3 from = transform.position;
        Vector3 step = Forward * speed * dt;
        Vector3 to = from + step;
        if (World.ZoneAt(to.z) >= S.zonesUnlocked && World.AreaAt(to) == null && to.z > from.z) { step = Vector3.zero; Bump(); }
        else if (cc != null && cc.enabled)
        {
            cc.Move(step + Vector3.down * 2f * dt);
            var res = Obstacles.Resolve(transform.position, 1.1f);
            if ((res - transform.position).sqrMagnitude > 0.0001f)
            {
                cc.enabled = false; transform.position = new Vector3(res.x, transform.position.y, res.z); cc.enabled = true;
                if (Mathf.Abs(speed) > 3f) Bump();
            }
            float moved = (transform.position - from).magnitude;
            if (Mathf.Abs(speed) > 4f && moved < step.magnitude * 0.35f) Bump();
            if (transform.position.y < -2f || transform.position.y > 3f) { cc.enabled = false; transform.position = new Vector3(transform.position.x, 0, transform.position.z); cc.enabled = true; }
        }
        float dist = (transform.position - from).magnitude;
        S.carFuel = Mathf.Max(0f, S.carFuel - dist / MetresPerFuel);
        Ram(dt);
        if (!blocked && GameInput.HealDown && (honkCd -= dt) <= 0) { Sfx.Play(Sfx.Horn, 0.5f); honkCd = 0.6f; }
        honkCd -= dt;
        if ((saveT -= dt) <= 0) { saveT = 2f; SaveSpot(); }
    }

    void Bump()
    {
        if (Mathf.Abs(speed) > 6f) { G.cam.Shake(Settings.Shake ? 0.12f : 0f); Sfx.Play(Sfx.Crunch, 0.45f); }
        speed = -speed * 0.25f;
    }

    // hitting something at speed hurts it and slows you down
    void Ram(float dt)
    {
        var keys = new List<Enemy>(rammed.Keys);
        foreach (var k in keys) { rammed[k] -= dt; if (rammed[k] <= 0 || k == null) rammed.Remove(k); }
        if (Mathf.Abs(speed) < 4f) return;
        var front = transform.position + Forward * (speed > 0 ? 1.4f : -1.4f);
        foreach (var e in Enemy.All.ToArray())
        {
            if (e == null || rammed.ContainsKey(e)) continue;
            Vector3 d = e.transform.position - front; d.y = 0;
            if (d.magnitude > 1.3f + e.radius) continue;
            rammed[e] = 0.8f;
            float dmg = Mathf.Abs(speed) * 4.5f * driver.DamageMult;
            e.Damage(dmg, true, false);
            if (Settings.DamageNumbers) G.hud.Popup(e.transform.position, Mathf.RoundToInt(dmg).ToString(), new Color(1f, 0.85f, 0.4f));
            Sfx.Play(Sfx.Hit, 0.6f);
            speed *= e.boss ? 0.2f : 0.7f;
            G.cam.Shake(Settings.Shake ? 0.08f : 0f);
        }
    }
}
