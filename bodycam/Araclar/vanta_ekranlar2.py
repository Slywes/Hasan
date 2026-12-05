# Operasyon merkezi ekranları v2 (gerçekçi): Natural Earth (kamu malı) bölge/dünya haritası, İHA termal yayını + HUD,
# operasyon panosu (tim durum kartları, tehdit göstergesi, iletişim günlüğü), yüz tanıma, 2×2 CCTV ızgarası.
import json, math, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageOps
S = "/tmp/claude-0/-home-user-Hasan/57397860-458e-5bcc-8acd-174b221836c9/scratchpad/"
NE = S + "ne/"; OUT = "/home/user/Hasan/bodycam/Assets/Vanta/Dokular/ekran/"; R = "/home/user/Hasan/bodycam/research_notes/Hikaye/pier9_blender/"
F = S + "fontlar/"; os.makedirs(OUT, exist_ok=True)
W, H = 1920, 1080
def ft(ad, b): return ImageFont.truetype(F + ad if not ad.startswith("/") else ad, b)
RAJ = lambda b: ft("Rajdhani-Bold.ttf", b); MONO = lambda b: ft("/usr/share/fonts/truetype/dejavu/DejaVuSansMono.ttf", b); MONOB = lambda b: ft("/usr/share/fonts/truetype/dejavu/DejaVuSansMono-Bold.ttf", b)
CY, AM, KR, YS, BE, GR = (90, 205, 235), (235, 175, 70), (235, 60, 70), (80, 215, 130), (225, 232, 240), (110, 130, 150)
ZEMIN = (6, 11, 20); PANEL = (11, 19, 32); KENAR = (32, 52, 78)
random.seed(9); rng = np.random.default_rng(9)

def ust_bar(d, baslik, alt=""):
    d.rectangle([0, 0, W, 54], fill=(9, 16, 28)); d.line([(0, 54), (W, 54)], fill=KENAR, width=2)
    d.text((22, 9), baslik, font=RAJ(34), fill=BE); d.text((22 + d.textlength(baslik, font=RAJ(34)) + 18, 18), alt, font=MONO(18), fill=GR)
    d.text((W - 22, 16), "VANTA OPS // PIER 9    21:47:%02dZ    CLASSIFIED: VANTA-RESTRICTED" % random.randint(0, 59), font=MONO(18), fill=GR, anchor="ra")
def panel(d, x0, y0, x1, y1, baslik=None):
    d.rounded_rectangle([x0, y0, x1, y1], radius=8, fill=PANEL, outline=KENAR, width=2)
    if baslik: d.text((x0 + 14, y0 + 8), baslik, font=RAJ(24), fill=(150, 180, 210)); d.line([(x0 + 10, y0 + 38), (x1 - 10, y0 + 38)], fill=KENAR)
def parla(im, katman):   # ışıma (glow): bulanık kopya ekle
    g = katman.filter(ImageFilter.GaussianBlur(6)); return Image.composite(katman, Image.blend(im, Image.eval(g, lambda v: v), 0.0), katman.convert("L").point(lambda v: 255 if v > 10 else 0))

# ---------------------------------------------------------------- Natural Earth harita çizici
LAND = json.load(open(NE + "ne_50m_land.geojson")); SINIR = json.load(open(NE + "ne_50m_admin_0_boundary_lines_land.geojson"))
def halkalar(geo):
    for f in geo["features"]:
        g = f["geometry"]; t = g["type"]; c = g["coordinates"]
        polys = [c] if t in ("Polygon", "LineString") else c
        for p in polys:
            if t == "Polygon" or t == "MultiPolygon":
                for ring in p: yield ring
            else: yield p
