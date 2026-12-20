# Low-poly 3D item icons (v0.44 sample set): detailed low-poly models rendered at a 3/4 angle, with an outline and a soft shadow.
# python icons.py -- OUTDIR [Key ...]   (needs Blender's Python: pip install bpy; Pillow for the outline)
import bpy, sys, os, math, zlib
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'lowpoly'))
import kit
from mathutils import Vector, Matrix
# a few extra colours for icons (appended: the order of the game palette is untouched)
for k, v in {'meat': '#8E4A2A', 'meat_d': '#5C2C17', 'meat_l': '#B0663C', 'bone': '#EFE4C9', 'berry_l': '#E4566E', 'tape': '#34404F',
             'leather_l': '#AE7440', 'leather_d': '#6A4220', 'string': '#EDE6CF', 'grain': '#9A6434', 'steel': '#A9B3BD', 'steel_d': '#6F7A86'}.items():
    if k not in kit.PAL: kit.PAL[k] = v
kit.NAMES = list(kit.PAL.keys())
REG = {}
def icon(tilt=0.0, zoom=1.0):
    def d(f): REG[f.__name__] = (f, tilt, zoom); return f
    return d
R = math.radians

def ring(m, r, z, col, t=0.02, sides=8): m.cyl(r, t, (0, 0, z), col, sides=sides)

@icon()
def res_Wood(m):
    for (x, z) in ((-0.2, 0.18), (0.2, 0.18), (0.0, 0.5)):
        with m.at((x, 0, z), (90, 0, 0)):
            m.cyl(0.19, 1.0, (0, 0, -0.5), 'bark', sides=9)
            for e in (-0.5, 0.5):
                s = 1 if e > 0 else -1
                m.cyl(0.165, 0.012, (0, 0, e - (0.006 if s > 0 else 0.006)), 'wood_l', sides=9)
                m.cyl(0.11, 0.014, (0, 0, e - 0.006), 'grain', sides=9)
                m.cyl(0.05, 0.016, (0, 0, e - 0.006), 'wood_l', sides=7)
            for k in range(5):  # bark ridges
                a = k * 1.3
                m.box((0.03, 0.03, 0.8), (math.cos(a) * 0.185, math.sin(a) * 0.185, -0.4), 'wood_dd', base=True)
    with m.at((0.15, -0.1, 0.62), (60, 0, 30)): m.cyl(0.05, 0.22, (0, 0, 0), 'bark', sides=6)

@icon()
def res_Stone(m):
    m.rock(0.36, (-0.15, 0.05, 0), 'rock', scale=(1.15, 1.0, 0.85), jitter=0.2)
    m.rock(0.3, (0.28, -0.05, 0), 'stone', scale=(1.0, 1.1, 0.8), jitter=0.22)
    m.rock(0.26, (0.05, 0.28, 0), 'stone_d', scale=(1.0, 1.0, 0.9), jitter=0.22)
    m.rock(0.22, (0.08, -0.05, 0.36), 'stone', scale=(1.1, 1.0, 0.85), jitter=0.2)
    m.rock(0.09, (-0.42, -0.25, 0), 'stone_d', jitter=0.25); m.rock(0.07, (0.45, 0.3, 0), 'stone', jitter=0.25)

@icon()
def res_Scrap(m):
    with m.at((0.15, 0.05, 0.08), (75, 0, 10)):  # a gear
        m.cyl(0.24, 0.07, (0, 0, 0), 'rust', sides=12); m.cyl(0.08, 0.09, (0, 0, -0.01), 'rust_d', sides=8)
        for k in range(10): a = k * 36
        for k in range(10):
            with m.at((0, 0, 0), (0, 0, k * 36)): m.box((0.07, 0.08, 0.07), (0.27, 0, 0), 'rust_l')
    with m.at((-0.25, -0.05, 0.02), (8, -12, 35)): m.box((0.55, 0.32, 0.03), (0, 0, 0), 'metal', taper=(0.85, 1.0))
    with m.at((-0.25, -0.05, 0.06), (8, -12, 35)):
        for x in (-0.2, 0.2): m.cyl(0.025, 0.02, (x, 0.11, 0), 'metal_d', sides=6)
    with m.at((-0.05, 0.3, 0.05), (0, 80, -30)):  # a bolt
        m.cyl(0.035, 0.3, (0, 0, 0), 'steel', sides=6); m.cyl(0.065, 0.06, (0, 0, 0.3), 'steel_d', sides=6)
    with m.at((0.35, -0.28, 0.05), (0, 90, 60)): m.cyl(0.06, 0.32, (0, 0, 0), 'metal_d', sides=8); 
    m.box((0.18, 0.1, 0.03), (-0.3, 0.3, 0.0), 'rust_l', rot=(0, 0, 20))

