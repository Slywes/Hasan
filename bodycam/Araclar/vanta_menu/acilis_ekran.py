"""VANTA açılış ekranları (onaylanan tasarım) — menu_demo.py (YENI=1) ve önizleme PNG'leri için.
Her fonksiyon 1920x1080 (ölçekli) RGBA kare döndürür; t: ekrana girişten beri saniye.
  uyari1(t) · uyari2(t) · kulaklik(t) · sihirbaz(adim, t) · icerik_uyarisi(t) · yukleme(t, oran) · V_simge(boy, tur, f)
python3 acilis_ekran.py <klasor>   → her ekranın PNG'si"""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops

KOK = "/home/user/Hasan/bodycam/"
W, H = 1920, 1080
KUM = (201, 161, 91); KREM = (236, 229, 214); BEYAZ = (240, 234, 224); KIRMIZI = (200, 16, 46); SOLUK = (140, 134, 126); KOYU = (110, 104, 98)
INTER = "/usr/share/fonts/opentype/inter/Inter-Regular.otf"; INTERL = "/usr/share/fonts/opentype/inter/Inter-Light.otf"
INTERM = "/usr/share/fonts/opentype/inter/Inter-Medium.otf"; CINZEL = "/root/.fonts/Cinzel.ttf"
_FC = {}
def F(ad, b):
    if (ad, b) not in _FC: _FC[(ad, b)] = ImageFont.truetype(ad, b)
    return _FC[(ad, b)]
def ease(t): t = min(1, max(0, t)); return t * t * (3 - 2 * t)


def siyah():
    return Image.new("RGBA", (W, H), (6, 6, 7, 255))


def V_simge(boy, tur="kayit", f=0.6):
    """D2: Cinzel V — soluk iz + alttan dolan kum rengi (kayıt) / üzerinden geçen ışık şeridi (yükleme, f: 0..1 konum)"""
    S = 4; B = boy * S; m = Image.new("L", (B, B), 0); d = ImageDraw.Draw(m); ft = F(CINZEL, int(B * 0.92))
    bb = d.textbbox((0, 0), "V", font=ft); d.text(((B - (bb[2] - bb[0])) / 2 - bb[0], (B - (bb[3] - bb[1])) / 2 - bb[1]), "V", font=ft, fill=255)
    renk = KUM if tur == "kayit" else BEYAZ
    im = Image.new("RGBA", (B, B), renk + (0,)); im.putalpha(m.point(lambda v: int(v * 0.25)))
    dol = Image.new("L", (B, B), 0); dd = ImageDraw.Draw(dol)
    if tur == "kayit": dd.rectangle([0, B * (0.92 - 0.86 * f), B, B], fill=255)
    else:
        x0 = (f * 1.4 - 0.2) * B; dd.polygon([(x0, 0), (x0 + B * 0.22, 0), (x0 + B * 0.02, B), (x0 - B * 0.2, B)], fill=255); dol = dol.filter(ImageFilter.GaussianBlur(B * 0.03))
    k = Image.new("RGBA", (B, B), renk + (0,)); k.putalpha(ImageChops.multiply(m, dol)); im = Image.alpha_composite(im, k)
    g = Image.new("RGBA", (B, B), renk + (0,)); g.putalpha(im.getchannel("A").filter(ImageFilter.GaussianBlur(B * 0.05)).point(lambda v: int(v * 0.5)))
    return Image.alpha_composite(g, im).resize((boy, boy), Image.LANCZOS)


def paragraf(d, x, y, w, metin, font, renk, satir=1.62, iki_yana=True):
    kel = metin.split(" "); satirlar = []; cur = []
    for k in kel:
        if cur and d.textlength(" ".join(cur + [k]), font=font) > w: satirlar.append(cur); cur = [k]
        else: cur.append(k)
    if cur: satirlar.append(cur)
    for si, s in enumerate(satirlar):
        if iki_yana and si < len(satirlar) - 1 and len(s) > 1:
            gen = sum(d.textlength(k, font=font) for k in s); ara = (w - gen) / (len(s) - 1); xx = x
            for k in s: d.text((xx, y), k, font=font, fill=renk); xx += d.textlength(k, font=font) + ara
        else: d.text((x, y), " ".join(s), font=font, fill=renk)
        y += font.size * satir
    return y


def orta(d, y, t, f, renk, ara=0):
    w = d.textlength(t, font=f) + ara * max(0, len(t) - 1); x = (W - w) / 2
    if ara == 0: d.text((x, y), t, font=f, fill=renk); return
    for ch in t: d.text((x, y), ch, font=f, fill=renk); x += d.textlength(ch, font=f) + ara


