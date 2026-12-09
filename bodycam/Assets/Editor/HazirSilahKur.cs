using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Hazır FPS tabanca paketini (CC BY: Cransh / bumstrum / raimeiyonke) bodycam oyuncusuna bağlar ve kare kare görüntüler.
public static class HazirSilahKur
{
    const string K = "Assets/Bodycam/Hazir/FPSTabanca";
    const string FBX = "FPSTabancaG17.fbx";   // XD sub-compact yerine tam boy Glock 17 (CC BY, Fab/Baskin/silah/g17_olight); Araclar/silah_cizim/glock_degistir.py

    static Material Mat(string ad, string renk, string nor, string mask)
    {
        string yol = $"{K}/{ad}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, yol); }
        m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{K}/Dokular/{renk}"));
        m.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{K}/Dokular/{nor}")); m.SetFloat("_NormalScale", ad.Contains("Silah") ? 1.2f : 0.7f);
        m.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{K}/Dokular/{mask}"));
        bool silahMi = ad.Contains("Silah");
        m.SetFloat("_MetallicRemapMax", silahMi ? 0.35f : 0f); m.SetFloat("_SmoothnessRemapMax", silahMi ? 0.62f : 0.22f); m.SetFloat("_AORemapMax", 1f);
        m.SetColor("_BaseColor", silahMi ? Color.white : new Color(0.62f, 0.62f, 0.64f));   // koyu taktik eldiven, ama gündüzde siyah leke gibi görünmesin
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
    }

    public static void Hazirla()
    {
        foreach (var f in Directory.GetFiles($"{K}/Dokular"))
        {
            if (f.EndsWith(".meta")) continue;
            var imp = AssetImporter.GetAtPath(f.Replace("\\", "/")) as TextureImporter; if (imp == null) continue;
            if (f.Contains("_normal")) imp.textureType = TextureImporterType.NormalMap;
            imp.sRGBTexture = f.Contains("_renk"); imp.maxTextureSize = 2048; imp.SaveAndReimport();
        }
        var mi = (ModelImporter)AssetImporter.GetAtPath($"{K}/{FBX}");
        if (mi.animationType != ModelImporterAnimationType.Legacy || !mi.importAnimation)
        { mi.animationType = ModelImporterAnimationType.Legacy; mi.importAnimation = true; mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.SaveAndReimport(); }
    }

    /// <summary>Oyuncunun kamerasına hazır görüş modelini kurar (kendi tabancamızı kapatır).</summary>
    public static HazirSilah Kur(GameObject oyuncu)
    {
        Hazirla();
        var kol = Mat("M_HazirKol", "kol_renk.jpg", "kol_normal.png", "kol_maske.png");
        var sil = Mat("M_HazirSilah", "silah_renk.jpg", "silah_normal.png", "silah_maske.png");
        var g17 = new System.Collections.Generic.Dictionary<string, Material>();
        foreach (var p in new[] { "govde", "surgu", "sarjor" }) g17[p] = Mat("M_G17_Silah_" + p, $"G17_{p}_renk.png", $"G17_{p}_normal.png", $"G17_{p}_maske.png");
        var kam = oyuncu.GetComponentInChildren<Camera>().transform;
        var eski = kam.Find("GorusModeli"); if (eski) eski.gameObject.SetActive(false);
        var sk = oyuncu.GetComponent<SilahKontrol>(); if (sk) sk.enabled = false;

        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{K}/{FBX}");
        var g = (GameObject)PrefabUtility.InstantiatePrefab(fbx); g.name = "GorusModeliHazir";
        g.transform.SetParent(kam, false);
        var silahR = new System.Collections.Generic.List<Renderer>();
        foreach (var r in g.GetComponentsInChildren<Renderer>())
        {
            bool kolMu = r.name.ToLower().Contains("arm");
            if (r.name.ToLower().Contains("ico")) { r.enabled = false; continue; }
            var hedefMat = kolMu ? kol : sil;
            foreach (var kv in g17) if (r.name.Contains("G17_" + kv.Key)) hedefMat = kv.Value;
            var mats = r.sharedMaterials; for (int i = 0; i < mats.Length; i++) mats[i] = hedefMat; r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
            if (!kolMu) silahR.Add(r);
        }
        var anim = g.GetComponent<Animation>() ?? g.AddComponent<Animation>();
        // klipleri Animation'a ekle (Legacy içe aktarma)
        foreach (var c in AnimationUtility.GetAnimationClips(g)) if (anim.GetClip(c.name) == null) anim.AddClip(c, c.name);
        string bekle = HazirSilah.Klip(anim, "FPS_Pistol_Idle");
        anim.clip = anim.GetClip(bekle); anim.playAutomatically = true;

        // hizalama: bekleme pozunun ilk karesinde silah merkezi kameranın önünde, sağ altta; namlu ileri
        anim.GetClip(bekle).SampleAnimation(g, 0f);
        Bounds Kutu(System.Collections.Generic.IEnumerable<Renderer> rs) { Bounds b = default; bool ilk = true; foreach (var r in rs) { if (ilk) { b = r.bounds; ilk = false; } else b.Encapsulate(r.bounds); } return b; }
        var kolR = new System.Collections.Generic.List<Renderer>(); foreach (var r in g.GetComponentsInChildren<Renderer>()) if (r.enabled && !silahR.Contains(r)) kolR.Add(r);
        Vector3 gs = kam.InverseTransformPoint(Kutu(silahR).center), ks = kam.InverseTransformPoint(Kutu(kolR).center);
        Vector3 f = (gs - ks); f.y = 0; f.Normalize();
        var don = Quaternion.FromToRotation(f, Vector3.forward);
        g.transform.localRotation = don * g.transform.localRotation;
        gs = kam.InverseTransformPoint(Kutu(silahR).center);
        Vector3 hedef = new Vector3(0.055f, -0.135f, 0.29f);
        g.transform.localPosition += hedef - gs;
        Debug.Log($"HAZIR hizalama ileri={f} silah={gs} kol={ks} klipler={anim.GetClipCount()}");

        var h = g.AddComponent<HazirSilah>(); h.anim = anim; h.govdeKontrol = oyuncu.GetComponent<BodycamKontrol>();
        h.silahParcalari = silahR.ToArray(); h.temelKonum = g.transform.localPosition; h.temelDonus = g.transform.localRotation;
        { var gm = Kutu(silahR).center; var yerel = g.transform.InverseTransformPoint(gm); h.pivot = Vector3.Scale(g.transform.localScale, yerel); }
        h.kovanOrnegi = GameObject.Find("KovanSablon");
        h.alevMalzeme = AssetDatabase.LoadAssetAtPath<Material>("Assets/Bodycam/Malzemeler/M_NamluAlevi.mat");
        h.mermiIziMalzeme = AssetDatabase.LoadAssetAtPath<Material>("Assets/Bodycam/Malzemeler/M_MermiIzi.mat");
        return h;
    }

