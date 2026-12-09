# Operasyon merkezi ekran içerikleri (ışıma dokusu olarak): taktik harita, veri tabloları, grafikler, CCTV, VANTA bekleme ekranı.
import numpy as np, random, glob, os
from PIL import Image, ImageDraw, ImageFont, ImageFilter
OUT = "/home/user/Hasan/bodycam/Assets/Vanta/Dokular/ekran/"; os.makedirs(OUT, exist_ok=True)
F = "/tmp/claude-0/-home-user-Hasan/57397860-458e-5bcc-8acd-174b221836c9/scratchpad/fontlar/"
mono = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSansMono.ttf", 18); mono_k = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSansMono.ttf", 13)
baslik = ImageFont.truetype(F + "Rajdhani-Bold.ttf", 30); cinzel = ImageFont.truetype("/root/.fonts/Cinzel.ttf", 42)
random.seed(5); rng = np.random.default_rng(5)
W, H = 1600, 900
MAVI, CYAN, AMBER, KIRMIZI, YESIL = (40, 120, 200), (80, 210, 230), (230, 170, 60), (230, 50, 60), (70, 210, 120)
def cerceve(d, t):
    d.rectangle([0, 0, W - 1, 44], fill=(10, 22, 40)); d.text((16, 6), t, font=baslik, fill=(170, 200, 230))
    d.text((W - 16, 10), "VANTA // OPS  " + "%02d:%02d:%02d Z" % (21, random.randint(0, 59), random.randint(0, 59)), font=mono, fill=(120, 150, 180), anchor="ra")
def harita(ad, ad_t):
    im = Image.new("RGB", (W, H), (4, 10, 20)); d = ImageDraw.Draw(im)
    n = rng.random((90, 160)); n = np.asarray(Image.fromarray((n * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC).filter(ImageFilter.GaussianBlur(40))).astype(float)
    kara = n > np.percentile(n, 55)
    a = np.asarray(im).copy(); a[kara] = (14, 34, 52); im = Image.fromarray(a); d = ImageDraw.Draw(im)
    e = np.asarray(Image.fromarray((kara * 255).astype(np.uint8)).filter(ImageFilter.FIND_EDGES)) > 0
    a = np.asarray(im).copy(); a[e] = (60, 150, 200); im = Image.fromarray(a); d = ImageDraw.Draw(im)
    for x in range(0, W, 80): d.line([(x, 44), (x, H)], fill=(18, 40, 60))
    for y in range(44, H, 80): d.line([(0, y), (W, y)], fill=(18, 40, 60))
    for i in range(14):
        x, y = random.randint(80, W - 80), random.randint(100, H - 60); c = random.choice([CYAN, AMBER, KIRMIZI, YESIL])
        d.ellipse([x - 7, y - 7, x + 7, y + 7], outline=c, width=3); d.text((x + 12, y - 9), random.choice(["ECHO-1", "BRAVO", "TGT-07", "VSL KESTREL", "UAV-3", "SAFEHOUSE", "PIER 9", "CHK-2"]), font=mono_k, fill=c)
    for _ in range(3):
        pts = [(random.randint(100, W - 100), random.randint(100, H - 100)) for _ in range(4)]; d.line(pts, fill=AMBER, width=2)
    cerceve(d, ad_t); im.save(OUT + ad + ".png")
def veri(ad, ad_t):
    im = Image.new("RGB", (W, H), (5, 10, 18)); d = ImageDraw.Draw(im); cerceve(d, ad_t)
    for r in range(28):
        y = 64 + r * 29; c = random.choice([(150, 170, 190)] * 5 + [AMBER, KIRMIZI, YESIL])
        d.text((20, y), f"{random.randint(1000,9999)}-{random.choice('ABCDEFGH')}{random.randint(10,99)}  {random.choice(['INTERCEPT','SIGINT','HUMINT','FININT','GEOINT','OSINT'])}  "
                        f"{random.choice(['VELLMAR','KALEKAPI','SERRAT','KALAT SEFID','PIER 9','RIHTIM 7'])}  {random.randint(10,99)}.{random.randint(100,999)}N  {random.choice(['ACTIVE','PENDING','VERIFIED','FLAGGED','ARCHIVED'])}", font=mono, fill=c)
    im.save(OUT + ad + ".png")
def grafik(ad, ad_t):
    im = Image.new("RGB", (W, H), (5, 10, 18)); d = ImageDraw.Draw(im); cerceve(d, ad_t)
    for k, c in enumerate((CYAN, AMBER, YESIL)):
        y = 300 + k * 160; pts = []
        for x in range(40, W - 40, 12): y += random.randint(-18, 18); y = max(80, min(H - 40, y)); pts.append((x, y))
        d.line(pts, fill=c, width=3)
    for i in range(12):
        h = random.randint(40, 200); d.rectangle([60 + i * 120, H - 40 - h, 140 + i * 120, H - 40], outline=MAVI, width=2)
    im.save(OUT + ad + ".png")
def cctv(ad, kaynak, etiket):
    k = Image.open(kaynak).convert("L").resize((W, H)); k = Image.merge("RGB", (k, k, k)); a = np.asarray(k).astype(float)
    a = a * 0.85 + rng.normal(0, 10, a.shape); a[::3] *= 0.85; im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)); d = ImageDraw.Draw(im)
    d.text((20, 16), f"CAM {random.randint(1,40):02d}  {etiket}", font=baslik, fill=(240, 240, 240)); d.text((W - 20, 16), "REC ●  2026-12-04 21:%02d:%02d" % (random.randint(0, 59), random.randint(0, 59)), font=mono, fill=(240, 60, 60), anchor="ra")
    im.save(OUT + ad + ".png")
def bekleme(ad):
    im = Image.new("RGB", (W, H), (6, 14, 30)); d = ImageDraw.Draw(im)
    m = Image.open("/home/user/Hasan/bodycam/Assets/Vanta/Logo/VANTA_Amblem_seffaf.png").convert("RGBA").resize((520, 520)); im.paste(m, (W // 2 - 260, 120), m)
    d.text((W // 2, 700), "V A N T A", font=cinzel, fill=(200, 165, 90), anchor="mm"); d.text((W // 2, 760), "OPERATIONS CENTER — PIER 9", font=baslik, fill=(150, 170, 200), anchor="mm")
    im.save(OUT + ad + ".png")
harita("harita1", "THEATRE MAP — VELLMAR HARBOUR"); harita("harita2", "REGIONAL OVERVIEW — EASTERN MED")
veri("veri1", "SIGNALS FEED"); veri("veri2", "CASE FILES — ACTIVE"); grafik("grafik1", "NETWORK TRAFFIC / ANOMALY")
R = "/home/user/Hasan/bodycam/research_notes/Hikaye/pier9_blender/"
for i, (f, e) in enumerate([("sokak.png", "STREET N"), ("yakin/yakin_kosk.png", "PAVILION"), ("sokak.png", "GATE 2")]):
    if os.path.exists(R + f): cctv(f"cctv{i+1}", R + f, e)
bekleme("bekleme"); print("ok", sorted(os.listdir(OUT)))
