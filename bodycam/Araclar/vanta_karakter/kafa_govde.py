# VANTA kadro: bir karakterin KAFASINI (yüze dokunulmadan) başka bir GÖVDEYE oturtur ve .blend kaydeder.
#  · gövde "swat": SWAT Operator (VANTA_gece) — kafa/kask silinir, boyunluk kalır (ECHO timi)
#  · gövde <gltf yolu>: o modelin kafası silinir (ör. takım elbiseli gövde)
#  · gövde "yok": karakter kendi kıyafetiyle olduğu gibi
# blender -b --factory-startup -P kafa_govde.py -- <kafa_model.gltf> <govde> <cikti.blend>
import bpy, bmesh, os, sys
from mathutils import Vector
A = sys.argv[sys.argv.index("--") + 1:]
KAFA, GOVDE, CIKTI = A[0], A[1], A[2]; HEDEF_BOY = float(A[3]) if len(A) > 3 else None   # karakterin gerçek boyu (m)
KOK = "/home/user/Hasan/bodycam/"; S = KOK + "Assets/Fab/SWATOperator/Karakter/"
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene

def ice_al(yol):
    once = set(sc.objects)
    if yol.lower().endswith(".fbx"): bpy.ops.import_scene.fbx(filepath=yol, use_anim=False)
    else: bpy.ops.import_scene.gltf(filepath=yol)
    bpy.context.view_layer.update(); return [o for o in sc.objects if o not in once]
def koseler(objs):
    dg = bpy.context.evaluated_depsgraph_get(); out = []
    for o in objs:
        if o.type != "MESH" or o.hide_render: continue
        e = o.evaluated_get(dg); me = e.to_mesh(); out += [o.matrix_world @ v.co for v in me.vertices]; e.to_mesh_clear()
    return out
def olcekle(objs, s, pivot=Vector((0, 0, 0))):
    for o in [o for o in objs if o.parent is None]: o.scale = o.scale * s; o.location = pivot + (o.location - pivot) * s
    bpy.context.view_layer.update()
def tasi(objs, d):
    for o in [o for o in objs if o.parent is None]: o.location = o.location + d
    bpy.context.view_layer.update()
def sil_yuzler(o, kosul):
    """kosul(dünya_merkez) True olan yüzleri siler (değiştiriciler uygulanmadan, taban ağda)."""
    if o.type != "MESH": return
    mw = o.matrix_world; bm = bmesh.new(); bm.from_mesh(o.data)
    sil = [f for f in bm.faces if kosul(mw @ f.calc_center_median())]
    bmesh.ops.delete(bm, geom=sil, context="FACES"); bm.to_mesh(o.data); bm.free()

# ---- kafa modeli: boyu ~ gerçek (tam boy ise 1,6–2,0 m), kafa tepesi ve merkezi
K = ice_al(KAFA); kv = koseler(K); zmin = min(p.z for p in kv); zmax = max(p.z for p in kv); boy = zmax - zmin
derin = max(p.y for p in kv) - min(p.y for p in kv)
bust = boy / max(derin, 1e-6) < 2.2
if not bust and (HEDEF_BOY or not (1.45 < boy < 2.1)): olcekle(K, (HEDEF_BOY or 1.78) / boy); kv = koseler(K); zmin = min(p.z for p in kv); zmax = max(p.z for p in kv); boy = zmax - zmin
tasi(K, Vector((0, 0, -zmin)) if not bust else Vector()); kv = koseler(K); zmax = max(p.z for p in kv)
ust = [p for p in kv if p.z > zmax - 0.14]; kx = sum(p.x for p in ust) / len(ust); ky = sum(p.y for p in ust) / len(ust)
kafa_gen = max(p.x for p in ust) - min(p.x for p in ust)
print("@@KAFA boy", round(boy, 3), "bust", bust, "ust", round(zmax, 3), "gen", round(kafa_gen, 3))

if GOVDE == "yok":
    pass
