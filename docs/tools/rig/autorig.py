# auto-rig a CellCog chibi character (one mesh, A-pose, base at the origin, front = -Y in Blender, Z up)
# python3 autorig.py in.fbx out.fbx [landmarks.json] [--dump marks.json]
# Finds hips/knees/ankles/shoulders/elbows/wrists/neck from the mesh's silhouette, builds a skeleton,
# paints weights by region (arms, legs, torso by height, head) and exports a skinned FBX the game animates in code.
import bpy, sys, json, math, os
import numpy as np
from mathutils import Vector, Matrix

argv = [a for a in sys.argv[1:] if not a.endswith('.py')]
dump = None
if '--dump' in argv:
    i = argv.index('--dump'); dump = argv[i + 1]; del argv[i:i + 2]
src, dst = argv[0], argv[1]
override = json.load(open(argv[2])) if len(argv) > 2 and os.path.exists(argv[2]) else {}

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
assert len(meshes) == 1, [o.name for o in meshes]
M = meshes[0]
mw = M.matrix_world.copy()
me = M.data
n = len(me.vertices)
co = np.empty(n * 3, dtype=np.float64); me.vertices.foreach_get('co', co); co = co.reshape(n, 3)
W = (np.array(mw)[:3, :3] @ co.T).T + np.array(mw)[:3, 3]   # world positions
tri = []
me.calc_loop_triangles()
lt = np.empty(len(me.loop_triangles) * 3, dtype=np.int32); me.loop_triangles.foreach_get('vertices', lt); lt = lt.reshape(-1, 3)
H = W[:, 2].max()
x, y, z = W[:, 0], W[:, 1], W[:, 2]

# body centre plane (front/back): the feet sit under the body
low = (z > 0.08 * H) & (z < 0.2 * H)   # the shins (not the feet, which point forward)
yc = float(np.median(y[low])) if low.sum() > 10 else float(np.median(y))
xc = float(np.median(x[low])) if low.sum() > 10 else 0.0
backcut = yc + 0.1 * H   # behind this: a backpack, a cape, a tail
print("YC", yc, "BACKCUT", backcut, "H", H)

def splat(mask, a, b, cell):
    """points covering every triangle (where mask) finely enough to fill a grid of this cell size: (a, b) = projected axes"""
    tm = mask[lt].any(axis=1)
    T = W[lt[tm]]
    P2 = np.stack([T[:, :, 0] if a is x else T[:, :, 1], T[:, :, 2]], axis=2)  # (t, 3, 2)
    e = np.max(np.linalg.norm(P2 - np.roll(P2, 1, axis=1), axis=2), axis=1)
    m = np.clip(np.ceil(e / (cell * 0.5)).astype(int), 1, 40)
    As, Bs = [a[mask]], [b[mask]]
    for k in np.unique(m):
        sel = P2[m == k]
        bc = np.array([(i / k, j / k) for i in range(k + 1) for j in range(k + 1 - i)])
        w0, w1 = bc[:, 0], bc[:, 1]; w2 = 1 - w0 - w1
        pts = sel[:, 0, None, :] * w0[None, :, None] + sel[:, 1, None, :] * w1[None, :, None] + sel[:, 2, None, :] * w2[None, :, None]
        As.append(pts[:, :, 0].ravel()); Bs.append(pts[:, :, 1].ravel())
    return np.concatenate(As), np.concatenate(Bs)

cell = H / 120.0
# front silhouette of the front half only (so a backpack or cape behind doesn't fill the gaps)
depth = y.max() - y.min()
front = y < backcut
A, B = splat(front, x, z, cell)
xmin, xmax = A.min(), A.max()
nx = int((xmax - xmin) / cell) + 3; nz = int(H / cell) + 3
G = np.zeros((nx, nz), dtype=bool)
ix = ((A - xmin) / cell).astype(int) + 1; iz = (B / cell).astype(int) + 1
G[ix.clip(0, nx - 1), iz.clip(0, nz - 1)] = True
# close pin holes (one cell)
G2 = G.copy()
G2[1:-1, :] |= G[:-2, :] & G[2:, :]
G2[:, 1:-1] |= G[:, :-2] & G[:, 2:]
G = G2
def X(i): return xmin + (i - 1 + 0.5) * cell
def Z(j): return (j - 1 + 0.5) * cell
cx = int((xc - xmin) / cell) + 1

