# VANTA — ana karakter kafası (MPFB/MakeHuman tabanı) + gerçek tel saç/kaş/sakal + SSS cilt + prosedürel göz → Cycles portre.
# blender -b --factory-startup -P karakter.py -- <cikti.png> <profil> [ornek=96] [genislik=1024] [aci=34]
# Profiller aşağıda (PROFIL): makro (yaş, cinsiyet, ırk karışımı, kas, kilo), yüz hedefleri, ten, saç modeli, sakal yoğunluğu, yara izi.
import bpy, bmesh, math, os, random, sys
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

ARG = sys.argv[sys.argv.index("--") + 1:]
CIKTI, PAD = ARG[0], ARG[1]
ORNEK = int(ARG[2]) if len(ARG) > 2 else 96
GEN = int(ARG[3]) if len(ARG) > 3 else 1024
ACI = float(ARG[4]) if len(ARG) > 4 else 34.0

def yas(y): return 0.5 + (y - 25) / 65 * 0.5 if y >= 25 else 0.1875 + (y - 1) / 24 * 0.3125   # MakeHuman yaş eşlemesi

# ------------------------------------------------------------------ profiller
PROFIL = {
    "dusty_a": dict(ad="Deniz 'Dusty' Aksoy — A: Klasik kahraman", yas=34, makro=dict(gender=1.0, muscle=0.62, weight=0.5, proportions=0.7, height=0.6, race=dict(caucasian=0.82, asian=0.06, african=0.12)),
                    hedef={"head/head-square": 0.45, "chin/chin-width-incr": 0.35, "chin/chin-prominent-incr": 0.3, "chin/chin-jaw-drop-incr": 0.15, "cheek/l-cheek-bones-incr": 0.25, "cheek/r-cheek-bones-incr": 0.25,
                           "cheek/l-cheek-volume-decr": 0.3, "cheek/r-cheek-volume-decr": 0.3, "nose/nose-greek-decr": 0.2, "nose/nose-hump-decr": 0.2, "eyebrows/eyebrows-trans-down": 0.35, "eyebrows/eyebrows-angle-down": 0.25,
                           "eyes/l-eye-height2-decr": 0.25, "eyes/r-eye-height2-decr": 0.25, "forehead/forehead-trans-forward": 0.2, "mouth/mouth-lowerlip-volume-decr": 0.15, "neck/neck-scale-horiz-incr": 0.4},
                    ten=(0.56, 0.39, 0.29), sac="yan_ayrik", sac_renk=0.88, sakal=0.75, yara=True, goz=(0.30, 0.20, 0.11)),
    "dusty_b": dict(ad="Deniz 'Dusty' Aksoy — B: Yıpranmış asker", yas=35, makro=dict(gender=1.0, muscle=0.7, weight=0.42, proportions=0.7, height=0.58, race=dict(caucasian=0.8, asian=0.1, african=0.1)),
                    hedef={"head/head-rectangular": 0.4, "head/head-fat-decr": 0.35, "cheek/l-cheek-bones-incr": 0.55, "cheek/r-cheek-bones-incr": 0.55, "cheek/l-cheek-volume-decr": 0.5, "cheek/r-cheek-volume-decr": 0.5,
                           "chin/chin-width-incr": 0.2, "chin/chin-height-incr": 0.2, "nose/nose-hump-incr": 0.45, "nose/nose-greek-decr": 0.15, "eyebrows/eyebrows-trans-down": 0.45, "eyes/l-eye-bag-incr": 0.3, "eyes/r-eye-bag-incr": 0.3,
                           "eyes/l-eye-height2-decr": 0.35, "eyes/r-eye-height2-decr": 0.35, "mouth/mouth-angles-down": 0.2, "neck/neck-scale-horiz-incr": 0.5},
                    ten=(0.54, 0.38, 0.28), sac="asker", sac_renk=0.92, sakal=0.95, yara=True, goz=(0.18, 0.22, 0.16)),
    "dusty_c": dict(ad="Deniz 'Dusty' Aksoy — C: Akdenizli", yas=34, makro=dict(gender=1.0, muscle=0.6, weight=0.55, proportions=0.65, height=0.58, race=dict(caucasian=0.74, asian=0.06, african=0.2)),
                    hedef={"head/head-square": 0.3, "chin/chin-width-incr": 0.45, "chin/chin-bones-incr": 0.3, "cheek/l-cheek-bones-incr": 0.2, "cheek/r-cheek-bones-incr": 0.2, "nose/nose-hump-incr": 0.2, "nose/nose-scale-horiz-incr": 0.15,
                           "eyebrows/eyebrows-trans-down": 0.3, "eyebrows/eyebrows-trans-forward": 0.3, "forehead/forehead-nubian-incr": 0.2, "mouth/mouth-lowerlip-volume-incr": 0.2, "mouth/mouth-scale-horiz-incr": 0.1, "neck/neck-scale-horiz-incr": 0.35},
                    ten=(0.50, 0.34, 0.24), sac="geri_tarali", sac_renk=0.95, sakal=0.85, yara=True, goz=(0.22, 0.13, 0.07)),
}
P = PROFIL[PAD]
def lin(c): return tuple((x / 12.92) if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)
P["ten"] = lin(P["ten"]); P["goz"] = lin(P["goz"])
random.seed(hash(PAD) % 10000); np.random.seed(hash(PAD) % 10000)

