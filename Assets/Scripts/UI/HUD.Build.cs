using UnityEngine;

// build mode: pick something, a see-through copy follows your mouse (or sits in front of you on a phone),
// green = fits, red = doesn't. Press the green button to set it down. Demolish gives back 80%.
// While you're in build mode enemies leave you alone (so it only works inside camp).
public partial class HUD
{
    int buildMode; // 0 off, 1 placing, 2 demolishing
    int buildType = -1;
    float buildRot;
    Vector3 ghostPos;
    bool ghostOk;
    string ghostWhy = "";
    Transform ghost, pickRing;
    int ghostFor = -1;
    Material ghostGood, ghostBad, ringMat;
    Placed demolishPick;

    public bool BuildMode => buildMode != 0;
    public int BuildType => buildType;
    public Placed DemolishPick => demolishPick;
    public Vector3 GhostPos => ghostPos;
    public bool GhostOk => ghostOk;

    bool CanEnterBuild()
    {
        if (World.InBase(G.player.transform.position, 6f) || World.InHomeBiome(G.player.transform.position)) return true;
        Toast("You can only build at camp and in the Suburb round it");
        return false;
    }

    public void StartPlacing(int type)
    {
        if (!CanEnterBuild()) return;
        if (!BuildMode) Toast("Build mode - enemies leave you alone while you build");
        buildMode = 1;
        buildType = type;
        win = Win.None;
        demolishPick = null;
        Sfx.Play(Sfx.Click);
    }

    public void StartDemolish()
    {
        if (!CanEnterBuild()) return;
        if (!BuildMode) Toast("Build mode - enemies leave you alone while you build");
        buildMode = 2;
        win = Win.None;
        Sfx.Play(Sfx.Click);
    }

    public void StopBuilding()
    {
        buildMode = 0;
        buildType = -1;
        demolishPick = null;
        if (ghost != null) { Destroy(ghost.gameObject); ghost = null; ghostFor = -1; }
        if (pickRing != null) pickRing.gameObject.SetActive(false);
    }

    // returns true when it used up this frame's input
    bool UpdateBuild()
    {
        var p = G.player;
        if (p.dead || !(World.InBase(p.transform.position, 8f) || World.InHomeBiome(p.transform.position))) { StopBuilding(); Toast("Left build mode"); return false; }
        if (win != Win.None) { if (ghost != null) ghost.gameObject.SetActive(false); return false; }

        Vector3 point = PointerGround();
        if (buildMode == 1) UpdateGhost(point);
        else UpdatePick(point);

        bool overUI = !GameInput.UsingTouch && PointerOverUI(GameInput.MousePos);
        if (GameInput.Down(KeyCode.Escape) || GameInput.PadDown(PadBtn.B)) { StopBuilding(); GameInput.ConsumePad(); return true; }
        if (buildMode == 1)
        {
            if (GameInput.Down(KeyCode.R) || GameInput.PadDown(PadBtn.Y)) RotateGhost();
            if (GameInput.Down(KeyCode.Return) || GameInput.PadDown(PadBtn.A) || (GameInput.MouseDown && !overUI && !GameInput.UsingTouch && !GameInput.PadActive)) { PlaceNow(); GameInput.ConsumePad(); }
        }
        else
        {
            if (GameInput.Down(KeyCode.Return) || GameInput.PadDown(PadBtn.A)) { DemolishNow(); GameInput.ConsumePad(); }
            if (GameInput.MouseDown && !overUI && !GameInput.UsingTouch) DemolishPickAt(point);
        }
        return GameInput.Down(KeyCode.Escape);
    }

    Vector3 lastPointer;
    Vector3 PointerGround()
    {
        var p = G.player;
        if (GameInput.UsingTouch || GameInput.PadActive) return p.transform.position + p.aimDir * 2.5f; // phones and controllers: right in front of you
        if (PointerOverUI(GameInput.MousePos)) return lastPointer; // don't chase the mouse onto the buttons
        Ray r = G.cam.Cam.ScreenPointToRay(GameInput.MousePos);
        if (new Plane(Vector3.up, Vector3.zero).Raycast(r, out float d)) lastPointer = r.GetPoint(d);
        return lastPointer;
    }

    void RotateGhost() { buildRot = Mathf.Repeat(buildRot + 45f, 360f); Sfx.Play(Sfx.Click, 0.4f); }

