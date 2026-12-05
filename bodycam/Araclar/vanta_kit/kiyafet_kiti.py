# VANTA — taktik operatör kiti (Blender 5.3, başsız). Rocketbox erkek manken (Bip01 iskeleti) üstüne:
#  kumaş parçalar gövdeden türetilir (bölge seçimi + şişirme + kalınlık) → iskelet ağırlıkları hazır, animasyonla oynar;
#  sert parçalar (plaka taşıyıcı, cepler, kask, dizlik, kılıf) modellenir ve ilgili kemiğe bağlanır.
# Çalıştır: blender -b --factory-startup -P kiyafet_kiti.py -- <cikti_klasoru> [ornek] [desen: gece|col|liman]
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix

ARG = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = ARG[0] if ARG else "/tmp/kit"
ORNEK = int(ARG[1]) if len(ARG) > 1 else 48
DESEN = ARG[2] if len(ARG) > 2 else "gece"
os.makedirs(OUT, exist_ok=True)
KOK = "/home/user/Hasan/bodycam/"
LOGO = KOK + "Assets/Vanta/Logo/"
exec(open(KOK + "Araclar/vanta_kit/insanlar.py").read())   # _poz, _kemik_dondur

bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
RENK = {   # bölüm koşuluna göre palet
    "gece": dict(kumas=(0.018, 0.02, 0.028), kumas2=(0.035, 0.038, 0.045), yelek=(0.02, 0.022, 0.03), kask=(0.03, 0.032, 0.036), deri=(0.02, 0.02, 0.02)),
    "col":  dict(kumas=(0.42, 0.34, 0.23), kumas2=(0.33, 0.27, 0.19), yelek=(0.36, 0.3, 0.21), kask=(0.38, 0.32, 0.23), deri=(0.18, 0.13, 0.08)),
    "liman": dict(kumas=(0.07, 0.075, 0.08), kumas2=(0.1, 0.105, 0.11), yelek=(0.06, 0.065, 0.07), kask=(0.08, 0.085, 0.09), deri=(0.03, 0.03, 0.03)),
}[DESEN]

# ------------------------------------------------------------------ malzemeler
def kumas(ad, renk, olcek=180.0, puruz=0.85, kabarti=0.25):
    """Dokuma kumaş: ince örgü (dalga × dalga) kabartma, iplik tonu oynaması, kumaş parlaması (sheen)."""
    m = bpy.data.materials.new(ad); m.use_nodes = True; n = m.node_tree.nodes; L = m.node_tree.links
    p = next(x for x in n if x.type == "BSDF_PRINCIPLED"); tc = n.new("ShaderNodeTexCoord")
    w1 = n.new("ShaderNodeTexWave"); w1.wave_type = "BANDS"; w1.bands_direction = "X"; w1.inputs["Scale"].default_value = olcek
    w2 = n.new("ShaderNodeTexWave"); w2.wave_type = "BANDS"; w2.bands_direction = "Y"; w2.inputs["Scale"].default_value = olcek
    for w in (w1, w2): L.new(tc.outputs["UV"] if False else tc.outputs["Object"], w.inputs["Vector"])
    mx = n.new("ShaderNodeMath"); mx.operation = "MULTIPLY"; L.new(w1.outputs["Fac"], mx.inputs[0]); L.new(w2.outputs["Fac"], mx.inputs[1])
    nz = n.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 25; L.new(tc.outputs["Object"], nz.inputs["Vector"])
    cr = n.new("ShaderNodeMapRange"); cr.inputs["To Min"].default_value = 0.8; cr.inputs["To Max"].default_value = 1.15; L.new(nz.outputs[0], cr.inputs[0])
    tn = n.new("ShaderNodeRGB"); tn.outputs[0].default_value = (*renk, 1)
    mc = n.new("ShaderNodeMix"); mc.data_type = "RGBA"; mc.blend_type = "MULTIPLY"; mc.inputs["Factor"].default_value = 1
    L.new(tn.outputs[0], mc.inputs[6]); L.new(cr.outputs[0], mc.inputs[7]); L.new(mc.outputs[2], p.inputs["Base Color"])
    bm = n.new("ShaderNodeBump"); bm.inputs["Strength"].default_value = kabarti; bm.inputs["Distance"].default_value = 0.002
    L.new(mx.outputs[0], bm.inputs["Height"]); L.new(bm.outputs[0], p.inputs["Normal"])
    p.inputs["Roughness"].default_value = puruz; p.inputs["Sheen Weight"].default_value = 0.35; p.inputs["Sheen Roughness"].default_value = 0.6
    return m

