# low-poly kit: chunky flat-coloured parts merged into one mesh, coloured through a shared palette texture
import bpy, bmesh, math, random, os
from mathutils import Vector, Matrix, Euler

PAL = {
 # woods
 'wood': '#A9713D', 'wood_l': '#C8925A', 'wood_d': '#7A4F2B', 'wood_dd': '#5C3A1E', 'plank': '#B5834F', 'bark': '#6B4A2B',
 # stone/metal
 'stone': '#9A968E', 'stone_l': '#B8B5AE', 'stone_d': '#6E6A62', 'rock': '#8E8A80', 'rock_d': '#5F5B55',
 'metal': '#8C99A6', 'metal_l': '#B8BCC2', 'metal_d': '#5A6470', 'iron': '#3D4A55', 'dark': '#2E2E2E', 'black': '#1E1E1E', 'tire': '#262626',
 'rust': '#A0522D', 'rust_d': '#7A3B22', 'rust_l': '#C26A3A',
 # paints
 'red': '#C0392B', 'red_l': '#E85D4A', 'red_d': '#8E2A22', 'orange': '#F08A3C', 'yellow': '#F2C14E', 'yellow_d': '#C9A13A',
 'blue': '#4F81BD', 'blue_d': '#3E6E8E', 'blue_l': '#7FB0DE', 'teal': '#3E9C8F', 'green_p': '#5E8E4E', 'olive': '#6A7A4A', 'olive_d': '#4E5A36',
 'cream': '#F2E8D5', 'white': '#EDEDE8', 'beige': '#D9B27C', 'pink': '#E07A8A', 'purple': '#6B3FA0',
 'mint': '#A8D5BA', 'brick': '#B5533C', 'brick_d': '#8E4B3A', 'roof_r': '#B5332E', 'roof_b': '#3E5E7E', 'roof_g': '#4E6E4E',
 'cloth': '#E8DCC0', 'cloth_r': '#D9534F', 'canvas': '#C9B98A', 'canvas_d': '#9A8B5E', 'leather': '#8B5A2B',
 # nature
 'leaf': '#5E9E4E', 'leaf_l': '#8FC46A', 'leaf_d': '#3F7A3A', 'pine': '#3E7A4A', 'pine_d': '#2C5E3A', 'grass': '#7AB55C', 'dirt': '#8A6A45', 'dirt_d': '#6A5035',
 'sand': '#E0C890', 'snow': '#F2F6FA', 'ice': '#BFE3F2', 'ice_d': '#8CC4DE', 'water': '#4A90C2',
 'berry': '#C0304B', 'flower_y': '#FFD166', 'flower_p': '#E86FA0', 'flower_w': '#FFFFFF', 'mush': '#D93B3B',
 'crystal': '#A070E0', 'crystal_l': '#C9A0FF', 'crystal_d': '#6B3FA0', 'glow': '#FFE7A0', 'lamp': '#FFD58A', 'glass': '#9FC8DC', 'glass_d': '#5F8CA4',
 'coal': '#33302E', 'copper': '#C87533', 'copper_l': '#E8955A', 'gold': '#E0B040', 'gold_l': '#F5D36A', 'ironore': '#B07A5A',
 'skin': '#E0B08A', 'hay': '#D9C06A', 'paper': '#F0EAD8', 'map': '#E8D8A8', 'green_d': '#2F5E3E', 'concrete': '#B8B4AA', 'concrete_d': '#8F8B82', 'asphalt': '#4A4A4C',
 'can_r': '#D04A3A', 'can_g': '#5CA04A', 'can_b': '#3A70C0', 'can_y': '#E8C040', 'med': '#E8E8E8', 'cross': '#D93B3B',
}
NAMES = list(PAL.keys())
SW = 16; COLS = 16
def hexrgb(h): h = h.lstrip('#'); return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))

