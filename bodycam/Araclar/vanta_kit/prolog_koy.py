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
        for i in range(N): bm.faces.new((vs[j][i], vs[j][i + 1], vs[j + 1][i + 1], vs[j + 1][i]))
    o = ag_nesne("Arazi", bm, TOPRAK)
    for p in o.data.polygons: p.use_smooth = True
    return o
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
    yol = PH + f"{ad}/{ad}.gltf"
    return gltf(yol, (konum[0], konum[1], yukseklik(konum[0], konum[1])), rotz, boy=boy, uz=uz) if os.path.exists(yol) else None
for k in range(14):   # sandık, varil, bidon, çuval, kasa yığınları (tezgâh çevresi ve duvar dipleri)
    ad = random.choice(["wooden_crate_01", "wooden_crate_02", "barrel_03", "metal_jerrycan", "cement_bag", "plastic_crate_01", "old_military_crate", "plastic_bottle_gallon"])
    x, y = random.choice([(random.uniform(19, 25), random.uniform(-6, 14)), (random.uniform(54, 61), random.uniform(-6, 14)), (random.uniform(27, 50), random.uniform(18, 21))])
    esya(ad, (x, y), random.uniform(0, 360), boy={"wooden_crate_01": 0.6, "wooden_crate_02": 0.7, "barrel_03": 0.9, "metal_jerrycan": 0.45, "cement_bag": 0.25,
                                                 "plastic_crate_01": 0.35, "old_military_crate": 0.45, "plastic_bottle_gallon": 0.3}[ad])
esya("covered_car", (47.5, -4.5), 75, uz=4.6)            # brandalı eski araç (meydan köşesi)
esya("old_tyre", (49.8, -6.6), 30, uz=0.7); esya("old_tyre", (50.3, -6.2), 80, uz=0.7)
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
             "kus": ((100, -75, 45), (38, 10, 0), 30), "cami": ((52, 12, 1.7), (80, 30, 8), 26)}
p_, h_, lens = KAMERALAR.get(KAMERA, KAMERALAR["meydan"])
p_ = (p_[0], p_[1], (yukseklik(p_[0], p_[1]) + p_[2]) if p_[2] < 3 else p_[2])
cd = bpy.data.cameras.new("K"); cd.lens = lens; co = bpy.data.objects.new("K", cd); sc.collection.objects.link(co); co.location = p_
co.rotation_euler = (Vector(h_) - Vector(p_)).to_track_quat("-Z", "Y").to_euler(); sc.camera = co
for ad_, (pp, hh, ll) in KAMERALAR.items():   # tüm bakışlar dışa aktarmaya kaydedilsin (Unity önizleme)
    if ad_ == KAMERA: continue
    c2 = bpy.data.cameras.new(ad_); c2.lens = ll; o2 = bpy.data.objects.new("Kam_" + ad_, c2); sc.collection.objects.link(o2)
    pp = (pp[0], pp[1], (yukseklik(pp[0], pp[1]) + pp[2]) if pp[2] < 3 else pp[2]); o2.location = pp; o2.rotation_euler = (Vector(hh) - Vector(pp)).to_track_quat("-Z", "Y").to_euler()
sc.render.engine = "CYCLES"; sc.cycles.samples = ORNEK; sc.cycles.use_denoising = True; sc.cycles.denoiser = "OPENIMAGEDENOISE"
sc.render.resolution_x = GEN; sc.render.resolution_y = int(GEN * 9 / 16)
sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"; sc.view_settings.exposure = 0.0
sc.cycles.volume_step_rate = 4.0; sc.cycles.volume_max_steps = 256
SIN = False
exec(open(KOK + "Araclar/vanta_kit/gercekcilik.py").read())
exec(open(KOK + "Araclar/vanta_kit/disa_aktar.py").read())
sc.render.filepath = CIKTI; bpy.ops.render.render(write_still=True); print("@@BITTI", CIKTI)