# ------------------------------------------------------------------ MPFB insan
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
bpy.ops.preferences.addon_enable(module="bl_ext.user_default.mpfb")
from bl_ext.user_default.mpfb.services.humanservice import HumanService
from bl_ext.user_default.mpfb.services.targetservice import TargetService
m = dict(P["makro"]); m["age"] = yas(P["yas"]); m.setdefault("cupsize", 0.5); m.setdefault("firmness", 0.5)
H = HumanService.create_human(macro_detail_dict=m)
TD = "/root/.config/blender/5.3/extensions/user_default/mpfb/data/targets/"
for k, w in P["hedef"].items():
    yol = TD + k + ".target.gz"
    if os.path.exists(yol): TargetService.load_target(H, yol, weight=w)
    else: print("HEDEF YOK", k)
bpy.context.view_layer.update()

# şekil anahtarlarını uygula → düz ağ (saç yüzeye otursun, değerlendirme tek)
dg = bpy.context.evaluated_depsgraph_get()
vg_idx = {g.name: g.index for g in H.vertex_groups}
def vg_noktalar(ad):
    gi = vg_idx[ad]; return [H.matrix_world @ v.co for v in H.data.vertices if any(g.group == gi and g.weight > 0.5 for g in v.groups)]
# şekil anahtarlarını taban yap
if H.data.shape_keys:
    karisim = H.shape_key_add(name="karisim", from_mix=True)
    for kb in list(H.data.shape_keys.key_blocks):
        if kb.name != "karisim": H.shape_key_remove(kb)
    H.shape_key_remove(H.data.shape_keys.key_blocks["karisim"])
# göz merkezleri (yardımcı göz ağı) ve gövde dışı yardımcıları sil
def merkez(ad):
    p = vg_noktalar(ad); c = sum(p, Vector()) / len(p); r = max((x - c).length for x in p); return c, r
gozL, rL = merkez("helper-l-eye"); gozR, rR = merkez("helper-r-eye")
bm = bmesh.new(); bm.from_mesh(H.data); dl = bm.verts.layers.deform.active
body = vg_idx["body"]
sil = [v for v in bm.verts if not (dl and body in v[dl] and v[dl][body] > 0.5)]
bmesh.ops.delete(bm, geom=sil, context="VERTS"); bm.to_mesh(H.data); bm.free()
for md in list(H.modifiers): H.modifiers.remove(md)
H.data.update()
co = np.array([H.matrix_world @ v.co for v in H.data.vertices]); nr = np.array([(H.matrix_world.to_3x3() @ v.normal).normalized() for v in H.data.vertices])