@icon()
def res_Iron(m):
    m.rock(0.42, (0, 0, 0), 'rock_d', scale=(1.15, 1.0, 1.25), jitter=0.2)
    for k, (x, y, z) in enumerate(((0.25, -0.3, 0.25), (-0.2, -0.32, 0.35), (0.05, -0.2, 0.55), (0.38, 0.05, 0.4), (-0.35, -0.05, 0.2))):
        m.box((0.13, 0.1, 0.1), (x, y, z), ('ironore', 'rust', 'rust_l', 'ironore', 'rust_d')[k], rot=(k * 31, k * 17, k * 47), base=False)
    for k, (x, y, z) in enumerate(((0.1, -0.38, 0.12), (-0.05, -0.36, 0.48), (0.3, -0.22, 0.5))):
        m.box((0.04, 0.03, 0.04), (x, y, z), 'steel', rot=(k * 20, 40, 10), base=False)

@icon()
def res_Crystal(m):
    m.rock(0.34, (0, 0, -0.05), 'rock_d', scale=(1.4, 1.2, 0.5), jitter=0.2)
    for (x, y, h, r, rx, ry, c) in ((0, 0, 0.95, 0.14, 0, 0, 'crystal_l'), (0.2, -0.05, 0.65, 0.11, 0, 22, 'crystal'), (-0.2, 0.0, 0.7, 0.11, 0, -20, 'crystal'),
                                    (0.05, -0.2, 0.5, 0.09, -25, 5, 'crystal_l'), (-0.1, 0.2, 0.55, 0.09, 22, -8, 'crystal_d'), (0.28, 0.15, 0.4, 0.07, 18, 30, 'crystal_l')):
        with m.at((x, y, 0.05), (rx, ry, 0)):
            m.cyl(r, h * 0.75, (0, 0, 0), c, sides=6)
            m.cyl(r, h * 0.25, (0, 0, h * 0.75), c, sides=6, r2=0.0)

@icon()
def IronBar(m):
    def ingot(x, y, z, c, c2):
        m.box((0.5, 0.24, 0.13), (x, y, z), c, taper=(0.82, 0.72), bevel=0.01)
        m.box((0.2, 0.06, 0.01), (x, y, z + 0.13), c2)
    ingot(-0.14, -0.15, 0, 'steel', 'steel_d'); ingot(0.18, 0.12, 0, 'metal', 'metal_d'); ingot(0.02, -0.02, 0.135, 'steel', 'steel_d')

@icon(tilt=-38, zoom=1.0)
def StoneAxe(m):
    m.cyl(0.03, 0.95, (0, 0, 0), 'wood', sides=7); m.cyl(0.033, 0.05, (0, 0, 0), 'wood_d', sides=7)
    for k in range(6): m.box((0.006, 0.066, 0.95), (math.cos(k) * 0.03, 0, 0), 'grain', rot=(0, 0, k * 60)) if False else None
    for k in range(5): ring(m, 0.038, 0.66 + k * 0.025, 'canvas_d' if k % 2 else 'canvas', 0.02, 7)
    m.beam((-0.04, 0, 0.66), (0.05, 0, 0.78), 0.012, 'canvas_d'); m.beam((0.05, 0, 0.66), (-0.04, 0, 0.78), 0.012, 'canvas_d')
    m.poly([(0.0, -0.07), (0.24, -0.12), (0.31, -0.02), (0.31, 0.04), (0.25, 0.13), (0.0, 0.08), (-0.07, 0.0)], 0.08, (0, 0.04, 0.68), 'stone', rot=(90, 0, 0))
    m.poly([(0.24, -0.11), (0.3, -0.02), (0.3, 0.04), (0.25, 0.12)], 0.085, (0, 0.0425, 0.68), 'stone_l', rot=(90, 0, 0))

@icon(tilt=-38)
def IronPickaxe(m):
    m.cyl(0.028, 0.95, (0, 0, 0), 'wood', sides=7); m.cyl(0.032, 0.04, (0, 0, 0), 'wood_d', sides=7)
    for k in range(7): ring(m, 0.034, 0.05 + k * 0.035, 'leather' if k % 2 else 'leather_d', 0.03, 7)
    m.box((0.09, 0.08, 0.1), (0, 0, 0.8), 'iron', bevel=0.01)
    pts = [(-0.42, 0.72), (-0.3, 0.8), (-0.15, 0.86), (0.0, 0.88), (0.15, 0.86), (0.3, 0.8), (0.42, 0.72)]
    for i in range(len(pts) - 1):
        (x0, z0), (x1, z1) = pts[i], pts[i + 1]
        w = 0.06 - abs(i - 2.5) * 0.008
        m.beam((x0, 0, z0), (x1, 0, z1), w, 'steel' if i in (2, 3) else 'metal')
    m.cone(0.03, 0.07, (0.42, 0, 0.72), 'steel', rot=(0, 120, 0), sides=4); m.cone(0.03, 0.07, (-0.42, 0, 0.72), 'steel', rot=(0, -120, 0), sides=4)

