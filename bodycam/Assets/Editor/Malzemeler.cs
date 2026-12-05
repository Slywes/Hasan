using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering.HighDefinition;

// Assets/Bodycam/Dokular/<ad>/ altındaki CC0 dokulardan HDRP/Lit malzemeleri üretir.
// Büyük yüzeyler için üç yönlü (triplanar) dünya izdüşümü: UV gerekmez, ölçek metre cinsinden sabit.
public static class Malzemeler
{
    const string DOKU = "Assets/Bodycam/Dokular";
    const string MAT = "Assets/Bodycam/Malzemeler";

    public static void DokuAyarla()
    {
        foreach (var yol in Directory.GetFiles(DOKU, "*.*", SearchOption.AllDirectories))
        {
            if (!(yol.EndsWith(".jpg") || yol.EndsWith(".png"))) continue;
            var imp = AssetImporter.GetAtPath(yol.Replace("\\", "/")) as TextureImporter;
            if (imp == null) continue;
            bool degisti = false;
            if (yol.Contains("_normal") && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; degisti = true; }
            bool srgb = yol.Contains("_renk");
            if (imp.sRGBTexture != srgb) { imp.sRGBTexture = srgb; degisti = true; }
            if (imp.maxTextureSize != 2048) { imp.maxTextureSize = 2048; degisti = true; }
            if (degisti) imp.SaveAndReimport();
        }
    }

    /// <summary>ad: doku klasörü; olcek: metrede kaç doku tekrarı (dünya izdüşümünde); ucYonlu: triplanar mı UV0 mı.</summary>
    public static Material Al(string ad, float olcek = 0.4f, bool ucYonlu = true, Color? ton = null, float normalGuc = 1f)
    {
        Directory.CreateDirectory(MAT);
        string yol = $"{MAT}/{ad}{(ucYonlu ? "" : "_uv")}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, yol); }
        T Yukle<T>(string ek) where T : Object => AssetDatabase.LoadAssetAtPath<T>($"{DOKU}/{ad}/{ad}_{ek}");
        var renk = Yukle<Texture2D>("renk.jpg"); var nor = Yukle<Texture2D>("normal.jpg"); var mask = Yukle<Texture2D>("maske.png");
        if (renk) m.SetTexture("_BaseColorMap", renk);
        m.SetColor("_BaseColor", ton ?? Color.white);
        if (nor) { m.SetTexture("_NormalMap", nor); m.SetFloat("_NormalScale", normalGuc); }
        if (mask)
        {
            m.SetTexture("_MaskMap", mask);
            m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 1);
            m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", 1);
            m.SetFloat("_AORemapMin", 0); m.SetFloat("_AORemapMax", 1);
        }
        m.SetFloat("_UVBase", ucYonlu ? 5f : 0f);          // 5 = triplanar
        m.SetFloat("_TexWorldScale", olcek);
        m.SetFloat("_InvTilingScale", 1f / Mathf.Max(olcek, 1e-4f));
        HDMaterial.ValidateMaterial(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Eşya malzemesi: UV0 (eşyalarda 1 UV birimi = 1 m), metrede 'dosemeMetre' tekrar.</summary>
    public static Material Esya(string ad, string doku, float dosemeMetre, Color ton, float metalMax = 1f, float puruzEk = 0f)
    {
        Directory.CreateDirectory(MAT);
        string yol = $"{MAT}/{ad}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, yol); }
        m.SetColor("_BaseColor", ton);
        if (doku != null)
        {
            var renk = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DOKU}/{doku}/{doku}_renk.jpg");
            var nor = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DOKU}/{doku}/{doku}_normal.jpg");
            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DOKU}/{doku}/{doku}_maske.png");
            if (renk) m.SetTexture("_BaseColorMap", renk);
            if (nor) { m.SetTexture("_NormalMap", nor); m.SetFloat("_NormalScale", 1f); }
            if (mask) { m.SetTexture("_MaskMap", mask); m.SetFloat("_MetallicRemapMax", metalMax); m.SetFloat("_SmoothnessRemapMax", Mathf.Clamp01(1f - puruzEk)); }
            m.SetTextureScale("_BaseColorMap", Vector2.one * (1f / dosemeMetre));
        }
        else { m.SetFloat("_Metallic", metalMax); m.SetFloat("_Smoothness", Mathf.Clamp01(1f - puruzEk)); }
        m.SetFloat("_UVBase", 0f);
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m);
        return m;
    }

    public static Material Isiyan(string ad, Color renk, float nit)
    {
        string yol = $"{MAT}/{ad}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, yol); }
        m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.8f);
        m.SetColor("_EmissiveColorLDR", renk); m.SetFloat("_EmissiveIntensity", nit); m.SetFloat("_UseEmissiveIntensity", 1f);
        m.SetColor("_EmissiveColor", renk.linear * nit);
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
    }

    // Pencere camı: kırık/çıkarılmış cam. Saydam geçiş yazılımsal GPU'da bozuk piksel ürettiği için
    // alfa kırpmalı tamamen görünmez malzeme (çerçeve ve parmaklık kalır, sokak ışığı içeri girer).
    public static Material Cam()
    {
        string yol = $"{MAT}/M_Cam.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, yol); }
        m.SetFloat("_SurfaceType", 0f); m.SetFloat("_AlphaCutoffEnable", 1f); m.SetFloat("_AlphaCutoff", 0.5f);
        m.SetColor("_BaseColor", new Color(0.5f, 0.55f, 0.55f, 0f));
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
    }

    [MenuItem("Bodycam/Malzemeleri Üret")]
    public static void Hepsi()
    {
        DokuAyarla();
        foreach (var d in Directory.GetDirectories(DOKU)) Al(Path.GetFileName(d));
        AssetDatabase.SaveAssets();
        Debug.Log("TAMAM malzemeler");
    }
}