# kafa koordinatları: ön = −Y
zc = (gozL.z + gozR.z) / 2; ex = abs(gozL.x - gozR.x); gm = (gozL + gozR) / 2
basust = co[:, 2].max(); cene = zc - ex * 1.95   # çene altı yaklaşık
print("GOZ", gozL, gozR, "baş üstü", basust)

# ------------------------------------------------------------------ cilt (SSS, gözenek, ton oynaması, sakal gölgesi, yara izi)
def cilt():
    mt = bpy.data.materials.new("Cilt"); nt = mt.node_tree; n = nt.nodes; L = nt.links; p = n["Principled BSDF"]
    tc = n.new("ShaderNodeTexCoord"); ob = tc.outputs["Object"]
    ton = P["ten"]
    # ton oynaması (kızarıklık / lekeler)
    nz = n.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 18; nz.inputs["Detail"].default_value = 6; L.new(ob, nz.inputs[0])
    rp = n.new("ShaderNodeValToRGB"); rp.color_ramp.elements[0].color = (ton[0] * 0.92, ton[1] * 0.86, ton[2] * 0.86, 1); rp.color_ramp.elements[1].color = (ton[0] * 1.06, ton[1] * 1.0, ton[2] * 0.98, 1); L.new(nz.outputs[0], rp.inputs[0])
    # sakal gölgesi: köy noktaları (kıl dipleri), sakal maskesi (renk özniteliği)
    at = n.new("ShaderNodeAttribute"); at.attribute_name = "sakal"
    vr = n.new("ShaderNodeTexVoronoi"); vr.inputs["Scale"].default_value = 900; L.new(ob, vr.inputs["Vector"])
    nok = n.new("ShaderNodeMath"); nok.operation = "LESS_THAN"; nok.inputs[1].default_value = 0.12; L.new(vr.outputs["Distance"], nok.inputs[0])
    sk = n.new("ShaderNodeMath"); sk.operation = "MULTIPLY"; L.new(at.outputs["Fac"], sk.inputs[0]); sk.inputs[1].default_value = P["sakal"]
    sk2 = n.new("ShaderNodeMath"); sk2.operation = "MULTIPLY"; L.new(sk.outputs[0], sk2.inputs[0]);
    karis = n.new("ShaderNodeMath"); karis.operation = "ADD"; L.new(nok.outputs[0], karis.inputs[0]); karis.inputs[1].default_value = 0.55; L.new(karis.outputs[0], sk2.inputs[1])
    mx = n.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"; L.new(sk2.outputs[0], mx.inputs["Factor"]); L.new(rp.outputs[0], mx.inputs["A"]); mx.inputs["B"].default_value = (0.42, 0.38, 0.36, 1)
    # yara izi (sol kaş): soluk çizgi özniteliği
    yr = n.new("ShaderNodeAttribute"); yr.attribute_name = "yara"
    my = n.new("ShaderNodeMix"); my.data_type = "RGBA"; L.new(yr.outputs["Fac"], my.inputs["Factor"]); L.new(mx.outputs["Result"], my.inputs["A"]); my.inputs["B"].default_value = (ton[0] * 1.12, ton[1] * 0.92, ton[2] * 0.9, 1)
    L.new(my.outputs["Result"], p.inputs["Base Color"])
    p.inputs["Subsurface Weight"].default_value = 0.22; p.inputs["Subsurface Radius"].default_value = (1.0, 0.35, 0.18); p.inputs["Subsurface Scale"].default_value = 0.006
    p.inputs["Coat Weight"].default_value = 0.08; p.inputs["Coat Roughness"].default_value = 0.35
    # gözenek + ince kırışık: kabartı
    nz2 = n.new("ShaderNodeTexNoise"); nz2.inputs["Scale"].default_value = 1400; nz2.inputs["Detail"].default_value = 2; L.new(ob, nz2.inputs[0])
    vr2 = n.new("ShaderNodeTexVoronoi"); vr2.inputs["Scale"].default_value = 2600; L.new(ob, vr2.inputs["Vector"])
    ad_ = n.new("ShaderNodeMath"); ad_.operation = "ADD"; L.new(nz2.outputs[0], ad_.inputs[0]); L.new(vr2.outputs["Distance"], ad_.inputs[1])
    bu = n.new("ShaderNodeBump"); bu.inputs["Strength"].default_value = 0.12; bu.inputs["Distance"].default_value = 0.0004; L.new(ad_.outputs[0], bu.inputs["Height"])
    yb = n.new("ShaderNodeBump"); yb.inputs["Strength"].default_value = 0.5; yb.inputs["Distance"].default_value = 0.0012; L.new(yr.outputs["Fac"], yb.inputs["Height"]); L.new(bu.outputs[0], yb.inputs["Normal"])
    L.new(yb.outputs[0], p.inputs["Normal"])
    # pürüz: T bölgesi daha parlak
    pr = n.new("ShaderNodeMapRange"); L.new(nz.outputs[0], pr.inputs[0]); pr.inputs[3].default_value = 0.42; pr.inputs[4].default_value = 0.58; L.new(pr.outputs[0], p.inputs["Roughness"])
    p.inputs["Specular IOR Level"].default_value = 0.5
    return mt