def sert(ad, renk, puruz=0.55, metal=0.0, kabarti=0.15):
    """Kordura / polimer sert yüzey: ince gürültü kabartması, kenar aşınması yok (yeni teçhizat)."""
    m = bpy.data.materials.new(ad); m.use_nodes = True; n = m.node_tree.nodes; L = m.node_tree.links
    p = next(x for x in n if x.type == "BSDF_PRINCIPLED"); tc = n.new("ShaderNodeTexCoord")
    nz = n.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 400; nz.inputs["Detail"].default_value = 6; L.new(tc.outputs["Object"], nz.inputs["Vector"])
    bm = n.new("ShaderNodeBump"); bm.inputs["Strength"].default_value = kabarti; bm.inputs["Distance"].default_value = 0.001; L.new(nz.outputs[0], bm.inputs["Height"]); L.new(bm.outputs[0], p.inputs["Normal"])
    p.inputs["Base Color"].default_value = (*renk, 1); p.inputs["Roughness"].default_value = puruz; p.inputs["Metallic"].default_value = metal
    return m

def dokulu(ad, renk_yol, normal_yol=None, puruz=0.6, metal=0.0):
    m = bpy.data.materials.new(ad); m.use_nodes = True; n = m.node_tree.nodes; L = m.node_tree.links
    p = next(x for x in n if x.type == "BSDF_PRINCIPLED"); p.inputs["Roughness"].default_value = puruz; p.inputs["Metallic"].default_value = metal
    t = n.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(renk_yol, check_existing=True); L.new(t.outputs[0], p.inputs["Base Color"]); L.new(t.outputs[1], p.inputs["Alpha"])
    if normal_yol:
        tn = n.new("ShaderNodeTexImage"); tn.image = bpy.data.images.load(normal_yol, check_existing=True); tn.image.colorspace_settings.name = "Non-Color"
        nm = n.new("ShaderNodeNormalMap"); L.new(tn.outputs[0], nm.inputs["Color"]); L.new(nm.outputs[0], p.inputs["Normal"])
    return m

M = dict(
    gomlek_govde=kumas("Gomlek_Govde", RENK["kumas2"], 260, 0.8, 0.15),
    gomlek_kol=kumas("Gomlek_Kol", RENK["kumas"], 160, 0.85, 0.3),
    pantolon=kumas("Pantolon", RENK["kumas"], 150, 0.88, 0.3),
    yelek=sert("Yelek_Kordura", RENK["yelek"], 0.75, 0.0, 0.35),
    serit=sert("MOLLE_Serit", tuple(c * 0.8 for c in RENK["yelek"]), 0.8, 0.0, 0.2),
    kask=sert("Kask", RENK["kask"], 0.65, 0.0, 0.25),
    ray=sert("Kask_Ray", (0.025, 0.025, 0.028), 0.4, 0.6, 0.05),
    nvg=sert("NVG_Yuva", (0.02, 0.02, 0.022), 0.35, 0.8, 0.02),
    plastik=sert("Plastik", (0.015, 0.015, 0.017), 0.45, 0.0, 0.05),
    deri=sert("Bot_Deri", RENK["deri"], 0.55, 0.0, 0.4),
    taban=sert("Bot_Taban", (0.01, 0.01, 0.01), 0.9, 0.0, 0.5),
    eldiven=sert("Eldiven", (0.02, 0.02, 0.022), 0.7, 0.0, 0.4),
    toka=sert("Toka", (0.05, 0.05, 0.05), 0.35, 0.7, 0.02),
    arma=dokulu("Kol_Armasi", LOGO + "arma_renk.png", LOGO + "arma_normal.png", 0.55),
)

