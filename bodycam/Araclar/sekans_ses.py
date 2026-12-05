#!/usr/bin/env python3
"""Bodycam sekansının sesini Unity'nin yazdığı olay listesinden sentezler (tamamen yordamsal, dış örnek yok).

Kullanım: python3 Araclar/sekans_ses.py Logs/sekans_olaylar.txt SURE_SN cikis.wav

Katmanlar: oda uğultusu + mikrofon cızırtısı, floresan vızıltısı (koridorda), bot adımları (karo/beton/merdiven),
kıyafet hışırtısı, teçhizat şıngırtısı, nefes, telsiz cızırtısı, tabanca atışı (aşırı yüklenen mikrofon + oda yankısı),
kovan çınlaması, şarjör çıkarma/düşme/takma, sürgü bırakma. Sonunda göğüs kamerası mikrofonu: bant sınırı + sıkıştırma + kırpma.
"""
import sys
import numpy as np
from scipy import signal

SR = 48000
rng = np.random.default_rng(1147)


def gurultu(n):
    return rng.standard_normal(n)


def bant(x, f1, f2, derece=2):
    b, a = signal.butter(derece, [f1 / (SR / 2), min(f2 / (SR / 2), 0.99)], "band")
    return signal.lfilter(b, a, x)


def alcak(x, f, derece=2):
    b, a = signal.butter(derece, f / (SR / 2), "low")
    return signal.lfilter(b, a, x)


def yuksek(x, f, derece=2):
    b, a = signal.butter(derece, f / (SR / 2), "high")
    return signal.lfilter(b, a, x)


def zarf(n, atak, sonum):
    t = np.arange(n) / SR
    return np.minimum(1, t / max(atak, 1e-4)) * np.exp(-t / sonum)


def ekle(iz, t, ses, kazanc=1.0):
    i = int(t * SR)
    if i >= len(iz) or i + len(ses) <= 0:
        return
    j = min(len(iz), i + len(ses))
    iz[max(i, 0):j] += ses[max(0, -i):j - i] * kazanc


def yanki(x, sure=0.9, karisim=0.35, parlak=3500):
    n = int(sure * SR)
    ir = gurultu(n) * np.exp(-np.arange(n) / SR / (sure / 6.0))
    ir = alcak(ir, parlak)
    ir[: int(0.004 * SR)] = 0
    ir /= np.sqrt(np.sum(ir ** 2))
    islak = signal.fftconvolve(x, ir)[: len(x)]
    return x + islak * karisim


# ---------------- tekil sesler ----------------
def adim(zemin, hiz):
    n = int(0.22 * SR)
    topuk = bant(gurultu(n), 90, 900) * zarf(n, 0.001, 0.018)
    taban = bant(gurultu(n), 600, 5000) * zarf(n, 0.002, 0.03)
    taban = np.roll(taban, int(0.045 * SR)); taban[: int(0.045 * SR)] = 0
    gum = np.sin(2 * np.pi * (70 if zemin == "merdiven" else 95) * np.arange(n) / SR) * zarf(n, 0.001, 0.035)
    renk = {"karo": (0.8, 1.0, 0.25), "beton": (1.0, 0.7, 0.3), "merdiven": (1.1, 0.6, 0.7)}[zemin]
    s = topuk * renk[0] + taban * renk[1] * 0.6 + gum * renk[2]
    # teçhizat (kelepçe, anahtar, telsiz klipsi) şıngırtısı
    if rng.random() < 0.7:
        m = int(0.12 * SR); tt = np.arange(m) / SR
        sing = sum(np.sin(2 * np.pi * f * tt + rng.random() * 6) for f in rng.uniform(3500, 9000, 3)) * zarf(m, 0.0005, 0.012)
        s[: m] += sing * 0.05 * rng.uniform(0.4, 1.0)
    return s * (0.35 + 0.25 * min(hiz, 2.0)) * rng.uniform(0.8, 1.1)