# sakal ve yara maskeleri (köşe öznitelikleri)
def ozn(ad, degerler):
    a = H.data.color_attributes.new(ad, "FLOAT_COLOR", "POINT")
    for i, v in enumerate(degerler): a.data[i].color = (v, v, v, 1)
yy = co[:, 1]; zz = co[:, 2]; xx = co[:, 0] - gm.x
on = yy < gm.y + ex * 0.35   # yüzün önü
burun_alti = zc - ex * 0.95
sakal = np.clip((burun_alti - zz) / (ex * 0.25), 0, 1) * np.clip((zz - (cene - ex * 0.45)) / (ex * 0.3), 0, 1)
yanak = np.clip((zc - ex * 0.55 - zz) / (ex * 0.3), 0, 1) * np.clip((np.abs(xx) - ex * 0.55) / (ex * 0.25), 0, 1) * np.clip((zz - (cene - ex * 0.45)) / (ex * 0.3), 0, 1)
sakal = np.clip(np.maximum(sakal, yanak) * (yy < gm.y + ex * 0.75), 0, 1)
# dudakları açık bırak
dudak = (np.abs(xx) < ex * 0.42) & (np.abs(zz - (zc - ex * 1.33)) < ex * 0.13) & on
sakal[dudak] = 0
ozn("sakal", sakal)
yara = np.zeros(len(co))
if P["yara"]:   # karakterin solu = +X; kaşın dış üçte birinde çapraz ince çizgi
    kx, kz = gm.x + ex * 0.62, zc + ex * 0.33
    t = ((xx + gm.x - kx) * 0.5 + (zz - kz) * 0.87)
    dik = np.abs((xx + gm.x - kx) * 0.87 - (zz - kz) * 0.5)
    yara = np.clip(1 - dik / 0.0015, 0, 1) * (np.abs(t) < 0.014) * on
ozn("yara", yara)
H.data.materials.append(cilt())
sd = H.modifiers.new("Yumusat", "SUBSURF"); sd.levels = 1; sd.render_levels = 2
for f in H.data.polygons: f.use_smooth = True

