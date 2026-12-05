using System.Collections.Generic;
using UnityEngine;

// Gece görüşü göstergesi (özgün tasarım): solda dikey kazanç ölçeği (üstte güneş, altta ay, tik çizgileri,
// kayan ok + sayısal değer), sol altta pil. İnce camgöbeği çizgiler; doku kodla çizilir, BodycamSikistirma gölgelendiricisi
// tüp görüntüsü açıkken bindirir (editör vitrininde de görünür).
public static class GeceArayuz
{
    const int W = 80, H = 240;
    const int OLCEK_UST = 13, OLCEK_ALT = 119, X = 14;
    static Texture2D doku; static byte[] px; static string sonYazi; static float sonCiz = -1f;

    static readonly Dictionary<char, string[]> G = new Dictionary<char, string[]>
    {
        {'0', new[]{" ### ","#   #","#  ##","# # #","##  #","#   #"," ### "}}, {'1', new[]{"  #  "," ##  ","  #  ","  #  ","  #  ","  #  "," ### "}},
        {'2', new[]{" ### ","#   #","    #","   # ","  #  "," #   ","#####"}}, {'3', new[]{"#####","   # ","  #  ","   # ","    #","#   #"," ### "}},
        {'4', new[]{"   # ","  ## "," # # ","#  # ","#####","   # ","   # "}}, {'5', new[]{"#####","#    ","#### ","    #","    #","#   #"," ### "}},
        {'6', new[]{"  ## "," #   ","#    ","#### ","#   #","#   #"," ### "}}, {'7', new[]{"#####","    #","   # ","  #  "," #   "," #   "," #   "}},
        {'8', new[]{" ### ","#   #","#   #"," ### ","#   #","#   #"," ### "}}, {'9', new[]{" ### ","#   #","#   #"," ####","    #","   # "," ##  "}},
        {'.', new[]{"     ","     ","     ","     ","     ","     ","  #  "}}, {'%', new[]{"##  #","## # ","   # ","  #  "," #   "," # ##","#  ##"}},
    };

    /// <summary>k01: kazanç konumu (0 aydınlık/güneş … 1 zifiri/ay), deger: gösterilen sayı, pil: yüzde. Saniyede ~8 kez yeniden çizilir.</summary>
    public static void Guncelle(float k01, float deger, int pil, bool zorla = false)
    {
        string yazi = deger.ToString("0.00000", System.Globalization.CultureInfo.InvariantCulture) + "|" + pil + "|" + Mathf.RoundToInt(k01 * 100);
        if (!zorla && (yazi == sonYazi || Time.unscaledTime - sonCiz < 0.12f) && doku) return;
        sonYazi = yazi; sonCiz = Time.unscaledTime;
        if (!doku) { doku = new Texture2D(W, H, TextureFormat.R8, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "GeceArayuz" }; px = new byte[W * H]; }
        System.Array.Clear(px, 0, px.Length);
        // güneş (üst): halka + 8 ışın
        Daire(X, 5, 2.2f, 255, true); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; Nokta(X + Mathf.RoundToInt(Mathf.Cos(a) * 4.4f), 5 + Mathf.RoundToInt(Mathf.Sin(a) * 4.4f), 200); }
        // ölçek: noktalı dikey çizgi, iki yanda tikler
        for (int y = OLCEK_UST; y <= OLCEK_ALT; y += 2) Nokta(X, y, 150);
        for (int y = OLCEK_UST; y <= OLCEK_ALT; y += 9) { Nokta(X - 2, y, 220); Nokta(X - 3, y, 220); Nokta(X + 2, y + 4, 130); }
        // ay (alt): hilal
        for (int y = -3; y <= 3; y++) for (int x = -3; x <= 3; x++)
            if (x * x + y * y <= 9 && (x - 1.4f) * (x - 1.4f) + (y + 1f) * (y + 1f) > 6.5f) Nokta(X + x, 126 + y, 230);
        // kayan ok + değer
        int oy = Mathf.RoundToInt(Mathf.Lerp(OLCEK_UST, OLCEK_ALT, Mathf.Clamp01(k01)));
        for (int x = X + 1; x <= X + 9; x++) Nokta(x, oy, 255);
        Nokta(X + 2, oy - 1, 255); Nokta(X + 2, oy + 1, 255); Nokta(X + 3, oy - 1, 180); Nokta(X + 3, oy + 1, 180);
        Yaz(deger.ToString("0.00000", System.Globalization.CultureInfo.InvariantCulture), X + 13, oy - 3);
        // pil: çerçeve, eğik dolgu çizgileri, uç; yanında yüzde
        int by = 214, bx = 1, bw = 26, bh = 9;
        for (int x = bx; x < bx + bw; x++) { Nokta(x, by, 230); Nokta(x, by + bh - 1, 230); }
        for (int y = by; y < by + bh; y++) { Nokta(bx, y, 230); Nokta(bx + bw - 1, y, 230); }
        for (int y = by + 3; y < by + bh - 3; y++) { Nokta(bx + bw, y, 230); }
        int dolu = Mathf.RoundToInt((bw - 4) * Mathf.Clamp01(pil / 100f));
        for (int y = by + 2; y < by + bh - 2; y++) for (int x = bx + 2; x < bx + 2 + dolu; x++) if (((x + y) % 3) != 0) Nokta(x, y, 170);
        Yaz(pil + "%", bx + bw + 6, by + 1);
        doku.SetPixelData(px, 0); doku.Apply(false);
        Shader.SetGlobalTexture("_GeceArayuz", doku);
        Shader.SetGlobalVector("_GeceArayuzBoyut", new Vector4(W, H, 0.112f, 0.385f));   // doku boyutu, sol kenar (ekran payı), üst kenar (ekran payı)
    }

    static void Nokta(int x, int y, byte v) { if (x < 0 || y < 0 || x >= W || y >= H) return; int i = (H - 1 - y) * W + x; if (px[i] < v) px[i] = v; }
    static void Daire(int cx, int cy, float r, byte v, bool halka)
    {
        int R = Mathf.CeilToInt(r) + 1;
        for (int y = -R; y <= R; y++) for (int x = -R; x <= R; x++) { float d = Mathf.Sqrt(x * x + y * y); if (halka ? Mathf.Abs(d - r) < 0.7f : d <= r) Nokta(cx + x, cy + y, v); }
    }
    static void Yaz(string s, int x0, int y0)
    {
        for (int ci = 0; ci < s.Length; ci++)
        {
            if (!G.TryGetValue(s[ci], out var gl)) continue;
            for (int r = 0; r < 7; r++) for (int c = 0; c < 5; c++) if (gl[r][c] == '#') Nokta(x0 + ci * 6 + c, y0 + r, 235);
        }
    }
}
