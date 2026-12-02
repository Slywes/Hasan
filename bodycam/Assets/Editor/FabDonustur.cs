using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Fab paketlerinden gelen Built-in (Standard) ve URP (Lit) malzemelerini HDRP/Lit'e çevirir.
// Doku ve değerler malzemenin kayıtlı özelliklerinden (shader eksik olsa da) okunur:
// renk → _BaseColorMap, normal → _NormalMap, metalik/parlaklık haritası → _MaskMap (R metalik, A pürüzsüzlük; AO nötr), ışıma, kesme, saydamlık.
public static class FabDonustur
{
    public static readonly string[] KLASORLER = {
        "Assets/Subway Full Package", "Assets/NY_Subway", "Assets/Construction_Package", "Assets/vicevoxel", "Assets/OlegWER",
        "Assets/Sat Productions", "Assets/EnvForge", "Assets/Hollywood_Package", "Assets/Knife_FPS_Animations", "Assets/3D Models",
        "Assets/ORPH_Tools", "Assets/WallClock", "Assets/Abandoned World", "Assets/Electrical Substation" };

    public static string[] Mevcut() => KLASORLER.Where(AssetDatabase.IsValidFolder).ToArray();

    public static void Hepsi()
    {
        AssetDatabase.Refresh();
        var kl = Mevcut(); if (kl.Length == 0) { Debug.LogError("HATA Fab klasörü yok"); return; }
        // rapor: hangi paket hangi shader'ı kullanıyor, HDRP'de çalışıyor mu
        var say = new Dictionary<string, int>();
        foreach (var guid in AssetDatabase.FindAssets("t:Material", kl))
        {
            var yol = AssetDatabase.GUIDToAssetPath(guid); var mm = AssetDatabase.LoadAssetAtPath<Material>(yol); if (!mm) continue;
            string anahtar = $"{yol.Split('/')[1]} | {(mm.shader ? mm.shader.name : "yok")} | destek={(mm.shader && mm.shader.isSupported)}";
            say[anahtar] = say.TryGetValue(anahtar, out var v) ? v + 1 : 1;
        }
        foreach (var kv in say.OrderBy(k => k.Key)) Debug.Log($"SHADER {kv.Key} x{kv.Value}");
        int n = 0, atla = 0;
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Material", kl))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (!m) continue;
                if (Cevir(m)) n++; else atla++;
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.SaveAssets();
        Debug.Log($"TAMAM fab malzeme çevrildi={n} atlandı={atla} klasör={string.Join(",", kl)}");
    }

