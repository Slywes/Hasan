# VANTA — Pier 9 odaları: brifing, cephanelik, Kenan'ın ofisi, sunucu odası. Blender 5.3, başsız.
# Çalıştır: blender -b --factory-startup -P pier9_odalar.py -- <cikti.png> <oda> [ornek] [genislik]
import bpy, math, os, sys, random
from mathutils import Vector
ARG = sys.argv[sys.argv.index("--") + 1:]; CIKTI = ARG[0]; ODA = ARG[1]
ORNEK = int(ARG[2]) if len(ARG) > 2 else 64; GEN = int(ARG[3]) if len(ARG) > 3 else 1600
KOK = "/home/user/Hasan/bodycam/"; EK = KOK + "Assets/Vanta/Dokular/ekran/"; LOGO = KOK + "Assets/Vanta/Logo/"; IC = KOK + "Assets/Fab/Vanta/ic/"
P9 = KOK + "Assets/Fab/Vanta/pier9/"; PH = KOK + "Assets/Fab/Baskin/polyhaven/"; SIL = KOK + "Assets/Bodycam/Hazir/DunyaSilah/"
SIN = bool(os.environ.get("SINEMATIK"))   # sinematik kipi: figüran yok, dışa aktarma yok, .blend kaydedilir
random.seed(6); bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
exec(open(KOK + "Araclar/vanta_kit/insanlar.py").read()); KOL_ACIKLIK = 0.18
exec(open(KOK + "Araclar/vanta_kit/ic_ortak.py").read())
def tex_m(ad, yol, metal=0.0, puruz=0.4):
    m = bpy.data.materials.new(ad); m.use_nodes = True; n = m.node_tree.nodes; p = next(x for x in n if x.type == "BSDF_PRINCIPLED")
    t = n.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(yol, check_existing=True); m.node_tree.links.new(t.outputs[0], p.inputs["Base Color"]); m.node_tree.links.new(t.outputs[1], p.inputs["Alpha"])
    p.inputs["Metallic"].default_value = metal; p.inputs["Roughness"].default_value = puruz; return m
def ahsap():
    m = bpy.data.materials.new("Ceviz"); m.use_nodes = True; n = m.node_tree.nodes; L = m.node_tree.links; p = next(x for x in n if x.type == "BSDF_PRINCIPLED"); g = n.new("ShaderNodeNewGeometry")
    w = n.new("ShaderNodeTexWave"); w.inputs["Scale"].default_value = 2.5; w.inputs["Distortion"].default_value = 7; w.inputs["Detail"].default_value = 5; L.new(g.outputs["Position"], w.inputs[0])
    cr = n.new("ShaderNodeValToRGB"); cr.color_ramp.elements[0].color = (0.09, 0.045, 0.02, 1); cr.color_ramp.elements[1].color = (0.22, 0.12, 0.06, 1); L.new(w.outputs[0], cr.inputs[0]); L.new(cr.outputs[0], p.inputs["Base Color"])
    p.inputs["Roughness"].default_value = 0.35; return m
M.update(muhur=tex_m("Muhur", LOGO + "tabela_renk.png", 0.75, 0.3), harf=tex_m("Harf", LOGO + "harf_renk.png", 1.0, 0.3), ceviz=ahsap(),
         beton=malz("BetonIc", (0.2, 0.2, 0.21), 0.85), kafes=malz("Kafes", (0.06, 0.06, 0.065), 0.4, 0.9), boyaGri=malz("BoyaGri", (0.3, 0.31, 0.33), 0.6),
         epoksi=malz("Epoksi", (0.09, 0.1, 0.11), 0.25), deri=malz("Deri", (0.03, 0.025, 0.022), 0.45), sari=malz("SariCizgi", (0.8, 0.6, 0.05), 0.5))
