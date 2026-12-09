# Terion Technology stüdyo introsu v2 — gerçek ölçek (metre), gerçek PBR modeller (CC-BY): Magpul PMAG 30 (Diamonddogkz),
# 5.56×45 NATO mermi (pedrobelthori), mermi dolum tezgâhı (hippostance). Mermi diplerinde "TERION TECHNOLOGY" damgası.
# Akış (24 kare/sn, 132 kare): karanlık + pus → mermiler tek tek şarjöre basılır (tık) → şarjör tezgâha vurulur (tak), toz kalkar → logo (2B, birleştirmede).
# blender -b --factory-startup -P studyo_intro2.py -- <cikti.blend> [ornek=96]
import bpy, bmesh, math, sys, os, random
import numpy as np
from mathutils import Vector, Matrix
A = sys.argv[sys.argv.index("--") + 1:]; CIK = A[0]; ORNEK = int(A[1]) if len(A) > 1 else 96
KOK = "/home/user/Hasan/bodycam/"; MD = KOK + "Assets/Fab/Vanta/intro/model/"; DD = KOK + "Assets/Vanta/Logo/terion_dipdamga_"
random.seed(7); bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
FPS = 24; SON = 266; SARJOR_F = 108; TAK_F = 124; LOGO_F = 140   # 1–107 makro doldurma, 108–139 şarjör yuvası (klik), 140 ateş → logo
VARYANT = os.environ.get("VARYANT", "A")   # A: ateş sesi → logo · B: ateş anında ağır çekim boş kovan (damga ışığı yakalar) → logo
KOVAN_F = LOGO_F
if VARYANT == "B": LOGO_F = KOVAN_F + 36; SON = LOGO_F + 126
def ice_al(yol):
    once = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=yol)
    yeni = [o for o in bpy.data.objects if o not in once]
    for o in [o for o in yeni if o.type == "MESH" and o.name.startswith(("Cube", "Plane"))]: yeni.remove(o); bpy.data.objects.remove(o)
    bpy.context.view_layer.update(); return yeni
def dondur_uygula(objs):
    """hiyerarşiyi düzleştir: her ağın dünya dönüşümü veriye işlenir, ebeveynler silinir"""
    agl = [o for o in objs if o.type == "MESH"]
    for o in agl:
        mw = o.matrix_world.copy(); o.parent = None; o.data = o.data.copy(); o.data.transform(mw); o.matrix_world = Matrix.Identity(4)
    for o in objs:
        if o.type != "MESH": bpy.data.objects.remove(o)
    return agl
# ---------------------------------------------------------------- mermi şablonu (ekseni +Y, dip yüzü y=0'da, kameraya bakar)
M = dondur_uygula(ice_al(MD + "mermi556_a/scene.gltf"))
kovan = next(o for o in M if o.name.startswith("Cartridge_02_low_")); cekirdek = next(o for o in M if o.name.startswith("Projectile_02_low_"))
for o in M:
    if o not in (kovan, cekirdek): bpy.data.objects.remove(o)