# ------------------------------------------------------------------ manken
once = set(bpy.data.objects)
bpy.ops.import_scene.fbx(filepath=KOK + "Assets/Fab/Rocketbox/Male_Adult_01/Male_Adult_01_facial.fbx", use_anim=False)
yeni = [o for o in bpy.data.objects if o not in once]
arm = next(o for o in yeni if o.type == "ARMATURE"); govde = max((o for o in yeni if o.type == "MESH"), key=lambda o: len(o.data.vertices))
tx = KOK + "Assets/Fab/Rocketbox/Male_Adult_01/Textures/"
for s in govde.material_slots:   # baş dokusu (yüz görünür; gövde kıyafetin altında kalır)
    m = s.material; p = next((x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED"), None) if m and m.use_nodes else None
    an = "head" if "head" in m.name else ("opacity" if "opac" in m.name else "body")
    fs = [f for f in os.listdir(tx) if f.endswith(f"{an}_color.png")]
    if p and fs:
        t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(tx + fs[0], check_existing=True); m.node_tree.links.new(t.outputs[0], p.inputs["Base Color"])
        if an == "opacity":
            bw = m.node_tree.nodes.new("ShaderNodeRGBToBW"); m.node_tree.links.new(t.outputs[0], bw.inputs[0]); m.node_tree.links.new(bw.outputs[0], p.inputs["Alpha"])
bpy.context.view_layer.update()
GW = govde.matrix_world

def grup_agirlik(o, adlar):
    """Her köşe için verilen kemik gruplarının toplam ağırlığı."""
    idx = {o.vertex_groups[a].index for a in adlar if a in o.vertex_groups}
    w = [0.0] * len(o.data.vertices)
    for v in o.data.vertices:
        for g in v.groups:
            if g.group in idx: w[v.index] += g.weight
    return w

def bolge_kopya(ad, kemikler, esik, sisir, kalin, malzeme, haric=()):
    """Gövdenin kemik bölgesini kopyala → normal boyunca şişir → kalınlık; iskelet modifier ve gruplar korunur."""
    o = govde.copy(); o.data = govde.data.copy(); o.name = ad; sc.collection.objects.link(o)
    w = grup_agirlik(o, kemikler); wh = grup_agirlik(o, haric) if haric else [0] * len(w)
    bm = bmesh.new(); bm.from_mesh(o.data)
    sil = [v for v in bm.verts if w[v.index] < esik or wh[v.index] > 0.35]
    bmesh.ops.delete(bm, geom=sil, context="VERTS")
    bm.normal_update()
    for v in bm.verts: v.co += v.normal * sisir
    bm.to_mesh(o.data); bm.free()
    o.data.materials.clear(); o.data.materials.append(malzeme)
    for p in o.data.polygons: p.use_smooth = True
    sl = o.modifiers.new("Kalinlik", "SOLIDIFY"); sl.thickness = kalin; sl.offset = 1.0
    o.modifiers.move(len(o.modifiers) - 1, 0)   # kalınlık, iskeletten önce
    cs = o.modifiers.new("Yumusat", "CORRECTIVE_SMOOTH")
    return o

K = lambda *a: [f"Bip01 {x}" for x in a]
GOVDE_K = K("Spine", "Spine1", "Spine2", "L Clavicle", "R Clavicle")
KOL_K = K("L UpperArm", "R UpperArm", "L Forearm", "R Forearm")
gomlek = bolge_kopya("Gomlek_Govde", GOVDE_K + ["Bip01 Neck"], 0.5, 0.012, 0.004, M["gomlek_govde"], haric=K("Head"))
kollar = bolge_kopya("Gomlek_Kol", KOL_K, 0.5, 0.016, 0.004, M["gomlek_kol"], haric=K("L Hand", "R Hand"))
pantolon = bolge_kopya("Pantolon", K("Pelvis", "L Thigh", "R Thigh", "L Calf", "R Calf"), 0.3, 0.018, 0.004, M["pantolon"], haric=K("Spine1"))
botlar = bolge_kopya("Botlar", K("L Foot", "R Foot", "L Toe0", "R Toe0"), 0.3, 0.02, 0.006, M["deri"])
eldiven = bolge_kopya("Eldiven", [f"Bip01 {s} {p}" for s in ("L", "R") for p in ("Hand", "Finger0", "Finger01", "Finger02", "Finger1", "Finger11", "Finger12", "Finger2", "Finger21", "Finger22", "Finger3", "Finger31", "Finger32", "Finger4", "Finger41", "Finger42")], 0.4, 0.004, 0.002, M["eldiven"])
bpy.context.view_layer.update()
_poz(arm, ("Bip01 L UpperArm", "Bip01 L Forearm", "Bip01 R UpperArm", "Bip01 R Forearm", "Bip01 L Thigh", "Bip01 L Calf", "Bip01 R Thigh", "Bip01 R Calf"), False, 0)
bpy.context.view_layer.update()
def pozlu_noktalar(o):
    dg = bpy.context.evaluated_depsgraph_get(); e = o.evaluated_get(dg); me = e.to_mesh()
    pts = [e.matrix_world @ v.co for v in me.vertices]; e.to_mesh_clear(); return pts
# gövdenin kıyafet altında kalan kısmını gizle (iç içe geçme olmasın): baş dışını sil
w_bas = grup_agirlik(govde, K("Head", "Neck"))
bm = bmesh.new(); bm.from_mesh(govde.data); bmesh.ops.delete(bm, geom=[v for v in bm.verts if w_bas[v.index] < 0.25], context="VERTS"); bm.to_mesh(govde.data); bm.free()

# ------------------------------------------------------------------ yardımcılar (sert parçalar)
def kutu(ad, mn, mx, m, pah=0.003, seg=2):
    me = bpy.data.meshes.new(ad); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts:
        for i in range(3): v.co[i] = mn[i] + (v.co[i] + 0.5) * (mx[i] - mn[i])
    if pah: bmesh.ops.bevel(bm, geom=list(bm.edges), offset=pah, segments=seg, affect="EDGES", clamp_overlap=True)
    bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(ad, me); sc.collection.objects.link(o); me.materials.append(m)
    for p in me.polygons: p.use_smooth = True
    o.modifiers.new("Normal", "WEIGHTED_NORMAL")
    return o

def kemige_bagla(o, kemik):
    """Sert parçayı kemiğe bağla (dünya konumu korunur)."""
    bpy.context.view_layer.update(); mw = o.matrix_world.copy(); o.parent = arm; o.parent_type = "BONE"; o.parent_bone = kemik
    bpy.context.view_layer.update(); o.matrix_world = mw

def kemik_bas(ad): return arm.matrix_world @ arm.pose.bones[ad].head

# gövde kesit ölçüleri (dinlenme pozu): göğüs bandı
def kesit(z0, z1):
    pts = [p for p in GOMLEK_P if z0 <= p.z <= z1]
    xs = [p.x for p in pts]; ys = [p.y for p in pts]
    return min(xs), max(xs), min(ys), max(ys)
GOMLEK_P = pozlu_noktalar(gomlek); KOL_P = pozlu_noktalar(kollar)
sp2 = kemik_bas("Bip01 Spine2"); sp1 = kemik_bas("Bip01 Spine1"); boyun = kemik_bas("Bip01 Neck"); pel = kemik_bas("Bip01 Pelvis")
x0, x1, y0, y1 = kesit(sp1.z, boyun.z - 0.05)   # Rocketbox: ön = -y
print("KESIT", round(x0, 3), round(x1, 3), round(y0, 3), round(y1, 3), "z", round(sp1.z, 3), round(boyun.z, 3))
cx = (x0 + x1) / 2

# ------------------------------------------------------------------ PLAKA TAŞIYICI (çelik yelek)
pc = []
ust = boyun.z - 0.07; alt = sp1.z - 0.09; gen = (x1 - x0) * 0.62
pc.append(kutu("Yelek_On", (cx - gen / 2, y0 - 0.045, alt), (cx + gen / 2, y0 - 0.005, ust), M["yelek"], 0.012, 3))
pc.append(kutu("Yelek_Arka", (cx - gen / 2, y1 + 0.005, alt), (cx + gen / 2, y1 + 0.045, ust + 0.02), M["yelek"], 0.012, 3))
for s in (-1, 1):   # omuz askıları + yan kumarbent
    xs = cx + s * gen * 0.32
    pc.append(kutu(f"Yelek_Aski{s}", (xs - 0.035, y0 - 0.02, ust - 0.02), (xs + 0.035, y1 + 0.02, ust + 0.025), M["yelek"], 0.008))
    xk = x0 - 0.012 if s < 0 else x1 + 0.012
    pc.append(kutu(f"Yelek_Kumarbent{s}", (min(xk, xk + s * 0.03), y0 + 0.01, alt + 0.01), (max(xk, xk + s * 0.03), y1 - 0.01, alt + 0.2), M["yelek"], 0.008))
for r in range(3):   # MOLLE şeritleri (ön alt)
    z = alt + 0.03 + r * 0.035
    pc.append(kutu(f"MOLLE{r}", (cx - gen / 2 + 0.01, y0 - 0.052, z), (cx + gen / 2 - 0.01, y0 - 0.045, z + 0.022), M["serit"], 0.002))
for i in range(3):   # şarjör cepleri (tüfek ×3)
    xm = cx + (i - 1) * 0.075
    pc.append(kutu(f"SarjorCep{i}", (xm - 0.033, y0 - 0.095, alt + 0.01), (xm + 0.033, y0 - 0.05, alt + 0.17), M["yelek"], 0.01))
    pc.append(kutu(f"SarjorKapak{i}", (xm - 0.035, y0 - 0.1, alt + 0.15), (xm + 0.035, y0 - 0.048, alt + 0.185), M["serit"], 0.008))
pc.append(kutu("YonetimCebi", (cx - 0.09, y0 - 0.07, alt + 0.2), (cx + 0.09, y0 - 0.045, alt + 0.29), M["yelek"], 0.01))   # göğüs: VANTA paneli
pc.append(kutu("TelsizCep", (x0 + 0.02, y0 - 0.07, ust - 0.16), (x0 + 0.09, y0 - 0.03, ust - 0.02), M["yelek"], 0.01))
pc.append(kutu("Telsiz", (x0 + 0.035, y0 - 0.09, ust - 0.05), (x0 + 0.075, y0 - 0.05, ust + 0.06), M["plastik"], 0.006))
pc.append(kutu("IFAK", (cx - 0.08, y1 + 0.045, alt), (cx + 0.08, y1 + 0.1, alt + 0.12), M["yelek"], 0.012))   # sırt ilk yardım
pc.append(kutu("Turnike", (x1 - 0.06, y0 - 0.07, ust - 0.12), (x1 - 0.02, y0 - 0.03, ust - 0.01), (0.6, 0.05, 0.05) and M["plastik"], 0.006))
for o in pc: kemige_bagla(o, "Bip01 Spine2")
# VANTA göğüs ve sırt yazısı (harf dokusu)
harf = dokulu("VANTA_Yama", LOGO + "harf_renk.png", None, 0.6)
def yama(ad, merkez, gen_, normal_y, kemik):
    bpy.ops.mesh.primitive_plane_add(size=1, location=merkez); o = bpy.context.object; o.name = ad
    o.scale = (gen_, gen_ * 640 / 4096 / 0.875 * 1.0, 1); o.rotation_euler = (math.radians(90 if normal_y < 0 else -90), 0, 0 if normal_y < 0 else math.radians(180))
    o.data.materials.append(harf); kemige_bagla(o, kemik); return o
yama("Yama_Gogus", (cx, y0 - 0.0715, alt + 0.245), 0.15, -1, "Bip01 Spine2")
yama("Yama_Sirt", (cx, y1 + 0.0465, ust - 0.09), 0.28, 1, "Bip01 Spine2")

# ------------------------------------------------------------------ KEMER + bacak tabanca kılıfı + dizlikler
GOMLEK_P = pozlu_noktalar(pantolon); xp0, xp1, yp0, yp1 = kesit(pel.z - 0.02, pel.z + 0.06); GOMLEK_P = pozlu_noktalar(gomlek)
kemer = [kutu("Kemer_On", (xp0 - 0.01, yp0 - 0.02, pel.z), (xp1 + 0.01, yp0 + 0.005, pel.z + 0.05), M["serit"], 0.006),
         kutu("Kemer_Arka", (xp0 - 0.01, yp1 - 0.005, pel.z), (xp1 + 0.01, yp1 + 0.02, pel.z + 0.05), M["serit"], 0.006),
         kutu("Kemer_Toka", (cx - 0.03, yp0 - 0.03, pel.z + 0.005), (cx + 0.03, yp0 - 0.018, pel.z + 0.045), M["toka"], 0.004),
         kutu("Kemer_SolYan", (xp0 - 0.02, yp0, pel.z), (xp0 + 0.0, yp1, pel.z + 0.05), M["serit"], 0.004),
         kutu("Kemer_SagYan", (xp1, yp0, pel.z), (xp1 + 0.02, yp1, pel.z + 0.05), M["serit"], 0.004)]
for o in kemer: kemige_bagla(o, "Bip01 Pelvis")
th = kemik_bas("Bip01 R Thigh"); kn = kemik_bas("Bip01 R Calf")
kilif = kutu("Kilif", (th.x - 0.05 if th.x > 0 else th.x - 0.11, th.y - 0.04, th.z - 0.26), (th.x + 0.11 if th.x > 0 else th.x + 0.05, th.y + 0.05, th.z - 0.05), M["plastik"], 0.012)
kilif.location.x += 0.08 * (1 if th.x > cx else -1); kemige_bagla(kilif, "Bip01 R Thigh")
for s in ("L", "R"):
    k_ = kemik_bas(f"Bip01 {s} Calf")
    d = kutu(f"Dizlik{s}", (k_.x - 0.055, k_.y - 0.11, k_.z - 0.06), (k_.x + 0.055, k_.y - 0.055, k_.z + 0.07), M["plastik"], 0.02, 3)
    kemige_bagla(d, f"Bip01 {s} Calf")

# ------------------------------------------------------------------ KASK (yüksek kesim, NVG yuvası, raylar, kulaklık)
bas = kemik_bas("Bip01 Head")
hb = pozlu_noktalar(govde)
zt = max(p.z for p in hb); hx = (min(p.x for p in hb) + max(p.x for p in hb)) / 2; hy = (min(p.y for p in hb) + max(p.y for p in hb)) / 2
r = 0.125
bpy.ops.mesh.primitive_uv_sphere_add(segments=48, ring_count=24, radius=r, location=(hx, hy + 0.01, zt - r + 0.025))
kask = bpy.context.object; kask.name = "Kask"; kask.scale = (0.92, 1.05, 0.95)
bpy.ops.object.transform_apply(scale=True)
bm = bmesh.new(); bm.from_mesh(kask.data)
z_kes = zt - 0.085; bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z + kask.location.z < z_kes and not (v.co.y + kask.location.y > hy + 0.02)], context="VERTS")   # yüksek kesim: kulak bölgesi açık
bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z + kask.location.z < zt - 0.15], context="VERTS")
bm.to_mesh(kask.data); bm.free(); kask.data.materials.append(M["kask"])
sl = kask.modifiers.new("Kabuk", "SOLIDIFY"); sl.thickness = 0.012; kask.modifiers.new("Yumusak", "SUBSURF").levels = 1
for p in kask.data.polygons: p.use_smooth = True
parcalar = [kask]
for s in (-1, 1):   # yan raylar + kulaklık (aktif kulaklık)
    xr = hx + s * r * 0.93
    parcalar.append(kutu(f"Ray{s}", (xr - 0.008, hy - 0.06, zt - 0.075), (xr + 0.008, hy + 0.07, zt - 0.05), M["ray"], 0.003))
    parcalar.append(kutu(f"Kulaklik{s}", (xr - 0.035 * (s > 0) - 0.005, hy - 0.04, zt - 0.17), (xr + 0.035 * (s < 0) + 0.005, hy + 0.04, zt - 0.08), M["plastik"], 0.015, 3))
