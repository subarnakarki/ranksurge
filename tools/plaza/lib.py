import bpy, bmesh, math, random
from mathutils import Vector, Euler, Matrix, Quaternion

R = random.Random(1717)
def rr(a, b): return a + R.random() * (b - a)

_group = [None]
class group:
    """Objects made inside `with group(name, loc, rotz)` are parented to an empty there."""
    def __init__(self, name, loc=(0,0,0), rotz=0.0, scale=1.0):
        e = bpy.data.objects.new(name, None)
        bpy.context.scene.collection.objects.link(e)
        loc = tuple(loc) + (0,)*(3-len(loc))
        e.location = loc; e.rotation_euler = (0, 0, math.radians(rotz)); e.scale = (scale,)*3
        e.parent = _group[0]
        self.e = e
    def __enter__(self):
        self.prev = _group[0]; _group[0] = self.e; return self.e
    def __exit__(self, *a): _group[0] = self.prev

def link(o):
    bpy.context.scene.collection.objects.link(o)
    if _group[0] is not None: o.parent = _group[0]
    return o

def mesh(name, verts, faces, mat=None, loc=(0,0,0), rot=(0,0,0), smooth=False):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], faces)
    me.update()
    if smooth:
        for p in me.polygons: p.use_smooth = True
    o = bpy.data.objects.new(name, me)
    o.location = loc
    o.rotation_euler = tuple(math.radians(a) for a in rot)
    if mat: me.materials.append(mat)
    return link(o)

BOXF = [(0,1,2,3),(4,7,6,5),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)]
def box_verts(sx, sy, sz, cx=0, cy=0, cz=0):
    x, y, z = sx/2, sy/2, sz/2
    return [(cx-x,cy-y,cz-z),(cx+x,cy-y,cz-z),(cx+x,cy+y,cz-z),(cx-x,cy+y,cz-z),
            (cx-x,cy-y,cz+z),(cx+x,cy-y,cz+z),(cx+x,cy+y,cz+z),(cx-x,cy+y,cz+z)]

def box(name, c, s, mat=None, rot=(0,0,0)):
    return mesh(name, box_verts(*s), BOXF, mat, c, rot)

def beam(name, p0, p1, t, mat=None, t2=None):
    p0, p1 = Vector(p0), Vector(p1)
    d = p1 - p0; L = d.length
    o = mesh(name, box_verts(t, t2 or t, L), BOXF, mat, (p0 + p1) / 2)
    o.rotation_mode = 'QUATERNION'
    o.rotation_quaternion = Vector((0,0,1)).rotation_difference(d.normalized())
    return o

def cyl(name, c, r, h, mat=None, n=16, rot=(0,0,0), r2=None, smooth=True, cap=True):
    r2 = r if r2 is None else r2
    vs = []; fs = []
    for i in range(n):
        a = 2*math.pi*i/n
        vs.append((r*math.cos(a), r*math.sin(a), -h/2))
    for i in range(n):
        a = 2*math.pi*i/n
        vs.append((r2*math.cos(a), r2*math.sin(a), h/2))
    for i in range(n):
        j = (i+1) % n
        fs.append((i, j, n+j, n+i))
    if cap:
        fs.append(tuple(reversed(range(n)))); fs.append(tuple(range(n, 2*n)))
    o = mesh(name, vs, fs, mat, c, rot)
    if smooth:
        for p in o.data.polygons[:n]: p.use_smooth = True
    return o

def sphere(name, c, s, mat=None, seg=12, rings=8):
    vs = [(0,0,-1)]
    for j in range(1, rings):
        t = math.pi*j/rings - math.pi/2
        for i in range(seg):
            a = 2*math.pi*i/seg
            vs.append((math.cos(t)*math.cos(a), math.cos(t)*math.sin(a), math.sin(t)))
    vs.append((0,0,1))
    fs = []
    for i in range(seg): fs.append((0, 1+(i+1)%seg, 1+i))
    for j in range(rings-2):
        b = 1+j*seg
        for i in range(seg):
            fs.append((b+i, b+(i+1)%seg, b+seg+(i+1)%seg, b+seg+i))
    top = len(vs)-1; b = 1+(rings-2)*seg
    for i in range(seg): fs.append((b+i, b+(i+1)%seg, top))
    vs = [(v[0]*s[0], v[1]*s[1], v[2]*s[2]) for v in vs]
    return mesh(name, vs, fs, mat, c, smooth=True)

