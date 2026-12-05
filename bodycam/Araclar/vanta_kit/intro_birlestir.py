"""Terion stüdyo introsu: Cycles kareleri (1–250) + düz logoya geçiş + kararma + ses tasarımı → MP4.
Düz logo, son 3D karedeki logonun ekran kutusuna (logo_ekran.json) birebir oturtulur; 3D → düz yumuşak geçiş.
python3 intro_birlestir.py <kare_klasoru> <cikti.mp4> [A|B]"""
import sys, os, glob, json, subprocess, tempfile, wave
import numpy as np
from PIL import Image
from scipy.signal import butter, lfilter, fftconvolve
KL, CIK = sys.argv[1], sys.argv[2]; V = sys.argv[3] if len(sys.argv) > 3 else "A"; KOK = "/home/user/Hasan/bodycam/"; FPS = 24
kareler = sorted(glob.glob(os.path.join(KL, "intro_*.png"))); N3 = len(kareler)
E = json.load(open(KOK + f"Assets/Fab/Vanta/intro/logo_ekran_{V}.json"))
logo = Image.open(KOK + "Assets/Vanta/Logo/terion_logo_kirmizi_beyaz.png").convert("RGBA")
GECIS, BEKLE, KARARMA = 20, 34, 22          # kare: 3D→düz geçiş, düz logo, sona kararma
OLAY = [34, 58, 82, 104]; TAK_F = E["tak_f"]; KOVAN_F = E["kovan_f"]; LOGO_F = E["logo_f"]
gec = tempfile.mkdtemp(); W, H = Image.open(kareler[0]).size
# düz logo karesi: siyah zemin, logo 3D'nin ekran kutusunda
x0, x1, y0, y1 = E["x0"] * W, E["x1"] * W, E["y0"] * H, E["y1"] * H
lw = int(x1 - x0); lh = int(lw * logo.height / logo.width); lg = logo.resize((lw, lh), Image.LANCZOS)
duz = Image.new("RGBA", (W, H), (4, 2, 2, 255)); duz.alpha_composite(lg, (int(x0), int((y0 + y1) / 2 - lh / 2))); duz = duz.convert("RGB")
def kaydet(i, im): im.save(os.path.join(gec, f"k{i:05d}.png"), compress_level=1)
i = 0
for k, yol in enumerate(kareler):
    im = Image.open(yol).convert("RGB")
    if k < 10: im = Image.blend(Image.new("RGB", im.size), im, k / 10)   # siyahtan açılış
    kaydet(i, im); i += 1
son = Image.open(kareler[-1]).convert("RGB")
for k in range(GECIS):
    t = (k + 1) / GECIS; t = t * t * (3 - 2 * t); kaydet(i, Image.blend(son, duz, t)); i += 1
for k in range(BEKLE): kaydet(i, duz); i += 1
for k in range(KARARMA): kaydet(i, Image.blend(duz, Image.new("RGB", duz.size), (k + 1) / KARARMA)); i += 1
N = i
# ---------------------------------------------------------------- ses (48 kHz, stereo) — seçilmiş gerçek kayıtlar (Pixabay lisansı)
SR = 48000; n = int(N / FPS * SR) + SR // 2; ses = np.zeros(n); rng = np.random.default_rng(11); t = np.arange(n) / SR
SD = KOK + "Assets/Vanta/Ses/Intro/"
def kare_s(f): return int(f / FPS * SR)
def ekle(x, sn, kazanc=1.0):
    a = int(sn * SR); 
    if a < 0: x = x[-a:]; a = 0
    b = min(n, a + len(x)); ses[a:b] += x[:b - a] * kazanc
def yukle(ad, bas=0.0, son=None, perde=1.0):
    r = subprocess.run(["ffmpeg", "-v", "error", "-i", SD + ad, "-ac", "1", "-ar", str(int(SR / perde)), "-f", "f32le", "-"], capture_output=True, check=True)
    x = np.frombuffer(r.stdout, np.float32).astype(np.float64); x = x[int(bas * SR):int(son * SR) if son else None]
    k = min(len(x), 480); x[:k] *= np.linspace(0, 1, k); x[-k:] *= np.linspace(1, 0, k)
    return x / (np.abs(x).max() + 1e-9)
