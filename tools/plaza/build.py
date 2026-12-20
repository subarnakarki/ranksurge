import sys, math, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..'))
WORK = os.environ.get('PLAZA_WORK', os.path.join(HERE, 'work'))  # plaza.blend and renders, not committed
os.makedirs(WORK, exist_ok=True)
import bpy
from mathutils import Vector
from lib import *
from lib import _nodes

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene

# ---------------- materials ----------------
M = {}
M['plaster'] = noisy('plaster', (0.48,0.42,0.34), (0.64,0.58,0.48), scale=3, rough=0.9, bump=0.15, rand_tint=0.12)
M['timber'] = noisy('timber', (0.10,0.06,0.035), (0.20,0.12,0.07), scale=12, rough=0.75, bump=0.3)
M['wood'] = bricks('wood', (0.30,0.18,0.10), (0.24,0.14,0.08), (0.08,0.05,0.03), scale=1.2, row_h=0.12, brick_w=3.0, axes='XZ', bump=0.3)
M['woody'] = bricks('woody', (0.30,0.18,0.10), (0.24,0.14,0.08), (0.08,0.05,0.03), scale=1.2, row_h=0.12, brick_w=3.0, axes='YZ', bump=0.3)
M['plank_floor'] = bricks('planks', (0.32,0.20,0.11), (0.26,0.16,0.09), (0.07,0.04,0.02), scale=1.0, row_h=0.18, brick_w=2.5, axes='XY', bump=0.3)
M['stone'] = bricks('stone', (0.36,0.35,0.34), (0.28,0.27,0.27), (0.12,0.12,0.12), scale=1.6, row_h=0.35, brick_w=0.6, axes='XZ', bump=0.6)
M['stoney'] = bricks('stoney', (0.36,0.35,0.34), (0.28,0.27,0.27), (0.12,0.12,0.12), scale=1.6, row_h=0.35, brick_w=0.6, axes='YZ', bump=0.6)
M['rough_stone'] = noisy('rough_stone', (0.22,0.22,0.22), (0.42,0.41,0.40), scale=2.5, rough=0.9, bump=0.8)
M['tile_red'] = bricks('tile_red', (0.36,0.13,0.08), (0.27,0.09,0.05), (0.12,0.03,0.02), scale=2.2, row_h=0.22, brick_w=0.35, axes='XZ', bump=0.5)
M['tile_dark'] = bricks('tile_dark', (0.075,0.08,0.08), (0.05,0.055,0.055), (0.02,0.02,0.03), scale=2.2, row_h=0.2, brick_w=0.3, axes='XZ', bump=0.5)
M['tile_dark'].node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = 0.45
M['window'] = emissive('window', (1.0,0.55,0.2), 5.5)
M['window_dim'] = emissive('window_dim', (1.0,0.55,0.2), 1.2)
M['lantern'] = emissive('lantern', (1.0,0.3,0.05), 1.3)
def glow_lantern(m, hot, rim, s_hot, s_rim):
    nt = m.node_tree; e = next(n for n in nt.nodes if n.bl_idname == 'ShaderNodeEmission')
    lw = nt.nodes.new('ShaderNodeLayerWeight'); lw.inputs['Blend'].default_value = 0.35
    cr = nt.nodes.new('ShaderNodeValToRGB'); cr.color_ramp.elements[0].color = (*hot, 1); cr.color_ramp.elements[1].color = (*rim, 1)
    nt.links.new(lw.outputs['Facing'], cr.inputs[0]); nt.links.new(cr.outputs[0], e.inputs[0])
    st = nt.nodes.new('ShaderNodeMapRange'); st.inputs['To Min'].default_value = s_hot; st.inputs['To Max'].default_value = s_rim
    nt.links.new(lw.outputs['Facing'], st.inputs[0]); nt.links.new(st.outputs[0], e.inputs[1])
glow_lantern(M['lantern'], (1.0,0.62,0.25), (0.75,0.16,0.02), 4.0, 0.6)
M['lantern_red'] = emissive('lantern_red', (1.0,0.35,0.15), 6.0)
M['metal'] = flat('metal', (0.55,0.57,0.6), 0.3, 1.0)
M['iron'] = flat('iron', (0.05,0.05,0.055), 0.5, 0.8)
M['rope'] = flat('rope', (0.06,0.05,0.04), 0.9)
M['paper'] = flat('paper', (0.85,0.80,0.66), 0.9)
M['grass'] = noisy('grass', (0.05,0.10,0.04), (0.12,0.20,0.07), scale=8, rough=0.95, bump=0.3)
M['sand'] = noisy('sand', (0.45,0.38,0.27), (0.58,0.50,0.36), scale=5, rough=0.95, bump=0.1)
M['cloth_g'] = flat('cloth_g', (0.10,0.30,0.20), 0.9)
M['cloth_r'] = flat('cloth_r', (0.45,0.07,0.08), 0.9)
M['awn_red'] = stripes('awn_red', (0.55,0.08,0.07), (0.85,0.78,0.65), 5)
M['awn_green'] = stripes('awn_green', (0.10,0.32,0.18), (0.85,0.80,0.66), 5)
M['awn_solidg'] = flat('awn_solidg', (0.10,0.30,0.20), 0.9)
M['fruit_o'] = flat('fruit_o', (0.85,0.38,0.05), 0.5)
M['fruit_y'] = flat('fruit_y', (0.75,0.62,0.10), 0.5)
M['fruit_r'] = flat('fruit_r', (0.60,0.06,0.04), 0.4)
M['sack'] = noisy('sack', (0.45,0.38,0.25), (0.55,0.47,0.32), scale=20, rough=1, bump=0.3)
M['water'] = flat('water', (0.01,0.02,0.035), 0.06)
M['crystal_g'] = emissive('crystal_g', (0.75,1.0,0.6), 12)
M['gold_portal'] = None  # made below
M['slate_far'] = flat('far_house', (0.06,0.06,0.08), 0.9)

def portal_mat():
    m = bpy.data.materials.new('portal'); m.use_nodes = True; nt = m.node_tree
    for n in list(nt.nodes): nt.nodes.remove(n)
    out = nt.nodes.new('ShaderNodeOutputMaterial'); e = nt.nodes.new('ShaderNodeEmission')
    tc = nt.nodes.new('ShaderNodeTexCoord')
    w = nt.nodes.new('ShaderNodeTexWave'); w.wave_type = 'RINGS'; w.inputs['Scale'].default_value = 1.6
    w.inputs['Distortion'].default_value = 8; w.inputs['Detail'].default_value = 4
    nt.links.new(tc.outputs['Object'], w.inputs['Vector'])
    ramp = nt.nodes.new('ShaderNodeValToRGB')
    ramp.color_ramp.elements[0].color = (0.25,0.12,0.02,1); ramp.color_ramp.elements[1].color = (1.0,0.85,0.4,1)
    nt.links.new(w.outputs['Fac'], ramp.inputs[0]); nt.links.new(ramp.outputs[0], e.inputs[0])
    e.inputs[1].default_value = 9; nt.links.new(e.outputs[0], out.inputs[0])
    return m
M['portal'] = portal_mat()

