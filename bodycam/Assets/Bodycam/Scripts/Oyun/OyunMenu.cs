using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Ana menü + duraklatma menüsü + ayarlar (kodla kurulur; sahne dosyasına bağımlı değil).
// Arkada oyunun canlı bodycam görüntüsü loş durur; menü açıkken zaman durur.
public class OyunMenu : MonoBehaviour
{
    public static OyunMenu Ornek;
    public static bool Acik { get; private set; }
    public HazirSilah silah;
    public BodycamSikistirma bodycam;   // lens ayarı için (çalışma anında profilden bulunur)

    Font yazi; Canvas tuval; GameObject anaPanel, ayarPanel, durakPanel, karartma; Text kayit, tarafYazi, kaliteYazi;
    bool oyunBasladi; int taraf; float kayitT;
    static readonly Color Turuncu = new Color(0.95f, 0.62f, 0.22f), Soluk = new Color(0.82f, 0.82f, 0.78f), Kirmizi = new Color(0.9f, 0.12f, 0.1f);

    public static int SecilenTaraf;     // 0 Özel Harekât, 1 Silahlı Grup
    public static bool MacSuruyor;      // raunt arası sahne yeniden yüklenir: menü tekrar açılmaz
    void Awake() { Ornek = this; }

    void Start()
    {
        yazi = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (!FindFirstObjectByType<EventSystem>()) { var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<InputSystemUIInputModule>(); }
        try { var v = System.Array.Find(FindObjectsByType<Volume>(FindObjectsSortMode.None), x => x.isGlobal); if (v && v.profile.TryGet(out BodycamSikistirma bs)) bodycam = bs; }
        catch (System.Exception e) { Debug.LogWarning("Hacim profili okunamadı: " + e.Message); }
        AudioListener.volume = PlayerPrefs.GetFloat("ses", 0.9f);
        if (bodycam != null) bodycam.lens.value = PlayerPrefs.GetFloat("lens", 1.05f);
        QualitySettings.SetQualityLevel(PlayerPrefs.GetInt("kalite", Mathf.Min(1, QualitySettings.names.Length - 1)), true);   // varsayılan: Balanced (Mac için)
        Kur();
        taraf = SecilenTaraf; TarafYaz();
        if (MacSuruyor) Basla(); else Goster(anaPanel);
    }

