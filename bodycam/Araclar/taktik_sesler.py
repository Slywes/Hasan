#!/usr/bin/env python3
"""Taktik oyun sesleri (v0.10): patlama, flaş, sis, pim, bomba sekmesi, kapı tekmesi/çarpması, mermi vızıltısı (Freesound CC0)
ve sentezlenen arayüz sesleri (bomba bip'i, tuş takımı, tel kesme, isabet tıkı).
Kullanım: python3 Araclar/taktik_sesler.py <indirilen_klasor>   (klasörde *.mp3 + kaynaklar.json)"""
import json, os, subprocess, sys
import numpy as np
from scipy import signal
from scipy.io import wavfile

SR = 48000
KAYNAK = sys.argv[1]
HEDEF = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Bodycam", "Ses", "Gercek")
rng = np.random.default_rng(7)


def oku(ad):
    ham = subprocess.run(["ffmpeg", "-v", "error", "-i", os.path.join(KAYNAK, ad + ".mp3"), "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True).stdout
    return np.frombuffer(ham, dtype=np.float32).astype(np.float64)


def zarf(x, ms=5):
    n = max(1, int(SR * ms / 1000)); return np.convolve(np.abs(x), np.ones(n) / n, mode="same")


def ilk(x, esik=0.3):
    z = zarf(x, 3); return int(np.argmax(z > esik * z.max()))


def kes(x, bas_sn, uzun_sn, sonda=0.1, giris=0.003):
    b = max(0, int(bas_sn * SR)); y = x[b:b + int(uzun_sn * SR)].copy()
    n = min(int(sonda * SR), len(y)); y[-n:] *= np.linspace(1, 0, n) ** 2
    g = int(giris * SR); y[:g] *= np.linspace(0, 1, g)
    return y


def yaz(ad, y, tepe_db=-1.0):
    y = np.nan_to_num(y); m = np.max(np.abs(y)) or 1; y = y / m * (10 ** (tepe_db / 20))
    wavfile.write(os.path.join(HEDEF, ad + ".wav"), SR, (y * 32767).astype(np.int16)); print("SES", ad, f"{len(y) / SR:.2f}s")


def yanki(x, sure=1.2, karisim=0.25, kesim=2500):
    n = int(sure * SR); ir = rng.standard_normal(n) * np.exp(-np.arange(n) / SR / (sure / 6))
    b, a = signal.butter(2, kesim / (SR / 2)); ir = signal.lfilter(b, a, ir); ir[:int(0.008 * SR)] = 0; ir /= np.sqrt(np.sum(ir ** 2))
    y = np.concatenate([x, np.zeros(n)]); return y + signal.fftconvolve(y, ir)[:len(y)] * karisim


def alcak(x, f): b, a = signal.butter(4, f / (SR / 2)); return signal.lfilter(b, a, x)


def basla_kes(ad, uzun, sonda=0.3, esik=0.3, once=0.01):
    x = oku(ad); b = ilk(x, esik) / SR - once; return kes(x, b, uzun, sonda)


# ---------- kayıtlar ----------
p = basla_kes("patlama_0", 2.9, 1.2)
yaz("patlama_0", yanki(p, 2.0, 0.3, 1800))
yaz("patlama_uzak", yanki(alcak(p, 900), 2.6, 0.5, 900), -6)                       # uzakta/başka katta duyulan patlama
yaz("patlama_1", yanki(basla_kes("patlama_1", 3.5, 1.5), 2.0, 0.3, 1800))
yaz("flas_0", yanki(basla_kes("flas_0", 2.4, 1.2), 1.4, 0.3))
yaz("flas_1", basla_kes("flas_1", 2.2, 1.0))
s = oku("sis_0"); yaz("sis_tislama", kes(s, 0.0, 8.3, 2.5, 0.08), -4)
x = oku("pim_0"); yaz("pim_cek", kes(x, 0.05, 0.55, 0.15)); yaz("kasik", kes(x, 3.45, 0.5, 0.2))   # pim çekme, kaşığın fırlaması
x = oku("sekme_0"); z = zarf(x, 3)
for i, t in enumerate([1.25, 2.65, 5.25]):                                          # metal gövdenin betona çarpması (her biri ayrı)
    b = t + (np.argmax(z[int(t * SR):int((t + 0.4) * SR)] > 0.3 * z.max()) / SR) - 0.005
    yaz(f"sekme_{i}", kes(x, b, 0.45, 0.25), -3 - i * 2)
x = oku("sekme_1"); yaz("sekme_3", kes(x, 2.45, 0.6, 0.3), -4)
yaz("kapi_tekme_0", basla_kes("kapi_tekme_0", 1.0, 0.25))
yaz("kapi_tekme_1", basla_kes("kapi_tekme_1", 0.78, 0.2))
x = oku("kapi_acil_0"); yaz("kapi_kapan", kes(x, 4.15, 1.3, 0.4), -3)
yaz("kapi_carp", basla_kes("kapi_carp_0", 2.5, 0.8))
yaz("vizilti_0", oku("vizilti_0"), -3)
yaz("vizilti_1", basla_kes("vizilti_1", 1.0, 0.4, 0.2, 0.0), -3)

# ---------- sentez ----------
def ton(f, sure, zarf_t=0.004, harm=(1.0,), gurultu=0.0):
    t = np.arange(int(sure * SR)) / SR; y = sum(a * np.sin(2 * np.pi * f * (k + 1) * t) for k, a in enumerate(harm))
    y = y + gurultu * rng.standard_normal(len(t)); e = np.minimum(1, t / zarf_t) * np.minimum(1, (sure - t) / 0.01); return y * e


def bos(sure): return np.zeros(int(sure * SR))


# bomba bip'i: küçük hoparlör (kare dalgaya yakın, 3,1 kHz), kısa
yaz("bomba_bip", alcak(ton(3100, 0.09, 0.002, (1.0, 0.0, 0.3, 0.0, 0.12)), 9000), -6)
yaz("bomba_bip_son", alcak(ton(3100, 0.6, 0.002, (1.0, 0.0, 0.3, 0.0, 0.12)), 9000), -6)   # patlamadan hemen önce uzun bip
# tuş takımı: kurarken 7 tuş
tus = np.concatenate([np.concatenate([ton(f, 0.07, 0.002, (1.0, 0.2)), bos(0.13 + 0.05 * rng.random())]) for f in [1336, 1209, 1477, 1336, 1209, 1477, 1336]])
yaz("bomba_tus", alcak(tus, 7000), -8)
yaz("bomba_kuruldu", np.concatenate([ton(2200, 0.12, 0.003, (1.0, 0.3)), bos(0.05), ton(2900, 0.25, 0.003, (1.0, 0.3))]), -6)
# tel kesme: kısa metalik tık + hafif gürültü
kes_t = ton(5200, 0.025, 0.0005, (1.0, 0.5, 0.3), 0.4) * np.exp(-np.arange(int(0.025 * SR)) / SR / 0.006)
yaz("tel_kes", np.concatenate([bos(0.02), kes_t]), -4)
yaz("bomba_cozuldu", np.concatenate([ton(2900, 0.1, 0.003), bos(0.06), ton(2200, 0.1, 0.003), bos(0.06), ton(1600, 0.3, 0.003)]), -8)
# isabet tıkları: gövde (kısa, kuru), kafa (daha parlak, çift), öldürme (alçak, dolgun)
def tik(f, sure, bozunma, parlak=0.3):
    t = np.arange(int(sure * SR)) / SR; y = (np.sin(2 * np.pi * f * t) + parlak * np.sin(2 * np.pi * f * 2.7 * t) + 0.15 * rng.standard_normal(len(t))) * np.exp(-t / bozunma)
    y[:int(0.0008 * SR)] *= np.linspace(0, 1, int(0.0008 * SR)); return y
yaz("isabet_tik", tik(1900, 0.06, 0.012), -8)
yaz("kafa_tik", np.concatenate([tik(2600, 0.04, 0.009, 0.5), bos(0.025), tik(3300, 0.06, 0.012, 0.5)]), -6)
yaz("oldurme_tik", np.concatenate([tik(900, 0.09, 0.025, 0.2), bos(0.01)]) + 0, -6)

# ---------- kaynak listesi ----------
k = json.load(open(os.path.join(KAYNAK, "kaynaklar.json")))
satir = "\n## v0.10 taktik sesler (Freesound, CC0 1.0)\n\n" + "\n".join(f"- {v['ad']} by {v['yazar']} – {v['url']}" for v in k.values())
satir += "\n- Bomba bip'i, tuş takımı, tel kesme ve isabet tıkları bu projede sentezlendi (Araclar/taktik_sesler.py).\n"
yol = os.path.join(HEDEF, "KAYNAKLAR.md"); eski = open(yol, encoding="utf-8").read()
if "v0.10 taktik sesler" not in eski: open(yol, "a", encoding="utf-8").write(satir)
print("TAMAM taktik sesler")