def cobble_mat():
    m = bpy.data.materials.new('cobbles'); nt, b = _nodes(m)
    tc = nt.nodes.new('ShaderNodeTexCoord')
    v = nt.nodes.new('ShaderNodeTexVoronoi'); v.feature = 'DISTANCE_TO_EDGE'; v.inputs['Scale'].default_value = 3.2
    v.inputs['Randomness'].default_value = 0.85
    nt.links.new(tc.outputs['Object'], v.inputs['Vector'])
    vc = nt.nodes.new('ShaderNodeTexVoronoi'); vc.inputs['Scale'].default_value = 3.2; vc.inputs['Randomness'].default_value = 0.85
    nt.links.new(tc.outputs['Object'], vc.inputs['Vector'])
    edge = nt.nodes.new('ShaderNodeMapRange'); edge.inputs['From Min'].default_value = 0.0; edge.inputs['From Max'].default_value = 0.07
    nt.links.new(v.outputs['Distance'], edge.inputs[0])
    # stone colour per cell
    ramp = nt.nodes.new('ShaderNodeValToRGB')
    ramp.color_ramp.elements[0].color = (0.06,0.06,0.065,1); ramp.color_ramp.elements[1].color = (0.17,0.16,0.155,1)
    sepc = nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(vc.outputs['Color'], sepc.inputs[0])
    nt.links.new(sepc.outputs[0], ramp.inputs[0])
    mix = nt.nodes.new('ShaderNodeMix'); mix.data_type = 'RGBA'
    inp(mix, 'A_Color').default_value = (0.03,0.03,0.03,1)
    nt.links.new(ramp.outputs[0], inp(mix, 'B_Color')); nt.links.new(edge.outputs[0], inp(mix, 'Factor_Float'))
    # puddles: large noise, thresholded -> darker and mirror-like
    pn = nt.nodes.new('ShaderNodeTexNoise'); pn.inputs['Scale'].default_value = 0.32; pn.inputs['Detail'].default_value = 4
    nt.links.new(tc.outputs['Object'], pn.inputs['Vector'])
    pr = nt.nodes.new('ShaderNodeMapRange'); pr.inputs['From Min'].default_value = 0.53; pr.inputs['From Max'].default_value = 0.57
    nt.links.new(pn.outputs['Fac'], pr.inputs[0])
    dark = nt.nodes.new('ShaderNodeMix'); dark.data_type = 'RGBA'
    nt.links.new(outp(mix, 'Result_Color'), inp(dark, 'A_Color')); inp(dark, 'B_Color').default_value = (0.05,0.055,0.065,1)
    nt.links.new(pr.outputs[0], inp(dark, 'Factor_Float'))
    nt.links.new(outp(dark, 'Result_Color'), b.inputs['Base Color'])
    rough = nt.nodes.new('ShaderNodeMapRange'); rough.inputs['To Min'].default_value = 0.42; rough.inputs['To Max'].default_value = 0.02
    nt.links.new(pr.outputs[0], rough.inputs[0]); nt.links.new(rough.outputs[0], b.inputs['Roughness'])
    # bump only outside puddles
    inv = nt.nodes.new('ShaderNodeMath'); inv.operation = 'SUBTRACT'; inv.inputs[0].default_value = 1
    nt.links.new(pr.outputs[0], inv.inputs[1])
    bp = nt.nodes.new('ShaderNodeBump'); nt.links.new(inv.outputs[0], bp.inputs['Strength'])
    nt.links.new(edge.outputs[0], bp.inputs['Height']); nt.links.new(bp.outputs[0], b.inputs['Normal'])
    b.inputs['Specular IOR Level'].default_value = 0.4
    return m
M['cobbles'] = cobble_mat()

# ---------------- building kit ----------------
def windows_on(face_w, z0, z1, n, plane, t='x', y=0, lit=0.75):
    """Windows along one wall. plane: callable(u, z) -> world-local point on the wall face (outward offset applied)."""
    for i in range(n):
        u = -face_w/2 + face_w*(i+0.5)/n
        zc = (z0+z1)/2; hw, hh = 0.42, 0.62
        mat = M['window'] if R.random() < lit else M['iron']
        p = plane(u, zc, 0.02)
        if t == 'x': box('win', p, (hw*2, 0.06, hh*2), mat)
        else: box('win', p, (0.06, hw*2, hh*2), mat)
        # frame + cross
        for du in (-hw, hw):
            beam('wf', plane(u+du, zc-hh, 0.06), plane(u+du, zc+hh, 0.06), 0.09, M['timber'])
        for dz in (-hh, hh, 0):
            beam('wf', plane(u-hw, zc+dz, 0.06), plane(u+hw, zc+dz, 0.06), 0.07 if dz == 0 else 0.1, M['timber'])
        beam('wf', plane(u, zc-hh, 0.06), plane(u, zc+hh, 0.06), 0.06, M['timber'])

def timber_face(w, z0, z1, plane, braces=True):
    """Half-timber beams on one face, posts every ~1.3 m with diagonal braces."""
    n = max(2, round(w / 1.3))
    xs = [-w/2 + w*i/n for i in range(n+1)]
    for x in xs: beam('tb', plane(x, z0, 0.05), plane(x, z1, 0.05), 0.16, M['timber'])
    for z in (z0+0.08, z1-0.08, (z0+z1)/2 + 0.35):
        beam('tb', plane(-w/2, z, 0.05), plane(w/2, z, 0.05), 0.14, M['timber'])
    if braces:
        for i in range(n):
            if i % 2 == 0: beam('tb', plane(xs[i], z0, 0.05), plane(xs[i+1], (z0+z1)/2+0.35, 0.05), 0.12, M['timber'])
            else: beam('tb', plane(xs[i], (z0+z1)/2+0.35, 0.05), plane(xs[i+1], z0, 0.05), 0.12, M['timber'])

def house(name, loc, rotz, w=6.0, d=6.0, floors=2, fh=3.0, roof='red', stone_base=True, over=0.45, lit=0.7, chimney=True, jetty=True):
    """Half-timbered house; front faces local -y. Built around its own origin."""
    with group(name, loc, rotz):
        z = 0
        base_h = fh
        bmat = M['stone'] if stone_base else M['plaster']
        box('base', (0,0,base_h/2), (w, d, base_h), bmat)
        # door + ground windows on front
        box('door', (-w*0.18,-d/2-0.04,1.1), (1.1,0.1,2.2), M['wood'])
        beam('lintel', (-w*0.18-0.7,-d/2-0.06,2.3), (-w*0.18+0.7,-d/2-0.06,2.3), 0.22, M['timber'])
        windows_on(w*0.4, 0.9, 2.1, 1, lambda u,zz,o: (w*0.25+u, -d/2-o, zz), 'x', lit=lit)
        z = base_h
        for f in range(1, floors):
            ow = w + (2*over if jetty else 0); od = d + (2*over if jetty else 0)
            box('floor', (0,0,z+fh/2), (ow, od, fh), M['plaster'])
            # jetty brackets
            if jetty:
                for x in (-w/2+0.3, 0, w/2-0.3):
                    beam('bracket', (x,-d/2,z-0.6), (x,-od/2,z), 0.14, M['timber'])
            for side in ('f','b'):
                yy = -od/2 if side == 'f' else od/2; s = -1 if side == 'f' else 1
                pl = (lambda yy, s: (lambda u,zz,o: (u, yy + s*o, zz)))(yy, s)
                timber_face(ow, z, z+fh, pl)
                windows_on(ow*0.8, z+0.7, z+fh-0.5, max(1, int(ow/2.2)), pl, 'x', lit=lit)
            for side in (-1, 1):
                xx = side*ow/2
                pl = (lambda xx, s: (lambda u,zz,o: (xx + s*o, u, zz)))(xx, side)
                timber_face(od, z, z+fh, pl)
                windows_on(od*0.7, z+0.7, z+fh-0.5, max(1, int(od/3)), pl, 'y', lit=lit*0.8)
            z += fh
        # roof: ridge along x (gable ends at the sides), front slope faces the street
        ow = w + (2*over if (jetty and floors > 1) else 0); od = d + (2*over if (jetty and floors > 1) else 0)
        rh = od * 0.55
        gable_roof('roof', ow, od, rh, M['tile_red'] if roof == 'red' else M['tile_dark'], (0,0,z), 0, over=0.5)
        # gable end walls (plaster triangles)
        for side in (-1, 1):
            xx = side*ow/2
            mesh('gable', [(xx,-od/2,z),(xx,od/2,z),(xx,0,z+rh)], [(0,1,2)], M['plaster'])
            beam('gb', (xx+side*0.05,0,z), (xx+side*0.05,0,z+rh), 0.14, M['timber'])
            beam('gb', (xx+side*0.05,-od/2,z), (xx+side*0.05,0,z+rh), 0.14, M['timber'])
            beam('gb', (xx+side*0.05,od/2,z), (xx+side*0.05,0,z+rh), 0.14, M['timber'])
        if chimney:
            cx = rr(-w/3, w/3)
            box('chimney', (cx, od*0.2, z+rh*0.8), (0.7,0.7,rh*1.1), M['stone'])
            box('chimney_cap', (cx, od*0.2, z+rh*1.37), (0.85,0.85,0.12), M['stone'])
        return z + rh

