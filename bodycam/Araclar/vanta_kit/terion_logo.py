"""Terion Teknoloji logosu (yaklaşık yeniden çizim; asıl dosya gelince değiştirilecek): beyaz yazı, kırmızı i noktası + o çemberi/noktası.
python3 terion_logo.py <cikti.png> [genislik=2400]  → şeffaf arka planlı PNG (+ _kirmizi.png maske: yalnız kırmızı öğeler)"""
import sys
from PIL import Image, ImageDraw, ImageFont
CIK = sys.argv[1]; W = int(sys.argv[2]) if len(sys.argv) > 2 else 2400
KALIN = "/usr/share/fonts/opentype/inter/Inter-ExtraBold.otf"; INCE = "/usr/share/fonts/opentype/inter/Inter-Thin.otf"
H = int(W * 0.36); im = Image.new("RGBA", (W, H), (0, 0, 0, 0)); km = Image.new("L", (W, H), 0)
d = ImageDraw.Draw(im); dk = ImageDraw.Draw(km)
BEYAZ = (255, 255, 255, 255); KIRMIZI = (214, 30, 36, 255)
fs = int(H * 0.78); f = ImageFont.truetype(KALIN, fs)
x0 = int(W * 0.02); y0 = int(H * 0.0)
# "Ter" + noktasız "ı" + [o yerine çember] + "n"
d.text((x0, y0), "Ter", font=f, fill=BEYAZ); x = x0 + d.textlength("Ter", font=f)
d.text((x, y0), "ı", font=f, fill=BEYAZ); bx = d.textbbox((x, y0), "ı", font=f); x += d.textlength("ı", font=f)
xb = d.textbbox((x0, y0), "x", font=f)   # x yüksekliği
xh_top, taban = xb[1], xb[3]; xh = taban - xh_top
# i noktası (kırmızı)
cx = (bx[0] + bx[2]) / 2; r = (bx[2] - bx[0]) * 0.62; cy = xh_top - r * 1.55
for dd in (d, dk): dd.ellipse([cx - r, cy - r, cx + r, cy + r], fill=KIRMIZI if dd is d else 255)
# o: ince kırmızı çember + iri kırmızı nokta
oc_x = x + xh * 0.62; oc_y = xh_top + xh / 2; R = xh * 0.58
for dd in (d, dk):
    dd.ellipse([oc_x - R, oc_y - R, oc_x + R, oc_y + R], outline=KIRMIZI if dd is d else 255, width=max(3, int(xh * 0.022)))
    rr = R * 0.40; dd.ellipse([oc_x - rr, oc_y - rr, oc_x + rr, oc_y + rr], fill=KIRMIZI if dd is d else 255)
x = oc_x + R + xh * 0.06
d.text((x, y0), "n", font=f, fill=BEYAZ); x_son = x + d.textlength("n", font=f)
# "Teknoloji": ince, geniş aralıklı, "Terion" genişliğine yayılmış
f2 = ImageFont.truetype(INCE, int(H * 0.15)); harfler = "Teknoloji"; ty = taban + int(H * 0.06)
toplam = x_son - x0 - xh * 0.08; adim = toplam / (len(harfler) - 1)
for i, h in enumerate(harfler):
    hx = x0 + xh * 0.05 + i * adim - (d.textlength(h, font=f2) / 2 if i else 0)
    d.text((hx, ty), h, font=f2, fill=BEYAZ)
bb = im.getbbox(); im = im.crop(bb); km = km.crop(bb)
im.save(CIK); km.save(CIK[:-4] + "_kirmizi.png"); print("tamam", CIK, im.size)