co_k = np.array([v.co for v in kovan.data.vertices]); cap_model = np.ptp(co_k[:, 1]); s = 0.0096 / cap_model   # gerçek dip çapı 9,6 mm
x0 = co_k[:, 0].min(); yc = (co_k[:, 1].min() + co_k[:, 1].max()) / 2; zc = (co_k[:, 2].min() + co_k[:, 2].max()) / 2
T = Matrix.Rotation(math.radians(90), 4, "Z") @ Matrix.Scale(s, 4) @ Matrix.Translation((-x0, -yc, -zc))   # model +X → +Y
for o in (kovan, cekirdek): o.data.transform(T)
# dip damgası diski: dip yüzünün hemen önünde (−Y), kenara kadar değil (çevre oluğu görünür kalsın)
def dip_malz():
    m = bpy.data.materials.new("DipDamga"); nt = m.node_tree; p = nt.nodes["Principled BSDF"]; L = nt.links
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(DD + "renk.png", check_existing=True)
    h = nt.nodes.new("ShaderNodeTexImage"); h.image = bpy.data.images.load(DD + "yukseklik.png", check_existing=True); h.image.colorspace_settings.name = "Non-Color"
    b = nt.nodes.new("ShaderNodeBump"); b.inputs["Strength"].default_value = 1.0; b.inputs["Distance"].default_value = 0.0005; L.new(h.outputs[0], b.inputs["Height"]); L.new(b.outputs[0], p.inputs["Normal"])
    cr = nt.nodes.new("ShaderNodeMapRange"); cr.inputs["From Min"].default_value = 0.36; cr.inputs["From Max"].default_value = 0.5; L.new(h.outputs[0], cr.inputs["Value"])
    # doku rengi çok doygun sarı → eskimiş pirinç: doygunluk ve parlaklık düşürülür, lekeler eklenir
    hs = nt.nodes.new("ShaderNodeHueSaturation"); hs.inputs["Saturation"].default_value = 0.72; hs.inputs["Value"].default_value = 0.62; L.new(t.outputs[0], hs.inputs["Color"])
    lk = nt.nodes.new("ShaderNodeTexNoise"); lk.inputs["Scale"].default_value = 260; lk.inputs["Detail"].default_value = 6; lk.inputs["Roughness"].default_value = 0.7
    lr = nt.nodes.new("ShaderNodeMapRange"); lr.inputs["From Min"].default_value = 0.45; lr.inputs["From Max"].default_value = 0.75; lr.inputs["To Min"].default_value = 1.0; lr.inputs["To Max"].default_value = 0.55; L.new(lk.outputs["Fac"], lr.inputs["Value"])
    lm = nt.nodes.new("ShaderNodeMix"); lm.data_type = "RGBA"; lm.blend_type = "MULTIPLY"; lm.inputs["Factor"].default_value = 1.0; L.new(hs.outputs[0], lm.inputs["A"]); L.new(lr.outputs["Result"], lm.inputs["B"])
    mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.inputs["A"].default_value = (0.06, 0.035, 0.015, 1); L.new(lm.outputs["Result"], mx.inputs["B"]); L.new(cr.outputs["Result"], mx.inputs["Factor"]); L.new(mx.outputs["Result"], p.inputs["Base Color"])
    n1 = nt.nodes.new("ShaderNodeTexNoise"); n1.inputs["Scale"].default_value = 900; n1.inputs["Detail"].default_value = 8
    rr = nt.nodes.new("ShaderNodeMapRange"); rr.inputs["To Min"].default_value = 0.28; rr.inputs["To Max"].default_value = 0.6; L.new(n1.outputs["Fac"], rr.inputs["Value"])
    inv = nt.nodes.new("ShaderNodeMath"); inv.operation = "SUBTRACT"; inv.inputs[0].default_value = 1.0; L.new(cr.outputs["Result"], inv.inputs[1])
    mm = nt.nodes.new("ShaderNodeMath"); mm.operation = "MULTIPLY_ADD"; mm.inputs[1].default_value = 0.4; L.new(inv.outputs[0], mm.inputs[0]); L.new(rr.outputs["Result"], mm.inputs[2]); L.new(mm.outputs[0], p.inputs["Roughness"])
    p.inputs["Metallic"].default_value = 1.0; return m
bm = bmesh.new(); r = 0.0096 * 0.40; seg = 64; c = bm.verts.new((0, 0, 0)); vs = [bm.verts.new((r * math.cos(2 * math.pi * i / seg), 0, r * math.sin(2 * math.pi * i / seg))) for i in range(seg)]
for i in range(seg): bm.faces.new((c, vs[i], vs[(i + 1) % seg]))
uv = bm.loops.layers.uv.new()
for f in bm.faces:
    for l in f.loops: l[uv].uv = (0.5 + l.vert.co.x / r * 0.5, 0.5 + l.vert.co.z / r * 0.5)
me = bpy.data.meshes.new("Dip"); bm.to_mesh(me); bm.free(); me.materials.append(dip_malz())
dip_y = min(v.co.y for v in kovan.data.vertices)
SABLON = [kovan.data, cekirdek.data, me]
for o in (kovan, cekirdek): bpy.data.objects.remove(o)
def mermi(ad):
    kok = bpy.data.objects.new(ad, None); sc.collection.objects.link(kok); parcalar = []
    for i, d in enumerate(SABLON):
        o = bpy.data.objects.new(f"{ad}_{i}", d); sc.collection.objects.link(o); o.parent = kok; parcalar.append(o)
        if i == 2: o.location.y = dip_y - 0.00006
    for o in parcalar[:2] + parcalar[2:]: pass
    kok.rotation_euler.y = random.uniform(-0.6, 0.6)   # damga yönü mermiden mermiye farklı
    return kok, parcalar
# ---------------------------------------------------------------- tezgâh (ortam)
# (tezgâh yok: sahne karanlıkta, yalnız şarjör ve mermiler)
# ---------------------------------------------------------------- şarjör: ağız y=0 → yukarı, ön (+x) → +Y
PM = dondur_uygula(ice_al(MD + "pmag30/scene.gltf")); sarjor = next(o for o in PM if o.name.startswith("AR_Pmag_30_Pmag_30_0"))
for o in PM:
    if o is not sarjor: bpy.data.objects.remove(o)
