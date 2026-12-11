# Builds the low-poly models: python run.py -- <Key> [Key...] (or ALL). Needs Blender's Python: pip install bpy
# FBX go to $LP_OUT (default /tmp/lowpoly/out), preview renders to $LP_PREV. Set NOREN=1 to skip renders.
import bpy, sys, os, math, importlib, json
sys.path.insert(0, os.path.dirname(__file__))
import kit
from mathutils import Vector
argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.environ.get('LP_OUT', '/tmp/lowpoly/out'); PREV = os.environ.get('LP_PREV', '/tmp/lowpoly/prev'); os.makedirs(OUT, exist_ok=True); os.makedirs(PREV, exist_ok=True)
PALPNG = os.path.join(OUT, 'Palette.png')
if not os.path.exists(PALPNG): kit.palette_png(PALPNG)
import models
importlib.reload(models)
keys = argv if argv and argv[0] != 'ALL' else list(models.REG.keys())
render = os.environ.get('NOREN') is None
dims = json.load(open(os.path.join(HERE, 'dims.json'))) if os.path.exists(os.path.join(HERE, 'dims.json')) else {}

def setup_render():
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 12; sc.cycles.use_denoising = False
    sc.render.resolution_x = sc.render.resolution_y = 256
    sc.render.film_transparent = False
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (0.85, 0.88, 0.92, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 0.9
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sun.data.energy = 3.2; sun.rotation_euler = (math.radians(40), math.radians(10), math.radians(-35))
    sc.collection.objects.link(sun)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); cam.data.type = 'ORTHO'; sc.collection.objects.link(cam); sc.camera = cam
    return cam

def palmat():
    m = bpy.data.materials.new('pal'); m.use_nodes = True
    nt = m.node_tree; tex = nt.nodes.new('ShaderNodeTexImage'); tex.image = bpy.data.images.load(PALPNG); tex.interpolation = 'Closest'
    b = nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = 0.9
    nt.links.new(tex.outputs[0], b.inputs['Base Color']); return m

for k in keys:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    import zlib; m = kit.Model(seed=zlib.crc32(k.encode()))
    models.REG[k](m)
    obs = m.build(k)
    tris = sum(len(p.vertices) - 2 for o in obs for p in o.data.polygons)
    pts = [o.matrix_world @ v.co for o in obs for v in o.data.vertices]
    mn = Vector([min(p[i] for p in pts) for i in range(3)]); mx = Vector([max(p[i] for p in pts) for i in range(3)])
    sz = mx - mn
    ref = dims.get(k, {}).get('size')
    print(f'MODEL {k} tris={tris} size={tuple(round(x,2) for x in sz)} cellcog={tuple(round(x,2) for x in ref) if ref else None}')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    bpy.ops.export_scene.fbx(filepath=f'{OUT}/{k}.fbx', use_selection=True, mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
    if render:
        cam = setup_render(); mat = palmat()
        for o in obs: o.data.materials.append(mat)
        c = (mn + mx) / 2; r = max(sz) * 0.62 + 0.05
        d = Vector((0.55, -0.85, 0.95)).normalized()
        cam.location = c + d * (r * 6); cam.data.ortho_scale = r * 2.1
        cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
        g = bpy.data.objects.new('ground', bpy.data.meshes.new('g')); 
        import bmesh; bm = bmesh.new(); bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=max(sz)*3); bm.to_mesh(g.data)
        g.location = (c.x, c.y, mn.z - 0.001); bpy.context.scene.collection.objects.link(g)
        gm = bpy.data.materials.new('gm'); gm.use_nodes = True; gm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.42, 0.45, 0.42, 1); g.data.materials.append(gm)
        bpy.context.scene.render.filepath = f'{PREV}/{k}.png'
        bpy.ops.render.render(write_still=True)
