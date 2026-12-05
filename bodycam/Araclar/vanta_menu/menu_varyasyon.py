"""VANTA ana menü: fotoğrafın hikâye aşamaları (0 temiz, 1 daire, 2 karalama + yırtık, 3 ikiye bölünmüş) ve sol menü stilleri (A sade, B dosya, C sansür, D ip).
python3 menu_varyasyon.py <arka> <cikti_klasoru>  → stiller.jpg (aşama 0, 4 stil) + asamalar.jpg (stil A, 4 aşama) + tek tek PNG"""
import sys, math, os
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops
KOK = "/home/user/Hasan/bodycam/"
ARKA, OUT = sys.argv[1], sys.argv[2]; os.makedirs(OUT, exist_ok=True)
W, H = 1920, 1080; ODA = "oda" in os.path.basename(ARKA); KAY = 0 if ODA else 110; S = 1920 / 1672
KIRMIZI = (200, 16, 46); KALEM = (176, 22, 26)
def P(x, y): return (x * S + KAY, y * S)            # orijinal resim koordinatı → tuval
MARCUS = P(985, 300) if ODA else P(885, 262); DUSTY = P(870, 335) if ODA else P(680, 330); YIRTIK_X = P(930, 0)[0] if ODA else P(792, 0)[0]
FOTO_UST = P(0, 207)[1] if ODA else 66; KAN_OLC = 0.55 if ODA else 1.0
FONT = {"ince": "/usr/share/fonts/opentype/inter/Inter-Light.otf", "orta": "/usr/share/fonts/opentype/inter/Inter-Medium.otf",
        "normal": "/usr/share/fonts/opentype/inter/Inter-Regular.otf", "mono": "/usr/share/fonts/truetype/freefont/FreeMono.ttf",
        "monok": "/usr/share/fonts/truetype/freefont/FreeMonoBold.ttf", "cinzel": "/root/.fonts/Cinzel.ttf"}
def F(ad, b): return ImageFont.truetype(FONT[ad], b)
rng = np.random.default_rng(7)

def arka_yukle():
    a0 = Image.open(ARKA).convert("RGB").resize((W, H), Image.LANCZOS)
    a = Image.new("RGB", (W, H)); a.paste(a0, (KAY, 0)); a.paste(a0.crop((0, 0, KAY, H)).transpose(Image.FLIP_LEFT_RIGHT), (0, 0))
    return a

def kalem_cizgi(d, pts, gen, renk=KALEM, alfa=225):
    d.line([tuple(map(float, p)) for p in pts], fill=renk + (alfa,), width=gen, joint="curve")

def katman(): return Image.new("RGBA", (W, H), (0, 0, 0, 0))

