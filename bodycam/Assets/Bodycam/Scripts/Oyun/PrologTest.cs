using System.IO;
using UnityEngine;

/// <summary>
/// Oynatma testi (editör oyun modu, PlayerPrefs "prologtest"=1): HUD olaylarını sırayla tetikler, her birinde
/// kamera görüntüsü + VantaHUD çizimini Logs/prologtest/*.png olarak kaydeder, sonra editörü kapatır.
/// </summary>
public class PrologTest : MonoBehaviour
{
    public static bool Calisiyor;
    float t; int adim; string klasor = "Logs/prologtest";
    OyuncuCan can; SilahYonetici yon;

    void Awake()
    {
        if (PlayerPrefs.GetInt("prologtest", 0) != 1) { enabled = false; return; }
        PlayerPrefs.DeleteKey("prologtest"); PlayerPrefs.Save(); Calisiyor = true;
        Directory.CreateDirectory(klasor); Time.maximumDeltaTime = 0.2f; Time.captureFramerate = 20;   // sabit adım: yavaş yazılımsal GPU’da süreli HUD öğeleri (altyazı, ipucu, kayıt) kare alınmadan bitmesin
        Debug.Log("PROLOGTEST basladi");
    }

    void Start() { can = FindFirstObjectByType<OyuncuCan>(); yon = FindFirstObjectByType<SilahYonetici>(); }

    void Update()
    {
        t += Time.unscaledDeltaTime;
        (float zaman, System.Action is_)[] plan =
        {
            (2.0f, () => VantaGorev.Ekle("ekip", "Yardım ekibini bul", "Cami avlusu · Dr. Bianchi")),
            (3.0f, () => Cek("1_yeni_hedef")),
            (5.0f, () => { var s = yon ? yon.Aktif : null; if (s) s.mermi = Mathf.Max(0, s.mermi - 4); }),
            (5.4f, () => Cek("2_mermi")),
            (7.0f, () => { if (can) { can.Hasar(50f, can.transform.position + can.transform.forward * 10f); can.Hasar(50f, can.transform.position + can.transform.forward * 10f); } }),
            (7.25f, () => Cek("3_hasar_plaka")),
            (9.0f, () => { if (yon) yon.Sec(1); }),
            (9.7f, () => Cek("4_silah_karti")),
            (10.4f, () => { VantaKayit.Kaydet("PROLOG", "Test", 1); VantaHUD.Ipucu("F", "Kapıyı yavaşça aç", 3f); VantaHUD.Altyazi("PİLOT", "Kal'at Sefid'e iki dakika. Rüzgâr sertleşiyor.", 3f, true); }),
            (11.3f, () => Cek("4b_kayit_ipucu_telsiz")),
            (12.0f, () => { if (can) can.can = 22f; }),
            (12.6f, () => Cek("5_dusuk_can")),
            (14.0f, () => { if (can) can.can = 90f; VantaGorev.Tamamla("ekip"); VantaGorev.Ekle("bodrum", "Bodrumu ara", "Avlunun altı"); VantaGorev.Kisi("Dr. Bianchi", VantaGorev.Durum.Kurtarildi); VantaGorev.Kisi("Milis lideri", VantaGorev.Durum.Tutuklandi); }),
            (14.8f, () => Cek("6_hedef_tamam")),
            (17.0f, () => { if (OyunMenu.Ornek) OyunMenu.Ornek.Duraklat(); }),
            (17.6f, () => Cek("7_durak_gorevler")),
            (18.2f, () => { if (OyunMenu.Ornek) OyunMenu.Ornek.SendMessage("Devam", SendMessageOptions.DontRequireReceiver); }),
            (18.6f, () => Bak("8_pazar_milis", 40f, -13f, 44f, 13.5f)),
            (19.2f, () => Bak("9_marcus", 72f, -40f, 78.6f, -50.5f)),
            (19.8f, () => Bak("10_bodrum_ekip", 70.5f, 17.5f, 64.9f, 16.5f, true)),
            (20.4f, () => Bak("11_konvoy", 30f, 12f, 17.5f, 20.6f)),
            (21.0f, () => Bak("12_sokak_koylu", 52f, 16f, 58.5f, 22.5f)),
            (21.6f, () => Bitir()),
        };
        while (adim < plan.Length && t >= plan[adim].zaman) { var p = plan[adim]; adim++; try { p.is_(); } catch (System.Exception e) { Debug.LogError("PROLOGTEST HATA " + e); } }
    }

    void Cek(string ad)
    {
        var k = Camera.main; if (!k) { Debug.LogError("PROLOGTEST HATA kamera yok"); return; }
        int w = 1280, h = 720;
        var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
        var eski = k.targetTexture; k.targetTexture = rt; k.Render(); k.targetTexture = eski;
        var on = RenderTexture.active; RenderTexture.active = rt;
        if (VantaHUD.Ornek) { GL.PushMatrix(); GL.LoadPixelMatrix(0, w, h, 0); VantaHUD.Ornek.Ciz(w, h); GL.PopMatrix(); }
        var tx = new Texture2D(w, h, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, w, h), 0, 0); tx.Apply();
        RenderTexture.active = on; RenderTexture.ReleaseTemporary(rt);
        File.WriteAllBytes(Path.Combine(klasor, ad + ".png"), tx.EncodeToPNG()); Destroy(tx);
        Debug.Log("PROLOGTEST kare " + ad);
    }

    /// <summary>Sahne denetimi: verilen noktadan hedefe bakan geçici kamerayla kare (HUD yok).</summary>
    void Bak(string ad, float x, float z, float hx, float hz, bool bodrum = false)
    {
        float Y(float px, float pz, float ust) => Physics.Raycast(new Vector3(px, ust, pz), Vector3.down, out var h, 400f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : 0f;
        float ust = 90f;
        if (bodrum) { var bz = System.Array.Find(FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None), r => r.name.StartsWith("BodrumZemin")); ust = bz ? bz.bounds.max.y + 1.2f : -2f; }
        var g = new GameObject("TestKamera"); var k = g.AddComponent<Camera>(); k.fieldOfView = 55; k.nearClipPlane = 0.05f; k.farClipPlane = 1500;
        g.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
        var p = new Vector3(x, Y(x, z, ust) + 1.7f, z); var hdf = new Vector3(hx, Y(hx, hz, ust) + 1.1f, hz);
        g.transform.SetPositionAndRotation(p, Quaternion.LookRotation(hdf - p));
        int w = 1280, h2 = 720; var rt = RenderTexture.GetTemporary(w, h2, 24, RenderTextureFormat.ARGB32);
        k.targetTexture = rt; for (int i = 0; i < 3; i++) k.Render(); k.targetTexture = null;
        var on = RenderTexture.active; RenderTexture.active = rt;
        var tx = new Texture2D(w, h2, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, w, h2), 0, 0); tx.Apply();
        RenderTexture.active = on; RenderTexture.ReleaseTemporary(rt);
        File.WriteAllBytes(Path.Combine(klasor, ad + ".png"), tx.EncodeToPNG()); Destroy(tx); Destroy(g);
        Debug.Log("PROLOGTEST bakis " + ad);
    }

    void Bitir()
    {
        Debug.Log("TAMAM PROLOGTEST");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(0);
#else
        Application.Quit();
#endif
    }
}
