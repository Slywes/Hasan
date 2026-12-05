"""VANTA düz yazı logosu + 2D ama ıslak/parlak kan: harflerin üst kısmı kana batmış, aşağı süzülen damlalar, birkaçı alttan sarkar.
Kan yükseklik alanından gölgelenir (kubbe profili → normal → yumuşak yaygın + keskin parlama + ince kenarda kırmızı geçirgenlik).
python3 kanli_logo.py <cikti.png> [genislik=2400] [t=1.0 akış] [tohum=5]"""
import sys, math
import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage as nd
KOK = "/home/user/Hasan/bodycam/"
OUT = sys.argv[1]; GW = int(sys.argv[2]) if len(sys.argv) > 2 else 2400; T = float(sys.argv[3]) if len(sys.argv) > 3 else 1.0; TOH = int(sys.argv[4]) if len(sys.argv) > 4 else 5
rng = np.random.default_rng(TOH)
src = Image.open(KOK + "Assets/Vanta/Logo/harf_renk.png").getchannel("A")
GH0 = int(GW * src.height / src.width); PAD = int(GH0 * 0.55)              # alttan sarkan damlalar için boşluk
harf = np.zeros((GH0 + PAD, GW), np.float32); harf[:GH0] = np.asarray(src.resize((GW, GH0), Image.LANCZOS)).astype(np.float32) / 255
H, W = harf.shape; ic = harf > 0.5
yy, xx = np.mgrid[0:H, 0:W]

def kan_maskesi(t):
    m = np.zeros((H, W), bool)
    # her sütun için harfin üst sınırı → üstten kana batmış bant (düzensiz alt kenar)
    ust = np.where(ic.any(0), ic.argmax(0), H)
    ny = nd.gaussian_filter1d(rng.standard_normal(W), GW / 260) * 1.0
    bant = (GH0 * (0.085 + 0.05 * np.clip(ny, -1.4, 1.4))).astype(int)
    kaps = nd.gaussian_filter1d(rng.standard_normal(W), GW / 90); kaps = kaps > np.quantile(kaps, 0.68)   # üst kenarın yalnız ~%32'si kanlı
    bant = np.where(kaps, bant, 0)
    m |= ic & (yy < (ust + bant)[None, :]) & kaps[None, :]
    # damlalar: bant altından harf içinde aşağı; bazıları harfin alt kenarından sarkar
    sutun = [x for x in range(0, W) if ic[:, x].sum() > GH0 * 0.25 and kaps[x]]
    secim = sorted(rng.choice(sutun, size=min(len(sutun), 9), replace=False))
    damlalar = []
    for x in secim:
        if damlalar and x - damlalar[-1][0] < GW * 0.05: continue
        kos = np.where(ic[:, x])[0]; y0 = ust[x] + bant[x]
        alt = kos.max(); uz = rng.uniform(0.15, 1.0) ** 0.8
        sark = rng.random() < 0.28 and uz > 0.75
        y1 = y0 + (alt - y0) * uz if not sark else alt + rng.uniform(0.06, 0.32) * GH0
        r = rng.uniform(0.0026, 0.0045) * GW
        damlalar.append((x, y0, y1, r, sark, alt))
    for (x, y0, y1, r, sark, alt) in damlalar:
        y1t = y0 + (y1 - y0) * min(1, t * rng.uniform(0.85, 1.15))
        ys = np.arange(int(y0) - 2, int(y1t))
        for y in ys:
            u = (y - y0) / max(1, y1 - y0); rr = r * (0.9 - 0.25 * u if y <= alt else 0.45 - 0.15 * min(1, (y - alt) / (y1 - alt + 1)))
            x_ = x + 1.2 * math.sin(y * 0.02 + x)
            m[max(0, int(y)), max(0, int(x_ - rr)):int(x_ + rr) + 1] = True
        rb = r * (1.45 if not sark else 1.25); cy = y1t - rb * 0.4
        m |= (xx - x) ** 2 + ((yy - cy) / 1.18) ** 2 <= rb ** 2
    serbest = ~ic & (yy > 0)
    harf_disi = m & serbest
    # harf dışına taşan kısım yalnız sarkan damlalarda kalsın (alt kenar altında)
    ok = np.zeros_like(m)
    for (x, y0, y1, r, sark, alt) in damlalar:
        if sark: ok |= (np.abs(xx - x) < r * 2.2) & (yy > alt - 2)
    m = (m & ic) | (harf_disi & ok)
    return m

m = kan_maskesi(T)
m = nd.binary_closing(m, iterations=2); m = nd.binary_opening(m, iterations=1)
# yükseklik: kenara uzaklık → kubbe; yumuşat
d = nd.distance_transform_edt(m).astype(np.float32); hmax = GW * 0.006
h = np.sqrt(np.clip(d / hmax, 0, 1)) * hmax; h = nd.gaussian_filter(h, GW / 1600)
a = nd.gaussian_filter(m.astype(np.float32), 0.8)
gy, gx = np.gradient(h); n = np.dstack([-gx, -gy, np.ones_like(h) * 0.9]); n /= np.linalg.norm(n, axis=2, keepdims=True)
L = np.array([-0.45, -0.65, 0.62]); L /= np.linalg.norm(L); V = np.array([0, 0, 1.0]); Hh = (L + V) / np.linalg.norm(L + V)
dif = np.clip((n * L).sum(2), 0, 1); spec = np.clip((n * Hh).sum(2), 0, 1) ** 90; spec2 = np.clip((n * Hh).sum(2), 0, 1) ** 12
kal = np.clip(h / hmax, 0, 1)                                   # kalınlık: incede kırmızı geçirgen, kalında siyaha yakın
taban = np.array([0.30, 0.012, 0.018])[None, None] * (1 - kal[..., None]) + np.array([0.075, 0.003, 0.006])[None, None] * kal[..., None]
renk = taban * (0.55 + 0.6 * dif[..., None]) + spec2[..., None] * np.array([0.10, 0.015, 0.015]) + spec[..., None] * np.array([1.0, 0.86, 0.84]) * 0.95
# harfler: kırık beyaz, hafif ılık; kanın değdiği kenarda ince koyu ıslak hale
harf_r = np.array([0.925, 0.91, 0.885]); hale = np.clip(nd.gaussian_filter(m.astype(np.float32), 3) - m, 0, 1) * ic
zemin = np.ones((H, W, 3)) * harf_r[None, None] * (1 - 0.45 * hale[..., None]); zemin_a = harf
rgb = zemin * (1 - a[..., None]) + np.clip(renk, 0, 1) * a[..., None]; alfa = np.clip(np.maximum(zemin_a, a), 0, 1)
img = Image.fromarray(np.dstack([rgb * 255, alfa * 255]).clip(0, 255).astype(np.uint8), "RGBA")
img.save(OUT); print("tamam", OUT, img.size)