def isaretle(im, asama):
    """fotoğrafa hikâye aşamasına göre kırmızı kalem / yırtık uygular"""
    im = im.convert("RGBA"); mx, my = MARCUS
    if asama >= 1 and asama < 2:   # daire + soru işareti
        k = katman(); d = ImageDraw.Draw(k)
        for tur in range(2):
            pts = []; a0 = rng.uniform(0, 6.28)
            for i in range(80):
                a = a0 + i / 79 * 2 * math.pi * 1.08; rr = 118 + 8 * math.sin(a * 3 + tur) + tur * 6
                pts.append((mx + rr * math.cos(a) * 0.86, my + 10 + rr * math.sin(a)))
            kalem_cizgi(d, pts, 7)
        qx, qy = mx + 125, my - 120
        kalem_cizgi(d, [(qx - 18, qy - 10), (qx - 10, qy - 30), (qx + 10, qy - 34), (qx + 20, qy - 18), (qx + 10, qy - 2), (qx, qy + 10), (qx, qy + 26)], 7)
        d.ellipse([qx - 5, qy + 38, qx + 5, qy + 48], fill=KALEM + (225,))
        im.alpha_composite(k.filter(ImageFilter.GaussianBlur(0.8)))
    if asama >= 2:   # karalama
        k = katman(); d = ImageDraw.Draw(k)
        for s in range(46):
            y = my - 95 + s * 4.6 + rng.uniform(-3, 3); w = 95 * math.sqrt(max(0.05, 1 - ((y - my - 5) / 115) ** 2))
            kalem_cizgi(d, [(mx - w * 0.85 + rng.uniform(-8, 8), y), (mx + w * 0.85 + rng.uniform(-8, 8), y + rng.uniform(-14, 14))], 8)
        for s in range(14):
            a = rng.uniform(0, 3.14); L = rng.uniform(60, 120)
            kalem_cizgi(d, [(mx - L * math.cos(a), my - L * math.sin(a) * 0.8), (mx + L * math.cos(a), my + L * math.sin(a) * 0.8)], 6)
        im.alpha_composite(k.filter(ImageFilter.GaussianBlur(0.7)))
    if asama == 2:   # üst kenardan yüze doğru yırtık
        pts = [(mx + 30, 48)]; x, y = mx + 30, 48
        while y < my - 70: y += rng.uniform(8, 16); x += rng.uniform(-9, 9); pts.append((x, y))
        k = katman(); d = ImageDraw.Draw(k)
        d.line([(p[0] + 5, p[1] + 2) for p in pts], fill=(10, 8, 6, 230), width=7)
        d.line(pts, fill=(222, 210, 188, 240), width=4)
        d.line([(p[0] - 3, p[1]) for p in pts], fill=(150, 135, 110, 200), width=2)
        im.alpha_composite(k.filter(ImageFilter.GaussianBlur(0.6)))
    if asama >= 3:   # ikiye bölünmüş: sağ yarı kayar ve döner, aradan duvar görünür
        pts = []; x = YIRTIK_X; y = 30
        while y < H: pts.append((x, y)); y += rng.uniform(10, 22); x = YIRTIK_X + rng.uniform(-14, 14) + 10 * math.sin(y * 0.01)
        sag_maske = Image.new("L", (W, H), 0); ImageDraw.Draw(sag_maske).polygon(pts + [(W, H), (W, 0), (pts[0][0], 0)], fill=255)
        sag = Image.new("RGBA", (W, H)); sag.paste(im, mask=sag_maske)
        sag = sag.rotate(-1.6, center=(YIRTIK_X, 60), resample=Image.BICUBIC, translate=(34, 10))
        # boşluğu duvarla doldur: sol kenardaki duvar dokusu
        duvar = im.crop((0, 0, 240, H)).resize((240, H)).filter(ImageFilter.GaussianBlur(1.5))
        bos = im.copy()
        for xx in range(int(YIRTIK_X) - 60, int(YIRTIK_X) + 120, 220): bos.paste(duvar, (xx, 0))
        sol_maske = ImageChops.invert(sag_maske)
        yeni = bos.copy(); yeni.paste(im, mask=sol_maske)
        # kağıt kenarı: sol yarının yırtık kenarı açık renk lif + gölge
        k = katman(); d = ImageDraw.Draw(k); d.line(pts, fill=(222, 210, 188, 235), width=4)
        yeni.alpha_composite(k.filter(ImageFilter.GaussianBlur(0.6)))
        golge = Image.new("RGBA", (W, H), (0, 0, 0, 0)); ga = sag.getchannel("A").filter(ImageFilter.GaussianBlur(9)); golge.putalpha(ga.point(lambda v: int(v * 0.7)))
        yeni.alpha_composite(golge, (8, 10)); yeni.alpha_composite(sag)
        k = katman(); d = ImageDraw.Draw(k)
        ac = math.radians(1.6); c0 = (YIRTIK_X, 60)
        def don(p):
            x, y = p[0] - c0[0], p[1] - c0[1]; return (c0[0] + x * math.cos(ac) - y * math.sin(ac) + 34, c0[1] + x * math.sin(ac) + y * math.cos(ac) + 10)
        d.line([don(p) for p in pts], fill=(222, 210, 188, 235), width=4)
        yeni.alpha_composite(k.filter(ImageFilter.GaussianBlur(0.6)))
        im = yeni
    return im