    // where it would go and whether it fits
    public bool CheckSpot(int type, Vector3 pos, out string why)
    {
        why = "";
        if (!G.world.DecorUnlocked(type, out var lockWhy)) { why = lockWhy; return false; }
        if (!G.world.CanPlaceDecor(pos)) { why = "Doesn't fit here (camp or the Suburb around it, off the road, paths, buildings and resources)"; return false; }
        foreach (var pl in Placed.All)
            if (Vector3.Distance(pl.Pos, pos) < pl.Radius + Data.DecorRadius[type] - 0.3f) { why = $"Too close to your {pl.Title}"; return false; }
        if (Vector3.Distance(G.player.transform.position, pos) < Data.DecorRadius[type] * 0.7f + 0.3f) { why = "Step out of the way first"; return false; }
        if (!G.CanAfford(Data.DecorCosts[type])) { why = "Need " + Data.CostText(Data.DecorCosts[type]); return false; }
        if (Data.DecorPart(type) != Item.None && !G.Has(Data.DecorPart(type))) { why = $"Need 1 {Data.Name(Data.DecorPart(type))} (Ruvim's Workshop)"; return false; }
        return true;
    }

    void UpdateGhost(Vector3 point)
    {
        ghostPos = new Vector3(Mathf.Round(point.x * 2f) / 2f, 0, Mathf.Round(point.z * 2f) / 2f);
        ghostOk = CheckSpot(buildType, ghostPos, out ghostWhy);
        if (ghostGood == null)
        {
            ghostGood = Art.FadeMat(Art.Mat(new Color(0.45f, 1f, 0.5f))); Art.SetAlpha(ghostGood, 0.45f);
            ghostBad = Art.FadeMat(Art.Mat(new Color(1f, 0.35f, 0.3f))); Art.SetAlpha(ghostBad, 0.45f);
        }
        if (ghostFor != buildType || ghost == null)
        {
            if (ghost != null) Destroy(ghost.gameObject);
            ghost = Art.Node("BuildGhost", G.world.Root, Vector3.zero);
            World.DecorModel(buildType, ghost, Vector3.zero, 0f, false);
            foreach (var r in ghost.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ghostFor = buildType;
        }
        ghost.gameObject.SetActive(true);
        ghost.position = ghostPos;
        ghost.rotation = Quaternion.Euler(0, buildRot, 0);
        var m = ghostOk ? ghostGood : ghostBad;
        foreach (var r in ghost.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = m;
    }

    public bool PlaceNow()
    {
        if (buildMode != 1) return false;
        if (!ghostOk) { ToastOnce(ghostWhy); return false; }
        G.Pay(Data.DecorCosts[buildType]);
        if (Data.DecorPart(buildType) != Item.None) G.S.items[(int)Data.DecorPart(buildType)]--;
        G.world.PlaceDecor(buildType, ghostPos, buildRot);
        G.S.AddStat("decor");
        G.S.AddStat("decor_" + buildType);
        Sfx.Play(Sfx.Build);
        Toast(Data.DecorNames[buildType] + " built!");
        ghostOk = CheckSpot(buildType, ghostPos, out ghostWhy);
        return true;
    }

    void UpdatePick(Vector3 point)
    {
        if (ghost != null) ghost.gameObject.SetActive(false);
        if (GameInput.UsingTouch) DemolishPickAt(point); // phones: whatever is in front of you
        if (demolishPick == null || demolishPick.hp <= 0) { demolishPick = null; if (pickRing != null) pickRing.gameObject.SetActive(false); return; }
        if (pickRing == null)
        {
            ringMat = Art.FadeMat(Art.Mat(new Color(1f, 0.3f, 0.25f))); Art.SetAlpha(ringMat, 0.4f);
            pickRing = Art.P(PrimitiveType.Cylinder, G.world.Root, Vector3.zero, Vector3.one, Color.white).transform;
            pickRing.name = "DemolishRing";
            pickRing.GetComponent<Renderer>().sharedMaterial = ringMat;
        }
        pickRing.gameObject.SetActive(true);
        pickRing.position = demolishPick.Pos + Vector3.up * 0.03f;
        float d = demolishPick.Radius * 2f + 0.4f;
        pickRing.localScale = new Vector3(d, 0.02f, d);
    }

    public void DemolishPickAt(Vector3 point)
    {
        Placed best = null;
        float bd = float.MaxValue;
        foreach (var pl in Placed.All)
        {
            float d = Vector3.Distance(pl.Pos, new Vector3(point.x, 0, point.z));
            if (d < pl.Radius + 1f && d < bd) { bd = d; best = pl; }
        }
        demolishPick = best;
    }

    public bool DemolishNow()
    {
        if (buildMode != 2 || demolishPick == null) { ToastOnce(GameInput.UsingTouch ? "Walk up to something you built" : "Click something you built first"); return false; }
        demolishPick.Demolish();
        demolishPick = null;
        return true;
    }

    // fixing something that raiders damaged: turrets take a spare part, the rest some of their wood/stone back
    string RepairLabel(Placed pl) => pl.Type == 7 ? "Repair (1 part)" : "Repair";
    public int[] PlacedRepairCost(Placed pl)
    {
        var c = Data.DecorCosts[pl.Type];
        var r = new int[c.Length];
        float f = 1f - pl.hp / pl.maxHp;
        for (int i = 0; i < c.Length; i++) r[i] = Mathf.CeilToInt(c[i] * 0.5f * f);
        return r;
    }

    public bool RepairPlaced(Placed pl)
    {
        if (pl.Type == 7)
        {
            if (!G.Has(Item.SpareParts)) { Toast("Turrets need 1 Spare Parts to repair (Ruvim's Workshop)"); return false; }
            G.S.items[(int)Item.SpareParts]--;
        }
        else
        {
            var c = PlacedRepairCost(pl);
            if (!G.CanAfford(c)) { Toast("Need " + Data.CostText(c)); return false; }
            G.Pay(c);
        }
        pl.hp = pl.maxHp; pl.save.hp = -1;
        Sfx.Play(Sfx.Build, 0.6f);
        Toast(pl.Title + " repaired");
        return true;
    }

    // the bar at the bottom of the screen while building
    void DrawBuildBar()
    {
        bool touch = GameInput.UsingTouch;
        float w = Mathf.Min(660, VW - 24), h = 118;
        var r = new Rect(VW / 2 - w / 2, VH - h - (touch ? 150 : 14), w, h);
        Reg(r);
        Card(r, 16);
        var bst = new GUIStyle(centerS) { fontSize = 14 };
        float bw = (w - 28 - 4 * 8) / 5f, by = r.y + 66;
        Rect B(int i) => new Rect(r.x + 14 + i * (bw + 8), by, bw, 40);
        if (buildMode == 1)
        {
            Txt(new Rect(r.x + 18, r.y + 10, 300, 24), "Building: " + Data.DecorNames[buildType], h2, Cream);
            CostChips(r.x + 18, r.y + 36, Data.DecorCosts[buildType], Data.DecorPart(buildType), Data.DecorPart(buildType) != Item.None ? 1 : 0);
            Txt(new Rect(r.x + w / 2 - 20, r.y + 14, w / 2, 40), ghostOk ? "<color=#9be37a>Fits here!</color> Press the green button" + (touch ? "" : " (or click)") : $"<color=#ff8a7a>{ghostWhy}</color>", small, Cream);
            if (Button(B(0), touch ? "Rotate" : "Rotate (R)", Dim, true, bst)) RotateGhost();
            if (Button(B(1), "Place it", Good, ghostOk, bst)) PlaceNow();
            if (Button(B(2), "Pick another", Accent, true, bst)) { StopBuilding(); Open(Win.Build); }
            if (Button(B(3), "Demolish", new Color(0.6f, 0.35f, 0.3f), true, bst)) { buildMode = 2; if (ghost != null) ghost.gameObject.SetActive(false); }
            if (Button(B(4), "Done", Bad, true, bst)) StopBuilding();
        }
        else
        {
            Txt(new Rect(r.x + 18, r.y + 10, 300, 24), "Demolish mode", h2, Cream);
            if (demolishPick != null)
            {
                Txt(new Rect(r.x + 18, r.y + 38, 200, 20), demolishPick.Title + " - you get back:", small, Muted);
                CostChips(r.x + 220, r.y + 34, Placed.RefundFor(demolishPick.Type));
            }
            else Txt(new Rect(r.x + 18, r.y + 38, w - 36, 20), touch ? "Walk up to something you built." : "Click something you built.", small, Muted);
            if (Button(B(0), "Demolish it", Bad, demolishPick != null, bst)) DemolishNow();
            if (demolishPick != null && demolishPick.hp < demolishPick.maxHp && Button(B(2), RepairLabel(demolishPick), Good, true, bst)) RepairPlaced(demolishPick);
            if (Button(B(1), "Back to building", Accent, true, bst)) { StopBuilding(); Open(Win.Build); }
            if (Button(B(4), "Done", Dim, true, bst)) StopBuilding();
        }
    }
}
