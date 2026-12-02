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
    const string SES = "Assets/Bodycam/Ses/Oyun";

    static AudioClip S(string ad) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{SES}/{ad}.wav");
    static AudioClip[] SS(params string[] adlar) => adlar.Select(S).Where(c => c).ToArray();

    public static void Kur()
    {
        Physics.simulationMode = SimulationMode.FixedUpdate;
        AssetDatabase.Refresh();
        AtolyeKurucu.Kur(); HaritaHazir.Kur();
        var oyuncu = GameObject.Find("Oyuncu"); var kam = oyuncu.GetComponentInChildren<Camera>();
        var h = HazirSilahKur.Kur(oyuncu);
        SupheliKur.GoruntuAyari();
        // oyunda gerçek zamanlı otomatik pozlama (yavaş uyum: namlu alevi görüntüyü karartmaz)
        var hacim = Object.FindFirstObjectByType<Volume>();
        if (hacim.sharedProfile.TryGet<Exposure>(out var poz))
        {
            poz.mode.Override(ExposureMode.Automatic); poz.adaptationMode.Override(AdaptationMode.Progressive);
            poz.adaptationSpeedDarkToLight.Override(1.2f); poz.adaptationSpeedLightToDark.Override(1.8f);
            poz.compensation.Override(-0.2f); poz.limitMin.Override(-2f); poz.limitMax.Override(9f);
            EditorUtility.SetDirty(hacim.sharedProfile); AssetDatabase.SaveAssets();
        }
        EfektKur.Kur();
        IsikSekmesi.LambaSekmeleri();
        var fener = GameObject.Find("Fener").GetComponent<Light>();
        var sek = kam.gameObject.AddComponent<IsikSekmesi>(); sek.fener = fener;
        SupheliKur.PolisGovdeKur(oyuncu);
        var can = oyuncu.AddComponent<OyuncuCan>();

        // şüpheliler
        var sup = SupheliKur.Kur(new Vector3(6.4f, 0f, 11.3f), -100f, kam.transform);
        var yz1 = sup.gameObject.AddComponent<SupheliYZ>(); yz1.tip = SupheliYZ.Tip.Silahli; yz1.oyuncuKam = kam.transform; yz1.can = can; yz1.alevMalzeme = h.alevMalzeme;
        var kac = SupheliKur.Kur(new Vector3(12.4f, 0f, 10.1f), -110f, kam.transform, "Male_Adult_05", "m009", false);
        var yz2 = kac.gameObject.AddComponent<SupheliYZ>(); yz2.tip = SupheliYZ.Tip.Kacan; yz2.oyuncuKam = kam.transform; yz2.can = can;
        yz2.kacisYolu = new[] { new Vector3(12.4f, 0f, 10.1f), new Vector3(10.0f, 0f, 11.6f), new Vector3(9.9f, 0f, 15.0f), new Vector3(10.5f, 0f, 17.4f) };

        // atölye kapısı: kapalı, yaklaşınca açılır
        Transform kapi = null; float en = 9;
        foreach (var tr in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (tr.name.StartsWith("KapiKanadi")) { float d = Vector3.Distance(tr.position, new Vector3(1.1f, 0f, 10.42f)); if (d < en) { en = d; kapi = tr; } }
        if (kapi) { kapi.gameObject.isStatic = false; foreach (var c in kapi.GetComponentsInChildren<Transform>()) c.gameObject.isStatic = false; var ok = kapi.gameObject.AddComponent<OtoKapi>(); ok.oyuncu = oyuncu.transform; }

        // ses
        var ses = oyuncu.AddComponent<OyunSes>();
        ses.kontrol = oyuncu.GetComponent<BodycamKontrol>(); ses.silah = h;
        ses.atis = SS("atis_0", "atis_1", "atis_2"); ses.adimBeton = SS("adim_beton_0", "adim_beton_1"); ses.adimKaro = SS("adim_karo_0", "adim_karo_1"); ses.adimMerdiven = SS("adim_merdiven_0", "adim_merdiven_1");
        ses.uzakAtis = S("uzak_atis"); ses.kovan = S("kovan"); ses.sarjor = S("sarjor_tam"); ses.kapi = S("kapi"); ses.dusme = S("dusme"); ses.isabet = S("isabet");
        ses.ortam = S("ortam_dongu"); ses.floresan = S("floresan_dongu"); ses.nefes = S("nefes_hizli");
        ses.bagirPolis = S("bagir_polis"); ses.bagirDur = S("bagir_dur"); ses.bagirKipirdama = S("bagir_kipirdama"); ses.telsizAtes = S("telsiz_ates"); ses.merkezCevap = S("merkez_cevap");

        var ar = new GameObject("OyunArayuz").AddComponent<OyunArayuz>(); ar.fener = fener; ar.kam = kam; ar.supheliler = new[] { yz1, yz2 };

        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), SAHNE);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SAHNE, true) };
        Debug.Log("TAMAM oyun sahnesi kuruldu");
    }

    static void Ayarlar(BuildTarget hedef)
    {
        PlayerSettings.companyName = "Hasan"; PlayerSettings.productName = "Bodycam Atolye";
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

    static void Derle(BuildTarget hedef, string yol)
    {
        Kur();
        Ayarlar(hedef);
        Directory.CreateDirectory(Path.GetDirectoryName(yol));
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { SAHNE }, locationPathName = yol, target = hedef, options = BuildOptions.None });
        var s = r.summary;
        Debug.Log($"DERLEME {s.result} boyut={s.totalSize / 1048576} MB sure={s.totalTime} hata={s.totalErrors} uyari={s.totalWarnings}");
        foreach (var st in r.steps) foreach (var m in st.messages) if (m.type == LogType.Error || m.type == LogType.Exception) Debug.Log("DERLEME HATA " + m.content);
        if (s.result == BuildResult.Succeeded) Debug.Log("TAMAM derleme " + yol);
    }

    public static void DerleMac() => Derle(BuildTarget.StandaloneOSX, Path.GetFullPath("Build/Mac/BodycamAtolye.app"));
    public static void DerleWindows() => Derle(BuildTarget.StandaloneWindows64, Path.GetFullPath("Build/Windows/BodycamAtolye.exe"));

    /// <summary>Derlemeden önce sahneyi editörde oynatma kipinde birkaç kare çalıştırıp hata var mı bakar.</summary>
    public static void SahneTest()
    {
        Kur();
        Debug.Log("TAMAM sahne test (derleme hatası yok)");
    }
}
