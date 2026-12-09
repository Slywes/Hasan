#!/usr/bin/env python3
"""Chapter 1 v2 · Galata yerleşim planı (veri + kroki çizimi).
Koordinatlar metre: x doğu (+), z kuzey (+). Kuledibi düzlüğü y = 5.
Bu dosyadaki veriler Unity kurucusunda (Chapter1V2Builder) aynen kullanılacak."""
from PIL import Image, ImageDraw, ImageFont
import json, math, os

X0, X1, Z0, Z1 = -38, 38, -36, 34          # çizim sınırları
S = 18                                      # piksel / metre
W, H = (X1 - X0) * S, (Z1 - Z0) * S + 140

def P(x, z): return ((x - X0) * S, (Z1 - z) * S)

# ---------------- Yerleşim verisi ----------------
plan = {
  "su": [[-38, -36, 38, -24]],
  "iskele": [[-33, -33, -28, -24]],                                   # başlangıç: Yorgo'nun iskelesi
  "rihtim": [[-38, -24, 38, -18]],                                    # rıhtım (kaldırım)
  "sokak": [[-38, -18, 38, -14], [-11, -14, -6, 12], [-38, -9, 38, -6], [7, -14, 9.5, -6],
            [-24, -14, -21.5, -9], [-38, 6, 38, 10], [24, -6, 28, 6]],
  "meydan": [[-27, -6, -12, 6]],                                      # çeşmeli meydan
  "binalar": [
    {"ad": "Han", "r": [-38, -14, -24, -9], "kat": 2},
    {"ad": "Kahvehane", "r": [-21.5, -14, -11, -9], "kat": 2},
    {"ad": "Gümrük ambarı", "r": [-6, -14, 7, -9], "kat": 1},
    {"ad": "Liman İdaresi", "r": [9.5, -16, 30, -6], "kat": 2, "avlu": [13, -14, 24, -9]},
    {"ad": "Ev", "r": [30, -14, 38, -6], "kat": 2},
    {"ad": "Ev", "r": [-38, -6, -27, 6], "kat": 3},
    {"ad": "Evler (cumbalı)", "r": [-6, -6, 10, 6], "kat": 3},
    {"ad": "Ev", "r": [10, -6, 24, 6], "kat": 2},
    {"ad": "Ev", "r": [28, -6, 38, 6], "kat": 2},
    {"ad": "Karakol", "r": [-38, 10, -19, 24], "kat": 2, "avlu": [-35, 12, -24, 20]},
    {"ad": "Evler", "r": [-16.5, 10, 0, 20], "kat": 3},
    {"ad": "Evler", "r": [0, 10, 12, 20], "kat": 3},
    {"ad": "Sığınak evi", "r": [-16.5, 24, -2, 34], "kat": 2, "y": 5},
    {"ad": "Ev", "r": [17, 10, 38, 20], "kat": 2},
    {"ad": "Evler", "r": [-38, 24, -19, 34], "kat": 2, "y": 5},
  ],
  "merdiven": [{"ad": "Yüksekkaldırım", "r": [12, 6, 17, 20], "y0": 0, "y1": 5},
               {"ad": "Dar merdiven", "r": [-19, 10, -16.5, 24], "y0": 0, "y1": 5}],
  "duzluk": [[-16.5, 20, 38, 34], [-19, 24, -16.5, 34]],                                    # Kuledibi düzlüğü (y=5)
  "kule": {"x": 20, "z": 28, "r": 4.5},
  "hazire": [[-2, 21, 9, 33]],                                        # servili küçük mezarlık
  "kafes": [[-4, -23, 0, -20]],                                       # tutuklu kafesi (rıhtım)
  "gemi": {"x": 8, "z": -31, "boy": 34, "en": 7},                     # projektörlü savaş gemisi
  "esya": {   # ikon: f fıçı, s sandık, a araba, b barikat, t tezgâh, c çuval, l fener, i çamaşır ipi, k kayık, h saman
    "f": [[-30,-20],[-29,-21],[-12,-21],[-11.5,-22],[15,-20],[16,-20],[26,-21],[-25,-3],[2,-8],[30,8]],
    "s": [[-26,-21],[-25,-20.5],[-8,-19],[4,-20],[20,-21],[21,-21],[-14,4],[34,-8],[-9,14]],
    "a": [[-18,-16],[5,-16],[-14,-7.5],[26,0],[-30,8]],
    "b": [[-8.5,-12],[-8.5,8],[26,-4]],
    "t": [[-24,-1],[-24,3],[-14,-2]],
    "c": [[-31,-19.5],[-6,-20.5],[18,-19],[-20,-12.5],[-26,5]],
    "l": [[-33,-18.5],[-20,-18.5],[-6,-18.5],[10,-18.5],[28,-18.5],[-19,0],[-8.5,-8],[-8.5,9],[14,8],[18,22],[30,30],[-10,22]],
    "i": [[[-24,-11],[-21.5,-11]],[[7,-10],[9.5,-10]],[[-16.5,15],[-19,15]],[[24,0],[28,0]]],
    "k": [[-35,-27],[-30.5,-34],[33,-26]],
    "h": [[-36,16],[33,12]],
  },
  "saklanma": [[-30.5,-21.5,"çuval"],[-12,-23,"fıçı"],[-25,0,"tezgâh altı"],[-14,6,"sandık"],[2,27,"servi"],[5,24,"servi"],[-2,30,"servi"],
               [-36,16,"saman"],[33,12,"saman"],[-9,14,"sandık"],[26,2,"araba"],[30,-21,"su kenarı"],[-20,-22,"su kenarı"]],
  "etkilesim": [[-30,-25.5,"Yorgo'nun kayığı (Liman'ın arkasına)"],[-17,-4,"Lağım kapağı (Haldun)"],[31,-10,"Lağım çıkışı"],
                [-2,-21.5,"Tutuklu kafesi"],[-12.5,-22,"Fıçı yığını (devir)"],[-19,0,"Çeşme"],[-27,22,"Karakol çanı"],
                [-20.5,13,"Telgraf kutusu (Hilmi)"],[19,-9,"Sevk defteri (HEDEF)"],[30,-12,"Liman doğu kapısı (kilitli)"],
                [-36,-4,"Sarmaşık (Leyla) → damlar"],[-33,18,"Hasan'ın naaşı"],[-20,24,"Nuri Baba'nın arabası"],
                [8,-29.5,"Projektör"],[-8.5,-12,"Kontrol noktası"],[-6,28,"SIĞINAK (ÇIKIŞ)"]],
  "muhafiz": [  # x, z, bakış (derece, 0 = kuzey), tip
    [-27,-19,40,"n"],[-23,-21,220,"n"],[-8.5,-13,180,"n"],[-7,-11,0,"n"],[-1,-19,90,"d"],[17,-15,180,"n"],
    [14,-12,90,"c"],[22,-11,270,"n"],[27,-15,0,"n"],[-19,-3,90,"t"],[-16,5,300,"n"],[-24,9,0,"n"],
    [-29,16,90,"s"],[-25,19,270,"n"],[-8.5,9,0,"n"],[14,12,0,"t"],[14,23,180,"d"],[22,24,90,"n"],[30,28,270,"c"],[4,32,180,"n"]],
  "devriye": [[[-33,-19],[-14,-19],[-14,-16],[-33,-16]],[[-11,-8],[24,-8],[24,4],[-11,4]],[[-5,8],[10,8]],[[0,22],[34,22],[34,32],[0,32]],[[-35,8],[-20,8]]],
  "baslangic": [[-31,-29]],
  "cikis": [[-6,26.5]],
}

