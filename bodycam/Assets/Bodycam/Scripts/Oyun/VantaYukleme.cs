using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Bölüme girerken yükleme ekranı (onaylanan B): kararmış, yavaşça yaklaşan sahne görseli; sol altta küçük blok —
/// alttan dolan VANTA "V" (ilerleme), bölüm no + adı, kırmızı çizgi, Deniz'in defterinden tek satır, yer · saat.
/// Sahne arka planda yüklenir (LoadSceneAsync); ekran en az <see cref="enAz"/> sn kalır, sonra kararıp açılır.
/// </summary>
public class VantaYukleme : MonoBehaviour
{
    public struct Bolum { public string no, ad, not, yer, gorsel; }
    /// <summary>Sahne adı → yükleme ekranı bilgisi. Görsel: Resources/VantaHUD/Yukleme/&lt;ad&gt;.</summary>
    public static Bolum Bilgi(string sahne)
    {
        switch (sahne)
        {
            case "Prolog": return new Bolum { no = "PROLOG", ad = "Stopped Clock", not = Dil.D("“O sabah durmayan tek şey kum fırtınasıydı.”", "“The only thing that didn't stop that morning was the sandstorm.”"), yer = Dil.D("Kal'at Sefid  ·  06:12  ·  6 yıl önce", "Kal'at Sefid  ·  06:12  ·  six years ago"), gorsel = "prolog" };
            case "Pier9_Dis": case "Pier9_Ic": return new Bolum { no = Dil.D("BÖLÜM 1", "CHAPTER 1"), ad = "Chain of Custody", not = Dil.D("“Altı yıl geçti. Saat hâlâ altıyı on iki geçiyor.”", "“Six years on. The clock still reads 06:12.”"), yer = Dil.D("Pier 9  ·  akşam", "Pier 9  ·  evening"), gorsel = "pier9" };
            default: return new Bolum { no = "VANTA", ad = sahne, not = "", yer = "", gorsel = null };
        }
    }

    public static bool Yukleniyor => ornek;
    static VantaYukleme ornek;
    public float enAz = 4.5f;
    string sahne; Bolum b; Texture2D gorsel; float t, oran, cikis = -1f; AsyncOperation is_;

    /// <summary>Sahneyi yükleme ekranıyla açar (yoksa doğrudan yükler).</summary>
    public static void Yukle(string sahne)
    {
        if (ornek) return;
        if (!Application.CanStreamedLevelBeLoaded(sahne)) { Debug.LogWarning("[VANTA] sahne yok: " + sahne); return; }
        var g = new GameObject("VantaYukleme"); DontDestroyOnLoad(g); ornek = g.AddComponent<VantaYukleme>(); ornek.sahne = sahne;
    }

    IEnumerator Start()
    {
        Time.timeScale = 1f; AudioListener.pause = false;
        b = Bilgi(sahne); if (b.gorsel != null) gorsel = Resources.Load<Texture2D>("VantaHUD/Yukleme/" + b.gorsel);
        yield return null; yield return null;   // ekran bir kare çizilsin (siyah + blok), sonra yükleme başlasın
        is_ = SceneManager.LoadSceneAsync(sahne); is_.allowSceneActivation = false;
        while (is_.progress < 0.9f || t < enAz) { oran = Mathf.Max(oran, Mathf.Min(is_.progress / 0.9f, t / enAz)); yield return null; }
        oran = 1f; yield return new WaitForSecondsRealtime(0.35f);
        is_.allowSceneActivation = true;
        while (!is_.isDone) yield return null;
        cikis = 0f;                                 // yeni sahne açıldı: ekran yavaşça kararır, oyun görünür
        while (cikis < 0.9f) { cikis += Time.unscaledDeltaTime; yield return null; }
        Destroy(gameObject);
    }

    void OnDestroy() { if (ornek == this) ornek = null; }
    void Update() { t += Time.unscaledDeltaTime; }

    void OnGUI()
    {
        GUI.depth = -200;
        float a = cikis < 0 ? 1f : 1f - VantaEkran.Yumusak(cikis / 0.9f), u = VantaEkran.U;
        VantaEkran.Siyah(a);
        if (cikis >= 0f) return;
        if (gorsel)
        {   // kararmış, yavaşça yaklaşan görsel + köşe kararması
            float z = 1f + 0.03f * t / 6f, w = Screen.width * z, h = w * gorsel.height / gorsel.width;
            if (h < Screen.height * z) { h = Screen.height * z; w = h * gorsel.width / gorsel.height; }
            var o = GUI.color; GUI.color = new Color(0.38f, 0.38f, 0.38f, VantaEkran.Yumusak(t / 0.8f));
            GUI.DrawTexture(new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h), gorsel); GUI.color = o;
            Vinyet();
        }
        float g = VantaEkran.Yumusak(t / 0.8f), g2 = VantaEkran.Yumusak((t - 0.6f) / 0.9f);
        float x = 110f, y = 1080f - 250f;
        var r = VantaEkran.R(x - 6, y + 2, 54, 54); r.x = 104f * u; r.width = r.height;      // sol kenara sabit (ultra genişte de köşede)
        VantaEkran.V(r, true, oran, g);
        float lx = 176f * u;
        VantaEkran.Metin(new Rect(lx, y * u, 900 * u, 24 * u), b.no, VantaEkran.Yazi.Orta, 15, A(VantaEkran.KUM, g));
        VantaEkran.Metin(new Rect(lx, (y + 22) * u, 900 * u, 50 * u), b.ad, VantaEkran.Yazi.Cinzel, 36, A(VantaEkran.BEYAZ, g));
        VantaEkran.Kutu(new Rect(lx + 2 * u, (y + 78) * u, 40 * u * g, 2 * u), VantaEkran.KIRMIZI);
        VantaEkran.Metin(new Rect(lx, (y + 96) * u, 1200 * u, 30 * u), b.not, VantaEkran.Yazi.Ince, 21, A(new Color32(205, 199, 188, 255), g2));
        VantaEkran.Metin(new Rect(lx, (y + 130) * u, 1200 * u, 24 * u), b.yer, VantaEkran.Yazi.Orta, 15, A(VantaEkran.SOLUK, g2));
    }

    static Color A(Color c, float a) { c.a *= a; return c; }

    static Texture2D vinyet;
    static void Vinyet()
    {
        if (!vinyet)
        {
            int n = 128; vinyet = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2 - 1, dy = (y + 0.5f) / n * 2 - 1; float r = Mathf.Clamp01(dx * dx * 0.62f + dy * dy * 0.8f);
                vinyet.SetPixel(x, y, new Color(0, 0, 0, r * 0.85f));
            }
            vinyet.Apply();
        }
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), vinyet);
    }
}