R = Matrix(((0, 0, -1, 0), (1, 0, 0, 0), (0, -1, 0, 0), (0, 0, 0, 1)))
sarjor.data.transform(R); cs = np.array([v.co for v in sarjor.data.vertices])
ust_z = cs[:, 2].max(); alt_z = cs[:, 2].min()
ust = cs[cs[:, 2] > ust_z - 0.004]; sx, sy = (ust[:, 0].min() + ust[:, 0].max()) / 2, ust[:, 1].min()
YUK = 0.19   # şarjör ağzı tezgâhın 19 cm üstünde (tezgâha dik duruyor)
sarjor.data.transform(Matrix.Translation((-sx, -sy, -alt_z)))
sarjor.location = (0, 0, 0); SAG = ust_z - alt_z
print("@@SARJOR yükseklik", round(SAG, 4), "ağız y", round(sy, 4))
# ---------------------------------------------------------------- mermi yığını
D = 0.0096; XK = 0.00245; DZ = math.sqrt(D ** 2 - (2 * XK) ** 2) + 0.0002   # çapraz temas, iç içe yok
UST_MERKEZ = SAG - 0.0028   # üstteki mermi dudakların arasında, yarısı dışarıda
Y_DIP = 0.0045               # dip yüzleri şarjör arka duvarının biraz önünde
def konum(n, adet): return Vector(((1 if n % 2 == 0 else -1) * XK, Y_DIP, UST_MERKEZ - (adet - 1 - n) * DZ))
BAS = 5; OLAY = [34, 58, 82, 104]; SURE = 9
mer = [mermi(f"M{n}") for n in range(BAS + len(OLAY))]
def an(o, f, p): o.location = p; o.keyframe_insert("location", frame=f)
def gizli(o, parcalar, f, deger):
    for x in parcalar: x.hide_render = deger; x.keyframe_insert("hide_render", frame=f)
adet = BAS
for n in range(BAS): an(mer[n][0], 1, konum(n, adet))
for n in range(BAS, len(mer)): an(mer[n][0], 1, konum(n, n + 1) + Vector((0, 0.03, 0.03))); gizli(*mer[n], 1, True)
for k, f in enumerate(OLAY):
    n = BAS + k; o, par = mer[n]; h = konum(n, adet + 1)
    gizli(o, par, f - SURE, False)
    an(o, f - SURE, h + Vector((0, 0.028, 0.022))); an(o, f - 3, h + Vector((0, 0.004, 0.006))); an(o, f, h)
    for m in range(n): an(mer[m][0], f - 3, konum(m, adet)); an(mer[m][0], f, konum(m, adet + 1) + Vector((0, 0, -0.0007))); an(mer[m][0], f + 3, konum(m, adet + 1))
    adet += 1