def gable_roof(name, w, d, h, mat, c, rotz=0, over=0.5, thick=0.18):
    """Ridge along local x. w,d are wall sizes; overhang added."""
    W, D = w/2 + over, d/2 + over
    vs = [(-W,-D,0),(W,-D,0),(W,D,0),(-W,D,0),(-W,0,h+over*h/(d/2)*0),(W,0,h)]
    vs[4] = (-W, 0, h)
    fs = [(0,1,5,4),(2,3,4,5),(0,4,3),(1,2,5)]
    o = mesh(name, vs, fs, mat, c, (0,0,rotz))
    m = o.modifiers.new('s', 'SOLIDIFY'); m.thickness = thick; m.offset = 1
    return o

def hip_roof(name, w, d, h, mat, c, rotz=0, flare=0.6, over=1.2, rise=0.5):
    """Pagoda hip roof: an upturned skirt ring, then hips to a ridge along x."""
    a, b = w/2, d/2
    A, B = a + over, b + over
    ridge = max(0.2, (w - d) / 2)
    vs = [(-A,-B,flare),(A,-B,flare),(A,B,flare),(-A,B,flare),       # 0-3 outer corners (lifted)
          (0,-B-0.1,-0.05),(A+0.1,0,-0.05),(0,B+0.1,-0.05),(-A-0.1,0,-0.05),  # 4-7 edge mids (low)
          (-a,-b,rise),(a,-b,rise),(a,b,rise),(-a,b,rise),           # 8-11 inner ring
          (-ridge,0,h),(ridge,0,h)]                                  # 12-13 ridge
    fs = [(0,4,8),(4,1,9),(4,9,8),(1,5,9),(5,2,10),(5,10,9),(2,6,10),(6,3,11),(6,11,10),(3,7,11),(7,0,8),(7,8,11),
          (8,9,13,12),(10,11,12,13),(9,10,13),(11,8,12)]
    o = mesh(name, vs, fs, mat, c, (0,0,rotz))
    m = o.modifiers.new('s', 'SOLIDIFY'); m.thickness = 0.25; m.offset = 1
    return o

# ---------------- materials ----------------
def _nodes(m):
    m.use_nodes = True
    nt = m.node_tree
    for n in list(nt.nodes): nt.nodes.remove(n)
    out = nt.nodes.new('ShaderNodeOutputMaterial')
    bsdf = nt.nodes.new('ShaderNodeBsdfPrincipled')
    nt.links.new(bsdf.outputs[0], out.inputs[0])
    return nt, bsdf

def inp(node, ident):
    for s in node.inputs:
        if s.identifier == ident: return s
    raise KeyError(ident)
def outp(node, ident):
    for s in node.outputs:
        if s.identifier == ident: return s
    raise KeyError(ident)

def flat(name, col, rough=0.7, metal=0.0, emit=None, es=0.0):
    m = bpy.data.materials.new(name); nt, b = _nodes(m)
    b.inputs['Base Color'].default_value = (*col, 1)
    b.inputs['Roughness'].default_value = rough
    b.inputs['Metallic'].default_value = metal
    if emit:
        b.inputs['Emission Color'].default_value = (*emit, 1)
        b.inputs['Emission Strength'].default_value = es
    return m

def emissive(name, col, strength):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree
    for n in list(nt.nodes): nt.nodes.remove(n)
    out = nt.nodes.new('ShaderNodeOutputMaterial')
    e = nt.nodes.new('ShaderNodeEmission')
    e.inputs[0].default_value = (*col, 1); e.inputs[1].default_value = strength
    nt.links.new(e.outputs[0], out.inputs[0])
    return m

def noisy(name, c1, c2, scale=4.0, rough=0.8, bump=0.2, coord='Object', detail=6, rand_tint=0.0):
    """Two-colour noise material in object space, with bump; optional per-object tint."""
    m = bpy.data.materials.new(name); nt, b = _nodes(m)
    tc = nt.nodes.new('ShaderNodeTexCoord')
    nz = nt.nodes.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value = scale; nz.inputs['Detail'].default_value = detail
    nt.links.new(tc.outputs[coord], nz.inputs['Vector'])
    ramp = nt.nodes.new('ShaderNodeValToRGB')
    ramp.color_ramp.elements[0].color = (*c1, 1); ramp.color_ramp.elements[1].color = (*c2, 1)
    ramp.color_ramp.elements[0].position = 0.35; ramp.color_ramp.elements[1].position = 0.7
    nt.links.new(nz.outputs['Fac'], ramp.inputs[0])
    col = ramp.outputs[0]
    if rand_tint:
        oi = nt.nodes.new('ShaderNodeObjectInfo')
        hsv = nt.nodes.new('ShaderNodeHueSaturation')
        mr = nt.nodes.new('ShaderNodeMapRange')
        mr.inputs['To Min'].default_value = 1 - rand_tint; mr.inputs['To Max'].default_value = 1 + rand_tint
        nt.links.new(oi.outputs['Random'], mr.inputs[0])
        nt.links.new(mr.outputs[0], hsv.inputs['Value'])
        nt.links.new(col, hsv.inputs['Color']); col = hsv.outputs[0]
    nt.links.new(col, b.inputs['Base Color'])
    b.inputs['Roughness'].default_value = rough
    if bump:
        bp = nt.nodes.new('ShaderNodeBump'); bp.inputs['Strength'].default_value = bump
        nt.links.new(nz.outputs['Fac'], bp.inputs['Height']); nt.links.new(bp.outputs[0], b.inputs['Normal'])
    return m

