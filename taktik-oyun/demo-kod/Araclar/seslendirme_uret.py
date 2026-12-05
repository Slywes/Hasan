#!/usr/bin/env python3
"""
İstanbul Gölgeleri · geçici seslendirme üreticisi (v1.5)

Koddaki bütün senaryo repliklerini toplar ve her biri için Resources/Ses/{özet}.ogg üretir.
Özet, oyundaki VoiceOver.Key ile birebir aynıdır: "konuşmacı|metin" UTF-8 baytlarının 32 bit FNV-1a'sı.

Toplanan kalıplar:
  StoryLine("Konuşmacı", "metin" ...)            · sahneler, kulak misafiri (boş konuşmacı → MuhafizA/MuhafizB sırayla)
  Line("Konuşmacı", "metin" ...) / Say(...)      · bölüm içi fısıltılar
  speakers = new[] {...}, lines = new[] {...}   · açılış sinematikleri
  speaker = "Konuşmacı", text = "metin"          · kapanış slaytları
Anlatıcı (boş konuşmacı) seslendirilmez.

Ses: Piper tr_TR-dfki-medium (erkek) + ffmpeg rubberband ile karakter başına perde/tını. GEÇİCİDİR:
model lisansı CC BY-NC-SA 4.0, ticari sürümde gerçek oyuncu ya da lisanslı TTS ile değiştirilecek.

Kullanım:  python3 seslendirme_uret.py --model /yol/tr_TR-dfki-medium.onnx [--hepsi]
"""
import argparse, hashlib, os, re, subprocess, sys, tempfile, wave

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
GAME = os.path.join(ROOT, "_IstanbulGolgeleri")
SCRIPTS = os.path.join(GAME, "Scripts")
OUT = os.path.join(GAME, "Resources", "Ses")

STR = r'"((?:[^"\\]|\\.)*)"'

def unescape(s):
    return re.sub(r'\\(.)', lambda m: {'n': '\n', 't': '\t'}.get(m.group(1), m.group(1)), s)

def key(speaker, text):
    h = 2166136261
    for b in (speaker + "|" + text).encode("utf-8"):
        h ^= b
        h = (h * 16777619) & 0xFFFFFFFF
    return "%08x" % h

def collect():
    lines = {}
    def add(spk, txt):
        if spk and txt.strip():
            lines[key(spk, txt)] = (spk, txt)
    for root, _, files in os.walk(SCRIPTS):
        for f in files:
            if not f.endswith(".cs"):
                continue
            src = open(os.path.join(root, f), encoding="utf-8").read()
            # kulak misafiri blokları: boş konuşmacılar sırayla iki muhafız
            for blk in re.finditer(r'\.lines\s*=\s*new List<StoryLine>\s*\{(.*?)\};', src, re.S):
                i = 0
                for m in re.finditer(r'StoryLine\(\s*' + STR + r'\s*,\s*' + STR, blk.group(1)):
                    spk = unescape(m.group(1)); txt = unescape(m.group(2))
                    add(spk if spk else ("MuhafizA" if i % 2 == 0 else "MuhafizB"), txt)
                    i += 1
            for m in re.finditer(r'StoryLine\(\s*' + STR + r'\s*,\s*' + STR, src):
                add(unescape(m.group(1)), unescape(m.group(2)))
            for m in re.finditer(r'\b(?:Line|Say)\(\s*' + STR + r'\s*,\s*' + STR, src):
                add(unescape(m.group(1)), unescape(m.group(2)))
            for m in re.finditer(r'speakers\s*=\s*new\[\]\s*\{(.*?)\}\s*,\s*lines\s*=\s*new\[\]\s*\{(.*?)\}\s*\}', src, re.S):
                spks = [unescape(x) for x in re.findall(STR, m.group(1))]
                txts = [unescape(x) for x in re.findall(STR, m.group(2))]
                for i, t in enumerate(txts):
                    add(spks[i] if i < len(spks) else "", t)
            for m in re.finditer(r'speaker\s*=\s*' + STR + r'\s*,\s*text\s*=\s*' + STR, src):
                add(unescape(m.group(1)), unescape(m.group(2)))
            # v1.7: ortam olayları (muhafız satırları MuhafizA sesiyle)
            for m in re.finditer(r'who\s*=\s*' + STR + r'\s*,\s*display\s*=\s*' + STR + r'\s*,\s*text\s*=\s*' + STR, src):
                who = unescape(m.group(1))
                add("MuhafizA" if who.startswith("guard:") else who, unescape(m.group(3)))
            # v1.7: Leyla'nın yüksek sesle okuduğu notlar
            for m in re.finditer(r'readAloud\s*=\s*' + STR, src):
                add("Leyla", unescape(m.group(1)))
            for m in re.finditer(r'\bNote\(w,(.*?)\);', src, re.S):
                strs = re.findall(STR, m.group(1))
                if len(strs) >= 3:
                    add("Leyla", unescape(strs[-1]))
    return lines