def stall(loc, rotz, awn='awn_red', w=3.0):
    """Market stall: counter, crates of fruit, a sloped striped awning. Faces local -y."""
    with group('stall', loc, rotz):
        box('counter', (0,0,0.5), (w,0.9,1.0), M['wood'])
        box('counter_top', (0,-0.05,1.03), (w+0.1,1.0,0.07), M['wood'])
        for x in (-w/2+0.1, w/2-0.1):
            beam('post', (x,-0.6,0), (x,-0.6,2.3), 0.1, M['timber'])
            beam('post', (x,0.5,0), (x,0.5,2.7), 0.1, M['timber'])
        a = mesh('awning', [(-w/2-0.2,-1.3,2.15),(w/2+0.2,-1.3,2.15),(w/2+0.2,0.6,2.75),(-w/2-0.2,0.6,2.75)], [(0,1,2,3)], M[awn])
        a.modifiers.new('s','SOLIDIFY').thickness = 0.04
        # scalloped valance
        for i in range(int(w/0.4)+1):
            x = -w/2-0.1 + i*0.4
            sphere('scallop', (x,-1.32,2.1), (0.2,0.03,0.14), M[awn])
        fruits = [M['fruit_o'], M['fruit_y'], M['fruit_r']]
        for i in range(int(w/0.8)):
            x = -w/2 + 0.45 + i*0.8
            box('crate', (x,-0.15,1.15), (0.7,0.5,0.22), M['wood'], rot=(8,0,0))
            fm = fruits[i % 3]
            for k in range(6):
                sphere('fruit', (x+rr(-0.25,0.25), -0.15+rr(-0.15,0.15), 1.3), (0.07,)*3, fm, seg=6, rings=4)
        lan = sphere('stall_lamp', (w/2-0.2,-1.0,1.9), (0.12,0.12,0.16), M['lantern'])

def crate(c, s=0.8, rotz=0):
    with group('crate', c, rotz):
        box('c', (0,0,s/2), (s,s,s), M['wood'])
        for z in (0.06, s-0.06):
            beam('c', (-s/2-0.01,-s/2-0.02,z), (s/2+0.01,-s/2-0.02,z), 0.08, M['timber'])
        beam('c', (-s/2,-s/2-0.03,0.06), (s/2,-s/2-0.03,s-0.06), 0.07, M['timber'])

def barrel(c, h=1.0):
    with group('barrel', c, rr(0,90)):
        cyl('b', (0,0,h/2), 0.35, h, M['woody'], n=14)
        cyl('bulge', (0,0,h/2), 0.4, h*0.6, M['woody'], n=14)
        for z in (0.12, h-0.12): cyl('hoop', (0,0,z), 0.39, 0.05, M['iron'], n=14)

def sack(c):
    sphere('sack', (c[0], c[1], 0.3), (0.3,0.25,0.33), M['sack'], seg=8, rings=6)

def lamp_post(c, h=3.2):
    with group('lamp_post', c):
        cyl('pole', (0,0,h/2), 0.06, h, M['iron'], n=8)
        cyl('foot', (0,0,0.15), 0.15, 0.3, M['iron'], n=8)
        box('cage', (0,0,h+0.2), (0.3,0.3,0.45), M['lantern'])
        cyl('cap', (0,0,h+0.5), 0.05, 0.2, M['iron'], n=8, r2=0.25)
        L = bpy.data.lights.new('lamp', 'POINT'); L.energy = 220; L.color = (1.0,0.52,0.2); L.shadow_soft_size = 0.2
        o = bpy.data.objects.new('lamp', L); o.location = (0,0,h+0.2); link(o)

def paper_lantern(p, red=False, light=0.0):
    sphere('pl', p, (0.2,0.2,0.27), M['lantern_red'] if red else M['lantern'], seg=10, rings=6)
    cyl('plcap', (p[0],p[1],p[2]+0.27), 0.08, 0.06, M['iron'], n=8)
    if light:
        L = bpy.data.lights.new('pl', 'POINT'); L.energy = light; L.color = (1.0,0.55,0.22); L.shadow_soft_size = 0.12
        o = bpy.data.objects.new('pl', L); o.location = p; link(o)

def lantern_string(a, b, sag=0.9, n=8, light=0.0):
    a, b = Vector(a), Vector(b)
    pts = []
    for i in range(n+1):
        t = i/n
        pts.append(a.lerp(b, t) + Vector((0,0,-sag*4*t*(1-t))))
    for i in range(n): beam('rope', pts[i], pts[i+1], 0.025, M['rope'])
    for i in range(1, n):
        paper_lantern(tuple(pts[i] + Vector((0,0,-0.33))), light=light if i % 2 else 0)

# ======================= the square =======================
# ground: cobbles over the town area, quay edge, water beyond
g = mesh('ground', [(-60,-27,0),(60,-27,0),(60,60,0),(-60,60,0)], [(0,1,2,3)], M['cobbles'])
quay = box('quay', (0,-28.5,-1.4), (120,3,2.8), M['stone'])
water = mesh('sea', [(-900,-1400,-2.2),(900,-1400,-2.2),(900,1400,-2.2),(-900,1400,-2.2)], [(0,1,2,3)], M['water'])
# NW harbor bay cut: water also north-west beyond the town (land plane above stops at y=60, x=-60)
for x in (-6.5, 6.5):
    beam('bollard', (x,-27.4,0), (x,-27.4,0.7), 0.3, M['stone'])

