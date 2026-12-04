using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using A = AtolyeKurucu;

// VANTA — Pier 9: modern bağımsız istihbarat ve taktik müdahale merkezi (Bölüm 1 açılışı, Bölüm 4A).
// Tasarım dili (araştırma: SOC/komuta merkezi, SWAT tesisi, güvenli tesis ilkeleri):
//  · koyu antrasit beton, cilalı koyu zemin, siyah çelik, buzlu cam bölmeler, ahşap çıta akustik paneller
//  · doğrusal LED armatürler + kısılabilir, düşük parlamalı aydınlatma; ekran ışığı; mavi/beyaz vurgu, VANTA kırmızısı tek vurgu
//  · operasyon merkezi video duvarı ve kademeli konsollar etrafında; teçhizat dolapları brifing odasının yanında
//  · silah kasası dış duvardan uzakta, kafesli, teslim gişeli; hassas alanlarda kartlı geçiş (okuyucu + yeşil/kırmızı LED)
// Yerleşim: bina 40 × 24 m, 3 kat (4,2 m). Zemin: lobi + güvenlik turnikeleri (x 0–24) · garaj (x 24–40, z 0–14) · silah kasası (x 24–34, z 14–24) · merdiven (x 34–40, z 14–24)
// 1. kat: brifing (x 0–14, z 12–24) · teçhizat/soyunma (x 14–26) · analiz ofisi (x 26–34) · koridor (z 9–12) · mutfak (x 0–14, z 0–9) · delil odası (x 14–34, z 0–9)
// 2. kat: operasyon merkezi (x 0–20, z 9–24) · direktör ofisi (x 20–30, z 12–24) · sunucu odası (x 20–34, z 0–9) · koridor
public static class Pier9Kurucu
{
    const string KOK = "Assets/Bodycam", FAB = "Assets/Fab/Vanta/pier9/", ESKI = "Assets/Fab/Baskin/", SILAH = "Assets/Bodycam/Hazir/DunyaSilah/", VV = "Assets/vicevoxel/Military Supplies-URP/prefab/";
    public const string SAHNE = "Assets/Vanta/Scenes/Pier9.unity", PROFIL = KOK + "/Settings/VantaProfil.asset";
    const float KH = 4.2f, DK = 0.35f, IK = 0.15f, W = 40f, D = 24f;
    static Transform esya, isik;
    static readonly List<string> eksik = new List<string>();
    static Material ledM, ledMavi, ledKirmizi, ekranM, ekranHarita, ekranVeri, celik, camM, buzluM, kapiM, okuyucuM, okuyucuYesil;

    static Material Mat(string ad, float olcek, Color? ton = null) => Malzemeler.Al(ad, olcek, true, ton);
    static Material Renk(string ad, Color c, float puruz = 0.4f, float metal = 0f, Color? isima = null)
    {
        string yol = $"{KOK}/Malzemeler/Vanta_{ad}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (!m) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, yol); }
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", puruz); m.SetFloat("_Metallic", metal);
        m.SetColor("_EmissiveColor", isima ?? Color.black); m.SetFloat("_UseEmissiveIntensity", 0f);
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
    }
    static Material Ton(Material kaynak, string ad, Color ton, float puruz = -1)
    {
        string yol = $"{KOK}/Malzemeler/Vanta_{ad}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (!m) { m = new Material(kaynak); AssetDatabase.CreateAsset(m, yol); }
        m.CopyPropertiesFromMaterial(kaynak); m.SetColor("_BaseColor", ton);
        if (puruz >= 0 && m.HasProperty("_SmoothnessRemapMax")) { m.SetFloat("_SmoothnessRemapMin", puruz * 0.8f); m.SetFloat("_SmoothnessRemapMax", puruz); }
        EditorUtility.SetDirty(m); return m;
    }
    static GameObject K(string ad, float x0, float y0, float z0, float x1, float y1, float z1, Material m, bool carpis = true)
    {
        var g = A.Kutu(ad, new Vector3(Mathf.Min(x0, x1), Mathf.Min(y0, y1), Mathf.Min(z0, z1)), new Vector3(Mathf.Max(x0, x1), Mathf.Max(y0, y1), Mathf.Max(z0, z1)), m, A.kok);
        if (!carpis) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }
    static A.Bosluk Kapi(float bas, float y0, float gen = 1.2f, float h = 2.4f) => new A.Bosluk(bas, gen, y0, y0 + h);
    static A.Bosluk Pen(float bas, float y0, float gen = 3.2f, float alt = 0.5f, float ust = 3.8f) => new A.Bosluk(bas, gen, y0 + alt, y0 + ust);

    static Light Isik(string ad, LightType tip, Vector3 p, float lumen, float kelvin, float menzil, bool golge = false, float aci = 0f, Color? renk = null)
    {
        var l = A.Isik(ad, tip, p, tip == LightType.Spot ? new Vector3(90, 0, 0) : Vector3.zero, lumen, kelvin, menzil, golge);
        l.transform.SetParent(isik, true);
        if (tip == LightType.Spot && aci > 0) { l.spotAngle = aci; l.innerSpotAngle = aci * 0.6f; }
        if (renk.HasValue) { l.useColorTemperature = false; l.color = renk.Value; }
        return l;
    }
    /// <summary>Doğrusal LED armatür: ışıyan çubuk + altında yumuşak spot. eksen 'x' ya da 'z' boyunca uzar.</summary>
    static void LedHat(string ad, float x, float y, float z, float boy, char eksen, float lumen, float kelvin, bool golge = false)
    {
        if (eksen == 'x') K(ad + "_Cubuk", x - boy / 2, y - 0.04f, z - 0.05f, x + boy / 2, y, z + 0.05f, ledM, false);
        else K(ad + "_Cubuk", x - 0.05f, y - 0.04f, z - boy / 2, x + 0.05f, y, z + boy / 2, ledM, false);
        Isik(ad, LightType.Spot, new Vector3(x, y - 0.06f, z), lumen, kelvin, 9, golge, 150);
    }
    /// <summary>Kartlı kapı okuyucu: duvar yüzeyinde küçük siyah kutu + LED.</summary>
    static void Okuyucu(string ad, Vector3 p, char yuzEksen, bool yesil = true)
    {
        Vector3 s = yuzEksen == 'x' ? new Vector3(0.09f, 0.14f, 0.03f) : new Vector3(0.03f, 0.14f, 0.09f);
        K(ad, p.x - s.x / 2, p.y - s.y / 2, p.z - s.z / 2, p.x + s.x / 2, p.y + s.y / 2, p.z + s.z / 2, okuyucuM, false);
        var l = p + Vector3.up * 0.045f; K(ad + "_LED", l.x - 0.012f, l.y - 0.006f, l.z - 0.012f, l.x + 0.012f, l.y + 0.006f, l.z + 0.012f, yesil ? okuyucuYesil : ledKirmizi, false);
    }

