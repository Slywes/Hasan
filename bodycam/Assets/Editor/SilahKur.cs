using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Birinci şahıs silah paketlerini (ccransh, CC BY) kurar: Legacy animasyon, HDRP malzemeleri, ölçek ve hizalama, silah tanımı.
// Tabanca HazirSilahKur ile kurulur; burada tüfek (susturuculu), AK-74M ve Benelli M4 pompalı.
public static class SilahKur
{
    const string K = "Assets/Bodycam/Hazir/FPSSilahlar";
    const string SES = "Assets/Bodycam/Ses/Gercek";

    public class Tanim
    {
        public string ad, klasor, fbx; public string[] kolMalzemeleri;
        public float uzunluk; public Vector3 ofset = Vector3.zero;
        public string bekle, yuru, kos, ates, kolay, tam, cek;
        public bool otomatik, tekTek; public int kap = 30, sacma = 1; public float aralik = 0.1f, hasar = 34, sapma = 1f, tepme = 0.6f, sarsinti = 2.5f;
        public string[] sesler; public string sarjorSes;
        public float kamTepme = 1f, kamYatay = 0.3f, kamToparlanma = 0.07f;   // kameraya düşen namlu kalkışı (derece) ve geri gelme yarı ömrü
        public string govde; public float govdeBoy = 0.65f; public string nisangah;   // paketin silah gövdesi yerine başka model (kollar/animasyon aynı) + üstte nişangâh
        public Tanim Kopya() => (Tanim)MemberwiseClone();
    }

    public static readonly Tanim TUFEK = new Tanim
    {
        ad = "Tufek", klasor = "Tufek", fbx = "Tufek.fbx", kolMalzemeleri = new[] { "arms" }, uzunluk = 0.95f,
        bekle = "Anim_Idle", yuru = "Anim_Walk", kos = "Anim_Run", ates = "Anim_Shoot", kolay = "Reload_Fast", tam = "Reload_Fast", cek = "Anim_Draw",
        otomatik = true, kap = 30, aralik = 0.085f, hasar = 30, sapma = 1.1f, tepme = 0.6f, sarsinti = 2.3f, sesler = new[] { "tufek_seri_0", "tufek_seri_1", "tufek_0" }, sarjorSes = "sarjor", kamTepme = 1.25f, kamYatay = 0.3f, kamToparlanma = 0.07f
    };
    public static readonly Tanim AK = new Tanim
    {
        ad = "AK74", klasor = "AK74", fbx = "AK74.fbx", kolMalzemeleri = new[] { "arms" }, uzunluk = 0.94f,
        bekle = "AK_Idle", yuru = "AK_Walk", kos = "AK_Run", ates = "AK_Shot", kolay = "AK_Reload", tam = "AK_Reload_full", cek = "AK_Draw",
        otomatik = true, kap = 30, aralik = 0.1f, hasar = 36, sapma = 1.4f, tepme = 0.6f, sarsinti = 2.6f, sesler = new[] { "tufek_seri_0", "tufek_seri_1" }, sarjorSes = "sarjor", kamTepme = 1.4f, kamYatay = 0.4f, kamToparlanma = 0.08f
    };
    public static readonly Tanim POMPALI = new Tanim
    {
        ad = "Pompali", klasor = "Benelli", fbx = "Benelli.fbx", kolMalzemeleri = new[] { "glove", "sleeve", "skin" }, uzunluk = 1.0f,
        bekle = "M4_Idle", yuru = "M4_Walk", kos = "M4_Run", ates = "M4_Fire", kolay = "ReloadOne_type1", tam = "ReloadOne_type1", cek = "",
        otomatik = false, tekTek = true, kap = 7, sacma = 8, aralik = 0.3f, hasar = 20, sapma = 3.5f, tepme = 1.5f, sarsinti = 7f, sesler = new[] { "pompali2_0", "pompali_0" }, sarjorSes = "pompa", kamTepme = 6f, kamYatay = 1.2f, kamToparlanma = 0.12f
    };

    // M2: tüfek kolları/animasyonlarıyla farklı gövdeler
    public static readonly Tanim VECTOR = Turet(TUFEK, t => { t.ad = "Vector"; t.govde = "Assets/Fab/SWATOperator/Silah/Vector.fbx"; t.govdeBoy = 0.62f; t.nisangah = "eotech";
        t.aralik = 0.055f; t.hasar = 25; t.sapma = 0.95f; t.tepme = 0.32f; t.sarsinti = 1.4f; t.kap = 30; t.kamTepme = 0.6f; t.kamYatay = 0.18f; });
    public static readonly Tanim MP5 = Turet(TUFEK, t => { t.ad = "MP5"; t.govde = "Assets/Fab/Baskin/silah/mp5/mp5.glb"; t.govdeBoy = 0.68f; t.nisangah = "kirmizi";
        t.aralik = 0.075f; t.hasar = 27; t.sapma = 1.0f; t.tepme = 0.38f; t.sarsinti = 1.6f; t.kap = 30; t.kamTepme = 0.7f; t.kamYatay = 0.2f; });
    static Tanim Turet(Tanim k, System.Action<Tanim> f) { var t = k.Kopya(); f(t); return t; }

