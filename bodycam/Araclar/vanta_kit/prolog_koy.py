# VANTA — Prolog "Kal'at Sefid": kum fırtınası öncesi şafakta dağ köyü (Blender 5.3, başsız).
# Bölgeler (10 Harita Tasarimi): A iniş tepesi · B sur kapısı · C pazar meydanı (+ D sokak girişi, E cami: yer işareti)
# Çalıştır: blender -b --factory-startup -P prolog_koy.py -- <cikti.png> [kamera: meydan|kapi|tepe|kus] [ornek] [genislik]
# Oyun için: DISA=<.../prolog_koy.gltf> ile aynı betik → glTF (disa_aktar.py)
import bpy, bmesh, math, os, sys, random
from mathutils import Vector, noise, Matrix
ARG = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
CIKTI = ARG[0] if ARG else "/tmp/prolog.png"; KAMERA = ARG[1] if len(ARG) > 1 else "meydan"
ORNEK = int(ARG[2]) if len(ARG) > 2 else 64; GEN = int(ARG[3]) if len(ARG) > 3 else 1600
KOK = "/home/user/Hasan/bodycam/"; EK = KOK + "Assets/Vanta/Dokular/ekran/"; LOGO = KOK + "Assets/Vanta/Logo/"; IC = KOK + "Assets/Fab/Vanta/ic/"
PH = KOK + "Assets/Bodycam/Hazir/PolyHaven/"
random.seed(11)
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
exec(open(KOK + "Araclar/vanta_kit/ic_ortak.py").read())

# ------------------------------------------------------------------ malzemeler (adlar doku_pisir.GERCEK kurallarına uyar → fotoğraf doku + kir)
def siva(ad, ton): return malz("KerpicSiva_" + ad, ton, 0.92)
SIVALAR = [siva(str(i), t) for i, t in enumerate([(0.66, 0.45, 0.28), (0.72, 0.52, 0.33), (0.6, 0.4, 0.26), (0.76, 0.58, 0.4), (0.64, 0.47, 0.32)])]
YIKIK = malz("KerpicYikik", (0.6, 0.46, 0.33), 0.95); TUGLA = malz("KerpicTugla", (0.55, 0.4, 0.28), 0.95)
TOPRAK = malz("Toprak", (0.55, 0.42, 0.3), 1.0); PATIKA = malz("Patika", (0.42, 0.32, 0.22), 1.0)
TAS = malz("TasDuvar", (0.55, 0.5, 0.44), 0.9); AHSAP = malz("EskiAhsap", (0.36, 0.3, 0.24), 0.85)
KARANLIK = malz("KapiIci", (0.015, 0.012, 0.01), 1.0); MAVI = malz("EskiAhsapMavi", (0.12, 0.28, 0.36), 0.8)
YESILK = malz("EskiAhsapYesil", (0.16, 0.26, 0.18), 0.8); DEMIR = malz("PasliDemir", (0.2, 0.12, 0.08), 0.7, 0.6)
KUBBE = malz("KerpicSiva_Kubbe", (0.78, 0.72, 0.62), 0.85)

def kumas(ad, renkler):
    """Kilim / tente: çizgili desen (dalga + bant), hafif kumaş pürüzü."""
    m = bpy.data.materials.new(ad); m.use_nodes = True; n = m.node_tree.nodes; L = m.node_tree.links; p = next(x for x in n if x.type == "BSDF_PRINCIPLED")
    tc = n.new("ShaderNodeTexCoord"); w = n.new("ShaderNodeTexWave"); w.wave_type = "BANDS"; w.inputs["Scale"].default_value = 6; w.inputs["Distortion"].default_value = 1.5
    L.new(tc.outputs["Generated"], w.inputs[0]); cr = n.new("ShaderNodeValToRGB"); el = cr.color_ramp.elements
    el[0].color = (*renkler[0], 1); el[1].color = (*renkler[1], 1); el[1].position = 0.55; e = el.new(0.8); e.color = (*renkler[2], 1); cr.color_ramp.interpolation = "CONSTANT"
    L.new(w.outputs["Fac"], cr.inputs[0]); L.new(cr.outputs[0], p.inputs["Base Color"]); p.inputs["Roughness"].default_value = 0.95; m["pisir"] = True; return m
KILIMLER = [kumas("Kilim0", [(0.45, 0.05, 0.04), (0.08, 0.1, 0.25), (0.75, 0.55, 0.2)]), kumas("Kilim1", [(0.2, 0.25, 0.4), (0.6, 0.15, 0.08), (0.8, 0.7, 0.5)]),
            kumas("Kilim2", [(0.5, 0.3, 0.1), (0.15, 0.12, 0.1), (0.7, 0.2, 0.15)])]
TENTELER = [kumas("Tente0", [(0.55, 0.45, 0.32), (0.45, 0.12, 0.08), (0.6, 0.5, 0.36)]), kumas("Tente1", [(0.2, 0.3, 0.35), (0.5, 0.45, 0.35), (0.25, 0.32, 0.36)]),
            kumas("Tente2", [(0.6, 0.55, 0.45), (0.58, 0.52, 0.42), (0.35, 0.25, 0.15)])]

# ------------------------------------------------------------------ yardımcılar
def ag_nesne(ad, bm, m):
    me = bpy.data.meshes.new(ad); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(ad, me); sc.collection.objects.link(o); me.materials.append(m); return o

def elyapimi(bm, guc=0.05, olcek=0.6, tohum=0.0):
    """El yapımı kerpiç düzensizliği: yüzey normaline göre gürültülü şişkinlik (kenarlar yumuşar, duvar dalgalanır)."""
    bm.normal_update()
    for v in bm.verts:
        q = v.co * olcek + Vector((tohum, tohum * 0.7, 0))
        v.co += v.normal * (noise.noise(q) * guc + noise.noise(q * 4.0) * guc * 0.25)