def solgun(im, a):
    """kareyi siyaha doğru karart (a: 0 siyah .. 1 tam)"""
    if a >= 0.999: return im
    k = Image.new("RGBA", im.size, (0, 0, 0, int(255 * (1 - max(0, a))))); return Image.alpha_composite(im, k)


# ------------------------------------------------------------------ uyarılar
U1 = ["Bu yazılımın kullanımı, oyunla birlikte sunulan Son Kullanıcı Lisans Sözleşmesi'ne (EULA) tabidir. Oyunu yükleyerek, kopyalayarak veya oynayarak bu sözleşmenin tüm koşullarını kabul etmiş sayılırsınız. Sözleşmenin, davranış kurallarının veya diğer politikaların ihlali; oyuna, güncellemelere ya da çevrim içi hizmetlere erişimin kısıtlanmasına veya tamamen sonlandırılmasına yol açabilir.",
      "© 2026 Terion Interactive. VANTA, VANTA logosu, Terion Interactive adı ve logosu Terion Interactive'in ticari markalarıdır. Bu yazılım Unity® oyun motoru kullanılarak geliştirilmiştir; Unity, Unity Technologies'in tescilli ticari markasıdır. Oyunda kullanılan bazı üç boyutlu modeller, dokular, yazı tipleri, müzik ve ses efektleri Creative Commons (CC BY, CC0) ve benzeri lisanslar altında üçüncü taraflarca sağlanmıştır. Eser sahiplerinin tam listesi ve lisans bilgileri Ana Menü › Emeği Geçenler bölümünde yer almaktadır. Diğer tüm markalar ve ticari unvanlar ilgili sahiplerine aittir. Tüm hakları saklıdır.",
      "Bu oyundaki bazı karakter seslendirmeleri, ses efektleri ve görsel içerikler yapay zekâ araçları yardımıyla üretilmiş ve ekibimiz tarafından düzenlenmiştir.",
      "İndirilebilir içerikler, güncellemeler ve bazı ek özellikler internet bağlantısı gerektirebilir; tüm kullanıcılar için erişilebilir olmayabilir ve önceden bildirilerek değiştirilebilir veya sonlandırılabilir."]
U2 = ["Bu video oyununun içeriği tamamen kurgudur. Oyunda yer alan olaylar, kişiler, askerî ve siyasi kurumlar, yerleşim yerleri ve operasyonlar hayal ürünüdür; gerçek kişi, kurum veya olaylarla herhangi bir benzerlik tamamen tesadüfidir. Oyunun yapımcıları ve yayıncıları, oyunda tasvir edilen hiçbir davranışı onaylamaz, desteklemez veya teşvik etmez.",
      "VANTA; yoğun şiddet, silahlı çatışma, kan, sorgu ve psikolojik baskı sahneleri ile ağır dil içerir. 16 yaş ve üzeri oyuncular için uygundur.",
      "Işığa duyarlılık uyarısı: Çok az sayıda kişi, daha önce hiç yaşamamış olsa bile, video oyunlarındaki yanıp sönen ışıklara, desenlere veya patlamalara maruz kaldığında nöbet geçirebilir. Oynarken baş dönmesi, görme bozukluğu, göz veya kas seğirmesi, bilinç kaybı ya da istemsiz hareketler yaşarsanız oyunu hemen bırakın ve bir doktora başvurun.",
      "İzinsiz kopyalama, tersine mühendislik, yeniden dağıtım, kamuya açık gösterim, kiralama, ücret karşılığı oynatma veya kopya korumasının aşılması kesinlikle yasaktır."]
_ON = {}


def _uyari_taban(no):
    if no in _ON: return _ON[no]
    im = siyah(); d = ImageDraw.Draw(im); f = F(INTER, 25); x = 170; w = W - 340
    y = 130 if no == 2 else 190
    for p in (U2 if no == 2 else U1): y = paragraf(d, x, y, w, p, f, KREM) + 22
    if no == 2:
        y = H - 230
        for metin in ("Kayıt simgesi görünürken oyunu veya bilgisayarınızı kapatmayın.", "Yükleme simgesi görünürken oyunu veya bilgisayarınızı kapatmayın."):
            d.text((x + 46, y), metin, font=F(INTER, 23), fill=KREM); y += 52
    _ON[no] = im; return im


def uyari1(t): return _uyari_taban(1).copy()


