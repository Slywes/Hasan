using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using A = AtolyeKurucu;

// v0.5 harita: gündüz fabrika avlusu (≈70 × 50 m). Batı: Özel Harekât, doğu: Silahlı Grup.
// Üç koridor: kuzeyde içinden geçilen sac depo, ortada konteyner/bariyer siperli açık avlu, güneyde ofis bloğu ile tel çit arası dar sokak.
// Gerçek varlıklar: Poly Haven modelleri ve dokuları (CC0), factory_yard HDRI gökyüzü + güneş.
public static class AvluKurucu
{
    const string KOK = "Assets/Bodycam";
    public const string SAHNE = KOK + "/Scenes/Avlu.unity", PROFIL = KOK + "/Settings/AvluProfil.asset";

    public class Bilgi
    {
        public Bounds sinir;
        public Vector3[] dog0, dog1; public float yon0, yon1;
        public Vector3[][] rota0, rota1;
        // raunt kipleri (v0.10): bomba bölgeleri (A, B), rehine noktaları, kurtarma bölgesi, kapılar (menteşe, yön, genişlik, metal mi)
        public Vector3[] bomba, rehine; public Vector3 kurtarma, kurtarmaBoyut = new Vector3(8, 4, 12);
        public (Vector3 p, float yon, float gen, bool metal)[] kapilar;
    }

    static Material Mat(string ad, float olcek, Color? ton = null) => Malzemeler.Al(ad, olcek, true, ton);

    static Material Renkli(Material kaynak, string ad, Color ton)
    {
        string yol = $"{KOK}/Malzemeler/{ad}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(kaynak); AssetDatabase.CreateAsset(m, yol); }
        m.CopyPropertiesFromMaterial(kaynak); m.SetColor("_BaseColor", ton); EditorUtility.SetDirty(m); return m;
    }

    // vurulunca devrilen / itilebilen eşyalar: ad → yoğunluk (kg/m³, içi boş kasalar düşük)
    static readonly Dictionary<string, float> DINAMIK = new Dictionary<string, float> {
        { "wooden_crate_01", 160 }, { "wooden_crate_02", 160 }, { "plastic_crate_01", 40 }, { "plastic_crate_02", 40 }, { "plastic_crate_03", 40 },
        { "barrel_03", 120 }, { "cardboard_box_01", 30 }, { "eski_kagit_koliler", 40 }, { "trashbag", 60 }, { "old_tyre", 90 },
        { "old_military_crate", 200 }, { "wooden_military_crate", 200 }, { "cement_bag", 900 }, { "plastic_bottle_gallon", 50 }, { "propane_tank", 150 }, { "korean_fire_extinguisher_01", 250 } };

    static GameObject Koy(string ad, Vector3 p, float yon, float olcu = 0, char eksen = 'y')
    {
        var g = HaritaHazir.Koy(ad, p, yon, olcu, eksen, A.esyalar);
        if (g == null) { Debug.LogError("HATA avlu eşyası yok " + ad); return null; }
        if (DINAMIK.TryGetValue(ad, out var yog)) Dinamik(g, yog);
        return g;
    }

