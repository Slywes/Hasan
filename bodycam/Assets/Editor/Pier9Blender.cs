using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using A = AtolyeKurucu;

// VANTA — Pier 9, Blender'dan gelen sahneler (Araclar/vanta_kit/*.py → DISA=… GLB → Assets/Fab/Vanta/pier9_blender/).
// Blender (x, y, z-yukarı) → glTF (Y-yukarı) → glTFast → Unity (x, y-yukarı, z). Konumlar bina planına göre (m).
//  · Pier9_Ic  : oynanabilir iç mekân — lobi, operasyon merkezi, brifing, cephanelik, Kenan'ın ofisi, sunucu odası
//  · Pier9_Dis : sinematik dış görünüm — bina, kampüs, araçlar, rıhtım, şehir
public static class Pier9Blender
{
    const string G = "Assets/Fab/Vanta/pier9_blender/";
    public const string SAHNE_IC = "Assets/Vanta/Scenes/Pier9_Ic.unity", SAHNE_DIS = "Assets/Vanta/Scenes/Pier9_Dis.unity";
    const float KH = 4.2f;

    // (dosya, bina planındaki ofset: Blender yerel x → +ox, Blender yerel y → +oz, kat yüksekliği → oy)
    static readonly (string dosya, Vector3 ofset)[] IC = {
        ("lobi.glb", new Vector3(0, 0, 0)),
        ("ops.glb", new Vector3(0, 2 * KH, 0)),
        ("oda_brifing.glb", new Vector3(24, KH, 14)),
        ("oda_cephanelik.glb", new Vector3(26, 0, 14.5f)),
        ("oda_kenan.glb", new Vector3(22, 2 * KH, 16)),
        ("oda_sunucu.glb", new Vector3(22, 2 * KH, 1)),
    };

