#!/usr/bin/env python3
"""Vuruş hissi sesleri: yüzeye göre mermi isabeti, et/kafa, cam kırılma, ses hızını aşan mermi çatlaması, inleme, kalp atışı,
fizik nesnesi çarpmaları, boş tık / mekanizma ve atışın iç/dış mekân yankı kuyrukları (Freesound CC0 + sentez).
Çıktı: Assets/Bodycam/Ses/Gercek/Resources/VurusSes (çalışma anında Resources.Load ile yüklenir).
Kullanım: python3 Araclar/vurus_sesler.py <indirilen_klasor>   (klasörde <id>.mp3 + kaynaklar.json)"""
import os, subprocess, sys
import numpy as np
from scipy import signal
from scipy.io import wavfile

SR = 48000
KAYNAK = sys.argv[1]
KOK = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Bodycam", "Ses", "Gercek")
HEDEF = os.path.join(KOK, "Resources", "VurusSes")
os.makedirs(HEDEF, exist_ok=True)
rng = np.random.default_rng(11)


def oku(ad):
    yol = os.path.join(KAYNAK, f"{ad}.mp3") if isinstance(ad, int) else ad
    ham = subprocess.run(["ffmpeg", "-v", "error", "-i", yol, "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True).stdout
    return np.frombuffer(ham, dtype=np.float32).astype(np.float64)


def zarf(x, ms=5):
    n = max(1, int(SR * ms / 1000)); return np.convolve(np.abs(x), np.ones(n) / n, mode="same")


def baslangiclar(x, esik=0.3, ara=0.15):
    z = zarf(x, 3); tepe = z.max() or 1; i = 0; s = []
    while i < len(z):
        if z[i] > esik * tepe: s.append(i); i += int(ara * SR)
        else: i += 1
    return s


def kes(x, bas, uzun, sonda=0.06, giris=0.002):
    b = max(0, int(bas)); y = x[b:b + int(uzun * SR)].copy()
    n = min(int(sonda * SR), len(y)); y[-n:] *= np.linspace(1, 0, n) ** 2
    g = int(giris * SR); y[:g] *= np.linspace(0, 1, g)
    return y


def bas_kes(x, uzun, esik=0.25, once=0.004, sonda=0.08):
    z = zarf(x, 3); b = int(np.argmax(z > esik * z.max())) - int(once * SR); return kes(x, b, uzun, sonda)


def perde(x, p):   # basit yeniden örnekleme (perde ve süre birlikte)
    return signal.resample(x, int(len(x) / p))


def alcak(x, f, d=4): b, a = signal.butter(d, f / (SR / 2)); return signal.lfilter(b, a, x)
def yuksek(x, f, d=4): b, a = signal.butter(d, f / (SR / 2), "high"); return signal.lfilter(b, a, x)


def yaz(ad, y, tepe_db=-1.0):
    y = np.nan_to_num(y); m = np.max(np.abs(y)) or 1; y = y / m * (10 ** (tepe_db / 20))
    wavfile.write(os.path.join(HEDEF, ad + ".wav"), SR, (y * 32767).astype(np.int16)); print("SES", ad, f"{len(y) / SR:.2f}s")


# ---------- et / kafa ----------
x = oku(423301); s = baslangiclar(x, 0.35, 0.3)
for i, b in enumerate(s[:3]): yaz(f"et_{i}", kes(x, b - int(0.003 * SR), 0.45, 0.2), -1 - i)
yaz("kafa_0", bas_kes(oku(511194), 0.7, sonda=0.3))
yaz("kafa_1", bas_kes(oku(660769), 0.45, sonda=0.2), -2)
# ---------- yüzeyler ----------
b = bas_kes(oku(321478), 0.6, sonda=0.3); yaz("beton_0", b); yaz("beton_1", perde(b, 1.15), -2)
t = bas_kes(oku(789388), 0.7, sonda=0.3); yaz("toprak_0", t); yaz("toprak_1", perde(t, 0.88), -2)
yaz("metal_0", bas_kes(oku(406562), 0.6, sonda=0.3)); yaz("metal_1", bas_kes(oku(410364), 0.4, sonda=0.2), -2)
w = bas_kes(oku(218460), 0.3, sonda=0.12); yaz("ahsap_0", w); yaz("ahsap_1", perde(w, 0.82), -2)
yaz("cam_0", bas_kes(oku(406261), 0.9, sonda=0.4))
yaz("cam_kir_0", bas_kes(oku(233605), 1.0, sonda=0.3)); yaz("cam_kir_1", bas_kes(oku(560768), 0.65, sonda=0.25))
# ---------- mermi çatlaması: kayıt + sentez N dalgası (ses hızını aşan merminin şok dalgası) ----------
yaz("crack_0", bas_kes(oku(386854), 0.35, sonda=0.2))
n = int(0.0006 * SR); nd = np.linspace(1, -1, n); y = np.concatenate([np.zeros(10), nd, np.zeros(int(0.25 * SR))])
y = y + signal.fftconvolve(y, rng.standard_normal(int(0.2 * SR)) * np.exp(-np.arange(int(0.2 * SR)) / (0.03 * SR)))[:len(y)] * 0.05
yaz("crack_1", yuksek(y, 400, 2), -2)
# ---------- inleme / acı ----------
x = oku(257706); s = baslangiclar(x, 0.25, 0.9)
for i, b in enumerate(s[:2]): yaz(f"inleme_{i}", kes(x, b - int(0.05 * SR), 1.6, 0.5, 0.04), -4)
x = oku(103072); yaz("inleme_2", bas_kes(x, 1.9, 0.15, 0.05, 0.5), -4)
x = oku(166944); s = baslangiclar(x, 0.3, 0.7)
for i, b in enumerate(s[:3]): yaz(f"inleme_{3 + i}", kes(x, b - int(0.04 * SR), 0.9, 0.3, 0.03), -4)
# ---------- kalp atışı (tek "küt-küt") ----------
x = oku(332820); s = baslangiclar(x, 0.4, 0.5)
k = kes(x, s[2] - int(0.02 * SR), 0.62, 0.15, 0.005); yaz("kalp_0", alcak(k, 400, 2), -2)
# ---------- fizik nesnesi çarpmaları ----------
yaz("carp_ahsap_0", bas_kes(oku(471156), 0.6, sonda=0.25)); yaz("carp_ahsap_1", bas_kes(oku(210443), 1.0, sonda=0.4))
yaz("carp_karton_0", bas_kes(oku(346169), 0.6, sonda=0.3))
yaz("carp_sise_0", bas_kes(oku(506913), 0.45, sonda=0.2))
yaz("carp_plastik_0", bas_kes(oku(446632), 0.5, sonda=0.25)); yaz("carp_plastik_1", bas_kes(oku(151466), 0.6, sonda=0.3))
m = bas_kes(oku(410364), 0.4, sonda=0.2); yaz("carp_metal_0", alcak(perde(m, 0.7), 2500), -2)
# ---------- boş tık, atış mekanizması (yakın "klik") ----------
d = bas_kes(oku(725402), 0.35, sonda=0.15); yaz("bos_tik", d, -3)
yaz("mekanik_0", yuksek(bas_kes(oku(725402), 0.12, sonda=0.06), 1500), -6)
yaz("mekanik_1", yuksek(perde(bas_kes(oku(725402), 0.12, sonda=0.06), 1.25), 1800), -6)
# ---------- atış yankı kuyrukları (yalnız ıslak kısım) ----------
atis = bas_kes(oku(os.path.join(KOK, "tabanca9mm_0.wav")), 0.25, sonda=0.1)
def oda(sure, erken, kesim):
    nn = int(sure * SR); ir = rng.standard_normal(nn) * np.exp(-np.arange(nn) / SR / (sure / 6.5))
    for tt, g in erken: ir[int(tt * SR)] += g * 25
    ir = alcak(ir, kesim, 2); ir[:int(0.004 * SR)] = 0; return ir / np.sqrt(np.sum(ir ** 2))
for i, (sure, erken) in enumerate([(0.9, [(0.007, 1), (0.013, 0.8), (0.021, 0.6)]), (1.3, [(0.011, 1), (0.019, 0.7), (0.033, 0.5)])]):
    yaz(f"kuyruk_ic_{i}", signal.fftconvolve(atis, oda(sure, erken, 3800))[:int((sure + 0.2) * SR)], -6)
for i, gec in enumerate([(0.21, 0.47, 0.83), (0.34, 0.66, 1.1)]):
    y = np.zeros(int(2.6 * SR)); a = alcak(atis, 1400)
    for j, tt in enumerate(gec): o = int(tt * SR); y[o:o + len(a)] += a * (0.8 ** j)
    w = signal.fftconvolve(alcak(atis, 900), oda(2.2, [], 1200))[:len(y)]; y[:len(w)] += w * 0.6
    y[:int(0.12 * SR)] *= np.linspace(0, 1, int(0.12 * SR)); yaz(f"kuyruk_dis_{i}", alcak(y, 2500), -6)

# ---------- gece baskını: ahşap zemin adımı + gıcırtı, ağır kapı tekmesi, susturuculu atış ----------
if os.path.exists(os.path.join(KAYNAK, "119914.mp3")):
    for i, sid in enumerate([646696, 506665, 572645]): yaz(f"gicirti_{i}", bas_kes(oku(sid), 0.8, 0.15, sonda=0.3, once=0.03), -4)
    x = oku(119914); s = baslangiclar(x, 0.3, 0.3)
    for i, b in enumerate(s[:6]): yaz(f"adim_ahsap_{i}", kes(x, b - int(0.01 * SR), 0.32, 0.12), -3)
    yaz("tekme_kapi_0", bas_kes(oku(452609), 1.2, sonda=0.5)); yaz("tekme_kapi_1", bas_kes(oku(411694), 0.6, sonda=0.25))
sus = bas_kes(oku(os.path.join(KOK, "susturuculu_0.wav")), 0.45, sonda=0.2)
yaz("sus_tabanca_0", sus); yaz("sus_tabanca_1", perde(sus, 1.06), -1.5)
t = perde(sus, 0.8); yaz("sus_tufek_0", t + 0.25 * alcak(t, 300)); yaz("sus_tufek_1", perde(sus, 0.86), -1)

# ---------- referans ölçümüne göre (CoD MW 2019 gece baskını, realism) ----------
# susturuculu tekil atış: tok, spektral merkez 1–2 kHz, −20 dB'e 150–460 ms, tiz çatlama az
def bant(x, a, b, d=2): bb, aa = signal.butter(d, [a / (SR / 2), b / (SR / 2)], "band"); return signal.lfilter(bb, aa, x)
def kisa_oda(x, sure=0.35, karisim=0.18):
    nn = int(sure * SR); ir = rng.standard_normal(nn) * np.exp(-np.arange(nn) / SR / (sure / 6)); ir = alcak(ir, 2500, 2); ir[:int(0.005 * SR)] = 0
    ir /= np.sqrt(np.sum(ir ** 2)); y = np.concatenate([x, np.zeros(nn)]); return y + signal.fftconvolve(y, ir)[:len(y)] * karisim
def tok(x, govde_hz=180, govde=0.6):
    y = alcak(x, 2200, 2) * 0.8 + alcak(x, 900, 2) * 0.5
    n = int(0.09 * SR); t = np.arange(n) / SR; g = np.sin(2 * np.pi * govde_hz * t * (1 - t * 2)) * np.exp(-t / 0.025)   # namlu gövdesi "küt"
    y[:n] += g * govde * np.max(np.abs(y)); return y
for ad, p, ghz in [("sus_tabanca_0", 1.0, 200), ("sus_tabanca_1", 1.06, 210), ("sus_tufek_0", 0.82, 150), ("sus_tufek_1", 0.88, 165)]:
    yaz(ad, kisa_oda(tok(perde(sus, p), ghz)), -1)
m = bas_kes(oku(725402), 0.14, sonda=0.06)
yaz("sus_mekanik_0", bant(perde(m, 0.8), 600, 3000), -4); yaz("sus_mekanik_1", bant(perde(m, 0.7), 500, 2600), -4)
# patlama / flaş / kapı kırma: alçak gövde (0,2–0,7 kHz), ≈2 sn sönüm
def govdeli(x, kesim, sure, karisim):
    nn = int(sure * SR); ir = rng.standard_normal(nn) * np.exp(-np.arange(nn) / SR / (sure / 6.9)); ir = alcak(ir, kesim, 2); ir[:int(0.01 * SR)] = 0
    ir /= np.sqrt(np.sum(ir ** 2)); y = alcak(np.concatenate([x, np.zeros(nn)]), kesim, 4); return y + signal.fftconvolve(y, ir)[:len(y)] * karisim
yaz("patlama_govde_0", govdeli(bas_kes(oku(os.path.join(KOK, "patlama_1.wav")), 1.4, sonda=0.6), 650, 2.4, 0.8))
yaz("patlama_govde_1", govdeli(bas_kes(oku(os.path.join(KOK, "patlama_0.wav")), 1.4, sonda=0.6), 600, 2.4, 0.8))
yaz("flas_govde_0", govdeli(bas_kes(oku(os.path.join(KOK, "flas_1.wav")), 1.2, sonda=0.5), 800, 2.2, 0.7))
if os.path.exists(os.path.join(KAYNAK, "452609.mp3")):
    yaz("kapi_kir_0", govdeli(bas_kes(oku(452609), 1.0, sonda=0.4), 700, 2.0, 0.6))
    yaz("kapi_kir_1", govdeli(bas_kes(oku(os.path.join(KOK, "kapi_tekme_0.wav")), 0.9, sonda=0.4), 700, 2.0, 0.6))
    # ahşap zemin: adım ve gıcırtı ağırlığı 120–400 Hz
    x = oku(119914); s = baslangiclar(x, 0.3, 0.3)
    for i, b in enumerate(s[:6]): yaz(f"adim_ahsap_{i}", yuksek(alcak(kes(x, b - int(0.01 * SR), 0.32, 0.12), 700, 2), 70, 2), -3)
    for i, sid in enumerate([646696, 506665, 572645]): yaz(f"gicirti_{i}", yuksek(alcak(bas_kes(oku(sid), 0.8, 0.15, sonda=0.3, once=0.03), 420, 2), 90, 2), -4)