VUR = 999   # (tezgâha vurma kaldırıldı)
# ---------------------------------------------------------------- ortam aksesuarları: tezgâhta yatan birkaç mermi
# ---------------------------------------------------------------- toz / pus (hacim): sürekli hafif pus + vuruşta kalkan toz
dm = bpy.data.materials.new("Pus"); nt = dm.node_tree; nt.nodes.remove(nt.nodes["Principled BSDF"]); L = nt.links
vol = nt.nodes.new("ShaderNodeVolumePrincipled"); L.new(vol.outputs[0], nt.nodes["Material Output"].inputs["Volume"])
tc = nt.nodes.new("ShaderNodeTexCoord"); mp = nt.nodes.new("ShaderNodeMapping"); nz = nt.nodes.new("ShaderNodeTexNoise"); nz.noise_dimensions = "4D"
nz.inputs["Scale"].default_value = 9; nz.inputs["Detail"].default_value = 6; L.new(tc.outputs["Object"], mp.inputs["Vector"]); L.new(mp.outputs[0], nz.inputs["Vector"])
mp.inputs["Location"].keyframe_insert("default_value", frame=1); mp.inputs["Location"].default_value = (0, 0, -0.35); mp.inputs["Location"].keyframe_insert("default_value", frame=SON)
nz.inputs["W"].keyframe_insert("default_value", frame=1); nz.inputs["W"].default_value = 1.5; nz.inputs["W"].keyframe_insert("default_value", frame=SON)
cr = nt.nodes.new("ShaderNodeMapRange"); cr.inputs["From Min"].default_value = 0.55; cr.inputs["From Max"].default_value = 0.85; L.new(nz.outputs["Fac"], cr.inputs["Value"])
yog = nt.nodes.new("ShaderNodeMath"); yog.operation = "MULTIPLY"; L.new(cr.outputs["Result"], yog.inputs[0]); L.new(yog.outputs[0], vol.inputs["Density"])
yog.inputs[1].default_value = 0.9; yog.inputs[1].keyframe_insert("default_value", frame=1); yog.inputs[1].keyframe_insert("default_value", frame=TAK_F)
yog.inputs[1].default_value = 5.0; yog.inputs[1].keyframe_insert("default_value", frame=TAK_F + 4); yog.inputs[1].default_value = 1.8; yog.inputs[1].keyframe_insert("default_value", frame=SON)
vol.inputs["Color"].default_value = (0.8, 0.78, 0.76, 1)
bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0.02, 0.12)); pus = bpy.context.object; pus.name = "Pus"; pus.scale = (0.5, 0.5, 0.26); pus.data.materials.append(dm)
# ---------------------------------------------------------------- ışık
def isik(ad, tip, konum, hedef, guc, renk, boy=0.05, aci=40):
    l = bpy.data.lights.new(ad, tip); l.energy = guc; l.color = renk
    if tip == "AREA": l.size = boy
    if tip == "SPOT": l.spot_size = math.radians(aci); l.spot_blend = 0.5; l.shadow_soft_size = boy
    o = bpy.data.objects.new(ad, l); sc.collection.objects.link(o); o.location = konum
    o.rotation_euler = (Vector(hedef) - Vector(konum)).to_track_quat("-Z", "Y").to_euler(); return o
H = Vector((0, 0.01, SAG))
isik("Lamba", "SPOT", (-0.3, -0.1, SAG + 0.2), H, 10, (1.0, 0.8, 0.6), 0.04, 22)        # kısık, dar ana ışık: sert gölge
isik("Kontur", "AREA", (0.2, 0.3, SAG + 0.08), H, 5.5, (1.0, 0.05, 0.03), 0.1)            # kırmızı kontur (sağ arka)
isik("Kontur2", "AREA", (-0.22, 0.25, SAG + 0.02), H, 2.8, (1.0, 0.07, 0.04), 0.1)           # kırmızı kontur (sol arka)
isik("ArkaPus", "SPOT", (0.0, 0.9, SAG + 0.45), (0, 0.2, SAG - 0.05), 26, (0.9, 0.04, 0.03), 0.2, 50)   # arkada kırmızı → siyah pus geçişi
isik("Yansima", "AREA", (-0.2, -0.45, SAG + 0.12), H, 0.55, (1.0, 0.62, 0.42), 0.5)   # zayıf, kırmızımsı: damga silik okunur, ortama ait    # damga okunsun diye dip yüzlerine yumuşak yansıma
# arka planda odak dışı küçük ışıklar (bokeh): atölyenin uzak lambaları
for i in range(9):
    em = bpy.data.materials.new(f"Bokeh{i}"); en = em.node_tree.nodes; en.remove(en["Principled BSDF"]); e = en.new("ShaderNodeEmission")
    e.inputs["Color"].default_value = random.choice([(1.0, 0.12, 0.06, 1), (1.0, 0.35, 0.12, 1), (0.9, 0.06, 0.04, 1)]); e.inputs["Strength"].default_value = random.uniform(3, 9)
    em.node_tree.links.new(e.outputs[0], en["Material Output"].inputs["Surface"])
    bpy.ops.mesh.primitive_uv_sphere_add(radius=random.uniform(0.006, 0.014), location=(random.uniform(-0.9, 0.9), random.uniform(1.2, 2.4), SAG + random.uniform(-0.25, 0.35)))
    bpy.context.object.data.materials.append(em); bpy.context.object.visible_shadow = False
w = bpy.data.worlds.new("W"); sc.world = w; w.node_tree.nodes["Background"].inputs[0].default_value = (0.012, 0.0015, 0.001, 1)   # çok koyu kırmızı ortam: metaller kırmızıyı yansıtır
# ---------------------------------------------------------------- kamera: 100 mm makro, f/2.8, dip yüzlerine arkadan bakış; vuruşta hafif sarsıntı
cd = bpy.data.cameras.new("K"); cd.lens = 100; cd.sensor_width = 36; cd.dof.use_dof = True; cd.dof.aperture_fstop = 2.8; cd.clip_start = 0.005
cam = bpy.data.objects.new("K", cd); sc.collection.objects.link(cam); sc.camera = cam
hedef = konum(BAS + len(OLAY) - 1, BAS + len(OLAY))
odak = bpy.data.objects.new("Odak", None); sc.collection.objects.link(odak); odak.location = hedef + Vector((0, 0, -0.002)); cd.dof.focus_object = odak
for f, p in ((1, (0.01, -0.135, SAG + 0.028)), (SARJOR_F, (0.003, -0.108, SAG + 0.02)), (SON, (0.002, -0.104, SAG + 0.019))):
    cam.location = p; cam.rotation_euler = (hedef + Vector((0, 0, -0.004)) - Vector(p)).to_track_quat("-Z", "Y").to_euler()
    cam.keyframe_insert("location", frame=f); cam.keyframe_insert("rotation_euler", frame=f)
