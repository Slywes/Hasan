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
# torna izi: ince eş merkezli halkalar (gerçek kovan diplerindeki işleme izi)
for r_ in range(120, N // 2 - 40, 9):
    d.ellipse([c - r_, c - r_, c + r_, c + r_], outline=124 + (r_ // 9) % 3 * 3, width=3)
d.ellipse([110, 110, N - 110, N - 110], outline=105, width=30)    # çevre oluğu (ekstraktör)
yazi = Image.new("L", (N, N), 0)
halka_yazi(d, UST, 640, -math.pi / 2, +1, yazi)
if ALT:
    parca = ALT.split("|")   # "5.56|26" → sol-alt ve sağ-alt, ortada NATO işareti
    if len(parca) == 2:
        halka_yazi(d, parca[0], 640, math.pi / 2 + 0.62, -1, yazi); halka_yazi(d, parca[1], 640, math.pi / 2 - 0.55, -1, yazi)
        yd = ImageDraw.Draw(yazi); nx, ny, nr = c, c + 640, 78   # NATO: daire içinde artı
        yd.ellipse([nx - nr, ny - nr, nx + nr, ny + nr], outline=255, width=22); yd.line([nx - nr, ny, nx + nr, ny], fill=255, width=22); yd.line([nx, ny - nr, nx, ny + nr], fill=255, width=22)
    else: halka_yazi(d, ALT, 640, math.pi / 2, -1, yazi)
yuk.paste(88, (0, 0), yazi.filter(ImageFilter.GaussianBlur(0.8)))   # basılmış yazı: keskin, derin çukur
# yazı kenarında hafif taşma (metal itilmiş, kabarık kenar)
kenar = yazi.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(3)); kenar = Image.eval(kenar, lambda v: v // 6)
yuk = Image.composite(yuk, Image.eval(yuk, lambda v: min(255, v + 10)), Image.eval(yazi, lambda v: 255 if v > 30 else 0)) if False else yuk
d = ImageDraw.Draw(yuk)
d.ellipse([c - 300, c - 300, c + 300, c + 300], fill=116)           # kapsül cebi
for a0 in (0, 120, 240):                                            # sıkma (crimp) izleri: üç kısa yay
    d.arc([c - 335, c - 335, c + 335, c + 335], a0 + 20, a0 + 75, fill=100, width=26)
d.ellipse([c - 250, c - 250, c + 250, c + 250], fill=160)           # kapsül
d.ellipse([c - 70, c - 70, c + 70, c + 70], fill=146)               # iğne izi
yuk = yuk.filter(ImageFilter.GaussianBlur(1.2)); yuk.save(ON + "_yukseklik.png")
r = Image.new("RGB", (N, N), (176, 132, 62)); rd = ImageDraw.Draw(r)
rd.ellipse([c - 250, c - 250, c + 250, c + 250], fill=(168, 118, 78))
r.paste((92, 62, 28), (0, 0), yazi.filter(ImageFilter.GaussianBlur(1.5)))
r.save(ON + "_renk.png"); print("tamam", ON)
