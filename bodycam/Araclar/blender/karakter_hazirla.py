import bpy, sys, mathutils
a = sys.argv[sys.argv.index("--")+1:]; giris, cikis, hedef_yuz = a[0], a[1], int(a[2])
bpy.ops.wm.read_factory_settings(use_empty=True)
if giris.lower().endswith(".fbx"): bpy.ops.import_scene.fbx(filepath=giris)
else: bpy.ops.import_scene.gltf(filepath=giris)
for act in list(bpy.data.actions): bpy.data.actions.remove(act)
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE']
mesh = [o for o in bpy.data.objects if o.type == 'MESH']
for o in bpy.data.objects:
    if o.animation_data: o.animation_data.action = None
# dinlenme pozunda boy
bpy.context.view_layer.update()
mn = mathutils.Vector((1e9,)*3); mx = -mn
for o in mesh:
    for c in o.bound_box:
        w = o.matrix_world @ mathutils.Vector(c); mn = mathutils.Vector(map(min, mn, w)); mx = mathutils.Vector(map(max, mx, w))
boy = mx.z - mn.z; olcek = 1.80 / boy
kok = [o for o in bpy.data.objects if o.parent is None]
for o in kok: o.scale = o.scale * olcek; o.location = o.location * olcek
bpy.context.view_layer.update()
toplam = sum(len(o.data.polygons) for o in mesh)
if toplam > hedef_yuz:
    oran = hedef_yuz / toplam
    for o in mesh:
        m = o.modifiers.new("azalt", "DECIMATE"); m.ratio = oran
        bpy.context.view_layer.objects.active = o
        with bpy.context.temp_override(object=o, active_object=o): bpy.ops.object.modifier_apply(modifier=m.name)
print("KARAKTER", giris.split('/')[-1], "boy", round(boy, 2), "olcek", round(olcek, 4), "yuz", toplam, "→", sum(len(o.data.polygons) for o in mesh), "kemik", [len(x.data.bones) for x in arm])
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=cikis, use_selection=False, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', add_leaf_bones=False,
                         bake_anim=False, path_mode='COPY', embed_textures=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE')
