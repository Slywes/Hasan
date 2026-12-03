using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Taktik oynanış nesneleri (v0.10): kapılar, bomba bölgeleri (sprey işaret), bomba, rehine, fırlatılabilir modelleri,
// oyuncu bileşenleri (etkileşim, fırlatma). Yol ağı pişirildikten SONRA çağrılır (kapı kanatları yol ağını kesmesin).
public static class TaktikKur
{
    const string MAT = "Assets/Bodycam/Malzemeler";

    static Material Renk(string ad, Color c, float puruz = 0.3f, float metal = 0f, Color? isima = null)
    {
        string yol = $"{MAT}/{ad}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (!m) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, yol); }
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", puruz); m.SetFloat("_Metallic", metal);
        if (isima.HasValue) { m.SetColor("_EmissiveColor", isima.Value); m.EnableKeyword("_EMISSIVE_COLOR_MAP"); m.SetFloat("_UseEmissiveIntensity", 0); }
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
    }

    static GameObject Kutu(string ad, Transform eb, Vector3 yerel, Vector3 boy, Material m, bool carpisan = true)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = ad;
        g.transform.SetParent(eb, false); g.transform.localPosition = yerel; g.transform.localScale = boy;
        g.GetComponent<Renderer>().sharedMaterial = m;
        if (!carpisan) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    public static void Kur(GameObject oyuncu, TakimMaci mac, AvluKurucu.Bilgi hb, NavMeshData veri)
    {
        NavMesh.RemoveAllNavMeshData(); if (veri) NavMesh.AddNavMeshData(veri);
        Vector3 Agda(Vector3 p) => NavMesh.SamplePosition(p, out var h, 3f, ~0) ? h.position : p;
        var kok = new GameObject("Taktik").transform;
        // ---- kapılar ----
        if (hb.kapilar != null)
        {
            var ahsap = Malzemeler.Al("distressed_painted_planks", 1f, false); var demir = Malzemeler.Al("green_metal_rust", 0.8f, false);
            var kasa = Malzemeler.Al("metal_plate", 0.5f, false); var kol = Renk("M_KapiKolu", new Color(0.55f, 0.55f, 0.52f), 0.7f, 1f);
            int n = 0;
            foreach (var (p, yon, gen, metal) in hb.kapilar)
            {
                var mentese = new GameObject($"Kapi_{n++}").transform; mentese.SetParent(kok, false);
                mentese.position = p; mentese.rotation = Quaternion.Euler(0, yon, 0);
                var kanat = new GameObject("Kanat").transform; kanat.SetParent(mentese, false);
                float h = 2.08f, w = gen - 0.03f;
                var panel = Kutu(metal ? "Kapi_Panel_metal" : "Kapi_Panel_planks", kanat, new Vector3(w / 2 + 0.015f, h / 2 + 0.01f, 0), new Vector3(w, h, 0.045f), metal ? demir : ahsap);
                panel.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On;
                foreach (float z in new[] { -0.045f, 0.045f }) Kutu("Kapi_Kolu", kanat, new Vector3(w - 0.09f, 1.02f, z), new Vector3(0.12f, 0.025f, 0.03f), kol, false);
                // kasa (iki dikme + üst)
                Kutu("Kasa_Sol", mentese, new Vector3(-0.03f, h / 2 + 0.03f, 0), new Vector3(0.06f, h + 0.06f, 0.12f), kasa);
                Kutu("Kasa_Sag", mentese, new Vector3(gen + 0.03f, h / 2 + 0.03f, 0), new Vector3(0.06f, h + 0.06f, 0.12f), kasa);
                Kutu("Kasa_Ust", mentese, new Vector3(gen / 2, h + 0.09f, 0), new Vector3(gen + 0.12f, 0.06f, 0.12f), kasa);
                var k = mentese.gameObject.AddComponent<Kapi>(); k.kanat = kanat; k.genislik = gen; k.kirilabilir = !metal;
            }
        }
        if (mac != null)   // baskın kipinde maç yöneticisi yok: bomba/rehine kurulmaz
        {
            // ---- bomba bölgeleri ----
            mac.bombaBolge = (hb.bomba ?? new Vector3[0]).Select(Agda).ToArray();
            mac.rehineNokta = (hb.rehine ?? new Vector3[0]).Select(Agda).ToArray();
            mac.kurtarmaMerkez = hb.kurtarma; mac.kurtarmaBoyut = hb.kurtarmaBoyut;
            for (int i = 0; i < mac.bombaBolge.Length; i++)
            {
                string harf = i == 0 ? "A" : "B";
                var dokuYol = $"Assets/Bodycam/Dokular/_uretilen_bolge_{harf}.png";
                if (AssetImporter.GetAtPath(dokuYol) is TextureImporter ti && !ti.alphaIsTransparency) { ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport(); }
                string mYol = $"{MAT}/M_Bolge_{harf}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(mYol);
                if (!m) { m = new Material(Shader.Find("HDRP/Decal")); AssetDatabase.CreateAsset(m, mYol); }
                m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(dokuYol)); m.SetColor("_BaseColor", new Color(1, 1, 1, 0.92f));
                HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m);
                var d = new GameObject($"Bolge_{harf}").AddComponent<DecalProjector>(); d.transform.SetParent(kok, false);
                d.transform.position = mac.bombaBolge[i] + Vector3.up * 0.6f; d.transform.rotation = Quaternion.Euler(90, 0, 0);
                d.size = new Vector3(2.6f, 2.6f, 1.4f); d.material = m; d.fadeFactor = 1f;
            }
            // ---- bomba ----
            {
                var polimer = AssetDatabase.LoadAssetAtPath<Material>("Assets/Bodycam/Malzemeler/M_SilahPolimer.mat") ?? Renk("M_BombaGovde", new Color(0.22f, 0.24f, 0.18f));
                var metal = AssetDatabase.LoadAssetAtPath<Material>("Assets/Bodycam/Malzemeler/M_SilahMetal.mat") ?? Renk("M_BombaMetal", new Color(0.3f, 0.3f, 0.3f), 0.6f, 1f);
                var haki = Renk("M_BombaHaki", new Color(0.26f, 0.27f, 0.19f), 0.25f);
                var led = Renk("M_BombaLed", new Color(0.3f, 0.02f, 0.02f), 0.8f, 0f, new Color(40f, 1.5f, 1f));
                var kablo = Renk("M_BombaKablo", new Color(0.55f, 0.08f, 0.06f), 0.4f);
                var b = new GameObject("Bomba"); b.transform.SetParent(kok, false);
                Kutu("Govde", b.transform, new Vector3(0, 0.07f, 0), new Vector3(0.34f, 0.13f, 0.22f), haki, false);
                Kutu("Tus_Takimi", b.transform, new Vector3(0.05f, 0.142f, 0), new Vector3(0.13f, 0.015f, 0.1f), polimer, false);
                Kutu("Ekran", b.transform, new Vector3(-0.08f, 0.142f, 0.02f), new Vector3(0.08f, 0.012f, 0.045f), metal, false);
                var l = Kutu("Led", b.transform, new Vector3(-0.08f, 0.15f, -0.05f), new Vector3(0.015f, 0.012f, 0.015f), led, false);
                foreach (float x in new[] { -0.1f, 0.12f }) Kutu("Kablo", b.transform, new Vector3(x, 0.105f, -0.115f), new Vector3(0.012f, 0.012f, 0.03f), kablo, false);
                foreach (float z in new[] { -0.06f, 0.06f }) Kutu("Bant", b.transform, new Vector3(0, 0.07f, z), new Vector3(0.345f, 0.135f, 0.025f), polimer, false);
                var isik = new GameObject("BombaIsik").AddComponent<Light>(); isik.transform.SetParent(b.transform, false); isik.transform.localPosition = new Vector3(-0.08f, 0.2f, -0.05f);
                isik.gameObject.AddComponent<HDAdditionalLightData>(); isik.type = LightType.Point; isik.lightUnit = LightUnit.Lumen; isik.intensity = 8; isik.range = 2.2f; isik.color = new Color(1f, 0.15f, 0.1f); isik.shadows = LightShadows.None;
                var bc = b.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.07f, 0); bc.size = new Vector3(0.34f, 0.14f, 0.22f); bc.isTrigger = true;
                var bm = b.AddComponent<Bomba>(); bm.led = l.GetComponent<Renderer>(); bm.isik = isik;
                mac.bomba = bm; b.SetActive(false);
            }
            // ---- rehine ----
            mac.rehineSablon = RehineKur(kok);
        }
        // ---- fırlatılabilir modelleri ----
        var sab = new GameObject("FirlatmaSablonlari").transform; sab.SetParent(kok, false);
        var fl = oyuncu.GetComponent<Firlatma>() ?? oyuncu.AddComponent<Firlatma>();
        var koyu = Renk("M_FlasGovde", new Color(0.12f, 0.12f, 0.12f), 0.35f, 0.4f);
        var yesil = Renk("M_SisGovde", new Color(0.24f, 0.28f, 0.22f), 0.3f, 0.2f);
        var zeytin = Renk("M_ElBombasiGovde", new Color(0.24f, 0.26f, 0.17f), 0.3f, 0.1f);
        var metalK = Renk("M_BombaKasik", new Color(0.55f, 0.55f, 0.52f), 0.6f, 1f);
        GameObject Silindir(string ad, Material govde, float cap, float boy)
        {
            var g = new GameObject(ad); g.transform.SetParent(sab, false);
            var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(c.GetComponent<Collider>()); c.transform.SetParent(g.transform, false);
            c.transform.localScale = new Vector3(cap, boy / 2, cap); c.GetComponent<Renderer>().sharedMaterial = govde;
            var u = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(u.GetComponent<Collider>()); u.transform.SetParent(g.transform, false);
            u.transform.localPosition = new Vector3(0, boy / 2 + 0.008f, 0); u.transform.localScale = new Vector3(cap * 0.7f, 0.012f, cap * 0.7f); u.GetComponent<Renderer>().sharedMaterial = metalK;
            var kas = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(kas.GetComponent<Collider>()); kas.transform.SetParent(g.transform, false);
            kas.transform.localPosition = new Vector3(cap * 0.5f, boy * 0.25f, 0); kas.transform.localScale = new Vector3(0.006f, boy * 0.55f, 0.016f); kas.GetComponent<Renderer>().sharedMaterial = metalK;
            g.SetActive(false); return g;
        }
        fl.sablonlar = new[] { Silindir("Sablon_Flas", koyu, 0.045f, 0.12f), Silindir("Sablon_Sis", yesil, 0.055f, 0.14f), ElBombasi(sab, zeytin, metalK) };
        if (!oyuncu.GetComponent<Etkilesim>()) oyuncu.AddComponent<Etkilesim>();
        Debug.Log($"TAKTIK kapı={hb.kapilar?.Length ?? 0} bölge={mac?.bombaBolge.Length ?? 0} rehine={mac?.rehineNokta.Length ?? 0}");
    }

    /// <summary>Oyuncu gövdesi: Özel Harekât (SWAT) ve Silahlı Grup (FSB) modelleri; her birinin yalnız-gölge kopyası. Oyun içinde takıma uyan görünür.</summary>
    public static void GovdeKur(GameObject oyuncu, bool swatOperator = false)
    {
        TakimKur.AnimHazirla(); AnimasyonKur.Hazirla();
        var kontrol = oyuncu.GetComponent<BodycamKontrol>();
        foreach (var (model, takim) in new[] { ("SWAT", 0), ("FSB", 1) })
        {
            GameObject Yap(string ad, bool golge)
            {
                GameObject g = null;
                if (swatOperator && takim == 0)   // baskın: kullanıcının SWAT Operator modeli (yoksa eski SWAT)
                {
                    g = BaskinKurucu.SwatOperator("Siyah", null);
                    if (g) { g.name = ad; g.transform.SetPositionAndRotation(oyuncu.transform.position, Quaternion.Euler(0, oyuncu.transform.eulerAngles.y, 0)); }
                }
                if (!g) { g = TakimKur.Olustur(model, oyuncu.transform.position, oyuncu.transform.eulerAngles.y, takim, ad); TakimKur.SilahGizle(g, model); }
                foreach (var r in g.GetComponentsInChildren<Renderer>())
                {
                    r.shadowCastingMode = golge ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.Off;
                    if (r is SkinnedMeshRenderer smr) { smr.updateWhenOffscreen = true; smr.forceMatrixRecalculationPerRender = !golge; }
                }
                return g;
            }
            var govde = Yap($"OyuncuGovde_{takim}", false); var golgeK = Yap($"OyuncuGovdeGolge_{takim}", true);
            var gan = golgeK.GetComponent<Animator>(); if (gan) gan.enabled = false;   // gölge kopyası pozu gövdeden alır
            var p = govde.AddComponent<PolisGovde>(); p.kontrol = kontrol; p.takim = takim; p.golge = golgeK.transform; p.gogusGizle = swatOperator && takim == 0;
            p.bekleme = TakimKur.Klip("A_Rifle_Idle"); p.yuru = TakimKur.Klip("A_Walk_With_Rifle"); p.kos = TakimKur.Klip("A_Rifle_Run_1");
            p.comelBekle = TakimKur.Klip("B_crouch_firing"); p.comelYuru = AnimasyonKur.Klip("Crouch_Fwd_Loop");
        }
    }

    static GameObject ElBombasi(Transform eb, Material govde, Material metal)
    {
        var g = new GameObject("Sablon_ElBombasi"); g.transform.SetParent(eb, false);
        var k = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(k.GetComponent<Collider>()); k.transform.SetParent(g.transform, false);
        k.transform.localScale = new Vector3(0.062f, 0.078f, 0.062f); k.GetComponent<Renderer>().sharedMaterial = govde;
        var u = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(u.GetComponent<Collider>()); u.transform.SetParent(g.transform, false);
        u.transform.localPosition = new Vector3(0, 0.045f, 0); u.transform.localScale = new Vector3(0.022f, 0.01f, 0.022f); u.GetComponent<Renderer>().sharedMaterial = metal;
        var kas = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(kas.GetComponent<Collider>()); kas.transform.SetParent(g.transform, false);
        kas.transform.localPosition = new Vector3(0.03f, 0.02f, 0); kas.transform.localScale = new Vector3(0.006f, 0.05f, 0.014f); kas.GetComponent<Renderer>().sharedMaterial = metal;
        g.SetActive(false); return g;
    }

    /// <summary>Rehine: Rocketbox Male_Adult_05 (sivil), UAL animasyonları, ragdoll, NavMeshAgent (kapalı), Rehine bileşeni. Kapalı şablon.</summary>
    static GameObject RehineKur(Transform eb)
    {
        const string K = "Assets/Bodycam/Hazir/Rocketbox"; string model = "Male_Adult_05", onek = "m009";
        string fbxYol = $"{K}/{model}/{model}.fbx";
        AnimasyonKur.Hazirla(); AnimasyonKur.Humanoid(fbxYol, false);
        var op = (TextureImporter)AssetImporter.GetAtPath($"{K}/{model}/Textures/{onek}_opacity_color.png");
        if (op != null && !op.alphaIsTransparency) { op.alphaIsTransparency = true; op.SaveAndReimport(); }
        Material govde = SupheliKur.Mat($"M_{model}_Govde", $"{onek}_body_color.png", false, model), bas = SupheliKur.Mat($"M_{model}_Bas", $"{onek}_head_color.png", false, model),
                 sac = SupheliKur.Mat($"M_{model}_Opaklik", $"{onek}_opacity_color.png", true, model);
        var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbxYol));
        PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        g.name = "RehineSablon"; g.transform.SetParent(eb, false);
        foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) { string n = mats[i] ? mats[i].name : ""; mats[i] = n.Contains("head") ? bas : n.Contains("opacity") ? sac : govde; }
            if (mats.Length >= 3) { mats[0] = govde; mats[1] = bas; mats[2] = sac; }
            r.sharedMaterials = mats; r.updateWhenOffscreen = false; r.shadowCastingMode = ShadowCastingMode.On;
        }
        var anim = g.GetComponent<Animation>(); if (anim) Object.DestroyImmediate(anim);
        var an = g.GetComponent<Animator>() ?? g.AddComponent<Animator>();
        if (an.avatar == null) foreach (var o in AssetDatabase.LoadAllAssetsAtPath(fbxYol)) if (o is Avatar av) an.avatar = av;
        an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.runtimeAnimatorController = null;
        Asker.RagdollKur(g);
        var ag = g.AddComponent<NavMeshAgent>(); ag.radius = 0.3f; ag.height = 1.75f; ag.speed = 2.4f; ag.angularSpeed = 360; ag.acceleration = 10; ag.stoppingDistance = 1f; ag.enabled = false;
        var rh = g.AddComponent<Rehine>();
        rh.klipler = new[] { "Crouch_Idle_Loop", "Walk_Loop", "Jog_Fwd_Loop", "Hit_Chest", "Idle_Loop" }.Select(AnimasyonKur.Klip).ToArray();
        foreach (var (k, ad) in rh.klipler.Zip(new[] { "Crouch_Idle_Loop", "Walk_Loop", "Jog_Fwd_Loop", "Hit_Chest", "Idle_Loop" }, (k, ad) => (k, ad))) if (!k) Debug.LogError("HATA rehine klibi yok " + ad);
        g.SetActive(false);
        return g;
    }
}
