using UnityEngine;

/// <summary>
/// VANTA tam ekran arayüzleri için ortak çizim (OnGUI, 1920x1080 tabanlı ölçek): açılış uyarıları, kulaklık, ilk açılış sihirbazı,
/// içerik uyarısı ve yükleme ekranı. Yazı tipleri Resources/VantaHUD/Yazi; V simgesi Resources/VantaHUD/Ikon/v_logo (D2).
/// </summary>
public static class VantaEkran
{
    public static readonly Color KUM = new Color32(201, 161, 91, 255), KREM = new Color32(236, 229, 214, 255), BEYAZ = new Color32(240, 234, 224, 255),
                                 KIRMIZI = new Color32(200, 16, 46, 255), SOLUK = new Color32(140, 134, 126, 255), KOYU = new Color32(110, 104, 98, 255);
    static Font cinzel, ince, orta; static Texture2D vDoku, beyaz;
    static readonly GUIStyle stil = new GUIStyle();
    public static float U => Screen.height / 1080f;

    static void Hazirla()
    {
        if (beyaz) return;
        cinzel = Resources.Load<Font>("VantaHUD/Yazi/Cinzel"); ince = Resources.Load<Font>("VantaHUD/Yazi/InterDisplay-Light"); orta = Resources.Load<Font>("VantaHUD/Yazi/Inter-Medium");
        vDoku = Resources.Load<Texture2D>("VantaHUD/Ikon/v_logo"); beyaz = Texture2D.whiteTexture;
    }

    public enum Yazi { Cinzel, Ince, Orta }
    static Font Al(Yazi y) { Hazirla(); var f = y == Yazi.Cinzel ? cinzel : y == Yazi.Ince ? ince : orta; return f ? f : (orta ? orta : null); }

    /// <summary>1920x1080 tabanlı dikdörtgeni ekrana ölçekler (ortalanmış, en-boy korunur).</summary>
    public static Rect R(float x, float y, float w, float h)
    {
        float u = U, ox = (Screen.width - 1920f * u) * 0.5f;
        return new Rect(ox + x * u, y * u, w * u, h * u);
    }

    /// <summary>Doğrusal (linear) renk alanında IMGUI rengi doğrusal sayıp açıyor: koyu kırmızı pembe görünüyordu (oyuncu testi). Tasarım renkleri gamma: çevir.</summary>
    public static Color G(Color c) => QualitySettings.activeColorSpace == ColorSpace.Linear ? new Color(Mathf.GammaToLinearSpace(c.r), Mathf.GammaToLinearSpace(c.g), Mathf.GammaToLinearSpace(c.b), c.a) : c;
    public static void Kutu(Rect r, Color c) { Hazirla(); var o = GUI.color; GUI.color = G(c); GUI.DrawTexture(r, beyaz); GUI.color = o; }
    public static void Siyah(float a) { Kutu(new Rect(-2, -2, Screen.width + 4, Screen.height + 4), new Color(0.024f, 0.024f, 0.027f, a)); }

    public static void Metin(Rect r, string s, Yazi y, float boy, Color c, TextAnchor hiza = TextAnchor.UpperLeft, bool sar = false, float satir = 1f)
    {
        if (string.IsNullOrEmpty(s) || c.a <= 0.001f) return;
        stil.font = Al(y); stil.fontSize = Mathf.Max(6, Mathf.RoundToInt(boy * U)); stil.normal.textColor = G(c); stil.alignment = hiza; stil.wordWrap = sar; stil.richText = false;
        stil.clipping = TextClipping.Overflow;
        GUI.Label(r, s, stil);
    }

    public static float Genislik(string s, Yazi y, float boy)
    {
        stil.font = Al(y); stil.fontSize = Mathf.Max(6, Mathf.RoundToInt(boy * U)); stil.wordWrap = false;
        return stil.CalcSize(new GUIContent(s)).x;
    }

    public static float Yukseklik(string s, Yazi y, float boy, float w)
    {
        stil.font = Al(y); stil.fontSize = Mathf.Max(6, Mathf.RoundToInt(boy * U)); stil.wordWrap = true;
        return stil.CalcHeight(new GUIContent(s), w);
    }

    /// <summary>Ortalı satır (1920 tabanında y).</summary>
    public static void Orta(float y, string s, Yazi yz, float boy, Color c, float h = 60f) => Metin(R(0, y, 1920, h), s, yz, boy, c, TextAnchor.UpperCenter);

    /// <summary>Seçili maddenin iki yanında kırmızı çizgiler ("— DEVAM ET —").</summary>
    public static void Secili(Rect r, string s, Yazi yz, float boy, bool secili)
    {
        Metin(r, s, yz, boy, secili ? BEYAZ : SOLUK, TextAnchor.MiddleCenter);
        if (!secili) return;
        float w = Genislik(s, yz, boy), cx = r.center.x, cy = r.center.y + 2f * U;
        Kutu(new Rect(cx - w * 0.5f - 52f * U, cy, 32f * U, 2f * U), KIRMIZI); Kutu(new Rect(cx + w * 0.5f + 20f * U, cy, 32f * U, 2f * U), KIRMIZI);
    }

    /// <summary>D2 V simgesi: kayıt → alttan kum rengiyle dolar (f 0..1); yükleme → üzerinden ışık şeridi geçer (f konum 0..1).</summary>
    public static void V(Rect r, bool kayit, float f, float a = 1f)
    {
        Hazirla(); if (!vDoku) return;
        var renk = kayit ? KUM : BEYAZ; var o = GUI.color;
        GUI.color = new Color(renk.r, renk.g, renk.b, 0.25f * a); GUI.DrawTexture(r, vDoku);
        if (kayit)
        {
            float d = Mathf.Clamp01(0.06f + 0.88f * f);
            GUI.color = new Color(renk.r, renk.g, renk.b, a);
            GUI.DrawTextureWithTexCoords(new Rect(r.x, r.yMax - r.height * d, r.width, r.height * d), vDoku, new Rect(0, 0, 1, d));
        }
        else
        {
            float x0 = f * 1.4f - 0.3f, w = 0.25f, a0 = Mathf.Clamp01(x0), a1 = Mathf.Clamp01(x0 + w);
            if (a1 > a0) { GUI.color = new Color(renk.r, renk.g, renk.b, a); GUI.DrawTextureWithTexCoords(new Rect(r.x + r.width * a0, r.y, r.width * (a1 - a0), r.height), vDoku, new Rect(a0, 0, a1 - a0, 1)); }
        }
        GUI.color = o;
    }

    public static float Yumusak(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
}