def kan(im, t=1.0, olc=2):
    """fotoğrafın üst kenarından Marcus'un yüzüne akan ıslak, koyu kan"""
    mx = MARCUS[0]; c = KAN_OLC; y0 = FOTO_UST
    dam = [(mx - 70 * c, y0, 300 * c, 7 * c, 0.0), (mx - 30 * c, y0 + 3, 130 * c, 5 * c, 0.2)]   # az kan: iki ince damla
    w, h = W * olc, H * olc; a = np.zeros((h, w), np.float32); yy, xx = np.mgrid[0:h, 0:w]
    for (x, y0, L, k, gec) in dam:
        tt = np.clip((t - gec) / (1 - gec + 1e-6), 0, 1); tt = 1 - (1 - tt) ** 2; boy = L * tt * olc
        if boy < 2: continue
        x *= olc; y0 *= olc; k *= olc
        for s in list(np.linspace(0, boy, int(boy / 2) + 2)) + [boy]:
            uc = s >= boy; r = k * (1.35 if uc else (0.55 + 0.45 * math.exp(-s / (boy * 0.5 + 1))) * (1 + 0.12 * math.sin(s * 0.05 + x)))
            cx = x + 3 * olc * math.sin(s * 0.012 + x * 0.1); cy = y0 + s
            yi0, yi1, xi0, xi1 = int(cy - r), int(cy + r) + 1, int(cx - r), int(cx + r) + 1
            sub = (xx[yi0:yi1, xi0:xi1] - cx) ** 2 + ((yy[yi0:yi1, xi0:xi1] - cy) * (0.85 if uc else 1)) ** 2 <= r * r
            a[yi0:yi1, xi0:xi1] = np.maximum(a[yi0:yi1, xi0:xi1], sub)
    am = Image.fromarray((a * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2 * olc)); a = np.asarray(am).astype(np.float32) / 255
    gx = np.roll(a, 2 * olc, 1) - a; gy = np.roll(a, 2 * olc, 0) - a; parlak = np.clip(-(gx * 0.6 + gy * 0.8), 0, 1) * 1.6
    ic = np.asarray(am.filter(ImageFilter.GaussianBlur(4 * olc))).astype(np.float32) / 255
    rgb = np.stack([0.10 + 0.17 * ic + parlak * 0.45, 0.006 + 0.006 * ic + parlak * 0.22, 0.008 + 0.008 * ic + parlak * 0.2], -1)
    k = Image.fromarray(np.dstack([np.clip(rgb, 0, 1) * 255, a * 235]).astype(np.uint8), "RGBA").resize((W, H), Image.LANCZOS)
    im.alpha_composite(k); return im

def karart(im, guc=1.0):
    yy, xx = np.mgrid[0:H, 0:W]
    vin = np.clip(1 - (((xx - W * 0.62) / (W * 0.75)) ** 2 + ((yy - H * 0.5) / (H * 0.8)) ** 2) * 0.55, 0.25, 1)
    sol = np.clip((xx / W - 0.04) / 0.36, 0.3, 1) ** guc
    arr = np.asarray(im).astype(np.float32); arr[..., :3] *= (vin * sol)[..., None]
    return Image.fromarray(arr.clip(0, 255).astype(np.uint8), "RGBA")

def logo(im, LX, LY, lw=470, cizgi=True, renk=(236, 232, 226)):
    if os.environ.get("LOGO"):   # kanlı düz logo (kanli_logo.py çıktısı); kırmızı çizgi yok
        kl = Image.open(os.environ["LOGO"]); lh0 = int(lw * 640 / 4096); kh = int(lw * kl.height / kl.width)
        im.alpha_composite(kl.resize((lw, kh), Image.LANCZOS), (LX, LY)); return lw, lh0
    lg = Image.open(KOK + "Assets/Vanta/Logo/harf_renk.png"); lh = int(lw * lg.height / lg.width)
    a = lg.getchannel("A").resize((lw, lh), Image.LANCZOS); l = Image.new("RGBA", (lw, lh), renk + (0,)); l.putalpha(a); im.alpha_composite(l, (LX, LY))
    d = ImageDraw.Draw(im); cx = LX + lw // 2
    if cizgi:
        d.line([(cx, LY - 14), (cx, LY + lh + 22)], fill=KIRMIZI + (255,), width=3)
        d.ellipse([cx - 4, LY + lh + 20, cx + 4, LY + lh + 31], fill=(120, 8, 20, 255))
    return lw, lh

MADDE = ["DEVAM ET", "YENİ OYUN", "BÖLÜM SEÇ", "AYARLAR", "EMEĞİ GEÇENLER", "ÇIKIŞ"]
def ar(s, n=1): return (" " * n).join(list(s)).replace(" " * n + " " + " " * n, "   " * n)

