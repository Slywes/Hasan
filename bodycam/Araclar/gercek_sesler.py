#!/usr/bin/env python3
"""Freesound CC0 kayıtlarından oyun sesleri: tek atış kesme, adımları bölme, döngü yapma, normalize.
Kullanım: python3 Araclar/gercek_sesler.py <indirilen_klasoru>"""
import json, os, subprocess, sys
import numpy as np
from scipy import signal
from scipy.io import wavfile

SR = 48000
KAYNAK = sys.argv[1]
HEDEF = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Bodycam", "Ses", "Gercek")
os.makedirs(HEDEF, exist_ok=True)
kaynaklar = json.load(open(os.path.join(KAYNAK, "kaynaklar.json")))
kullanilan = []


def oku(ad):
    yol = os.path.join(KAYNAK, ad + ".mp3")
    ham = subprocess.run(["ffmpeg", "-v", "error", "-i", yol, "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True).stdout
    x = np.frombuffer(ham, dtype=np.float32).astype(np.float64)
    for kat, lst in kaynaklar.items():
        for s in lst:
            if s["dosya"] == ad + ".mp3": kullanilan.append(s)
    return x


def zarf(x, ms=5):
    n = max(1, int(SR * ms / 1000)); return np.convolve(np.abs(x), np.ones(n) / n, mode="same")


def baslangiclar(x, esik=0.35, ara=0.12):
    z = zarf(x, 3); tepe = z.max() or 1; i = 0; sonuc = []
    while i < len(z):
        if z[i] > esik * tepe:
            sonuc.append(i); i += int(ara * SR)
        else: i += 1
    return sonuc


def kes(x, bas, uzun, sonda=0.08):
    b = max(0, bas - int(0.012 * SR)); y = x[b:b + int(uzun * SR)].copy()
    n = int(sonda * SR); n = min(n, len(y)); y[-n:] *= np.linspace(1, 0, n) ** 2
    y[:int(0.002 * SR)] *= np.linspace(0, 1, int(0.002 * SR))
    return y


def yaz(ad, y, tepe_db=-1.0):
    y = np.nan_to_num(y); m = np.max(np.abs(y)) or 1; y = y / m * (10 ** (tepe_db / 20))
    wavfile.write(os.path.join(HEDEF, ad + ".wav"), SR, (y * 32767).astype(np.int16)); print("SES", ad, f"{len(y) / SR:.2f}s")


def yanki(x, sure=0.7, karisim=0.22):
    rng = np.random.default_rng(3); n = int(sure * SR)
    ir = rng.standard_normal(n) * np.exp(-np.arange(n) / SR / (sure / 6)); b, a = signal.butter(2, 3200 / (SR / 2)); ir = signal.lfilter(b, a, ir)
    ir[:int(0.006 * SR)] = 0; ir /= np.sqrt(np.sum(ir ** 2))
    return x + signal.fftconvolve(x, ir)[:len(x)] * karisim


def tek_atis(ad, kaynak, kac=2, uzun=1.4, ara=0.35):
    """Ayrı atışları bul (yankıdaki tepeler yeni atış sayılmaz) ve her birini kuyruğuyla kes."""
    x = oku(kaynak); b = baslangiclar(x, 0.45, ara)
    for i in range(min(kac, len(b))):
        kalan = ((b[i + 1] if i + 1 < len(b) else len(x)) - b[i]) / SR
        u = max(0.3, min(uzun, kalan))
        yaz(f"{ad}_{i}", yanki(kes(x, b[i], u, min(0.25, u * 0.4))))


def dongu(ad, kaynak, sure, bindir=0.6, bas=1.0):
    x = oku(kaynak); x = x[int(bas * SR):int((bas + sure + bindir) * SR)]
    n = int(bindir * SR); a = x[:n] * np.linspace(0, 1, n); y = x[n:].copy(); y[-n:] = y[-n:] * np.linspace(1, 0, n) + a
    yaz(ad, y, -6)


# silahlar
tek_atis("tabanca", "tabanca_0", 1); tek_atis("tabanca9mm", "tabanca2_1", 2)
tek_atis("tufek", "tufek_0", 1, 1.2); tek_atis("tufek_seri", "tufek_1", 2, 0.5, 0.09)
x = oku("makineli_0"); yaz("makineli_seri", yanki(kes(x, baslangiclar(x, 0.4)[0], min(1.6, len(x) / SR - 0.05), 0.15)))
tek_atis("pompali", "pompali_3", 1, 1.6); tek_atis("pompali2", "pompali_1", 1, 1.6)
tek_atis("uzak_atis", "uzak_atis_0", 2, 1.6)
tek_atis("susturuculu", "tabanca_3", 1, 0.7)
# mekanik
for ad, kay, u in [("kovan", "kovan_1", 1.0), ("kovan2", "kovan_0", 1.0), ("sarjor", "sarjor_0", 2.6), ("pompa", "pompali_pompa_0", 0.8),
                   ("bicak_savur", "bicak_0", 0.6), ("bicak_saplama", "bicak_vurus_1", 0.7), ("isabet_et", "isabet_0", 0.45),
                   ("kapi_gicirti", "kapi_0", 1.6), ("dusme", "dusme_1", 1.5), ("telsiz", "telsiz_0", 3.0), ("kulak_cinlama", "kulak_cinlama_0", 3.0)]:
    x = oku(kay); b = baslangiclar(x, 0.2); yaz(ad, kes(x, b[0] if b else 0, u, 0.15), -2)
# adımlar: bot kaydını tek tek adımlara böl
for kay, on in [("adim_bot_1", "adim_bot"), ("adim_beton_1", "adim_yol")]:
    x = oku(kay); b = baslangiclar(x, 0.3, 0.28)
    for i, bb in enumerate(b[:6]): yaz(f"{on}_{i}", kes(x, bb, 0.32, 0.1), -3)
# döngüler
dongu("ortam_dongu", "ortam_0", 14, 0.8, 2.0); dongu("floresan_dongu", "floresan_1", 8, 0.6, 0.5); dongu("nefes_dongu", "nefes_1", 4, 0.4, 0.2)

with open(os.path.join(HEDEF, "KAYNAKLAR.md"), "w") as f:
    f.write("# Gerçek kayıt sesler (Freesound, CC0 1.0 – kamu malı)\n\nTüm kayıtlar Freesound'da CC0 lisanslıdır (sayfada doğrulandı). Kesme, yankı ve normalize bu projede yapıldı.\n\n")
    gor = set()
    for s in kullanilan:
        if s["url"] in gor: continue
        gor.add(s["url"]); f.write(f"- {s['baslik'].replace('Freesound - ', '')} – {s['url']}\n")
print("TAMAM", len(gor), "kaynak")
