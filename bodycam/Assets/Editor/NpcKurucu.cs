using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// NPC kurucu (polis baskını): Rocketbox (MIT, Microsoft) yüz blendshape'li avatarlar → HDRP malzemeli, humanoid, ragdoll'lu sivil/şüpheli prefabları.
//  • Avatarlar: Assets/Fab/Rocketbox/<Ad>/<Ad>_facial.fbx (175 blendshape: ARKit + viseme + FACS), dokular PNG (FBX .tga arar: malzemeleri biz kurar, yeniden eşleriz)
//  • Animasyonlar: Assets/Fab/Rocketbox/Animasyon/*.fbx (Bip01), humanoid, avatar kopyası (kadın/erkek)
//  • Her NPC farklı: NpcKisilik tohumla (klip varyantları, hız, tepki, titreme, el/diz stili, yüz yoğunluğu/asimetri, başlangıç etkinliği)
// BaskinKurucu yansımayla çağırır: Avatarlar(), SivilSablonu(...), SupheliSablonu(...). Prefablar Assets/Fab/Prefab/Npc/ altına.
public static class NpcKurucu
{
    public const string RB = "Assets/Fab/Rocketbox", AN = RB + "/Animasyon", PREFAB = "Assets/Fab/Prefab/Npc";

    static readonly string[] AVATARLAR = { "Female_Adult_01", "Female_Adult_03", "Female_Adult_04", "Female_Adult_11", "Female_Adult_12", "Female_Adult_17", "Business_Female_02",
                                           "Male_Adult_01", "Male_Adult_02", "Male_Adult_04", "Male_Adult_06", "Male_Adult_09", "Male_Adult_12", "Male_Adult_17", "Male_Adult_18", "Business_Male_02" };
    /// <summary>Şüpheliye uygun (günlük/sokak kıyafetli erkek ve kadın) avatarlar.</summary>
    public static readonly string[] SUPHELI_AVATAR = { "Male_Adult_18", "Male_Adult_04", "Male_Adult_17", "Male_Adult_06", "Male_Adult_12", "Male_Adult_09", "Female_Adult_12", "Male_Adult_02" };

    /// <summary>Kullanılabilir avatar adları (dosyası olanlar).</summary>
    public static string[] Avatarlar() => AVATARLAR.Where(a => File.Exists(FbxYol(a))).ToArray();
    public static bool Kadin(string avatar) => avatar.Contains("Female");
    static string FbxYol(string avatar) => $"{RB}/{avatar}/{avatar}_facial.fbx";

    // ======================= içe aktarma =======================
    /// <summary>Bütün avatarlar ve animasyonlar (bir kez; ayarlar userData ile işaretli).</summary>
    public static void Hazirla()
    {
        foreach (var a in Avatarlar()) AvatarHazirla(a);
        AnimHazirla();
    }

