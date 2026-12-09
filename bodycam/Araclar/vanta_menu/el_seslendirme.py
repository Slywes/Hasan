"""ElevenLabs (eleven_v3, İngilizce) ile sinematik seslendirmesi. Anahtar: oturumun geçici klasöründeki .el_key (repoya girmez).
Sesler (kullanıcı seçimi): Kenan=George, Sorgucu=Eric, Deniz=Callum, Marcus=Charlie, Leo=Will, Selin=Lily.
python3 el_seslendirme.py brifing|sorgu"""
import sys, json, os, urllib.request, subprocess, wave
import numpy as np
SAHNE = sys.argv[1]
KEY = open("/tmp/claude-0/-home-user-Hasan/57397860-458e-5bcc-8acd-174b221836c9/scratchpad/.el_key").read().strip()
KOK = "/home/user/Hasan/bodycam/"
SES = {"KENAN": "JBFqnCBsd6RMkjVDRZzb", "S": "cjVigY5qzO86Huf0OWal", "D": "N2lVS1w4EtoT3dr4eOWO", "MARCUS": "IKne3meq5aSn9XLyUdCD",
       "LEO": "bIHbv24MWmeRgasZH58o", "SELİN": "pFZP5JQG7iQjIQuC4Bku"}
REPLIK = {
 "brifing": [("LEO", "[playful] No milk for Hex, black for Pilgrim... and three sugars for Anchor."),
             ("SELİN", "[dry, sarcastic] Three? Marcus... your heart."),
             ("MARCUS", "[chuckles warmly] My heart's been in this job for fourteen years."),
             ("KENAN", "[serious, deliberate] Akçalı district. Sedir Street, number fourteen."),
             ("KENAN", "[grave] For seven months, that house has been cooking half the synthetic product on the west side of the city."),
             ("KENAN", "[tense, lowering voice] Tonight, a big shipment moves out. [pause] The source is solid. It came from above."),
             ("SELİN", "[suspicious] \"Above\"... meaning who, sir?"),
             ("KENAN", "[cold, firm] Above is where you don't need to ask, Arıkan.")],
 "sorgu":   [("S", "[cold, flat] Your name."), ("D", "[tired, hoarse] Deniz Aksoy."), ("S", "[measured] Call sign."), ("D", "[quietly] Dusty."),
             ("S", "[cold, measured] No one on your team is alive, Mr. Aksoy."), ("S", "[leaning in, quiet] And your signature is on every one of their files."),
             ("D", "[tired, restrained anger] I didn't sign those."), ("S", "[calm] Then tell me. [pause] Where did it all begin?"),
             ("D", "[distant, haunted] In a sandstorm."), ("D", "[emotional, quiet] The man who gave me that name... saved my life out there.")]}
OUT = KOK + ("Assets/Vanta/Ses/Brifing/" if SAHNE == "brifing" else "Assets/Vanta/Ses/Acilis/")
kayit = []
for i, (kim, metin) in enumerate(REPLIK[SAHNE]):
    ad = (f"brifing_{i:02d}_{kim.lower().replace('i̇', 'i')}" if SAHNE == "brifing" else f"replik_{i:02d}_{kim}")
    mp3 = OUT + ad + ".mp3"; wav = OUT + ad + ".wav"
    if not os.path.exists(mp3):
        req = urllib.request.Request(f"https://api.elevenlabs.io/v1/text-to-speech/{SES[kim]}?output_format=mp3_44100_128", method="POST",
              data=json.dumps({"text": metin, "model_id": "eleven_v3", "language_code": "en"}).encode(), headers={"xi-api-key": KEY, "Content-Type": "application/json"})
        open(mp3, "wb").write(urllib.request.urlopen(req, timeout=120).read())
    # baş/son sessizliği kırp, 48 kHz mono WAV
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", mp3, "-af", "silenceremove=start_periods=1:start_threshold=-45dB,areverse,silenceremove=start_periods=1:start_threshold=-45dB,areverse",
                    "-ac", "1", "-ar", "48000", wav], check=True)
    with wave.open(wav) as w: sr = w.getframerate(); x = np.frombuffer(w.readframes(w.getnframes()), np.int16).astype(np.float32) / 32768
    adim = sr // 24; zarf = [float(np.sqrt((x[j:j + adim] ** 2).mean())) for j in range(0, len(x), adim)]; m = max(zarf) or 1
    kayit.append({"kim": kim, "sure": round(len(x) / sr, 2), "metin": metin.split("] ", 1)[-1] if "]" in metin else metin, "dosya": os.path.basename(wav), "zarf24": [round(z / m, 3) for z in zarf]})
    print(kim, round(len(x) / sr, 2), metin)
json.dump(kayit, open(OUT + ("brifing_en.json" if SAHNE == "brifing" else "replikler_en.json"), "w"), ensure_ascii=False, indent=0)
