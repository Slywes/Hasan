# VANTA yazı (wordmark) seçenekleri: 8 yazı tipi (OFL), harf aralığı ve ağırlık ayarlı, altında açılım.
from PIL import Image, ImageDraw, ImageFont
F = "/tmp/claude-0/-home-user-Hasan/57397860-458e-5bcc-8acd-174b221836c9/scratchpad/fontlar/"
OUT = "/home/user/Hasan/bodycam/research_notes/Hikaye/logo/vanta_yazi_secenekler.png"
def font(ad, boy, agirlik=None):
    f = ImageFont.truetype(F + ad, boy)
    if agirlik:
        try: f.set_variation_by_axes([agirlik])
        except Exception: pass
    return f
SEC = [
    ("A", "Klasik devlet (Cinzel)", ("Cinzel.ttf", 150, None), ("Cinzel.ttf", 26, None), 0.32),
    ("B", "Geniş geometrik (Michroma)", ("Michroma-Regular.ttf", 120, None), ("Michroma-Regular.ttf", 20, None), 0.22),
    ("C", "Modern kurum (Montserrat 800)", ("Montserrat[wght].ttf", 150, 800), ("Montserrat[wght].ttf", 24, 500), 0.28),
    ("D", "Askerî teknik (Rajdhani)", ("Rajdhani-Bold.ttf", 175, None), ("Rajdhani-Bold.ttf", 30, None), 0.3),
    ("E", "Sert yoğun (Big Shoulders 900)", ("BigShouldersDisplay[wght].ttf", 190, 900), ("BigShouldersDisplay[wght].ttf", 30, 600), 0.18),
    ("F", "Askerî şablon (Saira Stencil)", ("SairaStencilOne-Regular.ttf", 150, None), ("Rajdhani-Bold.ttf", 30, None), 0.2),
    ("G", "Minimal lüks (Josefin Light)", ("JosefinSans[wght].ttf", 150, 250), ("JosefinSans[wght].ttf", 24, 400), 0.55),
    ("H", "Taktik dijital (Oxanium 700)", ("Oxanium[wght].ttf", 150, 700), ("Oxanium[wght].ttf", 24, 500), 0.25),
]
TW, TH = 1000, 380
sayfa = Image.new("RGB", (TW * 2, TH * 4), (8, 10, 18))
for k, (harf, ad, ana, alt, aralik) in enumerate(SEC):
    t = Image.new("RGB", (TW, TH), (11, 23, 48)); d = ImageDraw.Draw(t)
    f = font(*ana); fa = font(*alt)
    # harf aralıklı çizim
    harfler = "VANTA"; gen = [d.textbbox((0, 0), c, font=f)[2] - d.textbbox((0, 0), c, font=f)[0] for c in harfler]
    bosluk = ana[1] * aralik; top = sum(gen) + bosluk * 4; x = (TW - top) / 2
    bb = d.textbbox((0, 0), "V", font=f); y = 95 - bb[1]
    for c, g in zip(harfler, gen):
        b = d.textbbox((0, 0), c, font=f); d.text((x - b[0], y), c, font=f, fill=(236, 236, 240)); x += g + bosluk
    d.line([(TW / 2 - 330, 268), (TW / 2 + 330, 268)], fill=(200, 165, 90), width=2)
    d.text((TW / 2, 300), "VANGUARD ARMED TACTICAL RESPONSE AGENCY", font=fa, fill=(200, 165, 90), anchor="mm")
    d.text((22, 18), harf, font=font("Rajdhani-Bold.ttf", 46), fill=(200, 16, 46)); d.text((70, 30), ad, font=font("Rajdhani-Bold.ttf", 26), fill=(150, 155, 170))
    sayfa.paste(t, ((k % 2) * TW, (k // 2) * TH))
sayfa.save(OUT); print("ok")