# ---- Lantern House (guild hall) at (0, 15): front faces south (-y) ----
def lantern_house():
    with group('LanternHouse', (0,15,0)):
        W, D = 12.0, 8.0
        # raised wooden platform and veranda
        box('plinth', (0,0,0.5), (W+1.6, D+1.6, 1.0), M['stone'])
        box('deck', (0,-D/2-0.4,1.05), (W+1.4, 2.4, 0.12), M['plank_floor'])
        for x in [-W/2-0.6 + i*(W+1.2)/8 for i in range(9)]:
            beam('deck_post', (x,-D/2-1.5,0), (x,-D/2-1.5,1.05), 0.18, M['timber'])
        # stairs down to the square (z from 1 to 0 over y -5.6 .. -8.6)
        for k in range(6):
            box('stair', (0, -D/2-1.75-k*0.5, 1.0-(k+0.5)*1.0/6), (3.4, 0.5, 1.0/6), M['wood'])
        for x in (-1.8, 1.8):
            beam('rail', (x,-D/2-1.6,1.9), (x,-D/2-4.7,0.9), 0.12, M['timber'])
            beam('rail_post', (x,-D/2-4.7,0), (x,-D/2-4.7,1.0), 0.16, M['timber'])
            beam('rail_post', (x,-D/2-1.6,1.0), (x,-D/2-1.6,2.0), 0.16, M['timber'])
        # deck railing
        for x0, x1 in ((-W/2-0.6,-1.8),(1.8,W/2+0.6)):
            beam('rail', (x0,-D/2-1.55,1.95), (x1,-D/2-1.55,1.95), 0.1, M['timber'])
            n = int((x1-x0)/0.45)
            for i in range(n+1):
                x = x0 + (x1-x0)*i/n
                beam('bal', (x,-D/2-1.55,1.1), (x,-D/2-1.55,1.95), 0.06, M['timber'])
        # ground storey (z 1.1..4.6) and upper storey (z 5.6..8.8)
        for (z0, z1, w, d) in ((1.1, 4.6, W, D), (5.4, 8.7, W-1.6, D-1.2)):
            box('storey', (0,0,(z0+z1)/2), (w, d, z1-z0), M['plaster'])
            for side in (-1, 1):
                yy = side*d/2
                pl = (lambda yy, s: (lambda u,zz,o: (u, yy + s*o, zz)))(yy, side)
                n = 7 if w > 11 else 6
                for i in range(n+1):
                    x = -w/2 + w*i/n
                    beam('post', pl(x,z0,0.06), pl(x,z1,0.06), 0.22, M['timber'])
                beam('band', pl(-w/2,z1-0.1,0.07), pl(w/2,z1-0.1,0.07), 0.2, M['timber'])
                beam('band', pl(-w/2,z0+0.1,0.07), pl(w/2,z0+0.1,0.07), 0.2, M['timber'])
                # lattice windows
                for i in range(n):
                    x = -w/2 + w*(i+0.5)/n
                    if side == -1 and z0 < 2 and abs(x) < 1.2: continue  # door bay
                    box('lattice', pl(x,(z0+z1)/2+0.2,0.03), (1.1,0.06,1.5), M['window'])
                    for k in range(4):
                        beam('lat', pl(x-0.55+k*0.37,(z0+z1)/2-0.55,0.07), pl(x-0.55+k*0.37,(z0+z1)/2+0.95,0.07), 0.04, M['timber'])
                    for k in range(5):
                        beam('lat', pl(x-0.55,(z0+z1)/2-0.55+k*0.375,0.07), pl(x+0.55,(z0+z1)/2-0.55+k*0.375,0.07), 0.04, M['timber'])
            for side in (-1, 1):
                xx = side*w/2
                pl = (lambda xx, s: (lambda u,zz,o: (xx + s*o, u, zz)))(xx, side)
                for i in range(5):
                    y = -d/2 + d*i/4
                    beam('post', pl(y,z0,0.06), pl(y,z1,0.06), 0.22, M['timber'])
                box('lattice', pl(0,(z0+z1)/2+0.2,0.03), (0.06,1.1,1.5), M['window'])
        # door with its own small gabled porch roof
        box('door', (0,-D/2-0.05,2.4), (1.8,0.1,2.6), M['wood'])
        box('door_glow', (0,-D/2-0.08,2.4), (0.06,0.04,2.4), M['window'])
        hip_roof('porch_roof', 3.4, 1.6, 0.9, M['tile_dark'], (0,-D/2-0.9,3.7), 0, flare=0.35, over=0.35, rise=0.2)
        for x in (-1.4, 1.4): beam('porch_post', (x,-D/2-1.5,1.1), (x,-D/2-1.5,3.7), 0.18, M['timber'])
        # lower skirt roof between storeys and the big upper roof
        hip_roof('skirt_roof', W, D, 1.5, M['tile_dark'], (0,0,4.6), 0, flare=0.7, over=1.4, rise=0.6)
        hip_roof('main_roof', W-1.6, D-1.2, 4.2, M['tile_dark'], (0,0,8.7), 0, flare=1.0, over=1.8, rise=0.9)
        box('ridge', (0,0,8.7+4.25), (W-1.6-(D-1.2)+0.6, 0.35, 0.3), M['iron'])
        for x in (-(W-D-0.4)/2-0.3, (W-D-0.4)/2+0.3):
            box('ridge_end', (x,0,8.7+4.5), (0.35,0.35,0.7), M['iron'], rot=(0,0,45))
        # banners: green and red guild banners under the skirt roof
        for x, mat in ((-3.2, M['cloth_g']), (-1.6, M['cloth_r']), (1.6, M['cloth_r']), (3.2, M['cloth_g'])):
            box('banner', (x,-D/2-0.75,4.9), (0.9,0.04,1.8), mat)
            beam('banner_rod', (x-0.55,-D/2-0.75,5.85), (x+0.55,-D/2-0.75,5.85), 0.05, M['iron'])
        # lanterns hanging along both eaves
        for x in [-W/2-0.8 + i*(W+1.6)/9 for i in range(10)]:
            paper_lantern((x, -D/2-1.25, 3.6), light=25 if abs(x) < 5 else 0)
        for x in [-(W-1.6)/2 + i*(W-1.6)/6 for i in range(7)]:
            paper_lantern((x, -(D-1.2)/2-1.6, 7.9))
        for y in (-2, 0, 2):
            for s in (-1, 1): paper_lantern((s*(W/2+1.1), y, 3.6))
        # round window in the upper gable
        cyl('oculus', (0,-(D-1.2)/2-0.5,10.8), 0.5, 0.1, M['timber'], n=16, rot=(90,0,0))
        L = bpy.data.lights.new('hall_glow', 'AREA'); L.energy = 400; L.color = (1.0,0.62,0.3); L.size = 8
        o = bpy.data.objects.new('hall_glow', L); o.location = (0,-D/2-3.5,4.2); o.rotation_euler = (math.radians(-80),0,0); link(o)
lantern_house()

# ---- Gatehouse wall with the golden portal, north west ----
def tower(c, r=2.2, h=8.5):
    with group('tower', c):
        cyl('tower', (0,0,h/2), r, h, M['stoney'], n=18)
        cyl('tower_lip', (0,0,h+0.15), r+0.25, 0.3, M['stone'], n=18)
        for i in range(12):
            a = 2*math.pi*i/12
            box('merlon', ((r+0.1)*math.cos(a), (r+0.1)*math.sin(a), h+0.65), (0.6,0.6,0.7), M['stone'], rot=(0,0,math.degrees(a)))
        for z in (h*0.45, h*0.75):
            a = math.radians(-60)
            box('slit', ((r+0.02)*math.cos(a), (r+0.02)*math.sin(a), z), (0.1,0.25,0.7), M['iron'], rot=(0,0,math.degrees(a)))

def wall_seg(p0, p1, h=6.0, t=1.6, name='wall'):
    p0, p1 = Vector(p0), Vector(p1); d = p1 - p0; L = d.length; ang = math.degrees(math.atan2(d.y, d.x))
    c = (p0 + p1) / 2
    with group(name, (c.x, c.y, 0), ang):
        box('wall', (0,0,h/2), (L, t, h), M['stone'])
        n = int(L / 1.1)
        for i in range(n):
            x = -L/2 + 0.55 + i*1.1
            for s in (-1, 1): box('merlon', (x, s*(t/2-0.2), h+0.35), (0.6,0.35,0.7), M['stone'])

def gatehouse():
    # wall runs from the west edge to the hall's north-west corner, the portal faces the square (south east)
    wall_seg((-30, 9), (-16, 14.5))
    wall_seg((-12.6, 17.6), (-7.8, 21.5))
    wall_seg((-7.8, 21.5), (-5, 25.5))
    wall_seg((-5, 25.5), (12, 27.5))
    tower((-16.8, 13.4), 2.4, 9)
    tower((-8.4, 20.4), 2.2, 8.5)
    tower((-30.5, 8.6), 2.2, 8)
    # gate block with the portal arch, angled toward the plaza
    with group('Gatehouse', (-10.3, 16.0, 0), -50):
        box('gate_block', (0,0,4.2), (5.6, 3.2, 8.4), M['stone'])
        for i in range(5): box('merlon', (-2.4+i*1.2, -1.4, 8.75), (0.65,0.4,0.7), M['stone'])
        for i in range(5): box('merlon', (-2.4+i*1.2, 1.4, 8.75), (0.65,0.4,0.7), M['stone'])
        # arch: a ring of voussoir stones around the opening
        R0 = 1.6
        for i in range(13):
            a = math.pi*i/12
            box('voussoir', (R0*1.12*math.cos(a), -1.65, 3.0 + R0*1.12*math.sin(a)), (0.5,0.3,0.55), M['rough_stone'], rot=(0, -math.degrees(a)+90, 0))
        for s in (-1, 1): box('jamb', (s*R0*1.12, -1.65, 1.5), (0.55,0.3,3.0), M['rough_stone'])
        # the portal: a glowing oval in the opening
        mesh('portal_back', box_verts(3.2, 0.1, 4.6), BOXF, M['iron'], (0,-1.0,2.3))
        # in front of the block's face (y -1.6), so the stone doesn't hide it
        p = cyl('portal', (0,-1.68,2.6), 1.45, 0.08, M['portal'], n=32, rot=(90,0,0))
        p.scale = (1.0, 1.45, 1.0)
        for s in (-1, 1):
            box('torch_arm', (s*2.3,-1.7,3.6), (0.1,0.4,0.1), M['iron'])
            sphere('torch', (s*2.3,-1.95,3.75), (0.12,0.12,0.18), M['lantern'])
        L = bpy.data.lights.new('portal_light', 'POINT'); L.energy = 900; L.color = (1.0,0.75,0.3); L.shadow_soft_size = 1.2
        o = bpy.data.objects.new('portal_light', L); o.location = (0,-3.0,2.4); link(o)
    # golden path of light from the portal
