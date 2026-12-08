"""Prolog ek savaş replikleri (kullanıcının ElevenLabs kayıtları) → kısa sözler, temiz (yankı oyunda mekâna göre eklenir).
Kayıtlarda numaralar ("B_K01:", "B alt tire M01") ve bazen açıklamalar/anlamlar da okunmuş: her numaranın altındaki kelimelerden
beklenen metne en çok benzeyen pencere seçilir; sözsüz sesler (inleme, ölüm, ağlama) ses olaylarından alınır.
Çıktı: Assets/Vanta/Ses/Prolog/Savas/<id>[_<ses>].ogg + savas_replik.json (id, kim, ses, dosya, süre, tr)
python3 savas_kayit_kes.py <klasör>"""
import difflib, json, os, re, subprocess, sys, unicodedata

K = sys.argv[1]
HEDEF = "/home/user/Hasan/bodycam/Assets/Vanta/Ses/Prolog/Savas/"; os.makedirs(HEDEF, exist_ok=True)
SR = 48000
# id → (beklenen okunuş, altyazı)  ; boş okunuş = sözsüz ses
B = {
    "b_d01": ("Kıpırdama", "Kıpırdama!"), "b_d02": ("Silahı bırak Bırak dedim", "Silahı bırak! Bırak dedim!"), "b_d03": ("Yere yat yere", "Yere yat! Yere!"),
    "b_d04": ("Ellerini göster", "Ellerini göster!"), "b_d05": ("Olduğun yerde kal", "Olduğun yerde kal!"), "b_d06": ("Temas", "Temas!"),
    "b_d07": ("Şarjör", "Şarjör!"), "b_d08": ("Temiz", "Temiz."), "b_d09": ("", ""), "b_d10": ("", ""), "b_d11": ("", ""),
    "b_m01": ("Temas önde", "Temas! Önde!"), "b_m02": ("Sağda", "Sağda!"), "b_m03": ("Solda", "Solda!"), "b_m04": ("Çatıda yukarıda", "Çatıda! Yukarıda!"),
    "b_m05": ("Siper al", "Siper al!"), "b_m06": ("Başını eğ mijo", "Başını eğ, mijo!"), "b_m07": ("Şarjör değiştiriyorum kolla beni", "Şarjör değiştiriyorum, kolla beni!"),
    "b_m08": ("Biri düştü", "Biri düştü."), "b_m09": ("Temiz ilerle", "Temiz. İlerle."), "b_m10": ("İyi iş", "İyi iş."),
    "b_m11": ("Benimle kal Deniz", "Benimle kal, Deniz."), "b_m12": ("Bu taraftan", "Bu taraftan."), "b_m13": ("Geride kalma mijo", "Geride kalma, mijo!"),
    "b_m14": ("Ne bekliyorsun vakit yok", "Ne bekliyorsun? Vakit yok."), "b_m15": ("Yanlış yön buraya Deniz", "Yanlış yön. Buraya, Deniz!"),
    "b_m16": ("Vuruldun mu iyi misin", "Vuruldun mu? İyi misin?"), "b_m17": ("Ah iyiyim iyiyim devam", "Ah! İyiyim... iyiyim. Devam!"),
    "b_m18": ("Ateşi kes sivil", "Ateşi kes! Sivil!"),
    "b_p01": ("Konvoyu görüyorum yolunuz açık", "Konvoyu görüyorum. Yolunuz açık."), "b_p02": ("Otuz saniye", "Otuz saniye!"), "b_p03": ("On beş saniye Reyes", "On beş saniye, Reyes!"),
    "b_k01": ("Hunak hunak", "Orada! Orada!"), "b_k02": ("Irmi irmi", "Ateş et!"), "b_k03": ("Ghattini", "Beni kolla!"), "b_k04": ("Taqaddam taqaddam", "İlerle!"),
    "b_k05": ("Jnood jnood ijaw", "Askerler geldi!"), "b_k06": ("Wein rah", "Nereye gitti?"), "b_k07": ("Inssabet", "Vuruldum!"), "b_k08": ("", ""), "b_k09": ("", ""),
    "b_k10": ("Bisura", "Çabuk!"),
    "b_y01": ("La la ana madani", "Hayır! Hayır! Ben sivilim!"), "b_y02": ("La tirmi la tirmi", "Ateş etme... ateş etme!"), "b_y03": ("Ma indi silah wallah", "Silahım yok... yemin ederim..."),
    "b_y04": ("", ""),
    "b_e01": ("Gott sei Dank sonunda", "Gott sei Dank... Sonunda..."), "b_e02": ("Şükürler olsun yürüyebilirim yürüyebilirim", "Şükürler olsun... Yürüyebilirim, yürüyebilirim."),
    "b_e03": ("Dios mío hızlı olun lütfen", "Dios mío... Hızlı olun, lütfen!"), "b_e04": ("Geliyorum geliyorum", "Geliyorum, geliyorum!"),
}
KIM = {"d": "DENIZ", "m": "MARCUS", "p": "PILOT", "k": "MILIS", "y": "KOYLU", "e": "YARDIM"}
# dosya → (ses etiketi, hangi kümeler)
DOSYA = {"deniz": ("", "d"), "marcus": ("", "m"), "pilot": ("", "p"), "milis_haytham": ("h", "ky"), "milis_abdullah": ("a", "k"), "yardim": ("", "e")}