# alçak oda uğultusu (çok hafif)
bb, aa = butter(2, 120 / (SR / 2)); ugul = lfilter(bb, aa, rng.standard_normal(n)) * 0.5 + 0.2 * np.sin(2 * np.pi * 41 * t)
ses += ugul * np.clip(t / 2.5, 0, 1) * np.clip((N / FPS - t) / 1.2, 0, 1) * 0.06
# 0) açılış: sessizlik olmasın — boom kaydının ters çevrilmiş, kısılmış kuyruğu ilk mermiye doğru kabaran yankılı bir nefes olur
ac = yukle("logo_boom.mp3", 0.3, 4.5)[::-1]; bb, aa = butter(2, 1800 / (SR / 2)); ac = lfilter(bb, aa, ac)
ac = ac * np.linspace(0, 1, len(ac)) ** 1.6; ac = ac / (np.abs(ac).max() + 1e-9)
ekle(ac, OLAY[0] / FPS - 0.05 - len(ac) / SR, 0.35)
ekle(lfilter(*butter(2, 300 / (SR / 2)), rng.standard_normal(int(4 * SR))) * np.r_[np.linspace(0, 1, int(1.0 * SR)), np.exp(-np.arange(int(3 * SR)) / (1.2 * SR))] * 0.25, 0.0)
# 1) mermi doldurma: kaydın 3–6 sn arası; içindeki iki tık kümesi her merminin oturduğu kareye hizalanır
KUME = [(3.82, 4.62, 3.90), (5.25, 5.78, 5.33)]   # (baş, son, vuruş anı)
for k, f in enumerate(OLAY):
    b0, b1, vur = KUME[k % 2]; x = yukle("mermi_doldurma.mp3", b0, b1, perde=1.0 + 0.03 * (k // 2))
    ekle(x, f / FPS - (vur - b0), 0.8)
if V == "A":
    # 2) şarjör takma: kayıttaki kilit "klik"i (1.05 sn) şarjörün yuvaya oturduğu kareye
    ekle(yukle("sarjor_takma.mp3"), TAK_F / FPS - 1.05, 0.8)
    # 3) atış
    ekle(yukle("atis.mp3"), LOGO_F / FPS - 0.02, 1.0)   # ateş: logonun geldiği kareyle aynı anda
else:
    ekle(yukle("sarjor_takma.mp3"), E["vur_f"] / FPS - 1.05, 0.8)
# 4) logo gelişi: sinematik boom (vuruş 0.11 sn) logonun çıktığı kareye, sona doğru söner
boom = yukle("logo_boom.mp3"); kalan = n - int((LOGO_F + 2) / FPS * SR)
boom = boom[:kalan] * np.clip((len(boom[:kalan]) - np.arange(len(boom[:kalan]))) / (1.5 * SR), 0, 1)
ekle(boom, (LOGO_F + 2) / FPS - 0.11, 0.9)
# hafif yankı: ön gecikmeli, ~0.9 sn sönümlü oda yanıtı (kuru + %22 ıslak)
L_ = int(1.8 * SR); ir = rng.standard_normal(L_) * np.exp(-np.arange(L_) / (0.45 * SR)); bb, aa = butter(2, 5000 / (SR / 2)); ir = lfilter(bb, aa, ir)
ir = np.r_[np.zeros(int(0.025 * SR)), ir]; ir = ir / np.sqrt((ir ** 2).sum()) * 0.22; ir[0] += 1.0
ses = fftconvolve(ses, ir)[:n]
ses = ses / max(1e-6, np.abs(ses).max()) * 0.8
st = np.stack([ses, np.roll(ses, 180) * 0.97], 1); wav = os.path.join(gec, "ses.wav")
with wave.open(wav, "wb") as w: w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((st * 32767).astype(np.int16).tobytes())
subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-framerate", str(FPS), "-i", os.path.join(gec, "k%05d.png"), "-i", wav,
                *(["-vf", "scale=1920:1080:flags=lanczos"] if H < 1080 else []), "-c:v", "libx264", "-crf", "8", "-preset", "slower", "-tune", "film", "-profile:v", "high", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "320k", "-shortest", CIK], check=True)
print("tamam", CIK, N, "kare", round(N / FPS, 1), "sn")
