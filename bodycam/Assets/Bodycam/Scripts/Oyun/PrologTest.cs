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
        Directory.CreateDirectory(klasor); Time.maximumDeltaTime = 0.2f;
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
            (12.0f, () => { if (can) can.can = 22f; }),
            (12.6f, () => Cek("5_dusuk_can")),
            (14.0f, () => { if (can) can.can = 90f; VantaGorev.Tamamla("ekip"); VantaGorev.Ekle("bodrum", "Bodrumu ara", "Avlunun altı"); VantaGorev.Kisi("Dr. Bianchi", VantaGorev.Durum.Kurtarildi); VantaGorev.Kisi("Milis lideri", VantaGorev.Durum.Tutuklandi); }),
            (14.8f, () => Cek("6_hedef_tamam")),
            (17.0f, () => { if (OyunMenu.Ornek) OyunMenu.Ornek.Duraklat(); }),
            (17.6f, () => Cek("7_durak_gorevler")),
            (18.5f, () => Bitir()),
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
