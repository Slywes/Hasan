# Deniz "Dusty" Aksoy: Joe'nun kafası (Joe | Realistic Human 3D Model, Arjun P Krishna, CC-BY-4.0) — YÜZE DOKUNULMAZ —
# + VANTA operatör kıyafeti (SWAT Operator gövdesi, VANTA_gece dokuları; kask/maske/kafa silinir, boyunluk kalır).
# blender -b --factory-startup -P dusty_kiyafet.py -- <cikti_onek> [ornek=96] [genislik=900]
import bpy, bmesh, math, os, sys
from mathutils import Vector
A = sys.argv[sys.argv.index("--") + 1:]
CIKTI = A[0]; ORNEK = int(A[1]) if len(A) > 1 else 96; GEN = int(A[2]) if len(A) > 2 else 900
KOK = "/home/user/Hasan/bodycam/"; S = KOK + "Assets/Fab/SWATOperator/Karakter/"; DESEN = os.environ.get("DESEN", "VANTA_gece")
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene

# --- Joe: yalnız kafa parçaları (yüz, saç, göz, ağız) olduğu gibi
bpy.ops.import_scene.gltf(filepath=KOK + "Assets/Fab/Vanta/karakter/joe/scene.gltf")
KAFA = ("Face", "Hair", "Eyes", "Mouth")
for o in list(sc.objects):   # silmek yerine gizle (ebeveyn dönüşümleri bozulmasın)
    if o.type == "MESH" and not o.name.startswith(KAFA): o.hide_render = True; o.hide_viewport = True
bpy.context.view_layer.update()
def koseler(on):
    o = next(x for x in sc.objects if x.type == "MESH" and x.name.startswith(on)); return [o.matrix_world @ v.co for v in o.data.vertices]
fv = koseler("Face"); hv = koseler("Hair"); gv = koseler("Eyes")
kafa_ust = max(max(p.z for p in fv), max(p.z for p in hv)); kafa_x = sum(p.x for p in gv) / len(gv)
goz_z = sum(p.z for p in gv) / len(gv); on_y = min(p.y for p in fv); arka_y = max(p.y for p in fv if p.z > goz_z)
kafa_y = (on_y + arka_y) / 2; boyun_alt = min(p.z for p in fv)
print("@@KAFA ust", kafa_ust, "goz", goz_z, "x", kafa_x, "y", kafa_y, "boyun_alt", boyun_alt)

# --- SWAT Operator gövdesi
once = set(sc.objects)
bpy.ops.import_scene.fbx(filepath=S + "SWAT_Operator.fbx", use_anim=False)
yeni = [o for o in sc.objects if o not in once]; arm = next(o for o in yeni if o.type == "ARMATURE"); gov = next(o for o in yeni if o.type == "MESH")
bpy.context.view_layer.update()
def kemik(ad): return arm.matrix_world @ arm.data.bones[ad].head_local
bas_ust, bas = kemik("mixamorig:HeadTop_End"), kemik("mixamorig:Head")
s = (goz_z - 0.075 * 1.0) / bas.z        # Head kemiği (kafatası tabanı) göz hizasının ~7,5 cm altında
arm.scale = arm.scale * s; bpy.context.view_layer.update()
bas = kemik("mixamorig:Head"); boyun = kemik("mixamorig:Neck")
arm.location.x += kafa_x - bas.x; arm.location.y += (kafa_y + 0.005) - bas.y; bpy.context.view_layer.update()
bas = kemik("mixamorig:Head"); boyun = kemik("mixamorig:Neck")
print("@@OLCEK", s, "bas", bas, "boyun", boyun, "kafa_ust", kafa_ust)
# kafa / kask / kirpik / maskenin üst kısmı silinir (çene hizasının biraz altı) → boyunluk kalır
kes_z = boyun.z + (bas.z - boyun.z) * 0.55
mw = gov.matrix_world
bm = bmesh.new(); bm.from_mesh(gov.data); bm.faces.ensure_lookup_table()
sil_mat = {i for i, sl in enumerate(gov.material_slots) if sl.material and sl.material.name in ("HeadGear", "Eyelashes")}
sil = [f for f in bm.faces if f.material_index in sil_mat or (mw @ f.calc_center_median()).z > kes_z and abs((mw @ f.calc_center_median()).x - kafa_x) < 0.16]
bmesh.ops.delete(bm, geom=sil, context="FACES"); bm.to_mesh(gov.data); bm.free()
# VANTA desen dokuları
def doku(yol, renk=True):
    if not os.path.exists(yol): return None
    im = bpy.data.images.load(yol, check_existing=True)
    if not renk: im.colorspace_settings.name = "Non-Color"
    return im
