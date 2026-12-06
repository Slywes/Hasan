"""Yaprak kümesi dokusu üretici.

ambientCG LeafSet024 tek tek yaprak fotoğrafları içerir (3x3 ızgara). Bir ağaç kartına doğrudan
döşenince "yeşil nokta" deseni oluşur. Bu araç o yaprakları dal uçlarına dizerek tek bir sık
yaprak kümesi (dal + 900-1000 yaprak) dokusu üretir: Color, Opacity, NormalGL, Roughness.
Çıktı adları ambientCG düzeninde olduğundan önizleme ve Unity kurucusu aynı yoldan okur.

Kullanım: python3 yaprak_kumesi_uret.py <LeafSet024 klasörü> <çıktı klasörü> [ad]
"""
import math
import os
import random
import sys

from PIL import Image, ImageDraw, ImageEnhance, ImageFilter

S = 1024


def leaves(src):
    col = Image.open(os.path.join(src, "LeafSet024_1K-JPG_Color.jpg")).convert("RGB")
    op = Image.open(os.path.join(src, "LeafSet024_1K-JPG_Opacity.jpg")).convert("L")
    nrm = Image.open(os.path.join(src, "LeafSet024_1K-JPG_NormalGL.jpg")).convert("RGB")
    w = col.width // 3
    out = []
    for r in range(3):
        for c in range(3):
            box = (c * w, r * w, (c + 1) * w, (r + 1) * w)
            a = op.crop(box)
            bb = a.getbbox()
            if not bb: continue
            cc = col.crop(box).crop(bb); aa = a.crop(bb); nn = nrm.crop(box).crop(bb)
            out.append((cc, aa, nn))
    return out


def main(src, dst, name="YaprakKume", seed=11, n_leaves=230, dark=1.0):
    rnd = random.Random(seed)
    L = leaves(src)
    color = Image.new("RGB", (S, S), (52, 70, 34))     # kenar taşması için koyu yeşil zemin (alfa ile gizli)
    alpha = Image.new("L", (S, S), 0)
    normal = Image.new("RGB", (S, S), (128, 128, 255))
    dc = ImageDraw.Draw(color); da = ImageDraw.Draw(alpha)
    # dallar: alttan yukarı ve yanlara yayılan ince dallar
    tips = []
    base = (S * 0.5, S * 0.98)
    for b in range(7):
        ang = math.radians(-90 + rnd.uniform(-70, 70))
        L1 = rnd.uniform(0.55, 0.85) * S * 0.8
        x0, y0 = base
        pts = [(x0, y0)]
        for k in range(6):
            ang += rnd.uniform(-0.25, 0.25)
            x0 += math.cos(ang) * L1 / 6; y0 += math.sin(ang) * L1 / 6
            pts.append((x0, y0))
        for i in range(len(pts) - 1):
            wdt = int(10 - i * 1.4)
            dc.line([pts[i], pts[i + 1]], fill=(70, 52, 36), width=max(2, wdt)); da.line([pts[i], pts[i + 1]], fill=255, width=max(2, wdt))
        tips += pts[2:]
    # yapraklar: dal noktalarının çevresine, merkezde sık kenarda seyrek
    for i in range(n_leaves):
        if rnd.random() < 0.55 and tips:
            tx, ty = rnd.choice(tips); x = tx + rnd.gauss(0, 55); y = ty + rnd.gauss(0, 55)
        else:
            a = rnd.uniform(0, 2 * math.pi); r = math.sqrt(rnd.random()) * 0.44 * S
            x = S / 2 + math.cos(a) * r; y = S * 0.48 + math.sin(a) * r * 0.9
        if not (40 < x < S - 40 and 40 < y < S - 40): continue
        cc, aa, nn = rnd.choice(L)
        sz = rnd.uniform(38, 66)
        k = sz / max(cc.size)
        size = (max(4, int(cc.width * k)), max(4, int(cc.height * k)))
        rot = rnd.uniform(0, 360)
        c2 = cc.resize(size, Image.BILINEAR).rotate(rot, expand=True, resample=Image.BILINEAR)
        a2 = aa.resize(size, Image.BILINEAR).rotate(rot, expand=True, resample=Image.BILINEAR)
        n2 = nn.resize(size, Image.BILINEAR).rotate(rot, expand=True, resample=Image.BILINEAR, fillcolor=(128, 128, 255))
        # derinlik: merkeze yakın ve alttaki yapraklar gölgede (koyu), dıştakiler güneşte (sarımsı)
        d = math.hypot(x - S / 2, y - S * 0.45) / (S * 0.5)
        shade = (0.45 + 0.6 * min(1.0, d) + rnd.uniform(-0.12, 0.12)) * dark
        shade *= 0.85 + 0.3 * (1 - y / S)
        c2 = ImageEnhance.Brightness(c2).enhance(max(0.3, min(1.25, shade)))
        if rnd.random() < 0.25:   # bazı yapraklar soluk/sarımsı (yaz sonu)
            c2 = Image.blend(c2, Image.new("RGB", c2.size, (150, 140, 70)), 0.25)
        pos = (int(x - c2.width / 2), int(y - c2.height / 2))
        color.paste(c2, pos, a2); alpha.paste(a2, pos, a2); normal.paste(n2, pos, a2)
    alpha = alpha.point(lambda v: 255 if v > 110 else 0)
    color = color.filter(ImageFilter.SMOOTH)
    rough = Image.new("L", (S, S), 175)
    os.makedirs(dst, exist_ok=True)
    pre = os.path.join(dst, f"{name}_1K-JPG_")
    color.save(pre + "Color.jpg", quality=90); alpha.save(pre + "Opacity.jpg", quality=95)
    normal.save(pre + "NormalGL.jpg", quality=90); rough.save(pre + "Roughness.jpg", quality=85)
    print("yazıldı:", pre + "*.jpg")


if __name__ == "__main__":
    src, dst = sys.argv[1], sys.argv[2]
    main(src, os.path.join(dst, "YaprakKume"), "YaprakKume", 11, 900, 1.0)
    main(src, os.path.join(dst, "YaprakKume2"), "YaprakKume2", 23, 1000, 0.8)