def palette_png(path, shift=None):
    from PIL import Image
    rows = (len(NAMES) + COLS - 1) // COLS
    im = Image.new('RGB', (COLS * SW, 16 * SW), (128, 128, 128))
    for i, n in enumerate(NAMES):
        r, g, b = hexrgb(PAL[n])
        if shift: r, g, b = shift(n, (r, g, b))
        c = tuple(int(max(0, min(1, v)) * 255) for v in (r, g, b))
        x, y = (i % COLS) * SW, (i // COLS) * SW
        for yy in range(y, y + SW):
            for xx in range(x, x + SW): im.putpixel((xx, yy), c)
    im.save(path)

def uv_of(col):
    i = NAMES.index(col)
    u = ((i % COLS) + 0.5) / COLS
    v = 1 - ((i // COLS) + 0.5) / 16
    return (u, v)

class Model:
    def __init__(s, seed=1):
        s.parts = []  # (bmesh, colour, objname)
        s.rng = random.Random(seed)
        s.obj = 'body'
        s.stack = [Matrix.Identity(4)]
    def _add(s, bm, col, M):
        bmesh.ops.transform(bm, matrix=s.stack[-1] @ M, verts=bm.verts)
        s.parts.append((bm, col, s.obj))
        return bm

    @staticmethod
    def mat(pos=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1)):
        return Matrix.Translation(Vector(pos)) @ Euler([math.radians(a) for a in rot]).to_matrix().to_4x4() @ Matrix.Diagonal(Vector(scale).to_4d())

    # box: size, base-centre or centre position
    def box(s, size, pos=(0, 0, 0), col='wood', rot=(0, 0, 0), bevel=0.0, base=True, taper=None):
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
        if taper:  # shrink top face x/y
            for v in bm.verts:
                if v.co.z > 0: v.co.x *= taper[0]; v.co.y *= taper[1]
        bmesh.ops.scale(bm, vec=Vector(size), verts=bm.verts)
        if bevel > 0:
            bmesh.ops.bevel(bm, geom=list(bm.edges), offset=min(bevel, min(size) * 0.45), segments=1, affect='EDGES', profile=0.5)
        z = size[2] / 2 if base else 0
        return s._add(bm, col, s.mat((pos[0], pos[1], pos[2] + z), rot))

    def cyl(s, r, h, pos=(0, 0, 0), col='wood', rot=(0, 0, 0), sides=8, r2=None, base=True, bevel=0.0):
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, segments=sides, radius1=r, radius2=r if r2 is None else r2, depth=h)
        if bevel > 0:
            bmesh.ops.bevel(bm, geom=[e for e in bm.edges if len(e.link_faces) == 2 and abs(e.link_faces[0].normal.z) > 0.9 or abs(e.link_faces[1].normal.z) > 0.9], offset=bevel, segments=1, affect='EDGES')
        # base at local 0 then rotate so a rotated cylinder pivots at its base centre
        bmesh.ops.translate(bm, vec=Vector((0, 0, h / 2 if base else 0)), verts=bm.verts)
        return s._add(bm, col, s.mat(pos, rot))

    def cone(s, r, h, pos=(0, 0, 0), col='pine', rot=(0, 0, 0), sides=8, r2=0.0):
        return s.cyl(r, h, pos, col, rot, sides, r2=r2)

    def ball(s, r, pos=(0, 0, 0), col='leaf', scale=(1, 1, 1), sub=1, jitter=0.0, rot=(0, 0, 0), flat_bottom=False):
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=r)
        if jitter:
            for v in bm.verts: v.co += Vector([s.rng.uniform(-jitter, jitter) * r for _ in range(3)])
        if flat_bottom:
            for v in bm.verts:
                if v.co.z < -r * 0.35: v.co.z = -r * 0.35
        bmesh.ops.scale(bm, vec=Vector(scale), verts=bm.verts)
        return s._add(bm, col, s.mat(pos, rot))

    def rock(s, r, pos=(0, 0, 0), col='rock', scale=(1, 1, 0.75), jitter=0.22, rot=(0, 0, 0)):
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=1, radius=r)
        for v in bm.verts: v.co += Vector([s.rng.uniform(-jitter, jitter) * r for _ in range(3)])
        for v in bm.verts:
            if v.co.z < -r * 0.3: v.co.z = -r * 0.3
        bmesh.ops.scale(bm, vec=Vector(scale), verts=bm.verts)
        bmesh.ops.translate(bm, vec=Vector((0, 0, r * 0.3 * scale[2])), verts=bm.verts)
        return s._add(bm, col, s.mat(pos, (rot[0], rot[1], rot[2] or s.rng.uniform(0, 360))))

    # gable roof prism: width along x (ridge along y if ridge='y')
    def roof(s, w, d, h, pos=(0, 0, 0), col='roof_r', rot=(0, 0, 0), over=0.0, thick=0.08, stripes=0, col2=None):
        if stripes:
            # shingle rows on both slopes, parallel to the ridge (ridge runs along local y)
            w2, d2 = w / 2 + over, d / 2 + over
            ang = math.degrees(math.atan2(h, w / 2)); L = math.hypot(w / 2, h) + over * (math.hypot(w / 2, h) / (w / 2))
            with s.at(pos, rot):
                for side in (-1, 1):
                    for i in range(stripes):
                        f = (i + 0.5) / stripes
                        x = side * (w2 - f * w2); z = (h + over * h / (w / 2)) * f - over * h / (w / 2)
                        c = col2 if i % 2 else col
                        s.box((L / stripes * 1.04, d2 * 2, 0.07), (x, 0, z + 0.02), c, rot=(0, -side * ang, 0), base=False)
        bm = bmesh.new()
        w2, d2 = w / 2 + over, d / 2 + over
        vs = [bm.verts.new(p) for p in [(-w2, -d2, 0), (w2, -d2, 0), (0, -d2, h), (-w2, d2, 0), (w2, d2, 0), (0, d2, h)]]
        F = [(0, 1, 2), (5, 4, 3), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)]
        for f in F: bm.faces.new([vs[i] for i in f])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        return s._add(bm, col, s.mat(pos, rot))

    def wedge(s, size, pos=(0, 0, 0), col='wood', rot=(0, 0, 0)):
        # ramp: high at -y, low at +y
        w, d, h = size; bm = bmesh.new()
        vs = [bm.verts.new(p) for p in [(-w/2, -d/2, 0), (w/2, -d/2, 0), (w/2, d/2, 0), (-w/2, d/2, 0), (-w/2, -d/2, h), (w/2, -d/2, h)]]
        for f in [(0, 1, 2, 3), (0, 4, 5, 1), (1, 5, 2), (0, 3, 4), (3, 2, 5, 4)]: bm.faces.new([vs[i] for i in f])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        return s._add(bm, col, s.mat(pos, rot))

    def poly(s, pts, h, pos=(0, 0, 0), col='stone', rot=(0, 0, 0)):
        # extruded 2D polygon (x,y) up h
        bm = bmesh.new()
        f = bm.faces.new([bm.verts.new((x, y, 0)) for x, y in pts])
        r = bmesh.ops.extrude_face_region(bm, geom=[f])
        bmesh.ops.translate(bm, vec=Vector((0, 0, h)), verts=[v for v in r['geom'] if isinstance(v, bmesh.types.BMVert)])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        return s._add(bm, col, s.mat(pos, rot))

    def plank_wall(s, w, h, pos, col='plank', rot=(0, 0, 0), n=None, t=0.08, cols=None):
        # horizontal planks with tiny gaps and slight colour variety
        n = n or max(2, int(h / 0.25))
        ph = h / n
        for i in range(n):
            c = cols[i % len(cols)] if cols else col
            bm = s.box((w * s.rng.uniform(0.97, 1.0), t, ph * 0.9), (0, 0, i * ph), c)
            bmesh.ops.transform(bm, matrix=s.mat(pos, rot), verts=bm.verts)

    def beam(s, p0, p1, t=0.08, col='wood_d', round_=False, sides=6):
        p0, p1 = Vector(p0), Vector(p1); d = p1 - p0; L = d.length
        q = d.normalized().to_track_quat('Z', 'Y')
        bm = bmesh.new()
        if round_: bmesh.ops.create_cone(bm, cap_ends=True, segments=sides, radius1=t / 2, radius2=t / 2, depth=L)
        else:
            bmesh.ops.create_cube(bm, size=1.0); bmesh.ops.scale(bm, vec=Vector((t, t, L)), verts=bm.verts)
        M = Matrix.Translation((p0 + p1) / 2) @ q.to_matrix().to_4x4()
        return s._add(bm, col, M)

    def at(s, pos=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1)):
        import contextlib
        @contextlib.contextmanager
        def cm():
            s.stack.append(s.stack[-1] @ s.mat(pos, rot, scale))
            try: yield
            finally: s.stack.pop()
        return cm()

    def group(s, name):
        s.obj = name

    # build blender objects (one per group), returns list
    def build(s, name):
        groups = {}
        for bm, col, g in s.parts: groups.setdefault(g, []).append((bm, col))
        out = []
        for g, items in groups.items():
            me = bpy.data.meshes.new(g)
            big = bmesh.new()
            uvl = big.loops.layers.uv.new('UVMap')
            for bm, col in items:
                tmp = bpy.data.meshes.new('t'); bm.to_mesh(tmp)
                off = len(big.faces)
                big.from_mesh(tmp)
                uvl = big.loops.layers.uv.active
                uv = uv_of(col)
                big.faces.ensure_lookup_table()
                for f in big.faces[off:]:
                    for l in f.loops: l[uvl].uv = uv
                bpy.data.meshes.remove(tmp)
            big.to_mesh(me)
            for p in me.polygons: p.use_smooth = False
            ob = bpy.data.objects.new(g, me)
            bpy.context.scene.collection.objects.link(ob)
            out.append(ob)
        return out