KAPI_H = 2.3
def kabuk(gx, gy, h, zemin, duvar, tavan_m=None, kapilar=()):
    """Oda kabuğu; kapilar: [(kenar 'S'|'N'|'W'|'E', baş, son)] → o duvarda 2,3 m yüksek kapı boşluğu (lento üstte)."""
    kutu("Doseme", 0, 0, -0.1, gx, gy, 0, zemin); kutu("Tavan", 0, 0, h, gx, gy, h + 0.1, tavan_m or M["tavan"])
    duvarlar = {"W": ("y", -0.2, 0, 0, gy), "E": ("y", gx, gx + 0.2, 0, gy), "S": ("x", 0, -0.2, 0, gx), "N": ("x", gy, gy + 0.2, 0, gx)}
    for kenar, (eksen, s0, s1, u0, u1) in duvarlar.items():
        acik = sorted((a_, b_) for (k_, a_, b_) in kapilar if k_ == kenar)
        parca = []; imlec = u0
        for (a_, b_) in acik: parca.append((imlec, a_, 0, h)); parca.append((a_, b_, KAPI_H, h)); imlec = b_
        parca.append((imlec, u1, 0, h))
        for (p0, p1, z0, z1) in parca:
            if p1 - p0 < 1e-3: continue
            if eksen == "y": kutu(f"Duvar{kenar}", min(s0, s1), p0, z0, max(s0, s1), p1, z1, duvar)
            else: kutu(f"Duvar{kenar}", p0, min(s0, s1), z0, p1, max(s0, s1), z1, duvar)
def kamera(p, h, lens):
    cd = bpy.data.cameras.new("K"); cd.lens = lens; co = bpy.data.objects.new("K", cd); sc.collection.objects.link(co); co.location = p
    co.rotation_euler = (Vector(h) - Vector(p)).to_track_quat("-Z", "Y").to_euler(); sc.camera = co

if ODA == "brifing":   # 14 × 10 m, amfi oturma, büyük ekran, Leo'nun kahve listesi
    kabuk(14, 10, 3.6, M["hali"], M["duvar"], kapilar=[("S", 1.0, 2.2)])
    for i in range(0, 100): kutu(f"Cita{i}", 0.0, 0.5 + i * 0.09, 0, 0.06, 0.55 + i * 0.09, 3.6, M["ceviz"])   # akustik ahşap arka duvar
    kutu("EkranDuvar", 13.8, 1.5, 0.9, 13.95, 8.5, 3.3, M["cerceve"]); duzlem("BrifingEkran", (13.79, 5.0, 2.1), (6.8, 2.3), (-1, 0, 0), ekran_m("harita1", 8.0))
    duzlem("BrifingMuhur", (13.79, 9.2, 2.6), (0.8, 0.8), (-1, 0, 0), M["muhur"])
    kutu("Kursu", 11.6, 3.8, 0, 12.4, 4.6, 1.1, M["ceviz"], 0.02)
    for r in range(4):   # dört sıra masa + koltuk
        z = r * 0.18; x = 9.5 - r * 2.0
        if z: kutu(f"Basamak{r}", x - 1.0, 0.3, 0, x + 1.0, 9.7, z, M["kademe"])
        kutu(f"SiraMasa{r}", x - 0.35, 1.0, z + 0.72, x + 0.15, 9.0, z + 0.76, M["masa"], 0.01)
        for k in range(5):
            y = 1.8 + k * 1.6; gltf(IC + "deri_koltuk/deri_koltuk.glb", (x - 0.8, y, z), 90 + random.uniform(-10, 10), boy=1.15)
            if random.random() < 0.6 and not SIN:
                kim = random.choice(["Male_Adult_06", "Business_Male_02", "Female_Adult_04"])
                swat((x - 0.95, y + 0.2, z), -90 + random.uniform(-15, 15), "VANTA_gece", kayit=False) if r % 2 else insan(kim, (x - 0.95, y + 0.2, z), -90, "dur", kayit=False)
                npc_kaydet("swat" if r % 2 else "rb", "VANTA_gece" if r % 2 else kim, (x - 0.87, y, z), 90, "otur")   # oyunda koltukta, ekrana dönük
    if not SIN: insan("Business_Male_02", (12.6, 5.6, 0), 90, "dur", kayit=False); npc_kaydet("rb", "Business_Male_02", (12.6, 5.6, 0), -90, "konus")   # Kenan brifing veriyor (oyunda dinleyicilere dönük)
    gltf(P9 + "sorusturma_panosu/sorusturma_panosu.glb", (7.0, 9.6, 0), 180, boy=2.0)
    beyaz = malz("KagitBeyaz", (0.85, 0.84, 0.8), 0.8); kutu("KahveListesi", 2.2, 9.97, 1.4, 2.62, 9.99, 1.95, beyaz)   # Leo'nun kahve listesi
    for x in (2.5, 5.5, 8.5, 11.5): isik(f"Spot{x}", "AREA", (x, 5.0, 3.5), 220, (1, 0.9, 0.78), sx=2.5, sy=6)
    isik("EkranIsik", "AREA", (13.4, 5.0, 2.1), 500, (0.5, 0.7, 1.0), yon=(-1, 0, 0), sx=6.8, sy=2.3)
    kamera((0.8, 0.6, 2.6), (13.0, 5.5, 1.5), 20)
