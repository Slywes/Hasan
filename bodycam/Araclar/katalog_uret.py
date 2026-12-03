#!/usr/bin/env python3
"""Baskın görev hikâyeleri.md -> GorevKatalogu.cs (statik veri). Kullanım: katalog_uret.py <md> <cs>"""
import re, sys

MD, CS = sys.argv[1], sys.argv[2]
metin = open(MD, encoding="utf-8").read()

ARKETIP = ["Saldirgan", "Korkak", "Sinsi", "Profesyonel", "Delirmis"]
SIVIL = ["Donar", "Kacar", "Saklanir", "Uyumsuz", "Rehine"]

# id, başlık, hava, gece, elektrikKesik, harita anahtarı, sonraki iz
GOREVLER = [
    ("sedir", "Sedir Sokak", "Acik", True, False, "SedirSokak", "Yenidere, Lale Apartmanı, 5. kat: dağıtımcı 'Bulut'."),
    ("lale", "Lale Apartmanı", "Yagmur", True, False, "LaleApartmani", "'S.E.' = Selvi Ecza Deposu: Kerpeten ekibi ham madde peşinde. Baskın saatini biri sızdırdı."),
    ("selvi", "Selvi Ecza Deposu", "Acik", True, True, "SelviEcza", "Minibüs GPS kaydı: Demirhan OSB, 3. Cadde, eski tekstil fabrikası."),
    ("demirhan", "Demirhan Tekstil", "Sis", True, True, "DemirhanTekstil", "Kara defter: 'Sarnıç — D. — haftalık aklama' ve her perşembe 'T.' adına ödeme."),
    ("sarnic", "Sarnıç Kulüp", "Yagmur", True, True, "SarnicKulup", "Kâhya = Haldun Erkmen. Gümrük memurunun ailesi Çakırlı'da rehin."),
    ("cakirli", "Çakırlı Çiftliği", "Yagmur", True, True, "CakirliCiftlik", "'Meltem Yıldızı', perşembe 05.30, Kuşkonmaz Limanı, Depo 7."),
    ("liman", "Kuşkonmaz Depo 7", "Sis", False, False, "KuskonmazDepo7", "Kartlı anahtar: D.K.Ş. Hat-2, B kapısı. Arama kaydı: Komiser Tayfun Er."),
    ("hat2", "Hat-2 Bakım Tüneli", "Acik", True, True, "Hat2Tuneli", "Son durak. Kuzgun'un defteri ve sunucusu, şehrin içindeki ağı açacak."),
]


def temiz(s):
    s = re.sub(r"\*\*(.+?)\*\*", r"\1", s)
    s = re.sub(r"(?<![\w*])\*(?!\s)(.+?)(?<!\s)\*(?![\w*])", r"\1", s)
    s = s.replace("`", "").strip()
    return s


def cs(s):
    return '"' + s.replace("\\", "\\\\").replace('"', '\\"').replace("\n", "\\n") + '"'


def tirnak_soy(s):
    s = s.strip()
    if len(s) >= 2 and s[0] == '"' and s[-1] == '"': s = s[1:-1]
    return s


def bolum(parca, no, alt):
    m = re.search(r"^### %d\.%d [^\n]*\n(.*?)(?=^### |^---|\Z)" % (no, alt), parca, re.S | re.M)
    if not m: raise SystemExit(f"bölüm yok: {no}.{alt}")
    return m.group(1).strip()


def tablo(govde):
    satirlar = [l for l in govde.splitlines() if l.startswith("|")]
    out = []
    for l in satirlar[2:]:
        hucre = [h.strip() for h in l.strip().strip("|").split("|")]
        out.append([temiz(h) for h in hucre])
    return out


def alinti(govde):
    return tirnak_soy(" ".join(l.lstrip("> ").strip() for l in govde.splitlines() if l.startswith(">")))


def enum_sec(s, liste, ad):
    for e in liste:
        if e.lower() in s.lower(): return e
    raise SystemExit(f"{ad} enum değil: {s}")


