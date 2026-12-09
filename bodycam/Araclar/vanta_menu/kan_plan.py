"""VANTA yazı logosu üstüne kan damlası planı: harf maskesinden dikey sütunlar seçer → JSON (metre, logo genişliği 1.0)
python3 kan_plan.py <harf.png> <cikti.json>"""
import sys, json, numpy as np
from PIL import Image
a = np.asarray(Image.open(sys.argv[1]).getchannel("A")).astype(np.float32) / 255 > 0.5
H, W = a.shape; olc = 1.0 / W
def m(x, y): return [(x - W / 2) * olc, (H / 2 - y) * olc]
rng = np.random.default_rng(4)
# harf sütunlarının üst/alt sınırları
sut = []
for x in range(0, W, 6):
    ys = np.where(a[:, x])[0]
    if len(ys) < 40: continue
    sut.append((x, ys.min(), ys.max(), len(ys)))
# elle seçilmiş damlalar: (x oranı, uzunluk oranı [harfin kendi dikey koşusuna göre], sarkma m, yarıçap m)
# yalnız dikey gövdeler (T gövdesi, T kolu ucu, N dikmeleri) ve tepe noktaları — çapraz kenarlarda havada kalmasın
SEC = [(0.672, 1.0, 0.045, 0.0030), (0.638, 1.0, 0.012, 0.0022), (0.470, 0.62, 0, 0.0026), (0.549, 0.34, 0, 0.0018),
       (0.333, 0.22, 0, 0.0019), (0.118, 0.5, 0, 0.0020), (0.838, 0.18, 0, 0.0016)]
damla = []; ust = []
for (h, uz, sark, r) in SEC:
    x = int(h * W); ys = np.where(a[:, x])[0]
    if not len(ys): continue
    y0 = ys.min(); kos = ys[ys <= y0 + np.argmax(np.diff(np.r_[ys, 10**9]) > 1)]   # ilk kesintisiz dikey koşu
    y1 = kos.max(); bitis = y0 + (y1 - y0) * uz
    damla.append({"bas": m(x, y0 + 4), "son": m(x, bitis), "sarkma": sark if uz >= 1 else 0, "r": r})
    for dx in (-14, -5, 5, 14): ust.append(m(x + dx * 2, y0 + 2))
json.dump({"damla": damla, "ust": ust, "yuk": H * olc}, open(sys.argv[2], "w")); print("tamam", len(damla), len(ust))
