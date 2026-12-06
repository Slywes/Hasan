"""Terion logosunu kaynak PDF'ten (Illustrator, 4 varyant) üretir: yalnız yazı (ok işareti yok), beyaz + tema altını (VANTA #C8A55A),
alt satır 'Technology'. Siyah zeminli beyaz varyant → alfa; renkli varyanttaki yeşil → altın maskesi.
python3 terion_logo_pdf.py <kaynak.pdf> <cikti.png> [kirmizi|altin] [stil A|B|C|D] [alt yazı]"""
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
STIL = sys.argv[4] if len(sys.argv) > 4 else "C"; METIN = sys.argv[5] if len(sys.argv) > 5 else "Technology"
KIRMIZI_C = tuple(int(c * 255) for c in ALTIN) + (255,)
def font_bul(yol, boy, varyant=None):
    f = ImageFont.truetype(yol, boy)
    if varyant:
        try: f.set_variation_by_name(varyant)
        except Exception: pass
    return f
def boy_ayarla(yol, hedef_h, harf="I", varyant=None):
    for fs in range(10, 900, 2):
        f = font_bul(yol, fs, varyant); bb_ = d.textbbox((0, 0), harf, font=f)
        if bb_[3] - bb_[1] >= hedef_h: return f
    return f
def yay(metin, f, x_bas, x_son, y_ust):
    """harfleri x_bas–x_son arasına eşit aralıkla yay (ilk harf solda, son harf sağda biter)"""
    bbH = d.textbbox((0, 0), metin[0], font=f); son_w = d.textlength(metin[-1], font=f); adim = (x_son - x_bas - son_w) / (len(metin) - 1)
    for i, c in enumerate(metin): d.text((x_bas + i * adim, y_ust - bbH[1]), c, font=f, fill=(255, 255, 255, 255))
ust = ty0 + T_y.min()
if STIL == "A":   # Josefin Sans büyük harf, geniş aralık, tam genişlik
    f = boy_ayarla("/root/.fonts/JosefinSans.ttf", int(cap_h * 0.92), "I", "Light"); yay(METIN.upper(), f, tx0, tx1, ust)
elif STIL == "B":   # Inter Medium büyük harf, ortada, iki yanında ince kırmızı çizgi
    m = METIN.upper(); f = boy_ayarla("/usr/share/fonts/opentype/inter/Inter-Medium.otf", int(cap_h * 0.72))
    aralik = int(cap_h * 0.55); harf_w = [d.textlength(c, font=f) for c in m]; gen = sum(harf_w) + aralik * (len(m) - 1)
    cx = (tx0 + tx1) / 2; x = cx - gen / 2; bbH = d.textbbox((0, 0), "I", font=f); hy = ust + int(cap_h * 0.14)
    for c, w in zip(m, harf_w): d.text((x, hy - bbH[1]), c, font=f, fill=(255, 255, 255, 255)); x += w + aralik
    ortay = hy + (bbH[3] - bbH[1]) / 2; kal = max(3, int(cap_h * 0.07)); bos = int(cap_h * 0.9)
    d.rectangle([tx0, ortay - kal / 2, cx - gen / 2 - bos, ortay + kal / 2], fill=KIRMIZI_C); d.rectangle([cx + gen / 2 + bos, ortay - kal / 2, tx1, ortay + kal / 2], fill=KIRMIZI_C)
elif STIL == "D":   # JetBrains Mono büyük harf, önde kırmızı nokta
    m = METIN.upper(); f = boy_ayarla("/usr/share/fonts/truetype/jetbrains-mono/JetBrainsMono-Light.ttf" if os.path.exists("/usr/share/fonts/truetype/jetbrains-mono/JetBrainsMono-Light.ttf") else "/usr/share/fonts/truetype/dejavu/DejaVuSansMono.ttf", int(cap_h * 0.8))
    r_ = int(cap_h * 0.36); bbH = d.textbbox((0, 0), "I", font=f); orta = ust + (bbH[3] - bbH[1]) / 2
    d.ellipse([tx0, orta - r_, tx0 + 2 * r_, orta + r_], fill=KIRMIZI_C); yay(m, f, tx0 + 2 * r_ + int(cap_h * 1.2), tx1, ust)
else:   # C: ince küçük harf, geniş aralık (orijinal 'Teknoloji' stili)
    f = boy_ayarla("/usr/share/fonts/opentype/inter/Inter-ExtraLight.otf", cap_h, "T"); yay(METIN, f, tx0, tx1, ust)
bb = out.getbbox(); out = out.crop((bb[0] - 20, bb[1] - 20, bb[2] + 20, bb[3] + 20)); out.save(CIK); print("tamam", CIK, out.size)
