import bpy,sys,os,json
M,out,kind=sys.argv[1:4]
for n in sys.argv[4:]:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    f=f'{M}/Hunters/{n}/{n}.fbx' if kind=='m' else f'{M}/Weapons/{n}.fbx'
    bpy.ops.import_scene.fbx(filepath=f)
    for o in list(bpy.data.objects):
        if o.type=='MESH':
            o.data.materials.clear()
            for c in list(o.data.color_attributes): o.data.color_attributes.remove(c)
            o.hide_set(False)
        elif o.type!='ARMATURE': print('EXTRA',n,o.type,o.name)
    acts={}
    for a in bpy.data.actions:
        a.name=a.name.split('|')[-1]; acts[a.name]=[int(a.frame_range[1]-a.frame_range[0]),bpy.context.scene.render.fps]
    for o in bpy.data.objects:
        if o.type=='ARMATURE': o.data.pose_position='POSE'
    bpy.ops.export_scene.gltf(filepath=f'{out}/{n}.glb',export_format='GLB',export_animations=kind=='m',export_animation_mode='ACTIONS',
        export_materials='NONE',export_vertex_color='NONE',export_yup=True,export_skins=True,export_force_sampling=True,export_optimize_animation_size=False,export_rest_position_armature=True)
    print('OK',n,json.dumps(acts),flush=True)
