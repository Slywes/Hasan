"""VANTA açılış sinematiğinin sonu: kanlı VANTA logosu → "6 YEARS EARLIER" → kum fırtınası (prologa geçiş).
Kan akışı kareleri: kanli_logo.py (tohum 11) t=0..1 → <logo_klasoru>/logo_<t>.png
python3 acilis_son.py <logo_klasoru> <cikti.mp4>"""
import sys, os, glob, math, subprocess
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from scipy import ndimage as nd
LK, OUT = sys.argv[1], sys.argv[2]
W, H, FPS = 1920, 1080, 24
FD = "/home/user/Hasan/bodycam/Assets/Vanta/Font/"
SURE = 14.0; N = int(SURE * FPS)
rng = np.random.default_rng(7)
def dur(t, a, b): return float(np.clip((t - a) / (b - a), 0, 1))
def yum(x): return x * x * (3 - 2 * x)

# ---- logo kareleri (kan akışı t: 0..1)
LOGO = [(float(os.path.basename(p)[5:-4]), Image.open(p).convert("RGBA")) for p in sorted(glob.glob(os.path.join(LK, "logo_*.png")))]
LOGO.sort(key=lambda x: x[0])
def logo_t(t):
    ts = [a for a, _ in LOGO]; i = int(np.clip(np.searchsorted(ts, t) - 1, 0, len(ts) - 2)); a, b = LOGO[i], LOGO[i + 1]
    k = float(np.clip((t - a[0]) / max(b[0] - a[0], 1e-6), 0, 1)); return Image.blend(a[1], b[1], k)

# ---- vinyet
yy, xx = np.mgrid[0:H, 0:W]; r = np.hypot((xx - W / 2) / (W / 2), (yy - H / 2) / (H / 2))
VIN = np.clip(1.15 - 0.55 * r ** 1.8, 0, 1)[..., None].astype(np.float32)

