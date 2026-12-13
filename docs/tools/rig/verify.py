import bpy, sys, os
from mathutils import Vector
def load(p):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=p)
    mn = Vector((1e9,)*3); mx = Vector((-1e9,)*3); bones = []; groups = 0
    dg = bpy.context.evaluated_depsgraph_get()
    for o in bpy.context.scene.objects:
        if o.type == 'MESH':
            groups = len(o.vertex_groups)
            ev = o.evaluated_get(dg)
            for v in ev.to_mesh().vertices:
                w = o.matrix_world @ v.co; mn = Vector(map(min, mn, w)); mx = Vector(map(max, mx, w))
        if o.type == 'ARMATURE': bones = [b.name for b in o.data.bones]
    return mn, mx, bones, groups
# python3 verify.py <originals dir> <rigged dir> Name Name ...: same size as the original, every bone, every weight group
bad = 0
odir, rdir = sys.argv[1], sys.argv[2]
for k in sys.argv[3:]:
    a = load(f'{odir}/{k}.fbx'); b = load(f'{rdir}/{k}.fbx')
    d = max((a[0] - b[0]).length, (a[1] - b[1]).length)
    ok = d < 1e-3 and len(b[2]) == 18 and b[3] == 16 and 'Grip.R' in b[2]
    bad += not ok
    print(f'VERIFY {k:16s} bounds diff {d:.5f} bones {len(b[2])} groups {b[3]} {"ok" if ok else "BAD"}')
print('VERIFY bad', bad)
