"""VANTA ana menü taslağı: arka plan resmi + akan kan + logo (yazı) + menü yazıları → PNG (ve istenirse kısa video kareleri).
python3 menu_taslak.py <arka.png> <cikti.png> [t=1.0]   (t: kan akışı 0..1)"""
import sys, math
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
KOK = "/home/user/Hasan/bodycam/"
ARKA, CIK = sys.argv[1], sys.argv[2]; T = float(sys.argv[3]) if len(sys.argv) > 3 else 1.0
W, H = 1920, 1080
arka0 = Image.open(ARKA).convert("RGB").resize((W, H), Image.LANCZOS)
KAY = 110   # fotoğrafı sağa kaydır: sol menü alanı boş kalsın (sol kenar duvar dokusuyla uzatılır)
arka = Image.new("RGB", (W, H)); arka.paste(arka0, (KAY, 0)); arka.paste(arka0.crop((0, 0, KAY, H)).transpose(Image.FLIP_LEFT_RIGHT), (0, 0))
KIRMIZI = (200, 16, 46)

def kan_katmani(damlalar, t, olc=2):
    """damlalar: (x, y0, uzunluk, kalinlik, gecikme) piksel; t 0..1 → RGBA kan (ıslak, koyu, parlak kenar)"""
    w, h = W * olc, H * olc; a = np.zeros((h, w), np.float32)
    yy, xx = np.mgrid[0:h, 0:w]
    for (x, y0, L, k, gec) in damlalar:
        tt = np.clip((t - gec) / (1 - gec + 1e-6), 0, 1); tt = 1 - (1 - tt) ** 2; boy = L * tt * olc
        if boy < 2: continue
        x *= olc; y0 *= olc; k *= olc
        # gövde: aşağı doğru hafif incelen, kıvrımlı
        for s in np.linspace(0, boy, int(boy / 2) + 2):
            r = k * (0.55 + 0.45 * math.exp(-s / (boy * 0.5 + 1))) * (1 + 0.12 * math.sin(s * 0.05 + x))
            cx = x + 3 * olc * math.sin(s * 0.012 + x * 0.1)
            yi0, yi1 = int(y0 + s - r), int(y0 + s + r) + 1; xi0, xi1 = int(cx - r), int(cx + r) + 1
            sub = (xx[yi0:yi1, xi0:xi1] - cx) ** 2 + (yy[yi0:yi1, xi0:xi1] - (y0 + s)) ** 2 <= r * r
            a[yi0:yi1, xi0:xi1] = np.maximum(a[yi0:yi1, xi0:xi1], sub)
        # uçta damla (birikmiş)
        r = k * 1.35; cy = y0 + boy; cx = x + 3 * olc * math.sin(boy * 0.012 + x * 0.1)
        yi0, yi1, xi0, xi1 = int(cy - r), int(cy + r) + 1, int(cx - r), int(cx + r) + 1
        sub = (xx[yi0:yi1, xi0:xi1] - cx) ** 2 + ((yy[yi0:yi1, xi0:xi1] - cy) * 0.85) ** 2 <= r * r
        a[yi0:yi1, xi0:xi1] = np.maximum(a[yi0:yi1, xi0:xi1], sub)
    am = Image.fromarray((a * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2 * olc))
    a = np.asarray(am).astype(np.float32) / 255
    # ıslak görünüm: kenara yakın koyu, sol üstten parlak çizgi
    gx = np.roll(a, 2 * olc, 1) - a; gy = np.roll(a, 2 * olc, 0) - a
    parlak = np.clip(-(gx * 0.6 + gy * 0.8), 0, 1) * 1.6
    ic = np.asarray(am.filter(ImageFilter.GaussianBlur(4 * olc))).astype(np.float32) / 255
    r = 0.10 + 0.17 * ic; g = 0.006 + 0.006 * ic; b = 0.008 + 0.008 * ic
    rgb = np.stack([r + parlak * 0.45, g + parlak * 0.22, b + parlak * 0.2], -1)
    img = np.dstack([np.clip(rgb, 0, 1) * 255, a * 235]).astype(np.uint8)
    return Image.fromarray(img, "RGBA").resize((W, H), Image.LANCZOS)

