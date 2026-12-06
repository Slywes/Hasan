# glTF animasyon paketini Unity humanoid için FBX'e çevirir: kemik adlarındaki "mixamorig:" öneki ve "_64" gibi ekler temizlenir,
# meş silinir (yalnız iskelet + bütün animasyonlar), ölçek metre.
import bpy, sys, re
a = sys.argv[sys.argv.index('--')+1:]; giris, cikis, onek = a[0], a[1], a[2]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=giris)
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
for b in arm.data.bones:
    b.name = re.sub(r'_\d+$', '', b.name.replace('mixamorig:', ''))
# eylem adları: fcurve yolları kemik adına bağlı; yeniden adlandırma Blender'da yolları da günceller
for o in list(bpy.data.objects):
    if o.type == 'MESH': bpy.data.objects.remove(o, do_unlink=True)
for act in bpy.data.actions:
    act.name = onek + re.sub(r'[^A-Za-z0-9]+', '_', act.name).strip('_')
    act.use_fake_user = True
arm.animation_data_create()
# her eylemi NLA izine koy (FBX dışa aktarımı hepsini ayrı klip yapar)
for act in bpy.data.actions:
    tr = arm.animation_data.nla_tracks.new(); tr.name = act.name
    st = tr.strips.new(act.name, int(act.frame_range[0]), act); tr.mute = True
arm.animation_data.action = None
bpy.ops.export_scene.fbx(filepath=cikis, use_selection=False, object_types={'ARMATURE', 'EMPTY'}, add_leaf_bones=False,
    bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
    apply_unit_scale=True, armature_nodetype='NULL')
print("TAMAM", cikis, [x.name for x in bpy.data.actions])