    public static void Goruntule()
    {
        AtolyeKurucu.Kur();
        var oyuncu = GameObject.Find("Oyuncu"); var kam = oyuncu.GetComponentInChildren<Camera>();
        var h = Kur(oyuncu);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        var hacim = Object.FindFirstObjectByType<Volume>();
        if (hacim.sharedProfile.TryGet<Exposure>(out var poz)) poz.adaptationMode.Override(AdaptationMode.Fixed);
        var ay = oyuncu.GetComponent<BodycamArayuz>(); ay.enabled = false; ay.enabled = true;
        var anim = h.anim; var g = h.gameObject;
        (string parca, float oran, string ad)[] kareler = {
            ("FPS_Pistol_Idle", 0f, "hazir_1_bekleme"), ("FPS_Pistol_Fire", 0.15f, "hazir_2_ates"), ("FPS_Pistol_Fire", 0.45f, "hazir_3_ates_sonra"),
            ("Reload_easy", 0.25f, "hazir_4_sarjor_cikiyor"), ("Reload_easy", 0.55f, "hazir_5_yeni_sarjor"), ("Reload_easy", 0.8f, "hazir_6_takiliyor"),
            ("Reload_full", 0.35f, "hazir_7_tam_degisim"), ("Reload_full", 0.75f, "hazir_8_surgu_birak"), ("FPS_Pistol_Walk", 0.5f, "hazir_9_yuruyus") };
        oyuncu.transform.position = new Vector3(-0.15f, 0f, 1.2f); oyuncu.transform.rotation = Quaternion.Euler(0, 4, 0);
        var kk = oyuncu.GetComponent<BodycamKontrol>();
        kam.transform.localPosition = kk.gogusKonumu; kam.transform.localRotation = Quaternion.Euler(kk.gogusEgimi + 2, 0, 1.0f);
        // hata ayıklama: en çok hareket eden kemik (bekleme ↔ tam şarjör değişimi ortası)
        { var kb = anim.GetClip(HazirSilah.Klip(anim, "FPS_Pistol_Idle")); var kr = anim.GetClip(HazirSilah.Klip(anim, "Reload_full"));
          var ts = g.GetComponentsInChildren<Transform>(); var p0 = new Vector3[ts.Length];
          kb.SampleAnimation(g, 0f); for (int i = 0; i < ts.Length; i++) p0[i] = ts[i].position;
          kr.SampleAnimation(g, kr.length * 0.5f); float enb = 0; string ad0 = "";
          for (int i = 0; i < ts.Length; i++) { float d = (ts[i].position - p0[i]).magnitude; if (d > enb) { enb = d; ad0 = ts[i].name; } }
          Debug.Log($"HAZIR en cok hareket eden {ad0} {enb:F3} m; klip uzunlugu {kr.length:F2}s");
          var smr = g.GetComponentInChildren<SkinnedMeshRenderer>(); Debug.Log("HAZIR smr kok kemik " + (smr && smr.rootBone ? smr.rootBone.name : "yok") + " kemik sayisi " + (smr ? smr.bones.Length : 0)); }
        foreach (var (parca, oran, ad) in kareler)
        {
            var klip = anim.GetClip(HazirSilah.Klip(anim, parca)); if (klip == null) { Debug.LogError("HATA klip yok " + parca); continue; }
            klip.SampleAnimation(g, klip.length * oran);
            g.transform.localPosition = h.temelKonum; g.transform.localRotation = h.temelDonus;
            var gecici = new System.Collections.Generic.List<GameObject>();
            foreach (var smr in g.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.forceMatrixRecalculationPerRender = true;   // toplu modda her çizimde kemik matrislerini yenile
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32); kam.targetTexture = rt;
            for (int i = 0; i < 16; i++) kam.Render();
            RenderTexture.active = rt; var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.GetFullPath($"Logs/{ad}.png"), tex.EncodeToPNG());
            kam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt);
            foreach (var k in gecici) Object.DestroyImmediate(k);
            foreach (var smr in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (!smr.name.ToLower().Contains("ico")) smr.enabled = true;
        }
        Debug.Log("TAMAM hazır silah görüntüleri");
    }
}