elif GOVDE == "swat":
    G = ice_al(S + "SWAT_Operator.fbx"); arm = next(o for o in G if o.type == "ARMATURE"); gov = next(o for o in G if o.type == "MESH")
    def kemik(ad): return arm.matrix_world @ arm.data.bones[ad].head_local
    if bust:   # büst: SWAT standart boyda, kafa ona uydurulur
        olcek_k = 0.155 / kafa_gen; olcekle(K, olcek_k); kv = koseler(K); zmax = max(p.z for p in kv)
    ust_s = kemik("mixamorig:HeadTop_End").z
    s = (zmax - 0.012) / ust_s if not bust else 1.0
    arm.scale = arm.scale * s; bpy.context.view_layer.update()
    if bust:   # kafayı SWAT kafasının yerine taşı
        hz = kemik("mixamorig:HeadTop_End").z; tasi(K, Vector((0, 0, hz + 0.012 - zmax))); kv = koseler(K); zmax = max(p.z for p in kv)
        ust = [p for p in kv if p.z > zmax - 0.14]; kx = sum(p.x for p in ust) / len(ust); ky = sum(p.y for p in ust) / len(ust)
    bas = kemik("mixamorig:Head"); arm.location.x += kx - bas.x; arm.location.y += (ky + 0.004) - bas.y; bpy.context.view_layer.update()
    bas = kemik("mixamorig:Head"); boyun = kemik("mixamorig:Neck")
    kes_g = boyun.z + (bas.z - boyun.z) * 0.55        # SWAT: bunun üstü (kafa, kask) silinir
    kes_k = boyun.z - 0.025                            # karakter: bunun altı (gövde) silinir; boyun yakanın içine girer
    sil_mat = {i for i, sl in enumerate(gov.material_slots) if sl.material and sl.material.name in ("HeadGear", "Eyelashes")}
    mw = gov.matrix_world; bm = bmesh.new(); bm.from_mesh(gov.data)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index in sil_mat or ((mw @ f.calc_center_median()).z > kes_g and abs((mw @ f.calc_center_median()).x - kx) < 0.16)], context="FACES"); bm.to_mesh(gov.data); bm.free()
    for o in K: sil_yuzler(o, lambda c: c.z < kes_k)
    d = S + "Dokular/VANTA_gece/Body_"
    for sl in gov.material_slots:
        m = bpy.data.materials.new("VANTA_Govde"); sl.material = m; nt = m.node_tree; p = nt.nodes["Principled BSDF"]; L = nt.links
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(d + "BaseColor.png", check_existing=True); L.new(t.outputs[0], p.inputs["Base Color"])
        t2 = nt.nodes.new("ShaderNodeTexImage"); t2.image = bpy.data.images.load(d + "Normal.png", check_existing=True); t2.image.colorspace_settings.name = "Non-Color"
        nm = nt.nodes.new("ShaderNodeNormalMap"); L.new(t2.outputs[0], nm.inputs["Color"]); L.new(nm.outputs[0], p.inputs["Normal"])
        p.inputs["Metallic"].default_value = 0.0; p.inputs["Roughness"].default_value = 0.82
    print("@@SWAT olcek", round(s, 3), "kes", round(kes_g, 3), round(kes_k, 3))
elif GOVDE.startswith("rb:"):   # Rocketbox iskeletli gövde (Bip01, Unity'de animasyon seti hazır): onun kafası silinir
    AV = GOVDE[3:]; RB = KOK + f"Assets/Fab/Rocketbox/{AV}/"
    G = ice_al(RB + f"{AV}_facial.fbx"); arm = next(o for o in G if o.type == "ARMATURE"); govm = [o for o in G if o.type == "MESH"]
    tx = RB + "Textures/"
    for o in govm:   # dokular (FBX .tga arar; PNG'ler klasörde)
        for sl in o.material_slots:
            m = sl.material
            if not m: continue
            n_ = m.name.lower(); an = "head" if "head" in n_ else ("opacity" if ("opac" in n_ or "lash" in n_) else "body")
            dos = [f for f in os.listdir(tx) if f.lower().endswith(f"{an}_color.png")] if os.path.isdir(tx) else []
            p = next((x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED"), None)
            if p and dos:
                for l in list(p.inputs["Base Color"].links): m.node_tree.links.remove(l)
                t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(tx + dos[0], check_existing=True); m.node_tree.links.new(t.outputs[0], p.inputs["Base Color"])
            if p: p.inputs["Roughness"].default_value = 0.7
    gv = koseler(govm); gz0 = min(p.z for p in gv); gz1 = max(p.z for p in gv)
    arm.scale = arm.scale * ((HEDEF_BOY or 1.78) / (gz1 - gz0)); bpy.context.view_layer.update()
    gv = koseler(govm); gz0 = min(p.z for p in gv); arm.location.z -= gz0; bpy.context.view_layer.update()
    bas = arm.matrix_world @ arm.data.bones["Bip01 Head"].head_local; boyun = arm.matrix_world @ arm.data.bones["Bip01 Neck"].head_local
    gv = koseler(govm); gz1 = max(p.z for p in gv); gust = [p for p in gv if p.z > gz1 - 0.14]
    gx = sum(p.x for p in gust) / len(gust); gy = sum(p.y for p in gust) / len(gust); ggen = max(p.x for p in gust) - min(p.x for p in gust)
    olcekle(K, (ggen * 1.0) / kafa_gen * float(os.environ.get("KAFA_CARP", "1"))); kv = koseler(K); zmax = max(p.z for p in kv)
    ust = [p for p in kv if p.z > zmax - 0.14]; kx = sum(p.x for p in ust) / len(ust); ky = sum(p.y for p in ust) / len(ust)
    tasi(K, Vector((gx - kx, gy - ky + float(os.environ.get("KAFA_Y", "0")), gz1 - zmax - float(os.environ.get("KAFA_IN", "0")))))
    kes_g = boyun.z + (bas.z - boyun.z) * 0.5
    for o in govm:   # Rocketbox kafası, kirpik, göz, dişler + boyun üstü
        mw = o.matrix_world; bm = bmesh.new(); bm.from_mesh(o.data)
        silm = {i for i, sl in enumerate(o.material_slots) if sl.material and any(k in sl.material.name.lower() for k in ("head", "opac", "lash", "eye", "teeth", "tongue"))}
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index in silm or (mw @ f.calc_center_median()).z > kes_g + 0.03], context="FACES"); bm.to_mesh(o.data); bm.free()
    for o in K: sil_yuzler(o, lambda c: c.z < boyun.z - 0.03 - float(os.environ.get("KAFA_KES", "0")))
    print("@@RB", AV, "boy", round(gz1, 3), "kes", round(kes_g, 3))