def kutu_el(ad, x0, y0, z0, x1, y1, z1, m, guc=0.04, adim=0.5, egim=0.0, tohum=None):
    """Bölünmüş kutu + el yapımı düzensizlik; egim: üst yüz içe çekilir (kerpiç duvar eğimi)."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts: v.co.x = x0 + (v.co.x + 0.5) * (x1 - x0); v.co.y = y0 + (v.co.y + 0.5) * (y1 - y0); v.co.z = z0 + (v.co.z + 0.5) * (z1 - z0)
    kes = max(1, int(max(x1 - x0, y1 - y0, z1 - z0) / adim))
    bmesh.ops.subdivide_edges(bm, edges=list(bm.edges), cuts=min(kes, 14), use_grid_fill=True)
    if egim:
        cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
        for v in bm.verts:
            k = (v.co.z - z0) / max(0.01, z1 - z0) * egim; v.co.x += (cx - v.co.x) * k; v.co.y += (cy - v.co.y) * k
    elyapimi(bm, guc, 0.6, random.random() * 100 if tohum is None else tohum)
    o = ag_nesne(ad, bm, m)
    for p in o.data.polygons: p.use_smooth = True
    return o

def silindir(ad, x, y, z0, z1, r, m, seg=12, r_ust=None):
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r if r_ust is None else r_ust, depth=z1 - z0)
    for v in bm.verts: v.co += Vector((x, y, (z0 + z1) / 2))
    return ag_nesne(ad, bm, m)

def dondur(objs, merkez, rotz):
    R = Matrix.Translation(merkez) @ Matrix.Rotation(math.radians(rotz), 4, "Z") @ Matrix.Translation(-Vector(merkez))
    for o in objs:
        if o.type != "MESH": continue
        if o.matrix_basis != Matrix.Identity(4): o.data.transform(o.matrix_basis); o.matrix_basis = Matrix.Identity(4)   # düzlem gibi nesne dönüşümlüleri ağa göm
        o.data.transform(R)

# ------------------------------------------------------------------ arazi: köy düzlüğü + iniş tepesi (A) + çevre yamaçları
def yukseklik(x, y):
    h = noise.noise(Vector((x * 0.02, y * 0.02, 0.3))) * 1.2 + noise.noise(Vector((x * 0.08, y * 0.08, 1.7))) * 0.25
    t = max(0.0, 1 - math.hypot((x - 78) / 26, (y + 52) / 18)); h += 5.0 * t * t * (3 - 2 * t)          # A: iniş tepesi (güneydoğu)
    kenar = max(0.0, abs(y - 5) - 55) + max(0.0, abs(x - 40) - 75); h += min(kenar * 0.45, 18)           # dış yamaçlar (vadi duvarı)
    if -14 < y < 25 and 16 < x < 64: h *= 0.15                                                         # meydan düz
    return h
def arazi():
    bm = bmesh.new(); N, M_ = 130, 100; x0, y0, dx, dy = -50.0, -80.0, 1.6, 1.6
    vs = [[bm.verts.new((x0 + i * dx, y0 + j * dy, yukseklik(x0 + i * dx, y0 + j * dy))) for i in range(N + 1)] for j in range(M_ + 1)]
    for j in range(M_):
        for i in range(N):
            cx_, cy_ = x0 + (i + 0.5) * dx, y0 + (j + 0.5) * dy
            if any(a <= cx_ <= b and c <= cy_ <= d for (a, b, c, d) in DELIK): continue   # bodrum merdiveni boşluğu
            bm.faces.new((vs[j][i], vs[j][i + 1], vs[j + 1][i + 1], vs[j + 1][i]))
    o = ag_nesne("Arazi", bm, TOPRAK)
    for p in o.data.polygons: p.use_smooth = True
    return o
DELIK = [(70.4, 73.6, 20.6, 24.8)]   # cami avlusu: bodruma inen merdiven ağzı
arazi()
# patikalar: tepeden kapıya, kapıdan meydana (arazi üstünde ince toprak şerit)
def patika(noktalar, gen=3.0):
    for i in range(len(noktalar) - 1):
        a, b = Vector((*noktalar[i], 0)), Vector((*noktalar[i + 1], 0)); d = (b - a); L_ = d.length; n_ = max(2, int(L_ / 1.5))
        bm = bmesh.new(); yan = Vector((-d.y, d.x, 0)).normalized() * gen / 2; sira = []
        for k in range(n_ + 1):
            p = a + d * (k / n_); w = 1 + 0.25 * noise.noise(p * 0.3)
            sira.append((bm.verts.new((p.x - yan.x * w, p.y - yan.y * w, yukseklik(p.x - yan.x, p.y - yan.y) + 0.02)), bm.verts.new((p.x + yan.x * w, p.y + yan.y * w, yukseklik(p.x + yan.x, p.y + yan.y) + 0.02))))
        for k in range(n_): bm.faces.new((sira[k][0], sira[k][1], sira[k + 1][1], sira[k + 1][0]))
        ag_nesne(f"Patika{i}", bm, PATIKA)

KAPI_ONU = []; DAM = []
# ------------------------------------------------------------------ kerpiç ev
def ev(ad, x, y, w, d, h, rotz=0, kapi="S", pencere=2, kat2=False, merdiven=False, kilim=False, yikik=False):
    """Düz damlı kerpiç ev: el yapımı gövde, korkuluk (parapet), çıkıntılı ahşap kirişler (vigas), oluk, kapı ve küçük pencereler.
    x, y: köşe; w (x yönü), d (y yönü); rotz: (x, y) etrafında döndürme."""
    z = yukseklik(x + w / 2, y + d / 2) - 0.3; objs = []
    m = random.choice(SIVALAR); tohum = random.random() * 50
    objs.append(kutu_el(f"{ad}_Govde", x, y, z, x + w, y + d, z + h + 0.3, YIKIK if yikik else m, 0.05, 0.5, 0.015, tohum))
    objs.append(kutu_el(f"{ad}_Parapet", x - 0.05, y - 0.05, z + h + 0.3, x + w + 0.05, y + d + 0.05, z + h + 0.75, m, 0.04, 0.5, 0.0))
    objs.append(kutu("" + ad + "_DamIci", x + 0.3, y + 0.3, z + h + 0.55, x + w - 0.3, y + d - 0.3, z + h + 0.8, TOPRAK))   # dam toprağı (parapetin içi)
    for i in range(int(w / 0.9)):   # vigas: ön ve arka yüzde kiriş uçları
        xx = x + 0.45 + i * 0.9
        for yy, s in ((y, -1), (y + d, 1)):
            o = silindir(f"{ad}_Kiris{i}{s}", 0, 0, -0.35, 0.35, 0.085, AHSAP, 8); o.data.transform(Matrix.Translation((xx, yy + s * 0.1, z + h + 0.05)) @ Matrix.Rotation(math.radians(90), 4, "X")); objs.append(o)
    # oluk (dam suyu): ön yüzden çıkan ahşap oluk
    o = kutu(f"{ad}_Oluk", x + w * 0.7, y - 0.6, z + h + 0.4, x + w * 0.7 + 0.18, y + 0.1, z + h + 0.5, AHSAP); objs.append(o)
    # kapı (seçilen yüzde): içe gömülü karanlık boşluk + tahta kapı (yarı açık bazen)
    kx = x + w * random.uniform(0.25, 0.6)
    objs.append(kutu(f"{ad}_KapiBosluk", kx, y - 0.02, z + 0.3, kx + 1.0, y + 0.25, z + 2.25, KARANLIK))
    renk = random.choice([AHSAP, AHSAP, MAVI, YESILK])
    kp = kutu(f"{ad}_Kapi", kx + 0.05, y + 0.05, z + 0.32, kx + 0.95, y + 0.12, z + 2.2, renk)
    if random.random() < 0.35: kp.data.transform(Matrix.Translation((kx + 0.05, y + 0.08, 0)) @ Matrix.Rotation(math.radians(-60), 4, "Z") @ Matrix.Translation((-(kx + 0.05), -(y + 0.08), 0)))
    objs.append(kp); objs.append(kutu(f"{ad}_Lento", kx - 0.15, y - 0.08, z + 2.25, kx + 1.15, y + 0.12, z + 2.42, AHSAP))
    for i in range(pencere):   # küçük pencereler (yan yüzler ve ön)
        px = x + w * (0.15 + 0.7 * (i + 0.5) / pencere); pz = z + 1.6 + (1.3 if kat2 and i % 2 else 0)
        if abs(px + 0.3 - (kx + 0.5)) < 1.0: continue
        objs.append(kutu(f"{ad}_Pencere{i}", px, y - 0.02, pz, px + 0.6, y + 0.2, pz + 0.75, KARANLIK))
        objs.append(kutu(f"{ad}_PencereLento{i}", px - 0.1, y - 0.06, pz + 0.75, px + 0.7, y + 0.1, pz + 0.86, AHSAP))
        if random.random() < 0.5: objs.append(kutu(f"{ad}_Kepenk{i}", px - 0.32, y - 0.06, pz, px - 0.02, y - 0.02, pz + 0.75, random.choice([MAVI, YESILK, AHSAP])))
    if kat2:   # ikinci kat: daha küçük kütle, arkaya yaslı
        w2, d2 = w * 0.55, d * 0.6; x2, y2 = x + w - w2 - 0.2, y + d - d2 - 0.2; z2 = z + h + 0.3
        objs.append(kutu_el(f"{ad}_Kat2", x2, y2, z2, x2 + w2, y2 + d2, z2 + 2.6, m, 0.05, 0.5, 0.02))
        objs.append(kutu_el(f"{ad}_Kat2Parapet", x2 - 0.05, y2 - 0.05, z2 + 2.6, x2 + w2 + 0.05, y2 + d2 + 0.05, z2 + 3.0, m, 0.04, 0.5))
        objs.append(kutu(f"{ad}_Kat2Kapi", x2 + 0.4, y2 - 0.02, z2, x2 + 1.3, y2 + 0.2, z2 + 1.9, KARANLIK))
    if merdiven:   # dış merdiven: yan duvara yaslı kerpiç basamaklar
        for k in range(int((h + 0.3) / 0.3)):
            objs.append(kutu_el(f"{ad}_Basamak{k}", x + w, y + 0.3 + k * 0.32, z, x + w + 0.9, y + 0.62 + k * 0.32, z + 0.3 * (k + 1), m, 0.03, 0.6))
    if kilim:   # damdan sarkan kilim
        k = random.choice(KILIMLER); kx2 = x + random.uniform(0.5, w - 2.0)
        duzlem(f"{ad}_Kilim", (kx2 + 0.7, y - 0.07, z + h - 0.4), (1.4, 2.0), (0, -1, 0), k); objs.append(bpy.context.object)
    if rotz: dondur(objs, (x, y, 0), rotz)
    def dp(px, py):   # (x, y) köşesi etrafında rotz döndürülmüş nokta
        a_ = math.radians(rotz); dx, dy = px - x, py - y
        return (x + dx * math.cos(a_) - dy * math.sin(a_), y + dx * math.sin(a_) + dy * math.cos(a_))
    KAPI_ONU.append((dp(kx + 0.5, y - 0.9), dp(kx - 0.6, y - 0.6), dp(kx + 1.6, y - 0.6), rotz))   # kapı önü, sol, sağ
    DAM.append((dp(x + w * 0.5, y + d * 0.5), z + h + 0.8, w, d, rotz, dp(x + w + 0.05, y + d * 0.5)))   # dam ortası, dam kotu, yan duvar dibi
    return objs

# ------------------------------------------------------------------ B: sur ve kapı (yıkık taş kemer)
def sur(x0, x1, y, h=4.2, kapi_x=None, kapi_g=4.2):
    """Taş temelli kerpiç sur; kapi_x'te kemerli geçit (yıkık üst)."""
    parca = [(x0, kapi_x - kapi_g / 2), (kapi_x + kapi_g / 2, x1)] if kapi_x else [(x0, x1)]
    for i, (a, b) in enumerate(parca):
        L_ = b - a; n_ = max(1, int(L_ / 6))
        for k in range(n_):
            xa, xb = a + L_ * k / n_, a + L_ * (k + 1) / n_; zt = yukseklik((xa + xb) / 2, y) - 0.4
            hh = h * random.uniform(0.75, 1.0) if random.random() < 0.3 else h
            kutu_el(f"SurTemel{i}_{k}", xa, y - 0.9, zt, xb, y + 0.9, zt + 1.4, TAS, 0.06, 0.6)
            kutu_el(f"Sur{i}_{k}", xa, y - 0.7, zt + 1.4, xb, y + 0.7, zt + hh, YIKIK if random.random() < 0.5 else SIVALAR[2], 0.09, 0.4, 0.03)
            for m_ in range(int((xb - xa) / 1.1)):   # mazgal dişleri: aşınmış, düzensiz
                if random.random() < 0.7: kutu_el(f"SurDis{i}_{k}_{m_}", xa + m_ * 1.1 + 0.15, y - 0.55, zt + hh - 0.05, xa + m_ * 1.1 + random.uniform(0.55, 0.8), y + 0.55, zt + hh + random.uniform(0.25, 0.55), SIVALAR[2], 0.06, 0.25, 0.08)
    if kapi_x:   # kemer: iki ayak + yarım daire kemer (taş bloklar) + kırık üst
        zt = yukseklik(kapi_x, y) - 0.4; g = kapi_g / 2
        for s in (-1, 1): kutu_el(f"KemerAyak{s}", kapi_x + s * g - (0.9 if s > 0 else 0) + (0 if s > 0 else -0.9) + (0.9 if s < 0 else 0), y - 1.0, zt, kapi_x + s * g + (0.9 if s > 0 else 0), y + 1.0, zt + 4.0, TAS, 0.05, 0.4)
        # kemer: tek parça halka kesiti (iç yarıçap g, dış g+0.75, derinlik 2.0); tepede kilit taşı bölgesi kırık (iki yay ucu sarkık)
        for parca_, (a0, a1) in enumerate(((0.0, 0.41 * math.pi), (0.6 * math.pi, math.pi))):
            bm = bmesh.new(); n_ = 10; ri, ro = g, g + 0.75; halka = []
            for k in range(n_ + 1):
                a_ = a0 + (a1 - a0) * k / n_; c, s_ = math.cos(a_), math.sin(a_)
                halka.append([bm.verts.new((kapi_x + c * r_, y + dy, zt + 4.0 + s_ * r_)) for (r_, dy) in ((ri, -1.0), (ro, -1.0), (ro, 1.0), (ri, 1.0))])
            for k in range(n_):
                for j in range(4): bm.faces.new((halka[k][j], halka[k][(j + 1) % 4], halka[k + 1][(j + 1) % 4], halka[k + 1][j]))
            bm.faces.new(halka[0][::-1]); bm.faces.new(halka[-1])
            bmesh.ops.subdivide_edges(bm, edges=list(bm.edges), cuts=2, use_grid_fill=True); elyapimi(bm, 0.06, 0.8)
            o = ag_nesne(f"Kemer{parca_}", bm, TAS)
            for p_ in o.data.polygons: p_.use_smooth = True
        for k in range(6): o = kutu_el(f"Moloz{k}", kapi_x + random.uniform(-3, 3), y + random.uniform(-3, -1.2), zt, 0, 0, 0, TAS) if False else None
        for k in range(7):   # yere düşmüş kemer taşları
            bx, by = kapi_x + random.uniform(-3.5, 3.5), y - random.uniform(1.3, 3.5); bz = yukseklik(bx, by)
            kutu_el(f"DusenTas{k}", bx, by, bz - 0.1, bx + random.uniform(0.4, 0.8), by + random.uniform(0.3, 0.6), bz + random.uniform(0.25, 0.45), TAS, 0.04, 0.12)
