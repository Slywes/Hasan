using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Gerçekçi ışık ve gölge (Bodycam görünümü):
// - gökyüzünün iç mekânı eşit aydınlatması kapatılır (dolaylı ışık çarpanı düşük), karanlık köşeler karanlık kalır
// - ortam gölgesi (SSAO), temas gölgesi, mikro gölge: nesnelerin yere ve duvara oturan gölgeleri
// - bütün gerçek lambalar gölge atar (floresan dahil); fener silah üstünde, merkezden kaçık → nesne gölgeleri görünür
// - sis sütlülüğü ve fenerin hacimsel parlaması azaltılır, renk/kontrast daha doğal
public static class IsikGercekci
{
    public static bool DisMekan;   // gündüz dış mekân haritası: gökyüzü dolgusu tam, pozlama gün ışığına göre
    /// <summary>Profile bileşen ekler ve profil dosyasına alt varlık olarak yazar (yoksa derlemede/oyun modunda kaybolur).</summary>
    public static T Bilesen<T>(VolumeProfile p) where T : VolumeComponent
    {
        p.components.RemoveAll(x => x == null);
        if (!p.TryGet<T>(out var c)) c = p.Add<T>(true);
        if (AssetDatabase.Contains(p) && !AssetDatabase.Contains(c)) { c.name = typeof(T).Name; c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy; AssetDatabase.AddObjectToAsset(c, p); }
        c.active = true; EditorUtility.SetDirty(p); return c;
    }