def harita(ad, baslik, lon0, lon1, lat0, lat1, noktalar, rotalar, halka_merkez=None):
    im = Image.new("RGB", (W, H), (4, 9, 17)); d = ImageDraw.Draw(im)
    x0, y0, x1, y1 = 0, 56, W - 420, H
    k = math.cos(math.radians((lat0 + lat1) / 2))
    def P(lon, lat): return (x0 + (lon - lon0) / (lon1 - lon0) * (x1 - x0), y1 - (lat - lat0) / (lat1 - lat0) * (y1 - y0))
    for ring in halkalar(LAND):
        if not any(lon0 - 5 < p[0] < lon1 + 5 and lat0 - 5 < p[1] < lat1 + 5 for p in ring[::5]): continue
        d.polygon([P(*p) for p in ring], fill=(13, 30, 44), outline=(70, 160, 200))
    for ring in halkalar(SINIR):
        pts = [P(*p) for p in ring]
        for i in range(0, len(pts) - 1, 2): d.line([pts[i], pts[i + 1]], fill=(60, 90, 110), width=1)
    for lon in range(int(lon0), int(lon1) + 1, 2):
        d.line([P(lon, lat0), P(lon, lat1)], fill=(16, 32, 48)); d.text((P(lon, lat0)[0] + 3, y1 - 22), f"{lon}°E", font=MONO(13), fill=(70, 95, 120))
    for lat in range(int(lat0), int(lat1) + 1, 2):
        d.line([P(lon0, lat), P(lon1, lat)], fill=(16, 32, 48)); d.text((x0 + 4, P(lon0, lat)[1] - 16), f"{lat}°N", font=MONO(13), fill=(70, 95, 120))
    if halka_merkez:
        cx, cy = P(*halka_merkez)
        for r in (60, 130, 220): d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=(40, 120, 160), width=1)
    for (a, b, renk, ad_) in rotalar:   # kavisli rota (ikinci derece Bezier), kesikli
        (ax, ay), (bx, by) = P(*a), P(*b); mx, my = (ax + bx) / 2, (ay + by) / 2 - abs(bx - ax) * 0.25
        pts = [((1 - t) ** 2 * ax + 2 * (1 - t) * t * mx + t * t * bx, (1 - t) ** 2 * ay + 2 * (1 - t) * t * my + t * t * by) for t in np.linspace(0, 1, 60)]
        for i in range(0, 59, 2): d.line([pts[i], pts[i + 1]], fill=renk, width=2)
        d.text(pts[30], ad_, font=MONO(14), fill=renk)
    for (lon, lat, ad_, renk, tip) in noktalar:
        x, y = P(lon, lat)
        if tip == "us": d.rectangle([x - 9, y - 9, x + 9, y + 9], outline=renk, width=3); d.line([(x - 15, y), (x + 15, y)], fill=renk); d.line([(x, y - 15), (x, y + 15)], fill=renk)
        elif tip == "hedef": d.polygon([(x, y - 11), (x + 11, y), (x, y + 11), (x - 11, y)], outline=renk, width=3)
        else: d.ellipse([x - 7, y - 7, x + 7, y + 7], fill=renk)
        d.rounded_rectangle([x + 14, y - 13, x + 22 + d.textlength(ad_, font=MONOB(15)), y + 11], radius=3, fill=(6, 12, 22), outline=renk)
        d.text((x + 18, y - 10), ad_, font=MONOB(15), fill=renk)
    # yan panel
    panel(d, W - 410, 66, W - 10, H - 10, "AKTİF İZLER / ACTIVE TRACKS")
    for i, (lon, lat, ad_, renk, tip) in enumerate(noktalar[:16]):
        y = 120 + i * 52; d.ellipse([W - 392, y + 6, W - 380, y + 18], fill=renk)
        d.text((W - 370, y), ad_, font=MONOB(17), fill=BE); d.text((W - 370, y + 22), f"{lat:.3f}N {lon:.3f}E  · {random.choice(['VERIFIED','TRACKING','STATIC','UPDATED 2m'])}", font=MONO(14), fill=GR)
    ust_bar(d, baslik, "GEOINT · NATURAL EARTH BASEMAP"); im.save(OUT + ad + ".png")

NOK = [(27.13, 38.42, "PIER 9 / VANTA HQ", CY, "us"), (27.05, 38.35, "RIHTIM 7", AM, "nokta"), (26.6, 38.7, "MV KESTREL BAY", KR, "hedef"),
       (29.0, 41.0, "KALEKAPI", AM, "nokta"), (23.6, 37.9, "VILLA SERRAT", KR, "hedef"), (35.9, 34.4, "KAL'AT SEFID", AM, "nokta"),
       (33.4, 35.1, "BRAVO RELAY", CY, "nokta"), (31.2, 36.9, "UAV-3 ORBIT", YS, "nokta"), (25.1, 35.3, "HALBERD CELL?", KR, "hedef"),
       (32.5, 37.8, "SIGINT NODE 4", YS, "nokta"), (28.3, 36.8, "PATROL BOAT", CY, "nokta"), (34.8, 32.1, "LIAISON", GR, "nokta")]
