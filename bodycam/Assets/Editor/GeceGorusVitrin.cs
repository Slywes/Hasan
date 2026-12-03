using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Gece görüşü vitrini: karanlık bir oda kurar, gözlük kapalı/açık (yeşil/beyaz, çift/tek tüp, fener, namlu alevi anı, IR lazer + strobe)
// karelerini Logs/nvg_vitrin/ altına yazar.  Araclar/unity_calistir.sh GeceGorusVitrin.Calis
// Ayrıca kızılötesi malzemelerini (Resources/KizilOtesi) üretir: GeceGorusVitrin.MalzemeKur
public static class GeceGorusVitrin
{
    const string IR = "Assets/Bodycam/Resources/KizilOtesi";
    const int W = 1280, H = 720;

    [MenuItem("Bodycam/Gece Görüşü/Malzemeleri Kur")]
    public static void MalzemeKur()
    {
        Directory.CreateDirectory(IR);
        Mat("M_IR_Isin", 0.04f); Mat("M_IR_Nokta", 1.2f);
        AssetDatabase.SaveAssets();
        Debug.Log("TAMAM IR malzemeleri");
    }

    static Material Mat(string ad, float parlak)
    {
        string yol = $"{IR}/{ad}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(Shader.Find("HDRP/Unlit")); AssetDatabase.CreateAsset(m, yol); }
        m.SetColor("_UnlitColor", Color.black); m.SetColor("_EmissiveColor", new Color(0.9f, 0.95f, 1f) * parlak);
        m.SetFloat("_EmissiveExposureWeight", 0f); m.SetFloat("_UseEmissiveIntensity", 0f);
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m);
        return m;
    }

    static Material Al(string ad, Color yedek)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Bodycam/Malzemeler/{ad}.mat");
        if (m) return m;
        m = new Material(Shader.Find("HDRP/Lit")); m.SetColor("_BaseColor", yedek); return m;
    }

    static GameObject Kutu(string ad, Vector3 merkez, Vector3 boyut, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = ad; g.transform.position = merkez; g.transform.localScale = boyut;
        g.GetComponent<Renderer>().sharedMaterial = m; return g;
    }

    static Light Isik(string ad, LightType tip, Vector3 p, Quaternion r, float lumen, Color renk, float menzil, Transform eb = null)
    {
        var g = new GameObject(ad); if (eb) g.transform.SetParent(eb, false); g.transform.position = p; g.transform.rotation = r;
        var l = g.AddComponent<Light>(); g.AddComponent<HDAdditionalLightData>();
        l.type = tip; l.lightUnit = tip == LightType.Directional ? LightUnit.Lux : LightUnit.Lumen; l.intensity = lumen; l.color = renk; l.range = menzil; l.shadows = LightShadows.None;
        return l;
    }

    static GameObject Model(string yol, Vector3 p, float yon)
    {
        var a = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
        GameObject g;
        if (a) g = (GameObject)PrefabUtility.InstantiatePrefab(a);
        else { g = GameObject.CreatePrimitive(PrimitiveType.Capsule); g.transform.localScale = new Vector3(0.5f, 0.9f, 0.5f); }
        g.transform.position = p; g.transform.rotation = Quaternion.Euler(0, yon, 0);
        // hafif "hazır" duruş: kolları indir (T-poz yerine)
        var an = g.GetComponentInChildren<Animator>();
        if (an && an.isHuman)
        {
            var sol = an.GetBoneTransform(HumanBodyBones.LeftUpperArm); var sag = an.GetBoneTransform(HumanBodyBones.RightUpperArm);
            if (sol) sol.rotation = Quaternion.AngleAxis(-65f, g.transform.forward) * sol.rotation;
            if (sag) sag.rotation = Quaternion.AngleAxis(65f, g.transform.forward) * sag.rotation;
        }
        return g;
    }

    public static void Calis()
    {
        ShaderUtil.allowAsyncCompilation = false;
        MalzemeKur();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var klasor = Path.GetFullPath("Logs/nvg_vitrin"); Directory.CreateDirectory(klasor);

        // ---- mekân: 6 m x 12 m oda + kapı + yan koridor; kasalar, masa ----
        var zemin = Al("concrete_floor_worn_001", new Color(0.4f, 0.4f, 0.4f)); var duvar = Al("painted_plaster_wall", new Color(0.6f, 0.6f, 0.58f));
        var tavan = Al("ceiling_interior", new Color(0.5f, 0.5f, 0.5f)); var ahsap = Al("old_planks_02", new Color(0.4f, 0.3f, 0.2f)); var metal = Al("green_metal_rust", new Color(0.2f, 0.3f, 0.2f));
        var tugla = Al("red_brick_03", new Color(0.5f, 0.3f, 0.25f));
        Kutu("Zemin", new Vector3(0, -0.05f, 6), new Vector3(8, 0.1f, 16), zemin);
        Kutu("Tavan", new Vector3(0, 2.85f, 6), new Vector3(8, 0.1f, 16), tavan);
        Kutu("DuvarSol", new Vector3(-3.1f, 1.4f, 6), new Vector3(0.2f, 2.8f, 16), duvar);
        Kutu("DuvarSagA", new Vector3(3.1f, 1.4f, 2.5f), new Vector3(0.2f, 2.8f, 9), duvar);
        Kutu("DuvarSagB", new Vector3(3.1f, 1.4f, 11.5f), new Vector3(0.2f, 2.8f, 5), duvar);
        Kutu("DuvarSagUst", new Vector3(3.1f, 2.45f, 8f), new Vector3(0.2f, 0.7f, 2), duvar);
        Kutu("DuvarArka", new Vector3(0, 1.4f, 14), new Vector3(8, 2.8f, 0.2f), tugla);
        Kutu("DuvarOn", new Vector3(0, 1.4f, -2), new Vector3(8, 2.8f, 0.2f), duvar);
        Kutu("Kasa1", new Vector3(-2.2f, 0.4f, 5), new Vector3(0.8f, 0.8f, 0.8f), ahsap);
        Kutu("Kasa2", new Vector3(-2.3f, 1.1f, 5.1f), new Vector3(0.6f, 0.6f, 0.6f), ahsap);
        Kutu("Dolap", new Vector3(2.6f, 1.0f, 12f), new Vector3(0.7f, 2.0f, 1.6f), metal);
        Kutu("Masa", new Vector3(-1.2f, 0.75f, 10f), new Vector3(1.6f, 0.06f, 0.9f), ahsap);
        for (int i = 0; i < 4; i++) Kutu("MasaAyak" + i, new Vector3(-1.2f + (i % 2 == 0 ? -0.72f : 0.72f), 0.37f, 10f + (i < 2 ? -0.38f : 0.38f)), new Vector3(0.06f, 0.74f, 0.06f), metal);
        Kutu("Koridor", new Vector3(5.5f, -0.05f, 8), new Vector3(5, 0.1f, 2), zemin);
        Kutu("KoridorDuvar", new Vector3(5.5f, 1.4f, 9.1f), new Vector3(5, 2.8f, 0.2f), duvar);
        Kutu("KoridorDuvar2", new Vector3(5.5f, 1.4f, 6.9f), new Vector3(5, 2.8f, 0.2f), duvar);
        // pencere: dışarıda uzak sokak lambası (hale testi)
        Kutu("PencereBosluk", new Vector3(1.2f, 1.6f, 13.9f), new Vector3(1.2f, 0.9f, 0.05f), Al("M_Cam", new Color(0.1f, 0.1f, 0.12f)));
        var lamba = GameObject.CreatePrimitive(PrimitiveType.Sphere); lamba.name = "SokakLambasi"; Object.DestroyImmediate(lamba.GetComponent<Collider>());
        lamba.transform.position = new Vector3(1.0f, 2.2f, 13.75f); lamba.transform.localScale = Vector3.one * 0.06f;   // duvar lambası (anamorfik parlama testi)
        var lm = new Material(Shader.Find("HDRP/Unlit")); lm.SetColor("_UnlitColor", Color.black); lm.SetColor("_EmissiveColor", new Color(1f, 0.75f, 0.45f) * 0.9f); lm.SetFloat("_EmissiveExposureWeight", 0f); HDMaterial.ValidateMaterial(lm);
        lamba.GetComponent<Renderer>().sharedMaterial = lm;
        Isik("SokakIsigi", LightType.Point, new Vector3(1.0f, 1.9f, 13.4f), Quaternion.identity, 25f, new Color(1f, 0.7f, 0.4f), 6f);

        // ay ışığı (çok zayıf) + koyu gökyüzü + sabit pozlama: çıplak gözle karanlık
        Isik("Ay", LightType.Directional, Vector3.zero, Quaternion.Euler(35, -40, 0), 0.03f, new Color(0.7f, 0.78f, 1f), 0);
        var hacim = new GameObject("Hacim").AddComponent<Volume>(); hacim.isGlobal = true;
        var profil = ScriptableObject.CreateInstance<VolumeProfile>(); hacim.sharedProfile = profil;
        var poz = profil.Add<Exposure>(true); poz.mode.Override(ExposureMode.Fixed); poz.fixedExposure.Override(-1.5f);
        var gok = profil.Add<VisualEnvironment>(true); gok.skyType.Override((int)SkyType.Gradient);
        var gr = profil.Add<GradientSky>(true); gr.top.Override(new Color(0.01f, 0.012f, 0.02f)); gr.middle.Override(new Color(0.01f, 0.01f, 0.014f)); gr.bottom.Override(new Color(0.004f, 0.004f, 0.005f)); gr.multiplier.Override(0.05f);
        profil.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
        var bc = profil.Add<BodycamSikistirma>(true);
        bc.yogunluk.Override(1f); bc.bloklanma.Override(0f); bc.keskinlik.Override(0f); bc.parazit.Override(0f); bc.renkKaymasi.Override(0f); bc.lens.Override(0f); bc.kararma.Override(0f);
        bc.gece.Override(0f); bc.geceFosfor.Override(0f); bc.geceTup.Override(2f); bc.geceGriBeyaz.Override(0f); bc.geceSis.Override(0f); bc.geceIsinma.Override(0f); bc.geceBeyazlat.Override(0f); bc.geceKalicilik.Override(0.08f);
        var dof = profil.Add<DepthOfField>(true); dof.focusMode.Override(DepthOfFieldMode.Manual); dof.nearFocusStart.Override(0.8f); dof.nearFocusEnd.Override(2f); dof.nearMaxBlur = 6f;
        dof.farFocusStart.Override(900f); dof.farFocusEnd.Override(1000f); dof.active = false;

        // ---- oyuncu kamerası: göğüs yüksekliği, OSD damgası, kask IR aydınlatıcısı, fener, namlu ışığı, IR lazer ----
        var kamGo = new GameObject("Kamera"); var kam = kamGo.AddComponent<Camera>(); kamGo.AddComponent<HDAdditionalCameraData>(); kamGo.tag = "MainCamera";
        kam.fieldOfView = 72; kam.nearClipPlane = 0.03f; kam.farClipPlane = 200f;
        kam.transform.position = new Vector3(-0.4f, 1.56f, 0.2f); kam.transform.rotation = Quaternion.Euler(4, 8, 0);
        var damga = kamGo.AddComponent<BodycamArayuz>(); damga.birim = "OH BIRIM 4  K-1147"; damga.saat = 3; damga.dakika = 41; damga.olcek = 2; damga.Yenile();
        var ir = GeceGorus.IRAydinlaticiKur(kam.transform);
        var fener = Isik("Fener", LightType.Spot, Vector3.zero, Quaternion.identity, 650f, new Color(1f, 0.96f, 0.9f), 25f, kam.transform);
        fener.transform.localPosition = new Vector3(0.12f, -0.18f, 0.3f); fener.spotAngle = 55; fener.innerSpotAngle = 20; fener.enabled = false;
        var namlu = Isik("NamluIsigi", LightType.Point, Vector3.zero, Quaternion.identity, 260f, new Color(1f, 0.7f, 0.38f), 4f, kam.transform);
        namlu.transform.localPosition = new Vector3(0.14f, -0.16f, 0.75f); namlu.enabled = false;
        var silahUcu = new GameObject("SilahUcu").transform; silahUcu.SetParent(kam.transform, false); silahUcu.localPosition = new Vector3(0.13f, -0.17f, 0.6f);
        // görüş modeli: kalçadan tutulan tüfek (referanstaki gibi ön planda)
        var (tufek, namluBoy) = TakimKur.Tufek("M4A1", 0.84f); tufek.SetParent(kam.transform, false);
        tufek.localPosition = new Vector3(0.16f, -0.23f, 0.22f); tufek.localRotation = Quaternion.Euler(1.5f, -4f, -6f);
        silahUcu.position = tufek.TransformPoint(0, 0.03f, namluBoy);
        var oyuncuLazer = silahUcu.gameObject.AddComponent<Lazer>(); oyuncuLazer.kizilotesi = true; oyuncuLazer.Kur();

        // ---- ekip arkadaşı (SWAT, IR lazer + omuz strobe) ve şüpheli ----
        var arkadas = Model("Assets/Bodycam/Hazir/Askerler/SWAT/SWAT.fbx", new Vector3(1.4f, 0f, 6.5f), -20f); arkadas.name = "EkipArkadasi";
        var strobe = arkadas.AddComponent<IRStrobe>(); strobe.Kur();
        var arkadasLazer = new GameObject("ArkadasLazer"); arkadasLazer.transform.SetParent(arkadas.transform, false); var al = arkadasLazer.AddComponent<Lazer>(); al.kizilotesi = true; al.Kur();
        var arkadas2 = Model("Assets/Bodycam/Hazir/Askerler/SWAT/SWAT.fbx", new Vector3(-2.0f, 0f, 3.2f), 25f); arkadas2.name = "EkipArkadasi2";
        var strobe2 = arkadas2.AddComponent<IRStrobe>(); strobe2.Kur();
        var al2go = new GameObject("ArkadasLazer2"); al2go.transform.SetParent(arkadas2.transform, false); var al2 = al2go.AddComponent<Lazer>(); al2.kizilotesi = true; al2.Kur();
        var supheli = Model("Assets/Bodycam/Hazir/Askerler/Isyanci/Isyanci.fbx", new Vector3(-1.0f, 0f, 11.2f), 160f); supheli.name = "Supheli";
        // IR ışık çubuğu (kapı önüne atılmış)
        var cubuk = IRCubuk.Olustur(new Vector3(2.4f, 0.03f, 8.2f)); cubuk.transform.rotation = Quaternion.Euler(0, 30, 90); Object.DestroyImmediate(cubuk.GetComponent<Rigidbody>());

        void IR(bool acik)
        {
            Physics.SyncTransforms();   // editörde yeni çarpıştırıcılar ışın testine girsin
            ir.gameObject.SetActive(acik);
            if (acik)
            {
                oyuncuLazer.Guncelle(silahUcu.position, (new Vector3(-0.9f, 1.2f, 11.2f) - silahUcu.position).normalized, kam.transform.position);
                var o = arkadas.transform.position + Vector3.up * 1.35f + arkadas.transform.right * 0.2f + arkadas.transform.forward * 0.5f;
                al.Guncelle(o, (new Vector3(-2.2f, 1.0f, 13.9f) - o).normalized, kam.transform.position);
                var o2 = arkadas2.transform.position + Vector3.up * 1.35f + arkadas2.transform.right * 0.2f + arkadas2.transform.forward * 0.5f;
                al2.Guncelle(o2, (new Vector3(2.9f, 1.3f, 8f) - o2).normalized, kam.transform.position);
            }
            else { oyuncuLazer.Goster(false); al.Goster(false); al2.Goster(false); }
            strobe.Zorla(acik); strobe2.Zorla(acik); cubuk.GetComponent<IRCubuk>().Ayarla(acik);
        }

        BodycamSikistirma.ZamanAdimi = 1f / 30f;
        string Yol(string ad) => Path.Combine(klasor, ad + ".png");
        void Cek(string ad, int tekrar) { float p = HaritaHazir.CekRT(kam, Yol(ad), W, H, tekrar); Debug.Log($"NVG_VITRIN {ad} parlaklik={p:F3}"); }

        // 1) çıplak göz
        IR(false); Cek("01_ciplak_goz", 8);
        // 2) gözlük: yeşil fosfor, çift tüp
        IR(true);
        foreach (var lr in Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None)) Debug.Log($"NVG_LAZER cizgi {lr.name} en={lr.enabled} aktif={lr.gameObject.activeInHierarchy} mat={lr.sharedMaterial?.name} p0={kam.WorldToScreenPoint(lr.GetPosition(0))} p1={kam.WorldToScreenPoint(lr.GetPosition(1))} sinir={lr.bounds}");
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name == "LazerNokta") Debug.Log($"NVG_LAZER nokta aktif={t.gameObject.activeInHierarchy} ekran={kam.WorldToScreenPoint(t.position)} boy={t.localScale.x} mat={t.GetComponent<Renderer>().sharedMaterial?.name}");
        // 2) varsayılan (referans video): tam ekran turkuaz, güçlü vinyet, dar IR spotu, gösterge
        GeceArayuz.Guncelle(0.62f, 0.01285f, 100, true);
        bc.gece.Override(1f); bc.geceFosfor.Override(0f); bc.geceTup.Override(2f); BodycamSikistirma.Sifirla = true; Cek("02_varsayilan_turkuaz_tam", 20);
        bc.geceFosfor.Override(1f); Cek("03_yesil_tam", 4);
        bc.geceFosfor.Override(2f); Cek("04_beyaz_tam", 4);
        // Ready or Not tarzı çift tüp / tek tüp (yakın bulanıklık)
        dof.active = true; bc.geceFosfor.Override(0f); bc.geceTup.Override(1f); Cek("05_cift_tup_turkuaz", 4);
        bc.geceFosfor.Override(1f); Cek("06_cift_tup_yesil", 4);
        bc.geceFosfor.Override(0f); bc.geceTup.Override(0f); Cek("07_tek_tup_turkuaz", 4);
        dof.active = false; bc.geceTup.Override(2f);
        // fener + gözlük: ağır beyazlama
        fener.enabled = true; bc.geceBeyazlat.Override(0.45f); Cek("08_fener_beyazlama", 24); fener.enabled = false; bc.geceBeyazlat.Override(0f);
        // namlu alevi anı: tek karelik parlama, sonra toparlanma
        BodycamSikistirma.Sifirla = true; Cek("09a_namlu_once", 24);
        namlu.enabled = true; Cek("09b_namlu_ani", 1); namlu.enabled = false;
        Cek("09c_namlu_sonra_3kare", 3);
        Cek("09d_namlu_sonra_15kare", 12);
        // takma dizisi (referans 1:13): 0,15 sn gölge iniyor, 0,3 sn gölge, 0,48 sn tüp halkaları + sıcak bulanık, 0,6 sn gri-beyaz, 1,2 sn kazanç iniyor, 2,0 sn oturdu
        bc.gece.Override(0.25f); Cek("10a_takma_0.15sn_golge", 2);
        bc.gece.Override(0.5f); Cek("10b_takma_0.30sn", 2);
        bc.gece.Override(0.8f); Cek("10c_takma_0.48sn_halkalar", 2);
        bc.gece.Override(1f); bc.geceGriBeyaz.Override(1f); BodycamSikistirma.Sifirla = true; Cek("10d_takma_0.6sn_beyazlama", 2);
        bc.geceGriBeyaz.Override(0.36f * 0.55f); bc.geceIsinma.Override(0.36f); Cek("10e_takma_1.2sn_kazanc_iniyor", 2); bc.geceGriBeyaz.Override(0f);
        bc.geceIsinma.Override(0f); Cek("10f_takma_2.0sn_oturdu", 2);
        // toz/duman: kazanç düşer, görüntü yumuşar
        bc.geceSis.Override(0.75f); Cek("13_duman_toz", 4); bc.geceSis.Override(0f);
        // ekip: kask/omuz IR yamaları, soluk IR lazerler
        kam.transform.rotation = Quaternion.Euler(6, 22, 0); BodycamSikistirma.Sifirla = true; GeceArayuz.Guncelle(0.55f, 0.02604f, 97, true); Cek("11_ekip_ir_yamalar", 20);
        kam.transform.position = new Vector3(0.6f, 1.56f, 4.6f); kam.transform.rotation = Quaternion.Euler(4, 30, 0); BodycamSikistirma.Sifirla = true; GeceArayuz.Guncelle(0.7f, 0.03439f, 97, true); Cek("12_ekip_yakin", 20);
        BodycamSikistirma.ZamanAdimi = -1f;
        Debug.Log("TAMAM nvg vitrin " + klasor);
    }
}