@icon(tilt=-35)
def bow_0(m):
    arc = [(-0.06 + 0.12 * (1 - math.cos(a)) * 1.0, 0.55 * math.sin(a)) for a in [R(-90 + i * 15) for i in range(13)]]
    pts = [(x * 1.6, z) for x, z in arc]
    for i in range(len(pts) - 1):
        (x0, z0), (x1, z1) = pts[i], pts[i + 1]
        t = 0.045 - abs(i - 5.5) * 0.004
        m.beam((x0, 0, z0 + 0.55), (x1, 0, z1 + 0.55), t, 'wood_d' if i % 2 else 'wood', round_=True, sides=6)
    for k in range(4): ring(m, 0.04, 0.47 + k * 0.04, 'leather' if k % 2 else 'leather_d', 0.035, 6) if False else m.box((0.07, 0.07, 0.035), (pts[6][0], 0, 0.47 + k * 0.04 + 0.0), 'leather' if k % 2 else 'leather_d')
    m.beam((pts[0][0] + 0.01, 0, pts[0][1] + 0.55), (pts[-1][0] + 0.01, 0, pts[-1][1] + 0.55), 0.008, 'string')
    for p in (pts[0], pts[-1]): m.box((0.04, 0.04, 0.04), (p[0], 0, p[1] + 0.53), 'dark')

@icon(tilt=-40)
def Arrow(m):
    for k, (dx, dy, rz) in enumerate(((-0.06, 0, -4), (0.0, 0.04, 0), (0.06, -0.02, 5))):
        with m.at((dx, dy, 0), (0, rz, 0)):
            m.cyl(0.011, 0.9, (0, 0, 0), 'wood_l', sides=6)
            m.cone(0.035, 0.1, (0, 0, 0.9), 'steel', sides=4); m.cyl(0.016, 0.03, (0, 0, 0.88), 'steel_d', sides=6)
            for f in range(3):
                with m.at((0, 0, 0.04), (0, 0, f * 120 + k * 20)): m.wedge((0.008, 0.06, 0.16), (0, 0.034, 0), 'red' if f else 'white', rot=(0, 0, 0))
            m.cyl(0.014, 0.025, (0, 0, 0.0), 'wood_d', sides=6)
    for z in (0.32, 0.36): m.box((0.16, 0.08, 0.02), (0, 0.01, z), 'string')

@icon()
def Medkit(m):
    m.box((0.7, 0.38, 0.46), (0, 0, 0), 'med', bevel=0.04)
    m.box((0.72, 0.4, 0.04), (0, 0, 0.3), 'stone_l', bevel=0.01)
    m.box((0.08, 0.02, 0.26), (0, -0.2, 0.08), 'cross'); m.box((0.26, 0.02, 0.08), (0, -0.2, 0.17), 'cross')
    m.box((0.06, 0.015, 0.1), (0, 0.0, 0.47), 'cross') if False else None
    m.box((0.1, 0.05, 0.1), (-0.24, -0.205, 0.3), 'metal'); m.box((0.1, 0.05, 0.1), (0.24, -0.205, 0.3), 'metal')
    m.beam((-0.16, 0, 0.46), (-0.12, 0, 0.56), 0.035, 'dark'); m.beam((-0.12, 0, 0.56), (0.12, 0, 0.56), 0.035, 'dark'); m.beam((0.12, 0, 0.56), (0.16, 0, 0.46), 0.035, 'dark')
    m.box((0.08, 0.04, 0.02), (0.0, -0.2, 0.36), 'metal_d') if False else None

