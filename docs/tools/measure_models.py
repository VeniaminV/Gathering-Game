import bpy, sys, os, json, numpy as np
src, texdir, out = sys.argv[1], sys.argv[2], sys.argv[3]
os.makedirs(texdir, exist_ok=True)
res = {}
files = sorted(f for f in os.listdir(src) if f.endswith('.fbx'))
for f in files:
    key = f[:-4]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(src, f))
    pts = []
    for o in bpy.data.objects:
        if o.type != 'MESH': continue
        me = o.data; n = len(me.vertices)
        co = np.empty(n * 3); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3)
        M = np.array(o.matrix_world)
        pts.append(co @ M[:3, :3].T + M[:3, 3])
    P = np.vstack(pts)
    xy = P[:, :2] - P[:, :2].mean(0)
    best = (1e18, 0)
    a0 = None
    for deg in np.arange(-45, 45, 0.25):
        t = np.radians(deg); c, s = np.cos(t), np.sin(t)
        # rotate the points by -deg: if the footprint is turned +deg, this lines it up with the axes
        x = xy[:, 0] * c + xy[:, 1] * s; y = -xy[:, 0] * s + xy[:, 1] * c
        area = (x.max() - x.min()) * (y.max() - y.min())
        if abs(deg) < 1e-6: a0 = area
        if area < best[0]: best = (area, deg)
    size = P.max(0) - P.min(0)
    # the texture
    tex = None
    for im in bpy.data.images:
        if im.size[0] == 0: continue
        px = np.empty(im.size[0] * im.size[1] * 4, dtype=np.float32); im.pixels.foreach_get(px)
        alpha = px[3::4].min() < 0.98
        im2 = im.copy(); im2.filepath_raw = os.path.join(texdir, key + ('.png' if alpha else '.jpg'))
        im2.file_format = 'PNG' if alpha else 'JPEG'
        bpy.context.scene.render.image_settings.quality = 90
        im2.save(filepath=im2.filepath_raw, quality=90) if not alpha else im2.save()
        tex = os.path.basename(im2.filepath_raw); break
    res[key] = dict(yaw=float(best[1]), gain=float(1 - best[0] / a0) if a0 else 0.0, size=[round(float(v), 3) for v in size], tex=tex)
    print(key, res[key], flush=True)
json.dump(res, open(out, 'w'), indent=1)
