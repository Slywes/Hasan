using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Polis baskını görev akışı: brifing → (giriş sinematiği) → baskın → karne.
// Şüpheli ve siviller her oyunda farklı: sayı aralığı, doğma noktaları havuzu, arketip ve kişilik rastgele.
// Görev biter: bütün şüpheliler tutuklandı ya da etkisiz, bütün siviller güvencede (kelepçeli) ya da öldü → 4 sn sonra karne.
// Oyuncu ölürse görev başarısız. Takım: oyuncuyu izleyen 3 SWAT botu (Bot.Gorev.Takip).
public class BaskinGorevi : MonoBehaviour
{
    public static BaskinGorevi Ornek;
    [Header("Görev")]
    public string baslik = "SEDİR SOKAK · GECE BASKINI", yer = "Sedir Sokak No. 14, bitişik garajlı iki katlı ev", saat = "03:40";
    [TextArea] public string istihbarat = "Evde uyuşturucu üretimi ve satışı yapıldığı, en az 3 silahlı kişinin bulunduğu bildirildi. İçeride sivil olabilir. Herkesi canlı gözaltına alın.";
    public Vector2Int supheliAralik = new Vector2Int(3, 5), sivilAralik = new Vector2Int(2, 3);
    [Header("Sahne")]
    public Transform[] supheliNoktalari, sivilNoktalari, delilNoktalari;
    public GameObject[] supheliSablonlari, sivilSablonlari, delilSablonlari;
    public GameObject polisSablonu; public Transform[] ekipNoktalari;
    public Transform oyuncuBaslangic;
    public bool gece = true;
    public GirisSinematigi sinematik;
    public string gorevAnahtari = "SedirSokak";   // GorevKatalogu: hikâye, brifing, şüpheli/sivil adları, deliller
    public Gorev Veri { get; private set; }   // varsa brifingden sonra oynar (Boşluk ile geçilir)

    public enum Faz { Brifing, Baskin, Bitti }
    public Faz SuFaz { get; private set; } = Faz.Brifing;
    readonly List<Uyum> supheliler = new List<Uyum>(), siviller = new List<Uyum>();
    readonly List<Bot> ekip = new List<Bot>();
    float bitisT = -1, gecen; bool basarisiz; SupheliBilgi[] supKatalog = new SupheliBilgi[0];
    GUIStyle b1, b2, b3, b4;

    void Awake()
    {
        Ornek = this; Bot.Aktif = false;
        Veri = GorevKatalogu.Bul(gorevAnahtari);
        if (Veri != null)
        {
            baslik = $"{Veri.kodAdi} · {Veri.baslik.ToUpperInvariant()}"; yer = Veri.yer; saat = Veri.saat; istihbarat = Veri.istihbarat; gece = Veri.gece;
            supheliAralik = Veri.supheliAralik; sivilAralik = Veri.sivilAralik;
            if (sinematik) { sinematik.baslik = Veri.baslik.ToUpperInvariant(); sinematik.alt = $"{Veri.saat} · KOD ADI {Veri.kodAdi} · ARAMA VE GÖZALTI KARARI"; }
        }
        GeceGorus.Takili = gece;
        if (!FindFirstObjectByType<Ambiyans>()) gameObject.AddComponent<Ambiyans>();   // ses ambiyansı + dinamik müzik
    }

    // teçhizat (brifingde seçilir, PlayerPrefs'te saklanır)
    public static readonly string[] SILAH_AD = { "M4 KARABİNA · 5.56 · holo", "POMPALI · 12 kalibre", "AK-74 · 5.45" };
    static readonly int[] SILAH_NO = { 0, 2, 3 };
    public static readonly string[] ZIRH_AD = { "HAFİF ZIRH · çevik", "AĞIR ZIRH · plaka, yavaş" };
    public static int SecSilah { get => PlayerPrefs.GetInt("tec_silah", 0); set => PlayerPrefs.SetInt("tec_silah", value); }
    public static int SecZirh { get => PlayerPrefs.GetInt("tec_zirh", 0); set => PlayerPrefs.SetInt("tec_zirh", value); }
    public static int SecFlas { get => PlayerPrefs.GetInt("tec_flas", 2); set => PlayerPrefs.SetInt("tec_flas", value); }

