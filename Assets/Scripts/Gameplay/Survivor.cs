using System;
using UnityEngine;

// basic survivors = workers you assign to a resource. special survivors run a station at your base.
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

    Models.Rig rig;
    ResourceNode target;
    float retarget, prodAcc, animT;
    bool working;

    public SurvivorSave Save => G.GetSurvivor(id);
    public bool Recruited => Save.state >= 1;
    public bool IsWorker => !special && Recruited;

    public override string Prompt
    {
        get
        {
            var s = Save;
            if (s.state == 0) return $"Talk to {displayName}";
            if (special) return s.state == 1 ? $"Talk to {displayName}" : $"Trade with {displayName}";
            return $"Manage {displayName}";
        }
    }

    public override void Interact(Player p) { G.hud.OpenSurvivor(this); }

    public void BuildModel(Models.Rig r) { rig = r; range = 2.6f; }

    public void PlaceFromSave()
    {
        var s = Save;
        if (robot) { if (s.state == 0) s.state = 1; return; }
        if (special && s.state == 1 && G.Built(stationId)) s.state = 2;
        if (special && s.state == 2) transform.position = G.world.Spot(stationId);
        else if (!special && s.state >= 1) transform.position = HomeSpot;
        else transform.position = foundPos;
    }

    Vector3 HomeSpot
    {
        get
        {
            float a = (Mathf.Abs(id.GetHashCode()) % 360) * Mathf.Deg2Rad;
            return World.BaseCenter + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 5f;
        }
    }

    // called from the survivor window once the task is done
    public bool TryRecruit()
    {
        if (!taskMet()) { G.Toast("You don't have that yet"); return false; }
        if (!special && !robot && G.UsedHousing >= G.HousingSlots)
        {
            G.Toast("No room at camp! Rebuild a House first.");
            return false;
        }
        taskPay();
        Save.state = 1;
        G.Toast($"{displayName} joined your camp!");
        Sfx.Play(Sfx.Quest, 0.7f);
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

    public float RatePerMin(int res) => Data.WorkerRate[res] * G.WorkerMult * (robot ? 1.5f : 1f);

    void Update()
    {
        if (rig == null || G.player == null) return;
        var s = Save;
        float dt = G.Blocked ? 0 : Time.deltaTime;
        animT += dt;
        working = false;

        if (special && s.state == 1 && G.Built(stationId)) MoveToStation();

        Vector3 vel = Vector3.zero;
        if (IsWorker && s.assigned >= 0)
        {
            // production (always ticks while you're playing)
            prodAcc += RatePerMin(s.assigned) / 60f * Time.deltaTime;
            if (prodAcc >= 1f)
            {
                int n = Mathf.FloorToInt(prodAcc);
                prodAcc -= n;
                G.AddStored((Res)s.assigned, n);
            }

            // walk to the nearest node of that type and look busy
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
        else if (IsWorker)
        {
            Vector3 to = HomeSpot - transform.position; to.y = 0;
            if (to.magnitude > 0.5f) vel = to.normalized * 3f;
        }
        else
        {
            // waiting: face the player if close
            Vector3 to = G.player.transform.position - transform.position; to.y = 0;
            if (to.magnitude < 6f) Face(to);
        }

        if (vel.sqrMagnitude > 0.01f)
        {
            transform.position += vel * dt;
            Face(vel);
        }
        Animate(vel.magnitude > 0.1f, dt);
    }

    void Face(Vector3 dir)
    {
        if (dir.sqrMagnitude < 0.001f) return;
        rig.root.rotation = Quaternion.Slerp(rig.root.rotation, Quaternion.LookRotation(dir), 8f * Time.deltaTime);
    }

    void Animate(bool moving, float dt)
    {
        float sw = moving ? Mathf.Sin(animT * 10f) * 30f : 0f;
        rig.legL.localEulerAngles = new Vector3(sw, 0, 0);
        rig.legR.localEulerAngles = new Vector3(-sw, 0, 0);
        rig.armL.localEulerAngles = new Vector3(-sw, 0, 0);
        if (working) rig.armR.localEulerAngles = new Vector3(-60 - Mathf.Abs(Mathf.Sin(animT * 6f)) * 70f, 0, 0);
        else if (Save.state == 0) rig.armR.localEulerAngles = new Vector3(0, 0, 140 + Mathf.Sin(animT * 6f) * 20f); // waving
        else rig.armR.localEulerAngles = new Vector3(sw, 0, 0);
        rig.root.localPosition = new Vector3(0, moving ? Mathf.Abs(Mathf.Sin(animT * 10f)) * 0.06f : 0, 0);
    }
}
