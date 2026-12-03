using UnityEngine;

public class Player : MonoBehaviour
{
    public float speed = 6.5f, maxHealth = 100f;
    public float health;
    public bool dead;
    public Vector3 aimDir = Vector3.forward;
    public Interactable focusInteract;
    public ResourceNode focusNode;
    public bool gathering;

    CharacterController cc;
    Models.Rig rig;
    GameObject held;
    string heldKey = "";
    float vy, attackCd, gatherTimer, swing, deadTimer, animT, hurtT, recoil, lean, bank, prevYaw, mouseIdle = 99f, deathT, popT = 1f;
    Vector3 vel, lead, lastMouse;
    readonly Gait gait = new Gait();

    // sprint: Shift on PC, push the joystick past its ring on phones. Stamina runs out, then recovers.
    public const float SprintMult = 1.6f, SprintTime = 3.5f, RecoverTime = 4.5f;
    public float stamina = 1f;
    public bool Sprinting { get; private set; }
    float staminaDelay;
    bool winded;

    GameManager G => GameManager.I;
    public Item Weapon => (Item)G.S.weapon;

    void Awake()
    {
        transform.position = new Vector3(G.S.px, 0.05f, G.S.pz);
        cc = gameObject.AddComponent<CharacterController>();
        cc.height = 1.6f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0, 0.8f, 0);
        cc.stepOffset = 0.4f;
        BuildModel();
        health = G.S.health > 0 ? G.S.health : maxHealth;
        if (G.S.weapon != 0 && !G.Has(Weapon)) G.S.weapon = 0;
    }

    public void BuildModel()
    {
        if (rig != null) Destroy(rig.root.gameObject);
        var S = G.S;
        rig = Models.Character(transform, Models.Skins[S.skin % Models.Skins.Length], Models.Shirts[S.shirt % Models.Shirts.Length],
            Models.Pants[S.pants % Models.Pants.Length], Models.Hairs[S.hair % Models.Hairs.Length]);
        heldKey = "";
    }

    void Update()
    {
        float dt = Time.deltaTime;
        animT += dt;
        if (dead)
        {
            deadTimer -= dt;
            AnimateDeath(dt);
            if (deadTimer <= 0) Respawn();
            return;
        }

        bool blocked = G.Blocked;
        Vector2 mv = blocked ? Vector2.zero : GameInput.Move;
        Vector3 move = new Vector3(mv.x, 0, mv.y);
        if (move.sqrMagnitude > 1f) move = move.normalized;
        UpdateSprint(move, blocked, dt);
        // ease into and out of running instead of snapping to full speed
        Vector3 want = move * speed * (Sprinting ? SprintMult : 1f);
        float accel = want.sqrMagnitude >= vel.sqrMagnitude ? 38f : 26f;
        vel = Vector3.MoveTowards(vel, want, accel * dt);
        vy = cc.isGrounded ? -1f : vy - 20f * dt;
        cc.Move((vel + Vector3.up * vy) * dt);
        gait.Tick(transform.position, dt, speed);
        // camera leans a little ahead of where you're going
        lead = Vector3.Lerp(lead, vel * 0.28f, 1f - Mathf.Exp(-3f * dt));
        G.cam.lead = lead;

        UpdateAim(move, blocked);
        FindFocus();
        gathering = false;
        attackCd -= dt;

        if (!blocked)
        {
            if (GameInput.InteractDown && focusInteract != null) focusInteract.Interact(this);
            if (GameInput.WeaponNextDown) CycleWeapon();
            if (GameInput.HealDown) UseHeal();
            for (int i = 0; i < Data.Weapons.Length; i++) if (GameInput.Down(KeyCode.Alpha1 + i)) SelectWeapon(Data.Weapons[i]);

            bool overUI = !GameInput.UsingTouch && G.hud.PointerOverUI(GameInput.MousePos);
            bool attack = GameInput.AttackHeld && !overUI;
            // clicking near a tree with no enemy around = gather, so PC players can just click stuff
            if (attack && focusNode != null && !GameInput.UsingTouch && Enemy.NearestTo(transform.position, 6f) == null) Gather(dt);
            else if (attack) { if (attackCd <= 0) Attack(); }
            else if (GameInput.GatherHeld) Gather(dt);
        }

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
            if (!DevTools.God) stamina = Mathf.Max(0f, stamina - dt / SprintTime);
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
        if (aim.sqrMagnitude > 0.0001f) aimDir = aim.normalized;
    }

    void FindFocus()
    {
        focusNode = null;
        float best = float.MaxValue;
        Vector3 p = transform.position;
        foreach (var n in ResourceNode.All)
        {
            if (!n.Active) continue;
            Vector3 d = n.transform.position - p; d.y = 0;
            float m = d.magnitude;
            if (m < n.radius + 1.3f && m < best && !Obstacles.Blocked(p, n.transform.position)) { best = m; focusNode = n; }
        }
        focusInteract = null;
        best = float.MaxValue;
        foreach (var it in Interactable.All)
        {
            if (!it.Available) continue;
            Vector3 d = it.transform.position - p; d.y = 0;
            float m = d.magnitude;
            if (m < it.range && m < best) { best = m; focusInteract = it; }
        }
    }

    float GatherSpeed(ResourceNode n)
    {
        // hits per second-ish: by hand is slow, tools help but don't make it instant
        float tool = 1.2f;
        if (!n.berries)
        {
            if (n.res == Res.Wood) tool = new[] { 0.7f, 1.25f, 1.75f }[G.AxeTier];
            else if (n.res == Res.Crystal) tool = 0.8f;
            else if (n.res != Res.Fiber) tool = new[] { 0.55f, 1.15f, 1.65f }[G.PickTier];
            else tool = 1.0f;
        }
        return tool * (1f + 0.04f * (G.Level(n.res) - 1));
    }

    void Gather(float dt)
    {
        if (focusNode == null) return;
        gathering = true;
        Vector3 d = focusNode.transform.position - transform.position; d.y = 0;
        if (d.sqrMagnitude > 0.01f) aimDir = d.normalized;
        if (focusNode.res == Res.Crystal && G.PickTier < 2) { G.hud.ToastOnce("You need a Metal Pickaxe to mine crystal"); return; }

        gatherTimer -= dt * GatherSpeed(focusNode);
        if (gatherTimer > 0) return;
        gatherTimer = 1.15f;
        swing = 1f;

        if (!focusNode.berries && !G.AddCarried(focusNode.res, 1))
        {
            G.hud.ToastOnce("Backpack full! Drop it off at the Stash in camp.");
            return;
        }
        Color chip = focusNode.berries ? new Color(0.9f, 0.2f, 0.3f) : Data.ResColors[(int)focusNode.res];
        Fx.Burst(focusNode.transform.position + Vector3.up * 0.9f, chip, 4, 2.5f);
        if (focusNode.amount == 1) Fx.Burst(focusNode.transform.position + Vector3.up * 0.8f, chip, 12, 4f);
        Sfx.Play(focusNode.berries || focusNode.res == Res.Fiber ? Sfx.Pick : focusNode.res == Res.Wood ? Sfx.Chop : Sfx.Mine, 0.5f);
        if (focusNode.berries)
        {
            G.S.items[(int)Item.Berries]++;
            G.hud.Popup(transform.position, "+1 Berries", new Color(1f, 0.4f, 0.45f));
        }
        else G.hud.Popup(transform.position, "+1 " + Data.ResNames[(int)focusNode.res], Data.ResColors[(int)focusNode.res]);
        if (focusNode.res == Res.Wood && !focusNode.berries && focusNode.zone == 1) G.GivePart(Item.YewStave, 0.02f, transform.position);
        focusNode.Hit();
    }

    void Attack()
    {
        var w = Data.Weapon(Weapon);
        attackCd = w.rate;
        swing = 1f;
        if (w.ranged)
        {
            if (G.S.items[(int)w.ammo] <= 0) { G.hud.ToastOnce($"Out of {Data.Name(w.ammo)}! Rook can make more."); return; }
            G.S.items[(int)w.ammo]--;
            Color c = w.ammo == Item.Arrow ? Art.Hex("#E8D8B0") : w.ammo == Item.CrystalCell ? Models.Crystal : Art.Hex("#FFD24A");
            Projectile.Spawn(transform.position + Vector3.up * 0.9f + aimDir * 0.7f, aimDir, w.projSpeed, w.dmg, w.range, c, w.crystal);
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
            if (d.magnitude <= w.range * 0.6f + e.radius && !Obstacles.Blocked(transform.position, e.transform.position)) { e.Damage(w.dmg, true, w.crystal); hitAny = true; }
        }
        if (!hitAny) Sfx.Play(Sfx.Swing, 0.35f);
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

    public void UseHeal()
    {
        if (health >= maxHealth) { G.hud.ToastOnce("Already at full health"); return; }
        foreach (var it in Data.Heals)
        {
            if (!G.Has(it)) continue;
            G.S.items[(int)it]--;
            Heal(Data.Heal(it));
            Sfx.Play(Sfx.Heal);
            Fx.Burst(transform.position + Vector3.up, new Color(0.5f, 1f, 0.6f), 8, 2f);
            G.hud.Popup(transform.position, "+" + Data.Heal(it) + " HP", new Color(0.4f, 1f, 0.5f));
            return;
        }
        G.hud.ToastOnce("No food or meds! Pick berries or craft bandages.");
    }

    public void Heal(float amt) { health = Mathf.Min(maxHealth, health + amt); }

    public void Damage(float dmg)
    {
        if (dead || G.Blocked || DevTools.God) return;
        health -= dmg;
        hurtT = 1f;
        G.cam.Shake(Settings.Shake ? 0.15f : 0f);
        G.hud.Hurt();
        Sfx.Play(Sfx.Hurt, 0.5f);
        G.hud.Popup(transform.position, "-" + Mathf.RoundToInt(dmg), new Color(1f, 0.3f, 0.3f));
        if (health <= 0) Die();
    }

    void Die()
    {
        dead = true;
        health = 0;
        deadTimer = 3f;
        int arrows = G.S.items[(int)Item.Arrow] / 2, bullets = G.S.items[(int)Item.Bullet] / 2;
        G.S.items[(int)Item.Arrow] -= arrows;
        G.S.items[(int)Item.Bullet] -= bullets;
        G.world.SpawnLootBag(transform.position, G.S.carried, arrows, bullets);
        for (int i = 0; i < Data.ResCount; i++) G.S.carried[i] = 0;
        deathT = 0f;
        vel = Vector3.zero;
        G.Toast("You got knocked out! Your loot bag was dropped where you fell.");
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

    public void Teleport(Vector3 p)
    {
        cc.enabled = false;
        transform.position = p + Vector3.up * 0.05f;
        cc.enabled = true;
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
        bool useAim = gathering || swing > 0 || recoil > 0 || GameInput.AttackHeld || (!GameInput.UsingTouch && mouseIdle < 1.5f);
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
            held = Models.Held(rig.hand, gathering ? Item.None : Weapon, axe, pick, axe ? G.AxeTier : G.PickTier);
        }
    }
}
