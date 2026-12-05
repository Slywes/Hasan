# Mixamo iskeletli glTF kaynaklı karakter FBX'i: kemik adlarından "mixamorig:" ve "_64" eklerini temizler, artık küre meşini siler, yeniden yazar.
import bpy, sys, re
f = sys.argv[sys.argv.index('--')+1]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f)
for o in list(bpy.data.objects):
    if o.type == 'MESH' and o.name.startswith('Icosphere'): bpy.data.objects.remove(o, do_unlink=True)
for o in bpy.data.objects:
    if o.type == 'ARMATURE':
        for b in o.data.bones: b.name = re.sub(r'_\d+$', '', b.name.replace('mixamorig:', ''))
        if 'GLTF_created_0_rootJoint' in o.data.bones: pass
kemikler = {b.name for o in bpy.data.objects if o.type == 'ARMATURE' for b in o.data.bones}
for o in bpy.data.objects:
    if o.type != 'ARMATURE' and o.name in kemikler: o.name = o.name + "_Nesne"      # kemikle aynı adlı meş: humanoid eşlemesi belirsiz olur
bpy.ops.export_scene.fbx(filepath=f, path_mode='COPY', embed_textures=True, add_leaf_bones=False, bake_anim=False, apply_unit_scale=True, armature_nodetype='NULL')
print("TAMAM", f)
