#!/usr/bin/env python3
"""
Chapter 1 v2 · Galata haritası üreticisi (tek kaynak).

Bu dosya haritanın bütün geometrisini (zemin, rıhtım, merdivenler, istinat duvarları, binalar) Unity koordinatlarında
üretir ve iki dosya yazar:
  _IstanbulGolgeleri/Haritalar/Ch1v2/ch1v2_yapilar.json(.gz) · ağlar (köşe, normal, UV, malzeme başına üçgenler)
  _IstanbulGolgeleri/Haritalar/Ch1v2/ch1v2_yerlesim.json  · eşyalar, ışıklar, saklanma yerleri, muhafızlar... (adım adım dolar)
Unity'deki kurucu bu dosyaları birebir kurar; Araclar/harita/onizleme aynı dosyaları tarayıcıda çizer (ekran görüntüsü).

Koordinatlar: x doğu, y yukarı, z kuzey (metre). Üçgen yönü: cross(b-a, c-a) dışarı bakar (Unity'de ön yüz).
Yerleşim: doğal yamaç (H(x, z)), kıvrılan sokaklar, sokağa dönük binalar; docs/15-harita-gorsel-arastirmasi.md
"""
import json, math, os, random, zlib

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "_IstanbulGolgeleri", "Haritalar", "Ch1v2")

FLOOR = 3.1        # kat yüksekliği
ROOFS = ["KiremitMarsilya", "KiremitYosun", "KiremitKoyu", "KiremitSolgun", "KiremitYeni", "KiremitKatran", "Kiremit4", "Cinko", "Arduvaz"]
WALLS = ["SivaOkra", "SivaGul", "SivaKrem", "SivaGri", "SivaSomon", "SivaSari", "SivaMavi", "SivaBeyaz", "Tugla"]
WOODS = ["AhsapKahve", "AhsapEski", "AhsapGriK", "AhsapAsiK", "AhsapSariK", "AhsapMaviK", "AhsapYesilK"]
SEA = -1.3         # deniz seviyesi

