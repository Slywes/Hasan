using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Bıçak: kullanıcının Fab'den indirdiği "Knife FPS Animations" paketi (eller + ViperFANG karambit + animasyonlar).
// Eller diğer silahlarla aynı zeytin tonuna boyanır (T_Hands_birlik_renk.png). Animasyonlar Legacy olarak içe aktarılır:
// bekleme 0. katmanda döngü, savurma/saplama/inceleme/çekme 1. katmanda (bitince beklemeye döner).
public static class KarambitKur
{
    const string K = "Assets/Knife_FPS_Animations/Art";
    public static bool Var => File.Exists($"{K}/Character/Mesh/Hands_rig.fbx");

    static void Legacy(string yol)
    {
        if (!(AssetImporter.GetAtPath(yol) is ModelImporter mi)) return;
        if (mi.animationType != ModelImporterAnimationType.Legacy || !mi.importAnimation || mi.materialImportMode != ModelImporterMaterialImportMode.None)
        { mi.animationType = ModelImporterAnimationType.Legacy; mi.importAnimation = true; mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importCameras = false; mi.importLights = false; mi.SaveAndReimport(); }
    }

    static Texture2D Doku(string yol, bool normal, bool srgb)
    {
        if (AssetImporter.GetAtPath(yol) is TextureImporter ti)
        {
            bool d = false;
            if (normal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; d = true; }
            if (!normal && ti.sRGBTexture != srgb) { ti.sRGBTexture = srgb; d = true; }
            if (d) ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
    }

    static Material Mat(string ad, string renk, string nor, string mask, float metalMax, float puruzMax)
    {
        string yol = $"{K}/{ad}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (!m) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, yol); }
        m.shader = Shader.Find("HDRP/Lit");
        m.SetTexture("_BaseColorMap", Doku(renk, false, true)); m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_NormalMap", Doku(nor, true, false)); m.SetFloat("_NormalScale", 1f);
        m.SetTexture("_MaskMap", Doku(mask, false, false));
        m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", metalMax); m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", puruzMax);
        m.SetFloat("_AORemapMin", 0); m.SetFloat("_AORemapMax", 1);
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
    }

    public static HazirSilah Kur(GameObject oyuncu)
    {
        string eller = $"{K}/Character/Mesh/Hands_rig.fbx", bicak = $"{K}/Weapon/Mesh/SKM_Knife.fbx";
        Legacy(eller); Legacy(bicak);
        var animDosyalari = Directory.GetFiles($"{K}/Character/Animations", "AS_Hands_*.fbx").Select(p => p.Replace("\\", "/")).ToArray();
        foreach (var a in animDosyalari) Legacy(a);

        var elM = Mat("M_Karambit_Eller", $"{K}/Character/Textures/2k/T_Hands_birlik_renk.png", $"{K}/Character/Textures/2k/T_Hands_Normal.png", $"{K}/Character/Textures/2k/T_Hands_HDRPMASK.png", 0.2f, 0.55f);
        var bM = Mat("M_Karambit", $"{K}/Weapon/Textures/2k/T_ViperFANG_2k_BaseColor.png", $"{K}/Weapon/Textures/2k/T_ViperFANG_2k_Normal.png", $"{K}/Weapon/Textures/2k/T_ViperFANG_HDRPMASK.png", 1f, 0.9f);

        var kam = oyuncu.GetComponentInChildren<Camera>().transform;
        var g = new GameObject("Silah_Bicak"); g.transform.SetParent(kam, false);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(eller)); model.name = "Eller";
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.transform.SetParent(g.transform, false);
        var kolR = new List<Renderer>();
        foreach (var r in model.GetComponentsInChildren<Renderer>(true))
        {
            var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = elM; r.sharedMaterials = ms;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            if (r is SkinnedMeshRenderer smr) { smr.updateWhenOffscreen = true; smr.forceMatrixRecalculationPerRender = true; }
            kolR.Add(r);
        }
        // paketteki ikinci kol ağı (Hands_LP.001) ayrı bir LOD/kol; tek kol seti yeterli
        var ikinci = kolR.FirstOrDefault(r => r.name.EndsWith(".001") || r.name.EndsWith("_001")); if (ikinci && kolR.Count > 1) { ikinci.enabled = false; kolR.Remove(ikinci); }

