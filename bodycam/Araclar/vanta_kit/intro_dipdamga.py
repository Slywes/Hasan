"""Mermi dip damgası (headstamp) dokusu: halka yazı + kapsül. Renk + kabartma (yükseklik) haritası.
python3 intro_dipdamga.py <cikti_onek> "<ust yazi>" "<alt yazi>"   → <onek>_renk.png, <onek>_yukseklik.png"""
import sys, math
from PIL import Image, ImageDraw, ImageFont, ImageFilter
ON, UST, ALT = sys.argv[1], sys.argv[2], sys.argv[3]
N = 2048; c = N / 2
F = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", 150)
def halka_yazi(d, metin, r, bas_aci, yon, dolgu):
    # metni r yarıçaplı çember üzerine harf harf yerleştirir (yon=+1 saat yönü üstte, -1 altta)
    toplam = sum(d.textlength(h, font=F) for h in metin) * 1.08; aci = bas_aci - yon * toplam / r / 2
    for h in metin:
        w = d.textlength(h, font=F) * 1.08; a = aci + yon * w / r / 2
        harf = Image.new("L", (240, 240), 0); hd = ImageDraw.Draw(harf); hd.text((120, 120), h, font=F, fill=255, anchor="mm")
        harf = harf.rotate(-math.degrees(a) - (90 if yon > 0 else -90), resample=Image.BICUBIC)
        x, y = c + r * math.cos(a), c + r * math.sin(a); dolgu.paste(255, (int(x - 120), int(y - 120)), harf)
        aci += yon * w / r
yuk = Image.new("L", (N, N), 128); d = ImageDraw.Draw(yuk)
d.ellipse([40, 40, N - 40, N - 40], fill=150)                    # tabla
d.ellipse([110, 110, N - 110, N - 110], outline=110, width=26)    # çevre oluğu
yazi = Image.new("L", (N, N), 0)
halka_yazi(d, UST, 640, -math.pi / 2, +1, yazi); halka_yazi(d, ALT, 640, math.pi / 2, -1, yazi)
yuk.paste(95, (0, 0), yazi.filter(ImageFilter.GaussianBlur(1.5)))   # kazınmış yazı (çukur)
d.ellipse([c - 300, c - 300, c + 300, c + 300], fill=120)           # kapsül cebi
d.ellipse([c - 250, c - 250, c + 250, c + 250], fill=165)           # kapsül
d.ellipse([c - 60, c - 60, c + 60, c + 60], fill=150)               # iğne izi
yuk = yuk.filter(ImageFilter.GaussianBlur(2)); yuk.save(ON + "_yukseklik.png")
# renk: pirinç; kapsül biraz bakırımsı; yazı çukurları koyu
r = Image.new("RGB", (N, N), (176, 132, 62)); rd = ImageDraw.Draw(r)
rd.ellipse([c - 250, c - 250, c + 250, c + 250], fill=(170, 112, 70))
r.paste((88, 60, 26), (0, 0), yazi.filter(ImageFilter.GaussianBlur(2)))
r.save(ON + "_renk.png"); print("tamam", ON)
