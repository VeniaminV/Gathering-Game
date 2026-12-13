import bpy, sys, math, numpy as np
from mathutils import Matrix
args = [a for a in sys.argv[1:] if not a.endswith('.py')]
bpy.ops.wm.open_mainfile(filepath=args[0])
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
M = [o for o in bpy.data.objects if o.type == 'MESH'][0]
deg = float(args[2]) if len(args) > 2 else 130
bone = args[1] if len(args) > 1 else 'UpperArm.R'
me = M.data; n = len(me.vertices)
co = np.empty(n*3); me.vertices.foreach_get('co', co); rest = co.reshape(n,3).copy()
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='POSE')
pb = arm.pose.bones[bone]
bpy.context.view_layer.update()
m = pb.matrix.copy(); h = m.to_translation()
pb.matrix = Matrix.Translation(h) @ Matrix.Rotation(math.radians(-deg), 4, 'X') @ Matrix.Translation(-h) @ m
bpy.context.view_layer.update()
bpy.ops.object.mode_set(mode='OBJECT')
dg = bpy.context.evaluated_depsgraph_get()
ev = M.evaluated_get(dg).to_mesh()
co2 = np.empty(len(ev.vertices)*3); ev.vertices.foreach_get('co', co2); pos = co2.reshape(-1,3)
e = np.array(sorted({tuple(sorted(k)) for p in me.polygons for k in p.edge_keys}), dtype=np.int32)
l0 = np.linalg.norm(rest[e[:,0]] - rest[e[:,1]], axis=1); l1 = np.linalg.norm(pos[e[:,0]] - pos[e[:,1]], axis=1)
r = l1 / np.maximum(l0, 1e-6)
mw = np.array(M.matrix_world)
Wr = (mw[:3,:3] @ rest.T).T + mw[:3,3]
bad = np.argsort(-(l1 - l0))[:12]
names = [g.name for g in M.vertex_groups]
def top(i):
    v = me.vertices[i]; gs = sorted(((g.weight, names[g.group]) for g in v.groups), reverse=True)[:3]
    return ' '.join(f'{nm}:{w:.2f}' for w, nm in gs)
print('edges stretched > 3x and > 0.1:', int(((r > 3) & (l1 - l0 > 0.1)).sum()))
for i in bad:
    a, b = e[i]
    print(np.round(Wr[a], 2), top(a), '|', np.round(Wr[b], 2), top(b), f'{l0[i]:.3f}->{l1[i]:.3f}')