def uyari2(t):
    im = _uyari_taban(2).copy()
    im.alpha_composite(V_simge(34, "kayit", (t * 0.55) % 1.15 if (t * 0.55) % 1.15 < 1 else 1), (166, H - 234))
    im.alpha_composite(V_simge(34, "yukle", (t * 0.7) % 1), (166, H - 182))
    return im


# ------------------------------------------------------------------ kulaklık
_KUL = None


def kulaklik(t):
    global _KUL
    if _KUL is None:
        im = siyah(); d = ImageDraw.Draw(im); cx, cy = W / 2, H / 2 - 60
        S = 4; B = 260 * S; k = Image.new("RGBA", (B, B), (0, 0, 0, 0)); kd = ImageDraw.Draw(k); c = B / 2; r = B * 0.34
        kd.arc([c - r, c - r * 0.95, c + r, c + r * 1.05], 180, 360, fill=KREM + (255,), width=int(B * 0.035))
        for sx in (-1, 1):
            x0 = c + sx * r; kd.rounded_rectangle([x0 - B * 0.07, c - B * 0.02, x0 + B * 0.07, c + B * 0.22], radius=int(B * 0.05), fill=KREM + (255,))
        k = k.resize((260, 260), Image.LANCZOS); im.alpha_composite(k, (int(cx - 130), int(cy - 150)))
        orta(d, cy + 140, "En iyi deneyim için kulaklık önerilir.", F(INTERL, 34), BEYAZ)
        orta(d, cy + 200, "VANTA'da telsiz, ayak sesleri ve çatışmanın yönü hayatta kalmanızı belirler.", F(INTER, 20), SOLUK)
        _KUL = im
    im = _KUL.copy(); d = ImageDraw.Draw(im); c = (W / 2, H / 2 - 60 - 20)
    for i in range(3):   # ses dalgaları dışarı doğru yayılır
        f = (t * 0.8 + i / 3) % 1; rr = 110 + f * 60; al = int(200 * (1 - f))
        for a0, a1 in ((150, 210), (-30, 30)):
            d.arc([c[0] - rr, c[1] + 25 - rr, c[0] + rr, c[1] + 25 + rr], a0, a1, fill=KUM + (al,), width=3)
    return im


# ------------------------------------------------------------------ ilk açılış sihirbazı
ZORLUK = [("HİKÂYE", "Hikâyeyi yaşamak isteyenler için. Düşmanlar daha az isabetli, can daha hızlı dolar."),
          ("OPERATÖR", "Önerilen. Dengeli çatışma; hatalar cezalandırılır ama affedilir."),
          ("VANTA", "Gerçekçi. Birkaç isabet öldürür, nişan yardımı yok, düşmanlar yan sarar.")]


def _sihirbaz_cerceve(adim, baslik, alt):
    im = siyah(); d = ImageDraw.Draw(im)
    orta(d, 90, "V A N T A", F(CINZEL, 30), BEYAZ)
    for i in range(4):
        x = W / 2 - 60 + i * 40; d.ellipse([x - 6, 160, x + 6, 172], fill=(KIRMIZI if i == adim else (70, 66, 62)) + (255,))
    orta(d, 230, baslik, F(CINZEL, 40), BEYAZ); orta(d, 295, alt, F(INTER, 20), SOLUK)
    orta(d, H - 90, "ENTER  devam      ←  →  değiştir      ESC  geri", F(INTERM, 16), KOYU)
    return im, d


def _secim(d, maddeler, sec, y0=440):
    for i, m in enumerate(maddeler):
        s = i == sec; f = F(CINZEL, 34 if s else 30); tw = d.textlength(m, font=f); x = (W - tw) / 2; y = y0 + i * 78
        d.text((x, y), m, font=f, fill=BEYAZ if s else SOLUK)
        if s: d.line([(x - 60, y + 22), (x - 20, y + 22)], fill=KIRMIZI, width=2); d.line([(x + tw + 20, y + 22), (x + tw + 60, y + 22)], fill=KIRMIZI, width=2)


