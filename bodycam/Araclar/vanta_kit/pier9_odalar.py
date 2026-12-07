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

elif ODA == "dolap":   # 1. kat, 7,2 × 7,6 m: ekip dolapları, banklar, ayna; Marcus'un dolabı (aralık, içinde fotoğraf + not)
    kabuk(7.2, 7.6, 3.2, malz("KarolaZemin", (0.16, 0.17, 0.18), 0.35), malz("DolapDuvar", (0.2, 0.21, 0.22), 0.6), kapilar=[("N", 5.4, 6.6)])
    yesil = malz("DolapYesil", (0.07, 0.11, 0.09), 0.45, 0.6); isimlik = malz("Isimlik", (0.8, 0.78, 0.72), 0.6); kilit = malz("Kilit", (0.5, 0.5, 0.52), 0.3, 1.0)
    def dolap_sirasi(ad, x0, y, n, yon, marcus=None):
        """n adet 0,5 m genişliğinde çelik dolap; yon=+1 önü +y'ye, -1 önü -y'ye bakar. marcus: aralık bırakılan dolabın sırası."""
        d = 0.55
        for i in range(n):
            xa = x0 + i * 0.5; ya, yb = (y, y + d) if yon > 0 else (y - d, y)
            kutu(f"{ad}Govde{i}", xa + 0.01, ya, 0.12, xa + 0.49, yb, 2.0, yesil, 0.004)
            on = yb if yon > 0 else ya
            if i == marcus:   # kapak 35° açık: içi görünür
                kp = kutu(f"{ad}MarcusKapak{i}", xa + 0.02, on - 0.01, 0.14, xa + 0.48, on + 0.01, 1.98, yesil, 0.003)
                kp.data.transform(__import__("mathutils").Matrix.Translation((-(xa + 0.02), -on, 0))); kp.location = (xa + 0.02, on, 0); kp.rotation_euler.z = math.radians(70 * yon)
                ic = malz("DolapIc", (0.02, 0.025, 0.022), 0.7)
                kutu(f"{ad}MarcusIc{i}", xa + 0.03, ya + 0.02, 0.14, xa + 0.47, yb - 0.04, 1.97, ic)
                foto = malz("Fotograf", (0.55, 0.45, 0.35), 0.5); kutu("MarcusFoto", xa + 0.12, ya + 0.03, 1.45, xa + 0.27, ya + 0.031, 1.6, foto)
                kutu("MarcusNot", xa + 0.29, ya + 0.03, 1.38, xa + 0.42, ya + 0.031, 1.55, malz("NotKagit", (0.86, 0.83, 0.62), 0.8))
                kutu("MarcusKanca", xa + 0.2, ya + 0.1, 1.75, xa + 0.3, ya + 0.12, 1.77, kilit)
                isik("MarcusDolapIsik", "POINT", (xa + 0.25, on + 0.25 * yon, 1.9), 6, (1, 0.85, 0.65), boy=0.05)
            else:
                for j in range(5): kutu(f"{ad}Havalandirma{i}_{j}", xa + 0.12, on, 1.75 - j * 0.04, xa + 0.38, on + 0.004 * yon, 1.765 - j * 0.04, M["cerceve"])
                kutu(f"{ad}Kilit{i}", xa + 0.4, on, 1.0, xa + 0.43, on + 0.01 * yon, 1.1, kilit)
            kutu(f"{ad}Isimlik{i}", xa + 0.15, on, 1.86, xa + 0.35, on + 0.003 * yon, 1.91, isimlik)
        kutu(f"{ad}Kaide", x0, (y if yon > 0 else y - d), 0, x0 + n * 0.5, (y + d if yon > 0 else y), 0.12, M["kademe"])
    karo = malz("DuvarKaro", (0.13, 0.15, 0.15), 0.25)
    for (x0_, y0_, x1_, y1_) in ((0, 0, 7.2, 0.02), (0, 7.58, 5.4, 7.6), (6.6, 7.58, 7.2, 7.6), (0, 0, 0.02, 7.6), (7.18, 0, 7.2, 7.6)): kutu("Karo", x0_, y0_, 0, x1_, y1_, 1.2, karo)
    dolap_sirasi("GuneyDolap", 0.3, 0.0, 12, +1)                  # güney duvarı boyunca
    dolap_sirasi("BatiDolap", 0.3, 7.6, 9, -1, marcus=4)           # kuzey duvarı (kapının solu): Marcus'un dolabı ortada
    for (x, y) in ((1.8, 3.8), (4.4, 3.8)): gltf(P9 + "soyunma_banki/soyunma_banki.glb", (x, y, 0), 0, uz=2.0)
    ayna = malz("Ayna", (0.9, 0.9, 0.92), 0.02, 1.0); kutu("Ayna", 7.18, 2.0, 1.1, 7.2, 5.0, 2.0, ayna); kutu("AynaRaf", 7.05, 2.0, 1.0, 7.2, 5.0, 1.03, M["celik"])
    duzlem("DolapMuhur", (7.19, 6.6, 2.4), (0.6, 0.6), (-1, 0, 0), M["muhur"])
    for x in (1.8, 4.4): isik(f"DolapTavan{x}", "AREA", (x, 3.8, 3.1), 60, (0.95, 0.97, 1.0), sx=0.3, sy=5.0)
    isik("AynaIsik", "AREA", (6.9, 3.5, 2.15), 40, (1, 0.93, 0.85), yon=(1, 0, 0), sx=0.2, sy=3.0)
    canta = malz("Canta", (0.03, 0.035, 0.03), 0.8)
    kutu("SporCanta", 1.2, 3.6, 0.45, 1.9, 3.95, 0.75, canta, 0.08); kutu("Havlu", 4.0, 3.65, 0.45, 4.4, 3.95, 0.5, malz("Havlu", (0.7, 0.7, 0.68), 0.95), 0.02)
    gltf(KOK + "Assets/Bodycam/Hazir/PolyHaven/wall_clock/wall_clock.gltf", (3.6, 7.55, 2.6), 180, boy=0.3) if os.path.exists(KOK + "Assets/Bodycam/Hazir/PolyHaven/wall_clock/wall_clock.gltf") else None
    if not SIN: swat((5.2, 1.4, 0), 10, "VANTA_gece")
    kamera((6.0, 1.3, 1.6), (2.4, 7.3, 1.3), 20)
