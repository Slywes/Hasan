using System.IO;
using System.Linq;
using UnityEngine;

// Otomatik oyun testi: "-ototest [taraf] [sure] [klasor]" ile açılırsa maçı kendiliğinden başlatır,
// belirli aralıklarla ekran görüntüsü alır, yaşayan sayılarını günlüğe yazar ve süre dolunca çıkar.
[DefaultExecutionOrder(-200)]
public class OtoTest : MonoBehaviour
{
    float sure = 60, aralik = 4, t, sonrakiCek = 3, sonrakiLog; string klasor = "ototest"; int kare;
    bool aktif; static OtoTest Ornek; float topSure;

    void Awake()
    {
        var a = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(a, "-ototest");
        if (i < 0 && PlayerPrefs.GetInt("ototest", 0) == 1)
        {   // editör oyun modu testi (OyunKur.OynaTest)
            a = new[] { "-ototest", PlayerPrefs.GetInt("ototest_taraf", 0).ToString(), PlayerPrefs.GetFloat("ototest_sure", 50).ToString(System.Globalization.CultureInfo.InvariantCulture), "Logs/ototest" };
            i = 0; PlayerPrefs.DeleteKey("ototest"); PlayerPrefs.Save();
        }
        if (i < 0) { enabled = false; return; }
        aktif = true;
        if (Ornek != null) { Destroy(gameObject); return; }   // raunt arası sahne yenilense de test sürer
        Ornek = this; transform.SetParent(null); DontDestroyOnLoad(gameObject);
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (sc, m) => { if (aktif) OyunMenu.MacSuruyor = true; };   // maç bitip sahne yenilenince yeni maç kendiliğinden başlar
        if (a.Length > i + 1 && int.TryParse(a[i + 1], out var tr)) OyunMenu.SecilenTaraf = tr;
        if (a.Length > i + 2 && float.TryParse(a[i + 2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var s)) sure = s;
        if (a.Length > i + 3) klasor = a[i + 3];
        Directory.CreateDirectory(klasor);
        OyunMenu.MacSuruyor = true;
        int mod = PlayerPrefs.GetInt("ototest_mod", 0); PlayerPrefs.SetInt("mod", mod); PlayerPrefs.DeleteKey("ototest_mod");
        Time.maximumDeltaTime = 0.2f;   // yazılımsal GPU'da kare başına en çok 0,2 sn oyun zamanı
        silahTestiAcik = PlayerPrefs.GetInt("silahtest", 0) == 1 && mod == 0; PlayerPrefs.DeleteKey("silahtest"); PlayerPrefs.Save();
        Debug.Log($"OTOTEST basladi taraf={OyunMenu.SecilenTaraf} sure={sure} harita={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
    }

    // test ölçümleri: hata/istisna sayısı (editör arama dizini gürültüsü hariç), takılan botlar, silah testi
    static int hataSayisi; static readonly System.Collections.Generic.List<string> hatalar = new System.Collections.Generic.List<string>();
    readonly System.Collections.Generic.Dictionary<Bot, (Vector3 p, float t)> sonHareket = new System.Collections.Generic.Dictionary<Bot, (Vector3, float)>();
    readonly System.Collections.Generic.HashSet<string> takilanlar = new System.Collections.Generic.HashSet<string>();
    int silahAdim = -1; float silahT = 4f; string silahRapor = "";
    void OnEnable() { Application.logMessageReceived += Gunluk; }
    void OnDisable() { Application.logMessageReceived -= Gunluk; }
    static void Gunluk(string m, string iz, LogType t)
    {
        if ((t == LogType.Exception || t == LogType.Error) && !iz.Contains("SearchDatabase") && !m.Contains("SearchDatabase") && !m.StartsWith("OTOTEST"))
        { hataSayisi++; if (hatalar.Count < 8) hatalar.Add(m.Split('\n')[0]); }
    }

    bool silahTestiAcik;
    void SilahTesti()
    {
        if (!silahTestiAcik) return;
        var y = FindFirstObjectByType<SilahYonetici>(); if (!y || y.silahlar == null) return;
        silahT -= Time.deltaTime; if (silahT > 0) return;
        silahAdim++;
        int i = silahAdim / 3, adim = silahAdim % 3;
        if (i >= y.silahlar.Length) { if (silahAdim == y.silahlar.Length * 3) Debug.Log("OTOTEST silah testi: " + silahRapor); silahT = 999; return; }
        var s = y.silahlar[i];
        if (adim == 0) { y.Sec(i); silahT = 1.2f; }
        else if (adim == 1) { int once = s.mermi; s.Ates(); silahRapor += $"{s.ad}: ateş {(s.yakin ? "savurma" : (s.mermi < once ? "OK" : "YOK"))} "; silahT = 0.9f; }
        else { int once = s.mermi; s.SarjorDegistir(); silahRapor += $"şarjör {(s.yakin ? "inceleme" : "başladı")} | "; silahT = 2.5f; }
    }

    void Update()
    {
        if (!aktif) return;
        SilahTesti();
        foreach (var b in Bot.Hepsi)
        {
            if (!b) continue;
            if (!sonHareket.TryGetValue(b, out var h) || (b.transform.position - h.p).sqrMagnitude > 1.5f * 1.5f) sonHareket[b] = (b.transform.position, Time.time);
            else if (Time.time - h.t > 20f && !b.GetComponent<Asker>().Olu && Bot.Aktif && !b.Duruyor) takilanlar.Add(b.name + "@" + b.transform.position.ToString("F0"));
            if (b.Duruyor || !Bot.Aktif || Time.time - b.SonAtes < 3f) sonHareket[b] = (b.transform.position, Time.time);
        }
        topSure += Time.timeScale > 0 ? Time.deltaTime : Time.unscaledDeltaTime; t = topSure;   // oyun zamanı (raundlar boyunca birikir; menüde de akar)
        if (t >= sonrakiCek) { sonrakiCek += aralik; Cek(); }
        if (t >= sonrakiLog)
        {
            sonrakiLog += 2f;
            var m = TakimMaci.Ornek;
            if (m) Debug.Log($"OTOTEST t={t:F0} fps={1f / Mathf.Max(Time.unscaledDeltaTime, 1e-4f):F1} oh={m.takim0.Count(x => x && x.gameObject.activeInHierarchy && !x.Olu)} sg={m.takim1.Count(x => x && x.gameObject.activeInHierarchy && !x.Olu)} oyuncuOlu={(OyuncuHedef.Ornek && OyuncuHedef.Ornek.Olu)} " +
                string.Join(" ", Bot.Hepsi.Take(10).Select(b => $"{b.name}:{b.transform.position.x:F0},{b.transform.position.y:F0},{b.transform.position.z:F0}[{b.Teshis}]")));
        }
        if (t >= sure)
        {
            Debug.Log("OTOTEST istatistik: " + string.Join(" | ", Istatistik.K.Values.OrderByDescending(k => k.oldurme).Select(k => $"{k.ad}({k.takim}) {k.oldurme}/{k.olum}/{k.asist}")));
            Debug.Log($"OTOTEST hata={hataSayisi} " + string.Join(" || ", hatalar));
            Debug.Log($"OTOTEST takilan={takilanlar.Count} " + string.Join(", ", takilanlar));
            Debug.Log($"OTOTEST oldurme_toplam={Istatistik.K.Values.Sum(k => k.oldurme)} olum_toplam={Istatistik.K.Values.Sum(k => k.olum)}");
            if (TakimMaci.Ornek && TakimMaci.Ornek.RauntKipi) Debug.Log($"OTOTEST raunt mod={TakimMaci.Ornek.SecilenMod} oynanan={TakimMaci.Ornek.Raunt} sonuclar={string.Join(" | ", TakimMaci.RauntSonuclari)}");
            Debug.Log("OTOTEST bitti"); aktif = false;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#else
            Application.Quit();
#endif
        }
    }

    Camera ust;
    void Cek()
    {
        string ad = Path.Combine(klasor, $"kare_{kare:000}");
        if (!Application.isBatchMode) ScreenCapture.CaptureScreenshot(ad + ".png");
        else Yaz(Camera.main, ad + ".png", 960, 540);
        // yukarıdan harita görünümü: botların konumu
        if (!ust)
        {
            ust = new GameObject("OtoTestUst").AddComponent<Camera>(); ust.enabled = false; ust.orthographic = true; ust.orthographicSize = 31;
            ust.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
            ust.transform.SetPositionAndRotation(new Vector3(0, 60, 0), Quaternion.Euler(90, 0, 0)); ust.farClipPlane = 120;
        }
        Yaz(ust, ad + "_ust.png", 800, 600);
        kare++;
    }

    static void Yaz(Camera k, string yol, int w, int h)
    {
        if (!k) return;
        var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
        var eski = k.targetTexture; k.targetTexture = rt; k.Render(); k.targetTexture = eski;
        var on = RenderTexture.active; RenderTexture.active = rt;
        var tx = new Texture2D(w, h, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, w, h), 0, 0); tx.Apply();
        RenderTexture.active = on; RenderTexture.ReleaseTemporary(rt);
        File.WriteAllBytes(yol, tx.EncodeToPNG()); Destroy(tx);
    }
}