def sade(t):
    t = unicodedata.normalize("NFKD", t.lower()); t = "".join(c for c in t if not unicodedata.combining(c))
    return re.sub(r"[^a-z0-9ıçğöşü ]", "", t.replace("ı", "i"))


def kimlik(tokens, i):
    """i. tokenda bir numara başlıyorsa (id, atlanacak token sayısı); "B_K01:" / "B alt tire M01" / "B_D01."."""
    t = tokens[i]["text"]
    m = re.match(r"^B[_\-]?([A-Za-z])(\d\d)\W*$", t)
    if m: return f"b_{m.group(1).lower()}{m.group(2)}", 1
    if t.strip(".,:").upper() == "B" and i + 3 < len(tokens) and tokens[i + 1]["text"].lower().startswith("alt") and tokens[i + 2]["text"].lower().startswith("tire"):
        m = re.match(r"^([A-Za-z])(\d\d)\W*$", tokens[i + 3]["text"])
        if m: return f"b_{m.group(1).lower()}{m.group(2)}", 4
    return None, 0


cikti = []
for dosya, (etiket, kumeler) in DOSYA.items():
    d = json.load(open(os.path.join(K, dosya + ".json"), encoding="utf-8"))
    tk = [x for x in d["words"] if x["type"] != "spacing"]
    isaret = []   # (token indeksi, id, atla)
    i = 0
    while i < len(tk):
        rid, n = kimlik(tk, i)
        if rid: isaret.append((i, rid, n)); i += n
        else: i += 1
    for j, (i, rid, n) in enumerate(isaret):
        if rid not in B or rid[2] not in kumeler: continue
        son = isaret[j + 1][0] if j + 1 < len(isaret) else len(tk)
        grup = tk[i + n:son]
        bek = B[rid][0]
        if not bek:   # sözsüz: ilk ses olayı
            olay = [x for x in grup if x["type"] == "audio_event"]
            if not olay: print("  sözsüz yok:", rid, dosya); continue
            sec = [olay[0]]
        else:
            kel = [x for x in grup if x["type"] == "word"]; nb = len(bek.split())
            en, sec = -1, None
            for L in range(max(1, nb - 1), nb + 2):
                for a in range(0, max(1, len(kel) - L + 1)):
                    p = kel[a:a + L]; o = difflib.SequenceMatcher(None, sade(" ".join(x["text"] for x in p)), sade(bek)).ratio()
                    if o > en: en, sec = o, p
            if not sec or en < 0.45: print(f"  eşleşmedi: {rid} {dosya} ({en:.2f})"); continue
            # pencerenin içine/hemen sonrasına düşen ses olayı (iç çekiş, inilti) da alınsın
            ic = [x for x in grup if x["type"] == "audio_event" and sec[0]["start"] <= x["start"] <= sec[-1]["end"] + 0.3]
            sec = sorted(sec + ic, key=lambda x: x["start"])
        bas = max(tk[i + n - 1]["end"] + 0.06, sec[0]["start"] - 0.12)
        bit = sec[-1]["end"] + 0.3
        if son < len(tk): bit = min(bit, tk[son]["start"] - 0.06)
        ad = rid + (f"_{etiket}" if etiket and rid[2] == "k" else "")
        cik = os.path.join(HEDEF, ad + ".ogg")
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-ss", f"{bas:.3f}", "-to", f"{bit:.3f}", "-i", os.path.join(K, dosya + ".mp3"),
                        "-af", "afade=t=in:d=0.06:curve=qsin,areverse,afade=t=in:d=0.2:curve=exp,areverse,highpass=f=80,loudnorm=I=-17:TP=-1.5:LRA=9",
                        "-ac", "1", "-ar", str(SR), "-c:a", "libvorbis", "-q:a", "6", cik], check=True)
        sure = float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", cik], capture_output=True, text=True).stdout)
        cikti.append(dict(id=rid, kim=KIM[rid[2]], ses=etiket, dosya=ad, sure=round(sure, 2), tr=B[rid][1]))
        print(f"{ad:10s} {sure:4.2f} sn | {' '.join(x['text'] for x in sec)}")

json.dump(cikti, open(os.path.join(HEDEF, "savas_replik.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
eksik = sorted(set(B) - {c["id"] for c in cikti})
print(f"\n{len(cikti)} dosya, {len({c['id'] for c in cikti})}/{len(B)} söz; eksik: {eksik}")