gatehouse()

# ---- standing stones (Summoning Gate) at (-12, 9) ----
def standing_stones():
    with group('StandingStones', (-12.5, 8.0, 0)):
        cyl('grass', (0,0,0.03), 5.2, 0.06, M['grass'], n=24)
        for i in range(8):
            a = 2*math.pi*i/8 + 0.2
            h = rr(1.6, 2.4)
            s = box('stone', (3.0*math.cos(a), 3.0*math.sin(a), h/2), (rr(0.6,0.9), rr(0.4,0.6), h), M['rough_stone'], rot=(rr(-6,6), rr(-6,6), math.degrees(a)+90))
            s.modifiers.new('bev','BEVEL').width = 0.12
        # flat stone circle and crystal
        cyl('altar', (0,0,0.12), 1.2, 0.2, M['stone'], n=20)
        cr = mesh('crystal', [(0,0,0.5),(0.3,0,1.1),(0,0.3,1.1),(-0.3,0,1.1),(0,-0.3,1.1),(0,0,1.9)],
                  [(0,2,1),(0,3,2),(0,4,3),(0,1,4),(5,1,2),(5,2,3),(5,3,4),(5,4,1)], M['crystal_g'])
        L = bpy.data.lights.new('crystal_light', 'POINT'); L.energy = 220; L.color = (0.75,1.0,0.6); L.shadow_soft_size = 0.4
        o = bpy.data.objects.new('crystal_light', L); o.location = (0,0,1.3); link(o)
        for i in range(10):
            a = 2*math.pi*i/10
            box('step_stone', (1.9*math.cos(a), 1.9*math.sin(a), 0.05), (0.5,0.35,0.1), M['rough_stone'], rot=(0,0,math.degrees(a)))
standing_stones()

# ---- Barracks at (8.5, 10), turned to face the square ----
def barracks():
    with group('Barracks', (9.0, 10.5, 0), 28):
        top = house('barracks_house', (0,0,0), 0, w=8.0, d=6.0, floors=2, fh=3.2, roof='dark', stone_base=True, lit=0.8, chimney=True)
        # weapon rack in front of the door
        with group('rack', (1.6,-4.0,0)):
            for x in (-0.9, 0.9): beam('rack_leg', (x,0,0), (x,0,1.2), 0.1, M['timber'])
            beam('rack_bar', (-1,0,1.1), (1,0,1.1), 0.08, M['timber'])
            beam('rack_bar', (-1,0,0.3), (1,0,0.3), 0.08, M['timber'])
            for i, x in enumerate((-0.6, -0.2, 0.2, 0.6)):
                beam('shaft', (x,0.05,0.1), (x,0.05,2.3+0.2*(i%2)), 0.04, M['wood'])
                h = 2.3+0.2*(i%2)
                if i == 3:
                    mesh('axe', [(x,0.05,h-0.1),(x+0.35,0.05,h-0.35),(x+0.35,0.05,h+0.25)], [(0,1,2)], M['metal']).modifiers.new('s','SOLIDIFY').thickness = 0.02
                mesh('blade', [(x-0.06,0.05,h),(x+0.06,0.05,h),(x,0.05,h+0.45)], [(0,1,2)], M['metal']).modifiers.new('s','SOLIDIFY').thickness = 0.02
        lamp_post((-3.0,-4.2,0))
barracks()

# ---- Notice board at (6.5, 3) ----
def notice_board():
    with group('NoticeBoard', (6.6, 2.6, 0), 35):
        for x in (-1.3, 1.3): beam('nb_post', (x,0,0), (x,0,2.6), 0.16, M['timber'])
        box('nb_board', (0,0,1.75), (2.4,0.12,1.4), M['woody'])
        box('nb_frame', (0,-0.02,1.75), (2.6,0.08,1.55), M['timber'])
        box('nb_board2', (0,-0.07,1.75), (2.4,0.04,1.4), M['woody'])
        for i in range(9):
            box('notice', (rr(-1.0,1.0), -0.11, rr(1.25,2.25)), (rr(0.28,0.42), 0.02, rr(0.32,0.45)), M['paper'], rot=(0,rr(-8,8),0))
        gable_roof('nb_roof', 2.6, 0.6, 0.55, M['tile_red'], (0,0,2.6), 0, over=0.25, thick=0.1)
        barrel((1.9, 0.4, 0))
notice_board()

# ---- Arena tower at (13, 23) ----
def arena():
    with group('Arena', (14.5, 24.0, 0)):
        Rr, H = 6.5, 9.0
        # outer wall as a ring (open cylinder, both sides)
        o = cyl('arena_wall', (0,0,H/2), Rr, H, M['stoney'], n=40, cap=False)
        o.modifiers.new('s','SOLIDIFY').thickness = 0.9
        for i in range(28):
            a = 2*math.pi*i/28
            box('merlon', ((Rr+0.1)*math.cos(a), (Rr+0.1)*math.sin(a), H+0.4), (0.7,0.7,0.8), M['stone'], rot=(0,0,math.degrees(a)))
        # tiered seats inside
        for k in range(6):
            cyl('tier', (0,0,0.6+k*0.9), Rr-0.6-k*0.0 - (5-k)*0.55, 0.9+0.0, M['stone'], n=36)
        cyl('arena_floor', (0,0,0.65+0.4), 2.6, 0.3, M['sand'], n=30)
        # arched door facing the square (south west)
        a = math.radians(225)
        with group('arena_door', (Rr*math.cos(a), Rr*math.sin(a), 0), 225+90):
            box('door', (0,-0.4,1.3), (1.8,0.3,2.6), M['iron'])
            for i in range(9):
                t = math.pi*i/8
                box('vous', (1.1*math.cos(t), -0.5, 2.5+1.1*math.sin(t)*0.6), (0.35,0.3,0.4), M['rough_stone'])
        for i in range(10):
            a2 = math.radians(150 + i*12)
            box('arch_window', ((Rr+0.02)*math.cos(a2), (Rr+0.02)*math.sin(a2), 6.0), (0.4,0.4,1.2), M['window_dim'], rot=(0,0,math.degrees(a2)))
        for i in range(3):
            a3 = math.radians(200 + i*25)
            beam('flagpole', ((Rr+0.1)*math.cos(a3), (Rr+0.1)*math.sin(a3), H), ((Rr+0.1)*math.cos(a3), (Rr+0.1)*math.sin(a3), H+3), 0.06, M['iron'])
            box('flag', ((Rr+0.1)*math.cos(a3)+0.45, (Rr+0.1)*math.sin(a3), H+2.5), (0.9,0.03,0.6), M['cloth_r'])
        stall((-7.5, -3.5, 0), -25, 'awn_red', w=2.4)
arena()

