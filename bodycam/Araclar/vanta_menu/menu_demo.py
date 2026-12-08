"""VANTA açılış demosu (video): masaüstünde simgeye çift tıkla → oyun açılır → Terion intro → kanlı logo + "tuşa bas" →
oda menüsü (E stili, yazılar animasyonla gelir) → Bölüm Seç → Ayarlar → Emeği Geçenler → ana menü.
python3 menu_demo.py <cikti.mp4> [hizli=0]
YENI=1: simge → oyun açılır → Terion intro → uyarı 1 · uyarı 2 · kulaklık → ilk açılış sihirbazı (dil, parlaklık, altyazı, zorluk) →
        logo → ana menü → YENİ OYUN → içerik uyarısı → açılış sinematiği "SORGU" → Prolog yükleme ekranı (B) → biter."""
import sys, os, math, subprocess, tempfile, wave, glob
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from scipy import ndimage as nd
from scipy.signal import butter, lfilter, fftconvolve
KOK = "/home/user/Hasan/bodycam/"; CIK = sys.argv[1]; HIZLI = len(sys.argv) > 2 and sys.argv[2] == "1"
SC = os.path.dirname(os.path.abspath(CIK))
W, H = (960, 540) if HIZLI else (1920, 1080); K = W / 1920; FPS = 24
INTRO = KOK + "Assets/StreamingAssets/Sinematik/terion_intro.mp4"
YENI = os.environ.get("YENI") == "1"; ACILIS = KOK + "Assets/StreamingAssets/Sinematik/acilis_sorgu.mp4"
SON = CIK; CIK = (os.path.splitext(CIK)[0] + "_menu.mp4") if YENI else CIK
KIRMIZI = (200, 16, 46); BEYAZ = (240, 234, 224); SOLUK = (140, 134, 126)
FT = {"cinzel": "/root/.fonts/Cinzel.ttf", "ince": "/usr/share/fonts/opentype/inter/Inter-Light.otf", "normal": "/usr/share/fonts/opentype/inter/Inter-Regular.otf",
      "orta": "/usr/share/fonts/opentype/inter/Inter-Medium.otf", "mono": "/usr/share/fonts/truetype/freefont/FreeMono.ttf"}
_fc = {}
def F(ad, b):
    k = (ad, int(b * K))
    if k not in _fc: _fc[k] = ImageFont.truetype(FT[ad], max(6, int(b * K)))
    return _fc[k]
def kol(x): return x * K
def ease(t): t = min(1, max(0, t)); return t * t * (3 - 2 * t)
rng = np.random.default_rng(3)

# ------------------------------------------------------------------ varlıklar
S0 = 1920 / 1672
ODA = Image.open(KOK + "Assets/Vanta/Menu/arka_oda.webp").convert("RGB").resize((W, H), Image.LANCZOS)
ODA_F = np.asarray(ODA).astype(np.float32)
def P(x, y): return (x * S0 * K, y * S0 * K)
LOGO_T = sorted(glob.glob(os.path.join(SC, "demo", "logo_*.png")))     # kanli_logo.py çıktıları t=0..1
LOGOLAR = [Image.open(p) for p in LOGO_T]
def logo_al(t, gen):
    lg = LOGOLAR[min(len(LOGOLAR) - 1, int(t * (len(LOGOLAR) - 1) + 0.5))]; h = int(gen * lg.height / lg.width)
    return lg.resize((int(gen), h), Image.LANCZOS)
yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
lx, ly = P(1400, 555); LAMBA = np.exp(-(((xx - lx) / kol(560)) ** 2 + ((yy - ly) / kol(480)) ** 2))
PEN = (xx > P(1497, 0)[0]) & (yy < P(0, 605)[1])
SOL = np.clip((xx / W - 0.03) / 0.38, 0.22, 1)[..., None]
GREN = [np.random.default_rng(i).normal(0, 6, (H, W, 1)).astype(np.float32) for i in range(6)]
# yağmur damlaları (pencere camı)
YAG = [{"x": rng.uniform(P(1500, 0)[0], W), "y": rng.uniform(0, P(0, 600)[1]), "v": rng.uniform(1.5, 6) * K, "L": rng.uniform(6, 26) * K} for _ in range(70)]
TOZ = [{"x": rng.uniform(P(1050, 0)[0], P(1600, 0)[0]), "y": rng.uniform(P(0, 380)[1], P(0, 760)[1]), "vx": rng.normal(0, 0.25), "vy": rng.normal(-0.1, 0.2)} for _ in range(70)]
BUHAR = [{"f": rng.uniform(0, 1), "dx": rng.normal(0, 1)} for _ in range(18)]
cx_, cy_ = P(1312, 716)

