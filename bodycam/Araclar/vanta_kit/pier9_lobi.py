# VANTA — Pier 9 iç mekân: LOBİ (zemin kat, çift yükseklik atriyum 24 × 16 × 8,4 m). Blender 5.3, başsız.
# Çalıştır: blender -b --factory-startup -P pier9_lobi.py -- <cikti.png> [kamera] [ornek] [genislik]
import bpy, math, os, sys, random
from mathutils import Vector
ARG = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
CIKTI = ARG[0] if ARG else "/tmp/lobi.png"; KAMERA = ARG[1] if len(ARG) > 1 else "giris"
ORNEK = int(ARG[2]) if len(ARG) > 2 else 64; GEN = int(ARG[3]) if len(ARG) > 3 else 1600
KOK = "/home/user/Hasan/bodycam/"; EK = KOK + "Assets/Vanta/Dokular/ekran/"; LOGO = KOK + "Assets/Vanta/Logo/"; IC = KOK + "Assets/Fab/Vanta/ic/"; PH = KOK + "Assets/Fab/Baskin/polyhaven/"
random.seed(4)
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
exec(open(KOK + "Araclar/vanta_kit/insanlar.py").read()); KOL_ACIKLIK = 0.18
exec(open(KOK + "Araclar/vanta_kit/ic_ortak.py").read())

def terrazzo(ad):
    """Cilalı koyu terrazzo: iki ölçekli taş kırığı (Voronoi), çok düşük pürüz → yansıma."""
    m = bpy.data.materials.new(ad); m.use_nodes = True; n = m.node_tree.nodes; L = m.node_tree.links; p = next(x for x in n if x.type == "BSDF_PRINCIPLED"); g = n.new("ShaderNodeNewGeometry")
    v = n.new("ShaderNodeTexVoronoi"); v.inputs["Scale"].default_value = 60; L.new(g.outputs["Position"], v.inputs[0])
    v2 = n.new("ShaderNodeTexVoronoi"); v2.inputs["Scale"].default_value = 220; L.new(g.outputs["Position"], v2.inputs[0])
    cr = n.new("ShaderNodeValToRGB"); cr.color_ramp.elements[0].color = (0.035, 0.037, 0.042, 1); cr.color_ramp.elements[1].color = (0.14, 0.135, 0.13, 1)
    cr.color_ramp.elements[0].position = 0.86; cr.color_ramp.elements[1].position = 0.93
    mx = n.new("ShaderNodeMath"); mx.operation = "MAXIMUM"; L.new(v.outputs["Color"], mx.inputs[0]); L.new(v2.outputs["Distance"], mx.inputs[1])
    L.new(v.outputs["Distance"], cr.inputs[0]); L.new(cr.outputs[0], p.inputs["Base Color"]); p.inputs["Roughness"].default_value = 0.12; return m
def tex_m(ad, yol, metal=0.0, puruz=0.4, alfa=True):
    m = bpy.data.materials.new(ad); m.use_nodes = True; n = m.node_tree.nodes; p = next(x for x in n if x.type == "BSDF_PRINCIPLED")
    t = n.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(yol, check_existing=True); m.node_tree.links.new(t.outputs[0], p.inputs["Base Color"])
    if alfa: m.node_tree.links.new(t.outputs[1], p.inputs["Alpha"])
    p.inputs["Metallic"].default_value = metal; p.inputs["Roughness"].default_value = puruz; return m
def ahsap_cita():
    m = bpy.data.materials.new("AhsapCita"); m.use_nodes = True; n = m.node_tree.nodes; L = m.node_tree.links; p = next(x for x in n if x.type == "BSDF_PRINCIPLED"); g = n.new("ShaderNodeNewGeometry")
    w = n.new("ShaderNodeTexWave"); w.inputs["Scale"].default_value = 3; w.inputs["Distortion"].default_value = 6; w.inputs["Detail"].default_value = 4; L.new(g.outputs["Position"], w.inputs[0])
    cr = n.new("ShaderNodeValToRGB"); cr.color_ramp.elements[0].color = (0.16, 0.085, 0.04, 1); cr.color_ramp.elements[1].color = (0.32, 0.18, 0.09, 1); L.new(w.outputs[0], cr.inputs[0]); L.new(cr.outputs[0], p.inputs["Base Color"])
    p.inputs["Roughness"].default_value = 0.5; return m