def sihirbaz(adim, t):
    if adim == 0:
        im, d = _sihirbaz_cerceve(0, "DİL  ·  LANGUAGE", "Oyun ve altyazı dili. Seslendirme dili ayrıca seçilebilir.")
        _secim(d, ["TÜRKÇE", "ENGLISH"], 1 if 0.7 < t < 1.3 else 0)
    elif adim == 1:
        im, d = _sihirbaz_cerceve(1, "PARLAKLIK", "Soldaki V harfi zar zor görünene kadar ayarlayın.")
        p = 0.30 + 0.16 * ease((t - 0.4) / 1.2)            # kaydırıcı sağa kayar, logolar belirginleşir
        for i, (temel, aciklama) in enumerate(((22, "zar zor görünmeli"), (60, "net görünmeli"), (9, "görünmemeli"))):
            deger = int(temel * (0.55 + p)); x = W / 2 - 540 + i * 380; y = 420
            d.rectangle([x, y, x + 320, y + 260], fill=(4, 4, 4, 255), outline=(40, 38, 36, 255))
            f = F(CINZEL, 120); tw = d.textlength("V", font=f); d.text((x + 160 - tw / 2, y + 50), "V", font=f, fill=(deger, deger, deger))
            f = F(INTER, 17); d.text((x + 160 - d.textlength(aciklama, font=f) / 2, y + 280), aciklama, font=f, fill=SOLUK)
        x0, x1, y = W / 2 - 380, W / 2 + 380, 790; xp = x0 + (x1 - x0) * p
        d.line([(x0, y), (x1, y)], fill=(70, 66, 62), width=4); d.line([(x0, y), (xp, y)], fill=KUM, width=4); d.ellipse([xp - 11, y - 11, xp + 11, y + 11], fill=BEYAZ)
        d.text((x1 + 30, y - 12), f"%{int(p * 100)}", font=F(INTERM, 18), fill=BEYAZ)
    elif adim == 2:
        im, d = _sihirbaz_cerceve(2, "ALTYAZILAR", "Diyaloglar ve telsiz konuşmaları için.")
        sat = min(3, int(t / 0.6)); boy = ["KÜÇÜK", "ORTA", "BÜYÜK"][1 if t < 1.3 or t > 2.2 else 2]
        rows = [("ALTYAZI", "AÇIK"), ("BOYUT", boy), ("KONUŞANIN ADI", "AÇIK"), ("ARKA PLAN", "YARI SAYDAM")]
        for i, (a, b) in enumerate(rows):
            y = 400 + i * 62; s = i == sat
            d.text((W / 2 - 360, y), a, font=F(INTERM, 22), fill=BEYAZ if s else SOLUK)
            f2 = F(CINZEL, 24); tx = f"‹   {b}   ›"; d.text((W / 2 + 360 - d.textlength(tx, font=f2), y - 2), tx, font=f2, fill=(KUM if s else BEYAZ))
            if s: d.line([(W / 2 - 400, y + 13), (W / 2 - 375, y + 13)], fill=KIRMIZI, width=2)
        olc = 1.25 if boy == "BÜYÜK" else 1.0
        y = 700; ad = "MARCUS  "; m = "Alçak dur. Duvarın arkası. Sol köşeye eğil, bak."; f1 = F(INTERM, int(20 * olc)); f2 = F(INTER, int(26 * olc))
        tw = d.textlength(ad, font=f1) + d.textlength(m, font=f2); x = (W - tw) / 2
        d.rounded_rectangle([x - 26, y - 14, x + tw + 26, y + 46 * olc], radius=10, fill=(0, 0, 0, 150))
        d.text((x, y + 4), ad, font=f1, fill=KUM); d.text((x + d.textlength(ad, font=f1), y), m, font=f2, fill=BEYAZ)
        orta(d, y + 70 * olc, "önizleme", F(INTER, 15), KOYU)
    else:
        im, d = _sihirbaz_cerceve(3, "ZORLUK", "Kal'at Sefid sizi nasıl karşılasın?")
        sec = 0 if t < 0.8 else 1
        for i, (a, b) in enumerate(ZORLUK):
            x = W / 2 - 600 + i * 410; y = 400; s = i == sec
            d.rounded_rectangle([x, y, x + 380, y + 300], radius=8, fill=(34, 28, 22, 255) if s else (20, 18, 16, 255), outline=(KUM if s else (50, 46, 42)) + (255,), width=2 if s else 1)
            f = F(CINZEL, 32); d.text((x + 190 - d.textlength(a, font=f) / 2, y + 40), a, font=f, fill=BEYAZ if s else SOLUK)
            paragraf(d, x + 34, y + 120, 312, b, F(INTER, 19), KREM if s else SOLUK, iki_yana=False)
        orta(d, 750, "Zorluk istediğiniz zaman Ayarlar'dan değiştirilebilir.", F(INTER, 17), KOYU)
    return im


