# Karşı kıyı için 4 cephe tipi (renk + ışıma), 12 m karo: cam ofis, konut (balkonlu), koyu cam kule, beton blok. + YASAK BÖLGE tabelası.
import numpy as np
from PIL import Image, ImageDraw, ImageFont
OUT = "/home/user/Hasan/bodycam/Assets/Vanta/Dokular/"; N = 512; rng = np.random.default_rng(11)
def kaydet(ad, c, e):
    Image.fromarray((np.clip(c, 0, 1) * 255).astype(np.uint8)).save(OUT + ad + "_renk.png")
    Image.fromarray((np.clip(e, 0, 1) * 255).astype(np.uint8)).save(OUT + ad + "_isima.png")
def isik():
    p = rng.random()
    if p < 0.3: return np.array([1.0, 0.75, 0.45]) * (0.6 + 0.4 * rng.random())
    if p < 0.5: return np.array([0.8, 0.9, 1.0]) * (0.5 + 0.5 * rng.random())
    return None
# 1) cam ofis: 4 kat × 10 sütun, ince dikmeler, döşeme bantları, ofis floresanı yoğun
c = np.zeros((N, N, 3)) + [0.05, 0.07, 0.09]; e = np.zeros((N, N, 3)); fh = N // 4; cw = N // 10
for r in range(4):
    c[r * fh: r * fh + 10] = [0.18, 0.19, 0.2]
    lit = rng.random() < 0.7
    for k in range(10):
        x0 = k * cw + 2; x1 = (k + 1) * cw - 2; y0 = r * fh + 12; y1 = (r + 1) * fh - 2
        if lit and rng.random() < 0.8: e[y0:y1, x0:x1] = np.array([0.75, 0.85, 1.0]) * (0.4 + 0.3 * rng.random()); c[y0:y1, x0:x1] = [0.2, 0.24, 0.27]
    c[:, ::cw] = [0.25, 0.26, 0.27]
kaydet("sehir_ofis", c, e)
# 2) konut: 4 kat × 6 daire, balkon korkulukları, sıcak ışık seyrek, perdeler
c = np.zeros((N, N, 3)) + [0.5, 0.45, 0.38]; e = np.zeros((N, N, 3)); cw = N // 6
for r in range(4):
    for k in range(6):
        x0 = k * cw + 14; x1 = (k + 1) * cw - 14; y0 = r * fh + 20; y1 = (r + 1) * fh - 18
        c[y0:y1, x0:x1] = [0.08, 0.08, 0.09]; L = isik()
        if L is not None: e[y0:y1, x0:x1] = L; c[y0:y1, x0:x1] = L * 0.5; e[y0:y1, x0 + (x1 - x0) // 2:x1] *= 0.4
        c[y1 - 14:y1 + 6, x0 - 8:x1 + 8] = [0.3, 0.3, 0.32]   # balkon
kaydet("sehir_konut", c, e)
# 3) koyu cam kule: dikey çizgiler, çok seyrek ışık
c = np.zeros((N, N, 3)) + [0.02, 0.025, 0.03]; e = np.zeros((N, N, 3)); cw = N // 16; fh2 = N // 8
for r in range(8):
    for k in range(16):
        if rng.random() < 0.12: e[r * fh2 + 4:(r + 1) * fh2 - 3, k * cw + 2:(k + 1) * cw - 2] = np.array([0.8, 0.88, 1.0]) * 0.5
c[:, ::cw] = [0.12, 0.13, 0.14]; c[::fh2] = [0.08, 0.08, 0.09]
kaydet("sehir_kule", c, e)
# 4) beton blok: delikli pencereler, karışık ışık
c = np.zeros((N, N, 3)) + [0.42, 0.42, 0.4]; e = np.zeros((N, N, 3)); cw = N // 8
for r in range(4):
    for k in range(8):
        x0 = k * cw + 16; x1 = (k + 1) * cw - 16; y0 = r * fh + 30; y1 = (r + 1) * fh - 26
        c[y0:y1, x0:x1] = [0.06, 0.06, 0.07]; L = isik()
        if L is not None: e[y0:y1, x0:x1] = L * 0.9; c[y0:y1, x0:x1] = L * 0.45
c *= (0.9 + 0.2 * rng.random((N, N, 1)))
kaydet("sehir_beton", c, e)
# YASAK BÖLGE tabelası (İngilizce + işaret), 1024 × 640
im = Image.new("RGB", (1024, 640), (235, 235, 230)); d = ImageDraw.Draw(im)
d.rectangle([0, 0, 1024, 170], fill=(170, 20, 30)); f1 = ImageFont.truetype("/root/.fonts/Cinzel.ttf", 110)
d.text((512, 85), "WARNING", font=f1, fill=(255, 255, 255), anchor="mm")
f2 = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", 72); f3 = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", 44)
d.text((512, 280), "RESTRICTED AREA", font=f2, fill=(20, 20, 20), anchor="mm")
d.text((512, 390), "AUTHORIZED PERSONNEL ONLY", font=f3, fill=(20, 20, 20), anchor="mm")
d.text((512, 470), "USE OF DEADLY FORCE AUTHORIZED", font=f3, fill=(170, 20, 30), anchor="mm")
d.text((512, 570), "VANTA  ·  PIER 9", font=f3, fill=(60, 60, 60), anchor="mm")
im.save(OUT + "tabela_yasak.png"); print("ok")
