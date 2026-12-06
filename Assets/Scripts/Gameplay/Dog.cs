using UnityEngine;

// Scout (v0.18): a hurt dog in the Deep Woods. Feed and patch him up and he follows you around:
// he bites whatever's going for you, and every so often he sniffs out something buried or points at a crate.
// if he gets knocked down he limps home to camp and rests for a bit. kept through New Game+.
public class Dog : Interactable
{
    public const string Name = "Scout";
    public static Dog I;
    Models.Rig rig;
    float animT, biteCd, sniffT = 45f, hurtFx, regenDelay;
    Enemy target;
    DigSpot dig;
    Cache pointing;
    float pointT;
    Vector3 vel;
    public static Vector3 RescueSpot;

    public float MaxHp => 80f + 25f * G.S.zonesUnlocked;
    public float BiteDmg => 8f + 5f * G.S.zonesUnlocked;
    public bool Rescued => G.S.dogState > 0;
    public bool Resting => G.S.dogRest > 0;
    public bool Following => G.S.dogState == 1 && !Resting && !G.InArena;
    public bool Fighting => target != null;

    public Vector3 Home
    {
        get
        {
            foreach (var p in Placed.All) if (p.Type == Data.DogBed) return p.Pos + new Vector3(0, 0, -0.1f);
            return G.world.Spot("campfire") + new Vector3(1.8f, 0, -1.2f);
        }
    }

    protected override void OnEnable() { base.OnEnable(); I = this; }
    protected override void OnDisable() { base.OnDisable(); if (I == this) I = null; }

    void Awake()
    {
        range = 2.2f;
        rig = Models.Animal(transform, Art.Hex("#B07A45"), Art.Hex("#6B4426"), false, 0);
        Art.P(PrimitiveType.Cube, rig.root, new Vector3(0, 0.72f, 0.42f), new Vector3(0.46f, 0.08f, 0.1f), Art.Hex("#C0392B")); // collar
        Art.P(PrimitiveType.Sphere, rig.root, new Vector3(0, 0.62f, 0.48f), Vector3.one * 0.07f, Models.GoldC, false, 0.6f);   // tag
        Art.P(PrimitiveType.Cube, rig.root, new Vector3(0, 0.5f, 0.1f), new Vector3(0.42f, 0.12f, 0.7f), Art.Hex("#F2E4CC"));    // pale belly
        rig.root.localScale = Vector3.one * 0.78f;
        NewArt.Apply(rig.root, "ScoutDog", follow: rig.body);
        pup = Puppet.Of(rig);
        if (pup != null) pup.quad = true;
    }
    Puppet pup;

    public void Place()
    {
        if (G.S.dogHp < 0) G.S.dogHp = MaxHp;
        if (!Rescued) transform.position = RescueSpot;
        else if (G.S.dogState == 1 && !Resting && G.player != null) transform.position = Obstacles.Resolve(G.player.transform.position + new Vector3(1.2f, 0, -1f), 0.4f);
        else transform.position = Home;
    }

    public override bool Available => !Rescued || !Following;
    public override string Prompt
    {
        get
        {
            if (!Rescued) return "Help the hurt dog (2 Cooked Meat + a Bandage)";
            if (Resting) return $"Pet {Name} (resting: {Mathf.CeilToInt(G.S.dogRest)}s)";
            return $"Take {Name} with you";
        }
    }

    public override void Interact(Player p)
    {
        if (!Rescued)
        {
            if (G.S.items[(int)Item.CookedMeat] < 2 || G.S.items[(int)Item.Bandage] < 1) { G.Toast("He's hurt and starving. Bring 2 Cooked Meat (campfire) and a Bandage."); return; }
            G.S.items[(int)Item.CookedMeat] -= 2;
            G.S.items[(int)Item.Bandage]--;
            G.S.dogState = 1;
            G.S.dogHp = MaxHp;
            G.S.AddStat("dog");
            Sfx.Play(Sfx.Bark, 0.7f);
            Fx.Burst(transform.position + Vector3.up, new Color(1f, 0.5f, 0.6f), 14, 3f);
            G.cutscene.Scene("A NEW FRIEND", Name, new[] {
                "He eats like he hasn't in weeks. Then he limps over and leans his whole weight on your leg.",
                $"The tag on his collar is worn smooth, but you can still read it: {Name.ToUpper()}.",
                "He bites anything that comes for you. He digs up things worth having. He snores." }, transform.position);
            return;
        }
        if (Resting) { Sfx.Play(Sfx.Bark, 0.4f); Fx.Burst(transform.position + Vector3.up, new Color(1f, 0.5f, 0.6f), 6, 2f); G.hud.ToastOnce($"{Name} thumps his tail."); return; }
        G.S.dogState = 1;
        Sfx.Play(Sfx.Bark, 0.6f);
        G.Toast($"{Name} is coming with you!");
    }

