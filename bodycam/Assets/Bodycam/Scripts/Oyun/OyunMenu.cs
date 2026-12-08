using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Oyun menüsü (kodla kurulur): ana menü, maç kurma (harita / takım / zorluk / hedef / süre), ayarlar, kontroller,
// sürüm notları; oyun içinde duraklatma menüsü. Ana menüde arka planda harita yavaşça döner (canlı görüntü, loş).
public class OyunMenu : MonoBehaviour
{
    public static OyunMenu Ornek;
    public static bool Acik { get; private set; }
    /// <summary>Oyun içi duraklatma paneli açık mı (VantaHUD görev listesini gösterir).</summary>
    public static bool DurakAcik => Ornek && Ornek.durakPanel && Ornek.durakPanel.activeSelf && Acik;
    public HazirSilah silah;
    public BodycamSikistirma bodycam;

    // haritalar: sahne adı (Build Settings sırası) ve görünen ad
    public static readonly (string sahne, string ad, string aciklama)[] HARITALAR = {
        ("Oyun", "METRO İNŞAATI", "Yüzeyde şantiye, yeraltında istasyon. Üç yol, iki kat."),
        ("Istasyon", "METRO İSTASYONU", "Gişe katı ve iki trenli peron. Yakın mesafe, yeraltı."),
        ("SedirSokak", "SEDİR SOKAK · BASKIN", "Gece 03:40. Bitişik garajlı iki katlı uyuşturucu evi. Polis baskını: herkesi canlı gözaltına al."),
    };
    public static int SecilenTaraf;     // 0 Özel Harekât, 1 Silahlı Grup
    public static bool MacSuruyor;      // sahne yeniden yüklenince (yeni maç / harita değişimi) menü atlanır
    public static int Zorluk = 1, Hedef = 50, SureDk = 10, Harita, Mod, RauntHedef = 7;

    Font yazi; Canvas tuval; GameObject kredPanel; GameObject anaPanel, macPanel, ayarPanel, kontrolPanel, durakPanel, karartma, notlar;
    AudioSource menuMuzik; Text[] tusYazilari; int bekleyenTus = -1; Text profilYazi, kayit, tarafYazi, zorlukYazi, hedefYazi, sureYazi, modYazi, hedefEtiket, sureEtiket; GameObject sureSatir; Image[] haritaKart; Text baslikAlt;
    // ayarlar sekmeleri
    GameObject[] sekmeler; Image[] sekmeDugme; int sekme;
    Text altAcikYazi, altBoyYazi, altAdYazi, altArkaYazi, icerikYazi;
    Text nisStilYazi, nisRenkYazi, onAyarYazi, cozYazi, kipYazi, vsyncYazi, fpsYazi, gostergeYazi, isabetYazi, kamHazirYazi, kamDamgaYazi, nvgFosforYazi, nvgTupYazi; Slider olcekKaydirici, kamLens, kamGren, kamKeskin; int cozI = -1; bool kamYukleniyor;
    void KamKaydiricilar() { kamYukleniyor = true; if (kamLens) kamLens.value = KameraAyar.Lens; if (kamGren) kamGren.value = KameraAyar.Gren; if (kamKeskin) kamKeskin.value = KameraAyar.Keskin; kamYukleniyor = false; }
    bool oyunBasladi; int taraf; float kayitT;
    static readonly Color Turuncu = new Color(0.95f, 0.62f, 0.22f), Soluk = new Color(0.78f, 0.78f, 0.74f), Kirmizi = new Color(0.9f, 0.12f, 0.1f), Panel0 = new Color(0.02f, 0.022f, 0.026f, 0.86f);

    /// <summary>Hikâye bölümü (Prolog, Pier 9 ...): ana menü yok, sahne açılınca doğrudan oyun başlar.</summary>
    public bool hikaye;

    void Awake() { Ornek = this; }

    void Start()
    {
        yazi = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (!FindFirstObjectByType<EventSystem>()) { var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<InputSystemUIInputModule>(); }
        try { var v = System.Array.Find(FindObjectsByType<Volume>(FindObjectsSortMode.None), x => x.isGlobal); if (v && v.profile.TryGet(out BodycamSikistirma bs)) bodycam = bs; }
        catch (System.Exception e) { Debug.LogWarning("Hacim profili okunamadı: " + e.Message); }
        AudioListener.volume = PlayerPrefs.GetFloat("ses", 0.9f);
        // menü müziği (CC0, Resources/Ortam2/muzik_menu): oyun başlayınca söner
        var mc = Resources.Load<AudioClip>("Ortam2/muzik_menu");
        if (mc && !MacSuruyor && !hikaye) { menuMuzik = gameObject.AddComponent<AudioSource>(); menuMuzik.clip = mc; menuMuzik.loop = true; menuMuzik.spatialBlend = 0; menuMuzik.ignoreListenerPause = true; menuMuzik.volume = 0.35f * PlayerPrefs.GetFloat("muzik", 0.8f); menuMuzik.Play(); }
        if (bodycam != null) bodycam.lens.value = PlayerPrefs.GetFloat("lens2", 0f);
        Zorluk = PlayerPrefs.GetInt("zorluk", 1); Hedef = PlayerPrefs.GetInt("hedef", 50); SureDk = PlayerPrefs.GetInt("sure", 10);
        Mod = Mathf.Clamp(PlayerPrefs.GetInt("mod", 1), 0, 2); RauntHedef = PlayerPrefs.GetInt("raunthedef", 7);
        var kam = Camera.main; if (kam) kam.fieldOfView = PlayerPrefs.GetFloat("fov", kam.fieldOfView);
        BulaniklikUygula(PlayerPrefs.GetFloat("bulaniklik", 0f));
        Harita = Mathf.Max(0, System.Array.FindIndex(HARITALAR, h => h.sahne == SceneManager.GetActiveScene().name));
        Kur();
        taraf = SecilenTaraf; Yaz();
        if (MacSuruyor || hikaye) Basla(); else Goster(anaPanel);
    }

