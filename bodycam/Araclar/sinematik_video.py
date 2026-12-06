"""VANTA sinematik kareleri (Unity: Pier9Blender.SinematikKaydet → Logs/sinematik_<ad>/) → MP4.
Siyah geçiş, sinema şeritleri, başlık (Cinzel) ve alt yazı karelere işlenir; ffmpeg ara kare üretimiyle 24 kare/sn.
python3 Araclar/sinematik_video.py <kare_klasoru> <cikti.mp4> [kaynak_fps]"""
import json, os, subprocess, sys, tempfile
from PIL import Image, ImageDraw, ImageFont

kl, cikti = sys.argv[1], sys.argv[2]; fps = float(sys.argv[3]) if len(sys.argv) > 3 else 6
veri = json.load(open(os.path.join(kl, "kareler.json")))
CINZEL = "/root/.fonts/Cinzel.ttf"; SANS = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"
gecici = tempfile.mkdtemp()
onceki_baslik = None; baslik_bas = 0
for i, k in enumerate(veri):
    im = Image.open(os.path.join(kl, f"k{i:05d}.jpg")).convert("RGB"); W, H = im.size
    if k["siyah"] > 0: im = Image.blend(im, Image.new("RGB", im.size), min(1, k["siyah"]))
    d = ImageDraw.Draw(im, "RGBA"); bant = int(H * 0.1)
    d.rectangle([0, 0, W, bant], fill=(0, 0, 0)); d.rectangle([0, H - bant, W, H], fill=(0, 0, 0))
    if k["baslik"] != onceki_baslik: onceki_baslik = k["baslik"]; baslik_bas = i
    if k["baslik"] or k["alt"]:
        a = min(1.0, (i - baslik_bas) / (fps * 0.8))   # yazı yumuşak belirir
        x, y = int(W * 0.06), H - bant - int(H * 0.21)
        if k["baslik"]:
            f = ImageFont.truetype(CINZEL, int(H * 0.075)); d.text((x, y), k["baslik"], font=f, fill=(238, 220, 178, int(255 * a)))
        if k["alt"]:
            f2 = ImageFont.truetype(SANS, int(H * 0.026)); d.text((x + 3, y + int(H * 0.1)), k["alt"], font=f2, fill=(215, 215, 215, int(230 * a)))
    im.save(os.path.join(gecici, f"k{i:05d}.jpg"), quality=93)
subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-framerate", str(fps), "-i", os.path.join(gecici, "k%05d.jpg"),
                "-vf", "minterpolate=fps=24:mi_mode=mci:mc_mode=aobmc:vsbmc=1,format=yuv420p", "-c:v", "libx264", "-crf", "20", "-preset", "medium", cikti], check=True)
print("tamam", cikti, len(veri), "kare →", os.path.getsize(cikti) // 1024, "KB")