sur(-10, 92, -18, 4.2, kapi_x=40)

# ------------------------------------------------------------------ C: pazar meydanı çevresi (evler meydana bakar) + dış kümeler
evler = [  # (x, y, w, d, h, rotz, kat2, merdiven, kilim)
    (17, -12, 7, 6, 3.4, 0, False, True, True), (25, -13, 6, 5.5, 3.1, 0, False, False, False),   # güney sıra (sur içi), kapılar kuzeye (meydana) → rotz 180 ile
    (53, -13, 8, 6, 3.6, 0, True, False, True), (46, -13, 6, 5, 3.0, 0, False, False, False),
]
yer = []
# meydanın dört kenarı: her evin kapısı meydana bakacak şekilde (ev() kapıyı -y yüzüne koyar → rotz ile çevrilir)
for i, x in enumerate((19, 26.5, 33, 47, 54, 60)):        # kuzey kenar (y≈24), kapı güneye (meydana): rotz 0, köşe (x, 24)
    yer.append((x, 24.5, random.uniform(5.5, 7), random.uniform(5, 7), random.uniform(3.0, 3.8), 0, i % 3 == 1, i == 4, i % 2 == 0))
for i, y in enumerate((-8, 0, 8, 15)):                     # batı kenar (x≈16), kapı doğuya: rotz 90 → -y yüzü +x'e döner
    yer.append((15.5, y, random.uniform(5.5, 6.5), random.uniform(5, 6.5), random.uniform(3.0, 3.6), 90, i == 2, i == 1, i == 3))
for i, y in enumerate((-6, 2, 10, 17)):                    # doğu kenar (x≈64), kapı batıya: rotz -90
    yer.append((64.5, y + 6, random.uniform(5.5, 6.5), random.uniform(5, 6.5), random.uniform(3.0, 3.8), -90, i == 1, False, i == 0))
for i, x in enumerate((21, 28, 50, 57)):                   # güney kenar (sur içi, y≈-10), kapı kuzeye: rotz 180
    yer.append((x + 6, -10.5, random.uniform(5.5, 6.5), random.uniform(4.5, 5.5), random.uniform(3.0, 3.5), 180, False, i == 2, i == 1))
for k in range(26):                                        # meydan dışı kümeler (kuzey ve doğu yamaçlara doğru), yer işareti dolgusu
    bx, by = random.uniform(-15, 95), random.uniform(30, 62)
    if 66 < bx < 88 and 22 < by < 44: continue             # cami alanı
    yer.append((bx, by, random.uniform(5, 8), random.uniform(5, 7), random.uniform(2.8, 4.0), random.choice([0, 90, 180, -90]) + random.uniform(-8, 8), random.random() < 0.3, random.random() < 0.3, random.random() < 0.3))
for k, (x, y, w, d, h, r, k2, me, ki) in enumerate(yer):
    ev(f"Ev{k}", x, y, w, d, h, r, pencere=random.randint(1, 3), kat2=k2, merdiven=me, kilim=ki, yikik=random.random() < 0.18)