    // ---------- kurulum ----------
    void Kur()
    {
        var go = new GameObject("MenuTuval"); go.transform.SetParent(transform, false);
        tuval = go.AddComponent<Canvas>(); tuval.renderMode = RenderMode.ScreenSpaceOverlay; tuval.sortingOrder = 50;
        var sc = go.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        karartma = Kutu(go.transform, "Karartma", Vector2.zero, Vector2.one, new Color(0, 0, 0, 0.35f));
        // sol şerit: başlık + menü
        var sol = Kutu(karartma.transform, "SolSerit", new Vector2(0, 0), new Vector2(0.34f, 1), Panel0);
        Kutu(sol.transform, "Kenar", new Vector2(1, 0), new Vector2(1, 1), Turuncu).GetComponent<RectTransform>().sizeDelta = new Vector2(3, 0);
        kayit = Yazi(sol.transform, "●  KAYIT  00:00:00", 20, new Vector2(0.09f, 0.90f), new Vector2(1, 0.94f), Kirmizi, FontStyle.Bold, TextAnchor.MiddleLeft);
        Yazi(sol.transform, "SAHA KAYDI", 92, new Vector2(0.085f, 0.74f), new Vector2(1, 0.89f), Color.white, FontStyle.Bold, TextAnchor.LowerLeft);
        baslikAlt = Yazi(sol.transform, Dil.D("bodycam taktik çatışma  ·  v0.11", "bodycam tactical shooter  ·  v0.11"), 22, new Vector2(0.09f, 0.70f), new Vector2(1, 0.74f), Soluk, FontStyle.Normal, TextAnchor.UpperLeft);
        Yazi(sol.transform, Dil.D("Esc: geri  ·  Tab: skor tablosu", "Esc: back  ·  Tab: scoreboard"), 16, new Vector2(0.09f, 0.025f), new Vector2(1, 0.06f), new Color(0.5f, 0.5f, 0.48f), FontStyle.Normal, TextAnchor.LowerLeft);

        profilYazi = Yazi(sol.transform, Profil.Ozet, 17, new Vector2(0.09f, 0.62f), new Vector2(0.97f, 0.69f), Turuncu, FontStyle.Normal, TextAnchor.UpperLeft);
        anaPanel = Panel(sol.transform, "Ana");
        Dugme(anaPanel.transform, Dil.D("OYNA", "PLAY"), 0, () => Goster(macPanel), true);
        Dugme(anaPanel.transform, Dil.D("AYARLAR", "SETTINGS"), 1, () => Goster(ayarPanel));
        Dugme(anaPanel.transform, Dil.D("KONTROLLER", "CONTROLS"), 2, () => Goster(kontrolPanel));
        Dugme(anaPanel.transform, Dil.D("EMEĞİ GEÇENLER", "CREDITS"), 3, () => Goster(kredPanel));
        Dugme(anaPanel.transform, Dil.D("ÇIKIŞ", "QUIT"), 4, () => Application.Quit());

        var dd = Kutu(sol.transform, "Dil", new Vector2(0.09f, 0.075f), new Vector2(0.5f, 0.115f), new Color(1, 1, 1, 0.05f));
        dd.AddComponent<Button>().onClick.AddListener(() => { Dil.En = !Dil.En; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); });
        Yazi(dd.transform, Dil.D("DİL: TÜRKÇE  ·  EN", "LANGUAGE: ENGLISH  ·  TR"), 16, Vector2.zero, Vector2.one, Soluk, FontStyle.Bold, TextAnchor.MiddleCenter);
        durakPanel = Panel(sol.transform, "Durak");
        Dugme(durakPanel.transform, Dil.D("DEVAM", "RESUME"), 0, () => Devam(), true);
        Dugme(durakPanel.transform, Dil.D("AYARLAR", "SETTINGS"), 1, () => Goster(ayarPanel));
        Dugme(durakPanel.transform, Dil.D("KONTROLLER", "CONTROLS"), 2, () => Goster(kontrolPanel));
        Dugme(durakPanel.transform, Dil.D("YENİ MAÇ", "NEW MATCH"), 3, () => SahneYukle(Harita, true));
        Dugme(durakPanel.transform, Dil.D("ANA MENÜ", "MAIN MENU"), 4, () => SahneYukle(Harita, false));