@icon()
def Berries(m):
    pos = [(0, 0, 0.12), (0.17, 0.05, 0.1), (-0.17, 0.04, 0.1), (0.08, -0.15, 0.1), (-0.09, -0.14, 0.11), (0.05, 0.16, 0.12), (-0.07, 0.15, 0.1),
           (0.0, -0.02, 0.28), (0.13, -0.06, 0.26), (-0.12, -0.05, 0.27), (0.04, 0.09, 0.3)]
    for k, (x, y, z) in enumerate(pos):
        m.ball(0.095, (x, y, z), 'berry' if k % 3 else 'berry_l', sub=2)
        m.ball(0.025, (x - 0.03, y - 0.05, z + 0.05), 'flower_w', sub=1) if k % 2 == 0 else None
    for k, (x, y, rz) in enumerate(((0.18, 0.2, 30), (-0.22, 0.16, 140), (0.24, -0.08, -20))):
        with m.at((x, y, 0.2), (0, 0, rz)):
            m.poly([(0, 0), (0.1, 0.05), (0.22, 0.02), (0.28, 0), (0.22, -0.02), (0.1, -0.05)], 0.012, (0, 0, 0), 'leaf' if k % 2 else 'leaf_d', rot=(-15, 0, 0))
    m.beam((0.0, 0.05, 0.36), (0.06, 0.12, 0.5), 0.018, 'leaf_d')

@icon()
def CookedMeat(m):
    pts = [(-0.3, -0.05), (-0.25, -0.2), (-0.05, -0.27), (0.18, -0.22), (0.3, -0.05), (0.27, 0.15), (0.08, 0.25), (-0.15, 0.22), (-0.3, 0.1)]
    m.poly(pts, 0.11, (0, 0, 0), 'meat_d')
    m.poly([(x * 0.93, y * 0.93) for x, y in pts], 0.02, (0, 0, 0.11), 'meat')
    m.poly([(x * 0.55 + 0.02, y * 0.5) for x, y in pts], 0.012, (0, 0, 0.13), 'meat_l')
    for k in range(4):
        m.box((0.5, 0.025, 0.012), (0.0, -0.15 + k * 0.1, 0.135), 'meat_d', rot=(0, 0, 35))
    with m.at((-0.28, 0.0, 0.06), (0, 90, 200)):
        m.cyl(0.035, 0.32, (0, 0, 0), 'bone', sides=7)
        m.ball(0.05, (0.02, 0, 0.33), 'bone'); m.ball(0.05, (-0.03, 0, 0.33), 'bone')

@icon(tilt=-40)
def bat_0(m):
    m.cyl(0.03, 0.04, (0, 0, 0), 'wood_d', sides=8, r2=0.024)
    m.cyl(0.024, 0.3, (0, 0, 0.04), 'wood_l', sides=8)
    for k in range(6): ring(m, 0.028, 0.06 + k * 0.04, 'tape' if k % 2 else 'dark', 0.035, 8)
    m.cyl(0.026, 0.62, (0, 0, 0.34), 'wood_l', sides=10, r2=0.052)
    m.cyl(0.052, 0.05, (0, 0, 0.96), 'wood_l', sides=10, r2=0.036)
    m.box((0.008, 0.02, 0.2), (0.03, -0.035, 0.6), 'grain', rot=(0, 3, 0))

@icon()
def LeatherVest(m):
    body = [(-0.3, 0.0), (0.3, 0.0), (0.32, 0.5), (0.22, 0.62), (0.12, 0.66), (0.06, 0.5), (-0.06, 0.5), (-0.12, 0.66), (-0.22, 0.62), (-0.32, 0.5)]
    m.poly(body, 0.16, (0, 0.08, 0), 'leather', rot=(90, 0, 0))
    m.poly([(-0.03, 0.0), (0.03, 0.0), (0.03, 0.5), (-0.03, 0.5)], 0.17, (0, 0.085, 0), 'leather_d', rot=(90, 0, 0))
    for k in range(3):
        z = 0.12 + k * 0.13
        m.box((0.2, 0.02, 0.035), (0, -0.09, z), 'leather_d'); m.box((0.05, 0.03, 0.05), (0.03, -0.095, z - 0.008), 'gold')
    for s in (-1, 1):
        m.box((0.07, 0.17, 0.03), (s * 0.17, 0, 0.62), 'leather_d', rot=(0, s * 20, 0))
        for k in range(4): m.box((0.02, 0.01, 0.012), (s * 0.24, -0.088, 0.08 + k * 0.1), 'string')
    m.box((0.12, 0.02, 0.08), (-0.18, -0.09, 0.2), 'leather_l')

