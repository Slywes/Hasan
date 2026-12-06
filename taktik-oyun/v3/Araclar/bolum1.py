"""
v3 · Bölüm 1 haritası (elle tasarlanmış, veri olarak). Quaternius Downtown City kit parçalarıyla kurulur.
  python3 bolum1.py  →  v3/Golge/Bolumler/bolum1.json
Koordinatlar Unity dünyası (metre, y yukarı, z kuzey). Parça: [ad, x, y, z, yaw, sx, sy, sz]; yaw Unity kuralı (yukarıdan saat yönü).
Kit kuralı: duvar parçaları x -1..1 (2 m, bazıları 4 m), dış yüz +z, kat 3 m. Yerel yaw: dış yüz güney (-z) 180, kuzey 0, batı 270, doğu 90.

Bölge (Karaköy rıhtımı, gece):
  güney   z < -39  rıhtım (beton), deniz z < -46; doğuda hedef depo ve iskele
  -39..-21  dört şeritli sahil caddesi (kaldırımlarıyla 18 m)
  kuzey   altı bina adası; adaları 6 m'lik arka sokaklar böler (x = ±18, z = 12); ortadaki kuzey ada meydan
  adaların içi avlu (çöp konteyneri, kasa, çit), çevre binalar arasında 2–4 m geçitler: alternatif yollar
"""
import json, math, os, random

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "Golge", "Bolumler")
KIT = json.load(open(os.path.join(HERE, "..", "Golge", "Kit", "Sehir", "kit.json")))["parcalar"]
SIDE_YAW = {"S": 180.0, "N": 0.0, "W": 270.0, "E": 90.0}
OUTV = {"S": (0, -1), "N": (0, 1), "W": (-1, 0), "E": (1, 0)}

zemin, binalar, dolgu, esyalar = [], [], [], []
rnd = random.Random(1979)


def P(lst, ad, x, y, z, yaw=0.0, s=(1, 1, 1)):
    assert ad in KIT, ad
    lst.append([ad, round(x, 3), round(y, 3), round(z, 3), round(yaw % 360, 1), s[0], s[1], s[2]])


# ---------------- zemin ----------------
def tiles(x0, z0, x1, z1, ad="Sidewalk_NoCurb_3m", step=3.0):
    nx, nz = int(round((x1 - x0) / step)), int(round((z1 - z0) / step))
    for i in range(nx):
        for j in range(nz):
            P(zemin, ad, x0 + step * (i + 0.5), 0.0, z0 + step * (j + 0.5))


def avenue():
    # sahil caddesi: Street_4Lane parçası x boyunca 6 m, z boyunca 18 m (şerit + iki kaldırım)
    for i in range(16):
        P(zemin, "Street_4Lane", -48 + 6 * (i + 0.5), 0.0, -30.0, 90)
    # yaya geçitleri
    for x in (-18, 18):
        P(zemin, "Decal_Crosswalk_Wide", x, 0.01, -30.0, 90)


X0, X1 = -48.0, 48.0
avenue()
tiles(X0, -48, X1, -39)                       # rıhtım
for x in (-18.0,):
    pass
# arka sokaklar (bordürsüz parke): dikey x = -18, +18; yatay z = 12
tiles(-21, -21, -15, 45); tiles(15, -21, 21, 45); tiles(X0, 9, X1, 15)
# ada içleri (avlu zemini) ve meydan
for (a, b, c, d) in [(-48, -21, -21, 9), (-15, -21, 15, 9), (21, -21, 48, 9), (-48, 15, -21, 45), (21, 15, 48, 45)]:
    tiles(a, b, c, d, "Sidewalk_NoCurb_3m")
tiles(-15, 15, 15, 45, "Sidewalk_NoCurb_3m")  # meydan


# ---------------- binalar ----------------
STIL = {
    "tugla": {"zemin": ["Metal_FirstFloor_Window", "Metal_FirstFloor_Window", "Metal_FirstFloor_Wall"], "kat": ["Brick_Window_Trim", "Brick_Window_Trim", "Brick_Window_Square_Single", "Brick_Plain_3", "Brick_Window_Trim_Single"],
              "kat4": ["Brick_Inset_Window", "Brick_Inset_Window_Curved", "Brick_RedWhite_DoubleWindow"], "kose": "Brick_CornerColumn_Center", "korn": "Cornice_Brick_Center", "duz": "Brick_Plain_3"},
    "tas": {"zemin": ["Trim_FirstFloor_Window_001", "Trim_FirstFloor_Window_001", "Trim_FirstFloor_Wall"], "kat": ["Trim_Window", "Trim_Window", "Trim_Plain_3"],
            "kat4": [], "kose": "Trim_Column_Center", "korn": "Cornice_Trim_Center", "duz": "Trim_Plain_3"},
    "metal": {"zemin": ["Metal_FirstFloor_Wall", "Metal_FirstFloor_Window"], "kat": ["Metal_Window_Half", "Metal_FullWindow", "Metal_Plain_3"],
              "kat4": ["Metal_Window"], "kose": "Metal_Column_Center", "korn": "Cornice_Metal_Center", "duz": "Metal_Plain_3"},
}


