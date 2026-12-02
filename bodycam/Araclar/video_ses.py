#!/usr/bin/env python3
"""Tanıtım videosunun sesini kayıttaki olay listesinden (Logs/video/olaylar.txt) miksajlar → Logs/video/ses.wav.
Olaylar: F (kare: oyuncu konumu, bakış yönü, yeraltı oranı), S (ses: zaman, 2B/3B, klip adı, gürlük, perde, konum), L (ortam döngüleri).
3B sesler oyuncuya uzaklığa göre kısılır, bakış yönüne göre sağ/sol kanala dağıtılır; yeraltındayken beton yankısı eklenir.
Kullanım: python3 Araclar/video_ses.py [proje_kökü]"""
import os, sys, glob, wave, bisect
import numpy as np
from scipy.signal import fftconvolve, resample_poly

KOK = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
KL = os.path.join(KOK, "Logs", "video"); SR = 48000

# klip adı → dosya (Assets altında .wav)
dosyalar = {}
for y in glob.glob(os.path.join(KOK, "Assets", "**", "*.wav"), recursive=True):
    dosyalar.setdefault(os.path.splitext(os.path.basename(y))[0], y)

onbellek = {}
def yukle(ad):
    if ad in onbellek: return onbellek[ad]
    y = dosyalar.get(ad)
    if not y: onbellek[ad] = None; return None
    w = wave.open(y); n = w.getnframes(); ch = w.getnchannels(); sw = w.getsampwidth(); sr = w.getframerate()
    ham = w.readframes(n)
    if sw == 2: a = np.frombuffer(ham, np.int16).astype(np.float32) / 32768
    elif sw == 3:
        b = np.frombuffer(ham, np.uint8).reshape(-1, 3); a = ((b[:, 0].astype(np.int32) | (b[:, 1].astype(np.int32) << 8) | (b[:, 2].astype(np.int32) << 16)) << 8 >> 8).astype(np.float32) / 8388608
    elif sw == 4: a = np.frombuffer(ham, np.int32).astype(np.float32) / 2147483648
    else: a = (np.frombuffer(ham, np.uint8).astype(np.float32) - 128) / 128
    a = a.reshape(-1, ch)
    a = a.mean(axis=1, keepdims=True).repeat(2, 1) if ch == 1 else a[:, :2]
    if sr != SR: a = resample_poly(a, SR, sr, axis=0).astype(np.float32)
    onbellek[ad] = a; return a

kareler = []; sesler = []; donguler = None
for satir in open(os.path.join(KL, "olaylar.txt"), encoding="utf-8"):
    p = satir.rstrip("\n").split("|")
    if p[0] == "F": kareler.append((float(p[1]), float(p[2]), float(p[3]), float(p[4]), float(p[5]), float(p[6])))
    elif p[0] == "S": sesler.append((float(p[1]), p[2], p[3], float(p[4]), float(p[5]), None if p[6] == "-" else tuple(map(float, p[6].split(",")))))
    elif p[0] == "L": donguler = p[1:]
kare_sayisi = len(glob.glob(os.path.join(KL, "kare_*.jpg")))
sure = kare_sayisi / 24.0 if kare_sayisi else (kareler[-1][0] if kareler else 10)
N = int(sure * SR) + SR
kuru = np.zeros((N, 2), np.float32); islak = np.zeros((N, 2), np.float32)
zt = [k[0] for k in kareler]
def kare_al(t):
    i = min(max(bisect.bisect_left(zt, t), 0), len(kareler) - 1); return kareler[i]

for (t, tur, ad, gur, perde, konum) in sesler:
    a = yukle(ad)
    if a is None or t > sure: continue
    if abs(perde - 1) > 0.01:   # perde: yeniden örnekleme (hız + perde birlikte, oyundaki gibi)
        n2 = int(len(a) / perde); a = np.stack([np.interp(np.linspace(0, len(a) - 1, n2), np.arange(len(a)), a[:, c]) for c in range(2)], 1).astype(np.float32)
    _, ox, oy, oz, yaw, yo = kare_al(t)
    g = gur; sol = sag = 1.0
    if konum is not None:
        dx, dy, dz = konum[0] - ox, konum[1] - (oy + 1.6), konum[2] - oz
        d = max(np.sqrt(dx * dx + dy * dy + dz * dz), 0.1)
        g *= min(1.0, 2.0 / d) * max(0.0, 1 - d / 60)                  # Unity logaritmik düşüş (min 2 m) + uzak sınır
        if (konum[1] < -3) != (oy < -3): g *= 0.25                     # kat farkı: beton tavan arkasından boğuk
        ac = np.arctan2(dx, dz) - np.radians(yaw); pan = np.sin(ac)
        sol, sag = np.sqrt((1 - pan) / 2) * 1.2, np.sqrt((1 + pan) / 2) * 1.2
    i = int(t * SR); j = min(N, i + len(a)); parca = a[: j - i] * g
    parca = parca * np.array([sol, sag], np.float32)
    kuru[i:j] += parca * (1 - 0.35 * yo); islak[i:j] += parca * yo

# ortam döngüleri: yeraltı oranına göre geçiş (oyundaki formül)
if donguler:
    ornek_t = np.arange(N) / SR
    yo_egri = np.interp(ornek_t, zt, [k[5] for k in kareler]) if kareler else np.zeros(N)
    for ad, carpan in zip(donguler, [lambda o: 0.45 * (1 - o), lambda o: 0.55 * o, lambda o: 0.18 * (1 - o)]):
        a = yukle(ad)
        if a is None: continue
        dongu = np.tile(a, (N // len(a) + 1, 1))[:N]
        kuru += dongu * carpan(yo_egri)[:, None].astype(np.float32)

# beton istasyon yankısı: üstel sönen gürültü (2,4 sn), erken yansımalar
rng = np.random.default_rng(3); L = int(2.4 * SR); tt = np.arange(L) / SR
ir = (rng.standard_normal((L, 2)) * np.exp(-tt * 6.9 / 2.4)[:, None]).astype(np.float32)
for gec, gg in [(0.012, 0.6), (0.023, 0.45), (0.037, 0.35)]: ir[int(gec * SR)] += gg
ir /= np.sqrt((ir ** 2).sum(0, keepdims=True))
yanki = np.stack([fftconvolve(islak[:, c], ir[:, c])[:N] for c in range(2)], 1) * 0.55
mix = kuru + islak * 0.8 + yanki
# yumuşak sınırlayıcı
tepe = np.abs(mix).max() + 1e-9
mix = np.tanh(mix / max(tepe * 0.55, 0.3)) * 0.92
out = (np.clip(mix[: int(sure * SR)], -1, 1) * 32767).astype(np.int16)
w = wave.open(os.path.join(KL, "ses.wav"), "wb"); w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(out.tobytes()); w.close()
print(f"tamam ses.wav {sure:.1f} sn, olay={len(sesler)} bulunamayan={[k for k, v in onbellek.items() if v is None]}")
