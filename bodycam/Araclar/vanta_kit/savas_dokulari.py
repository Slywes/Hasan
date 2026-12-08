"""Prolog savaş alanı dokuları — gerçek fotoğraf dokularından (Poly Haven / ambientCG, CC0) + yükseklik alanı → renk/alfa + normal haritası.
Çıktı: Assets/Vanta/Prolog/Savas/
  delikler(_n).png : kerpiç sıvada mermi delikleri: içe çökük krater, kenarda dökülmüş sıva, altından kerpiç, ortası kararmış
  yanik(_n).png    : zeminde patlama izi: hafif çukur, kömürleşmiş orta, dışa savrulan is ve toprak, yanık kırıntılar
  kan(_n).png      : kurumuş kan: koyulaşmış kenarlar, yönlü sıçrama damlaları, kalınlık (normal) ve ıslak parlaklık maskesi
  is.png           : yangın isi: pencere/kapı üstünden yükselen kurum + aşağı süzülen damla izleri (ambientCG Leaking, CC0)
  cuval(_n).png    : kum torbası çuval bezi (dokuma, kum tozu, yıpranmış iplik) — döşenen
  duman.png        : kıvrımlı, katmanlı duman bulutu (parçacık)
python3 savas_dokulari.py"""
import os
import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage as nd

KOK = "/home/user/Hasan/bodycam/"
CIK = KOK + "Assets/Vanta/Prolog/Savas/"; os.makedirs(CIK, exist_ok=True)
DOK = KOK + "Assets/Bodycam/Dokular/"
ACG = "/tmp/claude-0/-home-user-Hasan/57397860-458e-5bcc-8acd-174b221836c9/scratchpad/acg/"
N = 1024; rng = np.random.default_rng(7)
yy, xx = (np.mgrid[0:N, 0:N].astype(np.float32) + 0.5) / N - 0.5


def foto(ad, ek="renk", boy=N, kirp=1.0):
    im = Image.open(f"{DOK}{ad}/{ad}_{ek}.jpg").convert("RGB")
    w = int(im.width * kirp); im = im.crop((0, 0, w, w)).resize((boy, boy), Image.LANCZOS)
    return np.asarray(im).astype(np.float32) / 255


def gurultu(olcek, tohum, oktav=5, kalici=0.5):
    g = np.zeros((N, N), np.float32); r = np.random.default_rng(tohum); a = 1.0; top = 0
    for o in range(oktav):
        n = max(2, int(olcek * 2 ** o)); k = r.random((n, n)).astype(np.float32)
        g += nd.zoom(k, N / n, order=3)[:N, :N] * a; top += a; a *= kalici
    g /= top; return (g - g.min()) / (g.max() - g.min() + 1e-6)


def carpit(u, v, guc, tohum):
    """alan çarpıtma (domain warp): organik, düzensiz kenarlar"""
    wx = (gurultu(4, tohum) - 0.5) * guc; wy = (gurultu(4, tohum + 1) - 0.5) * guc
    return u + wx, v + wy