marks = {}
# --- crotch: lowest filled cell on the centre column, above the feet
col = G[max(0, cx - 1):cx + 2, :].any(axis=0)
crotch = None
for j in range(int(0.06 * H / cell), int(0.6 * H / cell)):
    if col[j]:
        # filled from here up for a while?
        if col[j:j + 4].all(): crotch = Z(j); break
if crotch is None or crotch < 0.1 * H: crotch = 0.22 * H
gap_found = crotch is not None

# --- legs: centroid of filled cells left/right of the centre, below the crotch
def leg_x(sign):
    xs = []
    for j in range(int(0.04 * H / cell), max(int(0.04 * H / cell) + 1, int(crotch / cell) - 1)):
        for i in range(nx):
            if G[i, j] and (X(i) - xc) * sign > 0.01 * H: xs.append(X(i))
    return float(np.mean(xs)) if xs else xc + sign * 0.1 * H
legL, legR = leg_x(1), leg_x(-1)

# --- arms: rows with a gap between the outer run (arm) and the torso
def runs(j, sign):
    """runs of filled cells walking from the outside in on one side: list of (outer x, inner x)"""
    rng = range(nx - 1, cx, -1) if sign > 0 else range(0, cx)
    out = []; cur = None
    for i in rng:
        if G[i, j]:
            if cur is None: cur = [X(i), X(i)]
            else: cur[1] = X(i)
        elif cur is not None: out.append(tuple(cur)); cur = None
    if cur is not None: out.append(tuple(cur))
    return out

def arm(sign):
    rows = []
    for j in range(int(crotch / cell), int(0.85 * H / cell)):
        r = runs(j, sign)
        if len(r) >= 2 and abs(r[0][1] - r[1][0]) > cell * 1.5: rows.append((j, r[0]))
    if not rows: return None
    # the armpit: the top of the longest block of gap rows
    rows.sort()
    blocks = [[rows[0]]]
    for rr in rows[1:]:
        if rr[0] - blocks[-1][-1][0] <= 2: blocks[-1].append(rr)
        else: blocks.append([rr])
    blk = max(blocks, key=len)
    print('ARM', sign, [(round(Z(b[0][0]),3), round(Z(b[-1][0]),3), len(b)) for b in blocks], [ (round(Z(j),3), tuple(round(v,3) for v in r)) for j, r in blk[-3:]])
    top_j, top_run = blk[-1]
    bot_j, bot_run = blk[0]
    armpit = Z(top_j)
    inner = top_run[1]
    # arm cells: the outer runs in the gap rows
    cells = [(X(i), Z(j)) for j, r in blk for i in range(nx) if G[i, j] and min(r) - cell * 0.5 <= X(i) <= max(r) + cell * 0.5]
    cells = np.array(cells)
    # the arm's middle line through the gap rows, carried up and in to the torso's side
    mids = np.array([((r[0] + r[1]) / 2, Z(j)) for j, r in blk])
    torso_x = min(runs(top_j, sign)[1]) if sign > 0 else max(runs(top_j, sign)[1])  # the torso's outer edge at the armpit
    torso_x = runs(top_j, sign)[1][0]
    if len(mids) >= 3:
        k, c0 = np.polyfit(mids[:, 1], mids[:, 0], 1)   # x = k z + c0
    else:
        k, c0 = -sign * 0.8, mids[0, 0] + sign * 0.8 * mids[0, 1]
    thick = abs(top_run[0] - top_run[1]) / math.sqrt(1 + k * k)
    sx = torso_x - sign * 0.15 * thick
    sz = (sx - c0) / k if abs(k) > 0.15 else armpit + 0.8 * thick
    sz = min(max(sz, armpit + 0.3 * thick), armpit + 1.5 * thick)
    shoulder = np.array([sx, sz])
    d = np.linalg.norm(cells - shoulder, axis=1)
    tip = cells[d.argmax()]
    return dict(shoulder=shoulder, tip=tip, armpit=armpit, thick=thick, rows=len(blk))

