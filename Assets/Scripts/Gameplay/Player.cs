using UnityEngine;

public class Player : MonoBehaviour
{
    public float speed = 6.5f, maxHealth = 100f;
    public float health;
    public bool dead;
    public Vehicle driving; // v0.37: in the truck
    public Vector3 aimDir = Vector3.forward;
    public Interactable focusInteract;
    public ResourceNode focusNode;
    public bool gathering;

    CharacterController cc;
    Models.Rig rig;
    GameObject held, held2;
    Transform handL;
    string heldKey = "";
    float vy, attackCd, gatherTimer, swing, deadTimer, animT, hurtT, recoil, lean, bank, prevYaw, mouseIdle = 99f, deathT, popT = 1f;
    Vector3 vel, lead, lastMouse;
    readonly Gait gait = new Gait();

    // sprint: Shift on PC, push the joystick past its ring on phones. Stamina runs out, then recovers.
    public const float SprintMult = 1.35f, SprintTime = 3.5f, RecoverTime = 4.5f;
    public float stamina = 1f;
    public bool Sprinting { get; private set; }
    Vector3 safeSpot = World.BaseCenter;
    float staminaDelay;
    bool winded;

    GameManager G => GameManager.I;
    public Item Weapon => (Item)G.S.weapon;

    void Awake()
    {
        transform.position = StartSpot() + Vector3.up * 0.05f;
        safeSpot = transform.position;
        cc = gameObject.AddComponent<CharacterController>();
        cc.height = 1.6f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0, 0.8f, 0);
        cc.stepOffset = 0.4f;
        BuildModel();
        health = G.S.health > 0 ? G.S.health : maxHealth;
        if (G.S.weapon != 0 && !G.Has(Weapon)) G.S.weapon = 0;
    }

    // where you were when you saved, unless that place isn't there anymore: the Sinkhole is rebuilt for every
    // run, so quitting down there used to drop you into empty space on the next load. Now you wake up at camp (v0.24)
    Vector3 StartSpot()
    {
        var p = new Vector3(G.S.px, 0, G.S.pz);
        p = World.AreaAt(p) != null || Mathf.Abs(p.x) <= World.HalfW + 80f ? p : World.BaseCenter;
        // v0.40: the zones were laid out again; saved where a wall or block stands now: step out of it
        if (World.AreaAt(p) == null && !World.InsideBuilding(p, 0f))
        {
            var q = Obstacles.Resolve(p, 0.5f);
            if ((q - p).sqrMagnitude > 0.0001f) p = Obstacles.Resolve(q, 0.5f);
        }
        // saved while driving: wake up next to the truck, not inside it (v0.37)
        if (Vehicle.I != null && (p - Vehicle.I.transform.position).magnitude < 2.4f) p = Vehicle.I.transform.position + Vehicle.I.transform.right * 2.6f;
        return p;
    }

    public void BuildModel()
    {
        if (rig != null) Destroy(rig.root.gameObject);
        var S = G.S;
        rig = Models.Character(transform, Models.Skins[S.skin % Models.Skins.Length], Models.Shirts[S.shirt % Models.Shirts.Length],
            Models.Pants[S.pants % Models.Pants.Length], Models.Hairs[S.hair % Models.Hairs.Length]);
        handL = Art.Node("HandL", rig.armL, rig.hand.localPosition);
        modelOn = NewArt.Apply(rig.root, S.body == 1 ? "PlayerGirl" : "Player", follow: rig.body) != null;
        pup = Puppet.Of(rig);
        if (pup != null) pup.loco = 0.35f; // the root already leans and banks; the model adds a little waddle
        if (lamp == null) { lamp = Art.PointLight(transform, new Vector3(0, 2.2f, 0.3f), new Color(1f, 0.85f, 0.6f), 8f, 1.4f); lamp.enabled = false; }
        heldKey = "";
        gearKey = "";
    }

    // what you're wearing shows on your character
    string gearKey = "";
    Transform gearVis;
    Puppet pup; // v0.31: swings, flinches and steps for the one-piece model
    bool modelOn; // wearing the new 3D model: armour pieces are hidden (they were made for the blocky body)
    void UpdateGear()
    {
        var S = G.S;
        string key = $"{S.gear[0]}_{S.gear[1]}_{S.gear[2]}";
        if (key == gearKey && gearVis != null) return;
        gearKey = key;
        if (gearVis != null) Destroy(gearVis.gameObject);
        foreach (var leg in new[] { rig.legL, rig.legR }) { var b = leg.Find("GearBoot"); if (b != null) Destroy(b.gameObject); }
        gearVis = Art.Node("Gear", rig.root, Vector3.zero);
        for (int slot = 0; slot < 3; slot++)
        {
            var g = Data.GearOf((Item)S.gear[slot]);
            if (g != null && G.Has(g.item)) Models.GearPiece(gearVis, rig, g.slot, g.tier);
        }
        if (modelOn)
        {
            foreach (var r in gearVis.GetComponentsInChildren<Renderer>()) r.enabled = false;
            foreach (var leg in new[] { rig.legL, rig.legR }) { var b = leg.Find("GearBoot"); if (b != null) foreach (var r in b.GetComponentsInChildren<Renderer>()) r.enabled = false; }
        }
    }

    Light lamp; // a little light of your own in caves (much bigger with the Miner's Lamp)
    void UpdateLamp()
    {
        bool cave = World.InCave(transform.position);
        lamp.enabled = cave;
        if (!cave) return;
        bool good = G.Has(Item.MinersLamp);
        lamp.range = good ? 15f : 7.5f;
        lamp.intensity = good ? 2.2f : 1.3f;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        animT += dt;
        if (lamp != null) UpdateLamp();
        if (rig != null) UpdateGear();
        if (dead)
        {
            deadTimer -= dt;
            AnimateDeath(dt);
            if (deadTimer <= 0) Respawn();
            return;
        }

        if (driving != null) { RideAlong(dt); return; }
        bool blocked = G.Blocked;
        Vector2 mv = blocked ? Vector2.zero : GameInput.Move;
        Vector3 move = new Vector3(mv.x, 0, mv.y);
        if (move.sqrMagnitude > 1f) move = move.normalized;
        UpdateSprint(move, blocked, dt);
        // ease into and out of running instead of snapping to full speed
        Vector3 want = move * speed * (Sprinting ? SprintMult : 1f) * (1f + G.GearSpeed);
        float accel = want.sqrMagnitude >= vel.sqrMagnitude ? 38f : 26f;
        vel = Vector3.MoveTowards(vel, want, accel * dt);
        vy = cc.isGrounded ? -1f : vy - 20f * dt;
        cc.Move((vel + Vector3.up * vy) * dt);
        // safety net: if you ever slip through the ground, pop back to the last solid spot
        if (cc.isGrounded && transform.position.y > -0.5f) safeSpot = transform.position;
        if (transform.position.y < -4f) { Teleport(safeSpot); vy = 0; vel = Vector3.zero; Debug.LogWarning("fell through the ground, put back at " + safeSpot); }
        gait.Tick(transform.position, dt, speed);
        // camera leans a little ahead of where you're going
        lead = Vector3.Lerp(lead, vel * 0.28f, 1f - Mathf.Exp(-3f * dt));
        G.cam.lead = lead;

        if (!blocked) TickBuffs(dt);
        UpdateAim(move, blocked);
        FindFocus();
        gathering = false;
        attackCd -= dt;

        if (!blocked && !G.hud.BuildMode)
        {
            if (GameInput.InteractDown && focusInteract != null) focusInteract.Interact(this);
            if (GameInput.WeaponNextDown) CycleWeapon();
            if (GameInput.AmmoDown) CycleAmmo();
            if (GameInput.HealDown) UseHeal();
            for (int i = 0; i < Hotbar.Slots; i++) if (GameInput.Down(KeyCode.Alpha1 + i)) Hotbar.Use(i); // v0.26: the quick slots
            if ((noticeT -= Time.deltaTime) <= 0) { noticeT = 0.5f; Hotbar.Noticed(); }

            bool overUI = !GameInput.UsingTouch && !GameInput.PadActive && G.hud.PointerOverUI(GameInput.MousePos);
            bool attack = GameInput.AttackHeld && !overUI;
            // clicking near a tree with no enemy around = gather, so PC players can just click stuff
            if (attack && focusNode != null && !GameInput.UsingTouch && Enemy.NearestTo(transform.position, 6f) == null) Gather(dt);
            else if (attack) { if (attackCd <= 0) Attack(); }
            else if (GameInput.GatherHeld) Gather(dt);
        }
        UpdateAimGuide(blocked);

        Animate(move, dt);
    }

    void UpdateSprint(Vector3 move, bool blocked, float dt)
    {
        bool want = !blocked && GameInput.SprintHeld && move.sqrMagnitude > 0.25f && !gathering;
        if (stamina <= 0f) winded = true;              // ran out: have to catch your breath first
        if (winded && stamina > 0.35f) winded = false;
        Sprinting = want && !winded && stamina > 0f;
        if (Sprinting)
        {
            if (!DevTools.God) stamina = Mathf.Max(0f, stamina - dt / (SprintTime * (G.S.buffSprint > 0 ? 2f : 1f)));
            staminaDelay = 0.8f;
        }
        else if ((staminaDelay -= dt) <= 0f) stamina = Mathf.Min(1f, stamina + dt / RecoverTime);
    }

    void UpdateAim(Vector3 move, bool blocked)
    {
        Vector3 aim = aimDir;
        if (GameInput.UsingTouch)
        {
            var a = GameInput.touchAim;
            if (a.sqrMagnitude > 0.04f) aim = new Vector3(a.x, 0, a.y);
            else if (move.sqrMagnitude > 0.01f) aim = move;
        }
        else if (GameInput.PadActive)
        {
            // controller: right stick aims, otherwise face where you walk
            var a = GameInput.PadAim;
            if (a.sqrMagnitude > 0.04f) aim = new Vector3(a.x, 0, a.y);
            else if (move.sqrMagnitude > 0.01f) aim = move;
        }
        else if (!blocked)
        {
            Ray r = G.cam.Cam.ScreenPointToRay(GameInput.MousePos);
            var pl = new Plane(Vector3.up, transform.position);
            if (pl.Raycast(r, out float d))
            {
                Vector3 dd = r.GetPoint(d) - transform.position; dd.y = 0;
                if (dd.sqrMagnitude > 0.05f) aim = dd;
            }
        }
        // v0.31: turn toward the new aim quickly but smoothly (sticks and the mouse used to snap)
        if (aim.sqrMagnitude > 0.0001f)
        {
            float k = GameInput.UsingTouch || GameInput.PadActive ? 16f : 26f;
            aimDir = Vector3.Slerp(aimDir, aim.normalized, 1f - Mathf.Exp(-k * Time.deltaTime)).normalized;
        }
    }

    void FindFocus()
    {
        focusNode = null;
        float best = float.MaxValue;
        Vector3 p = transform.position;
        // (distance first: it's cheap, and "is it usable right now?" can mean looking up flags)
        foreach (var n in ResourceNode.All)
        {
            Vector3 d = n.transform.position - p; d.y = 0;
            float m = d.sqrMagnitude, lim = n.radius + 1.3f;
            if (m >= lim * lim || m >= best * best) continue;
            if (!n.Active) continue;
            m = Mathf.Sqrt(m);
            if (!Obstacles.Blocked(p, n.transform.position)) { best = m; focusNode = n; }
        }
        focusInteract = null;
        best = float.MaxValue;
        foreach (var it in Interactable.All)
        {
            Vector3 d = it.transform.position - p; d.y = 0;
            float m = d.sqrMagnitude;
            if (m >= it.range * it.range || m >= best * best) continue;
            if (!it.Available) continue;
            best = Mathf.Sqrt(m); focusInteract = it;
        }
    }

    float GatherSpeed(ResourceNode n)
    {
        // hits per second-ish: by hand is slow, tools help but don't make it instant
        float tool = 1.6f; // berries: quick picking
        if (!n.berries)
        {
            if (n.res == Res.Wood) tool = new[] { 0.82f, 1.25f, 1.75f, 2.2f }[G.AxeTier];
            else if (n.res == Res.Crystal) tool = G.PickTier >= 3 ? 1.1f : 0.8f;
            else if (n.res != Res.Fiber) tool = new[] { 0.65f, 1.15f, 1.65f, 2.1f }[G.PickTier] * (Data.IsOre(n.res) ? 0.75f : 1f); // ore is tougher than stone
            else tool = 1.4f; // fiber pulls up fast by hand
        }
        return tool * (1f + 0.04f * (G.Level(n.res) - 1)) * (G.S.buffGather > 0 ? 1.3f : 1f);
    }

    void Gather(float dt)
    {
        if (focusNode == null) return;
        gathering = true;
        Vector3 d = focusNode.transform.position - transform.position; d.y = 0;
        if (d.sqrMagnitude > 0.01f) aimDir = d.normalized;
        if (focusNode.res == Res.Crystal && G.PickTier < 2) { G.hud.ToastOnce("You need a Metal Pickaxe to mine crystal"); return; }
        if (focusNode.res == Res.Gold && G.PickTier < 2) { G.hud.ToastOnce("You need a Metal Pickaxe to mine gold"); return; }
        if (Data.IsOre(focusNode.res) && G.PickTier < 1) { G.hud.ToastOnce("You need a pickaxe to mine ore"); return; }

        gatherTimer -= dt * GatherSpeed(focusNode);
        if (gatherTimer > 0) return;
        gatherTimer = 1.15f;
        swing = 1f;
        pup?.Attack(Puppet.Move.Swing, 0.06f, 0.5f, false);

        if (!focusNode.berries && !G.AddCarried(focusNode.res, 1))
        {
            G.hud.ToastOnce("Backpack full! Drop it off at the Stash in camp.");
            G.hud.BagBonk(); // v0.43: the backpack row shakes red and you hear it, every time
            return;
        }
        Color chip = focusNode.berries ? new Color(0.9f, 0.2f, 0.3f) : Data.ResColors[(int)focusNode.res];
        Fx.Burst(focusNode.transform.position + Vector3.up * 0.9f, chip, 4, 2.5f);
        if (focusNode.amount == 1) Fx.Burst(focusNode.transform.position + Vector3.up * 0.8f, chip, 12, 4f);
        Sfx.Play(focusNode.berries || focusNode.res == Res.Fiber ? Sfx.Pick : focusNode.res == Res.Wood ? Sfx.Chop : Sfx.Mine, 0.5f);
        // v0.43: a chip hops into your backpack, and repeated "+1 Wood" pops add up into one "+3 Wood"
        Fx.Fly(focusNode.transform.position + Vector3.up * 0.9f, transform, chip);
        if (focusNode.berries)
        {
            G.S.items[(int)Item.Berries]++;
            G.hud.PopupAdd(transform.position, "Berries", new Color(1f, 0.4f, 0.45f));
        }
        else G.hud.PopupAdd(transform.position, Data.ResNames[(int)focusNode.res], Data.ResColors[(int)focusNode.res]);
        if (focusNode.res == Res.Wood && !focusNode.berries && focusNode.zone == 1) G.GivePart(Item.YewStave, 0.02f, transform.position);
        focusNode.Hit(transform.position);
    }

    void Attack()
    {
        var w = Data.Weapon(Weapon);
        attackCd = w.rate;
        swing = 1f;
        aimDir = AssistedAim(w, out _); // soft aim assist: snaps to an enemy close to where you point
        pup?.Attack(w.ranged ? Puppet.Move.Shoot : Puppet.Move.Swing, w.ranged ? 0.03f : 0.06f, w.ranged ? 0.5f : 0.75f, false);
        if (w.ranged)
        {
            if (G.Has(Item.Grip)) attackCd *= 0.8f;
            var ammo = AmmoFor(w);
            if (G.S.items[(int)ammo] <= 0) { G.hud.ToastOnce($"Out of {Data.Name(ammo)}! Rook can make more."); return; }
            G.S.items[(int)ammo]--;
            Color c = ammo == Item.FireArrow ? Art.Hex("#FF7A2A") : ammo == Item.PoisonArrow ? Art.Hex("#7ED957") : ammo == Item.CrystalBullet ? Models.Crystal
                : w.ammo == Item.Arrow ? Art.Hex("#E8D8B0") : w.ammo == Item.CrystalCell ? Models.Crystal : Art.Hex("#FFD24A");
            float dmg = w.dmg * DamageMult * (ammo == Item.CrystalBullet ? 1.3f : 1f);
            int fx = ammo == Item.FireArrow ? 1 : ammo == Item.PoisonArrow ? 2 : 0;
            Projectile.Spawn(transform.position + Vector3.up * 0.9f + aimDir * 0.7f, aimDir, w.projSpeed, dmg, w.range * (G.Has(Item.Scope) ? 1.35f : 1f), c, w.crystal || ammo == Item.CrystalBullet, fx);
            recoil = 1f;
            Sfx.Play(Sfx.Shoot, 0.45f);
            return;
        }
        Vector3 c0 = transform.position + aimDir * (w.range * 0.55f);
        bool hitAny = false;
        for (int i = Enemy.All.Count - 1; i >= 0; i--)
        {
            if (i >= Enemy.All.Count) continue;
            var e = Enemy.All[i];
            Vector3 d = e.transform.position - c0; d.y = 0;
            bool edge = G.Has(Item.CrystalEdge);
            if (d.magnitude <= w.range * 0.6f + e.radius && !Obstacles.Blocked(transform.position, e.transform.position)) { e.Damage(w.dmg * DamageMult * (edge ? 1.1f : 1f), true, w.crystal || edge); hitAny = true; }
        }
        if (!hitAny) Sfx.Play(Sfx.Swing, 0.35f);
        else G.cam.Kick(aimDir, 0.09f); // v0.43: you feel the blow land
    }

    // special ammo: the bow takes normal / fire / poison arrows, the pistol normal / crystal bullets (X or tap the ammo count)
    public Item AmmoFor(WeaponInfo w)
    {
        if (w.ammo == Item.Arrow) return G.S.arrowType == 1 ? Item.FireArrow : G.S.arrowType == 2 ? Item.PoisonArrow : Item.Arrow;
        if (w.ammo == Item.Bullet) return G.S.bulletType == 1 ? Item.CrystalBullet : Item.Bullet;
        return w.ammo;
    }

    public void CycleAmmo()
    {
        var w = Data.Weapon(Weapon);
        if (!w.ranged) return;
        if (w.ammo == Item.Arrow)
        {
            for (int k = 1; k <= 3; k++)
            {
                int t = (G.S.arrowType + k) % 3;
                var it = t == 1 ? Item.FireArrow : t == 2 ? Item.PoisonArrow : Item.Arrow;
                if (t == 0 || G.Has(it)) { G.S.arrowType = t; G.hud.ToastOnce("Using " + Data.Name(it)); return; }
            }
        }
        else if (w.ammo == Item.Bullet)
        {
            int t = G.S.bulletType == 0 && G.Has(Item.CrystalBullet) ? 1 : 0;
            G.S.bulletType = t;
            G.hud.ToastOnce("Using " + Data.Name(t == 1 ? Item.CrystalBullet : Item.Bullet));
        }
    }

    public void SelectWeapon(Item i)
    {
        if (i != Item.None && !G.Has(i)) return;
        G.S.weapon = (int)i;
    }

    public void CycleWeapon()
    {
        int cur = System.Array.IndexOf(Data.Weapons, Weapon);
        for (int k = 1; k <= Data.Weapons.Length; k++)
        {
            var next = Data.Weapons[(cur + k) % Data.Weapons.Length];
            if (next == Item.None || G.Has(next)) { G.S.weapon = (int)next; G.hud.ToastOnce("Equipped " + Data.Name(next)); return; }
        }
    }

    float noticeT;
    // F: eat the food you picked for F in the backpack (or, if that's run out / not picked, the first food you have)
    public void UseHeal()
    {
        if (health >= maxHealth) { G.hud.ToastOnce("Already at full health"); return; }
        var it = Hotbar.QuickFood();
        if (it == Item.None) { G.hud.ToastOnce("No food or meds! Pick berries or craft bandages."); return; }
        if (G.S.quickFood >= 0 && (int)it != G.S.quickFood) G.hud.ToastOnce($"Out of {Data.Name((Item)G.S.quickFood)} - ate {Data.Name(it)} instead");
        Eat(it);
    }

    // eat / use one food or med item: heals, and some meals give a buff
    public float regen;
    public bool Eat(Item it)
    {
        if (!G.Has(it)) return false;
        G.S.items[(int)it]--;
        Heal(Data.Heal(it));
        var S = G.S;
        switch (it)
        {
            case Item.BerryJuice: S.buffSprint = 180f * G.FoodBuffMult; break;
            case Item.BerryPie: regen = 20f * G.FoodBuffMult; break;
            case Item.MeatSkewer: S.buffDmg = 180f * G.FoodBuffMult; break;
            case Item.Stew: S.buffGather = 300f * G.FoodBuffMult; break;
            case Item.PumpkinPie: S.buffGather = Mathf.Max(S.buffGather, 240f * G.FoodBuffMult); S.buffSprint = Mathf.Max(S.buffSprint, 240f * G.FoodBuffMult); break;
            case Item.HerbalTea: regen = 25f * G.FoodBuffMult; break;
        }
        bool med = it == Item.Bandage || it == Item.Medkit || it == Item.Tonic;
        Sfx.Play(med ? Sfx.Heal : Sfx.Crunch, med ? 0.6f : 0.5f);
        Fx.Burst(transform.position + Vector3.up, new Color(0.5f, 1f, 0.6f), 8, 2f);
        G.hud.Popup(transform.position, "+" + Data.Heal(it) + " HP", new Color(0.4f, 1f, 0.5f));
        var buff = Data.FoodBuff(it);
        if (buff != null) G.Toast($"{Data.Name(it)}: {buff}");
        return true;
    }

    void TickBuffs(float dt)
    {
        var S = G.S;
        S.buffSprint = Mathf.Max(0, S.buffSprint - dt);
        S.buffDmg = Mathf.Max(0, S.buffDmg - dt);
        S.buffGather = Mathf.Max(0, S.buffGather - dt);
        S.fedTime = Mathf.Max(0, S.fedTime - dt);
        if (regen > 0) { regen -= dt; Heal(2f * dt); }
        if (health < maxHealth && !dead && World.InBase(transform.position, 2f) && G.HasPerk("priya")) Heal(1.5f * dt); // Priya patches you up at camp
    }

    public void Swing() { swing = 1f; }

    public float DamageMult => G.S.buffDmg > 0 ? 1.25f : 1f;

    // aim help -----------------------------------------------------------------
    // a faint line shows where you'll shoot / swing; shots bend a little toward an enemy near the line
    Transform aimLine, aimDot;
    Vector3 shownDir;
    Material lineMat, dotMat, lockMat, snowLineMat, snowDotMat, snowLockMat;
    public bool AimOnSnow { get; private set; }
    public Enemy aimTarget;

    public Vector3 AssistedAim(WeaponInfo w, out Enemy target)
    {
        target = null;
        float cone = w.ranged ? (GameInput.UsingTouch || GameInput.PadActive ? 16f : 10f) : 55f; // v0.31: a bit wider
        float reach = w.ranged ? w.range : w.range * 1.3f + 0.6f;
        float best = cone;
        foreach (var e in Enemy.All)
        {
            Vector3 d = e.transform.position - transform.position; d.y = 0;
            float dist = d.magnitude;
            if (dist > reach + e.radius || dist < 0.05f) continue;
            float ang = Vector3.Angle(aimDir, d);
            if (ang < best && !Obstacles.Blocked(transform.position, e.transform.position)) { best = ang; target = e; }
        }
        if (target == null) return aimDir;
        Vector3 t = target.transform.position - transform.position; t.y = 0;
        return t.normalized;
    }

    void UpdateAimGuide(bool blocked)
    {
        if (aimLine == null)
        {
            lineMat = Art.FadeMat(Art.Mat(Color.white)); Art.SetAlpha(lineMat, 0.28f);
            dotMat = Art.FadeMat(Art.Mat(Color.white)); Art.SetAlpha(dotMat, 0.45f);
            lockMat = Art.FadeMat(Art.Mat(new Color(1f, 0.35f, 0.3f))); Art.SetAlpha(lockMat, 0.6f);
            // v0.44 playtest ("the aiming should be red in snowy biomes, it's hard to see"): white on snow vanishes
            snowLineMat = Art.FadeMat(Art.Mat(new Color(0.9f, 0.12f, 0.1f))); Art.SetAlpha(snowLineMat, 0.5f);
            snowDotMat = Art.FadeMat(Art.Mat(new Color(0.9f, 0.12f, 0.1f))); Art.SetAlpha(snowDotMat, 0.7f);
            snowLockMat = Art.FadeMat(Art.Mat(new Color(1f, 0.55f, 0.05f))); Art.SetAlpha(snowLockMat, 0.8f);
            aimLine = Art.P(PrimitiveType.Cube, G.world.Root, Vector3.zero, Vector3.one, Color.white).transform;
            aimDot = Art.P(PrimitiveType.Cylinder, G.world.Root, Vector3.zero, new Vector3(0.38f, 0.01f, 0.38f), Color.white).transform;
            aimLine.name = "AimLine"; aimDot.name = "AimDot";
            foreach (var r in new[] { aimLine.GetComponent<Renderer>(), aimDot.GetComponent<Renderer>() })
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            aimLine.GetComponent<Renderer>().sharedMaterial = lineMat;
        }
        bool aiming = GameInput.UsingTouch ? GameInput.touchAim.sqrMagnitude > 0.04f : GameInput.PadActive ? GameInput.PadAim.sqrMagnitude > 0.04f || GameInput.AttackHeld : mouseIdle < 2f || GameInput.AttackHeld;
        bool show = !blocked && !dead && !gathering && Weapon != Item.None && aiming && !G.hud.BuildMode;
        aimLine.gameObject.SetActive(show);
        aimDot.gameObject.SetActive(show);
        aimTarget = null;
        if (!show) return;

        var w = Data.Weapon(Weapon);
        Vector3 dir = AssistedAim(w, out aimTarget);
        AimOnSnow = World.Snowy(transform.position);
        aimLine.GetComponent<Renderer>().sharedMaterial = AimOnSnow ? snowLineMat : lineMat;
        // the guide glides to a locked-on enemy instead of jumping there
        shownDir = shownDir.sqrMagnitude < 0.5f ? dir : Vector3.Slerp(shownDir, dir, 1f - Mathf.Exp(-14f * Time.deltaTime)).normalized;
        dir = shownDir;
        Vector3 from = transform.position + Vector3.up * 0.06f + dir * 0.5f;
        float len = Mathf.Max(0.5f, (w.ranged ? w.range : w.range * 0.9f) - 0.5f);
        if (aimTarget != null) len = Mathf.Min(len, Vector3.Distance(transform.position, aimTarget.transform.position) - 0.5f);
        // stop the line at walls (shots stop there too)
        if (Obstacles.Blocked(from, from + dir * len))
        {
            float lo = 0, hi = len;
            for (int i = 0; i < 8; i++) { float m = (lo + hi) / 2; if (Obstacles.Blocked(from, from + dir * m)) hi = m; else lo = m; }
            len = Mathf.Max(0.3f, lo);
        }
        aimLine.position = from + dir * (len / 2f);
        aimLine.rotation = Quaternion.LookRotation(dir);
        aimLine.localScale = new Vector3(w.ranged ? 0.13f : 0.2f, 0.02f, len); // v0.31: wider, easier to see
        aimDot.position = from + dir * len + Vector3.up * 0.01f;
        aimDot.GetComponent<Renderer>().sharedMaterial = aimTarget != null ? (AimOnSnow ? snowLockMat : lockMat) : (AimOnSnow ? snowDotMat : dotMat);
        aimDot.localScale = aimTarget != null ? new Vector3(0.55f, 0.01f, 0.55f) : new Vector3(0.38f, 0.01f, 0.38f);
    }

    public void Heal(float amt) { health = Mathf.Min(maxHealth, health + amt); }

    // from: where the blow came from (the model flinches away from it); left out = from the front
    public void Damage(float dmg, Vector3 from = default)
    {
        if (dead || G.Blocked || DevTools.God || G.hud.BuildMode) return; // nothing hurts you while you're in build mode
        dmg *= 1f - G.ArmorReduction;
        health -= dmg;
        hurtT = 1f;
        pup?.Hit(from == default ? transform.position + rig.root.forward : from, 0.9f);
        G.cam.Shake(Settings.Shake ? 0.15f : 0f);
        G.hud.Hurt();
        Sfx.Play(Sfx.Hurt, 0.5f);
        if (Settings.DamageNumbers) G.hud.Popup(transform.position, "-" + Mathf.RoundToInt(dmg), new Color(1f, 0.3f, 0.3f));
        if (health <= 0) Die();
    }

    void Die()
    {
        if (driving != null) driving.Exit(); // thrown out of the truck
        dead = true;
        health = 0;
        deadTimer = 3f;
        deathT = 0f;
        vel = Vector3.zero;
        if (G.InArena) { deadTimer = 99f; G.arena.PlayerDown(); G.Toast("Down! The storm wins this time."); return; } // the arena sends you home itself; nothing is lost
        if (G.S.difficulty == 0) { G.Toast("You got knocked out! (Cozy: you keep everything you were carrying.)"); return; }
        int arrows = G.S.items[(int)Item.Arrow] / 2, bullets = G.S.items[(int)Item.Bullet] / 2;
        G.S.items[(int)Item.Arrow] -= arrows;
        G.S.items[(int)Item.Bullet] -= bullets;
        G.world.SpawnLootBag(transform.position, G.S.carried, arrows, bullets);
        for (int i = 0; i < Data.ResCount; i++) G.S.carried[i] = 0;
        deathT = 0f;
        vel = Vector3.zero;
        G.Toast("You got knocked out! Your loot bag was dropped where you fell.");
    }

    // back on your feet where you are (leaving the arena)
    public void Revive(float hp)
    {
        dead = false;
        health = Mathf.Clamp(hp, 1f, maxHealth);
        rig.root.localEulerAngles = Vector3.zero;
        rig.root.localPosition = Vector3.zero;
        popT = 0f;
    }

    void Respawn()
    {
        dead = false;
        health = maxHealth;
        rig.root.localEulerAngles = Vector3.zero;
        rig.root.localPosition = Vector3.zero;
        Teleport(World.ZoneEntry(0));
        popT = 0f;
    }

    // v0.37: you sit in the truck; it does the moving
    public void SetDriving(Vehicle v, bool on)
    {
        driving = on ? v : null;
        vel = Vector3.zero;
        cc.enabled = !on;
        if (rig != null) rig.root.gameObject.SetActive(!on);
        if (on) { focusInteract = null; focusNode = null; }
    }

    void RideAlong(float dt)
    {
        transform.position = driving.Seat;
        safeSpot = driving.transform.position;
        lead = Vector3.Lerp(lead, driving.Forward * driving.speed * 0.45f, 1f - Mathf.Exp(-3f * dt));
        G.cam.lead = lead;
        if (!G.Blocked) TickBuffs(dt);
        if (!G.Blocked && !G.hud.BuildMode && GameInput.InteractDown) driving.Exit();
    }

    public void Teleport(Vector3 p)
    {
        if (driving != null && ((World.AreaAt(p) != null && World.AreaAt(p).cave) || (World.AreaAt(p) == null && Mathf.Abs(p.x) > World.HalfW + 80f))) driving.Exit(); // caves, the arena: the truck stays parked outside
        if (driving != null) { driving.MoveTo(p); transform.position = driving.Seat; safeSpot = p; vel = Vector3.zero; lead = Vector3.zero; if (G.cam != null) { G.cam.lead = Vector3.zero; G.cam.Snap(); } return; } // the truck comes along
        cc.enabled = false;
        transform.position = p + Vector3.up * 0.05f;
        cc.enabled = true;
        safeSpot = p;
        vel = Vector3.zero;
        lead = Vector3.zero;
        if (G.cam != null) G.cam.lead = Vector3.zero;
        gait.Reset(transform.position);
        G.cam.Snap();
    }

    void AnimateDeath(float dt)
    {
        // tip over with a little bounce instead of snapping flat
        deathT = Mathf.Min(1f, deathT + dt / 0.45f);
        float k = deathT < 0.75f ? Mathf.Pow(deathT / 0.75f, 2f) : 1f - Mathf.Sin((deathT - 0.75f) / 0.25f * Mathf.PI) * 0.06f;
        rig.root.localRotation = Quaternion.Euler(0, rig.root.localEulerAngles.y, 0) * Quaternion.Euler(Mathf.Lerp(0, 88f, k), 0, 0);
        rig.root.localPosition = new Vector3(0, Mathf.Lerp(0, 0.22f, k), 0);
        rig.armL.localEulerAngles = new Vector3(-150f * k, 0, -20f * k);
        rig.armR.localEulerAngles = new Vector3(-150f * k, 0, 20f * k);
    }

    void Animate(Vector3 move, float dt)
    {
        float walk = gait.blend, sw = gait.Swing;
        bool moving = walk > 0.05f;

        // which way to face: the mouse while you use it, otherwise the way you walk
        Vector2 mp = GameInput.MousePos;
        if ((mp - (Vector2)lastMouse).sqrMagnitude > 4f) { mouseIdle = 0f; lastMouse = mp; } else mouseIdle += dt;
        bool useAim = gathering || swing > 0 || recoil > 0 || GameInput.AttackHeld || (GameInput.PadActive ? GameInput.PadAim.sqrMagnitude > 0.04f : !GameInput.UsingTouch && mouseIdle < 1.5f);
        Vector3 face = useAim || vel.sqrMagnitude < 0.5f ? aimDir : vel;
        face.y = 0;

        hurtT = Mathf.Max(0, hurtT - dt * 4f);
        recoil = Mathf.Max(0, recoil - dt * 6f);
        swing = Mathf.Max(0, swing - dt * 3.5f);
        popT = Mathf.Min(1f, popT + dt / 0.35f);

        float yaw = rig.root.eulerAngles.y;
        if (face.sqrMagnitude > 0.001f)
        {
            float target = Quaternion.LookRotation(face).eulerAngles.y;
            yaw = Mathf.LerpAngle(yaw, target, 1f - Mathf.Exp(-14f * dt));
        }
        // bank into turns, lean forward when running, lean into a swing
        float yawRate = Mathf.DeltaAngle(prevYaw, yaw) / Mathf.Max(dt, 0.0001f);
        prevYaw = yaw;
        bank = Mathf.Lerp(bank, Mathf.Clamp(-yawRate * 0.025f, -12f, 12f) * walk, 1f - Mathf.Exp(-8f * dt));
        float strike = swing > 0 ? Mathf.Sin((1f - swing) * Mathf.PI) * 10f : 0f;
        lean = Mathf.Lerp(lean, walk * (Sprinting ? 16f : 9f), 1f - Mathf.Exp(-8f * dt));
        float idleSway = Mathf.Sin(animT * 1.3f) * 1.2f * (1f - walk);
        float roll = bank + gait.Sway * 3f + idleSway;
        rig.root.rotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(lean + strike - hurtT * 14f - recoil * 6f, 0, roll);

        // legs and arms follow the actual steps; walking backwards swings them the other way
        Vector3 fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        float dir = vel.sqrMagnitude > 0.5f && Vector3.Dot(vel.normalized, fwd) < -0.3f ? -1f : 1f;
        float leg = sw * 38f * dir;
        rig.legL.localEulerAngles = new Vector3(leg, 0, 0);
        rig.legR.localEulerAngles = new Vector3(-leg, 0, 0);
        float idleArm = Mathf.Sin(animT * 1.8f) * 3f * (1f - walk);
        rig.armL.localEulerAngles = new Vector3(-leg * 0.85f + idleArm, 0, Mathf.Lerp(-6f, -2f, walk));
        float arm;
        if (swing > 0)
        {
            // wind up, then a fast eased strike
            float ph = 1f - swing;
            if (ph < 0.25f) arm = Mathf.Lerp(-40f, -165f, ph / 0.25f);
            else { float k = (ph - 0.25f) / 0.75f; k = 1f - (1f - k) * (1f - k) * (1f - k); arm = Mathf.Lerp(-165f, 25f, k); }
        }
        else arm = Weapon != Item.None && !gathering ? -70f - recoil * 25f + sw * 6f : leg * 0.85f - idleArm;
        rig.armR.localEulerAngles = new Vector3(arm, 0, Mathf.Lerp(6f, 2f, walk));

        // a little hop on each step, breathing when still, a squash when you land a step, pop-in after respawning
        float breathe = 1f + Mathf.Sin(animT * 2.2f) * 0.018f * (1f - walk);
        float squash = 1f - Mathf.Pow(1f - gait.Bob, 4f) * 0.04f * walk;
        rig.body.localScale = new Vector3(0.62f * (2f - squash), 0.56f * breathe * squash, 0.4f);
        float pt = popT - 1f; // ease-out-back: grows from nothing, overshoots a touch, settles at 1
        rig.root.localScale = Vector3.one * (popT < 1f ? 1f + 2.70158f * pt * pt * pt + 1.70158f * pt * pt : 1f);
        rig.root.localPosition = new Vector3(0, gait.Bob * 0.08f, 0);

        // footsteps: quiet, a little louder when running
        if (gait.stepped && walk > 0.4f) Sfx.Play(Sfx.Step, Sprinting ? 0.16f : 0.09f);
        // soft dust puffs on footfalls when running
        if (gait.stepped && walk > 0.7f && (Sprinting || Random.value < 0.6f))
            Fx.Burst(transform.position + Vector3.up * 0.05f - fwd * 0.2f, new Color(0.78f, 0.7f, 0.56f), 2, 0.7f);

        // what's in our hand
        bool axe = gathering && focusNode != null && !focusNode.berries && focusNode.res == Res.Wood && G.AxeTier > 0;
        bool pick = gathering && focusNode != null && !focusNode.berries && focusNode.res != Res.Wood && focusNode.res != Res.Fiber && G.PickTier > 0;
        string key = axe ? "axe" + G.AxeTier : pick ? "pick" + G.PickTier : gathering ? "none" : Weapon.ToString() + (Weapon == Item.Bat ? Data.BatTier : Weapon == Item.Bow ? Data.BowTier : 0);
        if (key != heldKey)
        {
            heldKey = key;
            if (held != null) Destroy(held);
            if (held2 != null) Destroy(held2);
            held = Models.Held(rig.hand, gathering ? Item.None : Weapon, axe, pick, axe ? G.AxeTier : G.PickTier);
            if (key == "Bat5") { held2 = Art.Node("Offhand", handL, Vector3.zero).gameObject; Models.Dagger(held2.transform); } // twin daggers
        }
    }
}