    /// <summary>Avatar FBX: humanoid, blendshape açık, malzemeler bizim HDRP malzemelerine eşlenir.</summary>
    public static void AvatarHazirla(string avatar)
    {
        var yol = FbxYol(avatar);
        var mi = (ModelImporter)AssetImporter.GetAtPath(yol);
        if (mi == null) { Debug.LogError("HATA avatar yok " + avatar); return; }
        if (mi.userData == "npc2") return;
        if (mi.userData != "npc1")
        {
            mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.importAnimation = false; mi.importBlendShapes = true; mi.importBlendShapeNormals = ModelImporterNormals.Calculate;
            mi.importCameras = false; mi.importLights = false; mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            mi.userData = "npc1"; mi.SaveAndReimport();
        }
        // FBX malzeme adları: <önek>_body / _head / _opacity / _glasses
        var adlar = AssetDatabase.LoadAllAssetsAtPath(yol).OfType<Material>().Select(m => m.name).Distinct().ToList();
        foreach (var kv in mi.GetExternalObjectMap()) if (kv.Key.type == typeof(Material) && !adlar.Contains(kv.Key.name)) adlar.Add(kv.Key.name);
        var onek = OnekBul(avatar);
        foreach (var ad in adlar)
        {
            string k = ad.ToLowerInvariant();
            var m = k.Contains("glasses") ? Malzeme(avatar, onek, "gozluk") : k.Contains("opacity") ? Malzeme(avatar, onek, "opaklik") : k.Contains("head") ? Malzeme(avatar, onek, "bas") : Malzeme(avatar, onek, "govde");
            mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), ad), m);
        }
        mi.userData = "npc2"; mi.SaveAndReimport();
    }

    static string OnekBul(string avatar)
    {
        var d = $"{RB}/{avatar}/Textures";
        var f = Directory.Exists(d) ? Directory.GetFiles(d, "*_body_color.png").FirstOrDefault() : null;
        return f == null ? "x" : Path.GetFileName(f).Replace("_body_color.png", "");
    }

    static Texture2D Doku(string yol, bool normal, bool alfa, int boy)
    {
        var imp = AssetImporter.GetAtPath(yol) as TextureImporter; if (imp == null) return null;
        bool d = false;
        if (normal && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; d = true; }
        if (alfa && !imp.alphaIsTransparency) { imp.alphaIsTransparency = true; d = true; }
        if (imp.maxTextureSize != boy) { imp.maxTextureSize = boy; d = true; }
        if (d) imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
    }

    /// <summary>HDRP/Lit malzeme: gövde, baş (yakın plan için 2K), opaklık (saç/kirpik: alfa kesme, çift yüz), gözlük.</summary>
    static Material Malzeme(string avatar, string onek, string tur)
    {
        string yol = $"{RB}/{avatar}/M_{avatar}_{tur}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (!m) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, yol); }
        string t = $"{RB}/{avatar}/Textures/{onek}";
        Texture2D renk = null, nor = null; bool kesik = false; float puruz = 0.25f;
        switch (tur)
        {
            case "govde": renk = Doku($"{t}_body_color.png", false, false, 2048); nor = Doku($"{t}_body_normal.png", true, false, 1024); puruz = 0.22f; break;
            case "bas": renk = Doku($"{t}_head_color.png", false, false, 2048); nor = Doku($"{t}_head_normal.png", true, false, 1024); puruz = 0.38f; break;
            case "opaklik": renk = Doku($"{t}_opacity_color.png", false, true, 1024); kesik = true; puruz = 0.3f; if (!renk) renk = Doku($"{t}_head_color.png", false, false, 2048); break;
            case "gozluk": renk = Doku($"{t}_glasses_opacity_color.png", false, true, 1024); nor = Doku($"{t}_glasses_normal.png", true, false, 1024); kesik = true; puruz = 0.85f; break;
        }
        m.SetTexture("_BaseColorMap", renk); m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_NormalMap", nor); m.SetFloat("_NormalScale", 1f);
        if (nor) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");
        m.SetFloat("_Metallic", 0); m.SetFloat("_Smoothness", puruz);
        m.SetFloat("_AlphaCutoffEnable", kesik ? 1 : 0); m.SetFloat("_AlphaCutoff", 0.42f); m.SetFloat("_DoubleSidedEnable", kesik ? 1 : 0);
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Rocketbox klipleri: humanoid (kadın/erkek avatarından kopya), döngü, kök hareketi poza gömülü (yürüyüş/koşu yerinde).</summary>
    public static void AnimHazirla()
    {
        AvatarHazirla("Female_Adult_01"); AvatarHazirla("Male_Adult_01");
        var kadin = AssetDatabase.LoadAllAssetsAtPath(FbxYol("Female_Adult_01")).OfType<Avatar>().FirstOrDefault();
        var erkek = AssetDatabase.LoadAllAssetsAtPath(FbxYol("Male_Adult_01")).OfType<Avatar>().FirstOrDefault();
        if (!Directory.Exists(AN)) { Debug.LogError("HATA animasyon klasörü yok " + AN); return; }
        int n = 0;
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var dosya in Directory.GetFiles(AN, "*.fbx"))
            {
                var yol = dosya.Replace('\\', '/');
                var mi = (ModelImporter)AssetImporter.GetAtPath(yol); if (mi == null || mi.userData == "npcanim2") continue;
                string ad = Path.GetFileNameWithoutExtension(yol);
                var kl = mi.defaultClipAnimations; if (kl.Length == 0) { Debug.LogError("HATA klip yok " + ad); continue; }
                mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                mi.sourceAvatar = ad.StartsWith("f_") ? kadin : erkek;
                mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importAnimation = true; mi.importCameras = false; mi.importLights = false;
                var k = kl[0]; k.name = ad;
                bool gecis = ad.EndsWith("_in") || ad.EndsWith("_out") || ad.Contains("turn_") || ad.Contains("_start") || ad.Contains("_stop");
                bool yer = ad.Contains("run_") || ad.Contains("walk_");                       // yürüyüş/koşu: yatay kök hareketi ayıklanır (yerinde)
                k.loopTime = !gecis; k.loopPose = !gecis && !yer;
                k.lockRootRotation = true; k.lockRootHeightY = true; k.lockRootPositionXZ = !yer;
                k.keepOriginalOrientation = true; k.keepOriginalPositionY = true; k.keepOriginalPositionXZ = true;
                mi.clipAnimations = new[] { k }; mi.userData = "npcanim2"; mi.SaveAndReimport(); n++;
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        if (n > 0) Debug.Log($"NPC animasyon içe aktarıldı {n}");
    }

    static readonly Dictionary<string, AnimationClip> klipOnbellek = new Dictionary<string, AnimationClip>();
    public static AnimationClip Klip(string ad)
    {
        if (klipOnbellek.TryGetValue(ad, out var c) && c) return c;
        c = AssetDatabase.LoadAllAssetsAtPath($"{AN}/{ad}.fbx").OfType<AnimationClip>().FirstOrDefault(x => !x.name.StartsWith("__preview"));
        if (c) klipOnbellek[ad] = c;
        return c;
    }

    static readonly Dictionary<Sivil.Rol, string[]> MIXAMO_EK = new Dictionary<Sivil.Rol, string[]> {
        { Sivil.Rol.Sin, new[] { "Terrified", "Scared", "Scared (1)" } }, { Sivil.Rol.Saklan, new[] { "Cover Idle" } }, { Sivil.Rol.DizCok, new[] { "Kneeling Idle" } },
        { Sivil.Rol.Yalvar, new[] { "Praying" } }, { Sivil.Rol.Aglama, new[] { "Crying" } }, { Sivil.Rol.Yarali, new[] { "Injured Walk", "Injured Run" } },
        { Sivil.Rol.Kos, new[] { "Running", "Running Tired" } }, { Sivil.Rol.EtrafaBak, new[] { "Looking Around" } }, { Sivil.Rol.Konus, new[] { "Talking" } },
        { Sivil.Rol.Oturma, new[] { "Sitting Idle" } }, { Sivil.Rol.Yuru, new[] { "Walking" } } };
    static AnimationClip MixamoKlip(string ad)
    {
        if (klipOnbellek.TryGetValue("mx_" + ad, out var c) && c) return c;
        c = AssetDatabase.LoadAllAssetsAtPath($"Assets/Vanta/Animasyon/Mixamo/{ad}.fbx").OfType<AnimationClip>().FirstOrDefault(x => !x.name.StartsWith("__preview"));
        if (c) klipOnbellek["mx_" + ad] = c;
        return c;
    }

    // ======================= animasyon setleri =======================
    static readonly (Sivil.Rol rol, string[] adlar)[] ROLLER =
    {
        (Sivil.Rol.Bekle, new[] { "idle_neutral_01", "idle_waiting_01", "idle_breathe_01" }),
        (Sivil.Rol.Konus, new[] { "gestic_talk_neutral_01", "gestic_talk_excited_01" }),
        (Sivil.Rol.Yuru, new[] { "walk_neutral", "walk_fast_01" }),
        (Sivil.Rol.Kos, new[] { "run_fast_01", "run_neutral", "run_fast_02" }),
        (Sivil.Rol.Sin, new[] { "idle_nervous_01", "idle_nervous_02", "idle_nervous_03", "idle_shake_arms_01", "gestic_listen_nervous_01", "gestic_talk_femalestressed_01", "gestic_talk_nervous_01", "gestic_talk_nervous_02" }),
        (Sivil.Rol.Saklan, new[] { "crouch_idle", "crouch_gestic" }),
        (Sivil.Rol.ElKaldir, new[] { "idle_breathe_01", "idle_nervous_01", "idle_nervous_03" }),
        (Sivil.Rol.DizCok, new[] { "idle_breathe_01", "idle_nervous_02" }),
        (Sivil.Rol.Kelepceli, new[] { "idle_breathe_01", "idle_neutral_01" }),
        (Sivil.Rol.Saskin, new[] { "idle_look_around_01", "idle_look_around_02", "idle_look_around_03" }),
        (Sivil.Rol.EtrafaBak, new[] { "idle_look_around_01", "idle_look_around_02", "idle_look_around_03" }),
        (Sivil.Rol.Yalvar, new[] { "gestic_talk_sad_01", "gestic_listen_deny_01", "gestic_listen_deny_06", "gestic_shrug_01", "gestic_listen_sad_01" }),
        (Sivil.Rol.Ofke, new[] { "gestic_talk_angry_01", "gestic_talk_angry_02", "idle_angry_01", "idle_angry_02", "gestic_listen_angry_01" }),
        (Sivil.Rol.Aglama, new[] { "gestic_listen_sad_01", "gestic_talk_sad_01" }),
        (Sivil.Rol.Oturma, new[] { "sit_chair_idle_neutral_01", "sit_chair_idle_waiting_01", "sit_chair_idle_look_around" }),
        (Sivil.Rol.Uyu, new[] { "sit_chair_idle_neutral_01" }),
        (Sivil.Rol.OturKorku, new[] { "sit_chair_idle_nervous_01", "sit_table_idle_nervous_01" }),
        (Sivil.Rol.Yarali, new[] { "walk_injured", "walk_bruised", "run_injured" }),
        (Sivil.Rol.Aktivite, new[] { "idle_waiting_01", "idle_neutral_01" }),
    };

    /// <summary>Kişiye özel set: her rol için kendi cinsiyetinin klipleri (yoksa öbürü), tohumla karıştırılıp en çok 3 varyant.</summary>
    public static Sivil.RolKlip[] Setler(bool kadin, int tohum)
    {
        var r = new System.Random(tohum * 104729 + 7);
        var liste = new List<Sivil.RolKlip>();
        foreach (var (rol, adlar) in ROLLER)
        {
            var bulunan = new List<AnimationClip>();
            foreach (var a in adlar) { var c = Klip((kadin ? "f_" : "m_") + a); if (c) bulunan.Add(c); }
            if (bulunan.Count == 0) foreach (var a in adlar) { var c = Klip((kadin ? "m_" : "f_") + a); if (c) bulunan.Add(c); }
            // Mixamo ekleri (motion-capture, daha canlı): korku, büzülme, ağlama, dua, yaralı yürüyüş, diz çökme, konuşma
            if (MIXAMO_EK.TryGetValue(rol, out var ek)) foreach (var m in ek) { var c = MixamoKlip(m); if (c) bulunan.Add(c); }
            if (bulunan.Count == 0) continue;
            var secili = bulunan.OrderBy(_ => r.Next()).Take(rol == Sivil.Rol.Sin || rol == Sivil.Rol.Yalvar || rol == Sivil.Rol.Ofke ? 4 : 3).ToArray();
            liste.Add(new Sivil.RolKlip { rol = rol, klipler = secili });
        }
        return liste.ToArray();
    }

    // ======================= gövde =======================
    /// <summary>Avatarın sahne örneği: humanoid Animator, HDRP malzemeleri, ragdoll, NavMeshAgent (kapalı). Henüz davranış yok.</summary>
    public static GameObject Govde(string avatar, string ad)
    {
        Hazirla();
        var yol = FbxYol(avatar);
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
        if (!fbx) { Debug.LogError("HATA avatar yüklenemedi " + avatar); return null; }
        var g = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        g.name = ad;
        var anim = g.GetComponent<Animation>(); if (anim) Object.DestroyImmediate(anim);
        var an = g.GetComponent<Animator>() ?? g.AddComponent<Animator>();
        if (an.avatar == null) an.avatar = AssetDatabase.LoadAllAssetsAtPath(yol).OfType<Avatar>().FirstOrDefault();
        an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.runtimeAnimatorController = null;
        foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            r.updateWhenOffscreen = false; r.shadowCastingMode = ShadowCastingMode.On; r.skinnedMotionVectors = true;
            // eşleme tutmadıysa ada göre ata (yedek)
            var mats = r.sharedMaterials; var onek = OnekBul(avatar);
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] && mats[i].shader && mats[i].shader.name == "HDRP/Lit" && mats[i].name.StartsWith("M_")) continue;
                string k = mats[i] ? mats[i].name.ToLowerInvariant() : (i == 0 ? "body" : i == 1 ? "head" : "opacity");
                mats[i] = k.Contains("glasses") ? Malzeme(avatar, onek, "gozluk") : k.Contains("opacity") ? Malzeme(avatar, onek, "opaklik") : k.Contains("head") ? Malzeme(avatar, onek, "bas") : Malzeme(avatar, onek, "govde");
            }
            r.sharedMaterials = mats;
        }
        Asker.RagdollKur(g);
        var ag = g.AddComponent<NavMeshAgent>(); ag.radius = 0.3f; ag.height = 1.75f; ag.speed = 2.4f; ag.angularSpeed = 360; ag.acceleration = 10; ag.stoppingDistance = 0.6f; ag.autoBraking = true; ag.enabled = false;
        return g;
    }

    // el donanımları: telefon (parlayan ekran — gece görüşünde seçilir) ve sigara (közü yanar)
    static void ElDonanimi(GameObject g, NpcKisilik k)
    {
        var an = g.GetComponent<Animator>(); var el = an.GetBoneTransform(HumanBodyBones.RightHand); if (!el) return;
        var orta = an.GetBoneTransform(HumanBodyBones.RightMiddleProximal); var isaret = an.GetBoneTransform(HumanBodyBones.RightIndexProximal);
        var parmakYon = orta ? (orta.position - el.position).normalized : el.right;
        var avuc = el.position + parmakYon * 0.05f;
        Material Mat(string ad, Color c, float puruz, Color? isima = null)
        {
            string y = $"{RB}/{ad}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(y);
            if (!m) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, y); }
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", puruz); m.SetFloat("_Metallic", 0);
            if (isima.HasValue) { m.SetColor("_EmissiveColor", isima.Value); m.SetFloat("_UseEmissiveIntensity", 0); }
            HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
        }
        GameObject Kutu(string ad, Transform eb, Vector3 boy, Material m, PrimitiveType p = PrimitiveType.Cube)
        {
            var o = GameObject.CreatePrimitive(p); o.name = ad; Object.DestroyImmediate(o.GetComponent<Collider>());
            o.transform.SetParent(eb, false); o.transform.localScale = boy; var r = o.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; return o;
        }
        // telefon
        var tel = new GameObject("Telefon").transform; tel.SetParent(el, false);
        tel.position = avuc; tel.rotation = Quaternion.LookRotation(parmakYon, g.transform.forward);
        Kutu("Govde", tel, new Vector3(0.072f, 0.009f, 0.15f), Mat("M_NpcTelefon", new Color(0.03f, 0.03f, 0.035f), 0.8f));
        var ekran = Kutu("Ekran", tel, new Vector3(0.064f, 0.001f, 0.138f), Mat("M_NpcTelefonEkran", new Color(0.05f, 0.06f, 0.08f), 0.9f, new Color(1.2f, 1.6f, 2.2f) * 6f));
        ekran.transform.localPosition = new Vector3(0, 0.0052f, 0);
        tel.gameObject.SetActive(false); k.telefon = tel;
        // sigara: işaret ve orta parmak arasında
        var sig = new GameObject("Sigara").transform; sig.SetParent(el, false);
        sig.position = isaret && orta ? (isaret.position + orta.position) * 0.5f + parmakYon * 0.02f : avuc;
        sig.rotation = Quaternion.LookRotation(g.transform.right, Vector3.up);
        var s = Kutu("Govde", sig, new Vector3(0.008f, 0.04f, 0.008f), Mat("M_NpcSigara", new Color(0.9f, 0.88f, 0.82f), 0.2f), PrimitiveType.Cylinder);
        s.transform.localRotation = Quaternion.Euler(90, 0, 0);
        var koz = Kutu("Koz", sig, new Vector3(0.0085f, 0.004f, 0.0085f), Mat("M_NpcSigaraKoz", new Color(0.3f, 0.05f, 0.02f), 0.3f, new Color(6f, 1.2f, 0.2f) * 4f), PrimitiveType.Cylinder);
        koz.transform.localRotation = Quaternion.Euler(90, 0, 0); koz.transform.localPosition = new Vector3(0, 0, 0.042f);
        sig.gameObject.SetActive(false); k.sigara = sig;
        // ince belli çay bardağı (avuçta)
        var cay = new GameObject("Cay").transform; cay.SetParent(el, false);
        cay.position = avuc + g.transform.forward * 0.02f; cay.rotation = Quaternion.LookRotation(g.transform.forward, Vector3.up);
        var bardak = Kutu("Bardak", cay, new Vector3(0.048f, 0.045f, 0.048f), Mat("M_NpcCayBardak", new Color(0.55f, 0.22f, 0.06f), 0.92f), PrimitiveType.Cylinder);
        bardak.transform.localPosition = new Vector3(0, 0.02f, 0);
        cay.gameObject.SetActive(false); k.cay = cay;
    }

    static NpcKisilik Kisilik(GameObject g, string avatar, int tohum, bool supheli)
    {
        var k = g.AddComponent<NpcKisilik>(); k.Rastgele(tohum, supheli);
        k.setler = Setler(Kadin(avatar), tohum);
        return k;
    }

    static GameObject Kaydet(GameObject g, string ad)
    {
        Directory.CreateDirectory(PREFAB);
        var yol = $"{PREFAB}/{ad}.prefab";
        var p = PrefabUtility.SaveAsPrefabAsset(g, yol);
        Object.DestroyImmediate(g);
        return p;
    }

    // ======================= şablonlar =======================
    /// <summary>Sivil şablonu: Rocketbox yüz ifadeli avatar + Uyum + Yuz + NpcBeden + NpcKisilik + Sivil (animasyon setleri dolu) + ragdoll + NavMeshAgent (kapalı).
    /// Prefab varlığı döner (Assets/Fab/Prefab/Npc/Sivil_&lt;avatar&gt;_&lt;tip&gt;_&lt;tohum&gt;.prefab).</summary>
    public static GameObject SivilSablonu(string avatarAdi, Sivil.Tip tip, int tohum)
    {
        var g = Govde(avatarAdi, $"Sivil_{avatarAdi}"); if (!g) return null;
        g.GetComponent<NavMeshAgent>().speed = 2.6f; g.GetComponent<NavMeshAgent>().avoidancePriority = 60;
        var k = Kisilik(g, avatarAdi, tohum, false);
        ElDonanimi(g, k);
        var u = g.AddComponent<Uyum>(); u.supheli = false;
        var y = g.AddComponent<Yuz>(); u.yuz = y;
        g.AddComponent<NpcBeden>();
        var s = g.AddComponent<Sivil>(); s.tip = tip;
        return Kaydet(g, $"Sivil_{avatarAdi}_{tip}_{tohum}");
    }

    /// <summary>Şüpheli şablonu: avatar + Asker (takim 1, tüfek klipleri + kişilik klipleri, AKM) + Bot + Uyum + Yuz + NpcBeden + NpcKisilik + SupheliDavranis + ragdoll + NavMeshAgent (kapalı).
    /// Bot'un atisSesleri/alevMalzeme/kovanOrnegi/rota alanları çağıran tarafından doldurulur. Prefab varlığı döner.</summary>
    public static GameObject SupheliSablonu(string avatarAdi, SupheliDavranis.Arketip a, int tohum)
    {
        var g = Govde(avatarAdi, $"Supheli_{avatarAdi}"); if (!g) return null;
        var ag = g.GetComponent<NavMeshAgent>(); ag.speed = 2.2f; ag.radius = 0.32f; ag.height = 1.8f; ag.angularSpeed = 300; ag.acceleration = 8; ag.stoppingDistance = 0.4f; ag.avoidancePriority = 45;
        var k = Kisilik(g, avatarAdi, tohum, true);
        var asker = g.AddComponent<Asker>(); asker.takim = 1; asker.ad = "Şüpheli";
        var ek = new List<AnimationClip>(TakimKur.AskerKlipleri());
        foreach (var rol in new[] { Sivil.Rol.ElKaldir, Sivil.Rol.DizCok, Sivil.Rol.Kelepceli, Sivil.Rol.Bekle, Sivil.Rol.Konus, Sivil.Rol.Oturma, Sivil.Rol.Aktivite })
            foreach (var s in k.setler) if (s.rol == rol) foreach (var c in s.klipler) if (c && !ek.Contains(c)) ek.Add(c);
        asker.klipler = ek.ToArray();
        var (tf, nb) = TakimKur.Tufek("AKM", 0.88f); tf.SetParent(g.transform, true); asker.silah = tf; asker.namluBoyu = nb;
        var b = g.AddComponent<Bot>(); b.tepki = a == SupheliDavranis.Arketip.Profesyonel ? 0.4f : a == SupheliDavranis.Arketip.Korkak ? 0.7f : 0.55f;
        b.cesur = a == SupheliDavranis.Arketip.Delirmis || a == SupheliDavranis.Arketip.Saldirgan;
        b.alevMalzeme = AssetDatabase.LoadAssetAtPath<Material>("Assets/Bodycam/Malzemeler/M_NamluAlevi.mat");
        b.atisSesleri = new[] { "tufek_seri_0", "tufek_seri_1", "tufek_0" }.Select(n => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Bodycam/Ses/Gercek/{n}.wav")).Where(c => c).ToArray();
        ElDonanimi(g, k);
        var u = g.AddComponent<Uyum>(); u.supheli = true;
        var y = g.AddComponent<Yuz>(); u.yuz = y;
        g.AddComponent<NpcBeden>();
        var d = g.AddComponent<SupheliDavranis>(); d.arketip = a;
        return Kaydet(g, $"Supheli_{avatarAdi}_{a}_{tohum}");
    }

    /// <summary>Çocuk şablonu: Rocketbox'ta çocuk yok — genç görünümlü yetişkin avatar %70 ölçekte, ince ses, yumuşak yüz, saklanan tip.
    /// Annesi (Sivil.Tip.KorurAnne) tehditte ona koşar ve sarılır. Prefab varlığı döner.</summary>
    public static GameObject CocukSablonu(string avatarAdi, int tohum)
    {
        var g = Govde(avatarAdi, $"Cocuk_{avatarAdi}"); if (!g) return null;
        g.transform.localScale = Vector3.one * 0.7f;
        var ag = g.GetComponent<NavMeshAgent>(); ag.speed = 2.8f; ag.avoidancePriority = 70;
        var k = Kisilik(g, avatarAdi, tohum, false);
        k.perde = 1.38f; k.ifadeYogunlugu = 1.2f; k.dinlenmeYuzu = 0.4f; k.cesaret = 0.1f; k.aglamaEgilimi = 0.9f; k.titreme = 0.8f; k.hiz = 1.1f;
        var u = g.AddComponent<Uyum>(); u.supheli = false;
        var y = g.AddComponent<Yuz>(); u.yuz = y;
        g.AddComponent<NpcBeden>();
        var s = g.AddComponent<Sivil>(); s.tip = Sivil.Tip.Saklanir; s.cocuk = true;
        return Kaydet(g, $"Cocuk_{avatarAdi}_{tohum}");
    }

    /// <summary>Örnek prefab takımı: 8 sivil + 5 şüpheli (her biri farklı avatar/kişilik).</summary>
    public static void HepsiniKur()
    {
        Hazirla();
        var av = Avatarlar(); int n = 0;
        for (int i = 0; i < 8; i++) { if (SivilSablonu(av[(i * 3) % av.Length], (Sivil.Tip)(i % 5), 100 + i)) n++; }
        for (int i = 0; i < 5; i++) { if (SupheliSablonu(SUPHELI_AVATAR[i % SUPHELI_AVATAR.Length], (SupheliDavranis.Arketip)i, 200 + i)) n++; }
        AssetDatabase.SaveAssets();
        Debug.Log($"TAMAM npc prefab {n}");
    }

    /// <summary>Teşhis: blendshape/malzeme/humanoid ve klip sayıları.</summary>
    public static void Incele()
    {
        Hazirla();
        foreach (var a in Avatarlar())
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(FbxYol(a));
            var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
            var av = AssetDatabase.LoadAllAssetsAtPath(FbxYol(a)).OfType<Avatar>().FirstOrDefault();
            Debug.Log($"INCELE {a} shape={smr.sharedMesh.blendShapeCount} mat=[{string.Join(",", smr.sharedMaterials.Select(m => m ? m.name : "null"))}] insan={av && av.isHuman}");
        }
        int k = 0; foreach (var (rol, adlar) in ROLLER) foreach (var x in adlar) foreach (var p in new[] { "f_", "m_" }) if (Klip(p + x)) k++;
        Debug.Log($"INCELE klip={k} ornek={(Klip("m_idle_nervous_01") ? Klip("m_idle_nervous_01").length : -1)}s humanoid={(Klip("m_idle_nervous_01") ? Klip("m_idle_nervous_01").humanMotion : false)}");
        Debug.Log("TAMAM incele");
    }
}