    static Bounds Sinir(GameObject g)
    {
        var rs = g.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
        if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.zero);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }
    static GameObject Koy(string yol, Vector3 p, float yon, float olcu, bool yukseklik = false, bool carpis = true)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
        if (!src) { eksik.Add(yol); Debug.LogWarning("PIER9 model yok " + yol); return null; }
        var g = (GameObject)Object.Instantiate(src); g.name = Path.GetFileNameWithoutExtension(yol);
        g.transform.SetParent(esya, true);
        foreach (var l in g.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);
        foreach (var c in g.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c);
        g.transform.rotation = Quaternion.Euler(0, yon, 0) * g.transform.rotation;
        var b0 = Sinir(g); float m = yukseklik ? b0.size.y : Mathf.Max(b0.size.x, b0.size.z);
        if (m > 1e-4f) g.transform.localScale *= olcu / m;
        var b = Sinir(g);
        g.transform.position += new Vector3(p.x - b.center.x, p.y - b.min.y, p.z - b.center.z);
        if (carpis) foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh && !mf.GetComponent<Collider>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
        foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
        return g;
    }
    /// <summary>Aracın iki yan kapısına amblem: gövdeye yataydan ışın atıp yüzeyi bulur (ayna/basamak taşmasını atlar).</summary>
    static void AracAmblem(GameObject arac, float cap)
    {
        if (!arac) return;
        // glTF cam malzemeleri HDRP'de bozuk renkli piksel üretiyor → kendi gerçek camımız
        foreach (var r in arac.GetComponentsInChildren<Renderer>())
        {
            var ms = r.sharedMaterials; bool d = false;
            for (int i = 0; i < ms.Length; i++) { string n = ms[i] ? ms[i].name.ToLowerInvariant() : ""; if (n.Contains("glass") || n.Contains("window") || n.Contains("cam") || n.Contains("windshield")) { ms[i] = camM; d = true; } }
            if (d) r.sharedMaterials = ms;
        }
        var b = Sinir(arac); var m = VantaAmblem.VinilLevha();
        var mcs = arac.GetComponentsInChildren<MeshCollider>();
        foreach (var yon in new[] { 1f, -1f })
        {
            bool yanX = b.size.x < b.size.z;   // aracın yan yüzü dar eksene bakar
            Vector3 n = yanX ? new Vector3(yon, 0, 0) : new Vector3(0, 0, yon);
            Vector3 hedef = b.center + Vector3.up * (b.size.y * 0.05f) + (yanX ? new Vector3(0, 0, -b.size.z * 0.12f) : new Vector3(-b.size.x * 0.12f, 0, 0));
            Vector3 bas = hedef + n * (Mathf.Max(b.size.x, b.size.z));
            var ray = new Ray(bas, -n); float enYakin = float.MaxValue; Vector3 nokta = hedef + n * (yanX ? b.extents.x : b.extents.z);
            foreach (var mc in mcs) if (mc.Raycast(ray, out var hit, 100f) && hit.distance < enYakin) { enYakin = hit.distance; nokta = hit.point; }
            VantaAmblem.Pul("AracAmblem", nokta + n * 0.004f, n, cap, esya, m);   // decal glTF gövde malzemesine düşmüyor → kapı paneline 4 mm vinil levha
        }
    }
    static void SsgiAc(HDAdditionalCameraData hd)
    {
        hd.customRenderingSettings = true;
        hd.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.SSGI] = true;
        hd.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.SSGI, true);
        hd.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.VolumetricClouds] = true;   // belgeler: bulut hem varlıkta hem çerçeve ayarında açık olmalı
        hd.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.VolumetricClouds, true);
    }
    const string KIT = "Assets/Vanta/Kit/Cephe/";
    static Vector3 kitGenislik, kitDis; static float kitOlcek = 1f; static bool kitAyarli;
    /// <summary>Kit FBX'lerinde malzeme yuvalarını HDRP malzemelerimize eşle; içe aktarma yönünü panel modülünden ölç.</summary>
    static void KitHazirla(Dictionary<string, Material> eslem)
    {
        foreach (var yol in Directory.GetFiles(KIT, "*.fbx"))
        {
            var mi = AssetImporter.GetAtPath(yol.Replace("\\", "/")) as ModelImporter; if (mi == null) continue;
            bool d = false;
            if (mi.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription) { mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; d = true; }
            if (mi.importAnimation || mi.importCameras || mi.importLights) { mi.importAnimation = false; mi.importCameras = false; mi.importLights = false; d = true; }
            var mevcut = mi.GetExternalObjectMap();
            foreach (var kv in eslem)
            {
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key);
                if (!mevcut.TryGetValue(id, out var o) || o != kv.Value) { mi.AddRemap(id, kv.Value); d = true; }
            }
            if (d) mi.SaveAndReimport();
        }
        // yön ölçümü: panel 4 m genişlik, 0,3 m derinlik; YON_DIS dış yüzün 0,5 m önünde ve genişliğin ortasında
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(KIT + "SM_Cephe_Panel.fbx");
        var g = (GameObject)Object.Instantiate(src); g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var b = Sinir(g); var yon = g.GetComponentsInChildren<Transform>().First(t => t.name == "YON_DIS").position;
        bool xGenis = b.size.x > b.size.z; float gen = xGenis ? b.size.x : b.size.z;
        kitOlcek = 4f / Mathf.Max(gen, 1e-4f);
        kitGenislik = xGenis ? new Vector3(Mathf.Sign(yon.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(yon.z));
        kitDis = xGenis ? new Vector3(0, 0, Mathf.Sign(yon.z)) : new Vector3(Mathf.Sign(yon.x), 0, 0);
        Debug.Log($"KIT yön: genişlik={kitGenislik} dış={kitDis} ölçek={kitOlcek} sınır={b.size}");
        Object.DestroyImmediate(g); kitAyarli = true;
    }
    /// <summary>Kit modülünü S→E hattına, dış yüzü n yönüne bakacak, tabanı y0'da olacak şekilde yerleştirir (pivot: sol-alt-dış köşe).</summary>
    static GameObject KitKoy(string ad, Vector3 S, Vector3 E, Vector3 n, float y0)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(KIT + ad + ".fbx");
        if (!src || !kitAyarli) { eksik.Add(KIT + ad); return null; }
        var g = (GameObject)Object.Instantiate(src); g.name = ad; g.transform.SetParent(esya, true);
        Vector3 w = (E - S); w.y = 0; w.Normalize();
        var R = Quaternion.LookRotation(n, Vector3.up) * Quaternion.Inverse(Quaternion.LookRotation(kitDis, Vector3.up));
        Vector3 bas = Vector3.Dot(R * kitGenislik, w) > 0 ? S : E;   // aynalı el yönünde başlangıcı karşı uca al
        g.transform.SetPositionAndRotation(new Vector3(bas.x, y0, bas.z), R);
        g.transform.localScale *= kitOlcek;
        foreach (var t in g.GetComponentsInChildren<Transform>(true)) { t.gameObject.isStatic = true; if (t.name == "YON_DIS") t.gameObject.SetActive(false); }
        foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
        return g;
    }
    /// <summary>Gerçek cam: saydam, yansıtıcı (içerideki ışıklar dışarıdan görünür).</summary>
    static Material Cam()
    {
        string yol = $"{KOK}/Malzemeler/Vanta_CamSaydam.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (!m) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, yol); }
        m.SetFloat("_SurfaceType", 1f); m.SetFloat("_BlendMode", 0f); m.SetFloat("_EnableBlendModePreserveSpecularLighting", 1f);
        m.SetColor("_BaseColor", new Color(0.55f, 0.65f, 0.7f, 0.16f)); m.SetFloat("_Smoothness", 0.97f); m.SetFloat("_Metallic", 0f);
        m.SetFloat("_DoubleSidedEnable", 1f);
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
    }
    /// <summary>Üç yönlü (triplanar) eşlenen renk + ışıma dokulu malzeme (ölçek: dokunun metre karşılığı).</summary>
    static Material Lit3(string ad, string renk, string isima, float metre, float nit)
    {
        string yol = $"{KOK}/Malzemeler/Vanta_{ad}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (!m) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, yol); }
        m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(renk)); m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_UVBase", 5f); m.SetFloat("_TexWorldScale", 1f / metre); m.SetFloat("_InvTilingScale", metre);
        m.SetTexture("_EmissiveColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(isima)); m.SetFloat("_UVEmissive", 5f); m.SetFloat("_TexWorldScaleEmissive", 1f / metre);
        m.SetFloat("_UseEmissiveIntensity", 1f); m.SetColor("_EmissiveColorLDR", Color.white); m.SetFloat("_EmissiveIntensity", nit); m.SetColor("_EmissiveColor", Color.white * nit);
        m.SetFloat("_Smoothness", 0.6f);
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
    }
    const string PH = "Assets/Fab/Baskin/polyhaven/";
    /// <summary>Dış çevre: ıslak asfalt cadde, kaldırım + bordür, ön avlu, güvenlik kapısı (bariyer, kulübe, çit), sokak lambaları,
    /// rıhtım (bollard, mast ışıkları, konteyner istifleri), deniz, karşı kıyıda liman vinçleri (uçak ikaz ışıklı).</summary>
    static void DisCevre(Material asfalt)
    {
        var islakAsfalt = Ton(asfalt, "AsfaltIslak", new Color(0.55f, 0.55f, 0.56f), 0.72f);
        var kaldirim = Ton(Mat("concrete_floor_worn_001", 0.5f), "Kaldirim", new Color(0.55f, 0.55f, 0.54f), 0.45f);
        var bordur = Renk("Bordur", new Color(0.5f, 0.5f, 0.49f), 0.3f);
        var serit = Renk("YolSerit", new Color(0.85f, 0.85f, 0.8f), 0.35f);
        var rihtim = Ton(Mat("concrete_floor_worn_001", 0.3f), "Rihtim", new Color(0.48f, 0.48f, 0.47f), 0.5f);
        var granit = Renk("RihtimKenar", new Color(0.12f, 0.12f, 0.13f), 0.45f);
        var deniz = Renk("Deniz", new Color(0.015f, 0.035f, 0.05f), 0.97f, 0.05f);
        var direk = Renk("Direk", new Color(0.18f, 0.19f, 0.2f), 0.4f, 0.8f);
        // cadde + kaldırım
        K("Cadde", -60, -0.3f, -24, 100, -0.12f, -8.2f, islakAsfalt);
        for (float x = -58; x < 100; x += 6) K($"Serit_{x}", x, -0.12f, -16.1f, x + 3, -0.115f, -15.95f, serit, false);
        K("Bordur", -60, -0.3f, -8.2f, 100, 0f, -7.95f, bordur);
        K("Kaldirim", -60, -0.3f, -7.95f, 100, 0f, 0, kaldirim);
        K("YanZemin", -60, -0.3f, 0, 0, 0f, D, kaldirim); K("YanZeminD", W, -0.3f, 0, 100, 0f, D, kaldirim);
        // rıhtım + deniz
        K("Rihtim", -60, -0.3f, D, 100, 0, D + 20, rihtim);
        K("RihtimKenar", -60, -0.3f, D + 20, 100, 0.05f, D + 20.6f, granit);
        K("RihtimDuvar", -60, -3.0f, D + 20.4f, 100, -0.3f, D + 20.6f, granit);
        K("Deniz", -200, -1.9f, D + 20.6f, 260, -1.85f, D + 420, deniz, false);
        for (float x = -50; x < 96; x += 9) { K($"Baba_{x}", x - 0.2f, 0.05f, D + 19.6f, x + 0.2f, 0.6f, D + 20.0f, direk); }
        // sokak lambaları (Poly Haven street_lamp_01) + ışığı
        for (float x = -44; x < 96; x += 16)
        {
            Koy(PH + "street_lamp_01/street_lamp_01_2k.gltf", new Vector3(x, 0, -7.4f), 0, 6.5f, true, false);
            var l = Isik($"SokakLamba_{x}", LightType.Spot, new Vector3(x, 6.1f, -6.6f), 5200, 3300, 22, x > -20 && x < 60, 110);
            l.transform.rotation = Quaternion.LookRotation(Vector3.down + Vector3.forward * 0.15f);
        }
        // rıhtım mast ışıkları (yüksek direk, sodyum renkli)
        for (float x = -30; x < 96; x += 30)
        {
            K($"Mast_{x}", x - 0.15f, 0, D + 10 - 0.15f, x + 0.15f, 16, D + 10 + 0.15f, direk);
            K($"MastBas_{x}", x - 1.2f, 16, D + 10 - 0.4f, x + 1.2f, 16.3f, D + 10 + 0.4f, ledM, false);
            Isik($"MastIsik_{x}", LightType.Spot, new Vector3(x, 15.8f, D + 10), 26000, 2400, 40, false, 120);
        }
        // konteyner istifleri (rıhtımın doğusunda)
        Color[] kr = { new Color(0.55f, 0.12f, 0.08f), new Color(0.1f, 0.25f, 0.45f), new Color(0.15f, 0.35f, 0.2f), new Color(0.6f, 0.45f, 0.12f), new Color(0.5f, 0.5f, 0.5f) };
        var rng = new System.Random(9);
        for (int i = 0; i < 6; i++) for (int k = 0; k < 3; k++)
        {
            int kat = rng.Next(1, 4);
            for (int j = 0; j < kat; j++)
            {
                float x0 = 50 + i * 6.4f, z0 = D + 1.5f + k * 2.6f, y0 = j * 2.6f;
                var km = Ton(Mat("corrugated_iron_02", 0.4f), $"Konteyner{(i + k + j) % kr.Length}", kr[(i + k + j) % kr.Length], 0.35f);
                K($"Konteyner_{i}_{k}_{j}", x0, y0, z0, x0 + 6.06f, y0 + 2.59f, z0 + 2.44f, km);
            }
        }
        // karşı kıyı: liman vinçleri (silüet + kırmızı uçak ikaz ışıkları)
        var vincM = Renk("Vinc", new Color(0.35f, 0.1f, 0.08f), 0.4f, 0.6f);
        foreach (var vx in new[] { -40f, -5f, 30f, 65f })
        {
            float vz = D + 230;
            K($"VincAyakA_{vx}", vx - 9, 0, vz - 1, vx - 8, 46, vz + 1, vincM, false); K($"VincAyakB_{vx}", vx + 8, 0, vz - 1, vx + 9, 46, vz + 1, vincM, false);
            K($"VincKiris_{vx}", vx - 10, 44, vz - 60, vx + 10, 48, vz + 25, vincM, false);
            K($"VincKule_{vx}", vx - 1, 46, vz - 1, vx + 1, 62, vz + 1, vincM, false);
            K($"VincIkaz_{vx}", vx - 0.4f, 62, vz - 0.4f, vx + 0.4f, 62.8f, vz + 0.4f, ledKirmizi, false);
            K($"VincIkaz2_{vx}", vx - 0.4f, 48, vz - 60.4f, vx + 0.4f, 48.8f, vz - 59.6f, ledKirmizi, false);
        }
        K("KarsiKiyi", -400, -1.9f, D + 205, 460, 0.6f, D + 700, Renk("KarsiKiyi", new Color(0.08f, 0.08f, 0.085f), 0.3f), false);
        // karşı kıyı şehir silueti: 3D bloklar, pencereleri yanan cepheler, çatıda ikaz ışıkları (fotoğraf yok)
        var sehir = Lit3("SehirCephe", "Assets/Vanta/Dokular/sehir_renk.png", "Assets/Vanta/Dokular/sehir_isima.png", 12f, 40f);
        var rs = new System.Random(21);
        for (int sira = 0; sira < 3; sira++)
            for (float x = -380; x < 440; )
            {
                float en = 14 + (float)rs.NextDouble() * 26, der = 14 + (float)rs.NextDouble() * 20;
                float boy = sira == 0 ? 9 + (float)rs.NextDouble() * 18 : sira == 1 ? 20 + (float)rs.NextDouble() * 45 : 40 + (float)rs.NextDouble() * 90;
                float z = D + 245 + sira * 70 + (float)rs.NextDouble() * 25;
                K($"Sehir_{sira}_{x:0}", x, 0.6f, z, x + en, 0.6f + boy, z + der, sehir, false);
                if (boy > 60) K($"SehirIkaz_{sira}_{x:0}", x + en / 2 - 0.4f, 0.6f + boy, z + der / 2 - 0.4f, x + en / 2 + 0.4f, 1.4f + boy, z + der / 2 + 0.4f, ledKirmizi, false);
                x += en + 2 + (float)rs.NextDouble() * 10;
            }
        // güvenlik kapısı: garaj girişine bariyer + kulübe, çit
        var kulube = Renk("Kulube", new Color(0.55f, 0.56f, 0.57f), 0.45f, 0.2f);
        K("Kulube", 33.5f, 0, -6.6f, 36.0f, 2.7f, -4.4f, kulube); K("KulubeCam", 33.45f, 1.0f, -6.62f, 36.05f, 2.3f, -4.38f, camM, false);
        K("KulubeCati", 33.2f, 2.7f, -6.9f, 36.3f, 2.85f, -4.1f, celik);
        Isik("KulubeIc", LightType.Point, new Vector3(34.7f, 2.4f, -5.5f), 600, 4000, 5);
        K("BariyerAyak", 27.2f, 0, -5.6f, 27.6f, 1.0f, -5.2f, kulube);
        K("BariyerKol", 27.4f, 0.9f, -5.47f, 33.2f, 1.0f, -5.33f, Renk("BariyerKol", new Color(0.9f, 0.9f, 0.9f), 0.5f));
        for (float x = 28; x < 33; x += 1.0f) K($"BariyerKirmizi_{x}", x, 0.899f, -5.48f, x + 0.5f, 1.001f, -5.32f, Renk("BariyerKirmizi", new Color(0.75f, 0.05f, 0.08f), 0.5f), false);
        for (float z = 2; z < D + 18; z += 3.2f) Koy(PH + "modular_chainlink_fence/modular_chainlink_fence_2k.gltf", new Vector3(W + 6, 0, z), 90, 3.2f, false, true);
        for (float z = 2; z < D + 18; z += 3.2f) Koy(PH + "modular_chainlink_fence/modular_chainlink_fence_2k.gltf", new Vector3(-6, 0, z), 90, 3.2f, false, true);
        // cephe güvenlik projektörleri (Poly Haven security_light)
        foreach (var px in new[] { 4f, 20f, 36f }) Koy(PH + "security_light/security_light_2k.gltf", new Vector3(px, 3.9f, -0.25f), 180, 0.35f, false, false);
    }

    /// <summary>Lobide ve teçhizat odasında bekleyen VANTA operatörleri (SWAT Operator + işleme kol arması), bekleme pozunda.</summary>
    static void Operatorler(float y1)
    {
        var kok = new GameObject("Operatorler").transform;
        var klip = AssetDatabase.LoadAllAssetsAtPath("Assets/Fab/Rocketbox/Animasyon/m_idle_look_around_01.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
        foreach (var (p, yon, t) in new[] { (new Vector3(10.4f, 0, 9.6f), 195f, 0.4f), (new Vector3(13.8f, 0, 9.4f), 160f, 1.6f), (new Vector3(18.5f, y1, 20.5f), 250f, 2.4f) })
        {
            var g = BaskinKurucu.SwatOperator("Siyah", kok); if (!g) return;
            g.name = "VANTA_Operator"; g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yon, 0));
            if (klip) klip.SampleAnimation(g, t);
        }
    }
    static GameObject P(string ad, Vector3 p, float yon, float olcu, bool yuk = false, bool carpis = true) => Koy($"{FAB}{ad}/{ad}.glb", p, yon, olcu, yuk, carpis);
    static GameObject Pref(string yol, Vector3 p, float yon, float olcu, bool yuk = false) => Koy(yol, p, yon, olcu, yuk, true);

    static void Merdiven(string ad, float x0, float x1, float z0, float z1, float y0, float y1, Material m)
    {
        int n = Mathf.RoundToInt((y1 - y0) / 0.175f); float dz = (z1 - z0) / n, dy = (y1 - y0) / n;
        for (int i = 0; i < n; i++) K($"{ad}_{i}", x0, y0, z0 + i * dz, x1, y0 + (i + 1) * dy, z0 + (i + 1) * dz, m);
    }

    static GameObject Yerel(Transform kok, string n, Vector3 mn, Vector3 mx, Material m, bool c = true)
    {
        var g = A.Kutu(n, mn, mx, m, kok); g.transform.localPosition = (mn + mx) / 2; g.transform.localRotation = Quaternion.identity; g.transform.localScale = mx - mn;
        if (!c) Object.DestroyImmediate(g.GetComponent<Collider>()); return g;
    }
    /// <summary>Konsol masası (operasyon merkezi): siyah tezgâh, 3 ekran, ekran ışığı.</summary>
    static void Konsol(string ad, float x, float y, float z, float yon)
    {
        var kok = new GameObject(ad).transform; kok.SetParent(esya); kok.position = new Vector3(x, y, z); kok.rotation = Quaternion.Euler(0, yon, 0);
        var tezgah = Renk("KonsolTezgah", new Color(0.06f, 0.065f, 0.07f), 0.55f, 0.2f);
        Yerel(kok, "Tezgah", new Vector3(-1.4f, 0.72f, -0.45f), new Vector3(1.4f, 0.76f, 0.4f), tezgah);
        Yerel(kok, "Govde", new Vector3(-1.4f, 0f, 0.1f), new Vector3(1.4f, 0.72f, 0.4f), tezgah);
        Yerel(kok, "LedAlt", new Vector3(-1.38f, 0.02f, 0.08f), new Vector3(1.38f, 0.04f, 0.1f), ledMavi, false);
        for (int i = -1; i <= 1; i++)
        {
            float ax = i * 0.82f; var r = Quaternion.Euler(0, i * -18f, 0);
            var e = Yerel(kok, "Ekran" + i, new Vector3(ax - 0.38f, 0.92f, 0.22f), new Vector3(ax + 0.38f, 1.36f, 0.25f), i == 0 ? ekranHarita : ekranVeri, false); e.transform.localRotation = r;
            var c = Yerel(kok, "Cerceve" + i, new Vector3(ax - 0.4f, 0.9f, 0.25f), new Vector3(ax + 0.4f, 1.38f, 0.28f), celik, false); c.transform.localRotation = r;
            Yerel(kok, "Ayak" + i, new Vector3(ax - 0.03f, 0.76f, 0.26f), new Vector3(ax + 0.03f, 0.92f, 0.29f), celik, false);
        }
        Yerel(kok, "Klavye", new Vector3(-0.25f, 0.76f, -0.25f), new Vector3(0.25f, 0.78f, -0.08f), celik, false);
        var ek = new GameObject("EkranIsigi").AddComponent<Light>(); ek.gameObject.AddComponent<HDAdditionalLightData>(); ek.transform.SetParent(kok, false);
        ek.transform.localPosition = new Vector3(0, 1.1f, 0.05f); ek.type = LightType.Point; ek.lightUnit = LightUnit.Lumen; ek.intensity = 90; ek.range = 2.2f; ek.color = new Color(0.55f, 0.75f, 1f);
        foreach (var t in kok.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
    }
    /// <summary>Video duvarı: n×m panel ızgarası, ince siyah çerçeve, ortada harita.</summary>
    static void VideoDuvar(string ad, float x, float y0, float z0, float z1, int sutun, int satir, float h)
    {
        float gz = (z1 - z0) / sutun, gy = h / satir;
        K(ad + "_Arka", x - 0.12f, y0 - 0.05f, z0 - 0.05f, x, y0 + h + 0.05f, z1 + 0.05f, celik, false);
        for (int i = 0; i < sutun; i++) for (int j = 0; j < satir; j++)
        {
            bool merkez = i >= sutun / 2 - 1 && i <= sutun / 2;
            K($"{ad}_{i}_{j}", x, y0 + j * gy + 0.015f, z0 + i * gz + 0.015f, x + 0.03f, y0 + (j + 1) * gy - 0.015f, z0 + (i + 1) * gz - 0.015f, merkez ? ekranHarita : (j + i) % 3 == 0 ? ekranM : ekranVeri, false);
        }
        var l = Isik(ad + "_Isik", LightType.Spot, new Vector3(x + 0.6f, y0 + h / 2, (z0 + z1) / 2), 1800, 7000, 14, false, 120, new Color(0.45f, 0.7f, 1f));
        l.transform.rotation = Quaternion.LookRotation(Vector3.right);
    }
    /// <summary>Silah dolabı: siyah çelik dolap, içinde dikey tüfekler.</summary>
    static void SilahDolabi(string ad, float x, float y, float z, float yon, string tufek)
    {
        var kok = new GameObject(ad).transform; kok.SetParent(esya); kok.position = new Vector3(x, y, z); kok.rotation = Quaternion.Euler(0, yon, 0);
        var dolap = Renk("SilahDolabi", new Color(0.08f, 0.085f, 0.09f), 0.35f, 0.7f);
        Yerel(kok, "Arka", new Vector3(-1.1f, 0, 0.25f), new Vector3(1.1f, 2.1f, 0.3f), dolap);
        Yerel(kok, "Taban", new Vector3(-1.1f, 0, -0.3f), new Vector3(1.1f, 0.12f, 0.3f), dolap);
        Yerel(kok, "Ust", new Vector3(-1.1f, 1.98f, -0.3f), new Vector3(1.1f, 2.1f, 0.3f), dolap);
        Yerel(kok, "Sol", new Vector3(-1.12f, 0, -0.3f), new Vector3(-1.08f, 2.1f, 0.3f), dolap);
        Yerel(kok, "Sag", new Vector3(1.08f, 0, -0.3f), new Vector3(1.12f, 2.1f, 0.3f), dolap);
        Yerel(kok, "Tutucu", new Vector3(-1.05f, 1.2f, 0.12f), new Vector3(1.05f, 1.26f, 0.25f), dolap);
        Yerel(kok, "Led", new Vector3(-1.05f, 1.95f, -0.25f), new Vector3(1.05f, 1.97f, -0.2f), ledM, false);
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(SILAH + tufek + ".glb");
        if (src)
            for (int i = 0; i < 6; i++)
            {
                var t = (GameObject)Object.Instantiate(src, kok); t.name = tufek;
                var b0 = Sinir(t); float uzun = Mathf.Max(b0.size.x, Mathf.Max(b0.size.y, b0.size.z)); t.transform.localScale *= 0.95f / uzun;
                t.transform.localRotation = Quaternion.Euler(0, 0, 90) * Quaternion.Euler(0, 90, 0);   // namlu yukarı
                var b = Sinir(t); var hedef = kok.TransformPoint(new Vector3(-0.85f + i * 0.34f, 0.14f, 0.05f));
                t.transform.position += hedef - new Vector3(b.center.x, b.min.y, b.center.z);
            }
        else eksik.Add(SILAH + tufek);
        foreach (var tr in kok.GetComponentsInChildren<Transform>(true)) tr.gameObject.isStatic = true;
    }

    [MenuItem("VANTA/Pier 9 Kur")]
    public static void Kur()
    {
        ShaderUtil.allowAsyncCompilation = false; eksik.Clear();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        A.M.Clear(); A.MalzemeleriHazirla(); HaritaHazir.kuruldu = false;
        A.kok = new GameObject("Mekan").transform; A.isiklar = new GameObject("Isiklar").transform; A.esyalar = new GameObject("Esyalar").transform;
        esya = A.esyalar; isik = A.isiklar;
        Malzemeler.DokuAyarla(); AssetDatabase.Refresh();

        // ---- modern malzeme paleti ----
        var betonPanel = Ton(Mat("concrete_wall_008", 0.25f), "BetonPanel", new Color(0.62f, 0.62f, 0.6f));   // açık prekast beton (alacakaranlıkta silüet okunur)
        var betonIc = Ton(Mat("concrete_wall_006", 0.4f), "BetonIc", new Color(0.42f, 0.43f, 0.45f));
        var cilaliZemin = Ton(Mat("concrete_floor_worn_001", 0.25f), "CilaliZemin", new Color(0.2f, 0.21f, 0.22f), 0.78f);
        var karoHali = Renk("KaroHali", new Color(0.09f, 0.1f, 0.115f), 0.08f);
        var duvarBoya = Renk("DuvarAntrasit", new Color(0.17f, 0.18f, 0.2f), 0.25f);
        var duvarAcik = Renk("DuvarGri", new Color(0.52f, 0.53f, 0.55f), 0.3f);
        var ahsapCita = Ton(Mat("dark_wooden_planks", 0.9f), "AhsapCita", new Color(0.55f, 0.42f, 0.32f));
        var tavanPanel = Renk("TavanPanel", new Color(0.16f, 0.165f, 0.17f), 0.2f);
        var asfalt = Mat("asphalt_02", 0.22f);
        celik = Renk("SiyahCelik", new Color(0.05f, 0.052f, 0.055f), 0.5f, 0.85f);
        camM = Cam();
        buzluM = Renk("BuzluCam", new Color(0.55f, 0.6f, 0.64f), 0.85f, 0.1f);
        kapiM = Renk("Kapi", new Color(0.1f, 0.105f, 0.11f), 0.4f, 0.4f);
        ledM = Renk("LED", new Color(0.9f, 0.92f, 0.95f), 0.5f, 0f, new Color(1f, 0.98f, 0.94f) * 900f);
        ledMavi = Renk("LEDMavi", new Color(0.2f, 0.4f, 0.8f), 0.5f, 0f, new Color(0.25f, 0.5f, 1f) * 300f);
        ledKirmizi = Renk("LEDKirmizi", new Color(0.8f, 0.05f, 0.1f), 0.5f, 0f, new Color(1f, 0.05f, 0.12f) * 400f);
        okuyucuM = Renk("Okuyucu", new Color(0.03f, 0.03f, 0.035f), 0.7f, 0.2f);
        okuyucuYesil = Renk("LEDYesil", new Color(0.1f, 0.8f, 0.3f), 0.5f, 0f, new Color(0.1f, 1f, 0.35f) * 300f);
        ekranM = Renk("Ekran", new Color(0.02f, 0.03f, 0.04f), 0.9f, 0f, new Color(0.25f, 0.45f, 0.6f) * 160f);
        ekranHarita = Renk("EkranHarita", new Color(0.02f, 0.03f, 0.04f), 0.9f, 0f, new Color(0.12f, 0.5f, 0.42f) * 180f);
        ekranVeri = Renk("EkranVeri", new Color(0.02f, 0.03f, 0.04f), 0.9f, 0f, new Color(0.18f, 0.3f, 0.55f) * 140f);
        var kirmizi = Renk("VantaKirmizi", new Color(0.78f, 0.06f, 0.18f), 0.4f, 0f, new Color(1f, 0.05f, 0.15f) * 220f);
        var logoZemin = Renk("LogoZemin", new Color(0.02f, 0.02f, 0.025f), 0.65f, 0.3f);
        var kafes = Renk("Kafes", new Color(0.12f, 0.12f, 0.13f), 0.4f, 0.8f);
        var beyazUst = Renk("BankoUst", new Color(0.85f, 0.85f, 0.86f), 0.7f);

        float y1 = KH, y2 = 2 * KH, y3 = 3 * KH;

        // ---- dış: sokak, rıhtım, deniz ----
        DisCevre(asfalt);

        // ---- döşemeler ----
        K("Zemin_Lobi", 0, -0.1f, 0, 24, 0, D, cilaliZemin);
        K("Zemin_Garaj", 24, -0.1f, 0, W, 0, D, Ton(Mat("concrete_floor_worn_001", 0.3f), "GarajZemin", new Color(0.3f, 0.31f, 0.32f)));
        foreach (var (ad, yy) in new[] { ("Doseme1", y1), ("Doseme2", y2) })
        {
            K(ad + "_A", 0, yy - 0.3f, 0, 34, yy, D, betonIc);
            K(ad + "_B", 34, yy - 0.3f, 0, W, yy, 14, betonIc);
        }
        K("Doseme1_Hali", 0, y1, 12, 34, y1 + 0.02f, D, karoHali, false);
        K("Doseme1_Koridor", 0, y1, 0, 34, y1 + 0.015f, 12, cilaliZemin, false);
        K("Doseme2_Hali", 0, y2, 9, 30, y2 + 0.02f, D, karoHali, false);
        K("Cati", -0.5f, y3, -0.5f, W + 0.5f, y3 + 0.4f, D + 0.5f, betonPanel);

        // ---- dış cephe: Blender'da modellenen modüler prekast kit (Araclar/vanta_kit/cephe_kiti.py), 4 m × 4,2 m modüller ----
        KitHazirla(new Dictionary<string, Material> {
            { "Beton_Prekast", betonPanel }, { "Derz", Renk("Derz", new Color(0.05f, 0.05f, 0.055f), 0.2f) },
            { "Aluminyum", Renk("Aluminyum", new Color(0.32f, 0.33f, 0.34f), 0.62f, 1f) }, { "Cam", camM },
            { "Celik_Koyu", celik }, { "Kapi_Kol", Renk("PaslanmazKol", new Color(0.8f, 0.8f, 0.82f), 0.8f, 1f) } });
        const float DY = 0.15f;   // dış yüz hattı (eski duvar ekseninden 15 cm dışarıda; iç düzen değişmez)
        for (int kat = 0; kat < 3; kat++)
        {
            float y0 = kat * KH;
            for (int i = 0; i < 10; i++)   // ön (sokak): 10 modül
            {
                string m = (i == 0 || i == 9) ? "SM_Cephe_Panel" : "SM_Cephe_Pencere";
                if (kat == 0) m = (i == 2 || i == 3) ? "SM_Cephe_Giris" : (i == 7 || i == 8) ? "SM_Cephe_Garaj" : (i == 6 || i == 9) ? "SM_Cephe_Panel" : m;
                KitKoy(m, new Vector3(i * 4, 0, -DY), new Vector3(i * 4 + 4, 0, -DY), Vector3.back, y0);
            }
            for (int i = 0; i < 10; i++)   // arka (rıhtım): silah kasası ve merdiven önü dolu panel
            {
                string m = (i >= 6) ? "SM_Cephe_Panel" : "SM_Cephe_Pencere";
                KitKoy(m, new Vector3(i * 4, 0, D + DY), new Vector3(i * 4 + 4, 0, D + DY), Vector3.forward, y0);
            }
            for (int i = 0; i < 6; i++)   // sol yan: pencere + lamel perdesi
            {
                KitKoy(i == 5 ? "SM_Cephe_Panel" : "SM_Cephe_Pencere", new Vector3(-DY, 0, i * 4), new Vector3(-DY, 0, i * 4 + 4), Vector3.left, y0);
                for (int k = 0; k < 4; k++) KitKoy("SM_Cephe_Lamel", new Vector3(-DY, 0, i * 4 + k + 0.46f), new Vector3(-DY, 0, i * 4 + k + 0.54f), Vector3.left, y0);
            }
            for (int i = 0; i < 6; i++)   // sağ yan: garaj tarafı zemin kat dolu
                KitKoy((kat == 0 && i < 4) || i == 5 ? "SM_Cephe_Panel" : "SM_Cephe_Pencere", new Vector3(W + DY, 0, i * 4), new Vector3(W + DY, 0, i * 4 + 4), Vector3.right, y0);
            // köşe kolonları
            KitKoy("SM_Cephe_Kose", new Vector3(-DY, 0, -DY), new Vector3(0.15f, 0, -DY), Vector3.back, y0);
            KitKoy("SM_Cephe_Kose", new Vector3(W - DY, 0, -DY), new Vector3(W + 0.15f, 0, -DY), Vector3.back, y0);
            KitKoy("SM_Cephe_Kose", new Vector3(-DY, 0, D - DY), new Vector3(0.15f, 0, D - DY), Vector3.back, y0);
            KitKoy("SM_Cephe_Kose", new Vector3(W - DY, 0, D - DY), new Vector3(W + 0.15f, 0, D - DY), Vector3.back, y0);
        }
        for (int i = 0; i < 10; i++) KitKoy("SM_Cephe_Harpusta", new Vector3(i * 4, 0, D + DY), new Vector3(i * 4 + 4, 0, D + DY), Vector3.forward, y3 + 0.4f);
        for (int i = 0; i < 6; i++) KitKoy("SM_Cephe_Harpusta", new Vector3(W + DY, 0, i * 4), new Vector3(W + DY, 0, i * 4 + 4), Vector3.right, y3 + 0.4f);
        K("Sacak", 6, 3.6f, -2.5f, 18, 3.8f, 0, celik);
        K("SacakLed", 6.2f, 3.58f, -2.4f, 17.8f, 3.6f, -2.3f, ledM, false);
        // cephe tabelası: siyah kompozit pano üzerinde, panodan 8 cm öne çıkık metal levha + arkasında LED hale
        K("DisLogoPano", 10.3f, 4.55f, -0.62f, 13.7f, 7.95f, -0.5f, logoZemin, false);
        for (float x = 2f; x < W; x += 4f)   // cephe yıkama: zemine gömülü yukarı bakan dar spotlar, panel derzlerini sıyırır
        {
            K($"CepheUplight_{x}", x - 0.12f, 0, -0.9f, x + 0.12f, 0.03f, -0.66f, celik, false);
            Isik($"CepheYikama_{x}", LightType.Spot, new Vector3(x, 0.05f, -0.78f), 750, 3200, 14, false, 28).transform.rotation = Quaternion.LookRotation(new Vector3(0, 1, 0.07f));
        }
        // ---- yan (sol) cephe: çatı bandı + VANTA harfleri, dikey alüminyum lameller, yıkama ışıkları, güvenlik kameraları ----
        var bandM = Renk("CatiBandi", new Color(0.035f, 0.037f, 0.04f), 0.55f, 0.6f);
        var lamelM = Renk("Lamel", new Color(0.42f, 0.43f, 0.44f), 0.5f, 0.9f);
        K("CatiBandi_Yan", -0.65f, y3 - 0.1f, -0.65f, -0.15f, y3 + 1.6f, D + 0.65f, bandM, false);
        K("CatiBandi_On", -0.65f, y3 - 0.1f, -0.65f, W + 0.65f, y3 + 1.6f, -0.15f, bandM, false);
        K("CatiBandi_OnLed", -0.66f, y3 - 0.12f, -0.66f, W + 0.66f, y3 - 0.08f, -0.6f, ledM, false);
        K("CatiBandi_YanLed", -0.66f, y3 - 0.12f, -0.66f, -0.6f, y3 - 0.08f, D + 0.66f, ledM, false);
        VantaAmblem.CepheYazisi("YanCepheVANTA", new Vector3(-0.65f, y3 + 0.75f, D / 2), Vector3.left, 1.15f, esya);
        for (float z = 1.55f; z < D; z += 2.5f)
        {
            K($"YanUplight_{z:0.0}", -0.95f, 0, z - 0.12f, -0.7f, 0.03f, z + 0.12f, celik, false);
            Isik($"YanYikama_{z:0.0}", LightType.Spot, new Vector3(-0.8f, 0.05f, z), 650, 3200, 14, false, 26).transform.rotation = Quaternion.LookRotation(new Vector3(0.07f, 1, 0));
        }
        foreach (var (pc, yonc) in new[] { (new Vector3(-0.2f, y1 - 0.4f, -0.2f), new Vector3(-1, -0.5f, -1)), (new Vector3(-0.2f, y1 - 0.4f, D + 0.2f), new Vector3(-1, -0.5f, 1)), (new Vector3(W + 0.2f, y1 - 0.4f, -0.2f), new Vector3(1, -0.5f, -1)) })
        {
            var cam = new GameObject("GuvenlikKamerasi").transform; cam.SetParent(esya); cam.position = pc; cam.rotation = Quaternion.LookRotation(yonc.normalized);
            Yerel(cam, "Kol", new Vector3(-0.03f, -0.03f, -0.35f), new Vector3(0.03f, 0.03f, 0f), celik, false);
            Yerel(cam, "Govde", new Vector3(-0.07f, -0.07f, 0f), new Vector3(0.07f, 0.07f, 0.32f), Renk("KameraGovde", new Color(0.85f, 0.86f, 0.87f), 0.6f), false);
            Yerel(cam, "Lens", new Vector3(-0.04f, -0.04f, 0.32f), new Vector3(0.04f, 0.04f, 0.34f), camM, false);
            Yerel(cam, "IR", new Vector3(-0.01f, 0.05f, 0.325f), new Vector3(0.01f, 0.06f, 0.335f), ledKirmizi, false);
        }
        VantaAmblem.HaleliTabela("DisAmblem", new Vector3(12, 6.25f, -0.62f), Vector3.back, 3.0f, esya, 1400f, 0.08f);

        // ---- ZEMİN KAT: lobi + güvenlik ----
        K("Lobi_Tavan", 0, y1 - 0.62f, 0, 24, y1 - 0.6f, D, tavanPanel, false);
        A.Duvar("Z_GarajLobi", 'z', 24, 0, D, 0, KH, duvarBoya, IK, Kapi(4, 0, 3.6f, 3.4f), Kapi(18, 0));
        A.Duvar("Z_Kasa", 'x', 14, 24, 34, 0, KH, betonIc, 0.3f, Kapi(30, 0, 1.4f));
        A.Duvar("Z_KasaD", 'z', 34, 14, D, 0, KH, betonIc, 0.3f, Kapi(15, 0));
        K("Guvenlik_CamSol", 0.2f, 0, 7.95f, 8, 2.4f, 8.05f, buzluM, true);
        K("Guvenlik_CamSag", 16, 0, 7.95f, 23.8f, 2.4f, 8.05f, buzluM, true);
        for (int i = 0; i < 5; i++) { float x = 8.6f + i * 1.5f; K($"Turnike_{i}", x - 0.12f, 0, 7.4f, x + 0.12f, 1.05f, 8.6f, celik); K($"TurnikeLed_{i}", x - 0.13f, 1.05f, 7.45f, x + 0.13f, 1.08f, 7.6f, i == 2 ? okuyucuYesil : ledMavi, false); }
        K("Banko", 9, 0, 3.0f, 15, 1.05f, 4.0f, logoZemin); K("BankoUst", 8.9f, 1.05f, 2.9f, 15.1f, 1.1f, 4.1f, beyazUst);
        K("BankoLed", 9.02f, 0.05f, 2.96f, 14.98f, 0.08f, 2.99f, ledM, false);
        K("LogoDuvar", 5, 0, D - IK - 0.08f, 19, y1 - 0.62f, D - IK - 0.02f, ahsapCita);
        K("LogoPano", 8.5f, 1.2f, D - IK - 0.12f, 15.5f, 3.2f, D - IK - 0.08f, logoZemin, false);
        VantaAmblem.HaleliTabela("LobiAmblem", new Vector3(12, 2.2f, D - IK - 0.12f), Vector3.back, 1.8f, esya, 500f, 0.06f);
        Isik("LobiAmblemIsik", LightType.Spot, new Vector3(12, y1 - 0.75f, D - 1.4f), 700, 3500, 5, false, 45).transform.rotation = Quaternion.LookRotation(new Vector3(0, -0.6f, 0.8f));
        VantaAmblem.Pul("LobiZeminAmblem", new Vector3(12, 0.0035f, 15.5f), Vector3.up, 3.2f, esya, VantaAmblem.ZeminKakma(), Vector3.forward);   // zemine gömülü kakma (yüzeyle aynı hizada)
        for (float x = 6; x < 24; x += 6) for (float z = 12; z < D; z += 6) K($"Kolon_{x}_{z}", x - 0.2f, 0, z - 0.2f, x + 0.2f, y1 - 0.6f, z + 0.2f, celik);
        P("soyunma_banki", new Vector3(3, 0, 4), 90, 1.7f); P("soyunma_banki", new Vector3(21, 0, 4), 90, 1.7f);
        P("su_sebili", new Vector3(22.8f, 0, 22.5f), 180, 1.4f, true);
        for (float x = 3; x < 24; x += 6) LedHat($"LobiLed_{x}", x, y1 - 0.62f, 12, 18, 'z', 3200, 4000, x == 9);
        K("LobiKenarLed", 0.2f, y1 - 0.64f, 0.2f, 23.8f, y1 - 0.62f, 0.3f, ledMavi, false);

        // ---- garaj ----
        AracAmblem(Koy(ESKI + "arac/bearcat_g3/bearcat_g3.glb", new Vector3(29, 0, 6), 90, 6.2f), 0.75f);
        AracAmblem(Koy(ESKI + "arac/swat_minibus/swat_minibus.glb", new Vector3(36, 0, 6), 90, 5.6f), 0.7f);
        for (float x = 26; x < 40; x += 4.5f) LedHat($"GarajLed_{x}", x, y1 - 0.3f, 7, 10, 'z', 2800, 5000, x == 30.5f);
        Pref(VV + "VV_MilitaryCrate.prefab", new Vector3(38.5f, 0, 12.5f), 0, 1.4f);
        Pref(VV + "VV_ammo_crate.prefab", new Vector3(26.2f, 0, 12.8f), 0, 1.0f);

        // ---- silah kasası ----
        K("Kasa_Zemin", 24.2f, 0.005f, 14.2f, 33.8f, 0.01f, 23.8f, Ton(Mat("concrete_floor_worn_001", 0.3f), "KasaZemin", new Color(0.24f, 0.25f, 0.26f)), false);
        for (int i = 0; i < 3; i++) SilahDolabi($"SilahDolabi_M4_{i}", 26.4f + i * 2.4f, 0, 23.3f, 180, "M4A1");
        SilahDolabi("SilahDolabi_AK", 33.3f, 0, 19.5f, 270, "AKM");
        K("Gise_Tezgah", 28.5f, 0, 14.4f, 32.5f, 1.05f, 15.0f, logoZemin);
        for (float x = 28.5f; x <= 32.5f; x += 0.25f) K("Kafes", x - 0.01f, 1.05f, 14.68f, x + 0.01f, 3.4f, 14.72f, kafes, false);
        Pref(VV + "VV_ammo_can_small.prefab", new Vector3(25.2f, 0, 15.5f), 0, 0.45f); Pref(VV + "VV_ammobox_001.prefab", new Vector3(25.2f, 0.0f, 16.6f), 0, 0.7f);
        Pref(VV + "VV_grenades.prefab", new Vector3(29.4f, 1.05f, 14.7f), 0, 0.5f);
        LedHat("KasaLed1", 29, y1 - 0.3f, 17, 8, 'x', 2600, 5600, true); LedHat("KasaLed2", 29, y1 - 0.3f, 21, 8, 'x', 2200, 5600);
        Okuyucu("KasaOkuyucu", new Vector3(31.0f, 1.2f, 13.82f), 'x', false);

        // ---- 1. KAT ----
        K("K1_Tavan", 0, y2 - 0.62f, 0, 34, y2 - 0.6f, D, tavanPanel, false);
        A.Duvar("K1_Koridor", 'x', 9, 0, 34, y1, y2, duvarAcik, IK, Kapi(5, y1), Kapi(18, y1), Kapi(28, y1));
        A.Duvar("K1_KoridorK", 'x', 12, 0, 34, y1, y2, buzluM, 0.06f, Kapi(6, y1, 1.6f), Kapi(19, y1), Kapi(29, y1));
        A.Duvar("K1_Brifing", 'z', 14, 12, D, y1, y2, ahsapCita, IK);
        A.Duvar("K1_Techizat", 'z', 26, 12, D, y1, y2, duvarBoya, IK);
        A.Duvar("K1_D", 'z', 34, 0, D, y1, y2, duvarAcik, IK, Kapi(10, y1, 1.4f));
        A.Duvar("K1_Mutfak", 'z', 14, 0, 9, y1, y2, duvarAcik, IK);
        Okuyucu("BrifingOkuyucu", new Vector3(7.5f, y1 + 1.2f, 11.92f), 'x'); Okuyucu("TechizatOkuyucu", new Vector3(18.6f, y1 + 1.2f, 11.92f), 'x');
        Okuyucu("DelilOkuyucu", new Vector3(19.5f, y1 + 1.2f, 9.08f), 'x', false);
        K("BrifingEkranCerceve", 0.18f, y1 + 0.95f, 14.4f, 0.3f, y1 + 3.15f, 21.6f, celik, false);
        K("BrifingEkran", 0.3f, y1 + 1.0f, 14.5f, 0.33f, y1 + 3.1f, 21.5f, ekranHarita, false);
        P("toplanti_masasi", new Vector3(7.5f, y1, 18), 90, 6.0f);
        P("sorusturma_panosu", new Vector3(13.75f, y1 + 0.9f, 18), 90, 2.4f, false, false);
        for (float x = 3; x < 13; x += 3) LedHat($"BrifLed_{x}", x, y2 - 0.62f, 18, 8, 'z', 1600, 3500, x == 6);
        for (int i = 0; i < 8; i++) P("soyunma_odasi", new Vector3(14.9f + i * 1.35f, y1, D - IK - 0.55f), 180, 1.9f, true);
        P("soyunma_banki", new Vector3(20f, y1, 18.2f), 0, 1.7f);
        Koy(ESKI + "ekipman/balistik_kalkan/balistik_kalkan.glb", new Vector3(25.2f, y1, 15f), 270, 1.2f, true);
        for (float x = 16; x < 26; x += 4.5f) LedHat($"TecLed_{x}", x, y2 - 0.62f, 18, 8, 'z', 1800, 5000);
        for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) Konsol($"AnalizKonsol_{i}_{j}", 28.5f + i * 3.5f, y1, 15f + j * 4.5f, 180);
        LedHat("AnalizLed", 30, y2 - 0.62f, 18, 8, 'z', 1400, 4500);
        for (float x = 3; x < 34; x += 6) LedHat($"K1Kor_{x}", x, y2 - 0.62f, 10.5f, 2.2f, 'z', 700, 4000);
        K("Tezgah", 0.4f, y1, 1, 1.05f, y1 + 0.92f, 8, logoZemin); K("TezgahUst", 0.35f, y1 + 0.92f, 0.95f, 1.1f, y1 + 0.96f, 8.05f, beyazUst);
        P("su_sebili", new Vector3(12.8f, y1, 1.2f), 0, 1.4f, true);
        LedHat("MutfakLed", 7, y2 - 0.62f, 4.5f, 6, 'x', 1500, 3200);
        for (int i = 0; i < 4; i++)
        {
            float x = 16f + i * 4.5f; K($"DelilRaf_{i}", x, y1, 1.0f, x + 3.2f, y1 + 0.05f, 1.6f, kafes);
            for (int r = 0; r < 4; r++) K($"DelilRafKat_{i}_{r}", x, y1 + 0.3f + r * 0.5f, 0.95f, x + 3.2f, y1 + 0.33f + r * 0.5f, 1.65f, kafes, false);
            foreach (var dx in new[] { 0f, 3.15f }) K($"DelilRafDik_{i}_{dx}", x + dx, y1, 0.95f, x + dx + 0.05f, y1 + 2.2f, 1.65f, kafes, false);
            Koy(ESKI + "ekipman/delil_torbasi/delil_torbasi.glb", new Vector3(x + 0.8f, y1 + 0.83f, 1.3f), 0, 0.35f, false, false);
            Koy(ESKI + "ekipman/delil_torbasi/delil_torbasi.glb", new Vector3(x + 2.1f, y1 + 1.33f, 1.3f), 30, 0.35f, false, false);
        }
        LedHat("DelilLed", 24, y2 - 0.62f, 4.5f, 16, 'x', 1600, 5200);

        // ---- 2. KAT ----
        K("K2_Tavan", 0, y3 - 0.42f, 0, 34, y3 - 0.4f, D, tavanPanel, false);
        A.Duvar("K2_Koridor", 'x', 9, 0, 34, y2, y3, duvarAcik, IK, Kapi(26, y2), Kapi(8, y2, 1.6f));
        A.Duvar("K2_Ops", 'z', 20, 9, D, y2, y3, camM, 0.06f, Kapi(11, y2, 1.2f));
        A.Duvar("K2_Kenan", 'z', 30, 9, D, y2, y3, duvarBoya, IK, Kapi(11, y2));
        A.Duvar("K2_Sunucu", 'z', 20, 0, 9, y2, y3, betonIc, IK);
        A.Duvar("K2_D", 'z', 34, 0, D, y2, y3, duvarAcik, IK, Kapi(10, y2, 1.4f));
        Okuyucu("OpsOkuyucu", new Vector3(10.0f, y2 + 1.2f, 9.08f), 'x'); Okuyucu("SunucuOkuyucu", new Vector3(27.5f, y2 + 1.2f, 8.92f), 'x', false);
        VideoDuvar("VideoDuvar", 0.3f, y2 + 0.6f, 10.5f, 22.5f, 8, 3, 3.0f);
        // video duvarı: ortadaki 2×2 panel amblemi ekran görüntüsü olarak gösterir (panelin önüne değil, panelin yüzüne)
        foreach (var t in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Select(r => r.transform)) if (t.name.StartsWith("VideoDuvar_3_1") || t.name.StartsWith("VideoDuvar_4_1") || t.name.StartsWith("VideoDuvar_3_2") || t.name.StartsWith("VideoDuvar_4_2")) t.GetComponent<MeshRenderer>().sharedMaterial = ekranM;
        VantaAmblem.Pul("VideoDuvarAmblem", new Vector3(0.302f + 0.03f, y2 + 0.6f + 1.5f, 16.5f), Vector3.right, 1.95f, esya, VantaAmblem.Ekran());
        for (int sira = 0; sira < 3; sira++)
        {
            float x = 4.5f + sira * 4.2f, yy = y2 + sira * 0.25f;
            if (sira > 0) K($"Kademe_{sira}", x - 1.2f, y2, 10.2f, x + 2.2f, yy, 23.6f, karoHali);
            for (int k = 0; k < 4; k++) Konsol($"OpsKonsol_{sira}_{k}", x, yy, 12f + k * 3.2f, 270);
        }
        K("Supervizor", 17.2f, y2, 13, 19.6f, y2 + 0.5f, 20, karoHali); Konsol("SupervizorKonsol", 18f, y2 + 0.5f, 16.5f, 270);
        for (float z = 11; z < 24; z += 4) K($"OpsLed_{z}", 2, y3 - 0.44f, z - 0.05f, 19, y3 - 0.42f, z + 0.05f, ledM, false);
        Isik("OpsGenel1", LightType.Spot, new Vector3(10, y3 - 0.5f, 13), 1800, 4500, 10, false, 150);
        Isik("OpsGenel2", LightType.Spot, new Vector3(10, y3 - 0.5f, 20), 1800, 4500, 10, true, 150);
        K("OpsKenarLed", 0.2f, y3 - 0.45f, 9.2f, 19.8f, y3 - 0.43f, 9.3f, ledMavi, false);
        P("ofis_esyalari", new Vector3(25.5f, y2, 20.5f), 180, 2.9f);
        K("KenanVurgu", 29.75f, y2 + 0.4f, 14, 29.82f, y3 - 0.8f, 14.08f, kirmizi, false);
        K("KenanAkustik", 29.78f, y2, 15, 29.84f, y3 - 0.42f, 23.5f, ahsapCita, false);
        Isik("KenanMasa", LightType.Spot, new Vector3(25.5f, y3 - 0.5f, 20.5f), 1300, 3000, 8, true, 70);
        LedHat("KenanLed", 25, y3 - 0.42f, 13, 6, 'x', 900, 3500);
        for (int i = 0; i < 6; i++) { P("sunucu_kabini", new Vector3(22f + i * 1.5f, y2, 2.0f), 0, 2.0f, true); P("sunucu_kabini", new Vector3(22f + i * 1.5f, y2, 6.6f), 180, 2.0f, true); }
        K("SunucuKablo", 21, y3 - 0.9f, 1.6f, 31, y3 - 0.86f, 2.4f, kafes, false); K("SunucuKablo2", 21, y3 - 0.9f, 6.2f, 31, y3 - 0.86f, 7.0f, kafes, false);
        K("SunucuZeminLed", 21, y2 + 0.01f, 4.2f, 31, y2 + 0.02f, 4.4f, ledMavi, false);
        Isik("SunucuMavi", LightType.Point, new Vector3(26, y3 - 0.8f, 4.3f), 900, 9000, 9, false, 0, new Color(0.45f, 0.65f, 1f));
        for (float x = 3; x < 34; x += 6) LedHat($"K2Kor_{x}", x, y3 - 0.42f, 4.5f, 2.2f, 'z', 600, 4200);

        // ---- merdiven ----
        var basamak = Renk("Basamak", new Color(0.12f, 0.12f, 0.13f), 0.35f, 0.3f);
        Merdiven("Merd_Z1", 34.3f, 37f, 14.2f, 23.0f, 0, y1, basamak); K("Sahanlik1", 34.3f, y1 - 0.3f, 23f, 39.7f, y1, 23.8f, basamak);
        { int n = Mathf.RoundToInt(KH / 0.175f); float dz = (23f - 14.2f) / n, dy = KH / n; for (int i = 0; i < n; i++) K($"Merd_12_{i}", 37f, y1, 23f - (i + 1) * dz, 39.7f, y1 + (i + 1) * dy, 23f - i * dz, basamak); }
        K("Sahanlik2", 34.3f, y2 - 0.3f, 13.4f, 39.7f, y2, 14.2f, basamak);
        Merdiven("Merd_2C", 34.3f, 37f, 14.2f, 23.0f, y2, y3 - 0.4f, basamak);
        K("Korkuluk", 36.97f, 0, 14.2f, 37.03f, y3 - 0.4f, 23f, buzluM);
        for (int k = 0; k < 3; k++) K($"MerdLed_{k}", 34.32f, k * KH + 0.1f, 14.2f, 34.36f, k * KH + 0.14f, 23f, ledM, false);
        Isik("Merdiven", LightType.Point, new Vector3(37, y2 + 1.5f, 18), 900, 4000, 12);

        // ---- dış ışıklar ----
        Isik("SacakIsik", LightType.Spot, new Vector3(12, 3.5f, -1.2f), 3000, 4000, 8, true, 120);
        var ay = new GameObject("Ay").AddComponent<Light>(); ay.gameObject.AddComponent<HDAdditionalLightData>(); ay.transform.SetParent(isik);
        ay.type = LightType.Directional; ay.lightUnit = LightUnit.Lux; ay.intensity = 130000f; ay.useColorTemperature = false; ay.color = Color.white;   // güneş: fiziksel gökyüzü atmosferden geçirip turuncuya boyar
        ay.shadows = LightShadows.Soft; ay.transform.rotation = Quaternion.Euler(2.5f, 75f, 0f); ay.name = "Gunes"; var ghd = ay.GetComponent<HDAdditionalLightData>(); ghd.interactsWithSky = true; ghd.angularDiameter = 0.53f;   // akşam: ufkun 2,5° üstünde, batıdan (ön cepheyi yalayarak)

        // ---- profil ----
        if (!File.Exists(PROFIL)) AssetDatabase.CopyAsset(KOK + "/Settings/BaskinProfil.asset", PROFIL);
        var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PROFIL);
        if (prof.TryGet<BodycamSikistirma>(out var bs)) bs.active = false;
        // gökyüzü: fotoğraf değil, fiziksel atmosfer (Rayleigh/Mie) + hacimsel bulutlar; arka plan derinliği 3D şehir siluetinden gelir
        if (prof.TryGet<HDRISky>(out var eskiSky)) eskiSky.active = false;
        var pbs = IsikGercekci.Bilesen<PhysicallyBasedSky>(prof);
        pbs.active = true;
        pbs.aerosolDensity.Override(0.035f); pbs.aerosolTint.Override(new Color(0.95f, 0.88f, 0.8f));   // liman puslu: Mie saçılması (turuncu ufuk)
        var ve = IsikGercekci.Bilesen<VisualEnvironment>(prof); ve.skyType.Override((int)SkyType.PhysicallyBased); ve.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
        var bulut = IsikGercekci.Bilesen<VolumetricClouds>(prof); bulut.enable.Override(true); bulut.cloudPreset = VolumetricClouds.CloudPresets.Sparse;
        var sis = IsikGercekci.Bilesen<Fog>(prof); sis.enabled.Override(true); sis.enableVolumetricFog.Override(true); sis.meanFreePath.Override(180f); sis.maximumHeight.Override(30f); sis.albedo.Override(new Color(0.75f, 0.8f, 0.9f));
        if (prof.TryGet<Exposure>(out var poz)) { poz.mode.Override(ExposureMode.AutomaticHistogram); poz.limitMin.Override(-1f); poz.limitMax.Override(14f); poz.compensation.Override(0.2f); poz.histogramPercentages.Override(new Vector2(50, 96)); poz.adaptationSpeedDarkToLight.Override(3f); poz.adaptationSpeedLightToDark.Override(1.2f); }
        // araştırma (HDRP aydınlatma rehberi, gece/akşam sahneleri): ışık sekmesi (SSGI), yansıma (SSR), temas gölgeleri, kontrollü bloom, ACES
        var ssgi = IsikGercekci.Bilesen<GlobalIllumination>(prof); ssgi.enable.Override(true);   // pişirme çöktüğü için gerçek zamanlı dolaylı ışık: tavana/duvara sekme
        var ssr = IsikGercekci.Bilesen<ScreenSpaceReflection>(prof); ssr.enabled.Override(true);   // ıslak asfalt, cilalı zemin, cam
        var temas = IsikGercekci.Bilesen<ContactShadows>(prof); temas.enable.Override(true); temas.length.Override(0.25f);
        var ao = IsikGercekci.Bilesen<ScreenSpaceAmbientOcclusion>(prof); ao.intensity.Override(1.2f); ao.radius.Override(1.5f);
        var blm = IsikGercekci.Bilesen<Bloom>(prof); blm.intensity.Override(0.18f); blm.scatter.Override(0.65f); blm.threshold.Override(1f);
        var ton = IsikGercekci.Bilesen<Tonemapping>(prof); ton.mode.Override(TonemappingMode.ACES);
        var renkA = IsikGercekci.Bilesen<ColorAdjustments>(prof); renkA.contrast.Override(8f); renkA.saturation.Override(4f);
        EditorUtility.SetDirty(prof); AssetDatabase.SaveAssets();
        IsikGercekci.DisMekan = false;

        Operatorler(y1);
        var oyuncu = A.OyuncuKur(new Vector3(12, 0, 1.5f), 0, PROFIL);
        foreach (var hd in oyuncu.GetComponentsInChildren<HDAdditionalCameraData>(true)) { hd.stopNaNs = true; SsgiAc(hd); }
        var fener = GameObject.Find("Fener"); if (fener) fener.GetComponent<Light>().enabled = false;

        Directory.CreateDirectory(Path.GetDirectoryName(SAHNE));
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), SAHNE);
        Debug.Log($"PIER9 kuruldu eksik={eksik.Count} {string.Join(",", eksik)}");
    }

    public static void GoruntuleCik() { Goruntule(); if (Application.isBatchMode) EditorApplication.Exit(0); }
    static bool yalnizAmblem;
    /// <summary>Kur + yalnız amblem bakışları (17–23, uzak/yakın): hızlı denetim.</summary>
    public static void KurAmblemGoruntule() { yalnizAmblem = true; Kur(); Goruntule(); if (Application.isBatchMode) EditorApplication.Exit(0); }
    public static void KurGoruntule() { Kur(); Goruntule(); if (Application.isBatchMode) EditorApplication.Exit(0); }
    /// <summary>Kur → APV pişir → kaydet → yeniden aç → görüntüle (pişirme sonrası ilk render çökmesine karşı).</summary>
    public static void KurPisirGoruntule()
    {
        Kur();
        EditorSceneManager.OpenScene(SAHNE, OpenSceneMode.Single);
        MetroKurucu.ApvPisir();
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(SAHNE, OpenSceneMode.Single);
        Goruntule();
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    /// <summary>Teşhis: kayıtlı sahnede özellikleri tek tek kapatıp aynı bakışı çizer (siyah/bozuk görüntünün kaynağı).</summary>
    public static void Teshis()
    {
        EditorSceneManager.OpenScene(SAHNE, OpenSceneMode.Single); ShaderUtil.allowAsyncCompilation = false;
        Directory.CreateDirectory("Logs/teshis");
        var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PROFIL);
        var cam = AssetDatabase.LoadAssetAtPath<Material>($"{KOK}/Malzemeler/Vanta_CamSaydam.mat");
        var g = new GameObject("TeshisKamera"); var kam = g.AddComponent<Camera>(); kam.fieldOfView = 72; var hd = g.AddComponent<HDAdditionalCameraData>(); hd.stopNaNs = true; SsgiAc(hd);
        var rt = new RenderTexture(640, 360, 24, RenderTextureFormat.ARGB32); kam.targetTexture = rt; var tex = new Texture2D(640, 360, TextureFormat.RGB24, false);
        void Kapat<T>() where T : VolumeComponent { if (prof.TryGet<T>(out var c)) c.active = false; }
        void Ciz(string ad)
        {
            foreach (var (bak, p, h) in new[] { ("dis", new Vector3(20, 3.5f, -26), new Vector3(16, 5, 0)), ("lobi", new Vector3(12, 1.7f, 9.2f), new Vector3(12, 2.2f, D)) })
            {
                kam.transform.position = p; kam.transform.LookAt(h);
                for (int i = 0; i < 10; i++) kam.Render();
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 640, 360), 0, 0); tex.Apply(); RenderTexture.active = null;
                File.WriteAllBytes($"Logs/teshis/{ad}_{bak}.png", tex.EncodeToPNG());
            }
            Debug.Log("TESHIS " + ad);
        }
        Ciz("0_hepsi");
        Kapat<GlobalIllumination>(); Ciz("1_ssgi_yok");
        Kapat<VolumetricClouds>(); Ciz("2_bulut_yok");
        if (cam) { cam.SetFloat("_SurfaceType", 0f); HDMaterial.ValidateMaterial(cam); } Ciz("3_cam_opak");
        Kapat<ScreenSpaceReflection>(); Ciz("4_ssr_yok");
        var ve = prof.TryGet<VisualEnvironment>(out var v) ? v : null; if (ve) ve.skyType.Override((int)SkyType.Gradient); Ciz("5_gok_gradyan");
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    public static void Goruntule()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != SAHNE) EditorSceneManager.OpenScene(SAHNE, OpenSceneMode.Single);
        ShaderUtil.allowAsyncCompilation = false;
        Directory.CreateDirectory("Logs/pier9");
        var oy = GameObject.Find("Oyuncu"); var oyKam = oy ? oy.GetComponentInChildren<Camera>() : null; if (oyKam) oyKam.enabled = false;
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => oy && r.transform.IsChildOf(oy.transform))) r.enabled = false;
        var g = new GameObject("DenetimKamera"); var kam = g.AddComponent<Camera>(); kam.fieldOfView = 72; kam.nearClipPlane = 0.05f; var dhd = g.AddComponent<HDAdditionalCameraData>(); dhd.stopNaNs = true; SsgiAc(dhd);
        float y1 = KH, y2 = 2 * KH;
        var bak = new (string ad, Vector3 p, Vector3 h)[]
        {
            ("01_dis_sokak", new Vector3(-8, 2.5f, -14), new Vector3(18, 5, 6)),
            ("02_dis_rihtim", new Vector3(50, 4, D + 18), new Vector3(20, 5, D)),
            ("03_lobi_giris", new Vector3(12, 1.7f, 1.2f), new Vector3(12, 1.6f, 20)),
            ("04_lobi_logo", new Vector3(12, 1.7f, 12), new Vector3(12, 2.2f, D)),
            ("05_garaj", new Vector3(25, 1.8f, 1.5f), new Vector3(36, 1, 10)),
            ("06_silah_kasasi", new Vector3(30.5f, 1.7f, 15.4f), new Vector3(28, 1.2f, 23)),
            ("07_brifing", new Vector3(12.5f, y1 + 1.7f, 13), new Vector3(1, y1 + 1.6f, 18)),
            ("08_techizat", new Vector3(15, y1 + 1.7f, 13), new Vector3(22, y1 + 1.2f, D)),
            ("09_koridor1", new Vector3(1, y1 + 1.7f, 10.5f), new Vector3(33, y1 + 1.5f, 10.5f)),
            ("10_delil", new Vector3(15, y1 + 1.7f, 7.5f), new Vector3(30, y1 + 1.2f, 1)),
            ("11_operasyon", new Vector3(18.5f, y2 + 2.0f, 21.5f), new Vector3(1, y2 + 2.0f, 15)),
            ("12_operasyon2", new Vector3(14, y2 + 1.7f, 10.5f), new Vector3(1, y2 + 2.0f, 20)),
            ("13_direktor", new Vector3(21, y2 + 1.7f, 13), new Vector3(28, y2 + 1, 21)),
            ("14_sunucu", new Vector3(21, y2 + 1.7f, 4.3f), new Vector3(33, y2 + 1, 4.3f)),
            ("15_analiz", new Vector3(27, y1 + 1.7f, 13), new Vector3(33, y1 + 1, 21)),
            ("20a_cephe_uzak", new Vector3(20, 3.5f, -26), new Vector3(16, 5, 0)),
            ("20b_cephe_tabela_yakin", new Vector3(13.2f, 5.6f, -3.2f), new Vector3(12, 6.25f, 0)),
            ("21a_lobi_tabela_uzak", new Vector3(12, 1.7f, 9.2f), new Vector3(12, 2.2f, D)),
            ("21b_lobi_tabela_yakin", new Vector3(12.9f, 2.0f, 21.4f), new Vector3(12, 2.2f, D)),
            ("22a_zemin_kakma_uzak", new Vector3(12, 1.7f, 9.0f), new Vector3(12, 0, 15.5f)),
            ("22b_zemin_kakma_yakin", new Vector3(12, 1.3f, 13.4f), new Vector3(12, 0, 15.5f)),
            ("23a_video_duvar_uzak", new Vector3(18.5f, y2 + 2.0f, 16.5f), new Vector3(0.3f, y2 + 2.0f, 16.5f)),
            ("23b_video_duvar_yakin", new Vector3(3.2f, y2 + 2.0f, 16.0f), new Vector3(0.3f, y2 + 2.1f, 16.5f)),
            ("24a_yan_cephe_uzak", new Vector3(-24, 3.5f, -14), new Vector3(0, 7, 12)),
            ("24b_yan_cephe_yazi_yakin", new Vector3(-7, 10.5f, 5), new Vector3(0, 13.3f, 12)),
            ("16_merdiven", new Vector3(35.5f, 1.7f, 14.8f), new Vector3(35.5f, y1, 23)),
        };
        var liste = bak.ToList();
        var arma = GameObject.Find("Operatorler")?.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Arma_Sol");
        if (arma) { var n = -arma.forward; liste.Add(("17b_kol_armasi_yakin", arma.position + n * 0.38f + Vector3.up * 0.05f, arma.position)); liste.Add(("17a_kol_armasi_uzak", arma.position + n * 1.6f + Vector3.up * 0.1f, arma.position + Vector3.down * 0.5f)); }
        var aracA = GameObject.Find("AracAmblem"); if (aracA) { var f = aracA.transform.forward; liste.Add(("19b_arac_folyo_yakin", aracA.transform.position + f * 0.13f - f * 1.4f + Vector3.up * 0.15f, aracA.transform.position + f * 0.12f)); liste.Add(("19a_arac_folyo_uzak", aracA.transform.position - f * 6.5f + Vector3.up * 1.2f + Vector3.right * 2f, aracA.transform.position)); }
        if (yalnizAmblem) liste = liste.Where(v => string.CompareOrdinal(v.ad, "17") >= 0 && string.CompareOrdinal(v.ad, "25") < 0).ToList();
        bak = liste.ToArray();
        // Teşhis (4 Aralık): yazılımsal Vulkan'da (lavapipe) hacimsel bulut = siyah kare, saydam cam = renkli bozuk piksel.
        // Oyuncunun ekran kartında ikisi de açık kalır; yalnız bu önizleme çiziminde geçici olarak kapatılır (kaydedilmez).
        bool yazilimGpu = SystemInfo.graphicsDeviceName.ToLowerInvariant().Contains("llvmpipe") || SystemInfo.graphicsDeviceName.ToLowerInvariant().Contains("lavapipe");
        var onProf = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PROFIL); VolumetricClouds onBulut = null; Material onCam = AssetDatabase.LoadAssetAtPath<Material>($"{KOK}/Malzemeler/Vanta_CamSaydam.mat");
        if (yazilimGpu)
        {
            if (onProf && onProf.TryGet(out onBulut)) onBulut.active = false;
            if (onCam) { onCam.SetFloat("_SurfaceType", 0f); onCam.SetColor("_BaseColor", new Color(0.03f, 0.04f, 0.05f, 1f)); HDMaterial.ValidateMaterial(onCam); }
            Debug.Log("ONIZLEME yazılımsal GPU: bulut ve saydam cam bu çizimde kapalı (" + SystemInfo.graphicsDeviceName + ")");
        }
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32); kam.targetTexture = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        foreach (var (ad, p, h) in bak)
        {
            kam.transform.position = p; kam.transform.LookAt(h);
            for (int i = 0; i < 24; i++) kam.Render();
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply(); RenderTexture.active = null;
            File.WriteAllBytes($"Logs/pier9/{ad}.png", tex.EncodeToPNG());
        }
        Object.DestroyImmediate(g); if (oyKam) oyKam.enabled = true;
        if (yazilimGpu)   // oyun ayarlarını geri yükle
        {
            if (onBulut) onBulut.active = true;
            if (onCam) { Cam(); }
        }
        Debug.Log("TAMAM pier9 görüntü " + bak.Length);
    }
}