    static GameObject Yerlestir(string dosya, Vector3 ofset, Transform ebeveyn)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(G + dosya);
        if (!src) { Debug.LogError("HATA GLB yok " + G + dosya); return null; }
        var g = (GameObject)Object.Instantiate(src, ebeveyn); g.name = Path.GetFileNameWithoutExtension(dosya);
        // glTFast içe aktarımı Blender (x, y) → Unity (−x, −z) veriyor (Y ekseni etrafında 180°; ayna değil) → karşı dönüş
        g.transform.SetPositionAndRotation(ofset, Quaternion.Euler(0, 180, 0));
        foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!mf.sharedMesh) continue;
            var b = mf.sharedMesh.bounds.size;
            if (b.magnitude > 0.3f && !mf.gameObject.GetComponent<Collider>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            mf.gameObject.isStatic = true;
        }
        foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
        var rs = g.GetComponentsInChildren<Renderer>(); var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
        Debug.Log($"PIER9B {dosya} sınır min={bb.min} max={bb.max} renderer={rs.Length}");
        return g;
    }

    static Light Isik(Transform e, string ad, LightType tip, Vector3 p, float lumen, float kelvin, float menzil, Vector3? yon = null, float aci = 0f, bool golge = false)
    {
        var l = A.Isik(ad, tip, p, Vector3.zero, lumen, kelvin, menzil, golge); l.transform.SetParent(e, true);
        if (yon.HasValue) l.transform.rotation = Quaternion.LookRotation(yon.Value);
        if (tip == LightType.Spot && aci > 0) { l.spotAngle = aci; l.innerSpotAngle = aci * 0.6f; }
        return l;
    }

    static void Profil(bool dis)
    {
        string yol = dis ? Pier9Kurucu.PROFIL : "Assets/Bodycam/Settings/VantaIcProfil.asset";
        if (!dis && !File.Exists(yol)) AssetDatabase.CopyAsset(Pier9Kurucu.PROFIL, yol);
        var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(yol);
        if (!dis)
        {   // iç mekân: gökyüzü yalnız camdan; pozlama iç mekâna göre, sis kapalı
            if (prof.TryGet<Fog>(out var f)) f.enabled.Override(false);
            if (prof.TryGet<VolumetricClouds>(out var vc)) vc.active = false;   // iç mekânda bulut gerekmez (ve lavapipe'ta siyah kare yapar)
            if (prof.TryGet<Exposure>(out var e)) { e.mode.Override(ExposureMode.AutomaticHistogram); e.limitMin.Override(2f); e.limitMax.Override(9f); e.compensation.Override(0.0f); }
            EditorUtility.SetDirty(prof); AssetDatabase.SaveAssets();
        }
        var v = new GameObject("GlobalVolume").AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = prof;
    }

    [MenuItem("VANTA/Pier 9 (Blender) İç Kur")]
    public static void KurIc()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        A.kok = new GameObject("Mekan").transform; A.isiklar = new GameObject("Isiklar").transform; A.esyalar = new GameObject("Esyalar").transform;
        foreach (var (d, o) in IC) Yerlestir(d, o, A.kok);
        var I = A.isiklar;
        // lobi: atriyum + logo duvarı + anma duvarı
        for (int i = 0; i < 3; i++) Isik(I, $"LobiAsili{i}", LightType.Point, new Vector3(12, 6.6f, 3 + i * 4), 6000, 4200, 16);
        Isik(I, "LogoYikama", LightType.Spot, new Vector3(12, 8.2f, 13), 9000, 3500, 14, new Vector3(0, -1, 0.45f), 60, true);
        Isik(I, "AnmaSpot", LightType.Spot, new Vector3(2.5f, 8.2f, 5.9f), 4000, 3800, 12, new Vector3(-0.55f, -1, 0), 40, true);
        // operasyon merkezi: doğrusal LED sıraları + video duvarı yansıması
        for (float x = 3; x < 20; x += 4) Isik(I, $"OpsLed{x}", LightType.Point, new Vector3(x, 2 * KH + 3.7f, 16.5f), 3500, 4500, 10);
        Isik(I, "VideoDuvar", LightType.Spot, new Vector3(0.8f, 2 * KH + 2.3f, 16.5f), 5000, 8500, 14, Vector3.right, 120);
        // odalar
        Isik(I, "Brifing", LightType.Point, new Vector3(31, KH + 3.3f, 19), 6000, 4000, 12);
        Isik(I, "Cephanelik", LightType.Point, new Vector3(32, 3.1f, 19), 6000, 5500, 12, null, 0, true);
        Isik(I, "Kenan", LightType.Spot, new Vector3(26, 2 * KH + 3.2f, 20), 3000, 3200, 8, Vector3.down, 80, true);
        Isik(I, "Sunucu", LightType.Point, new Vector3(29, 2 * KH + 2.9f, 4.5f), 3000, 9000, 10);
        // Blender'daki gibi geniş yumuşak tavan ışıkları (HDRP dikdörtgen alan ışığı), aşağı bakar
        void Alan(string ad, Vector3 p, float en, float boy, float lumen, float kelvin)
        {
            var g = new GameObject(ad); g.transform.SetParent(I, false); g.transform.position = p; g.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            var l = g.AddComponent<Light>(); g.AddComponent<HDAdditionalLightData>(); l.type = LightType.Rectangle; l.areaSize = new Vector2(en, boy);
            l.lightUnit = LightUnit.Lumen; l.intensity = lumen * 0.35f; l.useColorTemperature = true; l.colorTemperature = kelvin; l.range = 18f; l.shadows = LightShadows.None;
        }
        for (int i = 0; i < 3; i++) Alan($"LobiTavan{i}", new Vector3(12, 6.7f, 3 + i * 4), 20, 1.2f, 30000, 4000);
        Alan("LobiGaleri", new Vector3(20.5f, 8.2f, 9), 6, 12, 15000, 4000);
        for (float x = 3; x < 20; x += 4) Alan($"OpsTavan{x}", new Vector3(x, 2 * KH + 3.65f, 16.5f), 0.6f, 13, 9000, 4500);
        Alan("BrifingTavan", new Vector3(31, KH + 3.45f, 19), 12, 7, 26000, 4000);
        Alan("CephanelikTavan", new Vector3(32, 3.3f, 19), 10, 7, 30000, 5500);
        Alan("KenanTavan", new Vector3(26, 2 * KH + 3.3f, 19), 6, 4, 9000, 3300);
        Alan("SunucuTavan", new Vector3(29, 2 * KH + 3.1f, 4.5f), 12, 2, 10000, 8000);
        Profil(false);
        var oy = A.OyuncuKur(new Vector3(12, 0, 1.5f), 0, "Assets/Bodycam/Settings/VantaIcProfil.asset");
        foreach (var hd in oy.GetComponentsInChildren<HDAdditionalCameraData>(true)) hd.stopNaNs = true;
        Directory.CreateDirectory(Path.GetDirectoryName(SAHNE_IC));
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), SAHNE_IC);
        Debug.Log("PIER9B iç sahne kuruldu");
    }

    [MenuItem("VANTA/Pier 9 (Blender) Dış Kur")]
    public static void KurDis()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        A.kok = new GameObject("Mekan").transform; A.isiklar = new GameObject("Isiklar").transform; A.esyalar = new GameObject("Esyalar").transform;
        Yerlestir("dis.glb", Vector3.zero, A.kok);
        var gun = new GameObject("Gunes").AddComponent<Light>(); gun.gameObject.AddComponent<HDAdditionalLightData>(); gun.type = LightType.Directional;
        gun.lightUnit = LightUnit.Lux; gun.intensity = 4f; gun.useColorTemperature = true; gun.colorTemperature = 9500; gun.transform.rotation = Quaternion.Euler(12, 235, 0);
        Profil(true);
        Directory.CreateDirectory(Path.GetDirectoryName(SAHNE_DIS));
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), SAHNE_DIS);
        Debug.Log("PIER9B dış sahne kuruldu");
    }

    /// <summary>Önizleme: iç sahneden altı açı (lavapipe'ta bulut/saydam cam devre dışı bırakılır).</summary>
    public static void IcGoruntule()
    {
        EditorSceneManager.OpenScene(SAHNE_IC, OpenSceneMode.Single); ShaderUtil.allowAsyncCompilation = false;
        Directory.CreateDirectory("Logs/pier9b");
        var oy = GameObject.Find("Oyuncu"); var ok_ = oy ? oy.GetComponentInChildren<Camera>() : null; if (ok_) ok_.enabled = false;
        if (oy) foreach (var r in oy.GetComponentsInChildren<Renderer>()) r.enabled = false;
        var g = new GameObject("K"); var kam = g.AddComponent<Camera>(); kam.fieldOfView = 70; kam.nearClipPlane = 0.05f; var hd = g.AddComponent<HDAdditionalCameraData>(); hd.stopNaNs = true;
        var bak = new (string ad, Vector3 p, Vector3 h)[] {
            ("1_lobi_giris", new Vector3(12, 1.7f, 0.8f), new Vector3(12, 3, 16)),
            ("2_lobi_galeri", new Vector3(22.5f, 5.9f, 2.6f), new Vector3(6, 1.4f, 12.5f)),
            ("3_ops_genel", new Vector3(19.4f, 2 * KH + 2.35f, 22.6f), new Vector3(0, 2 * KH + 2, 15.8f)),
            ("4_brifing", new Vector3(24.8f, KH + 2.6f, 14.6f), new Vector3(37, KH + 1.5f, 19.5f)),
            ("5_cephanelik", new Vector3(27.2f, 2.4f, 15), new Vector3(34, 1.2f, 22.9f)),
            ("6_kenan", new Vector3(22.7f, 2 * KH + 1.75f, 16.5f), new Vector3(27.6f, 2 * KH + 1.4f, 21.9f)),
        };
        // lavapipe: saydam malzemeler bozuk piksel → önizlemede opak koyu cam (sahne kaydedilmez)
        if (SystemInfo.graphicsDeviceName.ToLowerInvariant().Contains("llvmpipe") || SystemInfo.graphicsDeviceName.ToLowerInvariant().Contains("lavapipe"))
        {
            var opak = new Material(Shader.Find("HDRP/Lit")); opak.SetColor("_BaseColor", new Color(0.03f, 0.04f, 0.05f)); opak.SetFloat("_Smoothness", 0.95f);
            int n = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var ms = r.sharedMaterials; bool d = false;
                for (int i = 0; i < ms.Length; i++)
                    if (ms[i] && (ms[i].name.StartsWith("Cam") || ms[i].name.StartsWith("Buzlu") || ms[i].name.ToLowerInvariant().Contains("glass"))) { ms[i] = opak; d = true; n++; }   // yalnız cam (logo/yazı kesik kenarlı, dokunulmaz)
                if (d) r.sharedMaterials = ms;
            }
            Debug.Log("ONIZLEME saydam → opak: " + n);
        }
        var rt = new RenderTexture(1280, 720, 24); kam.targetTexture = rt; var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        foreach (var (ad, p, h) in bak)
        {
            kam.transform.position = p; kam.transform.LookAt(h);
            for (int i = 0; i < 16; i++) kam.Render();
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); RenderTexture.active = null;
            File.WriteAllBytes($"Logs/pier9b/{ad}.png", tex.EncodeToPNG());
        }
        Debug.Log("TAMAM pier9b görüntü " + bak.Length);
    }
    public static void KurIcGoruntule() { KurIc(); IcGoruntule(); if (Application.isBatchMode) EditorApplication.Exit(0); }
}