# ------------------------------------------------------------------ E (yer işareti): cami — kare harim, kubbe, minare (meydandan görünür)
def cami(x, y):
    z = yukseklik(x, y) - 0.3
    kutu_el("CamiHarim", x - 6, y - 6, z, x + 6, y + 6, z + 6.5, SIVALAR[3], 0.04, 0.5, 0.01)
    kutu_el("CamiKasnak", x - 4.2, y - 4.2, z + 6.5, x + 4.2, y + 4.2, z + 7.6, SIVALAR[3], 0.03, 0.5)
    bpy.ops.mesh.primitive_uv_sphere_add(radius=4.0, location=(x, y, z + 7.6), segments=40, ring_count=20); k = bpy.context.object; k.name = "CamiKubbe"
    bm = bmesh.new(); bm.from_mesh(k.data); bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < -0.05], context="VERTS"); elyapimi(bm, 0.05, 0.5); bm.to_mesh(k.data); bm.free()
    k.data.materials.append(KUBBE); k.data.shade_smooth()
    silindir("CamiAlem", x, y, z + 11.5, z + 12.3, 0.05, DEMIR, 6)
    mx, my = x + 8, y - 5; zm = yukseklik(mx, my) - 0.3
    kutu_el("MinareKaide", mx - 1.6, my - 1.6, zm, mx + 1.6, my + 1.6, zm + 5, SIVALAR[3], 0.04, 0.5)
    o = silindir("MinareGovde", mx, my, zm + 5, zm + 17, 1.1, SIVALAR[3], 20, 0.95)
    silindir("MinareSerefe", mx, my, zm + 15, zm + 15.5, 1.6, AHSAP, 20); silindir("MinareUst", mx, my, zm + 17, zm + 18.5, 0.95, SIVALAR[3], 20, 0.85)
    silindir("MinareKulah", mx, my, zm + 18.5, zm + 20.3, 1.0, KUBBE, 20, 0.05)
    for s in (-1, 1): kutu(f"CamiKapi{s}", x - 1.2, y - 6.05, z + 0.3, x + 1.2, y - 5.8, z + 3.2, KARANLIK) if s < 0 else None
    kutu_el("CamiAvluDuvar", x - 10, y - 13, z, x + 10, y - 12.4, z + 2.4, SIVALAR[2], 0.05, 0.5)
cami(77, 33)

# ------------------------------------------------------------------ E: cami avlusu (taş döşeme, şadırvan) + bodrum (3 oda; yardım görevlileri burada)
def avlu_ve_bodrum():
    z0 = yukseklik(72, 22); zb = z0 - 3.4; DUV = YIKIK; T = 0.4
    kutu("AvluDoseme", 66, 20.2, z0 - 0.05, 88, 26.9, z0 + 0.02, TAS) if False else None
    for k in range(9):   # avlu taş döşemesi (merdiven ağzı açık)
        x = 66 + k * 2.4
        if 69.5 < x + 1.2 < 74.6: kutu(f"AvluTasA{k}", x, 24.9, z0 - 0.08, x + 2.35, 26.9, z0 + 0.03, TAS); kutu(f"AvluTasB{k}", x, 20.2, z0 - 0.08, x + 2.35, 20.5, z0 + 0.03, TAS); continue
        kutu(f"AvluTas{k}", x, 20.2, z0 - 0.08, x + 2.35, 26.9, z0 + 0.03, TAS)
    silindir("SadirvanHavuz", 82, 23.5, z0, z0 + 0.7, 1.6, TAS, 8); silindir("SadirvanSu", 82, 23.5, z0 + 0.55, z0 + 0.62, 1.4, malz("Su", (0.05, 0.08, 0.08), 0.05), 8)
    silindir("SadirvanOrta", 82, 23.5, z0, z0 + 1.3, 0.25, TAS, 8)
    # merdiven: avludan güneye doğru iner (12 basamak), iki yanında kerpiç duvar
    for k in range(12):
        y1 = 24.8 - k * 0.32; zt = z0 - (k + 1) * (3.4 / 12)
        kutu(f"BodrumBasamak{k}", 70.6, y1 - 0.32, zb, 73.4, y1, zt + 0.02, TAS)
    for xa in (70.2, 73.4): kutu_el(f"MerdivenDuvar{xa}", xa, 20.4, zb, xa + 0.4, 24.9, z0 + 0.5, DUV, 0.03, 0.4)
    kutu_el("MerdivenKorkuluk", 70.2, 20.25, z0, 73.8, 20.65, z0 + 0.8, SIVALAR[2], 0.03, 0.4)   # boşluğun güney (düşme) kenarı; giriş kuzeyden
    # odalar: R1 giriş/koridor (70–74 × 14–20.6), R2 batı (63.6–70 × 13.6–20), R3 doğu (74–80.4 × 13.6–20)
    kutu("BodrumZemin", 63.2, 13.2, zb - 0.2, 80.8, 20.8, zb, TOPRAK)
    kutu("BodrumTavan", 63.2, 13.2, z0 - 0.45, 80.8, 20.6, z0 - 0.3, AHSAP)
    for x in [63.6 + i * 0.6 for i in range(29)]: kutu(f"TavanKiris{x:.1f}", x, 13.4, z0 - 0.62, x + 0.16, 20.6, z0 - 0.45, AHSAP)   # ahşap kirişli tavan
    def duvar(ad, x0_, y0_, x1_, y1_, kapilar_=()):
        """Duvar parçası; kapilar_: (eksen boyunca baş, son) → 2,1 m yüksek boşluk + lento."""
        yatay = (x1_ - x0_) > (y1_ - y0_); a, b = (x0_, x1_) if yatay else (y0_, y1_); im = a
        for (ka, kb) in sorted(kapilar_) + [(b, b)]:
            if ka - im > 0.05: kutu_el(f"{ad}_{im:.1f}", *( (im, y0_, zb, ka, y1_, z0 - 0.45) if yatay else (x0_, im, zb, x1_, ka, z0 - 0.45) ), DUV, 0.03, 0.4)
            if kb > ka: kutu(f"{ad}_Lento{ka:.1f}", *( (ka, y0_, zb + 2.1, kb, y1_, z0 - 0.45) if yatay else (x0_, ka, zb + 2.1, x1_, kb, z0 - 0.45) ), AHSAP)
            im = kb
    duvar("BodrumGuney", 63.2, 13.2, 80.8, 13.6); duvar("BodrumKuzeyBati", 63.2, 20.0, 70.2, 20.4); duvar("BodrumKuzeyDogu", 73.8, 20.0, 80.8, 20.4)
    duvar("BodrumBati", 63.2, 13.6, 63.6, 20.0); duvar("BodrumDogu", 80.4, 13.6, 80.8, 20.0)
    duvar("BodrumAra1", 70.0, 13.6, 70.4, 20.0, [(16.0, 17.1)]); duvar("BodrumAra2", 73.6, 13.6, 74.0, 20.0, [(16.0, 17.1)])   # R1↔R2, R1↔R3 kapıları (Unity'de menteşeli kapı)
    # eşyalar: R2 rehine odası (yer yatakları, su bidonları, battaniye), R3 milis deposu (sandık, cephane), R1 masa + fener
    yatak = malz("YerYatagi", (0.35, 0.28, 0.22), 0.95)
    for k in range(4): kutu_el(f"Yatak{k}", 64.0, 14.2 + k * 1.4, zb, 66.0, 15.3 + k * 1.4, zb + 0.18, random.choice(KILIMLER), 0.02, 0.3)
    for k, ad in enumerate(["plastic_bottle_gallon", "plastic_bottle_gallon", "wooden_bucket_01", "wicker_basket_01"]):
        yol = PH + f"{ad}/{ad}.gltf"
        if os.path.exists(yol): gltf(yol, (68.8, 14.3 + k * 0.6, zb), random.uniform(0, 360), boy=BOY.get(ad, 0.3) if "BOY" in globals() else 0.3)
    for k, ad in enumerate(["old_military_crate", "wooden_military_crate", "ammo_box", "old_military_crate", "metal_jerrycan"]):
        yol = PH + f"{ad}/{ad}.gltf"
        if os.path.exists(yol): gltf(yol, (78.5 - (k % 2) * 1.2, 14.4 + k * 1.1, zb), random.uniform(-10, 10), boy=0.45)
    kutu("R1Masa", 71.0, 15.0, zb + 0.72, 72.6, 15.9, zb + 0.77, AHSAP); kutu("R1MasaAyak", 71.1, 15.1, zb, 72.5, 15.8, zb + 0.72, AHSAP)
    BODRUM_ISIK.extend([(72.0, 15.5, zb + 1.1), (66.5, 17.0, zb + 2.3), (77.0, 17.0, zb + 2.3)])