    /// <summary>Eşyayı fiziksel yap: dışbükey çarpıştırıcı, hacme göre kütle; mermi ve oyuncu itebilir, devrilir.</summary>
    static void Dinamik(GameObject g, float yogunluk)
    {
        foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
        foreach (var mc in g.GetComponentsInChildren<MeshCollider>(true)) mc.convex = true;
        Bounds b = default; bool ilk = true;
        foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (ilk) { b = r.bounds; ilk = false; } else b.Encapsulate(r.bounds); }
        var rb = g.AddComponent<Rigidbody>();
        rb.mass = Mathf.Clamp(b.size.x * b.size.y * b.size.z * yogunluk, 1.5f, 400f);
        rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        rb.linearDamping = 0.1f; rb.angularDamping = 0.3f;
        g.transform.position += Vector3.up * 0.01f;   // zemine gömülü başlamasın
    }

    static void Konteyner(string ad, Vector3 taban, float yon, Material m)
    {
        // 6,06 × 2,59 × 2,44 m (20 ft); oluklu sac doku, kapı tarafı koyu
        var g = new GameObject(ad); g.transform.SetParent(A.kok); g.transform.SetPositionAndRotation(taban, Quaternion.Euler(0, yon, 0)); g.isStatic = true;
        var k = GameObject.CreatePrimitive(PrimitiveType.Cube); k.name = "Govde"; k.transform.SetParent(g.transform, false);
        k.transform.localPosition = new Vector3(0, 1.295f, 0); k.transform.localScale = new Vector3(2.44f, 2.59f, 6.06f);
        k.GetComponent<Renderer>().sharedMaterial = m; k.isStatic = true;
        // köşe direkleri (koyu metal)
        var dm = A.M["M_Metal"];
        foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1, 1 })
        {
            var d = GameObject.CreatePrimitive(PrimitiveType.Cube); d.name = "Direk"; d.transform.SetParent(g.transform, false);
            d.transform.localPosition = new Vector3(sx * 1.2f, 1.295f, sz * 3.0f); d.transform.localScale = new Vector3(0.12f, 2.62f, 0.12f);
            d.GetComponent<Renderer>().sharedMaterial = dm; Object.DestroyImmediate(d.GetComponent<Collider>()); d.isStatic = true;
        }
    }

    public static Bilgi Kur()
    {
        ShaderUtil.allowAsyncCompilation = false;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        A.M.Clear(); A.MalzemeleriHazirla(); HaritaHazir.kuruldu = false;
        A.kok = new GameObject("Mekan").transform; A.isiklar = new GameObject("Isiklar").transform; A.esyalar = new GameObject("Esyalar").transform;
        Malzemeler.DokuAyarla(); AssetDatabase.Refresh();
        Material asfalt = Mat("asphalt_02", 0.25f), beton = Mat("concrete_floor_worn_001", 0.35f), camur = Mat("brown_mud_leaves_01", 0.3f),
                 tugla = Mat("red_brick_03", 0.5f), sac = Renkli(Mat("corrugated_iron_02", 0.6f), "Sac_Acik", new Color(1.7f, 1.7f, 1.65f)), siva = Mat("painted_plaster_wall", 0.5f),
                 betonDuvar = Mat("concrete_wall_008", 0.4f);
        Material pas = A.M["M_Metal"], konK = Renkli(sac, "Konteyner_Kirmizi", new Color(1.5f, 0.5f, 0.32f)), konM = Renkli(sac, "Konteyner_Mavi", new Color(0.45f, 0.75f, 1.35f)),
                 konY = Renkli(sac, "Konteyner_Yesil", new Color(0.62f, 1.0f, 0.55f));

        // --- zemin ---
        A.Kutu("Avlu_Zemin", new Vector3(-36, -0.3f, -26), new Vector3(36, 0, 26), asfalt);
        A.Kutu("Beton_Bati", new Vector3(-35, 0, -10), new Vector3(-24, 0.02f, 10), beton);
        A.Kutu("Beton_Dogu", new Vector3(24, 0, -10), new Vector3(35, 0.02f, 10), beton);
        A.Kutu("Camur_Serit", new Vector3(-24, 0, -11.6f), new Vector3(24, 0.015f, -10.4f), camur);

        // --- çevre duvarı (tuğla, 4 m) ---
        A.Duvar("Cevre_K", 'x', 25.2f, -35.4f, 35.4f, 0, 4, tugla, 0.4f);
        A.Duvar("Cevre_G", 'x', -25.2f, -35.4f, 35.4f, 0, 4, tugla, 0.4f);
        A.Duvar("Cevre_B", 'z', -35.2f, -25.2f, 25.2f, 0, 4, tugla, 0.4f);
        A.Duvar("Cevre_D", 'z', 35.2f, -25.2f, 25.2f, 0, 4, tugla, 0.4f);

        // --- kuzey: sac depo (x -14..14, z 10..21, 6 m) ---
        const float DH = 6f;
        A.Kutu("Depo_Zemin", new Vector3(-14, 0, 10), new Vector3(14, 0.05f, 21), beton);
        A.Duvar("Depo_B", 'z', -14f, 10f, 21f, 0, DH, sac, 0.2f, new A.Bosluk(13f, 4f, 0, 4.2f));
        A.Duvar("Depo_D", 'z', 14f, 10f, 21f, 0, DH, sac, 0.2f, new A.Bosluk(13f, 4f, 0, 4.2f));
        A.Duvar("Depo_K", 'x', 21f, -14f, 14f, 0, DH, sac, 0.2f);
        A.Duvar("Depo_G", 'x', 10f, -14f, 14f, 0, DH, sac, 0.2f, new A.Bosluk(-7f, 3.2f, 0, 3.6f), new A.Bosluk(3.8f, 3.2f, 0, 3.6f), new A.Bosluk(-1.2f, 2.4f, 1.6f, 3.0f));
        A.Kutu("Depo_Cati", new Vector3(-14.3f, DH, 9.7f), new Vector3(14.3f, DH + 0.12f, 21.3f), sac);
        for (int i = 0; i < 4; i++) A.Kutu($"Depo_Kiris_{i}", new Vector3(-14, DH - 0.35f, 11.5f + i * 2.8f), new Vector3(14, DH - 0.1f, 11.7f + i * 2.8f), pas);
        Koy("rollershutter_door", new Vector3(-14.1f, 0, 15f), 90, 4.2f);
        Koy("rollershutter_door", new Vector3(14.1f, 0, 15f), -90, 4.2f);
        for (int i = 0; i < 5; i++) Koy("steel_frame_shelves_01", new Vector3(-10f + i * 5f, 0.05f, 20.2f), 180, 2.4f);
        Koy("industrial_storage_cart", new Vector3(-6f, 0.05f, 14f), 30, 1.0f);
        Koy("wooden_crate_01", new Vector3(-3f, 0.05f, 16.5f), 15, 1.1f); Koy("wooden_crate_02", new Vector3(-1.8f, 0.05f, 16.8f), -10, 0.9f); Koy("wooden_crate_01", new Vector3(-2.4f, 1.15f, 16.6f), 40, 0.8f);
        Koy("old_military_crate", new Vector3(5f, 0.05f, 13.2f), 80, 0.8f); Koy("wooden_military_crate", new Vector3(6.2f, 0.05f, 13.4f), 90, 0.7f);
        Koy("barrel_03", new Vector3(9f, 0.05f, 18f), 0, 0.95f); Koy("barrel_03", new Vector3(9.7f, 0.05f, 18.4f), 30, 0.95f); Koy("barrel_03", new Vector3(9.3f, 0.05f, 19.1f), 60, 0.95f);
        Koy("plastic_crate_03", new Vector3(1.5f, 0.05f, 12.4f), 0, 0.35f); Koy("cardboard_box_01", new Vector3(11f, 0.05f, 12f), 20, 0.5f);
        Koy("modular_industrial_pipes_01", new Vector3(0f, 4.2f, 20.6f), 0, 1.4f);
        foreach (float x in new[] { -8f, 0f, 8f })
        {
            Koy("hanging_industrial_lamp", new Vector3(x, DH - 1.6f, 15.5f), 0, 1.2f);
            var l = A.Isik("Depo_Lamba", LightType.Spot, new Vector3(x, DH - 1.7f, 15.5f), new Vector3(90, 0, 0), 4500, 4200, 14); l.spotAngle = 110; l.innerSpotAngle = 60;
        }

        // --- orta: açık avlu, konteynerler ve siperler ---
        // gerçek konteyner modelleri (Sketchfab CC BY): paslı ve boyalı 20 ft
        Koy("konteyner_pasli", new Vector3(-12f, 0, 3f), 0, 6.06f, 'x'); Koy("konteyner", new Vector3(-12f, 2.6f, 3f), 0, 6.06f, 'x');
        Koy("konteyner", new Vector3(-4.5f, 0, -3.5f), 90, 6.06f, 'x');
        Koy("konteyner_pasli", new Vector3(5f, 0, 3.5f), 90, 6.06f, 'x');
        Koy("konteyner", new Vector3(12f, 0, -2.5f), 0, 6.06f, 'x'); Koy("konteyner_pasli", new Vector3(12f, 2.6f, -2.5f), 0, 6.06f, 'x');
        Koy("konteyner_pasli", new Vector3(-19f, 0, -6f), 90, 6.06f, 'x'); Koy("konteyner", new Vector3(19f, 0, 6f), 90, 6.06f, 'x');
        Koy("covered_car", new Vector3(0f, 0, 6.5f), 75, 4.3f, 'x');
        foreach (var (bp, y) in new[] { (new Vector3(-8f, 0, -8f), 0f), (new Vector3(-6f, 0, -8f), 0f), (new Vector3(8f, 0, 8f), 0f), (new Vector3(6f, 0, 8f), 0f), (new Vector3(-1f, 0, -1f), 90f), (new Vector3(1.5f, 0, 0.5f), 90f), (new Vector3(-22f, 0, 4f), 90f), (new Vector3(22f, 0, -4f), 90f) })
            Koy(Random.value > 0.5f ? "concrete_road_barrier" : "concrete_road_barrier_02", bp, y, 2.0f, 'x');
        Koy("portable_generator", new Vector3(-8.5f, 0, 6f), 20, 0.9f, 'x'); Koy("propane_tank", new Vector3(8.6f, 0, -6f), 0, 1.4f);
        Koy("old_military_compressor", new Vector3(16f, 0, 1.5f), -30, 1.6f, 'x');
        for (int i = 0; i < 5; i++) Koy("old_tyre", new Vector3(-15f + (i % 2) * 0.4f, 0.26f * (i / 2), -1.5f + (i % 3) * 0.1f), i * 40, 0.75f, 'x');
        Koy("barrel_03", new Vector3(-8f, 0, 5.2f), 0, 0.95f); Koy("barrel_03", new Vector3(9f, 0, -5.4f), 30, 0.95f);
        Koy("wooden_crate_02", new Vector3(2.5f, 0, -6f), 10, 1.0f); Koy("wooden_crate_01", new Vector3(3.6f, 0, -6.3f), -5, 1.0f);
        Koy("water_manhole_cover", new Vector3(-3f, 0.01f, 1f), 0, 0.8f, 'x'); Koy("water_manhole_cover", new Vector3(10f, 0.01f, 3f), 0, 0.8f, 'x');
        Koy("fire_hydrant", new Vector3(-16f, 0, 9f), 0, 0.85f);

        // --- güney: ofis bloğu (x -10..10, z -25..-15, 7 m, iki kat) + tel çit ---
        // güney: paslı garaj/atölye sırası (gerçek model), arkası çevre duvarına yaslı
        Koy("garaj_blok", new Vector3(0f, 0, -20f), 0, 20f, 'x');
        Koy("utility_box_01", new Vector3(-9.6f, 0, -14.6f), 180, 1.4f); Koy("security_light", new Vector3(0, 6.2f, -14.8f), 180, 0.5f, 'x');
        Koy("trashbag", new Vector3(-4f, 0, -14.4f), 0, 0.6f); Koy("trashbag", new Vector3(-3.5f, 0, -14.2f), 50, 0.55f);
        for (int i = 0; i < 6; i++) { float x = -12f + i * 4.4f; if (i == 2 || i == 4) continue; Koy("modular_chainlink_fence", new Vector3(x + 1.6f, 0, -10.8f), 0, 3.2f, 'x'); }
        Koy("cement_bag", new Vector3(-13f, 0, -13f), 0, 0.6f, 'x'); Koy("wooden_crate_01", new Vector3(13f, 0, -13.5f), 25, 1.1f);
        Koy("plastic_crate_01", new Vector3(-1f, 0, -13.5f), 0, 0.4f); Koy("barrel_03", new Vector3(5.5f, 0, -13.2f), 0, 0.95f);

        // --- gerçekçi ayrıntı: çöp konteynerleri, direkler, paletler, moloz, raflar (Sketchfab taramaları) ---
        Koy("cop_konteyneri", new Vector3(-24f, 0, 12f), 90, 2.0f, 'x'); Koy("cop_konteyneri", new Vector3(23.5f, 0, -12.5f), -90, 2.0f, 'x'); Koy("cop_konteyneri", new Vector3(-11f, 0, -13.6f), 0, 2.0f, 'x');
        foreach (var x in new[] { -26f, -8f, 10f, 27f }) Koy("elektrik_diregi", new Vector3(x, 0, 24.3f), 0, 9f);
        Koy("palet_varil", new Vector3(-20f, 0, 15f), 30, 3.2f, 'x'); Koy("palet_varil", new Vector3(21f, 0, -15f), 200, 3.2f, 'x');
        for (int i = 0; i < 6; i++) Koy("old_tyre", new Vector3(16.5f + (i % 3) * 0.7f, 0.25f * (i / 3), 10.5f), i * 35, 0.75f, 'x');
        Koy("insaat_molozu", new Vector3(8f, 0, -9f), 40, 3.0f, 'x'); Koy("insaat_molozu", new Vector3(-27f, 0, -20f), 0, 3.5f, 'x');
        Koy("eski_kagit_koliler", new Vector3(-6f, 0, 9f), 0, 1.4f, 'x'); Koy("eski_kagit_koliler", new Vector3(3f, 0.05f, 18.5f), 90, 1.4f, 'x');
        Koy("insaat_paleti_tarama", new Vector3(-9.5f, 0, -6f), 15, 1.2f, 'x'); Koy("insaat_paleti_tarama", new Vector3(14f, 0, 2.5f), -20, 1.2f, 'x');
        Koy("beton_moloz", new Vector3(24f, 0, 16f), 0, 2.5f, 'x'); Koy("cop_poselleri", new Vector3(-10f, 0, -12.5f), 0, 1.4f, 'x'); Koy("cop_yigini_tarama", new Vector3(22f, 0, -20f), 0, 3f, 'x');
        Koy("depo_raf", new Vector3(-8f, 0.05f, 17.2f), 0, 5f, 'x'); Koy("depo_raf", new Vector3(3f, 0.05f, 17.2f), 0, 5f, 'x');
        Koy("palet", new Vector3(0.5f, 0.05f, 13.5f), 10, 1.2f, 'x'); Koy("palet", new Vector3(0.6f, 0.2f, 13.6f), 20, 1.2f, 'x');
        // duvar dışı: arka planda binalar (avlu bir şehrin içinde dursun)
        Koy("sovyet_apartman", new Vector3(-8f, 0, 52f), 180, 40f, 'x'); Koy("sovyet_apartman", new Vector3(62f, 0, 4f), -90, 40f, 'x');
        Koy("endustri_bina", new Vector3(-50f, 0, 0f), 90, 22f, 'x'); Koy("depo_bina", new Vector3(10f, 0, -42f), 0, 30f, 'x');
        // --- doğma bölgeleri (batı / doğu): siper ve projektör ---
        foreach (int sx in new[] { -1, 1 })
        {
            float x = sx * 29f;
            Koy("concrete_road_barrier_02", new Vector3(sx * 25.5f, 0, -3f), 90, 2.0f, 'x'); Koy("concrete_road_barrier_02", new Vector3(sx * 25.5f, 0, 3f), 90, 2.0f, 'x');
            Koy("flood_lights", new Vector3(sx * 34f, 0, sx * 8f), sx > 0 ? -90 : 90, 3.5f);
            Koy("old_military_crate", new Vector3(x, 0, 9f), 0, 0.8f); Koy("street_lamp_01", new Vector3(x, 0, -9f), 0, 6f);
            Koy("large_iron_gate", new Vector3(sx * 35f, 0, -17f), 90, 4f);
        }

        // --- güneş + gökyüzü ---
        var gunes = new GameObject("Gunes").AddComponent<Light>(); gunes.gameObject.AddComponent<HDAdditionalLightData>(); gunes.transform.SetParent(A.isiklar);
        gunes.type = LightType.Directional; gunes.lightUnit = LightUnit.Lux; gunes.intensity = 90000f; gunes.useColorTemperature = true; gunes.colorTemperature = 5600; gunes.color = Color.white;
        gunes.shadows = LightShadows.Soft; gunes.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
        var ghd = gunes.GetComponent<HDAdditionalLightData>(); ghd.shadowResolution.useOverride = true; ghd.shadowResolution.@override = 2048; ghd.angularDiameter = 0.53f;

        // hacim profili: atölye profilinin kopyası, dış mekân değerleriyle
        if (!File.Exists(PROFIL)) AssetDatabase.CopyAsset(KOK + "/Settings/BodycamProfil.asset", PROFIL);
        var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PROFIL);
        string hy = KOK + "/Hazir/HDRI/factory_yard_2k.exr";
        var ti = (TextureImporter)AssetImporter.GetAtPath(hy);
        if (ti.textureShape != TextureImporterShape.TextureCube) { ti.textureShape = TextureImporterShape.TextureCube; ti.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap; ti.SaveAndReimport(); }
        var kup = AssetDatabase.LoadAssetAtPath<Cubemap>(hy);
        var sky = IsikGercekci.Bilesen<HDRISky>(p);
        sky.hdriSky.Override(kup); sky.exposure.Override(13.5f); sky.multiplier.Override(1f); sky.rotation.Override(120f);
        var ve = IsikGercekci.Bilesen<VisualEnvironment>(p);
        ve.skyType.Override((int)SkyType.HDRI); ve.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
        if (p.TryGet<GradientSky>(out var gs)) gs.active = false;
        EditorUtility.SetDirty(p); AssetDatabase.SaveAssets();
        IsikGercekci.DisMekan = true;
        var oyuncu = A.OyuncuKur(new Vector3(-29f, 0, 0), 90, PROFIL);
        oyuncu.AddComponent<OyuncuItici>();
        var engel = oyuncu.AddComponent<UnityEngine.AI.NavMeshObstacle>(); engel.shape = UnityEngine.AI.NavMeshObstacleShape.Capsule; engel.radius = 0.35f; engel.height = 1.8f; engel.center = new Vector3(0, 0.9f, 0); engel.carving = false;   // botlar oyuncunun içinden geçmesin
        var fener = GameObject.Find("Fener"); if (fener) fener.GetComponent<Light>().enabled = false;   // gündüz: fener kapalı (F ile açılır)

        Directory.CreateDirectory(KOK + "/Scenes");
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), SAHNE);

        var b = new Bilgi
        {
            sinir = new Bounds(new Vector3(0, 0, 0), new Vector3(74, 20, 54)),
            dog0 = new[] { new Vector3(-30f, 0, -3f), new Vector3(-30f, 0, 3f), new Vector3(-31.5f, 0, -1f), new Vector3(-31.5f, 0, 1.5f), new Vector3(-29f, 0, 0f) },
            dog1 = new[] { new Vector3(30f, 0, -3f), new Vector3(30f, 0, 3f), new Vector3(31.5f, 0, -1f), new Vector3(31.5f, 0, 1.5f), new Vector3(29f, 0, 0f) },
            yon0 = 90, yon1 = -90,
        };
        Vector3[] K(params float[] xz) { var l = new Vector3[xz.Length / 2]; for (int i = 0; i < l.Length; i++) l[i] = new Vector3(xz[i * 2], 0, xz[i * 2 + 1]); return l; }
        Vector3[] Ayna(Vector3[] r) { var l = new Vector3[r.Length]; for (int i = 0; i < r.Length; i++) l[i] = new Vector3(-r[i].x, 0, r[i].z); return l; }
        var kuzey = K(-22, 12, -16, 15, -6, 15.5f, 6, 14.5f, 16, 15, 24, 9, 29, 2);
        var orta = K(-21, 0, -9, -0.5f, 0, -2, 9, 0.5f, 21, 0, 29, 0);
        var guney = K(-22, -8, -14, -13, -2, -13, 8, -13, 16, -12.5f, 24, -8, 29, -2);
        b.rota0 = new[] { kuzey, orta, guney, orta, kuzey };
        b.rota1 = new[] { Ayna(kuzey), Ayna(orta), Ayna(guney), Ayna(orta), Ayna(guney) };
        Debug.Log("TAMAM avlu kuruldu");
        return b;
    }

    /// <summary>Görsel test: oyuncunun gözünden birkaç bakış.</summary>
    public static void Goruntule()
    {
        Kur();
        var oyuncu = GameObject.Find("Oyuncu"); var kam = oyuncu.GetComponentInChildren<Camera>();
        var eski = kam.transform.Find("GorusModeli"); if (eski) eski.gameObject.SetActive(false);   // eski yer tutucu görüş modeli (oyunda HazirSilahKur gizler)
        SupheliKur.GoruntuAyari();
        var p = Object.FindFirstObjectByType<Volume>().sharedProfile; p.TryGet<Exposure>(out var poz); poz.mode.Override(ExposureMode.Automatic); poz.adaptationMode.Override(AdaptationMode.Fixed);
        HaritaHazir.Cek(oyuncu, kam, new Vector3(-29f, 0, 0), 90, 4, "avlu_1");
        HaritaHazir.Cek(oyuncu, kam, new Vector3(-12f, 0, 15f), 90, 4, "avlu_2");
        HaritaHazir.Cek(oyuncu, kam, new Vector3(-8f, 0, -1f), 70, 4, "avlu_3");
        HaritaHazir.Cek(oyuncu, kam, new Vector3(-16f, 0, -13f), 90, 4, "avlu_4");
        Debug.Log("TAMAM avlu görüntü");
    }
}
