#!/usr/bin/env python3
"""
Chapter 1 v2 · Galata haritası üreticisi (tek kaynak).

Bu dosya haritanın bütün geometrisini (zemin, rıhtım, merdivenler, istinat duvarları, binalar) Unity koordinatlarında
üretir ve iki dosya yazar:
  _IstanbulGolgeleri/Haritalar/Ch1v2/ch1v2_yapilar.json(.gz) · ağlar (köşe, normal, UV, malzeme başına üçgenler)
  _IstanbulGolgeleri/Haritalar/Ch1v2/ch1v2_yerlesim.json  · eşyalar, ışıklar, saklanma yerleri, muhafızlar... (adım adım dolar)
Unity'deki kurucu bu dosyaları birebir kurar; Araclar/harita/onizleme aynı dosyaları tarayıcıda çizer (ekran görüntüsü).

Koordinatlar: x doğu, y yukarı, z kuzey (metre). Üçgen yönü: cross(b-a, c-a) dışarı bakar (Unity'de ön yüz).
Plan: docs/konsept/ch1-v2-kroki.png
"""
import json, math, os, random

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "_IstanbulGolgeleri", "Haritalar", "Ch1v2")

FLOOR = 3.1        # kat yüksekliği
ROOFS = ["Kiremit", "Kiremit2", "Kiremit3", "Kiremit4", "Kiremit5", "Kiremit6", "Kiremit4"]
WALLS = ["Siva1", "Siva2", "Siva3", "Siva4", "Siva5", "Siva6", "Siva7", "Siva8"]
WOODS = ["AhsapKaplama", "AhsapAsi", "AhsapSari", "AhsapGri"]
PLATEAU = 5.0      # Kuledibi düzlüğü yüksekliği
SEA = -1.3         # deniz seviyesi

# malzeme → (doku, metre başına tekrar, ton) · Unity ve önizleme aynı tabloyu kullanır
MATERIALS = {
    "Kaldirim":     {"tex": "PavingStones119", "tile": 2.2, "tint": [0.6, 0.58, 0.55], "rough": 0.85},   # eskimiş arnavut kaldırımı
    "Kaldirim2":    {"tex": "PavingStones130", "tile": 2.6, "tint": [0.62, 0.58, 0.54], "rough": 0.85},
    "Toprak2":      {"tex": "Ground054", "tile": 3.0, "tint": [0.9, 0.85, 0.78], "rough": 0.95},
    "Rihtim":       {"tex": "PavingStones119", "tile": 3.0, "tint": [0.7, 0.67, 0.63], "rough": 0.85},
    "Toprak":       {"tex": "Ground103", "tile": 3.0, "tint": [0.9, 0.85, 0.8], "rough": 0.95},
    # duvar paleti: neredeyse beyaz sıva dokusu boyanarak (Galata 1920: hardal, gül kurusu, aşı boyası, krem, açık yeşil, açık mavi, beyaz)
    # duvar paleti (1920 İstanbul fotoğraflarından): soluk, kirlenmiş, toprak tonları
    "Siva1":        {"tex": "Plaster007", "tile": 3.0, "tint": [0.76, 0.66, 0.51], "rough": 0.92},   # soluk hardal
    "Siva2":        {"tex": "Plaster007", "tile": 3.0, "tint": [0.74, 0.62, 0.55], "rough": 0.92},    # soluk somon
    "Siva3":        {"tex": "Plaster007", "tile": 3.0, "tint": [0.76, 0.74, 0.69], "rough": 0.92},   # kirli beyaz
    "Siva4":        {"tex": "Plaster007", "tile": 3.0, "tint": [0.62, 0.62, 0.6], "rough": 0.92},     # gri sıva
    "Siva5":        {"tex": "Plaster007", "tile": 3.0, "tint": [0.63, 0.65, 0.58], "rough": 0.92},   # soluk zeytin
    "Siva6":        {"tex": "PaintedPlaster017", "tile": 3.0, "tint": [0.74, 0.7, 0.62], "rough": 0.92},  # eski krem
    "Siva7":        {"tex": "Plaster007", "tile": 3.0, "tint": [0.6, 0.42, 0.35], "rough": 0.92},    # solmuş aşı boyası
    "Siva8":        {"tex": "PaintedPlaster012", "tile": 3.0, "tint": [0.84, 0.79, 0.7], "rough": 0.92},  # dökülmüş boyalı sıva
    "AhsapKaplama": {"tex": "WoodFloor051", "tile": 2.2, "tint": [0.6, 0.5, 0.4], "rough": 0.82},     # doğal, kararmış ahşap
    "AhsapAsi":     {"tex": "WoodFloor051", "tile": 2.2, "tint": [0.6, 0.38, 0.3], "rough": 0.82},    # solmuş aşı boyalı ahşap
    "AhsapSari":    {"tex": "WoodFloor051", "tile": 2.2, "tint": [0.74, 0.64, 0.46], "rough": 0.82},  # solmuş sarı ahşap
    "AhsapGri":     {"tex": "WoodFloor051", "tile": 2.2, "tint": [0.5, 0.48, 0.45], "rough": 0.85},   # yıpranmış gri ahşap
    "Tas":          {"tex": "Bricks097", "tile": 1.6, "tint": [0.9, 0.86, 0.8], "rough": 0.85},
    "TasDuvar":     {"tex": "Bricks085", "tile": 2.0, "tint": [0.85, 0.82, 0.78], "rough": 0.9},
    # çatı paleti: gerçek kil kiremit dokuları
    "Kiremit":      {"tex": "RoofingTiles012A", "tile": 2.0, "tint": [0.7, 0.52, 0.46], "rough": 0.8},   # koyu terrakota
    "Kiremit2":     {"tex": "RoofingTiles014A", "tile": 2.0, "tint": [0.78, 0.62, 0.56], "rough": 0.8},   # kızıl kahve
    "Kiremit3":     {"tex": "RoofingTiles011A", "tile": 2.0, "tint": [0.85, 0.78, 0.74], "rough": 0.82},  # koyu kızıl
    "Kiremit4":     {"tex": "RoofingTiles006", "tile": 2.0, "tint": [0.72, 0.66, 0.62], "rough": 0.85},    # eski kahverengi
    "Kiremit5":     {"tex": "RoofingTiles014A", "tile": 2.0, "tint": [0.46, 0.43, 0.41], "rough": 0.88},   # isli, yosunlu
    "Kiremit6":     {"tex": "RoofingTiles012A", "tile": 2.0, "tint": [0.62, 0.5, 0.42], "rough": 0.88},  # soluk, tozlu
    "Ahsap":        {"tex": "WoodFloor051", "tile": 1.5, "tint": [0.5, 0.36, 0.25], "rough": 0.75},
    "Kepenk":       {"tex": "WoodFloor051", "tile": 1.0, "tint": [0.32, 0.4, 0.34], "rough": 0.8},   # soluk yeşil panjur
    "Kepenk2":      {"tex": "WoodFloor051", "tile": 1.0, "tint": [0.45, 0.33, 0.25], "rough": 0.8},  # kahverengi panjur
    "Kepenk3":      {"tex": "WoodFloor051", "tile": 1.0, "tint": [0.55, 0.47, 0.38], "rough": 0.8},  # boyasız ahşap kafes
    "AhsapBoya":    {"tex": "WoodFloor051", "tile": 1.0, "tint": [0.78, 0.76, 0.7], "rough": 0.7},   # boyalı pencere kasası
    "Tahta":        {"tex": "Planks037A", "tile": 2.0, "tint": [0.6, 0.48, 0.36], "rough": 0.85},
    "Tente":        {"tex": "Fabric087", "tile": 1.5, "tint": [0.7, 0.28, 0.22], "rough": 0.95},
    "Tente2":       {"tex": "Fabric087", "tile": 1.5, "tint": [0.32, 0.48, 0.3], "rough": 0.95},
    "Tente3":       {"tex": "Fabric087", "tile": 1.5, "tint": [0.85, 0.75, 0.5], "rough": 0.95},
    "Tabela":       {"tex": "WoodFloor051", "tile": 1.0, "tint": [0.35, 0.22, 0.14], "rough": 0.7},
    "Demir":        {"tex": "Metal063", "tile": 1.0, "tint": [0.18, 0.18, 0.2], "rough": 0.5},
    "Cuval":        {"tex": "Fabric087", "tile": 0.8, "tint": [0.78, 0.66, 0.46], "rough": 1.0},
    "Metal":        {"tex": "Metal063", "tile": 1.5, "tint": [0.6, 0.6, 0.62], "rough": 0.5},
    "Kaya":         {"tex": "Rock030", "tile": 3.0, "tint": [0.75, 0.73, 0.7], "rough": 0.9},
    "Cam":          {"tex": None, "tile": 1.0, "tint": [0.07, 0.08, 0.1], "rough": 0.15},
    "CamIsik":      {"tex": None, "tile": 1.0, "tint": [1.0, 0.72, 0.38], "rough": 0.3, "emit": [1.0, 0.68, 0.32], "emit_power": 1.6},
    "Su":           {"tex": None, "tile": 1.0, "tint": [0.05, 0.12, 0.2], "rough": 0.05, "water": True},
    "Yaprak":       {"tex": "YaprakKume", "tile": 1.0, "tint": [0.92, 0.96, 0.88], "rough": 0.7, "alpha": True},   # üretilmiş yaprak kümesi (yaprak_kumesi_uret.py)
    "Yaprak2":      {"tex": "YaprakKume2", "tile": 1.0, "tint": [0.9, 0.95, 0.85], "rough": 0.7, "alpha": True},
    "ServiYaprak":  {"tex": "YaprakKume2", "tile": 1.0, "tint": [0.5, 0.62, 0.46], "rough": 0.75, "alpha": True},
    "Sarmasik":     {"tex": "LeafSet029", "tile": 1.0, "tint": [0.8, 0.95, 0.75], "rough": 0.7, "alpha": True},
    "Kabuk":        {"tex": "Bark007", "tile": 1.2, "tint": [0.8, 0.75, 0.7], "rough": 0.9},
    "Cim":          {"tex": "Grass004", "tile": 2.0, "tint": [0.8, 0.85, 0.7], "rough": 0.95},
    "Kursun":       {"tex": "Metal063", "tile": 4.0, "tint": [0.55, 0.58, 0.62], "rough": 0.45},
    "UzakSiva":     {"tex": "Plaster002", "tile": 6.0, "tint": [0.82, 0.78, 0.72], "rough": 0.95},
}