# ---- kum dokusu: üç katman, yatay akan fraktal gürültü (bir kez üretilir, kaydırılır)
def fraktal(h, w, olc):
    a = np.zeros((h, w), np.float32)
    for k, s in enumerate(olc):
        n = rng.standard_normal((h // s + 2, w // s + 2)).astype(np.float32)
        a += nd.zoom(n, s, order=3)[:h, :w] * (0.55 ** k)
    a = (a - a.min()) / (a.max() - a.min()); return a
def serit(sy, sx, h=H, w=W * 2):   # rüzgâr yönünde uzamış ince kum şeritleri (ince taneli gürültü, yatay uzun bulanık)
    n = nd.gaussian_filter(rng.standard_normal((h, w)).astype(np.float32), (sy, sx), mode="wrap")
    return (n - n.mean()) / (n.std() + 1e-6)
KUM = [serit(6, 120), serit(2.5, 70), serit(1.2, 35)]
PUS = nd.gaussian_filter(rng.standard_normal((H // 8, W * 2 // 8)).astype(np.float32), (6, 18), mode="wrap"); PUS = nd.zoom((PUS - PUS.mean()) / PUS.std(), 8, order=1)[:H, :W * 2]
KUM_RENK = np.array([0.86, 0.68, 0.45], np.float32)
# uçuşan taneler
TANE = rng.random((2600, 4)).astype(np.float32)   # x, y, hız, boy

# ---- sahne: karanlık beton duvar (normal haritasıyla ışıklanır), üstten süzülen huzme, toz zerreleri
DD = "/home/user/Hasan/bodycam/Assets/Bodycam/Dokular/concrete_wall_008/concrete_wall_008_"
def doku(ad, mod="RGB"):
    im = Image.open(DD + ad).convert(mod); im = im.resize((W // 2, W // 2), Image.LANCZOS)
    t = Image.new(mod, (W, W)); t.paste(im, (0, 0)); t.paste(im, (W // 2, 0)); t.paste(im, (0, W // 2)); t.paste(im, (W // 2, W // 2)); return t.crop((0, 0, W, H))
DUVAR = np.asarray(doku("renk.jpg")).astype(np.float32) / 255 * 0.55
NRM = np.asarray(doku("normal.jpg")).astype(np.float32) / 255 * 2 - 1; NRM[..., 1] *= -1
NRM /= np.linalg.norm(NRM, axis=2, keepdims=True) + 1e-6
TOZ = rng.random((900, 4)).astype(np.float32)
def isik_alani(t, cx):
    # üstten, hafif önden gelen spot: duvarda yumuşak elips + normal haritasından kabartı gölgesi
    lx, ly = cx, -0.25 * H
    dx = (xx - lx) / W; dy = (yy - ly) / H; L = np.stack([-dx, -dy, np.full_like(dx, 0.55)], 2); L /= np.linalg.norm(L, axis=2, keepdims=True)
    lam = np.clip((NRM * L).sum(2), 0, 1) ** 1.5
    kon = np.exp(-(((xx - cx) / (W * 0.24)) ** 2) - ((yy - H * 0.45) / (H * 0.62)) ** 2)    # huzme ayak izi
    return (lam * kon).astype(np.float32), kon.astype(np.float32)
FONT6 = ImageFont.truetype(FD + "Oswald[wght].ttf", 46)
try: FONT6.set_variation_by_axes([300])
except Exception: pass
YAZI6 = "6   Y E A R S   E A R L I E R"

tmp = OUT + "_kare"; os.makedirs(tmp, exist_ok=True)
KARELER = [int(x) for x in os.environ.get("ONIZLE", "").split(",") if x] or range(N)
for f in KARELER:
    t = f / FPS
    img = np.zeros((H, W, 3), np.float32)
    # 1) kanlı logo: 1.0–6.2 sn; kan 1.6–4.6 sn arası akar; yavaş yaklaşma
    if 1.0 <= t < 6.4:
        a = yum(dur(t, 1.0, 2.2)) * (1 - yum(dur(t, 5.4, 6.3)))
        cx = W * (0.36 + 0.28 * yum(dur(t, 1.0, 6.4)))                     # huzme soldan sağa yavaşça kayar
        lam, kon = isik_alani(t, cx)
        img = DUVAR * (0.05 + 2.2 * lam[..., None]) * np.array([1.0, 0.9, 0.8], np.float32) * a
        lg = logo_t(yum(dur(t, 1.6, 4.6)))
        olc = 0.62 * (1.0 + 0.05 * dur(t, 1.0, 6.4)); lw = int(W * olc); lh = int(lg.height * lw / lg.width)
        lg = lg.resize((lw, lh), Image.LANCZOS); px, py = (W - lw) // 2, int(H * 0.5 - lh * 0.36)
        can = Image.new("RGBA", (W, H), (0, 0, 0, 0)); can.alpha_composite(lg, (px, py))
        c = np.asarray(can).astype(np.float32) / 255
        # duvara düşen yumuşak gölge (ışık üstte, kaydıkça gölge karşı yöne kayar)
        gx = int((W / 2 - cx) * 0.06); gy = int(H * 0.035)
        gol = nd.gaussian_filter(np.roll(np.roll(c[..., 3], gy, 0), gx, 1), 14)
        img *= (1 - 0.85 * gol[..., None])
        # logo: ışığın altındaki kısım aydınlık, kenarlar karanlıkta; kanın üstünde gezen parlama
        ay = (0.25 + 1.05 * kon)[..., None]
        par = np.exp(-(((xx - cx) / (W * 0.05)) ** 2)) * 0.5
        renk = c[..., :3] * ay + c[..., :3] * par[..., None] * (c[..., 0:1] > c[..., 1:2] * 1.6)
        img = img * (1 - c[..., 3:] * a) + renk * c[..., 3:] * a
        # huzmede toz zerreleri (hacimsel his)
        hz = np.exp(-(((xx - cx) / (W * 0.16)) ** 2)) * np.clip(1 - yy / H, 0, 1) ** 0.6
        img += hz[..., None] * np.array([0.05, 0.043, 0.034], np.float32) * a
        cz = Image.new("L", (W, H), 0); d = ImageDraw.Draw(cz)
        for x0, y0, v, s0 in TOZ:
            x = (x0 * W + 20 * math.sin(t * 0.7 + y0 * 30)) ; y = (y0 * H + v * 18 * t) % H
            if abs(x - cx) < W * 0.2: d.ellipse([x, y, x + 1 + 2 * s0, y + 1 + 2 * s0], fill=int(90 + 140 * s0))
        m = np.asarray(cz.filter(ImageFilter.GaussianBlur(1.1))).astype(np.float32)[..., None] / 255
        img += m * hz[..., None] * 0.55 * a
    # 2) 6 YEARS EARLIER: 6.9–9.6 sn
    if 6.9 <= t < 9.8:
        a = yum(dur(t, 6.9, 7.6)) * (1 - yum(dur(t, 9.0, 9.7)))
        can = Image.new("L", (W, H), 0); d = ImageDraw.Draw(can)
        bb = d.textbbox((0, 0), YAZI6, font=FONT6); tw = bb[2] - bb[0]
        d.text(((W - tw) // 2, H // 2 - 30), YAZI6, font=FONT6, fill=int(235 * a))
        lam, kon = isik_alani(t, W * 0.5); img = img + DUVAR * (0.02 + 0.28 * lam[..., None]) * a
        m = np.asarray(can).astype(np.float32)[..., None] / 255; gl = nd.gaussian_filter(m[..., 0], 10)[..., None] * 0.6
        img = img * (1 - m) + m * np.array([0.93, 0.92, 0.9], np.float32) + gl * np.array([0.5, 0.45, 0.38], np.float32) * a
    # 3) kum fırtınası: 9.2 sn'den itibaren rüzgârla gelir, 13.2–14 beyaz-kum perdesi
    if t >= 9.2:
        g = yum(dur(t, 9.2, 12.6)); son = yum(dur(t, 12.8, 14.0))
        kat = np.zeros((H, W), np.float32)
        for i, k in enumerate(KUM):
            hz = (260 + 240 * i) * (t - 9.2); ofs = int(hz) % W
            kat += k[:, W - ofs: 2 * W - ofs] * (0.035 + 0.02 * i)
        ofs = int(90 * (t - 9.2)) % W; pus = PUS[:, W - ofs: 2 * W - ofs]
        kat = np.clip(g * (0.5 + 0.5 * g) + kat * g + pus * 0.07 * g, 0, 1)           # yoğun toz pusu + akan ince şeritler
        renk = KUM_RENK * (0.72 + 0.28 * kat[..., None]) * (0.92 + 0.08 * pus[..., None])
        # kumun arkasında alçak güneş: sıcak ışıma + kumdan sızan ışık huzmeleri (yoğunluğun tersinin ışınsal bulanıklığı)
        gx_, gy_ = W * 0.68, H * 0.32; gun = np.exp(-(((xx - gx_) / (W * 0.18)) ** 2 + ((yy - gy_) / (H * 0.3)) ** 2))
        acik = np.clip(1.0 - kat + 0.25 * (pus + 1), 0, 1) * gun
        isin = np.zeros_like(acik)
        for k_ in range(1, 9):
            sc_ = 1 + 0.06 * k_; isin += nd.affine_transform(acik, [1 / sc_, 1 / sc_], offset=[gy_ - gy_ / sc_, gx_ - gx_ / sc_], order=1)
        isin = isin / 8 * g
        img = img + (gun * 0.55 * g)[..., None] * np.array([1.0, 0.75, 0.45], np.float32) + isin[..., None] * np.array([0.9, 0.7, 0.45], np.float32) * 1.1
        img = img * (1 - kat[..., None] * 0.92) + renk * kat[..., None] * 0.92
        # taneler (kısa çizgiler)
        if g > 0.05:
            can = Image.new("L", (W, H), 0); d = ImageDraw.Draw(can)
            n = int(len(TANE) * g)
            for x0, y0, hzz, boy in TANE[:n]:
                x = ((x0 * W * 1.3 + (900 + 1400 * hzz) * (t - 9.2)) % (W * 1.3)) - W * 0.15
                y = y0 * H + 12 * math.sin(t * 3 + x0 * 40); L = 6 + 30 * boy * (0.6 + hzz)
                d.line([(x - L, y + L * 0.06), (x, y)], fill=int(120 + 100 * hzz), width=1 + int(boy > 0.85))
            m = np.asarray(can.filter(ImageFilter.GaussianBlur(0.6))).astype(np.float32)[..., None] / 255
            img = img + m * KUM_RENK * 0.5 * g
        img = img * (1 - son) + np.array([0.95, 0.86, 0.7], np.float32) * son   # sıcak beyaz perde → prolog
    img = img * (VIN if t < 12.8 else (VIN * (1 - son) + son))
    img += (rng.standard_normal((H // 2, W // 2, 1)).astype(np.float32).repeat(2, 0).repeat(2, 1)) * 0.012   # çok hafif film greni
    Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8)).save(f"{tmp}/k_{f:04d}.png")
    if f % 48 == 0: print("kare", f, "/", N, flush=True)
if os.environ.get("ONIZLE"): sys.exit(0)
subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-framerate", str(FPS), "-i", f"{tmp}/k_%04d.png", "-c:v", "libx264", "-crf", "12", "-preset", "slow",
                "-pix_fmt", "yuv420p", OUT], check=True)
print("@@VIDEO", OUT)