else:   # başka bir modelin gövdesi (ör. takım elbise): onun kafası silinir
    G = ice_al(GOVDE); gv = koseler(G); gz0 = min(p.z for p in gv); gz1 = max(p.z for p in gv)
    olcekle(G, (HEDEF_BOY or 1.80) / (gz1 - gz0)); gv = koseler(G); gz0 = min(p.z for p in gv); tasi(G, Vector((0, 0, -gz0))); gv = koseler(G); gz1 = max(p.z for p in gv)
    gust = [p for p in gv if p.z > gz1 - 0.14]; gx = sum(p.x for p in gust) / len(gust); gy = sum(p.y for p in gust) / len(gust); ggen = max(p.x for p in gust) - min(p.x for p in gust)
    # kafayı gövdenin kafa genişliğine ölçekle, tepe hizasına ve merkezine taşı
    olcekle(K, (ggen * 1.02) / kafa_gen * float(os.environ.get("KAFA_CARP", "1"))); kv = koseler(K); zmax = max(p.z for p in kv)
    ust = [p for p in kv if p.z > zmax - 0.14]; kx = sum(p.x for p in ust) / len(ust); ky = sum(p.y for p in ust) / len(ust)
    tasi(K, Vector((gx - kx, gy - ky + float(os.environ.get("KAFA_Y", "0")), gz1 - zmax - float(os.environ.get("KAFA_IN", "0")))))
    boyun_z = gz1 - 0.235                               # çene altı ~ tepeden 23,5 cm
    for o in G: sil_yuzler(o, lambda c: c.z > boyun_z + 0.02 and abs(c.x - gx) < 0.13)
    for o in K: sil_yuzler(o, lambda c: c.z < boyun_z - 0.03 - float(os.environ.get("KAFA_KES", "0")))
    print("@@GOVDE baş tepe", round(gz1, 3), "boyun", round(boyun_z, 3))
# iskelete bağla: kafa parçaları kafa kemiğine (kemik ebeveyni, dünya konumu korunur) — animasyonda kafa gövdeyle döner
arm = next((o for o in sc.objects if o.type == "ARMATURE"), None)
if arm and GOVDE != "yok":   # kendi iskeleti olan modeller (Ozan) olduğu gibi kalır
    kb = next((b for b in ("mixamorig:Head", "Bip01 Head") if b in arm.data.bones), None) or next((b.name for b in arm.data.bones if "head" in b.name.lower() and "end" not in b.name.lower()), None)
    bagli = 0
    for o in K:
        if o.type != "MESH" or o.hide_render or any(m.type == "ARMATURE" for m in o.modifiers) or o.parent == arm: continue
        mw = o.matrix_world.copy(); o.parent = arm; o.parent_type = "BONE"; o.parent_bone = kb; bpy.context.view_layer.update(); o.matrix_world = mw; bagli += 1
    print("@@ISKELET", arm.name, "kemik", kb, "bağlanan", bagli)
os.makedirs(os.path.dirname(CIKTI), exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=CIKTI); print("@@KAYIT", CIKTI)
