"""Bake the Blender plaza (plaza.blend from build.py) into game assets for Unity.

Lighting, lantern glow and colour are baked into two atlases (the square around the team at high
resolution, everything else lower), graded and brushed to the dark painterly look, and the
geometry is written as a small binary mesh file the game reads at runtime. The team, cameras,
the far skyline, the sea and the searchlight beams are left out: the game adds its own hunters,
painted sky cards and water.

Run:  python export_unity.py -- OUTDIR [core_px ring_px samples]
"""
import bpy, bmesh, math, os, sys, struct, time
HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..'))
WORK = os.environ.get('PLAZA_WORK', os.path.join(HERE, 'work'))  # plaza.blend and renders, not committed
os.makedirs(WORK, exist_ok=True)
import numpy as np
from mathutils import Vector

argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
OUT = argv[0] if argv else os.path.join(WORK, 'unity')
CORE_PX = int(argv[1]) if len(argv) > 1 else 2048
RING_PX = int(argv[2]) if len(argv) > 2 else 2048
GROUND_PX = CORE_PX
SAMPLES = int(argv[3]) if len(argv) > 3 else 96
os.makedirs(OUT, exist_ok=True)
T0 = time.time()
def log(*a): print(f'[{time.time()-T0:7.1f}s]', *a, flush=True)

bpy.ops.wm.open_mainfile(filepath=os.path.join(WORK, 'plaza.blend'))
sc = bpy.context.scene
XMIN, XMAX, YMIN, YMAX, ZMAX = -62, 62, -46, 62, 45
CORE_C, CORE_R = Vector((0, 4)), 24.0
GROUND_R = 16.0   # the cobbles nearest the team get the sharpest atlas

# ---------- 1. keep only the square ----------
drop = []
for o in sc.objects:
    if o.type in {'CAMERA', 'ARMATURE', 'EMPTY'} and (o.type != 'EMPTY' or o.name.startswith('spot_')):
        drop.append(o)
    elif o.type == 'MESH':
        mat = o.active_material.name if o.active_material else ''
        c = o.matrix_world @ (sum((Vector(b) for b in o.bound_box), Vector()) / 8)
        if (o.hide_render or mat.startswith(('skin_', 'search_beam', 'skyline_card', 'water'))
                or o.get('only_cam') or not (XMIN <= c.x <= XMAX and YMIN <= c.y <= YMAX and c.z <= ZMAX)):
            drop.append(o)
# hunter meshes sit under their armatures
for o in list(drop):
    drop.extend(ch for ch in o.children_recursive if ch not in drop)
for o in drop:
    bpy.data.objects.remove(o, do_unlink=True)
meshes = [o for o in sc.objects if o.type == 'MESH']
log('kept', len(meshes), 'meshes')
for L in [o for o in sc.objects if o.type == 'LIGHT' and o.data.type == 'POINT' and o.data.energy > 1e4]:
    L.data.energy *= 0.35   # the Red Spire: in a diffuse bake it tints every stone pink
    log('dimmed', L.name)

# single-user mesh data with modifiers applied, so every object can own its own atlas UVs
bpy.ops.object.select_all(action='DESELECT')
for o in meshes: o.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]
bpy.ops.object.make_single_user(object=True, obdata=True)
bpy.ops.object.convert(target='MESH')
meshes = [o for o in sc.objects if o.type == 'MESH']

# ---------- 2. big flat pieces: clip to the bounds and cut into tiles ----------
def world_area(o):
    return sum(p.area for p in o.data.polygons)
