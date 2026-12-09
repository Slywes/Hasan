"""Prolog seslendirmesi (kullanıcının ElevenLabs kayıtları) → replik replik kesim.
Her karakter tek dosyada okunmuş; replik numaraları ("P1_01:") ve bölüm başlıkları ("P2 köy girişi") da sesli. ElevenLabs Scribe kelime zaman
damgalarıyla: numaradan sonraki ilk kelimeden, bir sonraki numara/başlıktan önceki son kelimeye kadar kesilir (başlıklar ve numaralar ayıklanır).
Çıktı: Assets/Vanta/Ses/Prolog/Replik/<id>.ogg (geçici TTS seslerinin yerine) + prolog_replik.json altyazıları okunan metne göre.
python3 prolog_kayit_kes.py <klasör: marcus/deniz/pilot/bianchi .mp3 + .json>"""
import json, os, re, subprocess, sys

K = sys.argv[1]
HEDEF = "/home/user/Hasan/bodycam/Assets/Vanta/Ses/Prolog/Replik/"
# okunan (kayıttaki) Türkçe metin — altyazı bununla güncellenir
TR = {
    "p1_01": "Saat kurmak... Bunu en son dedemin yaptığını görmüştüm.", "p1_02": "Babamındı. Pil istemiyor. Kimseye de muhtaç değil.",
    "p1_03": "Senin gibi. Dosyanda öyle yazıyor: \"Takım oyuncusu değil.\"", "p1_04": "Dosyada başka ne yazıyor?",
    "p1_05": "Bugün geçersen VANTA'dasın. Geçemezsen... ordu seni geri alır, merak etme, mijo.",
    "p1_06": "İki dakika. Köy görüşte. Kum fırtınası yirmi dakikada üstümüzde.",
    "p1_07": "Dinleyin. Yardım kuruluşundan dört kişi, caminin bodrumunda. Milis köyü sabaha kadar tutuyor. Gireriz, alırız, çıkarız. Kimse kahraman olmuyor bugün.",
    "p1_08": "Sen benim solumdasın. Ben ne görürsem, sen de onu görüyorsun.",
    "p2_01": "Alçak dur. Duvarın arkası. Sol köşeye eğil... bak.", "p2_02": "İyi. Şimdi gördüğünü söyle.",
    "p2_03": "Pazar yerinde iki silahlı. Arabanın arkasında.", "p2_04": "Benim işaretimle. Üç... iki... bir... Şimdi!",
    "p2_05": "İşaret dedim! Dios... iyi atıştı ama.", "p2_06": "Temiz. İlerle. Batıdaki ara sokaklar. Solumda kal.",
    "p3_01": "Yere yat! Ellerini göster! Ellerini göster!", "p3_02": "Herkes düşman değil. Unutma bunu. Bu işte en zor kısım bu.",
    "p3_03": "Sen ne yaptın?! O bir çocuktu! ¿Qué hiciste?!", "p3_04": "Cami ileride. Önce avlu, sonra bodrum merdiveni.",
    "p4_01": "Bodrum. Yavaş. Önce kapı, sonra oda.", "p4_02": "Madonna... Sizi... sizi kim gönderdi?",
    "p4_03": "Size gelen tek telefondan biz çıktık, doktor. Yürüyebiliyor musunuz?", "p4_04": "Grazie... grazie... Yürüyebilirim.",
    "p5_01": "Konvoy hareket ediyor! Doktorun yanında kal! Helikopter üç yüz metre ileride!", "p5_02": "Fırtına üstümde, kırk saniyeden fazla bekleyemem!",
    "p6_01": "Reyes, kalkıyorum! Emir bu!", "p6_02": "Bir dakika ver bana.", "p6_03": "Bir dakikan yok!", "p6_04": "O zaman yarım dakika. ¡Ándale!",
    "p6_05": "Dosyanda takım oyuncusu değil yazıyordu. Şimdi bir takımın var. İster misin, istemez misin... hermano.",
    "p7_01": "Saatin durdu. Sen durmadın.", "p7_02": "Neden geri döndün? Emir vardı.",
    "p7_03": "Emirler insanlar için. İnsanlar emirler için değil. Bundan sonra arkanı ben kollarım.", "p7_04": "Allah kahretsin.",
    "p7_05": "Şuna bak. Seni o kumun içinden ben çıkardım. Bundan sonra adın bu: Dusty. İtiraz eden olursa bana gelsin.",
    "p7_06": "O çocuğu unutma. Ben hiçbirini unutmadım.",
}
# ---- mekân akustiği: her repliğin geçtiği yer (konvolüsyon yankısı + ton)
import numpy as np, wave
SR = 48000
def ir_yaz(ad, sure, cozulme, erken, renk_lp, tohum):
    """sentetik oda tepkisi: erken yansımalar (ms, kazanç) + üstel sönen gürültü kuyruğu, alçak geçirgen"""
    r = np.random.default_rng(tohum); n = int(sure * SR); t = np.arange(n) / SR
    x = r.standard_normal(n) * np.exp(-t / cozulme) * 0.35
    a = np.exp(-2 * np.pi * renk_lp / SR); y = np.zeros(n); onceki = 0.0
    for i in range(n): onceki = (1 - a) * x[i] + a * onceki; y[i] = onceki
    y[:int(0.004 * SR)] *= np.linspace(0, 1, int(0.004 * SR))
    for ms, g in erken:
        k = int(ms / 1000 * SR)
        if k < n: y[k] += g
    y[0] = 1.0; y /= np.abs(y).max()
    yol = os.path.join(K, ad + ".wav")
    with wave.open(yol, "wb") as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((y * 32767).astype(np.int16).tobytes())
    return yol
