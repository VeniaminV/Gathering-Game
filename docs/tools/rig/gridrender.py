# orthographic front + side renders with a metre grid drawn on, for placing joints by eye
import bpy, sys, math, os
from mathutils import Vector
args = [a for a in sys.argv[1:] if not a.endswith('.py')]
src, out = args[0], args[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
sc = bpy.context.scene
sc.render.engine = 'CYCLES'; sc.cycles.samples = 8; sc.cycles.use_denoising = False
R = 560; sc.render.resolution_x = sc.render.resolution_y = R
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
w.node_tree.nodes['Background'].inputs[0].default_value = (0.95, 0.95, 0.95, 1)
name = os.path.basename(src)[:-4]
tp = os.path.join(os.path.dirname(src), 'Textures', name + '.jpg')
if os.path.exists(tp):
    img = bpy.data.images.load(tp)
    for mat in bpy.data.materials:
        mat.use_nodes = True; nt = mat.node_tree; bs = nt.nodes.get('Principled BSDF')
        if bs:
            t = nt.nodes.new('ShaderNodeTexImage'); t.image = img; nt.links.new(t.outputs[0], bs.inputs['Base Color'])
M = [o for o in sc.objects if o.type == 'MESH'][0]
pts = [M.matrix_world @ v.co for v in M.data.vertices]
H = max(p.z for p in pts)
span = H * 1.15
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'; cam.data.ortho_scale = span
sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(sun)
sun.data.energy = 3; sun.rotation_euler = (math.radians(40), 0, math.radians(20))
ctr = Vector((0, 0, H / 2))
from PIL import Image, ImageDraw
tiles = []
for v, d in (('front', Vector((0, -1, 0))), ('side', Vector((1, 0, 0)))):
    cam.location = ctr + d * 10
    cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = f'{out}_{v}.png'
    bpy.ops.render.render(write_still=True)
    im = Image.open(f'{out}_{v}.png').convert('RGB'); dr = ImageDraw.Draw(im)
    px = R / span
    # front: screen right = +x ; side (from +x): screen right = -y?  camera at +X looking -X, up Z: screen right = +Y
    step = 0.05 if H < 1.6 else 0.1
    for i in range(-40, 41):
        g = i * step
        sx = R / 2 + g * px
        col = (150, 150, 255) if abs(round(g / 0.1) - g / 0.1) < 1e-6 else (215, 215, 245)
        dr.line((sx, 0, sx, R), fill=col)
        if i % 2 == 0: dr.text((sx + 1, R - 12), f'{g:.1f}', fill=(0, 0, 160))
    for i in range(0, 60):
        g = i * step
        sy = R / 2 - (g - H / 2) * px
        col = (150, 150, 255) if abs(round(g / 0.1) - g / 0.1) < 1e-6 else (215, 215, 245)
        dr.line((0, sy, R, sy), fill=col)
        if i % 2 == 0: dr.text((2, sy - 11), f'{g:.1f}', fill=(0, 0, 160))
    dr.text((R - 60, 4), 'x' if v == 'front' else 'y', fill=(200, 0, 0))
    tiles.append(im)
sh = Image.new('RGB', (R * 2, R)); sh.paste(tiles[0], (0, 0)); sh.paste(tiles[1], (R, 0)); sh.save(f'{out}_grid.png')