for o in list(meshes):
    if world_area(o) < 120: continue
    bm = bmesh.new(); bm.from_mesh(o.data)
    inv = o.matrix_world.inverted()
    for co, no in [((XMIN,0,0),(-1,0,0)), ((XMAX,0,0),(1,0,0)), ((0,YMIN,0),(0,-1,0)), ((0,YMAX,0),(0,1,0))]:
        p = inv @ Vector(co); n = (inv.to_3x3().transposed().inverted() @ Vector(no)).normalized()
        geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
        bmesh.ops.bisect_plane(bm, geom=geom, plane_co=p, plane_no=n, clear_outer=True)
    for _ in range(8):
        long = [e for e in bm.edges if e.calc_length() > 3.0]
        if not long: break
        bmesh.ops.subdivide_edges(bm, edges=long, cuts=1, use_grid_fill=True)
    bm.to_mesh(o.data); bm.free()
    # faces near the team go to the core atlas, the rest to the ring
    mw = o.matrix_world
    is_cobble = bool(o.active_material) and o.active_material.name == 'cobbles'
    near = [ (Vector(((mw @ p.center).x, (mw @ p.center).y)) - CORE_C).length < (GROUND_R if is_cobble else CORE_R) for p in o.data.polygons ]
    if any(near) and not all(near):
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='DESELECT'); bpy.ops.object.mode_set(mode='OBJECT')
        for p, n in zip(o.data.polygons, near): p.select = n
        before = set(sc.objects)
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.separate(type='SELECTED'); bpy.ops.object.mode_set(mode='OBJECT')
        # the bounding box of a ring of tiles centres on the team, so each half says where it belongs
        o['zone'] = 'far'
        for n in set(sc.objects) - before: n['zone'] = 'near'
    elif all(near): o['zone'] = 'near'
    else: o['zone'] = 'far'
meshes = [o for o in sc.objects if o.type == 'MESH' and len(o.data.polygons)]
log('after tiling', len(meshes), 'meshes')

def chunk_of(o):
    if 'zone' in o: return 'core' if o['zone'] == 'near' else 'ring'
    mw = o.matrix_world
    c = mw @ (sum((Vector(b) for b in o.bound_box), Vector()) / 8)
    cob = bool(o.active_material) and o.active_material.name == 'cobbles'
    return 'core' if (Vector((c.x, c.y)) - CORE_C).length < (GROUND_R if cob else CORE_R) and c.z < 25 else 'ring'
chunks = {'ground': [], 'core': [], 'ring': []}
for o in meshes:
    k = chunk_of(o)
    if k == 'core' and o.active_material and o.active_material.name == 'cobbles': k = 'ground'
    chunks[k].append(o)
for k, v in chunks.items(): log(k, len(v), 'objects', sum(len(o.data.polygons) for o in v), 'faces')

# ---------- 3. join each chunk into one object ----------
# Cycles bakes thousands of objects one by one, so each chunk becomes a single object. Materials that
# read object-space coordinates or the per-object random value get those values from stored
# attributes first, so the patterns stay exactly where they were.
import zlib
for o in meshes:
    me = o.data
    a = me.attributes.new('objco', 'FLOAT_VECTOR', 'POINT')
    co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', co)
    a.data.foreach_set('vector', co)
    r = me.attributes.new('objrand', 'FLOAT', 'POINT')
    r.data.foreach_set('value', np.full(len(me.vertices), (zlib.crc32(o.name.encode()) % 10007) / 10007.0, np.float32))
# The bake lights each face from the side its normal points to (a render flips back faces, a bake
# does not). Closed pieces get their normals turned outward; flat ground-like pieces face up; other
# open pieces (banners, signs, cloth) get a back side so both sides carry their own light.
doubled = 0
for o in meshes:
    bm = bmesh.new(); bm.from_mesh(o.data)
    rot = o.matrix_world.to_3x3()
    open_ = any(e.is_boundary for e in bm.edges)
    if not open_:
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    else:
        ups = [(rot @ f.normal).normalized().z for f in bm.faces]
        if all(abs(u) > 0.9 for u in ups):
            flip = [f for f, u in zip(bm.faces, ups) if u < 0]
            if flip: bmesh.ops.reverse_faces(bm, faces=flip)
        else:
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
            d = bmesh.ops.duplicate(bm, geom=bm.faces[:])
            bmesh.ops.reverse_faces(bm, faces=[g for g in d['geom'] if isinstance(g, bmesh.types.BMFace)])
            doubled += 1
    bm.to_mesh(o.data); bm.free()
