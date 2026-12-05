"""Terion logosunu kaynak PDF'ten (Illustrator, 4 varyant) üretir: yalnız yazı (ok işareti yok), beyaz + tema altını (VANTA #C8A55A),
alt satır 'Technology'. Siyah zeminli beyaz varyant → alfa; renkli varyanttaki yeşil → altın maskesi.
python3 terion_logo_pdf.py <kaynak.pdf> <cikti.png> [kirmizi|altin]"""
import sys, subprocess, tempfile, os
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
PDF, CIK = sys.argv[1], sys.argv[2]
RENKLER = {"altin": (200, 165, 90), "kirmizi": (200, 22, 28)}   # VANTA altını / RDR tarzı koyu kırmızı
ALTIN = np.array(RENKLER.get(sys.argv[3] if len(sys.argv) > 3 else "kirmizi", (200, 22, 28))) / 255
tmp = tempfile.mkdtemp(); subprocess.run(["pdftocairo", "-png", "-r", "600", "-singlefile", PDF, os.path.join(tmp, "s")], check=True)
im = np.asarray(Image.open(os.path.join(tmp, "s.png")).convert("RGB")).astype(np.float32) / 255
xs = int(np.argmax(im[10, :, 0] > 0.5)); ysn = int(np.argmax(im[:, 10, 1] > 0.5))
sol = im[:ysn, :xs]; sag = im[:ysn, xs:]
alfa = sol.mean(2)
def kutu(m):
    y, x = np.where(m); return y.min(), y.max(), x.min(), x.max()
b1 = kutu(alfa > 0.5); b2 = kutu(sag.mean(2) < 0.6)
dy, dx = b2[0] - b1[0], b2[2] - b1[2]
# ok işaretini at: sol kenardan itibaren, işaretten sonraki ilk boş sütun aralığından öncesi silinir
sut = alfa[b1[0]:b1[1] + 1].max(0) > 0.05; x = b1[2]
while sut[x]: x += 1          # ok işareti
while not sut[x]: x += 1      # boşluk → yazının başı ('T')
yazi_x0 = x
A = alfa.copy(); A[:, :yazi_x0 - 5] = 0; A[:, b1[3] + 3:] = 0; A[:b1[0] - 3] = 0; A[b1[1] + 3:] = 0
# yeşil maskesi (renkli varyanttan, hizalanmış)
Rg = np.zeros_like(sol); h, w = sol.shape[:2]
Rg[max(0, -dy):h - max(0, dy), max(0, -dx):w - max(0, dx)] = sag[max(0, dy):h + min(0, dy), max(0, dx):w + min(0, dx)][:h - abs(dy), :w - abs(dx)]
yesil = np.clip((Rg[..., 1] - np.maximum(Rg[..., 0], Rg[..., 2])) / 0.3, 0, 1)
yesil = np.asarray(Image.fromarray((yesil * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(3))).astype(np.float32) / 255
# alt satırı ('Teknoloji') sil → 'Technology' yaz
satir = A[:, yazi_x0:].max(1) > 0.05; ys = np.where(satir)[0]; y0, y1 = ys.min(), ys.max()
y = y1
while satir[y]: y -= 1        # alt yazı bandı
ty0 = y + 1
while not satir[y]: y -= 1
ust_taban = y
alt_bant = A[ty0:y1 + 1, yazi_x0:]; cx = np.where(alt_bant.max(0) > 0.05)[0]; tx0, tx1 = yazi_x0 + cx[0], yazi_x0 + cx[-1]
T_y = np.where(A[ty0:y1 + 1, tx0:tx0 + int((tx1 - tx0) * 0.03)].max(1) > 0.05)[0]; cap_h = T_y.max() - T_y.min() + 1
A[ty0 - 2:, :] = 0; yesil[ty0 - 2:, :] = 0
renk = np.ones(A.shape + (3,)) * (1 - yesil[..., None]) + ALTIN * yesil[..., None]
out = Image.fromarray((np.dstack([renk, A]).clip(0, 1) * 255).astype(np.uint8), "RGBA"); d = ImageDraw.Draw(out)
FN = "/usr/share/fonts/opentype/inter/Inter-ExtraLight.otf"
for fs in range(20, 800, 2):
    f = ImageFont.truetype(FN, fs); bb = d.textbbox((0, 0), "T", font=f)
    if bb[3] - bb[1] >= cap_h: break
harf = "Technology"; son_w = d.textlength(harf[-1], font=f); adim = (tx1 - tx0 - son_w) / (len(harf) - 1); bbT = d.textbbox((0, 0), "T", font=f)
for i, c in enumerate(harf): d.text((tx0 + i * adim, ty0 + T_y.min() - bbT[1]), c, font=f, fill=(255, 255, 255, 255))
bb = out.getbbox(); out = out.crop((bb[0] - 20, bb[1] - 20, bb[2] + 20, bb[3] + 20)); out.save(CIK); print("tamam", CIK, out.size)