    static readonly HashSet<string> normalYapildi = new HashSet<string>();
    static void NormalYap(Texture t)
    {
        var yol = AssetDatabase.GetAssetPath(t); if (string.IsNullOrEmpty(yol) || !normalYapildi.Add(yol)) return;
        if (AssetImporter.GetAtPath(yol) is TextureImporter ti && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
    }
    static void DogrusalYap(Texture t)
    {
        var yol = AssetDatabase.GetAssetPath(t);
        if (AssetImporter.GetAtPath(yol) is TextureImporter ti && ti.sRGBTexture) { ti.sRGBTexture = false; ti.SaveAndReimport(); }
    }

    /// <summary>true: çevrildi; false: zaten HDRP ya da çevrilecek şey yok.</summary>
    public static bool Cevir(Material m)
    {
        // yalnız HDRP'de çalışmayan malzemeler çevrilir: Built-in Standard/Legacy, URP ya da derlenemeyen (pembe) shader.
        // Paketin kendi HDRP shader'ları ve çalışan Shader Graph'ları olduğu gibi kalır (orijinal görünüm bozulmasın).
        if (m.shader && m.shader.isSupported && !m.shader.name.Contains("InternalErrorShader"))
        {
            string sn = m.shader.name;
            bool eski = sn == "Standard" || sn.StartsWith("Standard ") || sn.StartsWith("Legacy Shaders/") || sn.StartsWith("Universal Render Pipeline/") || sn.StartsWith("Mobile/")
                        || sn == "Autodesk Interactive" || sn.StartsWith("Nature/") || sn == "Particles/Standard Surface"
                        || sn.StartsWith("MM_");   // metro vagon paketinin eski HDRP (2018) shader'ları: derleniyor ama pembe çiziliyor
            if (!eski) return false;
        }
        if (m.shader && (m.shader.name.Contains("Skybox") || (m.shader.name.Contains("Particle") && m.shader.name != "Particles/Standard Surface") || m.shader.name.Contains("Sprite") || m.shader.name.Contains("UI/"))) return false;
        var so = new SerializedObject(m);
        var tex = new Dictionary<string, Texture>(); var col = new Dictionary<string, Color>(); var flt = new Dictionary<string, float>();
        var te = so.FindProperty("m_SavedProperties.m_TexEnvs");
        for (int i = 0; te != null && i < te.arraySize; i++) { var e = te.GetArrayElementAtIndex(i); var t = e.FindPropertyRelative("second.m_Texture").objectReferenceValue as Texture; if (t) tex[e.FindPropertyRelative("first").stringValue] = t; }
        var ce = so.FindProperty("m_SavedProperties.m_Colors");
        for (int i = 0; ce != null && i < ce.arraySize; i++) { var e = ce.GetArrayElementAtIndex(i); col[e.FindPropertyRelative("first").stringValue] = e.FindPropertyRelative("second").colorValue; }
        var fe = so.FindProperty("m_SavedProperties.m_Floats");
        for (int i = 0; fe != null && i < fe.arraySize; i++) { var e = fe.GetArrayElementAtIndex(i); flt[e.FindPropertyRelative("first").stringValue] = e.FindPropertyRelative("second").floatValue; }
        Texture T(params string[] a) { foreach (var x in a) if (tex.TryGetValue(x, out var t) && t) return t; return null; }
        Color C(Color v, params string[] a) { foreach (var x in a) if (col.TryGetValue(x, out var c)) return c; return v; }
        float F(float v, params string[] a) { foreach (var x in a) if (flt.TryGetValue(x, out var f)) return f; return v; }
        var anahtar = new HashSet<string>(m.shaderKeywords);

        var renk = T("_ALB", "_BaseMap", "_MainTex", "_BaseColorMap", "_Albedo", "_AlbedoMap", "_Diffuse", "_DiffuseMap");
        var nor = T("_NRM", "_BumpMap", "_NormalMap", "_Normal");
        var met = T("_MetallicGlossMap", "_MetallicMap", "_MaskMap", "_MetallicSmoothness");
        var emis = T("_EmissionMap", "_EmissiveColorMap");
        var c = C(Color.white, "_AlbedoColorTint", "_BaseColor", "_Color");
        float metal = F(0f, "_Metallic"), smooth = F(0.35f, "_Smoothness", "_Glossiness"), olcek = F(1f, "_GlossMapScale", "_Smoothness");
        float kesme = F(0.5f, "_Cutoff", "_AlphaCutoff");
        bool kesik = anahtar.Contains("_ALPHATEST_ON") || F(0, "_AlphaClip") > 0.5f || Mathf.Approximately(F(0, "_Mode"), 1f);
        bool saydam = Mathf.Approximately(F(0, "_Surface"), 1f) || F(0, "_Mode") >= 2f || anahtar.Contains("_SURFACE_TYPE_TRANSPARENT") || m.renderQueue >= 3000;
        bool ciftYuz = Mathf.Approximately(F(2, "_Cull", "_CullMode"), 0f);
        var ecol = C(Color.black, "_EmissionColor", "_EmissiveColor");

        m.shader = Shader.Find("HDRP/Lit");
        m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, c.a));
        if (renk) m.SetTexture("_BaseColorMap", renk);
        if (nor) { NormalYap(nor); m.SetTexture("_NormalMap", nor); m.SetFloat("_NormalScale", F(1f, "_BumpScale")); }
        // RMA paketli doku (R pürüzlülük, G metal, B AO): önceden üretilmiş HDRP maske haritası (Araçlar: *_HDRPMASK.png)
        var rma = T("_RMA");
        Texture rmaMaske = null;
        if (rma) { var ry = AssetDatabase.GetAssetPath(rma); rmaMaske = AssetDatabase.LoadAssetAtPath<Texture2D>(System.IO.Path.ChangeExtension(ry, null) + "_HDRPMASK.png"); }
        if (rmaMaske)
        {
            DogrusalYap(rmaMaske); m.SetTexture("_MaskMap", rmaMaske);
            m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 1);
            m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", 1);
            m.SetFloat("_AORemapMin", 0); m.SetFloat("_AORemapMax", 1);
            met = null;
        }
        else if (met)
        {
            DogrusalYap(met);
            m.SetTexture("_MaskMap", met);
            m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 1);
            m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", Mathf.Clamp01(olcek <= 0 ? 1f : olcek));
            m.SetFloat("_AORemapMin", 1); m.SetFloat("_AORemapMax", 1);       // Standard haritasının G kanalı AO değil: nötr
        }
        else { m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", Mathf.Clamp(smooth, 0f, 0.85f)); }
        if (emis && ecol.maxColorComponent > 0.02f) { m.SetTexture("_EmissiveColorMap", emis); m.SetColor("_EmissiveColor", ecol * 4f); m.SetFloat("_UseEmissiveIntensity", 0); }
        bool cam = m.name.ToLower().Contains("glass") || (m.shader && m.shader.name.Contains("Glass"));
        if (cam) { saydam = true; m.SetColor("_BaseColor", new Color(c.r * 0.6f, c.g * 0.65f, c.b * 0.65f, 0.12f)); m.SetFloat("_Smoothness", 0.95f); m.SetFloat("_Metallic", 0f); }
        if (kesik) { m.SetFloat("_AlphaCutoffEnable", 1); m.SetFloat("_AlphaCutoff", Mathf.Clamp(kesme, 0.1f, 0.9f)); }
        if (saydam) { m.SetFloat("_SurfaceType", 1); m.SetFloat("_BlendMode", 0); m.SetFloat("_EnableBlendModePreserveSpecularLighting", 1); }
        if (ciftYuz || kesik) m.SetFloat("_DoubleSidedEnable", 1);
        HDMaterial.ValidateMaterial(m);
        EditorUtility.SetDirty(m);
        return true;
    }

    /// <summary>Vitrin: her paketten en büyük birkaç hazır modeli (prefab) sıraya dizip görüntüler.</summary>
    public static void Vitrin()
    {
        ShaderUtil.allowAsyncCompilation = false;
        Hepsi();
        var bilgi = AvluKurucu.Kur();                               // gündüz ışığı + gökyüzü + oyuncu kamerası hazır sahne
        var kok = new GameObject("Vitrin").transform;
        const float VZ = -75f;                                       // harita dışında, kendi zemini
        AtolyeKurucu.Kutu("Vitrin_Zemin", new Vector3(-40, -0.2f, VZ - 12), new Vector3(220, 0, VZ + 14), AtolyeKurucu.M["beton"], kok);
        float x = -26f; int sira = 0;
        foreach (var kl in Mevcut())
        {
            var prefablar = AssetDatabase.FindAssets("t:Prefab", new[] { kl }).Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => !p.ToLower().Contains("demo") && !p.ToLower().Contains("camera") && !p.ToLower().Contains("light")).Take(400).ToList();
            var aday = new List<(string p, float boy)>();
            foreach (var p in prefablar)
            {
                var g = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (!g) continue;
                var rs = g.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue;
                Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                if (b.size.magnitude < 0.3f || b.size.magnitude > 30f) continue;
                aday.Add((p, b.size.magnitude));
            }
            foreach (var (p, boy) in aday.OrderByDescending(a => a.boy).Take(3))
            {
                var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(p)); g.transform.SetParent(kok);
                foreach (var mb in g.GetComponentsInChildren<MonoBehaviour>(true)) if (mb == null) { }   // eksik betikler zararsız
                var rs = g.GetComponentsInChildren<Renderer>(); Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                g.transform.position += new Vector3(x - b.min.x, -b.min.y, VZ - b.center.z);
                x += b.size.x + 1.2f;
                Debug.Log($"VITRIN {kl} {System.IO.Path.GetFileNameWithoutExtension(p)} boyut={b.size}");
            }
            sira++;
        }
        var oyuncu = GameObject.Find("Oyuncu"); var kam = oyuncu.GetComponentInChildren<Camera>();
        var eski = kam.transform.Find("GorusModeli"); if (eski) eski.gameObject.SetActive(false);
        SupheliKur.GoruntuAyari();
        var pr = Object.FindFirstObjectByType<Volume>().sharedProfile; pr.TryGet<Exposure>(out var poz); poz.mode.Override(ExposureMode.Automatic); poz.adaptationMode.Override(AdaptationMode.Fixed);
        int k = 0;
        for (float px = -20f; px < x + 4f && k < 12; px += 13f) HaritaHazir.Cek(oyuncu, kam, new Vector3(px, 0, VZ - 7.5f), 0, 8, $"vitrin_{k++}", 1280, 720);
        Debug.Log("VITRIN kare=" + k);
        Debug.Log("TAMAM vitrin");
    }
}
