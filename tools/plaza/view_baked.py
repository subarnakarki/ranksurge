"""Read plaza.bytes back (as the game will) and render it unlit, to check the bake and the format.

python view_baked.py -- DIR OUT.png eye                      the Blender eye-level camera of reference 1
python view_baked.py -- DIR OUT.png game DIST YAW PITCH      the home camera (HometownLayout), fitted to the square
"""
import bpy, struct, sys, math, numpy as np
from mathutils import Vector
argv = sys.argv[sys.argv.index('--') + 1:]
D = argv[0]; OUTPNG = argv[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
imgs = [bpy.data.images.load(f'{D}/plaza-{k}.png') for k in ('ground','core','ring')]
mats = []
for im in imgs:
    m = bpy.data.materials.new(im.name); m.use_nodes = True; nt = m.node_tree
    for n in list(nt.nodes): nt.nodes.remove(n)
    o = nt.nodes.new('ShaderNodeOutputMaterial'); e = nt.nodes.new('ShaderNodeEmission'); t = nt.nodes.new('ShaderNodeTexImage'); t.image = im
    nt.links.new(t.outputs[0], e.inputs[0]); nt.links.new(e.outputs[0], o.inputs[0]); mats.append(m)
b = open(f'{D}/plaza.bytes', 'rb').read(); p = 0
assert b[:4] == b'RSPZ'; ver, n = struct.unpack_from('<II', b, 4); p = 12
for _ in range(n):
    ln = b[p]; p += 1; name = b[p:p+ln].decode(); p += ln
    ai, ground, nv, ni = struct.unpack_from('<BBII', b, p); p += 10
    pos = np.frombuffer(b, '<f4', nv*3, p).reshape(-1, 3); p += nv*12
    uv = np.frombuffer(b, '<f4', nv*2, p).reshape(-1, 2); p += nv*8
    if ground: p += nv*12
    idx = np.frombuffer(b, '<u2', ni, p).reshape(-1, 3); p += ni*2
    verts = [(x, z - 7.2, y) for x, y, z in pos]
    faces = [(a, c, bb) for a, bb, c in idx]
    me = bpy.data.meshes.new(name); me.from_pydata(verts, [], faces)
    uvl = me.uv_layers.new()
    li = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', li)
    uvl.data.foreach_set('uv', uv[li].reshape(-1))
    me.materials.append(mats[ai]); ob = bpy.data.objects.new(name, me); sc.collection.objects.link(ob)
assert p == len(b), (p, len(b))
cd = bpy.data.cameras.new('c'); cam = bpy.data.objects.new('c', cd); sc.collection.objects.link(cam); sc.camera = cam
mode = argv[2] if len(argv) > 2 else 'eye'
if mode == 'eye':
    cd.sensor_fit = 'VERTICAL'; cd.lens = 20; cam.location = (0, -6.3, 0.95); tgt = Vector((0, 20, 9.5))
    sc.render.resolution_x, sc.render.resolution_y = 540, 960
else:  # the game's opening pose: pivot (0,3.2,9.5) Unity, pitch ~10 deg, 9:16, 58 deg horizontal fov
    d = float(argv[3]); yaw = math.radians(float(argv[4]) if len(argv) > 4 else 0); pitch = math.radians(float(argv[5]) if len(argv) > 5 else 7.0)
    piv = Vector((0, 9.5 - 7.2, 2.0))
    # HometownLayout.MaxDistanceAt: the camera stays out of the buildings (or in the market street)
    dx, dz = -math.sin(yaw), -math.cos(yaw)
    t = 1e9
    if dx > 1e-3: t = min(t, 4.5 / dx)
    elif dx < -1e-3: t = min(t, 5.4 / -dx)
    if dz > 1e-3: t = min(t, 5.9 / dz)
    if dz > 1e-3 and dx > 1e-3: t = min(t, 8.0 / (dx + dz))
    if dz > 1e-3 and dx < -1e-3: t = min(t, 9.5 / (dz - dx))
    elif dz < -1e-3:
        t = min(t, 9.0 / -dz)
        st = 22 / -dz
        if abs(dx) > 1e-3: st = min(st, 1.8 / abs(dx))
        t = max(t, st)
    d = min(d, 22, t / max(0.5, math.cos(pitch)))
    fwd = Vector((math.sin(yaw) * math.cos(pitch), math.cos(yaw) * math.cos(pitch), -math.sin(pitch)))
    cam.location = piv - fwd * d; tgt = piv
    cd.sensor_fit = 'HORIZONTAL'; cd.angle = math.radians(58)
    sc.render.resolution_x, sc.render.resolution_y = 540, 960
cam.rotation_euler = (tgt - cam.location).to_track_quat('-Z', 'Y').to_euler()
import os
skyp = f'{D}/plaza-sky.png'
if os.path.exists(skyp):
    seg = 72; R = 130; verts = []; faces = []; uvs = []
    for i in range(seg + 1):
        a = i / seg * 2 * math.pi
        x, y = math.sin(a) * R + cam.location.x, math.cos(a) * R + cam.location.y
        verts += [(x, y, cam.location.z - 18), (x, y, cam.location.z + 155)]
    for i in range(seg):
        b = i * 2; faces.append((b, b + 2, b + 3, b + 1))
    me = bpy.data.meshes.new('sky'); me.from_pydata(verts, [], faces)
    uvl = me.uv_layers.new()
    for f in me.polygons:
        for li in f.loop_indices:
            vi = me.loops[li].vertex_index; uvl.data[li].uv = ((vi // 2) / seg, vi % 2)
    m = bpy.data.materials.new('sky'); m.use_nodes = True; nt = m.node_tree
    for n in list(nt.nodes): nt.nodes.remove(n)
    o = nt.nodes.new('ShaderNodeOutputMaterial'); e = nt.nodes.new('ShaderNodeEmission'); t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(skyp)
    nt.links.new(t.outputs[0], e.inputs[0]); nt.links.new(e.outputs[0], o.inputs[0])
    me.materials.append(m); ob = bpy.data.objects.new('sky', me); sc.collection.objects.link(ob)
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (0.01, 0.012, 0.03, 1)
sc.render.engine = 'CYCLES'; sc.cycles.samples = 8; sc.cycles.max_bounces = 0; sc.cycles.use_denoising = False
sc.view_settings.view_transform = 'Standard'
sc.render.filepath = OUTPNG
bpy.ops.render.render(write_still=True)
print('ok', sc.render.engine)
