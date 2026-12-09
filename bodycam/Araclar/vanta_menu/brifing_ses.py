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
# 1) seslendirme: ElevenLabs İngilizce kayıtlar (Assets/Vanta/Ses/Brifing/brifing_XX_*.wav), altyazı zamanlarında, doğal hızında
EN = json.load(open(SESD + "brifing_en.json"))
for i, (a, b, kim, metin) in enumerate(ALT):
    x = oku(SESD + EN[i]["dosya"]); x = x / (np.abs(x).max() + 1e-9) * 0.85
    ekle(x, a, 1.0, sozler); print("@@REPLIK", i, kim, round(len(x) / SR, 2))
# oda yankısı (küçük toplantı odası)
rng = np.random.default_rng(4); L = int(0.45 * SR); ir = rng.standard_normal(L) * np.exp(-np.arange(L) / (0.09 * SR)); ir = ir / np.sqrt((ir ** 2).sum()) * 0.22; ir[0] = 1
sozler = fftconvolve(sozler, ir)[:N]
# 2) müzik: VANTA teması (davulsuz döngü), kısık; konuşmalarda geri çekilir
muz = oku(MUZIK or KOK + "Assets/Vanta/Muzik/Interloper.mp3")[int(MUZ_OFS * SR):]; muz = np.tile(muz, N // len(muz) + 1)[:N]
zarf = np.convolve(np.abs(sozler), np.ones(int(0.25 * SR)) / int(0.25 * SR), "same"); duk = 1 - 0.55 * np.clip(zarf / (zarf.max() * 0.25 + 1e-9), 0, 1)
gir = np.clip(np.arange(N) / (2.5 * SR), 0, 1); muz = muz / (np.abs(muz).max() + 1e-9) * 0.3 * duk * gir
# 3) ortam ve efektler (ElevenLabs ses efektleri, Assets/Vanta/Ses/Brifing/sfx)
X = SESD + "sfx/"; V = json.load(open(KOK + "Araclar/vanta_kit/sinematik_brifing_altyazi.json"))
oda = oku(X + "oda_ugultu.mp3"); ekle(np.tile(oda, N // len(oda) + 1)[:N] * gir, 0, 0.12)                       # oda uğultusu
ekle(oku(X + "kahve.mp3"), 1.6, 0.35); ekle(oku(X + "kahve.mp3"), 3.4, 0.25)                                    # Leo kahveleri bırakır
ekle(oku(X + "sandalye.mp3"), 11.2, 0.25)                                                                        # Marcus arkasına yaslanır
k0 = V.get("kapi", [14.6])[0]
ekle(oku(X + "kapi_ac.mp3"), k0, 0.4); ekle(oku(X + "adim.mp3"), k0 + 1.0, 0.3); ekle(oku(X + "kapi_kapan.mp3"), k0 + 3.6, 0.3)
for t in (19.0, 24.0, 30.5): ekle(oku(X + "ekran.mp3"), t, 0.18)                                                # ekran görüntüsü değişir
ses += sozler + muz
kd = int(0.4 * SR); ses[int(sure * SR) - kd:int(sure * SR)] *= np.linspace(1, 0, kd); ses = ses[:int(sure * SR)]
ses = ses / (np.abs(ses).max() + 1e-9) * 0.9
wav = "/tmp/brifing_ses.wav"
with wave.open(wav, "wb") as w: w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.stack([ses, ses], 1) * 32767).astype(np.int16).tobytes())
subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", VID, "-i", wav, "-map", "0:v", "-map", "1:a", "-c:v", "copy", "-c:a", "aac", "-b:a", "256k", "-shortest", OUT], check=True)
print("@@BRIFING_SES", OUT, round(sure, 1), "sn")