log('normals fixed;', doubled, 'open pieces made two-sided')
for m in {m for o in meshes for m in o.data.materials if m}:
    if not m.node_tree: continue
    nt = m.node_tree
    for n in list(nt.nodes):
        if n.type == 'TEX_COORD':
            for l in list(nt.links):
                if l.from_node == n and l.from_socket.name == 'Object':
                    at = nt.nodes.new('ShaderNodeAttribute'); at.attribute_name = 'objco'
                    nt.links.new(at.outputs['Vector'], l.to_socket)
        if n.type == 'OBJECT_INFO':
            for l in list(nt.links):
                if l.from_node == n and l.from_socket.name == 'Random':
                    at = nt.nodes.new('ShaderNodeAttribute'); at.attribute_name = 'objrand'
                    nt.links.new(at.outputs['Fac'], l.to_socket)
for k, objs in list(chunks.items()):
    for o in objs:
        for uv in list(o.data.uv_layers): o.data.uv_layers.remove(uv)
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
    bpy.ops.object.join()
    j = bpy.context.view_layer.objects.active; j.name = 'plaza_' + k
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    j.data.uv_layers.new(name='bake')
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.0012, area_weight=0.0, correct_aspect=True, scale_to_bounds=False)
    bpy.ops.uv.select_all(action='SELECT')
    bpy.ops.uv.pack_islands(rotate=True, margin=0.0025, shape_method='CONCAVE')
    bpy.ops.object.mode_set(mode='OBJECT')
    chunks[k] = [j]
    log('joined and unwrapped', k, len(j.data.polygons), 'faces')
meshes = [o for v in chunks.values() for o in v]

# ---------- 4. bake light and colour ----------
sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'
sc.cycles.samples = SAMPLES; sc.cycles.use_denoising = False
sc.render.threads_mode = 'FIXED'; sc.render.threads = 4
bk = sc.render.bake
bk.margin = 8; bk.margin_type = 'EXTEND'; bk.use_clear = True; bk.target = 'IMAGE_TEXTURES'
mats = {m for o in meshes for m in o.data.materials if m}
baked = {}
for k, objs in chunks.items():
    px = {'ground': GROUND_PX, 'core': CORE_PX}.get(k, RING_PX)
    img = bpy.data.images.new('bake_' + k, px, px, float_buffer=True, alpha=False)
    for m in mats:
        m.use_nodes = True; nt = m.node_tree
        node = nt.nodes.get('BAKE_TARGET') or nt.nodes.new('ShaderNodeTexImage')
        node.name = 'BAKE_TARGET'; node.image = img
        for n in nt.nodes: n.select = False
        node.select = True; nt.nodes.active = node
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    log('baking', k, px, 'px', SAMPLES, 'spp')
    bpy.ops.object.bake(type='COMBINED', pass_filter={'EMIT', 'DIRECT', 'INDIRECT', 'DIFFUSE'}, margin=8, use_clear=True)
    a = np.empty(px * px * 4, np.float32); img.pixels.foreach_get(a)
    baked[k] = a.reshape(px, px, 4)[::-1, :, :3].copy()  # top row first
    np.save(f'{OUT}/raw_{k}.npy', baked[k])
    log('baked', k)

# ---------- 5. tone map, brush strokes and grade (the render's painterly finish) ----------
def box(a, r):
    """Mean over a (2r+1)^2 window, edge-clamped."""
    p = np.pad(a, ((r + 1, r), (r + 1, r), (0, 0)), mode='edge')
    c = p.cumsum(0).cumsum(1)
    k = 2 * r + 1
    return (c[k:, k:] - c[:-k, k:] - c[k:, :-k] + c[:-k, :-k]) / (k * k)

