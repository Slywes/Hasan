using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

// Görüntü ayarları (menü → Ayarlar → Görüntü): ön ayar, iç çözünürlük ölçeği (FSR 1 ile büyütülür), ekran çözünürlüğü,
// pencere kipi, dikey eşitleme, FPS sınırı. Her sahne yüklenince kendiliğinden uygulanır.
//   Düşük : Performant HDRP varlığı, %67 iç çözünürlük, yarım boy dokular, SSR/SSAO/temas gölgesi/hacimsel sis kapalı, gölge 30 m
//   Orta  : Balanced, %80, SSAO açık, SSR ve temas gölgesi kapalı, gölge 45 m
//   Yüksek: Balanced, %90, hepsi açık, gölge 70 m
//   Ultra : High Fidelity, %100, hepsi açık, gölge 100 m, daha keskin gölge filtresi
public static class GrafikAyar
{
    public static readonly string[] ON_AYAR = { "DÜŞÜK", "ORTA", "YÜKSEK", "ULTRA" };
    public static readonly int[] FPS_SINIR = { 0, 30, 60, 90, 120, 144 };
    public static readonly string[] EKRAN_KIP = { "TAM EKRAN (PENCERELİ)", "TAM EKRAN", "PENCERE" };

    public static int OnAyar { get => PlayerPrefs.GetInt("onayar", 1); set { PlayerPrefs.SetInt("onayar", Mathf.Clamp(value, 0, 3)); PlayerPrefs.DeleteKey("olcek"); } }
    // 3B iç çözünürlük hedef genişliği (piksel; arayüz hep tam çözünürlük): Düşük 1100, Orta 1440, Yüksek 1920, Ultra tam ekran
    static readonly float[] HEDEF_GENISLIK = { 1100f, 1440f, 1920f, 99999f };
    static float VarsayilanOlcek => Mathf.Clamp(HEDEF_GENISLIK[OnAyar] / Mathf.Max(1f, Screen.width), 0.3f, 1f);
    /// <summary>İç çözünürlük ölçeği 0,5–1 (ön ayardan gelir; kaydırıcıyla ayrıca değiştirilebilir).</summary>
    public static float Olcek { get => PlayerPrefs.GetFloat("olcek", VarsayilanOlcek); set => PlayerPrefs.SetFloat("olcek", Mathf.Clamp(value, 0.3f, 1f)); }
    public static bool DikeyEsitleme { get => PlayerPrefs.GetInt("vsync", 1) == 1; set => PlayerPrefs.SetInt("vsync", value ? 1 : 0); }
    public static int FpsSinirI { get => Mathf.Clamp(PlayerPrefs.GetInt("fpssinir", 0), 0, FPS_SINIR.Length - 1); set => PlayerPrefs.SetInt("fpssinir", value); }
    public static int Gosterge { get => PlayerPrefs.GetInt("gosterge", 0); set => PlayerPrefs.SetInt("gosterge", ((value % 3) + 3) % 3); }   // 0 kapalı, 1 FPS, 2 ayrıntılı

    static bool kuruldu;
    /// <summary>Uyarlanır çözünürlük: FPS hedefin altına düşünce iç çözünürlük %60'a kadar iner (TAAU ile büyütülür), pay olunca geri çıkar.</summary>
    public static bool OtoCozunurluk { get => PlayerPrefs.GetInt("otoolcek", 1) == 1; set => PlayerPrefs.SetInt("otoolcek", value ? 1 : 0); }
    static float otoOlcek = 1f;
    public static float OtoOlcek => otoOlcek;

    class OtoOlcekci : MonoBehaviour
    {
        float ort = 1f / 60f, t;
        readonly FrameTiming[] ft = new FrameTiming[1];
        void Update()
        {
            float dt = Time.unscaledDeltaTime; if (dt <= 0f || dt > 0.5f) return;   // yükleme takılmalarını sayma
            ort = Mathf.Lerp(ort, dt, 0.08f); t += dt; if (t < 0.5f) return; t = 0f;
            if (!OtoCozunurluk) { otoOlcek = 1f; return; }
            float fps = 1f / ort;
            // işlemci sınırlıysa çözünürlüğü düşürmek işe yaramaz (yalnız bulanıklaştırır)
            bool cpuSinirli = false;
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, ft) > 0 && ft[0].gpuFrameTime > 0.1)
                cpuSinirli = ft[0].cpuMainThreadFrameTime > ft[0].gpuFrameTime * 1.15;
            if (fps < 50f && !cpuSinirli) otoOlcek = Mathf.Max(0.6f, otoOlcek - (fps < 35f ? 0.08f : 0.04f));
            else if (fps > 58f || cpuSinirli) otoOlcek = Mathf.Min(1f, otoOlcek + 0.02f);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Baslat()
    {
        if (kuruldu) return; kuruldu = true;
        DynamicResolutionHandler.SetDynamicResScaler(() => Mathf.Max(0.3f, Olcek * (OtoCozunurluk ? otoOlcek : 1f)) * 100f, DynamicResScalePolicyType.ReturnsPercentage);
        var go = new GameObject("GrafikAyar_OtoOlcek") { hideFlags = HideFlags.HideAndDontSave }; Object.DontDestroyOnLoad(go); go.AddComponent<OtoOlcekci>();
        SceneManager.sceneLoaded += (s, m) => Uygula();
        // ekran her zaman kendi (native) çözünürlüğünde: menü ve arayüz keskin. Eski sürüm Retina'da pencereyi 1920'ye zorluyordu
        // (her şey büyütülüp bulanıklaşıyordu). Hız artık yalnız 3B sahnenin iç çözünürlüğünden (TAAU ile büyütülür) gelir.
        if (PlayerPrefs.GetInt("cozunurluk_v2", 0) == 0)
        {
            PlayerPrefs.SetInt("cozunurluk_v2", 1); PlayerPrefs.DeleteKey("olcek");
            int nw = Display.main.systemWidth, nh = Display.main.systemHeight;
            if (nw > 0 && nh > 0) Screen.SetResolution(nw, nh, FullScreenMode.FullScreenWindow);
        }
        Uygula();
    }