# malzeme → (doku, metre başına tekrar, ton) · Unity ve önizleme aynı tabloyu kullanır
MATERIALS = {
    "Kaldirim":       {"set": "ph", "tex": "square_cobblestone", "tile": 2.0, "tint": [0.88, 0.86, 0.82], "rough": 1.0, "depth": 0.03},
    "Parke":          {"set": "ph", "tex": "cobblestone_square", "tile": 1.0, "tint": [0.9, 0.9, 0.9], "rough": 1.0, "depth": 0.02},
    "Kaldirim2":      {"set": "ph", "tex": "mossy_cobblestone", "tile": 2.0, "tint": [0.92, 0.92, 0.9], "rough": 1.0, "depth": 0.03},
    "Toprak2":        {"set": "ph", "tex": "dirt_floor", "tile": 2.07, "tint": [0.72, 0.68, 0.62], "rough": 1.0, "depth": 0.015},
    "Rihtim":         {"set": "ph", "tex": "square_cobblestone", "tile": 3.2, "tint": [0.8, 0.79, 0.76], "rough": 1.0, "depth": 0.03},
    "Toprak":         {"set": "ph", "tex": "dirt_floor", "tile": 2.07, "tint": [0.8, 0.76, 0.7], "rough": 1.0, "depth": 0.015},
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
    "Tas":            {"set": "ph", "tex": "beige_wall_001", "tile": 3.0, "tint": [0.74, 0.7, 0.64], "rough": 1.0, "depth": 0.006},
    "TasDuvar":       {"set": "ph", "tex": "old_stone_wall", "tile": 2.0, "tint": [0.95, 0.93, 0.9], "rough": 1.0, "depth": 0.04},
    # çatı paleti: gerçek kil kiremit dokuları
    "Kiremit":      {"tex": "RoofingTiles012A", "tile": 2.0, "tint": [0.7, 0.52, 0.46], "rough": 0.8},   # koyu terrakota
    "Kiremit2":     {"tex": "RoofingTiles014A", "tile": 2.0, "tint": [0.78, 0.62, 0.56], "rough": 0.8},   # kızıl kahve
    "Kiremit3":     {"tex": "RoofingTiles011A", "tile": 2.0, "tint": [0.85, 0.78, 0.74], "rough": 0.82},  # koyu kızıl
    "Kiremit4":       {"set": "ph", "tex": "roof_09", "tile": 4.0, "tint": [1.0, 0.96, 0.94], "rough": 1.0, "depth": 0.05},
    "Kiremit5":     {"tex": "RoofingTiles014A", "tile": 2.0, "tint": [0.46, 0.43, 0.41], "rough": 0.88},   # isli, yosunlu
    "Kiremit6":     {"tex": "RoofingTiles012A", "tile": 2.0, "tint": [0.62, 0.5, 0.42], "rough": 0.88},  # soluk, tozlu
    "Ahsap":          {"set": "ph", "tex": "weathered_brown_planks", "tile": 1.8, "tint": [0.7, 0.62, 0.55], "rough": 1.0, "depth": 0.01},
    "Kepenk":       {"tex": "WoodFloor051", "tile": 1.0, "tint": [0.32, 0.4, 0.34], "rough": 0.8},   # soluk yeşil panjur
    "Kepenk2":      {"tex": "WoodFloor051", "tile": 1.0, "tint": [0.45, 0.33, 0.25], "rough": 0.8},  # kahverengi panjur
    "Kepenk3":      {"tex": "WoodFloor051", "tile": 1.0, "tint": [0.55, 0.47, 0.38], "rough": 0.8},  # boyasız ahşap kafes
    "AhsapBoya":    {"tex": "WoodFloor051", "tile": 1.0, "tint": [0.78, 0.76, 0.7], "rough": 0.7},   # boyalı pencere kasası
    "Tahta":          {"set": "ph", "tex": "weathered_brown_planks", "tile": 1.8, "tint": [0.9, 0.86, 0.8], "rough": 1.0, "depth": 0.012},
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
    "Yaprak":       {"tex": "YaprakKume", "tile": 1.0, "tint": [0.92, 0.96, 0.88], "rough": 0.88, "alpha": True},   # üretilmiş yaprak kümesi (yaprak_kumesi_uret.py)
    "Yaprak2":      {"tex": "YaprakKume2", "tile": 1.0, "tint": [0.9, 0.95, 0.85], "rough": 0.88, "alpha": True},
    "ServiYaprak":  {"tex": "YaprakKume2", "tile": 1.0, "tint": [0.5, 0.62, 0.46], "rough": 0.75, "alpha": True},
    "Sarmasik":     {"tex": "LeafSet029", "tile": 1.0, "tint": [0.8, 0.95, 0.75], "rough": 0.7, "alpha": True},
    "SarmasikKume": {"tex": "YaprakKume", "tile": 1.0, "tint": [0.3, 0.44, 0.25], "rough": 0.8, "alpha": True},   # duvar sarmaşığı (çatı yolu)
    "Kabuk":        {"tex": "Bark007", "tile": 1.2, "tint": [0.8, 0.75, 0.7], "rough": 0.9},
    "Cim":            {"set": "ph", "tex": "sparse_grass", "tile": 2.0, "tint": [0.95, 1.0, 0.9], "rough": 1.0, "depth": 0.02},
    "Kursun":       {"tex": "Metal063", "tile": 4.0, "tint": [0.4, 0.41, 0.43], "rough": 0.62},
    # --- v4 doku çeşitliliği (ambientCG): zemin
    "ZeminToprak":    {"set": "ph", "tex": "stony_dirt_path", "tile": 2.17, "tint": [0.9, 0.88, 0.85], "rough": 1.0, "depth": 0.02},
    "Cakil":          {"set": "ph", "tex": "dirt_floor", "tile": 2.07, "tint": [0.66, 0.62, 0.56], "rough": 1.0, "depth": 0.015},
    "Camur":          {"set": "ph", "tex": "brown_mud", "tile": 1.3, "tint": [0.9, 0.88, 0.85], "rough": 1.0, "depth": 0.015},
    "BahceCim":       {"set": "ph", "tex": "sparse_grass", "tile": 2.0, "tint": [0.95, 1.0, 0.9], "rough": 1.0, "depth": 0.02},
    "Arnavut":        {"set": "ph", "tex": "cobblestone_floor_04", "tile": 1.5, "tint": [0.95, 0.93, 0.9], "rough": 1.0, "depth": 0.035},
    "MeydanTas":      {"set": "ph", "tex": "cobblestone_large_01", "tile": 4.0, "tint": [0.95, 0.93, 0.9], "rough": 1.0, "depth": 0.03},
    # çatı aileleri: her biri ayrı doku, yukarıdan ayrı okunur
    "KiremitYeni":    {"set": "ph", "tex": "clay_roof_tiles_02", "tile": 2.5, "tint": [0.95, 0.9, 0.86], "rough": 1.0, "depth": 0.05},
    "KiremitMarsilya":  {"set": "ph", "tex": "clay_roof_tiles_03", "tile": 2.6, "tint": [1.0, 0.96, 0.92], "rough": 1.0, "depth": 0.045},
    "KiremitKoyu":    {"set": "ph", "tex": "clay_roof_tiles", "tile": 4.0, "tint": [1.0, 0.95, 0.92], "rough": 1.0, "depth": 0.05},
    "KiremitYosun":   {"set": "ph", "tex": "ceramic_roof_01", "tile": 3.5, "tint": [1.0, 1.0, 0.98], "rough": 1.0, "depth": 0.05},
    "KiremitSolgun":  {"set": "ph", "tex": "roof_tiles", "tile": 2.0, "tint": [1.0, 0.97, 0.95], "rough": 1.0, "depth": 0.045},
    "KiremitKatran":  {"set": "ph", "tex": "roof_tiles_14", "tile": 1.5, "tint": [0.95, 0.95, 0.95], "rough": 1.0, "depth": 0.04},
    "Arduvaz":        {"set": "ph", "tex": "grey_roof_tiles_02", "tile": 1.5, "tint": [1.0, 1.0, 1.0], "rough": 1.0, "depth": 0.03},
    "Cinko":          {"set": "ph", "tex": "worn_corrugated_iron", "tile": 1.8, "tint": [0.9, 0.9, 0.92], "rough": 1.0, "depth": 0.03},
    # cepheler: dökülen sıvalar, boyalı ve çıplak ahşap kaplama, tuğla
    "AhsapKahve":     {"set": "ph", "tex": "weathered_plank_siding", "tile": 1.57, "tint": [1.0, 0.97, 0.94], "rough": 1.0, "depth": 0.015},
    "AhsapEski":      {"set": "ph", "tex": "weathered_brown_planks", "tile": 1.8, "tint": [1.0, 0.97, 0.94], "rough": 1.0, "depth": 0.012},
    "AhsapGriK":      {"set": "ph", "tex": "distressed_painted_planks", "tile": 1.6, "tint": [0.95, 0.95, 0.95], "rough": 1.0, "depth": 0.012},
    "AhsapAsiK":      {"set": "ph", "tex": "wood_peeling_paint_weathered", "tile": 0.76, "tint": [1.0, 0.95, 0.92], "rough": 1.0, "depth": 0.01},
    "AhsapSariK":     {"set": "ph", "tex": "raw_plank_wall", "tile": 1.87, "tint": [0.95, 0.9, 0.82], "rough": 1.0, "depth": 0.012},
    "AhsapMaviK":     {"set": "ph", "tex": "blue_painted_planks", "tile": 1.0, "tint": [0.85, 0.92, 0.95], "rough": 1.0, "depth": 0.012},
    "AhsapYesilK":    {"set": "ph", "tex": "green_rough_planks", "tile": 1.5, "tint": [0.9, 0.95, 0.9], "rough": 1.0, "depth": 0.012},
    "SivaOkra":       {"set": "ph", "tex": "yellow_plaster", "tile": 2.0, "tint": [1.0, 0.86, 0.68], "rough": 1.0, "depth": 0.008},
    "SivaGul":        {"set": "ph", "tex": "peeling_painted_wall", "tile": 1.8, "tint": [1.0, 0.9, 0.9], "rough": 1.0, "depth": 0.012},
    "SivaKrem":       {"set": "ph", "tex": "white_stucco", "tile": 2.0, "tint": [0.96, 0.9, 0.8], "rough": 1.0, "depth": 0.008},
    "SivaGri":        {"set": "ph", "tex": "worn_plaster_wall", "tile": 1.8, "tint": [0.95, 0.95, 0.95], "rough": 1.0, "depth": 0.012},
    "SivaSomon":      {"set": "ph", "tex": "peeling_painted_wall", "tile": 1.8, "tint": [1.0, 0.98, 0.95], "rough": 1.0, "depth": 0.012},
    "SivaSari":       {"set": "ph", "tex": "yellow_plaster", "tile": 2.0, "tint": [1.0, 0.97, 0.88], "rough": 1.0, "depth": 0.008},
    "SivaMavi":       {"set": "ph", "tex": "blue_plaster_weathered", "tile": 2.0, "tint": [0.82, 0.88, 0.88], "rough": 1.0, "depth": 0.01},
    "SivaBeyaz":      {"set": "ph", "tex": "painted_plaster_wall", "tile": 2.0, "tint": [0.92, 0.9, 0.86], "rough": 1.0, "depth": 0.006},
    "Tugla":          {"set": "ph", "tex": "medieval_red_brick", "tile": 2.0, "tint": [0.95, 0.92, 0.9], "rough": 1.0, "depth": 0.02},
    "SivaYosun":      {"set": "ph", "tex": "worn_mossy_plasterwall", "tile": 1.8, "tint": [0.95, 0.95, 0.92], "rough": 1.0, "depth": 0.012},
    "SivaAsi":        {"set": "ph", "tex": "red_plaster_weathered", "tile": 2.0, "tint": [0.95, 0.9, 0.88], "rough": 1.0, "depth": 0.01},
    "SivaDokuk":      {"set": "ph", "tex": "damaged_plaster", "tile": 1.85, "tint": [0.95, 0.93, 0.9], "rough": 1.0, "depth": 0.02},
    "CinkoPas":       {"set": "ph", "tex": "rusty_corrugated_iron", "tile": 2.0, "tint": [1.0, 1.0, 1.0], "rough": 1.0, "depth": 0.03},
    "TramKirmizi":  {"tex": "Plaster007", "tile": 2.0, "tint": [0.55, 0.12, 0.1], "rough": 0.45},
    "TramKrem":     {"tex": "Plaster007", "tile": 2.0, "tint": [0.86, 0.8, 0.66], "rough": 0.45},
    "Deri":         {"tex": "Fabric087", "tile": 1.0, "tint": [0.18, 0.13, 0.1], "rough": 0.6},
    "AtKil":        {"tex": "Fabric087", "tile": 0.8, "tint": [0.22, 0.13, 0.08], "rough": 0.7},
    "AtYele":       {"tex": "Fabric087", "tile": 0.5, "tint": [0.1, 0.07, 0.05], "rough": 0.8},
    "KayikBoya":    {"set": "ph", "tex": "blue_painted_planks", "tile": 1.0, "tint": [0.85, 0.9, 0.95], "rough": 1.0, "depth": 0.005},
    "VapurSiyah":   {"tex": "Metal063", "tile": 3.0, "tint": [0.12, 0.12, 0.13], "rough": 0.5},
    "VapurBeyaz":   {"tex": "Plaster007", "tile": 3.0, "tint": [0.92, 0.9, 0.85], "rough": 0.5},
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
        if normal is None:   # Newell yöntemi: üst üste binen köşelerde de (sıfır uzunluklu mahya) doğru normal
            nx = ny = nz = 0.0
            for i in range(len(pts)):
                a, b = pts[i], pts[(i + 1) % len(pts)]
                nx += (a[1] - b[1]) * (a[2] + b[2]); ny += (a[2] - b[2]) * (a[0] + b[0]); nz += (a[0] - b[0]) * (a[1] + b[1])
            normal = (nx, ny, nz)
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

    def card(self, pts, mat, normal, center=None):
        """Doku kartı: 4 köşeye dokunun tamamı (0..1) yayılır, iki yüzlü (yaprak kümeleri için).
        center verilirse köşe normalleri taç merkezinden dışa bakar (iki yüz de): taç tek tek kart değil, hacimli kütle gibi gölgelenir."""
        normal = norm(normal)
        uvs = [(0, 0), (0, 1), (1, 1), (1, 0)]
        for nn, order in ((normal, (0, 1, 2, 3)), (mul(normal, -1), (3, 2, 1, 0))):
            vn = [norm(add(mul(norm(add(sub(pts[i], center), (0, 0.6, 0))), 0.55), mul(nn, 0.45))) if center else nn for i in range(4)]
            idx = [self._vert(pts[i], vn[i], uvs[i]) for i in order]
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
# ======================================================================================
#  Binalar
# ======================================================================================
class Building:
    def __init__(self, name, x0, z0, x1, z1, floors, y0=0.0, mat=None, doors="", cumba="", shops="", roof="hip", seed=0, inner=False, simple=False):
        self.name, self.x0, self.z0, self.x1, self.z1, self.floors, self.y0 = name, x0, z0, x1, z1, floors, y0
        self.simple = simple
        self.doors, self.cumba, self.shops, self.roof, self.inner = doors, cumba, shops, roof, inner
        self.rnd = random.Random(seed or zlib.crc32(name.encode()) & 0xffff)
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
    def leaf_card(cx, cy, cz, size, mat, out, center=None):
        # kart, dışa bakan normale dik; üst kenarı yukarı (dokudaki dal tabanı aşağıda kalır)
        nx, ny, nz = out
        up = (0, 1, 0)
        r = norm(cross(up, (nx, ny * 0.4, nz))) if abs(ny) < 0.95 else (1, 0, 0)
        u = norm(cross((nx, ny * 0.4, nz), r))
        if u[1] < 0: u = mul(u, -1)
        h = size / 2
        P = lambda a, b: (cx + r[0] * a + u[0] * b, cy + r[1] * a + u[1] * b, cz + r[2] * a + u[2] * b)
        m.card([P(-h, -h), P(-h, h), P(h, h), P(h, -h)], mat, (nx, ny, nz), center)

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
                leaf_card(x + o[0] * rr * 0.45, yy, z + o[2] * rr * 0.45, rr * 2.0 + 0.3, "ServiYaprak", o, (x, yy - 0.3, z))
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
        # taç hacmine dağılmış, rastgele yönlü, daha küçük ve çok kartlar: dışa bakan kabuk (köşeli küre) görünümü olmaz
        for k in range(34 if big else 18):
            th = rnd.uniform(0, 2 * math.pi); ph = math.acos(rnd.uniform(-0.5, 1.0))
            d = (math.sin(ph) * math.cos(th), math.cos(ph), math.sin(ph) * math.sin(th))
            rr = lr * (rnd.random() ** 0.5) * 1.05
            px, py, pz = lx + d[0] * rr, ly + d[1] * rr * 0.75, lz + d[2] * rr
            o = norm((rnd.uniform(-1, 1), rnd.uniform(-0.3, 1.0), rnd.uniform(-1, 1)))
            leaf_card(px, py, pz, rnd.uniform(1.5, 2.1) if big else rnd.uniform(1.0, 1.4), rnd.choice(mats), o, (x, cy0 - Ry * 0.2, z))


# ======================================================================================
#  Yerleşim v4: doğal yamaç (docs/15 + oyuncu geri bildirimi: "koridor gibi olmasın, doğal olsun")
#  Arazi kesintisiz yükselen bir tepe; sokaklar kıvrılarak tırmanır; binalar sokağa göre döner,
#  eğime oturur (yokuş aşağı tarafta taş temel), kümeler arasında boş arsa ve bahçeler kalır.
# ======================================================================================
# Sıkıştırma (oyuncu geri bildirimi: "biraz daha kompakt"): rıhtım caddesinin kuzeyi %85 ölçekle toplanır.
# Sokak düzeni, kotlar ve yerleşim aynı kalır; arazi H() aynı dönüşümün tersinden okunur.
KMP, Z_PIVOT = 0.85, -26.0


def T(x, z):
    return (x * KMP, z if z < Z_PIVOT else Z_PIVOT + (z - Z_PIVOT) * KMP)


def Tinv(x, z):
    return (x / KMP, z if z < Z_PIVOT else Z_PIVOT + (z - Z_PIVOT) / KMP)


X0, X1, ZP0, ZP1 = -72.0 * KMP, 72.0 * KMP, -50.0, T(0, 62.0)[1]   # oynanabilir alan
Z_SEA = -50.0                                  # rıhtım duvarı
Z_APRON = -36.0                                # apronun kuzey kenarı (rıhtım caddesi başlar)


def _sstep(a, b, x):
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


# düzlenen alanlar: (merkez x, z, iç yarıçap, dış yarıçap) — meydan, karakol, kule düzlüğü, hazire
FLATS = [(-28.0, 0.0, 13.0, 21.0), (24.0, 4.0, 13.0, 19.0), (12.0, 52.0, 17.0, 26.0), (-14.0, 49.0, 10.0, 16.0)]


def H0(x, z):
    """Yamaç: eş yükselti eğrileri dalgalı (sırtlar ve vadiler), rıhtımda 0, kule düzlüğünde ~14,5 m."""
    zc = z + 5.0 * math.sin(x / 21.0 + 0.5) + 3.0 * math.sin(x / 9.3 + 2.0)
    if zc < -24: return 0.0
    t = (zc + 24) / 74.0
    if t <= 1.0:
        return 14.5 * (0.55 * t + 0.45 * (3 * t * t - 2 * t * t * t))
    return 14.5 + (zc - 50) * 0.22          # Pera yamacı yükselmeyi sürdürür (arka plan)


_FL = []


def H(x, z):
    x, z = Tinv(x, z)
    if not _FL: _FL.extend(H0(c[0], c[1]) for c in FLATS)
    h = H0(x, z)
    for (cx, cz, ri, ro), lv in zip(FLATS, _FL):
        d = math.hypot(x - cx, z - cz)
        if d < ro: h += (lv - h) * (1.0 - _sstep(ri, ro, d))
    return h


# --------------------------------------------------------------------------------------
#  Sokaklar: (genişlik, malzeme, kontrol noktaları, tür). Catmull-Rom ile yumuşatılır.
# --------------------------------------------------------------------------------------
STREETS = {
    "RihtimCaddesi": (10.0, "Parke", [(-180, -31), (-90, -31.4), (-40, -30.6), (0, -31.3), (40, -30.6), (90, -31.2), (180, -31)], "cadde"),
    "YuksekKaldirim": (5.5, "Arnavut", [(2, -27), (0, -13), (-4, 0), (-1, 13), (3, 27), (0, 40), (5, 51)], "yokus"),
    "BatiYokusu": (5.0, "Arnavut", [(-50, -27), (-52, -10), (-46, 6), (-54, 21), (-47, 35), (-37, 46), (-28, 57), (-24, 72)], "yokus"),
    "DoguYokusu": (5.0, "Arnavut", [(48, -27), (43, -10), (49, 6), (44, 20), (34, 33), (28, 44), (30, 58), (36, 74)], "yokus"),
    "KonturSokagi": (4.5, "Arnavut", [(-180, 21), (-90, 23), (-70, 19), (-54, 21), (-38, 17), (-18, 21), (-1, 22), (16, 25), (32, 22), (48, 24), (70, 21), (90, 24), (180, 21)], "sokak"),
    "UstSokakBati": (4.0, "Arnavut", [(-180, 40), (-90, 38), (-62, 39), (-47, 35)], "sokak"),
    "UstSokakDogu": (4.0, "Arnavut", [(28, 44), (50, 41), (72, 43), (180, 40)], "sokak"),
    "MeydanGecidi": (4.0, "Arnavut", [(-30, -27), (-29.5, -20), (-29, -12)], "gecit"),
    "KahveGecidi": (3.5, "Arnavut", [(-16, 10.5), (-9, 11.5), (-2.5, 10.5)], "gecit"),
    "LimanArkasi": (3.2, "Arnavut", [(33, -27), (32, -18), (29.5, -12.5)], "gecit"),
    "BatiDis": (5.0, "Arnavut", [(-104, -27), (-108, 0), (-98, 22), (-106, 42), (-97, 76), (-103, 106), (-98, 140)], "yokus"),
    "DoguDis": (5.0, "Arnavut", [(106, -27), (100, 0), (108, 22), (99, 42), (106, 76), (99, 106), (104, 140)], "yokus"),
    "Pera1": (4.5, "Arnavut", [(-180, 78), (-60, 74), (0, 80), (60, 75), (180, 79)], "sokak"),
    "Pera2": (4.5, "Arnavut", [(-180, 104), (-50, 100), (10, 106), (80, 99), (180, 103)], "sokak"),
    "Pera3": (4.5, "Arnavut", [(-180, 132), (-40, 128), (30, 134), (180, 129)], "sokak"),
    "Pera_Bag1": (4.0, "Arnavut", [(-24, 72), (-30, 90), (-22, 104), (-28, 130)], "yokus"),
    "Pera_Bag2": (4.0, "Arnavut", [(36, 74), (44, 90), (38, 104), (46, 130)], "yokus"),
}
# meydanlar: (ad, merkez x, z, yarıçap, malzeme)
PLAZAS = [(n, *T(x, z), r * KMP, m) for (n, x, z, r, m) in [("Meydan", -28.0, 0.0, 13.5, "MeydanTas"), ("Kule_Meydani", 12.0, 52.0, 15.0, "Kaldirim2")]]
# boş bırakılacak alanlar (bina yok): meydanlar, kule, hazire, karakol, kahvehane, bahçeler
KEEP_OUT = [(*T(x, z), r * KMP) for (x, z, r) in [(-28, 0, 15.5), (12, 52, 16.5), (-14, 49, 11.5), (-15, 31, 7.0), (38, 13, 5.0), (60, -15, 6.5), (-62, 4, 6.0)]]


def catmull(pts, step=1.0):
    """Kontrol noktalarından yumuşak eğri; yaklaşık 'step' metre aralıklı örnekler (x, z)."""
    P = [pts[0]] + list(pts) + [pts[-1]]
    out = []
    for i in range(1, len(P) - 2):
        p0, p1, p2, p3 = P[i - 1], P[i], P[i + 1], P[i + 2]
        seg = math.hypot(p2[0] - p1[0], p2[1] - p1[1])
        n = max(2, int(seg / step))
        for k in range(n):
            t = k / n; t2, t3 = t * t, t * t * t
            out.append(tuple(0.5 * ((2 * p1[j]) + (-p0[j] + p2[j]) * t + (2 * p0[j] - 5 * p1[j] + 4 * p2[j] - p3[j]) * t2 + (-p0[j] + 3 * p1[j] - 3 * p2[j] + p3[j]) * t3) for j in (0, 1)))
    out.append(tuple(pts[-1]))
    return out


_SAMPLES = {}


def street_samples(name):
    if name not in _SAMPLES: _SAMPLES[name] = catmull([T(*p) for p in STREETS[name][2]])
    return _SAMPLES[name]


def tangent(S, i):
    a, b = S[max(0, i - 1)], S[min(len(S) - 1, i + 1)]
    dx, dz = b[0] - a[0], b[1] - a[1]; l = math.hypot(dx, dz) or 1.0
    return dx / l, dz / l


# --------------------------------------------------------------------------------------
#  Geometri yardımcıları: yerel çerçeve, dönüşüm, çakışma
# --------------------------------------------------------------------------------------
def frame_front(cx, cz, fx, fz, w):
    """Ön yüz ortası (cx, cz) ve dışa bakan ön yön f verilince yerel çerçeve: (ox, oz, a).
    Yerel x → t = (cos a, sin a), yerel z → n = (-sin a, cos a) = -f; yerel -z yüzü (front "S") sokağa bakar."""
    l = math.hypot(fx, fz) or 1.0
    nx, nz = -fx / l, -fz / l
    tx, tz = nz, -nx
    a = math.atan2(tz, tx)
    return cx - tx * w / 2, cz - tz * w / 2, a


def L2W(ox, oz, a, lx, lz):
    c, s = math.cos(a), math.sin(a)
    return ox + lx * c - lz * s, oz + lx * s + lz * c


def xform(m, ox, oz, a):
    c, s = math.cos(a), math.sin(a)
    m.v = [(ox + p[0] * c - p[2] * s, p[1], oz + p[0] * s + p[2] * c) for p in m.v]
    m.n = [(q[0] * c - q[2] * s, q[1], q[0] * s + q[2] * c) for q in m.n]
    if getattr(m, "kit", None):     # kit parçaları: konum döner, Unity yaw'ı (saat yönü) çerçeve açısı kadar azalır
        dg = math.degrees(a)
        m.kit = [[p[0], round(ox + p[1] * c - p[3] * s, 3), p[2], round(oz + p[1] * s + p[3] * c, 3), round((p[4] - dg) % 360, 1)] + p[5:] for p in m.kit]
    return m


def merge(dst, src):
    base = len(dst.v)
    dst.v += src.v; dst.n += src.n; dst.uv += src.uv
    for mat, tl in src.tris.items():
        dst.tris.setdefault(mat, []).extend(i + base for i in tl)


def rect_poly(ox, oz, a, x0, z0, x1, z1):
    return [L2W(ox, oz, a, x0, z0), L2W(ox, oz, a, x1, z0), L2W(ox, oz, a, x1, z1), L2W(ox, oz, a, x0, z1)]


def _proj(P, ax):
    d = [p[0] * ax[0] + p[1] * ax[1] for p in P]
    return min(d), max(d)


def overlap(P, Q, tol=0.25):
    for poly in (P, Q):
        for i in range(len(poly)):
            a, b = poly[i], poly[(i + 1) % len(poly)]
            ax = (-(b[1] - a[1]), b[0] - a[0]); l = math.hypot(*ax) or 1.0; ax = (ax[0] / l, ax[1] / l)
            p0, p1 = _proj(P, ax); q0, q1 = _proj(Q, ax)
            if p1 - tol <= q0 or q1 - tol <= p0: return False
    return True


def _seg_dist(p, a, b):
    dx, dz = b[0] - a[0], b[1] - a[1]; l2 = dx * dx + dz * dz or 1e-9
    t = max(0.0, min(1.0, ((p[0] - a[0]) * dx + (p[1] - a[1]) * dz) / l2))
    return math.hypot(p[0] - a[0] - t * dx, p[1] - a[1] - t * dz)


def _poly_pts(P, step=0.8):
    pts = []
    for i in range(len(P)):
        a, b = P[i], P[(i + 1) % len(P)]
        n = max(1, int(math.hypot(b[0] - a[0], b[1] - a[1]) / step))
        pts += [(a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n) for k in range(n)]
    cx = sum(p[0] for p in P) / len(P); cz = sum(p[1] for p in P) / len(P)
    pts += [(cx, cz)] + [((p[0] + cx) / 2, (p[1] + cz) / 2) for p in P]
    return pts


def _inside(p, P):
    s = None
    for i in range(len(P)):
        a, b = P[i], P[(i + 1) % len(P)]
        c = (b[0] - a[0]) * (p[1] - a[1]) - (b[1] - a[1]) * (p[0] - a[0])
        if s is None: s = c > 0
        elif (c > 0) != s: return False
    return True


OCC = []        # dolu taban çokgenleri


GAP = -0.8      # binalar arası en az 0,8 m (çatı saçakları komşu duvara girmesin)


def clear(P, margin=0.5, gap=None, ignore=()):
    g = GAP if gap is None else gap
    for Q in OCC:
        if any(Q is I for I in ignore): continue
        if overlap(P, Q, tol=g): return False
    pts = _poly_pts(P)
    for (cx, cz, r) in KEEP_OUT:
        if any(math.hypot(p[0] - cx, p[1] - cz) < r for p in pts): return False
    for name, (w, _, _, _) in STREETS.items():
        S = street_samples(name)
        lim = w / 2 + margin
        bx0 = min(p[0] for p in P) - lim - 2; bx1 = max(p[0] for p in P) + lim + 2
        bz0 = min(p[1] for p in P) - lim - 2; bz1 = max(p[1] for p in P) + lim + 2
        for i in range(len(S) - 1):
            a, b = S[i], S[i + 1]
            if not (bx0 < a[0] < bx1 and bz0 < a[1] < bz1): continue
            if _inside(a, P): return False
            for p in pts:
                if _seg_dist(p, a, b) < lim: return False
    return True


# --------------------------------------------------------------------------------------
#  Zemin: arazi ızgarası, rıhtım, iskeleler, sokak şeritleri, meydanlar
# --------------------------------------------------------------------------------------
def ribbon(m, S, w, y_off, mat, offset=0.0, across=3):
    """Arazinin üstüne serilen şerit (sokak, oluk, ray): S örnekleri boyunca, enine 'across' bölmeli."""
    rows = []
    for i, p in enumerate(S):
        tx, tz = tangent(S, i); nx, nz = -tz, tx
        row = []
        for k in range(across + 1):
            o = offset - w / 2 + w * k / across
            x, z = p[0] + nx * o, p[1] + nz * o
            row.append((x, H(x, z) + y_off, z))
        rows.append(row)
    for i in range(len(rows) - 1):
        for k in range(across):
            m.poly([rows[i][k], rows[i][k + 1], rows[i + 1][k + 1], rows[i + 1][k]], mat, None)


def ground(meshes):
    # --- deniz, rıhtım duvarı, apron
    w = Mesh("Deniz", collide=False)
    w.box(-420, SEA - 0.2, -420, 420, SEA, Z_SEA, "Su", faces="Y")
    meshes.append(w)
    q = Mesh("Rihtim")
    q.box(-180, -0.6, Z_SEA, 180, 0.0, Z_APRON, "Rihtim", faces="Y")
    q.box(-180, SEA - 0.6, Z_SEA - 0.3, 180, 0.0, Z_SEA, "TasDuvar", faces="z")
    q.box(-180, -0.02, Z_SEA - 0.4, 180, 0.14, Z_SEA + 0.1, "Tas", faces="YzZ")
    for x in range(-68, 72, 9):
        q.box(x - 0.18, 0.0, Z_SEA + 0.3, x + 0.18, 0.55, Z_SEA + 0.66, "Demir")
    meshes.append(q)
    for name, (x0, x1, z0) in (("Iskele_Bati", (-57.0 * KMP, -57.0 * KMP + 5.0, Z_SEA - 12.0)), ("Iskele_Orta", (-14.0 * KMP, -14.0 * KMP + 4.0, Z_SEA - 7.0))):
        p = Mesh(name)
        p.box(x0, -0.25, z0, x1, 0.0, Z_SEA, "Tahta", faces="YxXz")
        for x in (x0 + 0.3, x1 - 0.3):
            z = z0 + 0.4
            while z < Z_SEA:
                p.box(x - 0.15, SEA - 1.4, z - 0.15, x + 0.15, 0.3, z + 0.15, "Ahsap"); z += 2.8
        meshes.append(p)
    # --- arazi ızgarası (2 m): eğim boyunca kesintisiz yamaç
    g = Mesh("Arazi")
    step = 2.0
    nxs, nzs = int(360 / step) + 1, int((170 - Z_APRON) / step) + 1
    tile = MATERIALS["ZeminToprak"]["tile"]
    for j in range(nzs):
        for i in range(nxs):
            x, z = -180 + i * step, Z_APRON + j * step
            hx = H(x + 0.5, z) - H(x - 0.5, z); hz = H(x, z + 0.5) - H(x, z - 0.5)
            g._vert((x, H(x, z), z), norm((-hx, 1.0, -hz)), (x / tile, z / tile))
    tl = g.tris.setdefault("ZeminToprak", [])
    for j in range(nzs - 1):
        for i in range(nxs - 1):
            a = j * nxs + i; b = a + 1; c = a + nxs; d = c + 1
            tl += [a, c, d, a, d, b]      # yukarı bakan (cross(c-a, d-a) +y)
    meshes.append(g)
    # --- sokak şeritleri: taş döşeme, kenar taşları, yokuşlarda orta oluk ve basamak bantları
    r = Mesh("Sokaklar")
    deco = Mesh("Sokak_Basamaklari", collide=False)
    for idx, (name, (wd, mat, _, kind)) in enumerate(STREETS.items()):
        S = street_samples(name)
        yo = 0.05 + 0.006 * idx
        ribbon(r, S, wd, yo, mat, across=4 if wd > 6 else 3)
        for side in (-1, 1):
            ribbon(r, S, 0.32, yo + 0.05, "Tas", offset=side * (wd / 2 - 0.16), across=1)
        if kind == "cadde":
            for o in (-0.72, 0.72): ribbon(r, S, 0.08, yo + 0.025, "Demir", offset=o, across=1)   # tramvay rayları
        elif kind in ("yokus", "sokak"):
            ribbon(r, S, 0.34, yo + 0.012, "Tas", offset=0.0, across=1)                         # orta su oluğu
        if name == "YuksekKaldirim":                                                             # dik kısımda basamaklar
            acc = 0.0
            for i in range(1, len(S)):
                a, b = S[i - 1], S[i]
                seg = math.hypot(b[0] - a[0], b[1] - a[1]); slope = abs(H(*b) - H(*a)) / (seg or 1)
                acc += seg
                if slope > 0.11 and acc > 0.85:
                    acc = 0.0
                    tx, tz = tangent(S, i); nx, nz = -tz, tx
                    pts = []
                    for (o, f) in ((-wd / 2, 0.0), (wd / 2, 0.0), (wd / 2, 0.22), (-wd / 2, 0.22)):
                        x, z = b[0] + nx * o + tx * f, b[1] + nz * o + tz * f
                        pts.append((x, H(x, z) + yo + 0.1, z))
                    deco.poly(pts, "Tas", (0, 1, 0))
    meshes.append(r); meshes.append(deco)
    # --- zemin lekeleri: çimen, çakıl, çamur, eski taş döşeme kalıntısı (tek düze toprağı böler)
    lk = Mesh("Zemin_Lekeleri", collide=False)
    rl = random.Random(77)
    mats = ["BahceCim"] * 8 + ["Cakil"] * 5 + ["Camur"] * 3 + ["Kaldirim"] * 4
    for i in range(420):
        cx, cz = rl.uniform(-160, 160), rl.uniform(Z_APRON + 11, 150)
        R0 = rl.uniform(1.4, 5.5); mat = rl.choice(mats); seg = 14
        rr = [R0 * rl.uniform(0.65, 1.15) for _ in range(seg)]
        yo = 0.03 + (i % 10) * 0.0015
        pts = [(cx + math.cos(2 * math.pi * k / seg) * rr[k], cz + math.sin(2 * math.pi * k / seg) * rr[k]) for k in range(seg)]
        for k in range(seg):
            a, b = pts[k], pts[(k + 1) % seg]
            mid = ((a[0] + cx) / 2, (a[1] + cz) / 2); midb = ((b[0] + cx) / 2, (b[1] + cz) / 2)
            lk.poly([(cx, H(cx, cz) + yo, cz), (mid[0], H(*mid) + yo, mid[1]), (midb[0], H(*midb) + yo, midb[1])], mat, (0, 1, 0))
            lk.poly([(mid[0], H(*mid) + yo, mid[1]), (a[0], H(*a) + yo, a[1]), (b[0], H(*b) + yo, b[1]), (midb[0], H(*midb) + yo, midb[1])], mat, (0, 1, 0))
    meshes.append(lk)
    # --- meydanlar: düzensiz kenarlı taş döşeme
    pl = Mesh("Meydanlar")
    rnd = random.Random(12)
    for (name, cx, cz, R, mat) in PLAZAS:
        seg = 40; rings = 6
        rr = [R * (1.0 + 0.08 * math.sin(3 * 2 * math.pi * k / seg + rnd.random()) + 0.05 * math.sin(7 * 2 * math.pi * k / seg)) for k in range(seg)]
        P = lambda k, f: (cx + math.cos(2 * math.pi * k / seg) * rr[k % seg] * f, cz + math.sin(2 * math.pi * k / seg) * rr[k % seg] * f)
        for ri in range(rings):
            f0, f1 = ri / rings, (ri + 1) / rings
            for k in range(seg):
                pts = [P(k, f0), P(k + 1, f0), P(k + 1, f1), P(k, f1)]
                pl.poly([(p[0], H(*p) + 0.1, p[1]) for p in pts], mat, (0, 1, 0))
        for k in range(seg):                                               # kenar taşı halkası
            a, b = P(k, 1.0), P(k + 1, 1.0)
            pl.poly([(a[0], H(*a) + 0.12, a[1]), (b[0], H(*b) + 0.12, b[1]), (b[0] * 0.98 + cx * 0.02, H(*b) + 0.12, b[1] * 0.98 + cz * 0.02), (a[0] * 0.98 + cx * 0.02, H(*a) + 0.12, a[1] * 0.98 + cz * 0.02)], "Tas", (0, 1, 0))
    meshes.append(pl)


# --------------------------------------------------------------------------------------
#  Binalar
# --------------------------------------------------------------------------------------
_recent_walls, _recent_roofs = [], []
ROOF_POOLS = {
    "osmanli": ["KiremitMarsilya", "KiremitYosun", "KiremitKoyu", "Kiremit4", "KiremitSolgun", "KiremitYeni", "KiremitMarsilya", "KiremitKoyu"],
    "kucuk": ["KiremitMarsilya", "KiremitYosun", "KiremitYeni", "KiremitKatran", "Kiremit4", "KiremitKoyu", "Cinko"],
    "levanten": ["Arduvaz", "KiremitYeni", "KiremitMarsilya", "KiremitKatran", "KiremitKoyu", "KiremitYosun"],
    "han": ["Kursun", "KiremitYosun", "KiremitKoyu", "Kiremit4"],
    "dukkan": ["Cinko", "KiremitSolgun", "KiremitYeni", "KiremitYosun", "KiremitMarsilya", "CinkoPas"],
}
WALL_POOLS = {
    "osmanli": ["AhsapKahve", "AhsapEski", "AhsapGriK", "AhsapAsiK", "AhsapSariK", "AhsapMaviK", "AhsapYesilK"],
    "levanten": ["SivaOkra", "SivaGul", "SivaKrem", "SivaGri", "SivaSomon", "SivaSari", "SivaMavi", "SivaBeyaz", "SivaAsi", "SivaDokuk", "SivaYosun"],
    "han": ["Tas", "TasDuvar", "Tugla"],
    "dukkan": ["SivaOkra", "SivaKrem", "Tugla", "AhsapEski", "SivaGri", "AhsapAsiK", "SivaSomon"],
    "kucuk": ["SivaGul", "SivaKrem", "SivaSari", "Tugla", "AhsapGriK", "SivaMavi", "AhsapKahve", "SivaBeyaz", "SivaAsi", "SivaYosun", "SivaDokuk"],
}


def _pick(pool, recent, rnd):
    """Komşu kısıtı: son üç binada kullanılan renk tekrar seçilmez."""
    cand = [p for p in pool if p not in recent[-3:]] or pool
    c = rnd.choice(cand)
    recent.append(c)
    return c


KIT = True      # v2.1: oynanabilir alandaki binalar Quaternius kit parçalarıyla (kit_bina.py); kubbeli yapılar elle kurulmaya devam eder


def K(meshes, name, x0, z0, x1, z1, kind, floors, y0=0.0, front="S", doors="S", mat=None, roof=None, seed=0, lit=0.25, roofm=None, hamam=False):
    if KIT and not hamam and roof != "kubbe":
        import kit_bina as KB
        return KB.make(meshes, Mesh, name, x0, z0, x1, z1, kind, floors, y0=y0, front=front, doors=doors, seed=seed, roof=roof)
    import binalar as BN
    rnd = random.Random(seed or (zlib.crc32(name.encode()) % 99991))
    wall = mat or _pick(WALL_POOLS[kind], _recent_walls, rnd)
    rm = roofm or _pick(ROOF_POOLS[kind], _recent_roofs, rnd)
    return BN.make(meshes, Mesh, name, x0, z0, x1, z1, kind, floors, y0=y0, front=front, mat=wall, doors=doors,
                   seed=seed or (zlib.crc32(name.encode()) % 99991), lit=lit, roof=roof, roofm=rm, hamam=hamam)


def route_roof(name, kind, floors):
    """Çatı yolu için teras: oynanabilir alandaki çok katlı Levanten / han / dükkân binalarının bir kısmı düz damlı olur.
    Karar adın sağlamasından gelir (ana rastgele dizisi bozulmaz, harita yerleşimi aynı kalır)."""
    if floors < 2 or kind not in ("levanten", "han", "dukkan", "kucuk"): return None
    return "teras" if zlib.crc32(("dam:" + name).encode()) % 100 < (75 if floors >= 3 else 40) else None


def courtyard(meshes, name, x0, z0, x1, z1, cx0, cz0, cx1, cz1, kind, floors, y0, gates, mat, seed, floors_side=None, roof=None, roofm=None):
    """Avlulu yapı: dört kanat; 'gates' = [(taraf, merkez, genişlik)] kanadı ikiye böler (avlu kapısı)."""
    wings = {"S": (x0, z0, x1, cz0), "N": (x0, cz1, x1, z1), "W": (x0, cz0, cx0, cz1), "E": (cx1, cz0, x1, cz1)}
    for side, (a, b, c, d) in wings.items():
        if c - a < 0.5 or d - b < 0.5: continue
        parts = [(a, b, c, d)]
        for gs, center, width in gates:
            if gs != side: continue
            np_ = []
            for (pa, pb, pc, pd) in parts:
                lo, hi = (pa, pc) if side in "SN" else (pb, pd)
                if lo < center - width / 2 and center + width / 2 < hi:
                    if side in "SN": np_ += [(pa, pb, center - width / 2, pd), (center + width / 2, pb, pc, pd)]
                    else: np_ += [(pa, pb, pc, center - width / 2), (pa, center + width / 2, pc, pd)]
                else: np_.append((pa, pb, pc, pd))
            parts = np_
        fl = floors if side == "S" or not floors_side else floors_side
        for i, (pa, pb, pc, pd) in enumerate(parts):
            K(meshes, "%s_%s%d" % (name, side, i), pa, pb, pc, pd, kind, fl, y0=y0, front=side, doors="", mat=mat,
              roof=roof, seed=seed + i * 7 + ord(side), roofm=roofm)
    m = Mesh(name + "_Avlu")
    m.box(cx0, y0, cz0, cx1, y0 + 0.03, cz1, "Toprak", faces="Y")
    meshes.append(m)


def podium(meshes, name, ox, oz, a, w, d, y0, mat="TasDuvar"):
    """Eğimli arazide bina temeli: yokuş aşağı tarafta görünen taş bodrum duvarı."""
    pts = [L2W(ox, oz, a, w * i / 4, d * j / 4) for i in range(5) for j in range(5)]
    lo = min(H(*p) for p in pts)
    if lo > y0 - 0.15: return
    m = Mesh(name + "_Temel")
    m.box(-0.06, lo - 0.4, -0.06, w + 0.06, y0 + 0.02, d + 0.06, mat, faces="xXzZ")
    meshes.append(xform(m, ox, oz, a))


def place(meshes, name, ox, oz, a, build):
    """Yerel koordinatta kurulan yapı(lar)ı döndürüp yerine taşır."""
    tmp = []
    build(tmp)
    for m in tmp:
        xform(m, ox, oz, a)
        m.frame = (ox, oz, a)          # çatı yolları: yerel → dünya
        meshes.append(m)


def front_on_street(street, x_target, side, extra=0.7, z_hint=None):
    """Sokak üzerindeki x_target'e en yakın noktada, 'side' (+1 sol/kuzey, -1 sağ) yüzündeki ön cephe ortası ve dış yönü."""
    S = street_samples(street); w = STREETS[street][0]
    i = min(range(len(S)), key=lambda k: abs(S[k][0] - x_target) + (abs(S[k][1] - z_hint) if z_hint is not None else 0))
    tx, tz = tangent(S, i); nx, nz = -tz * side, tx * side
    cx, cz = S[i][0] + nx * (w / 2 + extra), S[i][1] + nz * (w / 2 + extra)
    return cx, cz, -nx, -nz


HEROES = {}     # kahraman yapıların yerel çerçeveleri (eşya ve siviller için)
HERO_SIZE = {}  # kahraman yapıların boyutları (w, d): yasak bölge çokgenleri için


HERO_WARN = []


def hero(meshes, name, cx, cz, fx, fz, w, d, build, y0=None):
    ox, oz, a = frame_front(cx, cz, fx, fz, w)
    y = H(cx, cz) + 0.08 if y0 is None else y0
    P = rect_poly(ox, oz, a, 0, 0, w, d)
    OCC.append(P)
    podium(meshes, name, ox, oz, a, w, d, y)
    place(meshes, name, ox, oz, a, lambda t: build(t, y))
    HEROES[name] = (ox, oz, a, y)
    HERO_SIZE[name] = (w, d)
    return ox, oz, a, y


def hero_ok(P):
    """Kahraman yapı denetimi: sokaklara ve komşu binalara değmesin (koruma alanları bilerek yok sayılır)."""
    if any(overlap(P, Q, tol=-0.5) for Q in OCC): return False
    pts = _poly_pts(P)
    for name, (w, _, _, _) in STREETS.items():
        S = street_samples(name); lim = w / 2 + 0.3
        for i in range(len(S) - 1):
            a, b = S[i], S[i + 1]
            if abs(a[0] - pts[0][0]) > 60 or abs(a[1] - pts[0][1]) > 60: continue
            if _inside(a, P) or any(_seg_dist(p, a, b) < lim for p in pts): return False
    return True


def fit_hero(meshes, name, cands, make):
    """Adaylar (cx, cz, fx, fz, w, d) sırayla denenir; sokağa ve komşuya değmeyen ilk aday kurulur."""
    for (cx, cz, fx, fz, w, d) in cands:
        ox, oz, a = frame_front(cx, cz, fx, fz, w)
        if hero_ok(rect_poly(ox, oz, a, 0, 0, w, d)):
            return hero(meshes, name, cx, cz, fx, fz, w, d, make(w, d))
    cx, cz, fx, fz, w, d = cands[-1]
    HERO_WARN.append(name)
    return hero(meshes, name, cx, cz, fx, fz, w, d, make(w, d))


def street_cands(street, xs, side, sizes, z_hint=None):
    out = []
    for (w, d) in sizes:
        for x in xs:
            cx, cz, fx, fz = front_on_street(street, x, side, z_hint=z_hint)
            out.append((cx, cz, fx, fz, w, d))
    return out


def buildings(meshes):
    # ---- kahraman yapılar: aday konum ve boyutlar arasından sokağa/komşuya değmeyen ilki
    rng = lambda c, span, st: [c + k * st for k in range(0, int(span / st) + 1)] + [c - k * st for k in range(1, int(span / st) + 1)]
    fit_hero(meshes, "Liman_Idaresi", street_cands("RihtimCaddesi", rng(14, 8, 1), +1, [(22, 14), (20, 13), (18, 12)]),
             lambda w, d: (lambda t, y: courtyard(t, "Liman_Idaresi", 0, 0, w, d, 5, 3.4, w - 5, d - 3.4, "levanten", 3, y,
                                                  gates=[("S", w / 2, 3.2), ("E", d / 2, 2.0)], mat="SivaKrem", seed=51, floors_side=2, roof="teras")))
    fit_hero(meshes, "Han", street_cands("RihtimCaddesi", rng(-58, 8, 1), +1, [(20, 15), (18, 14), (16, 13)]),
             lambda w, d: (lambda t, y: courtyard(t, "Han", 0, 0, w, d, 4, 4, w - 4, d, "han", 2, y, gates=[("S", w / 2, 3.0)], mat="Tas", seed=71, roof="kirma", roofm="Kursun")))
    hero(meshes, "Ambar_Bati", *T(-36, -44.5), 0, -1, 16, 8.0, lambda t, y: K(t, "Ambar_Bati", 0, 0, 16, 8, "han", 1, y0=y, mat="TasDuvar", roof="besik", roofm="Cinko", doors="SN"), y0=0.0)
    hero(meshes, "Ambar_Dogu", *T(40, -44.5), 0, -1, 14, 7.5, lambda t, y: K(t, "Ambar_Dogu", 0, 0, 14, 7.5, "han", 1, y0=y, mat="Tugla", roof="besik", roofm="CinkoPas", doors="SN"), y0=0.0)
    kc = [(*T(-12.2 + dx, 2.0 + dz), -1, 0.05, w, d) for (w, d) in ((10, 8), (10, 7), (9, 6.5)) for dx in (0, -1, -2, -3, -4, -5, -6, -7) for dz in (0, -2, 2, 4, -4)]
    fit_hero(meshes, "Kahvehane", kc, lambda w, d: (lambda t, y: (K(t, "Kahvehane", 0, 0, w, d, "dukkan", 2, y0=y, mat="AhsapEski", roofm="KiremitYosun"),
                                                                    pergola(t, 0.8, y, -4.6, w - 0.8, -0.4))))
    kk = [(*T(24 + dx, -6.6 + dz), -0.12, -1, w, d) for (w, d) in ((24, 20), (22, 18), (20, 17)) for dx in (0, -2, 2, -4) for dz in (0, 1.5, 3)]
    fit_hero(meshes, "Karakol", kk, lambda w, d: (lambda t, y: courtyard(t, "Karakol", 0, 0, w, d, 5, 5, w - 5, d - 5, "levanten", 2, y,
                                                                         gates=[("S", w / 2, 3.2), ("W", d / 2, 2.0)], mat="SivaOkra", seed=61, roof="kirma", roofm="KiremitKoyu")))
    fit_hero(meshes, "Siginak_Evi", street_cands("KonturSokagi", rng(13 * KMP, 10, 1), +1, [(10, 8), (9, 7)]),
             lambda w, d: (lambda t, y: K(t, "Siginak_Evi", 0, 0, w, d, "osmanli", 2, y0=y, mat="AhsapGriK", roofm="KiremitYosun")))
    # simge yapılar: yukarıdan bakışta haritaya kimlik verir
    hc = [c for sz in ([(12, 17)], [(11, 15)], [(10, 13)]) for side in (+1, -1) for zh in range(-8, 32, 2)
          for c in street_cands("BatiYokusu", [-48 * KMP], side, sz, z_hint=T(0, zh)[1])]
    hc += [c for sz in ([(12, 15)], [(10, 13)]) for side in (+1, -1) for c in street_cands("KonturSokagi", rng(-58 * KMP, 12, 1.5), side, sz)]
    fit_hero(meshes, "Hamam", hc,
             lambda w, d: (lambda t, y: (K(t, "Hamam_Sicaklik", 0, d * 0.35, w, d, "han", 1, y0=y, mat="Tas", roof="kubbe", hamam=True, doors=""),
                                         K(t, "Hamam_Sogukluk", 1.5, 0, w - 1.5, d * 0.35 + 0.2, "dukkan", 1, y0=y, mat="SivaBeyaz", roof="kirma", roofm="Kursun", doors="S"))))
    mc = street_cands("KonturSokagi", rng(-42 * KMP, 14, 1.5), -1, [(9, 9), (8, 8)])
    mc += street_cands("KonturSokagi", rng(-30 * KMP, 20, 1.5), +1, [(9, 9), (8, 8)])
    mc += [c for zh in range(20, 50, 2) for c in street_cands("BatiYokusu", [-48 * KMP], -1, [(9, 9)], z_hint=T(0, zh)[1])]
    mc += street_cands("UstSokakBati", rng(-70 * KMP, 15, 1.5), -1, [(9, 9)])
    fit_hero(meshes, "Mescit", mc,
             lambda w, d: (lambda t, y: (K(t, "Mescit", 0, 0, w, d, "han", 1, y0=y, mat="SivaBeyaz", roof="kubbe", doors="S"),
                                         portico(t, 0, y, -2.6, w, 0), minaret(t, w + 0.9, y, d - 1.2, 17.0))))
    fit_hero(meshes, "Kilise", street_cands("UstSokakDogu", rng(56 * KMP, 10, 1), +1, [(11, 18), (10, 16)]),
             lambda w, d: (lambda t, y: (K(t, "Kilise", 0, 0, w, d, "levanten", 2, y0=y, mat="SivaGri", roof="besik", roofm="Arduvaz", doors="S"),
                                         belltower(t, w + 0.2, y, 0.0, 3.6, 17.0))))
    tx_, tz_ = T(12, 52); tower(meshes, tx_, tz_, 4.6, H(tx_, tz_))
    OCC.append(rect_poly(tx_ - 5.5, tz_ - 5.5, 0, 0, 0, 11, 11))
    fx_, fz_ = T(-28, 0); fountain(meshes, fx_, H(fx_, fz_) + 0.12, fz_)
    hazire(meshes, *T(-14, 49), 8.2)
    # ---- sokak boyunca parseller: kümeler (3-5 bina), arada boş arsa/bahçe
    rnd = random.Random(1920)
    detailed = Mesh("Arka_Binalar", collide=False)   # oynanabilir alan dışı: sade bina, tek ağ
    order = ["RihtimCaddesi", "YuksekKaldirim", "BatiYokusu", "DoguYokusu", "KonturSokagi", "UstSokakBati", "UstSokakDogu",
             "LimanArkasi", "MeydanGecidi", "BatiDis", "DoguDis", "Pera1", "Pera2", "Pera3", "Pera_Bag1", "Pera_Bag2"]
    for name in order:
        wd, _, _, kind = STREETS[name]
        for side in (+1, -1):
            if name == "RihtimCaddesi" and side == -1: continue       # güney yüzü apron (açık)
            lots(meshes, detailed, name, side, rnd)
    infill(meshes, detailed, rnd)
    # bağımsız (binasız) bahçeler kaldırıldı: bahçe yalnızca bir binanın arkasında olur (oyuncu geri bildirimi)
    meshes.append(BG_GARDEN)
    meshes.append(detailed); meshes.append(GARDEN_MESH)
    life(rnd)
    meshes.append(PROPS_MESH)


def laundry_span(p0, p1, yl, rnd):
    """Sokağın iki yanındaki binalar arasında gerili çamaşır ipi (direksiz)."""
    q = Mesh("_ls")
    L = math.hypot(p1[0] - p0[0], p1[1] - p0[1]); ang = math.atan2(p1[1] - p0[1], p1[0] - p0[0])
    q.box(0, yl - 0.01, -0.01, L, yl + 0.01, 0.01, "Demir")
    u = 0.5
    cloth = ["Tente", "Tente2", "Tente3", "Cuval", "SivaBeyaz", "AhsapMaviK", "SivaKrem", "AhsapAsiK"]
    while u < L - 0.8:
        cw = rnd.uniform(0.4, 1.0); ch = rnd.uniform(0.5, 1.2); mat = rnd.choice(cloth)
        sag = 0.25 * math.sin(math.pi * (u / L))
        q.poly([(u, yl - ch - sag, 0), (u, yl - sag, 0), (u + cw, yl - sag, 0), (u + cw, yl - ch - sag, 0)], mat, (0, 0, -1))
        q.poly([(u + cw, yl - ch - sag, 0.01), (u + cw, yl - sag, 0.01), (u, yl - sag, 0.01), (u, yl - ch - sag, 0.01)], mat, (0, 0, 1))
        u += cw + rnd.uniform(0.1, 0.5)
    merge(PROPS_MESH, xform(q, p0[0], p0[1], ang))


def life(rnd):
    """Kamusal alan hayatı (yukarıdan okunur): pazar tenteleri, rıhtım ve sokak arabaları, sokak üstü çamaşırlar."""
    n = 0
    for name, (w, _, _, kind) in STREETS.items():
        if kind == "cadde": continue
        S = street_samples(name); acc = 0.0
        for i in range(1, len(S)):
            acc += math.hypot(S[i][0] - S[i - 1][0], S[i][1] - S[i - 1][1])
            if acc < 7: continue
            tx, tz = tangent(S, i); nx, nz = -tz, tx
            pa = (S[i][0] + nx * (w / 2 + 1.2), S[i][1] + nz * (w / 2 + 1.2)); pb = (S[i][0] - nx * (w / 2 + 1.2), S[i][1] - nz * (w / 2 + 1.2))
            if _occupied(*pa, 0.0) and _occupied(*pb, 0.0) and rnd.random() < 0.55:
                ea = (S[i][0] + nx * (w / 2 + 0.75), S[i][1] + nz * (w / 2 + 0.75)); eb = (S[i][0] - nx * (w / 2 + 0.75), S[i][1] - nz * (w / 2 + 0.75))
                laundry_span(ea, eb, H(*S[i]) + rnd.uniform(4.6, 6.4), rnd); n += 1; acc = 0.0
    for (x, z, ang, mat) in ((-39.6, -5, math.pi / 2, "Tente"), (-39.6, 0, math.pi / 2, "Tente3"), (-39.6, 5, math.pi / 2, "Tente2"),
                             (-34, 11, 0.3, "Tente3"), (-22, 11.5, -0.2, "Tente"), (-19, -9.5, 0.5, "Tente2")):
        x, z = T(x, z); awning(x, z, ang, 2.6, 2.0, mat)
    for (x, z, ang) in ((-44, -40, 0.2), (-18, -43, 1.6), (12, -40.5, -0.1), (34, -43, 1.5), (58, -40, 0.4), (-60, -33, 0.0),
                        (-36, -24.5, 0.1), (20, -23.8, 3.0), (-52, 14, 1.4), (46, 12, 1.7), (-40, 4.5, 1.57), (8, 40, 0.2)):
        x, z = T(x, z)
        if not _occupied(x, z, 0.2): cart(x, z, ang, rnd)


GAPS = []        # boş arsalar ve bahçeler (ağaç ve bahçe eşyası için)
GARDEN_MESH = Mesh("Bahceler")
SHOPFRONTS = []  # dükkân önleri (eşya kümeleri için)
ROOF_POSTS = []  # çatı nöbetçileri (x, y, z, bakış)
KUFE = []        # hamal küfeleri (x, y, z): rıhtımdaki yük yığınları
ROOF_HIDES = []  # damdaki çamaşır ipleri: saklanak [tür, x, y, z, sx, sy, sz, etiket]
PIGEONS = []     # güvercin sürüleri (x, y, z): teras damlar ve meydanlar
DOORS = []       # ayrıntılı binaların kapı önü noktaları (x, z, tür): gece gölgede saklanılır
FRONTS = []      # bütün ayrıntılı binaların kapı önleri: (x, z, dış yön x, z)


def lots(meshes, bg, street, side, rnd):
    S = street_samples(street); wd, _, _, skind = STREETS[street]
    # örnekler arası kümülatif uzunluk
    cum = [0.0]
    for i in range(1, len(S)): cum.append(cum[-1] + math.hypot(S[i][0] - S[i - 1][0], S[i][1] - S[i - 1][1]))
    def at(s):
        i = max(1, min(len(S) - 1, next((k for k in range(len(cum)) if cum[k] >= s), len(S) - 1)))
        return i
    s = rnd.uniform(0, 5); run = 0; last_fl = 0
    while s < cum[-1] - 6:
        if run >= rnd.choice([4, 5, 6]) or rnd.random() < 0.08:
            gap = rnd.uniform(4, 10)
            i = at(s + gap / 2); tx, tz = tangent(S, i); nx, nz = -tz * side, tx * side
            GAPS.append((S[i][0] + nx * (wd / 2 + 5), S[i][1] + nz * (wd / 2 + 5)))
            s += gap; run = 0; continue
        w = rnd.uniform(6.5, 11.5); d = rnd.uniform(9.0, 14.0)
        shape_kind = rnd.choices(["normal", "dar", "depo"], [80, 12, 8])[0]
        if shape_kind == "dar": w, d = rnd.uniform(5.0, 6.5), rnd.uniform(12.0, 15.0)
        elif shape_kind == "depo": w, d = rnd.uniform(13.0, 18.0), rnd.uniform(9.0, 12.0)
        i = at(s + w / 2); tx, tz = tangent(S, i)
        if side < 0: tx, tz = -tx, -tz
        nx, nz = -tz, tx                                   # sokaktan içeri
        p = S[i]
        cx, cz = p[0] + nx * (wd / 2 + 0.7), p[1] + nz * (wd / 2 + 0.7)
        ox, oz, a = frame_front(cx, cz, -nx, -nz, w)
        P = rect_poly(ox, oz, a, 0, 0, w, d)
        inside = all(X0 - 2 < q[0] < X1 + 2 and q[1] < ZP1 + 4 for q in P)
        if not clear(P):
            s += 2.0; continue
        # arketip
        zc = (P[0][1] + P[2][1]) / 2
        if skind == "cadde": kind = rnd.choices(["levanten", "han", "dukkan", "kucuk"], [45, 12, 28, 15])[0]
        elif zc < -12: kind = rnd.choices(["dukkan", "kucuk", "osmanli", "levanten"], [30, 25, 25, 20])[0]
        else: kind = rnd.choices(["osmanli", "kucuk", "levanten", "dukkan"], [50, 28, 16, 6])[0]
        if shape_kind == "dar": kind = "levanten"
        elif shape_kind == "depo": kind = "han"
        fl_range = {"levanten": (3, 5), "han": (2, 3), "dukkan": (1, 2), "kucuk": (2, 3), "osmanli": (2, 3)}[kind]
        if shape_kind == "dar": fl_range = (4, 5)
        if shape_kind == "depo": fl_range = (1, 2)
        fl = rnd.randint(*fl_range)
        if fl == last_fl: fl = max(fl_range[0], min(fl_range[1] + 1, fl + rnd.choice([-1, 1])))
        last_fl = fl
        y = H(cx, cz) + 0.08
        nm = "%s_%s%d_%d" % (street, "K" if side > 0 else "G", int(s), len(OCC))
        # L kanadı: bazı binalarda arkada farklı yükseklikte ikinci kütle
        wing = None; wing2 = None
        if inside and rnd.random() < 0.45 and d < 12.5:
            shape = rnd.choice(["L", "L", "T", "U"])
            ww = rnd.uniform(3.6, min(6.5, w * 0.6)); wd2 = rnd.uniform(4.0, 7.0)
            wx0 = {"L": 0.0 if rnd.random() < 0.5 else w - ww, "T": (w - ww) / 2, "U": 0.0}[shape]
            Pw = rect_poly(ox, oz, a, wx0, d - 0.1, wx0 + ww, d + wd2)
            if clear(Pw, ignore=(P,), gap=0.15): wing = (wx0, ww, wd2, Pw)
            if wing and shape == "U" and w > 2 * ww + 1.5:
                Pw2 = rect_poly(ox, oz, a, w - ww, d - 0.1, w, d + wd2)
                if clear(Pw2, ignore=(P, Pw), gap=0.15): wing2 = (w - ww, ww, wd2, Pw2)
        OCC.append(P)
        if wing: OCC.append(wing[3])
        if wing2: OCC.append(wing2[3])
        # arka bahçe (duvarlı): boşlukları doldurur, alçak (1 m) ya da tam (1,9 m) siper olur
        if rnd.random() < 0.8:
            gd = rnd.uniform(5.0, 10.0)
            gx0, gx1 = (wing[0] + wing[1], w) if wing and wing[0] == 0.0 else ((0.0, wing[0]) if wing else (0.0, w))
            if gx1 - gx0 > 3.0:
                Pg = rect_poly(ox, oz, a, gx0, d, gx1, d + gd)
                if clear(Pg, margin=0.3, gap=-0.3, ignore=(P,) + ((wing[3],) if wing else ()) + ((wing2[3],) if wing2 else ())):
                    OCC.append(Pg)
                    garden(GARDEN_MESH if inside else bg, ox, oz, a, gx0 + 0.15, d, gx1 - 0.15, d + gd, rnd.choice([1.0, 1.9, 1.9]), rnd)
                    gc = L2W(ox, oz, a, (gx0 + gx1) / 2, d + gd / 2)
                    GAPS.append(gc)
        if inside:
            def bld(t, k=kind, f=fl, n_=nm, w_=w, d_=d, y_=y, wings_=(wing, wing2)):
                K(t, n_, 0, 0, w_, d_, k, f, y0=y_, front="S", doors="S" if k != "dukkan" else "", roof=route_roof(n_, k, f))
                for wi, wg in enumerate(wings_):
                    if wg:
                        K(t, n_ + "_Kanat%d" % wi, wg[0], d_ - 0.1, wg[0] + wg[1], d_ + wg[2], rnd.choice(["kucuk", "osmanli", k]),
                          max(1, f + rnd.choice([-1, 0, 1])), y0=y_, front="N", doors="")
            podium(meshes, nm, ox, oz, a, w, d + (wing[2] if wing else 0), y)
            place(meshes, nm, ox, oz, a, bld)
            if kind == "dukkan": SHOPFRONTS.append((cx, cz, -nx, -nz, a))
            else:
                FRONTS.append((cx, cz, -nx, -nz))
                # kapı oyuğu (gece gölge saklanağı): binalar.facade ile aynı bölme hesabı
                bw_ = {"osmanli": 2.3, "han": 3.0, "levanten": 2.6, "kucuk": 2.6}[kind]
                nb_ = max(1, int(w / bw_)); st_ = w / nb_
                DOORS.append(L2W(ox, oz, a, st_ * (nb_ // 2 + 0.5), -0.55) + (kind,))
        else:
            tmp = []
            Building(nm, 0, 0, w, d, rnd.choice([2, 3, 3, 4, 4, 5]), y0=y, mat=_pick(WALL_POOLS[kind], _recent_walls, rnd),
                     cumba="S" if rnd.random() < 0.35 else "", seed=rnd.randint(1, 99999), simple=True).build(tmp)
            for m in tmp: merge(bg, xform(m, ox, oz, a))
            tmp = []
            podium(tmp, nm, ox, oz, a, w, d, y)
            for m in tmp: merge(bg, m)
        s += w + rnd.uniform(0.9, 1.8); run += 1


def wall_line(m, p0, p1, h, mat="TasDuvar", cap="Tas", t=0.3):
    """Araziyi izleyen duvar: ~1,5 m'lik parçalar, her parça kendi zemin yüksekliğinde; üstte harpuşta."""
    L = math.hypot(p1[0] - p0[0], p1[1] - p0[1]); n = max(1, int(L / 1.5)); ang = math.atan2(p1[1] - p0[1], p1[0] - p0[0])
    for k in range(n):
        a = (p0[0] + (p1[0] - p0[0]) * k / n, p0[1] + (p1[1] - p0[1]) * k / n)
        b = (p0[0] + (p1[0] - p0[0]) * (k + 1) / n, p0[1] + (p1[1] - p0[1]) * (k + 1) / n)
        y0 = min(H(*a), H(*b)) - 0.3; y1 = max(H(*a), H(*b)) + h
        seg = math.hypot(b[0] - a[0], b[1] - a[1])
        q = Mesh("_w"); q.box(0, y0, -t / 2, seg + 0.02, y1, t / 2, mat)
        if cap: q.box(-0.03, y1, -t / 2 - 0.06, seg + 0.05, y1 + 0.1, t / 2 + 0.06, cap)
        merge(m, xform(q, a[0], a[1], ang))


def garden(m, ox, oz, a, x0, z0, x1, z1, h, rnd, closed=False):
    """Duvarla çevrili arka bahçe: üç kenarda duvar (bina tarafı açık), bir kenarda kapı aralığı, çimen zemin."""
    C = [L2W(ox, oz, a, x0, z0), L2W(ox, oz, a, x1, z0), L2W(ox, oz, a, x1, z1), L2W(ox, oz, a, x0, z1)]
    gate = rnd.choice([1, 2, 3])
    if closed: wall_line(m, C[0], C[1], h)
    for k, (pa, pb) in enumerate(((C[1], C[2]), (C[2], C[3]), (C[3], C[0]))):
        if k + 1 == gate:
            mid = ((pa[0] + pb[0]) / 2, (pa[1] + pb[1]) / 2); L = math.hypot(pb[0] - pa[0], pb[1] - pa[1]) or 1
            u = ((pb[0] - pa[0]) / L, (pb[1] - pa[1]) / L)
            wall_line(m, pa, (mid[0] - u[0] * 0.6, mid[1] - u[1] * 0.6), h); wall_line(m, (mid[0] + u[0] * 0.6, mid[1] + u[1] * 0.6), pb, h)
        else:
            wall_line(m, pa, pb, h)
    # bahçe tipi: çimen, sebze tarhları, taş avlu, toprak avlu — her biri yukarıdan farklı okunur
    typ = rnd.choice(["cim", "sebze", "avlu", "toprak", "cim", "sebze"])
    base = {"cim": "BahceCim", "sebze": "Toprak", "avlu": "Rihtim", "toprak": "Toprak"}[typ]
    nx, nz = 4, 4
    for i in range(nx):
        for j in range(nz):
            pts = [L2W(ox, oz, a, x0 + (x1 - x0) * (i + di) / nx, z0 + (z1 - z0) * (j + dj) / nz) for (di, dj) in ((0, 0), (0, 1), (1, 1), (1, 0))]
            m.poly([(p[0], H(*p) + 0.08, p[1]) for p in pts], base, None)
    if typ == "sebze":                                       # yeşil tarh sıraları
        rows = int((x1 - x0 - 0.6) / 0.9)
        for k in range(rows):
            u0 = x0 + 0.4 + k * 0.9
            for j in range(3):
                pts = [L2W(ox, oz, a, u, z0 + 0.6 + (z1 - z0 - 1.2) * (j + dv) / 3) for (u, dv) in ((u0, 0), (u0, 1), (u0 + 0.5, 1), (u0 + 0.5, 0))]
                m.poly([(p[0], H(*p) + 0.2, p[1]) for p in pts], "BahceCim", None)
    cx, cz = L2W(ox, oz, a, (x0 + x1) / 2, (z0 + z1) / 2)
    if typ == "avlu" and rnd.random() < 0.8: well(cx, cz)
    if typ in ("toprak", "avlu") and rnd.random() < 0.6:
        px, pz = L2W(ox, oz, a, x1 - 1.2, z1 - 1.0); woodpile(px, pz, a, rnd)
    if typ == "toprak" and rnd.random() < 0.5:
        px, pz = L2W(ox, oz, a, x0 + 1.4, z1 - 1.2); coop(px, pz, a)
    if typ == "toprak" and rnd.random() < 0.4:
        px, pz = L2W(ox, oz, a, (x0 + x1) / 2, z0 + 1.6); cart(px, pz, a + rnd.uniform(-0.5, 0.5), rnd)
    if rnd.random() < 0.55 and x1 - x0 > 3.5:              # çamaşır ipi
        zz = z0 + (z1 - z0) * rnd.uniform(0.3, 0.7)
        laundry(L2W(ox, oz, a, x0 + 0.4, zz), L2W(ox, oz, a, x1 - 0.4, zz), rnd)


def fill_voids(rnd):
    """Kalan çıplak toprağı kapat: en yakın sokağa dönük duvarlı bahçeler (çimen, sebze, avlu, meyve bahçesi)."""
    pts = [(x, z) for x in range(-150, 151, 3) for z in range(-22, 141, 3)]
    rnd.shuffle(pts)
    for (x, z) in pts:
        x += rnd.uniform(-1, 1); z += rnd.uniform(-1, 1)
        if _occupied(x, z, 0.3) or _on_street(x, z, 1.4): continue
        if any(math.hypot(x - c[0], z - c[1]) < c[2] for c in KEEP_OUT[:3]): continue
        best = None
        for name, (w, _, _, _) in STREETS.items():
            S = street_samples(name)
            for i in range(0, len(S), 4):
                dd = math.hypot(S[i][0] - x, S[i][1] - z)
                if best is None or dd < best[0]: best = (dd, S[i])
        fx, fz = (best[1][0] - x, best[1][1] - z) if best else (0, -1)
        for (w, d) in ((rnd.uniform(7, 11), rnd.uniform(6, 9)), (rnd.uniform(4.5, 6.5), rnd.uniform(4, 6))):
            ox, oz, a = frame_front(x, z, fx, fz, w)
            ox, oz = ox - math.cos(a + math.pi / 2) * 0, oz
            P = rect_poly(ox, oz, a, 0, 0, w, d)
            if not clear(P, margin=0.4): continue
            OCC.append(P)
            inside = all(X0 - 2 < q[0] < X1 + 2 and q[1] < ZP1 + 4 for q in P)
            garden(GARDEN_MESH if inside else BG_GARDEN, ox, oz, a, 0.15, 0.15, w - 0.15, d - 0.15, rnd.choice([1.0, 1.9, 1.9, 1.4]), rnd, closed=True)
            gc = L2W(ox, oz, a, w / 2, d / 2)
            GAPS.append(gc)
            if w * d > 50 and rnd.random() < 0.5:            # meyve bahçesi: birkaç ağaç daha
                for k in range(rnd.choice([2, 3])):
                    GAPS.append(L2W(ox, oz, a, w * rnd.uniform(0.2, 0.8), d * rnd.uniform(0.25, 0.75)))
            break


BG_GARDEN = Mesh("Arka_Bahceler", collide=False)


def infill(meshes, bg, rnd, tries=7000):
    """Sokak parsellerinden sonra kalan boşluklar: arka sıra evler, ahır/kulübe, en yakın sokağa döner."""
    for _ in range(tries):
        x = rnd.uniform(-176, 176); z = rnd.uniform(Z_APRON + 12, 150)
        if _on_street(x, z, 3.0): continue
        best = None
        for name, (w, _, _, _) in STREETS.items():
            S = street_samples(name)
            for i in range(0, len(S), 3):
                dd = math.hypot(S[i][0] - x, S[i][1] - z)
                if best is None or dd < best[0]: best = (dd, S[i])
        if best is None or best[0] > 40: continue
        fx, fz = best[1][0] - x, best[1][1] - z
        small = rnd.random() < 0.35
        w = rnd.uniform(4.0, 6.0) if small else rnd.uniform(6.5, 10.0); d = rnd.uniform(4.0, 5.5) if small else rnd.uniform(8.0, 11.0)
        ox, oz, a = frame_front(x, z, fx, fz, w)
        P = rect_poly(ox, oz, a, 0, 0, w, d)
        if not clear(P, margin=0.6): continue
        OCC.append(P)
        inside = all(X0 - 2 < q[0] < X1 + 2 and q[1] < ZP1 + 4 for q in P)
        y = H(x, z) + 0.08
        nm = "Ic_%d" % len(OCC)
        kind = "kucuk" if small else rnd.choice(["osmanli", "kucuk", "osmanli", "levanten"])
        fl = 1 if small else rnd.randint(2, 3)
        if inside:
            place(meshes, nm, ox, oz, a, lambda t, k=kind, f=fl, w_=w, d_=d, y_=y, n_=nm: K(t, n_, 0, 0, w_, d_, k, f, y0=y_, front="S", doors="S", roof="besik" if f == 1 else route_roof(n_, k, f)))
            bw_ = {"osmanli": 2.3, "levanten": 2.6, "kucuk": 2.6}[kind]; nb_ = max(1, int(w / bw_)); st_ = w / nb_
            DOORS.append(L2W(ox, oz, a, st_ * (nb_ // 2 + 0.5), -0.55) + (kind,))
            podium(meshes, nm, ox, oz, a, w, d, y)
        else:
            tmp = []
            Building(nm, 0, 0, w, d, fl + rnd.choice([0, 1]), y0=y, mat=_pick(WALL_POOLS[kind], _recent_walls, rnd), seed=rnd.randint(1, 99999), simple=True).build(tmp)
            for m in tmp: merge(bg, xform(m, ox, oz, a))
            tmp = []; podium(tmp, nm, ox, oz, a, w, d, y)
            for m in tmp: merge(bg, m)


def portico(meshes, x0, y0, z0, x1, z1):
    """Son cemaat yeri: taş sütunlar, kurşun kaplı düz çatı."""
    m = Mesh("Revak")
    n = 4
    for i in range(n):
        x = x0 + 0.5 + (x1 - x0 - 1.0) * i / (n - 1)
        m.box(x - 0.22, y0, z0 + 0.2, x + 0.22, y0 + 3.0, z0 + 0.64, "Tas")
    m.box(x0, y0, z0, x1, y0 + 0.25, z1, "Tas")
    m.box(x0 - 0.2, y0 + 3.0, z0 - 0.2, x1 + 0.2, y0 + 3.4, z1, "Tas")
    m.box(x0 - 0.1, y0 + 3.4, z0 - 0.1, x1 + 0.1, y0 + 3.5, z1, "Kursun")
    meshes.append(m)


def minaret(meshes, cx, y0, cz, h):
    m = Mesh("Minare")
    seg = 12; r = 0.85
    m.box(cx - 1.2, y0, cz - 1.2, cx + 1.2, y0 + 3.5, cz + 1.2, "Tas")                 # kaide
    def ring(rr, ya, yb, mat):
        for j in range(seg):
            b0, b1 = 2 * math.pi * j / seg, 2 * math.pi * (j + 1) / seg
            P = lambda b, yy: (cx + rr * math.sin(b), yy, cz + rr * math.cos(b))
            m.quad(P(b0, ya), P(b0, yb), P(b1, yb), P(b1, ya), mat, (math.sin((b0 + b1) / 2), 0, math.cos((b0 + b1) / 2)))
            m.poly([P(b0, yb), (cx, yb, cz), P(b1, yb)], mat, (0, 1, 0))
    ring(r, y0 + 3.5, y0 + h, "SivaBeyaz")
    ring(r + 0.55, y0 + h * 0.78, y0 + h * 0.78 + 0.35, "Tas")                         # şerefe
    for j in range(seg):
        b0, b1 = 2 * math.pi * j / seg, 2 * math.pi * (j + 1) / seg
        P = lambda b: (cx + (r + 0.05) * math.sin(b), y0 + h, cz + (r + 0.05) * math.cos(b))
        bm = (b0 + b1) / 2
        m.poly([P(b0), (cx, y0 + h + 3.2, cz), P(b1)], "Kursun", (math.sin(bm), 0.3, math.cos(bm)))
    m.box(cx - 0.03, y0 + h + 3.2, cz - 0.03, cx + 0.03, y0 + h + 3.9, cz + 0.03, "Demir")
    meshes.append(m)


def belltower(meshes, x0, y0, z0, w, h):
    """Levanten kilisesinin çan kulesi: kare gövde, çan katında açıklıklar, piramit külah."""
    m = Mesh("Can_Kulesi")
    x1, z1 = x0 + w, z0 + w
    m.box(x0, y0, z0, x1, y0 + h, z1, "SivaGri")
    m.box(x0 - 0.15, y0 + h - 3.2, z0 - 0.15, x1 + 0.15, y0 + h - 3.0, z1 + 0.15, "Tas")
    for (n, pts) in (((0, 0, -1), [(x0 + 0.7, z0 - 0.02), (x1 - 0.7, z0 - 0.02)]), ((0, 0, 1), [(x1 - 0.7, z1 + 0.02), (x0 + 0.7, z1 + 0.02)]),
                     ((-1, 0, 0), [(x0 - 0.02, z1 - 0.7), (x0 - 0.02, z0 + 0.7)]), ((1, 0, 0), [(x1 + 0.02, z0 + 0.7), (x1 + 0.02, z1 - 0.7)])):
        (ax, az), (bx, bz) = pts
        m.quad((ax, y0 + h - 2.7, az), (ax, y0 + h - 0.5, az), (bx, y0 + h - 0.5, bz), (bx, y0 + h - 2.7, bz), "Cam", n)
    m.box(x0 - 0.25, y0 + h, z0 - 0.25, x1 + 0.25, y0 + h + 0.25, z1 + 0.25, "Tas")
    c = ((x0 + x1) / 2, y0 + h + 4.2, (z0 + z1) / 2)
    e = 0.15
    for (a, b, n) in ((((x0 - e), (z0 - e)), ((x1 + e), (z0 - e)), (0, 0.5, -1)), (((x1 + e), (z0 - e)), ((x1 + e), (z1 + e)), (1, 0.5, 0)),
                      (((x1 + e), (z1 + e)), ((x0 - e), (z1 + e)), (0, 0.5, 1)), (((x0 - e), (z1 + e)), ((x0 - e), (z0 - e)), (-1, 0.5, 0))):
        m.poly([(a[0], y0 + h + 0.25, a[1]), c, (b[0], y0 + h + 0.25, b[1])], "Arduvaz", n)
    m.box(c[0] - 0.04, c[1], c[2] - 0.04, c[0] + 0.04, c[1] + 1.2, c[2] + 0.04, "Demir")
    meshes.append(m)


PROPS_MESH = Mesh("Ortam_Esyalari")          # araba, kuyu, odun, kümes, tente: tek ağ, çarpışmalı (siper)


CARTS = []


def cart(x, z, ang, rnd):
    """At arabası / el arabası: kasa, iki tekerlek, oklar; yükü çuval ya da sandık. Yukarıdan bakışta okunur, siper olur."""
    q = Mesh("_c"); y = H(x, z)
    CARTS.append((x, z, ang))
    big = rnd.random() < 0.6
    L, W = (2.6, 1.4) if big else (1.6, 0.9)
    q.box(-L / 2, y + 0.75, -W / 2, L / 2, y + 0.85, W / 2, "Tahta")
    for sz in (-W / 2, W / 2 - 0.06): q.box(-L / 2, y + 0.85, sz, L / 2, y + 1.15, sz + 0.06, "Ahsap")
    q.box(-L / 2, y + 0.85, -W / 2, -L / 2 + 0.06, y + 1.15, W / 2, "Ahsap")
    rw = 0.55 if big else 0.4
    for sz in (-W / 2 - 0.1, W / 2 + 0.02):                                              # tekerlekler (sekizgen disk)
        for j in range(8):
            b0, b1 = 2 * math.pi * j / 8, 2 * math.pi * (j + 1) / 8
            P = lambda b, zz: (math.cos(b) * rw, y + rw + math.sin(b) * rw, zz)
            q.poly([P(b0, sz), P(b1, sz), (0, y + rw, sz)], "Ahsap", (0, 0, -1)); q.poly([P(b1, sz + 0.08), P(b0, sz + 0.08), (0, y + rw, sz + 0.08)], "Ahsap", (0, 0, 1))
            q.quad(P(b0, sz), P(b0, sz + 0.08), P(b1, sz + 0.08), P(b1, sz), "Demir", (math.cos((b0 + b1) / 2), math.sin((b0 + b1) / 2), 0))
    for sz in (-W / 2 + 0.1, W / 2 - 0.16): q.box(L / 2, y + 0.7, sz, L / 2 + (1.9 if big else 0.9), y + 0.78, sz + 0.06, "Ahsap")   # oklar
    load = rnd.choice(["cuval", "sandik", "bos", "saman"])
    if load == "cuval":
        for i in range(3): q.box(-L / 2 + 0.2 + i * 0.75, y + 0.85, -W / 2 + 0.15, -L / 2 + 0.85 + i * 0.75, y + 1.25, W / 2 - 0.15, "Cuval")
    elif load == "sandik":
        q.box(-L / 2 + 0.2, y + 0.85, -W / 2 + 0.1, -L / 2 + 1.0, y + 1.5, W / 2 - 0.1, "Tahta"); q.box(-L / 2 + 1.1, y + 0.85, -W / 2 + 0.1, -L / 2 + 1.8, y + 1.35, W / 2 - 0.1, "Tahta")
    elif load == "saman":
        q.box(-L / 2 + 0.1, y + 0.85, -W / 2 + 0.05, L / 2 - 0.1, y + 1.6, W / 2 - 0.05, "Cuval")
    merge(PROPS_MESH, xform(q, x, z, ang))


def well(x, z):
    q = Mesh("_k"); y = H(x, z)
    for j in range(8):
        b0, b1 = 2 * math.pi * j / 8, 2 * math.pi * (j + 1) / 8
        P = lambda b, yy, r: (math.sin(b) * r, yy, math.cos(b) * r)
        bm = (b0 + b1) / 2
        q.quad(P(b0, y, 0.75), P(b0, y + 0.8, 0.75), P(b1, y + 0.8, 0.75), P(b1, y, 0.75), "Tas", (math.sin(bm), 0, math.cos(bm)))
        q.quad(P(b1, y + 0.8, 0.5), P(b1, y + 0.8, 0.75), P(b0, y + 0.8, 0.75), P(b0, y + 0.8, 0.5), "Tas", (0, 1, 0))
    q.poly([(math.sin(2 * math.pi * j / 8) * 0.5, y + 0.4, math.cos(2 * math.pi * j / 8) * 0.5) for j in range(8)], "Su", (0, 1, 0))
    for sx in (-0.8, 0.72): q.box(sx, y, -0.05, sx + 0.08, y + 1.9, 0.05, "Ahsap")
    q.box(-0.85, y + 1.6, -0.04, 0.85, y + 1.68, 0.04, "Ahsap")
    q.poly([(-1.0, y + 1.9, -0.6), (-1.0, y + 2.2, 0), (1.0, y + 2.2, 0), (1.0, y + 1.9, -0.6)], "Tahta", (0, 1, -0.5))
    q.poly([(1.0, y + 1.9, 0.6), (1.0, y + 2.2, 0), (-1.0, y + 2.2, 0), (-1.0, y + 1.9, 0.6)], "Tahta", (0, 1, 0.5))
    merge(PROPS_MESH, q)


def woodpile(x, z, ang, rnd):
    q = Mesh("_o"); y = H(x, z)
    for row in range(rnd.choice([2, 3, 4])):
        for i in range(6 - row):
            xx = -1.0 + i * 0.36 + row * 0.18
            q.box(xx, y + row * 0.3, -0.5, xx + 0.32, y + row * 0.3 + 0.3, 0.5, "Kabuk")
    merge(PROPS_MESH, xform(q, x, z, ang))


def coop(x, z, ang):
    q = Mesh("_km"); y = H(x, z)
    q.box(-0.9, y, -0.6, 0.9, y + 1.0, 0.6, "AhsapGriK")
    q.poly([(-1.05, y + 1.0, -0.75), (-1.05, y + 1.35, 0.75), (1.05, y + 1.35, 0.75), (1.05, y + 1.0, -0.75)], "Tahta", (0, 1, -0.25))
    merge(PROPS_MESH, xform(q, x, z, ang))


def laundry(p0, p1, rnd, mesh=None):
    """İki direk arası çamaşır ipi ve renkli çamaşırlar (yukarıdan renk lekesi olarak okunur)."""
    q = Mesh("_l")
    y0, y1 = H(*p0), H(*p1)
    L = math.hypot(p1[0] - p0[0], p1[1] - p0[1]); ang = math.atan2(p1[1] - p0[1], p1[0] - p0[0])
    yl = max(y0, y1) + 1.9
    for (u, yy) in ((0, y0), (L, y1)): q.box(u - 0.04, yy, -0.04, u + 0.04, yl + 0.05, 0.04, "Ahsap")
    q.box(0, yl - 0.01, -0.01, L, yl + 0.01, 0.01, "Demir")
    u = 0.3
    cloth = ["Tente", "Tente2", "Tente3", "Cuval", "SivaBeyaz", "AhsapMaviK", "SivaKrem"]
    while u < L - 0.6:
        cw = rnd.uniform(0.4, 1.0); ch = rnd.uniform(0.5, 1.1)
        mat = rnd.choice(cloth)
        q.poly([(u, yl - ch, 0), (u, yl, 0), (u + cw, yl, 0), (u + cw, yl - ch, 0)], mat, (0, 0, -1))
        q.poly([(u + cw, yl - ch, 0.01), (u + cw, yl, 0.01), (u, yl, 0.01), (u, yl - ch, 0.01)], mat, (0, 0, 1))
        u += cw + rnd.uniform(0.08, 0.4)
    merge(mesh or PROPS_MESH, xform(q, p0[0], p0[1], ang))


def awning(x, z, ang, w, d, mat):
    """Pazar tentesi: dört direk, eğimli kumaş örtü (yukarıdan renkli dikdörtgen)."""
    q = Mesh("_t"); y = H(x, z)
    for (u, v) in ((-w / 2, -d / 2), (w / 2, -d / 2), (-w / 2, d / 2), (w / 2, d / 2)):
        q.box(u - 0.04, y, v - 0.04, u + 0.04, y + (2.2 if v < 0 else 2.6), v + 0.04, "Ahsap")
    q.poly([(-w / 2 - 0.1, y + 2.2, -d / 2 - 0.2), (-w / 2 - 0.1, y + 2.6, d / 2 + 0.1), (w / 2 + 0.1, y + 2.6, d / 2 + 0.1), (w / 2 + 0.1, y + 2.2, -d / 2 - 0.2)], mat, (0, 1, -0.15))
    q.poly([(w / 2 + 0.1, y + 2.2, -d / 2 - 0.2), (w / 2 + 0.1, y + 2.6, d / 2 + 0.1), (-w / 2 - 0.1, y + 2.6, d / 2 + 0.1), (-w / 2 - 0.1, y + 2.2, -d / 2 - 0.2)], mat, (0, -1, 0.15))
    q.poly([(-w / 2 - 0.1, y + 1.95, -d / 2 - 0.22), (-w / 2 - 0.1, y + 2.2, -d / 2 - 0.2), (w / 2 + 0.1, y + 2.2, -d / 2 - 0.2), (w / 2 + 0.1, y + 1.95, -d / 2 - 0.22)], mat, (0, 0, -1))
    merge(PROPS_MESH, xform(q, x, z, ang))


def hazire(meshes, cx, cz, r):
    """Servili mezarlık: alçak taş duvar (kapı aralıklı), toprak zemin, mezar taşları."""
    m = Mesh("Hazire")
    seg = 14
    rnd = random.Random(9)
    for k in range(seg):
        if k == 3: continue                                     # kapı
        a0, a1 = 2 * math.pi * k / seg, 2 * math.pi * (k + 1) / seg
        p0 = (cx + math.cos(a0) * r, cz + math.sin(a0) * r); p1 = (cx + math.cos(a1) * r, cz + math.sin(a1) * r)
        y = H(*p0)
        dx, dz = p1[0] - p0[0], p1[1] - p0[1]; L = math.hypot(dx, dz); ang = math.atan2(dz, dx)
        b = Mesh("_d"); b.box(0, y - 0.3, -0.2, L, y + 0.85, 0.2, "TasDuvar"); b.box(-0.1, y + 0.85, -0.26, L + 0.1, y + 0.95, 0.26, "Tas")
        merge(m, xform(b, p0[0], p0[1], ang))
    pts = [(cx + math.cos(2 * math.pi * k / 24) * (r - 0.3), cz + math.sin(2 * math.pi * k / 24) * (r - 0.3)) for k in range(24)]
    for k in range(24):
        a, b = pts[k], pts[(k + 1) % 24]
        m.poly([(cx, H(cx, cz) + 0.11, cz), (a[0], H(*a) + 0.11, a[1]), (b[0], H(*b) + 0.11, b[1])], "Toprak", (0, 1, 0))
    for i in range(22):                                          # mezar taşları (şahideler)
        a = rnd.uniform(0, 2 * math.pi); d = rnd.uniform(1.5, r - 1.5)
        x, z = cx + math.cos(a) * d, cz + math.sin(a) * d; y = H(x, z)
        t = Mesh("_t"); hh = rnd.uniform(0.7, 1.3)
        t.box(-0.18, y, -0.07, 0.18, y + hh, 0.07, "Tas"); t.box(-0.22, y + hh, -0.1, 0.22, y + hh + 0.16, 0.1, "Tas")
        merge(m, xform(t, x, z, rnd.uniform(-0.4, 0.4) + 1.2))
    meshes.append(m)
    OCC.append(rect_poly(cx - r, cz - r, 0, 0, 0, 2 * r, 2 * r))


def surroundings(meshes):
    """Uzak çerçeve: arazi ızgarası ve sokak parselleri zaten şehrin devamını kurar; burada yalnızca kuzey sınır duvarı."""
    k = Mesh("Duzluk_Kuzey_Duvari")
    meshes.append(k)


def _occupied(x, z, pad=0.6):
    for P in OCC:
        cx = sum(p[0] for p in P) / len(P); cz = sum(p[1] for p in P) / len(P)
        Q = [(cx + (p[0] - cx) * (1 + pad / 6), cz + (p[1] - cz) * (1 + pad / 6)) for p in P]
        if _inside((x, z), Q): return True
    return False


def _on_street(x, z, pad=1.0):
    for name, (w, _, _, _) in STREETS.items():
        S = street_samples(name)
        for i in range(0, len(S) - 1):
            a = S[i]
            if abs(a[0] - x) > 12 or abs(a[1] - z) > 12: continue
            if _seg_dist((x, z), a, S[i + 1]) < w / 2 + pad: return True
    return False


def greenery(meshes):
    rnd = random.Random(7)
    m = Mesh("Agaclar", collide=False)
    # meydan: iki çınar (gölgesi saklanma yeri), çeşme açık kalır
    for (x, z) in (T(-35, 7), T(-19, -7)): tree(m, x, H(x, z), z, "cinar", rnd)
    # hazire servileri
    for k in range(11):
        a = 2 * math.pi * k / 11 + rnd.uniform(-0.2, 0.2); d = rnd.uniform(2.5, 7.5)
        hx, hz = T(-14, 49); x, z = hx + math.cos(a) * d * 0.85, hz + math.sin(a) * d * 0.85
        tree(m, x, H(x, z), z, "servi", rnd)
    # kule meydanı, karakol ve han avluları
    for (x, z) in (T(0, 45), T(24, 60)): tree(m, x, H(x, z), z, "cinar", rnd)
    for name, (lx, lz, kind) in (("Karakol", (12, 10, "incir")), ("Han", (10, 9, "incir")), ("Liman_Idaresi", (12, 7, "servi"))):
        if name in HEROES:
            ox, oz, a, y = HEROES[name]; x, z = L2W(ox, oz, a, lx, lz)
            tree(m, x, y, z, kind, rnd)
    # boş arsalar ve bahçeler: yarısında ağaç
    for (x, z) in GAPS:
        if rnd.random() < 0.6 and not _occupied(x, z) and not _on_street(x, z, 1.8):
            tree(m, x, H(x, z), z, rnd.choice(["incir", "cinar", "servi", "incir"]), rnd)
    for (x, z) in [T(*q) for q in [(-15, 31), (-18, 27), (-11, 34), (38, 13), (60, -15), (-62, 4)]]:
        if not _occupied(x, z) and not _on_street(x, z, 1.5):
            tree(m, x, H(x, z), z, rnd.choice(["incir", "cinar"]), rnd)
    meshes.append(m)


# ======================================================================================
#  Eşyalar (Poly Haven), ışıklar ve sivil hayat — yükseklik araziden (H)
# ======================================================================================
def props():
    rnd = random.Random(316)
    P = []; L = []
    RAW = [False]          # True: koordinat zaten dünyada (sokak, kahraman çerçevesi, bina önü); False: elle yazılmış, sıkıştırılır
    def put(a, x, z, rot=None, y=None, sc=1.0, dy=0.0):
        if not RAW[0]: x, z = T(x, z)
        yy = (H(x, z) + 0.06 if y is None else y) + dy
        P.append([a, round(x, 2), round(yy, 2), round(z, 2), round(rnd.uniform(0, 360) if rot is None else rot, 1), sc])
    def lput(hero_name, a, lx, lz, rot=0.0, dy=0.0, sc=1.0):
        ox, oz, ang, y = HEROES[hero_name]; x, z = L2W(ox, oz, ang, lx, lz)
        old = RAW[0]; RAW[0] = True
        put(a, x, z, rot - math.degrees(ang), y=y, sc=sc, dy=dy)
        RAW[0] = old
        return x, z, y
    def barrels(x, z, n, stack=True):
        pts = [(0, 0), (0.78, 0), (0.39, 0.68), (-0.39, 0.68), (1.17, 0.68), (-0.78, 0)]
        for i in range(min(n, len(pts))): put("wine_barrel_01", x + pts[i][0], z + pts[i][1])
        if stack and n >= 3: put("wine_barrel_01", x + 0.39, z + 0.23, dy=0.86)
    def sacks(x, z, n=5):
        for i in range(n):
            put("cement_bag", x + (i % 3) * 0.5, z + (i // 3) * 0.75, rnd.uniform(-10, 10) + 90, dy=0.18 * (i // 3 % 2))
    def crates(x, z, rot=0):
        put("wooden_crate_02", x, z, rot); put("wooden_crate_02", x + 0.6, z + 0.1, rot + 4)
        put("wooden_crate_02", x + 0.3, z + 0.05, rot - 3, dy=0.46); put("wooden_military_crate", x - 0.9, z + 0.9, rot + 90)
    def cargo(x, z, rot=0):
        kx, kz = (x - 1.1, z + 1.4) if RAW[0] else T(x - 1.1, z + 1.4)      # hamal küfesi: yığının önünde
        KUFE.append([round(kx, 2), round(H(kx, kz), 2), round(kz, 2)])
        crates(x, z, rot); put("wooden_crate_02", x + 0.3, z + 0.05, rot + 8, dy=0.92)
        barrels(x + 2.0, z - 0.4, 3); sacks(x - 2.6, z - 0.6, 4)
    def lamp_post(x, z, y=None):
        if not RAW[0]: x, z = T(x, z)
        old = RAW[0]; RAW[0] = True
        put("street_lamp_01", x, z, 0, y=y)
        RAW[0] = old
        L.append(["nokta", x, (H(x, z) if y is None else y) + 3.6, z, "ffb060", 1.0, 13])
    def wall_lantern(hero_name, lx, lz, h=2.5):
        x, z, y = lput(hero_name, "wooden_lantern_01", lx, lz, 180, dy=h)
        L.append(["nokta", x, y + h + 0.1, z, "ffa850", 0.55, 7])
    def sandbags(x0, z0, x1, z1):
        n = int(math.hypot(x1 - x0, z1 - z0) / 0.52); ang = math.degrees(math.atan2(x1 - x0, z1 - z0))
        for i in range(n):
            t = (i + 0.5) / n; x, z = x0 + (x1 - x0) * t, z0 + (z1 - z0) * t
            put("cement_bag", x, z, ang, sc=1.15); put("cement_bag", x, z, ang + 3, sc=1.15, dy=0.2)

    # --- rıhtım apronu: yük kümeleri ambar kapılarında ve iskele başlarında, arası açık
    cargo(-50, -41.5, 5); cargo(-22, -40.5, -8); cargo(26, -41, 3); cargo(54, -41.5, 92)
    for (x, z, n) in [(-55, -47.2, 4), (-12, -47.2, 3), (8, -45, 5), (30, -47, 3), (62, -45, 4)]: barrels(x, z, n)
    for (x, z) in [(-6, -39), (16, -38.5)]: sacks(x, z, 6)
    put("dutch_ship_medium", 6, -62, 92, y=SEA + 0.6)
    put("dutch_ship_medium", -95, -110, 70, y=SEA + 0.6, sc=0.9); put("dutch_ship_medium", 120, -140, 250, y=SEA + 0.6, sc=0.9)
    put("modular_wooden_pier", 30, -52.5, 0, y=-0.05)
    put("cannon_01", -68, -47.5, 180); put("cannon_01", 68, -47.5, 180)
    for (x, z) in [(-36, -48.6), (-2, -48.8), (22, -48.6), (52, -48.7)]: put("wooden_bucket_01", x, z); put("wicker_basket_01", x + 0.5, z + 0.2)
    put("wooden_ladder", -53.5, -49.2, 180, y=SEA + 0.4)
    for (x0, z0, z1) in [(-71, -48, -37), (71, -48, -37)]:             # gümrük çiti / barikat: diegetik sınır
        z = z0
        while z < z1:
            put("wooden_crate_01" if rnd.random() < 0.3 else "wine_barrel_01", x0, z); z += rnd.uniform(1.2, 2.4)
    # --- kontrol noktası: Yüksek Kaldırım'ın ağzı (kum torbası hattı, geçit dar)
    sandbags(-1.5, -24.5, 1.2, -24.5); put("wooden_military_crate", 4.5, -24.2, 15); put("old_military_crate", 4.5, -24.2, 20, dy=0.42)
    RAW[0] = True
    # --- sokak fenerleri: her 24 m'de bir, kenarlar dönüşümlü
    for name, (w, _, _, kind) in STREETS.items():
        if name.startswith("Pera") or name.endswith("Dis"): continue
        S = street_samples(name); acc = 12.0; side = 1
        for i in range(1, len(S)):
            acc += math.hypot(S[i][0] - S[i - 1][0], S[i][1] - S[i - 1][1])
            if acc < 24: continue
            tx, tz = tangent(S, i); nx, nz = -tz * side, tx * side
            x, z = S[i][0] + nx * (w / 2 + 0.45), S[i][1] + nz * (w / 2 + 0.45)
            if X0 < x < X1 and ZP0 < z < ZP1 and not _occupied(x, z, 0.3):
                lamp_post(x, z); acc = 0.0; side = -side
    # --- dükkân önleri: sepet, küp, fıçı
    for (cx, cz, fx, fz, a) in SHOPFRONTS:
        x, z = cx + fx * 0.8, cz + fz * 0.8
        put("wicker_basket_02", x, z); put("ceramic_vase_01", x + fz * 0.6, z - fx * 0.6)
        if rnd.random() < 0.5: barrels(x - fz * 1.6, z + fx * 1.6, rnd.choice([1, 2]), stack=False)
    RAW[0] = False
    # --- meydan: tezgâhlar batı kenarında, çeşme çevresinde banklar, saksılar
    for zz in (-5, 0, 5):
        put("WoodenTable_01", -39.5, zz, 90)
        for k in range(4): put(rnd.choice(["wicker_basket_01", "wicker_basket_02", "ceramic_vase_01", "brass_pot_01", "metal_jug"]), -39.5 + rnd.uniform(-0.2, 0.2), zz + rnd.uniform(-0.7, 0.7), dy=0.55)
        put("wooden_crate_01", -40.6, zz + 1.3, 90)
    for (x, z, r) in [(-28, -4.8, 0), (-28, 4.8, 180), (-32.8, 0, 90)]: put("painted_wooden_bench", x, z, r)
    for (x, z) in [(-38, -9), (-18, 9), (-38, 9)]: put("planter_pot_clay", x, z, sc=2.4); put("shrub_02", x, z, sc=0.35, dy=0.45)
    RAW[0] = True
    # --- kahvehane çardağı altında masalar
    for (lx, lz) in [(2.2, -2.6), (4.6, -1.6), (7.0, -2.8), (8.4, -1.2)]:
        x, z, y = lput("Kahvehane", "round_wooden_table_01", lx, lz, 0, sc=0.75)
        for k in range(3):
            a = math.radians(k * 120 + 10); put("wooden_stool_01", x + math.cos(a) * 0.95, z + math.sin(a) * 0.95, y=y)
        put("tea_set_01", x + 0.1, z, y=y + 0.76)
    wall_lantern("Kahvehane", 5, -0.1, 2.4)
    # --- karakol (yasak bölge): kapı, kum torbaları, avluda ateş ve sandıklar
    lput("Karakol", "large_castle_door", 12, -0.05, 0, sc=0.85)
    x, z, y = lput("Karakol", "stone_fire_pit", 12, 10); L.append(["ates", x, y + 0.6, z, "ff7a30", 1.4, 9])
    lput("Karakol", "painted_wooden_bench", 12, 12, 180)
    for (lx, lz) in [(7, 13), (7.6, 13.1), (16, 6), (16.8, 6.1)]: lput("Karakol", "wooden_military_crate", lx, lz, 90)
    for lx in (8.2, 15.8):
        for k in range(4): lput("Karakol", "cement_bag", lx - 0.8 + k * 0.52, -1.3, 0, sc=1.15)
    wall_lantern("Karakol", 9.5, -0.1); wall_lantern("Karakol", 14.5, -0.1)
    # --- Liman İdaresi: kapı, avluda askerî sandıklar ve sevk masası
    lput("Liman_Idaresi", "large_castle_door", 12, -0.05, 0, sc=0.75)
    for (lx, lz) in [(7.5, 4.5), (7.5, 5.3), (16, 4.5), (10, 9)]: lput("Liman_Idaresi", "wooden_military_crate", lx, lz, 0)
    x, z, y = lput("Liman_Idaresi", "WoodenTable_01", 12, 9.4); lput("Liman_Idaresi", "vintage_oil_lamp", 12.5, 9.4, dy=0.55)
    L.append(["nokta", x, y + 1.5, z, "ffb868", 0.8, 6])
    wall_lantern("Liman_Idaresi", 9.5, -0.1, 3.0); wall_lantern("Liman_Idaresi", 14.5, -0.1, 3.0)
    wall_lantern("Siginak_Evi", 5, -0.1, 2.3); wall_lantern("Han", 10, -0.1, 2.6)
    RAW[0] = False
    # --- kule meydanı
    for (x, z, r) in [(4, 52, 90), (12, 43.5, 0), (20, 46, 200)]: put("painted_wooden_bench", x, z, r)
    put("boulder_01", -2, 58, 30, sc=0.7); barrels(22, 54, 2, stack=False)
    RAW[0] = True
    # --- bahçe eşyası: boş arsalarda kova, sepet, çamaşır sepeti
    for (x, z) in GAPS[:40]:
        if X0 < x < X1 and ZP0 < z < ZP1 and rnd.random() < 0.35 and not _occupied(x, z) and not _on_street(x, z, 1.2):
            put(rnd.choice(["wooden_bucket_01", "wicker_basket_01", "planter_pot_clay"]), x + 1.5, z)
    # --- bitki örtüsü ve moloz: boş toprakta çalı, ısırgan, yabani ot, taş yığınları (yukarıdan doku kırar)
    rv = random.Random(91); n = 0
    while n < 170:
        x, z = rv.uniform(X0 - 30, X1 + 30), rv.uniform(-24, ZP1 + 30)
        if _occupied(x, z, 0.4) or _on_street(x, z, 0.9) or any(math.hypot(x - c[1], z - c[2]) < c[3] + 0.5 for c in PLAZAS): continue
        a = rv.choices(["shrub_02", "shrub_03", "shrub_04", "weed_plant_02", "nettle_plant", "boulder_01"], [3, 3, 2, 4, 3, 1])[0]
        put(a, x, z, sc=rv.uniform(0.25, 0.5) if a == "boulder_01" else rv.uniform(0.8, 1.5), dy=-0.02)
        if rv.random() < 0.5 and a != "boulder_01":               # kümelenme
            put(rv.choice(["weed_plant_02", "nettle_plant", "shrub_03"]), x + rv.uniform(-1.2, 1.2), z + rv.uniform(-1.2, 1.2), sc=rv.uniform(0.7, 1.2), dy=-0.02)
        n += 1
    # lağım kapakları (gizli yollar)
    RAW[0] = False
    for (x, z) in [(-22, -6), (31, -20), (40, 2)]: put("water_manhole_cover", x, z, 0, sc=1.4, dy=0.04)
    RAW[0] = True
    # kapı önleri: saksı, tabure, fıçı, sepet, süpürge yerine kova
    rf = random.Random(55)
    for (x, z, fx, fz) in FRONTS:
        if not (X0 - 30 < x < X1 + 30 and z < ZP1 + 30): continue
        for k in range(rf.choice([0, 1, 2, 2, 3])):
            side = rf.choice([-1, 1]); off = rf.uniform(1.0, 2.6)
            px, pz = x + fx * 0.45 + fz * side * off, z + fz * 0.45 - fx * side * off
            if _on_street(px, pz, -0.2): continue
            a = rf.choice(["planter_pot_clay", "planter_pot_clay", "wooden_stool_01", "wine_barrel_01", "wicker_basket_01", "wooden_bucket_01", "ceramic_vase_01"])
            put(a, px, pz, sc=2.0 if a == "planter_pot_clay" else 1.0)
            if a == "planter_pot_clay": put("shrub_02", px, pz, sc=0.32, dy=0.42)
    hide = []                                                    # [tür, x, y, z, sx, sy, sz, etiket]
    for x0 in range(-68, 70, 12):                               # rıhtım kenarı: suya iner (ceset de atılır)
        hide.append(["Water", x0 + 6.0, 0.5, Z_SEA - 0.6, 12.0, 1.0, 1.2, "Su kenarı"])
    for (x, z, ang) in CARTS:
        if X0 < x < X1 and ZP0 < z < ZP1: hide.append(["Concealment", round(x, 2), round(H(x, z) + 0.5, 2), round(z, 2), 2.6, 1.0, 2.6, "Araba arkası"])
    for pr in P:
        if pr[0] in ("shrub_02", "shrub_03", "shrub_04", "nettle_plant") and pr[5] >= 1.1 and X0 < pr[1] < X1 and ZP0 < pr[3] < ZP1:
            hide.append(["Concealment", pr[1], round(pr[2] + 0.5, 2), pr[3], 1.8, 1.0, 1.8, "Çalılık"])
    # kapı oyukları: gece, üstüne fener ışığı düşmüyorsa çömelen görünmez (feneri söndürmek gölge açar). 9. alan: yalnız karanlıkta
    for (x, z, k) in DOORS:
        if X0 < x < X1 and ZP0 < z < ZP1 and not _on_street(x, z, -0.6):
            hide.append(["Concealment", round(x, 2), round(H(x, z) + 0.5, 2), round(z, 2), 1.2, 1.0, 1.2, "Kapı oyuğu (gece)", True])
    hide += ROOF_HIDES
    # askerî sandık yığınları: ceset içine saklanır
    for pr in P:
        if pr[0] == "wooden_military_crate" and X0 < pr[1] < X1 and ZP0 < pr[3] < ZP1:
            hide.append(["Container", pr[1], round(pr[2] + 0.5, 2), pr[3], 1.6, 1.0, 1.6, "Askerî sandık"])
    ox, oz, a, y = HEROES["Siginak_Evi"]; ex, ez = L2W(ox, oz, a, 5, -1.4)
    lx, lz = L2W(*HEROES["Liman_Idaresi"][:3], 12, 9.4)
    sx_, sz_ = T(-54.5, -56.0)
    pts = {"baslangic": [round(sx_, 2), 0.0, sz_, 0.0], "cikis": [round(ex, 2), round(H(ex, ez), 2), round(ez, 2)],
           "sevk_defteri": [round(lx, 2), round(HEROES["Liman_Idaresi"][3] + 0.8, 2), round(lz, 2)],
           "nav_merkez": [0.0, 14.0, 0.0], "nav_boyut": [134.0, 47.0, 106.0]}   # teras damlar (31 m) dahil
    # --- Chapter 1 "Güneş Batmadan" görev verileri
    def hero_poly(name, margin):
        ox, oz, a, y = HEROES[name]; w, d = HERO_SIZE[name]
        return [[round(q[0], 2), round(q[1], 2)] for q in rect_poly(ox, oz, a, -margin, -margin, w + margin, d + margin)]
    def hero_pt(name, lx, lz, dy=0.0):
        ox, oz, a, y = HEROES[name]; x, z = L2W(ox, oz, a, lx, lz)
        return [round(x, 2), round(max(y, H(x, z)) + dy, 2), round(z, 2)]
    kx, kz = T(12, 52)
    zones = [{"ad": "Karakol", "cokgen": hero_poly("Karakol", 1.5)}, {"ad": "Liman İdaresi", "cokgen": hero_poly("Liman_Idaresi", 1.2)},
             {"ad": "Kule", "cokgen": [[round(kx + math.cos(2 * math.pi * k / 16) * 9.5, 2), round(kz + math.sin(2 * math.pi * k / 16) * 9.5, 2)] for k in range(16)]}]
    cx0, cz0 = T(-3.5, -26.0); cx1, cz1 = T(5.5, -22.5)
    zones.append({"ad": "Kontrol noktası", "cokgen": [[cx0, cz0], [cx1, cz0], [cx1, cz1], [cx0, cz1]]})
    kw, kd = HERO_SIZE["Karakol"]; mw, md = HERO_SIZE["Kahvehane"]
    def street_seg(name, lo, hi):
        S = street_samples(name); pts_ = [p for p in S if lo <= p[0] <= hi] if name in ("RihtimCaddesi", "KonturSokagi") else [p for p in S if ZP0 < p[1] < ZP1 and X0 < p[0] < X1]
        if len(pts_) < 2: return []
        return [[round(p[0], 2), round(H(*p) + 0.06, 2), round(p[1], 2)] for p in (pts_[0], pts_[len(pts_) // 2], pts_[-1])]
    mission = {
        "yasak_bolgeler": zones,
        "hasan": hero_pt("Karakol", kw / 2 + 1.5, kd / 2 + 1.0) + [30.0],
        "araba": hero_pt("Karakol", -2.4, kd / 2),
        "nuri": hero_pt("Karakol", -2.6, kd / 2 + 2.4) + [90.0],
        "kahvehane": hero_pt("Kahvehane", mw / 2, -2.4),
        "kule": [round(kx, 2), round(H(kx, kz), 2), round(kz, 2)],
        "yasak_devriyeleri": [r for r in (street_seg("RihtimCaddesi", -40, 40), street_seg("YuksekKaldirim", 0, 0), street_seg("KonturSokagi", -45, 45),
                                          street_seg("BatiYokusu", 0, 0), street_seg("DoguYokusu", 0, 0)) if r],
    }
    return {"props": P, "lights": L, "siviller": civilians(rnd), "muhafizlar": guards(), "saklanma": hide, "noktalar": pts, "gorev": mission}


def civilians(rnd):
    """[rol, x, y, z, bakış, etkinlik, grup] · etkinlik: otur, kahve, sohbet/dinle, bekle, satici, yuru, cift, balik."""
    C = []
    men = ["Erkek1", "Erkek2", "Erkek3", "Yasli"]
    RAW = [True]
    def add(role, x, z, yaw, act, grp=0, y=None):
        if not RAW[0]: x, z = T(x, z)
        C.append([role, round(x, 2), round(H(x, z) + 0.06 if y is None else y, 2), round(z, 2), round(yaw, 1), act, grp])
    def face(x, z, tx, tz): return math.degrees(math.atan2(tx - x, tz - z))
    ox, oz, a, y = HEROES["Kahvehane"]
    for gi, (lx, lz) in enumerate([(2.2, -2.6), (4.6, -1.6), (7.0, -2.8)]):
        tx, tz = L2W(ox, oz, a, lx, lz)
        for k in range(rnd.choice([2, 3])):
            ang = math.radians(k * 120 + 10); sx, sz = tx + math.cos(ang) * 0.95, tz + math.sin(ang) * 0.95
            add(rnd.choice(men), sx, sz, face(sx, sz, tx, tz), "kahve" if k == 0 else "otur", 10 + gi, y=y)
    RAW[0] = False
    add("Erkek2", -40.6, -5, 90, "satici"); add("Yasli", -40.6, 0, 90, "satici"); add("Kadin1", -38.2, 0.4, 270, "bekle")
    add("Yasli", -32.6, 0.4, 90, "otur"); add("Erkek1", -28, -4.6, 0, "otur")
    add("Kadin1", -24.4, 3.0, 300, "sohbet", 22); add("Kadin2", -25.2, 2.4, 60, "dinle", 22)
    add("Erkek1", -33, 9, 40, "sohbet", 21); add("Erkek3", -32.2, 9.8, 220, "dinle", 21)
    add("Erkek2", -40, -30, 90, "yuru"); add("Kadin1", 20, -32, 270, "yuru"); add("Erkek1", -2.5, 5, 10, "yuru")
    add("Erkek3", -12, -30.6, 90, "cift", 30); add("Kadin2", -12, -30.0, 90, "cift", 30)
    add("Yasli", 30, 22.6, 270, "cift", 31); add("Kadin1", 30, 23.2, 270, "cift", 31)
    add("Erkek1", -47.5, -39.5, 200, "sohbet", 40); add("Erkek2", -48.3, -40.3, 20, "dinle", 40)
    add("Erkek3", -55, -49.2, 180, "balik", y=0.0); add("Yasli", 14, -49.2, 180, "balik", y=0.0)
    add("Erkek2", 24.5, -38.5, 90, "bekle")
    add("Kadin2", 4.2, 51.6, 90, "otur", 50); add("Erkek1", 4.2, 52.4, 90, "otur", 50)
    add("Kadin1", 16, 56, 0, "cift", 51); add("Erkek2", 16.6, 56, 0, "cift", 51)
    RAW[0] = True
    # kapı önlerinde oturan, bekleyen, sohbet eden komşular
    roles = ["Erkek1", "Erkek2", "Erkek3", "Yasli", "Kadin1", "Kadin2", "Kadin3"]
    fr = [f for f in FRONTS if X0 < f[0] < X1 and ZP0 < f[1] < ZP1]
    rnd.shuffle(fr)
    g = 60
    for (x, z, fx, fz) in fr[:26]:
        px, pz = x + fx * 0.6, z + fz * 0.6
        act = rnd.choice(["otur", "otur", "bekle", "sohbet"])
        yaw = math.degrees(math.atan2(fx, fz))
        add(rnd.choice(roles), px, pz, yaw, act, g)
        if act == "sohbet":
            add(rnd.choice(roles), px + fx * 1.0 + fz * 0.3, pz + fz * 1.0 - fx * 0.3, yaw + 180, "dinle", g)
        g += 1
    for (x, z, fx, fz, a) in SHOPFRONTS:                     # dükkân sahipleri
        if X0 < x < X1 and ZP0 < z < ZP1:
            add(rnd.choice(["Erkek1", "Erkek2", "Yasli"]), x + fx * 0.9, z + fz * 0.9, math.degrees(math.atan2(fx, fz)), "satici")
    # sokaklarda yürüyenler ve el ele çiftler
    k = 0
    for name, (w, _, _, kind) in STREETS.items():
        if name.startswith("Pera") or name.endswith("Dis"): continue
        S = street_samples(name)
        for i in range(rnd.randint(5, 25), len(S) - 2, rnd.randint(18, 30)):
            x, z = S[i]
            if not (X0 < x < X1 and ZP0 < z < ZP1): continue
            tx, tz = tangent(S, i); fwd = rnd.choice([1, -1]); yaw = math.degrees(math.atan2(tx * fwd, tz * fwd))
            off = rnd.uniform(-w / 4, w / 4); nx, nz = -tz, tx
            x, z = x + nx * off, z + nz * off
            if rnd.random() < 0.25:
                add(rnd.choice(["Erkek1", "Erkek3", "Yasli"]), x, z, yaw, "cift", 300 + k); add(rnd.choice(["Kadin1", "Kadin2"]), x + nx * 0.6, z + nz * 0.6, yaw, "cift", 300 + k)
            else:
                add(rnd.choice(roles), x, z, yaw, "yuru")
            k += 1
    for c in C:                                                # yürüyenlere yol (Unity'de gidip gelirler)
        c.append(street_path(c[1], c[3]) if c[5] in ("yuru", "cift") else [])
    for c in C:                                                # akşam ezanında dönecekleri ev kapısı (en yakın bina önü)
        best = min(FRONTS + [(f[0], f[1], f[2], f[3]) for f in SHOPFRONTS], key=lambda f: (f[0] - c[1]) ** 2 + (f[1] - c[3]) ** 2, default=None)
        c.append([round(best[0], 2), round(H(best[0], best[1]) + 0.06, 2), round(best[1], 2)] if best else [c[1], c[2], c[3]])
    return C


def street_path(x, z, half=22, step=2):
    """(x, z)'ye en yakın sokağın örneklerinden yürüme yolu: [[x, y, z], ...] (oynanabilir alanda kırpılır)."""
    best = None
    for name, (w, _, _, kind) in STREETS.items():
        if name.startswith("Pera") or name.endswith("Dis"): continue
        S = street_samples(name)
        for i in range(len(S)):
            d = math.hypot(S[i][0] - x, S[i][1] - z)
            if best is None or d < best[0]: best = (d, name, i)
    if best is None or best[0] > 12: return []
    S = street_samples(best[1]); i = best[2]
    pts = [S[k] for k in range(max(0, i - half), min(len(S), i + half), step)]
    pts = [p for p in pts if X0 + 2 < p[0] < X1 - 2 and ZP0 < p[1] < ZP1]
    return [[round(p[0], 2), round(H(*p) + 0.08, 2), round(p[1], 2)] for p in pts]


def guards():
    """İşgal kuvvetleri muhafızları: [rol, x, y, z, bakış, durum (nobet/devriye)] — yasak bölgelerin kapıları ve rıhtım."""
    G = []
    def route_for(x, y, z, yaw, durum):
        """Nöbet: yerinde iki bakış. Devriye: en yakın sokak boyunca gidip gelir (yoksa baktığı yöne 8 m)."""
        if durum == "nobet":
            return [[round(x, 2), round(y, 2), round(z, 2), 6.0, round(yaw, 1)], [round(x, 2), round(y, 2), round(z, 2), 5.0, round(yaw + 35, 1)]]
        path = street_path(x, z, half=9, step=9) if durum == "devriye" else []
        if len(path) >= 2:
            a, b = path[0], path[-1]
            return [[a[0], a[1], a[2], 3.0, round(math.degrees(math.atan2(b[0] - a[0], b[2] - a[2])), 1)],
                    [b[0], b[1], b[2], 3.0, round(math.degrees(math.atan2(a[0] - b[0], a[2] - b[2])), 1)]]
        dx, dz = math.sin(math.radians(yaw)) * 8, math.cos(math.radians(yaw)) * 8
        return [[round(x, 2), round(y, 2), round(z, 2), 3.0, round(yaw, 1)], [round(x + dx, 2), round(y, 2), round(z + dz, 2), 3.0, round(yaw + 180, 1)]]
    def lg(hero_name, lx, lz, yaw_local, durum="nobet", rol="Muhafiz1"):
        ox, oz, a, y = HEROES[hero_name]; x, z = L2W(ox, oz, a, lx, lz)
        yaw = yaw_local - math.degrees(a)
        G.append([rol, round(x, 2), round(y + 0.02, 2), round(z, 2), round(yaw, 1), durum, route_for(x, y + 0.02, z, yaw, durum if durum == "nobet" else "avlu")])
    def wg(x, z, yaw, durum="devriye", rol="Muhafiz2"):
        x, z = T(x, z)
        y = H(x, z) + 0.06
        G.append([rol, round(x, 2), round(y, 2), round(z, 2), round(yaw, 1), durum, route_for(x, y, z, yaw, durum)])
    lg("Karakol", 10.2, -1.6, 180); lg("Karakol", 13.8, -1.6, 180, rol="Muhafiz2")
    lg("Karakol", 9, 9, 90, "devriye"); lg("Karakol", 16, 12, 270, "nobet", "Muhafiz2")
    lg("Liman_Idaresi", 10.4, -1.4, 180); lg("Liman_Idaresi", 13.6, -1.4, 180, rol="Muhafiz2"); lg("Liman_Idaresi", 12, 6, 0, "devriye")
    wg(-1.0, -23.2, 180, "nobet", "Muhafiz1"); wg(2.6, -23.4, 200, "nobet", "Muhafiz2")              # kontrol noktası
    wg(-30, -45, 90); wg(36, -46, 270, "devriye", "Muhafiz1")                                         # rıhtım devriyesi
    wg(6, 49.5, 160, "nobet", "Muhafiz1"); wg(18, 46, 200, "devriye", "Muhafiz2")                     # kule düzlüğü
    wg(-24, -10, 30, "devriye", "Muhafiz1")                                                           # meydan
    # çatı nöbetçisi: Liman İdaresi'nin ön damında, sırayla sokağa ve avluya bakar (çatı yolunu kullanan önce onu halletmeli)
    for (x, y, z, yaw) in ROOF_POSTS:
        G.append(["Muhafiz2", x, y, z, yaw, "cati", [[x, y, z, 7.0, yaw], [x, y, z, 5.0, round((yaw + 150) % 360, 1)], [x, y, z, 5.0, round((yaw + 210) % 360, 1)]]])
    return G


def tower(meshes, cx, cz, r, y0):
    """Galata Kulesi, 1920: külahsız. Taş gövde, konsollu seyir galerisi, üstte iki küçük çokgen ahşap kat ve gözcü direği."""
    m = Mesh("Galata_Kulesi")
    seg = 24
    H = 30.0
    def ring(rr, ya, yb, mat, seg_=seg, cap=False):
        for i in range(seg_):
            a0, a1 = 2 * math.pi * i / seg_, 2 * math.pi * (i + 1) / seg_
            p = lambda a, y: (cx + math.sin(a) * rr, y, cz + math.cos(a) * rr)
            n = (math.sin((a0 + a1) / 2), 0, math.cos((a0 + a1) / 2))
            m.quad(p(a0, ya), p(a0, yb), p(a1, yb), p(a1, ya), mat, n)
            if cap: m.poly([p(a0, yb), (cx, yb, cz), p(a1, yb)], mat, (0, 1, 0))
    ring(r * 1.06, y0, y0 + 4.0, "TasDuvar")                    # kaide (biraz geniş)
    ring(r, y0 + 4.0, y0 + H, "TasDuvar")
    # pencere sıraları: oyuk görünümlü koyu dikdörtgenler, üstte ışıklı
    for i in range(0, seg, 3):
        am = 2 * math.pi * (i + 0.5) / seg
        n = (math.sin(am), 0, math.cos(am))
        for yy, lit in ((y0 + 7, False), (y0 + 13, False), (y0 + 19, False), (y0 + H - 4.6, True)):
            q = lambda da, y: (cx + math.sin(am + da) * (r + 0.04), y, cz + math.cos(am + da) * (r + 0.04))
            m.quad(q(-0.07, yy), q(-0.07, yy + (2.4 if lit else 1.5)), q(0.07, yy + (2.4 if lit else 1.5)), q(0.07, yy), "CamIsik" if lit else "Cam", n)
    # konsollu galeri: dışa taşan taş bilezik + demir korkuluk
    ring(r + 0.9, y0 + H - 0.4, y0 + H, "Tas", cap=True)
    for i in range(seg):
        a = 2 * math.pi * i / seg
        bx, bz = cx + math.sin(a) * (r + 0.55), cz + math.cos(a) * (r + 0.55)
        m.box(bx - 0.18, y0 + H - 1.6, bz - 0.18, bx + 0.18, y0 + H - 0.4, bz + 0.18, "Tas")       # konsollar
        px, pz = cx + math.sin(a) * (r + 0.85), cz + math.cos(a) * (r + 0.85)
        m.box(px - 0.03, y0 + H, pz - 0.03, px + 0.03, y0 + H + 1.0, pz + 0.03, "Demir")
    ring(r + 0.85, y0 + H + 0.95, y0 + H + 1.02, "Demir")
    # iki küçük çokgen ahşap kat (yangın gözcüsü) ve basık çatıları
    ring(r * 0.72, y0 + H, y0 + H + 3.0, "AhsapGri", seg_=12)
    ring(r * 0.78, y0 + H + 3.0, y0 + H + 3.25, "Kursun", seg_=12, cap=True)
    ring(r * 0.45, y0 + H + 3.25, y0 + H + 5.6, "AhsapGri", seg_=10)
    ring(r * 0.52, y0 + H + 5.6, y0 + H + 5.85, "Kursun", seg_=10, cap=True)
    for i in range(12):                                          # ahşap katın pencereleri
        am = 2 * math.pi * (i + 0.5) / 12
        q = lambda da, y: (cx + math.sin(am + da) * (r * 0.72 + 0.03), y, cz + math.cos(am + da) * (r * 0.72 + 0.03))
        m.quad(q(-0.09, y0 + H + 1.0), q(-0.09, y0 + H + 2.4), q(0.09, y0 + H + 2.4), q(0.09, y0 + H + 1.0), "CamIsik", (math.sin(am), 0, math.cos(am)))
    m.box(cx - 0.09, y0 + H + 5.85, cz - 0.09, cx + 0.09, y0 + H + 14.0, cz + 0.09, "Demir")      # gözcü direği
    m.box(cx - 0.5, y0 + H + 12.6, cz - 0.04, cx + 0.5, y0 + H + 12.7, cz + 0.04, "Demir")        # işaret sepeti kolu
    meshes.append(m)


def fountain(meshes, cx, y0, cz):
    """Meydan çeşmesi: sekizgen havuz, ortada taş gövde ve küçük kurşun kubbe."""
    m = Mesh("Cesme")
    seg = 8
    for i in range(seg):
        a0, a1 = 2 * math.pi * i / seg + math.pi / 8, 2 * math.pi * (i + 1) / seg + math.pi / 8
        P = lambda a, y, rr: (cx + math.sin(a) * rr, y, cz + math.cos(a) * rr)
        n = (math.sin((a0 + a1) / 2), 0, math.cos((a0 + a1) / 2))
        m.quad(P(a0, y0, 2.6), P(a0, y0 + 0.65, 2.6), P(a1, y0 + 0.65, 2.6), P(a1, y0, 2.6), "Tas", n)
        m.quad(P(a1, y0 + 0.65, 2.25), P(a1, y0 + 0.65, 2.6), P(a0, y0 + 0.65, 2.6), P(a0, y0 + 0.65, 2.25), "Tas", (0, 1, 0))
        m.quad(P(a0, y0 + 0.2, 2.25), P(a0, y0 + 0.65, 2.25), P(a1, y0 + 0.65, 2.25), P(a1, y0 + 0.2, 2.25), "Tas", mul(n, -1))
    m.poly([(cx + math.sin(2 * math.pi * i / seg + math.pi / 8) * 2.25, y0 + 0.45, cz + math.cos(2 * math.pi * i / seg + math.pi / 8) * 2.25) for i in range(seg)], "Su", (0, 1, 0))
    m.box(cx - 0.8, y0, cz - 0.8, cx + 0.8, y0 + 2.6, cz + 0.8, "Tas")
    m.box(cx - 1.0, y0 + 2.6, cz - 1.0, cx + 1.0, y0 + 2.85, cz + 1.0, "Tas")
    for i in range(12):
        a0, a1 = 2 * math.pi * i / 12, 2 * math.pi * (i + 1) / 12
        for j in range(3):
            b0, b1 = (math.pi / 2) * j / 3, (math.pi / 2) * (j + 1) / 3
            P = lambda a, b: (cx + 0.85 * math.cos(b) * math.sin(a), y0 + 2.85 + 0.85 * math.sin(b), cz + 0.85 * math.cos(b) * math.cos(a))
            nn = norm((math.cos((b0 + b1) / 2) * math.sin((a0 + a1) / 2), math.sin((b0 + b1) / 2), math.cos((b0 + b1) / 2) * math.cos((a0 + a1) / 2)))
            m.poly([P(a0, b0), P(a0, b1), P(a1, b1), P(a1, b0)], "Kursun", nn)
    for (dx, dz) in ((0, -0.82), (0, 0.82), (-0.82, 0), (0.82, 0)):                # musluklar
        m.box(cx + dx - 0.05, y0 + 1.1, cz + dz - 0.05, cx + dx + 0.05, y0 + 1.2, cz + dz + 0.05, "Demir")
    meshes.append(m)


def pergola(meshes, x0, y0, z0, x1, z1):
    """Kahvehane çardağı: ahşap direkler, kirişler, üstte asma (yaprak kümesi kartları)."""
    m = Mesh("Kahvehane_Cardak", collide=False)
    h = 2.7
    z = z0
    while z <= z1 + 0.01:
        for x in (x0, x1 - 0.2):
            m.box(x, y0, z, x + 0.16, y0 + h, z + 0.16, "Ahsap")
        z += 2.5
    for x in (x0, x1 - 0.2):
        m.box(x - 0.05, y0 + h, z0, x + 0.21, y0 + h + 0.18, z1 + 0.16, "Ahsap")
    z = z0
    while z <= z1:
        m.box(x0 - 0.3, y0 + h + 0.18, z, x1 + 0.1, y0 + h + 0.28, z + 0.1, "Ahsap"); z += 0.9
    rnd = random.Random(33)
    for i in range(26):
        cx = rnd.uniform(x0, x1); cz = rnd.uniform(z0, z1); s = rnd.uniform(1.6, 2.4)
        tilt = rnd.uniform(-0.25, 0.25)
        m.card([(cx - s / 2, y0 + h + 0.3 + tilt, cz - s / 2), (cx - s / 2, y0 + h + 0.3 - tilt, cz + s / 2),
                (cx + s / 2, y0 + h + 0.3 - tilt, cz + s / 2), (cx + s / 2, y0 + h + 0.3 + tilt, cz - s / 2)], rnd.choice(["Yaprak", "Yaprak2"]), (0, 1, 0))
    for i in range(10):                                         # direklerden sarkan asma
        x = rnd.choice([x0, x1 - 0.2]) + 0.08; cz = rnd.uniform(z0, z1); s = rnd.uniform(1.0, 1.6)
        m.card([(x, y0 + h - s, cz - s / 2), (x, y0 + h, cz - s / 2), (x, y0 + h, cz + s / 2), (x, y0 + h - s, cz + s / 2)], "Yaprak2", (1, 0, 0))
    meshes.append(m)


# ======================================================================================
#  Yaşayan şehir: dönem araçları (yerel koordinatta; +x ileri). Unity'de "Arac" bileşeni yolları boyunca sürer.
# ======================================================================================
def _cyl(m, cx, cy, cz, r, w, mat, seg=10, axis="z"):
    """Tekerlek gibi kısa silindir (eksen z: yan yüzler ±z)."""
    for j in range(seg):
        a0, a1 = 2 * math.pi * j / seg, 2 * math.pi * (j + 1) / seg
        P = lambda a, zz: (cx + math.cos(a) * r, cy + math.sin(a) * r, zz)
        m.poly([P(a0, cz - w / 2), P(a1, cz - w / 2), (cx, cy, cz - w / 2)], mat, (0, 0, -1))
        m.poly([P(a1, cz + w / 2), P(a0, cz + w / 2), (cx, cy, cz + w / 2)], mat, (0, 0, 1))
        m.quad(P(a0, cz - w / 2), P(a0, cz + w / 2), P(a1, cz + w / 2), P(a1, cz - w / 2), mat, (math.cos((a0 + a1) / 2), math.sin((a0 + a1) / 2), 0))


def tram_mesh():
    """Karaköy elektrikli tramvayı (1914): kırmızı-krem gövde, açık sahanlıklar, pencere sırası, tavan ve troley oku."""
    m = Mesh("Arac_Tramvay", collide=False)
    L, W = 8.6, 2.2
    m.box(-L / 2, 0.55, -W / 2, L / 2, 0.75, W / 2, "Demir")                                   # şasi
    for x in (-2.6, 2.6):
        for z in (-W / 2 + 0.05, W / 2 - 0.15): _cyl(m, x, 0.42, z + 0.05, 0.38, 0.1, "Demir")
    m.box(-L / 2 + 1.2, 0.75, -W / 2, L / 2 - 1.2, 1.55, W / 2, "TramKirmizi")                  # alt gövde
    m.box(-L / 2 + 1.2, 1.55, -W / 2, L / 2 - 1.2, 2.55, W / 2, "TramKrem")                     # pencere kuşağı
    for i in range(6):                                                                          # pencereler (iki yan)
        x0 = -L / 2 + 1.45 + i * 1.0
        for sz, n in ((-W / 2 - 0.01, (0, 0, -1)), (W / 2 + 0.01, (0, 0, 1))):
            pts = [(x0, 1.7, sz), (x0, 2.4, sz), (x0 + 0.75, 2.4, sz), (x0 + 0.75, 1.7, sz)]
            m.poly(pts if n[2] < 0 else pts[::-1], "Cam", n)
    m.box(-L / 2 + 1.2, 2.55, -W / 2 - 0.05, L / 2 - 1.2, 2.7, W / 2 + 0.05, "TramKirmizi")
    m.box(-L / 2, 2.7, -W / 2 - 0.1, L / 2, 2.82, W / 2 + 0.1, "Kursun")                         # tavan
    m.box(-L / 2 + 1.0, 2.82, -0.6, L / 2 - 1.0, 3.05, 0.6, "Kursun")                            # tavan feneri
    for x in (-L / 2, L / 2 - 1.2):                                                             # açık sahanlıklar
        m.box(x, 0.75, -W / 2, x + 1.2, 0.85, W / 2, "Tahta")
        for z in (-W / 2, W / 2 - 0.06): m.box(x + (0 if x < 0 else 1.14), 0.85, z, x + (0.06 if x < 0 else 1.2), 2.7, z + 0.06, "Demir")
        m.box(x + (0 if x < 0 else 1.14), 0.85, -W / 2, x + (0.06 if x < 0 else 1.2), 1.8, W / 2, "TramKirmizi")
    m.box(-0.06, 3.05, -0.06, 0.06, 3.25, 0.06, "Demir")                                        # troley oku
    q = Mesh("_o"); q.box(0, -0.03, -0.03, 4.2, 0.03, 0.03, "Demir"); merge(m, xform(q, 0.0, 0.0, 0.0))
    for v in range(len(m.v) - len(q.v), len(m.v)):                                              # ok eğik yukarı
        x, y, z = m.v[v]; m.v[v] = (x * 0.9 - 0.5, 3.25 + x * 0.42, z)
    return m


def horse(m, x0, y0):
    """Basit ama oranlı at (yukarıdan okunur): gövde, boyun, baş, dört bacak, kuyruk. Yerel +x ileri."""
    seg = 8
    def ell(cx, cy, cz, rx, ry, rz, mat):
        for i in range(4):
            a0, a1 = math.pi * i / 4 - math.pi / 2, math.pi * (i + 1) / 4 - math.pi / 2
            for j in range(seg):
                b0, b1 = 2 * math.pi * j / seg, 2 * math.pi * (j + 1) / seg
                P = lambda a, b: (cx + rx * math.cos(a) * math.cos(b), cy + ry * math.sin(a), cz + rz * math.cos(a) * math.sin(b))
                am, bm = (a0 + a1) / 2, (b0 + b1) / 2
                m.poly([P(a0, b0), P(a1, b0), P(a1, b1), P(a0, b1)], mat, (math.cos(am) * math.cos(bm) / rx, math.sin(am) / ry, math.cos(am) * math.sin(bm) / rz))
    ell(x0, y0 + 1.25, 0, 0.95, 0.38, 0.32, "AtKil")                       # gövde
    q = Mesh("_n"); ell2 = None
    for (dx, dz) in ((0.62, -0.17), (0.62, 0.17), (-0.62, -0.17), (-0.62, 0.17)):   # bacaklar
        m.box(x0 + dx - 0.07, y0, dz - 0.07, x0 + dx + 0.07, y0 + 1.05, dz + 0.07, "AtKil")
        m.box(x0 + dx - 0.08, y0, dz - 0.08, x0 + dx + 0.08, y0 + 0.12, dz + 0.08, "Demir")
    # boyun ve baş
    for k in range(5):
        t = k / 4.0
        cx, cy = x0 + 0.85 + t * 0.45, y0 + 1.4 + t * 0.55
        m.box(cx - 0.14, cy - 0.16, -0.12, cx + 0.14, cy + 0.16, 0.12, "AtKil")
    m.box(x0 + 1.25, y0 + 1.85, -0.11, x0 + 1.75, y0 + 2.08, 0.11, "AtKil")          # baş
    m.box(x0 + 1.35, y0 + 2.08, -0.06, x0 + 1.45, y0 + 2.2, 0.06, "AtKil")           # kulak
    m.box(x0 + 0.95, y0 + 1.75, -0.04, x0 + 1.35, y0 + 2.05, 0.04, "AtYele")         # yele
    m.box(x0 - 1.05, y0 + 0.75, -0.05, x0 - 0.9, y0 + 1.35, 0.05, "AtYele")          # kuyruk


def carriage_mesh(name):
    """Fayton: dört tekerlekli, körüklü, sürücü koltuğu; önünde at, oklar."""
    m = Mesh(name, collide=False)
    m.box(-1.2, 0.75, -0.7, 1.0, 0.9, 0.7, "Ahsap")                     # taban
    m.box(-1.2, 0.9, -0.7, 0.3, 1.45, 0.7, "TramKirmizi")               # yolcu kasası (koyu bordo)
    m.box(-1.15, 1.45, -0.62, -0.2, 1.62, 0.62, "Deri")                 # koltuk
    for i in range(5):                                                  # körük (yarım daire, yukarıdan okunur)
        a0, a1 = math.pi * i / 5, math.pi * (i + 1) / 5
        P = lambda a, z: (-1.25 + 0.7 * (1 - math.cos(a)) * 0.5, 1.45 + 0.75 * math.sin(a), z)
        m.quad(P(a0, -0.72), P(a1, -0.72), P(a1, 0.72), P(a0, 0.72), "Deri", (-math.cos((a0 + a1) / 2), math.sin((a0 + a1) / 2), 0))
    m.box(0.35, 0.9, -0.55, 0.95, 1.7, 0.55, "Ahsap")                   # sürücü koltuğu
    for (x, r) in ((-0.85, 0.55), (0.75, 0.42)):
        for z in (-0.78, 0.72): _cyl(m, x, r, z + 0.03, r, 0.06, "Ahsap", seg=12)
    for z in (-0.4, 0.4): m.box(1.0, 0.85, z - 0.03, 2.6, 0.9, z + 0.03, "Ahsap")   # oklar
    horse(m, 2.2, 0.0)
    return m


def rowboat_mesh(name):
    """Kayık: sivri baş ve kıç, oturak tahtaları, iki kürek."""
    m = Mesh(name, collide=False)
    L, W, H = 4.8, 1.3, 0.55
    prof = [(-L / 2, 0.0), (-L / 2 + 0.6, 0.75), (0, 1.0), (L / 2 - 0.7, 0.75), (L / 2, 0.0)]
    for i in range(len(prof) - 1):
        (xa, wa), (xb, wb) = prof[i], prof[i + 1]
        for sd in (-1, 1):
            a0, a1 = (xa, H, sd * W / 2 * wa), (xb, H, sd * W / 2 * wb)
            b0, b1 = (xa, 0.0, sd * W / 2 * wa * 0.5), (xb, 0.0, sd * W / 2 * wb * 0.5)
            m.poly([b0, a0, a1, b1] if sd > 0 else [b1, a1, a0, b0], "KayikBoya", (0, 0.2, sd))
        m.poly([(xa, 0.0, -W / 4 * wa), (xa, 0.0, W / 4 * wa), (xb, 0.0, W / 4 * wb), (xb, 0.0, -W / 4 * wb)], "Tahta", (0, 1, 0))
        m.poly([(xa, 0.02, -W / 4 * wa), (xb, 0.02, -W / 4 * wb), (xb, 0.02, W / 4 * wb), (xa, 0.02, W / 4 * wa)], "Tahta", (0, -1, 0))
    for x in (-1.0, 0.4): m.box(x, 0.35, -W / 2 * 0.9, x + 0.25, 0.4, W / 2 * 0.9, "Tahta")
    for sd in (-1, 1): m.box(-0.2, 0.42, sd * 0.55, 0.0, 0.46, sd * 2.0, "Ahsap")
    m.box(-L / 2 - 0.05, H - 0.05, -0.04, L / 2 + 0.05, H + 0.03, 0.04, "Ahsap")
    return m


def ferry_mesh():
    """Vapur (Şirket-i Hayriye tipi): siyah gövde, beyaz üst yapı, tek uzun baca, iki yan çark kutusu."""
    m = Mesh("Arac_Vapur", collide=False)
    L, W = 42.0, 7.5
    prof = [(-L / 2, 0.55), (-L / 2 + 6, 1.0), (L / 2 - 8, 1.0), (L / 2, 0.15)]
    for i in range(len(prof) - 1):
        (xa, wa), (xb, wb) = prof[i], prof[i + 1]
        for sd in (-1, 1):
            p = [(xa, -1.2, sd * W / 2 * wa * 0.8), (xa, 2.2, sd * W / 2 * wa), (xb, 2.2, sd * W / 2 * wb), (xb, -1.2, sd * W / 2 * wb * 0.8)]
            m.poly(p if sd > 0 else p[::-1], "VapurSiyah", (0, 0, sd))
        m.poly([(xa, 2.2, -W / 2 * wa), (xa, 2.2, W / 2 * wa), (xb, 2.2, W / 2 * wb), (xb, 2.2, -W / 2 * wb)], "Tahta", (0, 1, 0))
    m.box(-13, 2.2, -2.6, 12, 4.8, 2.6, "VapurBeyaz")                     # salonlar
    for i in range(14):
        x0 = -12.3 + i * 1.75
        for sd in (-1, 1):
            pts = [(x0, 3.0, sd * 2.61), (x0, 4.1, sd * 2.61), (x0 + 1.1, 4.1, sd * 2.61), (x0 + 1.1, 3.0, sd * 2.61)]
            m.poly(pts if sd > 0 else pts[::-1], "CamIsik", (0, 0, sd))
    m.box(-14, 4.8, -3.4, 13, 5.0, 3.4, "Tahta")                           # üst güverte
    m.box(5, 5.0, -1.6, 9, 6.6, 1.6, "VapurBeyaz")                         # kaptan köşkü
    for sd in (-1, 1): m.box(-3, 1.4, sd * (W / 2 - 0.2), 3, 4.4, sd * (W / 2 + 1.4), "VapurSiyah")   # çark kutuları
    seg = 12
    for j in range(seg):                                                    # baca
        a0, a1 = 2 * math.pi * j / seg, 2 * math.pi * (j + 1) / seg
        P = lambda a, y, r=0.9: (-1 + math.cos(a) * r, y, math.sin(a) * r)
        n = (math.cos((a0 + a1) / 2), 0, math.sin((a0 + a1) / 2))
        m.quad(P(a0, 5.0), P(a0, 11.5), P(a1, 11.5), P(a1, 5.0), "VapurSiyah", n)
        m.quad(P(a0, 9.6), P(a0, 10.4, 0.93), P(a1, 10.4, 0.93), P(a1, 9.6), "TramKrem", n)
    m.box(14, 5.0, -0.08, 14.15, 12.0, 0.08, "Ahsap")                       # direk
    return m


def vehicles(meshes):
    """Araç ağları (yerel) + yolları. Yol noktaları dünyada; Unity'de Arac bileşeni sürer, önizleme başlangıç konumunda çizer."""
    V = []
    def add(mesh, path, speed, mode, t0, bob=0.0):
        meshes.append(mesh)
        V.append({"ag": mesh.name, "yol": [[round(p[0], 2), round(p[1], 2), round(p[2], 2)] for p in path], "hiz": speed, "kip": mode, "t0": t0, "salinim": bob})
    S = street_samples("RihtimCaddesi")
    tram = [(p[0], H(*p) + 0.09, p[1]) for p in S[::2] if X0 - 25 < p[0] < X1 + 25]
    add(tram_mesh(), tram, 3.2, "gidipgel", 0.35)
    def lane(name, off, step=2, lo=X0 - 6, hi=X1 + 6):
        S = street_samples(name); out = []
        for i in range(0, len(S), step):
            tx, tz = tangent(S, i); nx, nz = -tz, tx
            x, z = S[i][0] + nx * off, S[i][1] + nz * off
            if lo < x < hi and ZP0 < z < ZP1 + 4: out.append((x, H(x, z) + 0.06, z))
        return out
    add(carriage_mesh("Arac_Fayton_1"), lane("RihtimCaddesi", -3.1), 2.4, "gidipgel", 0.42)
    add(carriage_mesh("Arac_Fayton_2"), lane("KonturSokagi", 0.0), 1.9, "gidipgel", 0.6)
    for k, (cx, cz, r) in enumerate(((-30, -66, 9), (18, -72, 12), (-4, -90, 16))):
        path = [(cx + math.cos(2 * math.pi * i / 24) * r * 1.6, SEA + 0.02, cz + math.sin(2 * math.pi * i / 24) * r) for i in range(25)]
        add(rowboat_mesh("Arac_Kayik_%d" % (k + 1)), path, 1.1, "dongu", k * 0.3, bob=0.08)
    add(ferry_mesh(), [(-360, SEA + 0.0, -150), (360, SEA + 0.0, -150)], 5.5, "gidipgel", 0.55, bob=0.05)
    return V


# ============================================================================
#  Çatı yolları (v2.0): teras damlara sarmaşık (yalnız Leyla) ya da merdiven (herkes); yan yana teraslar arasında kalas.
#  Yüksekte çömelen ekip üyesini aşağıdaki muhafız görmez; damdan aşağı atlayıp saldırılabilir.
# ============================================================================
def _bx(m, x0, y0, z0, x1, y1, z1, mat):
    m.box(min(x0, x1), min(y0, y1), min(z0, z1), max(x0, x1), max(y0, y1), max(z0, z1), mat)


def _ray_poly(o, d, P):
    """Işının (o + t·d) dışbükey çokgene ilk giriş uzaklığı; yoksa None."""
    best = None
    for k in range(len(P)):
        a, b = P[k], P[(k + 1) % len(P)]
        ex, ez = b[0] - a[0], b[1] - a[1]
        den = d[0] * ez - d[1] * ex
        if abs(den) < 1e-9: continue
        t = ((a[0] - o[0]) * ez - (a[1] - o[1]) * ex) / den
        u = ((a[0] - o[0]) * d[1] - (a[1] - o[1]) * d[0]) / den
        if t > 0 and 0 <= u <= 1 and (best is None or t < best[0]):
            el = math.hypot(ex, ez) or 1.0
            best = (t, abs(d[0] * ez - d[1] * ex) / el)      # ikinci değer: ışın duvara ne kadar dik (1 = tam dik)
    return best


def street_laundry(meshes):
    """Sokağı aşan çamaşır ipleri: sokak boyunca iki yana bakıp en yakın iki bina duvarını bulur (4–11 m), ikinci kat hizasında
    sarkan ip, üstünde çarşaf ve gömlekler. Yalnız iki yanı da en az iki katlı olan yerlerde."""
    rnd = random.Random(1920)
    m = Mesh("Camasir_Ipleri", collide=False)
    cloth = ["Tente", "Tente2", "Tente3", "Cuval", "SivaBeyaz", "AhsapMaviK", "SivaKrem"]
    blds = []
    for q in meshes:
        meta = getattr(q, "roofmeta", None); fr = getattr(q, "frame", None)
        if not meta or not fr: continue
        bx0, bz0, bx1, bz1 = meta["base"]; ox, oz, a = fr
        blds.append(([L2W(ox, oz, a, x, z) for (x, z) in ((bx0, bz0), (bx1, bz0), (bx1, bz1), (bx0, bz1))], meta["y0"], meta["y"] - meta["y0"]))
    n = 0
    for name, (wd, _, _, _) in STREETS.items():
        S = street_samples(name); last = None
        for i in range(2, len(S) - 2):
            px, pz = S[i]
            if not (X0 < px < X1 and ZP0 < pz < ZP1): continue
            if last is not None and math.hypot(px - last[0], pz - last[1]) < 6.0: continue
            tx, tz = tangent(S, i); nx, nz = -tz, tx
            hits = []
            for sgn in (1, -1):
                d = (nx * sgn, nz * sgn); best = None
                for bi, (P, y0, hgt) in enumerate(blds):
                    r_ = _ray_poly((px, pz), d, P)
                    if r_ is not None and r_[0] < 9.0 and (best is None or r_[0] < best[0]): best = (r_[0], y0, hgt, r_[1], bi)
                hits.append(best)
            if None in hits: continue
            (ta, ya0, ha, ca, ia), (tb, yb0, hb, cb, ib) = hits
            if ca < 0.85 or cb < 0.85 or ia == ib: continue          # iki ayrı binanın cephesine dik gelmeli (köşeye çapraz değil)
            if ha < 5.0 or hb < 5.0 or not 4.0 < ta + tb < 14.0 or rnd.random() < 0.15: continue
            last = (px, pz); n += 1
            for k in range(rnd.choice([1, 1, 2])):
                top = min(ya0 + ha, yb0 + hb) - 1.0
                h = max(H(px, pz) + 4.2, min(top, H(px, pz) + rnd.uniform(4.6, 6.2) + k * 1.2))
                sh = rnd.uniform(-1.2, 1.2) + k * 0.9
                A = (px + nx * (ta - 0.05) + tx * sh, h + rnd.uniform(-0.2, 0.2), pz + nz * (ta - 0.05) + tz * sh)
                B = (px - nx * (tb - 0.05) + tx * sh, h + rnd.uniform(-0.2, 0.2), pz - nz * (tb - 0.05) + tz * sh)
                dd = ta + tb; sag = 0.25 + dd * 0.05
                at = lambda tt: (A[0] + (B[0] - A[0]) * tt, A[1] + (B[1] - A[1]) * tt - sag * 4 * tt * (1 - tt), A[2] + (B[2] - A[2]) * tt)
                for s_ in range(8):
                    p0, p1 = at(s_ / 8), at((s_ + 1) / 8)
                    m.quad((p0[0], p0[1] - 0.015, p0[2]), (p1[0], p1[1] - 0.015, p1[2]), (p1[0], p1[1] + 0.015, p1[2]), (p0[0], p0[1] + 0.015, p0[2]), "Demir", (tx, 0, tz))
                t = 0.08
                while t < 0.9:
                    cw = rnd.uniform(0.35, 0.85) / dd; ch = rnd.uniform(0.45, 1.1)
                    q0, q1 = at(t), at(min(0.95, t + cw))
                    m.card([(q0[0], q0[1] - ch, q0[2]), (q1[0], q1[1] - ch, q1[2]), (q1[0], q1[1], q1[2]), (q0[0], q0[1], q0[2])], rnd.choice(cloth), (tx, 0.05, tz))
                    t += cw + rnd.uniform(0.02, 0.09)
    if m.v: meshes.append(m)
    print("sokak çamaşır ipi:", n)


def _vine_cards(rnd, gy, ytop):
    """Duvar sarmaşığı: dipte geniş ve gür, yukarı doğru daralan, üst üste binen yaprak kümesi kartları (yatay konum, dikey aralık, duvardan uzaklık)."""
    out = []; y = gy - 0.05
    while y < ytop + 0.2:
        k = (y - gy) / max(1.0, ytop - gy)
        half = 0.95 - 0.45 * k
        for _ in range(3):
            c = rnd.uniform(-half * 0.6, half * 0.6); w = rnd.uniform(0.45, 0.7)
            out.append((c - w, c + w, y, y + rnd.uniform(0.8, 1.1), rnd.uniform(0.0, 0.12)))
        y += 0.55
    return out


def rooftops(meshes):
    rnd = random.Random(4242)
    vis = Mesh("Tirmanma", collide=False)
    roofs = []
    for m in meshes:
        meta = getattr(m, "roofmeta", None); fr = getattr(m, "frame", None)
        if not meta or not fr or meta["type"] != "teras" or not m.collide: continue
        ox, oz, a = fr
        rx0, rz0, rx1, rz1 = meta["roof"]
        P = [L2W(ox, oz, a, x, z) for (x, z) in ((rx0, rz0), (rx1, rz0), (rx1, rz1), (rx0, rz1))]
        if not all(X0 - 3 < q[0] < X1 + 3 and ZP0 - 3 < q[1] < ZP1 + 3 for q in P): continue
        roofs.append({"meta": meta, "fr": fr, "P": P, "y": meta["y"] + 0.05, "n": 0})
    climbs = []
    for k, r in enumerate(roofs):
        ox, oz, a = r["fr"]
        # güvercinlik varsa sürü onun önünde, yoksa her iki damdan birinin ortasında (çatı nöbetçisinin damı hariç)
        if r["meta"]["name"] != "Liman_Idaresi_S0":
            if r["meta"].get("loft"):
                lx, lz, ly = r["meta"]["loft"]; wx, wz = L2W(ox, oz, a, lx, lz)
                PIGEONS.append([round(wx, 2), round(ly + 0.05, 2), round(wz, 2)])
            elif k % 2 == 0:
                cx = sum(q[0] for q in r["P"]) / 4; cz = sum(q[1] for q in r["P"]) / 4
                PIGEONS.append([round(cx, 2), round(r["y"], 2), round(cz, 2)])
        # çamaşır ipleri: altında çömelen görünmez (asılı çarşaflar)
        for (xa, xb, zz, ly) in r["meta"].get("laundry", []):
            A_ = L2W(ox, oz, a, xa, zz); B_ = L2W(ox, oz, a, xb, zz)
            cx, cz = (A_[0] + B_[0]) / 2, (A_[1] + B_[1]) / 2
            sx, sz = abs(A_[0] - B_[0]) + 1.0, abs(A_[1] - B_[1]) + 1.0
            ROOF_HIDES.append(["Concealment", round(cx, 2), round(ly + 0.5, 2), round(cz, 2), round(min(sx, 6.0), 2), 1.0, round(min(sz, 6.0), 2), "Çamaşırların arası"])
    for r in roofs:
        if r["meta"]["name"] == "Liman_Idaresi_S0":
            ox, oz, a = r["fr"]; rx0, rz0, rx1, rz1 = r["meta"]["roof"]
            px, pz = L2W(ox, oz, a, rx0 + 2.0, rz0 + 1.6)              # sokak tarafında, batı köşe (avlu merdiveninden uzak)
            fx, fz = math.sin(a), -math.cos(a)                           # yerel -z (sokak) dünyada
            ROOF_POSTS.append((round(px, 2), round(r["y"], 2), round(pz, 2), round(math.degrees(math.atan2(fx, fz)) % 360, 1)))
    # avlulu kahraman yapılar: kanat tabanları (avluya iniş noktası bunların dışında, avlunun içinde olmalı)
    for r in roofs:
        ox, oz, a = r["fr"]; bx0, bz0, bx1, bz1 = r["meta"]["base"]
        r["B"] = [L2W(ox, oz, a, x, z) for (x, z) in ((bx0, bz0), (bx1, bz0), (bx1, bz1), (bx0, bz1))]
        r["hero"] = next((h for h in HEROES if r["meta"]["name"].startswith(h + "_")), None)
    inner_done = set(); hero_outer = {}
    # --- duvara tırmanma: arka ve yan cepheler önce (sokak cephesinde dükkân tentesi, cumba var)
    for r in roofs:
        meta = r["meta"]; ox, oz, a = r["fr"]
        bx0, bz0, bx1, bz1 = meta["base"]; rx0, rz0, rx1, rz1 = meta["roof"]
        h = r["hero"]
        inner = h is not None and h not in inner_done and h in HERO_SIZE
        if h is not None and not inner and hero_outer.get(h, 0) >= 2: continue      # avlulu yapıya dışarıdan en çok iki yol
        if inner:
            hox, hoz, ha, _ = HEROES[h]; hw, hd = HERO_SIZE[h]; HP = rect_poly(hox, hoz, ha, 0.3, 0.3, hw - 0.3, hd - 0.3)
            wings_ = [q["B"] for q in roofs if q["hero"] == h]
        found = None
        for side in ("N", "W", "E", "S"):
            ts = [0.25, 0.5, 0.75]; rnd.shuffle(ts)
            for t in ts:
                if side in "NS":
                    o = 1 if side == "N" else -1
                    lx = bx0 + (bx1 - bx0) * t; wall = bz1 if side == "N" else bz0; redge = rz1 if side == "N" else rz0
                    foot, top, face, axis = (lx, wall + o * 0.75), (lx, redge - o * 0.85), (lx, wall), "x"
                else:
                    o = 1 if side == "E" else -1
                    lz = bz0 + (bz1 - bz0) * t; wall = bx1 if side == "E" else bx0; redge = rx1 if side == "E" else rx0
                    foot, top, face, axis = (wall + o * 0.75, lz), (redge - o * 0.85, lz), (wall, lz), "z"
                wf = L2W(ox, oz, a, *foot)
                if not (X0 + 1 < wf[0] < X1 - 1 and ZP0 + 1 < wf[1] < ZP1 - 1): continue
                if inner:     # avluya iniş: kahraman yapının içinde, kanatların dışında
                    if not _inside(wf, HP) or any(_inside(wf, Q) for Q in wings_): continue
                elif any(_inside(wf, Q) for Q in OCC): continue
                gy = H(*wf)
                if r["y"] - gy < 3.0 or r["y"] - gy > 19.0: continue
                found = (side, o, foot, top, face, axis, gy); break
            if found: break
        if not found: continue
        side, o, foot, top, face, axis, gy = found
        vine = rnd.random() < 0.6
        if r["y"] - gy > 9.0: vine = True                # yüksek cephe: merdiven boyu yetmez, sarmaşık
        if inner: inner_done.add(h); vine = False      # avlu içi: muhafızların kullandığı tahta merdiven
        elif h is not None: hero_outer[h] = hero_outer.get(h, 0) + 1
        q = Mesh("_t")
        ytop = r["y"] + 1.0              # korkuluğun üstü
        if axis == "x":
            fx, fz = face; zf = fz + o * 0.2
            if vine:
                for (a0, a1, b0, b1, dn) in _vine_cards(rnd, gy, ytop):
                    q.card([(fx + a0, b0, zf + o * dn), (fx + a1, b0, zf + o * dn), (fx + a1, b1, zf + o * (dn + 0.05)), (fx + a0, b1, zf + o * (dn + 0.05))], "SarmasikKume", (0, 0, o))
                for k in range(3):
                    jx = rnd.uniform(-0.4, 0.4)
                    q.card([(fx - 0.6 + jx, ytop + 0.03 + k * 0.02, fz - o * 0.15), (fx + 0.6 + jx, ytop + 0.03 + k * 0.02, fz - o * 0.15), (fx + 0.6 + jx, ytop - 0.3, fz + o * 0.45), (fx - 0.6 + jx, ytop - 0.3, fz + o * 0.45)], "SarmasikKume", (0, 1, o))
            else:
                for dx in (-0.27, 0.27): _bx(q, fx + dx - 0.035, gy, zf, fx + dx + 0.035, ytop + 0.6, zf + o * 0.07, "AhsapEski")
                yy = gy + 0.3
                while yy < ytop + 0.4: _bx(q, fx - 0.27, yy, zf + o * 0.01, fx + 0.27, yy + 0.05, zf + o * 0.06, "AhsapEski"); yy += 0.32
        else:
            fx, fz = face; xf = fx + o * 0.2
            if vine:
                for (a0, a1, b0, b1, dn) in _vine_cards(rnd, gy, ytop):
                    q.card([(xf + o * dn, b0, fz + a0), (xf + o * dn, b0, fz + a1), (xf + o * (dn + 0.05), b1, fz + a1), (xf + o * (dn + 0.05), b1, fz + a0)], "SarmasikKume", (o, 0, 0))
                for k in range(3):
                    jz = rnd.uniform(-0.4, 0.4)
                    q.card([(fx - o * 0.15, ytop + 0.03 + k * 0.02, fz - 0.6 + jz), (fx - o * 0.15, ytop + 0.03 + k * 0.02, fz + 0.6 + jz), (fx + o * 0.45, ytop - 0.3, fz + 0.6 + jz), (fx + o * 0.45, ytop - 0.3, fz - 0.6 + jz)], "SarmasikKume", (o, 1, 0))
            else:
                for dz in (-0.27, 0.27): _bx(q, xf, gy, fz + dz - 0.035, xf + o * 0.07, ytop + 0.6, fz + dz + 0.035, "AhsapEski")
                yy = gy + 0.3
                while yy < ytop + 0.4: _bx(q, xf + o * 0.01, yy, fz - 0.27, xf + o * 0.06, yy + 0.05, fz + 0.27, "AhsapEski"); yy += 0.32
        merge(vis, xform(q, ox, oz, a))
        wf = L2W(ox, oz, a, *foot); wt = L2W(ox, oz, a, *top)
        climbs.append({"tur": "sarmasik" if vine else "merdiven", "a": [round(wf[0], 2), round(gy, 2), round(wf[1], 2)],
                       "b": [round(wt[0], 2), round(r["y"], 2), round(wt[1], 2)], "bina": meta["name"], "avlu": bool(inner)})
    # --- damdan dama kalas: yakın (0,6–4,5 m) ve aşağı yukarı aynı yükseklikteki teraslar
    pairs = []; touch = []
    for i in range(len(roofs)):
        for j in range(i + 1, len(roofs)):
            A, B = roofs[i], roofs[j]
            if A["meta"]["name"] == B["meta"]["name"] or abs(A["y"] - B["y"]) > 1.3: continue
            # bitişik damlar (aynı avlulu yapının değen kanatları): kalas değil, korkuluktan aşılır
            md = min((_seg_dist(p, B["P"][k], B["P"][(k + 1) % 4]), p) for p in _poly_pts(A["P"], 0.4)[:-5] for k in range(4))
            if md[0] < 0.6:
                if abs(A["y"] - B["y"]) < 0.4: touch.append((i, j))
                continue
            best = None
            for p in _poly_pts(A["P"], 0.4)[:-5]:
                for k in range(4):
                    a_, b_ = B["P"][k], B["P"][(k + 1) % 4]
                    dx, dz = b_[0] - a_[0], b_[1] - a_[1]; l2 = dx * dx + dz * dz or 1e-9
                    t = max(0.0, min(1.0, ((p[0] - a_[0]) * dx + (p[1] - a_[1]) * dz) / l2))
                    c = (a_[0] + t * dx, a_[1] + t * dz); d = math.hypot(c[0] - p[0], c[1] - p[1])
                    if 0.15 < t < 0.85 and (best is None or d < best[0]): best = (d, p, c)
            if best and 0.6 < best[0] < 4.5: pairs.append((best[0], i, j, best[1], best[2]))
    pairs.sort()
    for d, i, j, p, c in pairs:
        A, B = roofs[i], roofs[j]
        if A["n"] >= 2 or B["n"] >= 2: continue
        ux, uz = (c[0] - p[0]) / d, (c[1] - p[1]) / d
        ea = (p[0] - ux * 0.9, p[1] - uz * 0.9); eb = (c[0] + ux * 0.9, c[1] + uz * 0.9)
        if not (_inside(ea, A["P"]) and _inside(eb, B["P"])): continue
        seg = [(p[0] + (c[0] - p[0]) * k / 8, p[1] + (c[1] - p[1]) * k / 8) for k in range(1, 8)]
        if any(_inside(q_, R["P"]) for q_ in seg for R in roofs): continue          # başka bir damın üstünden geçmesin
        # kalas: iki korkuluğun üstüne yaslanır
        yk = max(A["y"], B["y"]) + 0.97
        q = Mesh("_k"); L = d + 0.7
        for off in (-0.13, 0.13): q.box(-L / 2, yk, off - 0.1, L / 2, yk + 0.05, off + 0.1, "AhsapEski")
        q.box(-0.15, yk - 0.04, -0.25, 0.15, yk, 0.25, "AhsapEski")
        merge(vis, xform(q, (p[0] + c[0]) / 2, (p[1] + c[1]) / 2, math.atan2(uz, ux)))
        A["n"] += 1; B["n"] += 1
        climbs.append({"tur": "kalas", "a": [round(ea[0], 2), round(A["y"], 2), round(ea[1], 2)], "b": [round(eb[0], 2), round(B["y"], 2), round(eb[1], 2)],
                       "bina": A["meta"]["name"] + "/" + B["meta"]["name"]})
    # değen kanatlar: ortak kenarın ortasından korkuluk aşılır
    for i, j in touch:
        A, B = roofs[i], roofs[j]
        ca = (sum(q[0] for q in A["P"]) / 4, sum(q[1] for q in A["P"]) / 4); cb = (sum(q[0] for q in B["P"]) / 4, sum(q[1] for q in B["P"]) / 4)
        # ortak kenara en yakın A noktası: B merkezine en yakın A kenar noktası
        pa = min(_poly_pts(A["P"], 0.3)[:-5], key=lambda q: min(_seg_dist(q, B["P"][k], B["P"][(k + 1) % 4]) for k in range(4)) + 0.05 * math.hypot(q[0] - cb[0], q[1] - cb[1]))
        ux, uz = cb[0] - ca[0], cb[1] - ca[1]; l = math.hypot(ux, uz) or 1.0
        # kenara dik yön: A'nın o kenarının normali
        best = min(range(4), key=lambda k: _seg_dist(pa, A["P"][k], A["P"][(k + 1) % 4]))
        e0, e1 = A["P"][best], A["P"][(best + 1) % 4]; tx, tz = e1[0] - e0[0], e1[1] - e0[1]; tl = math.hypot(tx, tz) or 1.0
        nx, nz = tz / tl, -tx / tl
        if nx * ux + nz * uz < 0: nx, nz = -nx, -nz
        ea = (pa[0] - nx * 0.9, pa[1] - nz * 0.9); eb = (pa[0] + nx * 0.9, pa[1] + nz * 0.9)
        if not (_inside(ea, A["P"]) and _inside(eb, B["P"])): continue
        climbs.append({"tur": "korkuluk", "a": [round(ea[0], 2), round(A["y"], 2), round(ea[1], 2)], "b": [round(eb[0], 2), round(B["y"], 2), round(eb[1], 2)],
                       "bina": A["meta"]["name"] + "/" + B["meta"]["name"]})
    if vis.v: meshes.append(vis)
    print("çatı yolları: teras", len(roofs), "· tırmanma", sum(1 for c in climbs if c["tur"] in ("sarmasik", "merdiven")), "· kalas", sum(1 for c in climbs if c["tur"] == "kalas"), "· korkuluk", sum(1 for c in climbs if c["tur"] == "korkuluk"))
    return climbs


def main():
    os.makedirs(OUT, exist_ok=True)
    meshes = []
    ground(meshes)
    buildings(meshes)
    surroundings(meshes)
    skyline(meshes)
    greenery(meshes)
    araclar = vehicles(meshes)
    tirmanma = rooftops(meshes)
    street_laundry(meshes)
    yer = props(); yer["araclar"] = araclar; yer["tirmanma"] = tirmanma
    # meydanlarda da güvercin: çeşme başı, mescit önü, kahvehane önü
    for (x, z) in [T(-28, 2.5), T(-14, -38)]:
        PIGEONS.append([round(x, 2), round(H(x, z), 2), round(z, 2)])
    yer["guvercinler"] = PIGEONS
    yer["kufeler"] = KUFE
    with open(os.path.join(OUT, "ch1v2_yerlesim.json"), "w") as f:
        json.dump(yer, f, separators=(",", ":"))
    # çakışma raporu: taban çokgenleri (bina, kanat, bahçe) birbirine 5 cm'den fazla girmesin
    bad = 0
    for i in range(len(OCC)):
        for j in range(i + 1, len(OCC)):
            if overlap(OCC[i], OCC[j], tol=0.2):     # kanatlar ana kütleye bilerek 10 cm biner
                bad += 1
                ci = [sum(p[k] for p in OCC[i]) / 4 for k in (0, 1)]; print("  çakışma:", [round(c, 1) for c in ci])
    print("çakışan taban çifti:", bad, "· sokakla/komşuyla çakışan kahraman yapı:", HERO_WARN or "yok")
    data = {"surum": 2, "materials": MATERIALS, "meshes": [],
            "materialList": [dict(name=k, **{kk: vv for kk, vv in v.items()}) for k, v in MATERIALS.items()]}
    for m in meshes:
        j = m.to_json()
        if getattr(m, "invisible", False): j["invisible"] = True
        data["meshes"].append(j)
    with open(os.path.join(OUT, "ch1v2_yapilar.json"), "w") as f:
        json.dump(data, f, separators=(",", ":"))
    # kit parça yerleşimleri (Unity kurucusu ve önizleme okur): bina adı → [parça, x, y, z, yaw, sx, sy, sz]
    kit = [{"ad": m.name, "parca": m.kit, "renk": getattr(m, "kit_renk", {})} for m in meshes if getattr(m, "kit", None)]
    with open(os.path.join(OUT, "ch1v2_kit.json"), "w") as f:
        json.dump({"surum": 1, "kit": "Kit/Koy", "binalar": kit,
                   # çeşitleme renkleri (taban dokuyla çarpılır): sıva 7, kiremit 4, ahşap 3
                   "renkler": {"siva": [[0.93, 0.78, 0.52], [0.9, 0.7, 0.66], [0.97, 0.92, 0.78], [0.78, 0.84, 0.88], [1.0, 0.98, 0.95], [0.86, 0.6, 0.48], [0.8, 0.84, 0.7]],
                               "kiremit": [[1.0, 1.0, 1.0], [0.85, 0.7, 0.66], [1.05, 0.88, 0.72], [0.72, 0.68, 0.66]],
                               "ahsap": [[1.0, 1.0, 1.0], [0.72, 0.6, 0.52], [0.55, 0.5, 0.48]]}}, f, separators=(",", ":"))
    print("kit binası:", len(kit), "· parça:", sum(len(b["parca"]) for b in kit))
    # depoya sıkıştırılmış hali girer (Unity kurucusu .gz okur); ham .json yalnızca önizleme için, git'te yok sayılır
    import gzip
    with open(os.path.join(OUT, "ch1v2_yapilar.json"), "rb") as fi, gzip.open(os.path.join(OUT, "ch1v2_yapilar.json.gz"), "wb", 9) as fo:
        fo.write(fi.read())
    nv = sum(len(m.v) for m in meshes); nt = sum(len(t) for m in meshes for t in m.tris.values()) // 3
    print("ağ:", len(meshes), "köşe:", nv, "üçgen:", nt, "boyut: %.1f MB" % (os.path.getsize(os.path.join(OUT, "ch1v2_yapilar.json")) / 1e6))


if __name__ == "__main__":
    main()