def stil_A(im):   # sade
    im = karart(im); lw, lh = logo(im, 110, 140); d = ImageDraw.Draw(im)
    t = "VANGUARD  ARMED  TACTICAL  RESPONSE  AGENCY"; f = F("ince", 14); d.text((110 + lw / 2 - d.textlength(t, font=f) / 2, 140 + lh + 50), t, font=f, fill=(150, 146, 140, 255))
    y = 480
    for i, m in enumerate(MADDE):
        s = i == 0
        if s: d.rectangle([(124, y + 3), (127, y + 29)], fill=KIRMIZI + (255,))
        d.text((140 + (14 if s else 0), y), ar(m), font=F("orta" if s else "ince", 25), fill=(240, 236, 230, 255) if s else (150, 146, 140, 255)); y += 56
    d.text((140, 960), "BÖLÜM 1  ·  CHAIN OF CUSTODY  ·  %42", font=F("normal", 16), fill=(120, 116, 110, 255))
    d.text((140, 990), "ENTER  SEÇ        ESC  GERİ", font=F("normal", 16), fill=(90, 87, 82, 255)); return im

def damga(im, x, y, metin, aci=-8, boy=30, renk=(170, 20, 28)):
    f = F("monok", boy); tw = int(ImageDraw.Draw(im).textlength(metin, font=f)) + 28; k = Image.new("RGBA", (tw, boy + 26), (0, 0, 0, 0)); d = ImageDraw.Draw(k)
    d.rectangle([2, 2, tw - 3, boy + 23], outline=renk + (200,), width=3); d.text((14, 9), metin, font=f, fill=renk + (210,))
    gr = Image.fromarray((np.random.default_rng(5).random((k.height, k.width)) > 0.25).astype(np.uint8) * 255)   # mürekkep boşlukları
    k.putalpha(ImageChops.multiply(k.getchannel("A"), gr)); im.alpha_composite(k.rotate(aci, expand=True, resample=Image.BICUBIC), (x, y))

def stil_B(im):   # personel dosyası: daktilo, numaralı maddeler, damga
    im = karart(im, 1.4); d = ImageDraw.Draw(im)
    d.text((110, 92), "VANTA // ECHO TEAM  —  PERSONEL DOSYASI  No. 0417", font=F("mono", 16), fill=(140, 134, 124, 255))
    d.line([(110, 118), (560, 118)], fill=(90, 86, 80, 255), width=1)
    lw, lh = logo(im, 110, 150, 430, cizgi=True); damga(im, 420, 250, "GİZLİ", -9, 26)
    y = 470
    for i, m in enumerate(MADDE):
        s = i == 0; f = F("monok" if s else "mono", 26)
        if s:
            tw = d.textlength(f"0{i+1}  {m}", font=f); d.rectangle([(104, y - 6), (128 + tw, y + 30)], fill=(150, 14, 30, 235))
        d.text((116, y), f"0{i+1}  {m}", font=f, fill=(245, 240, 232, 255) if s else (150, 144, 134, 255)); y += 56
    d.text((116, 950), "SON KAYIT: BÖLÜM 1 — CHAIN OF CUSTODY — %42", font=F("mono", 16), fill=(120, 114, 104, 255))
    d.text((116, 980), "[ENTER] SEÇ    [ESC] GERİ", font=F("mono", 16), fill=(95, 90, 82, 255)); return im

def stil_C(im):   # sansür: kararan satırlar, seçili satır kırmızı kalemle çizilir
    im = karart(im); lw, lh = logo(im, 110, 140, 470, cizgi=False); d = ImageDraw.Draw(im)
    d.rectangle([(110, 140 + lh + 40), (300, 140 + lh + 56)], fill=(8, 8, 8, 255)); d.text((310, 140 + lh + 38), "SINIFLANDIRILMIŞ", font=F("normal", 15), fill=(130, 126, 120, 255))
    y = 480
    for i, m in enumerate(MADDE):
        s = i == 0; f = F("orta" if s else "ince", 26); tx = ar(m); tw = d.textlength(tx, font=f)
        d.text((130, y), tx, font=f, fill=(242, 238, 232, 255) if s else (140, 136, 130, 255))
        if s:   # el çizimi kırmızı alt çizgi + ok
            k = katman(); dk = ImageDraw.Draw(k); pts = [(124 + j * (tw + 20) / 20, y + 36 + 3 * math.sin(j * 0.9)) for j in range(21)]
            kalem_cizgi(dk, pts, 5, KIRMIZI); kalem_cizgi(dk, [(96, y + 6), (114, y + 16), (96, y + 26)], 4, KIRMIZI)
            im.alpha_composite(k.filter(ImageFilter.GaussianBlur(0.6))); d = ImageDraw.Draw(im)
        y += 58
    for j, w_ in enumerate((260, 180, 220)): d.rectangle([(130, 900 + j * 22), (130 + w_, 914 + j * 22)], fill=(6, 6, 6, 255))
    d.text((130, 980), "BÖLÜM 1  ·  CHAIN OF CUSTODY  ·  %42", font=F("normal", 16), fill=(120, 116, 110, 255)); return im