def atis():
    n = int(1.6 * SR); t = np.arange(n) / SR
    catlak = gurultu(n) * zarf(n, 0.0002, 0.0025) * 3.0
    govde = bant(gurultu(n), 150, 3500) * zarf(n, 0.0005, 0.045) * 2.2
    gumbur = np.sin(2 * np.pi * (60 + 90 * np.exp(-t / 0.02)) * t) * zarf(n, 0.0008, 0.08) * 2.5
    mekanik = bant(gurultu(n), 2000, 9000) * zarf(n, 0.0005, 0.008) * 0.6
    mekanik = np.roll(mekanik, int(0.035 * SR)); mekanik[: int(0.035 * SR)] = 0      # sürgü gidip geliyor
    s = catlak + govde + gumbur + mekanik
    s = yanki(s, 1.3, 0.9, 2800)                                                         # beton salon
    return s


def uzak_atis():
    """8 m ötedeki tabanca: daha az kırpılma, daha çok oda yankısı, kısık tiz."""
    s = atis()
    s = alcak(s, 5000) * 0.75
    return yanki(s, 1.4, 1.2, 2200)


def dusme():
    """Vücut betona düşer: diz, kalça, sırt (üç gümbürtü) + kıyafet hışırtısı; tabanca betona çarpıp kayar."""
    n = int(2.0 * SR); s = np.zeros(n)
    for t0, g in ((0.42, 0.9), (0.62, 1.4), (0.80, 1.0), (0.95, 0.4)):
        m = int(0.25 * SR); tt = np.arange(m) / SR
        gum = alcak(gurultu(m), 260) * zarf(m, 0.002, 0.05) * 3 + np.sin(2 * np.pi * 55 * tt) * zarf(m, 0.003, 0.07)
        ekle(s, t0, gum * g)
    ekle(s, 0.35, bant(gurultu(int(0.6 * SR)), 600, 4000) * np.hanning(int(0.6 * SR)) * 0.25)
    for t0, g in ((0.55, 1.0), (0.68, 0.5), (0.74, 0.3)):
        m = int(0.12 * SR); tt = np.arange(m) / SR
        tak = (bant(gurultu(m), 1500, 9000) * zarf(m, 0.0005, 0.01) + np.sin(2 * np.pi * 2300 * tt) * zarf(m, 0.0005, 0.03) * 0.4)
        ekle(s, t0, tak * g * 0.9)
    ekle(s, 0.78, bant(gurultu(int(0.35 * SR)), 2000, 8000) * zarf(int(0.35 * SR), 0.01, 0.12) * 0.15)   # kayma
    return yanki(s, 0.9, 0.4)


def kapi_sesi():
    """Eski ahşap kapı: menteşe gıcırtısı (perdesi kayan rezonans) + kasaya çarpma."""
    n = int(1.4 * SR); t = np.arange(n) / SR
    perde = 380 + 260 * np.sin(np.pi * np.clip(t / 0.9, 0, 1)) + 40 * np.sin(2 * np.pi * 7 * t)
    gicir = signal.sawtooth(2 * np.pi * np.cumsum(perde) / SR, 0.3) * np.clip(t / 0.05, 0, 1) * np.clip((0.95 - t) / 0.2, 0, 1)
    gicir = bant(gicir, 500, 3500) * 0.18 * (1 + 0.5 * np.sin(2 * np.pi * 23 * t))
    itme = alcak(gurultu(int(0.2 * SR)), 300) * zarf(int(0.2 * SR), 0.003, 0.05) * 1.4
    s = gicir.copy(); s[:len(itme)] += itme
    carp = (alcak(gurultu(int(0.3 * SR)), 500) * zarf(int(0.3 * SR), 0.002, 0.06) * 1.2)
    i = int(0.92 * SR); s[i:i + len(carp)] += carp[: n - i]
    return yanki(s, 1.0, 0.5)