# ---------------------------------------------------------------- ŞARJÖR YUVASI ÇEKİMİ: yalnız silahın şarjör yuvası, şarjör aşağıdan oturur
RP = Vector((-3.0, 0.0, 1.0))
TF = dondur_uygula(ice_al(MD + "m4a4/scene.gltf"))
TUT = {0, 1, 2, 24, 30, 31}   # gövde yarıları, alt gövde, dipçik, gez/kurma kolu (dürbün, susturucu, sap, yedek şarjör atılır)
for i, o in enumerate(list(TF)):
    if i not in TUT: bpy.data.objects.remove(o)
    else: o.location = RP
YUVA = RP + Vector((-0.004, 0.058, 0.004))          # şarjör yuvası ağzı (modelin kendi şarjörünün üst merkezi)
s2 = bpy.data.objects.new("Sarjor2", sarjor.data); sc.collection.objects.link(s2); s2.rotation_euler.z = math.pi   # mermi uçları namluya (−Y)
ust_l = Vector((0, 0.031, SAG)); hedef_l = YUVA + Vector((0, -0.028, 0.058)) - Matrix.Rotation(math.pi, 3, "Z") @ ust_l   # yan görünümde ölçülen düzeltme: şarjör yuvanın içine ~3 cm girer
an(s2, 1, hedef_l + Vector((0, 0, -0.12))); an(s2, SARJOR_F, hedef_l + Vector((0, 0, -0.12)))
an(s2, TAK_F - 4, hedef_l + Vector((0, 0, -0.03))); an(s2, TAK_F, hedef_l + Vector((0, 0, 0.002))); an(s2, TAK_F + 2, hedef_l)   # klik: hafif aşıp yerine oturur
bpy.ops.mesh.primitive_cube_add(size=1, location=YUVA + Vector((0, 0, -0.05))); pus2 = bpy.context.object; pus2.name = "Pus2"; pus2.scale = (0.5, 0.6, 0.35); pus2.data.materials.append(dm)
isik("YuvaKontur", "AREA", YUVA + Vector((0.18, 0.2, 0.05)), YUVA, 4.5, (1.0, 0.05, 0.03), 0.1)
isik("YuvaKontur2", "AREA", YUVA + Vector((-0.2, 0.25, -0.1)), YUVA, 2.5, (1.0, 0.06, 0.04), 0.1)
isik("YuvaAna", "SPOT", YUVA + Vector((-0.3, -0.25, 0.25)), YUVA + Vector((0, 0, -0.01)), 9, (1.0, 0.8, 0.62), 0.03, 30)
isik("YuvaGovde", "AREA", YUVA + Vector((-0.25, -0.1, 0.3)), YUVA + Vector((0, 0, 0.06)), 3.5, (1.0, 0.85, 0.75), 0.25)   # alt/üst gövdeye yumuşak ışık
cd2 = bpy.data.cameras.new("K2"); cd2.lens = 100; cd2.dof.use_dof = True; cd2.dof.aperture_fstop = 2.8; cd2.clip_start = 0.005
co2 = bpy.data.objects.new("K2", cd2); sc.collection.objects.link(co2)
h2 = YUVA + Vector((0.0, -0.028, 0.01))   # yuva ağzı
for f, p in ((SARJOR_F, h2 + Vector((-0.42, -0.17, -0.07))), (LOGO_F - 1, h2 + Vector((-0.38, -0.155, -0.062)))):
    co2.location = p; co2.rotation_euler = (h2 - p).to_track_quat("-Z", "Y").to_euler(); co2.keyframe_insert("location", frame=f); co2.keyframe_insert("rotation_euler", frame=f)