# ------------------------------------------------------------------ gözler (göz küresi + iris + kornea çıkıntısı)
def goz_malz():
    mt = bpy.data.materials.new("Goz"); nt = mt.node_tree; n = nt.nodes; L = nt.links; p = n["Principled BSDF"]
    tc = n.new("ShaderNodeTexCoord"); sp = n.new("ShaderNodeSeparateXYZ"); L.new(tc.outputs["Object"], sp.inputs[0])
    # yerel −Y bakış ekseni: r = sqrt(x²+z²) (normalize göz yarıçapı)
    rx = n.new("ShaderNodeMath"); rx.operation = "MULTIPLY"; L.new(sp.outputs[0], rx.inputs[0]); L.new(sp.outputs[0], rx.inputs[1])
    rz = n.new("ShaderNodeMath"); rz.operation = "MULTIPLY"; L.new(sp.outputs[2], rz.inputs[0]); L.new(sp.outputs[2], rz.inputs[1])
    rs = n.new("ShaderNodeMath"); rs.operation = "ADD"; L.new(rx.outputs[0], rs.inputs[0]); L.new(rz.outputs[0], rs.inputs[1])
    r = n.new("ShaderNodeMath"); r.operation = "SQRT"; L.new(rs.outputs[0], r.inputs[0])
    on_ = n.new("ShaderNodeMath"); on_.operation = "LESS_THAN"; L.new(sp.outputs[1], on_.inputs[0]); on_.inputs[1].default_value = 0.0
    rp = n.new("ShaderNodeValToRGB"); e = rp.color_ramp.elements
    e[0].position = 0.0; e[0].color = (0.004, 0.003, 0.003, 1); e[1].position = 1.0; e[1].color = (0.62, 0.56, 0.52, 1)   # göz bebeği … sklera kenarı
    g = P["goz"]
    for pos_, col in ((0.16, (0.005, 0.004, 0.004)), (0.19, tuple(c * 0.55 for c in g)), (0.33, g), (0.42, tuple(c * 0.5 for c in g)), (0.445, (0.03, 0.025, 0.02)), (0.47, (0.72, 0.68, 0.64)), (0.85, (0.70, 0.64, 0.60))):
        e.new(pos_).color = (*col, 1)
    L.new(r.outputs[0], rp.inputs[0])
    # iris lifleri
    nz = n.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 40; L.new(tc.outputs["Object"], nz.inputs[0])
    mx = n.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "OVERLAY"; mx.inputs["Factor"].default_value = 0.35; L.new(rp.outputs[0], mx.inputs["A"]); L.new(nz.outputs["Color"], mx.inputs["B"])
    arka = n.new("ShaderNodeMix"); arka.data_type = "RGBA"; L.new(on_.outputs[0], arka.inputs["Factor"]); arka.inputs["A"].default_value = (0.7, 0.66, 0.63, 1); L.new(mx.outputs["Result"], arka.inputs["B"])
    L.new(arka.outputs["Result"], p.inputs["Base Color"]); p.inputs["Roughness"].default_value = 0.05; p.inputs["Coat Weight"].default_value = 1.0; p.inputs["Coat Roughness"].default_value = 0.0
    return mt
GM = goz_malz()
for (c, rr) in ((gozL, rL), (gozR, rR)):
    rr = min(rr, ex * 0.21)
    bpy.ops.mesh.primitive_uv_sphere_add(radius=rr * 0.92, location=c, segments=48, ring_count=32); g_ = bpy.context.object; g_.name = "Goz"
    g_.scale = (1 / (rr * 0.92),) * 3; bpy.ops.object.transform_apply(scale=True)   # nesne koordinatı: yarıçap 1 (malzeme için)
    g_.scale = (rr * 0.92,) * 3
    g_.data.materials.append(GM); bpy.ops.object.shade_smooth()
    # kornea çıkıntısı: önde ince saydam başlık
    bpy.ops.mesh.primitive_uv_sphere_add(radius=rr * 0.5, location=c + Vector((0, -rr * 0.62, 0)), segments=32, ring_count=16); k = bpy.context.object; k.name = "Kornea"
    k.scale = (1, 0.45, 1); km = bpy.data.materials.new("Kornea"); kp = km.node_tree.nodes["Principled BSDF"]; kp.inputs["Transmission Weight"].default_value = 1; kp.inputs["Roughness"].default_value = 0; kp.inputs["IOR"].default_value = 1.376
    k.data.materials.append(km); bpy.ops.object.shade_smooth()

