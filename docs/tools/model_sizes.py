# measure every model file: name, x, depth, height, lowest point, triangles (Blender axes, metres)
# python model_sizes.py Assets/Resources/Models model_sizes.tsv   (needs: pip install bpy)
# then: cd Tests; SIZES=../docs/tools/model_sizes.tsv dotnet run -- modelcount
import bpy, os, sys
from mathutils import Vector
d = sys.argv[1]; out = open(sys.argv[2], 'w')
for f in sorted(os.listdir(d)):
    if not f.endswith('.fbx'): continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    try:
        bpy.ops.import_scene.fbx(filepath=os.path.join(d, f))
    except Exception as e:
        print('FAIL', f, e); continue
    mn = Vector((1e9,)*3); mx = Vector((-1e9,)*3); tris = 0
    for o in bpy.context.scene.objects:
        if o.type != 'MESH': continue
        for c in o.bound_box:
            w = o.matrix_world @ Vector(c)
            mn = Vector(map(min, mn, w)); mx = Vector(map(max, mx, w))
        tris += sum(len(p.vertices) - 2 for p in o.data.polygons)
    s = mx - mn
    out.write(f"{f[:-4]}\t{s.x:.3f}\t{s.y:.3f}\t{s.z:.3f}\t{mn.z:.3f}\t{tris}\n")
out.close()