# ------------------------------------------------------------------ içerik uyarısı (sorgu sahnesinden önce)
def icerik_uyarisi(t, sec=0):
    im = siyah(); d = ImageDraw.Draw(im)
    orta(d, 330, "İÇERİK UYARISI", F(CINZEL, 34), BEYAZ); d.line([(W / 2 - 60, 395), (W / 2 + 60, 395)], fill=KIRMIZI, width=2)
    paragraf(d, W / 2 - 480, 440, 960, "Bu bölüm sorgu, işkence ve ağır psikolojik baskı içeren sahneler barındırır. Sahne hikâyenin bir parçasıdır ve atlanamaz; ancak dilerseniz görüntüler kararartılarak yalnızca ses ve altyazı ile ilerleyebilir.", F(INTER, 24), KREM, iki_yana=False)
    for i, m in enumerate(["DEVAM ET", "SAHNEYİ KARART"]):
        s = i == sec; f = F(CINZEL, 28 if s else 24); tw = d.textlength(m, font=f); x = W / 2 - 220 + i * 440 - tw / 2
        d.text((x, 660), m, font=f, fill=BEYAZ if s else SOLUK)
        if s: d.line([(x - 40, 678), (x - 12, 678)], fill=KIRMIZI, width=2); d.line([(x + tw + 12, 678), (x + tw + 40, 678)], fill=KIRMIZI, width=2)
    orta(d, H - 110, "Bu uyarı Ayarlar › Oyun › İçerik uyarıları ile kapatılabilir.", F(INTER, 16), KOYU)
    return im


# ------------------------------------------------------------------ yükleme ekranı B (köşede; sahne nefes alır)
_YUK = None


def yukleme(t, oran):
    """oran: 0..1 yükleme — V alttan kum rengiyle dolar. Arka plan yavaşça yaklaşır."""
    global _YUK
    if _YUK is None:
        _YUK = Image.open(KOK + "Assets/Vanta/Arayuz/Resources/VantaHUD/Yukleme/prolog.jpg").convert("RGB").resize((W, H)).filter(ImageFilter.GaussianBlur(2))
    z = 1 + 0.03 * t / 6; ww, hh = int(W / z), int(H / z); a = _YUK.crop(((W - ww) // 2, (H - hh) // 2, (W - ww) // 2 + ww, (H - hh) // 2 + hh)).resize((W, H))
    a = np.asarray(a).astype(np.float32) * 0.38
    yy, xx = np.mgrid[0:H, 0:W]; v = 1 - np.clip(((xx - W / 2) ** 2 / (W * 0.62) ** 2 + (yy - H / 2) ** 2 / (H * 0.7) ** 2), 0, 1) * 0.85
    im = Image.fromarray((a * v[..., None]).astype(np.uint8)).convert("RGBA"); d = ImageDraw.Draw(im)
    x, y = 110, H - 250; g = ease(t / 0.8)
    im.alpha_composite(V_simge(54, "kayit", oran), (x - 6, y + 2))
    d.text((x + 66, y), "PROLOG", font=F(INTERM, 15), fill=KUM + (int(255 * g),))
    d.text((x + 66, y + 22), "Stopped Clock", font=F(CINZEL, 36), fill=BEYAZ + (int(255 * g),))
    d.line([(x + 68, y + 78), (x + 68 + 40 * g, y + 78)], fill=KIRMIZI, width=2)
    g2 = ease((t - 0.6) / 0.9)
    d.text((x + 66, y + 96), "“O sabah durmayan tek şey kum fırtınasıydı.”", font=F(INTERL, 21), fill=(205, 199, 188, int(255 * g2)))
    d.text((x + 66, y + 130), "Kal'at Sefid  ·  06:12  ·  6 yıl önce", font=F(INTER, 15), fill=SOLUK + (int(255 * g2),))
    return im


if __name__ == "__main__":
    o = sys.argv[1]; os.makedirs(o, exist_ok=True)
    for ad, im in [("uyari1", uyari1(0)), ("uyari2", uyari2(1)), ("kulaklik", kulaklik(0.5)), ("sihirbaz0", sihirbaz(0, 0)), ("sihirbaz1", sihirbaz(1, 2)),
                   ("sihirbaz2", sihirbaz(2, 1)), ("sihirbaz3", sihirbaz(3, 2)), ("icerik", icerik_uyarisi(0)), ("yukleme", yukleme(3, 0.6))]:
        im.convert("RGB").save(os.path.join(o, ad + ".jpg"), quality=90)
    print("tamam")
