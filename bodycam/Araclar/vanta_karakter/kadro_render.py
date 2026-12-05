# VANTA kadrosu: kadro/*.blend karakterlerini yan yana dizer → tam boy kadro fotoğrafı + her karakterin yakın plan yüzü (Cycles).
# blender -b --factory-startup -P kadro_render.py -- <cikti_klasoru> [ornek=96]
import bpy, math, os, sys
from mathutils import Vector
A = sys.argv[sys.argv.index("--") + 1:]; OUT = A[0]; ORNEK = int(A[1]) if len(A) > 1 else 96
KD = "/home/user/Hasan/bodycam/Assets/Fab/Vanta/karakter/kadro/"
SIRA = os.environ["SADECE"].split(",") if os.environ.get("SADECE") else ["voss", "kenan", "nadia", "marcus", "dusty", "selin", "tomasz", "leo", "mara", "ozan"]
AD = {"voss": "Julian Voss", "kenan": "Kenan Ateş", "nadia": "Nadia Brooks", "marcus": "Marcus Reyes", "dusty": "Deniz 'Dusty' Aksoy", "selin": "Selin Arıkan",
      "tomasz": "Tomasz Nowak", "leo": "Leo Castillo", "mara": "Mara Lindqvist", "ozan": "Ozan 'Kül' Tekin"}
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
ARA = 0.95; bilgi = {}
for i, ad in enumerate(SIRA):
    with bpy.data.libraries.load(KD + ad + ".blend", link=False) as (src, dst): dst.objects = list(src.objects)
    objs = [o for o in dst.objects if o is not None and o.type in ("MESH", "ARMATURE", "EMPTY")]
    for o in objs: sc.collection.objects.link(o)
    bpy.context.view_layer.update()
    vis = [o for o in objs if o.type == "MESH" and not o.hide_render]
    dg = bpy.context.evaluated_depsgraph_get(); pts = []
    for o in vis:
        e = o.evaluated_get(dg); me = e.to_mesh(); pts += [o.matrix_world @ me.vertices[j].co for j in range(0, len(me.vertices), 7)]; e.to_mesh_clear()
    zmax = max(p.z for p in pts); ust = [p for p in pts if p.z > zmax - 0.14]
    cx = sum(p.x for p in ust) / len(ust); cy = sum(p.y for p in ust) / len(ust)
    hedef_x = (i - (len(SIRA) - 1) / 2) * ARA
    for o in [o for o in objs if o.parent is None]: o.location += Vector((hedef_x - cx, -cy, 0))
    bilgi[ad] = Vector((hedef_x, 0, zmax))
    print("@@YUKLENDI", ad, round(zmax, 3))
# iskelet testi: kollar aşağı (T-poz → doğal duruş), kafa ve gövde hafif dönük — kafa gövdeyle dönmeli
if os.environ.get("POZ"):
    from mathutils import Matrix
    def dondur(arm, adlar, eksen, aci):
        b = next((arm.pose.bones[n] for n in adlar if n in arm.pose.bones), None)
        if not b: return False
        R = Matrix.Rotation(math.radians(aci), 3, eksen)
        rest = b.bone.matrix_local.to_3x3(); b.rotation_mode = "QUATERNION"
        b.rotation_quaternion = (rest.inverted() @ (arm.matrix_world.to_3x3().inverted() @ R @ arm.matrix_world.to_3x3()) @ rest).to_quaternion() @ b.rotation_quaternion
        return True
    import re
    def kol_kemigi(arm, taraf):   # taraf: "l"/"r" — ayrı kelime eşleşmesi (Bip01 L UpperArm, mixamorig:LeftArm, Character3_LeftArm_014)
        uzun = "left" if taraf == "l" else "right"
        for b in arm.pose.bones:
            n = b.name.lower(); kel = re.split(r"[^a-z0-9]+", n)
            if "fore" in n or "twist" in n or "hand" in n: continue
            if (uzun + "arm") in n.replace(" ", "").replace("_", "") or (taraf in kel and ("upperarm" in kel or "arm" in kel)): return b
    def kol_indir(arm, b, isaret):
        """kolu yönü ne olursa olsun doğal duruşa (aşağı, ~16° dışa) çevirir; birkaç adımda yaklaşır (eksen düzeninden bağımsız)"""
        if not b: return False
        t = Vector((isaret * 0.28, 0.03, -0.96)).normalized(); b.rotation_mode = "QUATERNION"
        for _ in range(4):
            bpy.context.view_layer.update()
            mw3 = arm.matrix_world.to_3x3().normalized(); uc = b.children[0].head if b.children else b.tail; d = (mw3 @ (uc - b.head)).normalized()   # FBX/glTF kemik ucu kol yönünü göstermeyebilir → alt kemiğin başı
            if d.dot(t) > 0.999: break
            Rarm = mw3.inverted() @ d.rotation_difference(t).to_matrix() @ mw3; cur = b.matrix.to_3x3().normalized()
            b.rotation_quaternion = (b.rotation_quaternion.to_matrix() @ (cur.inverted() @ Rarm @ cur)).to_quaternion()
        return d.dot(t)
    for arm in [o for o in sc.objects if o.type == "ARMATURE"]:
        sol = kol_indir(arm, kol_kemigi(arm, "l"), 1); sag = kol_indir(arm, kol_kemigi(arm, "r"), -1)
        dondur(arm, ("mixamorig:Spine1", "Bip01 Spine1"), "Z", 12); dondur(arm, ("mixamorig:Head", "Bip01 Head"), "Z", 28)
        print("@@POZ", arm.name, round(sol, 3) if sol else sol, round(sag, 3) if sag else sag)
    bpy.context.view_layer.update()