def bricks(name, c1, c2, mortar, scale=3.0, rough=0.85, row_h=0.5, brick_w=1.0, coord='Object', axes='XZ', bump=0.4, offset=0.5):
    """Brick-type pattern (stone walls, roof tiles, planks) on two object axes."""
    m = bpy.data.materials.new(name); nt, b = _nodes(m)
    tc = nt.nodes.new('ShaderNodeTexCoord')
    sep = nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(tc.outputs[coord], sep.inputs[0])
    com = nt.nodes.new('ShaderNodeCombineXYZ')
    a1, a2 = axes[0], axes[1]
    nt.links.new(sep.outputs[a1], com.inputs['X']); nt.links.new(sep.outputs[a2], com.inputs['Y'])
    # add the third axis so faces facing the other way still vary
    br = nt.nodes.new('ShaderNodeTexBrick')
    br.inputs['Scale'].default_value = scale
    br.inputs['Color1'].default_value = (*c1, 1); br.inputs['Color2'].default_value = (*c2, 1)
    br.inputs['Mortar'].default_value = (*mortar, 1)
    br.inputs['Mortar Size'].default_value = 0.025
    br.inputs['Row Height'].default_value = row_h; br.inputs['Brick Width'].default_value = brick_w
    br.offset = offset
    nt.links.new(com.outputs[0], br.inputs['Vector'])
    nz = nt.nodes.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value = 6
    nt.links.new(tc.outputs[coord], nz.inputs['Vector'])
    mix = nt.nodes.new('ShaderNodeMix'); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'
    inp(mix, 'Factor_Float').default_value = 0.45
    nt.links.new(br.outputs['Color'], inp(mix, 'A_Color')); nt.links.new(nz.outputs['Color'], inp(mix, 'B_Color'))
    nt.links.new(outp(mix, 'Result_Color'), b.inputs['Base Color'])
    b.inputs['Roughness'].default_value = rough
    bp = nt.nodes.new('ShaderNodeBump'); bp.inputs['Strength'].default_value = bump
    nt.links.new(br.outputs['Fac'], bp.inputs['Height']); nt.links.new(bp.outputs[0], b.inputs['Normal'])
    return m

def stripes(name, c1, c2, n=8.0, axis='X'):
    m = bpy.data.materials.new(name); nt, b = _nodes(m)
    tc = nt.nodes.new('ShaderNodeTexCoord')
    sep = nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(tc.outputs['Object'], sep.inputs[0])
    mul = nt.nodes.new('ShaderNodeMath'); mul.operation = 'MULTIPLY'; mul.inputs[1].default_value = n
    nt.links.new(sep.outputs[axis], mul.inputs[0])
    fr = nt.nodes.new('ShaderNodeMath'); fr.operation = 'FRACT'; nt.links.new(mul.outputs[0], fr.inputs[0])
    gt = nt.nodes.new('ShaderNodeMath'); gt.operation = 'GREATER_THAN'; gt.inputs[1].default_value = 0.5
    nt.links.new(fr.outputs[0], gt.inputs[0])
    mix = nt.nodes.new('ShaderNodeMix'); mix.data_type = 'RGBA'
    inp(mix, 'A_Color').default_value = (*c1, 1); inp(mix, 'B_Color').default_value = (*c2, 1)
    nt.links.new(gt.outputs[0], inp(mix, 'Factor_Float'))
    nt.links.new(outp(mix, 'Result_Color'), b.inputs['Base Color'])
    b.inputs['Roughness'].default_value = 0.9
    try: b.inputs['Sheen Weight'].default_value = 0.3
    except KeyError: pass
    return m