BODRUM_ISIK = []
avlu_ve_bodrum()
# A: helikopter (iniş tepesinde; ekip buradan dağılır). Model ters geliyor → X ekseninde 180° çevir, kızaklarını araziye oturt
yol_h = KOK + "Assets/Fab/Baskin/arac/helikopter_animasyonlu/helikopter_animasyonlu.glb"
def heli(x, y, rotz):
    k = gltf(yol_h, (x, y, yukseklik(x, y)), rotz, uz=17.5)
    if not k: return
    bpy.context.view_layer.update(); cs = [o for o in k.children_recursive if o.type == "MESH"]
    pts = [o.matrix_world @ Vector(c) for o in cs for c in o.bound_box]; c = sum(pts, Vector()) / len(pts)
    M = Matrix.Translation(c) @ Matrix.Rotation(math.pi, 4, Vector((math.cos(math.radians(rotz)), math.sin(math.radians(rotz)), 0))) @ Matrix.Translation(-c)
    for o in cs: o.matrix_world = M @ o.matrix_world
    bpy.context.view_layer.update(); zmin = min((o.matrix_world @ Vector(cc)).z for o in cs for cc in o.bound_box)
    for o in cs: o.matrix_world = Matrix.Translation((0, 0, yukseklik(x, y) - zmin - 0.02)) @ o.matrix_world
if os.path.exists(yol_h): heli(82, -56, 140)

# ------------------------------------------------------------------ pazar: tezgâhlar (direk + tente + tezgâh), kuyu, sandıklar, çuvallar, eski araç
def tezgah(ad, x, y, rotz=0):
    objs = []; z = yukseklik(x, y)
    for (dx, dy) in ((0, 0), (2.6, 0), (0, 1.8), (2.6, 1.8)): objs.append(silindir(f"{ad}_Direk{dx}{dy}", x + dx, y + dy, z, z + 2.3, 0.05, AHSAP, 6))
    bpy.ops.mesh.primitive_grid_add(x_subdivisions=10, y_subdivisions=8, size=1, location=(x + 1.3, y + 0.9, z + 2.3)); t = bpy.context.object; t.name = f"{ad}_Tente"
    t.data.transform(Matrix.Diagonal((3.0, 2.2, 1, 1)))
    for v in t.data.vertices: v.co.z -= 0.25 * (1 - (2 * v.co.x / 3.0) ** 2) * (1 - (2 * v.co.y / 2.2) ** 2) + 0.03 * noise.noise(v.co * 3)
    t.data.materials.append(random.choice(TENTELER)); objs.append(t)
    objs.append(kutu(f"{ad}_Tezgah", x + 0.1, y + 0.2, z + 0.8, x + 2.5, y + 1.0, z + 0.88, AHSAP)); objs.append(kutu(f"{ad}_TezgahAlt", x + 0.2, y + 0.3, z, x + 2.4, y + 0.9, z + 0.8, AHSAP))
    for k in range(random.randint(3, 6)):   # tezgâh üstü mal: renkli küçük yığınlar
        mx = x + 0.3 + k * 0.38; objs.append(kutu_el(f"{ad}_Mal{k}", mx, y + 0.35, z + 0.88, mx + 0.32, y + 0.85, z + 0.88 + random.uniform(0.08, 0.2), random.choice(TENTELER + KILIMLER), 0.03, 0.2))
    dondur(objs, (x + 1.3, y + 0.9, 0), rotz)
for k, (x, y, r) in enumerate([(22, -2, 90), (22, 4, 90), (22, 10, 90), (56, -3, -90), (56, 4, -90), (56, 11, -90), (30, 17, 0), (36, 17, 0), (45, 17, 0)]):
    tezgah(f"Tezgah{k}", x, y, r)
# kuyu (meydan ortası)
zk = yukseklik(40, 5)
kuyu = silindir("KuyuBilezik", 40, 5, zk - 0.1, zk + 0.85, 1.25, TAS, 20); silindir("KuyuAgiz", 40, 5, zk + 0.7, zk + 0.9, 0.95, KARANLIK, 20)
for s in (-1, 1): silindir(f"KuyuDirek{s}", 40 + s * 1.1, 5, zk, zk + 2.4, 0.07, AHSAP, 6)
o = silindir("KuyuMil", 0, 0, -1.25, 1.25, 0.06, AHSAP, 6); o.data.transform(Matrix.Translation((40, 5, zk + 2.2)) @ Matrix.Rotation(math.radians(90), 4, "Y"))
silindir("KuyuKova", 40.2, 5, zk + 1.2, zk + 1.55, 0.16, DEMIR, 10, 0.2)
def esya(ad, konum, rotz=0, boy=None, uz=None):
    """Aynı model + boy bir kez içe aktarılır, sonrası bağlı kopya: boy 3 kademeye yuvarlanır (yüzlerce içe aktarma yerine birkaç)."""
    if boy: boy = round(boy * 4) / 4 if boy >= 1 else round(boy * 10) / 10
    yol = PH + f"{ad}/{ad}.gltf"
    return gltf(yol, (konum[0], konum[1], yukseklik(konum[0], konum[1])), rotz, boy=boy, uz=uz) if os.path.exists(yol) else None
for k in range(14):   # sandık, varil, bidon, çuval, kasa yığınları (tezgâh çevresi ve duvar dipleri)
    ad = random.choice(["wooden_crate_01", "wooden_crate_02", "barrel_03", "metal_jerrycan", "cement_bag", "plastic_crate_01", "old_military_crate", "plastic_bottle_gallon"])
    x, y = random.choice([(random.uniform(19, 25), random.uniform(-6, 14)), (random.uniform(54, 61), random.uniform(-6, 14)), (random.uniform(27, 50), random.uniform(18, 21))])
    esya(ad, (x, y), random.uniform(0, 360), boy={"wooden_crate_01": 0.6, "wooden_crate_02": 0.7, "barrel_03": 0.9, "metal_jerrycan": 0.45, "cement_bag": 0.25,
                                                 "plastic_crate_01": 0.35, "old_military_crate": 0.45, "plastic_bottle_gallon": 0.3}[ad])
esya("covered_car", (47.5, -4.5), 75, uz=4.6)            # brandalı eski araç (meydan köşesi)
esya("old_tyre", (49.8, -6.6), 30, uz=0.7); esya("old_tyre", (50.3, -6.2), 80, uz=0.7)
# ------------------------------------------------------------------ D–F–G: batı sokakları → konvoy yolu (vadi, ~300 m kıvrımlı) → tahliye helikopteri (fırtınanın içinde)
YOL = malz("Patika_Yol", (0.46, 0.35, 0.24), 1.0)
def serit(ad, noktalar, gen, m, yukselt=0.03):
    """Araziye oturan şerit yol (kenarları hafif dalgalı, kot araziden)."""
    bm = bmesh.new(); onceki = None
    for i in range(len(noktalar) - 1):
        a, b = Vector((*noktalar[i], 0)), Vector((*noktalar[i + 1], 0)); d = b - a; n_ = max(2, int(d.length / 1.2)); yan = Vector((-d.y, d.x, 0)).normalized()
        for k in range(n_ + (1 if i == len(noktalar) - 2 else 0)):
            p = a + d * (k / n_); w = gen / 2 * (1 + 0.18 * noise.noise(p * 0.25))
            l_, r_ = p - yan * w, p + yan * w
            cift = (bm.verts.new((l_.x, l_.y, yukseklik(l_.x, l_.y) + yukselt)), bm.verts.new((r_.x, r_.y, yukseklik(r_.x, r_.y) + yukselt)))
            if onceki: bm.faces.new((onceki[0], onceki[1], cift[1], cift[0]))
            onceki = cift
    return ag_nesne(ad, bm, m)
KONVOY = [(16, 21), (4, 24), (-8, 29), (-20, 36), (-30, 43), (-38, 50), (-44, 58)]
serit("KonvoyYolu", KONVOY, 4.5, YOL)
# yol boyu: terk edilmiş araç, varil barikatı, alçak taş duvarlar (siper), yanmış lastikler
esya("covered_car", (-14, 31.5), 32, uz=4.6); esya("old_tyre", (-12, 30.2), 0, uz=0.7); esya("old_tyre", (-11.5, 29.6), 50, uz=0.7)
for k, (x, y) in enumerate([(-24, 37.5), (-25.2, 38.4), (-23, 36.6)]): esya("barrel_03", (x, y), random.uniform(0, 360), boy=0.9)
for k, (x, y, r) in enumerate([(2, 28, 20), (-10, 25, 35), (-18, 41, 30), (-28, 38, 40), (-34, 52, 45), (-6, 34, 25)]):
    z = yukseklik(x, y); o = kutu_el(f"YolSiper{k}", x - 2.2, y - 0.35, z - 0.2, x + 2.2, y + 0.35, z + random.uniform(0.8, 1.15), TAS, 0.07, 0.4)
    dondur([o], (x, y, 0), r)