for sl in gov.material_slots:
    m = bpy.data.materials.new("VANTA_Govde"); sl.material = m; nt = m.node_tree; p = nt.nodes["Principled BSDF"]; L = nt.links
    d = S + f"Dokular/{DESEN}/Body_"
    b = doku(d + "BaseColor.png")
    if b: t = nt.nodes.new("ShaderNodeTexImage"); t.image = b; L.new(t.outputs[0], p.inputs["Base Color"])
    nm_ = doku(d + "Normal.png", False)
    if nm_: t = nt.nodes.new("ShaderNodeTexImage"); t.image = nm_; nmn = nt.nodes.new("ShaderNodeNormalMap"); L.new(t.outputs[0], nmn.inputs["Color"]); L.new(nmn.outputs[0], p.inputs["Normal"])
    p.inputs["Metallic"].default_value = 0.0; p.inputs["Roughness"].default_value = 0.82; p.inputs["Sheen Weight"].default_value = 0.0   # mat kumaş (maske alfası 1 → ayna gibi parlıyordu)
# kol arması ve VANTA yamaları SWAT dokusunda (VANTA_gece) zaten var
print("@@MALZ", [(sl.material.name, sl.material.node_tree.nodes["Principled BSDF"].inputs["Base Color"].is_linked) for sl in gov.material_slots], "polimat", set(pp.material_index for pp in gov.data.polygons), "nesne mat", [m.name for m in gov.data.materials])
# Joe'nun cildi: hafif SSS (yüz dokusu değişmez)
for m in bpy.data.materials:
    if m.name.startswith(("Face",)) and m.use_nodes:
        p = next(x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED"); p.inputs["Subsurface Weight"].default_value = 0.15; p.inputs["Subsurface Radius"].default_value = (1.0, 0.35, 0.18); p.inputs["Subsurface Scale"].default_value = 0.006

# --- ışık + iki kamera (yakın portre, tam boy)
w = bpy.data.worlds.new("D"); sc.world = w; w.node_tree.nodes["Background"].inputs[0].default_value = (0.012, 0.013, 0.016, 1)
yz = Vector((kafa_x, on_y + 0.02, goz_z - 0.02))
def alan(ad, konum, hedef, guc, renk, boy_):
    l = bpy.data.lights.new(ad, "AREA"); l.energy = guc; l.color = renk; l.size = boy_; l.shape = "DISK"
    o = bpy.data.objects.new(ad, l); sc.collection.objects.link(o); o.location = konum; o.rotation_euler = (Vector(hedef) - Vector(konum)).to_track_quat("-Z", "Y").to_euler()
alan("Ana", yz + Vector((-1.2, -1.3, 0.6)), yz + Vector((0, 0, -0.4)), 70, (1.0, 0.86, 0.72), 1.4)
alan("Dolgu", yz + Vector((1.5, -1.4, -0.3)), yz + Vector((0, 0, -0.5)), 9, (0.75, 0.85, 1.0), 2.0)
alan("Kontur", yz + Vector((1.0, 1.3, 0.6)), yz + Vector((0, 0, -0.4)), 60, (0.7, 0.82, 1.0), 0.8)
alan("Ust", yz + Vector((-0.5, 0.9, 1.0)), yz, 22, (1.0, 0.9, 0.8), 0.6)
bpy.ops.mesh.primitive_plane_add(size=12, location=(0, 0, 0)); zem = bpy.context.object
zm = bpy.data.materials.new("Zemin"); zm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.03, 0.032, 0.036, 1); zm.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.6; zem.data.materials.append(zm)
bpy.ops.mesh.primitive_plane_add(size=12, location=(0, 2.5, 3), rotation=(math.radians(90), 0, 0)); pb = bpy.context.object; pb.data.materials.append(zm)
cd = bpy.data.cameras.new("K"); co = bpy.data.objects.new("K", cd); sc.collection.objects.link(co); sc.camera = co
sc.render.engine = "CYCLES"; sc.cycles.samples = ORNEK; sc.cycles.use_denoising = True; sc.cycles.denoiser = "OPENIMAGEDENOISE"; sc.cycles.device = "CPU"
sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"
def cek(ad, hedef, aci, uz, lens, w_, h_, fstop):
    a = math.radians(aci); co.location = hedef + Vector((-math.sin(a) * uz, -math.cos(a) * uz, 0.02))
    co.rotation_euler = (hedef - co.location).to_track_quat("-Z", "Y").to_euler(); cd.lens = lens; cd.dof.use_dof = True; cd.dof.aperture_fstop = fstop; cd.dof.focus_distance = (co.location - hedef).length
    sc.render.resolution_x = w_; sc.render.resolution_y = h_; sc.render.filepath = f"{CIKTI}_{ad}.png"; bpy.ops.render.render(write_still=True); print("@@BITTI", sc.render.filepath)
cek("portre", yz + Vector((0, 0, -0.06)), 25, 0.95, 85, GEN, int(GEN * 1.25), 4.0)
cek("boy", Vector((kafa_x, kafa_y, 0.95)), 20, 4.6, 50, GEN, int(GEN * 1.5), 8.0)
