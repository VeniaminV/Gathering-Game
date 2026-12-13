# pose a rigged .blend like the game will (rotations about the character's own axes) and render it
# python3 posetest.py rigged.blend out_prefix [pose]
import bpy, sys, math, os
from mathutils import Matrix, Vector
args = [a for a in sys.argv[1:] if not a.endswith('.py')]
blend, out = args[0], args[1]
pose = args[2] if len(args) > 2 else 'walk'
bpy.ops.wm.open_mainfile(filepath=blend)
sc = bpy.context.scene
arm = [o for o in sc.objects if o.type == 'ARMATURE'][0]
mesh = [o for o in sc.objects if o.type == 'MESH'][0]
# Blender: character's right = -X... game convention: negative angle about +X = limb swings forward.
# Blender front is -Y, so "forward" = -Y; rotating (0,0,-1) about +X by -a gives (0, -sin a?)... use explicit:
def rot_fwd(deg):   # swing a hanging limb forward (towards -Y) by deg
    return Matrix.Rotation(math.radians(-deg), 4, 'X')
def rot_side(deg):  # positive: away from the body for the left (+X) side
    return Matrix.Rotation(math.radians(deg), 4, 'Y')
def rot_twist(deg):
    return Matrix.Rotation(math.radians(deg), 4, 'Z')
poses = {
    'rest': {},
    'walk': {'UpperArm.L': rot_fwd(45), 'UpperArm.R': rot_fwd(-35), 'LowerArm.L': rot_fwd(25), 'UpperLeg.L': rot_fwd(-30), 'UpperLeg.R': rot_fwd(30), 'LowerLeg.L': rot_fwd(-35)},
    'swing': {'UpperArm.R': rot_fwd(160), 'LowerArm.R': rot_fwd(20), 'UpperArm.L': rot_fwd(30), 'Chest': rot_twist(-20), 'Head': rot_twist(15)},
    'windup': {'UpperArm.R': rot_fwd(-60), 'UpperArm.L': rot_fwd(-40)},
    'punch': {'UpperArm.R': rot_fwd(130), 'LowerArm.R': rot_fwd(10), 'Chest': rot_twist(-15)},
    'hold': {'UpperArm.R': rot_fwd(70), 'LowerArm.R': rot_fwd(25), 'UpperArm.L': rot_side(-25), 'UpperArm.R2': None},
}
P = poses[pose]
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='POSE')
order = ['Hips', 'Spine', 'Chest', 'Head'] + [f'{b}.{s}' for s in 'LR' for b in ('UpperArm', 'LowerArm', 'Hand', 'UpperLeg', 'LowerLeg', 'Foot')]
for name in order:
    if name not in P or P[name] is None: continue
    pb = arm.pose.bones[name]
    bpy.context.view_layer.update()
    m = pb.matrix.copy()
    head = m.to_translation()
    pb.matrix = Matrix.Translation(head) @ P[name] @ Matrix.Translation(-head) @ m
bpy.context.view_layer.update()
bpy.ops.object.mode_set(mode='OBJECT')
# render
sc.render.engine = 'CYCLES'; sc.cycles.samples = 10; sc.cycles.use_denoising = False
sc.render.resolution_x = sc.render.resolution_y = 320
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
w.node_tree.nodes['Background'].inputs[0].default_value = (0.8, 0.8, 0.82, 1)
name = os.path.basename(blend).replace('.blend', '')
tp = os.path.join(os.environ.get('MODELS', 'Assets/Resources/Models'), 'Textures', name + '.jpg')
if os.path.exists(tp):
    img = bpy.data.images.load(tp)
    for mat in bpy.data.materials:
        mat.use_nodes = True; nt = mat.node_tree; bs = nt.nodes.get('Principled BSDF')
        if bs:
            t = nt.nodes.new('ShaderNodeTexImage'); t.image = img; nt.links.new(t.outputs[0], bs.inputs['Base Color'])
H = max((mesh.matrix_world @ Vector(c)).z for c in mesh.bound_box)
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'; cam.data.ortho_scale = H * 1.45
sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(sun)
sun.data.energy = 3; sun.rotation_euler = (math.radians(50), 0, math.radians(30))
ctr = Vector((0, 0, H * 0.5))
VIEWS = os.environ.get('VIEWS', 'front,side').split(',')
for v, d in [(a, b) for a, b in (('front', Vector((0.35, -1, 0.15))), ('side', Vector((1, -0.15, 0.1)))) if a in VIEWS]:
    d.normalize(); cam.location = ctr + d * 6
    cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = f'{out}_{pose}_{v}.png'
    bpy.ops.render.render(write_still=True)