    public void SendHome()
    {
        if (!Rescued) return;
        G.S.dogState = 2;
        target = null;
        G.Toast($"{Name} trots back to camp. (Walk up to him to take him along again.)");
        if (!World.Instanced(transform.position)) return;
        transform.position = Home; // can't walk home from a cave: he knows the way
    }

    void Update()
    {
        if (G.Blocked) { Animate(Vector3.zero, Time.deltaTime); return; }
        float dt = Time.deltaTime;
        animT += dt;
        var S = G.S;
        if (!Rescued)
        {
            // whimpers when you get close the first time
            if (G.player != null && Vector3.Distance(G.player.transform.position, transform.position) < 22f && !G.HasFlag("dog_heard")) { G.SetFlag("dog_heard"); G.Toast("You hear whimpering nearby..."); }
            Lie(true);
            return;
        }
        if (S.dogRest > 0)
        {
            S.dogRest = Mathf.Max(0, S.dogRest - dt);
            if (Vector3.Distance(transform.position, Home) > 1f) transform.position = Home;
            S.dogHp = Mathf.Lerp(MaxHp * 0.3f, MaxHp, 1f - S.dogRest / 90f);
            Lie(true);
            if (S.dogRest <= 0 && S.dogState == 1) G.Toast($"{Name} is back on his feet and looking for you.");
            return;
        }
        Lie(false);
        regenDelay -= dt;
        if (regenDelay <= 0) S.dogHp = Mathf.Min(MaxHp, S.dogHp + 3f * dt);
        if (!Following) { Wander(dt); return; }

        var p = G.player;
        Vector3 pp = p.transform.position;
        // too far behind, or you went through a door: catch up
        if ((transform.position - pp).magnitude > 18f || World.AreaAt(transform.position) != World.AreaAt(pp))
        {
            transform.position = Obstacles.Resolve(pp - p.aimDir * 1.4f + new Vector3(0.6f, 0, 0), 0.4f);
            target = null; vel = Vector3.zero;
        }

        PickTarget(pp);
        Vector3 goal;
        float spd = 6.2f;
        if (target != null)
        {
            Vector3 to = target.transform.position - transform.position; to.y = 0;
            float reach = target.radius + 0.9f;
            goal = target.transform.position - to.normalized * (reach - 0.2f);
            spd = 7.5f;
            if (to.magnitude <= reach + 0.2f)
            {
                biteCd -= dt;
                if (biteCd <= 0)
                {
                    biteCd = 0.9f;
                    pup?.Attack(Puppet.Move.Bite, 0.06f, 0.8f, false);
                    target.PetBite(BiteDmg);
                    Sfx.Play(Sfx.Bark, 0.35f);
                }
                // whatever he's biting bites back a bit
                if (target != null && target.dmg > 0) Hurt(target.dmg * 0.3f * dt);
            }
        }
        else if (dig != null) goal = dig.transform.position + new Vector3(0.6f, 0, -0.6f);
        else if (pointing != null && pointing.Ready && (pointT -= dt) > 0) goal = pointing.transform.position + (pp - pointing.transform.position).normalized * 1.4f;
        else
        {
            pointing = null;
            goal = pp - p.aimDir * 1.3f + Vector3.Cross(Vector3.up, p.aimDir) * 0.9f;
            Sniff(dt, pp);
        }
        Move(goal, spd, dt);
    }

    void PickTarget(Vector3 pp)
    {
        if (target != null && (!target || !Enemy.All.Contains(target) || (target.transform.position - pp).magnitude > 12f)) target = null;
        if (target != null) return;
        float best = 8f;
        foreach (var e in Enemy.All)
        {
            if (e.kind == EnemyKind.Heart) continue;
            float d = (e.transform.position - pp).magnitude;
            if (!e.Hostile && d > 3.5f) continue; // leave the peaceful ones alone unless they're right on top of you
            if (d < best && !Obstacles.Blocked(transform.position, e.transform.position)) { best = d; target = e; }
        }
    }

