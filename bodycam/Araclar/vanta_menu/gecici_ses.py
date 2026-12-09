"""Açılış sorgusu için GEÇİCİ seslendirme (Piper TTS, tr_TR-dfki): her replik ayrı WAV + zarf (ağız hareketi için) → JSON.
Sorgucu: daha kalın ve yavaş; Deniz: yorgun, alçak. Gerçek ses oyuncusu kayıtları gelince aynı dosya adlarıyla değiştirilir.
python3 gecici_ses.py"""
import json, subprocess, wave, os, numpy as np
KOK = "/home/user/Hasan/bodycam/"; OUT = KOK + "Assets/Vanta/Ses/Acilis/"; MODEL = "/tmp/claude-0/-home-user-Hasan/57397860-458e-5bcc-8acd-174b221836c9/scratchpad/piper/tr_TR-dfki-medium.onnx"
REPLIK = [("S", 21.5, "Adınız."), ("D", 23.0, "Deniz Aksoy."), ("S", 25.0, "Çağrı adınız."), ("D", 27.4, "Dusty."),
          ("S", 30.3, "Ekibinizden kimse hayatta değil, Bay Aksoy."), ("S", 34.1, "Ve hepsinin dosyasında sizin imzanız var."),
          ("D", 37.6, "O imzaları ben atmadım."), ("S", 39.8, "O halde anlatın. Her şey nerede başladı?"),
          ("D", 44.2, "Bir kum fırtınasında."), ("D", 46.3, "Bana bu adı veren adam... beni orada kurtardı.")]
FILTRE = {"S": "asetrate=22050*0.86,aresample=48000,atempo=1.08,lowpass=f=6500,equalizer=f=150:t=q:w=1:g=4",
          "D": "asetrate=22050*0.95,aresample=48000,atempo=0.98,lowpass=f=7000"}
kayit = []
for i, (kim, bas, metin) in enumerate(REPLIK):
    ham = f"/tmp/replik_{i}.wav"; yol = OUT + f"replik_{i:02d}_{kim}.wav"
    subprocess.run(["python3", "-m", "piper", "-m", MODEL, "-f", ham, "--length-scale", "1.12" if kim == "S" else "1.05", "--", metin], check=True, capture_output=True)
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", ham, "-af", FILTRE[kim], "-ac", "1", yol], check=True)
    with wave.open(yol) as w: sr = w.getframerate(); x = np.frombuffer(w.readframes(w.getnframes()), np.int16).astype(np.float32) / 32768
    adim = sr // 24; zarf = [float(np.sqrt((x[j:j + adim] ** 2).mean())) for j in range(0, len(x), adim)]
    m = max(zarf) or 1; zarf = [round(z / m, 3) for z in zarf]
    kayit.append({"kim": kim, "bas": bas, "sure": round(len(x) / sr, 2), "metin": metin, "dosya": os.path.basename(yol), "zarf24": zarf})
    print(kim, bas, round(len(x) / sr, 2), metin)
json.dump(kayit, open(OUT + "replikler.json", "w"), ensure_ascii=False, indent=0)
