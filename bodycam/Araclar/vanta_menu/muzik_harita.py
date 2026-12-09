"""Müzik vuruş/bölüm haritası: tempo, vuruş zamanları (ızgara), güçlü vuruşlar ve bölüm değişimleri → JSON.
python3 muzik_harita.py <muzik.mp3> <cikti.json>"""
import sys, json, subprocess, numpy as np
f, out = sys.argv[1], sys.argv[2]; SR = 22050
x = np.frombuffer(subprocess.run(["ffmpeg", "-v", "error", "-i", f, "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True).stdout, np.float32)
hop = 128; n = 2048; fps = SR / hop
fr = np.lib.stride_tricks.sliding_window_view(x, n)[::hop] * np.hanning(n); S = np.abs(np.fft.rfft(fr, axis=1)); fq = np.fft.rfftfreq(n, 1 / SR)
L = np.log1p(S); o = np.maximum(0, np.diff(L, axis=0)).sum(1); o = np.r_[0, o]
ok = np.maximum(0, np.diff(L[:, (fq > 30) & (fq < 150)], axis=0)).sum(1); ok = np.r_[0, ok]
# tempo: 60–180 aralığında otokorelasyon, sonra ızgara fazını en iyi oturan konuma kaydır
oc = o - o.mean(); ac = np.correlate(oc, oc, "full")[len(oc) - 1:]; lag = np.arange(len(ac)) / fps
bpm_ad = 60 / np.maximum(lag, 1e-9); m = (bpm_ad > 60) & (bpm_ad < 180); per = lag[np.argmax(np.where(m, ac, -1e9))]
bpm = 60 / per
# ince ayar: ±%2 periyot ve faz araması
best = (-1, per, 0)
for p in np.linspace(per * 0.98, per * 1.02, 81):
    for ph in np.linspace(0, p, 64, endpoint=False):
        idx = ((np.arange(ph, len(x) / SR, p)) * fps).astype(int); idx = idx[idx < len(o)]
        sc = o[idx].mean()
        if sc > best[0]: best = (sc, p, ph)
_, per, ph = best; bpm = 60 / per
vurus = list(np.round(np.arange(ph, len(x) / SR, per), 3))
# bölümler: 2 sn pencerede enerji + bas; büyük sıçramalar = bölüm değişimi
w = int(fps); en = np.array([L[i:i + w].sum() for i in range(0, len(L) - w, w // 2)]); en = (en - en.min()) / (np.ptp(en) + 1e-9)
fark = np.diff(en); bolum = [round(float((i + 1) * 0.5), 1) for i in np.where(np.abs(fark) > 0.18)[0]]
guclu = [round(float(i / fps), 3) for i in np.argsort(ok)[::-1][:40]]; guclu.sort()
json.dump({"bpm": round(bpm, 2), "vurus_sn": float(per), "faz": round(float(ph), 3), "vuruslar": vurus, "bolum_degisimi": bolum, "guclu_bas": guclu, "sure": round(len(x) / SR, 2)},
          open(out, "w"), indent=0)
print("bpm", round(bpm, 2), "faz", round(ph, 3), "bölüm değişimleri", bolum)