ROT = [((27.13, 38.42), (23.6, 37.9), KR, "HALBERD — SERRAT"), ((35.9, 34.4), (27.13, 38.42), AM, "EXFIL 2014"), ((26.6, 38.7), (25.1, 35.3), KR, "KESTREL TRACK")]
harita("harita1", "THEATRE MAP — EASTERN MEDITERRANEAN", 21.0, 38.0, 31.0, 42.5, NOK, ROT, (27.13, 38.42))
DUNYA = [(27.13, 38.42, "PIER 9 (HQ)", CY, "us"), (-0.12, 51.5, "LONDON DESK", YS, "nokta"), (-74.0, 40.7, "NEW YORK DESK", YS, "nokta"),
         (55.3, 25.2, "DUBAI DESK", YS, "nokta"), (103.8, 1.35, "SINGAPORE DESK", YS, "nokta"), (13.4, 52.5, "BERLIN LIAISON", GR, "nokta"),
         (2.35, 48.85, "PARIS LIAISON", GR, "nokta"), (139.7, 35.7, "TOKYO LIAISON", GR, "nokta"), (18.4, -33.9, "CAPE TOWN", GR, "nokta")]
harita("harita2", "GLOBAL NETWORK — VANTA DESKS", -100.0, 150.0, -45.0, 70.0, DUNYA, [((27.13, 38.42), (p[0], p[1]), CY, "") for p in DUNYA[1:5]])

# ---------------------------------------------------------------- İHA termal yayını + HUD
def iha(ad, kaynak, etiket):
    k = Image.open(kaynak).convert("L").resize((W, H)); a = np.asarray(k).astype(float)
    a = np.clip((a - a.mean()) * 1.6 + 110, 0, 255); a = a + rng.normal(0, 7, a.shape)
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.8)).convert("RGB"); d = ImageDraw.Draw(im)
    c = (W // 2, H // 2); g = (235, 240, 235)
    for r in (30, 90): d.ellipse([c[0] - r, c[1] - r, c[0] + r, c[1] + r], outline=g, width=2)
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)): d.line([(c[0] + dx * 40, c[1] + dy * 40), (c[0] + dx * 160, c[1] + dy * 160)], fill=g, width=2)
    for sx, sy in ((1, 1), (1, -1), (-1, 1), (-1, -1)):
        bx, by = c[0] + sx * 520, c[1] + sy * 300; d.line([(bx, by), (bx - sx * 60, by)], fill=g, width=3); d.line([(bx, by), (bx, by - sy * 60)], fill=g, width=3)
    for i in range(-10, 11):   # pusula şeridi
        x = c[0] + i * 70; d.line([(x, 70), (x, 85 if i % 2 else 95)], fill=g, width=2)
        if i % 2 == 0: d.text((x, 100), f"{(214 + i * 5) % 360:03d}", font=MONO(16), fill=g, anchor="mt")
    for j, (et, v) in enumerate((("ALT", "1,240 FT AGL"), ("SPD", "62 KT"), ("HDG", "214°"), ("ZOOM", "x18 WFOV"), ("MODE", "IR WHITE-HOT"))):
        d.text((40, 220 + j * 34), f"{et:5}{v}", font=MONOB(20), fill=g)
    d.text((40, H - 90), f"TGT 38°25'12\"N 027°07'48\"E   SLANT RNG 1.84 KM   {etiket}", font=MONOB(20), fill=g)
    d.text((W - 40, H - 90), "UAV-3 // FEED 02   REC ●", font=MONOB(20), fill=(250, 80, 80), anchor="ra"); im.save(OUT + ad + ".png")
for i, f in enumerate(("kampus_test.png", "arka_test.png")):
    yol = S + "p9_" + f
    if os.path.exists(yol): iha(f"iha{i+1}", yol, "PIER 9 COMPOUND" if i == 0 else "HARBOUR / RIHTIM")