        // sağ büyük panel: maç kur
        macPanel = Kutu(karartma.transform, "MacKur", new Vector2(0.37f, 0.12f), new Vector2(0.97f, 0.88f), Panel0);
        Yazi(macPanel.transform, Dil.D("MAÇ KUR", "SET UP MATCH"), 36, new Vector2(0.04f, 0.88f), new Vector2(0.96f, 0.97f), Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
        Yazi(macPanel.transform, Dil.D("HARİTA", "MAP"), 20, new Vector2(0.04f, 0.80f), new Vector2(0.5f, 0.86f), Turuncu, FontStyle.Bold, TextAnchor.MiddleLeft);
        haritaKart = new Image[HARITALAR.Length];
        for (int i = 0; i < HARITALAR.Length; i++)
        {
            int ii = i; float kgen = 0.92f / HARITALAR.Length; float x0 = 0.04f + i * kgen;
            var kart = Kutu(macPanel.transform, "Kart_" + i, new Vector2(x0, 0.53f), new Vector2(x0 + kgen - 0.02f, 0.79f), new Color(1, 1, 1, 0.05f));
            var b = kart.AddComponent<Button>(); b.onClick.AddListener(() => { Harita = ii; Yaz(); });
            haritaKart[i] = kart.GetComponent<Image>();
            Yazi(kart.transform, HARITALAR[i].ad, HARITALAR.Length > 2 ? 24 : 30, new Vector2(0.05f, 0.55f), new Vector2(0.95f, 0.9f), Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
            Yazi(kart.transform, HARITALAR[i].aciklama + (HARITALAR[i].sahne == "SedirSokak" && GorevKatalogu.Bul("SedirSokak") is Gorev sg && Profil.EnIyiNot(sg.id) != "" ? $"\nEn iyi not: {Profil.EnIyiNot(sg.id)}" : ""), HARITALAR.Length > 2 ? 16 : 19, new Vector2(0.05f, 0.1f), new Vector2(0.95f, 0.55f), Soluk, FontStyle.Normal, TextAnchor.UpperLeft);
        }
        modYazi = Secenek(macPanel.transform, "MOD", 0.44f, () => { Mod = (Mod + 1) % 3; PlayerPrefs.SetInt("mod", Mod); Yaz(); });
        tarafYazi = Secenek(macPanel.transform, "TAKIM", 0.365f, () => { taraf = 1 - taraf; Yaz(); });
        zorlukYazi = Secenek(macPanel.transform, "BOT ZORLUĞU", 0.29f, () => { Zorluk = (Zorluk + 1) % 3; PlayerPrefs.SetInt("zorluk", Zorluk); Yaz(); });
        hedefYazi = Secenek(macPanel.transform, "HEDEF", 0.215f, () =>
        {
            if (Mod == 0) { Hedef = Hedef >= 100 ? 25 : Hedef + 25; PlayerPrefs.SetInt("hedef", Hedef); }
            else { RauntHedef = RauntHedef >= 9 ? 3 : RauntHedef + 2; PlayerPrefs.SetInt("raunthedef", RauntHedef); }
            Yaz();
        });
        hedefEtiket = SonEtiket(macPanel.transform);
        sureYazi = Secenek(macPanel.transform, "SÜRE", 0.14f, () => { SureDk = SureDk >= 20 ? 5 : SureDk + 5; PlayerPrefs.SetInt("sure", SureDk); Yaz(); });
        sureEtiket = SonEtiket(macPanel.transform); sureSatir = sureYazi.transform.parent.gameObject;
        var basla = Kutu(macPanel.transform, "Basla", new Vector2(0.62f, 0.03f), new Vector2(0.96f, 0.12f), Turuncu);
        basla.AddComponent<Button>().onClick.AddListener(() => { if (Harita != MevcutHarita) SahneYukle(Harita, true); else Basla(); });
        Yazi(basla.transform, "BAŞLAT  ›", 34, Vector2.zero, Vector2.one, new Color(0.08f, 0.06f, 0.04f), FontStyle.Bold, TextAnchor.MiddleCenter);
        var geri = Kutu(macPanel.transform, "Geri", new Vector2(0.04f, 0.03f), new Vector2(0.24f, 0.12f), new Color(1, 1, 1, 0.06f));
        geri.AddComponent<Button>().onClick.AddListener(() => Goster(anaPanel));
        Yazi(geri.transform, "‹ GERİ", 26, Vector2.zero, Vector2.one, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);

        // ayarlar: sekmeler (OYUN · GÖRÜNTÜ)
        ayarPanel = Kutu(karartma.transform, "Ayarlar", new Vector2(0.37f, 0.12f), new Vector2(0.97f, 0.88f), Panel0);
        Yazi(ayarPanel.transform, "AYARLAR", 36, new Vector2(0.04f, 0.88f), new Vector2(0.5f, 0.97f), Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
        string[] sekmeAd = { "OYUN", "GÖRÜNTÜ", "KAMERA", "ARAYÜZ" };
        sekmeler = new GameObject[sekmeAd.Length]; sekmeDugme = new Image[sekmeAd.Length];
        for (int i = 0; i < sekmeAd.Length; i++)
        {
            int ii = i; float x0 = 0.04f + i * 0.23f;
            var d = Kutu(ayarPanel.transform, "Sekme_" + sekmeAd[i], new Vector2(x0, 0.80f), new Vector2(x0 + 0.21f, 0.86f), new Color(1, 1, 1, 0.05f));
            d.AddComponent<Button>().onClick.AddListener(() => SekmeSec(ii));
            sekmeDugme[i] = d.GetComponent<Image>();
            Yazi(d.transform, sekmeAd[i], 22, Vector2.zero, Vector2.one, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            var ic = new GameObject("Icerik_" + sekmeAd[i], typeof(RectTransform)); ic.transform.SetParent(ayarPanel.transform, false);
            var rt = (RectTransform)ic.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            sekmeler[i] = ic;
        }
        // OYUN
        var oy = sekmeler[0].transform;
        IsimAlani(oy, 0.69f);
        Kaydirici(oy, Dil.D("FARE HASSASİYETİ", "MOUSE SENSITIVITY"), 0.59f, 0.2f, 3f, PlayerPrefs.GetFloat("fare", 1f), d => { PlayerPrefs.SetFloat("fare", d); var k = FindFirstObjectByType<BodycamKontrol>(); if (k) k.fareCarpani = d; });
        Kaydirici(oy, Dil.D("GÖRÜŞ AÇISI (DİKEY °)", "FIELD OF VIEW (VERTICAL °)"), 0.49f, 55f, 85f, Camera.main ? Camera.main.fieldOfView : 72f, d => { PlayerPrefs.SetFloat("fov", d); if (Camera.main) Camera.main.fieldOfView = d; });
        Kaydirici(oy, Dil.D("ANA SES", "MASTER VOLUME"), 0.39f, 0f, 1f, AudioListener.volume, d => { PlayerPrefs.SetFloat("ses", d); AudioListener.volume = d; });
        Kaydirici(oy, Dil.D("MÜZİK", "MUSIC"), 0.19f, 0f, 1f, PlayerPrefs.GetFloat("muzik", 0.8f), d => { PlayerPrefs.SetFloat("muzik", d); if (menuMuzik) menuMuzik.volume = 0.35f * d; });
        isabetYazi = SecenekIki(oy, "İSABET GÖSTERGESİ", 0.29f, y => { IsabetGostergesi.Acik = !IsabetGostergesi.Acik; Yaz(); });
        nisStilYazi = SecenekIki(oy, Dil.D("NİŞANGÂH", "CROSSHAIR"), 0.10f, y => { int n = VantaHUD.NISANGAH_AD.Length; VantaHUD.NisangahStil = (VantaHUD.NisangahStil + y + n) % n; Yaz(); });
        nisRenkYazi = SecenekIki(oy, Dil.D("NİŞANGÂH RENGİ", "CROSSHAIR COLOR"), 0.02f, y => { int n = VantaHUD.NISANGAH_RENK_AD.Length; VantaHUD.NisangahRenk = (VantaHUD.NisangahRenk + y + n) % n; Yaz(); });
        // ARAYÜZ: altyazı seçenekleri (VantaHUD 5A)
        var ay = sekmeler[3].transform;
        altAcikYazi = SecenekIki(ay, Dil.D("ALTYAZI", "SUBTITLES"), 0.69f, y => { VantaHUD.AltyaziAcik = !VantaHUD.AltyaziAcik; Yaz(); });
        altBoyYazi = SecenekIki(ay, Dil.D("ALTYAZI BOYUTU", "SUBTITLE SIZE"), 0.60f, y => { VantaHUD.AltyaziBoy = (VantaHUD.AltyaziBoy + y + 3) % 3; Yaz(); });
        altAdYazi = SecenekIki(ay, Dil.D("KONUŞANIN ADI", "SPEAKER NAME"), 0.51f, y => { VantaHUD.AltyaziAd = !VantaHUD.AltyaziAd; Yaz(); });
        altArkaYazi = SecenekIki(ay, Dil.D("ALTYAZI ARKA PLANI", "SUBTITLE BACKGROUND"), 0.42f, y => { VantaHUD.AltyaziArka = (VantaHUD.AltyaziArka + y + 3) % 3; Yaz(); });
        icerikYazi = SecenekIki(ay, Dil.D("İÇERİK UYARILARI", "CONTENT WARNINGS"), 0.30f, y => { VantaIcerikUyari.Acik = !VantaIcerikUyari.Acik; Yaz(); });
        Kaydirici(ay, Dil.D("PARLAKLIK", "BRIGHTNESS"), 0.18f, 0f, 1f, PlayerPrefs.GetFloat("parlaklik", 0.5f), d => { PlayerPrefs.SetFloat("parlaklik", d); VantaAcilis.ParlaklikUygula(d); });
        // KAMERA: vücut kamerası efektleri (varsayılan kapalı)
        var km = sekmeler[2].transform;
        kamHazirYazi = SecenekIki(km, "VÜCUT KAMERASI", 0.71f, y => { KameraAyar.Hazir = (KameraAyar.Hazir + y + 4) % 4; KameraAyar.Uygula(); KamKaydiricilar(); Yaz(); });
        kamLens = Kaydirici(km, "BALIKGÖZÜ LENS", 0.61f, 0f, 1f, KameraAyar.Lens, d => { if (kamYukleniyor) return; KameraAyar.Lens = d; KameraAyar.Uygula(); Yaz(); });
        kamGren = Kaydirici(km, "SENSÖR GRENİ (KARANLIKTA)", 0.51f, 0f, 1f, KameraAyar.Gren, d => { if (kamYukleniyor) return; KameraAyar.Gren = d; KameraAyar.Uygula(); Yaz(); });
        kamKeskin = Kaydirici(km, "KESKİNLEŞTİRME", 0.41f, 0f, 1f, KameraAyar.Keskin, d => { if (kamYukleniyor) return; KameraAyar.Keskin = d; KameraAyar.Uygula(); Yaz(); });
        kamDamgaYazi = SecenekIki(km, "KAYIT DAMGASI", 0.31f, y => { KameraAyar.Damga = !KameraAyar.Damga; KameraAyar.Uygula(); Yaz(); });
        nvgFosforYazi = SecenekIki(km, "GECE GÖRÜŞÜ FOSFOR", 0.225f, y => { GeceGorus.Fosfor = (GeceGorus.Fosfor + y + 3) % 3; Yaz(); });
        nvgTupYazi = SecenekIki(km, "GECE GÖRÜŞÜ GÖRÜNÜM", 0.145f, y => { GeceGorus.Tup = (GeceGorus.Tup + y + 3) % 3; Yaz(); });
        Yazi(km, "Vücut kamerası görüntüsü: balıkgözü, gölgede gren, keskinleştirme, köşe kararması ve tarih-saat damgası. Varsayılan temiz.", 16, new Vector2(0.27f, 0.02f), new Vector2(0.96f, 0.13f), Soluk, FontStyle.Normal, TextAnchor.UpperLeft);
        // GÖRÜNTÜ
        var gr = sekmeler[1].transform;
        onAyarYazi = SecenekIki(gr, "ÖN AYAR", 0.71f, y => { GrafikAyar.OnAyar = (GrafikAyar.OnAyar + y + 4) % 4; GrafikAyar.Uygula(); if (olcekKaydirici) olcekKaydirici.value = GrafikAyar.Olcek * 100f; Yaz(); });
        olcekKaydirici = Kaydirici(gr, "İÇ ÇÖZÜNÜRLÜK (%)", 0.63f, 50f, 100f, GrafikAyar.Olcek * 100f, d => GrafikAyar.Olcek = Mathf.Round(d) / 100f);
        cozYazi = SecenekIki(gr, "ÇÖZÜNÜRLÜK", 0.55f, y =>
        {
            var l = GrafikAyar.Cozunurlukler(); if (cozI < 0) cozI = MevcutCoz(l);
            cozI = (cozI + y + l.Length) % l.Length; GrafikAyar.EkranAyarla(l[cozI].width, l[cozI].height, GrafikAyar.EkranKipI); Yaz();
        });
        kipYazi = SecenekIki(gr, "EKRAN", 0.47f, y => { int kip = (GrafikAyar.EkranKipI + y + 3) % 3; var l = GrafikAyar.Cozunurlukler(); var r = l[cozI >= 0 ? cozI : MevcutCoz(l)]; GrafikAyar.EkranAyarla(r.width, r.height, kip); Yaz(); });
        vsyncYazi = SecenekIki(gr, "DİKEY EŞİTLEME", 0.39f, y => { GrafikAyar.DikeyEsitleme = !GrafikAyar.DikeyEsitleme; GrafikAyar.Uygula(); Yaz(); });
        fpsYazi = SecenekIki(gr, "FPS SINIRI", 0.31f, y => { int n = GrafikAyar.FPS_SINIR.Length; GrafikAyar.FpsSinirI = (GrafikAyar.FpsSinirI + y + n) % n; GrafikAyar.Uygula(); Yaz(); });
        Kaydirici(gr, "HAREKET BULANIKLIĞI", 0.23f, 0f, 1f, PlayerPrefs.GetFloat("bulaniklik", 0f), d => { PlayerPrefs.SetFloat("bulaniklik", d); BulaniklikUygula(d); });
        gostergeYazi = SecenekIki(gr, "PERFORMANS GÖSTERGESİ", 0.15f, y => { GrafikAyar.Gosterge += y; Yaz(); });
        var kay = Kutu(gr, "Kayitlar", new Vector2(0.56f, 0.03f), new Vector2(0.96f, 0.12f), new Color(1, 1, 1, 0.06f));
        kay.AddComponent<Button>().onClick.AddListener(() => { if (Performans.Ornek) Performans.Ornek.Yaz(); Application.OpenURL("file://" + Performans.Klasor); });
        Yazi(kay.transform, "PERFORMANS KAYITLARI ›", 22, Vector2.zero, Vector2.one, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
        var ag = Kutu(ayarPanel.transform, "Geri", new Vector2(0.04f, 0.03f), new Vector2(0.24f, 0.12f), new Color(1, 1, 1, 0.06f));
        ag.AddComponent<Button>().onClick.AddListener(() => Goster(oyunBasladi ? durakPanel : anaPanel));
        Yazi(ag.transform, "‹ GERİ", 26, Vector2.zero, Vector2.one, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
        SekmeSec(0);

        // kontroller
        kontrolPanel = Kutu(karartma.transform, "Kontroller", new Vector2(0.37f, 0.12f), new Vector2(0.97f, 0.88f), Panel0);
        Yazi(kontrolPanel.transform, Dil.D("KONTROLLER", "CONTROLS"), 36, new Vector2(0.04f, 0.88f), new Vector2(0.96f, 0.97f), Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
        // M6: tıkla → yeni tuşa bas (Esc iptal). İki sütun; altta sabit fare/sayı tuşları ve kumanda düzeni.
        Yazi(kontrolPanel.transform, Dil.D("Değiştirmek için tıkla, sonra yeni tuşa bas (Esc: iptal)", "Click to rebind, then press the new key (Esc: cancel)"), 17, new Vector2(0.04f, 0.84f), new Vector2(0.96f, 0.88f), Soluk, FontStyle.Normal, TextAnchor.MiddleLeft);
        tusYazilari = new Text[Tuslar.HEPSI.Length];
        for (int i = 0; i < Tuslar.HEPSI.Length; i++)
        {
            int ii = i, sut = i / 10, sat = i % 10; float x0 = 0.04f + sut * 0.47f, y1 = 0.83f - sat * 0.058f;
            Yazi(kontrolPanel.transform, Dil.D(Tuslar.HEPSI[i].ad, Tuslar.HEPSI[i].adEn), 19, new Vector2(x0, y1 - 0.05f), new Vector2(x0 + 0.25f, y1), Color.white, FontStyle.Normal, TextAnchor.MiddleLeft);
            var kd = Kutu(kontrolPanel.transform, "Tus_" + i, new Vector2(x0 + 0.26f, y1 - 0.05f), new Vector2(x0 + 0.44f, y1 - 0.005f), new Color(1, 1, 1, 0.06f));
            kd.AddComponent<Button>().onClick.AddListener(() => { bekleyenTus = ii; TusYaz(); });
            tusYazilari[i] = Yazi(kd.transform, "", 19, Vector2.zero, Vector2.one, Turuncu, FontStyle.Bold, TextAnchor.MiddleCenter);
        }
        Yazi(kontrolPanel.transform, "Sol / sağ tık: ateş / nişan  ·  1–7, tekerlek: silah  ·  K: kimyasal çubuk  ·  F3: performans\n" +
             "Kumanda: sol çubuk hareket · sağ çubuk bakış · RT ateş · LT nişan · A engel aş · B çömel · X etkileşim · Y şarjör · LB/RB eğil · ok tuşları: gece görüşü, bomba, yat",
             16, new Vector2(0.04f, 0.1f), new Vector2(0.96f, 0.24f), Soluk, FontStyle.Normal, TextAnchor.UpperLeft);
        var sf = Kutu(kontrolPanel.transform, "Sifirla", new Vector2(0.04f, 0.02f), new Vector2(0.3f, 0.08f), new Color(1, 1, 1, 0.06f));
        sf.AddComponent<Button>().onClick.AddListener(() => { Tuslar.Sifirla(); bekleyenTus = -1; TusYaz(); });
        Yazi(sf.transform, Dil.D("VARSAYILANA DÖN", "RESET DEFAULTS"), 18, Vector2.zero, Vector2.one, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
        TusYaz();
        // emeği geçenler (CC BY atıfları zorunlu): Resources/krediler.txt
        kredPanel = Kutu(karartma.transform, "Krediler", new Vector2(0.37f, 0.06f), new Vector2(0.97f, 0.94f), Panel0);
        var kt = Resources.Load<TextAsset>("krediler");
        var ky = Yazi(kredPanel.transform, kt ? kt.text : "SAHA KAYDI", 18, new Vector2(0.04f, 0.12f), new Vector2(0.96f, 0.97f), Color.white, FontStyle.Normal, TextAnchor.UpperLeft);
        ky.resizeTextForBestFit = true; ky.resizeTextMinSize = 9; ky.resizeTextMaxSize = 18;
        var krg = Kutu(kredPanel.transform, "Geri", new Vector2(0.04f, 0.02f), new Vector2(0.24f, 0.09f), new Color(1, 1, 1, 0.06f));
        krg.AddComponent<Button>().onClick.AddListener(() => Goster(anaPanel));
        Yazi(krg.transform, "‹ GERİ", 26, Vector2.zero, Vector2.one, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
        var kg = Kutu(kontrolPanel.transform, "Geri", new Vector2(0.04f, 0.03f), new Vector2(0.24f, 0.10f), new Color(1, 1, 1, 0.06f));
        kg.AddComponent<Button>().onClick.AddListener(() => Goster(oyunBasladi ? durakPanel : anaPanel));
        Yazi(kg.transform, "‹ GERİ", 26, Vector2.zero, Vector2.one, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);

        // sürüm notları (ana menüde sağ altta)
        notlar = Kutu(karartma.transform, "Notlar", new Vector2(0.66f, 0.06f), new Vector2(0.97f, 0.36f), new Color(0.02f, 0.022f, 0.026f, 0.7f));
        Yazi(notlar.transform, "SÜRÜM 0.10  ·  YENİLER", 22, new Vector2(0.06f, 0.80f), new Vector2(0.94f, 0.95f), Turuncu, FontStyle.Bold, TextAnchor.MiddleLeft);
        Yazi(notlar.transform, "• Bomba ve rehine kurtarma modları, raunt ve teçhizat\n• Flaş, sis ve el bombası · kapı açma, tekmeleme\n• Siper alan, yandan saran, birbirine seslenen botlar\n• Görüntü ayarları, performans göstergesi ve kaydı\n• Vücut kamerası efektleri (isteğe bağlı), tam vücut",
             18, new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.80f), Soluk, FontStyle.Normal, TextAnchor.UpperLeft);
    }

    /// <summary>Secenek'in az önce eklediği etiket yazısı (sağdaki kutudan bir önceki kardeş).</summary>
    static Text SonEtiket(Transform eb) => eb.GetChild(eb.childCount - 2).GetComponent<Text>();

    int MevcutHarita => Mathf.Max(0, System.Array.FindIndex(HARITALAR, h => h.sahne == SceneManager.GetActiveScene().name));

    GameObject Kutu(Transform eb, string ad, Vector2 min, Vector2 max, Color renk)
    {
        var g = new GameObject(ad, typeof(RectTransform), typeof(Image)); g.transform.SetParent(eb, false);
        var r = (RectTransform)g.transform; r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero;
        var im = g.GetComponent<Image>(); im.color = renk; im.raycastTarget = renk.a > 0.01f;
        return g;
    }

    GameObject Panel(Transform eb, string ad)
    {
        var g = new GameObject(ad, typeof(RectTransform)); g.transform.SetParent(eb, false);
        var r = (RectTransform)g.transform; r.anchorMin = new Vector2(0.085f, 0.14f); r.anchorMax = new Vector2(0.95f, 0.62f); r.offsetMin = r.offsetMax = Vector2.zero;
        return g;
    }

    Text Yazi(Transform eb, string s, int boy, Vector2 min, Vector2 max, Color renk, FontStyle stil, TextAnchor hiza)
    {
        var g = new GameObject("Yazi", typeof(RectTransform), typeof(Text)); g.transform.SetParent(eb, false);
        var r = (RectTransform)g.transform; r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero;
        var t = g.GetComponent<Text>(); t.font = yazi; t.text = s; t.fontSize = boy; t.color = renk; t.fontStyle = stil; t.alignment = hiza; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    Text Dugme(Transform eb, string s, float sira, UnityEngine.Events.UnityAction tik, bool vurgulu = false)
    {
        float y1 = 1f - sira * 0.19f, y0 = y1 - 0.15f;
        var g = Kutu(eb, "Dugme_" + s, new Vector2(0, y0), new Vector2(1, y1), new Color(1, 1, 1, vurgulu ? 0.07f : 0.02f));
        var b = g.AddComponent<Button>(); b.onClick.AddListener(tik);
        var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(1.6f, 1.2f, 0.7f, 1f); cb.pressedColor = new Color(2f, 1.4f, 0.8f, 1f); cb.selectedColor = cb.normalColor; cb.colorMultiplier = 3f; b.colors = cb;
        var cizgi = Kutu(g.transform, "Cizgi", new Vector2(0, 0), new Vector2(0.008f, 1), Turuncu); cizgi.GetComponent<Image>().raycastTarget = false;
        return Yazi(g.transform, s, vurgulu ? 40 : 34, new Vector2(0.05f, 0), new Vector2(1, 1), Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
    }

    Text Secenek(Transform eb, string etiket, float y, UnityEngine.Events.UnityAction tik)
    {
        Yazi(eb, etiket, 22, new Vector2(0.04f, y), new Vector2(0.4f, y + 0.065f), Soluk, FontStyle.Bold, TextAnchor.MiddleLeft);
        var g = Kutu(eb, "Secenek_" + etiket, new Vector2(0.42f, y), new Vector2(0.96f, y + 0.065f), new Color(1, 1, 1, 0.05f));
        g.AddComponent<Button>().onClick.AddListener(tik);
        Yazi(g.transform, "‹  ›", 24, new Vector2(0.85f, 0), new Vector2(0.98f, 1), Turuncu, FontStyle.Bold, TextAnchor.MiddleRight);
        return Yazi(g.transform, "", 26, new Vector2(0.04f, 0), new Vector2(0.85f, 1), Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
    }

    Slider Kaydirici(Transform eb, string ad, float y, float min, float max, float deger, System.Action<float> degisti)
    {
        Yazi(eb, ad, 22, new Vector2(0.04f, y), new Vector2(0.4f, y + 0.07f), Soluk, FontStyle.Bold, TextAnchor.MiddleLeft);
        var arka = Kutu(eb, "Ray_" + ad, new Vector2(0.42f, y + 0.025f), new Vector2(0.84f, y + 0.045f), new Color(1, 1, 1, 0.15f));
        var dolu = Kutu(arka.transform, "Dolu", Vector2.zero, Vector2.one, Turuncu); dolu.GetComponent<Image>().raycastTarget = false;
        var tutamak = Kutu(arka.transform, "Tutamak", new Vector2(0, -1.2f), new Vector2(0, 2.2f), Color.white);
        ((RectTransform)tutamak.transform).sizeDelta = new Vector2(14, 0);
        var sl = arka.AddComponent<Slider>(); sl.fillRect = (RectTransform)dolu.transform; sl.handleRect = (RectTransform)tutamak.transform; sl.targetGraphic = tutamak.GetComponent<Image>();
        sl.minValue = min; sl.maxValue = max; sl.value = deger;
        var degerYazi = Yazi(eb, deger.ToString(max > 10 ? "0" : "0.00"), 22, new Vector2(0.86f, y), new Vector2(0.96f, y + 0.07f), Color.white, FontStyle.Normal, TextAnchor.MiddleLeft);
        sl.onValueChanged.AddListener(d => { degerYazi.text = d.ToString(max > 10 ? "0" : "0.00"); degisti(d); });
        return sl;
    }

    /// <summary>İki oklu seçenek: sol yarı geri (‹), sağ yarı ileri (›).</summary>
    Text SecenekIki(Transform eb, string etiket, float y, System.Action<int> degis)
    {
        Yazi(eb, etiket, 22, new Vector2(0.04f, y), new Vector2(0.42f, y + 0.065f), Soluk, FontStyle.Bold, TextAnchor.MiddleLeft);
        var g = Kutu(eb, "Secenek_" + etiket, new Vector2(0.42f, y), new Vector2(0.96f, y + 0.065f), new Color(1, 1, 1, 0.05f));
        var sol = Kutu(g.transform, "Geri", new Vector2(0, 0), new Vector2(0.15f, 1), new Color(1, 1, 1, 0.04f)); sol.AddComponent<Button>().onClick.AddListener(() => degis(-1));
        Yazi(sol.transform, "‹", 30, Vector2.zero, Vector2.one, Turuncu, FontStyle.Bold, TextAnchor.MiddleCenter);
        var sag = Kutu(g.transform, "Ileri", new Vector2(0.85f, 0), new Vector2(1, 1), new Color(1, 1, 1, 0.04f)); sag.AddComponent<Button>().onClick.AddListener(() => degis(1));
        Yazi(sag.transform, "›", 30, Vector2.zero, Vector2.one, Turuncu, FontStyle.Bold, TextAnchor.MiddleCenter);
        return Yazi(g.transform, "", 24, new Vector2(0.15f, 0), new Vector2(0.85f, 1), Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
    }

    void SekmeSec(int i)
    {
        sekme = i;
        for (int k = 0; k < sekmeler.Length; k++) { sekmeler[k].SetActive(k == i); sekmeDugme[k].color = k == i ? new Color(0.95f, 0.62f, 0.22f, 0.32f) : new Color(1, 1, 1, 0.05f); }
        Yaz();
    }

    static int MevcutCoz(Resolution[] l)
    {
        for (int i = 0; i < l.Length; i++) if (l[i].width == Screen.width && l[i].height == Screen.height) return i;
        return l.Length - 1;
    }

    void IsimAlani(Transform eb, float y)
    {
        Yazi(eb, "OYUNCU ADI", 22, new Vector2(0.04f, y), new Vector2(0.4f, y + 0.07f), Soluk, FontStyle.Bold, TextAnchor.MiddleLeft);
        var g = Kutu(eb, "Isim", new Vector2(0.42f, y), new Vector2(0.84f, y + 0.07f), new Color(1, 1, 1, 0.07f));
        var t = Yazi(g.transform, "", 26, new Vector2(0.04f, 0), new Vector2(0.96f, 1), Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
        var alan = g.AddComponent<InputField>(); alan.textComponent = t; alan.characterLimit = 16; alan.text = Istatistik.OyuncuAdi;
        alan.onEndEdit.AddListener(s => { s = s.Trim(); if (s.Length > 0) PlayerPrefs.SetString("isim", s.ToUpperInvariant()); alan.text = Istatistik.OyuncuAdi; });
    }

    // ---------- akış ----------
    void Goster(GameObject panel)
    {
        anaPanel.SetActive(panel == anaPanel); macPanel.SetActive(panel == macPanel); ayarPanel.SetActive(panel == ayarPanel);
        kontrolPanel.SetActive(panel == kontrolPanel); durakPanel.SetActive(panel == durakPanel); if (kredPanel) kredPanel.SetActive(panel == kredPanel);
        notlar.SetActive(panel == anaPanel && !oyunBasladi);
        karartma.SetActive(panel != null);
        Acik = panel != null; BodycamKontrol.Duraklatildi = Acik;
        if (tuval) tuval.enabled = !(hikaye && panel == durakPanel);   // hikâye ESC'sini VantaHUD çizer (sol menü + Deniz'in defteri)
        if (silah) silah.enabled = !Acik;
        Time.timeScale = Acik ? 0f : 1f;
        Cursor.lockState = Acik ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = Acik;
        Yaz();
    }

    void SahneYukle(int harita, bool basla)
    {
        Time.timeScale = 1; MacSuruyor = basla; SecilenTaraf = taraf; Harita = harita;
        string ad = HARITALAR[Mathf.Clamp(harita, 0, HARITALAR.Length - 1)].sahne;
        if (Application.CanStreamedLevelBeLoaded(ad)) SceneManager.LoadScene(ad);
        else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>Oyun içi duraklatma panelini aç (ESC ile aynı).</summary>
    public void Duraklat() { if (oyunBasladi && !Acik) Goster(durakPanel); }

    void Basla()
    {
        oyunBasladi = true; Goster(null);
        SecilenTaraf = taraf; MacSuruyor = true;
        TakimMaci.Hedef = Hedef; TakimMaci.Sure = SureDk * 60f; Bot.Zorluk = Zorluk;
        TakimMaci.SecMod = (TakimMaci.Mod)Mod; TakimMaci.RauntHedef = RauntHedef;
        if (TakimMaci.Ornek) TakimMaci.Ornek.Basla(taraf);
        if (BaskinGorevi.Ornek && BaskinGorevi.Ornek.SuFaz == BaskinGorevi.Faz.Brifing) BaskinGorevi.Ornek.Brifing();   // baskın: önce brifing ekranı
    }

    public void Devam() => Goster(null);
    public void AyarAc() => Goster(ayarPanel);
    public void KontrolAc() => Goster(kontrolPanel);
    /// <summary>Hikâye: bölümü baştan yükler (açılış sinematiği oturumda bir kez oynar).</summary>
    public void BolumuYenidenBaslat() { Time.timeScale = 1; Goster(null); VantaYukleme.Yukle(SceneManager.GetActiveScene().name); }
    public void AnaMenuyeDon() { Time.timeScale = 1; MacSuruyor = false; SceneManager.LoadScene(0); }

    /// <summary>Görsel test (Vitrin): 0 ana menü, 1 maç kur, 2 ayarlar/görüntü, 3 ayarlar/kamera, -1 kapat.</summary>
    void VitrinPanel(int i)
    {
        if (i < 0) { Goster(null); return; }
        Goster(i == 0 ? anaPanel : (i == 1 ? macPanel : ayarPanel));
        if (i >= 2) SekmeSec(i == 2 ? 1 : 2);
    }

    void Yaz()
    {
        if (profilYazi) profilYazi.text = Profil.Ozet;
        if (tarafYazi) tarafYazi.text = taraf == 0 ? "ÖZEL HAREKÂT" : "SİLAHLI GRUP";
        if (zorlukYazi) zorlukYazi.text = new[] { "KOLAY", "NORMAL", "ZOR" }[Mathf.Clamp(Zorluk, 0, 2)];
        if (modYazi) modYazi.text = TakimMaci.MOD_AD[Mathf.Clamp(Mod, 0, 2)];
        if (hedefYazi) hedefYazi.text = Mod == 0 ? Hedef + " ÖLDÜRME" : $"İLK {RauntHedef} RAUNT";
        if (hedefEtiket) hedefEtiket.text = Mod == 0 ? "ÖLDÜRME HEDEFİ" : "RAUNT HEDEFİ";
        if (sureSatir) { sureSatir.SetActive(Mod == 0); if (sureEtiket) sureEtiket.gameObject.SetActive(Mod == 0); }
        if (sureYazi) sureYazi.text = SureDk + " DAKİKA";
        if (onAyarYazi) onAyarYazi.text = GrafikAyar.ON_AYAR[GrafikAyar.OnAyar];
        if (cozYazi) cozYazi.text = $"{Screen.width} × {Screen.height}";
        if (kipYazi) kipYazi.text = GrafikAyar.EKRAN_KIP[GrafikAyar.EkranKipI];
        if (vsyncYazi) vsyncYazi.text = GrafikAyar.DikeyEsitleme ? "AÇIK" : "KAPALI";
        if (fpsYazi) { int f = GrafikAyar.FPS_SINIR[GrafikAyar.FpsSinirI]; fpsYazi.text = f == 0 ? "SINIRSIZ" : f + " FPS"; }
        if (gostergeYazi) gostergeYazi.text = new[] { "KAPALI", "FPS", "AYRINTILI" }[GrafikAyar.Gosterge];
        if (isabetYazi) isabetYazi.text = IsabetGostergesi.Acik ? "AÇIK" : "KAPALI";
        if (nisStilYazi) nisStilYazi.text = VantaHUD.NISANGAH_AD[VantaHUD.NisangahStil];
        if (nisRenkYazi) nisRenkYazi.text = VantaHUD.NISANGAH_RENK_AD[VantaHUD.NisangahRenk];
        if (altAcikYazi) altAcikYazi.text = VantaHUD.AltyaziAcik ? "AÇIK" : "KAPALI";
        if (altBoyYazi) altBoyYazi.text = VantaHUD.ALTYAZI_BOY_AD[VantaHUD.AltyaziBoy];
        if (altAdYazi) altAdYazi.text = VantaHUD.AltyaziAd ? "AÇIK" : "KAPALI";
        if (altArkaYazi) altArkaYazi.text = VantaHUD.ALTYAZI_ARKA_AD[VantaHUD.AltyaziArka];
        if (icerikYazi) icerikYazi.text = VantaIcerikUyari.Acik ? "AÇIK" : "KAPALI";
        if (kamHazirYazi) kamHazirYazi.text = KameraAyar.HAZIR[KameraAyar.Hazir];
        if (kamDamgaYazi) kamDamgaYazi.text = KameraAyar.Damga ? "AÇIK" : "KAPALI";
        if (nvgFosforYazi) nvgFosforYazi.text = GeceGorus.FOSFOR_AD[GeceGorus.Fosfor];
        if (nvgTupYazi) nvgTupYazi.text = GeceGorus.TUP_AD[GeceGorus.Tup];
        if (haritaKart != null)
            for (int i = 0; i < haritaKart.Length; i++)
            {
                bool var = Application.isPlaying && (Application.CanStreamedLevelBeLoaded(HARITALAR[i].sahne) || i == MevcutHarita);
                haritaKart[i].color = i == Harita ? new Color(0.95f, 0.62f, 0.22f, 0.28f) : new Color(1, 1, 1, var ? 0.05f : 0.02f);
            }
    }

    /// <summary>Hareket bulanıklığı (ayarlardan, varsayılan kapalı): genel hacim profilinin kopyasında şiddet.</summary>
    static void BulaniklikUygula(float d)
    {
        var v = System.Array.Find(FindObjectsByType<Volume>(FindObjectsSortMode.None), x => x.isGlobal); if (!v) return;
        if (!v.profile.TryGet<UnityEngine.Rendering.HighDefinition.MotionBlur>(out var mb)) mb = v.profile.Add<UnityEngine.Rendering.HighDefinition.MotionBlur>(true);
        mb.active = true; mb.intensity.Override(d * 0.6f);
    }

    void TusYaz()
    {
        if (tusYazilari == null) return;
        for (int i = 0; i < tusYazilari.Length; i++) tusYazilari[i].text = i == bekleyenTus ? "· · ·" : Tuslar.TusAdi(Tuslar.HEPSI[i].id).ToUpperInvariant();
    }

    void Update()
    {
        kayitT += Time.unscaledDeltaTime;
        if (menuMuzik && oyunBasladi) { menuMuzik.volume = Mathf.MoveTowards(menuMuzik.volume, 0f, Time.unscaledDeltaTime * 0.25f); if (menuMuzik.volume <= 0f) { Destroy(menuMuzik); menuMuzik = null; } }
        if (bekleyenTus >= 0 && Keyboard.current != null)
        {
            var kb = Keyboard.current;
            if (kb.escapeKey.wasPressedThisFrame) { bekleyenTus = -1; TusYaz(); return; }
            foreach (var tk in kb.allKeys)
                if (tk != null && tk.wasPressedThisFrame) { Tuslar.Ata(Tuslar.HEPSI[bekleyenTus].id, tk.keyCode); bekleyenTus = -1; TusYaz(); break; }
            return;
        }
        if (ayarPanel && ayarPanel.activeSelf && Time.frameCount % 15 == 0) Yaz();   // çözünürlük değişikliği bir kare sonra görünür
        if (kayit) { int s = (int)kayitT; kayit.text = ((s % 2 == 0) ? "●" : "  ") + $"  KAYIT  {s / 3600:00}:{s / 60 % 60:00}:{s % 60:00}"; }
        // ana menüde arka plan: oyuncu kamerası yavaşça döner (canlı harita görüntüsü)
        if (Acik && !oyunBasladi) { var o = OyuncuHedef.Ornek; if (o) o.transform.Rotate(0, Time.unscaledDeltaTime * 4f, 0); }
        var k = Keyboard.current;
        if (k != null && k.escapeKey.wasPressedThisFrame)
        {
            if (oyunBasladi) { if (!Acik) Goster(durakPanel); else Goster(durakPanel.activeSelf ? null : durakPanel); }
            else if (Acik && !anaPanel.activeSelf) Goster(anaPanel);
        }
    }
}
