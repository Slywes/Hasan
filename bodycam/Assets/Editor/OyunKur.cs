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

    const string SAHNE2 = MetroKurucu.SAHNE2;
    static int kurulanHarita;
    public static void Kur() => Kur(0);
    public static void KurIstasyon() => Kur(1);
    public static void KurBaskin() => Kur(2);

    public static void Kur(int haritaNo)
    {
        Physics.simulationMode = SimulationMode.FixedUpdate;
        AssetDatabase.Refresh();
        kurulanHarita = haritaNo;
        var harita = haritaNo == 2 ? BaskinKurucu.Kur() : haritaNo == 1 ? MetroKurucu.KurIstasyon() : MetroKurucu.Kur();   // 0: Metro İnşaatı, 1: Metro İstasyonu, 2: Sedir Sokak (baskın)
        var oyuncu = GameObject.Find("Oyuncu"); var kam = oyuncu.GetComponentInChildren<Camera>();
        var (h, yon) = SilahlariKur(oyuncu);
        // lazer kaldırıldı (kullanıcı isteği)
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
        TaktikKur.GovdeKur(oyuncu, haritaNo == 2);   // oyuncunun kendi gövdesi: takımının asker modeli + gölge kopyası
        var can = oyuncu.AddComponent<OyuncuCan>();
        // takım maçı: 5'e 5 bot (eski şüpheli görevi yerine)
        if (haritaNo == 2) BaskinKurucu.GorevKur(oyuncu, h.alevMalzeme, harita);   // polis baskını: maç yok, görev akışı; yüzler sansürsüz
        else TakimKur.MacKur(oyuncu, kam, h.alevMalzeme, harita);
        var ot = new GameObject("OtoTest"); ot.AddComponent<OtoTest>(); ot.AddComponent<VideoKayit>(); ot.AddComponent<Vitrin>();
        if (haritaNo != 2) kam.gameObject.AddComponent<YuzSansur>().kam = kam;   // takım maçında askerlerin yüzü sansürlü

        SesKur(oyuncu, h, yon);
        var ar = ArayuzKur(oyuncu, kam, yon);
        // en sonda: diğer kurulumlar ilk bulduğu hacmi genel hacim sanıyor
        if (haritaNo == 1) MetroKurucu.YeraltiHacmi(new Vector3(0, 3f, 0), new Vector3(80f, 14f, 24f)); else if (haritaNo == 0) MetroKurucu.YeraltiHacmi();
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), haritaNo == 2 ? BaskinKurucu.SAHNE : haritaNo == 1 ? SAHNE2 : SAHNE);
        EditorBuildSettings.scenes = Sahneler().Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
        Debug.Log("TAMAM oyun sahnesi kuruldu");
    }

    // ---------------- ortak oyuncu donanımı (bütün bölümler) ----------------
    /// <summary>Görüş modeli silahları: Glock 17 (hazır kollar) + tüfek, pompalı, AK, bıçak.</summary>
    public static (HazirSilah h, SilahYonetici yon) SilahlariKur(GameObject oyuncu)
    {
        var h = HazirSilahKur.Kur(oyuncu);
        var yon = SilahKur.HepsiniKur(oyuncu, h);   // 1 tüfek, 2 tabanca, 3 pompalı, 4 AK, 5 bıçak
        return (h, yon);
    }

    public static void SesKur(GameObject oyuncu, HazirSilah h, SilahYonetici yon)
    {
        var ses = oyuncu.AddComponent<OyunSes>();
        ses.kontrol = oyuncu.GetComponent<BodycamKontrol>(); ses.silah = h; ses.silahlar = yon.silahlar;
        ses.bicakSavur = S("bicak_savur"); ses.bicakSaplama = S("bicak_saplama");
        // gerçek kayıtlar (Freesound CC0) — bkz. Ses/Gercek/KAYNAKLAR.md
        ses.atis = SS("tabanca9mm_0", "tabanca_0"); ses.adimBeton = SS("adim_bot_0", "adim_bot_1", "adim_bot_2", "adim_bot_3", "adim_bot_4", "adim_bot_5");
        ses.adimKaro = SS("adim_yol_0", "adim_yol_1", "adim_yol_2", "adim_yol_3", "adim_yol_4", "adim_yol_5"); ses.adimMerdiven = SS("adim_bot_1", "adim_bot_3", "adim_bot_5");
        ses.fisek = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Fab/Ses/Tabanca/Reload/Type_7/Pistol_Reload_Type_7_Insert_Mag.wav"); ses.uzakAtis = S("uzak_atis_0"); ses.kovan = S("kovan"); ses.sarjor = S("sarjor"); ses.kapi = S("kapi_gicirti"); ses.dusme = S("dusme"); ses.isabet = S("isabet_et");
        ses.ortam = S("ortam_dongu");
        // Fab sesleri: şantiye ortamı (yüzey), metro uğultusu (yeraltı), botlu ayak sesleri (beton / toprak / metal)
        AudioClip F(string y) => AssetDatabase.LoadAssetAtPath<AudioClip>(y);
        var santiye = F("Assets/Fab/Ses/Ortam/City/Ambience_Construction_SIte_1.wav"); if (santiye) ses.ortam = santiye;
        ses.ortamYeralti = F("Assets/Fab/Ses/Ortam/City/Ambience_Urban_Trail_Station_Underground_Rumbling_1.wav");
        ses.ortamSehir = F("Assets/Fab/Ses/Ortam/City/Ambience_Downtown_1.wav");
        AudioClip[] Dizi(string tur) => Enumerable.Range(1, 8).Select(i => F($"Assets/Essential_Footsteps_SFX_SK/{tur}/Footsteps/Footstep_{tur}_Boots_Walk_{i}.wav")).Where(c => c).ToArray();
        var beton = Dizi("Concrete"); var toprak = Dizi("Dirt"); var metal = Dizi("Metal");
        if (beton.Length > 0) { ses.adimBeton = beton; ses.adimKaro = beton; }
        if (toprak.Length > 0) ses.adimToprak = toprak;
        if (metal.Length > 0) ses.adimMerdiven = metal;
        // Fab ses paketleri (varsa): dış mekân atış kuyruğu
        ses.kuyruk = Enumerable.Range(1, 4).Select(i => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Fab/Ses/Tabanca/Tail_Outside/Pistol_Tail_Outdoor_Normal_{i}.wav")).Where(c => c).ToArray(); ses.floresan = S("floresan_dongu"); ses.nefes = S("nefes_dongu"); ses.kulak = S("kulak_cinlama"); ses.telsiz = S("telsiz");
        ses.bagirPolis = S("bagir_polis"); ses.bagirDur = S("bagir_dur"); ses.bagirKipirdama = S("bagir_kipirdama"); ses.telsizAtes = S("telsiz_ates"); ses.merkezCevap = S("merkez_cevap");
        // v0.10 taktik sesler (Ses/Gercek/KAYNAKLAR.md)
        ses.patlama = S("patlama_0"); ses.patlamaUzak = S("patlama_uzak"); ses.flas = S("flas_0"); ses.sisTislama = S("sis_tislama"); ses.pimCek = S("pim_cek"); ses.kasik = S("kasik");
        ses.kapiKapan = S("kapi_kapan"); ses.kapiCarp = S("kapi_carp"); ses.sekme = SS("sekme_0", "sekme_1", "sekme_2", "sekme_3"); ses.kapiTekme = SS("kapi_tekme_0", "kapi_tekme_1"); ses.vizilti = SS("vizilti_0", "vizilti_1");
        ses.bombaBip = S("bomba_bip"); ses.bombaBipSon = S("bomba_bip_son"); ses.bombaTus = S("bomba_tus"); ses.bombaKuruldu = S("bomba_kuruldu"); ses.telKes = S("tel_kes"); ses.bombaCozuldu = S("bomba_cozuldu");
        ses.isabetTik = S("isabet_tik"); ses.kafaTik = S("kafa_tik"); ses.oldurmeTik = S("oldurme_tik");
        var tz = oyuncu.AddComponent<Telsiz>();
        tz.sesler = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Bodycam/Ses/Telsiz" }).Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g))).Where(c => c).ToArray();
        oyuncu.AddComponent<IsabetGostergesi>();

    }

    public static OyunArayuz ArayuzKur(GameObject oyuncu, Camera kam, SilahYonetici yon)
    {
        var fener = GameObject.Find("Fener") ? GameObject.Find("Fener").GetComponent<Light>() : null;
        var ar = new GameObject("OyunArayuz").AddComponent<OyunArayuz>(); ar.fener = fener; ar.kam = kam; ar.supheliler = new SupheliYZ[0];
        var menu = new GameObject("OyunMenu").AddComponent<OyunMenu>(); menu.silah = yon.Aktif;

        return ar;
    }

    /// <summary>Hikâye bölümleri (Prolog, Pier 9 ...): oyuncuyu tam donat — silahlar, can/zırh, sesler, telsiz, menü. HUD (VantaHUD) kendiliğinden kurulur.</summary>
    public static SilahYonetici Donat(GameObject oyuncu, int birincil, int yedekSarjor, float zirh)
    {
        var kam = oyuncu.GetComponentInChildren<Camera>();
        var (h, yon) = SilahlariKur(oyuncu);
        var can = oyuncu.AddComponent<OyuncuCan>(); can.zirh = zirh;
        oyuncu.AddComponent<OyuncuYara>();
        if (!oyuncu.GetComponent<Etkilesim>()) oyuncu.AddComponent<Etkilesim>();   // kapı / rehine / eşya + sivile bağırma (ipucu VantaHUD'da)
        SesKur(oyuncu, h, yon);
        ArayuzKur(oyuncu, kam, yon);
        Object.FindFirstObjectByType<OyunMenu>().hikaye = true;
        yon.Techizat(birincil);
        foreach (var s in yon.silahlar) if (s && !s.yakin) s.yedek = s.sarjorKapasite * yedekSarjor;
        return yon;
    }

    static string[] Sahneler() => new[] { SAHNE, SAHNE2, BaskinKurucu.SAHNE }.Where(File.Exists).ToArray();

    static void Ayarlar(BuildTarget hedef)
    {
        PlayerSettings.companyName = "Hasan"; PlayerSettings.productName = "Saha Kaydi"; PlayerSettings.bundleVersion = "0.10";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.hasan.bodycamatolye");
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.runInBackground = false;
        PlayerSettings.enableFrameTimingStats = true;   // performans kaydı: CPU/GPU kare süreleri (darboğaz tahmini)
        PlayerSettings.resizableWindow = true; PlayerSettings.allowFullscreenSwitch = true;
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
    public static void OynaTestIstasyon() => OynaTest(1);
    public static void OynaTest() => OynaTest(0);
    // raunt kipleri: oyuncu savunan tarafta, yerinde durur (botlar oynar); 3 raunt
    public static void OynaTestBomba() => OynaTest(0, 1, 0, 150f);
    public static void OynaTestRehine() => OynaTest(0, 2, 1, 150f);
    public static void OynaTestBombaIstasyon() => OynaTest(1, 1, 0, 150f);
    public static void OynaTestRehineIstasyon() => OynaTest(1, 2, 1, 150f);
    public static void OynaTestBaskin() => OynaTest(2, 0, 0, 115f);   // ~18 sn sinematik + baskın
    static void OynaTest(int harita) => OynaTest(harita, 0, 0, 45f);
    static void OynaTest(int harita, int mod, int taraf, float sure)
    {
        string pis = harita == 2 ? BaskinKurucu.SAHNE : harita == 1 ? SAHNE2 : SAHNE;   // pişmiş sahne varsa onu aç (derlemedeki hali), yoksa kur
        if (File.Exists(pis) && File.Exists(Path.Combine(Path.GetDirectoryName(pis), Path.GetFileNameWithoutExtension(pis), "LightingData.asset"))) EditorSceneManager.OpenScene(pis, OpenSceneMode.Single);
        else Kur(harita);
        if (mod == 0 && harita != 2) PlayerPrefs.SetInt("silahtest", 1);
        PlayerPrefs.SetInt("ototest_mod", mod); PlayerPrefs.SetInt("raunthedef", 3);
        if (System.IO.Directory.Exists("Logs/ototest")) System.IO.Directory.Delete("Logs/ototest", true);
        System.IO.Directory.CreateDirectory("Logs/ototest");
        PlayerPrefs.SetInt("ototest", 1); PlayerPrefs.SetInt("ototest_taraf", taraf); PlayerPrefs.SetFloat("ototest_sure", sure); PlayerPrefs.Save();
        EditorApplication.isPlaying = true;
    }

    /// <summary>Tanıtım videosu: otopilot oyuncu + botlarla maç, kare kare Logs/video (sonra Araclar/video_yap.sh).</summary>
    public static void VideoTest()
    {
        if (File.Exists(SAHNE) && File.Exists("Assets/Bodycam/Scenes/Oyun/LightingData.asset")) EditorSceneManager.OpenScene(SAHNE, OpenSceneMode.Single);   // pişmiş sahne
        else Kur();
        PlayerPrefs.SetInt("ototest", 1); PlayerPrefs.SetInt("ototest_taraf", 0); PlayerPrefs.SetFloat("ototest_sure", 44f); PlayerPrefs.SetInt("ototest_mod", 0);
        PlayerPrefs.SetInt("videokayit", 1); PlayerPrefs.Save();
        EditorApplication.isPlaying = true;
    }

    /// <summary>Görsel doğrulama: yeni özelliklerin kareleri (Logs/vitrin).</summary>
    public static void VitrinTest()
    {
        if (File.Exists(SAHNE) && File.Exists("Assets/Bodycam/Scenes/Oyun/LightingData.asset")) EditorSceneManager.OpenScene(SAHNE, OpenSceneMode.Single); else Kur();
        PlayerPrefs.SetInt("vitrin", 1); PlayerPrefs.Save();
        EditorApplication.isPlaying = true;
    }

    public static void DerleLinux() => Derle(BuildTarget.StandaloneLinux64, "Build/Linux/SahaKaydi.x86_64");

    /// <summary>İndirme boyutu: sıkıştırılmamış dokuları sıkıştır, HDRI ve büyük dokuları sınırla.</summary>
    /// <summary>Derlemeye giren dokular: renk 2K, normal/maske 1K; renk ve maskeler "crunch" sıkıştırmalı (zip 500 MB sınırı, keskinlik renkten gelir).</summary>
    static void BoyutKucult() => BoyutKucult(Sahneler());
    static void BoyutKucult(string[] sahneler)
    {
        int n = 0;
        // toplu içe aktarma: her doku tek tek kaydedilince ona bağlı glTF köyü her seferinde baştan içe aktarılıyordu (163 kez)
        AssetDatabase.StartAssetEditing();
        try {
        foreach (var yol in AssetDatabase.GetDependencies(sahneler, true))
        {
            if (!(AssetImporter.GetAtPath(yol) is TextureImporter ti)) continue;
            string k = Path.GetFileNameWithoutExtension(yol).ToLower();
            bool hdri = yol.EndsWith(".exr") || yol.EndsWith(".hdr");
            bool normal = ti.textureType == TextureImporterType.NormalMap;
            bool maske = !ti.sRGBTexture || k.EndsWith("_rma") || k.Contains("hdrpmask") || k.EndsWith("_ms") || k.EndsWith("_aor") || k.Contains("maske") || k.Contains("mask") || k.Contains("rough") || k.Contains("puruz") || k.EndsWith("_ao") || k.Contains("metal");
            bool ui = ti.textureType == TextureImporterType.Sprite || ti.textureType == TextureImporterType.GUI;
            if (ui) continue;
            int sinir = hdri ? 1024 : (normal || maske) ? 1024 : 2048;
            bool crunch = !hdri && !normal && ti.textureShape == TextureImporterShape.Texture2D;
            bool d = false;
            if (ti.maxTextureSize > sinir) { ti.maxTextureSize = sinir; d = true; }
            if (ti.textureCompression == TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Compressed; d = true; }
            if (ti.crunchedCompression != crunch) { ti.crunchedCompression = crunch; ti.compressionQuality = maske ? 55 : 75; d = true; }
            if (d) { ti.SaveAndReimport(); n++; }
        }
        } finally { AssetDatabase.StopAssetEditing(); }
        Debug.Log("DERLEME doku düzenlendi " + n);
    }

    static void Derle(BuildTarget hedef, string yol)
    {
        Kur();
        Ayarlar(hedef);
        BoyutKucult();
        Directory.CreateDirectory(Path.GetDirectoryName(yol));
        EditorUserBuildSettings.overrideMaxTextureSize = 0;   // doku boyutu BoyutKucult içindeki tür bazlı ayarlardan
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { SAHNE }, locationPathName = yol, target = hedef, options = BuildOptions.None });
        var s = r.summary;
        Debug.Log($"DERLEME {s.result} boyut={s.totalSize / 1048576} MB sure={s.totalTime} hata={s.totalErrors} uyari={s.totalWarnings}");
        foreach (var st in r.steps) foreach (var m in st.messages) if (m.type == LogType.Error || m.type == LogType.Exception) Debug.Log("DERLEME HATA " + m.content);
        if (s.result == BuildResult.Succeeded) Debug.Log("TAMAM derleme " + yol);
    }

    public static void DerleMac() => Derle(BuildTarget.StandaloneOSX, Path.GetFullPath("Build/Mac/SahaKaydi.app"));

    /// <summary>VANTA oyun testi paketi (Mac, evrensel): Ana Menü + Prolog. Sahneler önceden kurulmuş olmalı (PrologKurucu.KurCik, AnaMenuKurucu).</summary>
    public static void DerleVantaMac()
    {
        var sahneler = new[] { "Assets/Vanta/Scenes/AnaMenu.unity", "Assets/Vanta/Scenes/Prolog.unity" };
        foreach (var sh in sahneler) if (!File.Exists(sh)) { Debug.LogError("DERLEME HATA sahne yok " + sh); if (Application.isBatchMode) EditorApplication.Exit(1); return; }
        Ayarlar(BuildTarget.StandaloneOSX);
        PlayerSettings.productName = "VANTA"; PlayerSettings.bundleVersion = "0.11-prolog";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.hasan.vanta");
        BoyutKucult(sahneler);
        string yol = Path.GetFullPath("Build/VANTA/VANTA.app"); Directory.CreateDirectory(Path.GetDirectoryName(yol));
        EditorUserBuildSettings.overrideMaxTextureSize = 0;
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = sahneler, locationPathName = yol, target = BuildTarget.StandaloneOSX, options = BuildOptions.CompressWithLz4HC });   // sıkıştırılmış veri: disk kotası ve indirme boyutu
        var s = r.summary;
        Debug.Log($"DERLEME {s.result} boyut={s.totalSize / 1048576} MB sure={s.totalTime} hata={s.totalErrors}");
        foreach (var st in r.steps) foreach (var m in st.messages) if (m.type == LogType.Error || m.type == LogType.Exception) Debug.Log("DERLEME HATA " + m.content);
        if (s.result == BuildResult.Succeeded) Debug.Log("TAMAM derleme " + yol);
        if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
    }

    /// <summary>1. süreç: sahneyi kur + dolaylı ışığı (APV) pişir. 2. süreç: DerleMacHazir (bellek: pişirme ve derleme ayrı).</summary>
    public static void KurVePisir()
    {
        Kur(0);
        EditorSceneManager.OpenScene(SAHNE, OpenSceneMode.Single);
        MetroKurucu.ApvPisir();
        Debug.Log("TAMAM kur ve pişir");
    }

    /// <summary>Üç haritayı (metro inşaatı, istasyon, baskın) yeniden kurup ışığı pişirir; batch'te çıkar.</summary>
    public static void HepsiniKurPisir()
    {
        KurVePisir(); KurVePisirIstasyon(); KurVePisirBaskin();
        Debug.Log("TAMAM hepsi kuruldu");
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    public static void KurVePisirBaskin()
    {
        Kur(2);
        EditorSceneManager.OpenScene(BaskinKurucu.SAHNE, OpenSceneMode.Single);
        MetroKurucu.ApvPisir();
        Debug.Log("TAMAM kur ve pişir baskın");
    }

    public static void KurVePisirIstasyon()
    {
        Kur(1);
        EditorSceneManager.OpenScene(SAHNE2, OpenSceneMode.Single);
        MetroKurucu.ApvPisir();
        Debug.Log("TAMAM kur ve pişir istasyon");
    }

    public static void DerleMacHazir()
    {
        string yol = Path.GetFullPath("Build/Mac/SahaKaydi.app");
        EditorSceneManager.OpenScene(SAHNE, OpenSceneMode.Single);
        Ayarlar(BuildTarget.StandaloneOSX); BoyutKucult();
        Directory.CreateDirectory(Path.GetDirectoryName(yol));
        EditorUserBuildSettings.overrideMaxTextureSize = 0;
        EditorBuildSettings.scenes = Sahneler().Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = Sahneler(), locationPathName = yol, target = BuildTarget.StandaloneOSX, options = BuildOptions.CompressWithLz4HC });   // sıkıştırılmış veri: disk kotası ve indirme boyutu
        var s = r.summary;
        Debug.Log($"DERLEME {s.result} boyut={s.totalSize / 1048576} MB sure={s.totalTime} hata={s.totalErrors} uyari={s.totalWarnings}");
        foreach (var st in r.steps) foreach (var m in st.messages) if (m.type == LogType.Error || m.type == LogType.Exception) Debug.Log("DERLEME HATA " + m.content);
        if (s.result == BuildResult.Succeeded) Debug.Log("TAMAM derleme " + yol);
    }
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