elif ODA == "cephanelik":   # 12 × 9 m, kafesli teslim gişesi, silah dolapları, teçhizat duvarı
    kabuk(12, 9, 3.4, M["epoksi"], M["beton"], kapilar=[("S", 4.0, 5.4)])
    kutu("SariHat1", 0, 3.0, 0.001, 12, 3.08, 0.004, M["sari"]); kutu("SariHat2", 0, 3.6, 0.001, 12, 3.68, 0.004, M["sari"])
    kutu("GiseTezgah", 1.0, 2.6, 0, 11.0, 3.0, 1.05, M["boyaGri"], 0.02); kutu("GiseUst", 0.9, 2.55, 1.05, 11.1, 3.05, 1.09, M["celik"])
    for x in [1.0 + i * 0.25 for i in range(41)]: kutu(f"KafesDikey{x:.2f}", x - 0.01, 2.78, 1.09, x + 0.01, 2.8, 3.4, M["kafes"])
    for z in (1.6, 2.2, 2.8): kutu(f"KafesYatay{z}", 1.0, 2.78, z, 11.0, 2.8, z + 0.02, M["kafes"])
    m4 = SIL + "M4A1.glb"; ak = m4   # AKM iskeletli (bağlı kopyada bozuluyor) → hepsi M4
    for d in range(6):   # silah dolapları (arka duvar): önü açık çelik dolap, tüfekler dik, namlu yukarı
        x0 = 0.6 + d * 1.85
        kutu(f"DolapArka{d}", x0, 8.84, 0, x0 + 1.7, 8.9, 2.3, M["boyaGri"])
        kutu(f"DolapSol{d}", x0, 7.9, 0, x0 + 0.04, 8.9, 2.3, M["boyaGri"]); kutu(f"DolapSag{d}", x0 + 1.66, 7.9, 0, x0 + 1.7, 8.9, 2.3, M["boyaGri"])
        kutu(f"DolapUst{d}", x0, 7.9, 2.26, x0 + 1.7, 8.9, 2.3, M["boyaGri"]); kutu(f"DolapTaban{d}", x0, 7.9, 0, x0 + 1.7, 8.9, 0.12, M["celik"])
        kutu(f"DolapKilitRay{d}", x0 + 0.04, 8.3, 1.05, x0 + 1.66, 8.34, 1.09, M["celik"])   # namlu kilit rayı
        for i in range(5):
            gltf(m4 if d % 3 else ak, (x0 + 0.25 + i * 0.3, 8.45, 0.12), 90, uz=0.95, dik=True)
        kutu(f"DolapLed{d}", x0 + 0.1, 7.92, 2.18, x0 + 1.6, 7.95, 2.2, M["led"])
    for s in range(4):   # teçhizat duvarı (doğu): plaka taşıyıcılar + kasklar raflarda
        kutu(f"Raf{s}", 11.5, 3.9 + s * 1.0, 0, 11.95, 4.8 + s * 1.0, 2.2, M["celik"])
    for (x, y) in ((4.0, 5.5), (7.5, 5.5)): swat((x, y, 0), random.uniform(0, 180), "VANTA_gece")
    insan("Male_Adult_12", (9.6, 1.4, 0), 20, "dur")   # teslim görevlisi (gişenin dışı: oyuncu tarafı)
    swat((5.0, 3.4, 0), 180, "VANTA_gece")   # gişe arkasında silah görevlisi
    for x in (2.0, 6.0, 10.0): isik(f"Tavan{x}", "AREA", (x, 4.5, 3.3), 160, (0.95, 0.97, 1.0), sx=0.3, sy=7.5)
    kamera((1.2, 0.5, 2.4), (8.0, 8.4, 1.2), 18)