    public static void Uygula(VolumeProfile p)
    {
        T Al<T>() where T : VolumeComponent => Bilesen<T>(p);

        var il = Al<IndirectLightingController>();
        il.indirectDiffuseLightingMultiplier.Override(DisMekan ? 1f : 0.18f);   // gece iç mekân: gökyüzü dolgusu yok denecek kadar az
        il.reflectionLightingMultiplier.Override(DisMekan ? 0.8f : 0.25f);        // metal silahlar gökyüzünü yansıtıp beyaz parlamasın

        var ao = Al<ScreenSpaceAmbientOcclusion>();
        ao.intensity.Override(1.8f); ao.directLightingStrength.Override(0.35f); ao.radius.Override(1.2f);
        ao.temporalAccumulation.Override(true);
        ao.layerMask.Override(~(1 << SilahKur.GORUS_KATMANI));   // eller/silah ortam gölgesiyle kararmasın   // zamansal birikim: AO deseni piksel piksel karıncalanmasın

        var cs = Al<ContactShadows>();
        cs.enable.Override(true); cs.length.Override(0.35f); cs.opacity.Override(1f); cs.maxDistance.Override(30f); cs.fadeDistance.Override(5f);

        var ms = Al<MicroShadowing>(); ms.enable.Override(true); ms.opacity.Override(1f);

        var ssr = Al<ScreenSpaceReflection>();   // yansımalar: karo, metal, ıslak/cilalı yüzeyler
        ssr.enabled.Override(true);
        ssr.quality.overrideState = true; ssr.quality.levelAndOverride = (1, true);   // özel ayar: düşük pürüzsüzlükteki yüzeyler de yansıtsın
        foreach (var (alan, deger) in new[] { ("m_MinSmoothness", 0.55f), ("m_SmoothnessFadeStart", 0.65f) })
        {
            var fi = typeof(ScreenSpaceReflection).GetField(alan, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (fi?.GetValue(ssr) is ClampedFloatParameter cp) cp.Override(deger);
        }

        var sh = Al<HDShadowSettings>(); sh.maxShadowDistance.Override(45f);

        var fog = Al<Fog>();
        fog.meanFreePath.Override(DisMekan ? 300f : 70f);                         // eskisi sütlü pus yapıyordu
        fog.albedo.Override(new Color(0.75f, 0.75f, 0.75f));
        fog.anisotropy.Override(0.6f);                          // ışık huzmesi yalnız ışığa bakınca görünür
        fog.enableVolumetricFog.Override(!DisMekan);           // gündüz dış mekânda hacimsel sis pahalı ve görünmez: kapalı

        if (p.TryGet<ColorAdjustments>(out var ra)) { ra.contrast.Override(10f); ra.saturation.Override(-6f); ra.postExposure.Override(0f); }
        if (p.TryGet<Bloom>(out var bl)) { bl.intensity.Override(0.05f); bl.threshold.Override(1.6f); }
        if (p.TryGet<Tonemapping>(out var tm)) tm.mode.Override(TonemappingMode.ACES);
        // pozlama: otomatik pozlama karanlık gece sahnesini EV 0'ın altına çekip her şeyi yassı ve "flaşlı" yapıyordu.
        // Bodycam sensörü gibi: en fazla EV ~0.8'e kadar açılır, karanlık yer karanlık kalır, fener ve lambalar öne çıkar.
        if (p.TryGet<Exposure>(out var poz))
        {
            poz.compensation.Override(0f); poz.limitMin.Override(DisMekan ? 7f : 0.8f); poz.limitMax.Override(16f);
            poz.meteringMode.Override(MeteringMode.CenterWeighted); poz.fixedExposure.Override(1.0f);
        }
        EditorUtility.SetDirty(p);
    }

    /// <summary>Sahnedeki ışıklar: gerçek lambalar gölgeli, fener silah üstü konumda.</summary>
    public static void Isiklar()
    {
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var hd = l.GetComponent<HDAdditionalLightData>(); if (!hd) continue;
            bool sahte = l.name.Contains("Sekme") || l.name.Contains("Namlu") || l.name == "EfektIsik" || l.name.StartsWith("Peron_Lamba");   // peron lambaları gölgesini kendisi ayarlar (hepsi gölgeli olursa FPS düşer)
            if (sahte) continue;
            // performans: nokta ışığı 6 gölge haritası çizer (spot 1) → nokta ışıklarda gölge yok; temas gölgesi yalnız güneş ve fenerde
            bool anaIsik = l.type == LightType.Directional || l.name == "Fener";
            // gölge kararı ışığı kurana ait: yalnız zaten gölgeli olanlar yumuşak gölge alır (hepsini gölgeli yapmak FPS'i düşürüyordu)
            l.shadows = l.type == LightType.Point || l.shadows == LightShadows.None ? LightShadows.None : LightShadows.Soft;
            hd.shadowResolution.useOverride = true;
            hd.shadowResolution.@override = l.type == LightType.Directional ? 2048 : (anaIsik ? 1024 : 512);
            hd.useContactShadow.useOverride = true; hd.useContactShadow.@override = anaIsik;
            if (l.type == LightType.Point || l.type == LightType.Spot) hd.shapeRadius = 0.03f;   // ampul: keskine yakın gölge
            if (l.name == "Fener")
            {
                l.transform.localPosition = new Vector3(0.11f, -0.17f, 0.32f);     // silahın sağ altı: gölgeler fenerden kaçık düşer
                l.intensity = 170f; l.spotAngle = 62f; l.innerSpotAngle = 30f;    // sıcak nokta küçük, kenar yumuşak
                hd.shapeRadius = 0.012f; hd.volumetricDimmer = 0.04f; hd.shadowNearPlane = 0.05f; hd.innerSpotPercent = 55f;   // geniş, yumuşak huzme: yakın duvarda beyaz patlama yok
            }
            EditorUtility.SetDirty(l); EditorUtility.SetDirty(hd);
        }
        // mekân malzemeleri: taranmış dokular beyaza yakın; gerçek beton/sıva yansıtması ~%25-35
        var gorulen = new System.Collections.Generic.HashSet<Material>();
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            foreach (var m in r.sharedMaterials)
            {
                if (!m || !gorulen.Add(m) || m.shader.name != "HDRP/Lit") continue;
                string yol = AssetDatabase.GetAssetPath(m);
                if (!yol.StartsWith("Assets/Bodycam/Malzemeler")) continue;   // Fab/hazır paket malzemeleri orijinal renginde kalsın
                if (yol.Contains("FPSSilahlar") || yol.Contains("Hazir/Rocketbox") || m.name.Contains("Floresan") || m.name.Contains("Cam") || m.name.Contains("Alev") || m.name.Contains("Iz")) continue;
                var c = m.GetColor("_BaseColor"); float hedef = m.name.StartsWith("concrete") || m.name.Contains("tiles") || m.name.Contains("wall") || m.name.Contains("plaster") || m.name.Contains("ceiling") ? 0.58f : 0.78f;
                if (c.r > hedef + 0.01f) { m.SetColor("_BaseColor", new Color(c.r * hedef, c.g * hedef, c.b * hedef, c.a)); EditorUtility.SetDirty(m); }
            }
    }

    public static void Hepsi()
    {
        var v = Object.FindFirstObjectByType<Volume>();
        if (v && v.sharedProfile) Uygula(v.sharedProfile);
        Isiklar();
        PerformansAyari();
        AssetDatabase.SaveAssets();
    }