elif ODA == "dinlenme":   # 1. kat, 7 × 7,6 m: mutfak tezgâhı, kahve makinesi (Leo), buzdolabı, otomat, su sebili, kanepe, haber ekranı
    kabuk(7.0, 7.6, 3.2, malz("Laminat", (0.12, 0.09, 0.06), 0.5), malz("DinlenmeDuvar", (0.16, 0.15, 0.14), 0.7), kapilar=[("N", 0.6, 1.8)])
    tezgah = malz("Tezgah", (0.05, 0.05, 0.055), 0.25, 0.1); dolapon = malz("MutfakDolap", (0.22, 0.2, 0.18), 0.55)
    kutu("AltDolap", 6.4, 0.6, 0, 7.0, 5.0, 0.86, dolapon, 0.005); kutu("Tezgah", 6.35, 0.55, 0.86, 7.0, 5.05, 0.9, tezgah, 0.005)
    kutu("UstDolap", 6.65, 0.6, 1.5, 7.0, 5.0, 2.2, dolapon, 0.005)
    kutu("Evye", 6.5, 2.2, 0.84, 6.9, 2.8, 0.905, M["celik"]); kutu("Batarya", 6.88, 2.48, 0.9, 6.92, 2.52, 1.2, M["celik"])
    kutu("KahveMakinesi", 6.5, 3.6, 0.9, 6.9, 4.0, 1.32, M["cerceve"], 0.01); kutu("KahveHazne", 6.48, 3.7, 1.05, 6.5, 3.9, 1.2, M["celik"])
    kutu("KahveIsik", 6.479, 3.75, 1.25, 6.48, 3.85, 1.27, M["ledm"])
    for i in range(6): kutu(f"Fincan{i}", 6.55 + (i % 3) * 0.1, 4.3 + (i // 3) * 0.12, 0.9, 6.62 + (i % 3) * 0.1, 4.37 + (i // 3) * 0.12, 0.99, malz(f"Fincan{i%2}", (0.85, 0.84, 0.8) if i % 2 else (0.05, 0.08, 0.15), 0.3))
    kutu("Buzdolabi", 6.2, 5.2, 0, 7.0, 6.0, 1.95, M["celik"], 0.01)
    gltf(P9 + "otomat/otomat.glb", (6.4, 6.9, 0), 90, boy=1.85)
    gltf(P9 + "su_sebili/su_sebili.glb", (0.4, 0.5, 0), 0, boy=1.2)
    kanepe = malz("Kanepe", (0.08, 0.09, 0.1), 0.85)
    kutu("KanepeOturak", 0.3, 2.0, 0.2, 1.2, 5.0, 0.45, kanepe, 0.04); kutu("KanepeSirt", 0.05, 2.0, 0.2, 0.3, 5.0, 0.95, kanepe, 0.04)
    for y in (2.0, 4.8): kutu(f"KanepeKol{y}", 0.05, y, 0.2, 1.2, y + 0.2, 0.65, kanepe, 0.04)
    kutu("SehpaUst", 1.6, 2.9, 0.4, 2.4, 4.1, 0.43, M["masa"], 0.01); kutu("SehpaAyak", 1.7, 3.0, 0, 2.3, 4.0, 0.4, M["celik"])
    kutu("TVCerceve", 3.2, 7.55, 1.2, 5.2, 7.6, 2.35, M["cerceve"]); duzlem("HaberEkran", (4.2, 7.54, 1.775), (1.9, 1.07), (0, -1, 0), ekran_m("harita2", 5.0))
    kutu("YuvarlakMasa", 3.3, 2.3, 0.72, 4.5, 3.5, 0.75, M["masa"], 0.02); kutu("MasaAyak", 3.85, 2.85, 0, 3.95, 2.95, 0.72, M["celik"])
    for a in range(4):
        ang = a * math.pi / 2 + 0.3; gltf(PH_ := KOK + "Assets/Bodycam/Hazir/PolyHaven/plastic_monobloc_chair_01/plastic_monobloc_chair_01.gltf", (3.9 + math.cos(ang) * 0.85, 2.9 + math.sin(ang) * 0.85, 0), math.degrees(ang) + 90, boy=0.8)
    beyaz = malz("KagitBeyaz2", (0.85, 0.84, 0.8), 0.8); kutu("Pano", 3.0, 0.0, 1.2, 4.4, 0.03, 2.0, malz("Mantar", (0.35, 0.25, 0.15), 0.9))
    for i in range(5): kutu(f"PanoKagit{i}", 3.1 + i * 0.26, 0.03, 1.35 + (i % 2) * 0.25, 3.3 + i * 0.26, 0.032, 1.6 + (i % 2) * 0.25, beyaz)
    for x, y in ((2.0, 3.5), (5.0, 3.5)): isik(f"SicakTavan{x}", "AREA", (x, y, 3.1), 120, (1, 0.82, 0.62), sx=1.2, sy=1.2)
    isik("TezgahAlti", "AREA", (6.75, 2.8, 1.45), 30, (1, 0.85, 0.65), sx=0.2, sy=4.2)
    if not SIN:
        insan("Male_Adult_06", (6.0, 3.8, 0), -90, "dur"); insan("Female_Adult_04", (2.6, 6.6, 0), 0, "dur")
    kamera((0.8, 0.8, 1.65), (6.0, 6.4, 1.2), 18)
elif ODA == "garaj":   # zemin kat, 14,5 × 7,6 m: iki zırhlı araç, kepenk (güney, dışarı), takım duvarı, yakıt bidonları
    kabuk(14.5, 7.6, 4.0, malz("GarajEpoksi", (0.12, 0.125, 0.13), 0.35), M["beton"], M["tavan"], kapilar=[("N", 1.0, 2.4)])
    for x in (0.0, 7.25, 14.5): kutu(f"ParkHat{x}", x - 0.06 if x else 0.1, 0.3, 0.001, (x + 0.06) if x else 0.22, 7.0, 0.004, M["sari"])
    kutu("KepenkCerceveSol", 2.0, 0, 0, 2.2, 0.14, 3.55, M["celik"]); kutu("KepenkCerceveSag", 12.3, 0, 0, 12.5, 0.14, 3.55, M["celik"]); kutu("KepenkKutu", 2.0, 0, 3.55, 12.5, 0.45, 3.95, M["celik"])
    for i in range(35): kutu(f"KepenkLamel{i}", 2.2, 0.02, i * 0.1, 12.3, 0.1, i * 0.1 + 0.095, malz("Kepenk", (0.25, 0.26, 0.27), 0.5, 0.7))
    for x in (3.6, 10.9): gltf(KOK + "Assets/Fab/Baskin/arac/bearcat_g3/bearcat_g3.glb", (x, 3.6, 0), 90, uz=6.1)
    kutu("TakimPanosu", 0.0, 4.0, 0.9, 0.05, 7.2, 2.4, malz("DelikliPano", (0.1, 0.1, 0.11), 0.6, 0.4)); kutu("TakimTezgah", 0.0, 4.0, 0, 0.7, 7.2, 0.9, M["celik"], 0.01)
    for (x, y) in ((13.9, 6.9), (13.5, 6.9), (13.9, 6.5)): esya_ = gltf(KOK + "Assets/Bodycam/Hazir/PolyHaven/barrel_03/barrel_03.gltf", (x, y, 0), random.uniform(0, 360), boy=0.9)
    gltf(KOK + "Assets/Bodycam/Hazir/PolyHaven/portable_generator/portable_generator.gltf", (13.6, 1.2, 0), 180, uz=0.7)
    for x in (2.0, 5.5, 9.0, 12.5): isik(f"GarajSodyum{x}", "AREA", (x, 3.8, 3.9), 170, (1.0, 0.85, 0.62), sx=0.4, sy=2.0)
    if not SIN: swat((7.25, 5.8, 0), 160, "VANTA_gece"); insan("Male_Adult_12", (1.0, 5.0, 0), 90, "dur")
    kamera((13.8, 7.0, 2.2), (4.0, 1.5, 1.0), 18)
elif ODA == "cati":   # çatı terası (y=3 kat), 39,2 × 24 m: helikopter pisti, anten direği, uydu çanakları, radom, soğutma üniteleri, korkuluk
    membran = malz("CatiMembran", (0.09, 0.095, 0.1), 0.85); kutu("CatiDoseme", 0, 0, -0.25, 39.2, 24, 0, membran)
    for (x0_, y0_, x1_, y1_) in ((-0.3, -0.3, 39.2, 0), (-0.3, 24, 39.2, 24.3), (-0.3, 0, 0, 24)): kutu("Parapet", x0_, y0_, 0, x1_, y1_, 1.1, M["beton"])
    kutu("ParapetDogu1", 39.2, -0.3, 0, 39.5, 8.0, 1.1, M["beton"]); kutu("ParapetDogu2", 39.2, 15.6, 0, 39.5, 24.3, 1.1, M["beton"])   # arası merdiven kulesi çıkışı
    for (x0_, y0_, x1_, y1_) in ((-0.3, -0.3, 39.5, -0.25), (-0.3, 24.25, 39.5, 24.3)): kutu("KorkulukUst", x0_, y0_, 1.1, x1_, y1_, 1.15, M["celik"])
    # helikopter pisti: 15 m kare, beyaz çerçeve, daire, H
    beyazb = malz("PistBeyaz", (0.75, 0.75, 0.72), 0.7); sarib = M["sari"]; pist = malz("PistZemin", (0.05, 0.055, 0.06), 0.7)
    kutu("Pist", 3.0, 4.5, 0.0, 18.0, 19.5, 0.03, pist)
    for (x0_, y0_, x1_, y1_) in ((3.0, 4.5, 18.0, 4.8), (3.0, 19.2, 18.0, 19.5), (3.0, 4.5, 3.3, 19.5), (17.7, 4.5, 18.0, 19.5)): kutu("PistCerceve", x0_, y0_, 0.03, x1_, y1_, 0.035, beyazb)
    bpy.ops.mesh.primitive_torus_add(major_radius=5.5, minor_radius=0.2, location=(10.5, 12.0, 0.04), major_segments=64, minor_segments=4); t_ = bpy.context.object; t_.scale.z = 0.05; t_.data.materials.append(sarib)
    kutu("H_Sol", 9.0, 10.0, 0.035, 9.5, 14.0, 0.04, beyazb); kutu("H_Sag", 11.5, 10.0, 0.035, 12.0, 14.0, 0.04, beyazb); kutu("H_Orta", 9.5, 11.75, 0.035, 11.5, 12.25, 0.04, beyazb)
    pistisik = malz("PistIsik", (0.2, 1.0, 0.3), 0.4, isima=(0.2, 1.0, 0.3), guc=40)
    for i in range(16):
        a_ = i * math.tau / 16; bpy.ops.mesh.primitive_cylinder_add(radius=0.08, depth=0.12, location=(10.5 + 7.2 * math.cos(a_), 12.0 + 7.2 * math.sin(a_), 0.06)); bpy.context.object.data.materials.append(pistisik)
    # anten direği + ikaz lambası
    def silin(ad, x, y, z0, z1, r, m, seg=12):
        bpy.ops.mesh.primitive_cylinder_add(vertices=seg, radius=r, depth=z1 - z0, location=(x, y, (z0 + z1) / 2)); o = bpy.context.object; o.name = ad; o.data.materials.append(m); return o
    alu = malz("Alu", (0.6, 0.62, 0.64), 0.35, 1.0); ikaz = malz("Ikaz", (1, 0.05, 0.02), 0.4, isima=(1.0, 0.05, 0.02), guc=60)
    silin("AntenDirek", 30.0, 20.0, 0, 14, 0.12, alu); silin("AntenIkaz", 30.0, 20.0, 14, 14.25, 0.14, ikaz)
    for k in range(6): silin(f"AntenKol{k}", 30.0, 20.0, 3 + k * 2, 3.05 + k * 2, 0.9 - k * 0.1, alu, 8)
    for (x, y) in ((27.5, 20.5), (32.5, 19.5), (30.0, 22.3)): kutu("AntenAyak", x - 0.3, y - 0.3, 0, x + 0.3, y + 0.3, 0.3, M["beton"])
    # uydu çanakları (beyaz, eğik) + radom
    beyaz = malz("CanakBeyaz", (0.62, 0.62, 0.6), 0.55)
    for i, (x, y, r) in enumerate(((24.0, 4.0, 1.6), (28.5, 4.0, 1.2), (33.0, 4.0, 1.2))):
        kutu(f"CanakKaide{i}", x - 0.6, y - 0.6, 0, x + 0.6, y + 0.6, 0.4, M["beton"]); silin(f"CanakAyak{i}", x, y, 0.4, 1.6, 0.1, M["celik"])
        bpy.ops.mesh.primitive_uv_sphere_add(radius=r, location=(x, y, 1.6 + r * 0.6), segments=32, ring_count=16); d = bpy.context.object; d.scale = (1, 0.22, 1); d.rotation_euler = (math.radians(-40), 0, math.radians(15)); d.data.materials.append(beyaz); d.data.shade_smooth()
    bpy.ops.mesh.primitive_uv_sphere_add(radius=2.2, location=(35.0, 13.0, 2.4), segments=48, ring_count=24); bpy.context.object.data.materials.append(malz("Radom", (0.85, 0.84, 0.8), 0.6)); bpy.context.object.data.shade_smooth()
    silin("RadomKaide", 35.0, 13.0, 0, 1.0, 1.8, M["beton"], 24)
    # soğutma üniteleri (sunucu) + kablo tavası
    for i in range(4): gltf(KOK + "Assets/Bodycam/Hazir/PolyHaven/exterior_aircon_unit/exterior_aircon_unit.gltf", (22.0 + i * 2.2, 22.6, 0), 180, uz=1.6)
    kutu("KabloTava", 21.0, 21.6, 0.5, 38.0, 21.9, 0.6, M["kafes"])
    for x in (22, 26, 30, 34, 37): kutu(f"TavaAyak{x}", x, 21.7, 0, x + 0.08, 21.8, 0.5, M["celik"])
    gltf(KOK + "Assets/Bodycam/Hazir/PolyHaven/flood_lights/flood_lights.gltf", (1.0, 23.4, 1.1), 200, boy=0.6)
    gltf(KOK + "Assets/Bodycam/Hazir/PolyHaven/security_camera_02/security_camera_02.gltf", (38.8, 7.6, 1.2), 225, uz=0.4)
    duzlem("CatiMuhur", (21.0, 12.0, 0.035), (2.2, 2.2), (0, 0, 1), M["muhur"])
    for (x, y) in ((3, 2), (20, 2), (37, 2), (3, 22), (20, 22)): isik(f"CatiAplik{x}{y}", "SPOT", (x, y, 1.0), 300, (1.0, 0.85, 0.65), yon=(0, (1 if y < 12 else -1), -0.6), aci=80)
    isik("Ay", "SUN", (0, 0, 30), 0.6, (0.55, 0.68, 1.0), yon=(0.35, 0.55, -0.75))
    for (x, y, h) in ((30.0, 20.0, 7.0), (38.6, 8.4, 3.2)): isik(f"Projektor{x}", "SPOT", (x, y, h), 2500, (0.85, 0.92, 1.0), yon=(12 - x, 12 - y, -h), aci=55, boy=0.3)
    isik("RadomYikama", "SPOT", (38.6, 16.0, 3.0), 600, (1.0, 0.85, 0.65), yon=(-1, -1, -0.3), aci=50)
    kamera((38.0, 1.0, 1.7), (12.0, 14.0, 0.5), 18)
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
if ODA == "cati":   # gece gökyüzü: şehir ışığı yansıyan bulut (alt ufuk sıcak, üst soğuk)
    bg = w.node_tree.nodes["Background"]; gr = w.node_tree.nodes.new("ShaderNodeTexSky") if False else None
    bg.inputs[0].default_value = (0.03, 0.04, 0.07, 1); bg.inputs[1].default_value = 1.0
    sc.view_settings.exposure = 0.8
# ------------------------------------------------------------------ gerçekçilik: fotoğraf PBR dokular + kir/aşınma (yere yakın kir, leke, pürüz kırılımı)
exec(open(KOK + "Araclar/vanta_kit/doku_pisir.py").read().split("def hepsini_pisir")[0])
def kirlet(m, kir=0.35, dip=0.45):
    """Taban rengine dünya konumlu leke gürültüsü + zemine yakın koyulaşma (süpürgelik kiri), pürüzlülüğe kırılım."""
    if not (m and m.use_nodes) or m.get("kirli"): return
    nt = m.node_tree; n = nt.nodes; L = nt.links; p = next((x for x in n if x.type == "BSDF_PRINCIPLED"), None)
    if not p: return
    geo = n.new("ShaderNodeNewGeometry"); sep = n.new("ShaderNodeSeparateXYZ"); L.new(geo.outputs["Position"], sep.inputs[0])
    nz = n.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 1.6; nz.inputs["Detail"].default_value = 8; nz.inputs["Roughness"].default_value = 0.65; L.new(geo.outputs["Position"], nz.inputs[0])
    cr = n.new("ShaderNodeMapRange"); cr.inputs["From Min"].default_value = 0.45; cr.inputs["From Max"].default_value = 0.75; L.new(nz.outputs[0], cr.inputs[0])
    zr = n.new("ShaderNodeMapRange"); zr.inputs["From Min"].default_value = 0.5; zr.inputs["From Max"].default_value = 0.0; L.new(sep.outputs["Z"], zr.inputs[0])   # yerden yükseldikçe azalır
    zg = n.new("ShaderNodeMath"); zg.operation = "MULTIPLY"; zg.inputs[1].default_value = dip; L.new(zr.outputs[0], zg.inputs[0])
    lk = n.new("ShaderNodeMath"); lk.operation = "MULTIPLY"; lk.inputs[1].default_value = kir; L.new(cr.outputs[0], lk.inputs[0])
    top = n.new("ShaderNodeMath"); top.operation = "ADD"; top.use_clamp = True; L.new(zg.outputs[0], top.inputs[0]); L.new(lk.outputs[0], top.inputs[1])
    mix = n.new("ShaderNodeMix"); mix.data_type = "RGBA"; mix.blend_type = "MULTIPLY"; L.new(top.outputs[0], mix.inputs["Factor"])
    mix.inputs[7].default_value = (0.32, 0.29, 0.25, 1)   # kir rengi (B)
    bc = p.inputs["Base Color"]
    if bc.links: L.new(bc.links[0].from_socket, mix.inputs[6])
    else: mix.inputs[6].default_value = bc.default_value
    L.new(mix.outputs[2], bc)
    rg = p.inputs["Roughness"]; ra = n.new("ShaderNodeMath"); ra.operation = "ADD"; ra.use_clamp = True
    if rg.links: L.new(rg.links[0].from_socket, ra.inputs[0])
    else: ra.inputs[0].default_value = rg.default_value
    rb = n.new("ShaderNodeMath"); rb.operation = "MULTIPLY"; rb.inputs[1].default_value = 0.25; L.new(top.outputs[0], rb.inputs[0]); L.new(rb.outputs[0], ra.inputs[1]); L.new(ra.outputs[0], rg)
    m["kirli"] = True; m["pisir"] = True; m["cozunurluk"] = m.get("cozunurluk", 1024)
for m_ in list(bpy.data.materials):
    if m_.users == 0: continue
    gercekci(m_) or ahsap_gercek(m_)
    if any(m_.name.startswith(k) for k in ("Karola", "DuvarKaro", "DolapDuvar", "DolapYesil", "Dinlenme", "Laminat", "Garaj", "Kepenk", "Mutfak", "Tezgah", "Cati", "Pist", "Parapet", "CanakBeyaz", "Radom",
                                             "BetonIc", "Epoksi", "Duvar", "Celik", "Kanepe", "Canta", "Buzdolabi", "Kademe")):
        kirlet(m_, 0.3 if m_.name.startswith(("Celik", "Mutfak", "Tezgah")) else 0.4, 0.5 if "Zemin" in m_.name or m_.name.startswith(("Karola", "Garaj", "Laminat", "Pist", "Cati")) else 0.4)
if SIN:
    bpy.ops.wm.save_as_mainfile(filepath=CIKTI); print("@@SINEMATIK ODA", CIKTI)
else:
    exec(open(KOK + "Araclar/vanta_kit/disa_aktar.py").read())
    sc.render.filepath = CIKTI; bpy.ops.render.render(write_still=True); print("@@BITTI", CIKTI)