    // ---------- kurulum ----------
    void Kur()
    {
        var go = new GameObject("MenuTuval"); go.transform.SetParent(transform, false);
        tuval = go.AddComponent<Canvas>(); tuval.renderMode = RenderMode.ScreenSpaceOverlay; tuval.sortingOrder = 50;
        var sc = go.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        karartma = Kutu(go.transform, "Karartma", Vector2.zero, Vector2.one, new Color(0, 0, 0, 0.45f));
        var sol = Kutu(karartma.transform, "SolSerit", new Vector2(0, 0), new Vector2(0.36f, 1), new Color(0.02f, 0.02f, 0.025f, 0.78f));
        Yazi(sol.transform, "SAHA KAYDI", 86, new Vector2(0.08f, 0.70f), new Vector2(1, 0.86f), Color.white, FontStyle.Bold, TextAnchor.LowerLeft);
        Yazi(sol.transform, "bodycam taktik çatışma  ·  deneme v0.3", 22, new Vector2(0.085f, 0.655f), new Vector2(1, 0.70f), Soluk, FontStyle.Normal, TextAnchor.UpperLeft);
        kayit = Yazi(sol.transform, "●  KAYIT  00:00:00", 22, new Vector2(0.085f, 0.88f), new Vector2(1, 0.93f), Kirmizi, FontStyle.Bold, TextAnchor.MiddleLeft);
        Yazi(sol.transform, "WASD hareket · Shift koş · Ctrl çömel · Q/E eğil · Alt serbest bakış\nSol tık ateş · Sağ tık nişan · R şarjör · 1-5 silah · L lazer · F fener · Esc menü", 17,
             new Vector2(0.085f, 0.03f), new Vector2(0.98f, 0.12f), new Color(0.65f, 0.65f, 0.62f), FontStyle.Normal, TextAnchor.LowerLeft);

        anaPanel = Panel(sol.transform, "Ana");
        Dugme(anaPanel.transform, "OYNA", 0, () => Basla());
        tarafYazi = Dugme(anaPanel.transform, "", 1, () => TarafDegistir());
        Dugme(anaPanel.transform, "AYARLAR", 2, () => Goster(ayarPanel));
        Dugme(anaPanel.transform, "ÇIKIŞ", 3, () => Application.Quit());
        TarafYaz();

        durakPanel = Panel(sol.transform, "Durak");
        Dugme(durakPanel.transform, "DEVAM", 0, () => Devam());
        Dugme(durakPanel.transform, "AYARLAR", 1, () => Goster(ayarPanel));
        Dugme(durakPanel.transform, "YENİDEN BAŞLA", 2, () => { Time.timeScale = 1; TakimMaci.SkoruSifirla(); SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); });
        Dugme(durakPanel.transform, "ANA MENÜ", 3, () => { Time.timeScale = 1; MacSuruyor = false; TakimMaci.SkoruSifirla(); SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); });

        ayarPanel = Panel(sol.transform, "Ayar");
        Kaydirici(ayarPanel.transform, "FARE HASSASİYETİ", 0, 0.2f, 3f, PlayerPrefs.GetFloat("fare", 1f), d => { PlayerPrefs.SetFloat("fare", d); var k = FindFirstObjectByType<BodycamKontrol>(); if (k) k.fareCarpani = d; });
        Kaydirici(ayarPanel.transform, "SES", 1, 0f, 1f, AudioListener.volume, d => { PlayerPrefs.SetFloat("ses", d); AudioListener.volume = d; });
        Kaydirici(ayarPanel.transform, "BALIKGÖZÜ (LENS)", 2, 0f, 1.4f, bodycam != null ? bodycam.lens.value : 1.05f, d => { PlayerPrefs.SetFloat("lens", d); if (bodycam != null) bodycam.lens.value = d; });
        kaliteYazi = Dugme(ayarPanel.transform, "", 3.2f, () => KaliteDegistir());
        KaliteYaz();
        Dugme(ayarPanel.transform, "‹ GERİ", 4.4f, () => Goster(oyunBasladi ? durakPanel : anaPanel));
    }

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
        var r = (RectTransform)g.transform; r.anchorMin = new Vector2(0.085f, 0.18f); r.anchorMax = new Vector2(0.95f, 0.60f); r.offsetMin = r.offsetMax = Vector2.zero;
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

    Text Dugme(Transform eb, string s, float sira, UnityEngine.Events.UnityAction tik)
    {
        float y1 = 1f - sira * 0.2f, y0 = y1 - 0.16f;
        var g = Kutu(eb, "Dugme_" + s, new Vector2(0, y0), new Vector2(1, y1), new Color(1, 1, 1, 0.02f));
        var b = g.AddComponent<Button>(); b.onClick.AddListener(tik);
        var cb = b.colors; cb.normalColor = new Color(1, 1, 1, 0.02f); cb.highlightedColor = new Color(0.95f, 0.62f, 0.22f, 0.22f); cb.pressedColor = new Color(0.95f, 0.62f, 0.22f, 0.4f); cb.selectedColor = cb.normalColor; b.colors = cb;
        var cizgi = Kutu(g.transform, "Cizgi", new Vector2(0, 0), new Vector2(0.006f, 1), Turuncu); cizgi.GetComponent<Image>().raycastTarget = false;
        return Yazi(g.transform, s, 34, new Vector2(0.04f, 0), new Vector2(1, 1), Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
    }

    void Kaydirici(Transform eb, string ad, int sira, float min, float max, float deger, System.Action<float> degisti)
    {
        float y1 = 1f - sira * 0.2f, y0 = y1 - 0.16f;
        var satir = new GameObject(ad, typeof(RectTransform)); satir.transform.SetParent(eb, false);
        var r = (RectTransform)satir.transform; r.anchorMin = new Vector2(0, y0); r.anchorMax = new Vector2(1, y1); r.offsetMin = r.offsetMax = Vector2.zero;
        var etiket = Yazi(satir.transform, ad, 22, new Vector2(0.04f, 0.5f), new Vector2(1, 1), Soluk, FontStyle.Bold, TextAnchor.LowerLeft);
        var arka = Kutu(satir.transform, "Ray", new Vector2(0.04f, 0.18f), new Vector2(0.8f, 0.30f), new Color(1, 1, 1, 0.15f));
        var dolu = Kutu(arka.transform, "Dolu", Vector2.zero, Vector2.one, Turuncu); dolu.GetComponent<Image>().raycastTarget = false;
        var tutamak = Kutu(arka.transform, "Tutamak", new Vector2(0, -0.8f), new Vector2(0, 1.8f), Color.white);
        ((RectTransform)tutamak.transform).sizeDelta = new Vector2(14, 0);
        var sl = arka.AddComponent<Slider>(); sl.fillRect = (RectTransform)dolu.transform; sl.handleRect = (RectTransform)tutamak.transform; sl.targetGraphic = tutamak.GetComponent<Image>();
        sl.minValue = min; sl.maxValue = max; sl.value = deger;
        var degerYazi = Yazi(satir.transform, deger.ToString("0.00"), 22, new Vector2(0.83f, 0.05f), new Vector2(1, 0.45f), Color.white, FontStyle.Normal, TextAnchor.MiddleLeft);
        sl.onValueChanged.AddListener(d => { degerYazi.text = d.ToString("0.00"); degisti(d); });
    }

    // ---------- akış ----------
    void Goster(GameObject panel)
    {
        anaPanel.SetActive(panel == anaPanel); ayarPanel.SetActive(panel == ayarPanel); durakPanel.SetActive(panel == durakPanel);
        karartma.SetActive(panel != null);
        Acik = panel != null; BodycamKontrol.Duraklatildi = Acik;
        if (silah) silah.enabled = !Acik;
        Time.timeScale = Acik ? 0f : 1f;
        Cursor.lockState = Acik ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = Acik;
    }

    void Basla()
    {
        oyunBasladi = true; Goster(null);
        SecilenTaraf = taraf; MacSuruyor = true;
        if (TakimMaci.Ornek) TakimMaci.Ornek.Basla(taraf);
        else if (OyunArayuz.Ornek) OyunArayuz.Ornek.Mesaj("GÖREV: Binaya gir, atölyeyi temizle.\nSilahlı şüpheliyi etkisiz hale getir.", 6f);
    }

    void Devam() => Goster(null);

    void TarafDegistir() { taraf = 1 - taraf; TarafYaz(); }
    void TarafYaz() => tarafYazi.text = taraf == 0 ? "TARAF:  ÖZEL HAREKÂT" : "TARAF:  SİLAHLI GRUP";

    void KaliteDegistir()
    {
        int n = QualitySettings.names.Length, s = (QualitySettings.GetQualityLevel() + 1) % n;
        QualitySettings.SetQualityLevel(s, true); PlayerPrefs.SetInt("kalite", s); KaliteYaz();
    }
    void KaliteYaz() => kaliteYazi.text = "GRAFİK:  " + QualitySettings.names[QualitySettings.GetQualityLevel()].ToUpperInvariant();

    void Update()
    {
        kayitT += Time.unscaledDeltaTime;
        if (kayit) { int s = (int)kayitT; kayit.text = ((s % 2 == 0) ? "●" : "  ") + $"  KAYIT  {s / 3600:00}:{s / 60 % 60:00}:{s % 60:00}"; }
        var k = Keyboard.current;
        if (k != null && k.escapeKey.wasPressedThisFrame && oyunBasladi)
        {
            if (!Acik) Goster(durakPanel); else Goster(null);
        }
    }
}