def stil_D(im):   # dedektif panosu: madde iğneleri, seçiliden fotoğraftaki Marcus'a kırmızı ip
    im = karart(im); lw, lh = logo(im, 110, 140); d = ImageDraw.Draw(im)
    t = "VANGUARD  ARMED  TACTICAL  RESPONSE  AGENCY"; f = F("ince", 14); d.text((110 + lw / 2 - d.textlength(t, font=f) / 2, 140 + lh + 50), t, font=f, fill=(150, 146, 140, 255))
    y = 480; ip_bas = None
    for i, m in enumerate(MADDE):
        s = i == 0; px, py = 128, y + 15
        d.ellipse([px - 6, py - 6, px + 6, py + 6], fill=(KIRMIZI if s else (70, 68, 64)) + (255,)); d.ellipse([px - 2, py - 4, px + 1, py - 1], fill=(255, 255, 255, 120))
        tx = ar(m); f = F("orta" if s else "ince", 25); d.text((150, y), tx, font=f, fill=(240, 236, 230, 255) if s else (150, 146, 140, 255))
        if s: ip_bas = (150 + d.textlength(tx, font=f) + 16, py)
        y += 56
    # ip: sarkık eğri, seçili maddeden Marcus'un yanındaki iğneye
    hx, hy = P(790, 548) if ODA else (MARCUS[0] - 150, MARCUS[1] + 140); k = katman(); dk = ImageDraw.Draw(k)
    pts = [(ip_bas[0] + (hx - ip_bas[0]) * u, ip_bas[1] + (hy - ip_bas[1]) * u + 60 * math.sin(math.pi * u)) for u in np.linspace(0, 1, 40)]
    dk.line([(p[0] + 2, p[1] + 4) for p in pts], fill=(0, 0, 0, 120), width=3); dk.line(pts, fill=(170, 18, 30, 240), width=3)
    dk.ellipse([hx - 8, hy - 8, hx + 8, hy + 8], fill=(190, 20, 34, 255)); im.alpha_composite(k.filter(ImageFilter.GaussianBlur(0.5))); d = ImageDraw.Draw(im)
    d.text((140, 960), "BÖLÜM 1  ·  CHAIN OF CUSTODY  ·  %42", font=F("normal", 16), fill=(120, 116, 110, 255))
    d.text((140, 990), "ENTER  SEÇ        ESC  GERİ", font=F("normal", 16), fill=(90, 87, 82, 255)); return im