# ---- houses around the square ----
# Fronts face local -y; rotz turns -y to (sin rotz, -cos rotz): +90 faces east, -90 faces west.
# West stall houses facing east, toward the square
house('W1', (-14.0, 2.5, 0), 90, w=7.5, d=7.0, floors=3, fh=2.9, roof='red', lit=0.6)
house('W2', (-14.0, -5.5, 0), 90, w=7.0, d=7.0, floors=2, fh=3.1, roof='red', lit=0.7)
stall((-10.0, 3.5, 0), 90, 'awn_red', w=3.2)
stall((-10.0, -4.0, 0), 90, 'awn_solidg', w=2.8)
# East long house facing west
house('E1', (13.8, -0.5, 0), -90, w=11.0, d=7.0, floors=2, fh=3.2, roof='red', lit=0.7)
stall((9.6, -3.4, 0), -90, 'awn_green', w=2.6)
house('E2', (20.0, 14.0, 0), -90, w=7.0, d=6.0, floors=2, fh=3.0, lit=0.6)
house('NE1', (6.0, 31.0, 0), 0, w=7.0, d=6.0, floors=2, fh=3.0, lit=0.5)
house('NW0', (-20.5, 20.0, 0), 50, w=7.0, d=6.0, floors=2, fh=3.0, lit=0.5)
house('NW1', (-26.0, 1.0, 0), 90, w=7.0, d=6.0, floors=3, fh=2.9, lit=0.5)
# South: the market street runs south from z -9 to the quay at -27, between rows of stall houses
for i, y in enumerate((-12.5, -19.0, -24.5)):
    house('SW%d' % i, (-6.8 - (i % 2) * 0.5, y, 0), 90, w=6.0, d=7.0 + (i == 0), floors=2 + (i == 1), fh=3.0, lit=0.75)
    house('SE%d' % i, (6.8 + (i % 2) * 0.4, y + 1.0, 0), -90, w=6.0, d=7.0, floors=2 + (i != 1), fh=3.0, lit=0.75)
    stall((-3.4, y + 0.5, 0), 90, ['awn_red', 'awn_green', 'awn_red'][i], w=2.6)
    stall((3.4, y - 0.5, 0), -90, ['awn_green', 'awn_red', 'awn_green'][i], w=2.6)
house('S_W_corner', (-13.5, -13.5, 0), 120, w=7.0, d=6.0, floors=2, fh=3.0, lit=0.6)
house('S_E_corner', (14.0, -12.5, 0), -110, w=7.0, d=6.0, floors=2, fh=3.0, lit=0.6)
house('S_E2', (14.5, -21.0, 0), -90, w=6.0, d=6.0, floors=2, fh=3.0, lit=0.6)
house('S_W2', (-14.5, -22.0, 0), 90, w=6.0, d=6.0, floors=2, fh=3.0, lit=0.6)

# filler roofs beyond the ring (mid distance), so every angle shows a town
for i in range(46):
    a = rr(0, 2*math.pi); d = rr(34, 70)
    x, y = d*math.cos(a), d*math.sin(a) + 8
    if y < -24: continue
    if -60 < x < -20 and y > 40: continue  # keep the harbor view open to the north west
    house('far%d' % i, (x, y, 0), math.degrees(a) + 90, w=rr(5,8), d=rr(5,7), floors=R.choice((2,2,3)), fh=3.0, lit=0.45, chimney=R.random() < 0.6)

# props around the square
for c in [(-8.6,-1.0),(-8.4,6.3),(8.4,-6.5),(4.6,11.5),(-4.4,9.5),(10.4,5.6),(-9.0,-9.5),(9.2,-9.8),(3.4,7.8)]:
    crate((c[0], c[1], 0), rr(0.6,0.9), rr(0,40))
    if R.random() < 0.7: barrel((c[0]+rr(0.8,1.1), c[1]+rr(-0.5,0.5), 0))
    if R.random() < 0.5: sack((c[0]-0.6, c[1]+0.6))
for c in [(-6.0,4.0),(5.0,-5.5),(-4.6,-8.0),(4.8,-15),(-4.8,-21),(4.8,-25.0),(-9.0,12.5)]:
    lamp_post((c[0], c[1], 0))

# lantern strings: hall to the side houses, across the square, and down the street
LS = [((-6.0,10.2,7.0),(-10.6,2.5,6.5)), ((6.0,10.2,7.0),(10.3,3.5,6.2)), ((-10.4,4.2,6.4),(10.3,4.2,6.4)),
      ((-10.4,-7.6,6.0),(10.3,-7.6,6.0)), ((-5.0,-12.0,5.5),(5.0,-13.0,5.5)), ((-5.0,-18.5,5.5),(5.0,-17.5,5.5)),
      ((-5.0,-23.5,5.0),(5.0,-23.0,5.0)), ((-10.0,6.0,6.0),(-10.6,-1,6.2)), ((6.0,10.2,7.0),(13,18,7))]
for a, b in LS:
    lantern_string(a, b, sag=0.9, n=10, light=45)

# ======================= skyline =======================
def crane(c, rotz, h=34):
    with group('crane', c, rotz):
        orange = flat('crane_or', (0.55,0.16,0.05), 0.6)
        for x in (-4, 4):
            for y in (-3, 3):
                beam('leg', (x,y,0), (x*0.6,y*0.6,h), 0.7, orange)
        for z in (8, 16, 24):
            for (p,q) in (((-4,-3),(4,-3)),((-4,3),(4,3))):
                beam('x', (p[0]*(1-z/h*0.4),p[1]*(1-z/h*0.4),z), (q[0]*(1-z/h*0.4),q[1]*(1-z/h*0.4),z), 0.4, orange)
        beam('boom', (-14,0,h), (36,0,h), 1.4, orange)
        beam('boom2', (-14,0,h+4), (30,0,h+1.2), 0.5, orange)
        beam('mast', (0,0,h), (0,0,h+8), 0.8, orange)
        box('cab', (2,0,h-1.5), (3,3,2.5), M['window'])
        beam('cable', (24,0,h), (24,0,h-18), 0.1, M['iron'])
        box('box_hang', (24,0,h-19), (6,2.4,2.4), flat('cont', (0.2,0.3,0.4), 0.6))
        L = bpy.data.lights.new('crane', 'SPOT'); L.energy = 6000; L.color = (1,0.85,0.6); L.spot_size = math.radians(50)
        o = bpy.data.objects.new('crane', L); o.location = (10,0,h-1); o.rotation_euler = (0,0,0); link(o)
for c, r in (((-95,130,-2.2),20), ((-70,150,-2.2),35), ((-120,95,-2.2),10)):
    crane(c, r)
cont_cols = [(0.35,0.08,0.05),(0.08,0.2,0.35),(0.4,0.3,0.05),(0.1,0.25,0.12)]
for i in range(40):
    box('container', (rr(-130,-60), rr(110,160), -2.2+1.3+2.6*R.randint(0,2)), (6,2.4,2.5), flat('c%d'%i, cont_cols[i%4], 0.6), rot=(0,0,rr(-5,5)))
box('dock', (-95,135,-3), (90,50,2), M['stone'])
with group('ship', (-60,105,-2.2), 15):
    box('hull', (0,0,1.5), (30,7,4), flat('hull', (0.12,0.03,0.03), 0.5))
    box('bridge', (-10,0,6), (6,6,5), M['window_dim'])

def twist_tower(c, h=95, r=8):
    with group('skyline_tower', c):
        glass = flat('glass', (0.08,0.12,0.18), 0.1, 0.6, emit=(0.4,0.6,0.9), es=0.6)
        n = 24
        for i in range(n):
            z = h*i/n; s = 1 - 0.35*i/n
            box('floor', (0,0,z+h/n/2), (2*r*s, 1.6*r*s, h/n*0.92), glass, rot=(0,0,i*3.5))
        beam('spire', (0,0,h), (0,0,h+14), 0.6, M['metal'])