    /// <summary>Kalite varlığı (seviye adı içinde aranır): Düşük → Performant, Orta/Yüksek → Balanced, Ultra → High Fidelity.</summary>
    static int SeviyeBul(int onAyar)
    {
        string ara = onAyar == 0 ? "Perform" : (onAyar == 3 ? "High" : "Balanced");
        var adlar = QualitySettings.names;
        for (int i = 0; i < adlar.Length; i++) if (adlar[i].Contains(ara)) return i;
        return Mathf.Clamp(onAyar == 0 ? adlar.Length - 1 : 0, 0, adlar.Length - 1);
    }

    public static void Uygula()
    {
        int o = OnAyar;
        int sv = SeviyeBul(o);
        if (QualitySettings.GetQualityLevel() != sv) QualitySettings.SetQualityLevel(sv, true);
        QualitySettings.globalTextureMipmapLimit = o == 0 ? 1 : 0;
        QualitySettings.lodBias = new[] { 0.7f, 1f, 1.5f, 2f }[o];
        QualitySettings.anisotropicFiltering = o == 0 ? AnisotropicFiltering.Disable : AnisotropicFiltering.ForceEnable;
        QualitySettings.vSyncCount = DikeyEsitleme ? 1 : 0;
        Application.targetFrameRate = FPS_SINIR[FpsSinirI] == 0 ? -1 : FPS_SINIR[FpsSinirI];

        // kamera çerçeve ayarları (yalnız oyuncu kamerası; vitrin/kayıt kameraları dokunulmaz)
        foreach (var hd in Object.FindObjectsByType<HDAdditionalCameraData>(FindObjectsSortMode.None))
        {
            var kam = hd.GetComponent<Camera>(); if (!kam || !kam.CompareTag("MainCamera")) continue;
            hd.allowDynamicResolution = true;
            hd.customRenderingSettings = true;
            void Ac(FrameSettingsField f, bool v) { hd.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)f] = true; hd.renderingPathCustomFrameSettings.SetEnabled(f, v); }
            Ac(FrameSettingsField.SSR, o >= 2);
            Ac(FrameSettingsField.SSAO, o >= 1);
            Ac(FrameSettingsField.ContactShadows, o >= 2);
            Ac(FrameSettingsField.Volumetrics, o >= 2);   // hacimsel sis pahalı: Orta'da kapalı
            Ac(FrameSettingsField.ReprojectionForVolumetrics, o >= 2);
            Ac(FrameSettingsField.SubsurfaceScattering, o >= 1);
            Ac(FrameSettingsField.Transmission, o >= 1);
        }
        KameraAyar.Uygula();
        // gölge mesafesi (genel hacim profilinin oyun içi kopyası)
        var v = System.Array.Find(Object.FindObjectsByType<Volume>(FindObjectsSortMode.None), x => x.isGlobal);
        if (v)
        {
            if (!v.profile.TryGet<HDShadowSettings>(out var gs)) gs = v.profile.Add<HDShadowSettings>(true);
            gs.maxShadowDistance.Override(new[] { 30f, 45f, 70f, 100f }[o]);
        }
    }

    // ---------- ekran çözünürlüğü ve pencere kipi ----------
    public static Resolution[] Cozunurlukler()
    {
        // aynı boyutun farklı yenileme hızlarını tekle (en yüksek hız kalsın)
        var liste = new System.Collections.Generic.List<Resolution>();
        foreach (var r in Screen.resolutions)
        {
            int i = liste.FindIndex(x => x.width == r.width && x.height == r.height);
            if (i < 0) liste.Add(r); else if (r.refreshRateRatio.value > liste[i].refreshRateRatio.value) liste[i] = r;
        }
        if (liste.Count == 0) liste.Add(new Resolution { width = Screen.width, height = Screen.height });
        return liste.ToArray();
    }

    public static int EkranKipI => Screen.fullScreenMode == FullScreenMode.Windowed ? 2 : (Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen ? 1 : 0);

    public static void EkranAyarla(int w, int h, int kip)
    {
        var m = kip == 2 ? FullScreenMode.Windowed : (kip == 1 ? (Application.platform == RuntimePlatform.OSXPlayer ? FullScreenMode.MaximizedWindow : FullScreenMode.ExclusiveFullScreen) : FullScreenMode.FullScreenWindow);
        Screen.SetResolution(w, h, m);
    }
}
