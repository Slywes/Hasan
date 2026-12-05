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
def kaydet(i, im): im.save(os.path.join(gec, f"k{i:05d}.jpg"), quality=94)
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
# ---------------------------------------------------------------- ses (48 kHz, stereo)
SR = 48000; n = int(N / FPS * SR) + SR // 2; ses = np.zeros(n); rng = np.random.default_rng(11); t = np.arange(n) / SR
def kare_s(f): return int(f / FPS * SR)
def ekle(x, f, kazanc=1.0):
    a = kare_s(f) if isinstance(f, (int, float)) else f; b = min(n, a + len(x)); ses[a:b] += x[:b - a] * kazanc
def zarf(L, atak, sure): e = np.exp(-np.arange(L) / (sure * SR)); e[:int(atak * SR)] *= np.linspace(0, 1, int(atak * SR)) if atak else 1; return e
# uğultu: alçak, yavaş açılan
bb, aa = butter(2, 120 / (SR / 2)); ugul = lfilter(bb, aa, rng.standard_normal(n)) * 0.6 + 0.25 * np.sin(2 * np.pi * 41 * t) + 0.12 * np.sin(2 * np.pi * 61.5 * t)
acil = np.clip(t / 2.5, 0, 1) * np.clip((N / FPS - t) / 1.2, 0, 1); ses += ugul * acil * 0.35
# mermi "tık": kısa metal tıklaması (yüksek frekans gürültü + rezonanslar)
def tik(guc=1.0):
    L = int(0.12 * SR); tt = np.arange(L) / SR; bb, aa = butter(2, 2500 / (SR / 2), "high")
    g = lfilter(bb, aa, rng.standard_normal(L)) * np.exp(-tt / 0.004)
    r = sum(np.sin(2 * np.pi * f * tt) * np.exp(-tt / d) * w for f, d, w in ((2150, 0.03, 0.5), (3420, 0.02, 0.4), (5230, 0.012, 0.3), (980, 0.05, 0.35)))
    return (g * 0.8 + r) * guc
for k, f in enumerate(OLAY): ekle(tik(0.7 + 0.1 * k), f); ekle(tik(0.25), f - 3)   # bastırma + oturma
if V == "A":   # makro şarjör takma "klik" + ATEŞ
    ekle(tik(1.1), TAK_F - 1); ekle(tik(0.6), TAK_F + 1)
    L = int(0.25 * SR); tt = np.arange(L) / SR; bb, aa = butter(2, 400 / (SR / 2)); ekle(lfilter(bb, aa, rng.standard_normal(L)) * np.exp(-tt / 0.03) * 0.8, TAK_F)
    L = int(2.5 * SR); tt = np.arange(L) / SR
    catla = rng.standard_normal(L) * np.exp(-tt / 0.012) * 3.0
    bb, aa = butter(2, 180 / (SR / 2)); gum = lfilter(bb, aa, rng.standard_normal(L)) * np.exp(-tt / 0.35) * 4.0 + np.sin(2 * np.pi * 52 * tt) * np.exp(-tt / 0.4) * 1.5
    bb, aa = butter(2, 2500 / (SR / 2)); kuyruk = lfilter(bb, aa, rng.standard_normal(L)) * np.exp(-tt / 0.9) * 0.5
    ekle(catla + gum + kuyruk, KOVAN_F)
else:          # B: şarjör tezgâha vurulur — tok gövde sesi + çatırtı
    L = int(0.6 * SR); tt = np.arange(L) / SR; bb, aa = butter(2, 260 / (SR / 2))
    tak = lfilter(bb, aa, rng.standard_normal(L)) * np.exp(-tt / 0.07) * 2.2 + np.sin(2 * np.pi * 72 * tt) * np.exp(-tt / 0.12) * 1.4; tak[:len(tik())] += tik(0.9); ekle(tak, E["vur_f"])
# logo: derin vuruş (sub-bass) + uzun yankılı "nefes" + hafif metal parıltı (süpüren ışıkla)
L = int(3.0 * SR); tt = np.arange(L) / SR
bum = np.sin(2 * np.pi * (48 - 14 * np.clip(tt / 1.5, 0, 1)) * tt) * np.exp(-tt / 0.9) * 2.0
bb, aa = butter(2, 700 / (SR / 2)); nefes = lfilter(bb, aa, rng.standard_normal(L)) * np.exp(-tt / 1.2) * np.clip(tt / 0.15, 0, 1) * 0.6
ekle(bum + nefes, LOGO_F + 2)
L = int(2.5 * SR); tt = np.arange(L) / SR; bb, aa = butter(2, [4000 / (SR / 2), 9000 / (SR / 2)], "band")
parilti = lfilter(bb, aa, rng.standard_normal(L)) * np.sin(np.pi * tt / 2.5) ** 2 * 0.12
ekle(parilti, LOGO_F + 40)
ekle(np.sin(2 * np.pi * 55 * np.arange(int(2 * SR)) / SR) * np.exp(-np.arange(int(2 * SR)) / SR / 0.8) * 0.9, N3 + GECIS // 2)   # düz logoya geçişte ikinci, yumuşak vuruş
# yankı (oda): kısa üstel gürültü yanıtı
ir = rng.standard_normal(int(1.4 * SR)) * np.exp(-np.arange(int(1.4 * SR)) / (0.35 * SR)) * 0.08; ir[0] = 1.0
ses = fftconvolve(ses, ir)[:n]
ses = ses / max(1e-6, np.abs(ses).max()) * 0.9
st = np.stack([ses, np.roll(ses, 180) * 0.97], 1); wav = os.path.join(gec, "ses.wav")
with wave.open(wav, "wb") as w: w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((st * 32767).astype(np.int16).tobytes())
subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-framerate", str(FPS), "-i", os.path.join(gec, "k%05d.jpg"), "-i", wav,
                "-c:v", "libx264", "-crf", "16", "-preset", "slow", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "192k", "-shortest", CIK], check=True)
print("tamam", CIK, N, "kare", round(N / FPS, 1), "sn")
