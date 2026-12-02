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
    float vy, attackCd, gatherTimer, swing, deadTimer, animT, hurtT, recoil, lean;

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
            if (deadTimer <= 0) Respawn();
            return;
        }

        bool blocked = G.Blocked;
        Vector2 mv = blocked ? Vector2.zero : GameInput.Move;
        Vector3 move = new Vector3(mv.x, 0, mv.y);
        vy = cc.isGrounded ? -1f : vy - 20f * dt;
        cc.Move((move * speed + Vector3.up * vy) * dt);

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
            if (m < n.radius + 1.3f && m < best) { best = m; focusNode = n; }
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
        float tool = 1.5f;
        if (!n.berries)
        {
            if (n.res == Res.Wood) tool = new[] { 1f, 1.8f, 3f }[G.AxeTier];
            else if (n.res != Res.Fiber) tool = new[] { 1f, 1.8f, 3f }[G.PickTier];
        }
        return tool * (1f + 0.1f * (G.Level(n.res) - 1));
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
        gatherTimer = 0.6f;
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
            if (d.magnitude <= w.range * 0.6f + e.radius) { e.Damage(w.dmg, true, w.crystal); hitAny = true; }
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
        if (dead || G.Blocked) return;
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
        rig.root.localEulerAngles = new Vector3(90, rig.root.localEulerAngles.y, 0);
        rig.root.localPosition = new Vector3(0, 0.25f, 0);
        G.Toast("You got knocked out! Your loot bag was dropped where you fell.");
    }

    void Respawn()
    {
        dead = false;
        health = maxHealth;
        rig.root.localEulerAngles = Vector3.zero;
        Teleport(World.ZoneEntry(0));
    }

    public void Teleport(Vector3 p)
    {
        cc.enabled = false;
        transform.position = p + Vector3.up * 0.05f;
        cc.enabled = true;
        G.cam.Snap();
    }

    void Animate(Vector3 move, float dt)
    {
        bool moving = move.sqrMagnitude > 0.01f;
        Vector3 face = gathering || !moving || GameInput.AttackHeld || !GameInput.UsingTouch ? aimDir : move;
        lean = Mathf.Lerp(lean, moving ? 7f : 0f, 10f * dt);
        hurtT = Mathf.Max(0, hurtT - dt * 4f);
        recoil = Mathf.Max(0, recoil - dt * 6f);
        if (face.sqrMagnitude > 0.001f)
        {
            var yaw = Quaternion.Slerp(Quaternion.Euler(0, rig.root.eulerAngles.y, 0), Quaternion.LookRotation(face), 15f * dt);
            rig.root.rotation = yaw * Quaternion.Euler(lean - hurtT * 14f - recoil * 6f, 0, 0);
        }

        float sw = moving ? Mathf.Sin(animT * 12f) * 35f : 0f;
        rig.legL.localEulerAngles = new Vector3(sw, 0, 0);
        rig.legR.localEulerAngles = new Vector3(-sw, 0, 0);
        rig.armL.localEulerAngles = new Vector3(-sw * 0.8f, 0, moving ? 0 : -4f);
        swing = Mathf.Max(0, swing - dt * 3.5f);
        float arm;
        if (swing > 0)
        {
            // wind up, then a fast eased strike
            float ph = 1f - swing;
            if (ph < 0.25f) arm = Mathf.Lerp(-40f, -165f, ph / 0.25f);
            else { float k = (ph - 0.25f) / 0.75f; k = 1f - (1f - k) * (1f - k) * (1f - k); arm = Mathf.Lerp(-165f, 25f, k); }
        }
        else arm = Weapon != Item.None && !gathering ? -70f - recoil * 25f : sw * 0.8f;
        rig.armR.localEulerAngles = new Vector3(arm, 0, 0);
        float breathe = moving ? 1f : 1f + Mathf.Sin(animT * 2.2f) * 0.015f;
        rig.body.localScale = new Vector3(0.62f, 0.56f * breathe, 0.4f);
        rig.root.localPosition = new Vector3(0, moving ? Mathf.Abs(Mathf.Sin(animT * 12f)) * 0.07f : 0, 0);

        // what's in our hand
        bool axe = gathering && focusNode != null && !focusNode.berries && focusNode.res == Res.Wood && G.AxeTier > 0;
        bool pick = gathering && focusNode != null && !focusNode.berries && focusNode.res != Res.Wood && focusNode.res != Res.Fiber && G.PickTier > 0;
        string key = axe ? "axe" + G.AxeTier : pick ? "pick" + G.PickTier : gathering ? "none" : Weapon.ToString();
        if (key != heldKey)
        {
            heldKey = key;
            if (held != null) Destroy(held);
            held = Models.Held(rig.hand, gathering ? Item.None : Weapon, axe, pick, axe ? G.AxeTier : G.PickTier);
        }
    }
}