    void TechizatUygula()
    {
        var oh = OyuncuHedef.Ornek; if (!oh) return;
        var sy = oh.GetComponentInChildren<SilahYonetici>(true);
        if (sy && sy.silahlar != null) { int no = SILAH_NO[Mathf.Clamp(SecSilah, 0, SILAH_NO.Length - 1)]; sy.Techizat(no < sy.silahlar.Length && sy.silahlar[no] ? no : 0); }
        var can = oh.GetComponentInChildren<OyuncuCan>(true); bool agir = SecZirh == 1;
        if (can) { can.zirh = agir ? 100f : 55f; can.kask = true; }
        var bk = oh.GetComponentInChildren<BodycamKontrol>(true);
        if (bk) { bk.yuruyus = agir ? 2.55f : 2.95f; bk.kosu = agir ? 4.4f : 5.3f; }
        var fr = oh.GetComponentInChildren<Firlatma>(true);
        if (fr) { fr.adet[0] = Mathf.Clamp(SecFlas, 0, 3); fr.adet[1] = 1; fr.adet[2] = 0; fr.secili = 0; }
    }

    // brifing sol altı: teçhizat seçimi (tıklanabilir) — Q/W/E ile de değişir
    void TechizatGUI(float x, float y, float gs, float w, float h)
    {
        GUI.Label(new Rect(x, y, gs, h * 0.04f), "<color=#F2A040>" + Dil.D("TEÇHİZAT", "LOADOUT") + "</color>   <color=#888>" + Dil.D("(tıkla)", "(click)") + "</color>", b2); y += h * 0.042f;
        var st = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(h / 55f), alignment = TextAnchor.MiddleLeft, richText = true };
        if (GUI.Button(new Rect(x, y, gs, h * 0.038f), Dil.D("  Ana silah:  ", "  Primary:  ") + $"<b>{SILAH_AD[Mathf.Clamp(SecSilah, 0, SILAH_AD.Length - 1)]}</b>", st)) SecSilah = (SecSilah + 1) % SILAH_AD.Length; y += h * 0.044f;
        if (GUI.Button(new Rect(x, y, gs, h * 0.038f), Dil.D("  Zırh:  ", "  Armor:  ") + $"<b>{ZIRH_AD[SecZirh]}</b>", st)) SecZirh = 1 - SecZirh; y += h * 0.044f;
        if (GUI.Button(new Rect(x, y, gs, h * 0.038f), Dil.D("  Flaş bombası:  ", "  Flashbangs:  ") + $"<b>{SecFlas}</b>   ·   " + Dil.D("sis 1   ·   tabanca G17", "smoke 1   ·   sidearm G17"), st)) SecFlas = SecFlas % 3 + 1; y += h * 0.044f;
        if (GUI.Button(new Rect(x, y, gs * 0.49f, h * 0.038f), Dil.D("  Saat:  ", "  Time:  ") + $"<b>{(HavaDurumu.Gunduz ? Dil.D("GÜNDÜZ", "DAY") : Dil.D("GECE", "NIGHT"))}</b>", st)) HavaDurumu.Gunduz = !HavaDurumu.Gunduz;
        if (GUI.Button(new Rect(x + gs * 0.51f, y, gs * 0.49f, h * 0.038f), Dil.D("  Hava:  ", "  Weather:  ") + $"<b>{(HavaDurumu.Yagmurlu ? Dil.D("YAĞMURLU", "RAIN") : Dil.D("AÇIK", "CLEAR"))}</b>", st)) HavaDurumu.Yagmurlu = !HavaDurumu.Yagmurlu;
    }

    public void Brifing() { SuFaz = Faz.Brifing; BodycamKontrol.Duraklatildi = true; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }

    public void Basla()
    {
        SuFaz = Faz.Baskin; BodycamKontrol.Duraklatildi = false; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        TechizatUygula();
        if (HavaDurumu.Ornek) HavaDurumu.Ornek.Uygula();
        var oh = OyuncuHedef.Ornek; if (oh) { oh.takim = 0; foreach (var s in oh.GetComponentsInChildren<HazirSilah>(true)) s.takim = 0; }
        if (oyuncuBaslangic && oh)
        {
            var cc = oh.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
            oh.transform.SetPositionAndRotation(oyuncuBaslangic.position, oyuncuBaslangic.rotation); if (cc) cc.enabled = true;
        }
        var rnd = new System.Random();
        // şüpheliler
        int ns = rnd.Next(supheliAralik.x, supheliAralik.y + 1);
        supKatalog = Veri?.supheliler != null ? Veri.supheliler.OrderBy(_ => rnd.Next()).ToArray() : new SupheliBilgi[0];
        var svKatalog = Veri?.siviller != null ? Veri.siviller.OrderBy(_ => rnd.Next()).ToArray() : new SivilBilgi[0];
        foreach (var p in Karistir(supheliNoktalari, rnd).Take(ns))
        {
            var s = Instantiate(supheliSablonlari[rnd.Next(supheliSablonlari.Length)], p.position, p.rotation); s.name = "Supheli_" + supheliler.Count;
            var bilgi = Veri != null && Veri.supheliler != null && supheliler.Count < Veri.supheliler.Length ? supKatalog[supheliler.Count] : null;
            var d = s.GetComponent<SupheliDavranis>();
            if (d) d.arketip = bilgi != null && System.Enum.TryParse(bilgi.arketip, out SupheliDavranis.Arketip ka) ? ka : (SupheliDavranis.Arketip)rnd.Next(5);   // Awake'ten önce: moral/teslim eğilimi arketipe göre
            s.SetActive(true);
            var u = s.GetComponent<Uyum>(); if (u) { u.ad = bilgi != null ? $"{bilgi.ad} \"{bilgi.takma}\"" : Ad(rnd, true); supheliler.Add(u); }
            if (bilgi != null && d) Onek(d, $"supheli_{Veri.id}_{Anahtar(bilgi.takma)}");
            var a = s.GetComponent<Asker>(); if (a) a.ad = u ? u.ad : a.ad;
            var sb = s.GetComponent<Bot>(); if (sb) sb.GorevVer(Bot.Gorev.Tut, p.position, p.position + p.forward * 5f);   // yerinde bekler; görünce/duyunca tepki verir
        }
        // siviller
        int nc = rnd.Next(sivilAralik.x, sivilAralik.y + 1);
        foreach (var p in Karistir(sivilNoktalari, rnd).Take(nc))
        {
            var c = Instantiate(sivilSablonlari[rnd.Next(sivilSablonlari.Length)], p.position, p.rotation);
            var sb = siviller.Count < svKatalog.Length ? svKatalog[siviller.Count] : null;
            var sv = c.GetComponent<Sivil>(); if (sv) sv.tip = sb != null && System.Enum.TryParse(sb.tip, out Sivil.Tip kt) ? kt : (Sivil.Tip)rnd.Next(5);
            c.SetActive(true); c.name = "Sivil_" + siviller.Count;
            var u = c.GetComponent<Uyum>(); if (u) { u.ad = sb != null ? sb.ad : Ad(rnd, false); siviller.Add(u); }
            if (sb != null && sv) Onek(sv, $"sivil_{Veri.id}_{Anahtar(sb.ad.Split(' ')[0])}");
        }
        // deliller (her nokta için %60)
        int nd = 0;
        if (delilNoktalari != null && delilSablonlari != null && delilSablonlari.Length > 0)
            foreach (var p in delilNoktalari) if (rnd.NextDouble() < 0.6)
                {
                    var e = Instantiate(delilSablonlari[rnd.Next(delilSablonlari.Length)], p.position, p.rotation);
                    var dl = e.GetComponent<Delil>(); if (dl && Veri?.deliller != null && nd < Veri.deliller.Length) dl.ad = Veri.deliller[nd].ad;   // hikâye delili (adı karnede ve mesajda)
                    e.SetActive(true); nd++;
                }
        if (ekip.Count == 0) EkipKur();
        GorevKarne.Sifirla(supheliler.Count, siviller.Count, nd, ekip.Count + 1);
        Istatistik.Sifirla(); Istatistik.Al(Istatistik.OyuncuAdi, 0, true);
        Bot.Aktif = true; Bot.Baskin = true; Bot.CanliBaslangic = Time.time;
        if (OyunSes.Ornek) OyunSes.Ornek.Cal(OyunSes.Ornek.telsiz, 0.5f);
        if (!GorevSesi("konumda") && Telsiz.Ornek) Telsiz.Ornek.Merkez("merkez_basla");
        // başlık kartı (sol alt, daktilo): görev kod adı, tarih/saat, kişi, birlik, yer
        var kart = gameObject.AddComponent<BaslikKarti>();
        if (Veri != null)
        {
            kart.baslik = Veri.kodAdi;
            string yerKisa = Veri.yer.Split('.')[0].Split(',')[0];
            kart.satirlar = new[] { $"{System.DateTime.Now:dd MMM yyyy} · {Veri.saat}".ToUpperInvariant(), "Komiser Yrd. Demir-1", "Özel Harekât · Demir Timi", yerKisa };
        }
    }

    /// <summary>Göreve özel telsiz satırı (merkez_<görev>_<anahtar>); varsa çalar, yoksa false. Her anahtar bir kez.</summary>
    readonly HashSet<string> soylenen = new HashSet<string>();
    public bool GorevSesi(string anahtar)
    {
        if (Veri == null || !Telsiz.Ornek || soylenen.Contains(anahtar)) return false;
        string k = $"merkez_{Veri.id}_{anahtar}"; if (!Telsiz.Ornek.Var(k)) return false;
        soylenen.Add(anahtar); Telsiz.Ornek.Merkez(k); return true;
    }

    void GorevAnlari()
    {
        var oh = OyuncuHedef.Ornek;
        if (oh && oh.transform.position.y > 2.4f) GorevSesi("ust_kat_karanlik");
        foreach (var u in siviller) if (u && u.hal == Uyum.Hal.Kelepceli && u.ad != null && u.ad.Contains("(8)")) GorevSesi("cocuk_bulundu");
        if (GorevKarne.Olaylar.Count(o => o.tur == GorevKarne.Tur.Delil) > sonDelil)
        {
            sonDelil = GorevKarne.Olaylar.Count(o => o.tur == GorevKarne.Tur.Delil);
            if (sonDelilAdi != null && sonDelilAdi.ToLowerInvariant().Contains("defter")) GorevSesi("defter");
            if (sonDelilAdi != null && sonDelilAdi.ToLowerInvariant().Contains("numune")) GorevSesi("lab_guvende");
        }
        foreach (var u in supheliler) if (u && u.hal == Uyum.Hal.Serbest && u.transform.position.z > 12f && Mathf.Abs(u.transform.position.y) < 1f && u.GetComponent<Bot>() && u.GetComponent<Bot>().Catisiyor) GorevSesi("kacan");
    }
    int sonDelil; public static string sonDelilAdi;

    // karaktere özel replik öneki (Sivil / SupheliDavranis "replikOnek" alanı varsa); ses yoksa davranış genel repliklere düşer
    static void Onek(Component c, string k) { var f = c.GetType().GetField("replikOnek"); if (f != null && Telsiz.Ornek && Telsiz.Ornek.Var(k)) f.SetValue(c, k); }
    static string Anahtar(string s)
    {
        var sb = new System.Text.StringBuilder();
        foreach (char ch in s.ToLowerInvariant())
            sb.Append(ch switch { 'ç' => 'c', 'ğ' => 'g', 'ı' => 'i', 'ö' => 'o', 'ş' => 's', 'ü' => 'u', 'â' => 'a', 'î' => 'i', 'û' => 'u', _ => char.IsLetterOrDigit(ch) ? ch : '_' });
        return sb.ToString().Trim('_');
    }

    /// <summary>SWAT ekibi (oyuncuyu izleyen 3 bot). Sinematikte yakın plan için baskından önce sahnede durur (Bot.Aktif kapalı).</summary>
    public void EkipKur()
    {
        if (ekip.Count > 0) return;
        if (polisSablonu && ekipNoktalari != null)
            for (int i = 0; i < ekipNoktalari.Length; i++)
            {
                var g = Instantiate(polisSablonu, ekipNoktalari[i].position, ekipNoktalari[i].rotation); g.SetActive(true);
                var bt = g.GetComponent<Bot>(); var a = g.GetComponent<Asker>();
                if (a) { a.takim = 0; a.ad = new[] { "Kartal", "Doğan", "Atmaca" }[i % 3]; }
                if (bt) { bt.GorevVer(Bot.Gorev.Takip, Vector3.zero, Vector3.zero); bt.takipSira = i; ekip.Add(bt); }
            }
    }

    static IEnumerable<Transform> Karistir(Transform[] d, System.Random r) => (d ?? new Transform[0]).Where(x => x).OrderBy(_ => r.Next());
    static readonly string[] ERKEK = { "Murat", "Cengiz", "Tayfun", "Serkan", "Volkan", "Erdal", "Kenan", "Tuncay", "Levent", "Ufuk" }, KADIN = { "Derya", "Sibel", "Hülya", "Nermin", "Esra", "Gülay" };
    static string Ad(System.Random r, bool supheli) => supheli ? ERKEK[r.Next(ERKEK.Length)] + " (şüpheli)" : (r.NextDouble() < 0.5 ? KADIN[r.Next(KADIN.Length)] : ERKEK[r.Next(ERKEK.Length)]) + " (sivil)";

    void Update()
    {
        if (SuFaz == Faz.Brifing)
        {
            var k = Keyboard.current;
            if (sinematik && sinematik.Oynuyor) return;
            if (k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) && !OyunMenu.Acik) { if (sinematik) { EkipKur(); sinematik.Oynat(Basla); } else Basla(); }
            return;
        }
        if (SuFaz != Faz.Baskin) return;
        gecen += Time.deltaTime;
        GorevAnlari();
        var oh = OyuncuHedef.Ornek;
        if (oh && oh.Olu && bitisT < 0) { basarisiz = true; bitisT = 3f; GorevKarne.Olay(GorevKarne.Tur.PolisOldu, null); }
        bool supheliBitti = supheliler.All(u => !u || u.hal == Uyum.Hal.Kelepceli || u.hal == Uyum.Hal.Etkisiz);
        bool sivilBitti = siviller.All(u => !u || u.hal == Uyum.Hal.Kelepceli || u.hal == Uyum.Hal.Etkisiz);
        if (supheliBitti && sivilBitti && bitisT < 0 && gecen > 5f)
        {
            bitisT = 4f;
            foreach (var u in siviller) if (u && u.hal == Uyum.Hal.Kelepceli) GorevKarne.Olay(GorevKarne.Tur.SivilKurtarildi, u);
            if (OyunArayuz.Ornek) OyunArayuz.Ornek.Mesaj("BÖLGE GÜVENLİ · GÖREV TAMAMLANDI", 4f);
            if (Telsiz.Ornek) Telsiz.Ornek.Merkez("merkez_tamam");
        }
        if (bitisT >= 0) { bitisT -= Time.deltaTime; if (bitisT <= 0) { SuFaz = Faz.Bitti; XpVer(); Bot.Aktif = false; BodycamKontrol.Duraklatildi = true; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; } }
    }

    void Stiller()
    {
        if (b1 != null) return; float h = Screen.height;
        b1 = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(h / 22f), fontStyle = FontStyle.Bold, richText = true }; b1.normal.textColor = Color.white;
        b2 = new GUIStyle(b1) { fontSize = Mathf.RoundToInt(h / 44f), fontStyle = FontStyle.Normal, wordWrap = true }; b2.normal.textColor = new Color(0.85f, 0.85f, 0.82f);
        b3 = new GUIStyle(b2) { fontSize = Mathf.RoundToInt(h / 55f) };
        b4 = new GUIStyle(b1) { fontSize = Mathf.RoundToInt(h / 6f), alignment = TextAnchor.MiddleCenter };
    }

    void OnGUI()
    {
        if (OyunMenu.Acik || (sinematik && sinematik.Oynuyor)) return;
        Stiller(); float w = Screen.width, h = Screen.height;
        if (SuFaz == Faz.Brifing)
        {
            GUI.color = new Color(0.02f, 0.025f, 0.03f, 0.93f); GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture); GUI.color = Color.white;
            float x = w * 0.07f, y = h * 0.07f, sag = w * 0.53f, gs = w * 0.4f;
            GUI.Label(new Rect(x, y, w * 0.86f, h * 0.08f), "<color=#F2A040>" + Dil.D("BRİFİNG", "BRIEFING") + "</color>  ·  " + baslik, b1); y += h * 0.085f;
            GUI.Label(new Rect(x, y, w * 0.86f, h * 0.05f), $"{yer}   ·   Saat {saat}   ·   {(gece ? "gece, karanlık: gece görüşü N" : "gündüz")}", b2); y += h * 0.07f;
            float y0 = y;
            if (Veri != null && !string.IsNullOrEmpty(Veri.arkaPlan))
            {
                GUI.Label(new Rect(x, y, gs, h * 0.04f), "<color=#F2A040>" + Dil.D("ARKA PLAN", "BACKGROUND") + "</color>", b2); y += h * 0.04f;
                GUI.Label(new Rect(x, y, gs + w * 0.02f, h * 0.38f), Veri.arkaPlan, b3);
            }
            TechizatGUI(x, h * 0.66f, gs, w, h);
            y = y0;
            GUI.Label(new Rect(sag, y, gs, h * 0.04f), "<color=#F2A040>" + Dil.D("TELSİZ · KULE", "RADIO · TOWER") + "</color>", b2); y += h * 0.04f;
            GUI.Label(new Rect(sag, y, gs, h * 0.24f), istihbarat, b3); y += h * 0.25f;
            string hedef = Veri?.hedefler != null ? string.Join("\n", Veri.hedefler.Select(t => t.StartsWith("Zorunlu") ? "■ " + t.Substring(t.IndexOf(':') + 1).Trim() : "□ " + t.Substring(t.IndexOf(':') + 1).Trim())) : "";
            GUI.Label(new Rect(sag, y, gs, h * 0.04f), "<color=#F2A040>" + Dil.D("HEDEFLER", "OBJECTIVES") + "</color>", b2); y += h * 0.04f;
            GUI.Label(new Rect(sag, y, gs, h * 0.2f), hedef, b3); y += h * 0.2f;
            GUI.Label(new Rect(sag, y, gs, h * 0.16f),
                $"Tahmini şüpheli {supheliAralik.x}–{supheliAralik.y} · olası sivil {sivilAralik.x}–{sivilAralik.y}\n" +
                "Kurallar: ateş etmeden önce bağır (F). Silah doğrultan tehdittir. Teslim olana ve yaralıya ateş etme. " +
                "Teslim olanı kelepçele (F basılı), Kule'ye bildir (F). Silahları delil olarak topla. Not: S · A+ · A · B · C · D · F", b3);
            GUI.Label(new Rect(x, h * 0.9f, w * 0.8f, h * 0.06f), "<color=#F2A040>Enter</color>  " + Dil.D("baskını başlat   ·   sinematik: Boşluk ile geç", "start the raid   ·   cinematic: Space to skip"), b2);
            return;
        }
        if (SuFaz == Faz.Baskin && Tuslar.Basili("skor"))
        {
            GUI.color = new Color(0, 0, 0, 0.75f); GUI.DrawTexture(new Rect(w * 0.25f, h * 0.2f, w * 0.5f, h * 0.45f), Texture2D.whiteTexture); GUI.color = Color.white;
            int tut = supheliler.Count(u => u && u.hal == Uyum.Hal.Kelepceli), etk = supheliler.Count(u => u && u.hal == Uyum.Hal.Etkisiz), gv = siviller.Count(u => u && u.hal == Uyum.Hal.Kelepceli);
            GUI.Label(new Rect(w * 0.28f, h * 0.22f, w * 0.45f, h * 0.4f),
                $"<b>{baslik}</b>\n\nŞüpheliler: {tut} tutuklandı · {etk} etkisiz · {supheliler.Count - tut - etk} serbest\nSiviller: {gv} güvencede · {siviller.Count(u => u && u.hal == Uyum.Hal.Etkisiz)} öldü · {siviller.Count - gv} bekliyor\n" +
                $"Bildirilen: {Uyum.Hepsi.Count(u => u.Raporlandi)}   ·   Delil: {GorevKarne.Olaylar.Count(o => o.tur == GorevKarne.Tur.Delil)}\nSüre: {(int)(gecen / 60):00}:{(int)(gecen % 60):00}   ·   Puan: {GorevKarne.Puan}", b2);
        }
        if (SuFaz == Faz.Bitti) Karne(w, h);
    }

    Profil.Sonuc xp; bool xpVerildi;
    void XpVer()
    {
        if (xpVerildi) return; xpVerildi = true;
        int tut = supheliler.Count(u => u && u.hal == Uyum.Hal.Kelepceli), etk = supheliler.Count(u => u && u.hal == Uyum.Hal.Etkisiz);
        xp = Profil.GorevBitti(Veri, GorevKarne.Puan, basarisiz ? "F" : GorevKarne.Not, !basarisiz && GorevKarne.Gecti,
                               !GorevKarne.Olaylar.Any(o => o.tur == GorevKarne.Tur.PolisOldu), tut, etk);
    }

    void XpGUI(float x, float y, float gs, float h)
    {
        if (!xpVerildi) return;
        GUI.Label(new Rect(x, y, gs, h * 0.04f), $"<color=#F2A040>" + Dil.D("DENEYİM", "EXPERIENCE") + $"</color>   <b>+{xp.xp} XP</b>   <color=#999>(puan · not +{xp.notXp} · görev +{xp.gecmeXp} · kayıpsız +{xp.temizXp})</color>", b3); y += h * 0.038f;
        GUI.color = new Color(1, 1, 1, 0.12f); GUI.DrawTexture(new Rect(x, y, gs, h * 0.012f), Texture2D.whiteTexture);
        GUI.color = new Color(0.95f, 0.63f, 0.25f, 1f); GUI.DrawTexture(new Rect(x, y, gs * Profil.Oran, h * 0.012f), Texture2D.whiteTexture); GUI.color = Color.white; y += h * 0.02f;
        GUI.Label(new Rect(x, y, gs, h * 0.04f), xp.rutbeAtladi ? $"<color=#9BE58A><b>TERFİ: {xp.yeniRutbe.ToUpperInvariant()}</b></color>   ·   {Profil.XP} XP" : $"{Profil.Rutbe}   ·   {Profil.XP} / {Profil.SonrakiXp} XP", b3);
        var son = GorevKatalogu.Sonraki(Veri);
        if (son != null && Profil.Acik(son)) GUI.Label(new Rect(x, y + h * 0.032f, gs, h * 0.04f), $"<color=#9BE58A>Yeni görev açıldı:</color> {son.kodAdi} · {son.yer}", b3);
    }

    void Karne(float w, float h)
    {
        GUI.color = new Color(0.02f, 0.025f, 0.03f, 0.95f); GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture); GUI.color = Color.white;
        string not = basarisiz ? "F" : GorevKarne.Not;
        string renk = not == "S" || not.StartsWith("A") ? "#9BE58A" : (not == "B" || not == "C" ? "#F2D16B" : "#F27A6B");
        GUI.Label(new Rect(w * 0.06f, h * 0.06f, w * 0.6f, h * 0.08f), basarisiz ? "<color=#F27A6B>" + Dil.D("GÖREV BAŞARISIZ", "MISSION FAILED") + "</color>" : (GorevKarne.Gecti ? Dil.D("GÖREV TAMAMLANDI", "MISSION COMPLETE") : "<color=#F2D16B>" + Dil.D("GÖREV TAMAMLANDI · YETERSİZ", "MISSION COMPLETE · INSUFFICIENT") + "</color>"), b1);
        GUI.Label(new Rect(w * 0.62f, h * 0.05f, w * 0.32f, h * 0.3f), $"<color={renk}>{not}</color>", b4);
        GUI.Label(new Rect(w * 0.62f, h * 0.33f, w * 0.32f, h * 0.05f), $"{GorevKarne.Puan} / {GorevKarne.EnYuksek} puan  ·  {(int)(gecen / 60):00}:{(int)(gecen % 60):00}", new GUIStyle(b2) { alignment = TextAnchor.MiddleCenter });
        float y = h * 0.17f;
        foreach (var grup in GorevKarne.Olaylar.Where(o => o.puan != 0).GroupBy(o => o.tur))
        {
            int top = grup.Sum(o => o.puan); string r = top >= 0 ? "#9BE58A" : "#F27A6B";
            GUI.Label(new Rect(w * 0.06f, y, w * 0.5f, h * 0.04f), $"{GorevKarne.AD[grup.Key]}  ×{grup.Count()}", b2);
            GUI.Label(new Rect(w * 0.46f, y, w * 0.1f, h * 0.04f), $"<color={r}>{(top > 0 ? "+" : "")}{top}</color>", new GUIStyle(b2) { alignment = TextAnchor.MiddleRight });
            y += h * 0.045f;
        }
        if (!GorevKarne.Olaylar.Any(o => o.tur == GorevKarne.Tur.PolisOldu)) { GUI.Label(new Rect(w * 0.06f, y, w * 0.5f, h * 0.04f), "Polis kaybı yok", b2); GUI.Label(new Rect(w * 0.46f, y, w * 0.1f, h * 0.04f), "<color=#9BE58A>+50</color>", new GUIStyle(b2) { alignment = TextAnchor.MiddleRight }); }
        XpGUI(w * 0.06f, h * 0.7f, w * 0.5f, h);
        if (Veri != null)
        {
            string ozet = basarisiz || !GorevKarne.Gecti ? Veri.basarisizlikOzeti : Veri.basariOzeti;
            GUI.Label(new Rect(w * 0.62f, h * 0.4f, w * 0.32f, h * 0.28f), ozet, b3);
            if (!basarisiz && GorevKarne.Gecti && !string.IsNullOrEmpty(Veri.sonrakiIz)) GUI.Label(new Rect(w * 0.06f, h * 0.84f, w * 0.55f, h * 0.06f), "<color=#F2A040>SONRAKİ İZ</color>  " + Veri.sonrakiIz, b3);
        }
        if (GUI.Button(new Rect(w * 0.62f, h * 0.72f, w * 0.15f, h * 0.07f), Dil.D("TEKRAR", "RETRY"))) { OyunMenu.MacSuruyor = true; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
        if (GUI.Button(new Rect(w * 0.79f, h * 0.72f, w * 0.15f, h * 0.07f), Dil.D("ANA MENÜ", "MAIN MENU"))) { OyunMenu.MacSuruyor = false; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
    }
}