# fotoğrafın üst kenarından (Marcus'un başının üstü) akan kan
DAMLA = [(1032 + KAY, 66, 360, 10, 0.0), (1060 + KAY, 68, 170, 6.5, 0.18), (1006 + KAY, 64, 95, 5, 0.35), (1092 + KAY, 70, 480, 8, 0.06)]
im = arka.copy().convert("RGBA")
# lamba sıcaklığı / köşe kararması (sol menü tarafı daha karanlık)
yy, xx = np.mgrid[0:H, 0:W]
vin = np.clip(1 - (((xx - W * 0.62) / (W * 0.75)) ** 2 + ((yy - H * 0.5) / (H * 0.8)) ** 2) * 0.55, 0.25, 1)
sol = np.clip((xx / W - 0.05) / 0.35, 0.35, 1)
arr = np.asarray(im).astype(np.float32); arr[..., :3] *= (vin * sol)[..., None]; im = Image.fromarray(arr.clip(0, 255).astype(np.uint8), "RGBA")
im.alpha_composite(kan_katmani(DAMLA, T))

# logo: VANTA yazısı (harf_renk: beyaz zemin üstünde gri harf → alfa)
lg = Image.open(KOK + "Assets/Vanta/Logo/harf_renk.png")
alfa = lg.getchannel("A")
lw = 470; lh = int(lw * lg.height / lg.width); alfa = alfa.resize((lw, lh), Image.LANCZOS)
logo = Image.new("RGBA", (lw, lh), (236, 232, 226, 0)); logo.putalpha(alfa)
LX, LY = 110, 140; im.alpha_composite(logo, (LX, LY))
d = ImageDraw.Draw(im)
# logonun ortasından inen kırmızı çizgi + damla
cx = LX + lw // 2; d.line([(cx, LY - 14), (cx, LY + lh + 26)], fill=KIRMIZI + (255,), width=3)
im.alpha_composite(kan_katmani([(cx * W / W, LY + lh + 24, 26 * T, 2.6, 0.0)], 1.0) if T > 0 else Image.new("RGBA", (W, H)))
d = ImageDraw.Draw(im)
f_alt = ImageFont.truetype("/usr/share/fonts/opentype/inter/Inter-Light.otf", 14)
alt = "VANGUARD  ARMED  TACTICAL  RESPONSE  AGENCY"; tw = d.textlength(alt, font=f_alt)
d.text((LX + lw / 2 - tw / 2, LY + lh + 52), alt, font=f_alt, fill=(150, 146, 140, 255))
# menü
f_m = ImageFont.truetype("/usr/share/fonts/opentype/inter/Inter-Light.otf", 25)
f_s = ImageFont.truetype("/usr/share/fonts/opentype/inter/Inter-Medium.otf", 25)
def aralikli(s): return "  ".join(s) if False else " ".join(list(s)).replace("   ", "     ")
MADDE = ["DEVAM ET", "YENİ OYUN", "BÖLÜM SEÇ", "AYARLAR", "EMEĞİ GEÇENLER", "ÇIKIŞ"]
y = 480
for i, m in enumerate(MADDE):
    secili = i == 0; x = 140 + (14 if secili else 0)
    if secili:
        d.rectangle([(124, y + 3), (127, y + 29)], fill=KIRMIZI + (255,))
    d.text((x, y), aralikli(m), font=f_s if secili else f_m, fill=(240, 236, 230, 255) if secili else (150, 146, 140, 255))
    y += 56
f_k = ImageFont.truetype("/usr/share/fonts/opentype/inter/Inter-Regular.otf", 16)
d.text((140, 960), "BÖLÜM 1  ·  CHAIN OF CUSTODY  ·  %42", font=f_k, fill=(120, 116, 110, 255))
d.text((140, 990), "ENTER  SEÇ        ESC  GERİ", font=f_k, fill=(90, 87, 82, 255))
# gren
g = np.random.default_rng(3).normal(0, 7, (H, W, 1)); arr = np.asarray(im.convert("RGB")).astype(np.float32) + g
Image.fromarray(arr.clip(0, 255).astype(np.uint8)).save(CIK, quality=92)
print("tamam", CIK)