parcalar.append(kutu("NVG_Yuva", (hx - 0.03, hy - r * 1.05 - 0.02, zt - 0.06), (hx + 0.03, hy - r * 1.05 + 0.015, zt - 0.02), M["nvg"], 0.006))
parcalar.append(kutu("Kask_Kayis", (hx - 0.11, hy - 0.01, zt - 0.22), (hx + 0.11, hy + 0.005, zt - 0.205), M["serit"], 0.002))
parcalar.append(kutu("Kask_IR", (hx - 0.02, hy + r * 0.95, zt - 0.03), (hx + 0.02, hy + r * 0.95 + 0.012, zt - 0.005), M["plastik"], 0.003))
for o in parcalar: kemige_bagla(o, "Bip01 Head")

# ------------------------------------------------------------------ kol armaları (işleme): iki üst kola
for s in ("L", "R"):
    a = kemik_bas(f"Bip01 {s} UpperArm"); b = kemik_bas(f"Bip01 {s} Forearm")
    c = a + (b - a) * 0.3; disa = Vector((c.x - cx, 0, 0)).normalized()
    yak = [(p - c).dot(disa) for p in KOL_P if abs((p - c).dot((b - a).normalized())) < 0.02 and (p - c).dot(disa) > 0]
    en_uc = max(yak) if yak else 0.06
    bpy.ops.mesh.primitive_plane_add(size=0.095, location=c + disa * (en_uc + 0.006))
    o = bpy.context.object; o.name = f"Arma_{s}"
    o.rotation_euler = Vector(disa).to_track_quat("Z", "Y").to_euler(); o.data.materials.append(M["arma"]); kemige_bagla(o, f"Bip01 {s} UpperArm")
    o.rotation_euler = o.rotation_euler   # (bağlandıktan sonra dünya yönü korunur)

