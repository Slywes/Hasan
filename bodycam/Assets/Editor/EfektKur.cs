using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering.HighDefinition;

// Efekt malzemeleri ve yordamsal dokular (toz bulutu, kan izi) + sahnedeki BodycamEfekt nesnesi.
public static class EfektKur
{
    const string D = "Assets/Bodycam/Efekt";

    static float Fbm(float x, float y) { float s = 0, a = 0.5f, f = 1; for (int i = 0; i < 5; i++) { s += a * Mathf.PerlinNoise(x * f + 17.3f * i, y * f - 9.1f * i); a *= 0.5f; f *= 2.1f; } return s; }

    static Texture2D Doku(string ad, System.Func<float, float, float> alfa, int boy = 256)
    {
        string yol = $"{D}/{ad}.png";
        if (!File.Exists(yol))
        {
            var t = new Texture2D(boy, boy, TextureFormat.RGBA32, false);
            for (int y = 0; y < boy; y++) for (int x = 0; x < boy; x++)
            {
                float u = (x + 0.5f) / boy * 2 - 1, v = (y + 0.5f) / boy * 2 - 1;
                float a = Mathf.Clamp01(alfa(u, v));
                float ton = 0.85f + 0.15f * Fbm(u * 3 + 5, v * 3 + 5);
                t.SetPixel(x, y, new Color(ton, ton, ton, a));
            }
            t.Apply(); File.WriteAllBytes(yol, t.EncodeToPNG()); Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(yol);
            var imp = (TextureImporter)AssetImporter.GetAtPath(yol); imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Clamp; imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
    }

    static Material Mat(string ad, Texture2D doku, Color renk, float puruzsuz, bool kesik)
    {
        string yol = $"{D}/{ad}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, yol); }
        if (doku) m.SetTexture("_BaseColorMap", doku);
        m.SetColor("_BaseColor", renk); m.SetFloat("_Metallic", 0); m.SetFloat("_Smoothness", puruzsuz);
        if (kesik) { m.SetFloat("_AlphaCutoffEnable", 1); m.SetFloat("_AlphaCutoff", 0.4f); m.SetFloat("_DoubleSidedEnable", 1); }
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
    }

    public static BodycamEfekt Kur()
    {
        Directory.CreateDirectory(D);
        var bulut = Doku("bulut", (u, v) => { float r = Mathf.Sqrt(u * u + v * v); return (1 - r * 1.1f) * 1.4f * (0.35f + 0.9f * Fbm(u * 2.5f + 3, v * 2.5f + 1)) ; });
        var rs = new System.Random(4); var damlalar = new Vector3[22];
        for (int i = 0; i < damlalar.Length; i++) { float a = (float)rs.NextDouble() * 6.283f, d = 0.35f + (float)rs.NextDouble() * 0.6f; damlalar[i] = new Vector3(Mathf.Cos(a) * d, Mathf.Sin(a) * d, 0.02f + (float)rs.NextDouble() * 0.07f); }
        var iz = Doku("kan_iz", (u, v) =>
        {
            float r = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u);
            float govde = 0.42f + 0.12f * Mathf.Sin(a * 5 + 1) + 0.08f * Mathf.Sin(a * 11) + 0.15f * (Fbm(u * 3, v * 3) - 0.5f);
            float k = (govde - r) * 12f;
            foreach (var d in damlalar) k = Mathf.Max(k, (d.z - Vector2.Distance(new Vector2(u, v), d)) * 40f);
            return k;
        }, 512);
        var go = new GameObject("BodycamEfekt"); var e = go.AddComponent<BodycamEfekt>();
        e.toz = Mat("M_Toz", bulut, new Color(0.62f, 0.58f, 0.53f), 0.05f, true);
        e.duman = Mat("M_Duman", bulut, new Color(0.55f, 0.55f, 0.57f), 0.05f, true);
        e.kanSis = Mat("M_KanSis", bulut, new Color(0.30f, 0.02f, 0.02f), 0.3f, true);
        e.kanIz = Mat("M_KanIz", iz, new Color(0.20f, 0.012f, 0.01f), 0.72f, true);
        e.parca = Mat("M_Parca", null, new Color(0.46f, 0.44f, 0.41f), 0.1f, false);
        e.kanDamla = Mat("M_KanDamla", null, new Color(0.25f, 0.01f, 0.01f), 0.75f, false);
        e.delik = AssetDatabase.LoadAssetAtPath<Material>("Assets/Bodycam/Malzemeler/M_MermiIzi.mat");
        e.toprak = Mat("M_TozToprak", bulut, new Color(0.36f, 0.29f, 0.21f), 0.05f, true);
        e.kiymik = Mat("M_Kiymik", null, new Color(0.55f, 0.40f, 0.24f), 0.15f, false);
        {   // kıvılcım: kendinden ışıyan (pozlamaya duyarlı, gündüz soluk, karanlıkta parlak)
            string ky = $"{D}/M_Kivilcim.mat"; var km = AssetDatabase.LoadAssetAtPath<Material>(ky);
            if (!km) { km = new Material(Shader.Find("HDRP/Unlit")); AssetDatabase.CreateAsset(km, ky); }
            km.SetColor("_UnlitColor", new Color(1f, 0.7f, 0.35f)); km.SetColor("_EmissiveColor", new Color(1f, 0.55f, 0.2f) * 2200f); km.SetFloat("_UseEmissiveIntensity", 0f);
            HDMaterial.ValidateMaterial(km); EditorUtility.SetDirty(km); e.kivilcim = km;
        }
        BodycamEfekt.Ornek = e;
        return e;
    }
}