# ışık: geniş stüdyo
w = bpy.data.worlds.new("D"); sc.world = w; w.node_tree.nodes["Background"].inputs[0].default_value = (0.01, 0.011, 0.013, 1)
def alan(ad, konum, hedef, guc, renk, boy_):
    l = bpy.data.lights.new(ad, "AREA"); l.energy = guc; l.color = renk; l.size = boy_
    o = bpy.data.objects.new(ad, l); sc.collection.objects.link(o); o.location = konum; o.rotation_euler = (Vector(hedef) - Vector(konum)).to_track_quat("-Z", "Y").to_euler(); return o
alan("Ana", (-4, -6, 4.5), (0, 0, 1.2), 2600, (1.0, 0.88, 0.76), 5)
alan("Dolgu", (5, -6, 2), (0, 0, 1.2), 600, (0.75, 0.85, 1.0), 6)
alan("Kontur", (0, 4, 4), (0, 0, 1.5), 1800, (0.7, 0.82, 1.0), 6)
bpy.ops.mesh.primitive_plane_add(size=40, location=(0, 0, 0)); zem = bpy.context.object
zm = bpy.data.materials.new("Zemin"); zp = zm.node_tree.nodes["Principled BSDF"]; zp.inputs["Base Color"].default_value = (0.025, 0.027, 0.03, 1); zp.inputs["Roughness"].default_value = 0.55; zem.data.materials.append(zm)
bpy.ops.mesh.primitive_plane_add(size=40, location=(0, 3.5, 5), rotation=(math.radians(90), 0, 0)); bpy.context.object.data.materials.append(zm)
cd = bpy.data.cameras.new("K"); co = bpy.data.objects.new("K", cd); sc.collection.objects.link(co); sc.camera = co
sc.render.engine = "CYCLES"; sc.cycles.samples = ORNEK; sc.cycles.use_denoising = True; sc.cycles.device = "CPU"
sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"
os.makedirs(OUT, exist_ok=True)
# kadro
if not os.environ.get("SADECE") or os.environ.get("KADRO"):
  co.location = (0, -11.5, 1.15); co.rotation_euler = (math.radians(88), 0, 0); cd.lens = 42; cd.dof.use_dof = False
  sc.render.resolution_x = 1920; sc.render.resolution_y = 820; sc.render.filepath = OUT + "/kadro.png"; bpy.ops.render.render(write_still=True); print("@@BITTI kadro")
# yüzler
sc.render.resolution_x = 520; sc.render.resolution_y = 650; cd.lens = 85; cd.dof.use_dof = True; cd.dof.aperture_fstop = 4
l = alan("YuzAna", (0, 0, 0), (0, 0, 0), 38, (1.0, 0.86, 0.72), 0.8); l2 = alan("YuzDolgu", (0, 0, 0), (0, 0, 0), 7, (0.75, 0.85, 1.0), 1.0)
for ad in SIRA:
    yz = bilgi[ad] + Vector((0, -0.06, -0.12))
    co.location = yz + Vector((-0.25, -0.85, 0.02)); co.rotation_euler = (yz - co.location).to_track_quat("-Z", "Y").to_euler(); cd.dof.focus_distance = (co.location - yz).length - 0.05
    for lo, ofs in ((l, Vector((-0.8, -0.8, 0.5))), (l2, Vector((0.9, -0.9, 0.0)))):
        lo.location = yz + ofs; lo.rotation_euler = (yz - lo.location).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = f"{OUT}/yuz_{ad}.png"; bpy.ops.render.render(write_still=True); print("@@BITTI", ad)