cd2.dof.focus_distance = Vector((-0.40, -0.16, -0.066)).length
# ---------------------------------------------------------------- (B) AĞIR ÇEKİM BOŞ KOVAN: ateşle atılır, dönerek kameraya gelir
if VARYANT == "B":
    KP = Vector((6.0, 0.0, 1.0))
    kv = bpy.data.objects.new("BosKovan", None); sc.collection.objects.link(kv)
    for i, d_ in ((0, SABLON[0]), (2, SABLON[2])):
        o = bpy.data.objects.new(f"BosKovan_{i}", d_); sc.collection.objects.link(o); o.parent = kv
        if i == 2: o.location.y = dip_y - 0.00006
    for f, p_, r_ in ((KOVAN_F, (0.07, 0.24, 0.05), (0.3, 0.0, 0.6)), (KOVAN_F + 18, (0.004, 0.0, 0.0), (2.4, 0.4, 1.6)), (LOGO_F, (-0.06, -0.16, -0.09), (4.6, 0.9, 2.5))):
        kv.location = KP + Vector(p_); kv.rotation_euler = r_; kv.keyframe_insert("location", frame=f); kv.keyframe_insert("rotation_euler", frame=f)
    bpy.ops.mesh.primitive_cube_add(size=1, location=KP); pus3 = bpy.context.object; pus3.name = "Pus3"; pus3.scale = (0.7, 0.8, 0.5); pus3.data.materials.append(dm)
    isik("KovanKontur", "AREA", KP + Vector((0.15, 0.3, 0.1)), KP, 7, (1.0, 0.05, 0.03), 0.12)
    isik("KovanKontur2", "AREA", KP + Vector((-0.2, 0.25, -0.05)), KP, 3, (1.0, 0.06, 0.04), 0.12)
    isik("KovanAna", "SPOT", KP + Vector((-0.25, -0.2, 0.22)), KP, 7, (1.0, 0.82, 0.62), 0.02, 20)
    nf = isik("NamluAlevi", "POINT", KP + Vector((0.1, 0.35, 0.02)), KP, 0, (1.0, 0.5, 0.2), 0.05)
    for f, v in ((KOVAN_F - 1, 0), (KOVAN_F, 140), (KOVAN_F + 1, 60), (KOVAN_F + 3, 10), (KOVAN_F + 6, 0)):
        nf.data.energy = v; nf.data.keyframe_insert("energy", frame=f)
    cd4 = bpy.data.cameras.new("K4"); cd4.lens = 100; cd4.dof.use_dof = True; cd4.dof.aperture_fstop = 2.0; cd4.clip_start = 0.005
    co4 = bpy.data.objects.new("K4", cd4); sc.collection.objects.link(co4); co4.location = KP + Vector((0.0, -0.3, 0.0)); co4.rotation_euler = (KP - co4.location).to_track_quat("-Z", "Y").to_euler()
    cd4.dof.focus_distance = 0.3
# ---------------------------------------------------------------- LOGO ÇEKİMİ (3D): dumanın içinden Terion logosu
def malz(ad, renk, metal, puruz):
    m = bpy.data.materials.new(ad); p = m.node_tree.nodes["Principled BSDF"]
    p.inputs["Base Color"].default_value = (*renk, 1); p.inputs["Metallic"].default_value = metal; p.inputs["Roughness"].default_value = puruz; return m
import json
LJ = json.load(open(KOK + "Assets/Vanta/Logo/terion_logo_kontur.json")); LP = Vector((3.0, 0.0, 1.0))
def logo_parca(ad, poligonlar, mlz, kalin, pah):
    cu = bpy.data.curves.new(ad, "CURVE"); cu.dimensions = "2D"; cu.fill_mode = "BOTH"; cu.extrude = kalin; cu.bevel_depth = pah; cu.bevel_resolution = 2
    for pl in poligonlar:
        sp = cu.splines.new("POLY"); sp.points.add(len(pl) - 1)
        for i, (x, y) in enumerate(pl): sp.points[i].co = (x, y, 0, 1)
        sp.use_cyclic_u = True
    o = bpy.data.objects.new(ad, cu); sc.collection.objects.link(o); cu.materials.append(mlz)
    o.location = LP; o.rotation_euler = (math.radians(90), 0, 0); return o
