using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Takım karakterleri: Özel Harekât (SWAT, KSK) ve Silahlı Grup (FSB modeli koyu kıyafetle, kar maskeli).
// Mixamo iskeletli modeller humanoid; tüfek/ateş/ölüm animasyonları Hazir/AskerAnim (Sketchfab CC BY) paketlerinden.
public static class TakimKur
{
    public const string AS = "Assets/Bodycam/Hazir/Askerler", AN = "Assets/Bodycam/Hazir/AskerAnim";
    static readonly string[] DONGU = { "Idle", "Walk", "Run", "Aiming_Idle", "Rifle_Idle", "firing" };

    public static void AnimHazirla()
    {
        foreach (var yol in new[] { $"{AN}/AskerAnimA.fbx", $"{AN}/AskerAnimB.fbx" })
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(yol); if (mi == null) { Debug.LogError("HATA yok " + yol); continue; }
            if (mi.animationType == ModelImporterAnimationType.Human && mi.userData == "insan3" && mi.clipAnimations.Length > 0) continue;
            // humanoid tanımı SWAT modelinden: kemik eşlemesi + T-poz iskelet (paketin kendi bekleme pozu T-poz değil, otomatik eşleme başarısız)
            ModelHazirla("SWAT");
            var swatAv = AssetDatabase.LoadAllAssetsAtPath($"{AS}/SWAT/SWAT.fbx").OfType<Avatar>().FirstOrDefault();
            var hd = swatAv.humanDescription;
            Debug.Log($"ANIM insan={hd.human.Length} iskelet={hd.skeleton.Length} gecerli={swatAv.isValid} insanMi={swatAv.isHuman}");
            if (mi.animationType != ModelImporterAnimationType.Generic) { mi.animationType = ModelImporterAnimationType.Generic; mi.SaveAndReimport(); }
            var trs = AssetDatabase.LoadAssetAtPath<GameObject>(yol).GetComponentsInChildren<Transform>(true);
            var adlar = new System.Collections.Generic.HashSet<string>(trs.Select(t => t.name));
            var swatIsk = hd.skeleton.ToDictionary(k => k.name, k => k);
            var insanAd = new System.Collections.Generic.HashSet<string>(hd.human.Select(h => h.boneName));
            var isk = new System.Collections.Generic.List<SkeletonBone>();
            for (int i = 0; i < trs.Length; i++)
            {
                var t = trs[i];
                if (i > 0 && swatIsk.TryGetValue(t.name, out var sb) && (insanAd.Contains(t.name) || t.name.Contains("Hand") || t.name.Contains("Toe") || t.name.Contains("HeadTop"))) isk.Add(new SkeletonBone { name = t.name, position = t.localPosition, rotation = sb.rotation, scale = t.localScale });   // kemik boyu dosyadan, T-poz dönüşü SWAT'tan
                else isk.Add(new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale });
            }
            hd.skeleton = isk.ToArray(); hd.human = hd.human.Where(h => adlar.Contains(h.boneName)).ToArray();
            mi.humanDescription = hd; mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importAnimation = true; mi.userData = "insan3";
            mi.SaveAndReimport();
            var kl = mi.defaultClipAnimations;
            foreach (var k in kl)
            {
                k.name = k.name.Contains("|") ? k.name.Substring(k.name.LastIndexOf('|') + 1) : k.name;
                bool olum = k.name.Contains("death") || k.name.Contains("dying") || k.name.Contains("nade") || k.name.Contains("jump") || k.name.Contains("Jump") || k.name.Contains("Kick") || k.name.Contains("Punch");
                k.loopTime = !olum && DONGU.Any(d => k.name.Contains(d));
                bool zipla = k.name.Contains("jump") || k.name.Contains("Jump");
                k.lockRootRotation = true; k.lockRootHeightY = !zipla; k.lockRootPositionXZ = true;   // ölüm kliplerinde de yükseklik poza gömülü: kalça yere iner
                k.keepOriginalOrientation = true; k.keepOriginalPositionY = true; k.keepOriginalPositionXZ = true;
            }
            mi.clipAnimations = kl; mi.SaveAndReimport();
        }
    }

    public static AnimationClip Klip(string ad)
    {
        foreach (var yol in new[] { $"{AN}/AskerAnimA.fbx", $"{AN}/AskerAnimB.fbx" })
        {
            var c = AssetDatabase.LoadAllAssetsAtPath(yol).OfType<AnimationClip>().FirstOrDefault(x => x.name == ad);
            if (c) return c;
        }
        Debug.LogError("HATA asker klibi yok " + ad); return null;
    }

    public static void ModelHazirla(string model)
    {
        string yol = $"{AS}/{model}/{model}.fbx";
        var mi = (ModelImporter)AssetImporter.GetAtPath(yol);
        bool degis = false;
        if (mi.animationType != ModelImporterAnimationType.Human) { mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; degis = true; }
        if (mi.importAnimation) { mi.importAnimation = false; degis = true; }
        if (mi.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription) { mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; degis = true; }
        if (mi.importCameras || mi.importLights) { mi.importCameras = false; mi.importLights = false; degis = true; }
        if (degis) mi.SaveAndReimport();
        // dokular Araclar/blender/doku_cikar.py ile Dokular/ klasörüne çıkarıldı (malzemeler.json)
    }

    /// <summary>Malzemeleri HDRP/Lit'e çevirir (gömülü dokular), takım tonu uygular (Silahlı Grup: koyu sivil/haki).</summary>
    [System.Serializable] class MEsle { public string ad, renk, normal; }
    [System.Serializable] class MListe { public MEsle[] liste; }
    static System.Collections.Generic.Dictionary<string, MListe> jsonlar = new System.Collections.Generic.Dictionary<string, MListe>();

    static Texture2D Doku(string yol, bool normal)
    {
        var imp = AssetImporter.GetAtPath(yol) as TextureImporter; if (imp == null) return null;
        bool d = false;
        if (normal && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; d = true; }
        if (imp.maxTextureSize > 2048) { imp.maxTextureSize = 2048; d = true; }
        if (d) imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
    }

    /// <summary>Malzemeler HDRP/Lit (dokular Dokular/malzemeler.json'dan); Silahlı Grup için kumaşlara koyu ton.</summary>
    static Material[] Malzemeler(Renderer r, string model, Color? ton)
    {
        string dk = $"{AS}/{model}/Dokular";
        if (!jsonlar.TryGetValue(model, out var js)) { var t = AssetDatabase.LoadAssetAtPath<TextAsset>($"{dk}/malzemeler.json"); js = t ? JsonUtility.FromJson<MListe>(t.text) : new MListe { liste = new MEsle[0] }; jsonlar[model] = js; }
        var mats = r.sharedMaterials;
        for (int i = 0; i < mats.Length; i++)
        {
            var s = mats[i]; string kad = s ? s.name : "x";
            var e = js.liste.FirstOrDefault(x => x.ad == kad) ?? js.liste.FirstOrDefault(x => x.ad.Replace(".", "_") == kad.Replace(".", "_"));
            string ad = $"{model}{(ton.HasValue ? "_G" : "")}_{kad.Replace(".", "_").Replace(" ", "_")}";
            string yol = $"{AS}/{model}/M_{ad}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
            if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, yol); }
            var renk = e != null && e.renk != "" ? Doku($"{dk}/{e.renk}", false) : null;
            var nor = e != null && e.normal != "" ? Doku($"{dk}/{e.normal}", true) : null;
            m.SetTexture("_BaseColorMap", renk); m.SetTexture("_NormalMap", nor); m.SetFloat("_NormalScale", 1f);
            Color c = renk ? Color.white : new Color(0.35f, 0.33f, 0.28f);
            bool kumas = kad.Contains("uniform") || kad.Contains("mat0") || kad.Contains("pouch") || kad.Contains("lambert") || kad.Contains("gloves");
            if (ton.HasValue && kumas) c *= ton.Value;
            m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, 1));
            m.SetFloat("_Metallic", 0); m.SetFloat("_Smoothness", kad.Contains("eyes") ? 0.8f : (kad.Contains("helmet") || kad.Contains("night") ? 0.4f : 0.22f));
            if (kad.Contains("patch") || kad.Contains("eyes")) { m.SetFloat("_AlphaCutoffEnable", 1); m.SetFloat("_AlphaCutoff", 0.3f); }
            HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); mats[i] = m;
        }
        return mats;
    }

    public static GameObject Olustur(string model, Vector3 konum, float yon, int takim, string ad = null)
    {
        ModelHazirla(model);
        string yol = $"{AS}/{model}/{model}.fbx";
        var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(yol));
        PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        g.name = ad ?? $"{model}_{takim}"; g.transform.SetPositionAndRotation(konum, Quaternion.Euler(0, yon, 0));
        Color? ton = takim == 1 && model == "FSB" ? new Color(0.55f, 0.5f, 0.42f) : (Color?)null;   // Silahlı Grup: soluk haki/kahve
        foreach (var r in g.GetComponentsInChildren<Renderer>())
        {
            r.sharedMaterials = Malzemeler(r, model, ton); r.shadowCastingMode = ShadowCastingMode.On;
            if (r is SkinnedMeshRenderer smr) { smr.updateWhenOffscreen = false; }   // performans: ekran dışındaki botun deri hesabı yapılmaz
            if (takim == 1 && model == "FSB" && r.sharedMaterials.Any(x => x && (x.name.Contains("patch") || x.name.Contains("helmet") || x.name.Contains("night_vis")))) r.enabled = false;  // arma, kask, gece görüşü yok
        }
        var an = g.GetComponent<Animator>() ?? g.AddComponent<Animator>();
        if (an.avatar == null) foreach (var o in AssetDatabase.LoadAllAssetsAtPath(yol)) if (o is Avatar av) an.avatar = av;
        an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.runtimeAnimatorController = null;
        // boy: 1,80 m (kafa kemiği ~1,70)
        var kafa = an.GetBoneTransform(HumanBodyBones.Head);
        if (kafa) { float h = kafa.position.y - konum.y; if (h > 0.3f) g.transform.localScale *= 1.68f / h; }
        return g;
    }

    public static AnimationClip[] AskerKlipleri() { AnimHazirla(); return KLIPLER.Select(Klip).Where(c => c).Concat(MixamoKlipleri()).ToArray(); }
    /// <summary>Mixamo animasyonları (Assets/Vanta/Animasyon/Mixamo, Humanoid): Asker eski adları bunlara eşler (Asker.MIXAMO), yönlü ölümler ve yaralı/teslim halleri bunları kullanır.</summary>
    public static AnimationClip[] MixamoKlipleri() => AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets/Vanta/Animasyon/Mixamo" })
        .Select(AssetDatabase.GUIDToAssetPath).Distinct().SelectMany(p => AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>())
        .Where(c => c && !c.name.StartsWith("__preview__")).GroupBy(c => c.name).Select(g => g.First()).ToArray();
    static readonly string[] KLIPLER = { "A_Rifle_Idle", "A_Walk_With_Rifle", "A_Rifle_Run_1", "A_Rifle_Aiming_Idle", "B_standing_firing", "B_walking_firing", "B_crouch_firing",
                                         "B_throwing_nade", "A_Kicking", "B_death_from_front_headshot", "B_dying", "B_crouch_death" };

    /// <summary>Dünya tüfeği: kök kabzada, namlu +Z, üst +Y, boy metre. Dönüş: (kök, namlu uzunluğu).</summary>
    public static (Transform, float) Tufek(string ad, float boy) => TufekYol($"Assets/Bodycam/Hazir/DunyaSilah/{ad}.glb", boy, ad);
    /// <summary>Herhangi bir silah modelini (glb/fbx) namlu +Z, kabza kökte olacak şekilde hazırlar; boy metre.</summary>
    public static (Transform, float) TufekYol(string yol, float boy, string ad, Material ozelMalzeme = null)
    {
        var kaynak = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
        var kok = new GameObject("Tufek_" + ad).transform;
        var ic = (GameObject)Object.Instantiate(kaynak); ic.name = "Model";
        var rs = ic.GetComponentsInChildren<Renderer>();
        foreach (var r in rs) { var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) m[i] = ozelMalzeme ? ozelMalzeme : HaritaHazir.Donustur(m[i], "DS_" + ad); r.sharedMaterials = m; r.shadowCastingMode = ShadowCastingMode.On; }
        foreach (var c in ic.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        // köşe noktaları dünya uzayında
        var nok = new System.Collections.Generic.List<Vector3>();
        foreach (var f in ic.GetComponentsInChildren<MeshFilter>()) foreach (var v in f.sharedMesh.vertices) nok.Add(f.transform.TransformPoint(v));
        foreach (var f in ic.GetComponentsInChildren<SkinnedMeshRenderer>()) foreach (var v in f.sharedMesh.vertices) nok.Add(f.transform.TransformPoint(v));
        Vector3 mn = Vector3.positiveInfinity, mx = Vector3.negativeInfinity, ort = Vector3.zero;
        foreach (var v in nok) { mn = Vector3.Min(mn, v); mx = Vector3.Max(mx, v); ort += v; }
        ort /= Mathf.Max(1, nok.Count); var mrk = (mn + mx) * 0.5f; var e = mx - mn;
        int ia = e.x >= e.y && e.x >= e.z ? 0 : (e.y >= e.z ? 1 : 2);
        int ib = -1; float eb = -1; for (int i = 0; i < 3; i++) if (i != ia && e[i] > eb) { eb = e[i]; ib = i; }
        Vector3 ileri = Vector3.zero, yukari = Vector3.zero;
        ileri[ia] = (ort - mrk)[ia] > 0 ? -1 : 1;        // dipçik/şarjör kütlesi arkada → namlu öbür uç
        yukari[ib] = (ort - mrk)[ib] > 0 ? -1 : 1;       // şarjör ve kabza aşağıda
        ic.transform.SetParent(kok, true);
        // modeli döndür: ileri → +Z, yukarı → +Y
        var q = Quaternion.Inverse(Quaternion.LookRotation(ileri, yukari));
        float olc = boy / e[ia];
        ic.transform.position = Vector3.zero; ic.transform.rotation = q * ic.transform.rotation; ic.transform.localScale *= olc;
        // yeni sınırlar
        var b2 = new Bounds(); bool ilk = true; foreach (var r in rs) { if (ilk) { b2 = r.bounds; ilk = false; } else b2.Encapsulate(r.bounds); }
        float arka = b2.min.z, on = b2.max.z;
        var kabza = new Vector3(b2.center.x, b2.center.y + b2.extents.y * 0.1f, arka + (on - arka) * 0.36f);
        ic.transform.position -= kabza;
        return (kok, on - kabza.z);
    }

    public static void SilahGizle(GameObject g, string model)
    {
        string[] adlar = model == "FSB" ? new[] { "Krinkov", "Magazine", "Null" } : new[] { "lambert1", "material", "Material" };
        foreach (var r in g.GetComponentsInChildren<Renderer>())
            if (r.sharedMaterials.Any(m => m && adlar.Any(a => m.name.Contains(a) && !m.name.Contains("uniform")))) r.enabled = false;
    }

    /// <summary>Sahnenin yol ağını pişirir (oyuncu kapsülü hariç), haritaya özel dosyaya yazar, NavMeshYukle ile sahneye bağlar.</summary>
    public static UnityEngine.AI.NavMeshData NavMeshPisir(GameObject oyuncu, Bounds sinir, float yaricap = 0.32f, float boy = 1.8f)
    {
        // NavMesh (oyuncu kapsülü hariç)
        var cc = oyuncu.GetComponent<CharacterController>(); cc.enabled = false;
        var kaynak = new System.Collections.Generic.List<UnityEngine.AI.NavMeshBuildSource>();
        UnityEngine.AI.NavMeshBuilder.CollectSources(sinir, ~(1 << 2), UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders, 0, new System.Collections.Generic.List<UnityEngine.AI.NavMeshBuildMarkup>(), kaynak);
        var ayar = UnityEngine.AI.NavMesh.GetSettingsByID(0); ayar.agentRadius = yaricap; ayar.agentHeight = boy; ayar.agentClimb = 0.32f; ayar.agentSlope = 45;   // tırmanma: oyuncu basamağı (stepOffset) 0,35 altında; 0,4 m çömlek/sepet yolda "aşılır" sanılıyordu
        var veri = UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(ayar, kaynak, sinir, Vector3.zero, Quaternion.identity);
        cc.enabled = true;
        Directory.CreateDirectory("Assets/Bodycam/Navigasyon");
        string vy = $"Assets/Bodycam/Navigasyon/{UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}_NavMesh.asset"; AssetDatabase.DeleteAsset(vy); AssetDatabase.CreateAsset(veri, vy);   // her haritanın kendi yol ağı (tek dosyada ikinci harita birincinin üstüne yazıyordu)
        new GameObject("NavMesh").AddComponent<NavMeshYukle>().veri = veri;
        Debug.Log($"NAVMESH kaynak={kaynak.Count}");
        return veri;
    }

    /// <summary>Takım maçını sahneye kurar (kapılar açılır, NavMesh pişer, 5'e 5 bot, maç yöneticisi).</summary>
    public static TakimMaci MacKur(GameObject oyuncu, Camera kam, Material alev, AvluKurucu.Bilgi hb)
    {
        AnimHazirla();
        // kapı kanatları sökülmüş (botlar odalar arası geçebilsin)
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t && t.name.StartsWith("KapiKanadi")).ToArray()) Object.DestroyImmediate(t.gameObject);
        var veri = NavMeshPisir(oyuncu, hb.sinir);

        var klipler = KLIPLER.Select(Klip).Where(c => c).ToArray();
        var sesler = new[] { "tufek_seri_0", "tufek_seri_1", "tufek_0" }.Select(n => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Bodycam/Ses/Gercek/{n}.wav")).Where(c => c).ToArray();
        var dog0 = hb.dog0; var dog1 = hb.dog1;
        string[] isim0 = { "Kurt", "Doğan", "Kartal", "Bora", "Atmaca" }, isim1 = { "Akrep", "Çakal", "Engerek", "Sırtlan", "Kobra" };
        var kok = new GameObject("Takimlar").transform;
        Asker[] Kur(int t)
        {
            var dizi = new Asker[5];
            for (int i = 0; i < 5; i++)
            {
                string model = t == 0 ? (i % 2 == 0 ? "SWAT" : "KSK") : "FSB";
                var p = t == 0 ? dog0[i] : dog1[i];
                var g = Olustur(model, p, t == 0 ? hb.yon0 : hb.yon1, t, $"{(t == 0 ? "OH" : "SG")}_{i}");
                g.transform.SetParent(kok, true);
                SilahGizle(g, model);
                Asker.RagdollKur(g);
                var a = g.AddComponent<Asker>(); a.takim = t; a.klipler = klipler; a.ad = (t == 0 ? isim0 : isim1)[i];
                var (tf, nb) = Tufek(t == 0 ? "M4A1" : "AKM", t == 0 ? 0.84f : 0.88f); tf.SetParent(g.transform, true); a.silah = tf; a.namluBoyu = nb;
                var ag = g.AddComponent<UnityEngine.AI.NavMeshAgent>(); ag.radius = 0.32f; ag.height = 1.8f; ag.speed = 2f; ag.angularSpeed = 300; ag.acceleration = 8; ag.stoppingDistance = 0.4f; ag.autoBraking = true;
                ag.avoidancePriority = 40 + i * 5; ag.enabled = false;   // NavMesh verisi yüklendikten sonra Bot.Start açar
                var b = g.AddComponent<Bot>(); b.rota = (t == 0 ? hb.rota0 : hb.rota1)[i % 5]; b.atisSesleri = sesler; b.alevMalzeme = alev; b.kovanOrnegi = GameObject.Find("KovanSablon");
                b.tepki = 0.35f + i * 0.08f; b.cesur = i % 2 == 1;
                dizi[i] = a;
            }
            return dizi;
        }
        var t0 = Kur(0); var t1 = Kur(1);
        var oh = oyuncu.GetComponent<OyuncuHedef>() ?? oyuncu.AddComponent<OyuncuHedef>();
        var mac = new GameObject("TakimMaci").AddComponent<TakimMaci>(); mac.takim0 = t0; mac.takim1 = t1; mac.oyuncu = oyuncu; mac.kam = kam;
        mac.dogma0 = hb.dog0; mac.dogma1 = hb.dog1; mac.yon0 = hb.yon0; mac.yon1 = hb.yon1;
        TaktikKur.Kur(oyuncu, mac, hb, veri);   // kapılar, bomba bölgeleri, bomba, rehine, fırlatılabilirler (yol ağından sonra)
        return mac;
    }

    public static void Test()
    {
        ShaderUtil.allowAsyncCompilation = false;
        AnimHazirla();
        AtolyeKurucu.Kur();
        var oyuncu = GameObject.Find("Oyuncu"); var kam = oyuncu.GetComponentInChildren<Camera>();
        SupheliKur.GoruntuAyari();
        var p = Object.FindFirstObjectByType<Volume>().sharedProfile; p.TryGet<Exposure>(out var poz); poz.mode.Override(ExposureMode.Fixed); poz.fixedExposure.Override(1f);
        var dizi = new (string m, int t, string k)[] { ("SWAT", 0, "A_Rifle_Idle"), ("KSK", 0, "A_Rifle_Aiming_Idle"), ("FSB", 1, "A_Walk_With_Rifle"), ("FSB", 1, "B_standing_firing"), ("SWAT", 0, "B_crouch_firing") };
        for (int i = 0; i < dizi.Length; i++)
        {
            var g = Olustur(dizi[i].m, new Vector3(4.2f + i * 1.3f, 0, 9.2f), 190, dizi[i].t);
            var c = Klip(dizi[i].k); if (c) c.SampleAnimation(g, c.length * 0.3f);
        }
        // lambalar: karakterlerin üstünde
        var l = new GameObject("TestIsik").AddComponent<Light>(); l.gameObject.AddComponent<HDAdditionalLightData>(); l.type = LightType.Spot; l.lightUnit = UnityEngine.Rendering.LightUnit.Lumen; l.intensity = 2500; l.spotAngle = 90; l.range = 12;
        l.transform.position = new Vector3(6.8f, 3.2f, 6.2f); l.transform.rotation = Quaternion.LookRotation(new Vector3(0, -0.6f, 1)); l.shadows = LightShadows.Soft;
        HaritaHazir.Cek(oyuncu, kam, new Vector3(6.8f, 0f, 5.2f), 0, 6, "askerler", 1600, 900);
        Debug.Log("TAMAM askerler");
    }
}
