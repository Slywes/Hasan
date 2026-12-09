"""Açılış jeneriği yazı stili örnekleri: aynı kare üstünde 6 farklı yazı tipi/stil, sahneye yerleşik (perspektifli) görünüm.
python3 jenerik_stil.py <arka.png> <cikti_klasoru>"""
import sys, os, numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
ARKA, OUT = sys.argv[1], sys.argv[2]; os.makedirs(OUT, exist_ok=True)
FD = "/home/user/Hasan/bodycam/Assets/Vanta/Font/"
KIR = (200, 16, 46)
def F(ad, b, agirlik=None):
    f = ImageFont.truetype(ad if ad.startswith("/") else FD + ad, b)
    if agirlik is not None:
        try: f.set_variation_by_axes([agirlik])
        except Exception: pass
    return f
def persp_katsayi(dst, src):
    A = []; B = []
    for (x, y), (u, v) in zip(dst, src):
        A += [[x, y, 1, 0, 0, 0, -u * x, -u * y], [0, 0, 0, x, y, 1, -v * x, -v * y]]; B += [u, v]
    return np.linalg.solve(np.array(A, float), np.array(B, float)).tolist()
def yerlestir(arka, kart, dort):
    """kart (RGBA) → arka üstünde dört köşe (sol üst, sağ üst, sağ alt, sol alt) — yüzeye yatık görünüm"""
    W, H = arka.size; w, h = kart.size
    k = persp_katsayi(dort, [(0, 0), (w, 0), (w, h), (0, h)])
    t = kart.transform((W, H), Image.PERSPECTIVE, k, Image.BICUBIC); arka.alpha_composite(t)
def kart_ciz(boyut, fn):
    k = Image.new("RGBA", boyut, (0, 0, 0, 0)); d = ImageDraw.Draw(k); fn(k, d); return k
def golge(k, r=6, a=0.55):
    g = Image.new("RGBA", k.size, (0, 0, 0, 0)); g.putalpha(k.getchannel("A").filter(ImageFilter.GaussianBlur(r)).point(lambda v: int(v * a)))
    o = Image.new("RGBA", k.size, (0, 0, 0, 0)); o.alpha_composite(g, (4, 6)); o.alpha_composite(k); return o

ROL, AD = "Directed by", "TERION INTERACTIVE"
STIL = {}
def s1(k, d):   # GTA usulü: sıkışık kalın, büyük isim, küçük rol üstte
    d.text((10, 4), ROL, font=F("Oswald[wght].ttf", 46, 500), fill=(225, 230, 232, 235))
    d.text((6, 52), AD, font=F("Oswald[wght].ttf", 120, 700), fill=(236, 240, 242, 245))
STIL["1 · GTA USULÜ (Oswald)"] = ((1300, 200), s1, "masa")
def s2(k, d):   # Bebas: geniş aralıklı, kırmızı rol
    d.text((8, 6), "D I R E C T E D   B Y", font=F("BebasNeue-Regular.ttf", 44), fill=KIR + (255,))
    d.text((4, 52), "T E R I O N   I N T E R A C T I V E", font=F("BebasNeue-Regular.ttf", 104), fill=(238, 234, 228, 250))
STIL["2 · GENİŞ ARALIKLI (Bebas Neue)"] = ((1900, 180), s2, "masa")
def s3(k, d):   # dram serif: italik rol + büyük harf isim
    d.text((10, 0), "Directed by", font=F("CormorantGaramond[wght].ttf", 58, 400), fill=(214, 206, 192, 240))
    d.text((6, 62), AD, font=F("CormorantGaramond[wght].ttf", 112, 600), fill=(240, 234, 222, 250))
STIL["3 · SİNEMA SERİF (Cormorant)"] = ((1500, 200), s3, "masa")
def s4(k, d):   # Cinzel + ince kırmızı çizgi (VANTA logosuyla akraba)
    d.text((12, 0), "DIRECTED BY", font=F("/root/.fonts/Cinzel.ttf", 40), fill=(190, 182, 170, 240))
    d.line([(14, 54), (300, 54)], fill=KIR + (255,), width=3)
    d.text((8, 66), AD, font=F("/root/.fonts/Cinzel.ttf", 100), fill=(240, 234, 224, 250))
STIL["4 · VANTA SERİF (Cinzel)"] = ((1500, 190), s4, "masa")
def s5(k, d):   # daktilo: dosya etiketi, damga hissi
    d.rectangle([0, 0, 1180, 200], fill=(214, 200, 168, 235))
    d.text((24, 16), "DIRECTED BY:", font=F("SpecialElite-Regular.ttf", 44), fill=(40, 34, 28, 255))
    d.text((24, 74), AD, font=F("SpecialElite-Regular.ttf", 92), fill=(28, 24, 20, 255))
    d.rectangle([900, 18, 1160, 70], outline=(170, 20, 28, 230), width=4); d.text((918, 22), "CLASSIFIED", font=F("SpecialElite-Regular.ttf", 36), fill=(170, 20, 28, 230))
STIL["5 · DOSYA ETİKETİ (Special Elite)"] = ((1180, 200), s5, "masa")
def s6(k, d):   # minimal: dikey kırmızı çubuk, ince/kalın Barlow
    d.rectangle([0, 6, 7, 176], fill=KIR + (255,))
    d.text((28, 0), ROL.upper(), font=F("BarlowCondensed-Light.ttf", 50), fill=(205, 200, 194, 240))
    d.text((26, 56), AD, font=F("BarlowCondensed-SemiBold.ttf", 118), fill=(240, 236, 230, 250))
STIL["6 · MİNİMAL (Barlow Condensed)"] = ((1250, 190), s6, "masa")

arka0 = Image.open(ARKA).convert("RGBA"); W, H = arka0.size; s = W / 1920
# masa yüzeyine yatık dört köşe (kamera perspektifine uygun yamuk)
MASA = [(int(x * s), int(y * s)) for x, y in ((470, 640), (1260, 470), (1330, 600), (520, 800))]
imler = []
for ad, (boyut, fn, yer) in STIL.items():
    im = arka0.copy(); k = golge(kart_ciz(boyut, fn)); yerlestir(im, k, MASA)
    d = ImageDraw.Draw(im); d.text((int(30 * s), int(24 * s)), ad, font=F("/usr/share/fonts/opentype/inter/Inter-Medium.otf", int(30 * s)), fill=(255, 255, 255, 230))
    im = im.convert("RGB"); im.save(os.path.join(OUT, f"stil_{ad[0]}.jpg"), quality=92); imler.append(im)
w2, h2 = W // 2, H // 2; m = Image.new("RGB", (w2 * 2, h2 * 3))
for i, im in enumerate(imler): m.paste(im.resize((w2, h2), Image.LANCZOS), ((i % 2) * w2, (i // 2) * h2))
m.save(os.path.join(OUT, "jenerik_stiller.jpg"), quality=90); print("tamam")