aL, aR = arm(1), arm(-1)

def ycentre(px, pz, r):
    m = (np.abs(x - px) < r) & (np.abs(z - pz) < r) & (y < backcut)
    if m.sum() < 5: return yc
    lo, hi = np.percentile(y[m], [4, 96])
    return float((lo + hi) / 2)

# --- neck: narrowest full-silhouette width above the shoulders
armtop = max([a['shoulder'][1] for a in (aL, aR) if a] or [0.5 * H])
widths = []
for j in range(int((armtop + 0.03 * H) / cell), int(0.92 * H / cell)):
    m = (np.abs(z - Z(j)) < cell) & (y < backcut)
    if m.sum() < 3: continue
    widths.append((x[m].max() - x[m].min(), Z(j)))
neck = None
if widths:
    head_w, head_z = max((w, zz) for w, zz in widths if zz > armtop + 0.08 * H) if any(zz > armtop + 0.08 * H for _, zz in widths) else (0, 0)
    below = [(w, zz) for w, zz in widths if zz < head_z]
    if below:
        wmin, zmin = min(below)
        if wmin < 0.9 * head_w: neck = zmin
if neck is None or neck > armtop + 0.15 * H or neck < armtop + 0.03 * H: neck = armtop + 0.05 * H

def P(px, pz, r=0.05 * H): return [float(px), ycentre(px, pz, r), float(pz)]

marks['H'] = float(H)
marks['crotch'] = float(crotch); marks['neck'] = float(neck)
hip_z = crotch + 0.05 * H
mt = (np.abs(x - xc) < 0.08 * H) & (np.abs(z - (crotch + neck) / 2) < 0.08 * H) & (y < backcut)
yt = float((np.percentile(y[mt], 5) + backcut) / 2) if mt.sum() > 5 else yc
marks['hips'] = [xc, yt, hip_z]
marks['waist'] = [xc, yt, crotch + 0.4 * (neck - crotch)]
marks['chest'] = [xc, yt, crotch + 0.72 * (neck - crotch)]
marks['neckP'] = [xc, yt, neck]
marks['top'] = [xc, yt, H]
for side, lx in (('L', legL), ('R', legR)):
    marks['hip' + side] = P(lx, hip_z)
    marks['knee' + side] = P(lx, crotch * 0.55)
    marks['ankle' + side] = P(lx, crotch * 0.22)
    fm = (np.abs(x - lx) < 0.07 * H) & (z < 0.08 * H)
    marks['toe' + side] = [float(lx), float(y[fm].min()) if fm.sum() else yc - 0.1 * H, 0.03 * H]
for side, a, sign in (('L', aL, 1), ('R', aR, -1)):
    if a is None:
        sh = np.array([xc + sign * 0.18 * H, armtop + 0.03 * H]); tip = np.array([xc + sign * 0.28 * H, crotch + 0.05 * H])
    else:
        sh, tip = a['shoulder'], a['tip']
    v = tip - sh
    marks['shoulder' + side] = P(*sh)
    marks['elbow' + side] = P(*(sh + 0.45 * v))
    marks['wrist' + side] = P(*(sh + 0.74 * v))
    marks['tip' + side] = P(*tip)
marks['arms_found'] = [aL is not None, aR is not None]
marks.update({k: v for k, v in override.items()})
xc = marks['hips'][0]   # (a hand-placed skeleton knows its own middle)
if dump: json.dump(marks, open(dump, 'w'), indent=1)