def normal_harita(h, guc):
    gy, gx = np.gradient(h * guc)
    n = np.dstack([-gx, gy, np.ones_like(h)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
    return n * 0.5 + 0.5


def kaydet(ad, rgb, a=None):
    rgb = np.clip(rgb, 0, 1)
    if a is None: Image.fromarray((rgb * 255).astype(np.uint8), "RGB").save(CIK + ad)
    else: Image.fromarray((np.dstack([rgb, np.clip(a, 0, 1)[..., None]]) * 255).astype(np.uint8), "RGBA").save(CIK + ad)
    print("yazıldı", ad)


# ---------------------------------------------------------------- mermi delikleri (kerpiç sıva)
siva = foto("rough_plaster_broken", kirp=0.5) * np.array([1.04, 0.98, 0.9])
kerpic = foto("clay_block_wall", kirp=0.35) * np.array([0.82, 0.72, 0.6])
sivaH = foto("rough_plaster_broken", "ao", kirp=0.5)[..., 0]
h = np.zeros((N, N), np.float32); dokulme = np.zeros((N, N), np.float32); kara = np.zeros((N, N), np.float32); is_ = np.zeros((N, N), np.float32)
g1 = gurultu(18, 3); g2 = gurultu(60, 4)
delikler = [(rng.normal(0, 0.15), rng.normal(0, 0.15), rng.uniform(0.008, 0.014)) for _ in range(rng.integers(7, 11))]
catlak = np.zeros((N, N), np.float32)
for cx, cy, rd in delikler:
    tohum = int(rng.integers(999))
    u, v = carpit(xx - cx, yy - cy, 0.05, tohum)                                              # güçlü çarpıtma: organik kenar
    r = np.sqrt(u ** 2 + v ** 2); gl = gurultu(14, tohum + 7)
    hale = rd * rng.uniform(3.2, 5.5) * (0.6 + 0.8 * gl)                                       # düzensiz dökülme
    dokulme = np.maximum(dokulme, np.clip((hale - r) / (rd * 0.25), 0, 1))
    h -= np.clip(1 - r / hale, 0, 1) ** 1.4 * 0.7
    r0 = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2)
    h -= np.clip(1 - r0 / (rd * 1.2), 0, 1) ** 0.6 * 1.6
    kara = np.maximum(kara, np.clip((rd * 1.1 - r0) / (rd * 0.45), 0, 1))
    is_ = np.maximum(is_, np.clip(1 - r0 / (hale * 2.0), 0, 1) ** 2.2 * 0.6)
    ac = np.arctan2(yy - cy, xx - cx)
    for _ in range(rng.integers(2, 5)):                                                         # ince ışınsal çatlaklar
        t = rng.uniform(-np.pi, np.pi); L = hale.mean() * rng.uniform(2.5, 5)
        d = np.abs(np.angle(np.exp(1j * (ac - t - (gurultu(30, tohum + 9) - 0.5) * 0.6)))) * r0
        catlak = np.maximum(catlak, np.clip(1 - d / 0.0016, 0, 1) * np.clip(1 - r0 / L, 0, 1) * (r0 > rd))
h -= catlak * 0.35
h += (sivaH - 0.5) * 0.25 * (1 - dokulme) + (g2 - 0.5) * 0.15 * dokulme
renk = siva * (1 - dokulme[..., None]) + kerpic * dokulme[..., None]
renk *= (1 - 0.35 * is_[..., None]); renk *= (1 - 0.55 * np.clip(-h * 0.6, 0, 1)[..., None])  # krater içi gölgeli
renk = renk * (1 - kara[..., None]) + np.array([0.035, 0.03, 0.025]) * kara[..., None]
renk = renk * (1 - catlak[..., None] * 0.65)
a = np.maximum.reduce([dokulme, np.clip(is_ * 1.4, 0, 1) * 0.55, catlak * 0.9])
a = nd.gaussian_filter(a, 1.0)
kaydet("delikler.png", renk, a); kaydet("delikler_n.png", normal_harita(h, 60))

# ---------------------------------------------------------------- patlama / yanık izi (zemin)
toprak = foto("mud_cracked_dry_03", kirp=0.6); kum = foto("dirt", kirp=0.6)
u, v = carpit(xx, yy, 0.18, 21); r = np.sqrt(u ** 2 + v ** 2) * 2; ac = np.arctan2(yy, xx)
g = gurultu(6, 22); g3 = gurultu(40, 23)
cekirdek = np.clip(1 - r / 0.42, 0, 1)                         # kömürleşmiş orta
is_alan = np.clip(1 - r / (0.9 + 0.12 * (g - 0.5)), 0, 1)       # is halkası
isinlar = np.zeros((N, N), np.float32)
for _ in range(14):
    t = rng.uniform(-np.pi, np.pi); w = rng.uniform(0.05, 0.14); L = rng.uniform(0.55, 0.95)
    d = np.angle(np.exp(1j * (ac - t)))
    isinlar = np.maximum(isinlar, np.exp(-(d / w) ** 2) * np.clip((L - r) / 0.25, 0, 1) * np.clip((r - 0.3) / 0.15, 0, 1))
lekeli = np.clip((gurultu(10, 24) - 0.35) * 2.2, 0, 1)                                  # is lekeli, tek düze değil
is_alan = is_alan * (0.45 + 0.55 * lekeli); isinlar *= 0.55 * lekeli
kirinti = (g3 > 0.72).astype(np.float32) * np.clip(1 - r / 1.0, 0, 1) * (r > 0.3)
renk = toprak * 0.75 + kum * 0.25
kom = np.array([0.045, 0.04, 0.035]); ism = np.array([0.12, 0.1, 0.085])
renk = renk * (1 - is_alan[..., None] * 0.75) + ism * is_alan[..., None] * 0.75
renk = renk * (1 - cekirdek[..., None] ** 0.7) + kom * cekirdek[..., None] ** 0.7 * (0.8 + 0.4 * g3[..., None])
renk = renk * (1 - isinlar[..., None] * 0.6) + kom * isinlar[..., None] * 0.6
renk = renk * (1 - kirinti[..., None] * 0.7) + np.array([0.02, 0.02, 0.02]) * kirinti[..., None] * 0.7
a = np.clip(np.maximum(is_alan ** 0.8, isinlar * 0.85), 0, 1) * (0.85 + 0.15 * g3)
h = -np.clip(1 - r / 0.55, 0, 1) ** 1.5 * 1.2 + np.clip(1 - np.abs(r - 0.6) / 0.12, 0, 1) * 0.25 + (g3 - 0.5) * 0.25 + kirinti * 0.2
kaydet("yanik.png", renk, a); kaydet("yanik_n.png", normal_harita(nd.gaussian_filter(h, 1.2), 40))

# ---------------------------------------------------------------- kurumuş kan
u, v = carpit(xx, yy * 1.2, 0.09, 31); r = np.sqrt(u ** 2 + v ** 2) * 2
g = gurultu(7, 32); gi = gurultu(30, 33)
ana = np.clip((0.52 + (g - 0.5) * 0.35 - r) / 0.025, 0, 1)
damla = np.zeros((N, N), np.float32); yon = rng.uniform(-np.pi, np.pi)
for _ in range(70):
    t = yon + rng.normal(0, 0.75); d = rng.uniform(0.27, 0.5) * (0.8 + 0.4 * rng.random()); s = rng.uniform(0.002, 0.012) * (1.2 - d)
    cx, cy = np.cos(t) * d, np.sin(t) * d / 1.2
    du, dv = xx - cx, yy - cy; pu = du * np.cos(t) + dv * np.sin(t); pv = -du * np.sin(t) + dv * np.cos(t)
    uz = 1.4 + d * 4                                                                           # dışa doğru uzar
    bas = np.clip((s - np.sqrt((pu / uz) ** 2 + pv ** 2)) / (s * 0.25), 0, 1)
    kuyruk = np.clip((s * 0.45 - np.abs(pv)) / (s * 0.2), 0, 1) * np.clip(-pu / (s * uz * 3), 0, 1) * (pu < 0) * np.clip(1 + pu / (s * uz * 3), 0, 1)
    damla = np.maximum(damla, np.maximum(bas, kuyruk * 0.9))
a = np.maximum(ana, damla)
kenar = np.clip(a - nd.gaussian_filter(a, 4), 0, 1) * 3                                  # kuruyan kenar koyulaşır
kal = nd.gaussian_filter(a, 3)
koyu = 0.55 + 0.45 * gi
renk = np.dstack([0.24 * koyu, 0.03 * koyu, 0.025 * koyu]) * (1 - np.clip(kenar, 0, 0.6)[..., None])
kaydet("kan.png", renk, a * 0.95); kaydet("kan_n.png", normal_harita(kal * 0.6 + gi * 0.05 * a, 25))

# ---------------------------------------------------------------- is (yangın kurumu + süzülen damlalar)
def sizinti(ad):
    try: return 1 - np.asarray(Image.open(f"{ACG}{ad}/{ad}_1K-PNG_Color.png").convert("L").resize((N, N))).astype(np.float32) / 255
    except Exception: return np.zeros((N, N), np.float32)
damlalar = np.clip((sizinti("Leaking012A") * 2.5 + sizinti("Leaking016A") * 2.5), 0, 1)
g = gurultu(5, 41); gi = gurultu(25, 42); t = yy + 0.5                                     # 0 üst .. 1 alt
gen = 0.09 + (1 - t) ** 1.2 * 0.38
duman = np.clip((gen * (0.65 + 0.7 * g) - np.abs(xx + (g - 0.5) * 0.22)) / 0.16, 0, 1) * np.clip(t * 1.4, 0, 1) * np.clip((1 - t) * 5, 0, 1) ** 0.6
a = np.clip(duman * (0.65 + 0.35 * gi) + damlalar * np.clip(t * 2 - 0.6, 0, 1) * 0.6 * (np.abs(xx) < 0.3), 0, 1) * 0.9
kaydet("is.png", np.dstack([0.035 + 0.03 * gi] * 3), a)

# ---------------------------------------------------------------- çuval bezi (döşenen; dokuma + kum)
M = 512; ix = np.arange(M)
dokuma_x = (np.sin(ix / M * np.pi * 2 * 64) * 0.5 + 0.5) ** 0.7; dokuma_y = (np.sin(ix / M * np.pi * 2 * 64) * 0.5 + 0.5) ** 0.7
uz = np.where(((ix[:, None] // 4 + ix[None, :] // 4) % 2) == 0, dokuma_x[None, :], dokuma_y[:, None])     # sepet örgüsü
lif = nd.zoom(rng.random((M // 2, M // 2)), 2, order=1)[:M, :M]
lek = nd.zoom(rng.random((8, 8)), M / 8, order=3)[:M, :M]
v_ = 0.64 + 0.2 * uz + 0.1 * (lif - 0.5) + 0.06 * (lek - 0.5)
renk = np.dstack([0.6 * v_, 0.5 * v_, 0.36 * v_])
Image.fromarray((np.clip(renk, 0, 1) * 255).astype(np.uint8)).save(CIK + "cuval.png"); print("yazıldı cuval.png")
hn = uz * 0.8 + lif * 0.2; gy, gx = np.gradient(hn * 6)
n = np.dstack([-gx, gy, np.ones_like(hn)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
Image.fromarray(((n * 0.5 + 0.5) * 255).astype(np.uint8)).save(CIK + "cuval_n.png"); print("yazıldı cuval_n.png")

# ---------------------------------------------------------------- duman (kıvrımlı katmanlı bulut)
a = np.zeros((N, N), np.float32)
for i in range(7):   # üst üste binen yumuşak toplar (tomurcuklu bulut)
    cx, cy, rr = rng.normal(0, 0.12), rng.normal(0, 0.12), rng.uniform(0.18, 0.3)
    u, v = carpit(xx - cx, yy - cy, 0.12, 50 + i)
    a = np.maximum(a, np.clip(1 - np.sqrt(u ** 2 + v ** 2) / rr, 0, 1) ** 1.3)
ic = gurultu(8, 61, 6, 0.55)
a = a * (0.55 + 0.45 * ic); a *= np.clip(1 - np.sqrt(xx ** 2 + yy ** 2) / 0.5, 0, 1) ** 0.5
golge = 0.7 + 0.3 * np.clip(-yy * 2 + 0.5, 0, 1)                                         # üstü aydınlık, altı koyu
kaydet("duman.png", np.dstack([golge * (0.85 + 0.15 * ic)] * 3), a)
