#!/usr/bin/env python3
"""Bot telsiz seslenmeleri: Piper TTS (tr_TR-dfki-medium) ham kayıtlarını telsiz sesine çevirir.
Bant geçiren (350–3200 Hz), hafif bozulma, cızırtı, başta/sonda telsiz "kşşt" sesi. Rehine cümleleri telsizsiz (yalnız hafif oda yankısı).
Kullanım: python3 Araclar/telsiz_sesleri.py <ham_klasor> [hedef_klasor]"""
import glob, os, sys
import numpy as np
from scipy import signal
from scipy.io import wavfile

SR = 48000
KAYNAK = sys.argv[1]
HEDEF = sys.argv[2] if len(sys.argv) > 2 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Bodycam", "Ses", "Telsiz")
os.makedirs(HEDEF, exist_ok=True)
rng = np.random.default_rng(11)


def oku(yol):
    sr, x = wavfile.read(yol); x = x.astype(np.float64) / 32768.0
    if x.ndim > 1: x = x.mean(axis=1)
    return signal.resample_poly(x, SR, sr)


def bant(x, a, b, d=4):
    s = signal.butter(d, [a / (SR / 2), b / (SR / 2)], btype="band", output="sos"); return signal.sosfilt(s, x)


def kirp_sessiz(x, esik=0.01):
    z = np.convolve(np.abs(x), np.ones(480) / 480, mode="same"); i = np.where(z > esik * z.max())[0]
    return x[max(0, i[0] - 800): i[-1] + 1600] if len(i) else x


def kssht(sure):
    n = int(sure * SR); g = rng.standard_normal(n) * np.exp(-np.arange(n) / SR / (sure / 3)); return bant(g, 900, 4500) * 0.5


def telsiz(x):
    x = kirp_sessiz(x); x = x / (np.max(np.abs(x)) or 1)
    y = bant(x, 350, 3200)
    y = np.tanh(y * 3.2) / np.tanh(3.2)                                         # küçük hoparlör / mikrofon doygunluğu
    y = y + bant(rng.standard_normal(len(y)), 1200, 5000) * 0.025               # taşıyıcı cızırtısı
    bas = np.concatenate([kssht(0.07), np.zeros(int(0.03 * SR))]); son = np.concatenate([np.zeros(int(0.05 * SR)), kssht(0.11)])
    y = np.concatenate([bas, y, son])
    return y / (np.max(np.abs(y)) or 1) * 0.89


def oda(x):
    x = kirp_sessiz(x); n = int(0.45 * SR); ir = rng.standard_normal(n) * np.exp(-np.arange(n) / SR / 0.08); ir[:int(0.004 * SR)] = 0; ir /= np.sqrt((ir ** 2).sum())
    y = x + signal.fftconvolve(x, ir)[:len(x)] * 0.18; return y / (np.max(np.abs(y)) or 1) * 0.89


for yol in sorted(glob.glob(os.path.join(KAYNAK, "*.wav"))):
    ad = os.path.splitext(os.path.basename(yol))[0]
    x = oku(yol)
    y = oda(x) if ad.startswith(("rehine", "polis_", "supheli_", "sivil_")) else telsiz(x)   # yüz yüze bağırışlar telsizsiz
    wavfile.write(os.path.join(HEDEF, ad + ".wav"), SR, (y * 32767).astype(np.int16)); print("SES", ad, f"{len(y) / SR:.2f}s")

k = os.path.join(HEDEF, "KAYNAKLAR.md")
open(k, "w", encoding="utf-8").write("""# Telsiz seslenmeleri (geçici seslendirme)

- Cümleler Piper TTS (MIT) ve Türkçe ses modeli **tr_TR-dfki-medium** ile bu projede sentezlendi (Araclar/telsiz_sesleri.py telsiz süzgeci uygular).
- Ses modelinin eğitim verisi: DFKI MaryTTS Turkish (https://github.com/marytts/dfki-ot-data/) — lisans **CC BY-NC-SA 4.0** (ticari olmayan kullanım).
- Bu yüzden bu sesler GEÇİCİDİR: oyun satılacaksa gerçek seslendirme ya da ticari kullanıma izin veren bir ses modeliyle değiştirilmelidir.
""")
print("TAMAM telsiz sesleri")