# ---------------------------------------------------------------- operasyon panosu
def pano(ad):
    im = Image.new("RGB", (W, H), ZEMIN); d = ImageDraw.Draw(im); ust_bar(d, "OPERATIONS DASHBOARD", "ECHO TEAM · OP 'CHAIN OF CUSTODY'")
    panel(d, 20, 74, 470, 420, "THREAT LEVEL")   # tehdit göstergesi (yay)
    cx, cy, r = 245, 300, 150
    for i, renk in enumerate((YS, YS, AM, AM, KR)): d.arc([cx - r, cy - r, cx + r, cy + r], 180 + i * 36, 180 + (i + 1) * 36 - 3, fill=renk, width=22)
    ang = math.radians(180 + 0.72 * 180); d.line([(cx, cy), (cx + math.cos(ang) * 120, cy + math.sin(ang) * 120)], fill=BE, width=5)
    d.text((cx, cy + 40), "ELEVATED", font=RAJ(44), fill=AM, anchor="mm"); d.text((cx, cy + 82), "LEVEL 4 / 5", font=MONO(18), fill=GR, anchor="mm")
    panel(d, 490, 74, 1430, 420, "ECHO TEAM — STATUS")
    tim = [("ECHO-1", "D. AKSOY 'DUSTY'", 92, "ON STATION"), ("ECHO-2", "M. HALE", 88, "ON STATION"), ("ECHO-3", "L. NOVAK", 104, "MOVING"),
           ("ECHO-4", "T. WIŚNIEWSKI", 76, "OVERWATCH"), ("ECHO-5", "S. MORA", 81, "COMMS"), ("ECHO-6", "R. OKAFOR", 97, "MOVING")]
    for i, (cs, ad_, nb, dr) in enumerate(tim):
        x = 505 + (i % 3) * 308; y = 122 + (i // 3) * 145
        d.rounded_rectangle([x, y, x + 296, y + 132], radius=6, fill=(14, 25, 42), outline=(40, 70, 100))
        d.text((x + 12, y + 8), cs, font=RAJ(28), fill=CY); d.text((x + 12, y + 40), ad_, font=MONO(15), fill=BE)
        d.text((x + 12, y + 66), f"HR {nb} bpm", font=MONOB(18), fill=YS if nb < 100 else AM); d.text((x + 150, y + 66), dr, font=MONOB(15), fill=AM if dr == "MOVING" else GR)
        pts = [(x + 12 + j * 9, y + 112 - (14 if j % 7 == 3 else 2 if j % 7 == 4 else 0) - random.randint(0, 3)) for j in range(31)]; d.line(pts, fill=KR, width=2)
    panel(d, 1450, 74, 1900, 420, "ACTIVE OPERATIONS")
    for i, (op, du, rn) in enumerate((("CHAIN OF CUSTODY", "IN PROGRESS", AM), ("DEAD WEIGHT", "PLANNING", GR), ("NIGHTJAR", "MONITOR", CY), ("ORCHID", "CLOSED", GR), ("TIDEWATER", "STANDBY", GR))):
        y = 124 + i * 56; d.text((1466, y), op, font=RAJ(26), fill=BE); d.text((1884, y + 4), du, font=MONOB(16), fill=rn, anchor="ra"); d.line([(1466, y + 42), (1884, y + 42)], fill=KENAR)
    panel(d, 20, 440, 940, 1060, "COMMS LOG")
    log = ["21:41:07  ECHO-1  >  OVERWATCH: eyes on the target house, two lights on the ground floor.", "21:41:31  OVERWATCH  >  Copy. Thermal shows three, repeat three, inside.",
           "21:42:02  ECHO-3  >  Back door is chained. Moving to breach on the north side.", "21:42:15  TOC  >  ECHO, you are cleared hot on my mark. Hold for the warrant confirmation.",
           "21:42:49  LEGAL  >  Warrant confirmed. Case 4471-B.", "21:43:10  ECHO-1  >  Stacking up. Thirty seconds.", "21:43:12  UAV-3  >  Vehicle approaching from the west, no plates.",
           "21:43:30  TOC  >  ECHO-4, watch that car.", "21:43:44  ECHO-4  >  Copy. On it.", "21:44:02  ECHO-1  >  Breach, breach, breach."]
    for i, l in enumerate(log): d.text((40, 492 + i * 54), l, font=MONO(17), fill=BE if "ECHO" in l[10:18] else (GR if "LEGAL" in l else CY))
    panel(d, 960, 440, 1900, 1060, "NETWORK / SIGINT ACTIVITY")
    for k, renk in enumerate((CY, AM, YS)):
        y = 650 + k * 90; pts = []
        for x in range(980, 1880, 10): y += random.randint(-14, 14); y = max(500, min(1040, y)); pts.append((x, y))
        d.line(pts, fill=renk, width=3)
    im.save(OUT + ad + ".png")
pano("pano")

# ---------------------------------------------------------------- yüz tanıma (köşk çekiminden kırpılmış yüzler)
def yuz(ad):
    im = Image.new("RGB", (W, H), ZEMIN); d = ImageDraw.Draw(im); ust_bar(d, "FACIAL RECOGNITION — PAVILION CAM 02", "WATCHLIST MATCHING")
    kaynak = R + "yakin/yakin_kosk.png"
    if os.path.exists(kaynak):
        k = Image.open(kaynak).convert("RGB"); kare = k.crop((700, 640, 1260, 1000)).resize((1100, 707)); im.paste(kare, (20, 74)); d = ImageDraw.Draw(im)
        for (fx, fy, s) in ((825, 742, 44), (870, 742, 44), (985, 752, 44), (1082, 738, 44), (1162, 758, 44)):
            px = 20 + (fx - 700) * 1100 / 560; py = 74 + (fy - 640) * 707 / 360; ss = s * 1100 / 560
            d.rectangle([px - ss / 2, py - ss / 2, px + ss / 2, py + ss / 2], outline=YS, width=3)
        for i, (fx, fy) in enumerate(((825, 742), (870, 742), (985, 752), (1082, 738))):
            y = 90 + i * 240; yuz_k = k.crop((fx - 22, fy - 26, fx + 22, fy + 26)).resize((180, 212), Image.NEAREST).filter(ImageFilter.GaussianBlur(1.2))
            panel(d, 1150, y - 16, 1900, y + 214); im.paste(yuz_k, (1166, y)); d = ImageDraw.Draw(im)
            skor = random.choice([41, 63, 87, 96]); renk = KR if skor > 90 else AM if skor > 80 else GR
            d.text((1370, y + 10), f"SUBJECT {i+1:02d}", font=RAJ(30), fill=BE); d.text((1370, y + 52), f"MATCH {skor}%", font=RAJ(40), fill=renk)
            d.text((1370, y + 104), random.choice(["WATCHLIST: NONE", "WATCHLIST: VISITOR", "WATCHLIST: HALBERD (POSS.)", "STAFF: VERIFIED"]), font=MONOB(17), fill=renk)
            d.text((1370, y + 136), f"CONF {skor - 5}–{min(99, skor + 3)}  ·  FRAME 18{random.randint(100,999)}", font=MONO(15), fill=GR)
    im.save(OUT + ad + ".png")
yuz("yuz")

# ---------------------------------------------------------------- 2×2 CCTV ızgarası
def cctv_izgara(ad, kaynaklar):
    im = Image.new("RGB", (W, H), (0, 0, 0)); d = ImageDraw.Draw(im)
    for i, (f, et) in enumerate(kaynaklar):
        if not os.path.exists(f): continue
        k = Image.open(f).convert("L").resize((W // 2 - 4, H // 2 - 4)); a = np.asarray(k).astype(float) * 0.9 + rng.normal(0, 9, (H // 2 - 4, W // 2 - 4)); a[::3] *= 0.9
        im.paste(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).convert("RGB"), ((i % 2) * W // 2 + 2, (i // 2) * H // 2 + 2)); d = ImageDraw.Draw(im)
        x, y = (i % 2) * W // 2 + 16, (i // 2) * H // 2 + 12
        d.text((x, y), f"CAM {i*3+4:02d}  {et}", font=MONOB(22), fill=BE); d.text((x + W // 2 - 40, y), "● REC", font=MONOB(20), fill=KR, anchor="ra")
        d.text((x, y + H // 2 - 50), "2026-12-04  21:%02d:%02d" % (random.randint(30, 59), random.randint(0, 59)), font=MONO(18), fill=BE)
    im.save(OUT + ad + ".png")
cctv_izgara("cctv_izgara", [(R + "sokak.png", "STREET NORTH"), (R + "yakin/yakin_kosk.png", "PAVILION"), (S + "p9_arka_test.png", "HARBOUR"), (S + "p9_kampus_test.png", "ROOF / COMPOUND")])
print("ok")
