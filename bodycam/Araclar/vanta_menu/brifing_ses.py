"""Brifing 1-1 sinematiğine geçici seslendirme (Piper TTS, karakter başına ayrı ses rengi) + müzik + ses efekti miksi.
Video görüntüsü olduğu gibi kalır; ses baştan kurulur. Gerçek seslendirme gelince Assets/Vanta/Ses/Brifing/ altındaki WAV'lar aynı adla değiştirilir.
python3 brifing_ses.py <video.mp4> <cikti.mp4>"""
import sys, os, json, subprocess, wave
import numpy as np
from scipy.signal import fftconvolve
VID, OUT = sys.argv[1], sys.argv[2]; MUZIK = sys.argv[3] if len(sys.argv) > 3 else None; MUZ_OFS = float(sys.argv[4]) if len(sys.argv) > 4 else 0.0
KOK = "/home/user/Hasan/bodycam/"; SESD = KOK + "Assets/Vanta/Ses/Brifing/"; os.makedirs(SESD, exist_ok=True)
MODEL = "/tmp/claude-0/-home-user-Hasan/57397860-458e-5bcc-8acd-174b221836c9/scratchpad/piper/tr_TR-dfki-medium.onnx"
SR = 48000
ALT = json.load(open(KOK + "Araclar/vanta_kit/sinematik_brifing_altyazi.json"))["altyazi"]
# karakter sesleri (tek Piper sesi → perde/tını/hız ile ayrışır)
SES = {"KENAN":  dict(hiz="1.12", af="asetrate=22050*0.86,aresample=48000,atempo=1.06,equalizer=f=140:t=q:w=1:g=5,equalizer=f=3000:t=q:w=1.5:g=-2"),
       "LEO":    dict(hiz="0.92", af="asetrate=22050*1.06,aresample=48000,atempo=0.97,equalizer=f=2500:t=q:w=1.5:g=2"),
       "MARCUS": dict(hiz="1.02", af="asetrate=22050*0.93,aresample=48000,atempo=1.02,equalizer=f=180:t=q:w=1:g=3"),
       "SELİN":  dict(hiz="1.0",  af="asetrate=22050*1.2,aresample=48000,atempo=0.86,rubberband=pitch=1.32:formant=preserved,highpass=f=170,equalizer=f=3500:t=q:w=1.5:g=2")}
def oku(yol, kanal=1):
    r = subprocess.run(["ffmpeg", "-v", "error", "-i", yol, "-ac", str(kanal), "-ar", str(SR), "-f", "f32le", "-"], capture_output=True, check=True)
    return np.frombuffer(r.stdout, np.float32).astype(np.float64)
sure = float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", VID], capture_output=True, text=True).stdout)
N = int(sure * SR) + SR; ses = np.zeros(N); sozler = np.zeros(N)
def ekle(x, t, kaz=1.0, hedef=None):
    a = int(t * SR); b = min(N, a + len(x)); (hedef if hedef is not None else ses)[a:b] += x[:b - a] * kaz
# 1) seslendirme: her satır kendi altyazı penceresine sığdırılır
for i, (a, b, kim, metin) in enumerate(ALT):
    yol = SESD + f"brifing_{i:02d}_{kim.lower().replace('i̇', 'i')}.wav"
    if not os.path.exists(yol):
        ham = f"/tmp/brif_{i}.wav"; m = metin.replace("—", ",").replace('"', "")
        subprocess.run(["python3", "-m", "piper", "-m", MODEL, "-f", ham, "--length-scale", SES[kim]["hiz"], "--", m], check=True, capture_output=True)
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", ham, "-af", SES[kim]["af"], "-ac", "1", "-ar", str(SR), yol], check=True)
    x = oku(yol); pen = (b - a) + 0.25
    if len(x) / SR > pen:   # pencereye sığmıyorsa hafif hızlandır
        r = subprocess.run(["ffmpeg", "-v", "error", "-i", yol, "-af", f"atempo={min(1.6, len(x) / SR / pen):.3f}", "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True, check=True)
        x = np.frombuffer(r.stdout, np.float32).astype(np.float64)
    x = x / (np.abs(x).max() + 1e-9) * 0.8; pen_s = len(x) / SR
    bas_ = a + 0.05 if i < len(ALT) - 1 else min(a + 0.05, sure - 0.35 - len(x) / SR)   # son replik videoya sığsın (Selin'in sözünü keser)
    ekle(x, bas_, 1.0, sozler); print("@@REPLIK", i, kim, round(pen_s, 2), "/", round(b - a, 2))
# oda yankısı (küçük toplantı odası)
rng = np.random.default_rng(4); L = int(0.45 * SR); ir = rng.standard_normal(L) * np.exp(-np.arange(L) / (0.09 * SR)); ir = ir / np.sqrt((ir ** 2).sum()) * 0.22; ir[0] = 1
sozler = fftconvolve(sozler, ir)[:N]
# 2) müzik: VANTA teması (davulsuz döngü), kısık; konuşmalarda geri çekilir
muz = oku(MUZIK or KOK + "Assets/Vanta/Muzik/menu_dongu.ogg")[int(MUZ_OFS * SR):]; muz = np.tile(muz, N // len(muz) + 1)[:N]
zarf = np.convolve(np.abs(sozler), np.ones(int(0.25 * SR)) / int(0.25 * SR), "same"); duk = 1 - 0.55 * np.clip(zarf / (zarf.max() * 0.25 + 1e-9), 0, 1)
gir = np.clip(np.arange(N) / (2.5 * SR), 0, 1); muz = muz / (np.abs(muz).max() + 1e-9) * (0.32 if MUZIK else 0.2) * duk * gir
# 3) ortam ve efektler
G = KOK + "Assets/Bodycam/Ses/Gercek/"; O = KOK + "Assets/Bodycam/Ses/Oyun/"
hum = oku(G + "floresan_dongu.wav"); ekle(np.tile(hum, N // len(hum) + 1)[:N] * gir, 0, 0.05)              # floresan vızıltısı
ort = oku(G + "ortam_dongu.wav"); ekle(np.tile(ort, N // len(ort) + 1)[:N] * gir, 0, 0.05)                # bina ortamı
ekle(oku(G + "kapi_gicirti.wav"), 6.15, 0.35)                                                                 # Kenan kapıyı açar
for k, t in enumerate(np.arange(6.7, 9.6, 0.52)): ekle(oku(O + f"adim_karo_{k % 2}.wav"), t, 0.22)           # ayak sesleri
ekle(oku(G + "kapi_kapan.wav"), 9.7, 0.3)
tik = oku(KOK + "Assets/Vanta/Ses/Menu/tik.mp3")
for t in (10.1, 12.6, 17.0): ekle(tik, t, 0.12)                                                              # ekran görüntüsü değişir
ses += sozler + muz
kd = int(0.4 * SR); ses[int(sure * SR) - kd:int(sure * SR)] *= np.linspace(1, 0, kd); ses = ses[:int(sure * SR)]
ses = ses / (np.abs(ses).max() + 1e-9) * 0.9
wav = "/tmp/brifing_ses.wav"
with wave.open(wav, "wb") as w: w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.stack([ses, ses], 1) * 32767).astype(np.int16).tobytes())
subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", VID, "-i", wav, "-map", "0:v", "-map", "1:a", "-c:v", "copy", "-c:a", "aac", "-b:a", "256k", "-shortest", OUT], check=True)
print("@@BRIFING_SES", OUT, round(sure, 1), "sn")