# G: tahliye helikopteri (vadinin ağzında, rotorlar dönüyor — oyunda animasyonlu)
if os.path.exists(yol_h): heli(-46, 62, 220)
# A: iniş tepesi — alçak taş duvarlar (çoban ağılı), kuru çalılar
for k in range(9):
    a_ = k / 9 * math.tau; cx, cy = 78 + math.cos(a_) * 14, -52 + math.sin(a_) * 10
    if 2 < k < 5: continue   # kapı tarafı açık
    z = yukseklik(cx, cy); kutu_el(f"AgilDuvar{k}", cx - 2.0, cy - 0.4, z - 0.2, cx + 2.0, cy + 0.4, z + random.uniform(0.6, 1.1), TAS, 0.07, 0.4)
CALI = malz("KuruCali", (0.32, 0.28, 0.18), 0.95)
for k in range(140):   # kuru çalılar: dağınık ikosferler (oyunda ucuz)
    x, y = random.uniform(-40, 120), random.uniform(-75, 75)
    if 14 < x < 66 and -16 < y < 26: continue
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=random.uniform(0.25, 0.6), location=(x, y, yukseklik(x, y) + 0.1)); c = bpy.context.object; c.name = f"Cali{k}"
    c.scale.z = 0.55; c.data.materials.append(CALI)


# ------------------------------------------------------------------ yaşanmışlık: hurmalar, çöl bitkileri, kayalar, köy eşyaları (Poly Haven CC0)
GOVDE = malz("EskiAhsapHurma", (0.33, 0.26, 0.18), 0.95); YAPRAK = malz("HurmaYaprak", (0.2, 0.26, 0.1), 0.7); KURU = malz("HurmaKuruYaprak", (0.42, 0.33, 0.2), 0.9)
def hurma(ad, x, y, boy=None):
    """Hurma ağacı: kavisli halkalı gövde + 16 sarkık yaprak (her yaprak: omurga + iki yanda ince yaprakçıklar), alta kurumuş yapraklar."""
    boy = boy or random.uniform(6.5, 11.0); z0 = yukseklik(x, y) - 0.2; egik = Vector((random.uniform(-1, 1), random.uniform(-1, 1), 0)).normalized() * random.uniform(0.3, 1.2)
    bm = bmesh.new(); seg = 18; halkalar = []
    for k in range(seg + 1):
        t_ = k / seg; c = Vector((x, y, z0)) + egik * (t_ * t_) + Vector((0, 0, boy * t_)); r = 0.24 - 0.06 * t_ + (0.02 if k % 2 else 0)
        halkalar.append([bm.verts.new(c + Vector((math.cos(a) * r, math.sin(a) * r, 0))) for a in [i * math.tau / 8 for i in range(8)]])
    for k in range(seg):
        for i in range(8): bm.faces.new((halkalar[k][i], halkalar[k][(i + 1) % 8], halkalar[k + 1][(i + 1) % 8], halkalar[k + 1][i]))
    ag_nesne(f"{ad}_Govde", bm, GOVDE)
    tepe = Vector((x, y, z0)) + egik + Vector((0, 0, boy))
    bm = bmesh.new(); bk = bmesh.new()
    for f_ in range(18):
        a = f_ / 18 * math.tau + random.uniform(-0.15, 0.15); kuru = False
        if f_ >= 16: continue   # kuru yapraklar çıkarıldı (zincir gibi görünüyordu)
        L_ = random.uniform(2.6, 3.6); dus = random.uniform(0.35, 0.9) if not kuru else random.uniform(1.4, 2.0)
        yon = Vector((math.cos(a), math.sin(a), 0)); yan = Vector((-yon.y, yon.x, 0)); hedef_bm = bk if kuru else bm
        def omurga(u): return tepe + yon * (L_ * u) + Vector((0, 0, L_ * (0.45 * u - dus * u * u)))
        for j in range(14):
            u = 0.12 + 0.86 * j / 13; p0 = omurga(u); uz = (0.42 if not kuru else 0.18) * math.sin(math.pi * min(1, u * 1.1)) + 0.08
            for s_ in (-1, 1):
                uc = p0 + yan * s_ * uz + Vector((0, 0, -0.35 * uz)) + yon * 0.22   # yaprakçık: ince, uca doğru öne yatık
                hedef_bm.faces.new((hedef_bm.verts.new(p0), hedef_bm.verts.new(omurga(u + 0.035)), hedef_bm.verts.new(uc)))
    ag_nesne(f"{ad}_Yaprak", bm, YAPRAK); ag_nesne(f"{ad}_KuruYaprak", bk, KURU)
# hurmalar: kuyu çevresi + meydan köşeleri + cami avlusu + kapı dışı (vaha hissi)
# (hurmalar kullanıcı isteğiyle kaldırıldı → yerine sarı kuru bitki öbekleri)
SARI = [malz("KuruOtSari", (0.78, 0.62, 0.28), 0.9), malz("KuruOtAcik", (0.86, 0.74, 0.42), 0.9), malz("KuruOtKoyu", (0.6, 0.45, 0.2), 0.9)]
def kuru_ot(ad, x, y, boy=None):
    """Sarı kuru ot öbeği: tabandan dışa açılan ince, kavisli yapraklar (çöl otu / sarı çalı)."""
    boy = boy or random.uniform(0.35, 0.9); z = yukseklik(x, y) - 0.02; bm = bmesh.new()
    for k in range(random.randint(18, 34)):
        a = random.uniform(0, math.tau); egim = random.uniform(0.25, 0.9); L_ = boy * random.uniform(0.6, 1.1); gen = random.uniform(0.012, 0.03)
        yon = Vector((math.cos(a), math.sin(a), 0)); yan = Vector((-yon.y, yon.x, 0)) * gen
        taban = Vector((x, y, z)) + yon * random.uniform(0, boy * 0.15)
        p1 = taban + yon * L_ * egim * 0.45 + Vector((0, 0, L_ * 0.75)); p2 = taban + yon * L_ * egim + Vector((0, 0, L_ * (0.9 - egim * 0.45)))
        v = [bm.verts.new(taban - yan), bm.verts.new(taban + yan), bm.verts.new(p1 + yan * 0.6), bm.verts.new(p1 - yan * 0.6), bm.verts.new(p2)]
        bm.faces.new((v[0], v[1], v[2], v[3])); bm.faces.new((v[3], v[2], v[4]))
    ag_nesne(ad, bm, random.choice(SARI))
for k in range(420):   # köy dışı + sokak kenarları + duvar dipleri (meydan ortası boş)
    x, y = random.uniform(-40, 120), random.uniform(-75, 75)
    if 22 < x < 58 and -8 < y < 18: continue
    kuru_ot(f"KuruOt{k}", x, y)
for (x0, y0, x1, y1) in ((-10, -16.5, 92, -16.0), (-10, -19.5, 92, -19.0)):   # sur dibi otları (iki yanda)
    for k in range(60): kuru_ot(f"SurOt{y0}_{k}", random.uniform(x0, x1), random.uniform(y0, y1), random.uniform(0.3, 0.6))
def dagit(adlar, n, alan, boy=(0.8, 1.2), uz=None, kacin=None, yuzey=True):
    """alan: (x0, x1, y0, y1); kacin: meydan gibi boş kalacak dikdörtgen."""
    for _ in range(n):
        x, y = random.uniform(alan[0], alan[1]), random.uniform(alan[2], alan[3])
        if kacin and kacin[0] < x < kacin[1] and kacin[2] < y < kacin[3]: continue
        ad = random.choice(adlar); o = esya(ad, (x, y), random.uniform(0, 360), boy=random.uniform(*boy) if not uz else None, uz=uz)
MEYDAN = (14, 66, -16, 26)
def sariya_boya():
    """Poly Haven çalı/ot malzemeleri: taban rengi sarı-saman ile çarpılır (kurumuş çöl bitkisi)."""
    for m in bpy.data.materials:
        if not any(k in m.name.lower() for k in ("shrub", "grass", "rooibos")) or m.get("sari") or not m.use_nodes: continue
        nt = m.node_tree; p = next((x for x in nt.nodes if x.type == "BSDF_PRINCIPLED"), None)
        if not p or not p.inputs["Base Color"].links: continue
        src = p.inputs["Base Color"].links[0].from_socket; hsv = nt.nodes.new("ShaderNodeHueSaturation")
        hsv.inputs["Hue"].default_value = 0.42; hsv.inputs["Saturation"].default_value = 0.85; hsv.inputs["Value"].default_value = 1.35   # yeşil → saman sarısı
        nt.links.new(src, hsv.inputs["Color"]); nt.links.new(hsv.outputs[0], p.inputs["Base Color"]); m["sari"] = True; m["pisir"] = True
