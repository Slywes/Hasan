"""Logo PNG → 3D için dış hat çokgenleri (delikli). Beyaz ve kırmızı bölgeler ayrı.
python3 logo_kontur.py <logo.png> <cikti.json> [genislik_m=0.30]"""
import sys, json
import numpy as np, cv2
from PIL import Image
im = np.asarray(Image.open(sys.argv[1]).convert("RGBA")).astype(np.float32) / 255; GEN = float(sys.argv[3]) if len(sys.argv) > 3 else 0.30
H, W = im.shape[:2]; a = im[..., 3]
kirmizi = (a > 0.5) & (im[..., 0] > 0.45) & (im[..., 1] < 0.35)
beyaz = (a > 0.5) & ~kirmizi
olcek = GEN / W
def konturlar(m):
    m8 = (m * 255).astype(np.uint8)
    cs, hi = cv2.findContours(m8, cv2.RETR_CCOMP, cv2.CHAIN_APPROX_NONE)
    out = []
    for c in cs:
        if cv2.contourArea(c) < 30: continue
        c = cv2.approxPolyDP(c, 0.7, True).reshape(-1, 2)
        out.append([[(x - W / 2) * olcek, (H / 2 - y) * olcek] for x, y in c])
    return out
json.dump({"beyaz": konturlar(beyaz), "kirmizi": konturlar(kirmizi), "genislik": GEN, "yukseklik": H * olcek}, open(sys.argv[2], "w"))
print("tamam", sys.argv[2], "beyaz", len(konturlar(beyaz)), "kırmızı", len(konturlar(kirmizi)))