LB = malz("LogoMetal", (0.86, 0.85, 0.83), 1.0, 0.3)
nt = LB.node_tree; pb = nt.nodes["Principled BSDF"]; tc = nt.nodes.new("ShaderNodeTexCoord"); mp_ = nt.nodes.new("ShaderNodeMapping"); mp_.inputs["Scale"].default_value = (4000, 60, 60)
L = nt.links; L.new(tc.outputs["Object"], mp_.inputs["Vector"]); nzb = nt.nodes.new("ShaderNodeTexNoise"); nzb.inputs["Detail"].default_value = 3; L.new(mp_.outputs[0], nzb.inputs["Vector"])
mr = nt.nodes.new("ShaderNodeMapRange"); mr.inputs["To Min"].default_value = 0.22; mr.inputs["To Max"].default_value = 0.42; L.new(nzb.outputs["Fac"], mr.inputs["Value"]); L.new(mr.outputs["Result"], pb.inputs["Roughness"])   # fırçalanmış metal
LK = malz("LogoKirmizi", (0.35, 0.006, 0.006), 0.1, 0.3)
pk = LK.node_tree.nodes["Principled BSDF"]; pk.inputs["Emission Color"].default_value = (1.0, 0.012, 0.008, 1)
for f, v in ((1, 0.0), (LOGO_F + 18, 0.0), (LOGO_F + 50, 1.3), (LOGO_F + 54, 1.0), (LOGO_F + 58, 1.2), (SON, 1.1)):
    pk.inputs["Emission Strength"].default_value = v; pk.inputs["Emission Strength"].keyframe_insert("default_value", frame=f)
logo_parca("LogoBeyaz", LJ["beyaz"], LB, 0.003, 0.00022); logo_parca("LogoKirmizi", LJ["kirmizi"], LK, 0.0034, 0.00022)
# logo dumanı: önünden süzülen, yavaş açılan
ld = bpy.data.materials.new("LogoDuman"); nt = ld.node_tree; nt.nodes.remove(nt.nodes["Principled BSDF"]); L = nt.links
lv = nt.nodes.new("ShaderNodeVolumePrincipled"); L.new(lv.outputs[0], nt.nodes["Material Output"].inputs["Volume"]); lv.inputs["Color"].default_value = (0.5, 0.48, 0.48, 1)
tc2 = nt.nodes.new("ShaderNodeTexCoord"); mp2 = nt.nodes.new("ShaderNodeMapping"); nz2 = nt.nodes.new("ShaderNodeTexNoise"); nz2.noise_dimensions = "4D"; nz2.inputs["Scale"].default_value = 3.5; nz2.inputs["Detail"].default_value = 7
L.new(tc2.outputs["Object"], mp2.inputs["Vector"]); L.new(mp2.outputs[0], nz2.inputs["Vector"])
mp2.inputs["Location"].default_value = (0, 0, 0); mp2.inputs["Location"].keyframe_insert("default_value", frame=LOGO_F)
mp2.inputs["Location"].default_value = (-0.45, 0.05, -0.12); mp2.inputs["Location"].keyframe_insert("default_value", frame=SON)   # sağdan sola süzülür, hafif yükselir
nz2.inputs["W"].keyframe_insert("default_value", frame=LOGO_F); nz2.inputs["W"].default_value = 1.0; nz2.inputs["W"].keyframe_insert("default_value", frame=SON)
cr2 = nt.nodes.new("ShaderNodeMapRange"); cr2.inputs["From Min"].default_value = 0.5; cr2.inputs["From Max"].default_value = 0.82; L.new(nz2.outputs["Fac"], cr2.inputs["Value"])
yg2 = nt.nodes.new("ShaderNodeMath"); yg2.operation = "MULTIPLY"; L.new(cr2.outputs["Result"], yg2.inputs[0]); L.new(yg2.outputs[0], lv.inputs["Density"])
for f, v in ((LOGO_F, 18.0), (LOGO_F + 10, 12.0), (LOGO_F + 45, 2.2), (LOGO_F + 80, 0.8), (SON, 0.5)):
    yg2.inputs[1].default_value = v; yg2.inputs[1].keyframe_insert("default_value", frame=f)
bpy.ops.mesh.primitive_cube_add(size=1, location=LP + Vector((0, -0.1, 0))); lduman = bpy.context.object; lduman.name = "LogoDuman"; lduman.scale = (0.9, 0.35, 0.5); lduman.data.materials.append(ld)
# logo ışıkları: arkadan kırmızı kontur, üstten süpüren parıltı ışığı, çok zayıf ön dolgu
isik("LogoKontur", "AREA", LP + Vector((0.35, 0.12, 0.12)), LP, 2.2, (1.0, 0.05, 0.03), 0.08)
isik("LogoKontur2", "AREA", LP + Vector((-0.4, 0.1, -0.05)), LP, 1.4, (1.0, 0.06, 0.04), 0.08)
sup = isik("LogoSupurme", "SPOT", LP + Vector((-0.35, -0.25, 0.35)), LP + Vector((-0.12, 0, 0)), 14, (1.0, 0.92, 0.86), 0.015, 16)
for f, h in ((LOGO_F + 30, LP + Vector((-0.16, 0, 0.02))), (SON, LP + Vector((0.17, 0, -0.01)))):   # ışık logonun üstünde soldan sağa kayar
    sup.rotation_euler = (h - sup.location).to_track_quat("-Z", "Y").to_euler(); sup.keyframe_insert("rotation_euler", frame=f)
