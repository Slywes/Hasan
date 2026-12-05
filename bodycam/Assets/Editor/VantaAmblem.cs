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

    static Texture2D Tx(string ad, bool normal = false, bool dogrusal = false, bool alfa = false)
    {
        string y = MDIR + ad; var imp = AssetImporter.GetAtPath(y) as TextureImporter; if (imp == null) { Debug.LogError("HATA amblem dokusu yok " + y); return null; }
        bool d = false;
        if (normal && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; d = true; }
        if (dogrusal && imp.sRGBTexture) { imp.sRGBTexture = false; d = true; }
        if (alfa && !imp.alphaIsTransparency) { imp.alphaIsTransparency = true; d = true; }
        if (imp.wrapMode != TextureWrapMode.Clamp || imp.anisoLevel < 8) { imp.wrapMode = TextureWrapMode.Clamp; imp.anisoLevel = 8; d = true; }
        if (d) imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(y);
    }
    static Material Lit(string ad)
    {
        string yol = MDIR + ad + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (!m) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, yol); }
        return m;
    }
    static void MaskAc(Material m, Texture2D mask)
    {
        m.SetTexture("_MaskMap", mask);
        m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 1); m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", 1); m.SetFloat("_AORemapMin", 0); m.SetFloat("_AORemapMax", 1);
    }

    /// <summary>Metal tabela: fırçalanmış pirinç kabartma çizgiler, lacivert emaye zemin (cephe, lobi duvarı).</summary>
    public static Material Tabela()
    {
        var m = Lit("M_Amblem_Tabela");
        m.SetTexture("_BaseColorMap", Tx("tabela_renk.png", alfa: true)); m.SetColor("_BaseColor", Color.white);
        MaskAc(m, Tx("tabela_mask.png", dogrusal: true));
        m.SetTexture("_NormalMap", Tx("tabela_normal.png", normal: true)); m.SetFloat("_NormalScale", 1.2f);
        m.SetFloat("_AlphaCutoffEnable", 1f); m.SetFloat("_AlphaCutoff", 0.5f);
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
    }
    /// <summary>Zemin kakma: cilalı pirinç şerit + koyu terrazzo, zemine gömülü.</summary>
    public static Material ZeminKakma()
    {
        var m = Lit("M_Amblem_Zemin");
        m.SetTexture("_BaseColorMap", Tx("zemin_renk.png", alfa: true)); m.SetColor("_BaseColor", Color.white);
        MaskAc(m, Tx("zemin_mask.png", dogrusal: true));
        m.SetTexture("_NormalMap", Tx("zemin_normal.png", normal: true)); m.SetFloat("_NormalScale", 1f);
        m.SetFloat("_AlphaCutoffEnable", 1f); m.SetFloat("_AlphaCutoff", 0.5f);
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
    }
    /// <summary>Ekran içeriği: piksel ızgaralı, taramalı ışıyan görüntü (video duvarı paneli).</summary>
    public static Material Ekran(float nit = 260f)
    {
        var m = Lit("M_Amblem_Ekran"); var e = Tx("ekran_isima.png");
        m.SetTexture("_BaseColorMap", null); m.SetColor("_BaseColor", new Color(0.01f, 0.01f, 0.012f));
        m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", 0.9f);
        m.SetTexture("_EmissiveColorMap", e); m.SetFloat("_UseEmissiveIntensity", 1f); m.SetColor("_EmissiveColorLDR", Color.white);
        m.SetFloat("_EmissiveIntensity", nit); m.SetColor("_EmissiveColor", Color.white * nit);
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
    }
    /// <summary>Araç vinil folyosu: decal (gövde eğrisine oturur, boya laciverti arkadan görünür).</summary>
    public static Material Vinil()
    {
        string yol = MDIR + "M_Amblem_Vinil.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (!m) { m = new Material(Shader.Find("HDRP/Decal")); AssetDatabase.CreateAsset(m, yol); }
        m.SetTexture("_BaseColorMap", Tx("vinil_renk.png", alfa: true)); m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_AffectAlbedo", 1f); m.SetFloat("_AffectNormal", 0f); m.SetFloat("_AffectSmoothness", 1f); m.SetFloat("_AffectMetal", 0f); m.SetFloat("_AffectAO", 0f);
        m.SetFloat("_SmoothnessRemapMax", 0.55f); m.SetFloat("_DecalBlend", 1f);
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
    }
    /// <summary>Vinil folyo levhası (decal yerine): gümüş yansıtıcı çizgiler, arası şeffaf (kesme).</summary>
    public static Material VinilLevha()
    {
        var m = Lit("M_Amblem_VinilLevha");
        m.SetTexture("_BaseColorMap", Tx("vinil_renk.png", alfa: true)); m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_AlphaCutoffEnable", 1f); m.SetFloat("_AlphaCutoff", 0.4f); m.SetFloat("_Metallic", 0.6f); m.SetFloat("_Smoothness", 0.55f);
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
    }
    /// <summary>Decal projektörü: yüzeye 'normal' yönünden yansıtır, eğrilere oturur.</summary>
    public static DecalProjector Folyo(string ad, Vector3 yuzey, Vector3 normal, float cap, Transform ebeveyn, Material m)
    {
        var g = new GameObject(ad); g.transform.SetParent(ebeveyn, true);
        g.transform.SetPositionAndRotation(yuzey + normal * 0.12f, Quaternion.LookRotation(-normal, Vector3.up));
        var d = g.AddComponent<DecalProjector>(); d.material = m; d.size = new Vector3(cap, cap, 0.3f); d.pivot = new Vector3(0, 0, 0.15f);
        d.fadeFactor = 1f; d.drawDistance = 60f;
        return d;
    }
    /// <summary>Duvardan öne çıkık metal tabela + arkasında duvara vuran LED hale ışığı.</summary>
    public static GameObject HaleliTabela(string ad, Vector3 duvarYuzu, Vector3 normal, float cap, Transform ebeveyn, float lumen = 350f, float aralik = 0.06f)
    {
        var levha = Pul(ad, duvarYuzu + normal * aralik, normal, cap, ebeveyn, Tabela());
        levha.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
        // levha kalınlığı: arkaya ince disk (kenardan bakınca kâğıt gibi durmasın)
        var kenar = GameObject.CreatePrimitive(PrimitiveType.Cylinder); kenar.name = ad + "_Govde"; Object.DestroyImmediate(kenar.GetComponent<Collider>());
        kenar.transform.SetParent(ebeveyn, true);
        kenar.transform.SetPositionAndRotation(duvarYuzu + normal * (aralik - 0.012f), Quaternion.FromToRotation(Vector3.up, normal));
        kenar.transform.localScale = new Vector3(cap * 0.995f, 0.011f, cap * 0.995f);
        var km = new Material(Shader.Find("HDRP/Lit")); km.SetColor("_BaseColor", new Color(0.55f, 0.43f, 0.24f)); km.SetFloat("_Metallic", 1f); km.SetFloat("_Smoothness", 0.6f);
        string ky = MDIR + "M_Amblem_Kenar.mat"; var eskiK = AssetDatabase.LoadAssetAtPath<Material>(ky); if (eskiK) km = eskiK; else AssetDatabase.CreateAsset(km, ky);
        kenar.GetComponent<MeshRenderer>().sharedMaterial = km;
        var lg = new GameObject(ad + "_Hale"); lg.transform.SetParent(ebeveyn, true); lg.transform.position = duvarYuzu + normal * (aralik * 0.45f);
        var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.range = cap * 1.1f; l.shadows = LightShadows.None;
        lg.AddComponent<HDAdditionalLightData>(); l.lightUnit = LightUnit.Lumen; l.intensity = lumen; l.useColorTemperature = true; l.colorTemperature = 3600; l.color = Color.white;
        return levha;
    }

    /// <summary>Cephe harfleri "VANTA": fırçalanmış paslanmaz çelik, duvardan öne çıkık, arkasında LED hale ışıkları.</summary>
    public static GameObject CepheYazisi(string ad, Vector3 duvarYuzu, Vector3 normal, float harfBoyu, Transform ebeveyn, float aralik = 0.07f, float lumen = 260f)
    {
        var m = Lit("M_Harf_Celik");
        m.SetTexture("_BaseColorMap", Tx("harf_renk.png", alfa: true)); m.SetColor("_BaseColor", Color.white);
        MaskAc(m, Tx("harf_mask.png", dogrusal: true));
        m.SetTexture("_NormalMap", Tx("harf_normal.png", normal: true)); m.SetFloat("_NormalScale", 1f);
        m.SetFloat("_AlphaCutoffEnable", 1f); m.SetFloat("_AlphaCutoff", 0.5f);
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m);
        float en = harfBoyu * 4096f / 640f / 0.875f, boy = harfBoyu / 0.875f;   // dokuda harf yüksekliği ≈ %87,5
        var g = GameObject.CreatePrimitive(PrimitiveType.Quad); g.name = ad; Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(ebeveyn, true);
        g.transform.SetPositionAndRotation(duvarYuzu + normal * aralik, Quaternion.LookRotation(-normal, Vector3.up));
        g.transform.localScale = new Vector3(en, boy, 1);
        var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.On;
        Vector3 yan = Vector3.Cross(Vector3.up, normal).normalized;
        for (int i = 0; i < 5; i++)   // her harfin arkasında bir LED
        {
            var lg = new GameObject($"{ad}_Hale{i}"); lg.transform.SetParent(ebeveyn, true);
            lg.transform.position = duvarYuzu + normal * (aralik * 0.4f) + yan * ((i - 2) * en * 0.205f);
            var l = lg.AddComponent<Light>(); lg.AddComponent<HDAdditionalLightData>(); l.type = LightType.Point;
            l.lightUnit = LightUnit.Lumen; l.intensity = lumen; l.useColorTemperature = true; l.colorTemperature = 4200; l.color = Color.white;
            l.range = harfBoyu * 1.2f; l.shadows = LightShadows.None;
        }
        return g;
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
    public static int KolArmasi(GameObject karakter, float cap = 0.095f)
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