def kovan(gecikme):
    n = int(0.9 * SR); tt = np.arange(n) / SR; s = np.zeros(n)
    for k in range(rng.integers(2, 4)):
        bas = gecikme * 0 + k * rng.uniform(0.07, 0.16)
        m = int(0.15 * SR); t2 = np.arange(m) / SR
        ping = sum(np.sin(2 * np.pi * f * t2) * a for f, a in ((rng.uniform(4800, 5600), 1), (rng.uniform(7600, 8900), 0.6), (rng.uniform(11000, 12500), 0.3)))
        ping *= zarf(m, 0.0003, 0.03 / (k + 1)) * (0.5 / (k + 1))
        i = int(bas * SR); s[i:i + m] += ping[: max(0, min(m, n - i))]
    return s


def klik(f1=1500, f2=7000, sonum=0.006, guc=1.0):
    n = int(0.08 * SR)
    return bant(gurultu(n), f1, f2) * zarf(n, 0.0002, sonum) * guc


def sarjor_tam(L):
    """Tam (boş) şarjör değişimi: çıkar, düşer, kemerden yenisi, tak, sürgü bırak."""
    n = int((L + 0.8) * SR); s = np.zeros(n)
    ekle(s, 0.18 * L, klik(1200, 6000, 0.008, 1.4))                                       # şarjör düğmesi
    dus = bant(gurultu(int(0.25 * SR)), 300, 6000) * zarf(int(0.25 * SR), 0.001, 0.02)
    ekle(s, 0.18 * L + 0.42, dus * 1.2); ekle(s, 0.18 * L + 0.52, dus * 0.4)               # yere çarpar, sekip durur
    hisirti = bant(gurultu(int(0.5 * SR)), 800, 5000) * np.hanning(int(0.5 * SR))
    ekle(s, 0.30 * L, hisirti * 0.25)                                                      # kemer çantası
    ekle(s, 0.58 * L, klik(900, 5000, 0.012, 1.8))                                         # yeni şarjör oturur
    ekle(s, 0.58 * L + 0.012, klik(3000, 9000, 0.004, 0.8))
    ekle(s, 0.80 * L, klik(500, 7000, 0.02, 2.4))                                          # sürgü ileri: metal "çak"
    ekle(s, 0.80 * L + 0.01, alcak(gurultu(int(0.06 * SR)), 400) * zarf(int(0.06 * SR), 0.001, 0.015) * 2)
    return yanki(s, 0.8, 0.3)


def telsiz(sure):
    n = int(sure * SR); t = np.arange(n) / SR
    cizir = bant(gurultu(n), 400, 3200) * 0.25
    # anlaşılmaz konuşma: hece ritminde perde ve formant oynayan vızıltı
    hece = (np.sin(2 * np.pi * 4.3 * t + np.sin(2 * np.pi * 1.1 * t) * 2) > -0.2).astype(float)
    hece = alcak(hece, 30)
    perde = 120 + 25 * np.sin(2 * np.pi * 0.7 * t) + 15 * np.sin(2 * np.pi * 3.1 * t)
    ses = signal.sawtooth(2 * np.pi * np.cumsum(perde) / SR)
    ses = bant(ses, 500, 2200) * hece * 0.9
    s = cizir + ses
    s = np.tanh(s * 3) * 0.35
    s *= np.minimum(1, np.minimum(t / 0.01, (sure - t) / 0.01))
    bip = np.sin(2 * np.pi * 1750 * np.arange(int(0.07 * SR)) / SR) * 0.15
    s = np.concatenate([bip, s, np.zeros(int(0.03 * SR)), bant(gurultu(int(0.09 * SR)), 300, 4000) * 0.3])
    return s


# ---------------- seslendirme (Piper TTS, bkz. Ses/KAYNAKLAR.md) ----------------
import os
SES_DIZIN = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Ses")