def mermer():
    m = bpy.data.materials.new("Mermer"); m.use_nodes = True; n = m.node_tree.nodes; L = m.node_tree.links; p = next(x for x in n if x.type == "BSDF_PRINCIPLED"); g = n.new("ShaderNodeNewGeometry")
    nz = n.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 1.2; nz.inputs["Detail"].default_value = 12; nz.inputs["Distortion"].default_value = 4; L.new(g.outputs["Position"], nz.inputs[0])
    cr = n.new("ShaderNodeValToRGB"); cr.color_ramp.elements[0].color = (0.72, 0.72, 0.7, 1); cr.color_ramp.elements[1].color = (0.9, 0.9, 0.88, 1); cr.color_ramp.elements[0].position = 0.45; cr.color_ramp.elements[1].position = 0.55
    L.new(nz.outputs[0], cr.inputs[0]); L.new(cr.outputs[0], p.inputs["Base Color"]); p.inputs["Roughness"].default_value = 0.15; return m
M.update(terrazzo=terrazzo("Terrazzo"), cita=ahsap_cita(), mermer=mermer(), granit=malz("GranitBanko", (0.03, 0.03, 0.033), 0.15, 0.1),
         muhur=tex_m("Muhur", LOGO + "tabela_renk.png", 0.75, 0.3), harf=tex_m("Harf", LOGO + "harf_renk.png", 1.0, 0.3), kakma=tex_m("Kakma", LOGO + "zemin_renk.png", 0.6, 0.25),
         yildiz=malz("YildizOyma", (0.08, 0.08, 0.085), 0.35))

X0, X1, Y0, Y1, HA = 0.0, 24.0, 0.0, 16.0, 8.4
kutu("Doseme", X0, Y0, -0.1, X1, Y1, 0, M["terrazzo"]); kutu("Tavan", X0, Y0, HA, X1, Y1, HA + 0.1, M["tavan"])
# ön cephe: köşke açılan cam giriş (x 8–16) + yanlarda dar yarık pencereler (dışarı gece)
kutu("OnDuvarSol", X0, Y0 - 0.3, 0, 8.0, Y0, HA, M["duvar"]); kutu("OnDuvarSag", 16.0, Y0 - 0.3, 0, X1, Y0, HA, M["duvar"]); kutu("OnDuvarUst", 8.0, Y0 - 0.3, 4.2, 16.0, Y0, HA, M["duvar"])
duzlem("GirisCam", (12.0, Y0 - 0.15, 2.1), (8.0, 4.2), (0, 1, 0), M["cam"])
for x in (10.0, 12.0, 14.0): kutu(f"GirisDikme{x}", x - 0.04, Y0 - 0.2, 0, x + 0.04, Y0 - 0.1, 4.2, M["celik"])
kutu("YanDuvarBati", X0 - 0.3, Y0, 0, X0, Y1, HA, M["mermer"]); kutu("YanDuvarDogu1", X1, Y0, 0, X1 + 0.3, 11.5, HA, M["duvar"]); kutu("YanDuvarDogu2", X1, 13.5, 0, X1 + 0.3, Y1, HA, M["duvar"]); kutu("YanDuvarDoguLento", X1, 11.5, 2.4, X1 + 0.3, 13.5, HA, M["duvar"])   # koridora kapı
# arka (kuzey): ahşap çıtalı LOGO DUVARI — arkadan aydınlatmalı metal mühür + VANTA + açılım
kutu("LogoDuvarArka", X0, Y1, 0, X1, Y1 + 0.3, HA, M["duvar"])
for i in range(0, 120):
    x = 4.0 + i * 0.135; kutu(f"Cita{i}", x, Y1 - 0.12, 0.0, x + 0.07, Y1, 6.2, M["cita"])
duzlem("LobiMuhur", (12.0, Y1 - 0.2, 4.3), (2.4, 2.4), (0, -1, 0), M["muhur"]); isik("MuhurHale", "POINT", (12.0, Y1 - 0.15, 4.3), 300, (1, 0.85, 0.65), boy=0.4)
o = duzlem("LobiVANTA", (12.0, Y1 - 0.2, 2.65), (3.6, 3.6 * 640 / 4096 / 0.875), (0, -1, 0), M["harf"])
isik("LogoDuvarYikama1", "SPOT", (12.0, Y1 - 3.0, HA - 0.2), 2200, (1, 0.86, 0.68), yon=(0, 0.45, -1), aci=55, boy=0.1)
# ANMA DUVARI (batı, mermer): görevde ölenler için oyulmuş yıldızlar (CIA anma duvarı geleneği)
for i in range(27):
    r_, c_ = divmod(i, 9); yx = 4.2 + c_ * 0.42; zz = 2.6 + r_ * 0.5
    bpy.ops.mesh.primitive_cylinder_add(vertices=5, radius=0.12, depth=0.02, location=(X0 + 0.005, yx, zz), rotation=(0, math.radians(90), 0)); bpy.context.object.data.materials.append(M["yildiz"])