# ------------------------------------------------------------------ saç / kaş / sakal telleri (Curves, Cycles eğri)
from mathutils.kdtree import KDTree
kd = KDTree(len(co))
for i, c_ in enumerate(co): kd.insert(Vector(c_), i)
kd.balance()
yuzler = np.array([[H.data.vertices[i].co for i in f.vertices[:3]] for f in H.data.polygons])
def yuzey_ornek(maske_fn, n):
    """maske_fn(nokta, normal) → olasılık; yüzeyde n nokta (alan ağırlıklı)."""
    tri = []
    for f in H.data.polygons:
        c = H.matrix_world @ f.center; w = maske_fn(c, f.normal)
        if w > 0: tri.append((f.index, f.area * w))
    if not tri: return []
    idx = np.array([t[0] for t in tri]); a = np.array([t[1] for t in tri]); a = a / a.sum()
    sec = np.random.choice(idx, n, p=a); out = []
    for fi in sec:
        f = H.data.polygons[fi]; vs = [H.matrix_world @ H.data.vertices[i].co for i in f.vertices]
        u, v = random.random(), random.random()
        if u + v > 1: u, v = 1 - u, 1 - v
        p_ = vs[0] + (vs[1] - vs[0]) * u + (vs[2] - vs[0]) * v
        out.append((p_, (H.matrix_world.to_3x3() @ f.normal).normalized()))
    return out

def teller(ad, noktalar, uzunluk_fn, yon_fn, seg=4, kalin=(0.00012, 0.00003), malz=None):
    cd = bpy.data.hair_curves.new(ad); cd.add_curves([seg] * len(noktalar))
    pos = np.zeros((len(noktalar) * seg, 3), dtype=np.float32); rad = np.zeros(len(noktalar) * seg, dtype=np.float32); k = 0
    for (p_, n_) in noktalar:
        L_ = uzunluk_fn(p_); dd = yon_fn(p_, n_).copy(); q = p_ - n_ * 0.0004   # dipten biraz içeriden başla
        for s_ in range(seg):
            pos[k] = q; rad[k] = kalin[0] + (kalin[1] - kalin[0]) * s_ / (seg - 1); k += 1
            dd = (dd + Vector((random.gauss(0, 0.15), random.gauss(0, 0.15), random.gauss(0, 0.1))) * 0.35).normalized()
            if dd.dot(n_) < 0.12: dd = (dd + n_ * (0.12 - dd.dot(n_))).normalized()   # yüzeye gömülmesin
            q = q + dd * (L_ / (seg - 1))
    cd.points.foreach_set("position", pos.ravel()); cd.points.foreach_set("radius", rad)
    o = bpy.data.objects.new(ad, cd); sc.collection.objects.link(o)
    if malz: cd.materials.append(malz)
    return o

def sac_malz(melanin, ad="Sac"):
    mt = bpy.data.materials.new(ad); nt = mt.node_tree; n = nt.nodes; L = nt.links
    for x in list(n):
        if x.type == "BSDF_PRINCIPLED": n.remove(x)
    h = n.new("ShaderNodeBsdfHairPrincipled"); h.parametrization = "MELANIN"; h.inputs["Melanin"].default_value = melanin; h.inputs["Melanin Redness"].default_value = 0.35
    h.inputs["Roughness"].default_value = 0.32; h.inputs["Radial Roughness"].default_value = 0.4; h.inputs["Random Roughness"].default_value = 0.2; h.inputs["Random Color"].default_value = 0.15
    L.new(h.outputs[0], n["Material Output"].inputs["Surface"]); return mt
SM = sac_malz(P["sac_renk"]); KM = sac_malz(min(0.97, P["sac_renk"] + 0.03), "Kas")

hc = Vector((gm.x, gm.y + ex * 1.0, zc + ex * 0.35))   # kafa merkezi (yaklaşık)
alin_z = zc + ex * 0.78   # saç çizgisi (önde)
def sac_maske(p_, n_):
    if p_.z < zc - ex * 0.2 or n_.z < -0.2: return 0
    rel = p_ - hc
    if rel.y < -ex * 0.6 and p_.z < alin_z: return 0                       # alın
    if abs(rel.x) > ex * 0.9 and p_.z < zc + ex * 0.15 and rel.y < ex * 0.3: return 0   # kulak önü/şakak altı
    if p_.z < zc + ex * 0.05 and rel.y < ex * 0.1: return 0
    if p_.z < cene + ex * 1.15 and rel.y > 0: return 0                   # ense alt sınırı
    return 1.0