    static Material VectorMalzeme()
    {
        const string D = "Assets/Fab/SWATOperator/Silah/Dokular/Siyah";
        string yol = "Assets/Fab/SWATOperator/Silah/M_Vector.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol); if (!m) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, yol); }
        var renk = Doku($"{D}/KSVR_BaseColor.png", false, true); var nor = Doku($"{D}/KSVR_Normal.png", true, false); var mask = Doku($"{D}/KSVR_MaskMap.png", false, false);
        if (renk) m.SetTexture("_BaseColorMap", renk); if (nor) m.SetTexture("_NormalMap", nor);
        if (mask) { m.SetTexture("_MaskMap", mask); m.SetFloat("_MetallicRemapMax", 1f); m.SetFloat("_SmoothnessRemapMax", 1f); m.SetFloat("_AORemapMax", 1f); }
        m.SetColor("_BaseColor", Color.white); HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
    }

    /// <summary>Paketin silah gövdesini gizler, yerine t.govde modelini silah kemiğine bağlar (animasyonla oynar); üstüne nişangâh.</summary>
    static void GovdeDegistir(GameObject g, List<Renderer> silahR, Tanim t, Transform kam)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(t.govde) == null) { Debug.LogWarning("GOVDE yok " + t.govde); return; }
        var ana = silahR.OrderByDescending(r => r.bounds.size.magnitude).FirstOrDefault(); if (!ana) return;
        Vector3 L(Vector3 w) => kam.InverseTransformPoint(w);
        // eski gövdenin kamera uzayındaki kutusu: iskeletli ağın bekleme pozundaki gerçek köşe noktalarından (editörde SMR.bounds güncellenmez)
        Vector3 mn = Vector3.positiveInfinity, mx = Vector3.negativeInfinity;
        foreach (var r in silahR)
        {
            Vector3[] vs; Matrix4x4 m;
            if (r is SkinnedMeshRenderer sm && sm.sharedMesh) { var bm = new Mesh(); sm.BakeMesh(bm); vs = bm.vertices; m = Matrix4x4.TRS(sm.transform.position, sm.transform.rotation, Vector3.one); Object.DestroyImmediate(bm); }
            else if (r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh) { vs = mf.sharedMesh.vertices; m = r.transform.localToWorldMatrix; }
            else continue;
            foreach (var v in vs) { var p = L(m.MultiplyPoint3x4(v)); mn = Vector3.Min(mn, p); mx = Vector3.Max(mx, p); }
        }
        if (!(mx.x > mn.x)) { var bb = ana.bounds; mn = L(bb.min); mx = L(bb.max); }
        foreach (var r in silahR) r.enabled = false;
        var (kok, nb) = TakimKur.TufekYol(t.govde, t.govdeBoy, t.ad, t.ad == "Vector" ? VectorMalzeme() : null);
        kok.SetParent(kam, false); kok.localRotation = Quaternion.identity;
        // dipçik (arka) eskisinin arka ucuna, yükseklik/yanal merkez eskisinin merkezine
        var yb = Kutu(kok.GetComponentsInChildren<Renderer>()); Vector3 ymn = L(yb.min), ymx = L(yb.max);
        var hedef = new Vector3((mn.x + mx.x) * 0.5f, (mn.y + mx.y) * 0.5f + 0.01f, mn.z + 0.04f);
        var simdi = new Vector3((ymn.x + ymx.x) * 0.5f, (ymn.y + ymx.y) * 0.5f, ymn.z);
        kok.localPosition += hedef - simdi;
        var kemik = g.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "ACRRifle") ?? ana.transform;
        kok.SetParent(kemik, true);
        foreach (var r in kok.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
        // nişangâh: üst ray, gövdenin arka %40'ında
        string ny = t.nisangah == "eotech" ? "Assets/Fab/Baskin/silah/eotech_exps3/eotech_exps3.glb" : t.nisangah == "kirmizi" ? "Assets/Fab/Baskin/silah/red_dot/red_dot.glb" : null;
        if (ny != null && AssetDatabase.LoadAssetAtPath<GameObject>(ny))
        {
            var (nk, _) = TakimKur.TufekYol(ny, t.nisangah == "eotech" ? 0.1f : 0.07f, t.ad + "_Nisangah");
            nk.SetParent(kam, false); nk.localRotation = Quaternion.identity;
            var gb = Kutu(kok.GetComponentsInChildren<Renderer>()); Vector3 gmn = L(gb.min), gmx = L(gb.max);
            var nb2 = Kutu(nk.GetComponentsInChildren<Renderer>()); Vector3 nmn = L(nb2.min), nmx = L(nb2.max);
            var nh = new Vector3((gmn.x + gmx.x) * 0.5f, gmx.y, Mathf.Lerp(gmn.z, gmx.z, 0.42f));
            var ns = new Vector3((nmn.x + nmx.x) * 0.5f, nmn.y, (nmn.z + nmx.z) * 0.5f);
            nk.localPosition += nh - ns - new Vector3(0, 0.004f, 0);
            nk.SetParent(kemik, true);
            foreach (var r in nk.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
        }
        Debug.Log($"GOVDE {t.ad} değişti kemik={kemik.name} eski={mx - mn}");
    }

    static Texture2D Doku(string yol, bool normal, bool srgb)
    {
        var imp = AssetImporter.GetAtPath(yol) as TextureImporter; if (imp == null) return null;
        bool degis = false;
        if (normal && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; degis = true; }
        if (imp.sRGBTexture != srgb) { imp.sRGBTexture = srgb; degis = true; }
        if (degis) imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
    }

    static Material Malzeme(Tanim t, string ad, bool kol)
    {
        string d = $"{K}/{t.klasor}/Dokular", yol = $"{K}/{t.klasor}/M_{t.ad}_{ad}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, yol); }
        var renk = Doku(File.Exists($"{d}/{ad}_birlik_renk.png") ? $"{d}/{ad}_birlik_renk.png" : $"{d}/{ad}_renk.png", false, true); var nor = Doku($"{d}/{ad}_normal.png", true, false); var mask = Doku($"{d}/{ad}_maske.png", false, false);
        if (renk) m.SetTexture("_BaseColorMap", renk); if (nor) { m.SetTexture("_NormalMap", nor); m.SetFloat("_NormalScale", 1f); }
        if (mask) { m.SetTexture("_MaskMap", mask); m.SetFloat("_MetallicRemapMax", kol ? 0f : 0.9f); m.SetFloat("_SmoothnessRemapMax", kol ? 0.5f : 0.8f); m.SetFloat("_AORemapMax", 1f); }
        else { m.SetFloat("_Metallic", 0); m.SetFloat("_Smoothness", 0.3f); }
        m.SetColor("_BaseColor", Color.white);
        if (ad == "Scope" || ad.Contains("Opacity")) { m.SetFloat("_AlphaCutoffEnable", 0); }
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
    }

    static Bounds Kutu(IEnumerable<Renderer> rs) { Bounds b = default; bool ilk = true; foreach (var r in rs) { if (ilk) { b = r.bounds; ilk = false; } else b.Encapsulate(r.bounds); } return b; }

    public static HazirSilah Kur(GameObject oyuncu, Tanim t)
    {
        string yol = $"{K}/{t.klasor}/{t.fbx}";
        var mi = (ModelImporter)AssetImporter.GetAtPath(yol);
        if (mi.animationType != ModelImporterAnimationType.Legacy || !mi.importAnimation || mi.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription)
        { mi.animationType = ModelImporterAnimationType.Legacy; mi.importAnimation = true; mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; mi.importCameras = false; mi.importLights = false; mi.SaveAndReimport(); }
        var kam = oyuncu.GetComponentInChildren<Camera>().transform;
        // kapsayıcı: paket animasyonları modelin kökünü de oynatır; hizalama kapsayıcıya uygulanır
        var g = new GameObject("Silah_" + t.ad); g.transform.SetParent(kam, false);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(yol)); model.name = "Model";
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.transform.SetParent(g.transform, false);
        foreach (var c in g.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c);
        foreach (var c in g.GetComponentsInChildren<AudioListener>(true)) Object.DestroyImmediate(c);
        foreach (var c in g.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(c);
        var silahR = new List<Renderer>(); var kolR = new List<Renderer>(); var cache = new Dictionary<string, Material>();
        foreach (var r in g.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials; bool kolMu = false;
            for (int i = 0; i < mats.Length; i++)
            {
                string ad = mats[i] ? mats[i].name.Replace(" (Instance)", "") : "x";
                bool k = t.kolMalzemeleri.Any(x => ad.ToLower().Contains(x)); kolMu |= k;
                if (!cache.TryGetValue(ad, out var m)) cache[ad] = m = Malzeme(t, ad, k);
                mats[i] = m;
            }
            r.sharedMaterials = mats; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;   // gövde gölgesi kolları karartmasın
            if (r is SkinnedMeshRenderer smr) { smr.updateWhenOffscreen = true; smr.forceMatrixRecalculationPerRender = true; }
            (kolMu ? kolR : silahR).Add(r);
        }
        var anim = model.GetComponent<Animation>() ?? model.AddComponent<Animation>();
        foreach (var c in AnimationUtility.GetAnimationClips(model)) if (anim.GetClip(c.name) == null) anim.AddClip(c, c.name);
        string bekle = HazirSilah.Klip(anim, t.bekle);
        if (bekle == null) { Debug.LogError($"HATA {t.ad}: bekleme klibi yok; klipler: " + string.Join(", ", AnimationUtility.GetAnimationClips(model).Select(c => c.name))); return null; }
        anim.clip = anim.GetClip(bekle); anim.playAutomatically = true;

        // hizalama: paketin kendi kamera kemiği (Head_Cam / pose_controller) oyuncu kamerasına oturtulur → paketin tasarlandığı kadraj
        anim.GetClip(bekle).SampleAnimation(model, 0f);
        var ana = silahR.OrderByDescending(r => r is SkinnedMeshRenderer sm && sm.sharedMesh ? sm.sharedMesh.vertexCount : (r.TryGetComponent<MeshFilter>(out var mf2) && mf2.sharedMesh ? mf2.sharedMesh.vertexCount : 0)).Take(1).ToList();
        var kamKemik = g.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "Head_Cam" || x.name == "Camera");
        Vector3 kamP = kamKemik ? g.transform.InverseTransformPoint(kamKemik.position) : Vector3.zero;
        Vector3 kc = g.transform.InverseTransformPoint(Kutu(kolR.Count > 0 ? kolR : silahR).center), gc = g.transform.InverseTransformPoint(Kutu(ana).center);
        var dd = gc - kc; dd.y = 0;   // namlu kolların önünde
        Vector3 ileri = Mathf.Abs(dd.x) > Mathf.Abs(dd.z) ? new Vector3(Mathf.Sign(dd.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(dd.z));
        var R = Quaternion.Inverse(Quaternion.LookRotation(ileri, Vector3.up));
        var ab = Kutu(ana); var ae = g.transform.InverseTransformVector(ab.size); float boy = Mathf.Max(Mathf.Abs(ae.x), Mathf.Abs(ae.y), Mathf.Abs(ae.z));
        float olc = boy > 1e-4f ? t.uzunluk / boy : 1f;
        g.transform.localRotation = R; g.transform.localScale = Vector3.one * olc;
        if (kamKemik) g.transform.localPosition = -(R * kamP) * olc + t.ofset;
        else g.transform.localPosition = new Vector3(0.06f, -0.15f, 0.34f) - (R * gc) * olc;
        Debug.Log($"EKSEN {t.ad} kemik={(kamKemik ? kamKemik.name : "-")} kamP={kamP} kc={kc} gc={gc} ileri={ileri} boy={boy:F3} olcek={olc:F4} konum={g.transform.localPosition}");
        var h = g.AddComponent<HazirSilah>(); h.anim = anim; h.govdeKontrol = oyuncu.GetComponent<BodycamKontrol>();
        h.ad = t.ad; h.kBekle = t.bekle; h.kYuru = t.yuru; h.kKos = t.kos; h.kAtes = t.ates; h.kKolay = t.kolay; h.kTam = t.tam; h.kCek = t.cek;
        h.kameraTepme = t.kamTepme; h.kameraYatay = t.kamYatay; h.kameraToparlanma = t.kamToparlanma;
        h.otomatik = t.otomatik; h.tekTekDoldur = t.tekTek; h.sarjorKapasite = h.mermi = t.kap; h.sacma = t.sacma; h.atisAraligi = t.aralik; h.hasar = t.hasar; h.sapma = t.sapma; h.tepmeCarpani = t.tepme; h.sarsinti = t.sarsinti;
        h.atisSesleri = t.sesler.Select(s => AssetDatabase.LoadAssetAtPath<AudioClip>($"{SES}/{s}.wav")).Where(c => c).ToArray();
        h.sarjorSesi = AssetDatabase.LoadAssetAtPath<AudioClip>($"{SES}/{t.sarjorSes}.wav");
        if (!string.IsNullOrEmpty(t.govde)) { GovdeDegistir(g, silahR, t, kam); silahR = g.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !kolR.Contains(r)).ToList(); }
        h.silahParcalari = silahR.ToArray(); h.temelKonum = g.transform.localPosition; h.temelDonus = g.transform.localRotation;
        // dönüş merkezi: kolların ortası (omuz-el arası); tüfek alçak tutuşta namlu aşağı, dipçik omuzda kalır
        h.pivot = g.transform.localRotation * (kc * olc);
        h.alcakKonum = new Vector3(0.02f, -0.02f, -0.03f); h.nisanKonum = new Vector3(-0.015f, 0.015f, 0.0f);
        h.alcakAci = new Vector3(10f, -5f, -5f); h.nisanAci = new Vector3(-1f, 0f, 0f);
        h.kovanOrnegi = t.sacma > 1 ? null : GameObject.Find("KovanSablon");
        h.alevMalzeme = AssetDatabase.LoadAssetAtPath<Material>("Assets/Bodycam/Malzemeler/M_NamluAlevi.mat");
        h.mermiIziMalzeme = AssetDatabase.LoadAssetAtPath<Material>("Assets/Bodycam/Malzemeler/M_MermiIzi.mat");
        return h;
    }

    /// <summary>Bıçak: tabanca kolları (sol kol gizli), sağ elde taktik bıçak (Sketchfab, CC BY), saplama kodla.</summary>
    public static HazirSilah BicakKur(GameObject oyuncu)
    {
        var h = HazirSilahKur.Kur(oyuncu); var g = h.gameObject; g.name = "Silah_Bicak";
        var anim = h.anim; anim.GetClip(HazirSilah.Klip(anim, "FPS_Pistol_Idle")).SampleAnimation(g, 0f);
        Transform Bul(string ad) => g.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == ad);
        // tabancanın kabza noktası ve namlu yönü (bıçak aynı yere, bıçak ağzı namlu yönüne)
        var tb = Kutu(h.silahParcalari); var kam = oyuncu.GetComponentInChildren<Camera>().transform;
        foreach (var r in h.silahParcalari) r.enabled = false;
        var kg = g.AddComponent<KolGizle>(); kg.kemikler = new[] { Bul("Arm_L"), Bul("IK_Hand_Cntrl_L") }.Where(x => x).ToArray(); kg.Uygula();
        var el = Bul("Hand_R") ?? g.transform;
        var kaynak = AssetDatabase.LoadAssetAtPath<GameObject>($"{K}/Bicak/Bicak.glb");
        var b = new GameObject("Bicak"); var ic = (GameObject)Object.Instantiate(kaynak, b.transform, false); ic.name = "Model";
        var rs = b.GetComponentsInChildren<Renderer>();
        foreach (var r in rs) { var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) m[i] = HaritaHazir.Donustur(m[i], "Bicak"); r.sharedMaterials = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
        // en uzun eksen = bıçak boyu; ağız ucu (sivri) kabzadan ince: hacmin az olduğu uç → ileri
        var bb = Kutu(rs); var e = bb.size; int ia = e.x >= e.y && e.x >= e.z ? 0 : (e.y >= e.z ? 1 : 2);
        var eksen = Vector3.zero; eksen[ia] = 1;
        // uçların hangisi ağız: köşe noktalarının ortalaması kabza tarafına (kalın) kayar
        var mf = b.GetComponentsInChildren<MeshFilter>(); Vector3 ort = Vector3.zero; int n = 0;
        foreach (var f in mf) foreach (var v in f.sharedMesh.vertices) { ort += f.transform.TransformPoint(v); n++; }
        if (n > 0) ort /= n;
        if (Vector3.Dot(ort - bb.center, eksen) > 0) eksen = -eksen;     // ağız, ortalamanın tersi yönde
        float boy = e[ia]; b.transform.localScale = Vector3.one * (0.30f / Mathf.Max(boy, 1e-4f));   // toplam 30 cm
        b.transform.rotation = Quaternion.FromToRotation(eksen, kam.forward * 0.86f + kam.up * 0.5f);  // ağız ileri-yukarı (kavrama)
        bb = Kutu(rs); var kabza = bb.center - (b.transform.rotation * eksen) * bb.extents.magnitude * 0.45f;
        b.transform.position += tb.center - kabza + kam.up * -0.01f;
        b.transform.SetParent(el, true);
        h.silahParcalari = rs; h.yakin = true; h.ad = "Bicak"; h.hasar = 55f; h.atisAraligi = 0.55f; h.otomatik = false;
        h.sarjorKapasite = h.mermi = 1; h.kovanOrnegi = null; h.atisSesleri = new AudioClip[0];
        h.alcakKonum = new Vector3(0.03f, -0.06f, -0.02f); h.alcakAci = new Vector3(12f, -6f, -4f);
        h.nisanKonum = new Vector3(0.0f, -0.02f, 0.04f); h.nisanAci = new Vector3(0f, 0f, 0f);
        Debug.Log($"BICAK eksen={eksen} boy={boy:F3} el={el.name}");
        return h;
    }

    /// <summary>Holografik nişangâhın camı paketin "Scope" malzemesine gömülü (gri plaka gibi görünüyordu).
    /// Camın üçgenleri: dokuda koyu (cam bölgesi) ve namlu eksenine dik düz yüzler → ayrı alt ağ + saydam cam malzemesi;
    /// cam merkezine kırmızı halka-nokta nişangâh (pozlamadan bağımsız ışıyan).</summary>
    static void NisangahCami(HazirSilah h)
    {
        var smr = h.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.sharedMaterials.Any(m => m && m.name.Contains("Scope")));
        if (!smr) { Debug.LogWarning("NISANGAH scope ağı yok"); return; }
        var kaynak = smr.sharedMesh; int si = System.Array.FindIndex(smr.sharedMaterials, m => m && m.name.Contains("Scope"));
        var doku = smr.sharedMaterials[si].GetTexture("_BaseColorMap") as Texture2D;
        string dy = doku ? AssetDatabase.GetAssetPath(doku) : null;
        Texture2D okunur = null;
        if (dy != null) { okunur = new Texture2D(2, 2); okunur.LoadImage(File.ReadAllBytes(dy)); }
        var v = kaynak.vertices; var uv = kaynak.uv; var tri = kaynak.GetTriangles(si);
        // eksen: koyu ve düz üçgenlerin normallerinin en çok toplandığı eksen
        var aday = new List<int>(); var eksenAlan = new float[3];
        for (int i = 0; i < tri.Length; i += 3)
        {
            Vector3 a = v[tri[i]], b = v[tri[i + 1]], c = v[tri[i + 2]]; var n = Vector3.Cross(b - a, c - a); float alan = n.magnitude * 0.5f; if (alan <= 0) continue; n /= alan * 2;
            Vector2 u = (uv[tri[i]] + uv[tri[i + 1]] + uv[tri[i + 2]]) / 3f;
            float parlak = okunur ? okunur.GetPixelBilinear(u.x, u.y).grayscale : 0;
            if (parlak > 0.16f) continue;
            int ax = Mathf.Abs(n.x) > Mathf.Abs(n.y) ? (Mathf.Abs(n.x) > Mathf.Abs(n.z) ? 0 : 2) : (Mathf.Abs(n.y) > Mathf.Abs(n.z) ? 1 : 2);
            if (Mathf.Abs(n[ax]) < 0.95f) continue;
            eksenAlan[ax] += alan; aday.Add(i);
        }
        // eksen = namlu ekseni (silah ağının en uzun kenarı): cam namluya diktir
        var sb = kaynak.bounds.size; int eks = sb.x > sb.y ? (sb.x > sb.z ? 0 : 2) : (sb.y > sb.z ? 1 : 2);
        var cam = new HashSet<int>(); var govde = new HashSet<int>();
        foreach (var i in aday) { Vector3 a = v[tri[i]], b = v[tri[i + 1]], c = v[tri[i + 2]]; var n = Vector3.Cross(b - a, c - a).normalized; if (Mathf.Abs(n[eks]) > 0.95f) cam.Add(i); }
        if (cam.Count == 0) { Debug.LogWarning("NISANGAH cam üçgeni bulunamadı"); return; }
        // ikinci geçiş: camın kesitinde kalan (namluya dik) bütün yüzeyler de cam sayılır — arka cam, ön cam, iç plakalar.
        // yoksa nişan alınca göz opak bir bloğa bakıyor ("nişangâh kayboluyor")
        {
            var cb = new Bounds(v[tri[cam.First()]], Vector3.zero); foreach (var i in cam) { cb.Encapsulate(v[tri[i]]); cb.Encapsulate(v[tri[i + 1]]); cb.Encapsulate(v[tri[i + 2]]); }
            int ek = 0;
            for (int i = 0; i < tri.Length; i += 3)
            {
                if (cam.Contains(i)) continue;
                Vector3 a = v[tri[i]], b = v[tri[i + 1]], c = v[tri[i + 2]]; var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-12f) continue; n.Normalize();
                if (Mathf.Abs(n[eks]) < 0.9f) continue;
                var o = (a + b + c) / 3f; bool icinde = true;
                for (int k = 0; k < 3; k++)
                {
                    if (k == eks) { if (Mathf.Abs(o[k] - cb.center[k]) > 0.12f) icinde = false; }
                    else
                    {
                        // ağırlık merkezi camın kesitindeyse kes (arka kapak/plaka büyük üçgenlerle kaplıysa köşeleri taşar);
                        // kenar yüzeyleri (normali namluya dik olmayan) kalır → nişangâh gövdesi çerçeve olarak görünür
                        float yari = Mathf.Max(cb.extents[k] * 1.3f, 0.004f);
                        if (Mathf.Abs(o[k] - cb.center[k]) > yari) icinde = false;
                    }
                }
                if (icinde) { cam.Add(i); ek++; }
            }
            Debug.Log($"NISANGAH ek cam üçgeni={ek} kesit={cb.size}");
            // nişangâh gövdesi: kesit kutusundaki kalan her şey ayrı alt ağa → tam nişanda gizlenir (CoD: hedef gövdenin arkasında kalmasın)
            for (int i = 0; i < tri.Length; i += 3)
            {
                if (cam.Contains(i)) continue;
                var o = (v[tri[i]] + v[tri[i + 1]] + v[tri[i + 2]]) / 3f; bool icinde = true;
                for (int k = 0; k < 3; k++)
                    if (Mathf.Abs(o[k] - cb.center[k]) > (k == eks ? 0.12f : cb.extents[k] * 1.7f + 0.008f)) icinde = false;
                govde.Add(i);   // nişangâh alt ağının camdan başka her şeyi (kutu yetmiyordu: başlık/gövde daha geniş) — tam nişanda gizlenir
            }
            Debug.Log($"NISANGAH gövde üçgeni={govde.Count}");
        }
        var kalan = new List<int>(); var camT = new List<int>(); var govdeT = new List<int>(); Vector3 merkez = Vector3.zero; int sayi = 0;
        for (int i = 0; i < tri.Length; i += 3)
        {
            if (cam.Contains(i)) { camT.Add(tri[i]); camT.Add(tri[i + 1]); camT.Add(tri[i + 2]); merkez += v[tri[i]] + v[tri[i + 1]] + v[tri[i + 2]]; sayi += 3; }
            else if (govde.Contains(i)) { govdeT.Add(tri[i]); govdeT.Add(tri[i + 1]); govdeT.Add(tri[i + 2]); }
            else { kalan.Add(tri[i]); kalan.Add(tri[i + 1]); kalan.Add(tri[i + 2]); }
        }
        merkez /= Mathf.Max(1, sayi);
        string my = AssetDatabase.GetAssetPath(kaynak); my = Path.Combine(Path.GetDirectoryName(my), Path.GetFileNameWithoutExtension(my) + "_cam.asset").Replace("\\", "/");
        var yeni = Object.Instantiate(kaynak); yeni.name = kaynak.name + "_cam";
        yeni.subMeshCount = kaynak.subMeshCount + 2;
        for (int k = 0; k < kaynak.subMeshCount; k++) yeni.SetTriangles(k == si ? kalan.ToArray() : kaynak.GetTriangles(k), k);
        yeni.SetTriangles(camT.ToArray(), kaynak.subMeshCount);
        yeni.SetTriangles(govdeT.ToArray(), kaynak.subMeshCount + 1);
        AssetDatabase.DeleteAsset(my); AssetDatabase.CreateAsset(yeni, my);
        string cy = "Assets/Bodycam/Malzemeler/M_NisangahCam.mat";
        var cm = AssetDatabase.LoadAssetAtPath<Material>(cy); if (!cm) { cm = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(cm, cy); }
        cm.SetFloat("_SurfaceType", 1); cm.SetFloat("_BlendMode", 0); cm.SetColor("_BaseColor", new Color(0.55f, 0.7f, 0.75f, 0.0f));   // CoD: holografik cam görünmez (yalnız hafif yansıma)
        cm.SetFloat("_Metallic", 0f); cm.SetFloat("_Smoothness", 0.96f); cm.SetFloat("_EnableBlendModePreserveSpecularLighting", 0); cm.SetFloat("_DoubleSidedEnable", 1);
        HDMaterial.ValidateMaterial(cm); EditorUtility.SetDirty(cm);
        smr.sharedMesh = yeni; var ms = smr.sharedMaterials.ToList(); var govdeMat = ms[si]; ms.Add(cm); ms.Add(govdeMat); smr.sharedMaterials = ms.ToArray();
        h.govdeAlt = kaynak.subMeshCount + 1; h.govdeR = smr; h.gizliMat = cm;
        // nişangâh işareti: cam merkezinde, cama paralel küçük ışıyan dörtgen (65 MOA halka + 1 MOA nokta)
        int en = 0; float enW = -1; var bw = kaynak.boneWeights;
        var agirlik = new Dictionary<int, float>();
        foreach (var i in camT) { var w = bw[i]; agirlik[w.boneIndex0] = (agirlik.TryGetValue(w.boneIndex0, out var x) ? x : 0) + w.weight0; }
        foreach (var kv in agirlik) if (kv.Value > enW) { enW = kv.Value; en = kv.Key; }
        var kemik = smr.bones[en]; var bp = kaynak.bindposes[en];
        var isaret = GameObject.CreatePrimitive(PrimitiveType.Quad); isaret.name = "NisangahIsareti"; Object.DestroyImmediate(isaret.GetComponent<Collider>());
        isaret.transform.SetParent(kemik, false);
        var normal = Vector3.zero; normal[eks] = 1;
        isaret.transform.localPosition = bp.MultiplyPoint(merkez); isaret.transform.localRotation = Quaternion.LookRotation(bp.MultiplyVector(normal).normalized);
        // boyut: camın genişliğinin ~%45'i
        var camB = new Bounds(v[camT[0]], Vector3.zero); foreach (var i in camT) camB.Encapsulate(v[i]);
        float camBoy = Mathf.Max(camB.size[(eks + 1) % 3], camB.size[(eks + 2) % 3]);
        isaret.transform.localScale = Vector3.one * bp.MultiplyVector(Vector3.one * camBoy * 0.45f).magnitude / 1.732f;
        string ty = "Assets/Bodycam/Dokular/_uretilen_nisangah2.png";   // önceden çarpılmış alfa (saydam yerler siyah)
        if (!File.Exists(ty))
        {
            var t = new Texture2D(256, 256, TextureFormat.RGBA32, false); var px = new Color32[256 * 256];
            for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++)
            {
                float dx = x - 127.5f, dy2 = y - 127.5f, r = Mathf.Sqrt(dx * dx + dy2 * dy2);
                float halka = Mathf.Clamp01(1f - Mathf.Abs(r - 100f) / 3.2f), nokta = Mathf.Clamp01(1f - r / 4.5f);
                float yan = (Mathf.Abs(dy2) < 2.2f && Mathf.Abs(Mathf.Abs(dx) - 112f) < 10f) || (Mathf.Abs(dx) < 2.2f && Mathf.Abs(Mathf.Abs(dy2) - 112f) < 10f) ? 1f : 0f;
                float a = Mathf.Max(halka, nokta, yan);
                px[y * 256 + x] = new Color32((byte)(255 * a), (byte)(40 * a), (byte)(25 * a), (byte)(a * 255));
            }
            t.SetPixels32(px); t.Apply(); File.WriteAllBytes(ty, t.EncodeToPNG()); AssetDatabase.ImportAsset(ty);
            if (AssetImporter.GetAtPath(ty) is TextureImporter ti) { ti.alphaIsTransparency = true; ti.mipmapEnabled = true; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.SaveAndReimport(); }
        }
        string iy = "Assets/Bodycam/Malzemeler/M_NisangahIsaret.mat";
        var im = AssetDatabase.LoadAssetAtPath<Material>(iy); if (!im) { im = new Material(Shader.Find("HDRP/Unlit")); AssetDatabase.CreateAsset(im, iy); }
        var tx = AssetDatabase.LoadAssetAtPath<Texture2D>(ty);
        // önceden çarpılmış alfa karışımı: yalnız halka ve nokta görünür; ışıma yok (beyaz parlama yapıyordu)
        im.SetFloat("_SurfaceType", 1); im.SetFloat("_BlendMode", 4); im.SetTexture("_UnlitColorMap", tx); im.SetColor("_UnlitColor", new Color(3f, 3f, 3f, 1f));
        im.SetTexture("_EmissiveColorMap", null); im.SetColor("_EmissiveColor", Color.black); im.SetFloat("_DoubleSidedEnable", 1);
        HDMaterial.ValidateMaterial(im); EditorUtility.SetDirty(im);
        var ir = isaret.GetComponent<Renderer>(); ir.sharedMaterial = im; ir.shadowCastingMode = ShadowCastingMode.Off; ir.receiveShadows = false;
        isaret.layer = GORUS_KATMANI;
        // nişan pozu: kırmızı işaret ekranın tam ortasına, gözden ~17 cm (holografik nişangâh göz mesafesi)
        var kamT = h.transform.parent;
        var bekle = HazirSilah.Klip(h.anim, h.kBekle);
        for (int it = 0; it < 3; it++)
        {
            if (bekle != null) h.anim.GetClip(bekle).SampleAnimation(h.anim.gameObject, 0f);
            h.NisanAyarla(1f); h.Uygula();
            var pk = kamT.InverseTransformPoint(isaret.transform.position);
            h.nisanKonum += new Vector3(-pk.x, -pk.y, Mathf.Clamp(0.17f - pk.z, -0.12f, 0.12f));
            Debug.Log($"NISANGAH hizalama {it}: isaret kamerada={pk} nisanKonum={h.nisanKonum}");
        }
        h.NisanAyarla(0f); h.Uygula();
        Debug.Log($"NISANGAH cam üçgeni={cam.Count} eksen={eks} kemik={kemik.name} boy={camBoy:F3}");
    }

    public const int GORUS_KATMANI = 6;   // ortam gölgesi (SSAO) ve temas gölgesi bu katmanı karartmaz
    static void Katman(GameObject g) { foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = GORUS_KATMANI; }

    /// <summary>Oyuncuya tüm silahları kurar: 1 tüfek, 2 tabanca, 3 pompalı, 4 AK, 5 bıçak; SilahYonetici ekler.</summary>
    public static SilahYonetici HepsiniKur(GameObject oyuncu, HazirSilah tabanca)
    {
        var liste = new List<HazirSilah> { Kur(oyuncu, TUFEK), tabanca, Kur(oyuncu, POMPALI), Kur(oyuncu, AK), KarambitKur.Var ? KarambitKur.Kur(oyuncu) : BicakKur(oyuncu) };   // Vector/MP5 (VECTOR, MP5 tanımları) hizalama düzelene kadar kapalı
        foreach (var s in liste) if (s && s.ad == "Tufek") NisangahCami(s);
        // mekanik sesler (Fab "Modern Weapon Pistol SFX" paketinin şarjör/sürgü kayıtları; silah başına farklı tür)
        AudioClip R(int tur, string parca) => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Fab/Ses/Tabanca/Reload/Type_{tur}/Pistol_Reload_Type_{tur}_{parca}.wav");
        foreach (var s in liste)
        {
            if (!s || s.yakin) continue;
            int tur = s.ad == "Tabanca" ? 1 : (s.ad == "Tufek" || s.ad == "Vector" || s.ad == "MP5") ? 4 : s.ad == "AK74" ? 6 : 8;
            s.sesSurgu = R(tur, "Slide_2") ?? R(tur, "Slide_1");
            if (!s.tekTekDoldur) { s.sesCikar = R(tur, "Eject_Mag"); s.sesTak = R(tur, "Insert_Mag"); }   // pompalı fişekleri tek tek: "fisek" olayı
        }
        tabanca.atisSesleri = new[] { "02_Pistol_Type2", "05_Pistol_Type5", "12_Pistol_Type12", "14_Pistol_Type14", "16_Pistol_Type16" }
            .Select(s => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Fab/Ses/Tabanca/Fire/{s}_Fire.wav")).Where(c => c).ToArray();
        if (tabanca.atisSesleri.Length == 0)   // Fab paketi yoksa eski kayıtlar
            tabanca.atisSesleri = new[] { "tabanca9mm_0", "tabanca_0" }.Select(s => AssetDatabase.LoadAssetAtPath<AudioClip>($"{SES}/{s}.wav")).Where(c => c).ToArray();
        var tSarjor = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Fab/Ses/Tabanca/Reload/Type_1/Pistol_Reload_Type_1_Insert_Mag.wav"); if (tSarjor) tabanca.sarjorSesi = tSarjor;
        tabanca.ad = "Tabanca";
        var y = oyuncu.AddComponent<SilahYonetici>(); y.silahlar = liste.Where(x => x).ToArray(); y.aktif = 0;
        foreach (var s in y.silahlar) Katman(s.gameObject);
        return y;
    }

    /// <summary>Görsel test: her silah için bekleme, ateş ve şarjör kareleri.</summary>
    public static void Goruntule() => Goruntule(false);
    public static void GoruntuleHam() => Goruntule(true);
    public static void GoruntuleAvlu() => Goruntule(false, true);
    public static void GoruntuleMetro() => Goruntule(false, false, true);
    static void Goruntule(bool ham, bool avlu = false, bool metro = false)
    {
        ShaderUtil.allowAsyncCompilation = false;
        if (metro) MetroKurucu.Kur(); else if (avlu) AvluKurucu.Kur(); else AtolyeKurucu.Kur();
        var oyuncu = GameObject.Find("Oyuncu"); var kam = oyuncu.GetComponentInChildren<Camera>();
        var tab = HazirSilahKur.Kur(oyuncu);
        var y = HepsiniKur(oyuncu, tab);
        SupheliKur.GoruntuAyari();
        var p = Object.FindFirstObjectByType<Volume>().sharedProfile; p.TryGet<Exposure>(out var poz); poz.mode.Override(ExposureMode.Automatic); poz.adaptationMode.Override(AdaptationMode.Fixed);
        foreach (var h in y.silahlar)
        {
            foreach (var o in y.silahlar) o.gameObject.SetActive(o == h);
            foreach (var (parca, oran, etiket) in new[] { (h.kBekle, 0.2f, "bekleme"), (h.kAtes, 0.15f, "ates"), (h.kKolay, 0.45f, "sarjor") })
            {
                var c = HazirSilah.Klip(h.anim, parca); if (c == null) continue;
                var klip = h.anim.GetClip(c); klip.SampleAnimation(h.anim.gameObject, klip.length * oran);
                foreach (var kg in h.GetComponentsInChildren<KolGizle>()) kg.Uygula();
                if (!ham) { h.NisanAyarla(etiket == "ates" ? 1f : 0f); h.Uygula(); }
                foreach (var smr in h.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.forceMatrixRecalculationPerRender = true;
                HaritaHazir.Cek(oyuncu, kam, metro ? new Vector3(-10f, -6f, 1f) : avlu ? new Vector3(-24f, 0f, 2f) : new Vector3(2.0f, 0f, 10f), metro ? 75 : avlu ? 100 : 70, 4, $"silah_{h.ad}_{etiket}");
            }
        }
        Debug.Log("TAMAM silah görüntüleri");
    }
}