o = duzlem("AnmaYazi", (X0 + 0.01, 5.9, 1.9), (2.6, 2.6 * 640 / 4096 / 0.875), (1, 0, 0), M["harf"])
isik("AnmaSpot", "SPOT", (2.5, 5.9, HA - 0.2), 900, (1, 0.9, 0.78), yon=(-0.55, 0, -1), aci=40, boy=0.05)
bayrak = malz("Bayrak", (0.03, 0.06, 0.15), 0.8)
silindir_ = lambda ad, x, y, z0, z1, r, m: (bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=z1 - z0, location=(x, y, (z0 + z1) / 2)), bpy.context.object.data.materials.append(m))
silindir_("BayrakDirek", 0.6, 9.8, 0, 3.4, 0.025, M["celik"]); kutu("BayrakKumas", 0.62, 9.8, 1.9, 0.66, 10.9, 3.3, bayrak)
# ASMA KAT GALERİSİ (1. kat seviyesi, cam korkuluk) — atriyumun doğu ve kuzey kenarı
kutu("GaleriDoseme", 17.0, 2.0, 4.0, X1, Y1, 4.2, M["duvar"]); kutu("GaleriKorkuluk", 16.95, 2.0, 4.2, 17.0, Y1 - 0.2, 5.3, M["cam"])
kutu("GaleriKupeste", 16.9, 2.0, 5.3, 17.05, Y1 - 0.2, 5.36, M["celik"])
for x in (6.0, 12.0, 18.0): kutu(f"Kolon{x}", x - 0.3, 5.0 - 0.3, 0, x + 0.3, 5.0 + 0.3, HA, M["mermer"]) if x != 12 else None
# GÜVENLİK HATTI: 5 turnike + cam kanatlar, yanlarda buzlu cam bölmeler
for i in range(5):
    x = 9.4 + i * 1.3; gltf(IC + "turnike/turnike.glb", (x, 5.8, 0), 0, boy=1.05)
kutu("GuvenlikBolmeSol", 1.0, 5.75, 0, 8.6, 5.85, 2.2, M["buzlu"]); kutu("GuvenlikBolmeSag", 15.4, 5.75, 0, 17.0, 5.85, 2.2, M["buzlu"])
# RESEPSİYON: granit + ahşap banko, iki monitör, görevli + nöbetçi
kutu("Banko", 8.5, 9.0, 0, 15.5, 10.0, 1.1, M["granit"], 0.02); kutu("BankoUst", 8.4, 8.9, 1.1, 15.6, 10.1, 1.15, M["cita"], 0.01)
kutu("BankoLed", 8.5, 8.98, 0.04, 15.5, 9.0, 0.08, M["led"])
for x in (10.5, 13.5): duzlem(f"BankoEkran{x}", (x, 9.75, 1.45), (0.55, 0.32), (0, -1, 0), ekran_m("pano" if x < 12 else "yuz", 4.0))
insan("Business_Female_02", (11.2, 10.6, 0), 180, "dur"); swat((14.5, 10.8, 0), 180, "VANTA_gece") if os.path.isdir(KOK + "Assets/Fab/SWATOperator/Karakter/Dokular/VANTA_gece") else None
# ZEMİN KAKMASI (pirinç mühür)
duzlem("ZeminMuhur", (12.0, 3.2, 0.003), (3.0, 3.0), (0, 0, 1), M["kakma"])
# BEKLEME ALANI: kanepeler + sehpa + bitki yerine heykelsi saksı
gltf(PH + "sofa_01/Sofa_01_2k.gltf", (3.2, 12.0, 0), 90, uz=2.2); gltf(PH + "sofa_01/Sofa_01_2k.gltf", (5.6, 12.0, 0), -90, uz=2.2)
kutu("Sehpa", 3.9, 11.4, 0, 4.9, 12.6, 0.42, M["granit"], 0.02)
# İNSANLAR: ziyaretçi, personel, nöbetçiler
insan("Business_Male_02", (11.5, 3.0, 0), 0, "yuru"); insan("Female_Adult_04", (13.4, 4.2, 0), 10, "dur")
insan("Male_Adult_06", (4.3, 11.0, 0), 180, "dur"); insan("Business_Male_02", (19.5, 11.0, 4.2), -90, "dur")
for (x, y, r) in ((8.0, 6.6, 20), (16.2, 6.6, -20)):
    if os.path.isdir(KOK + "Assets/Fab/SWATOperator/Karakter/Dokular/VANTA_gece"): swat((x, y, 0), r, "VANTA_gece")
