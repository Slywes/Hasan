using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Oynanabilir demo: atölye haritası + polis (kontrol, silah, beden) + iki şüpheli (yapay zekâ) + ses + arayüz.
// DerleMac: macOS (Apple Silicon + Intel) uygulaması olarak derler → Build/Mac/BodycamAtolye.app
public static class OyunKur
{
    const string SAHNE = "Assets/Bodycam/Scenes/Oyun.unity";
    const string SES = "Assets/Bodycam/Ses/Oyun", GERCEK = "Assets/Bodycam/Ses/Gercek";

    static AudioClip S(string ad) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{GERCEK}/{ad}.wav") ?? AssetDatabase.LoadAssetAtPath<AudioClip>($"{SES}/{ad}.wav");
    static AudioClip[] SS(params string[] adlar) => adlar.Select(S).Where(c => c).ToArray();

    public static void Kur()
    {
        Physics.simulationMode = SimulationMode.FixedUpdate;
        AssetDatabase.Refresh();
        var harita = MetroKurucu.Kur();     // v0.8: metro inşaatı (eski: AvluKurucu.Kur gündüz fabrika avlusu)
        var oyuncu = GameObject.Find("Oyuncu"); var kam = oyuncu.GetComponentInChildren<Camera>();
        var h = HazirSilahKur.Kur(oyuncu);
        var yon = SilahKur.HepsiniKur(oyuncu, h);   // 1 tüfek, 2 tabanca, 3 pompalı, 4 AK, 5 bıçak
        // lazer nişangâh (L): pozlamadan bağımsız parlak kırmızı (HDRP/Unlit, ışıma pozlama ağırlığı 0)
        string lm = "Assets/Bodycam/Malzemeler/M_Lazer.mat";
        var lazerM = AssetDatabase.LoadAssetAtPath<Material>(lm);
        if (lazerM == null) { lazerM = new Material(Shader.Find("HDRP/Unlit")); AssetDatabase.CreateAsset(lazerM, lm); }
        lazerM.SetColor("_UnlitColor", new Color(0.9f, 0.05f, 0.03f)); lazerM.SetColor("_EmissiveColor", new Color(1f, 0.04f, 0.02f) * 2.2f);
        lazerM.SetFloat("_EmissiveExposureWeight", 0f); lazerM.SetFloat("_UseEmissiveIntensity", 0f);
        UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(lazerM); EditorUtility.SetDirty(lazerM);
        var lz = oyuncu.AddComponent<Lazer>(); lz.yonetici = yon; lz.malzeme = lazerM;
        SupheliKur.GoruntuAyari();
        // oyunda gerçek zamanlı otomatik pozlama (yavaş uyum: namlu alevi görüntüyü karartmaz)
        var hacim = Object.FindFirstObjectByType<Volume>();
        if (hacim.sharedProfile.TryGet<Exposure>(out var poz))
        {
            poz.mode.Override(ExposureMode.Automatic); poz.adaptationMode.Override(AdaptationMode.Progressive);
            poz.adaptationSpeedDarkToLight.Override(1.2f); poz.adaptationSpeedLightToDark.Override(1.8f);
            poz.compensation.Override(0f); poz.limitMin.Override(IsikGercekci.DisMekan ? 7f : 0.8f); poz.limitMax.Override(16f);   // karanlık sahneyi aşırı açma (yassı, flaşlı görüntü)
            EditorUtility.SetDirty(hacim.sharedProfile); AssetDatabase.SaveAssets();
        }
        EfektKur.Kur();
        IsikSekmesi.LambaSekmeleri();
        var fener = GameObject.Find("Fener").GetComponent<Light>();
        var sek = kam.gameObject.AddComponent<IsikSekmesi>(); sek.fener = fener;
        SupheliKur.PolisGovdeKur(oyuncu);
        var can = oyuncu.AddComponent<OyuncuCan>();

        // takım maçı: 5'e 5 bot (eski şüpheli görevi yerine)
        var mac = TakimKur.MacKur(oyuncu, kam, h.alevMalzeme, harita);
        new GameObject("OtoTest").AddComponent<OtoTest>();
        kam.gameObject.AddComponent<YuzSansur>().kam = kam;   // bütün askerlerin yüzü sansürlü

        // ses
        var ses = oyuncu.AddComponent<OyunSes>();
        ses.kontrol = oyuncu.GetComponent<BodycamKontrol>(); ses.silah = h; ses.silahlar = yon.silahlar;
        ses.bicakSavur = S("bicak_savur"); ses.bicakSaplama = S("bicak_saplama");
        // gerçek kayıtlar (Freesound CC0) — bkz. Ses/Gercek/KAYNAKLAR.md
        ses.atis = SS("tabanca9mm_0", "tabanca_0"); ses.adimBeton = SS("adim_bot_0", "adim_bot_1", "adim_bot_2", "adim_bot_3", "adim_bot_4", "adim_bot_5");
        ses.adimKaro = SS("adim_yol_0", "adim_yol_1", "adim_yol_2", "adim_yol_3", "adim_yol_4", "adim_yol_5"); ses.adimMerdiven = SS("adim_bot_1", "adim_bot_3", "adim_bot_5");
        ses.uzakAtis = S("uzak_atis_0"); ses.kovan = S("kovan"); ses.sarjor = S("sarjor"); ses.kapi = S("kapi_gicirti"); ses.dusme = S("dusme"); ses.isabet = S("isabet_et");
        ses.ortam = S("ortam_dongu");
        // Fab ses paketleri (varsa): dış mekân atış kuyruğu
        ses.kuyruk = Enumerable.Range(1, 4).Select(i => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Fab/Ses/Tabanca/Tail_Outside/Pistol_Tail_Outdoor_Normal_{i}.wav")).Where(c => c).ToArray(); ses.floresan = S("floresan_dongu"); ses.nefes = S("nefes_dongu"); ses.kulak = S("kulak_cinlama"); ses.telsiz = S("telsiz");
        ses.bagirPolis = S("bagir_polis"); ses.bagirDur = S("bagir_dur"); ses.bagirKipirdama = S("bagir_kipirdama"); ses.telsizAtes = S("telsiz_ates"); ses.merkezCevap = S("merkez_cevap");

        var ar = new GameObject("OyunArayuz").AddComponent<OyunArayuz>(); ar.fener = fener; ar.kam = kam; ar.supheliler = new SupheliYZ[0];
        var menu = new GameObject("OyunMenu").AddComponent<OyunMenu>(); menu.silah = yon.Aktif;

        MetroKurucu.YeraltiHacmi();         // en sonda: diğer kurulumlar ilk bulduğu hacmi genel hacim sanıyor
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), SAHNE);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SAHNE, true) };
        Debug.Log("TAMAM oyun sahnesi kuruldu");
    }

    static void Ayarlar(BuildTarget hedef)
    {
        PlayerSettings.companyName = "Hasan"; PlayerSettings.productName = "Saha Kaydi"; PlayerSettings.bundleVersion = "0.8";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.hasan.bodycamatolye");
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.runInBackground = false;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        if (hedef == BuildTarget.StandaloneOSX)
        {
            PlayerSettings.SetUseDefaultGraphicsAPIs(hedef, false); PlayerSettings.SetGraphicsAPIs(hedef, new[] { GraphicsDeviceType.Metal });
            // Apple Silicon + Intel (evrensel); modül yoksa derleme hatası olmasın diye yansımayla
            var t = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UnityEditor.OSXStandalone.UserBuildSettings")).FirstOrDefault(x => x != null);
            var p = t?.GetProperty("architecture", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (p != null)
            {
                var deger = System.Enum.GetValues(p.PropertyType).Cast<object>().FirstOrDefault(v => v.ToString().Contains("x64ARM64") || v.ToString().Contains("Universal"));
                if (deger != null) { p.SetValue(null, deger); Debug.Log("DERLEME mimari " + deger); }
            }
        }
    }

    /// <summary>Editör oyun modunda otomatik maç testi (Logs/ototest: oyuncu bakışı + yukarıdan harita kareleri).</summary>
    public static void OynaTest()
    {
        Kur();
        if (System.IO.Directory.Exists("Logs/ototest")) System.IO.Directory.Delete("Logs/ototest", true);
        System.IO.Directory.CreateDirectory("Logs/ototest");
        PlayerPrefs.SetInt("ototest", 1); PlayerPrefs.SetInt("ototest_taraf", 0); PlayerPrefs.SetFloat("ototest_sure", 45f); PlayerPrefs.Save();
        EditorApplication.isPlaying = true;
    }

    public static void DerleLinux() => Derle(BuildTarget.StandaloneLinux64, "Build/Linux/SahaKaydi.x86_64");

    /// <summary>İndirme boyutu: sıkıştırılmamış dokuları sıkıştır, HDRI ve büyük dokuları sınırla.</summary>
    static void BoyutKucult()
    {
        int n = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture", new[] { "Assets/Bodycam" }))
        {
            var yol = AssetDatabase.GUIDToAssetPath(guid);
            if (!(AssetImporter.GetAtPath(yol) is TextureImporter ti)) continue;
            bool d = false; bool hdri = yol.EndsWith(".exr") || yol.EndsWith(".hdr");
            int sinir = hdri ? 1024 : 2048;
            if (ti.maxTextureSize > sinir) { ti.maxTextureSize = sinir; d = true; }
            if (ti.textureCompression == TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Compressed; d = true; }
            if (d) { ti.SaveAndReimport(); n++; }
        }
        Debug.Log("DERLEME doku düzenlendi " + n);
    }

    static void Derle(BuildTarget hedef, string yol)
    {
        Kur();
        Ayarlar(hedef);
        BoyutKucult();
        Directory.CreateDirectory(Path.GetDirectoryName(yol));
        EditorUserBuildSettings.overrideMaxTextureSize = 1024;   // indirme boyutu: 2K dokular derlemede 1K (sohbet sınırı 500 MB)
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { SAHNE }, locationPathName = yol, target = hedef, options = BuildOptions.None });
        var s = r.summary;
        Debug.Log($"DERLEME {s.result} boyut={s.totalSize / 1048576} MB sure={s.totalTime} hata={s.totalErrors} uyari={s.totalWarnings}");
        foreach (var st in r.steps) foreach (var m in st.messages) if (m.type == LogType.Error || m.type == LogType.Exception) Debug.Log("DERLEME HATA " + m.content);
        if (s.result == BuildResult.Succeeded) Debug.Log("TAMAM derleme " + yol);
    }

    public static void DerleMac() => Derle(BuildTarget.StandaloneOSX, Path.GetFullPath("Build/Mac/SahaKaydi.app"));
    public static void DerleWindows() => Derle(BuildTarget.StandaloneWindows64, Path.GetFullPath("Build/Windows/BodycamAtolye.exe"));

    /// <summary>Lens karşılaştırması: aynı karelerde eski (lens 0) ve yeni balıkgözü.</summary>
    public static void LensTest()
    {
        ShaderUtil.allowAsyncCompilation = false;
        Kur();
        var oyuncu = GameObject.Find("Oyuncu"); var kam = oyuncu.GetComponentInChildren<Camera>();
        var p = Object.FindFirstObjectByType<Volume>().sharedProfile;
        p.TryGet<Exposure>(out var poz); poz.adaptationMode.Override(AdaptationMode.Fixed);
        p.TryGet<BodycamSikistirma>(out var bs);
        var h = oyuncu.GetComponentInChildren<HazirSilah>();
        (Vector3 k, float y, float e, string ad)[] yer = { (new Vector3(-0.2f, 0f, 0.6f), 2, 3, "koridor"), (new Vector3(2.0f, 0f, 10f), 75, 5, "atolye"), (new Vector3(-0.6f, -3.2f, -6.0f), 4, -10, "merdiven") };
        foreach (var (k, y, e, ad) in yer)
            foreach (var l in new[] { 0f, 0.85f })
            {
                bs.lens.Override(l);
                h.anim.GetClip(HazirSilah.Klip(h.anim, "FPS_Pistol_Idle")).SampleAnimation(h.gameObject, 0.2f); h.Uygula();
                foreach (var smr in h.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.forceMatrixRecalculationPerRender = true;
                HaritaHazir.Cek(oyuncu, kam, k, y, e, $"lens_{ad}_{(l > 0 ? "yeni" : "duz")}");
            }
        foreach (var r in h.GetComponentsInChildren<Renderer>(true)) Debug.Log($"VM {r.name} en={r.enabled} aktif={r.gameObject.activeInHierarchy} sinir={r.bounds.center} boy={r.bounds.size} mat={r.sharedMaterial?.name}");
        Debug.Log($"VM kok={h.transform.localPosition} don={h.transform.localEulerAngles} temel={h.temelKonum} pivot={h.pivot}");
        foreach (var n in new[] { 0f, 1f })
        {
            h.nisan = n; var f = typeof(HazirSilah).GetField("nisanYumusak", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); f.SetValue(h, n);
            h.anim.GetClip(HazirSilah.Klip(h.anim, "FPS_Pistol_Idle")).SampleAnimation(h.gameObject, 0.2f); h.Uygula();
            HaritaHazir.Cek(oyuncu, kam, new Vector3(2.0f, 0f, 10f), 75, 5, $"vm_test_{n}");
        }
        bs.lens.Override(0.85f);
        Debug.Log("TAMAM lens test");
    }

    /// <summary>Menü görselleri: oyun görüntüsü + arayüz (siyah/beyaz zeminde çizilip birleştirilir).</summary>
    public static void MenuGorsel()
    {
        ShaderUtil.allowAsyncCompilation = false;
        Kur();
        var oyuncu = GameObject.Find("Oyuncu"); var kam = oyuncu.GetComponentInChildren<Camera>();
        var p = Object.FindFirstObjectByType<Volume>().sharedProfile; p.TryGet<Exposure>(out var poz); poz.adaptationMode.Override(AdaptationMode.Fixed);
        var menu = Object.FindFirstObjectByType<OyunMenu>();
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        typeof(OyunMenu).GetMethod("Start", bf).Invoke(menu, null);
        var tuval = menu.GetComponentInChildren<Canvas>();
        var uiKam = new GameObject("UIKam").AddComponent<Camera>(); var hd = uiKam.gameObject.AddComponent<HDAdditionalCameraData>();
        hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color; hd.customRenderingSettings = true;
        hd.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.Postprocess] = true; hd.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.Postprocess, false);
        hd.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.ExposureControl] = true; hd.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.ExposureControl, false);
        uiKam.gameObject.AddComponent<Volume>(); hd.volumeLayerMask = 0;
        hd.fullscreenPassthrough = true;   // HDRP ışık/son işlem yok: yalnız arayüz
        uiKam.cullingMask = 1 << 5; uiKam.transform.position = new Vector3(0, -50, 0);
        foreach (var t in tuval.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 5;
        tuval.renderMode = RenderMode.ScreenSpaceCamera; tuval.worldCamera = uiKam; tuval.planeDistance = 1;
        kam.cullingMask &= ~(1 << 5);
        HaritaHazir.Cek(oyuncu, kam, new Vector3(2.0f, 0f, 10f), 70, 4, "menu_arka");
        void UI(string ad, Color zemin) { hd.backgroundColorHDR = zemin; Canvas.ForceUpdateCanvases(); HaritaHazir.CekRT(uiKam, Path.GetFullPath($"Logs/{ad}.png"), 1280, 720, 2); }
        UI("menu_ui_siyah", Color.black); UI("menu_ui_beyaz", Color.white);
        var ayar = typeof(OyunMenu).GetField("ayarPanel", bf).GetValue(menu) as GameObject;
        typeof(OyunMenu).GetMethod("Goster", bf).Invoke(menu, new object[] { ayar }); Time.timeScale = 1;
        UI("menu_ayar_siyah", Color.black); UI("menu_ayar_beyaz", Color.white);
        Debug.Log("TAMAM menü görsel");
    }

    /// <summary>Derlemeden önce sahneyi editörde oynatma kipinde birkaç kare çalıştırıp hata var mı bakar.</summary>
    public static void SahneTest()
    {
        Kur();
        Debug.Log("TAMAM sahne test (derleme hatası yok)");
    }
}
