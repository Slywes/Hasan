#!/usr/bin/env python3
"""Oyun için tekil ses dosyaları: sekans_ses.py'deki yordamsal seslerden üretilir (Assets/Bodycam/Ses/Oyun/*.wav)."""
import os, sys
import numpy as np
from scipy.io import wavfile
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import sekans_ses as S

D = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Bodycam", "Ses", "Oyun")
os.makedirs(D, exist_ok=True)


def yaz(ad, x, tepe=0.9):
    x = np.nan_to_num(np.asarray(x, dtype=np.float64))
    m = np.max(np.abs(x)) or 1.0
    x = np.tanh(x / m * 1.2) / np.tanh(1.2) * tepe
    wavfile.write(os.path.join(D, ad + ".wav"), S.SR, (x * 32767).astype(np.int16))
    print("SES", ad, f"{len(x) / S.SR:.2f}s")


def dongu(x, bindirme=0.5):
    """Uçları yumuşak geçişle birleştirilmiş döngü."""
    n = int(bindirme * S.SR); a = x[:n] * np.linspace(0, 1, n); x = x[n:].copy(); x[-n:] = x[-n:] * np.linspace(1, 0, n) + a
    return x


for i in range(3): yaz(f"atis_{i}", S.atis(), 0.95)
yaz("uzak_atis", S.uzak_atis(), 0.8)
for i, z in enumerate(["beton", "beton", "karo", "karo", "merdiven", "merdiven"]): yaz(f"adim_{z}_{i % 2}", S.adim(z, 1.4), 0.45)
yaz("kovan", S.kovan(0), 0.5)
yaz("sarjor_tam", S.sarjor_tam(1.65), 0.7)
yaz("kapi", S.kapi_sesi(), 0.7)
yaz("dusme", S.dusme(), 0.8)
yaz("telsiz", S.telsiz(2.0), 0.5)
N = 12 * S.SR; t = np.arange(N) / S.SR
oda = S.alcak(S.gurultu(N), 180) * 0.05 + S.bant(S.gurultu(N), 2000, 12000) * 0.006 + S.alcak(S.gurultu(N), 60, 1) * 0.03
yaz("ortam_dongu", dongu(oda), 0.25)
vz = sum(np.sin(2 * np.pi * 100 * k * t) / k for k in (1, 2, 3, 5, 7)) * (1 + 0.3 * S.alcak(S.gurultu(N), 8))
yaz("floresan_dongu", dongu(vz), 0.35)
for ad, f in [("bagir_polis", S.bagir), ("bagir_dur", S.bagir), ("bagir_kipirdama", S.bagir), ("telsiz_ates", S.konus), ("merkez_cevap", S.merkez)]:
    yaz(ad, f(ad), 0.85)
nefes = S.bant(S.gurultu(4 * S.SR), 300, 2500) * (np.clip(np.sin(2 * np.pi * 0.6 * np.arange(4 * S.SR) / S.SR), 0, 1) ** 2)
yaz("nefes_hizli", dongu(nefes, 0.3), 0.4)
yaz("isabet", S.bant(S.gurultu(int(0.25 * S.SR)), 80, 1200) * S.zarf(int(0.25 * S.SR), 0.001, 0.05), 0.9)