elif ODA == "kenan":   # 8 × 6 m, ceviz masa, limana bakan cam, mühür, ödüller
    kabuk(8, 6, 3.4, M["hali"], M["duvar"], kapilar=[("S", 3.0, 4.2)])
    kutu("CamDuvarArka", 0, 5.95, 0, 8, 6.05, 3.4, M["cam"]); dis = malz("DisGece", (0, 0, 0), 1.0, isima=(0.02, 0.04, 0.09), guc=1.0); duzlem("DisGecee", (4, 60, 10), (200, 60), (0, -1, 0), dis)
    sl = malz("LimanIsik", (1, 0.7, 0.4), 0.5, isima=(1.0, 0.65, 0.35), guc=30)
    for i in range(40):
        bpy.ops.mesh.primitive_uv_sphere_add(radius=0.25, location=(random.uniform(-60, 70), random.uniform(30, 90), random.uniform(0.5, 20)), segments=8, ring_count=6); bpy.context.object.data.materials.append(sl)
    kutu("Masa", 2.6, 3.6, 0.72, 5.4, 4.6, 0.78, M["ceviz"], 0.02); kutu("MasaAyak", 2.7, 3.7, 0, 5.3, 4.5, 0.72, M["ceviz"])
    gltf(IC + "deri_koltuk/deri_koltuk.glb", (4.0, 5.1, 0), 180 + (180), boy=1.25)
    for x in (3.0, 5.0): gltf(IC + "deri_koltuk/deri_koltuk.glb", (x, 2.6, 0), 180 + (0), boy=1.1)
    for k in range(2): duzlem(f"KenanEkran{k}", (3.6 + k * 0.8, 4.25, 1.05), (0.65, 0.38), (0, -1, 0), ekran_m(["pano", "harita1"][k], 4.0))
    duzlem("KenanMuhur", (0.01, 3.0, 2.2), (1.1, 1.1), (1, 0, 0), M["muhur"])
    for i in range(0, 60): kutu(f"KCita{i}", 7.94, 0.3 + i * 0.09, 0, 8.0, 0.35 + i * 0.09, 3.4, M["ceviz"])
    for k in range(4): kutu(f"Odul{k}", 7.9, 1.2 + k * 1.0, 1.6, 7.94, 1.7 + k * 1.0, 2.2, M["cerceve"])
    kutu("Bayrak", 0.3, 5.3, 0, 0.34, 5.34, 2.4, M["celik"]); kutu("BayrakKumas", 0.34, 5.32, 1.2, 0.36, 5.9, 2.3, malz("VantaMavi", (0.02, 0.04, 0.1), 0.8))
    insan("Business_Male_02", (5.9, 5.5, 0), 0, "dur")   # Kenan Ateş, limana sırtı dönük
    isik("MasaLamba", "SPOT", (4.0, 4.0, 3.3), 600, (1, 0.85, 0.65), aci=70); isik("Dolgu", "AREA", (4, 1.5, 3.3), 700, (1, 0.9, 0.8), sx=6, sy=2.5)
    isik("CitaYikama", "SPOT", (7.0, 3.0, 3.3), 500, (1, 0.85, 0.65), yon=(0.4, 0, -1), aci=70); isik("MuhurSpot", "SPOT", (1.2, 3.0, 3.3), 250, (1, 0.9, 0.75), yon=(-0.5, 0, -1), aci=35)
    kamera((0.7, 0.5, 1.75), (5.6, 5.9, 1.4), 20)
elif ODA == "sunucu":   # 14 × 7 m, sıcak/soğuk koridor, mavi LED, yükseltilmiş döşeme
    kabuk(14, 7, 3.2, malz("YukseltilmisDoseme", (0.15, 0.16, 0.17), 0.5, 0.3), M["beton"], M["tavan"], kapilar=[("N", 6.0, 7.4)])
    for x in range(0, 14): kutu(f"Panel{x}", x + 0.01, 0, 0.001, x + 0.99, 7, 0.003, malz(f"DP{x%2}", (0.17 if x % 2 else 0.15,) * 3, 0.45, 0.3))
    for sira, y in enumerate((1.6, 5.4)):
        for i in range(11):
            g = gltf(P9 + "sunucu_kabini/sunucu_kabini.glb", (1.2 + i * 1.08, y, 0), 0 if sira else 180, boy=2.1)
        kutu(f"KabloKanal{sira}", 0.6, y - 0.15, 2.5, 13.4, y + 0.15, 2.6, M["kafes"])
        kutu(f"SiraLed{sira}", 0.6, 3.48, 0.004, 13.4, 3.52, 0.006, M["ledm"])
    for x in (2.0, 5.0, 8.0, 11.0): isik(f"Soguk{x}", "AREA", (x, 3.5, 3.1), 140, (0.55, 0.75, 1.0), sx=0.3, sy=2.0)
    isik("KoridorMavi", "POINT", (7.0, 3.5, 0.3), 80, (0.3, 0.55, 1.0), boy=0.5)
    insan("Male_Adult_09", (6.0, 3.4, 0), 90, "dur")   # teknisyen
    kutu("Konsol", 12.5, 3.1, 0, 13.3, 3.9, 0.9, M["celik"]); duzlem("KonsolEkran", (12.7, 3.5, 1.25), (0.6, 0.4), (-1, 0, 0), ekran_m("veri1", 5.0))
    kamera((0.5, 3.5, 1.6), (13.0, 3.5, 1.2), 22)