    void Hurt(float d)
    {
        var S = G.S;
        S.dogHp -= d;
        regenDelay = 4f;
        hurtFx -= Time.deltaTime;
        if (hurtFx <= 0) { hurtFx = 0.5f; Fx.Burst(transform.position + Vector3.up * 0.6f, new Color(0.85f, 0.25f, 0.2f), 2, 1.5f); }
        if (S.dogHp > 0) return;
        S.dogHp = 0;
        S.dogRest = 90f;
        target = null; dig = null; pointing = null;
        Sfx.Play(Sfx.Hurt, 0.5f);
        G.Toast($"{Name} got hurt and limps home to camp. He'll rest for a minute and a half.");
        transform.position = Home;
    }

    void Sniff(float dt, Vector3 pp)
    {
        if (World.InBase(pp, 4f)) return;
        sniffT -= dt;
        if (sniffT > 0) return;
        sniffT = Random.Range(70f, 130f);
        // first: a crate nearby that's ready to search
        Cache best = null; float bd = 20f;
        foreach (var it in Interactable.All)
            if (it is Cache c && c.Ready && World.AreaAt(c.transform.position) == World.AreaAt(pp) && !Obstacles.Blocked(pp, c.transform.position))
            {
                float d = (c.transform.position - pp).magnitude;
                if (d < bd && d > 4f) { bd = d; best = c; }
            }
        if (best != null && Random.value < 0.6f)
        {
            pointing = best; pointT = 25f;
            Sfx.Play(Sfx.Bark, 0.6f);
            G.Toast($"{Name} has his nose on something. Follow him!");
            return;
        }
        // otherwise: dig
        var area = World.AreaAt(pp);
        for (int i = 0; i < 12; i++)
        {
            float a = Random.Range(0f, Mathf.PI * 2f), r = Random.Range(4f, 9f);
            Vector3 c = pp + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r;
            c = area != null ? area.Clamp(c, 2f) : World.ClampToZone(c, World.ZoneAt(pp.z));
            if (area != null && area.id == "coast" && c.z > World.CoastShore - 2f) continue; // not out in the sea
            if ((Obstacles.Resolve(c, 0.8f) - c).sqrMagnitude > 0.001f || World.InsideBuilding(c, 1f) || World.InBase(c, 2f)) continue;
            if (Obstacles.Blocked(pp, c) || Obstacles.Blocked(pp + Vector3.right * 0.4f, c) || Obstacles.Blocked(pp - Vector3.right * 0.4f, c)) continue; // somewhere you can walk straight to, not behind a wall
            dig = DigSpot.Make(c);
            Sfx.Play(Sfx.Bark, 0.6f);
            G.Toast($"{Name} is digging at something!");
            return;
        }
    }

    public void DugUp(DigSpot d) { if (dig == d) dig = null; }

    void Wander(float dt)
    {
        // at camp: lie around near home, get up and potter about now and then
        Vector3 h = Home;
        float ph = Mathf.Repeat(animT, 14f);
        Vector3 goal = ph < 9f ? h : h + new Vector3(Mathf.Sin(animT * 0.3f) * 2.5f, 0, Mathf.Cos(animT * 0.23f) * 2f);
        if (ph < 9f && (transform.position - h).magnitude < 0.6f) { Lie(true); return; }
        Move(goal, 2.5f, dt);
    }

    void Move(Vector3 goal, float spd, float dt)
    {
        Vector3 to = goal - transform.position; to.y = 0;
        Vector3 want = to.magnitude > 0.4f ? to.normalized * Mathf.Min(spd, to.magnitude * 4f) : Vector3.zero;
        vel = Vector3.MoveTowards(vel, want, 30f * dt);
        Vector3 np = Obstacles.Resolve(transform.position + vel * dt, 0.35f);
        var area = World.AreaAt(transform.position);
        np = area != null ? area.Clamp(np, 0.5f) : np;
        np.y = 0;
        transform.position = np;
        Animate(vel, dt);
    }

    bool lying;
    void Lie(bool on)
    {
        if (on == lying && on) { rig.root.localPosition = new Vector3(0, -0.2f + Mathf.Sin(animT * 1.5f) * 0.01f, 0); return; }
        lying = on;
        rig.legL.localEulerAngles = rig.legR.localEulerAngles = on ? new Vector3(80, 0, 0) : Vector3.zero;
        rig.root.localPosition = on ? new Vector3(0, -0.2f, 0) : Vector3.zero;
    }