dagit(["shrub_01", "shrub_02", "shrub_03", "wild_rooibos_bush"], 110, (-40, 120, -75, 75), boy=(0.5, 1.2), kacin=MEYDAN)
dagit(["grass_medium_01"], 160, (-40, 120, -75, 75), boy=(0.25, 0.5), kacin=MEYDAN)
dagit(["namaqualand_boulder_02", "namaqualand_boulder_04", "namaqualand_rocks_01"], 40, (-45, 125, -78, 78), boy=(0.6, 2.0), kacin=(-15, 95, -64, 66))   # köy ve iniş yolunun dışında
dagit(["namaqualand_stones_01", "sand_rocks_small_01"], 70, (-40, 120, -75, 75), boy=(0.3, 0.8), kacin=MEYDAN)
sariya_boya()
for (x, y, r) in ((-46, 0, 90), (-46, 40, 80), (124, -10, -90), (124, 35, -100), (0, -84, 0), (80, -84, 10)):   # vadi duvarları: kaya yüzleri (yamaca gömülü)
    o = esya("rock_face_01", (x, y), r, boy=9)
    if o: o.location.z -= 3.5
# kapı önleri: küpler, vazolar, sepetler, kovalar, tabure; bazı kapılarda ateş çukuru + tencere
KAP = ["ceramic_pot", "ceramic_vase_01", "ceramic_vase_03", "antique_ceramic_vase_01", "planter_pot_clay", "wicker_basket_01", "wicker_basket_02", "wooden_bucket_01", "wooden_bowl_01"]
BOY = {"ceramic_pot": 0.45, "ceramic_vase_01": 0.6, "ceramic_vase_03": 0.75, "antique_ceramic_vase_01": 0.55, "planter_pot_clay": 0.35, "wicker_basket_01": 0.35, "wicker_basket_02": 0.4,
       "wooden_bucket_01": 0.35, "wooden_bowl_01": 0.12, "wooden_stool_01": 0.45, "folding_wooden_stool": 0.5, "brass_pot_01": 0.3, "pot_enamel_01": 0.25, "small_lpg_tank": 0.6,
       "barrel_stove": 0.9, "rusted_wheel_rim_01": 0.6, "wooden_barrels_01": 1.2, "painted_wooden_bench": 0.5, "round_wooden_table_01": 0.7, "stone_fire_pit": 0.4}
for i, (on, sol, sag, r) in enumerate(KAPI_ONU):
    for k in range(random.randint(1, 4)):
        ad = random.choice(KAP); p_ = random.choice([sol, sag]); esya(ad, (p_[0] + random.uniform(-0.3, 0.3), p_[1] + random.uniform(-0.3, 0.3)), random.uniform(0, 360), boy=BOY[ad] * random.uniform(0.85, 1.15))
    if random.random() < 0.3: ad = random.choice(["wooden_stool_01", "folding_wooden_stool", "painted_wooden_bench"]); esya(ad, sag, r + random.uniform(-20, 20), boy=BOY[ad])
    if random.random() < 0.15: esya("stone_fire_pit", (on[0] + random.uniform(-1.5, 1.5), on[1] - 1.6), 0, boy=BOY["stone_fire_pit"]); esya(random.choice(["brass_pot_01", "pot_enamel_01"]), (on[0], on[1] - 1.6), 0, boy=0.28)
    if random.random() < 0.18: ad = random.choice(["small_lpg_tank", "barrel_stove", "rusted_wheel_rim_01", "wooden_barrels_01"]); esya(ad, (sol[0] - 0.4, sol[1]), random.uniform(0, 360), boy=BOY[ad])
# damlar: merdiven (yan duvara yaslı), çamaşır ipi + sarkan kumaşlar, dam üstü eşyalar
IP = malz("Ip", (0.5, 0.45, 0.38), 0.9)
for i, (orta, zd, w, d, r, yan) in enumerate(DAM):
    if random.random() < 0.3: esya(random.choice(["wooden_ladder"]), yan, r + 90, boy=zd - yukseklik(*yan) + 0.6)
    if random.random() < 0.35:   # çamaşır ipi: damda iki direk + 3–5 kumaş
        a_ = math.radians(r); ex, ey = math.cos(a_) * w * 0.35, math.sin(a_) * w * 0.35
        for s_ in (-1, 1): silindir(f"IpDirek{i}{s_}", orta[0] + s_ * ex, orta[1] + s_ * ey, zd - 0.1, zd + 1.5, 0.03, AHSAP, 6)
        o = silindir(f"Ip{i}", 0, 0, -w * 0.35, w * 0.35, 0.008, IP, 4); o.data.transform(Matrix.Translation((orta[0], orta[1], zd + 1.45)) @ Matrix.Rotation(a_, 4, "Z") @ Matrix.Rotation(math.radians(90), 4, "Y"))
        for k in range(random.randint(3, 5)):
            u = -0.8 + 1.6 * (k + 0.5) / 5; cx_, cy_ = orta[0] + ex * u, orta[1] + ey * u
            duzlem(f"Camasir{i}_{k}", (cx_, cy_, zd + 1.45 - 0.35), (random.uniform(0.4, 0.8), 0.7), (-math.sin(a_), math.cos(a_), 0), random.choice(KILIMLER + TENTELER))
    if random.random() < 0.4:
        for k in range(random.randint(1, 3)):
            ad = random.choice(["wicker_basket_01", "ceramic_pot", "wooden_barrels_01", "plastic_crate_01"] if True else []); bx, by = orta[0] + random.uniform(-1.5, 1.5), orta[1] + random.uniform(-1.5, 1.5)
            yol = PH + f"{ad}/{ad}.gltf"
            if os.path.exists(yol): gltf(yol, (bx, by, zd - 0.05), random.uniform(0, 360), boy=BOY.get(ad, 0.4))
# elektrik direkleri + teller: tepeden kapıya, meydan çevresi (köye sonradan gelmiş elektrik)
direk_yol = [(70, -40), (58, -32), (46, -24), (36, -12), (30, 2), (30, 16), (44, 22), (58, 20), (66, 30)]
tepeler = []
for k, (x, y) in enumerate(direk_yol):
    z = yukseklik(x, y); silindir(f"Direk{k}", x, y, z - 0.3, z + 7.5, 0.13, AHSAP, 8, 0.1)
    o = kutu(f"DirekKol{k}", x - 0.9, y - 0.06, z + 7.0, x + 0.9, y + 0.06, z + 7.12, AHSAP); tepeler.append(Vector((x, y, z + 7.05)))
TEL = malz("Tel", (0.03, 0.03, 0.03), 0.5)
for k in range(len(tepeler) - 1):
    for dx in (-0.8, 0.8):
        a, b = tepeler[k] + Vector((dx, 0, 0)), tepeler[k + 1] + Vector((dx, 0, 0)); bm = bmesh.new(); pts = []
        for j in range(13):
            u = j / 12; p = a.lerp(b, u); p.z -= 0.9 * 4 * u * (1 - u); pts.append(bm.verts.new(p))
        for j in range(12): bm.edges.new((pts[j], pts[j + 1]))
        o = ag_nesne(f"Tel{k}{dx}", bm, TEL); m_ = o.modifiers.new("kalinlik", "SKIN")
        for v in o.data.skin_vertices[0].data: v.radius = (0.012, 0.012)
        with bpy.context.temp_override(object=o, active_object=o, selected_objects=[o]): bpy.ops.object.modifier_apply(modifier=m_.name)

if not os.environ.get("DISA"):
    TOZ = bpy.data.materials.new("PusToz"); TOZ.use_nodes = True; tn = TOZ.node_tree.nodes; [tn.remove(x) for x in list(tn) if x.type == "BSDF_PRINCIPLED"]
    tv = tn.new("ShaderNodeVolumePrincipled"); tv.inputs["Color"].default_value = (0.9, 0.7, 0.48, 1); tv.inputs["Density"].default_value = 0.0
    nz = tn.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 0.08; nz.inputs["Detail"].default_value = 6; tc = tn.new("ShaderNodeTexCoord"); TOZ.node_tree.links.new(tc.outputs["Object"], nz.inputs[0])
    mr = tn.new("ShaderNodeMapRange"); mr.inputs["From Min"].default_value = 0.48; mr.inputs["To Max"].default_value = 0.06; TOZ.node_tree.links.new(nz.outputs[0], mr.inputs[0]); TOZ.node_tree.links.new(mr.outputs[0], tv.inputs["Density"])
    TOZ.node_tree.links.new(tv.outputs[0], next(x for x in tn if x.type == "OUTPUT_MATERIAL").inputs["Volume"])
    o = kutu("PusTozPerdesi", -45, -80, -1, 125, 80, 2.2, TOZ)   # yerden 2 m: rüzgârla sürüklenen kum perdesi (lekeli)