w = bpy.data.worlds.new("W"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.01, 0.012, 0.02, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.3
sc.render.engine = "CYCLES"; sc.cycles.samples = ORNEK; sc.cycles.use_denoising = True; sc.cycles.denoiser = "OPENIMAGEDENOISE"
sc.render.resolution_x = GEN; sc.render.resolution_y = int(GEN * 9 / 16)
sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"; sc.view_settings.exposure = 0.3
# ------------------------------------------------------------------ yaşanmışlık: Poly Haven CC0 eşyalar
PHM = KOK + "Assets/Bodycam/Hazir/PolyHaven/"
def esya(ad, konum, rotz=0, boy=None, uz=None):
    yol = PHM + f"{ad}/{ad}.gltf"
    return gltf(yol, konum, rotz, boy=boy, uz=uz) if os.path.exists(yol) else None
random.seed(43)
if ODA == "brifing":
    for r in range(4):
        x = 9.5 - r * 2.0; z = r * 0.18
        for y in (2.2, 5.4, 8.2): esya("office_notepads", (x - 0.1, y, z + 0.76), random.uniform(-25, 25), uz=0.28)
    esya("classic_laptop", (12.0, 4.2, 1.1), -90, uz=0.34); esya("potted_plant_02", (13.3, 0.6, 0), 0, boy=1.3)
    esya("korean_fire_extinguisher_01", (0.4, 0.4, 0), 0, boy=0.6)
elif ODA == "cephanelik":
    for i, x in enumerate((2.0, 2.4, 6.5, 9.8)): esya("ammo_box", (x, 2.8, 1.09), random.uniform(-10, 10) + 90 * (i % 2), uz=0.32)
    esya("medical_box", (11.7, 3.4, 1.4), -90, uz=0.4); esya("korean_fire_extinguisher_01", (3.6, 0.3, 0), 0, boy=0.6)
    esya("security_camera_02", (11.4, 0.5, 3.1), 135, uz=0.4); esya("fire_alarm", (3.0, 0.05, 1.4), 0, boy=0.15)
    for (x, y) in ((1.0, 6.8), (1.4, 6.6)): esya("ammo_box", (x, y, 0), random.uniform(0, 360), uz=0.32)
elif ODA == "kenan":
    esya("classic_laptop", (4.3, 4.0, 0.78), 180, uz=0.34); esya("binder_notebook", (3.1, 4.2, 0.78), 75, uz=0.3); esya("office_notepads", (4.9, 3.9, 0.78), -15, uz=0.28)
    esya("potted_plant_02", (7.4, 0.6, 0), 0, boy=1.4); esya("potted_plant_04", (2.8, 4.4, 0.78), 0, boy=0.25)
    esya("modern_arm_chair_01", (0.9, 1.0, 0), 45, boy=0.85)
elif ODA == "sunucu":
    esya("korean_fire_extinguisher_01", (0.4, 0.4, 0), 0, boy=0.6); esya("fire_alarm", (0.05, 1.0, 1.4), 90, boy=0.15)
    esya("classic_laptop", (13.2, 0.8, 0.9), 180, uz=0.34)
if SIN:
    bpy.ops.wm.save_as_mainfile(filepath=CIKTI); print("@@SINEMATIK ODA", CIKTI)
else:
    exec(open(KOK + "Araclar/vanta_kit/disa_aktar.py").read())
    sc.render.filepath = CIKTI; bpy.ops.render.render(write_still=True); print("@@BITTI", CIKTI)
