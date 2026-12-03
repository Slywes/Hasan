using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Şüpheliyi (Rocketbox Male_Adult_07, MIT) sahneye kurar: Legacy içe aktarma, HDRP malzemeleri, ragdoll, elinde tabanca.
// Ayrıca görüntü ayarları: daha az gren/parazit, daha düşük pozlama (kullanıcı geri bildirimi).
public static class SupheliKur
{
    const string K = "Assets/Bodycam/Hazir/Rocketbox";

    public static Material Mat(string ad, string doku, bool kesik, string kl = "Male_Adult_07", Color? ton = null)
    {
        string yol = $"{K}/{kl}/{ad}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, yol); }
        m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{K}/{kl}/Textures/{doku}"));
        m.SetColor("_BaseColor", ton ?? Color.white); m.SetFloat("_Metallic", 0); m.SetFloat("_Smoothness", kesik ? 0.3f : 0.22f);
        if (kesik) { m.SetFloat("_AlphaCutoffEnable", 1); m.SetFloat("_AlphaCutoff", 0.45f); m.SetFloat("_DoubleSidedEnable", 1); }
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
    }

    static void Hazirla()
    {
        AnimasyonKur.Hazirla();
        foreach (var yol in new[] { $"{K}/m_idle_neutral_01.fbx" })
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(yol);
            if (mi.animationType != ModelImporterAnimationType.Legacy || mi.materialImportMode != ModelImporterMaterialImportMode.None)
            { mi.animationType = ModelImporterAnimationType.Legacy; mi.importAnimation = true; mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.SaveAndReimport(); }
        }
        var op = (TextureImporter)AssetImporter.GetAtPath($"{K}/Male_Adult_07/Textures/m013_opacity_color.png");
        if (op != null && !op.alphaIsTransparency) { op.alphaIsTransparency = true; op.SaveAndReimport(); }
    }

    public static Supheli Kur(Vector3 konum, float yon, Transform hedef, string model = "Male_Adult_07", string onek = "m013", bool silahli = true)
    {
        Hazirla();
        string fbxYol = $"{K}/{model}/{model}.fbx";
        if (model != "Male_Adult_07") AnimasyonKur.Humanoid(fbxYol, false);
        var op = (TextureImporter)AssetImporter.GetAtPath($"{K}/{model}/Textures/{onek}_opacity_color.png");
        if (op != null && !op.alphaIsTransparency) { op.alphaIsTransparency = true; op.SaveAndReimport(); }
        Material govde = Mat($"M_{model}_Govde", $"{onek}_body_color.png", false, model), bas = Mat($"M_{model}_Bas", $"{onek}_head_color.png", false, model),
                 sac = Mat($"M_{model}_Opaklik", $"{onek}_opacity_color.png", true, model);
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxYol);
        var g = (GameObject)PrefabUtility.InstantiatePrefab(fbx); g.name = silahli ? "Supheli" : "Supheli2";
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
        var an = g.GetComponent<Animator>() ?? g.AddComponent<Animator>();
        if (an.avatar == null) foreach (var o in AssetDatabase.LoadAllAssetsAtPath(fbxYol)) if (o is Avatar av) an.avatar = av;
        an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.runtimeAnimatorController = null;
        var klip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{K}/m_idle_neutral_01.fbx");
        if (klip == null) foreach (var o in AssetDatabase.LoadAllAssetsAtPath($"{K}/m_idle_neutral_01.fbx")) if (o is AnimationClip c && !c.name.StartsWith("__")) { klip = c; break; }
        Supheli.RagdollKur(g);
        var s = g.AddComponent<Supheli>(); s.bekleme = klip; s.hedef = hedef;
        var adlar = new[] { "Walk_Loop", "Pistol_Idle_Loop", "Pistol_Aim_Neutral", "Pistol_Shoot", "Hit_Chest", "Idle_Loop", "Jog_Fwd_Loop", "Sprint_Loop", "Crouch_Idle_Loop" };
        s.klipler = System.Array.ConvertAll(adlar, AnimasyonKur.Klip);
        foreach (var (k, ad) in System.Linq.Enumerable.Zip(s.klipler, adlar, (k, ad) => (k, ad))) if (k == null) Debug.LogError("HATA UAL klibi yok " + ad);
        // elindeki tabanca: bizim modellediğimiz tabanca (koyu polimer + metal)
        var tfbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Bodycam/Modeller/Tabanca.fbx");
        if (tfbx && silahli)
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

    /// <summary>Polisin aşağı bakınca görünen bacakları (Rocketbox Male_Adult_08, koyu lacivert pantolon).</summary>
    public static PolisGovde PolisGovdeKur(GameObject oyuncu)
    {
        string yol = $"{K}/Male_Adult_08/Male_Adult_08.fbx";
        AnimasyonKur.Humanoid(yol, false);
        var govde = Mat("M_Polis_Govde", "m014_body_color.png", false, "Male_Adult_08", new Color(0.22f, 0.24f, 0.31f));
        var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(yol)); g.name = "PolisGovde";
        foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var mats = r.sharedMaterials; for (int i = 0; i < mats.Length; i++) mats[i] = govde; r.sharedMaterials = mats;
            r.updateWhenOffscreen = true; r.forceMatrixRecalculationPerRender = true; r.shadowCastingMode = ShadowCastingMode.Off;   // gövde gölgesi kolları/silahı karartmasın
        }
        var an = g.GetComponent<Animator>() ?? g.AddComponent<Animator>();
        if (an.avatar == null) foreach (var o in AssetDatabase.LoadAllAssetsAtPath(yol)) if (o is Avatar av) an.avatar = av;
        an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.runtimeAnimatorController = null;
        var p = g.AddComponent<PolisGovde>(); p.kontrol = oyuncu.GetComponent<BodycamKontrol>();
        p.bekleme = AnimasyonKur.Klip("Pistol_Idle_Loop"); p.yuru = AnimasyonKur.Klip("Walk_Loop");
        return p;
    }

    /// <summary>Gren/parazit ve parlaklık ayarı (profil varlığında kalıcı).</summary>
    public static void GoruntuAyari()
    {
        var sv = Object.FindFirstObjectByType<Volume>();
        var p = sv && sv.sharedProfile ? sv.sharedProfile : AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Bodycam/Settings/BodycamProfil.asset");
        // gren neredeyse yok (Bodycam'de yalnız çok karanlıkta sensör gürültüsü var)
        if (p.TryGet<FilmGrain>(out var fg)) { fg.active = true; fg.intensity.Override(0f); }   // gren yok (kullanıcı isteği)
        if (p.TryGet<BodycamSikistirma>(out var bs)) { bs.yogunluk.Override(0f); bs.parazit.Override(0f); bs.keskinlik.Override(0f); bs.bloklanma.Override(0f); bs.renkKaymasi.Override(0f); bs.lens.Override(0f); }   // TEMİZ GÖRÜNTÜ: balıkgözü/gren/sıkıştırma kapalı (kamera efektleri en sona)   // glitch benzeri blok/renk kayması kapalı (kullanıcı isteği)
        // pozlama: kendi denetleyicimiz (SekansKayit) sabit EV'yi kare kare yumuşakça ayarlar; namlu alevi pozlamayı bozmaz
        if (p.TryGet<Exposure>(out var poz)) { poz.mode.Override(ExposureMode.Fixed); poz.fixedExposure.Override(3f); }
        if (p.TryGet<Bloom>(out var bl)) { bl.intensity.Override(0.14f); bl.scatter.Override(0.65f); }
        if (p.TryGet<Vignette>(out var vg)) { vg.intensity.Override(0.04f); vg.smoothness.Override(0.5f); vg.rounded.Override(false); }
        if (p.TryGet<MotionBlur>(out var mb)) { mb.active = true; mb.intensity.Override(0f); }   // pasif yapınca HDRP varsayılan profilindeki bulanıklık devreye giriyordu
        if (p.TryGet<ChromaticAberration>(out var ca)) { ca.active = true; ca.intensity.Override(0f); }
        if (p.TryGet<LensDistortion>(out var ld)) { ld.intensity.Override(0f); ld.scale.Override(1f); }   // yerine BodycamSikistirma balıkgözü
        if (p.TryGet<ColorAdjustments>(out var ra)) { ra.contrast.Override(10f); ra.saturation.Override(-6f); }   // assetlerin orijinal renkleri korunsun
        var sn = IsikGercekci.Bilesen<BodycamSansur>(p);
        sn.yogunluk.Override(1f);
        EditorUtility.SetDirty(p); AssetDatabase.SaveAssets();
        var fener = GameObject.Find("Fener");
        if (fener) { var l = fener.GetComponent<Light>(); l.intensity = 330f; l.innerSpotAngle = 30f; }
        if (!EskiIsik) IsikGercekci.Hepsi();
    }
    public static bool EskiIsik;
}
