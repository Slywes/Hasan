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
    }

    public static readonly Tanim TUFEK = new Tanim
    {
        ad = "Tufek", klasor = "Tufek", fbx = "Tufek.fbx", kolMalzemeleri = new[] { "arms" }, uzunluk = 0.95f,
        bekle = "Anim_Idle", yuru = "Anim_Walk", kos = "Anim_Run", ates = "Anim_Shoot", kolay = "Reload_Fast", tam = "Reload_Fast", cek = "Anim_Draw",
        otomatik = true, kap = 30, aralik = 0.085f, hasar = 30, sapma = 1.1f, tepme = 0.45f, sarsinti = 1.8f, sesler = new[] { "susturuculu_0" }, sarjorSes = "sarjor", kamTepme = 0.9f, kamYatay = 0.25f, kamToparlanma = 0.07f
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
        var renk = Doku($"{d}/{ad}_renk.png", false, true); var nor = Doku($"{d}/{ad}_normal.png", true, false); var mask = Doku($"{d}/{ad}_maske.png", false, false);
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

    public const int GORUS_KATMANI = 6;   // ortam gölgesi (SSAO) ve temas gölgesi bu katmanı karartmaz
    static void Katman(GameObject g) { foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = GORUS_KATMANI; }

    /// <summary>Oyuncuya tüm silahları kurar: 1 tüfek, 2 tabanca, 3 pompalı, 4 AK, 5 bıçak; SilahYonetici ekler.</summary>
    public static SilahYonetici HepsiniKur(GameObject oyuncu, HazirSilah tabanca)
    {
        var liste = new List<HazirSilah> { Kur(oyuncu, TUFEK), tabanca, Kur(oyuncu, POMPALI), Kur(oyuncu, AK), BicakKur(oyuncu) };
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
    static void Goruntule(bool ham, bool avlu = false)
    {
        ShaderUtil.allowAsyncCompilation = false;
        if (avlu) AvluKurucu.Kur(); else AtolyeKurucu.Kur();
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
                HaritaHazir.Cek(oyuncu, kam, avlu ? new Vector3(-24f, 0f, 2f) : new Vector3(2.0f, 0f, 10f), avlu ? 100 : 70, 4, $"silah_{h.ad}_{etiket}");
            }
        }
        Debug.Log("TAMAM silah görüntüleri");
    }
}