        // karambit: animasyonlu "weapon_r" yuvasına
        Transform Bul(string ad) => model.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == ad);
        var yuva = Bul("weapon_r") ?? Bul("hand_r");
        var b = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(bicak)); b.name = "Karambit";
        PrefabUtility.UnpackPrefabInstance(b, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        b.transform.SetParent(yuva, false); b.transform.localPosition = Vector3.zero; b.transform.localRotation = Quaternion.identity;
        var bicakR = b.GetComponentsInChildren<Renderer>(true).ToList();
        foreach (var r in bicakR) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = bM; r.sharedMaterials = ms; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; if (r is SkinnedMeshRenderer smr) { smr.updateWhenOffscreen = true; smr.forceMatrixRecalculationPerRender = true; } }

        // animasyonlar
        var anim = model.GetComponent<Animation>() ?? model.AddComponent<Animation>();
        foreach (var dosya in animDosyalari)
        {
            string kisa = Path.GetFileNameWithoutExtension(dosya).Replace("AS_Hands_", "");
            var klip = AssetDatabase.LoadAllAssetsAtPath(dosya).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
            if (!klip) continue;
            if (anim.GetClip(kisa) != null) anim.RemoveClip(kisa);
            anim.AddClip(klip, kisa);
        }
        foreach (AnimationState s in anim)
        {
            bool dongu = s.name == "idle" || s.name == "sprint" || s.name == "empty";
            s.wrapMode = dongu ? WrapMode.Loop : WrapMode.Once; s.layer = dongu ? 0 : 1;
        }
        anim.clip = anim.GetClip("idle"); anim.playAutomatically = true;
        Debug.Log("KARAMBIT klipler: " + string.Join(", ", anim.Cast<AnimationState>().Select(s => $"{s.name}({s.length:F2}s)")));

        // hizalama: bekleme pozunda başın (kamera noktası) oyuncu kamerasına oturması; bıçak kolların önünde
        anim.GetClip("idle").SampleAnimation(model, 0f);
        Bounds Kutu(IEnumerable<Renderer> rs) { Bounds bb = default; bool ilk = true; foreach (var r in rs) { if (ilk) { bb = r.bounds; ilk = false; } else bb.Encapsulate(r.bounds); } return bb; }
        var bas = Bul("head") ?? Bul("neck_02");
        Vector3 kc = g.transform.InverseTransformPoint(Kutu(kolR).center), bc = g.transform.InverseTransformPoint(Kutu(bicakR).center);
        Vector3 bp = bas ? g.transform.InverseTransformPoint(bas.position) : Vector3.zero;
        // paketin kendi kamera hedefi: baş kemiğinde (-0.0693, 0.0124, 0), dönüş (0.5,-0.5,0.5,0.5) → bu poz oyuncu kamerasına oturur
        var hedef = new GameObject("KameraHedef").transform; hedef.SetParent(bas ? bas : model.transform, false);
        hedef.localPosition = new Vector3(-0.0693f, 0.0124f, 0f); hedef.localRotation = new Quaternion(0.5f, -0.5f, 0.5f, 0.5f);
        var relRot = Quaternion.Inverse(g.transform.rotation) * hedef.rotation; var relPos = g.transform.InverseTransformPoint(hedef.position);
        g.transform.localRotation = Quaternion.Inverse(relRot);
        g.transform.localPosition = -(g.transform.localRotation * relPos) + new Vector3(0.01f, -0.07f, 0.09f);   // geniş göğüs kamerası: eller biraz ileri ve aşağı (kollar yayık görünmesin)
        Object.DestroyImmediate(hedef.gameObject);
        var ileri = g.transform.localRotation * Vector3.forward;
        Debug.Log($"KARAMBIT hizalama ileri={ileri} bas={bp} kollar={kc} bicak={bc} konum={g.transform.localPosition}");

        var h = g.AddComponent<HazirSilah>(); h.anim = anim; h.govdeKontrol = oyuncu.GetComponent<BodycamKontrol>();
        h.ad = "Bicak"; h.yakin = true; h.hasar = 55f; h.atisAraligi = 0.6f; h.otomatik = false; h.sarjorKapasite = h.mermi = 1;
        h.kBekle = "idle"; h.kYuru = ""; h.kKos = ""; h.kAtes = "swing_0"; h.kKolay = "inspect"; h.kTam = "inspect"; h.kCek = anim.GetClip("quick_draw") ? "quick_draw" : "draw";
        h.yakinKlipleri = new[] { "swing_0", "swing_1", "swing_2", "swing_3" }.Where(n => anim.GetClip(n)).ToArray();
        h.silahParcalari = bicakR.ToArray(); h.temelKonum = g.transform.localPosition; h.temelDonus = g.transform.localRotation;
        { var yerel = g.transform.InverseTransformPoint(Kutu(bicakR).center); h.pivot = yerel; }
        h.kovanOrnegi = null; h.atisSesleri = new AudioClip[0];
        h.alcakKonum = Vector3.zero; h.alcakAci = Vector3.zero; h.nisanKonum = Vector3.zero; h.nisanAci = Vector3.zero;
        h.alevMalzeme = AssetDatabase.LoadAssetAtPath<Material>("Assets/Bodycam/Malzemeler/M_NamluAlevi.mat");
        h.mermiIziMalzeme = AssetDatabase.LoadAssetAtPath<Material>("Assets/Bodycam/Malzemeler/M_MermiIzi.mat");
        return h;
    }
}