# ======================================================================================
#  Ağ yapıcı
# ======================================================================================
def sub(a, b): return (a[0] - b[0], a[1] - b[1], a[2] - b[2])
def add(a, b): return (a[0] + b[0], a[1] + b[1], a[2] + b[2])
def mul(a, k): return (a[0] * k, a[1] * k, a[2] * k)
def cross(a, b): return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])
def dot(a, b): return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]
def norm(a):
    l = math.sqrt(dot(a, a)) or 1.0
    return (a[0] / l, a[1] / l, a[2] / l)


class Mesh:
    def __init__(self, name, collide=True):
        self.name = name; self.collide = collide
        self.v = []; self.n = []; self.uv = []; self.tris = {}

    def _vert(self, p, n, uv):
        self.v.append(p); self.n.append(n); self.uv.append(uv)
        return len(self.v) - 1

    def poly(self, pts, mat, normal=None, uv_origin=None):
        """Dışbükey çokgen (3+ nokta). Normal verilmezse noktalardan hesaplanır; üçgenler normale göre yönlenir."""
        if normal is None: normal = norm(cross(sub(pts[1], pts[0]), sub(pts[2], pts[0])))
        normal = norm(normal)
        tile = MATERIALS[mat]["tile"]
        if abs(normal[1]) > 0.7:
            ax_u, ax_v = (1, 0, 0), (0, 0, 1)
        else:
            ax_u = norm(cross((0, 1, 0), normal)); ax_v = (0, 1, 0)
            if abs(normal[1]) > 0.05:  # eğik yüz (çatı): v eğim boyunca
                ax_v = norm(cross(normal, ax_u))
        o = uv_origin or (0, 0, 0)
        idx = [self._vert(p, normal, (dot(sub(p, o), ax_u) / tile, dot(sub(p, o), ax_v) / tile)) for p in pts]
        tl = self.tris.setdefault(mat, [])
        for i in range(1, len(idx) - 1):
            a, b, c = idx[0], idx[i], idx[i + 1]
            pa, pb, pc = self.v[a], self.v[b], self.v[c]
            if dot(cross(sub(pb, pa), sub(pc, pa)), normal) < 0: b, c = c, b
            tl += [a, b, c]

    def quad(self, a, b, c, d, mat, normal=None): self.poly([a, b, c, d], mat, normal)

    def card(self, pts, mat, normal):
        """Doku kartı: 4 köşeye dokunun tamamı (0..1) yayılır, iki yüzlü (yaprak kümeleri için)."""
        normal = norm(normal)
        uvs = [(0, 0), (0, 1), (1, 1), (1, 0)]
        for nn, order in ((normal, (0, 1, 2, 3)), (mul(normal, -1), (3, 2, 1, 0))):
            idx = [self._vert(pts[i], nn, uvs[i]) for i in order]
            tl = self.tris.setdefault(mat, [])
            for a, b, c in ((idx[0], idx[1], idx[2]), (idx[0], idx[2], idx[3])):
                pa, pb, pc = self.v[a], self.v[b], self.v[c]
                if dot(cross(sub(pb, pa), sub(pc, pa)), nn) < 0: b, c = c, b
                tl += [a, b, c]

    def box(self, x0, y0, z0, x1, y1, z1, mat, faces="xXyYzZ", top_mat=None, side_mat=None):
        P = lambda x, y, z: (x, y, z)
        if "X" in faces: self.quad(P(x1, y0, z0), P(x1, y1, z0), P(x1, y1, z1), P(x1, y0, z1), side_mat or mat, (1, 0, 0))
        if "x" in faces: self.quad(P(x0, y0, z1), P(x0, y1, z1), P(x0, y1, z0), P(x0, y0, z0), side_mat or mat, (-1, 0, 0))
        if "Z" in faces: self.quad(P(x1, y0, z1), P(x1, y1, z1), P(x0, y1, z1), P(x0, y0, z1), side_mat or mat, (0, 0, 1))
        if "z" in faces: self.quad(P(x0, y0, z0), P(x0, y1, z0), P(x1, y1, z0), P(x1, y0, z0), side_mat or mat, (0, 0, -1))
        if "Y" in faces: self.quad(P(x0, y1, z0), P(x0, y1, z1), P(x1, y1, z1), P(x1, y1, z0), top_mat or mat, (0, 1, 0))
        if "y" in faces: self.quad(P(x0, y0, z1), P(x0, y0, z0), P(x1, y0, z0), P(x1, y0, z1), mat, (0, -1, 0))

    def to_json(self):
        r = lambda x: round(x, 3)
        return {
            "name": self.name, "collide": self.collide,
            "v": [r(c) for p in self.v for c in p],
            "n": [round(c, 2) for p in self.n for c in p],
            "uv": [r(c) for p in self.uv for c in p],
            "sub": [{"mat": m, "tri": t} for m, t in self.tris.items() if t],
        }

# ======================================================================================
#  Zemin, rıhtım, merdivenler
# ======================================================================================
def ground(meshes):
    g = Mesh("Zemin_Sokaklar")
    # şehir zemini (y=0): x -38..38, z -24..20 ; bina tabanları üstünde durur
    g.box(-38, -0.6, -18, 38, 0, 20, "Kaldirim", faces="Y")   # rıhtımla üst üste binmesin (z-fighting)
    # meydan biraz farklı taş
    g.box(-27, 0.0, -6, -12, 0.015, 6, "Kaldirim2", faces="Y")
    meshes.append(g)
    q = Mesh("Rihtim")
    q.box(-38, -0.6, -24, 38, 0.0, -18, "Rihtim", faces="Y")
    q.box(-38, SEA - 0.5, -24.3, 38, 0.0, -24, "TasDuvar", faces="z")          # rıhtım duvarı (denize bakan)
    q.box(-38, -0.02, -24.35, 38, 0.12, -24.0, "Tas", faces="YzZ")              # rıhtım kenar taşı
    meshes.append(q)
    # iskele (Yorgo): tahta, kazıklar
    p = Mesh("Iskele")
    p.box(-33, -0.25, -33, -28, 0.0, -24, "Tahta", faces="YxXz")
    for x in (-32.7, -28.3):
        for z in (-32.6, -29.8, -27, -24.6):
            p.box(x - 0.15, SEA - 1.2, z - 0.15, x + 0.15, 0.25, z + 0.15, "Ahsap")
    meshes.append(p)
    # deniz (çarpışmasız)
    w = Mesh("Deniz", collide=False)
    w.box(-90, SEA - 0.2, -90, 90, SEA, -24, "Su", faces="Y")
    meshes.append(w)
    # Kuledibi düzlüğü (y=5) ve istinat duvarları
    k = Mesh("Kuledibi_Duzlugu")
    k.box(-16.5, 0, 20, 38, PLATEAU, 34, "Kaldirim", faces="Y")
    k.box(-38, 0, 24, -16.5, PLATEAU, 34, "Kaldirim", faces="Y")
    k.box(-16.5, 0, 20, 12, PLATEAU, 20.6, "TasDuvar", faces="z")              # merdivenin batısı
    k.box(17, 0, 20, 38, PLATEAU, 20.6, "TasDuvar", faces="z")                 # merdivenin doğusu
    k.box(-38, 0, 24, -19, PLATEAU, 24.6, "TasDuvar", faces="z")
    k.box(-16.5, PLATEAU, 20, 12, PLATEAU + 0.9, 20.35, "Tas")                   # korkuluk duvarı
    k.box(17, PLATEAU, 20, 38, PLATEAU + 0.9, 20.35, "Tas")
    meshes.append(k)
    # merdivenler: görsel basamaklar + görünmez rampa (NavMesh için ayrı, aşağıda)
    for name, (x0, z0, x1, z1) in (("Yuksekkaldirim", (12, 6, 17, 20)), ("DarMerdiven", (-19, 10, -16.5, 24))):
        s = Mesh("Merdiven_" + name)
        steps = int((z1 - z0) / 0.5)
        for i in range(steps):
            y = PLATEAU * (i + 1) / steps
            za, zb = z0 + (z1 - z0) * i / steps, z0 + (z1 - z0) * (i + 1) / steps
            s.box(x0, 0, za, x1, y, zb, "Tas", faces="YzxX")
        # yan duvarlar
        s.box(x0 - 0.35, 0, z0, x0, PLATEAU + 0.8, z1, "TasDuvar", faces="xXYzZ")
        s.box(x1, 0, z0, x1 + 0.35, PLATEAU + 0.8, z1, "TasDuvar", faces="xXYzZ")
        meshes.append(s)
        r = Mesh("Rampa_" + name, collide=True)   # görünmez yürüme yüzeyi
        r.quad((x0, 0.02, z0), (x0, PLATEAU + 0.02, z1), (x1, PLATEAU + 0.02, z1), (x1, 0.02, z0), "Kaldirim", (0, 1, 0))
        r.invisible = True
        meshes.append(r)
    # hazire (servili mezarlık): toprak zemin, alçak taş duvar
    h = Mesh("Hazire")
    h.box(-2, PLATEAU, 21, 9, PLATEAU + 0.02, 33, "Toprak", faces="Y")
    for (a, b, c, d) in ((-2, 21, 9, 21.35), (-2, 32.65, 9, 33), (-2, 21, -1.65, 33), (8.65, 21, 9, 26), (8.65, 28.5, 9, 33)):
        h.box(a, PLATEAU, b, c, PLATEAU + 0.7, d, "Tas")
    meshes.append(h)