json.dump(plan, open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "ch1_v2_plan.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)

# ---------------- Çizim ----------------
img = Image.new("RGB", (W, H), (40, 44, 40))
d = ImageDraw.Draw(img, "RGBA")
try:
    F = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", 15)
    FB = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", 17)
    FT = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", 30)
    FS = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", 12)
except Exception:
    F = FB = FT = FS = ImageFont.load_default()

def rect(r, fill, outline=None, w=1):
    x0, z0, x1, z1 = r
    a, b = P(x0, z1), P(x1, z0)
    d.rectangle([a, b], fill=fill, outline=outline, width=w)

for r in plan["su"]: rect(r, (32, 62, 92))
for r in plan["duzluk"]: rect(r, (118, 110, 96))
for r in plan["rihtim"]: rect(r, (126, 118, 104))
for r in plan["sokak"]: rect(r, (104, 98, 88))
for r in plan["meydan"]: rect(r, (132, 122, 102))
for r in plan["iskele"]: rect(r, (110, 80, 55), (70, 50, 35), 2)
for m in plan["merdiven"]:
    x0, z0, x1, z1 = m["r"]; rect(m["r"], (120, 112, 100))
    for k in range(int(z1 - z0)):
        a, b = P(x0, z0 + k), P(x1, z0 + k); d.line([a, b], fill=(90, 84, 76), width=2)
for r in plan["hazire"]:
    rect(r, (70, 92, 62), (50, 70, 45), 2)
for b in plan["binalar"]:
    shade = 150 + b["kat"] * 18
    rect(b["r"], (shade, shade - 38, shade - 62), (60, 40, 30), 3)
    if "avlu" in b: rect(b["avlu"], (138, 128, 110), (60, 40, 30), 2)
    x0, z0, x1, z1 = b["r"]; cx, cz = (x0 + x1) / 2, (z0 + z1) / 2
    if "avlu" in b: cz = z1 - 1.2
    d.text(P(cx, cz), b["ad"] + "  ·  " + str(b["kat"]) + " kat", font=FB, fill=(30, 20, 14), anchor="mm", stroke_width=3, stroke_fill=(225, 205, 180))
# kule
k = plan["kule"]; a, b = P(k["x"] - k["r"], k["z"] + k["r"]), P(k["x"] + k["r"], k["z"] - k["r"])
d.ellipse([a, b], fill=(170, 160, 148), outline=(70, 60, 50), width=4); d.text(P(k["x"], k["z"]), "Galata\nKulesi", font=FB, fill=(30, 25, 20), anchor="mm", align="center")
# gemi
g = plan["gemi"]; rect([g["x"] - g["boy"] / 2, g["z"] - g["en"] / 2, g["x"] + g["boy"] / 2, g["z"] + g["en"] / 2], (58, 62, 70), (25, 25, 30), 3)
d.text(P(g["x"], g["z"] - 2), "Savaş gemisi", font=FB, fill=(220, 225, 235), anchor="mm")
# projektör taraması
cx, cz = g["x"], g["z"] + 2
for ang in (-35, -15, 5, 25):
    a1, a2 = math.radians(ang - 4), math.radians(ang + 4); L = 40
    pts = [P(cx, cz), P(cx + math.sin(a1) * L, cz + math.cos(a1) * L), P(cx + math.sin(a2) * L, cz + math.cos(a2) * L)]
    d.polygon(pts, fill=(220, 235, 255, 18))
# kafes
for r in plan["kafes"]: rect(r, (60, 60, 64), (200, 200, 210), 2)
# hazire servileri
for (x, z) in [(0, 23), (2, 27), (5, 24), (-1, 30), (7, 30), (4, 32), (8, 22)]:
    a, b = P(x - 1, z + 1), P(x + 1, z - 1); d.ellipse([a, b], fill=(34, 70, 40), outline=(20, 45, 25))
# çeşme
a, b = P(-20.2, 1.2), P(-17.8, -1.2); d.ellipse([a, b], fill=(90, 130, 160), outline=(200, 200, 200), width=2)

icon = {"f": (130, 80, 45), "s": (165, 120, 70), "a": (120, 85, 50), "b": (90, 90, 95), "t": (180, 70, 50), "c": (190, 170, 120), "l": (255, 205, 90), "h": (215, 190, 90), "k": (105, 70, 45)}
for kind, pts in plan["esya"].items():
    for p in pts:
        if kind == "i":
            d.line([P(*p[0]), P(*p[1])], fill=(230, 230, 230), width=2)
            for t in (0.25, 0.5, 0.75):
                x = p[0][0] + (p[1][0] - p[0][0]) * t; z = p[0][1] + (p[1][1] - p[0][1]) * t
                a, b = P(x - 0.3, z + 0.4), P(x + 0.3, z - 0.4); d.rectangle([a, b], fill=(200, 210, 230))
            continue
        x, z = p; c = icon[kind]
        if kind in ("f", "h"): d.ellipse([P(x - .7, z + .7), P(x + .7, z - .7)], fill=c, outline=(40, 30, 20))
        elif kind == "l":
            d.ellipse([P(x - 4, z + 4), P(x + 4, z - 4)], fill=(255, 210, 110, 34))
            d.ellipse([P(x - .45, z + .45), P(x + .45, z - .45)], fill=c, outline=(80, 60, 20))
        elif kind == "a": d.rectangle([P(x - 1.6, z + .9), P(x + 1.6, z - .9)], fill=c, outline=(40, 30, 20), width=2)
        elif kind == "b": d.rectangle([P(x - 2.2, z + .45), P(x + 2.2, z - .45)], fill=c, outline=(200, 200, 200), width=1)
        elif kind == "t": d.rectangle([P(x - 1.5, z + .8), P(x + 1.5, z - .8)], fill=c, outline=(250, 230, 200), width=1)
        elif kind == "k": d.ellipse([P(x - 2.4, z + 1), P(x + 2.4, z - 1)], fill=c, outline=(40, 30, 20), width=2)
        else: d.rectangle([P(x - .6, z + .6), P(x + .6, z - .6)], fill=c, outline=(40, 30, 20))

for x, z, t in plan["saklanma"]:
    d.rectangle([P(x - .9, z + .9), P(x + .9, z - .9)], outline=(90, 230, 110), width=3)
for path in plan["devriye"]:
    pts = [P(*p) for p in path] + ([P(*path[0])] if len(path) > 2 else [])
    for i in range(len(pts) - 1):
        (ax, ay), (bx, by) = pts[i], pts[i + 1]; L = math.hypot(bx - ax, by - ay); n = int(L / 14)
        for k2 in range(0, n, 2):
            t0, t1 = k2 / n, min(1, (k2 + 1) / n)
            d.line([(ax + (bx - ax) * t0, ay + (by - ay) * t0), (ax + (bx - ax) * t1, ay + (by - ay) * t1)], fill=(230, 90, 80), width=2)
tcol = {"n": (225, 70, 60), "d": (255, 150, 40), "c": (200, 60, 200), "t": (150, 150, 160), "s": (30, 30, 30)}
for x, z, yaw, t in plan["muhafiz"]:
    a = math.radians(yaw); L = 9
    cone = [P(x, z)] + [P(x + math.sin(a + o) * L, z + math.cos(a + o) * L) for o in [math.radians(v) for v in range(-30, 31, 10)]]
    d.polygon(cone, fill=(240, 80, 60, 40))
    d.ellipse([P(x - .8, z + .8), P(x + .8, z - .8)], fill=tcol[t], outline=(255, 255, 255), width=2)
for x, z, t in plan["etkilesim"]:
    d.regular_polygon((P(x, z), 9), 4, rotation=45, fill=(255, 215, 60), outline=(60, 40, 10))
    right = x > 22
    tx = P(x, z)[0] + (-12 if right else 12)
    d.text((tx, P(x, z)[1]), t, font=FS, fill=(255, 240, 190), stroke_width=2, stroke_fill=(20, 20, 20), anchor="rm" if right else "lm")
for x, z in plan["baslangic"]:
    d.ellipse([P(x - 1.4, z + 1.4), P(x + 1.4, z - 1.4)], fill=(90, 170, 255), outline=(255, 255, 255), width=3)
    d.text((P(x, z)[0] + 30, P(x, z)[1]), "BAŞLANGIÇ (Haldun, Leyla, Hilmi)", font=FB, fill=(160, 210, 255), anchor="lm", stroke_width=2, stroke_fill=(10, 10, 20))
for x, z in plan["cikis"]:
    d.ellipse([P(x - 1.4, z + 1.4), P(x + 1.4, z - 1.4)], fill=(90, 220, 110), outline=(255, 255, 255), width=3)
# ızgara (10 m)
for gx in range(-30, 39, 10): d.line([P(gx, Z1), P(gx, Z0)], fill=(255, 255, 255, 18))
for gz in range(-30, 35, 10): d.line([P(X0, gz), P(X1, gz)], fill=(255, 255, 255, 18))
d.text(P(X0 + 1, Z1 - 1), "Chapter 1 v2 · Galata'nın Gecesi · kroki", font=FT, fill=(245, 190, 80))
d.text(P(X0 + 1, Z1 - 3.2), "76 × 70 m (eski harita 100 × 92 m)  ·  1 kare = 10 m  ·  kuzey yukarı", font=F, fill=(220, 215, 200))
d.text(P(-19.5, -4.5), "ÇEŞMELİ MEYDAN", font=FB, fill=(40, 30, 20), anchor="mm", stroke_width=3, stroke_fill=(210, 195, 170))
d.text(P(-36, -21), "RIHTIM", font=FB, fill=(40, 30, 20)); d.text(P(-36, -16.5), "Rıhtım caddesi", font=FS, fill=(30, 25, 20))
d.text(P(12, 33), "KULEDİBİ DÜZLÜĞÜ (5 m yukarıda)", font=FB, fill=(40, 30, 20))
d.text(P(-1, 33.3), "Hazire (servili)", font=FS, fill=(220, 240, 220))
d.text(P(-10.5, 2), "Ana yokuş", font=FS, fill=(30, 25, 20))
# açıklama
ly = (Z1 - Z0) * S + 12
items = [((90,170,255),"o","Başlangıç"),((90,220,110),"o","Çıkış / sığınak"),((225,70,60),"o","Muhafız + görüş"),((255,150,40),"o","Dikkatli"),((200,60,200),"o","Çavuş (yoklama)"),
         ((150,150,160),"o","Tembel"),((30,30,30),"o","Subay"),((230,90,80),"-","Devriye yolu"),((90,230,110),"[]","Saklanma yeri"),((255,215,60),"<>","Etkileşim / hedef"),
         ((255,205,90),"o","Fener (ışık)"),((130,80,45),"o","Fıçı"),((165,120,70),"[]","Sandık"),((120,85,50),"[]","El arabası"),((90,90,95),"[]","Barikat"),((180,70,50),"[]","Tezgâh"),((230,230,230),"-","Çamaşır ipi")]
for i, (c, sh, t) in enumerate(items):
    x = 20 + (i % 6) * 225; y = ly + (i // 6) * 34
    if sh == "o": d.ellipse([x, y, x + 18, y + 18], fill=c, outline=(255, 255, 255))
    elif sh == "-": d.line([x, y + 9, x + 22, y + 9], fill=c, width=4)
    elif sh == "<>": d.regular_polygon((x + 9, y + 9, 9), 4, rotation=45, fill=c)
    else: d.rectangle([x, y, x + 18, y + 18], fill=c if sh != "[]" or c != (90,230,110) else None, outline=c if c == (90,230,110) else (40,30,20), width=3 if c == (90,230,110) else 1)
    d.text((x + 28, y + 9), t, font=F, fill=(230, 225, 210), anchor="lm")
out = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "konsept", "ch1-v2-kroki.png")
img.save(out); print(out, img.size)
