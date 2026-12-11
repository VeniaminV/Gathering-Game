import bpy, sys, os, json, mathutils
src=sys.argv[-2]; out=sys.argv[-1]; res={}
for f in sorted(os.listdir(src)):
    if not f.endswith('.fbx'): continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(src,f))
    obs=[o for o in bpy.context.scene.objects if o.type=='MESH']
    pts=[o.matrix_world@v.co for o in obs for v in o.data.vertices]
    mn=[min(p[i] for p in pts) for i in range(3)]; mx=[max(p[i] for p in pts) for i in range(3)]
    o=obs[0]
    res[f[:-4]]=dict(min=mn,max=mx,size=[mx[i]-mn[i] for i in range(3)],rot=list(o.rotation_euler),scale=list(o.scale),tris=sum(len(p.vertices)-2 for o in obs for p in o.data.polygons),n=len(obs))
json.dump(res,open(out,'w'),indent=0)