    /// <summary>Apple Silicon için: bütün kalite seviyelerinde sabit %85 çözünürlük + FSR1 büyütme, küçük gölge atlası;
    /// kamerada dinamik çözünürlük açık. (Mac'te DLSS/FSR2 yok; FSR1 uzamsal olduğu için her platformda çalışır.)</summary>
    public static void PerformansAyari()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:HDRenderPipelineAsset"))
        {
            var a = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid)); if (!a) continue;
            var so = new SerializedObject(a);
            void B(string p, bool v) { var x = so.FindProperty("m_RenderPipelineSettings." + p); if (x != null) x.boolValue = v; }
            void F(string p, float v) { var x = so.FindProperty("m_RenderPipelineSettings." + p); if (x != null) x.floatValue = v; }
            void I(string p, int v) { var x = so.FindProperty("m_RenderPipelineSettings." + p); if (x != null) x.intValue = v; }
            B("dynamicResolutionSettings.enabled", true);
            B("dynamicResolutionSettings.forceResolution", false);   // iç çözünürlük oyun içinde ayarlanır (GrafikAyar.Olcek, %50–100)
            F("dynamicResolutionSettings.forcedPercentage", 85f);
            F("dynamicResolutionSettings.minPercentage", 50f); F("dynamicResolutionSettings.maxPercentage", 100f);
            I("dynamicResolutionSettings.upsampleFilter", (int)DynamicResUpscaleFilter.EdgeAdaptiveScalingUpres);
            I("hdShadowInitParams.punctualLightShadowAtlas.shadowAtlasResolution", 2048);
            I("hdShadowInitParams.areaLightShadowAtlas.shadowAtlasResolution", 1024);
            B("supportSSR", true);                 // ekran uzayı yansımaları (karo, ıslak beton, metal)
            I("lightProbeSystem", 1);              // Adaptive Probe Volumes (pişmiş dolaylı ışık)
            B("supportWaterDecals", false); B("supportVolumetricClouds", false); B("supportWater", false);
            so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(a);
        }
        foreach (var kam in Object.FindObjectsByType<HDAdditionalCameraData>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { kam.allowDynamicResolution = true; EditorUtility.SetDirty(kam); }
    }

    /// <summary>Görsel test: atölye, tabanca, üç bakış.</summary>
    public static void TestEV()
    {
        ShaderUtil.allowAsyncCompilation = false;
        AtolyeKurucu.Kur();
        var oyuncu = GameObject.Find("Oyuncu"); var kam = oyuncu.GetComponentInChildren<Camera>();
        var tab = HazirSilahKur.Kur(oyuncu); tab.NisanAyarla(0f); tab.Uygula();
        SupheliKur.GoruntuAyari();
        var p = Object.FindFirstObjectByType<Volume>().sharedProfile; p.TryGet<Exposure>(out var poz); poz.mode.Override(ExposureMode.Fixed);
        foreach (var ev in new[] { 0.5f, 1f, 1.5f, 2f }) { poz.fixedExposure.Override(ev); HaritaHazir.Cek(oyuncu, kam, new Vector3(4.5f, 0f, 6.5f), 20, 8, "ev_" + ev, 640, 360); }
        Debug.Log("TAMAM ev");
    }
    public static void TestEski() { SupheliKur.EskiIsik = true; Test("eski_"); }
    public static void Test() => Test("");
    static void Test(string on)
    {
        ShaderUtil.allowAsyncCompilation = false;
        AtolyeKurucu.Kur();
        var oyuncu = GameObject.Find("Oyuncu"); var kam = oyuncu.GetComponentInChildren<Camera>();
        var tab = HazirSilahKur.Kur(oyuncu); tab.NisanAyarla(0f); tab.Uygula();
        SupheliKur.GoruntuAyari();
        var p = Object.FindFirstObjectByType<Volume>().sharedProfile; p.TryGet<Exposure>(out var poz); poz.mode.Override(ExposureMode.Automatic); poz.adaptationMode.Override(AdaptationMode.Fixed);
        HaritaHazir.Cek(oyuncu, kam, new Vector3(2.0f, 0f, 10f), 70, 4, on + "isik_1");
        HaritaHazir.Cek(oyuncu, kam, new Vector3(4.5f, 0f, 6.5f), 20, 8, on + "isik_2");
        HaritaHazir.Cek(oyuncu, kam, new Vector3(-0.6f, -3.2f, -5.0f), 0, 5, on + "isik_3");
        Debug.Log("TAMAM ışık testi");
    }
}