# TAVAN: atriyumda asılı doğrusal LED'ler + gömme spotlar
for y in (3.0, 7.0, 11.0):
    kutu(f"AsiliLed{y}", 2.0, y - 0.04, 6.8, 22.0, y + 0.04, 6.84, M["led"]); isik(f"AsiliAlan{y}", "AREA", (12.0, y, 6.75), 600, (1, 0.92, 0.82), sx=20, sy=0.12)
for x in (4.0, 8.0, 16.0, 20.0):
    for y in (2.5, 13.5): isik(f"Gomme{x}{y}", "SPOT", (x, y, HA - 0.1), 220, (1, 0.88, 0.72), aci=45, boy=0.05)
dis = malz("DisGece", (0, 0, 0), 1.0, isima=(0.02, 0.035, 0.07), guc=1.0); duzlem("DisGeceOn", (12, -30, 10), (200, 60), (0, 1, 0), dis)
w = bpy.data.worlds.new("W"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.01, 0.012, 0.02, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.3
KAM = {"giris": ((12.0, 0.6, 1.7), (12.0, 16.0, 3.0), 20), "galeri": ((22.5, 2.6, 5.9), (6.0, 12.5, 1.4), 22), "anma": ((4.6, 4.4, 1.6), (0.0, 5.9, 2.8), 26),
       "resepsiyon": ((15.5, 4.0, 1.6), (11.0, 10.5, 1.6), 28)}
p, h, lens = KAM[KAMERA]
cd = bpy.data.cameras.new("K"); cd.lens = lens; co = bpy.data.objects.new("K", cd); sc.collection.objects.link(co); co.location = p
co.rotation_euler = (Vector(h) - Vector(p)).to_track_quat("-Z", "Y").to_euler(); sc.camera = co
sc.render.engine = "CYCLES"; sc.cycles.samples = ORNEK; sc.cycles.use_denoising = True; sc.cycles.denoiser = "OPENIMAGEDENOISE"
sc.render.resolution_x = GEN; sc.render.resolution_y = int(GEN * 9 / 16)
sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"; sc.view_settings.exposure = 0.3
# ------------------------------------------------------------------ yaşanmışlık: Poly Haven CC0 eşyalar
PHM = KOK + "Assets/Bodycam/Hazir/PolyHaven/"
def esya(ad, konum, rotz=0, boy=None, uz=None):
    yol = PHM + f"{ad}/{ad}.gltf"
    return gltf(yol, konum, rotz, boy=boy, uz=uz) if os.path.exists(yol) else None
random.seed(42)
for (x, y) in ((1.2, 1.2), (22.8, 1.2), (16.3, 9.5), (7.7, 9.5)): esya("potted_plant_02", (x, y, 0), random.uniform(0, 360), boy=1.5)
esya("security_camera_02", (1.0, 0.8, 6.3), -45, uz=0.4); esya("security_camera_02", (23.2, 15.2, 6.3), 135, uz=0.4)
esya("korean_fire_extinguisher_01", (23.6, 10.8, 0), -90, boy=0.6); esya("fire_alarm", (23.95, 10.8, 1.4), -90, boy=0.15)
esya("office_notepads", (10.0, 9.5, 1.15), 10, uz=0.28); esya("binder_notebook", (13.6, 9.5, 1.15), 80, uz=0.3)
esya("wall_clock", (12.0, 15.6, 6.9), 0, uz=0.6)
exec(open(KOK + "Araclar/vanta_kit/gercekcilik.py").read())   # fotoğraf dokular + kir/aşınma
exec(open(KOK + "Araclar/vanta_kit/disa_aktar.py").read())
sc.render.filepath = CIKTI; bpy.ops.render.render(write_still=True); print("@@BITTI", CIKTI)
