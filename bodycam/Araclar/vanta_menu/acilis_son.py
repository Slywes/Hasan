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
KUM = [fraktal(H, W * 2, (96, 48, 24, 12)), fraktal(H, W * 2, (64, 32, 16, 8)), fraktal(H, W * 2, (40, 20, 10, 5))]
KUM = [nd.uniform_filter1d(k, 60 - 15 * i, axis=1) for i, k in enumerate(KUM)]   # rüzgâr yönünde uzamış (hareket bulanıklığı)
KUM_RENK = np.array([0.86, 0.68, 0.45], np.float32)
# uçuşan taneler
TANE = rng.random((2600, 4)).astype(np.float32)   # x, y, hız, boy

FONT6 = ImageFont.truetype(FD + "Oswald[wght].ttf", 46)
try: FONT6.set_variation_by_axes([300])
except Exception: pass
YAZI6 = "6   Y E A R S   E A R L I E R"

tmp = OUT + "_kare"; os.makedirs(tmp, exist_ok=True)
for f in range(N):
    t = f / FPS
    img = np.zeros((H, W, 3), np.float32)
    # 1) kanlı logo: 1.0–6.2 sn; kan 1.6–4.6 sn arası akar; yavaş yaklaşma
    if 1.0 <= t < 6.4:
        a = yum(dur(t, 1.0, 2.2)) * (1 - yum(dur(t, 5.4, 6.3)))
        lg = logo_t(yum(dur(t, 1.6, 4.6)))
        olc = 0.62 * (1.0 + 0.05 * dur(t, 1.0, 6.4)); lw = int(W * olc); lh = int(lg.height * lw / lg.width)
        lg = lg.resize((lw, lh), Image.LANCZOS); can = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        can.alpha_composite(lg, ((W - lw) // 2, int(H * 0.5 - lh * 0.36)))
        c = np.asarray(can).astype(np.float32) / 255; img = img * (1 - c[..., 3:] * a) + c[..., :3] * c[..., 3:] * a
        # hafif kırmızı ışık sızıntısı
        img += np.array([0.035, 0.0, 0.004], np.float32) * a * np.clip(1.2 - r, 0, 1)[..., None]
    # 2) 6 YEARS EARLIER: 6.9–9.6 sn
    if 6.9 <= t < 9.8:
        a = yum(dur(t, 6.9, 7.6)) * (1 - yum(dur(t, 9.0, 9.7)))
        can = Image.new("L", (W, H), 0); d = ImageDraw.Draw(can)
        bb = d.textbbox((0, 0), YAZI6, font=FONT6); tw = bb[2] - bb[0]
        d.text(((W - tw) // 2, H // 2 - 30), YAZI6, font=FONT6, fill=int(235 * a))
        m = np.asarray(can).astype(np.float32)[..., None] / 255; img = img * (1 - m) + m * np.array([0.93, 0.92, 0.9], np.float32)
    # 3) kum fırtınası: 9.2 sn'den itibaren rüzgârla gelir, 13.2–14 beyaz-kum perdesi
    if t >= 9.2:
        g = yum(dur(t, 9.2, 12.6)); son = yum(dur(t, 12.8, 14.0))
        kat = np.zeros((H, W), np.float32)
        for i, k in enumerate(KUM):
            hz = (220 + 160 * i) * (t - 9.2); ofs = int(hz) % W
            kat += k[:, W - ofs: 2 * W - ofs] * (0.5 + 0.25 * i)
        kat = np.clip((kat / 1.75 - (0.78 - 0.55 * g)) * 2.4, 0, 1) * g
        renk = KUM_RENK * (0.55 + 0.45 * kat[..., None])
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
subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-framerate", str(FPS), "-i", f"{tmp}/k_%04d.png", "-c:v", "libx264", "-crf", "12", "-preset", "slow",
                "-pix_fmt", "yuv420p", OUT], check=True)
print("@@VIDEO", OUT)