stil = P["sac"]
def sac_uzun(p_):
    ust = (p_.z - (zc + ex * 0.6)) / (ex * 0.9)
    if stil == "asker": return 0.006 + 0.008 * max(0, min(1, ust))
    if stil == "geri_tarali": return 0.012 + 0.05 * max(0, min(1, ust))
    return 0.009 + 0.035 * max(0, min(1, ust))   # yan ayrık
def sac_yon(p_, n_):
    rel = p_ - hc
    if stil == "yan_ayrik":
        ayrik = rel.x < ex * 0.35
        tara = Vector((-1 if ayrik else 1, 0.5, -0.2))
    else: tara = Vector((0, 1.0, -0.15))   # geriye
    if p_.z < zc + ex * 0.6: tara = Vector((0, 0.3, -1))                  # yanlar aşağı
    return (n_ * 0.45 + tara.normalized() * 0.8).normalized()
sac_n = 60000 if stil != "asker" else 45000
teller("Sac", yuzey_ornek(sac_maske, sac_n), sac_uzun, sac_yon, seg=5, kalin=(0.00009, 0.00004), malz=SM)

# kaşlar (yara: sol kaşta boşluk)
def kas_maske(p_, n_):
    rel = p_ - gm; ax = abs(rel.x)
    if rel.y > ex * 0.2 or not (ex * 0.15 < ax < ex * 0.95): return 0
    kz = zc + ex * (0.3 + 0.08 * math.sin(min(1, (ax - ex * 0.15) / (ex * 0.8)) * math.pi) - 0.06 * max(0, (ax - ex * 0.6) / (ex * 0.35)))
    kal = ex * (0.11 - 0.05 * (ax - ex * 0.15) / (ex * 0.8))
    if abs(p_.z - kz) > kal: return 0
    if P["yara"] and rel.x > 0 and abs(ax - ex * 0.62) < ex * 0.035: return 0
    return 1.0
teller("Kas", yuzey_ornek(kas_maske, 3800), lambda p_: 0.007, lambda p_, n_: (n_ * 0.25 + Vector((math.copysign(1, (p_ - gm).x), 0, 0.25)).normalized()).normalized(), seg=4, kalin=(0.00007, 0.00002), malz=KM)
# sakal (kısa tel; gölge cilt malzemesinde)
if P["sakal"] > 0:
    sak = {i for i, v in enumerate(sakal) if v > 0.3}
    def sakal_maske(p_, n_):
        # en yakın köşenin sakal değeri
        _, i, _ = kd.find(p_); return float(sakal[i])
    teller("Sakal", yuzey_ornek(sakal_maske, int(26000 * P["sakal"])), lambda p_: 0.0022 + random.random() * 0.0018, lambda p_, n_: (n_ * 0.6 + Vector((0, 0, -1)) * 0.4).normalized(), seg=3, kalin=(0.00006, 0.00002), malz=KM)

# ------------------------------------------------------------------ giysi: koyu tişört yakası (omuz/göğüs)
gv = [v.index for v in H.data.vertices if (H.matrix_world @ v.co).z < cene - ex * 0.85]
if gv:
    bm = bmesh.new(); bm.from_mesh(H.data); bm.verts.ensure_lookup_table(); s = set(gv)
    yeni = bpy.data.meshes.new("Tisort"); bm2 = bm.copy(); bmesh.ops.delete(bm2, geom=[v for v in bm2.verts if v.index not in s], context="VERTS"); bm2.to_mesh(yeni); bm.free(); bm2.free()
    to = bpy.data.objects.new("Tisort", yeni); sc.collection.objects.link(to); to.matrix_world = H.matrix_world
    so = to.modifiers.new("Kalin", "SOLIDIFY"); so.thickness = 0.003; so.offset = 1.0
    ds = to.modifiers.new("Bol", "DISPLACE"); ds.strength = 0.004; to.modifiers.new("Yum", "SUBSURF").levels = 1
    km_ = bpy.data.materials.new("Kumas"); kp = km_.node_tree.nodes["Principled BSDF"]; kp.inputs["Base Color"].default_value = (0.025, 0.026, 0.03, 1); kp.inputs["Roughness"].default_value = 0.85; kp.inputs["Sheen Weight"].default_value = 0.4
    yeni.materials.append(km_)
    for f in yeni.polygons: f.use_smooth = True

