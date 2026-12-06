using System.Collections.Generic;
using UnityEngine;

// Vücut kamerası ekran damgası (OSD): 5x7 piksel yazı tipiyle tarih-saat, birim kimliği ve kayıt işareti.
// Gerçek kameralardaki gibi görüntüye sıkıştırmadan ÖNCE yakılır (BodycamSikistirma gölgelendiricisi bindirir),
// bu yüzden yazı da hafif bloklanır. Doku saniyede bir yenilenir; genel gölgelendirici değişkeni olarak verilir.
[ExecuteAlways]
public class BodycamArayuz : MonoBehaviour
{
    public string birim = "BIRIM 7  CEVIK 2  K-1147";
    public int yil = 2026, ay = 12, gun = 1, saat = 2, dakika = 14, saniye = 33;
    [Range(1, 6)] public int olcek = 3;
    public float kenarPx = 34;
    public float gecenSure;
    Texture2D doku; int sonSaniye = -1;

    static readonly Dictionary<char, string[]> G = new Dictionary<char, string[]>
    {
        {'0', new[]{" ### ","#   #","#  ##","# # #","##  #","#   #"," ### "}}, {'1', new[]{"  #  "," ##  ","  #  ","  #  ","  #  ","  #  "," ### "}},
        {'2', new[]{" ### ","#   #","    #","   # ","  #  "," #   ","#####"}}, {'3', new[]{"#####","   # ","  #  ","   # ","    #","#   #"," ### "}},
        {'4', new[]{"   # ","  ## "," # # ","#  # ","#####","   # ","   # "}}, {'5', new[]{"#####","#    ","#### ","    #","    #","#   #"," ### "}},
        {'6', new[]{"  ## "," #   ","#    ","#### ","#   #","#   #"," ### "}}, {'7', new[]{"#####","    #","   # ","  #  "," #   "," #   "," #   "}},
        {'8', new[]{" ### ","#   #","#   #"," ### ","#   #","#   #"," ### "}}, {'9', new[]{" ### ","#   #","#   #"," ####","    #","   # "," ##  "}},
        {'A', new[]{" ### ","#   #","#   #","#####","#   #","#   #","#   #"}}, {'B', new[]{"#### ","#   #","#   #","#### ","#   #","#   #","#### "}},
        {'C', new[]{" ### ","#   #","#    ","#    ","#    ","#   #"," ### "}}, {'D', new[]{"#### ","#   #","#   #","#   #","#   #","#   #","#### "}},
        {'E', new[]{"#####","#    ","#    ","#### ","#    ","#    ","#####"}}, {'G', new[]{" ### ","#   #","#    ","# ###","#   #","#   #"," ####"}},
        {'H', new[]{"#   #","#   #","#   #","#####","#   #","#   #","#   #"}}, {'I', new[]{" ### ","  #  ","  #  ","  #  ","  #  ","  #  "," ### "}},
        {'K', new[]{"#   #","#  # ","# #  ","##   ","# #  ","#  # ","#   #"}}, {'L', new[]{"#    ","#    ","#    ","#    ","#    ","#    ","#####"}},
        {'M', new[]{"#   #","## ##","# # #","# # #","#   #","#   #","#   #"}}, {'N', new[]{"#   #","##  #","# # #","#  ##","#   #","#   #","#   #"}},
        {'O', new[]{" ### ","#   #","#   #","#   #","#   #","#   #"," ### "}}, {'P', new[]{"#### ","#   #","#   #","#### ","#    ","#    ","#    "}},
        {'R', new[]{"#### ","#   #","#   #","#### ","# #  ","#  # ","#   #"}}, {'S', new[]{" ####","#    ","#    "," ### ","    #","    #","#### "}},
        {'T', new[]{"#####","  #  ","  #  ","  #  ","  #  ","  #  ","  #  "}}, {'U', new[]{"#   #","#   #","#   #","#   #","#   #","#   #"," ### "}},
        {'V', new[]{"#   #","#   #","#   #","#   #","#   #"," # # ","  #  "}}, {'Y', new[]{"#   #","#   #"," # # ","  #  ","  #  ","  #  ","  #  "}},
        {':', new[]{"     ","  #  ","  #  ","     ","  #  ","  #  ","     "}}, {'-', new[]{"     ","     ","     ","#####","     ","     ","     "}},
        {'+', new[]{"     ","  #  ","  #  ","#####","  #  ","  #  ","     "}}, {'.', new[]{"     ","     ","     ","     ","     "," ##  "," ##  "}},
        {'*', new[]{"     "," ### ","#####","#####","#####"," ### ","     "}}, {'/', new[]{"    #","   # ","   # ","  #  "," #   "," #   ","#    "}},
    };

    void OnEnable() { sonSaniye = -1; Guncelle(); }
    void OnDisable() { Shader.SetGlobalVector("_BodycamDamgaBoyut", Vector4.zero); }

    void Update()
    {
        if (Application.isPlaying) gecenSure += Time.deltaTime;
        Guncelle();
    }

    public void Ilerlet(float dt) { gecenSure += dt; Guncelle(); }
    public void Yenile() { sonSaniye = -1; gecenSure = 0; Guncelle(); }

    void Guncelle()
    {
        int s = Mathf.FloorToInt(gecenSure);
        int anahtar = s * 2 + ((gecenSure % 1.2f) < 0.8f ? 1 : 0);
        if (anahtar == sonSaniye && doku != null) return;
        sonSaniye = anahtar;
        var an = new System.DateTime(yil, ay, gun, saat, dakika, saniye).AddSeconds(s);
        bool yanip = (gecenSure % 1.2f) < 0.8f;
        string[] satir = { an.ToString("yyyy-MM-dd") + " T" + an.ToString("HH:mm:ss") + " +0300", birim, (yanip ? "* " : "  ") + "KAYIT" };
        Ciz(satir);
    }

    void Ciz(string[] satirlar)
    {
        int enUzun = 0; foreach (var s in satirlar) enUzun = Mathf.Max(enUzun, s.Length);
        int w = enUzun * 6 + 2, h = satirlar.Length * 10 + 1;
        if (doku == null || doku.width != w || doku.height != h)
        {
            if (doku != null) DestroyImmediate(doku);
            doku = new Texture2D(w, h, TextureFormat.R8, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "BodycamDamga" };
        }
        var px = new byte[w * h];
        for (int li = 0; li < satirlar.Length; li++)
        {
            string s = satirlar[li];
            int x0 = (enUzun - s.Length) * 6;            // sağa yasla
            int y0 = h - 1 - li * 10 - 1;                  // üstten aşağı
            for (int ci = 0; ci < s.Length; ci++)
            {
                if (!G.TryGetValue(char.ToUpperInvariant(s[ci]), out var gl)) continue;
                for (int r = 0; r < 7; r++) for (int c = 0; c < 5; c++)
                    if (gl[r][c] == '#') px[(y0 - r) * w + x0 + ci * 6 + c + 1] = 255;
            }
        }
        doku.SetPixelData(px, 0); doku.Apply(false);
        Shader.SetGlobalTexture("_BodycamDamga", doku);
        Shader.SetGlobalVector("_BodycamDamgaBoyut", new Vector4(w, h, kenarPx, olcek));
    }
}