def bina(ad, x0, z0, x1, z1, kat, stil, onyuz="S", dukkan=True, mansart=False, kapi=True):
    """Dikdörtgen bina: her kat her yüzde 2 m'lik yuvalar; ön yüzün zemin katı dükkân / kapı, köşelerde sütun, üstte korniş, düz ya da mansart çatı."""
    w, d = x1 - x0, z1 - z0
    assert w % 2 == 0 and d % 2 == 0, (ad, w, d)
    st = STIL[stil]; parca = []
    for f in range(kat):
        y = 3.0 * f
        for side in "SNWE":
            n = int((w if side in "SN" else d) / 2)
            front = side == onyuz
            i = 0
            while i < n:
                if side == "S": cx, cz = x0 + 2 * i + 1, z0
                elif side == "N": cx, cz = x1 - 2 * i - 1, z1
                elif side == "W": cx, cz = x0, z1 - 2 * i - 1
                else: cx, cz = x1, z0 + 2 * i + 1
                if f == 0:
                    if front and kapi and i == n // 2:
                        P(parca, "DoorFrame_Metal_Single" if stil != "tas" else "DoorFrame_Trim", cx, y, cz, SIDE_YAW[side])
                        hx = 0.5                                  # kapı kanadı (Unity'de x aynalı: -1..0 → +0,5 merkez)
                        c, s_ = math.cos(math.radians(SIDE_YAW[side])), math.sin(math.radians(SIDE_YAW[side]))
                        P(parca, rnd.choice(["Door_1", "Door_2", "Door_3"]), cx + hx * c, y, cz - hx * s_, SIDE_YAW[side])
                    elif front and dukkan:
                        P(parca, rnd.choice(st["zemin"]), cx, y, cz, SIDE_YAW[side])
                    else:
                        P(parca, st["duz"] if rnd.random() < 0.6 else rnd.choice(st["kat"]), cx, y, cz, SIDE_YAW[side])
                    i += 1; continue
                # üst katlar: ara sıra 4 m'lik modül (iki yuva)
                if st["kat4"] and i + 1 < n and rnd.random() < 0.3:
                    if side == "S": mx, mz = x0 + 2 * i + 2, z0
                    elif side == "N": mx, mz = x1 - 2 * i - 2, z1
                    elif side == "W": mx, mz = x0, z1 - 2 * i - 2
                    else: mx, mz = x1, z0 + 2 * i + 2
                    P(parca, rnd.choice(st["kat4"]), mx, y, mz, SIDE_YAW[side]); i += 2; continue
                P(parca, rnd.choice(st["kat"]) if (front or rnd.random() < 0.7) else st["duz"], cx, y, cz, SIDE_YAW[side])
                if rnd.random() < 0.06 and not front: P(parca, "Prop_ACUnit", cx, y + 0.9, cz, SIDE_YAW[side])
                i += 1
        for (kx, kz, yaw) in ((x0, z0, 180), (x1, z0, 90), (x1, z1, 0), (x0, z1, 270)):
            P(parca, st["kose"], kx, 3.0 * f, kz, yaw)
    top = 3.0 * kat
    # korniş
    for side in "SNWE":
        n = int((w if side in "SN" else d) / 2)
        for i in range(n):
            if side == "S": cx, cz = x0 + 2 * i + 1, z0
            elif side == "N": cx, cz = x1 - 2 * i - 1, z1
            elif side == "W": cx, cz = x0, z1 - 2 * i - 1
            else: cx, cz = x1, z0 + 2 * i + 1
            if mansart: P(parca, "Roof_SlateCornice_Window_1" if rnd.random() < 0.35 else "Roof_SlateCornice_Center", cx, top, cz, SIDE_YAW[side])
            else: P(parca, st["korn"], cx, top, cz, SIDE_YAW[side])
    if mansart:
        for (kx, kz, yaw) in ((x0, z0, 180), (x1, z0, 90), (x1, z1, 0), (x0, z1, 270)):
            P(parca, "Roof_SlateCornice_Corner", kx, top, kz, yaw)
        rt, ins = top + 3.2, 2.0
    else:
        rt, ins = top, 0.0
    # düz dam (Roof_2x2 parçası pivotun 0,2 altında): mansartta içteki düzlük
    for i in range(int((w - 2 * ins) / 2)):
        for j in range(int((d - 2 * ins) / 2)):
            P(parca, "Roof_2x2", x0 + ins + 2 * i + 1, rt + 0.2, z0 + ins + 2 * j + 1)
    binalar.append({"ad": ad, "x0": x0, "z0": z0, "x1": x1, "z1": z1, "yukseklik": rt + (0.0 if mansart else 1.0), "stil": stil, "parca": parca})