# ------------------------------------------------------------------ stüdyo ışık + kamera (sinematik portre)
w = bpy.data.worlds.new("D"); sc.world = w; w.node_tree.nodes["Background"].inputs[0].default_value = (0.012, 0.013, 0.016, 1)
def alan(ad, konum, hedef, guc, renk, boy):
    l = bpy.data.lights.new(ad, "AREA"); l.energy = guc; l.color = renk; l.size = boy; l.shape = "DISK"
    o = bpy.data.objects.new(ad, l); sc.collection.objects.link(o); o.location = konum; o.rotation_euler = (Vector(hedef) - Vector(konum)).to_track_quat("-Z", "Y").to_euler()
yuz = gm + Vector((0, -ex * 0.2, -ex * 0.3))
alan("Ana", yuz + Vector((-0.9, -0.9, 0.55)), yuz, 120, (1.0, 0.86, 0.72), 0.9)       # sıcak ana ışık (karakterin sağı)
alan("Dolgu", yuz + Vector((1.1, -1.0, 0.0)), yuz, 14, (0.75, 0.85, 1.0), 1.2)       # soğuk dolgu
alan("Kontur", yuz + Vector((0.7, 0.9, 0.5)), yuz, 90, (0.7, 0.82, 1.0), 0.4)        # arka kontur
alan("Sac", yuz + Vector((-0.4, 0.7, 0.9)), yuz + Vector((0, 0, 0.1)), 50, (1.0, 0.9, 0.8), 0.5)
# arka plan: koyu gradyan perde
bpy.ops.mesh.primitive_plane_add(size=4, location=(gm.x, gm.y + 1.2, gm.z - 0.3), rotation=(math.radians(90), 0, 0)); pb = bpy.context.object
pm = bpy.data.materials.new("Perde"); pp_ = pm.node_tree.nodes["Principled BSDF"]; pp_.inputs["Base Color"].default_value = (0.05, 0.055, 0.065, 1); pp_.inputs["Roughness"].default_value = 0.9; pb.data.materials.append(pm)
cd = bpy.data.cameras.new("K"); cd.lens = 85; cd.dof.use_dof = True; cd.dof.aperture_fstop = 5.6
co_ = bpy.data.objects.new("K", cd); sc.collection.objects.link(co_)
a = math.radians(ACI); uz = 0.62
co_.location = yuz + Vector((-math.sin(a) * uz, -math.cos(a) * uz, 0.03)); co_.rotation_euler = ((yuz + Vector((0, 0, 0.0))) - co_.location).to_track_quat("-Z", "Y").to_euler(); sc.camera = co_
cd.dof.focus_distance = (co_.location - (gozR if ACI > 0 else gozL)).length

sc.render.engine = "CYCLES"; sc.cycles.samples = ORNEK; sc.cycles.use_denoising = True; sc.cycles.denoiser = "OPENIMAGEDENOISE"; sc.cycles.device = "CPU"
sc.render.resolution_x = GEN; sc.render.resolution_y = int(GEN * 1.25)
sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"
sc.render.filepath = CIKTI
if os.environ.get("KAYDET"): bpy.ops.wm.save_as_mainfile(filepath=os.environ["KAYDET"])
bpy.ops.render.render(write_still=True); print("@@BITTI", CIKTI, P["ad"])
