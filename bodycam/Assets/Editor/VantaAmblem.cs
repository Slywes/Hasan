using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// <summary>VANTA resmi amblemi: şeffaf zeminli doku → HDRP malzemesi (alfa kesmeli), duvar/zemin/araç pulu ve kol arması.</summary>
public static class VantaAmblem
{
    public const string DOKU = "Assets/Vanta/Logo/VANTA_Amblem_seffaf.png";
    const string MDIR = "Assets/Vanta/Logo/";

    public static Texture2D Doku()
    {
        var imp = AssetImporter.GetAtPath(DOKU) as TextureImporter;
        if (imp == null) { Debug.LogError("HATA amblem dokusu yok " + DOKU); return null; }
        if (!imp.alphaIsTransparency || imp.mipmapEnabled == false || imp.maxTextureSize < 2048 || imp.wrapMode != TextureWrapMode.Clamp)
        { imp.alphaIsTransparency = true; imp.mipmapEnabled = true; imp.maxTextureSize = 2048; imp.wrapMode = TextureWrapMode.Clamp; imp.anisoLevel = 8; imp.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(DOKU);
    }

    /// <summary>Kol arması: işleme (nakış) dokusu + kabarık iplik normal haritası (Araclar/vanta_arma_isleme.py üretir).</summary>
    public static Texture2D Isleme(out Texture2D normal)
    {
        string rk = MDIR + "arma_renk.png", nm = MDIR + "arma_normal.png";
        if (AssetImporter.GetAtPath(rk) is TextureImporter a && !a.alphaIsTransparency) { a.alphaIsTransparency = true; a.wrapMode = TextureWrapMode.Clamp; a.anisoLevel = 8; a.SaveAndReimport(); }
        if (AssetImporter.GetAtPath(nm) is TextureImporter b && b.textureType != TextureImporterType.NormalMap) { b.textureType = TextureImporterType.NormalMap; b.wrapMode = TextureWrapMode.Clamp; b.SaveAndReimport(); }
        normal = AssetDatabase.LoadAssetAtPath<Texture2D>(nm);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(rk);
    }

    /// <summary>isima &gt; 0: arkadan aydınlatmalı (nit). kumas: mat dokuma arma (kol).</summary>
    public static Material Malzeme(float isima = 0f, bool kumas = false)
    {
        string ad = kumas ? "M_Amblem_Kumas" : isima > 0 ? "M_Amblem_Isikli" : "M_Amblem";
        string yol = MDIR + ad + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (!m) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, yol); }
        Texture2D nrm = null; var t = kumas ? Isleme(out nrm) : Doku();
        m.SetTexture("_BaseColorMap", t); m.SetColor("_BaseColor", Color.white);
        if (kumas) { m.SetTexture("_NormalMap", nrm); m.SetFloat("_NormalScale", 1.6f); m.SetFloat("_NormalMapSpace", 0); }
        m.SetFloat("_AlphaCutoffEnable", 1f); m.SetFloat("_AlphaCutoff", 0.5f);
        m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", kumas ? 0.38f : 0.45f);
        m.SetFloat("_DoubleSidedEnable", 0f);
        if (isima > 0)
        {
            m.SetTexture("_EmissiveColorMap", t); m.SetFloat("_UseEmissiveIntensity", 1f);
            m.SetColor("_EmissiveColorLDR", Color.white); m.SetFloat("_EmissiveIntensity", isima);
            m.SetColor("_EmissiveColor", Color.white * isima);
        }
        else { m.SetTexture("_EmissiveColorMap", null); m.SetColor("_EmissiveColor", Color.black); }
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
    }

    /// <summary>Yüzü 'normal' yönüne bakan, çapı 'cap' metre amblem pulu (çarpıştırıcısız).</summary>
    public static GameObject Pul(string ad, Vector3 merkez, Vector3 normal, float cap, Transform ebeveyn, Material m, Vector3? yukari = null)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Quad); g.name = ad;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(ebeveyn, true);
        Vector3 up = yukari ?? (Mathf.Abs(Vector3.Dot(normal.normalized, Vector3.up)) > 0.9f ? Vector3.forward : Vector3.up);
        g.transform.SetPositionAndRotation(merkez, Quaternion.LookRotation(-normal, up));   // Quad'ın görünen yüzü -Z
        g.transform.localScale = Vector3.one * cap;
        if (ebeveyn) g.transform.localScale = new Vector3(cap / ebeveyn.lossyScale.x, cap / ebeveyn.lossyScale.y, cap / ebeveyn.lossyScale.z);
        var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
        return g;
    }

    /// <summary>Humanoid karakterin iki üst koluna (omuz altı, dış yüz) arma diker. Yüzeyi pişirilmiş ağdan bulur.</summary>
    public static int KolArmasi(GameObject karakter, float cap = 0.085f)
    {
        var an = karakter.GetComponent<Animator>(); if (!an || !an.isHuman) { Debug.LogWarning("Kol arması: humanoid değil " + karakter.name); return 0; }
        var kalca = an.GetBoneTransform(HumanBodyBones.Hips);
        var smrs = karakter.GetComponentsInChildren<SkinnedMeshRenderer>();
        var noktalar = new System.Collections.Generic.List<Vector3>();
        foreach (var s in smrs)
        {
            var mesh = new Mesh(); s.BakeMesh(mesh, true);
            var mx = s.transform.localToWorldMatrix; foreach (var v in mesh.vertices) noktalar.Add(mx.MultiplyPoint3x4(v));
            Object.DestroyImmediate(mesh);
        }
        var m = Malzeme(0f, true); int n = 0;
        foreach (var (ust, alt, ad) in new[] { (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, "Arma_Sol"), (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, "Arma_Sag") })
        {
            var u = an.GetBoneTransform(ust); var a = an.GetBoneTransform(alt); if (!u || !a) continue;
            var eski = u.Find(ad); if (eski) Object.DestroyImmediate(eski.gameObject);
            Vector3 eksen = (a.position - u.position); float boy = eksen.magnitude; eksen /= boy;
            Vector3 c = u.position + eksen * boy * 0.30f;
            // dış yön: gövde merkezinden yatay olarak uzaklaşan, kol eksenine dik
            Vector3 dis = c - (kalca ? kalca.position : karakter.transform.position); dis.y = 0; dis = Vector3.ProjectOnPlane(dis, eksen).normalized;
            // yüzey: kol eksenine yakın dilimdeki köşelerden dış yöne en çok çıkanı
            float best = 0f; bool bulundu = false;
            foreach (var p in noktalar)
            {
                Vector3 d = p - c; float boyuna = Vector3.Dot(d, eksen); if (Mathf.Abs(boyuna) > 0.025f) continue;
                Vector3 yan = d - eksen * boyuna; float r = yan.magnitude; if (r > 0.16f || r < 1e-4f) continue;
                if (Vector3.Dot(yan / r, dis) < 0.92f) continue;
                float cik = Vector3.Dot(d, dis); if (cik > best) { best = cik; bulundu = true; }
            }
            if (!bulundu) best = 0.07f;
            var g = Pul(ad, c + dis * (best + 0.004f), dis, cap, u, m, -eksen);   // armanın üstü omuza doğru
            n++;
        }
        return n;
    }
}