# ---------------------------------------------------------------- skeleton
arm_ob = bpy.data.objects.new('Armature', bpy.data.armatures.new('Armature'))
bpy.context.scene.collection.objects.link(arm_ob)
bpy.context.view_layer.objects.active = arm_ob
bpy.ops.object.mode_set(mode='EDIT')
eb = arm_ob.data.edit_bones
def V(k): return Vector(marks[k])
def bone(name, head, tail, parent=None, deform=True, connect=False):
    b = eb.new(name); b.head = head; b.tail = tail
    if (tail - head).length < 1e-3: b.tail = head + Vector((0, 0, 0.02))
    if parent: b.parent = eb[parent]; b.use_connect = connect
    b.use_deform = deform
    b.roll = 0
    return b
bone('Hips', V('hips'), V('waist'))
bone('Spine', V('waist'), V('chest'), 'Hips', connect=True)
bone('Chest', V('chest'), V('neckP'), 'Spine', connect=True)
bone('Head', V('neckP'), V('top'), 'Chest', connect=True)
for s in 'LR':
    bone('UpperArm.' + s, V('shoulder' + s), V('elbow' + s), 'Chest')
    bone('LowerArm.' + s, V('elbow' + s), V('wrist' + s), 'UpperArm.' + s, connect=True)
    bone('Hand.' + s, V('wrist' + s), V('tip' + s), 'LowerArm.' + s, connect=True)
    g = (V('wrist' + s) + V('tip' + s)) / 2
    bone('Grip.' + s, g, g + (V('tip' + s) - V('wrist' + s)) * 0.3, 'Hand.' + s, deform=False)
    bone('UpperLeg.' + s, V('hip' + s), V('knee' + s), 'Hips')
    bone('LowerLeg.' + s, V('knee' + s), V('ankle' + s), 'UpperLeg.' + s, connect=True)
    bone('Foot.' + s, V('ankle' + s), V('toe' + s), 'LowerLeg.' + s, connect=True)
bpy.ops.object.mode_set(mode='OBJECT')

# ---------------------------------------------------------------- weights
def seg_t(p, a, b):
    ab = b - a; t = ((p - a) @ ab) / max(ab @ ab, 1e-9)
    return t
def seg_d(p, a, b):
    t = seg_t(p, a, b).clip(0, 1)
    return np.linalg.norm(p - (a[None] + t[:, None] * (b - a)[None]), axis=1)
def sstep(e0, e1, v):
    t = ((v - e0) / (e1 - e0)).clip(0, 1); return t * t * (3 - 2 * t)
np_m = {k: np.array(v) for k, v in marks.items() if isinstance(v, list) and len(v) == 3 and not isinstance(v[0], (bool, list))}
bones = ['Hips', 'Spine', 'Chest', 'Head'] + [f'{b}.{s}' for s in 'LR' for b in ('UpperArm', 'LowerArm', 'Hand', 'UpperLeg', 'LowerLeg', 'Foot')]
bi = {b: i for i, b in enumerate(bones)}
Wt = np.zeros((n, len(bones)))
blend = 0.035 * H

# torso by height: hips | spine | chest | head
zw = [marks['crotch'] + 0.12 * (marks['neck'] - marks['crotch']), np_m['chest'][2] - 0.1 * (marks['neck'] - marks['crotch']), marks['neck'] - 0.01 * H]
# by the nearest torso bone (straight up for most, but a hunched beast's head sticks out in front)
segs = [(np_m['hips'], np_m['waist']), (np_m['waist'], np_m['chest']), (np_m['chest'], np_m['neckP']), (np_m['neckP'], np_m['top'])]
D = np.stack([seg_d(W, a, b) for a, b in segs], axis=1)
# the hips own everything below the waist line, the head nothing below the neck
D[:, 3] += np.clip((np_m['neckP'][2] - 0.01 * H) - z, 0, None) * 4
torso = np.exp(-(D - D.min(axis=1, keepdims=True)) / (blend * 0.5))
torso /= torso.sum(axis=1, keepdims=True)