# ------------------------------------------------------------------ poz (kollar aşağı, hafif silah tutuşu yok) + stüdyo + çizim
bpy.ops.mesh.primitive_plane_add(size=30); zemin = bpy.context.object
zm = bpy.data.materials.new("Studyo"); zm.use_nodes = True; next(x for x in zm.node_tree.nodes if x.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.18, 0.18, 0.19, 1); zemin.data.materials.append(zm)
w = bpy.data.worlds.new("W"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.05, 0.055, 0.06, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.6
def alan(ad, konum, guc, boy, renk=(1, 1, 1)):
    l = bpy.data.lights.new(ad, "AREA"); l.energy = guc; l.size = boy; l.color = renk
    o = bpy.data.objects.new(ad, l); sc.collection.objects.link(o); o.location = konum
    o.rotation_euler = (Vector((0, 0, 1.0)) - Vector(konum)).to_track_quat("-Z", "Y").to_euler()
alan("Anahtar", (-2.2, -2.6, 2.8), 160, 2.0, (1, 0.96, 0.9)); alan("Dolgu", (2.6, -2.0, 1.6), 45, 3.0, (0.85, 0.9, 1)); alan("Kontur", (0.5, 3.0, 2.6), 140, 1.5)
cd = bpy.data.cameras.new("Kam"); cd.lens = 70; co = bpy.data.objects.new("Kam", cd); sc.collection.objects.link(co); sc.camera = co
sc.render.engine = "CYCLES"; sc.cycles.samples = ORNEK; sc.cycles.use_denoising = True; sc.render.resolution_x = 1100; sc.render.resolution_y = 1400
sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"
hedef = Vector((cx, (y0 + y1) / 2, 1.0))
for ad, aci in (("on", -25), ("arka", 160), ("yan", 85)):
    a_ = math.radians(aci); co.location = hedef + Vector((math.sin(a_) * 4.2, -math.cos(a_) * 4.2, 0.35))
    co.rotation_euler = (hedef - co.location).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = os.path.join(OUT, f"taktik_{DESEN}_{ad}.png"); bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, f"taktik_{DESEN}.blend"))
print("@@BITTI")