def kuwahara(img, r):
    """Classic Kuwahara: each pixel takes the mean of its calmest neighbouring quadrant."""
    lum = img @ np.array([0.299, 0.587, 0.114], np.float32)
    m = box(img, r // 2 if r > 1 else 1)
    l1 = box(lum[..., None], r // 2 if r > 1 else 1)[..., 0]
    l2 = box((lum ** 2)[..., None], r // 2 if r > 1 else 1)[..., 0]
    var = l2 - l1 ** 2
    h = r // 2 + (1 if r > 1 else 0)
    H, W = lum.shape
    best = np.full((H, W), np.inf, np.float32); out = np.zeros_like(img)
    for dy in (-h, h):
        for dx in (-h, h):
            v = np.roll(np.roll(var, dy, 0), dx, 1); mm = np.roll(np.roll(m, dy, 0), dx, 1)
            sel = v < best
            best[sel] = v[sel]; out[sel] = mm[sel]
    return out

def finish(lin, px):
    x = lin * (2 ** 0.6)                       # the render's exposure
    w = 6.0
    x = x * (1 + x / (w * w)) / (1 + x)         # soft highlight roll-off (stands in for AgX)
    x = np.clip(x, 0, 1)
    s = np.where(x <= 0.0031308, x * 12.92, 1.055 * np.power(x, 1 / 2.4) - 0.055)
    s = kuwahara(s.astype(np.float32), 3 if px >= 2048 else 2)
    lift, gamma, gain = np.array([0.97, 1, 1.06]), np.array([1, 0.98, 1.02]), np.array([1.08, 1, 0.9])
    s = np.clip(gain * (s + (lift - 1) * (1 - s)), 0, 1) ** (1 / gamma)
    lum = (s @ np.array([0.299, 0.587, 0.114]))[..., None]
    s = np.clip(lum + (s - lum) * 1.2, 0, 1) * 0.95
    return (s * 255 + 0.5).astype(np.uint8)

from PIL import Image
for k, a in baked.items():
    Image.fromarray(finish(a, a.shape[0])).save(f'{OUT}/plaza-{k}.png', optimize=True)
    log('wrote atlas', k)

# ---------- 6. geometry: Unity space (x east, y up, z north), team centre at z 7.2 ----------
Z0 = 7.2
def write_mesh(path):
    recs = []
    for ai, (k, objs) in enumerate(chunks.items()):
        for part in ('ground', 'rest'):
            pos, nrm, uvs, idx = [], [], [], []
            def flush():
                if idx: recs.append((k + '-' + part, ai, part == 'ground', pos[:], nrm[:], uvs[:], idx[:]))
                pos.clear(); nrm.clear(); uvs.clear(); idx.clear()
            for o in objs:
                me = o.data; me.calc_loop_triangles()
                uvl = me.uv_layers['bake'].data
                mw = o.matrix_world; nm = mw.to_3x3().inverted().transposed()
                for tri in me.loop_triangles:
                    mat = me.materials[tri.material_index] if me.materials else None
                    is_ground = bool(mat) and mat.name == 'cobbles'
                    if is_ground != (part == 'ground'): continue
                    if len(pos) + 3 > 65000: flush()
                    base = len(pos)
                    n = (nm @ tri.normal).normalized()
                    for li in tri.loops:
                        v = mw @ me.vertices[me.loops[li].vertex_index].co
                        pos.append((v.x, v.z, v.y + Z0)); nrm.append((n.x, n.z, n.y))
                        u = uvl[li].uv; uvs.append((u.x, u.y))
                    idx.extend((base, base + 2, base + 1))   # Blender -> Unity flips the winding
            flush()
    def weld(pos, nrm, uvs, idx, ground):
        """Share corners that match in position and atlas UV (and normal on the wet ground)."""
        cols = [np.asarray(pos, np.float32), np.asarray(uvs, np.float32)]
        if ground: cols.append(np.asarray(nrm, np.float32))
        key = np.round(np.hstack(cols), 5)
        _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True)
        return [c[first] for c in cols], inv.reshape(-1)[np.asarray(idx)]
    out = []
    for name, ai, ground, pos, nrm, uvs, idx in recs:
        cols, new_idx = weld(pos, nrm, uvs, idx, ground)
        out.append((name, ai, ground, cols, new_idx))
    with open(path, 'wb') as f:
        f.write(b'RSPZ'); f.write(struct.pack('<II', 2, len(out)))
        for name, ai, ground, cols, idx in out:
            nb = name.encode(); f.write(struct.pack('<B', len(nb))); f.write(nb)
            f.write(struct.pack('<BBII', ai, 1 if ground else 0, len(cols[0]), len(idx)))
            for c in cols: f.write(c.astype('<f4').tobytes())
            f.write(idx.astype('<u2').tobytes())
    tris = sum(len(r[4]) for r in out) // 3
    log('mesh', path, len(out), 'parts', tris, 'triangles', os.path.getsize(path) // 1024, 'KB')
write_mesh(f'{OUT}/plaza.bytes')
bpy.ops.wm.save_as_mainfile(filepath=f'{OUT}/plaza_baked.blend')
log('done')