limb = np.zeros(n)
# how far each point is from the body's middle line (hips to the top of the head)
d_torso = np.min(np.stack([seg_d(W, a_, b_) for a_, b_ in segs], axis=1), axis=1)
# and how wide the body is at each height (from the front silhouette): outside that, a point near a limb is the limb's
cxi = int((xc - xmin) / cell) + 1
half = np.zeros(nz)
for j in range(nz):
    if not (0 <= cxi < nx) or not G[cxi, j]: continue
    l = r = cxi
    while l > 0 and G[l - 1, j]: l -= 1
    while r < nx - 1 and G[r + 1, j]: r += 1
    half[j] = max(xc - X(l), X(r) - xc)
zi = np.clip((z / cell).astype(int) + 1, 0, nz - 1)
outside = np.abs(x - xc) > half[zi] + 0.01 * H
best_d = np.full(n, 1e9)   # each point goes to the nearest limb that wants it (a beast's fists hang by its knees)
chain_w = np.zeros((n, len(bones)))
for s, sign in (('L', 1), ('R', -1)):
    sh, el, wr, tp = np_m['shoulder' + s], np_m['elbow' + s], np_m['wrist' + s], np_m['tip' + s]
    # arm: past the shoulder (along the arm), close to the arm's line, not in a backpack behind
    adir = (tp - sh) / np.linalg.norm(tp - sh)
    along = (W - sh) @ adir
    L = np.linalg.norm(tp - sh)
    dist = np.minimum(seg_d(W, sh, el), np.minimum(seg_d(W, el, wr), seg_d(W, wr, tp)))
    # how thick the arm is: around the forearm, where it's clear of the body
    tt = seg_t(W, el, wr); dd = seg_d(W, el, wr)
    mm = (tt > 0.15) & (tt < 0.85) & (dd < 0.3 * L) & ((x - xc) * sign > 0)
    r_arm = float(np.percentile(dd[mm], 75)) if mm.sum() > 20 else 0.12 * L
    rad = float(np.clip(2.0 * r_arm, 0.05 * H, 0.4 * L))
    print('ARMRAD', s, round(r_arm, 3), round(rad, 3), 'L', round(L, 3))
    side_ok = (x - xc) * sign > 0
    below_neck = 1 - sstep(sh[2] + 0.02 * H, marks['neck'] - 0.01 * H, z)   # never the head or hood
    cut = max(backcut, max(sh[1], el[1], wr[1]) + 0.8 * rad / 2.0)             # never a backpack behind the arm
    not_back = 1 - sstep(cut, cut + 0.04 * H, y)
    # a limb's point is near its line, or at least much nearer to it than to the body (a crystal on a forearm)
    near = np.maximum(1 - sstep(rad * 0.75, rad, dist), sstep(0.0, 0.15 * L, d_torso - dist) * (dist < 0.7 * L) * (outside | ((along > 0.55 * L) & (d_torso > 2.5 * dist))))
    a_s = sstep(-0.06 * L, 0.12 * L, along) * near * side_ok * below_neck * not_back
    if os.environ.get('DBG') and s == 'R':
        q = np.array([float(v) for v in os.environ['DBG'].split(',')]); i = int(np.argmin(np.linalg.norm(W - q, axis=1)))
        print('DBG', np.round(W[i], 2), 'along', round(float(along[i] / L), 2), 'dist', round(float(dist[i]), 3), 'rad', round(rad, 3), 'd_torso', round(float(d_torso[i]), 3),
              'outside', bool(outside[i]), 'near', round(float(near[i]), 2), 'side', bool(side_ok[i]), 'neck', round(float(below_neck[i]), 2), 'back', round(float(not_back[i]), 2), 'a_s', round(float(a_s[i]), 2))
    t_el = sstep(0.45 * L - blend, 0.45 * L + blend, along); t_wr = sstep(0.74 * L - blend * 0.7, 0.74 * L + blend * 0.7, along)
    upd = (a_s > 0.01) & (dist < best_d)
    best_d[upd] = dist[upd]
    chain = np.zeros((n, len(bones)))
    chain[:, bi['UpperArm.' + s]] = 1 - t_el
    chain[:, bi['LowerArm.' + s]] = t_el * (1 - t_wr)
    chain[:, bi['Hand.' + s]] = t_wr
    chain_w[upd] = chain[upd]; limb[upd] = a_s[upd]
    # leg: below the hip line on its own side (blended across the middle)
    hp, kn, an, to = np_m['hip' + s], np_m['knee' + s], np_m['ankle' + s], np_m['toe' + s]
    side = sstep(-0.02 * H, 0.02 * H, (x - xc) * sign)
    ldist = np.minimum(seg_d(W, hp, kn), seg_d(W, kn, an))
    tt = seg_t(W, kn, an); dd = seg_d(W, kn, an)
    mm = (tt > 0.1) & (tt < 0.9) & (dd < 0.5 * abs(hp[2] - an[2]) + 0.05 * H) & ((x - xc) * sign > 0.01 * H)
    r_leg = float(np.percentile(dd[mm], 85)) if mm.sum() > 20 else 0.07 * H
    lrad = float(np.clip(1.9 * r_leg, 0.06 * H, max(0.12 * H, abs(hp[0] - xc) * 1.8)))
    print('LEGRAD', s, round(r_leg, 3), round(lrad, 3))
    ldd = np.minimum(ldist, seg_d(W, an, to))
    LL = np.linalg.norm(hp - an)
    lnear = np.maximum(1 - sstep(lrad * 0.8, lrad * 1.2, ldd), sstep(0.0, 0.15 * LL, d_torso - ldd) * (ldd < 0.7 * LL) * outside)
    l_s = (1 - sstep(marks['crotch'] - 0.01 * H, hp[2] + 0.02 * H, z)) * side * lnear
    if 'legcap' in marks: l_s *= 1 - sstep(marks['legcap'] - 0.02 * H, marks['legcap'] + 0.01 * H, z)   # a skirt stays with the hips
    t_kn = sstep(kn[2] + blend * 0.7, kn[2] - blend * 0.7, z); t_an = sstep(an[2] + blend * 0.5, an[2] - blend * 0.5, z)
    ld = np.minimum(ldist, seg_d(W, an, to))
    upd = (l_s > 0.01) & (ld < best_d)
    best_d[upd] = ld[upd]
    chain = np.zeros((n, len(bones)))
    chain[:, bi['UpperLeg.' + s]] = 1 - t_kn
    chain[:, bi['LowerLeg.' + s]] = t_kn * (1 - t_an)
    chain[:, bi['Foot.' + s]] = t_an
    chain_w[upd] = chain[upd]; limb[upd] = l_s[upd]