@icon()
def Backpack(m):
    m.box((0.5, 0.34, 0.62), (0, 0, 0), 'canvas', bevel=0.05)
    m.box((0.52, 0.36, 0.16), (0, 0, 0.5), 'canvas_d', bevel=0.03, taper=(0.95, 0.9))
    m.box((0.36, 0.08, 0.26), (0, -0.2, 0.08), 'canvas_d', bevel=0.03)
    for x in (-0.12, 0.12): m.box((0.05, 0.02, 0.36), (x, -0.25, 0.08), 'leather_d'); m.box((0.06, 0.03, 0.05), (x, -0.255, 0.3), 'metal')
    for s in (-1, 1): m.box((0.08, 0.24, 0.3), (s * 0.29, 0, 0.1), 'canvas_d', bevel=0.02)
    with m.at((0, 0.0, 0.7), (0, 90, 0)): m.cyl(0.08, 0.5, (0, 0, -0.25), 'olive', sides=8)
    for x in (-0.18, 0.18): m.box((0.03, 0.2, 0.02), (x, 0, 0.73), 'leather_d')
    m.box((0.05, 0.02, 0.2), (0, -0.19, 0.44), 'leather_d'); m.box((0.06, 0.03, 0.05), (0, -0.2, 0.38), 'metal')

# ------------------------------------------------------------------ rendering
def render(key, out):
    f, tilt, zoom = REG[key]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m = kit.Model(seed=zlib.crc32(key.encode()))
    f(m)
    obs = m.build(key)
    pal = os.path.join(out, '_palette.png')
    if not os.path.exists(pal): kit.palette_png(pal)
    mat = bpy.data.materials.new('pal'); mat.use_nodes = True
    nt = mat.node_tree; tex = nt.nodes.new('ShaderNodeTexImage'); tex.image = bpy.data.images.load(pal); tex.interpolation = 'Closest'
    b = nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = 0.62
    nt.links.new(tex.outputs[0], b.inputs['Base Color'])
    for o in obs: o.data.materials.append(mat)
    view = Vector((0.55, -1.0, 0.8)).normalized()
    if tilt:
        rot = Matrix.Rotation(R(tilt), 4, view)
        for o in obs: o.matrix_world = rot @ o.matrix_world
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ v.co for o in obs for v in o.data.vertices]
    sc = bpy.context.scene
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); cam.data.type = 'ORTHO'; sc.collection.objects.link(cam); sc.camera = cam
    q = (-view).to_track_quat('-Z', 'Y'); cam.rotation_euler = q.to_euler()
    right = q @ Vector((1, 0, 0)); up = q @ Vector((0, 1, 0))
    xs = [p.dot(right) for p in pts]; ys = [p.dot(up) for p in pts]; ds = [p.dot(view) for p in pts]
    cxp, cyp = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2
    cam.location = right * cxp + up * cyp + view * (max(ds) + 5)
    cam.data.ortho_scale = max(max(xs) - min(xs), max(ys) - min(ys)) * 1.12 / zoom
    cam.data.clip_end = 100
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 48; sc.cycles.use_denoising = False
    sc.render.resolution_x = sc.render.resolution_y = 256; sc.render.film_transparent = True
    sc.view_settings.view_transform = 'Standard'
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (0.75, 0.78, 0.85, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 0.55
    def sun(e, rx, rz, c):
        l = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); l.data.energy = e; l.data.color = c; l.data.angle = R(8)
        l.rotation_euler = (R(rx), 0, R(rz)); sc.collection.objects.link(l)
    sun(2.7, 38, -40, (1.0, 0.95, 0.86)); sun(0.9, 60, 140, (0.75, 0.85, 1.0))
    raw = os.path.join(out, f'_{key}_raw.png')
    sc.render.filepath = raw
    bpy.ops.render.render(write_still=True)
    finish(raw, os.path.join(out, f'{key}.png'))
    os.remove(raw)

def finish(raw, dst):
    from PIL import Image, ImageFilter, ImageChops
    im = Image.open(raw).convert('RGBA')
    a = im.split()[3]
    outline = a.filter(ImageFilter.MaxFilter(7))
    shadow = a.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(5))
    base = Image.new('RGBA', im.size, (0, 0, 0, 0))
    sh = Image.new('RGBA', im.size, (20, 12, 8, 0)); sh.putalpha(shadow.point(lambda v: int(v * 0.45)))
    base.alpha_composite(sh, (3, 6))
    ol = Image.new('RGBA', im.size, (38, 26, 18, 0)); ol.putalpha(outline)
    base.alpha_composite(ol)
    base.alpha_composite(im)
    base.resize((128, 128), Image.LANCZOS).save(dst)
    base.save(dst.replace('.png', '@2x.png'))

if __name__ == '__main__':
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    out = argv[0] if argv else '/tmp/icons3d'
    os.makedirs(out, exist_ok=True)
    keys = argv[1:] or list(REG.keys())
    for k in keys:
        render(k, out); print('ICON', k)