parcalar = {int(x.split(".")[0]): x for x in re.split(r"^## (?=\d+\. )", metin, flags=re.M)[1:]}
kodlar = []
for i, (gid, baslik, hava, gece, elektrik, harita, iz) in enumerate(GOREVLER):
    no = i + 1; p = parcalar[no]
    kod = re.search(r'kod adı "([^"]+)"', p.splitlines()[0]).group(1)
    kunye = {r[0]: r[1] for r in tablo(p.split("### ")[0])}
    yer = kunye["Mekân"]; saat_hava = kunye["Saat / hava"]; isik = kunye["Işık"]
    saat = re.match(r"(\d\d:\d\d)", saat_hava).group(1)
    zorluk = int(re.match(r"(\d)/8", kunye["Zorluk"]).group(1))
    sy = [int(x) for x in re.findall(r"\d+", kunye["Şüpheli / sivil"])][:4]
    assert kunye["Harita anahtarı"] == harita, (kunye["Harita anahtarı"], harita)

    arka = "\n\n".join(temiz(x.replace("\n", " ")) for x in bolum(p, no, 1).split("\n\n"))
    brif = alinti(bolum(p, no, 2))
    hedef = [temiz(l[2:]).replace("Zorunlu: ", "Zorunlu: ").replace("Ek: ", "Ek: ") for l in bolum(p, no, 3).splitlines() if l.startswith("- ")]
    sup = tablo(bolum(p, no, 4)); siv = tablo(bolum(p, no, 5)); dl = tablo(bolum(p, no, 6))
    sin_g = bolum(p, no, 11); sin_bas = re.search(r'^### %d\.11 Giriş sinematiği: "([^"]+)"' % no, p, re.M).group(1)
    sinematik = sin_bas + "\n" + "\n".join(temiz(l) for l in sin_g.splitlines() if re.match(r"\d+\. ", l))
    oz = bolum(p, no, 12)
    basari = alinti(oz.split("**Başarısızlık:**")[0]); basarisiz = alinti(oz.split("**Başarısızlık:**")[1])

    L = []
    L.append("        new Gorev")
    L.append("        {")
    L.append(f"            id = {cs(gid)}, sira = {no}, zorluk = {zorluk},")
    L.append(f"            kodAdi = {cs(kod)}, baslik = {cs(baslik)},")
    L.append(f"            yer = {cs(yer)},")
    L.append(f"            saat = {cs(saat)}, saatHava = {cs(saat_hava)},")
    L.append(f"            hava = Gorev.Hava.{hava}, gece = {str(gece).lower()}, elektrikKesik = {str(elektrik).lower()},")
    L.append(f"            isik = {cs(isik)},")
    L.append(f"            supheliAralik = new Vector2Int({sy[0]}, {sy[1]}), sivilAralik = new Vector2Int({sy[2]}, {sy[3]}),")
    L.append(f"            haritaAnahtari = {cs(harita)},")
    L.append(f"            istihbarat = {cs(brif)},")
    L.append(f"            arkaPlan = {cs(arka)},")
    L.append("            hedefler = new[]")
    L.append("            {")
    for h in hedef: L.append(f"                {cs(h)},")
    L.append("            },")
    L.append("            supheliler = new[]")
    L.append("            {")
    for r in sup:
        ad, takma, ark, silah, oda, gecmis = r
        L.append(f"                new SupheliBilgi({cs(ad)}, {cs(takma)}, {cs(enum_sec(ark, ARKETIP, 'arketip'))}, {cs(silah)}, {cs(oda)}, {cs(gecmis)}),")
    L.append("            },")
    L.append("            siviller = new[]")
    L.append("            {")
    for r in siv:
        ad, tip, rol = r
        L.append(f"                new SivilBilgi({cs(ad)}, {cs(enum_sec(tip, SIVIL, 'sivil'))}, {cs(rol)}),")
    L.append("            },")
    L.append("            deliller = new[]")
    L.append("            {")
    for r in dl:
        ad, ac, oda = r
        L.append(f"                new DelilBilgi({cs(ad)}, {cs(tirnak_soy(ac))}, {cs(oda)}),")
    L.append("            },")
    L.append(f"            sinematik = {cs(sinematik)},")
    L.append(f"            basariOzeti = {cs(basari)},")
    L.append(f"            basarisizlikOzeti = {cs(basarisiz)},")
    L.append(f"            sonrakiIz = {cs(iz)},")
    L.append("        },")
    kodlar.append("\n".join(L))