Wt[:, :4] = torso * (1 - limb)[:, None]
Wt += chain_w * limb[:, None]


# smooth over the mesh's edges a couple of times (softer joints)
edges = np.empty(len(me.edges) * 2, dtype=np.int32); me.edges.foreach_get('vertices', edges); edges = edges.reshape(-1, 2)
# not across two different limbs that happen to touch (a fist on a knee)
grp = np.zeros(len(bones), dtype=int)
for b in bones:
    if b.startswith(('UpperArm', 'LowerArm', 'Hand')): grp[bi[b]] = 1 if b.endswith('L') else 2
    elif b.startswith(('UpperLeg', 'LowerLeg', 'Foot')): grp[bi[b]] = 3 if b.endswith('L') else 4
d0 = np.where(Wt[:, 4:].sum(axis=1) > 0.5, grp[Wt.argmax(axis=1)], 0)
ga, gb = d0[edges[:, 0]], d0[edges[:, 1]]
edges0 = edges.copy()
# nor between a forearm, hand, shin or foot and the body it rests against (they only join through the upper limb)
fe_i = [bi[b] for b in bones if b.startswith(('LowerArm', 'Hand', 'LowerLeg', 'Foot'))]
cls = np.where(Wt[:, fe_i].sum(axis=1) > 0.5, 1, np.where(Wt[:, :4].sum(axis=1) > 0.5, 2, 0))
ca, cb = cls[edges[:, 0]], cls[edges[:, 1]]
edges = edges[((ga == 0) | (gb == 0) | (ga == gb)) & ~(((ca == 1) & (cb == 2)) | ((ca == 2) & (cb == 1)))]
for _ in range(2):
    acc = np.zeros_like(Wt); cnt = np.zeros(n)
    np.add.at(acc, edges[:, 0], Wt[edges[:, 1]]); np.add.at(acc, edges[:, 1], Wt[edges[:, 0]])
    np.add.at(cnt, edges[:, 0], 1); np.add.at(cnt, edges[:, 1], 1)
    Wt = np.where(cnt[:, None] > 0, 0.5 * Wt + 0.5 * acc / np.maximum(cnt, 1)[:, None], Wt)