def stil_E(im):   # sinematik: ortalı serif başlıklar, ince kırmızı çizgiler
    im = karart(im); d = ImageDraw.Draw(im); cx = 330
    lg = Image.open(KOK + "Assets/Vanta/Logo/harf_renk.png"); lw = 440; lh = int(lw * lg.height / lg.width)
    lw_, lh_ = logo(im, cx - lw // 2, 150, lw, cizgi=False); d = ImageDraw.Draw(im)
    d.line([(cx - 160, 150 + lh + 34), (cx - 14, 150 + lh + 34)], fill=KIRMIZI + (255,), width=2); d.line([(cx + 14, 150 + lh + 34), (cx + 160, 150 + lh + 34)], fill=KIRMIZI + (255,), width=2)
    d.ellipse([cx - 4, 150 + lh + 30, cx + 4, 150 + lh + 38], fill=KIRMIZI + (255,))
    y = 470
    for i, m in enumerate(MADDE):
        s_ = i == 0; f = F("cinzel", 30 if s_ else 26); tw = d.textlength(m, font=f)
        d.text((cx - tw / 2, y), m, font=f, fill=(240, 234, 224, 255) if s_ else (140, 134, 126, 255))
        if s_: d.line([(cx - tw / 2 - 30, y + 20), (cx - tw / 2 - 12, y + 20)], fill=KIRMIZI + (255,), width=2); d.line([(cx + tw / 2 + 12, y + 20), (cx + tw / 2 + 30, y + 20)], fill=KIRMIZI + (255,), width=2)
        y += 60
    t = "BÖLÜM 1  ·  CHAIN OF CUSTODY  ·  %42"; f = F("normal", 15); d.text((cx - d.textlength(t, font=f) / 2, 980), t, font=f, fill=(115, 110, 104, 255)); return im

def stil_F(im):   # kâğıt etiketler: her madde panodan koparılmış daktilo etiketi, seçili olan kırmızı iğneli ve öne çıkmış
    im = karart(im); lw, lh = logo(im, 110, 140); d = ImageDraw.Draw(im); y = 450
    for i, m in enumerate(MADDE):
        s_ = i == 0; f = F("monok" if s_ else "mono", 24); tw = int(d.textlength(m, font=f)) + 44; eh = 46
        k = Image.new("RGBA", (tw + 12, eh + 12), (0, 0, 0, 0)); dk = ImageDraw.Draw(k)
        ren = (226, 214, 190) if s_ else (150, 142, 126); dk.rectangle([6, 6, tw + 6, eh + 6], fill=ren + (255 if s_ else 150,))
        kenar = np.random.default_rng(i).integers(0, 4, tw)                     # yırtık alt kenar
        for xx_, h_ in enumerate(kenar): dk.line([(xx_ + 6, eh + 6 - h_), (xx_ + 6, eh + 6)], fill=(0, 0, 0, 0))
        dk.text((28, 15), m, font=f, fill=(30, 26, 22, 255) if s_ else (40, 36, 30, 200))
        k = k.rotate([-1.2, 0.8, -0.5, 1.0, -0.9, 0.6][i] + (-1.5 if s_ else 0), expand=True, resample=Image.BICUBIC)
        gl = Image.new("RGBA", k.size, (0, 0, 0, 0)); gl.putalpha(k.getchannel("A").filter(ImageFilter.GaussianBlur(5)).point(lambda v: int(v * 0.6)))
        x0 = 120 + (18 if s_ else 0); im.alpha_composite(gl, (x0 + 5, y + 7)); im.alpha_composite(k, (x0, y)); d = ImageDraw.Draw(im)
        if s_: d.ellipse([x0 + 10, y + 8, x0 + 24, y + 22], fill=KIRMIZI + (255,)); d.ellipse([x0 + 13, y + 10, x0 + 17, y + 14], fill=(255, 200, 200, 160))
        y += 64
    d.text((130, 980), "BÖLÜM 1  ·  CHAIN OF CUSTODY  ·  %42", font=F("mono", 16), fill=(120, 114, 104, 255)); return im

def gren(im): g = np.random.default_rng(3).normal(0, 7, (H, W, 1)); return Image.fromarray((np.asarray(im.convert("RGB")).astype(np.float32) + g).clip(0, 255).astype(np.uint8))

def izgara(imler, etiketler, yol):
    sut = 2 if len(imler) <= 4 else 3; sat = (len(imler) + sut - 1) // sut; w2, h2 = W // sut, H // sut
    m = Image.new("RGB", (w2 * sut, (h2 + 40) * sat), (10, 10, 10)); d = ImageDraw.Draw(m)
    for i, (im, e) in enumerate(zip(imler, etiketler)):
        x, y = (i % sut) * w2, (i // sut) * (h2 + 40); m.paste(im.resize((w2, h2), Image.LANCZOS), (x, y + 40)); d.text((x + 14, y + 8), e, font=F("orta", 24), fill=(235, 230, 222))
    m.save(yol, quality=90)

arka = arka_yukle()
temel = kan(isaretle(arka, 0))
stiller = [("A · SADE", stil_A), ("B · PERSONEL DOSYASI", stil_B), ("C · SANSÜR", stil_C), ("D · DEDEKTİF PANOSU", stil_D), ("E · SİNEMATİK", stil_E), ("F · KÂĞIT ETİKETLER", stil_F)]
imler = []
for ad, fn in stiller:
    im = gren(fn(temel.copy())); im.save(f"{OUT}/stil_{ad[0]}.jpg", quality=92); imler.append(im)
izgara(imler, [a for a, _ in stiller], f"{OUT}/stiller.jpg")
if ODA: print("tamam", OUT); sys.exit(0)
ASAMA = ["0 · BAŞLANGIÇ", "1 · BÖLÜM 2 SONRASI (şüphe)", "2 · BÖLÜM 3 SONRASI (ihanet)", "3 · FİNAL (ekip dağıldı)"]
imler = []
for a in range(4):
    im = gren(stil_A(kan(isaretle(arka, a)))); im.save(f"{OUT}/asama_{a}.jpg", quality=92); imler.append(im)
izgara(imler, ASAMA, f"{OUT}/asamalar.jpg")
print("tamam", OUT)