twist_tower((-38, 175, -2.2))
with group('heli_tower', (-12, 165, -2.2)):
    cyl('shaft', (0,0,25), 2.5, 50, M['stone'], n=16, r2=1.8)
    cyl('deck', (0,0,51), 7, 2.5, M['window_dim'], n=24)
    cyl('pad', (0,0,53), 6, 0.4, flat('pad', (0.3,0.3,0.32), 0.6), n=24)
for i in range(14):
    box('city_block', (rr(-70,10), rr(185,240), 10), (rr(8,16), rr(8,16), rr(20,55)), flat('blk%d'%i, (0.05,0.06,0.08), 0.6, emit=(1,0.75,0.4), es=rr(0.05,0.25)))

# floating purple rift rock
with group('Rift', (-4, 190, 135)):
    rock = flat('rift_rock', (0.07,0.06,0.09), 0.8, emit=(0.6,0.2,1.0), es=0.4)
    for i in range(1):
        o = sphere('rift_core', (0,0,0), (16,13,14), rock, seg=10, rings=7)
        for v in o.data.vertices: v.co *= rr(0.75,1.25)
        o.data.vertices[0].co.z = -26
    sphere('rift_glow', (0,-6,0), (7,4,9), emissive('rift_e', (0.7,0.3,1.0), 14))
    for i in range(14):
        sphere('shard', (rr(-28,28), rr(-10,10), rr(-26,22)), (rr(1,3),rr(1,3),rr(1.5,4)), rock, seg=5, rings=3)
    L = bpy.data.lights.new('rift', 'POINT'); L.energy = 6e4; L.color = (0.65,0.3,1.0); L.shadow_soft_size = 10
    o = bpy.data.objects.new('rift', L); o.location = (0,-20,0); link(o)

# snowy mountain with the observatory, the eclipse, and the Red Spire on its hill
snow = noisy('snow', (0.30,0.31,0.36), (0.55,0.57,0.62), scale=0.08, rough=0.8, bump=0.5)
mtn = cyl('mountain', (110, 290, 30), 85, 70, snow, n=14, r2=6)
for v in mtn.data.vertices: v.co.x += rr(-12,12); v.co.y += rr(-12,12)
with group('observatory', (110, 290, 65)):
    cyl('obs', (0,0,5), 7, 10, M['stone'], n=16)
    sphere('dome', (0,0,10), (7,7,6), flat('dome', (0.35,0.37,0.42), 0.3, 0.7))
with group('eclipse', (55, 340, 235)):
    cyl('moon', (0,0,0), 22, 0.5, flat('black', (0,0,0), 1.0), n=40, rot=(90,0,0))
    o = cyl('corona', (0,1,0), 26, 0.3, emissive('corona', (1.0,0.55,0.12), 6), n=40, rot=(90,0,0))
hill = cyl('spire_hill', (92, 56, 12), 36, 60, M['grass'], n=12, r2=16)
with group('RedSpire', (92, 56, 42)):
    for i in range(8):
        a = 2*math.pi*i/8
        box('keep_wall', (14*math.cos(a), 14*math.sin(a), 4), (11,2,8), M['stone'], rot=(0,0,math.degrees(a)+90))
        cyl('keep_tower', (14*math.cos(a+0.39)*1.03, 14*math.sin(a+0.39)*1.03, 5.5), 2.2, 11, M['stoney'], n=12)
    red = emissive('red_crystal', (1.0,0.08,0.12), 9)
    mesh('spire', [(0,0,52),(6,0,6),(0,6,6),(-6,0,6),(0,-6,6)], [(0,1,2),(0,2,3),(0,3,4),(0,4,1)], red)
    for i in range(7):
        a = 2*math.pi*i/7; h = rr(12,24)
        mesh('spike', [(rr(2,6)*math.cos(a), rr(2,6)*math.sin(a), h),(3*math.cos(a)+1.5,3*math.sin(a),5),(3*math.cos(a),3*math.sin(a)+1.5,5),(3*math.cos(a)-1.5,3*math.sin(a)-1.5,5)],
             [(0,1,2),(0,2,3),(0,3,1)], red)
    L = bpy.data.lights.new('spire', 'POINT'); L.energy = 1.5e5; L.color = (1.0,0.1,0.12); L.shadow_soft_size = 6
    o = bpy.data.objects.new('spire', L); o.location = (0,-12,20); link(o)
# a round castle tower behind the barracks (reference 1 and 2)
tower((30, 48), 5.5, 22)
# distant hills over the sea to the south
for i in range(6):
    c = cyl('far_hill', (rr(-500,500), rr(-900,-700), -2), rr(120,220), rr(40,90), M['slate_far'], n=10, r2=20)

def beam_mat(name):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree
    for n in list(nt.nodes): nt.nodes.remove(n)
    out = nt.nodes.new('ShaderNodeOutputMaterial'); tr = nt.nodes.new('ShaderNodeBsdfTransparent')
    em = nt.nodes.new('ShaderNodeEmission'); em.inputs[0].default_value = (0.75,0.82,1.0,1)
    tc = nt.nodes.new('ShaderNodeTexCoord'); sep = nt.nodes.new('ShaderNodeSeparateXYZ')
    nt.links.new(tc.outputs['Generated'], sep.inputs[0])
    fade = nt.nodes.new('ShaderNodeMath'); fade.operation = 'MULTIPLY'; fade.inputs[1].default_value = 0.19
    nt.links.new(sep.outputs['Z'], fade.inputs[0])
    inv = nt.nodes.new('ShaderNodeMath'); inv.operation = 'SUBTRACT'; inv.inputs[0].default_value = 0.2
    nt.links.new(fade.outputs[0], inv.inputs[1]); nt.links.new(inv.outputs[0], em.inputs[1])
    add = nt.nodes.new('ShaderNodeAddShader'); nt.links.new(tr.outputs[0], add.inputs[0]); nt.links.new(em.outputs[0], add.inputs[1])
    nt.links.new(add.outputs[0], out.inputs[0])
    return m
BEAM = beam_mat('search_beam')
def searchlight(base, yaw, tilt, length=260, r=9):
    o = cyl('beam', (0,0,0), 0.6, length, BEAM, n=16, r2=r, cap=False)
    zs = [v.co.z for v in o.data.vertices]
    o.data.transform(__import__('mathutils').Matrix.Translation((0,0,-min(zs))))
    o.location = base; o.rotation_euler = (math.radians(tilt), 0, math.radians(yaw))
    o.visible_shadow = False
    return o
# V of beams from the Red Spire keep
searchlight((92, 56, 52), 40, -26); searchlight((92, 56, 52), -30, -28)
# beams over the harbor (left view) and over the sea (back view)
searchlight((-80, 110, 0), 25, -22); searchlight((-60, 120, 0), -25, -26)
searchlight((40, -170, 0), -20, 24); searchlight((80, -150, 0), 25, 27)

# ======================= the team =======================
HUN = os.path.join(REPO, 'unity/Assets/Ranksurge/Models/Hunters')
TEAM = [('kai-e', -1.65, -0.3), ('sera', -0.55, 0.0), ('mina', 0.55, 0.0), ('doha', 1.65, -0.3)]
for key, x, y in TEAM:
    before = set(bpy.data.objects); before_a = set(bpy.data.actions)
    bpy.ops.import_scene.fbx(filepath=f'{HUN}/{key}/{key}.fbx')
    new = [o for o in bpy.data.objects if o not in before]
    new_a = [x for x in bpy.data.actions if x not in before_a]
    arm = next(o for o in new if o.type == 'ARMATURE')
    arm.name = 'hunter_' + key
    # the clips key the armature's own transform, so place a parent instead
    holder = bpy.data.objects.new('spot_' + key, None); link(holder)
    holder.location = (x, y, 0)
    holder.rotation_euler.z = math.radians(float(os.environ.get('HUNTER_ROT', '0')) + (8 if x < 0 else -8 if x > 0 else 0))
    arm.parent = holder
    ad = arm.animation_data or arm.animation_data_create()
    import re; idle = next((x for x in new_a if re.search(r'\|Idle(\.\d+)?$', x.name)), None)
    if idle:
        ad.action = idle
        try:
            if idle.slots and ad.action_slot is None: ad.action_slot = idle.slots[0]
        except Exception as e: print('slot', e)
    # textures: make sure the base colour map is on
    for o in new:
        if o.type != 'MESH': continue
        if not o.material_slots or not any(ms.material for ms in o.material_slots):
            m = bpy.data.materials.new('skin_' + key); m.use_nodes = True
            o.data.materials.clear(); o.data.materials.append(m)
        for ms in o.material_slots:
            m = ms.material
            if not m: continue
            nt = m.node_tree; b = nt.nodes.get('Principled BSDF')
            if b and not b.inputs['Base Color'].is_linked:
                t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f'{HUN}/{key}/{key}-base.jpg')
                nt.links.new(t.outputs[0], b.inputs['Base Color'])
            if b: b.inputs['Roughness'].default_value = 0.6
    print('hunter', key, ad.action.name if ad.action else None)