# the mesh is split along its texture seams (the same point twice): give every copy of a point the same weights,
# or the seams open up when it bends
key = np.round(W / (H * 1e-4)).astype(np.int64)
_, inv = np.unique(key, axis=0, return_inverse=True)
inv = inv.ravel()
acc = np.zeros((inv.max() + 1, Wt.shape[1])); cnt = np.zeros(inv.max() + 1)
np.add.at(acc, inv, Wt); np.add.at(cnt, inv, 1)
Wt = acc[inv] / cnt[inv][:, None]
# real parts (the mesh welded at its seams): a small loose part (a crystal on a forearm, an eye, a buckle) moves
# as one piece, with the bone its root is on; held things far out of the hand (a big wrench, a club) go with the hand
par = np.arange(len(cnt))
def find(a):
    r = a
    while par[r] != r: r = par[r]
    while par[a] != r: par[a], a = r, par[a]
    return r
ew = inv[edges0]
for a_, b_ in ew:
    ra, rb = find(a_), find(b_)
    if ra != rb: par[ra] = rb
isl = np.array([find(inv[i]) for i in range(n)])
ids, isl_i, isl_n = np.unique(isl, return_inverse=True, return_counts=True)
segs_all = [(np_m[a], np_m[b]) for a, b in (('hips', 'waist'), ('waist', 'chest'), ('chest', 'neckP'), ('neckP', 'top'))] + \
    [(np_m[p + s], np_m[q + s]) for s in 'LR' for p, q in (('shoulder', 'elbow'), ('elbow', 'wrist'), ('wrist', 'tip'), ('hip', 'knee'), ('knee', 'ankle'), ('ankle', 'toe'))]
dskel = np.min(np.stack([seg_d(W, a_, b_) for a_, b_ in segs_all], axis=1), axis=1)
small = 0
for k in range(len(ids)):
    if isl_n[k] >= 0.04 * n: continue
    idx = np.where(isl_i == k)[0]
    if len(idx) < 2: continue
    Wt[idx] = Wt[idx[np.argmin(dskel[idx])]]; small += 1
props = 0
for side in 'LR':
    caps = marks.get('prop' + side, []); boxes = marks.get('propbox' + side, [])
    if not caps and not boxes: continue
    inside = np.zeros(n, dtype=bool)
    for a_, b_, r_ in caps: inside |= seg_d(W, np.array(a_), np.array(b_)) < r_
    for lo, hi_ in boxes: inside |= np.all((W >= np.array(lo)) & (W <= np.array(hi_)), axis=1)
    for k in np.unique(isl_i[inside]):
        idx = np.where(isl_i == k)[0]
        if inside[idx].mean() > 0.6 and len(idx) < 0.1 * n: inside[idx] = True
    Wt[inside] = 0; Wt[inside, bi['Hand.' + side]] = 1; props += int(inside.sum())
    print('PROPBOX', side, np.round(W[inside].min(axis=0), 2), np.round(W[inside].max(axis=0), 2))
