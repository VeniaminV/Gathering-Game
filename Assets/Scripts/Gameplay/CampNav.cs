using System.Collections.Generic;
using UnityEngine;

// v0.45: raiders find their way round camp. They used to walk straight at their target and slide along walls, so a
// thief could wedge itself for good in the gap between your house and a camp house. A 1 m grid over camp (rebuilt
// every few seconds, so new fences and walls count) and A* give each raider a path; it follows the furthest point it
// can see, so paths stay smooth. No path (walled in) = walk straight, as before (and smash through what's in the way).
public static class CampNav
{
    const float Cell = 1f, X0 = -34f, Z0 = -6f, X1 = 34f, Z1 = 44f;
    static readonly int NX = Mathf.RoundToInt((X1 - X0) / Cell), NZ = Mathf.RoundToInt((Z1 - Z0) / Cell);
    static bool[] blocked;
    static float builtAt = -99f;
    static int placedCount = -1;

    static int Idx(int i, int j) => j * NX + i;
    static bool In(int i, int j) => i >= 0 && j >= 0 && i < NX && j < NZ;
    static Vector3 Center(int i, int j) => new Vector3(X0 + (i + 0.5f) * Cell, 0, Z0 + (j + 0.5f) * Cell);
    public static bool Covers(Vector3 p) => p.x > X0 && p.x < X1 && p.z > Z0 && p.z < Z1;

    static void Build()
    {
        if (blocked == null) blocked = new bool[NX * NZ];
        for (int j = 0; j < NZ; j++)
            for (int i = 0; i < NX; i++)
            {
                var c = Center(i, j);
                blocked[Idx(i, j)] = (Obstacles.Resolve(c, 0.45f) - c).sqrMagnitude > 0.0004f;
            }
        builtAt = Time.time; placedCount = Placed.All.Count;
    }

    // where to head now to get from 'from' to 'to'; false = no idea (outside camp, or no way through)
    public static bool Next(Vector3 from, Vector3 to, List<Vector3> path, ref float pathAt, ref Vector3 pathGoal, out Vector3 head)
    {
        head = to;
        if (!Covers(from) || !Covers(to)) return false;
        if (!Obstacles.Blocked(from, to, -0.4f)) { path.Clear(); return false; } // in plain sight (with room to pass): just go
        if (blocked == null || Time.time - builtAt > 4f || Placed.All.Count != placedCount) Build();
        if (path.Count == 0 || Time.time - pathAt > 2.5f || (pathGoal - to).sqrMagnitude > 4f)
        {
            pathAt = Time.time; pathGoal = to;
            if (!Find(from, to, path)) return false;
        }
        // drop waypoints we've reached, then aim at the furthest one we can see
        while (path.Count > 1 && (path[0] - from).sqrMagnitude < 0.8f) path.RemoveAt(0);
        int see = 0;
        for (int k = path.Count - 1; k > 0; k--) if (!Obstacles.Blocked(from, path[k], -0.4f)) { see = k; break; }
        if (see > 0) path.RemoveRange(0, see);
        if (path.Count == 0) return false;
        head = path[0];
        return true;
    }

    static bool Find(Vector3 from, Vector3 to, List<Vector3> path)
    {
        path.Clear();
        int si = Mathf.FloorToInt((from.x - X0) / Cell), sj = Mathf.FloorToInt((from.z - Z0) / Cell);
        int gi = Mathf.FloorToInt((to.x - X0) / Cell), gj = Mathf.FloorToInt((to.z - Z0) / Cell);
        if (!In(si, sj) || !In(gi, gj)) return false;
        // the target itself is usually inside something (a building, the stash): aim for the nearest open cell to it
        if (blocked[Idx(gi, gj)])
        {
            float best = float.MaxValue; int bi = -1, bj = -1;
            for (int r = 1; r <= 5 && bi < 0; r++)
                for (int di = -r; di <= r; di++)
                    for (int dj = -r; dj <= r; dj++)
                    {
                        int i = gi + di, j = gj + dj;
                        if (!In(i, j) || blocked[Idx(i, j)]) continue;
                        float d = di * di + dj * dj;
                        if (d < best) { best = d; bi = i; bj = j; }
                    }
            if (bi < 0) return false;
            gi = bi; gj = bj;
        }
        var g = new float[NX * NZ]; var came = new int[NX * NZ]; var closed = new bool[NX * NZ];
        for (int k = 0; k < g.Length; k++) { g[k] = float.MaxValue; came[k] = -1; }
        var open = new List<(float f, int k)>();
        int s = Idx(si, sj), goal = Idx(gi, gj);
        g[s] = 0; open.Add((H(si, sj, gi, gj), s));
        int steps = 0;
        while (open.Count > 0 && steps++ < 6000)
        {
            int bestAt = 0; for (int q = 1; q < open.Count; q++) if (open[q].f < open[bestAt].f) bestAt = q;
            int cur = open[bestAt].k; open.RemoveAt(bestAt);
            if (closed[cur]) continue;
            closed[cur] = true;
            if (cur == goal) break;
            int ci = cur % NX, cj = cur / NX;
            for (int di = -1; di <= 1; di++)
                for (int dj = -1; dj <= 1; dj++)
                {
                    if (di == 0 && dj == 0) continue;
                    int ni = ci + di, nj = cj + dj;
                    if (!In(ni, nj)) continue;
                    int nk = Idx(ni, nj);
                    if (blocked[nk] && nk != s) continue;
                    if (di != 0 && dj != 0 && (blocked[Idx(ci + di, cj)] || blocked[Idx(ci, cj + dj)])) continue; // no cutting corners
                    float ng = g[cur] + (di != 0 && dj != 0 ? 1.414f : 1f);
                    if (ng >= g[nk]) continue;
                    g[nk] = ng; came[nk] = cur;
                    open.Add((ng + H(ni, nj, gi, gj), nk));
                }
        }
        if (came[goal] < 0 && goal != s) return false;
        for (int k = goal; k != s && k >= 0; k = came[k]) path.Insert(0, Center(k % NX, k / NX));
        path.Add(to);
        return path.Count > 0;
    }

    static float H(int i, int j, int gi, int gj) { int dx = Mathf.Abs(i - gi), dz = Mathf.Abs(j - gj); return Mathf.Max(dx, dz) + 0.414f * Mathf.Min(dx, dz); }
}