# rim light for the team (warm from the hall, cool from the moon)
L = bpy.data.lights.new('team_key', 'AREA'); L.energy = 900; L.color = (1.0,0.7,0.45); L.size = 3
o = bpy.data.objects.new('team_key', L); o.location = (-2.5,-4.5,5.5); o.rotation_euler = (math.radians(42),0,math.radians(-25)); sc.collection.objects.link(o)
L = bpy.data.lights.new('team_rim', 'AREA'); L.energy = 1100; L.color = (0.5,0.55,1.0); L.size = 4
o = bpy.data.objects.new('team_rim', L); o.location = (2,5,5); o.rotation_euler = (math.radians(-50),0,math.radians(160)); sc.collection.objects.link(o)

# point lights sit inside lanterns: hide the light spheres from the camera
for o in bpy.data.objects:
    if o.type == 'LIGHT' and o.data.type in ('POINT', 'SPOT', 'AREA'):
        o.visible_camera = False

# ======================= sky, moon, render =======================
w = bpy.data.worlds.new('night'); sc.world = w; w.use_nodes = True; nt = w.node_tree
for n in list(nt.nodes): nt.nodes.remove(n)
out = nt.nodes.new('ShaderNodeOutputWorld'); bg = nt.nodes.new('ShaderNodeBackground')
tc = nt.nodes.new('ShaderNodeTexCoord')
nz = nt.nodes.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value = 2.2; nz.inputs['Detail'].default_value = 8; nz.inputs['Roughness'].default_value = 0.6
nt.links.new(tc.outputs['Generated'], nz.inputs['Vector'])
ramp = nt.nodes.new('ShaderNodeValToRGB')
ramp.color_ramp.elements[0].color = (0.003,0.005,0.012,1); ramp.color_ramp.elements[0].position = 0.42
ramp.color_ramp.elements[1].color = (0.07,0.09,0.15,1); ramp.color_ramp.elements[1].position = 0.66
el = ramp.color_ramp.elements.new(0.8); el.color = (0.16,0.19,0.27,1)
nt.links.new(nz.outputs['Fac'], ramp.inputs[0])
nt.links.new(ramp.outputs[0], bg.inputs['Color']); bg.inputs['Strength'].default_value = 1.0
nt.links.new(bg.outputs[0], out.inputs[0])
moon = bpy.data.lights.new('moon', 'SUN'); moon.energy = 0.9; moon.color = (0.5,0.58,1.0); moon.angle = math.radians(2)
o = bpy.data.objects.new('moon', moon); o.rotation_euler = (math.radians(52), 0, math.radians(-165)); sc.collection.objects.link(o)

sc.render.engine = 'CYCLES'
sc.cycles.device = 'CPU'
sc.cycles.samples = 64
sc.cycles.use_denoising = True
sc.cycles.max_bounces = 4; sc.cycles.diffuse_bounces = 2; sc.cycles.glossy_bounces = 2; sc.cycles.transmission_bounces = 2
sc.cycles.light_sampling_threshold = 0.02
sc.view_settings.view_transform = 'AgX'
try: sc.view_settings.look = 'AgX - Punchy'
except Exception: pass
sc.view_settings.exposure = 0.6
sc.frame_set(12)

def cam(name, loc, target, lens=35, w=1080, h=1920):
    c = bpy.data.cameras.new(name); c.lens = lens; c.sensor_fit = 'HORIZONTAL' if w >= h else 'VERTICAL'
    c.clip_end = 3000
    o = bpy.data.objects.new(name, c); o.location = loc; sc.collection.objects.link(o)
    d = Vector(target) - Vector(loc)
    o.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    o['res'] = (w, h)
    return o
cam('cam_eye', (0, -6.3, 0.95), (0, 20, 9.5), lens=20, w=1080, h=1920)
ct = cam('cam_top', (0, 2.5, 150), (0, 2.52, 0), lens=60, w=1080, h=1920)
ct.data.type = 'ORTHO'; ct.data.ortho_scale = 62
cam('cam_right', (-3.0, 0.5, 1.7), (9.0, 10.5, 4.5), lens=24, w=1440, h=1440)
cam('cam_left', (3.0, 1.0, 1.7), (-12.0, 12.0, 3.5), lens=24, w=1440, h=1440)
cam('cam_back', (0, -2.0, 1.8), (0, -40, 0.5), lens=26, w=1440, h=1440)
# painted skyline card from Subarna's eye-level view (reference 1), seen only by cam_eye
from mathutils import Matrix
ce = sc.objects['cam_eye']; D = 500.0
half_h = D * (ce.data.sensor_height / 2) / ce.data.lens; half_w = half_h * 1080 / 1920
cw = 2 * half_w * 1.38; img = bpy.data.images.load(os.path.join(HERE, 'skyline_north.png'))
ch = cw * img.size[1] / img.size[0]
card = mesh('skyline_card', [(-cw/2,-ch/2,0),(cw/2,-ch/2,0),(cw/2,ch/2,0),(-cw/2,ch/2,0)], [(0,1,2,3)], None)
card.data.uv_layers.new(name='UV')
for i, uv in enumerate([(0,0),(1,0),(1,1),(0,1)]): card.data.uv_layers[0].data[i].uv = uv
cm = bpy.data.materials.new('skyline_card'); cm.use_nodes = True; nt = cm.node_tree
for n in list(nt.nodes): nt.nodes.remove(n)
out = nt.nodes.new('ShaderNodeOutputMaterial'); tex = nt.nodes.new('ShaderNodeTexImage'); tex.image = img
em = nt.nodes.new('ShaderNodeEmission'); em.inputs[1].default_value = 0.55
tr = nt.nodes.new('ShaderNodeBsdfTransparent'); mx = nt.nodes.new('ShaderNodeMixShader')
nt.links.new(tex.outputs['Color'], em.inputs[0]); nt.links.new(tex.outputs['Alpha'], mx.inputs[0])
nt.links.new(tr.outputs[0], mx.inputs[1]); nt.links.new(em.outputs[0], mx.inputs[2]); nt.links.new(mx.outputs[0], out.inputs[0])
card.data.materials.append(cm)
card.matrix_world = ce.matrix_basis @ Matrix.Translation((0, half_h - 0.40*2*half_h + ch/2, -D))
card.visible_shadow = False; card.visible_diffuse = False; card.visible_glossy = False
card.pass_index = 1; card['only_cam'] = 'cam_eye'
# far 3D landmarks north of the square are drawn by the card in the eye-level view
for o in bpy.data.objects:
    if o is not card and o.type in ('MESH','LIGHT') and o.matrix_world.translation.y > 75:
        o['hide_cam'] = 'cam_eye'
sc.view_layers[0].use_pass_mist = True; sc.view_layers[0].use_pass_object_index = True
sc.world.mist_settings.start = 8; sc.world.mist_settings.depth = 160; sc.world.mist_settings.falloff = 'QUADRATIC'
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(WORK, 'plaza.blend'))
print('objects', len(bpy.data.objects))