BAS = '''using System;
using UnityEngine;

// Baskın (SWAT) görev modu: 8 görevlik kampanyanın statik verisi.
// Tasarım belgesi: research_notes/Baskın görev hikâyeleri.md (oda oda çevresel anlatım, giriş noktaları, NVG anları orada).
// Ses satırları: Araclar/baskin_replikler.tsv (dosya önekleri merkez_/polis_/supheli_/sivil_/rehine_ + görev id'si).
// arketip alanı: Saldirgan, Korkak, Sinsi, Profesyonel, Delirmis. Sivil tip alanı: Donar, Kacar, Saklanir, Uyumsuz, Rehine.
// Bu dosya belgeden üretildi; metni değiştirirken belgeyi de güncelleyin.

[Serializable]
public class SupheliBilgi
{
    public string ad, takma, arketip, silah, odaIpucu, gecmis;

    public SupheliBilgi(string ad, string takma, string arketip, string silah, string odaIpucu, string gecmis)
    {
        this.ad = ad; this.takma = takma; this.arketip = arketip; this.silah = silah; this.odaIpucu = odaIpucu; this.gecmis = gecmis;
    }
}

[Serializable]
public class SivilBilgi
{
    public string ad, tip, rol;

    public SivilBilgi(string ad, string tip, string rol) { this.ad = ad; this.tip = tip; this.rol = rol; }
}

[Serializable]
public class DelilBilgi
{
    public string ad, aciklama, odaIpucu;

    public DelilBilgi(string ad, string aciklama, string odaIpucu) { this.ad = ad; this.aciklama = aciklama; this.odaIpucu = odaIpucu; }
}

[Serializable]
public class Gorev
{
    public enum Hava { Acik, Yagmur, Sis }

    public string id;
    public int sira, zorluk;
    public string kodAdi, baslik, yer;
    // "02:40" biçiminde; saatHava tam metin (hava ve ay ışığı notlarıyla)
    public string saat, saatHava;
    public Hava hava;
    public bool gece, elektrikKesik;
    public string isik;
    public Vector2Int supheliAralik, sivilAralik;
    // Sahne / harita adı. Henüz yapılmamış haritalar kendi anahtarını taşır.
    public string haritaAnahtari;
    // Telsizden okunan brifing (merkez_<id>_brifing_0 ses dosyası)
    public string istihbarat;
    public string arkaPlan;
    // "Zorunlu: ..." ve "Ek: ..." önekli hedefler
    public string[] hedefler;
    public SupheliBilgi[] supheliler;
    public SivilBilgi[] siviller;
    public DelilBilgi[] deliller;
    public string sinematik;
    public string basariOzeti, basarisizlikOzeti;
    // Karne ekranındaki "SONRAKİ İZ" satırı
    public string sonrakiIz;

    public bool ZorunluMu(int hedefIndeksi) => hedefler[hedefIndeksi].StartsWith("Zorunlu");
}

public static class GorevKatalogu
{
    public static readonly Gorev[] Hepsi =
    {
'''

SON = '''    };

    /// <summary>id ("sedir"), harita anahtarı ("SedirSokak") ya da kod adıyla görev bulur; yoksa null.</summary>
    public static Gorev Bul(string anahtar)
    {
        if (string.IsNullOrEmpty(anahtar)) return null;
        foreach (var g in Hepsi)
            if (string.Equals(g.id, anahtar, StringComparison.OrdinalIgnoreCase) || string.Equals(g.haritaAnahtari, anahtar, StringComparison.OrdinalIgnoreCase) || string.Equals(g.kodAdi, anahtar, StringComparison.OrdinalIgnoreCase))
                return g;
        return null;
    }

    /// <summary>Sıradaki görev (kampanya akışı); son görevden sonra null.</summary>
    public static Gorev Sonraki(Gorev g)
    {
        if (g == null) return null;
        int i = Array.IndexOf(Hepsi, g);
        return i >= 0 && i + 1 < Hepsi.Length ? Hepsi[i + 1] : null;
    }
}
'''

open(CS, "w", encoding="utf-8").write(BAS + "\n".join(kodlar) + "\n" + SON)
print("TAMAM", CS, len(kodlar), "görev")