IR = {
    "kabin":  ir_yaz("ir_kabin", 0.35, 0.06, [(3.5, 0.5), (7, 0.35), (11, 0.25)], 5200, 1),             # dar metal kabin: çok kısa, yoğun
    "acik":   ir_yaz("ir_acik", 0.6, 0.09, [(18, 0.18), (41, 0.12), (77, 0.06)], 7000, 2),               # açık köy: kerpiç duvardan seyrek yansıma
    "bodrum": ir_yaz("ir_bodrum", 1.3, 0.32, [(9, 0.5), (17, 0.42), (26, 0.3), (38, 0.25)], 4200, 3),     # taş bodrum: yoğun, uzun, boğuk
    "firtina": ir_yaz("ir_firtina", 0.5, 0.12, [(25, 0.1)], 3000, 4),                                       # rüzgârın yuttuğu açık alan
}
# (mekân, kuru:ıslak, ek süzgeç) — p6 Marcus: patlama sonrası sersemlik (boğuk, uzak)
ORTAM = {"p1": ("kabin", "1:0.45", "highpass=f=140,equalizer=f=2200:t=q:w=1:g=3"),
         "p7": ("kabin", "1:0.4", "highpass=f=120,equalizer=f=2000:t=q:w=1:g=2"),
         "p2": ("acik", "1:0.22", "highpass=f=80"), "p3": ("acik", "1:0.22", "highpass=f=80"),
         "p4": ("bodrum", "1:0.7", "lowpass=f=7500"),
         "p5": ("firtina", "1:0.5", "highpass=f=180,lowpass=f=5200"),
         "p6": ("acik", "1:0.6", "lowpass=f=1400,highpass=f=90")}
TELSIZ = {"p1_06", "p5_02", "p6_01", "p6_03"}   # pilot: oyun telsiz süzgeci ekler → temiz

NO = re.compile(r"^P(\d)_?(\d\d)\W*$", re.I)        # "P1_01:" / "P1_01." / "P101"
BASLIK = re.compile(r"^P\d\W*$", re.I)               # "P2" (bölüm başlığı)

bulunan = {}
for kim in ("marcus", "deniz", "pilot", "bianchi"):
    d = json.load(open(os.path.join(K, kim + ".json"), encoding="utf-8"))
    w = [x for x in d["words"] if x["type"] != "spacing"]
    sinir = [i for i, x in enumerate(w) if NO.match(x["text"]) or BASLIK.match(x["text"])]
    for j, i in enumerate(sinir):
        m = NO.match(w[i]["text"])
        if not m: continue
        rid = f"p{m.group(1)}_{m.group(2)}"
        son = sinir[j + 1] if j + 1 < len(sinir) else len(w)
        grup = w[i + 1:son]
        # okunan karakter açıklaması değil: grup boşsa atla
        if not grup: continue
        # doğal başlangıç/bitiş: önde nefes payı (önceki numara okumasına taşmadan), sonda kuyruk payı
        bas = max(w[i]["end"] + 0.08, grup[0]["start"] - 0.28, 0.0)
        bit = grup[-1]["end"] + 0.45
        if son < len(w): bit = min(bit, w[son]["start"] - 0.08)
        cik = os.path.join(HEDEF, rid + ".ogg"); ham = os.path.join(K, rid + "_ham.wav")
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-ss", f"{bas:.3f}", "-to", f"{bit:.3f}", "-i", os.path.join(K, kim + ".mp3"),
                        "-af", "afade=t=in:d=0.12:curve=qsin,areverse,afade=t=in:d=0.35:curve=exp,areverse,highpass=f=70", "-ac", "1", "-ar", str(SR), ham], check=True)
        o = ORTAM.get(rid[:2])
        if o and rid not in TELSIZ:
            mekan, karisim, suz = o; kuru, islak = karisim.split(":")
            # kuyruk kesilmesin diye sona sessizlik ekle; kuru + konvolüsyon yankısı; mekân tonu; ses seviyesi
            fc = (f"[0:a]apad=pad_dur=0.8[k];[k]asplit=2[a][b];[b][1:a]afir=dry=0:wet=1[y];[a][y]amix=inputs=2:weights={kuru} {islak}:normalize=0,"
                  f"{suz},areverse,silenceremove=start_periods=1:start_threshold=-58dB:start_silence=0.3,areverse,loudnorm=I=-16:TP=-1.5:LRA=11[c]")
            subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", ham, "-i", IR[mekan], "-filter_complex", fc, "-map", "[c]",
                            "-ac", "1", "-ar", str(SR), "-c:a", "libvorbis", "-q:a", "6", cik], check=True)
        else:
            subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", ham, "-af", "loudnorm=I=-16:TP=-1.5:LRA=11", "-ac", "1", "-ar", str(SR),
                            "-c:a", "libvorbis", "-q:a", "6", cik], check=True)
        os.remove(ham)
        sure = float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", cik], capture_output=True, text=True).stdout)
        bulunan[rid] = round(sure, 2)
        print(f"{rid} {kim:8s} [{(ORTAM.get(rid[:2]) or ('-',))[0] if rid not in TELSIZ else 'telsiz'}] {bas:6.2f}-{bit:6.2f} {sure:5.2f} sn | {' '.join(x['text'] for x in grup)}")

js = os.path.join(HEDEF, "prolog_replik.json"); L = json.load(open(js, encoding="utf-8"))
for r in L:
    if r["id"] in bulunan: r["sure"] = bulunan[r["id"]]
    if r["id"] in TR: r["tr"] = TR[r["id"]]
json.dump(L, open(js, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
eksik = [r["id"] for r in L if r["id"] not in bulunan]
print(f"\n{len(bulunan)} replik kesildi; eksik: {eksik}")