for lo, hi_ in marks.get('bodybox', []):   # things that hang off the body (a bag at the hip): the hips
    inside = np.all((W >= np.array(lo)) & (W <= np.array(hi_)), axis=1)
    Wt[inside] = 0; Wt[inside, bi['Hips']] = 1
print('PARTS', len(ids), 'rigid', small, 'prop verts', props)
hi = z > marks['neck'] + 0.02 * H
limbcols = [bi[b] for b in bones if b not in ('Hips', 'Spine', 'Chest', 'Head')]
print('HEAD-AREA verts with limb weight', int((Wt[hi][:, limbcols].sum(axis=1) > 0.01).sum()), 'of', int(hi.sum()), 'welded', n - len(cnt))

# keep the 4 strongest, normalise
order = np.argsort(-Wt, axis=1)
keep = np.zeros_like(Wt, dtype=bool)
np.put_along_axis(keep, order[:, :4], True, axis=1)
Wt = np.where(keep & (Wt > 0.01), Wt, 0)
Wt /= np.maximum(Wt.sum(axis=1, keepdims=True), 1e-9)

# faces that join a hand to a leg (a beast's fist resting on its knee) would stretch into long slivers when they
# move apart: take them out (they're hidden where the two touch)
part = np.stack([Wt[:, grp == g].sum(axis=1) for g in (1, 2, 3, 4)], axis=1)  # how much of each limb a point follows
far_ends = [bi[b] for b in bones if b.startswith(('LowerArm', 'Hand', 'LowerLeg', 'Foot'))]
fe = Wt[:, far_ends].sum(axis=1); tw = Wt[:, :4].sum(axis=1)
bad = []
for p in me.polygons:
    vs = list(p.vertices)
    pv = part[vs]
    strong = set(int(g) for g in np.where(pv.max(axis=0) > 0.25)[0])
    # a forearm, hand, shin or foot never joins the body straight on: only through its upper arm or thigh
    if len(strong) > 1 or (fe[vs].max() > 0.6 and tw[vs].max() > 0.6): bad.append(p.index)
print('BRIDGES', len(bad))
if bad:
    import bmesh
    bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[bm.faces[i] for i in bad], context='FACES_ONLY')
    bm.to_mesh(me); bm.free()

dom_b = Wt.argmax(axis=1)
cnts = {b: int((dom_b == bi[b]).sum()) for b in bones}
print('COUNTS', ' '.join(f'{b}:{c}' for b, c in cnts.items()))
for s_ in 'LR':
    for b in ('UpperLeg', 'LowerLeg', 'Foot', 'UpperArm', 'LowerArm', 'Hand'):
        if cnts[f'{b}.{s_}'] < 0.004 * n: print('WARN few points on', f'{b}.{s_}', cnts[f'{b}.{s_}'])
for b in bones: M.vertex_groups.new(name=b)
for b in bones:
    vg = M.vertex_groups[b]; j = bi[b]
    nz_ = np.where(Wt[:, j] > 0)[0]
    for i in nz_: vg.add([int(i)], float(Wt[i, j]), 'REPLACE')

# parent the mesh to the armature, keeping where it is
M.parent = arm_ob
M.matrix_parent_inverse = arm_ob.matrix_world.inverted()
mod = M.modifiers.new('Armature', 'ARMATURE'); mod.object = arm_ob

bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=dst, use_selection=False, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, bake_anim=False,
                         use_armature_deform_only=False, path_mode='STRIP')
bpy.ops.wm.save_as_mainfile(filepath=dst.replace('.fbx', '.blend'))
print('RIGGED', os.path.basename(src), 'arms', marks['arms_found'], 'crotch %.2f neck %.2f H %.2f' % (marks['crotch'] / H, marks['neck'] / H, H))