def replik(ad, hiz=1.0):
    from scipy.io import wavfile
    sr, x = wavfile.read(os.path.join(SES_DIZIN, ad + ".wav"))
    x = x.astype(np.float64) / 32768.0
    if x.ndim > 1: x = x.mean(1)
    i = np.where(np.abs(x) > 0.02)[0]
    if len(i): x = x[max(0, i[0] - 200): i[-1] + 2000]          # baş/son sessizliği kırp
    up, down = int(SR / hiz), sr                                  # hız < 1: daha kalın ve yavaş (başka konuşmacı)
    from math import gcd
    g = gcd(up, down)
    return signal.resample_poly(x, up // g, down // g)


def bagir(ad):
    """Polisin kendi sesi, göğüs mikrofonuna çok yakın: yüksek, kırpılan, yakın plan."""
    x = replik(ad, 1.04)
    x = bant(x, 140, 7000) * 5.0
    x = np.tanh(x) * 0.8
    return yanki(x, 0.7, 0.25)


def konus(ad):
    """Polis omuz telsizine konuşuyor: normal seviye, yakın."""
    x = replik(ad, 1.0)
    x = bant(x, 120, 7500) * 2.2
    return np.tanh(x) * 0.6


def merkez(ad):
    """Merkezin cevabı telsizden: dar bant, bozulma, cızırtı, açılış/kapanış sinyali."""
    x = replik(ad, 0.9)
    x = bant(x, 450, 2800, 3) * 4
    x = np.tanh(x) * 0.35 + bant(gurultu(len(x)), 500, 3500) * 0.03
    bip = np.sin(2 * np.pi * 1750 * np.arange(int(0.08 * SR)) / SR) * 0.12
    kap = bant(gurultu(int(0.12 * SR)), 300, 4000) * 0.25
    return np.concatenate([bip, np.zeros(int(0.05 * SR)), x, kap])


REPLIKLER = [(1.2, "konus", "telsiz_giris"), (23.35, "bagir", "bagir_polis"), (26.95, "bagir", "bagir_dur"), (28.7, "konus", "telsiz_ates"),
             (32.2, "bagir", "bagir_kipirdama"), (34.3, "konus", "telsiz_ambulans"), (37.8, "merkez", "merkez_cevap")]


# ---------------- miks ----------------
def main():
    olay_dosya, sure, cikis = sys.argv[1], float(sys.argv[2]), sys.argv[3]
    N = int(sure * SR); t = np.arange(N) / SR
    iz = np.zeros(N)

    # ortam: oda uğultusu, uzak trafik, mikrofon cızırtısı
    iz += alcak(gurultu(N), 180) * 0.05 + bant(gurultu(N), 2000, 12000) * 0.006
    iz += alcak(gurultu(N), 60, 1) * 0.03 * (1 + 0.5 * np.sin(2 * np.pi * 0.05 * t))
    # floresan vızıltısı: koridorda (≈8-19 s) en güçlü, atölyede azalır
    vz = sum(np.sin(2 * np.pi * 100 * k * t) / k for k in (1, 2, 3, 5, 7)) * 0.02
    vz_zarf = np.interp(t, [0, 7, 9, 17, 20, 40, sure], [0.05, 0.1, 1.0, 1.0, 0.35, 0.2, 0.1])
    iz += vz * vz_zarf * (1 + 0.3 * alcak(gurultu(N), 8))

    hareket = np.zeros(N)
    atis_zamanlari = []
    for satir in open(olay_dosya):
        p = satir.split()
        if len(p) < 2:
            continue
        zt, tur = float(p[0]), p[1]
        if tur == "adim":
            ekle(iz, zt, adim(p[2], float(p[3])), 0.55)
            ekle(hareket, zt - 0.1, np.hanning(int(0.4 * SR)))
        elif tur == "ates":
            ekle(iz, zt, atis(), 1.0); atis_zamanlari.append(zt)
            ekle(iz, zt + rng.uniform(0.45, 0.6), kovan(0), 0.8)
        elif tur == "supheli_ates":
            ekle(iz, zt, uzak_atis(), 0.9); atis_zamanlari.append(zt)
        elif tur == "kapi":
            ekle(iz, zt, kapi_sesi(), 0.8)
        elif tur == "uzak_adim":
            mes = float(p[2]) if len(p) > 2 else 8.0
            a = adim("beton", 2.2); a = yanki(alcak(a, 2500), 0.8, 0.8)
            ekle(iz, zt, a, 1.6 / max(mes, 1.5))
        elif tur == "vurus":
            ekle(iz, zt, dusme(), 0.9)
        elif tur == "sarjor_tam":
            L = float(p[2]) if len(p) > 2 else 2.6
            ekle(iz, zt, sarjor_tam(L))

    # kıyafet hışırtısı (yürürken)
    hisirti = bant(gurultu(N), 700, 4500) * 0.05
    iz += hisirti * np.clip(alcak(hareket, 4), 0, 1)

    # nefes: sakin, atıştan sonra hızlı ve derin
    hizlanma = np.zeros(N)
    for a in atis_zamanlari:
        hizlanma += np.clip((t - a) / 0.5, 0, 1) * np.exp(-np.clip(t - a, 0, None) / 9)
    hizlanma = np.clip(hizlanma, 0, 1)
    faz = np.cumsum(2 * np.pi * (0.28 + 0.32 * hizlanma) / SR)
    nefes = bant(gurultu(N), 300, 2500) * (np.clip(np.sin(faz), 0, 1) ** 2 * 0.6 + np.clip(-np.sin(faz), 0, 1) ** 3 * 0.35)
    iz += nefes * (0.02 + 0.05 * hizlanma)

    # telsiz arka plan konuşmaları (anlaşılmaz) + replikler
    for zt, s in ((5.6, 2.0), (14.8, 1.6)):
        ekle(iz, zt, telsiz(s), 0.5)
    for zt, tur, ad in REPLIKLER:
        if zt < sure:
            ses = {"bagir": bagir, "konus": konus, "merkez": merkez}[tur](ad)
            ekle(iz, zt, ses, {"bagir": 0.9, "konus": 0.55, "merkez": 0.9}[tur])

    # yakın atış sonrası: mikrofon/kulak 1,5 sn boğulur (tizler kesilir), ince çınlama sönerek kalır
    polis_atis = [float(l.split()[0]) for l in open(olay_dosya) if len(l.split()) > 1 and l.split()[1] == "ates"]
    if polis_atis:
        a0 = polis_atis[0]
        bogul = np.clip((t - a0) / 0.05, 0, 1) * np.exp(-np.clip(t - a0, 0, None) / 1.6)
        bogul = np.clip(bogul, 0, 0.85)
        iz = iz * (1 - bogul) + alcak(iz, 900) * bogul
        cin = np.sin(2 * np.pi * 3850 * t) * 0.025 * np.clip((t - a0) / 0.1, 0, 1) * np.exp(-np.clip(t - a0, 0, None) / 2.4) * (t > a0)
        iz += cin

    # göğüs kamerası mikrofonu: bant sınırı, aşırı yükte kırpma, sıkıştırma
    iz = bant(iz, 110, 9500, 3)
    iz = np.tanh(iz * 1.8) / np.tanh(1.8)
    seviye = np.sqrt(np.clip(alcak(iz ** 2, 6), 0, None) + 1e-8)
    iz = iz * (np.maximum(seviye, 0.12) / 0.12) ** -0.45      # yumuşak sıkıştırma (eşik üstü ~2:1)
    iz = np.nan_to_num(iz) * 1.3
    iz = np.clip(iz * 0.9, -0.98, 0.98)
    from scipy.io import wavfile
    wavfile.write(cikis, SR, (np.stack([iz, iz], 1) * 32767).astype(np.int16))
    print("SES", cikis, f"{sure:.1f}s", "atis", len(atis_zamanlari))


if __name__ == "__main__":
    main()
