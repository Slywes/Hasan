using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Şüpheliyi (Rocketbox Male_Adult_07, MIT) sahneye kurar: Legacy içe aktarma, HDRP malzemeleri, ragdoll, elinde tabanca.
// Ayrıca görüntü ayarları: daha az gren/parazit, daha düşük pozlama (kullanıcı geri bildirimi).
public static class SupheliKur
{
    const string K = "Assets/Bodycam/Hazir/Rocketbox";

    static Material Mat(string ad, string doku, bool kesik)
    {
        string yol = $"{K}/Male_Adult_07/{ad}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, yol); }
        m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{K}/Male_Adult_07/Textures/{doku}"));
        m.SetColor("_BaseColor", Color.white); m.SetFloat("_Metallic", 0); m.SetFloat("_Smoothness", kesik ? 0.3f : 0.22f);
        if (kesik) { m.SetFloat("_AlphaCutoffEnable", 1); m.SetFloat("_AlphaCutoff", 0.45f); m.SetFloat("_DoubleSidedEnable", 1); }
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
    }

    static void Hazirla()
    {
        foreach (var yol in new[] { $"{K}/Male_Adult_07/Male_Adult_07.fbx", $"{K}/m_idle_neutral_01.fbx" })
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(yol);
            if (mi.animationType != ModelImporterAnimationType.Legacy || mi.materialImportMode != ModelImporterMaterialImportMode.None)
            { mi.animationType = ModelImporterAnimationType.Legacy; mi.importAnimation = true; mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.SaveAndReimport(); }
        }
        var op = (TextureImporter)AssetImporter.GetAtPath($"{K}/Male_Adult_07/Textures/m013_opacity_color.png");
        if (op != null && !op.alphaIsTransparency) { op.alphaIsTransparency = true; op.SaveAndReimport(); }
    }

    public static Supheli Kur(Vector3 konum, float yon, Transform hedef)
    {
        Hazirla();
        Material govde = Mat("M_Supheli_Govde", "m013_body_color.png", false), bas = Mat("M_Supheli_Bas", "m013_head_color.png", false),
                 sac = Mat("M_Supheli_Opaklik", "m013_opacity_color.png", true);
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{K}/Male_Adult_07/Male_Adult_07.fbx");
        var g = (GameObject)PrefabUtility.InstantiatePrefab(fbx); g.name = "Supheli";
        g.transform.SetPositionAndRotation(konum, Quaternion.Euler(0, yon, 0));
        foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string n = mats[i] ? mats[i].name : (i == 0 ? "body" : i == 1 ? "head" : "opacity");
                mats[i] = n.Contains("head") ? bas : n.Contains("opacity") ? sac : govde;
            }
            if (mats.Length >= 3) { mats[0] = govde; mats[1] = bas; mats[2] = sac; }
            r.sharedMaterials = mats; r.updateWhenOffscreen = true; r.forceMatrixRecalculationPerRender = true;
            r.shadowCastingMode = ShadowCastingMode.On;
        }
        var anim = g.GetComponent<Animation>(); if (anim) Object.DestroyImmediate(anim);
        var klip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{K}/m_idle_neutral_01.fbx");
        if (klip == null) foreach (var o in AssetDatabase.LoadAllAssetsAtPath($"{K}/m_idle_neutral_01.fbx")) if (o is AnimationClip c && !c.name.StartsWith("__")) { klip = c; break; }
        Supheli.RagdollKur(g);
        var s = g.AddComponent<Supheli>(); s.bekleme = klip; s.hedef = hedef;
        // elindeki tabanca: bizim modellediğimiz tabanca (koyu polimer + metal)
        var tfbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Bodycam/Modeller/Tabanca.fbx");
        if (tfbx)
        {
            var t = (GameObject)PrefabUtility.InstantiatePrefab(tfbx); t.name = "SupheliTabanca";
            var metal = AssetDatabase.LoadAssetAtPath<Material>("Assets/Bodycam/Malzemeler/M_SilahMetal.mat");
            var polimer = AssetDatabase.LoadAssetAtPath<Material>("Assets/Bodycam/Malzemeler/M_SilahPolimer.mat");
            foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = mats[i] && mats[i].name.Contains("Polimer") ? polimer : metal;
                r.sharedMaterials = mats;
            }
            // parçalar tek gövde: kök altında topla
            s.tabanca = t.transform;
        }
        Debug.Log($"SUPHELI kuruldu klip={(klip ? klip.name : "yok")} govde={g.GetComponentsInChildren<Rigidbody>().Length}");
        return s;
    }

    /// <summary>Gren/parazit ve parlaklık ayarı (profil varlığında kalıcı).</summary>
    public static void GoruntuAyari()
    {
        var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Bodycam/Settings/BodycamProfil.asset");
        // gren neredeyse yok (Bodycam'de yalnız çok karanlıkta sensör gürültüsü var)
        if (p.TryGet<FilmGrain>(out var fg)) { fg.type.Override(FilmGrainLookup.Thin1); fg.intensity.Override(0.05f); fg.response.Override(0.95f); }
        if (p.TryGet<BodycamSikistirma>(out var bs)) { bs.parazit.Override(0.035f); bs.keskinlik.Override(0.2f); bs.bloklanma.Override(0.12f); bs.renkKaymasi.Override(0.3f); }
        // pozlama: kendi denetleyicimiz (SekansKayit) sabit EV'yi kare kare yumuşakça ayarlar; namlu alevi pozlamayı bozmaz
        if (p.TryGet<Exposure>(out var poz)) { poz.mode.Override(ExposureMode.Fixed); poz.fixedExposure.Override(3f); }
        if (p.TryGet<Bloom>(out var bl)) { bl.intensity.Override(0.14f); bl.scatter.Override(0.65f); }
        if (p.TryGet<Vignette>(out var vg)) { vg.intensity.Override(0.16f); vg.smoothness.Override(0.4f); vg.rounded.Override(true); }
        if (p.TryGet<MotionBlur>(out var mb)) { mb.intensity.Override(0.22f); }
        if (p.TryGet<ChromaticAberration>(out var ca)) { ca.intensity.Override(0.22f); }
        if (p.TryGet<LensDistortion>(out var ld)) { ld.intensity.Override(0.5f); ld.scale.Override(0.92f); }
        if (p.TryGet<ColorAdjustments>(out var ra)) { ra.contrast.Override(18f); ra.saturation.Override(-18f); }
        if (!p.TryGet<BodycamSansur>(out var sn)) sn = p.Add<BodycamSansur>(true);
        sn.yogunluk.Override(1f);
        EditorUtility.SetDirty(p); AssetDatabase.SaveAssets();
        var fener = GameObject.Find("Fener");
        if (fener) { var l = fener.GetComponent<Light>(); l.intensity = 330f; l.innerSpotAngle = 30f; }
    }
}
