using UnityEngine;

// cave vaults (v0.20): the Old Mine, the Metro Tunnels and the Crystal Mine each get a steel vault door, like the
// dungeons (and Last Day on Earth's bunkers). Behind it: a small locked room with two lockers of double loot.
// The keycard turns up in the cave's crates and on the things that live there; the vault locks again every 3 nights.
public partial class World
{
    public const float VaultX = 470f; // past the caves (CaveX + CaveW = 440)

    void CaveVaults()
    {
        var plan = new[] { ("oldmine", Item.KeycardRed), ("metro", Item.KeycardGreen), ("crystalmine", Item.KeycardBlue) };
        var caches = Root.GetComponentsInChildren<Cache>(true);
        for (int i = 0; i < plan.Length; i++)
        {
            var cave = Areas.Find(a => a.id == plan[i].Item1);
            if (cave == null) continue;
            var card = plan[i].Item2;
            cave.keycard = card;
            foreach (var c in caches) if (cave.Contains(c.transform.position)) { c.bonus = card; c.bonusChance = 0.3f; }

            // where the door goes: against the far (north) wall, somewhere clear
            float cx = (cave.x0 + cave.x1) / 2;
            Vector3 door = new Vector3(cx, 0, cave.z1 - 1.6f);
            foreach (float off in new[] { 8f, -8f, 12f, -12f, 4f, -4f, 0f, 15f, -15f })
            {
                var c = new Vector3(cx + off, 0, cave.z1 - 1.6f);
                if (Clear(c, 2.6f)) { door = c; break; }
            }

            // the vault room itself: a little dark space of its own
            float x0 = VaultX + i * 15, z0 = cave.z0 + 6, W = 10;
            var v = new Area { id = "vault_" + cave.id, name = cave.name + " - vault", zone = cave.zone, cave = true, x0 = x0, x1 = x0 + W, z0 = z0, z1 = z0 + W };
            v.inside = new Vector3(x0 + W / 2, 0, z0 + 2f);
            v.outside = door + new Vector3(0, 0, -1.6f);
            Areas.Add(v);
            var root = Art.Node("Vault " + cave.id, Root, Vector3.zero);
            Color floor = Art.Hex("#4A4E55"), wall = Art.Hex("#6B7280");
            Art.P(PrimitiveType.Cube, root, new Vector3(x0 + W / 2, -0.5f, z0 + W / 2), new Vector3(W + 20, 1, W + 20), new Color(0.02f, 0.02f, 0.025f));
            Art.P(PrimitiveType.Cube, root, new Vector3(x0 + W / 2, -0.48f, z0 + W / 2), new Vector3(W, 1, W), floor, true);
            void WallBox(Vector3 c, float sx, float sz)
            {
                Art.P(PrimitiveType.Cube, root, c + Vector3.up * 1.4f, new Vector3(sx, 2.8f, sz), wall, true);
                Obstacles.Add(Art.Node("vwall", root, c), Vector3.zero, sx / 2, sz / 2);
            }
            WallBox(new Vector3(x0 + W / 2, 0, z0 - 0.3f), W + 1, 0.6f);
            WallBox(new Vector3(x0 + W / 2, 0, z0 + W + 0.3f), W + 1, 0.6f);
            WallBox(new Vector3(x0 - 0.3f, 0, z0 + W / 2), 0.6f, W);
            WallBox(new Vector3(x0 + W + 0.3f, 0, z0 + W / 2), 0.6f, W);
            for (int s = -1; s <= 1; s += 2) Art.P(PrimitiveType.Cube, root, new Vector3(x0 + W / 2 + s * 3.4f, 0.6f, z0 + W - 1.2f), new Vector3(1.6f, 1.2f, 0.8f), Art.Hex("#5A6470"), true); // shelving
            Art.PointLight(root, new Vector3(x0 + W / 2, 2.4f, z0 + W / 2), KeycardColor(card), 9, 1.1f);
            RoomDecor.Dress(root, new Vector3(x0 + W / 2, 0, z0 + W / 2), W / 2, wall, RoomDecor.Seed("cvault" + cave.id), true, // v0.34
                new Vector3(x0 + W / 2, 0, z0 + 0.6f), new Vector3(x0 + W / 2 - 1.6f, 0, z0 + W - 2.2f), new Vector3(x0 + W / 2 + 1.6f, 0, z0 + W - 2.2f), new Vector3(x0 + W / 2 - 3.4f, 0, z0 + W - 1.2f), new Vector3(x0 + W / 2 + 3.4f, 0, z0 + W - 1.2f));
            for (int k = 0; k < 2; k++)
                Crate(new Vector3(x0 + W / 2 + (k == 0 ? -1.6f : 1.6f), 0, z0 + W - 2.2f), $"vault_{cave.id}_{k}", "vault locker", k == 0 ? Res.Gold : Res.Crystal, 2f, Item.None, 0, Art.Hex("#8C99A6"), root);
            var back = Art.Node("Vault exit", root, new Vector3(x0 + W / 2, 0, z0 + 0.6f));
            Art.P(PrimitiveType.Cube, back, new Vector3(0, 1.2f, 0), new Vector3(2.2f, 2.4f, 0.2f), Art.Hex("#5A6470"));
            Art.P(PrimitiveType.Cube, back, new Vector3(0, 1.2f, 0.12f), new Vector3(1.6f, 2f, 0.05f), new Color(1f, 0.9f, 0.7f), false, 0.8f);
            Stairs(back, v.outside, "Back into the " + cave.name, null, null);

            // the door in the cave wall
            var d = Art.Node(cave.name + " vault door", Root, door);
            Art.P(PrimitiveType.Sphere, d, new Vector3(0, 1.2f, 0.9f), new Vector3(4.2f, 3.2f, 2.2f), id2rock(cave.id), true);
            Art.P(PrimitiveType.Cube, d, new Vector3(0, 1.25f, -0.1f), new Vector3(2.4f, 2.5f, 0.3f), Art.Hex("#5A6470"));
            Art.P(PrimitiveType.Cylinder, d, new Vector3(0, 1.25f, -0.28f), new Vector3(1.2f, 0.06f, 1.2f), new Vector3(90, 0, 0), Art.Hex("#8C99A6"));
            var reader = Art.P(PrimitiveType.Cube, d, new Vector3(0.95f, 1.2f, -0.3f), new Vector3(0.25f, 0.3f, 0.06f), KeycardColor(card), false, 1.6f);
            if (NewArt.Apply(d, "VaultDoor") != null) reader.GetComponent<Renderer>().enabled = true;
            Art.PointLight(d, new Vector3(0, 2.3f, -0.8f), KeycardColor(card), 5, 1.2f);
            Obstacles.Add(d, new Vector3(0, 0, 0.5f), 1.4f, 0.8f);
            var hatch = d.gameObject.AddComponent<VaultHatch>();
            hatch.card = card; hatch.flagBase = "cvault_" + cave.id; hatch.target = v.inside; hatch.range = 2.6f;
        }

        bool Clear(Vector3 c, float r)
        {
            var lay = AreaAt(c)?.layout;
            if (lay != null && !lay.Clear(c, r)) return false; // v0.45: in the vault chamber, not in the rock
            foreach (var n in ResourceNode.All) if ((n.transform.position - c).magnitude < n.radius + r) return false;
            foreach (var it in Interactable.All) if ((it.transform.position - c).magnitude < r + 0.5f) return false;
            return (Obstacles.Resolve(c, 1f) - c).sqrMagnitude < 0.001f;
        }
        Color id2rock(string id) => id == "crystalmine" ? Art.Hex("#4A4058") : id == "metro" ? Art.Hex("#55575C") : Art.Hex("#5E554B");
    }
}

// a vault door in a cave: a keycard (used up) unlocks it until the next reset, then in you go
public class VaultHatch : Interactable
{
    public Item card;
    public string flagBase;
    public Vector3 target;
    string Flag => $"{flagBase}_{G.S.nights / 3}";
    public bool Unlocked => G.HasFlag(Flag);
    public override string Prompt => Unlocked ? "Go into the vault" : $"Vault door - needs a {Data.Name(card)}" + (G.Has(card) ? $" (you have {G.S.items[(int)card]})" : "");
    public override void Interact(Player p)
    {
        if (!Unlocked)
        {
            if (!G.Has(card)) { G.Toast($"Locked. Find a {Data.Name(card)} - crates and creatures in here sometimes have one."); return; }
            G.S.items[(int)card]--;
            G.SetFlag(Flag);
            G.S.AddStat("vaults");
            G.Toast("The vault door grinds open!");
            Sfx.Play(Sfx.Quest, 0.6f);
        }
        var to = target;
        G.hud.FadeThrough(() => p.Teleport(to));
        Sfx.Play(Sfx.Creak, 0.6f);
    }
}
