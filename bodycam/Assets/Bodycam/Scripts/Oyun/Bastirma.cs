using UnityEngine;

/// <summary>
/// Bastırma ateşi: düşman mermisi oyuncunun başına 1,8 m'den yakın geçince (isabet etmeden) —
///  • ses: süpersonik mermi "çat"ı (yakın geçişte sert, uzakta vızıltı), sol/sağ kulağa göre konumlu
///  • görüntü: ekran kenarları kısa süre kararır ve hafif bulanır (bastırma birikir, 2-3 sn'de söner)
///  • nişan: silah sapması artar (HazirSilah, Bastirma.SapmaCarpani), kamera hafif sarsılır
/// Bot ateşinde Bastirma.MermiGecti(baş, yön, mesafe) çağrılır. Oyuncuya OyuncuCan ekler.
/// </summary>
public class Bastirma : MonoBehaviour
{
    public static float Deger { get; private set; }              // 0..1
    public static float SapmaCarpani => 1f + Deger * 1.6f;
    static Bastirma ornek; static AudioClip catlama, vizilti;
    AudioSource kaynak; Texture2D kenar;

    void Awake()
    {
        ornek = this; Deger = 0f;
        kaynak = gameObject.AddComponent<AudioSource>(); kaynak.spatialBlend = 0.6f; kaynak.playOnAwake = false; kaynak.bypassReverbZones = true; kaynak.priority = 20;
        if (!catlama) { catlama = Uret("MermiCatlama", 0.09f, true); vizilti = Uret("MermiVizilti", 0.22f, false); }
        kenar = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float dx = (x - 31.5f) / 31.5f, dy = (y - 31.5f) / 31.5f; float r = Mathf.Sqrt(dx * dx + dy * dy); kenar.SetPixel(x, y, new Color(0, 0, 0, Mathf.SmoothStep(0f, 1f, (r - 0.55f) / 0.5f))); }
        kenar.Apply();
    }

    /// <summary>Çatlama: çok kısa, keskin gürültü patlaması (N-dalgası) · vızıltı: yükselip alçalan tiz ıslık + gürültü.</summary>
    static AudioClip Uret(string ad, float sure, bool sert)
    {
        int sr = 44100, n = (int)(sr * sure); var d = new float[n]; var r = new System.Random(sert ? 3 : 7);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr, g = (float)(r.NextDouble() * 2 - 1);
            if (sert) { float z = Mathf.Exp(-t * 90f); d[i] = (i < sr * 0.0008f ? 1f : -0.6f) * Mathf.Exp(-t * 400f) + g * z * 0.55f; }
            else { float z = Mathf.Sin(Mathf.PI * t / sure); d[i] = (Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(2400f, 1500f, t / sure) * t) * 0.35f + g * 0.25f) * z * z; }
        }
        var c = AudioClip.Create(ad, n, 1, sr, false); c.SetData(d, 0); return c;
    }

    /// <summary>Mermi oyuncunun yakınından geçti: kaynak (namlu) ve yön; en yakın geçiş noktasına göre etki.</summary>
    public static void MermiGecti(Vector3 kaynakNokta, Vector3 yon, float menzil)
    {
        if (!ornek) return; var kam = Camera.main; if (!kam) return;
        var bas = kam.transform.position; var v = bas - kaynakNokta; float proj = Vector3.Dot(v, yon);
        if (proj < 1f || proj > menzil + 1f) return;                                    // oyuncu merminin gerisinde ya da ötesinde
        var yakin = kaynakNokta + yon * proj; float m = (bas - yakin).magnitude;
        if (m > 1.8f) return;
        float g = Mathf.InverseLerp(1.8f, 0.25f, m);
        Deger = Mathf.Clamp01(Deger + 0.18f + 0.3f * g);
        ornek.kaynak.transform.position = yakin;
        ornek.kaynak.pitch = Random.Range(0.92f, 1.1f);
        ornek.kaynak.PlayOneShot(g > 0.45f ? catlama : vizilti, Mathf.Lerp(0.35f, 0.9f, g));
    }

    void Update() { Deger = Mathf.MoveTowards(Deger, 0f, Time.deltaTime * 0.38f); }

    void OnGUI()
    {
        if (Deger < 0.02f) return;
        GUI.depth = 5; var o = GUI.color; GUI.color = new Color(1, 1, 1, Deger * 0.55f);
        GUI.DrawTexture(new Rect(-Screen.width * 0.05f, -Screen.height * 0.05f, Screen.width * 1.1f, Screen.height * 1.1f), kenar);
        GUI.color = o;
    }
}