# Karakter sesleri: piper konuşma hızı (length_scale, büyük = yavaş), perde (yarım ton), tını kayması (yarım ton)
VOICES = {
    "Haldun":          dict(ls=1.08, pitch=-3.0, formant=-1.0),
    "Yüzbaşı Haldun":  dict(ls=1.00, pitch=-2.0, formant=-0.5),
    "Hilmi":           dict(ls=1.15, pitch=-1.0, formant=-0.5),
    "Leyla":           dict(ls=0.98, pitch=+7.0, formant=+3.0),
    "Selim":           dict(ls=0.92, pitch=+3.0, formant=+1.5),
    "Hasan":           dict(ls=1.05, pitch=-2.0, formant=0.0),
    "Çavuş Hasan":     dict(ls=1.02, pitch=-1.5, formant=0.0),
    "Nuri Baba":       dict(ls=1.22, pitch=-4.0, formant=-1.5),
    "Yorgo":           dict(ls=1.04, pitch=-0.5, formant=+0.5),
    "Crane":           dict(ls=1.10, pitch=-2.5, formant=-0.5),
    "MuhafizA":        dict(ls=1.00, pitch=-1.0, formant=0.0),
    "Kadın":           dict(ls=1.08, pitch=+5.5, formant=+2.5),
    "Tutuklu":         dict(ls=1.06, pitch=-2.0, formant=-0.5),
    "MuhafizB":        dict(ls=0.95, pitch=+1.5, formant=+0.5),
}
DEFAULT = dict(ls=1.0, pitch=0.0, formant=0.0)

def speak_text(spk, txt):
    t = txt.strip()
    if t.startswith("(") and t.endswith(")"):
        t = t[1:-1]                      # iç ses: parantez okunmaz
    t = re.sub(r'\([^)]*\)', '', t)       # sahne notları okunmaz
    return t.replace('"', '').replace('…', '...').strip()

def synth(model, spk, txt, dst):
    v = VOICES.get(spk, DEFAULT)
    with tempfile.TemporaryDirectory() as td:
        raw = os.path.join(td, "raw.wav")
        p = subprocess.run([sys.executable, "-m", "piper", "-m", model, "-f", raw, "--length-scale", str(v["ls"])],
                           input=speak_text(spk, txt).encode("utf-8"), capture_output=True)
        if p.returncode != 0 or not os.path.exists(raw):
            raise RuntimeError(p.stderr.decode("utf-8", "ignore")[-400:])
        with wave.open(raw) as w:
            sr = w.getframerate()
        f = 2 ** (v["formant"] / 12.0)            # tını: örnekleme hızıyla birlikte kaydır
        rest = 2 ** ((v["pitch"] - v["formant"]) / 12.0)  # kalan perde: tınıyı koruyarak
        chain = []
        if abs(v["formant"]) > 0.01:
            chain += ["asetrate=%d" % int(sr * f), "aresample=%d" % sr, "atempo=%.5f" % (1.0 / f)]
        if abs(rest - 1.0) > 0.001:
            chain += ["rubberband=pitch=%.5f:formant=preserved" % rest]
        chain += ["highpass=f=70", "loudnorm=I=-18:TP=-2:LRA=11", "apad=pad_dur=0.15"]
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", raw, "-af", ",".join(chain),
                        "-ac", "1", "-ar", "22050", "-c:a", "libvorbis", "-q:a", "3", dst], check=True)

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--model", required=True)
    ap.add_argument("--hepsi", action="store_true", help="var olanları da yeniden üret")
    a = ap.parse_args()
    os.makedirs(OUT, exist_ok=True)
    lines = collect()
    keep = set()
    made = 0
    for k, (spk, txt) in sorted(lines.items(), key=lambda kv: (kv[1][0], kv[1][1])):
        if not speak_text(spk, txt):
            continue
        dst = os.path.join(OUT, k + ".ogg")
        keep.add(k)
        if os.path.exists(dst) and not a.hepsi:
            continue
        synth(a.model, spk, txt, dst)
        made += 1
    # artık kullanılmayan sesleri sil (.meta ile birlikte)
    removed = 0
    for f in os.listdir(OUT):
        base = f.split(".")[0]
        if f.endswith(".ogg") and base not in keep:
            os.remove(os.path.join(OUT, f)); removed += 1
            m = os.path.join(OUT, f + ".meta")
            if os.path.exists(m): os.remove(m)
    with open(os.path.join(OUT, "_liste.txt"), "w", encoding="utf-8") as fp:
        fp.write("# Geçici seslendirme listesi (Piper tr_TR-dfki-medium, CC BY-NC-SA 4.0: ticari sürümde değiştirilecek)\n")
        for k, (spk, txt) in sorted(lines.items(), key=lambda kv: (kv[1][0], kv[1][1])):
            if k in keep:
                fp.write("%s\t%s\t%s\n" % (k, spk, txt.replace("\n", " ")))
    print("replik: %d · üretilen: %d · silinen: %d" % (len(keep), made, removed))

if __name__ == "__main__":
    main()
