# Sketchfab glb'lerini oyun için temizler: iskelet/animasyon kaldırılır (poz uygulanır), yalnız ilk UV kalır,
# yüz sayısı sınırlanır, dokular en çok 2048 px. glTFast içe aktarıcısını çökerten çoklu UV/iskelet sorunlarını giderir.
import bpy, sys
giris, cikis, hedef = sys.argv[sys.argv.index('--')+1:][:3]; hedef = int(hedef)
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=giris)
for act in list(bpy.data.actions): bpy.data.actions.remove(act)
# arka plan / gökyüzü küreleri (bazı Sketchfab sahnelerinde modelin etrafında dev küre) silinir
for o in list(bpy.data.objects):
    if o.type == 'MESH' and any(o.name.lower().startswith(k) for k in ('sphere', 'icosphere', 'sky', 'background')):
        bpy.data.objects.remove(o, do_unlink=True)
meshler = [o for o in bpy.data.objects if o.type == 'MESH']
for o in meshler:
    for m in [m for m in o.modifiers if m.type == 'ARMATURE']:
        with bpy.context.temp_override(object=o, active_object=o): bpy.ops.object.modifier_apply(modifier=m.name)
    for g in list(o.vertex_groups): o.vertex_groups.remove(g)
    uv = o.data.uv_layers
    while len(uv) > 1: uv.remove(uv[-1])
    while len(o.data.color_attributes) > 0: o.data.color_attributes.remove(o.data.color_attributes[0])
for o in list(bpy.data.objects):
    if o.type == 'ARMATURE':
        for c in o.children: 
            mw = c.matrix_world.copy(); c.parent = None; c.matrix_world = mw
        bpy.data.objects.remove(o, do_unlink=True)
toplam = sum(len(o.data.polygons) for o in meshler)
if toplam > hedef:
    oran = hedef / toplam
    for o in meshler:
        m = o.modifiers.new("azalt", "DECIMATE"); m.ratio = max(0.05, oran)
        with bpy.context.temp_override(object=o, active_object=o): bpy.ops.object.modifier_apply(modifier=m.name)
for im in bpy.data.images:
    if im.size[0] > 2048 or im.size[1] > 2048:
        s = 2048 / max(im.size); im.scale(int(im.size[0] * s), int(im.size[1] * s))
bpy.ops.export_scene.gltf(filepath=cikis, export_format=('GLTF_SEPARATE' if cikis.endswith('.gltf') else 'GLB'), export_skins=False, export_animations=False, export_image_format='AUTO', export_texcoords=True, export_normals=True)
print("TAMAM", cikis, toplam, "->", sum(len(o.data.polygons) for o in meshler))
