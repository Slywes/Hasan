using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Bodycam test sahnesi: gri kutu koridor + oda, gece ışıkları, oyuncu (göğüs kamerası + el feneri),
// bodycam son işlem profili. Sonra HDRP ile birkaç açıdan görüntü alır (Logs/bodycam_*.png).
public static class SahneKurucu
{
    const string KOK = "Assets/Bodycam";

    static Material Mat(string ad, Color renk, float puruz)
    {
        var yol = $"{KOK}/Settings/{ad}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, yol); }
        m.SetColor("_BaseColor", renk); m.SetFloat("_Smoothness", 1f - puruz);
        EditorUtility.SetDirty(m); return m;
    }

    static GameObject Kutu(string ad, Vector3 merkez, Vector3 boyut, Material m, Transform ebeveyn)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = ad;
        g.transform.SetParent(ebeveyn); g.transform.position = merkez; g.transform.localScale = boyut;
        g.GetComponent<Renderer>().sharedMaterial = m; g.isStatic = true; return g;
    }

    static Light Isik(string ad, LightType tip, Vector3 konum, Quaternion don, float lumen, float kelvin, float menzil, Transform ebeveyn)
    {
        var g = new GameObject(ad); g.transform.SetParent(ebeveyn, false); g.transform.position = konum; g.transform.rotation = don;
        var l = g.AddComponent<Light>(); l.type = tip;
        g.AddComponent<HDAdditionalLightData>();
        l.lightUnit = LightUnit.Lumen; l.intensity = lumen;
        l.useColorTemperature = true; l.colorTemperature = kelvin; l.color = Color.white;
        l.range = menzil; l.shadows = LightShadows.Soft;
        return l;
    }

    static VolumeProfile Profil()
    {
        var yol = $"{KOK}/Settings/BodycamProfil.asset";
        var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(yol);
        if (p != null) AssetDatabase.DeleteAsset(yol);
        p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, yol);
        T Ekle<T>() where T : VolumeComponent { var c = p.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, p); return c; }

        var poz = Ekle<Exposure>(); poz.mode.Override(ExposureMode.Automatic); poz.limitMin.Override(-2f); poz.limitMax.Override(9f);
        poz.compensation.Override(0.3f); poz.adaptationMode.Override(AdaptationMode.Progressive);
        poz.adaptationSpeedDarkToLight.Override(2.5f); poz.adaptationSpeedLightToDark.Override(1.2f);
        var gok = Ekle<VisualEnvironment>(); gok.skyType.Override((int)SkyType.Gradient);
        var gr = Ekle<GradientSky>(); gr.top.Override(new Color(0.02f, 0.03f, 0.06f)); gr.middle.Override(new Color(0.03f, 0.035f, 0.05f)); gr.bottom.Override(new Color(0.01f, 0.01f, 0.012f));
        gr.multiplier.Override(0.6f);
        var sis = Ekle<Fog>(); sis.enabled.Override(true); sis.meanFreePath.Override(80f); sis.enableVolumetricFog.Override(true);
        sis.albedo.Override(new Color(0.8f, 0.8f, 0.78f));
        var ton = Ekle<Tonemapping>(); ton.mode.Override(TonemappingMode.ACES);
        var ld = Ekle<LensDistortion>(); ld.intensity.Override(0.42f); ld.scale.Override(0.88f);
        var ca = Ekle<ChromaticAberration>(); ca.intensity.Override(0.45f);
        var fg = Ekle<FilmGrain>(); fg.type.Override(FilmGrainLookup.Medium4); fg.intensity.Override(0.55f); fg.response.Override(0.75f);
        var vg = Ekle<Vignette>(); vg.intensity.Override(0.38f); vg.smoothness.Override(0.55f);
        var bl = Ekle<Bloom>(); bl.intensity.Override(0.22f); bl.scatter.Override(0.72f);
        var mb = Ekle<MotionBlur>(); mb.intensity.Override(0.55f);
        var wb = Ekle<WhiteBalance>(); wb.temperature.Override(-12f); wb.tint.Override(4f);
        var ra = Ekle<ColorAdjustments>(); ra.contrast.Override(14f); ra.saturation.Override(-28f);
        var bc = Ekle<BodycamSikistirma>(); bc.yogunluk.Override(1f);
        EditorUtility.SetDirty(p); AssetDatabase.SaveAssets();
        return p;
    }

    [MenuItem("Bodycam/Test Sahnesini Kur")]
    public static void TestSahnesi()
    {
        ShaderUtil.allowAsyncCompilation = false;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var kok = new GameObject("Mekan").transform;
        Malzemeler.DokuAyarla(); AssetDatabase.Refresh();
        var beton = Malzemeler.Al("concrete_floor_worn_001", 0.45f);
        var siva = Malzemeler.Al("concrete_wall_006", 0.40f);
        var tavan = Malzemeler.Al("ceiling_interior", 0.5f);
        var tahta = Malzemeler.Al("old_planks_02", 0.8f);
        var metal = Malzemeler.Al("green_metal_rust", 0.9f);
        var hasar = Malzemeler.Al("damaged_plaster", 0.35f);
        var karo = Malzemeler.Al("dirty_tiles", 0.8f);
        // koridor: 2,2 m genişlik, 12 m uzunluk, 2,8 m yükseklik (z ekseni boyunca)
        float W = 2.2f, H = 2.8f, L = 12f;
        Kutu("Zemin_Koridor", new Vector3(0, -0.05f, L / 2), new Vector3(W, 0.1f, L), karo, kok);
        Kutu("Tavan_Koridor", new Vector3(0, H + 0.05f, L / 2), new Vector3(W, 0.1f, L), tavan, kok);
        Kutu("Duvar_Sol", new Vector3(-W / 2 - 0.1f, H / 2, L / 2), new Vector3(0.2f, H, L), hasar, kok);
        Kutu("Duvar_Sag_A", new Vector3(W / 2 + 0.1f, H / 2, 3.0f), new Vector3(0.2f, H, 6f), siva, kok);
        Kutu("Duvar_Sag_B", new Vector3(W / 2 + 0.1f, H / 2, 9.4f), new Vector3(0.2f, H, 5.2f), siva, kok);
        Kutu("Kapi_Ust", new Vector3(W / 2 + 0.1f, 2.45f, 6.4f), new Vector3(0.2f, 0.7f, 0.8f), siva, kok);
        Kutu("Duvar_Bas", new Vector3(0, H / 2, -0.1f), new Vector3(W, H, 0.2f), siva, kok);
        Kutu("Duvar_Son", new Vector3(0, H / 2, L + 0.1f), new Vector3(W, H, 0.2f), siva, kok);
        // yan oda: 5 x 6 m, kapı koridorun sağında z=6,4
        Vector3 oc = new Vector3(W / 2 + 2.7f, 0, 6.4f);
        Kutu("Zemin_Oda", oc + new Vector3(0, -0.05f, 0), new Vector3(5f, 0.1f, 6f), beton, kok);
        Kutu("Tavan_Oda", oc + new Vector3(0, H + 0.05f, 0), new Vector3(5f, 0.1f, 6f), tavan, kok);
        Kutu("Oda_Duvar_K", oc + new Vector3(0, H / 2, 3.1f), new Vector3(5.4f, H, 0.2f), siva, kok);
        Kutu("Oda_Duvar_G", oc + new Vector3(0, H / 2, -3.1f), new Vector3(5.4f, H, 0.2f), siva, kok);
        Kutu("Oda_Duvar_D", oc + new Vector3(2.6f, H / 2, 0), new Vector3(0.2f, H, 6f), siva, kok);
        // eşyalar: tezgâh, kolonlar, sandıklar
        Kutu("Tezgah", oc + new Vector3(0.3f, 0.45f, 0.5f), new Vector3(2.4f, 0.9f, 0.9f), tahta, kok);
        Kutu("Dikis_Makinesi", oc + new Vector3(-0.2f, 1.05f, 0.5f), new Vector3(0.45f, 0.3f, 0.25f), metal, kok);
        Kutu("Sandik_1", oc + new Vector3(1.6f, 0.35f, -2.0f), new Vector3(0.7f, 0.7f, 0.7f), tahta, kok);
        Kutu("Sandik_2", oc + new Vector3(1.9f, 0.3f, -1.2f), new Vector3(0.6f, 0.6f, 0.6f), tahta, kok);
        Kutu("Raf", new Vector3(-W / 2 + 0.25f, 0.9f, 9f), new Vector3(0.4f, 1.8f, 1.6f), metal, kok);
        // ışıklar: koridorda floresan (dikdörtgen alan ışığı), odada çıplak ampul, dışarıdan ay ışığı yok (penceresiz)
        var flo = Isik("Floresan", LightType.Rectangle, new Vector3(0, H - 0.02f, 4f), Quaternion.Euler(90, 0, 0), 2600, 5200, 8, kok);
        flo.areaSize = new Vector2(0.12f, 1.2f);
        Isik("Ampul", LightType.Point, oc + new Vector3(-1.2f, 2.3f, -1.5f), Quaternion.identity, 380, 2700, 7, kok);

        // oyuncu
        var oyuncu = new GameObject("Oyuncu"); oyuncu.transform.position = new Vector3(0, 0, 0.8f);
        var cc = oyuncu.AddComponent<CharacterController>(); cc.height = 1.8f; cc.center = new Vector3(0, 0.9f, 0); cc.radius = 0.3f;
        var kamGo = new GameObject("BodycamKamera"); kamGo.transform.SetParent(oyuncu.transform, false); kamGo.tag = "MainCamera";
        var kam = kamGo.AddComponent<Camera>(); kam.fieldOfView = 82f; kam.nearClipPlane = 0.05f;
        var hd = kamGo.AddComponent<HDAdditionalCameraData>(); hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        kamGo.AddComponent<AudioListener>();
        var fener = Isik("Fener", LightType.Spot, Vector3.zero, Quaternion.identity, 650, 6000, 25, kamGo.transform);
        fener.transform.localPosition = new Vector3(0.06f, -0.05f, 0.25f); fener.spotAngle = 55f; fener.innerSpotAngle = 18f;
        fener.GetComponent<HDAdditionalLightData>().volumetricDimmer = 0.12f;      // kamera önünde parlak sis konisi olmasın
        var kontrol = oyuncu.AddComponent<BodycamKontrol>(); kontrol.kamera = kamGo.transform;
        kamGo.transform.localPosition = kontrol.gogusKonumu; kamGo.transform.localRotation = Quaternion.Euler(kontrol.gogusEgimi, 0, 0);
        oyuncu.AddComponent<BodycamArayuz>();

        var hacim = new GameObject("BodycamHacim").AddComponent<Volume>(); hacim.isGlobal = true; hacim.sharedProfile = Profil();

        Directory.CreateDirectory($"{KOK}/Scenes");
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), $"{KOK}/Scenes/BodycamTest.unity");
        Debug.Log("TAMAM test sahnesi kuruldu");
    }

    // Komut satırından: kur + görüntü al
    public static void KurVeGoruntule()
    {
        TestSahnesi();
        var oyuncu = GameObject.Find("Oyuncu"); var kam = oyuncu.GetComponentInChildren<Camera>();
        var hacim = Object.FindFirstObjectByType<Volume>();
        // anlık pozlama (testte zaman ilerlemiyor)
        if (hacim.sharedProfile.TryGet<Exposure>(out var poz)) poz.adaptationMode.Override(AdaptationMode.Fixed);
        var ayar = oyuncu.GetComponent<BodycamArayuz>(); ayar.enabled = false; ayar.enabled = true;
        Cek(oyuncu, kam, new Vector3(0, 0, 0.8f), 0, 2, "bodycam_koridor");
        Cek(oyuncu, kam, new Vector3(0.2f, 0, 6.2f), 75, 8, "bodycam_kapi");
        Cek(oyuncu, kam, new Vector3(2.4f, 0, 4.6f), 35, 12, "bodycam_oda");
        Debug.Log("TAMAM görüntüler yazıldı");
    }

    static void Cek(GameObject oyuncu, Camera kam, Vector3 konum, float yon, float egim, string ad)
    {
        oyuncu.transform.position = konum; oyuncu.transform.rotation = Quaternion.Euler(0, yon, 0);
        var k = oyuncu.GetComponent<BodycamKontrol>();
        kam.transform.localPosition = k.gogusKonumu + new Vector3(0, 0, 0); kam.transform.localRotation = Quaternion.Euler(k.gogusEgimi + egim, 0, 1.5f);
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        kam.targetTexture = rt;
        for (int i = 0; i < 20; i++) kam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
        File.WriteAllBytes(Path.GetFullPath($"Logs/{ad}.png"), tex.EncodeToPNG());
        kam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt);
    }
}
