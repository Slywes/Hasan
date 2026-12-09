# SWAT Operator dokularını VANTA paletine çevirir (lisans: türetilen dokular Assets/Fab altında kalır, repoya girmez).
# Gövde: parlaklık korunarak palete eşlenir; kafatası arması → VANTA işleme mührü. Kafa: ten/göz (doygun sıcak) korunur.
import numpy as np, sys
from PIL import Image
K = "/home/user/Hasan/bodycam/Assets/Fab/SWATOperator/Karakter/Dokular/"
LOGO = "/home/user/Hasan/bodycam/Assets/Vanta/Logo/"
PAL = {"gece": ((0.008, 0.01, 0.018), (0.17, 0.18, 0.22)), "col": ((0.16, 0.12, 0.07), (0.86, 0.74, 0.55)), "liman": ((0.03, 0.035, 0.04), (0.45, 0.47, 0.5))}
def eslem(rgb, koyu, acik, maske=None):
    a = np.asarray(rgb).astype(np.float32) / 255
    L = (a[..., 0] * 0.3 + a[..., 1] * 0.59 + a[..., 2] * 0.11)[..., None]
    L = np.clip((L - 0.05) / 0.55, 0, 1) ** 1.15
    y = np.array(koyu) * (1 - L) + np.array(acik) * L
    y = y ** (1 / 2.2)   # doğrusal → sRGB
    if maske is not None: y = a * maske[..., None] + y * (1 - maske[..., None])
    return Image.fromarray((np.clip(y, 0, 1) * 255).astype(np.uint8))
govde = Image.open(K + "Siyah/Body_BaseColor.png").convert("RGB"); bas = Image.open(K + "Siyah/HeadGear_BaseColor.png").convert("RGB")
h = np.asarray(bas.convert("HSV")).astype(np.float32) / 255
ten = ((h[..., 1] > 0.18) & (h[..., 2] > 0.25)).astype(np.float32)   # ten, dudak: doygun → koru
ten[1010:, 1150:] = 1.0   # yüz + göz bloğu (sağ alt) tamamen korunur
arma = Image.open(LOGO + "arma_renk.png").convert("RGBA")
for ad, (koyu, acik) in PAL.items():
    import os; d = K + f"VANTA_{ad}/"; os.makedirs(d, exist_ok=True)
    g = eslem(govde, koyu, acik)
    # kafatası arması bölgesi (2048 uzayında) → VANTA mührü
    x0, y0, x1, y1 = 600, 1160, 1020, 1500
    from PIL import ImageDraw, ImageFilter
    ga = np.asarray(g); kenar = np.concatenate([ga[y0 - 20:y0, x0:x1].reshape(-1, 3), ga[y1:y1 + 20, x0:x1].reshape(-1, 3)])
    zemin = tuple(int(v) for v in np.median(kenar, axis=0))
    yama = Image.new("RGB", (x1 - x0, y1 - y0), zemin); mk = Image.new("L", (x1 - x0, y1 - y0), 0)
    ImageDraw.Draw(mk).rectangle([0, 0, x1 - x0, y1 - y0], fill=255); mk = mk.filter(ImageFilter.GaussianBlur(8))
    g.paste(yama, (x0, y0), mk)   # kafatası arması silinir, kumaş tonuyla yumuşak kaynaşır
    m = arma.resize((300, 300)); g.paste(m, (x0 + 60, y0 + 20), m)
    g.save(d + "Body_BaseColor.png"); eslem(bas, koyu, acik, ten).save(d + "HeadGear_BaseColor.png")
    for f in ("Body_Normal.png", "Body_MaskMap.png", "HeadGear_Normal.png", "HeadGear_MaskMap.png", "HeadGear_Emissive.png"):
        Image.open(K + "Siyah/" + f).save(d + f)
    print("ok", ad)