def kan_damla_katmani(t):
    """fotoğrafın üst kenarından Marcus'a iki ince, ıslak damla"""
    mx, my = P(985, 300); y0 = P(0, 207)[1]
    m = np.zeros((H, W), bool)
    for (dx, L, r, gec) in ((-38, 165, 3.6, 0.0), (-16, 75, 2.8, 0.25)):
        tt = ease((t - gec) / (1 - gec)); x = mx + kol(dx); y1 = y0 + kol(L) * tt; rr = kol(r)
        if tt <= 0: continue
        m |= (np.abs(xx - x) <= rr * (1 - 0.3 * (yy - y0) / max(1, kol(L)))) & (yy >= y0) & (yy <= y1)
        m |= (xx - x) ** 2 + ((yy - y1) / 1.2) ** 2 <= (rr * 1.5) ** 2
    if not m.any(): return None
    d = nd.distance_transform_edt(m).astype(np.float32); hm = kol(3.5); h = np.sqrt(np.clip(d / hm, 0, 1)) * hm; h = nd.gaussian_filter(h, 0.8)
    gy, gx = np.gradient(h); n = np.dstack([-gx, -gy, np.ones_like(h)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
    Lv = np.array([-0.4, -0.6, 0.7]); Lv /= np.linalg.norm(Lv); Hh = (Lv + [0, 0, 1]) / np.linalg.norm(Lv + [0, 0, 1])
    sp = np.clip((n * Hh).sum(2), 0, 1) ** 70; kal = np.clip(h / hm, 0, 1)[..., None]
    rgb = (np.array([0.28, 0.012, 0.016]) * (1 - kal) + np.array([0.07, 0.003, 0.005]) * kal) + sp[..., None] * 0.9
    a = nd.gaussian_filter(m.astype(np.float32), 0.7)
    return np.dstack([np.clip(rgb, 0, 1) * 255, a * 230]).astype(np.float32)
KAN_ADIM = [kan_damla_katmani(i / 10) for i in range(11)]

def oda_kare(t, zum=0.0, bulanik=0, karart=1.0, kan_t=1.0):
    """t saniye: titreyen lamba, yağmur, buhar, toz, fotoğrafta kan; yavaş yaklaşma"""
    f = 1.0 + 0.025 * math.sin(t * 7.3) + 0.015 * math.sin(t * 13.1)
    for dip in (2.3, 6.8, 7.0, 11.6):                      # ara sıra kısa titreme
        if abs(t - dip) < 0.06: f *= 0.72
    liman = 1 + 0.06 * np.sin(t * 3 + xx * 0.05) * PEN
    a = ODA_F * (1 + (f - 1) * LAMBA)[..., None] * liman[..., None]
    im = Image.fromarray(a.clip(0, 255).astype(np.uint8)).convert("RGBA")
    k = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(k)
    for r in YAG:                                           # camdan süzülen damlalar
        y = (r["y"] + r["v"] * t * FPS) % P(0, 610)[1]
        d.line([(r["x"], y - r["L"]), (r["x"] + kol(0.5), y)], fill=(255, 220, 190, 50), width=max(1, int(kol(1.6))))
        d.ellipse([r["x"] - kol(1.8), y - kol(1.8), r["x"] + kol(1.8), y + kol(1.8)], fill=(255, 225, 200, 70))
    for p in TOZ:                                           # lamba ışığında toz
        x = p["x"] + (p["vx"] * t * 24 + 14 * math.sin(t * 0.7 + p["y"])) * K; y = p["y"] + (p["vy"] * t * 24 + 9 * math.sin(t * 0.5 + p["x"])) * K
        xi, yi = int(x) % W, int(y) % H; lam = float(LAMBA[yi, xi]); s = kol(1.6)
        d.ellipse([x - s, y - s, x + s, y + s], fill=(255, 220, 170, int(160 * lam)))
    for b in BUHAR:                                         # kahve buharı
        u = (b["f"] + t * 0.22) % 1.0; x = cx_ + kol(10) * b["dx"] + kol(14) * math.sin(u * 6 + b["dx"] * 3); y = cy_ - kol(110) * u; r = kol(6 + 16 * u)
        d.ellipse([x - r, y - r, x + r, y + r], fill=(235, 225, 210, int(26 * math.sin(math.pi * u))))
    im.alpha_composite(k.filter(ImageFilter.GaussianBlur(kol(1.2))))
    km = KAN_ADIM[min(10, int(kan_t * 10))]
    if km is not None: im.alpha_composite(Image.fromarray(km.astype(np.uint8), "RGBA"))
    if zum > 0:
        s = 1 + zum; cw, ch = W / s, H / s; ox, oy = P(1100, 400); x0 = ox - cw * ox / W; y0 = oy - ch * oy / H
        im = im.resize((W, H), Image.BICUBIC, box=(x0, y0, x0 + cw, y0 + ch))
    if bulanik > 0: im = im.filter(ImageFilter.GaussianBlur(bulanik))
    a = np.asarray(im.convert("RGB")).astype(np.float32) * SOL * karart
    return Image.fromarray(a.clip(0, 255).astype(np.uint8)).convert("RGBA")

def bitir(im, gi):
    return np.asarray(im.convert("RGB"))

# ------------------------------------------------------------------ menü çizimleri (E stili)
MADDE = ["DEVAM ET", "YENİ OYUN", "BÖLÜM SEÇ", "AYARLAR", "EMEĞİ GEÇENLER", "ÇIKIŞ"]
MCX = 330
def yazi_gir(d, xy, s, font, renk, t, kay=18):
    """harf harf değil, satır olarak: soldan kayarak ve belirerek gelir"""
    e = ease(t); x, y = xy
    if e <= 0: return
    d.text((x - kol(kay) * (1 - e), y), s, font=font, fill=renk[:3] + (int(255 * e),))
def logo_ciz(im, cx, y, gen, t_kan, gorun=1.0):
    lg = logo_al(t_kan, kol(gen))
    if gorun < 1:
        # soldan sağa açılan maske (perde) ile belirir
        m = Image.new("L", lg.size, 0); ImageDraw.Draw(m).rectangle([0, 0, int(lg.width * ease(gorun)), lg.height], fill=255)
        m = m.filter(ImageFilter.GaussianBlur(kol(18))); a = Image.fromarray((np.asarray(lg.getchannel("A")).astype(np.float32) * np.asarray(m) / 255).astype(np.uint8)); lg.putalpha(a)
    im.alpha_composite(lg, (int(kol(cx) - lg.width / 2), int(kol(y))))
    return lg.height
def ana_menu(im, tg, secili, t_kan=1.0, logo=True):
    """tg: menüye girişten beri geçen sn (giriş animasyonu)"""
    d = ImageDraw.Draw(im)
    if logo:
        lh = logo_ciz(im, MCX, 140, 440, t_kan, gorun=tg / 1.0)
    e = ease((tg - 0.6) / 0.5); cy = kol(140) + kol(440) * 581 / 2400 * 0.62 + kol(34)
    w_ = kol(150) * e
    d.line([(kol(MCX) - kol(14) - w_, cy), (kol(MCX) - kol(14), cy)], fill=KIRMIZI + (int(255 * e),), width=max(1, int(kol(2))))
    d.line([(kol(MCX) + kol(14), cy), (kol(MCX) + kol(14) + w_, cy)], fill=KIRMIZI + (int(255 * e),), width=max(1, int(kol(2))))
    if e > 0: d.ellipse([kol(MCX) - kol(4), cy - kol(4), kol(MCX) + kol(4), cy + kol(4)], fill=KIRMIZI + (int(255 * e),))
    y = 470
    for i, m in enumerate(MADDE):
        s_ = i == secili; f = F("cinzel", 30 if s_ else 26); tw = d.textlength(m, font=f); tt = (tg - 0.9 - i * 0.12) / 0.45
        yazi_gir(d, (kol(MCX) - tw / 2, kol(y)), m, f, BEYAZ if s_ else SOLUK, tt, kay=0)
        if s_ and tt > 0.5:
            e2 = ease((tt - 0.5) * 2)
            d.line([(kol(MCX) - tw / 2 - kol(12) - kol(18) * e2, kol(y + 20)), (kol(MCX) - tw / 2 - kol(12), kol(y + 20))], fill=KIRMIZI + (255,), width=max(1, int(kol(2))))
            d.line([(kol(MCX) + tw / 2 + kol(12), kol(y + 20)), (kol(MCX) + tw / 2 + kol(12) + kol(18) * e2, kol(y + 20))], fill=KIRMIZI + (255,), width=max(1, int(kol(2))))
        y += 60
    if YENI: return   # kayıt kartı / son kayıt satırı yok (kullanıcı kararı)
    t2 = "BÖLÜM 1  ·  CHAIN OF CUSTODY  ·  %42"; f = F("normal", 15); yazi_gir(d, (kol(MCX) - d.textlength(t2, font=f) / 2, kol(980)), t2, f, (115, 110, 104), (tg - 1.8) / 0.5, kay=0)

def panel(im, e, x0=600, x1=1840):
    """iç sayfa arka paneli: koyu, yarı saydam, solda ince kırmızı çizgi"""
    k = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(k)
    d.rectangle([kol(x0), kol(90), kol(x1), kol(990)], fill=(6, 5, 5, int(205 * e)))
    d.line([(kol(x0), kol(90)), (kol(x0), kol(90) + kol(900) * e)], fill=KIRMIZI + (int(255 * e),), width=max(1, int(kol(2))))
    im.alpha_composite(k)
def baslik(d, s, alt, tg, x=660):
    yazi_gir(d, (kol(x), kol(120)), s, F("cinzel", 44), BEYAZ, tg / 0.4)
    yazi_gir(d, (kol(x), kol(182)), alt, F("ince", 17), SOLUK, (tg - 0.15) / 0.4)
    e = ease((tg - 0.2) / 0.5); d.line([(kol(x), kol(218)), (kol(x) + kol(1120) * e, kol(218))], fill=(70, 64, 60, 255), width=1)

BOLUM = [("PROLOG", "STOPPED CLOCK", "Duran Saat", "Sınır köyü · şafak, kum fırtınası", (201, 161, 91), True),
         ("I", "CHAIN OF CUSTODY", "Delil Zinciri", "Sedir Sokak · gece 03:40", (224, 102, 43), True),
         ("II", "DEAD WEIGHT", "Ölü Ağırlık", "Konteyner limanı · gece, sis", (154, 74, 42), False),
         ("III", "BLOOD DEBT", "Kan Borcu", "Eski şehir · sağanak", (232, 176, 74), False),
         ("IV", "VANTABLACK", "Zifiri Siyah", "Pier 9 · gece → şafak", (200, 16, 46), False)]
def damga(im, x, y, metin, aci, boy, renk=(170, 20, 28), alfa=1.0):
    f = F("mono", boy); tw = int(ImageDraw.Draw(im).textlength(metin, font=f)) + int(kol(26)); hh = int(kol(boy) + kol(24))
    k = Image.new("RGBA", (tw, hh), (0, 0, 0, 0)); dd = ImageDraw.Draw(k)
    dd.rectangle([2, 2, tw - 3, hh - 3], outline=renk + (int(200 * alfa),), width=max(1, int(kol(3)))); dd.text((kol(13), kol(9)), metin, font=f, fill=renk + (int(210 * alfa),))
    im.alpha_composite(k.rotate(aci, expand=True, resample=Image.BICUBIC), (int(x), int(y)))
def bolum_sec(im, tg, secili):
    panel(im, ease(tg / 0.35)); d = ImageDraw.Draw(im); baslik(d, "BÖLÜM SEÇ", "Tamamlanan operasyonları yeniden oyna", tg)
    for i, (no, ad, tr, yer, renk, acik) in enumerate(BOLUM):
        tt = ease((tg - 0.3 - i * 0.1) / 0.45)
        if tt <= 0: continue
        x0 = 660 + i * 232; y0 = 270 + (1 - tt) * 40 - (14 if i == secili else 0); w_, h_ = 212, 560
        k = Image.new("RGBA", (W, H), (0, 0, 0, 0)); dk = ImageDraw.Draw(k)
        dk.rectangle([kol(x0), kol(y0), kol(x0 + w_), kol(y0 + h_)], fill=(20, 18, 17, int(235 * tt)), outline=(renk if i == secili else (60, 56, 52)) + (int(255 * tt),), width=max(1, int(kol(2 if i == secili else 1))))
        dk.rectangle([kol(x0), kol(y0), kol(x0 + w_), kol(y0 + 6)], fill=renk + (int(255 * tt * (1 if acik else 0.35)),))
        # kart görseli: oda resminden bölüm rengine boyanmış bulanık bir kesit (yer tutucu operasyon fotoğrafı)
        im.alpha_composite(k); d = ImageDraw.Draw(im)
        kes = ODA.crop((int(kol(700 + i * 150)), int(kol(200)), int(kol(700 + i * 150 + 300)), int(kol(560)))).resize((int(kol(w_ - 24)), int(kol(250))))
        g = np.asarray(kes.convert("L")).astype(np.float32)[..., None] / 255; ton = (g * np.array(renk) * 1.1 + (1 - g) * 8).clip(0, 255)
        if not acik: ton = ton * 0.35
        foto = Image.fromarray(ton.astype(np.uint8)).convert("RGBA").filter(ImageFilter.GaussianBlur(kol(1.2))); foto.putalpha(int(255 * tt))
        im.alpha_composite(foto, (int(kol(x0 + 12)), int(kol(y0 + 22)))); d = ImageDraw.Draw(im)
        al = int(255 * tt) if acik else int(120 * tt)
        d.text((kol(x0 + 16), kol(y0 + 290)), no, font=F("cinzel", 20), fill=renk + (al,))
        d.text((kol(x0 + 16), kol(y0 + 322)), ad, font=F("cinzel", 19 if len(ad) > 12 else 22), fill=BEYAZ + (al,))
        d.text((kol(x0 + 16), kol(y0 + 356)), tr, font=F("ince", 16), fill=SOLUK + (al,))
        d.text((kol(x0 + 16), kol(y0 + 500)), yer, font=F("normal", 12), fill=(110, 105, 98, al))
        if acik and i <= 1: d.text((kol(x0 + 16), kol(y0 + 410)), "EN İYİ NOT  " + ("A" if i == 0 else "B+"), font=F("orta", 13), fill=(170, 164, 154, al))
        if not acik: damga(im, kol(x0 + 40), kol(y0 + 120), "GİZLİ", -12, 26, alfa=tt); d = ImageDraw.Draw(im)
    yazi_gir(d, (kol(660), kol(930)), "ENTER  OYNA        ESC  GERİ", F("normal", 15), (110, 105, 98), (tg - 0.8) / 0.4, kay=0)

AYAR_SEKME = ["OYUN", "GÖRÜNTÜ", "SES", "KONTROLLER", "VÜCUT KAMERASI"]
AYAR = [("Zorluk", "GERÇEKÇİ", None), ("Görüş açısı", "72°", 0.55), ("Fare hassasiyeti", "1.25", 0.42), ("Nişan yardımı", "KAPALI", None),
        ("Altyazılar", "AÇIK", None), ("Dil", "TÜRKÇE", None), ("Kamera sallantısı", "%60", 0.6), ("Kan efektleri", "AÇIK", None)]
def ayarlar(im, tg, sekme, sat):
    panel(im, ease(tg / 0.35)); d = ImageDraw.Draw(im); baslik(d, "AYARLAR", "Değişiklikler hemen uygulanır", tg)
    x = 660
    for i, s in enumerate(AYAR_SEKME):
        f = F("orta" if i == sekme else "ince", 17); tw = d.textlength(s, font=f); tt = (tg - 0.25 - i * 0.06) / 0.35
        yazi_gir(d, (kol(x), kol(250)), s, f, BEYAZ if i == sekme else SOLUK, tt, kay=0)
        if i == sekme and tt > 0: d.line([(kol(x), kol(280)), (kol(x) + tw, kol(280))], fill=KIRMIZI + (int(255 * ease(tt)),), width=max(1, int(kol(2))))
        x += tw + kol(44) / K * K
    for i, (ad, deg, kay) in enumerate(AYAR):
        y = 330 + i * 66; tt = ease((tg - 0.45 - i * 0.07) / 0.4)
        if tt <= 0: continue
        if i == sat:
            k = Image.new("RGBA", (W, H), (0, 0, 0, 0)); ImageDraw.Draw(k).rectangle([kol(650), kol(y - 12), kol(1800), kol(y + 40)], fill=(60, 10, 16, int(150 * tt))); im.alpha_composite(k); d = ImageDraw.Draw(im)
        d.text((kol(670) - kol(20) * (1 - tt), kol(y)), ad, font=F("normal", 20), fill=(BEYAZ if i == sat else (190, 184, 176)) + (int(255 * tt),))
        if kay is not None:
            x0, x1 = kol(1260), kol(1640); d.line([(x0, kol(y + 13)), (x1, kol(y + 13))], fill=(80, 74, 70, int(255 * tt)), width=max(1, int(kol(2))))
            xe = x0 + (x1 - x0) * kay * tt; d.line([(x0, kol(y + 13)), (xe, kol(y + 13))], fill=KIRMIZI + (int(255 * tt),), width=max(1, int(kol(3))))
            d.ellipse([xe - kol(6), kol(y + 7), xe + kol(6), kol(y + 19)], fill=BEYAZ + (int(255 * tt),))
            d.text((kol(1680), kol(y)), deg, font=F("orta", 18), fill=BEYAZ + (int(255 * tt),))
        else:
            f = F("orta", 18); tw = d.textlength(deg, font=f)
            d.text((kol(1680) - tw + kol(60), kol(y)), deg, font=f, fill=BEYAZ + (int(255 * tt),))
            if i == sat: d.text((kol(1680) - tw + kol(30), kol(y)), "‹", font=f, fill=KIRMIZI + (255,)); d.text((kol(1750), kol(y)), "›", font=f, fill=KIRMIZI + (255,))
    yazi_gir(d, (kol(660), kol(930)), "◂ ▸  DEĞİŞTİR        Q / E  SEKME        ESC  GERİ", F("normal", 15), (110, 105, 98), (tg - 0.9) / 0.4, kay=0)

KREDI = [("", "TERION INTERACTIVE"), ("sunar", ""), ("", ""), ("", "V A N T A"), ("", ""), ("YAPIM", "Terion Interactive"), ("OYUN TASARIMI", "Terion Interactive"),
         ("HİKÂYE VE SENARYO", "Terion Interactive"), ("", ""), ("KARAKTER MODELLERİ (CC-BY 4.0)", "Arjun P Krishna · iDuntthinkso · inked3D"), ("", "restore50 · XRProfXR · vrimen · Kuutti Siitonen"),
         ("", "Microsoft Rocketbox Avatar Library"), ("", ""), ("STÜDYO İNTROSU MODELLERİ (CC-BY 4.0)", "Diamonddogkz · pedrobelthori · javadbayat · hippostance"), ("", ""),
         ("SES EFEKTLERİ", "Pixabay topluluğu"), ("", ""), ("TEŞEKKÜRLER", "Oynadığın için.")]
def krediler(im, tg):
    panel(im, ease(tg / 0.35), 560, 1880); d = ImageDraw.Draw(im); baslik(d, "EMEĞİ GEÇENLER", "", tg, 620)
    kay = max(0, tg - 0.6) * 70; y = 900 - kay
    for (rol, ad) in KREDI:
        if 240 < y < 980:
            al = min(1, (y - 240) / 80, (980 - y) / 80)
            if rol: tw = d.textlength(rol, font=F("ince", 15)); d.text((kol(1220) - tw / 2, kol(y)), rol, font=F("ince", 15), fill=SOLUK + (int(255 * al),))
            if ad:
                f = F("cinzel", 26 if rol == "" and ad.isupper() else 22); tw = d.textlength(ad, font=f); d.text((kol(1220) - tw / 2, kol(y + (24 if rol else 0))), ad, font=f, fill=BEYAZ + (int(255 * al),))
        y += 70 if rol and ad else 44

# ------------------------------------------------------------------ masaüstü (genel, marka içermez)
def masaustu(t, tik):
    im = Image.new("RGB", (W, H)); a = np.asarray(im).astype(np.float32)
    g = np.clip(1 - yy / H, 0, 1)[..., None]; a = g * np.array([26, 30, 40]) + (1 - g) * np.array([8, 9, 12]); im = Image.fromarray(a.astype(np.uint8)).convert("RGBA"); d = ImageDraw.Draw(im)
    d.rectangle([0, 0, W, kol(30)], fill=(16, 17, 20, 255)); d.text((kol(16), kol(7)), "Dosya   Düzen   Görünüm   Git   Pencere", font=F("normal", 13), fill=(190, 190, 190, 255))
    d.text((W - kol(170), kol(7)), "Cmt 5 Ara   21:47", font=F("normal", 13), fill=(190, 190, 190, 255))
    ikon = [("Belgeler", None), ("Projeler", None), ("İndirilenler", None), ("VANTA", "v")]
    for i, (ad, tip) in enumerate(ikon):
        x, y = kol(1780), kol(70 + i * 130)
        sec = tip and tik
        if sec: d.rounded_rectangle([x - kol(14), y - kol(8), x + kol(94), y + kol(118)], radius=kol(8), fill=(255, 255, 255, 40))
        if tip:
            d.rounded_rectangle([x, y, x + kol(80), y + kol(80)], radius=kol(16), fill=(8, 8, 8, 255), outline=(60, 60, 60, 255))
            lg = logo_al(1.0, kol(66)); im.alpha_composite(lg, (int(x + kol(7)), int(y + kol(32)))); d = ImageDraw.Draw(im)
            d.line([(x + kol(16), y + kol(62)), (x + kol(64), y + kol(62))], fill=KIRMIZI + (255,), width=max(1, int(kol(2))))
        else:
            d.rounded_rectangle([x + kol(4), y + kol(18), x + kol(76), y + kol(74)], radius=kol(6), fill=(70, 120, 190, 255)); d.rounded_rectangle([x + kol(4), y + kol(10), x + kol(36), y + kol(24)], radius=kol(4), fill=(70, 120, 190, 255))
        tw = d.textlength(ad, font=F("normal", 13)); d.text((x + kol(40) - tw / 2, y + kol(90)), ad, font=F("normal", 13), fill=(230, 230, 230, 255))
    return im
def imlec(im, x, y):
    d = ImageDraw.Draw(im); s = kol(1.0)
    pts = [(0, 0), (0, 24), (6, 18), (10, 28), (14, 26), (10, 17), (18, 17)]
    d.polygon([(x + px * s, y + py * s) for px, py in pts], fill=(255, 255, 255, 255), outline=(0, 0, 0, 255))

# ------------------------------------------------------------------ zaman çizelgesi ve kareler
gec = tempfile.mkdtemp(); OLAYLAR = []      # (sn, ses türü)
def video_yaz(ad, kareler):
    p = subprocess.Popen(["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{W}x{H}", "-r", str(FPS), "-i", "-",
                          "-c:v", "libx264", "-crf", "12", "-preset", "medium", "-pix_fmt", "yuv420p", os.path.join(gec, ad)], stdin=subprocess.PIPE)
    n = 0
    for k in kareler: p.stdin.write(k.tobytes()); n += 1
    p.stdin.close(); p.wait(); return n / FPS

def seg_masaustu():
    D = 4.0; ix0, iy0 = W * 0.45, H * 0.55; ix1, iy1 = kol(1820), kol(115 + 3 * 130)
    for i in range(int(D * FPS)):
        t = i / FPS; e = ease(t / 1.6); x = ix0 + (ix1 - ix0) * e; y = iy0 + (iy1 - iy0) * e
        im = masaustu(t, t > 1.9)
        if t > 2.3:   # pencere açılır: simgeden büyüyen siyah dikdörtgen
            u = ease((t - 2.3) / 0.45); x0 = ix1 - kol(40) + (0 - ix1 + kol(40)) * u; y0 = iy1 - kol(40) + (0 - iy1 + kol(40)) * u
            x1_ = ix1 + kol(40) + (W - ix1 - kol(40)) * u; y1_ = iy1 + kol(40) + (H - iy1 - kol(40)) * u
            ImageDraw.Draw(im).rectangle([x0, y0, x1_, y1_], fill=(0, 0, 0, 255))
        if t < 2.75: imlec(im, x, y)
        yield bitir(im, i)
    OLAYLAR.extend([(1.9, "tik"), (2.02, "tik")])
def seg_baslik(t0):
    D = 10.6; arka = oda_kare(0, bulanik=kol(16), karart=0.18)   # müziğin girişi (çello) burada çalar; davulun girdiği an (10. sn) = tuşa basış
    for i in range(int(D * FPS)):
        t = i / FPS; im = arka.copy(); al = ease(t / 1.2)
        lg = logo_al(min(1, max(0, (t - 0.8) / 3.0)), kol(980)); lg.putalpha(Image.fromarray((np.asarray(lg.getchannel("A")).astype(np.float32) * al).astype(np.uint8)))
        im.alpha_composite(lg, (int((W - lg.width) / 2), int(kol(330)))); d = ImageDraw.Draw(im)
        tx = "D E V A M   E T M E K   İ Ç İ N   B İ R   T U Ş A   B A S"; f = F("ince", 22)
        nefes = 0.55 + 0.45 * math.sin((t - 2.0) * 2.4) if t > 2.0 else 0; nefes *= ease((t - 2.0) / 0.6)
        if t > 10.0: nefes = 1.0 if int(t * 12) % 2 == 0 else 0.4      # tuşa basıldı: kısa yanıp sönme
        d.text(((W - d.textlength(tx, font=f)) / 2, kol(720)), tx, font=f, fill=(205, 200, 192, int(255 * max(0, nefes))))
        t2 = "© 2026 TERION INTERACTIVE"; f2 = F("normal", 14); d.text(((W - d.textlength(t2, font=f2)) / 2, kol(1020)), t2, font=f2, fill=(90, 86, 82, int(255 * al)))
        yield bitir(im, i)
    OLAYLAR.extend([(t0, "drone"), (t0 + 10.0, "tus")])
def seg_gecis_ve_menu(t0):
    """tuşa basınca: bulanık oda netleşir, logo ortadan menü yerine süzülür, yazılar gelir; sonra sayfalar arası gezinti"""
    SAH = [("gecis", 1.6), ("ana0", 2.6), ("ana1", 0.9), ("ana2", 0.9), ("bolum", 4.2), ("ana3", 1.1), ("ayar", 4.0), ("ana4", 1.1), ("kredi", 5.5), ("anason", 2.5)]
    if YENI: SAH = [("gecis", 1.6), ("ana0", 2.6), ("ana1", 1.3), ("yeni", 2.2)]   # YENİ OYUN'a basılır → ekran kararır
    t = 0.0; i = 0
    for ad, D in SAH:
        n = int(D * FPS)
        if ad != "gecis": OLAYLAR.append((t0 + t, "sec" if ad in ("bolum", "ayar", "kredi", "yeni") else "ui"))
        for j in range(n):
            tl = j / FPS; tg = t + tl
            if ad == "gecis":
                u = ease(tl / D); arka = oda_kare(tg, zum=0.0, bulanik=kol(16) * (1 - u), karart=0.18 + 0.82 * u)
                im = arka; gen = 980 + (440 - 980) * u; cx = 960 + (MCX - 960) * u; y = 330 + (140 - 330) * u
                logo_ciz(im, cx, y, gen, 1.0)
            else:
                zum = 0.035 * min(1, (tg - 1.6) / 25)
                inner = ad in ("bolum", "ayar", "kredi"); im = oda_kare(tg, zum=zum, karart=0.75 if inner else 1.0, kan_t=min(1, (tg - 1.6) / 6))
                if ad == "ana0": ana_menu(im, tl + 0.0, 0, logo=True) if False else (logo_ciz(im, MCX, 140, 440, 1.0), ana_menu(im, tl, 0, logo=False))
                elif ad.startswith("ana"):
                    sec = {"ana1": 1, "ana2": 2, "ana3": 3, "ana4": 4, "anason": 0}[ad]; logo_ciz(im, MCX, 140, 440, 1.0); ana_menu(im, 9, sec, logo=False)
                elif ad == "bolum":
                    logo_ciz(im, MCX, 140, 440, 1.0); bolum_sec(im, tl, 1 if tl < 2.0 else 0)
                elif ad == "ayar":
                    logo_ciz(im, MCX, 140, 440, 1.0); ayarlar(im, tl, 0 if tl < 2.6 else 1, min(3, int(max(0, tl - 1.0) / 0.5)))
                elif ad == "yeni":   # basıldı: seçili madde iki kez yanıp söner, sonra her şey siyaha iner
                    logo_ciz(im, MCX, 140, 440, 1.0); ana_menu(im, 9, 1 if (tl > 0.45 or int(tl * 10) % 2 == 0) else 0, logo=False)
                    k = ease((tl - 0.7) / 1.3)
                    if k > 0: im.alpha_composite(Image.new("RGBA", im.size, (0, 0, 0, int(255 * k))))
                elif ad == "kredi":
                    logo_ciz(im, MCX, 140, 440, 1.0); krediler(im, tl)
            yield bitir(im, i); i += 1
        t += D

print("masaüstü"); d1 = video_yaz("1.mp4", seg_masaustu())
d_intro = float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", INTRO], capture_output=True, text=True).stdout)
subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", INTRO, "-vf", f"scale={W}:{H}", "-an", "-c:v", "libx264", "-crf", "12", "-r", str(FPS), os.path.join(gec, "2.mp4")], check=True)
d_on = 0.0
if YENI:   # Terion introdan sonra: uyarılar, kulaklık, ilk açılış sihirbazı (acilis_ekran.py)
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import acilis_ekran as AE
    def seg_on():
        ON = [("u1", 7.0), ("u2", 7.5), ("kul", 3.6), ("s0", 2.4), ("s1", 2.8), ("s2", 3.0), ("s3", 2.6)]
        t = 0.0
        for ad, D in ON:
            n = int(D * FPS)
            if ad[0] == "s": OLAYLAR.append((t0_on + t + 0.05, "ui"))
            for j in range(n):
                tl = j / FPS; a = min(ease(tl / 0.45), ease((D - tl) / 0.45)) if ad[0] != "s" else min(ease(tl / 0.25), ease((D - tl) / 0.25))
                if ad == "u1": im = AE.uyari1(tl)
                elif ad == "u2": im = AE.uyari2(tl)
                elif ad == "kul": im = AE.kulaklik(tl)
                else: im = AE.sihirbaz(int(ad[1]), tl)
                if W != 1920: im = im.resize((W, H), Image.LANCZOS)
                yield np.asarray(AE.solgun(im, a).convert("RGB"))
            if ad[0] == "s" and ad != "s3": OLAYLAR.append((t0_on + t + D - 0.3, "sec"))
            t += D
        OLAYLAR.append((t0_on + t - 0.3, "tus"))
    t0_on = d1 + d_intro + 0.5
    print("uyarılar + sihirbaz"); d_on = video_yaz("on.mp4", seg_on())
print("başlık"); t3 = d1 + d_intro + 0.5 + d_on
d3 = video_yaz("3.mp4", seg_baslik(t3))
print("menü"); d4 = video_yaz("4.mp4", seg_gecis_ve_menu(t3 + d3))
TOPLAM = d1 + d_intro + 0.5 + d_on + d3 + d4
# ------------------------------------------------------------------ ses
SR = 48000; n = int(TOPLAM * SR) + SR; ses = np.zeros(n)
def ekle(x, sn, g=1.0):
    a = int(sn * SR); b = min(n, a + len(x)); ses[a:b] += x[:b - a] * g
r = subprocess.run(["ffmpeg", "-v", "error", "-i", INTRO, "-vn", "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True)
ekle(np.frombuffer(r.stdout, np.float32).astype(np.float64), d1, 1.0)
def tik():
    L = int(0.03 * SR); t = np.arange(L) / SR; b, a = butter(2, 2500 / (SR / 2), "high"); return lfilter(b, a, rng.standard_normal(L)) * np.exp(-t / 0.004) * 0.25
def yagmur(D):
    L = int(D * SR); b, a = butter(2, [500 / (SR / 2), 7000 / (SR / 2)], "band"); x = lfilter(b, a, rng.standard_normal(L)) * 0.05
    for _ in range(int(D * 30)):
        p = rng.integers(0, L - 400); x[p:p + 300] += rng.standard_normal(300) * np.exp(-np.arange(300) / 40) * rng.uniform(0.02, 0.08)
    return x
def drone(D):
    L = int(D * SR); t = np.arange(L) / SR; b, a = butter(2, 140 / (SR / 2)); return (lfilter(b, a, rng.standard_normal(L)) * 0.5 + 0.25 * np.sin(2 * np.pi * 43 * t)) * np.clip(t / 2, 0, 1) * 0.35
def damla():
    L = int(0.25 * SR); t = np.arange(L) / SR; f = 900 * np.exp(-t / 0.05) + 400; return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.05) * 0.25
def whoosh(D=1.4):
    L = int(D * SR); t = np.arange(L) / SR; b, a = butter(2, 900 / (SR / 2)); return lfilter(b, a, rng.standard_normal(L)) * np.sin(np.pi * t / D) ** 2 * 0.5
SM = KOK + "Assets/Vanta/Ses/Menu/"
def kayit(ad):
    yol = KOK + "Assets/Vanta/Muzik/menu_dongu.ogg" if ad == "muzik.mp3" else SM + ad   # menü müziği: tema müziğinin davulsuz döngüsü
    if not os.path.exists(yol): return None
    r = subprocess.run(["ffmpeg", "-v", "error", "-i", yol, "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True); x = np.frombuffer(r.stdout, np.float32).astype(np.float64)
    return x / (np.abs(x).max() + 1e-9)
KAYIT = {k: kayit(k + ".mp3") for k in ("tik", "ui", "sec", "tus", "yagmur", "liman", "muzik")}
for (sn, tur) in OLAYLAR:
    x = KAYIT.get({"whoosh": "gecis", "drone": "muzik"}.get(tur, tur))
    if x is None: continue
    if tur == "drone":   # menü döngüsü: dikişsiz tekrar, orta seviye (ne bağırır ne kaybolur)
        L = int((TOPLAM - sn) * SR); ekle(np.tile(x, L // len(x) + 1)[:L] * np.clip(np.arange(L) / (2.5 * SR), 0, 1), sn, 0.55); continue
    ekle(x, sn, {"ui": 0.35, "tik": 0.4, "sec": 0.45, "tus": 0.8}.get(tur, 0.6))
if KAYIT["yagmur"] is not None:
    y = KAYIT["yagmur"]; L = int((TOPLAM - t3) * SR); y = np.tile(y, L // len(y) + 1)[:L]; y *= np.clip(np.arange(L) / (2 * SR), 0, 1); ekle(y, t3, 0.10)
if KAYIT["liman"] is not None:
    y = KAYIT["liman"]; L = int((TOPLAM - t3) * SR); y = np.tile(y, L // len(y) + 1)[:L]; y *= np.clip(np.arange(L) / (3 * SR), 0, 1); ekle(y, t3, 0.05)
for (sn, tur) in []:
    if tur == "tik": ekle(tik(), sn)
    elif tur == "ui": ekle(tik() * 0.7, sn)
    elif tur == "damla": ekle(damla(), sn)
    elif tur == "tus": ekle(whoosh(1.2), sn, 0.8)
    elif tur == "whoosh": ekle(whoosh(1.6), sn - 0.2, 0.6)
    elif tur == "drone": ekle(drone(TOPLAM - sn), sn)
ekle(yagmur(TOPLAM - t3), t3, 0.5)
ir = rng.standard_normal(int(1.2 * SR)) * np.exp(-np.arange(int(1.2 * SR)) / (0.4 * SR)); ir = ir / np.sqrt((ir ** 2).sum()) * 0.15; ir[0] += 1
ses_y = ses.copy(); a0 = int(d1 * SR); a1 = int((d1 + d_intro) * SR)
ses_y[:a0] = fftconvolve(ses[:a0], ir)[:a0]; ses_y[a1:] = fftconvolve(ses[a1:], ir)[:n - a1]     # intro kendi miksiyle kalır
ses_y = ses_y / max(1e-6, np.abs(ses_y).max()) * 0.85
kd = int(2.5 * SR); ses_y[int(TOPLAM * SR) - kd:int(TOPLAM * SR)] *= np.linspace(1, 0, kd); ses_y[int(TOPLAM * SR):] = 0   # sonda müzik yavaşça söner
wav = os.path.join(gec, "ses.wav")
with wave.open(wav, "wb") as w: w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.stack([ses_y, ses_y], 1) * 32767).astype(np.int16).tobytes())
siyah = os.path.join(gec, "siyah.mp4")
subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "lavfi", "-i", f"color=black:s={W}x{H}:r={FPS}:d=0.5", "-c:v", "libx264", "-crf", "12", "-pix_fmt", "yuv420p", siyah], check=True)
open(os.path.join(gec, "liste.txt"), "w").write("".join(f"file '{os.path.join(gec, p)}'\n" for p in (("1.mp4", "2.mp4", "siyah.mp4", "on.mp4", "3.mp4", "4.mp4") if YENI else ("1.mp4", "2.mp4", "siyah.mp4", "3.mp4", "4.mp4"))))
subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "concat", "-safe", "0", "-i", os.path.join(gec, "liste.txt"), "-i", wav, "-c:v", "libx264", "-crf", "14", "-preset", "medium",
                "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "256k", "-shortest", CIK], check=True)
print("tamam", CIK, round(TOPLAM, 1), "sn")
if YENI:   # menü bölümü + içerik uyarısı + açılış sinematiği (kendi sesiyle) + Prolog yükleme ekranı → tek video
    def seg_icerik():
        D = 5.0
        for j in range(int(D * FPS)):
            tl = j / FPS; a = min(ease(tl / 0.6), ease((D - tl) / 0.6))
            im = AE.icerik_uyarisi(tl, 0)
            if 3.4 < tl < 3.9 and int(tl * 12) % 2: im = AE.icerik_uyarisi(tl, 1)   # yanıp söner: DEVAM ET'e basıldı
            if W != 1920: im = im.resize((W, H), Image.LANCZOS)
            yield np.asarray(AE.solgun(im, a).convert("RGB"))
    def seg_yukleme():
        D = 6.5
        for j in range(int(D * FPS)):
            tl = j / FPS; a = min(ease(tl / 0.8), ease((D - tl) / 0.9)); oran = min(1, ease(tl / 5.2))
            im = AE.yukleme(tl, oran)
            if W != 1920: im = im.resize((W, H), Image.LANCZOS)
            yield np.asarray(AE.solgun(im, a).convert("RGB"))
    def ses_ekle(video, ad, kaynak, kazanc, tik_sn=None):
        D = float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", video], capture_output=True, text=True).stdout)
        L = int(D * SR); x = np.zeros(L)
        if kaynak and os.path.exists(kaynak):
            r = subprocess.run(["ffmpeg", "-v", "error", "-i", kaynak, "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True); y = np.frombuffer(r.stdout, np.float32).astype(np.float64)
            y = np.tile(y, L // max(1, len(y)) + 1)[:L]; env = np.minimum(np.clip(np.arange(L) / (1.0 * SR), 0, 1), np.clip((L - np.arange(L)) / (1.2 * SR), 0, 1)); x += y * env * kazanc
        if tik_sn is not None and KAYIT.get("sec") is not None:
            k = KAYIT["sec"] * 0.45; a = int(tik_sn * SR); x[a:a + len(k)] += k[:max(0, L - a)]
        w2 = os.path.join(gec, ad + ".wav")
        with wave.open(w2, "wb") as w: w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.stack([x, x], 1).clip(-1, 1) * 32767).astype(np.int16).tobytes())
        cik = os.path.join(gec, ad + "_s.mp4")
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", video, "-i", w2, "-c:v", "copy", "-c:a", "aac", "-b:a", "256k", "-shortest", cik], check=True); return cik
    print("içerik uyarısı"); video_yaz("icerik.mp4", seg_icerik()); ic = ses_ekle(os.path.join(gec, "icerik.mp4"), "icerik", None, 0, 3.4)
    print("yükleme"); video_yaz("yukleme.mp4", seg_yukleme()); yk = ses_ekle(os.path.join(gec, "yukleme.mp4"), "yukleme", KOK + "Assets/Vanta/Ses/Prolog/ruzgar_hafif.ogg", 0.35)
    parcalar = [CIK, ic, ACILIS, yk]; giris = sum((["-i", p] for p in parcalar), [])
    fc = "".join(f"[{i}:v]scale={W}:{H},fps={FPS},format=yuv420p,setsar=1[v{i}];[{i}:a]aresample=48000,aformat=channel_layouts=stereo[a{i}];" for i in range(len(parcalar)))
    fc += "".join(f"[v{i}][a{i}]" for i in range(len(parcalar))) + f"concat=n={len(parcalar)}:v=1:a=1[v][a]"
    subprocess.run(["ffmpeg", "-v", "error", "-y", *giris, "-filter_complex", fc, "-map", "[v]", "-map", "[a]", "-c:v", "libx264", "-crf", "16", "-preset", "medium", "-pix_fmt", "yuv420p",
                    "-c:a", "aac", "-b:a", "256k", "-movflags", "+faststart", SON], check=True)
    os.remove(CIK); print("tamam", SON)