# ======================================================================================
#  Binalar
# ======================================================================================
class Building:
    def __init__(self, name, x0, z0, x1, z1, floors, y0=0.0, mat=None, doors="", cumba="", shops="", roof="hip", seed=0, inner=False, simple=False):
        self.name, self.x0, self.z0, self.x1, self.z1, self.floors, self.y0 = name, x0, z0, x1, z1, floors, y0
        self.simple = simple
        self.doors, self.cumba, self.shops, self.roof, self.inner = doors, cumba, shops, roof, inner
        self.rnd = random.Random(seed or hash(name) & 0xffff)
        self.mat = mat or self.rnd.choice(["Siva1", "Siva2", "Siva3", "Siva4", "AhsapKaplama"])

    def build(self, meshes, into=None):
        m = into or Mesh("Bina_" + self.name)
        x0, z0, x1, z1, y0 = self.x0, self.z0, self.x1, self.z1, self.y0
        H = self.floors * FLOOR + 0.4
        wall = self.mat
        # gövde
        m.box(x0, y0, z0, x1, y0 + H, z1, wall, faces="xXzZ")
        # kaide taşı ve kat silmeleri
        m.box(x0 - 0.06, y0, z0 - 0.06, x1 + 0.06, y0 + 0.7, z1 + 0.06, "Tas", faces="xXzZY")
        for f in range(1, self.floors + 1):
            yy = y0 + f * FLOOR
            m.box(x0 - 0.12, yy - 0.09, z0 - 0.12, x1 + 0.12, yy + 0.09, z1 + 0.12, "Tas", faces="xXzZYy")
        # cepheler
        sides = {"S": ((x0, z0), (x1, z0), (0, 0, -1)), "N": ((x1, z1), (x0, z1), (0, 0, 1)),
                 "W": ((x0, z1), (x0, z0), (-1, 0, 0)), "E": ((x1, z0), (x1, z1), (1, 0, 0))}
        for key, (a, b, n) in sides.items():
            self.facade(m, a, b, n, key, H)
        # çatı
        self.roof_mesh(m, H)
        if into is None: meshes.append(m)

    def facade(self, m, a, b, n, key, H):
        y0 = self.y0
        L = math.hypot(b[0] - a[0], b[1] - a[1])
        if L < 2.2: return
        t = ((b[0] - a[0]) / L, 0.0, (b[1] - a[1]) / L)     # cephe boyunca birim vektör (soldan sağa, dışarıdan bakınca)
        nn = n
        def P(s, y, off=0.0):
            return (a[0] + t[0] * s + nn[0] * off, y, a[1] + t[2] * s + nn[2] * off)
        bays = max(1, int((L - 1.0) / 2.6))
        step = L / bays
        door_bays = set()
        if key in self.doors:
            door_bays.add(bays // 2)
        shop = key in self.shops
        for f in range(self.floors):
            yb = y0 + f * FLOOR
            for i in range(bays):
                c = step * (i + 0.5)
                if f == 0 and i in door_bays:
                    self.door(m, P, c, yb)
                    continue
                if f == 0 and shop:
                    self.shopfront(m, P, c, yb, min(step - 0.5, 2.4))
                    continue
                if self.simple:
                    lit = self.rnd.random() < 0.18
                    m.quad(P(c - 0.45, yb + 0.9, 0.02), P(c - 0.45, yb + 2.3, 0.02), P(c + 0.45, yb + 2.3, 0.02), P(c + 0.45, yb + 0.9, 0.02), "CamIsik" if lit else "Cam")
                    continue
                self.window(m, P, c, yb + (1.0 if f == 0 else 0.9), lit=self.rnd.random() < 0.22, shutters=self.rnd.random() < 0.55)
        # cumba: üst katlarda cephenin ortasında dışa taşan ahşap çıkma
        if key in self.cumba and self.floors >= 2 and L > 6:
            cw = min(3.2, L * 0.4); c = L / 2
            yb = y0 + FLOOR + 0.25; yt = y0 + self.floors * FLOOR - 0.3
            d = 0.85
            pts = lambda s, y, o: P(s, y, o)
            # gövde
            m.quad(pts(c - cw / 2, yb, d), pts(c - cw / 2, yt, d), pts(c + cw / 2, yt, d), pts(c + cw / 2, yb, d), "AhsapKaplama", nn)
            m.quad(pts(c - cw / 2, yb, 0), pts(c - cw / 2, yt, 0), pts(c - cw / 2, yt, d), pts(c - cw / 2, yb, d), "AhsapKaplama", mul(t, -1))
            m.quad(pts(c + cw / 2, yb, d), pts(c + cw / 2, yt, d), pts(c + cw / 2, yt, 0), pts(c + cw / 2, yb, 0), "AhsapKaplama", t)
            m.quad(pts(c - cw / 2, yb, 0), pts(c - cw / 2, yb, d), pts(c + cw / 2, yb, d), pts(c + cw / 2, yb, 0), "Ahsap", (0, -1, 0))
            # cumba pencereleri
            for f in range(1, self.floors):
                yy = y0 + f * FLOOR + 0.9
                for s in (c - cw / 3, c, c + cw / 3):
                    lit = self.rnd.random() < 0.3
                    m.quad(pts(s - 0.35, yy, d + 0.02), pts(s - 0.35, yy + 1.3, d + 0.02), pts(s + 0.35, yy + 1.3, d + 0.02), pts(s + 0.35, yy, d + 0.02), "CamIsik" if lit else "Cam", nn)
                    self.frame(m, lambda ss, y, o: pts(ss, y, d + o), s, yy, 0.7, 1.3)
            # cumba çatısı (eğik)
            m.quad(pts(c - cw / 2 - 0.1, yt, d + 0.15), pts(c - cw / 2 - 0.1, yt + 0.45, -0.05), pts(c + cw / 2 + 0.1, yt + 0.45, -0.05), pts(c + cw / 2 + 0.1, yt, d + 0.15), "Kiremit", norm(add(nn, (0, 1.8, 0))))
            # konsollar
            for s in (c - cw / 2 + 0.2, c + cw / 2 - 0.2):
                m.quad(P(s - 0.06, yb - 0.7, 0.02), P(s - 0.06, yb, d), P(s + 0.06, yb, d), P(s + 0.06, yb - 0.7, 0.02), "Ahsap", norm(add(nn, (0, -1, 0))))

    def frame(self, m, P, c, y, w, h, depth=0.07):
        k = 0.08
        for (s0, s1, ya, yb_) in ((c - w / 2 - k, c + w / 2 + k, y - k, y), (c - w / 2 - k, c + w / 2 + k, y + h, y + h + k),
                                  (c - w / 2 - k, c - w / 2, y, y + h), (c + w / 2, c + w / 2 + k, y, y + h)):
            # öne bakan çerçeve parçası
            m.quad(P(s0, ya, depth), P(s0, yb_, depth), P(s1, yb_, depth), P(s1, ya, depth), "Ahsap")
        # denizlik
        m.quad(P(c - w / 2 - 0.15, y - k, depth + 0.1), P(c - w / 2 - 0.15, y - k + 0.06, depth + 0.1), P(c + w / 2 + 0.15, y - k + 0.06, depth + 0.1), P(c + w / 2 + 0.15, y - k, depth + 0.1), "Tas")

    def window(self, m, P, c, y, lit=False, shutters=False):
        w, h = 0.95, 1.45
        m.quad(P(c - w / 2, y, 0.02), P(c - w / 2, y + h, 0.02), P(c + w / 2, y + h, 0.02), P(c + w / 2, y, 0.02), "CamIsik" if lit else "Cam")
        # kayıt (haç)
        m.quad(P(c - 0.025, y, 0.04), P(c - 0.025, y + h, 0.04), P(c + 0.025, y + h, 0.04), P(c + 0.025, y, 0.04), "Ahsap")
        m.quad(P(c - w / 2, y + h * 0.62 - 0.025, 0.04), P(c - w / 2, y + h * 0.62 + 0.025, 0.04), P(c + w / 2, y + h * 0.62 + 0.025, 0.04), P(c + w / 2, y + h * 0.62 - 0.025, 0.04), "Ahsap")
        self.frame(m, P, c, y, w, h)
        if shutters:
            open_ = self.rnd.random() < 0.6
            for sgn in (-1, 1):
                if open_:
                    s0 = c + sgn * (w / 2 + 0.1); s1 = s0 + sgn * w / 2
                    a, b = (s0, s1) if sgn > 0 else (s1, s0)
                    m.quad(P(a, y, 0.09), P(a, y + h, 0.09), P(b, y + h, 0.09), P(b, y, 0.09), "Kepenk")
                else:
                    a, b = (c, c + w / 2) if sgn > 0 else (c - w / 2, c)
                    m.quad(P(a, y, 0.08), P(a, y + h, 0.08), P(b, y + h, 0.08), P(b, y, 0.08), "Kepenk")

    def door(self, m, P, c, y):
        w, h = 1.3, 2.4
        m.quad(P(c - w / 2, y, 0.03), P(c - w / 2, y + h, 0.03), P(c + w / 2, y + h, 0.03), P(c + w / 2, y, 0.03), "Ahsap")
        self.frame(m, P, c, y, w, h, 0.1)
        # kapı üstü küçük saçak
        m.quad(P(c - w / 2 - 0.3, y + h + 0.25, 0.7), P(c - w / 2 - 0.3, y + h + 0.5, 0.0), P(c + w / 2 + 0.3, y + h + 0.5, 0.0), P(c + w / 2 + 0.3, y + h + 0.25, 0.7), "Kiremit")
        # basamak
        m.box(*self._world_box(P, c - w / 2 - 0.2, c + w / 2 + 0.2, y, y + 0.15, 0.0, 0.45), "Tas")

    def _world_box(self, P, s0, s1, ya, yb, o0, o1):
        pts = [P(s0, ya, o0), P(s1, ya, o1), P(s0, yb, o1), P(s1, yb, o0)]
        xs = [p[0] for p in pts]; zs = [p[2] for p in pts]
        return (min(xs), ya, min(zs), max(xs), yb, max(zs))

    def shopfront(self, m, P, c, y, w):
        h = 2.5
        # açık dükkân: kepenk yarı açık, içi karanlık, üstte tente
        m.quad(P(c - w / 2, y + 0.3, 0.02), P(c - w / 2, y + h, 0.02), P(c + w / 2, y + h, 0.02), P(c + w / 2, y + 0.3, 0.02), "Cam")
        m.quad(P(c - w / 2, y + h * 0.55, 0.05), P(c - w / 2, y + h, 0.05), P(c + w / 2, y + h, 0.05), P(c + w / 2, y + h * 0.55, 0.05), "Kepenk")
        self.frame(m, P, c, y + 0.3, w, h - 0.3, 0.09)
        m.quad(P(c - w / 2 - 0.1, y + h + 0.1, 0.0), P(c - w / 2 - 0.1, y + h + 0.1, 0.0), P(c + w / 2 + 0.1, y + h + 0.1, 0.0), P(c + w / 2 + 0.1, y + h + 0.1, 0.0), "Tente")
        m.quad(P(c - w / 2 - 0.1, y + h - 0.45, 1.3), P(c - w / 2 - 0.1, y + h + 0.15, 0.0), P(c + w / 2 + 0.1, y + h + 0.15, 0.0), P(c + w / 2 + 0.1, y + h - 0.45, 1.3), "Tente")

    def roof_mesh(self, m, H):
        x0, z0, x1, z1 = self.x0 - 0.45, self.z0 - 0.45, self.x1 + 0.45, self.z1 + 0.45
        y = self.y0 + H
        w, d = x1 - x0, z1 - z0
        rh = min(w, d) * 0.32
        roofm = self.rnd.choice(ROOFS)
        # alt saçak (soffit)
        m.quad((x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1), "Ahsap", (0, -1, 0))
        if self.roof == "flat" or min(w, d) > 14:
            # büyük binalar: alçak kırma çatı + teras duvarı
            rh = min(rh, 2.2)
        if w >= d:
            r0 = (x0 + d / 2, y + rh, (z0 + z1) / 2); r1 = (x1 - d / 2, y + rh, (z0 + z1) / 2)
            m.poly([(x0, y, z0), r0, r1, (x1, y, z0)], roofm)           # güney eğim
            m.poly([(x1, y, z1), r1, r0, (x0, y, z1)], roofm)           # kuzey eğim
            m.poly([(x0, y, z1), r0, (x0, y, z0)], roofm)               # batı üçgen
            m.poly([(x1, y, z0), r1, (x1, y, z1)], roofm)               # doğu üçgen
        else:
            r0 = ((x0 + x1) / 2, y + rh, z0 + w / 2); r1 = ((x0 + x1) / 2, y + rh, z1 - w / 2)
            m.poly([(x0, y, z1), r1, r0, (x0, y, z0)], roofm)
            m.poly([(x1, y, z0), r0, r1, (x1, y, z1)], roofm)
            m.poly([(x0, y, z0), r0, (x1, y, z0)], roofm)
            m.poly([(x1, y, z1), r1, (x0, y, z1)], roofm)
        # baca
        cx = self.x0 + (self.x1 - self.x0) * self.rnd.uniform(0.25, 0.75)
        cz = self.z0 + (self.z1 - self.z0) * self.rnd.uniform(0.3, 0.7)
        m.box(cx - 0.3, y, cz - 0.3, cx + 0.3, y + rh + 0.9, cz + 0.3, "TasDuvar")
        m.box(cx - 0.38, y + rh + 0.9, cz - 0.38, cx + 0.38, y + rh + 1.02, cz + 0.38, "Tas")


def courtyard(name, x0, z0, x1, z1, cx0, cz0, cx1, cz1, floors, gates, mat, meshes, seed):
    """Avlulu bina: avlunun çevresinde dört kanat; 'gates' = [(taraf, merkez, genişlik)] kanadı ikiye böler."""
    wings = {"S": (x0, z0, x1, cz0), "N": (x0, cz1, x1, z1), "W": (x0, cz0, cx0, cz1), "E": (cx1, cz0, x1, cz1)}
    for side, (a, b, c, d) in wings.items():
        if c - a < 0.5 or d - b < 0.5: continue
        gs = [g for g in gates if g[0] == side]
        parts = [(a, b, c, d)]
        for _, center, width in gs:
            np_ = []
            for (pa, pb, pc, pd) in parts:
                if side in "SN":
                    if pa < center - width / 2 and center + width / 2 < pc:
                        np_ += [(pa, pb, center - width / 2, pd), (center + width / 2, pb, pc, pd)]
                    else: np_.append((pa, pb, pc, pd))
                else:
                    if pb < center - width / 2 and center + width / 2 < pd:
                        np_ += [(pa, pb, pc, center - width / 2), (pa, center + width / 2, pc, pd)]
                    else: np_.append((pa, pb, pc, pd))
            parts = np_
        for i, (pa, pb, pc, pd) in enumerate(parts):
            Building("%s_%s%d" % (name, side, i), pa, pb, pc, pd, floors, mat=mat, seed=seed + i * 7 + ord(side),
                     doors="", cumba="").build(meshes)
    # avlu zemini (taş)
    m = Mesh(name + "_Avlu")
    m.box(cx0, 0.0, cz0, cx1, 0.02, cz1, "Rihtim", faces="Y")
    meshes.append(m)


# ======================================================================================
#  Plan (docs/konsept/ch1-v2-kroki.png ile aynı)
# ======================================================================================
def buildings(meshes):
    import binalar as BN
    K = lambda *args, **kw: BN.make(meshes, Mesh, *args, **kw)
    # rıhtım caddesinin kuzeyi (z -14..-9)
    K("Han", -38, -14, -24, -9, "han", 2, front="S", doors="S", seed=11)
    K("Kahvehane", -21.5, -14, -11, -9, "dukkan", 2, front="S", doors="S", seed=12, mat="Siva7")
    K("Gumruk_Ambari", -6, -14, 7, -9, "han", 1, front="S", doors="SN", seed=13, mat="TasDuvar")
    K("Rihtim_Ev", 30, -14, 38, -6, "osmanli", 3, front="W", doors="W", seed=14)
    # orta şerit (z -6..6)
    K("Meydan_Bati_Ev", -38, -6, -27, 6, "osmanli", 3, front="E", doors="E", seed=21)
    K("Levanten_A", -6, -6, 2, 6, "levanten", 4, front="W", doors="W", seed=22)
    K("Osmanli_Kose", 2, -6, 10, 6, "osmanli", 3, front="N", doors="N", seed=23)
    K("Dukkanlar_Orta", 10, -6, 24, 6, "dukkan", 2, front="S", doors="", seed=24)
    K("Dogu_Ev", 28, -6, 38, 6, "kucuk", 2, front="W", doors="W", seed=25)
    # kuzey şerit (z 10..20), arkası düzlüğün istinat duvarı
    K("Levanten_Kuzey", -16.5, 10, -8, 20, "levanten", 5, front="S", doors="S", seed=31)
    K("Dukkanlar_Kuzey", -8, 10, 0, 20, "dukkan", 3, front="S", doors="", seed=32)
    K("Osmanli_Kuzey", 0, 10, 12, 20, "osmanli", 3, front="S", doors="S", seed=33)
    K("Levanten_Dogu", 17, 10, 38, 20, "levanten", 4, front="S", doors="S", seed=34)
    # Kuledibi (y=5)
    K("Siginak_Evi", -16.5, 24, -2, 34, "osmanli", 2, y0=PLATEAU, front="E", doors="E", seed=41)
    K("Kuledibi_Evler", -38, 24.6, -19, 34, "kucuk", 2, y0=PLATEAU, front="E", doors="E", seed=42)
    # avlulu yapılar
    courtyard("Liman_Idaresi", 9.5, -16, 30, -6, 13, -14, 24, -9, 2, gates=[("N", 18.5, 3.0), ("E", -11.5, 2.0)], mat="Tas", meshes=meshes, seed=51)
    courtyard("Karakol", -38, 10, -19, 24, -35, 12, -24, 20, 2, gates=[("S", -29.5, 3.2)], mat="Siva1", meshes=meshes, seed=61)
    # Galata Kulesi (silindir gövde + konik külah), y=5
    tower(meshes, 20, 28, 4.5, PLATEAU)


def tower(meshes, cx, cz, r, y0):
    m = Mesh("Galata_Kulesi")
    seg = 24
    H = 26.0
    for i in range(seg):
        a0, a1 = 2 * math.pi * i / seg, 2 * math.pi * (i + 1) / seg
        p = lambda a, y, rr=r: (cx + math.sin(a) * rr, y, cz + math.cos(a) * rr)
        n = (math.sin((a0 + a1) / 2), 0, math.cos((a0 + a1) / 2))
        m.quad(p(a0, y0), p(a0, y0 + H), p(a1, y0 + H), p(a1, y0), "TasDuvar", n)
        # seyir balkonu bandı
        m.quad(p(a0, y0 + H - 3.2, r + 0.5), p(a0, y0 + H - 2.9, r + 0.5), p(a1, y0 + H - 2.9, r + 0.5), p(a1, y0 + H - 3.2, r + 0.5), "Tas", n)
        # pencere sırası (ışıklı)
        if i % 2 == 0:
            for yy in (y0 + 6, y0 + 12, y0 + H - 2.4):
                am = (a0 + a1) / 2
                q = lambda da, y: (cx + math.sin(am + da) * (r + 0.03), y, cz + math.cos(am + da) * (r + 0.03))
                m.quad(q(-0.06, yy), q(-0.06, yy + 1.6), q(0.06, yy + 1.6), q(0.06, yy), "CamIsik" if yy > y0 + 15 else "Cam", n)
        # külah
        top = (cx, y0 + H + 9, cz)
        m.poly([p(a0, y0 + H, r + 0.6), top, p(a1, y0 + H, r + 0.6)], "Metal", norm((n[0], 0.5, n[2])))
    meshes.append(m)


# ======================================================================================
#  Çevre: harita bir ada değil, şehrin bir parçası
# ======================================================================================
def surroundings(meshes):
    rnd = random.Random(1920)
    mats = WALLS + WOODS
    # --- zemin: batı ve doğu mahalleler (rıhtımdan düzlüğe), kuzeyde kademeli yokuş
    z = Mesh("Cevre_Zemin", collide=False)
    z.box(-130, -0.6, -24, -38, 0, 20, "Kaldirim", faces="Y"); z.box(38, -0.6, -24, 130, 0, 20, "Kaldirim", faces="Y")
    z.box(-130, -0.6, -30, -38, 0, -24, "Rihtim", faces="Y"); z.box(38, -0.6, -30, 130, 0, -24, "Rihtim", faces="Y")
    z.box(-130, SEA - 0.5, -30.3, -38, 0, -30, "TasDuvar", faces="z"); z.box(38, SEA - 0.5, -30.3, 130, 0, -30, "TasDuvar", faces="z")
    z.box(-38, SEA - 0.5, -24.3, -38, 0, -24, "TasDuvar", faces="")
    z.box(-130, 0, 20, -38, PLATEAU, 34, "Kaldirim", faces="Yz"); z.box(38, 0, 20, 130, PLATEAU, 34, "Kaldirim", faces="Yz")
    # kuzey yokuşu: her 12 m'de bir 3,5 m yükselen teras
    terraces = []
    for i in range(8):
        za, zb = 34 + i * 12, 46 + i * 12
        y = PLATEAU + i * 3.5
        z.box(-130, 0, za, 130, y, zb, "Kaldirim", faces="Yz")
        terraces.append((za, zb, y))
    meshes.append(z)
    # --- arka plan binaları: oyun alanının dışında, çarpışmasız, sade cephe
    def fill(name, x0, x1, za, zb, y, depth_rows=1, keep_out=None):
        m = Mesh(name, collide=False)
        x = x0
        while x < x1 - 4:
            w = rnd.uniform(6, 11); fl = rnd.choice([2, 2, 3, 3, 3, 4, 4, 5])
            if keep_out and keep_out[0] < x + w and x < keep_out[1]: x += w + rnd.uniform(1.5, 4); continue
            d = min(zb - za - 1, rnd.uniform(7, 10))
            Building(name + "_%d" % int(x), x, za + 0.5, min(x + w, x1), za + 0.5 + d, fl, y0=y, mat=rnd.choice(mats),
                     cumba="S" if rnd.random() < 0.4 else "", seed=rnd.randint(1, 99999), simple=True).build(meshes, into=m)
            x += w + rnd.uniform(0.0, 3.0)
        meshes.append(m)
    # batı ve doğu: rıhtım caddesi devamı ve orta sıralar
    for side, (xa, xb) in (("Bati", (-126, -40)), ("Dogu", (40, 126))):
        fill("Arka_%s_1" % side, xa, xb, -16, -7, 0)
        fill("Arka_%s_2" % side, xa, xb, -4, 7, 0)
        fill("Arka_%s_3" % side, xa, xb, 9, 19.5, 0)
        fill("Arka_%s_4" % side, xa, xb, 22, 33.5, PLATEAU)
    # kuzey yokuşu: her terasta bir sıra ev (Galata Kulesi'nin arkası)
    for i, (za, zb, y) in enumerate(terraces):
        fill("Arka_Yokus_%d" % i, -126, 126, za, zb, y, keep_out=(-40, 40) if i == 0 else None)
    # --- kuleye bakan düzlüğün kuzey kenarı (oyun alanı sınırı: alçak duvar ve evler)
    k = Mesh("Duzluk_Kuzey_Duvari")
    k.box(-38, PLATEAU, 33.6, 38, PLATEAU + 1.0, 34, "Tas")
    meshes.append(k)


def skyline(meshes):
    """Haliç'in karşısı: tarihi yarımada. Tepeler, ev dokusu, Yeni Cami, Süleymaniye, Ayasofya, Sultanahmet silüetleri."""
    rnd = random.Random(1453)
    m = Mesh("Tarihi_Yarimada", collide=False)
    shore = -320.0
    # tepeler (yedi tepe hissi): yamaçlar
    hills = [(-520, -160, 20), (-160, 60, 34), (60, 260, 28), (260, 520, 18)]
    for (xa, xb, h) in hills:
        m.quad((xa, -2, shore), (xa, h, shore - 120), (xb, h, shore - 120), (xb, -2, shore), "UzakSiva", (0, 0.6, 1))
        m.box(xa, -2, shore - 260, xb, h, shore - 120, "UzakSiva", faces="Y")
    # ev dokusu: yamaçlarda küçük kutular (pencereli ışık noktalarıyla)
    for i in range(900):
        x = rnd.uniform(-500, 500); zz = rnd.uniform(shore - 230, shore - 5)
        h_ground = next((h for (xa, xb, h) in hills if xa <= x < xb), 10)
        t = min(1, (shore - zz) / 120.0)
        yb = -2 + (h_ground + 2) * t
        w = rnd.uniform(5, 10); d = rnd.uniform(5, 9); hh = rnd.uniform(5, 13)
        mat = rnd.choice(["UzakSiva", "Siva1", "Siva2", "Siva3", "Siva4"])
        m.box(x, yb, zz, x + w, yb + hh, zz + d, mat, faces="zXxY")
        if rnd.random() < 0.35:
            m.quad((x + w * 0.3, yb + hh * 0.5, zz + d + 0.05), (x + w * 0.3, yb + hh * 0.5 + 1.2, zz + d + 0.05), (x + w * 0.4, yb + hh * 0.5 + 1.2, zz + d + 0.05), (x + w * 0.4, yb + hh * 0.5, zz + d + 0.05), "CamIsik", (0, 0, 1))
    def dome(cx, cy, cz, r, mat="Kursun", seg=16, rings=6):
        for i in range(rings):
            a0, a1 = (math.pi / 2) * i / rings, (math.pi / 2) * (i + 1) / rings
            for j in range(seg):
                b0, b1 = 2 * math.pi * j / seg, 2 * math.pi * (j + 1) / seg
                P = lambda a, b: (cx + r * math.cos(a) * math.sin(b), cy + r * math.sin(a), cz + r * math.cos(a) * math.cos(b))
                n = norm((math.cos((a0 + a1) / 2) * math.sin((b0 + b1) / 2), math.sin((a0 + a1) / 2), math.cos((a0 + a1) / 2) * math.cos((b0 + b1) / 2)))
                m.poly([P(a0, b0), P(a1, b0), P(a1, b1), P(a0, b1)], mat, n)
    def minaret(x, y, z, h, r=1.4):
        seg = 10
        for j in range(seg):
            b0, b1 = 2 * math.pi * j / seg, 2 * math.pi * (j + 1) / seg
            P = lambda b, yy, rr=r: (x + rr * math.sin(b), yy, z + rr * math.cos(b))
            n = (math.sin((b0 + b1) / 2), 0, math.cos((b0 + b1) / 2))
            m.quad(P(b0, y), P(b0, y + h), P(b1, y + h), P(b1, y), "Siva3", n)
            m.quad(P(b0, y + h * 0.7, r + 0.8), P(b0, y + h * 0.7 + 0.8, r + 0.8), P(b1, y + h * 0.7 + 0.8, r + 0.8), P(b1, y + h * 0.7, r + 0.8), "Siva3", n)  # şerefe
            m.poly([P(b0, y + h), (x, y + h + h * 0.22, z), P(b1, y + h)], "Kursun", norm((n[0], 0.4, n[2])))
    def mosque(cx, cz, ground, scale, minarets):
        s = scale
        m.box(cx - 30 * s, ground, cz - 30 * s, cx + 30 * s, ground + 22 * s, cz + 30 * s, "Siva3", faces="xXzZY")
        dome(cx, ground + 22 * s, cz, 22 * s)
        for dx in (-1, 1):
            dome(cx + dx * 22 * s, ground + 18 * s, cz, 10 * s); dome(cx, ground + 18 * s, cz + dx * 22 * s, 10 * s)
        for (mx, mz) in minarets: minaret(cx + mx * s, ground, cz + mz * s, 70 * s)
    mosque(-60, shore - 40, 2, 0.8, [(-32, 32), (32, 32)])                       # Yeni Cami (kıyıda)
    mosque(-250, shore - 150, 30, 1.25, [(-34, 34), (34, 34), (-34, -34), (34, -34)])  # Süleymaniye (tepede)
    mosque(210, shore - 170, 26, 1.3, [(-38, 38), (38, 38), (-38, -38), (38, -38)])    # Ayasofya
    mosque(330, shore - 190, 22, 1.1, [(-36, 40), (36, 40), (-36, -40), (36, -40), (-50, 0), (50, 0)])  # Sultanahmet
    meshes.append(m)


def tree(m, x, y, z, kind, rnd):
    """Ağaç: gövde (kabuk) + dallar + yaprak kartları (çapraz düzlemler, saydam yaprak dokusu)."""
    def leaf_card(cx, cy, cz, size, mat, out):
        # kart, dışa bakan normale dik; üst kenarı yukarı (dokudaki dal tabanı aşağıda kalır)
        nx, ny, nz = out
        up = (0, 1, 0)
        r = norm(cross(up, (nx, ny * 0.4, nz))) if abs(ny) < 0.95 else (1, 0, 0)
        u = norm(cross((nx, ny * 0.4, nz), r))
        if u[1] < 0: u = mul(u, -1)
        h = size / 2
        P = lambda a, b: (cx + r[0] * a + u[0] * b, cy + r[1] * a + u[1] * b, cz + r[2] * a + u[2] * b)
        m.card([P(-h, -h), P(-h, h), P(h, h), P(h, -h)], mat, (nx, ny, nz))

    if kind == "servi":
        h = rnd.uniform(9, 13); r = rnd.uniform(0.9, 1.25)
        trunk_h = 1.0
        seg = 6
        for j in range(seg):
            b0, b1 = 2 * math.pi * j / seg, 2 * math.pi * (j + 1) / seg
            P = lambda b, yy, rr: (x + rr * math.sin(b), yy, z + rr * math.cos(b))
            n = (math.sin((b0 + b1) / 2), 0, math.cos((b0 + b1) / 2))
            m.quad(P(b0, y, 0.18), P(b0, y + trunk_h + 0.5, 0.12), P(b1, y + trunk_h + 0.5, 0.12), P(b1, y, 0.18), "Kabuk", n)
        # dar, sivri gövde: yükseldikçe daralan halkalar halinde koyu yaprak kümeleri
        for k in range(22):
            t = k / 21.0
            yy = y + trunk_h + 0.6 + t * (h - trunk_h - 1.0)
            rr = r * (1.0 - t ** 1.6 * 0.85) * (0.75 + 0.25 * math.sin(min(1.0, t * 6) * math.pi / 2))
            for a in range(4):
                ang = rnd.uniform(0, 2 * math.pi)
                o = (math.cos(ang), rnd.uniform(-0.1, 0.25), math.sin(ang))
                leaf_card(x + o[0] * rr * 0.45, yy, z + o[2] * rr * 0.45, rr * 2.0 + 0.3, "ServiYaprak", o)
        return
    # çınar / incir: kalın gövde, dallar, yaprak kümesi kartlarından düzensiz taç
    big = kind == "cinar"
    h = rnd.uniform(6.5, 8.5) if big else rnd.uniform(3.4, 4.4)
    tr = 0.42 if big else 0.18
    seg = 8
    for j in range(seg):
        b0, b1 = 2 * math.pi * j / seg, 2 * math.pi * (j + 1) / seg
        P = lambda b, yy, rr: (x + rr * math.sin(b), yy, z + rr * math.cos(b))
        n = (math.sin((b0 + b1) / 2), 0, math.cos((b0 + b1) / 2))
        m.quad(P(b0, y, tr * 1.35), P(b0, y + h * 0.55, tr * 0.8), P(b1, y + h * 0.55, tr * 0.8), P(b1, y, tr * 1.35), "Kabuk", n)
    R = rnd.uniform(3.6, 4.6) if big else rnd.uniform(1.7, 2.3)       # taç yarıçapı
    cy0 = y + h * 0.72; Ry = R * (0.7 if big else 0.8)
    # ana dallar: gövdeden taca
    lobes = []
    for c in range(6 if big else 4):
        ang = rnd.uniform(0, 2 * math.pi) if c else 0.0
        lr = R * rnd.uniform(0.35, 0.6)
        lx, lz = x + math.cos(ang) * R * 0.45, z + math.sin(ang) * R * 0.45
        ly = cy0 + rnd.uniform(-0.2, 0.5) * Ry
        lobes.append((lx, ly, lz, lr + R * 0.35))
        bx, bz = x + math.cos(ang) * tr, z + math.sin(ang) * tr
        n = norm((-math.sin(ang), 0, math.cos(ang)))
        m.poly([(bx, y + h * 0.45, bz), (bx, y + h * 0.53, bz), (lx, ly, lz), (lx, ly - 0.14, lz)], "Kabuk", n)
        m.poly([(lx, ly - 0.14, lz), (lx, ly, lz), (bx, y + h * 0.53, bz), (bx, y + h * 0.45, bz)], "Kabuk", mul(n, -1))
    # her lob bir küme bulutu: yüzeye yakın kartlar dışa bakar, içtekiler rastgele (taç dolu görünsün)
    mats = ("Yaprak", "Yaprak2")
    for (lx, ly, lz, lr) in lobes:
        for k in range(16 if big else 10):
            th = rnd.uniform(0, 2 * math.pi); ph = math.acos(rnd.uniform(-0.55, 1.0))
            d = (math.sin(ph) * math.cos(th), math.cos(ph), math.sin(ph) * math.sin(th))
            rr = lr * rnd.uniform(0.55, 1.0)
            px, py, pz = lx + d[0] * rr, ly + d[1] * rr * 0.75, lz + d[2] * rr
            leaf_card(px, py, pz, rnd.uniform(2.2, 3.0) if big else rnd.uniform(1.4, 1.9), rnd.choice(mats), d)


def greenery(meshes):
    rnd = random.Random(7)
    m = Mesh("Agaclar", collide=False)
    # meydanda iki çınar (gölgeleri saklanma sağlar), hazirede serviler, avlularda incir, düzlükte birkaç ağaç
    tree(m, -23.5, 0, 3.5, "cinar", rnd); tree(m, -14.5, 0, -3.5, "cinar", rnd)
    for (x, z) in [(0, 23), (2, 27), (5, 24), (-1, 30), (7, 30), (4, 32), (8, 22), (6.5, 27.5)]:
        tree(m, x, PLATEAU, z, "servi", rnd)
    tree(m, -26, 0, 16, "incir", rnd); tree(m, 15, 0, -10.5, "incir", rnd)
    for (x, z) in [(30, 23), (36, 31), (-30, 30), (-9, 29)]:
        tree(m, x, PLATEAU, z, "cinar" if rnd.random() < 0.5 else "incir", rnd)
    # arka plan ağaçları (yokuşta)
    for i in range(40):
        x = rnd.uniform(-120, 120); zz = rnd.uniform(36, 128)
        if -40 < x < 40 and zz < 46: continue
        y = PLATEAU + int((zz - 34) / 12) * 3.5
        tree(m, x, y, zz, rnd.choice(["servi", "cinar", "servi"]), rnd)
    meshes.append(m)
    # sarmaşık: Leyla'nın tırmandığı batı evinin duvarı ve birkaç cephe
    s = Mesh("Sarmasiklar", collide=False)
    for (x0, x1, z0, h, nrm) in [(-38, -36, -6.05, 7.5, (0, 0, -1)), (-27.05, -27.05, 0.5, 6, (1, 0, 0)), (12.05, 12.05, 10.2, 5, (1, 0, 0))]:
        for k in range(10):
            yy = rnd.uniform(0.2, h - 1.2)
            if nrm[2] != 0:
                xx = rnd.uniform(x0, x1); s.poly([(xx - 0.7, yy, z0 - 0.06), (xx - 0.7, yy + 1.4, z0 - 0.06), (xx + 0.7, yy + 1.4, z0 - 0.06), (xx + 0.7, yy, z0 - 0.06)], "Sarmasik", nrm)
            else:
                zz = rnd.uniform(z0, z0 + 3); s.poly([(x0 + 0.06, yy, zz - 0.7), (x0 + 0.06, yy + 1.4, zz - 0.7), (x0 + 0.06, yy + 1.4, zz + 0.7), (x0 + 0.06, yy, zz + 0.7)], "Sarmasik", nrm)
    meshes.append(s)


# ======================================================================================
#  Eşyalar (Poly Haven, gerçek ölçek) ve ışıklar
# ======================================================================================
def props():
    rnd = random.Random(316)
    P = []          # [varlık, x, y, z, dönüş (derece), ölçek]
    L = []          # ışıklar: [tür, x, y, z, renk(hex), yoğunluk, menzil]
    def put(a, x, z, rot=None, y=0.0, sc=1.0):
        P.append([a, round(x, 2), round(y, 2), round(z, 2), round(rnd.uniform(0, 360) if rot is None else rot, 1), sc])
    def barrels(x, z, n, stack=True):
        pts = [(0, 0), (0.78, 0), (0.39, 0.68), (-0.39, 0.68), (1.17, 0.68), (-0.78, 0)]
        for i in range(min(n, len(pts))): put("wine_barrel_01", x + pts[i][0], z + pts[i][1])
        if stack and n >= 3: put("wine_barrel_01", x + 0.39, z + 0.23, y=0.86)
    def crates(x, z, rot=0):
        put("wooden_crate_02", x, z, rot); put("wooden_crate_02", x + 0.6, z + 0.1, rot + 4)
        put("wooden_crate_02", x + 0.3, z + 0.05, rot - 3, y=0.46)
        put("wooden_military_crate", x - 0.9, z + 0.9, rot + 90)
    def sacks(x, z, n=5):
        for i in range(n):
            put("cement_bag", x + (i % 3) * 0.5 + rnd.uniform(-0.05, 0.05), z + (i // 3) * 0.75, rnd.uniform(-10, 10) + 90, y=0.18 * (i // 3 % 2))
        put("compost_bags", x + 1.6, z + 0.2)
    def cafe(x, z):
        put("round_wooden_table_01", x, z, 0, sc=0.75)
        for k in range(3):
            a = k * 120 + rnd.uniform(-15, 15); r = 0.95
            put("wooden_stool_01", x + math.cos(math.radians(a)) * r, z + math.sin(math.radians(a)) * r)
        put("tea_set_01", x + 0.1, z, y=0.76)
        if rnd.random() < 0.5: put("vintage_oil_lamp", x - 0.25, z + 0.1, y=0.76, sc=0.6)
    def stall(x, z, rot):
        put("WoodenTable_01", x, z, rot)
        for k in range(4):
            a = rnd.choice(["wicker_basket_01", "wicker_basket_02", "ceramic_vase_01", "brass_pot_01", "metal_jug"])
            put(a, x + rnd.uniform(-0.7, 0.7), z + rnd.uniform(-0.2, 0.2), y=0.55)
        put("wicker_basket_02", x + 1.2, z + 0.4); put("wooden_crate_01", x - 1.3, z + 0.3, rot)
    def lamp_post(x, z, y=0.0, rot=0):
        put("street_lamp_01", x, z, rot, y=y)
        L.append(["nokta", x, y + 3.6, z, "ffb060", 1.0, 13])
    def wall_lantern(x, z, y, rot):
        put("wooden_lantern_01", x, z, rot, y=y)
        L.append(["nokta", x, y + 0.1, z, "ffa850", 0.55, 7])

    # --- rıhtım: yük ve iş
    for (x, z, n) in [(-30.5, -21.5, 5), (-12.5, -22.4, 6), (14.5, -21.5, 4), (25.5, -22, 3), (33, -21, 5)]: barrels(x, z, n)
    for (x, z, r) in [(-26.5, -21.2, 10), (-8.5, -20.2, -5), (4.2, -21.6, 3), (19.5, -21.5, 85), (30, -20.6, 0)]: crates(x, z, r)
    for (x, z) in [(-31, -19.6), (-6.5, -21.2), (17.5, -19.8), (36, -22.5)]: sacks(x, z)
    put("cannon_01", -36.2, -22.9, 180); put("cannon_01", 37, -22.8, 180)
    for x in (-34, -22, -10, 2, 14, 26, 36): lamp_post(x, -18.6, rot=0)
    for (x, z) in [(-27.5, -23.4), (-2, -23.6), (9, -23.4), (22, -23.5)]:
        put("wooden_bucket_01", x, z); put("wicker_basket_01", x + 0.5, z + 0.2)
    put("wooden_ladder", -23.8, -14.3, 0, y=1.1)
    put("dutch_ship_medium", 10, -33, 92, y=SEA + 0.6)                       # projektörlü savaş gemisi (yerine)
    put("dutch_ship_medium", -70, -52, 70, y=SEA + 0.6, sc=0.9)             # uzakta demirli yelkenli
    put("modular_wooden_pier", 27, -26.5, 0, y=-0.05)                        # doğu iskelesi
    # --- kahvehane önü
    for (x, z) in [(-19.5, -16.2), (-16.2, -16.6), (-13, -16.1)]: cafe(x, z)
    put("painted_wooden_bench", -20.8, -14.6, 0); put("planter_pot_clay", -11.8, -14.4, sc=2.2); put("planter_pot_clay", -21.2, -14.5, sc=2.2)
    wall_lantern(-16.3, -13.85, 2.3, 180)
    # --- meydan: tezgâhlar, banklar, saksılar
    stall(-24, -1.2, 90); stall(-24, 3, 90); stall(-14.5, -2.5, 270)
    for (x, z, r) in [(-20.8, 4.6, 0), (-17.2, 4.6, 0), (-25.6, -4.6, 90)]: put("painted_wooden_bench", x, z, r)
    for (x, z) in [(-26.4, 5.2), (-12.6, 5.2), (-12.6, -5.2)]: put("planter_pot_clay", x, z, sc=2.4); put("shrub_02", x, z, sc=0.35)
    # --- sokaklar: kapı önleri, fenerler, kontrol noktası
    for (x, z, r) in [(-31.5, -9.3, 180), (-9.3, -0.3, 90), (6.2, 6.3, 0), (14.4, 6.3, 0), (31.6, -2, 270), (-12.2, 9.7, 180), (6, 9.7, 180), (27, 9.7, 180)]:
        wall_lantern(x, z, 2.4, r)
    for (x, z) in [(-36.5, -7.6), (-4.5, -7.2), (8.3, -7.6), (25.6, -4.5), (26.6, 4), (-33, 8.4), (3.5, 8.4), (35.5, 8.6)]:
        barrels(x, z, rnd.choice([1, 2, 3]), stack=False)
    for (x, z) in [(-10.2, -7.5), (24.8, 1.0), (-37, 9.1), (33.5, -7.2)]: put("wooden_bucket_01", x, z); put("wicker_basket_02", x + 0.4, z + 0.3)
    # kontrol noktası (ana yokuş, rıhtım caddesi ağzı): kum torbaları + askerî sandıklar
    for i in range(6):
        put("cement_bag", -10.6 + i * 0.52, -12.3, 92, sc=1.15); put("cement_bag", -10.35 + i * 0.52, -12.3, 88, y=0.2, sc=1.15)
    put("wooden_military_crate", -6.8, -11.6, 15); put("old_military_crate", -6.8, -11.6, 20, y=0.42)
    lamp_post(-5.6, -12.6)
    # --- karakol avlusu: ateş çukuru (ışık), sandıklar, bank
    put("stone_fire_pit", -27, 15.8); L.append(["ates", -27, 0.6, 15.8, "ff7a30", 1.4, 9])
    put("painted_wooden_bench", -27, 17.6, 180); put("painted_wooden_bench", -28.8, 15.8, 90)
    crates(-33.4, 18.6, 0); barrels(-25.5, 12.8, 3)
    put("large_castle_door", -29.5, 10.05, 0, sc=0.85)
    # --- Liman İdaresi avlusu: askerî sandıklar, masa (sevk defteri), fener
    for (x, z, r) in [(14.2, -13.2, 0), (14.2, -12.4, 0), (22.5, -13.2, 90), (15, -10, 30)]: put("wooden_military_crate", x, z, r)
    put("old_military_crate", 14.2, -12.8, 0, y=0.42)
    put("WoodenTable_01", 19, -9.8, 0); put("vintage_oil_lamp", 19.5, -9.8, y=0.55); put("vintage_suitcase", 18.3, -9.8, 90, y=0.82)
    L.append(["nokta", 19.5, 1.5, -9.8, "ffb868", 0.8, 6])
    put("large_castle_door", 18.5, -6.05, 180, sc=0.75)
    # --- Kuledibi: banklar, fenerler, saksılar, kayalar
    for (x, z, r) in [(14, 31, 90), (26, 22.4, 180), (33, 30, 270), (-10, 28.5, 90)]: put("painted_wooden_bench", x, z, r, y=PLATEAU)
    for (x, z) in [(18, 22.2), (30, 30.5), (-10, 22.2), (36, 24)]: lamp_post(x, z, y=PLATEAU)
    for (x, z) in [(10.5, 22.6), (10.5, 32.2), (-3.5, 22.5)]: put("planter_pot_clay", x, z, y=PLATEAU, sc=2.4); put("shrub_02", x, z, y=PLATEAU + 0.45, sc=0.35)
    put("boulder_01", 9.8, 27.5, 30, y=PLATEAU, sc=0.7)
    # gizli yol kapakları
    put("water_manhole_cover", -17, -4, 0, y=0.02, sc=1.4); put("water_manhole_cover", 31, -10.2, 0, y=0.02, sc=1.4)
    return {"props": P, "lights": L, "siviller": civilians(rnd)}


def civilians(rnd):
    """Şehrin günlük hayatı: [rol, x, y, z, bakış (derece), etkinlik, eş/grup no]
    Etkinlik: otur (sandalye/tabure), kahve (masada oturur, arada içer), sohbet / dinle (ayakta, karşılıklı),
    bekle, satici (tezgâh başında), yuru (yol boyunca), cift (yan yana yürüyen iki kişi), balik (rıhtım kenarında oturur)."""
    C = []
    men = ["Erkek1", "Erkek2", "Erkek3", "Yasli"]; women = ["Kadin1", "Kadin2"]
    def add(role, x, z, yaw, act, y=0.0, grp=0): C.append([role, round(x, 2), y, round(z, 2), round(yaw, 1), act, grp])
    def face(x, z, tx, tz): return math.degrees(math.atan2(tx - x, tz - z))
    # kahvehane: her masada iki-üç kişi (tabure konumları masanın çevresinde)
    for gi, (tx, tz) in enumerate([(-19.5, -16.2), (-16.2, -16.6), (-13, -16.1)]):
        for k in range(rnd.choice([2, 3])):
            a = math.radians(k * 120 + 10); sx, sz = tx + math.cos(a) * 0.95, tz + math.sin(a) * 0.95
            add(rnd.choice(men), sx, sz, face(sx, sz, tx, tz), "kahve" if k == 0 else "otur", grp=10 + gi)
    # meydan: satıcılar, müşteriler, bankta yaşlılar, çeşme başında sohbet
    add("Erkek2", -24.9, -1.2, 90, "satici"); add("Yasli", -24.9, 3, 90, "satici"); add("Erkek3", -13.6, -2.5, 270, "satici")
    add("Kadin1", -23.0, -1.0, 270, "bekle"); add("Kadin2", -15.5, -2.2, 90, "sohbet", grp=20)
    add("Yasli", -20.8, 4.6, 180, "otur"); add("Erkek1", -17.2, 4.6, 180, "otur")
    add("Erkek1", -18.2, -1.6, 40, "sohbet", grp=21); add("Erkek3", -17.3, -0.7, 220, "dinle", grp=21)
    add("Kadin1", -21.5, 1.8, 120, "sohbet", grp=22); add("Kadin2", -20.7, 1.2, 300, "dinle", grp=22)
    # yürüyenler: rıhtım caddesi ve ana yokuş; çiftler yan yana
    add("Erkek2", -28, -16.5, 90, "yuru"); add("Kadin1", 4, -16.2, 270, "yuru"); add("Erkek1", -8.5, 2, 0, "yuru")
    add("Erkek3", 20, -16.8, 90, "cift", grp=30); add("Kadin2", 20, -16.2, 90, "cift", grp=30)
    add("Yasli", 30, 8, 270, "cift", grp=31); add("Kadin1", 30, 8.6, 270, "cift", grp=31)
    # rıhtım: hamallar sandıkların yanında, balıkçı kenarda
    add("Erkek1", -25.5, -20, 200, "sohbet", grp=40); add("Erkek2", -26.3, -20.8, 20, "dinle", grp=40)
    add("Erkek3", 31, -23.4, 180, "balik"); add("Yasli", 6, -23.4, 180, "balik")
    add("Erkek2", 18.5, -20.2, 90, "bekle")
    # Kuledibi: bankta bir çift, yürüyenler
    add("Kadin2", 14, 30.5, 90, "otur", y=PLATEAU, grp=50); add("Erkek1", 14, 31.5, 90, "otur", y=PLATEAU, grp=50)
    add("Erkek3", 24, 24, 270, "yuru", y=PLATEAU); add("Kadin1", 32, 26, 0, "cift", y=PLATEAU, grp=51); add("Erkek2", 32.6, 26, 0, "cift", y=PLATEAU, grp=51)
    return C


def main():
    os.makedirs(OUT, exist_ok=True)
    with open(os.path.join(OUT, "ch1v2_yerlesim.json"), "w") as f:
        json.dump(props(), f, separators=(",", ":"))
    meshes = []
    ground(meshes)
    buildings(meshes)
    surroundings(meshes)
    skyline(meshes)
    greenery(meshes)
    data = {"surum": 1, "materials": MATERIALS, "meshes": []}
    for m in meshes:
        j = m.to_json()
        if getattr(m, "invisible", False): j["invisible"] = True
        data["meshes"].append(j)
    with open(os.path.join(OUT, "ch1v2_yapilar.json"), "w") as f:
        json.dump(data, f, separators=(",", ":"))
    # depoya sıkıştırılmış hali girer (Unity kurucusu .gz okur); ham .json yalnızca önizleme için, git'te yok sayılır
    import gzip
    with open(os.path.join(OUT, "ch1v2_yapilar.json"), "rb") as fi, gzip.open(os.path.join(OUT, "ch1v2_yapilar.json.gz"), "wb", 9) as fo:
        fo.write(fi.read())
    nv = sum(len(m.v) for m in meshes); nt = sum(len(t) for m in meshes for t in m.tris.values()) // 3
    print("ağ:", len(meshes), "köşe:", nv, "üçgen:", nt, "boyut: %.1f MB" % (os.path.getsize(os.path.join(OUT, "ch1v2_yapilar.json")) / 1e6))


if __name__ == "__main__":
    main()
