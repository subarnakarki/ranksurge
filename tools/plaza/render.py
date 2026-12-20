import bpy, sys, os
HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..'))
WORK = os.environ.get('PLAZA_WORK', os.path.join(HERE, 'work'))  # plaza.blend and renders, not committed
os.makedirs(WORK, exist_ok=True)
argv = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
bpy.ops.wm.open_mainfile(filepath=os.path.join(WORK, 'plaza.blend'))
sc = bpy.context.scene
cams = argv[0].split(',') if argv else ['cam_eye']
scale = float(argv[1]) if len(argv) > 1 else 0.5
samples = int(argv[2]) if len(argv) > 2 else 16
outdir = argv[3] if len(argv) > 3 else os.path.join(WORK, 'out')
paint = os.environ.get('PAINT', '1') == '1'
os.makedirs(outdir, exist_ok=True)
sc.cycles.samples = samples
sc.render.threads_mode = 'FIXED'; sc.render.threads = 4


def I(n, k): return next(x for x in n.inputs if x.identifier == k)
def O(n, k): return next(x for x in n.outputs if x.identifier == k)


def comp(px, fog_amt=0.55, aerial=False):
    """Dark painterly finish: blue mist in depth, bloom on lights, Kuwahara brush
    strokes, teal shadows / warm highlights, and a vignette."""
    ng = bpy.data.node_groups.new('paint', 'CompositorNodeTree')
    ng.interface.new_socket('Image', in_out='OUTPUT', socket_type='NodeSocketColor')
    N = ng.nodes.new; L = ng.links.new
    rl = N('CompositorNodeRLayers'); out = N('NodeGroupOutput')
    idm = N('CompositorNodeIDMask'); idm.inputs['Index'].default_value = 1
    L(rl.outputs['Object Index'], idm.inputs['ID value'])
    inv = N('ShaderNodeMath'); inv.operation = 'SUBTRACT'; inv.inputs[0].default_value = 1.0
    L(idm.outputs[0], inv.inputs[1])
    mf = N('ShaderNodeMath'); mf.operation = 'MULTIPLY'; mf.inputs[1].default_value = fog_amt
    L(rl.outputs['Mist'], mf.inputs[0])
    fac = N('ShaderNodeMath'); fac.operation = 'MULTIPLY'
    L(mf.outputs[0], fac.inputs[0]); L(inv.outputs[0], fac.inputs[1])
    fog = N('ShaderNodeMix'); fog.data_type = 'RGBA'; fog.blend_type = 'SCREEN'
    L(fac.outputs[0], I(fog, 'Factor_Float')); L(rl.outputs['Image'], I(fog, 'A_Color'))
    I(fog, 'B_Color').default_value = (0.05, 0.065, 0.12, 1)
    gl = N('CompositorNodeGlare'); gl.inputs['Type'].default_value = 'Bloom'
    gl.inputs['Quality'].default_value = 'High'
    gl.inputs['Threshold'].default_value = 0.45; gl.inputs['Strength'].default_value = 0.7
    gl.inputs['Size'].default_value = 0.75
    L(O(fog, 'Result_Color'), gl.inputs['Image'])
    kw = N('CompositorNodeKuwahara'); kw.inputs['Type'].default_value = 'Anisotropic'
    kw.inputs['Size'].default_value = max(2.0, 5.0 * px)
    kw.inputs['Uniformity'].default_value = 4; kw.inputs['Sharpness'].default_value = 0.6
    kw.inputs['Eccentricity'].default_value = 1.0; kw.inputs['High Precision'].default_value = True
    L(gl.outputs['Image'], kw.inputs['Image'])
    cb = N('CompositorNodeColorBalance'); cb.inputs['Type'].default_value = 'Lift/Gamma/Gain'
    cb.inputs['Color Lift'].default_value = (1.0, 1.0, 1.0, 1) if aerial else (0.97, 1.0, 1.06, 1)
    cb.inputs['Color Gamma'].default_value = (1.0, 0.98, 1.02, 1)
    cb.inputs['Color Gain'].default_value = (1.04, 1.0, 0.94, 1) if aerial else (1.08, 1.0, 0.9, 1)
    L(kw.outputs[0], cb.inputs['Image'])
    hs = N('CompositorNodeHueSat'); L(cb.outputs[0], hs.inputs['Image'])
    hs.inputs['Saturation'].default_value = 0.9 if aerial else 1.2
    hs.inputs['Value'].default_value = 0.95
    em = N('CompositorNodeEllipseMask'); em.inputs['Size'].default_value = (0.95, 0.92)
    bl = N('CompositorNodeBlur'); bl.inputs['Size'].default_value = (int(260*px), int(260*px))
    L(em.outputs['Mask'], bl.inputs['Image'])
    vf = N('ShaderNodeMapRange'); vf.inputs['To Min'].default_value = 0.45; vf.inputs['To Max'].default_value = 1.0
    L(bl.outputs['Image'], vf.inputs['Value'])
    vm = N('ShaderNodeMix'); vm.data_type = 'RGBA'; vm.blend_type = 'MULTIPLY'
    I(vm, 'Factor_Float').default_value = 1.0
    L(hs.outputs['Image'], I(vm, 'A_Color')); L(vf.outputs['Result'], I(vm, 'B_Color'))
    L(O(vm, 'Result_Color'), out.inputs['Image'])
    sc.compositing_node_group = ng
    sc.render.use_compositing = True; sc.render.compositor_device = 'CPU'; sc.render.compositor_precision = 'FULL'


base = sc.view_settings.exposure
for c in cams:
    o = bpy.data.objects[c]; sc.camera = o
    for ob in bpy.data.objects:
        only = ob.get('only_cam'); hide = ob.get('hide_cam')
        if only is not None or hide is not None:
            ob.hide_render = (only is not None and only != c) or (hide == c)
    w, h = o['res']
    sc.render.resolution_x = int(w*scale); sc.render.resolution_y = int(h*scale); sc.render.resolution_percentage = 100
    sc.view_settings.exposure = base + (1.0 if c == 'cam_top' else 0.0)
    if paint:
        if sc.compositing_node_group: bpy.data.node_groups.remove(sc.compositing_node_group)
        comp(sc.render.resolution_x / 1080, 0.0 if c == 'cam_top' else 0.55, c == 'cam_top')
    sc.render.filepath = f'{outdir}/{c}.png'
    bpy.ops.render.render(write_still=True)
    print('rendered', c)