ates = isik("AtesParlama", "POINT", LP + Vector((0.05, -0.25, -0.02)), LP, 0, (1.0, 0.55, 0.3), 0.05)
for f, v in ((LOGO_F - 1, 0), (LOGO_F, 0)):
    ates.data.energy = v; ates.data.keyframe_insert("energy", frame=f)
isik("LogoDolgu", "AREA", LP + Vector((0, -0.7, 0.18)), LP, 0.5, (1.0, 0.92, 0.86), 0.8)
cd3 = bpy.data.cameras.new("K3"); cd3.lens = 50; cd3.dof.use_dof = True; cd3.dof.aperture_fstop = 4.0
co3 = bpy.data.objects.new("K3", cd3); sc.collection.objects.link(co3)
for f, p in ((LOGO_F, LP + Vector((0.01, -0.86, 0.01))), (SON - 24, LP + Vector((0.0, -0.76, 0.005))), (SON, LP + Vector((0.0, -0.76, 0.005)))):   # son 1 sn kamera durur (düz logoya geçiş)
    co3.location = p; co3.rotation_euler = (LP - p).to_track_quat("-Z", "Y").to_euler(); co3.keyframe_insert("location", frame=f); co3.keyframe_insert("rotation_euler", frame=f)
cd3.dof.focus_distance = 0.8
sc.timeline_markers.new("makro", frame=1).camera = cam; sc.timeline_markers.new("yuva", frame=SARJOR_F).camera = co2; sc.timeline_markers.new("logo", frame=LOGO_F).camera = co3
if VARYANT == "B": sc.timeline_markers.new("kovan", frame=KOVAN_F).camera = co4
# son karede 3D logonun ekrandaki kutusu → düz logo birebir oraya oturtulur (birleştirmede)
from bpy_extras.object_utils import world_to_camera_view
sc.frame_set(SON); bpy.context.view_layer.update(); dg2 = bpy.context.evaluated_depsgraph_get(); ekran = []
for ad in ("LogoBeyaz", "LogoKirmizi"):
    o = bpy.data.objects[ad]; me_ = o.evaluated_get(dg2).to_mesh()
    for v in me_.vertices:
        w_ = o.matrix_world @ v.co
        if (w_ - LP).dot(Vector((0, -1, 0))) > 0.0015: ekran.append(world_to_camera_view(sc, co3, w_))   # yalnız ön yüz
    o.evaluated_get(dg2).to_mesh_clear()
xs_ = [e.x for e in ekran]; ys_ = [e.y for e in ekran]
json.dump({"kare": SON, "varyant": VARYANT, "logo_f": LOGO_F, "kovan_f": KOVAN_F, "tak_f": TAK_F, "x0": min(xs_), "x1": max(xs_), "y0": 1 - max(ys_), "y1": 1 - min(ys_)}, open(KOK + f"Assets/Fab/Vanta/intro/logo_ekran_{VARYANT}.json", "w"))
print("@@LOGO EKRAN", round(min(xs_), 4), round(max(xs_), 4), round(1 - max(ys_), 4), round(1 - min(ys_), 4))
sc.frame_set(1)
# ---------------------------------------------------------------- render
sc.frame_start, sc.frame_end = 1, SON; sc.render.fps = FPS
sc.render.engine = "CYCLES"; sc.cycles.samples = ORNEK; sc.cycles.use_adaptive_sampling = True; sc.cycles.adaptive_threshold = 0.02
sc.cycles.use_denoising = True; sc.cycles.denoiser = "OPENIMAGEDENOISE"; sc.cycles.device = "CPU"
sc.cycles.volume_step_rate = 2.0; sc.cycles.volume_max_steps = 96; sc.cycles.max_bounces = 8
sc.render.resolution_x = 1280; sc.render.resolution_y = 720
sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"; sc.view_settings.exposure = 0.0
sc.render.image_settings.file_format = "PNG"; sc.render.filepath = KOK + f"Assets/Fab/Vanta/intro/kare_{VARYANT}/intro_"
bpy.ops.wm.save_as_mainfile(filepath=CIK); print("@@INTRO2", CIK)
