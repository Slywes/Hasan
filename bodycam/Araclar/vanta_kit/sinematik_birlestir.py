"""VANTA CGI sinematik kareleri (Blender Cycles PNG) → MP4: sinema şeritleri (2.39:1), kararma geçişleri, konuşmacılı Türkçe alt yazı, oda ortam sesi.
python3 Araclar/vanta_kit/sinematik_birlestir.py <kare_klasoru> <onek> <altyazi.json> <cikti.mp4> [fps=24]
altyazi.json: {"altyazi": [[bas_sn, son_sn, "KONUŞMACI", "metin"], ...], "kararma": [[bas_sn, sure_sn, "giris"|"cikis"], ...], "baslik": [bas_sn, son_sn, "BAŞLIK", "alt"]}"""
import json, os, subprocess, sys, tempfile, wave, glob
import numpy as np
from PIL import Image, ImageDraw, ImageFont
KL, ONEK, AJ, CIK = sys.argv[1:5]; FPS = int(sys.argv[5]) if len(sys.argv) > 5 else 24
V = json.load(open(AJ)); SANS = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"; SANSB = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
CINZEL = "/root/.fonts/Cinzel.ttf"
kareler = sorted(glob.glob(os.path.join(KL, ONEK + "*.png"))); N = len(kareler); gec = tempfile.mkdtemp()
def kararma(t):
    a = 0.0
    for bas, sure, tur in V.get("kararma", []):
        if bas <= t <= bas + sure: a = max(a, 1 - (t - bas) / sure if tur == "giris" else (t - bas) / sure)
        elif tur == "cikis" and t > bas + sure: a = 1.0
    return a
for i, yol in enumerate(kareler):
    t = i / FPS; im = Image.open(yol).convert("RGB"); W, H = im.size
    k = kararma(t)
    if k > 0: im = Image.blend(im, Image.new("RGB", im.size), min(1, k))
    d = ImageDraw.Draw(im, "RGBA"); bant = int((H - W / 2.39) / 2)
    d.rectangle([0, 0, W, bant], fill=(0, 0, 0)); d.rectangle([0, H - bant, W, H], fill=(0, 0, 0))
    for bas, son, kim, metin in V.get("altyazi", []):
        if bas <= t <= son:
            a = min(1.0, (t - bas) / 0.25, (son - t) / 0.25)
            f = ImageFont.truetype(SANS, int(H * 0.034)); fb = ImageFont.truetype(SANSB, int(H * 0.034))
            satir = (kim + ": " if kim else ""); tw = d.textlength(satir, font=fb) + d.textlength(metin, font=f)
            x = (W - tw) / 2; y = H - bant + int(bant * 0.22)
            if y + H * 0.04 > H: y = H - bant - int(H * 0.06)
            for dx, dy in ((2, 2),):   # gölge
                d.text((x + dx, y + dy), satir, font=fb, fill=(0, 0, 0, int(200 * a))); d.text((x + dx + d.textlength(satir, font=fb), y + dy), metin, font=f, fill=(0, 0, 0, int(200 * a)))
            d.text((x, y), satir, font=fb, fill=(232, 196, 120, int(255 * a))); d.text((x + d.textlength(satir, font=fb), y), metin, font=f, fill=(235, 235, 235, int(255 * a)))
    b = V.get("baslik")
    if b and b[0] <= t <= b[1]:
        a = min(1.0, (t - b[0]) / 0.8, (b[1] - t) / 0.8)
        fc = ImageFont.truetype(CINZEL if os.path.exists(CINZEL) else SANSB, int(H * 0.07)); fa = ImageFont.truetype(SANS, int(H * 0.026))
        x, y = int(W * 0.06), H - bant - int(H * 0.2)
        d.text((x, y), b[2], font=fc, fill=(238, 220, 178, int(255 * a))); d.text((x + 3, y + int(H * 0.09)), b[3], font=fa, fill=(215, 215, 215, int(230 * a)))
    im.save(os.path.join(gec, f"k{i:05d}.jpg"), quality=94)
# ortam sesi: düşük frekanslı oda gürültüsü + klima uğultusu (60 Hz yerine 50 Hz şebeke) + kapı (varsa)
SR = 48000; n = int(N / FPS * SR); rng = np.random.default_rng(3)
g = rng.standard_normal(n); from scipy.signal import butter, lfilter
b_, a_ = butter(2, 300 / (SR / 2)); oda = lfilter(b_, a_, g) * 0.05
tt = np.arange(n) / SR; ugul = 0.006 * np.sin(2 * np.pi * 50 * tt) + 0.003 * np.sin(2 * np.pi * 100 * tt)
ses = oda + ugul
for t0 in V.get("kapi", []):   # kapı: kısa tok vuruş + sürtünme
    i0 = int(t0 * SR); L = int(0.5 * SR)
    if i0 + L < n:
        env = np.exp(-np.arange(L) / (0.05 * SR)); bb, aa = butter(2, 180 / (SR / 2)); vur = lfilter(bb, aa, rng.standard_normal(L)) * env * 0.9
        ses[i0:i0 + L] += vur
k_env = np.array([1 - kararma(i / SR) for i in range(0, n, SR // 100)]); k_env = np.interp(np.arange(n), np.arange(0, n, SR // 100)[:len(k_env)], k_env)
ses = ses * (0.35 + 0.65 * k_env); ses = np.clip(ses / max(1e-6, np.abs(ses).max()) * 0.35, -1, 1)
st = np.stack([ses, np.roll(ses, 240)], 1); wav = os.path.join(gec, "ses.wav")
with wave.open(wav, "wb") as w: w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((st * 32767).astype(np.int16).tobytes())
subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-framerate", str(FPS), "-i", os.path.join(gec, "k%05d.jpg"), "-i", wav,
                "-c:v", "libx264", "-crf", "18", "-preset", "medium", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "160k", "-shortest", CIK], check=True)
print("tamam", CIK, N, "kare", round(N / FPS, 1), "sn", os.path.getsize(CIK) // 1024, "KB")
