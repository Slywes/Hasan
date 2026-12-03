using UnityEngine;

// Görev başı başlık kartı (sol alt): kalın görev adı, altında tarih/saat, kişi, birlik, yer satırları.
// Satırlar daktilo gibi harf harf yazılır; yazılırken kısa parazit (karakter titremesi) olur; ~7 sn sonra solar.
public class BaslikKarti : MonoBehaviour
{
    public string baslik = "KÜL OCAĞI";
    public string[] satirlar = { "03 ARA 2026 · 02:40", "Komiser Yrd. Demir-1", "Özel Harekât · Demir Timi", "Akçalı, Derinkale" };
    public float sure = 7.5f;
    float t; GUIStyle bs, ss;
    const string PARAZIT = "▒░▓|/\\#*";

    void Update() { t += Time.unscaledDeltaTime; if (t > sure + 1f) Destroy(this); }

    void OnGUI()
    {
        if (OyunMenu.Acik) return;
        float h = Screen.height, w = Screen.width;
        if (bs == null)
        {
            bs = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(h / 22f), fontStyle = FontStyle.Bold, alignment = TextAnchor.LowerLeft };
            ss = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(h / 60f), alignment = TextAnchor.UpperLeft };
        }
        float a = Mathf.Clamp01(t * 3f) * Mathf.Clamp01((sure - t) * 1.2f);
        float x = w * 0.065f, y = h * 0.64f;
        GUI.color = new Color(0, 0, 0, a * 0.7f); GUI.Label(new Rect(x + 2, y + 2, w * 0.6f, h * 0.07f), Yaz(baslik, t * 18f, false), bs);
        GUI.color = new Color(0.95f, 0.95f, 0.93f, a); GUI.Label(new Rect(x, y, w * 0.6f, h * 0.07f), Yaz(baslik, t * 18f, true), bs);
        float yy = y + h * 0.075f, bas = 0.6f;
        for (int i = 0; i < satirlar.Length; i++)
        {
            float tt = (t - bas - i * 0.45f) * 28f; if (tt <= 0) break;
            GUI.color = new Color(0, 0, 0, a * 0.7f); GUI.Label(new Rect(x + 1, yy + 1, w * 0.6f, h * 0.03f), Yaz(satirlar[i], tt, false), ss);
            GUI.color = new Color(0.86f, 0.86f, 0.82f, a); GUI.Label(new Rect(x, yy, w * 0.6f, h * 0.03f), Yaz(satirlar[i], tt, true), ss);
            yy += h * 0.024f;
        }
        GUI.color = Color.white;
    }

    // n harf yazılmış; son 2 harf parazitli (yalnız yazılırken)
    static string Yaz(string s, float n, bool parazit)
    {
        int k = Mathf.Clamp((int)n, 0, s.Length);
        if (k >= s.Length) return s;
        var b = new System.Text.StringBuilder(s.Substring(0, k));
        if (parazit) for (int i = 0; i < 2 && k + i < s.Length; i++) b.Append(PARAZIT[Random.Range(0, PARAZIT.Length)]);
        return b.ToString();
    }
}
