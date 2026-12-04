# VANTA araç kaplaması (yan panel, alfa'lı): altın şerit + kırmızı ince çizgi, kapıda mühür, VANTA yazısı, alt yazı, birlik no.
import cairosvg, io
from PIL import Image, ImageDraw, ImageFont
OUT = "/home/user/Hasan/bodycam/Assets/Vanta/Logo/"
W, H = 2048, 512
svg = open("/home/user/Hasan/bodycam/research_notes/Hikaye/logo/VANTA_Amblem_resmi.svg").read()
muhur = Image.open(io.BytesIO(cairosvg.svg2png(bytestring=svg.encode(), output_width=420, output_height=420))).convert("RGBA")
# kare zemini kırp → yuvarlak
m = Image.new("L", muhur.size, 0); ImageDraw.Draw(m).ellipse([8, 8, 412, 412], fill=255); muhur.putalpha(m)
cinzel = "/root/.fonts/Cinzel.ttf"; dj = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
def kaplama(ad, birlik, alt):
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    # altın şerit (alt bant) + ince kırmızı çizgi + üstte ince altın filet
    d.polygon([(0, 360), (W, 300), (W, 372), (0, 432)], fill=(200, 165, 90, 255))
    d.polygon([(0, 440), (W, 380), (W, 392), (0, 452)], fill=(200, 16, 46, 255))
    d.polygon([(0, 150), (W, 120), (W, 128), (0, 158)], fill=(200, 165, 90, 200))
    im.alpha_composite(muhur.resize((300, 300)), (120, 40))
    f1 = ImageFont.truetype(cinzel, 200); f2 = ImageFont.truetype(cinzel, 54); f3 = ImageFont.truetype(dj, 72)
    d.text((470, 30), "VANTA", font=f1, fill=(232, 232, 236, 255))
    d.text((480, 245), alt, font=f2, fill=(200, 165, 90, 255))
    d.text((W - 60, 210), birlik, font=f3, fill=(232, 232, 236, 255), anchor="ra")
    im.save(OUT + f"kaplama_{ad}.png")
kaplama("polis", "V-09", "TACTICAL RESPONSE")
kaplama("zirhli", "VT-03", "TACTICAL RESPONSE UNIT")
# tavan numarası (helikopterden okunur)
im = Image.new("RGBA", (1024, 512), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.text((512, 256), "V09", font=ImageFont.truetype(dj, 330), fill=(232, 232, 236, 255), anchor="mm"); im.save(OUT + "kaplama_tavan.png")
print("ok")