def ada(ad, x0, z0, x1, z1, gecitler, yuksek=(3, 6), dolgu_yuva=None):
    """Bina adası: dört kenar boyunca çevre binaları, ortası avlu. gecitler: [(kenar, merkez, genişlik)] binasız aralıklar."""
    derin = 10.0
    for side in "SNWE":
        if side in "SN":
            a0, a1 = x0, x1
        else:
            a0, a1 = z0 + derin, z1 - derin          # köşeleri S/N kenar binaları alır
        cuts = sorted([(c - g / 2, c + g / 2) for (k, c, g) in gecitler if k == side])
        segs, cur = [], a0
        for (c0, c1) in cuts: segs.append((cur, c0)); cur = c1
        segs.append((cur, a1))
        for (s0, s1) in segs:
            s = s0
            while s1 - s >= 6:
                wd = min(s1 - s, rnd.choice([8, 10, 10, 12, 14]))
                wd = 2 * int(wd / 2)
                if s1 - (s + wd) < 6: wd = 2 * int((s1 - s) / 2)
                kat = rnd.randint(*yuksek); stil = rnd.choices(["tugla", "tas", "metal"], [5, 4, 1])[0]
                nm = "%s_%s%d" % (ad, side, int(s))
                if side == "S": bina(nm, s, z0, s + wd, z0 + derin, kat, stil, "S", mansart=rnd.random() < 0.3)
                elif side == "N": bina(nm, s, z1 - derin, s + wd, z1, kat, stil, "N", mansart=rnd.random() < 0.3)
                elif side == "W": bina(nm, x0, s, x0 + derin, s + wd, kat, stil, "W", dukkan=False)
                else: bina(nm, x1 - derin, s, x1, s + wd, kat, stil, "E", dukkan=False)
                s += wd


# ada sınırları: kenar arka sokaklara ve caddeye bakar
ada("A1", -48, -20, -22, 8, [("E", -6, 3), ("N", -36, 4)])
ada("A2", -14, -20, 14, 8, [("S", 0, 4), ("W", -10, 3), ("N", 6, 3)])
ada("A3", 22, -20, 48, 8, [("W", -12, 3), ("N", 32, 4)])
ada("A4", -48, 16, -22, 44, [("E", 30, 3), ("S", -30, 4)])
ada("A6", 22, 16, 48, 44, [("W", 24, 3), ("S", 36, 4)])
# meydanın kuzey kenarı: vrbn binaları için dolgu yuvaları (yoksa kitin hazır binaları)
for (x, z, w, d) in [(-8, 40, 14, 10), (8, 40, 14, 10)]:
    dolgu.append({"x": x, "z": z, "yaw": 180.0, "w": w, "d": d, "yedek": rnd.choice(["Building_Medium_2_001", "Building_Small_1"])})

# ---------------- rıhtım: hedef depo ve iskele ----------------
bina("Depo", 20, -60, 40, -48, 2, "metal", "N", dukkan=False, kapi=True)
bina("Liman_Ofisi", -10, -48, 0, -40, 2, "tas", "N", dukkan=False)
tiles(20, -66, 44, -48)                        # depo önü ve iskele
for x in (-40, -28, -2, 8):
    P(esyalar, "Prop_Bollard", x, 0.0, -39.4)

# ---------------- sokak eşyası ----------------
for i in range(16):
    x = -45 + 6 * i
    if i % 2 == 0: P(esyalar, "Prop_Bollard", x, 0.0, -21.6)
    if i % 3 == 0: P(esyalar, "Sidewalk_Planter", x + 1.5, 0.0, -22.4)
for (x, z) in [(-18, 0), (18, -10), (0, 12), (-30, 12), (34, 12)]:
    P(esyalar, "Prop_ManholeCover", x, 0.02, z)
for (x, z) in [(-8, 28), (8, 28), (-8, 20), (8, 20)]:
    P(esyalar, "Prop_Planter_Single", x, 0.0, z)

noktalar = {"baslangic": [-44.0, 0.0, -43.0], "hedef": [30.0, 0.0, -54.0], "cikis": [-44.0, 0.0, -43.0]}
os.makedirs(OUT, exist_ok=True)
json.dump({"surum": 1, "kit": "Kit/Sehir", "zemin": zemin, "binalar": binalar, "dolgu": dolgu, "esyalar": esyalar, "noktalar": noktalar,
           "sinir": [-60, -70, 60, 52]}, open(os.path.join(OUT, "bolum1.json"), "w"), separators=(",", ":"))
print("zemin:", len(zemin), "· bina:", len(binalar), "· parça:", sum(len(b["parca"]) for b in binalar), "· dolgu:", len(dolgu), "· eşya:", len(esyalar))