    void Animate(Vector3 v, float dt)
    {
        if (lying) return;
        bool moving = v.sqrMagnitude > 0.2f;
        float sw = moving ? Mathf.Sin(animT * 16f) * 35f : 0f;
        rig.legL.localEulerAngles = new Vector3(sw, 0, 0);
        rig.legR.localEulerAngles = new Vector3(-sw, 0, 0);
        Vector3 face = target != null ? target.transform.position - transform.position : v;
        face.y = 0;
        if (face.sqrMagnitude > 0.01f) rig.root.rotation = Quaternion.Slerp(rig.root.rotation, Quaternion.LookRotation(face), 10f * dt);
        rig.root.localPosition = pup != null ? Vector3.zero : new Vector3(0, moving ? Mathf.Abs(Mathf.Sin(animT * 16f)) * 0.05f : 0, 0); // the model steps by itself
    }
}

// a patch of dirt Scout dug up. dig it out for a little something (sometimes a relic)
public class DigSpot : Interactable
{
    float life = 120f;
    public static DigSpot Make(Vector3 p)
    {
        var t = Art.Node("Dig spot", GameManager.I.world.Root, p);
        Art.P(PrimitiveType.Sphere, t, new Vector3(0, -0.05f, 0), new Vector3(1.1f, 0.3f, 0.9f), Art.Hex("#6B4F33"));
        for (int i = 0; i < 4; i++) Art.P(PrimitiveType.Sphere, t, new Vector3(Random.Range(-0.7f, 0.7f), 0.02f, Random.Range(-0.6f, 0.6f)), Vector3.one * 0.18f, Art.Hex("#5A4028"));
        Art.P(PrimitiveType.Cube, t, new Vector3(0, 0.6f, 0), new Vector3(0.08f, 0.35f, 0.08f), HUD.Gold, false, 1.5f); // a little "!" so you can spot it
        Art.P(PrimitiveType.Cube, t, new Vector3(0, 0.33f, 0), new Vector3(0.08f, 0.08f, 0.08f), HUD.Gold, false, 1.5f);
        var d = t.gameObject.AddComponent<DigSpot>();
        d.range = 2f;
        return d;
    }

    public override string Prompt => $"Dig up what {Dog.Name} found";
    public override void Interact(Player p)
    {
        var S = G.S;
        int z = World.ZoneAt(transform.position.z);
        Res[] pool = z == 0 ? new[] { Res.Wood, Res.Stone, Res.Scrap } : z == 1 ? new[] { Res.Wood, Res.Fiber, Res.Iron } : z == 2 ? new[] { Res.Scrap, Res.Copper, Res.Iron } : z == 3 ? new[] { Res.Coal, Res.Iron, Res.Crystal } : new[] { Res.Crystal, Res.Gold, Res.Copper };
        var r = pool[Random.Range(0, pool.Length)];
        int n = r == Res.Crystal || r == Res.Gold ? Random.Range(2, 5) : Random.Range(5, 11);
        if (!G.AddCarried(r, n, false)) G.AddStored(r, n);
        string got = $"{n} {Data.ResNames[(int)r]}";
        float x = Random.value;
        if (x < 0.3f) { S.items[(int)Item.CannedFood]++; got += ", Canned Food"; }
        else if (x < 0.5f) { S.items[(int)Item.Arrow] += 6; got += ", 6 Arrows"; }
        else if (x < 0.62f) { S.items[(int)Item.Bandage]++; got += ", a Bandage"; }
        else if (x < 0.7f) { S.items[(int)Item.Hide]++; got += ", a Hide"; }
        foreach (var part in Data.Parts) if (G.GivePart(part, 0.05f, transform.position)) break;
        G.collections.TryRelic(0.12f, transform.position);
        S.AddStat("digs");
        G.Toast("Dug up " + got + "!");
        Sfx.Play(Sfx.Dig, 0.7f);
        Fx.Burst(transform.position + Vector3.up * 0.3f, Art.Hex("#6B4F33"), 16, 3f);
        if (Dog.I != null) Dog.I.DugUp(this);
        Destroy(gameObject);
    }

    void Update()
    {
        if (G.Blocked) return;
        life -= Time.deltaTime;
        transform.GetChild(transform.childCount - 2).localPosition = new Vector3(0, 0.6f + Mathf.Sin(Time.time * 4f) * 0.06f, 0);
        if (life <= 0) { if (Dog.I != null) Dog.I.DugUp(this); Destroy(gameObject); }
    }
}