for i, (x, y, z) in enumerate(BODRUM_ISIK): isik(f"BodrumFener{i}", "POINT", (x, y, z), 35, (1.0, 0.62, 0.3), boy=0.08)
# ------------------------------------------------------------------ ışık: şafak (güneş alçak, turuncu) + kahverengi pus; gökyüzü
gunes = isik("Gunes", "SUN", (0, 0, 50), 7.5, (1.0, 0.58, 0.32), yon=(-0.95, -0.15, -0.26))
gunes.data.angle = math.radians(1.2)
w = bpy.data.worlds.new("Gok"); sc.world = w; w.use_nodes = True; nt = w.node_tree; bg = nt.nodes["Background"]
sky = nt.nodes.new("ShaderNodeTexSky")
try: sky.sky_type = "NISHITA"
except TypeError: pass
for k_, v_ in (("sun_elevation", math.radians(7)), ("sun_rotation", math.radians(95)), ("air_density", 2.5), ("dust_density", 6.0), ("altitude", 900.0)):
    if hasattr(sky, k_): setattr(sky, k_, v_)
nt.links.new(sky.outputs[0], bg.inputs[0]); bg.inputs[1].default_value = 0.22
vol = nt.nodes.new("ShaderNodeVolumePrincipled"); vol.inputs["Color"].default_value = (0.75, 0.55, 0.38, 1); vol.inputs["Density"].default_value = 0.0035; vol.inputs["Anisotropy"].default_value = 0.6
nt.nodes.remove(vol)
# toz pusu: haritayı saran hacim kutusu (dünya hacmi sonsuz olduğu için güneşi tümüyle söndürüyordu); oyunda HDRP sisi
if not os.environ.get("PUSSUZ"):
    pus = kutu("PusHacmi", -60, -90, -5, 140, 95, 45, bpy.data.materials.new("Pus"))
    pm = pus.data.materials[0]; pm.use_nodes = True; pn = pm.node_tree.nodes; [pn.remove(x) for x in list(pn) if x.type == "BSDF_PRINCIPLED"]
    pv = pn.new("ShaderNodeVolumePrincipled"); pv.inputs["Color"].default_value = (0.85, 0.62, 0.42, 1); pv.inputs["Density"].default_value = 0.006; pv.inputs["Anisotropy"].default_value = 0.55
    pm.node_tree.links.new(pv.outputs[0], next(x for x in pn if x.type == "OUTPUT_MATERIAL").inputs["Volume"])
KAMERALAR = {"meydan": ((40, -9, 1.7), (42, 15, 2.2), 24), "kapi": ((44, -38, 1.7), (40, -16, 3.0), 28), "tepe": ((84, -58, yukseklik(84, -58) + 1.7), (40, -10, 2.0), 30),
             "kus": ((100, -75, 45), (38, 10, 0), 30), "cami": ((52, 12, 1.7), (80, 30, 8), 26),
             "avlu": ((67, 26, 1.7), (73, 21, 0.0), 22), "heli": ((70, -46, 1.7), (82, -56, 2.0), 26),
             "konvoy": ((10, 23, 1.7), (-30, 44, 1.0), 24), "tahliye": ((-28, 44, 1.7), (-46, 62, 2.0), 24)}
_zb = yukseklik(72, 22) - 3.4
KAMERALAR["bodrum"] = ((72.0, 19.6, _zb + 1.6 + 100), (66.0, 15.0, _zb + 0.6), 16)   # +100 işareti: mutlak kot (aşağıda düzeltilir)
p_, h_, lens = KAMERALAR.get(KAMERA, KAMERALAR["meydan"])
p_ = (p_[0], p_[1], (yukseklik(p_[0], p_[1]) + p_[2]) if p_[2] < 3 else (p_[2] - 100 if p_[2] > 60 and KAMERA == "bodrum" else p_[2]))
cd = bpy.data.cameras.new("K"); cd.lens = lens; co = bpy.data.objects.new("K", cd); sc.collection.objects.link(co); co.location = p_
co.rotation_euler = (Vector(h_) - Vector(p_)).to_track_quat("-Z", "Y").to_euler(); sc.camera = co
for ad_, (pp, hh, ll) in KAMERALAR.items():   # tüm bakışlar dışa aktarmaya kaydedilsin (Unity önizleme)
    if ad_ == KAMERA: continue
    c2 = bpy.data.cameras.new(ad_); c2.lens = ll; o2 = bpy.data.objects.new("Kam_" + ad_, c2); sc.collection.objects.link(o2)
    pp = (pp[0], pp[1], (yukseklik(pp[0], pp[1]) + pp[2]) if pp[2] < 3 else (pp[2] - 100 if ad_ == "bodrum" else pp[2])); o2.location = pp; o2.rotation_euler = (Vector(hh) - Vector(pp)).to_track_quat("-Z", "Y").to_euler()
sc.render.engine = "CYCLES"; sc.cycles.samples = ORNEK; sc.cycles.use_denoising = True; sc.cycles.denoiser = "OPENIMAGEDENOISE"
sc.render.resolution_x = GEN; sc.render.resolution_y = int(GEN * 9 / 16)
sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"; sc.view_settings.exposure = 0.0
sc.cycles.volume_step_rate = 4.0; sc.cycles.volume_max_steps = 256
SIN = False
exec(open(KOK + "Araclar/vanta_kit/gercekcilik.py").read())
def birlestir():
    """Oyun için: aynı malzemeli ağları 40 m'lik hücrelerde tek nesnede birleştir (5000+ nesne → birkaç yüz; Unity içe aktarma belleği ve çizim çağrısı)."""
    from collections import defaultdict
    grup = defaultdict(list)
    for o in list(sc.objects):
        if o.type != "MESH" or o.hide_render or len(o.data.materials) != 1 or o.matrix_world.translation.z < -1000: continue
        if o.name.startswith(("Bodrum", "Pus", "Arazi")): continue   # Unity bunları adıyla arar / tek kalmalı
        c = o.matrix_world.translation; grup[(o.data.materials[0].name, int((c.x + 60) // 40), int((c.y + 90) // 40))].append(o)
    n0 = sum(len(v) for v in grup.values()); n1 = 0
    import resource, gc
    def bellek(): return resource.getrusage(resource.RUSAGE_SELF).ru_maxrss // 1024
    def katil(objs):
        with bpy.context.temp_override(active_object=objs[0], selected_editable_objects=objs, selected_objects=objs, object=objs[0]):
            bpy.ops.object.join()
        return objs[0]
    for gi, (key, objs) in enumerate(grup.items()):
        n1 += 1
        # örnek (instance) ağlar birleştirilmez: glTF'te tek ağ olarak paylaşılır (kopyalamak belleği patlatıyordu)
        objs = [o for o in objs if o.data.users == 1]
        if len(objs) < 2: continue
        if sum(len(o.data.vertices) for o in objs) > 1_500_000: print(f"@@BIRLESTIR_ATLA {key} {len(objs)}", flush=True); continue
        # küçük parçalar halinde birleştir (tek seferde binlerce nesne belleği patlatıyordu)
        while len(objs) > 1:
            yeni = []
            for k in range(0, len(objs), 24):
                parca = objs[k:k + 24]
                yeni.append(katil(parca) if len(parca) > 1 else parca[0])
            objs = yeni
        if gi % 40 == 0 or gi > len(grup) - 20:
            for me in [m for m in bpy.data.meshes if m.users == 0]: bpy.data.meshes.remove(me)
            gc.collect(); print(f"@@BIRLESTIR_ILERLEME {gi}/{len(grup)} tepe_bellek={bellek()}MB", flush=True)
    print(f"@@BIRLESTIR {n0} → {n1} nesne")
if os.environ.get("DISA"): print("@@SAHNE_HAZIR", flush=True); birlestir()
exec(open(KOK + "Araclar/vanta_kit/disa_aktar.py").read())
sc.render.filepath = CIKTI; bpy.ops.render.render(write_still=True); print("@@BITTI", CIKTI)
