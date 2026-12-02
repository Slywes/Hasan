using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Bodycam sekansı · Atölye: eski bir İstanbul binasının 2. katında kaçak tekstil atölyesi, gece.
// Plan (metre, x sağ, z ileri, y yukarı; 2. kat zemini y = 0):
//   Merdiven  x[-1.2,0]   z[-5,0]    giriş sahanlığı y=-3.2'de, tek kol merdiven
//   Koridor   x[-1.2,1.0] z[0,14]
//   Ofis      x[-5.2,-1.2] z[1.5,6.5]      kapı koridorun solunda z=4
//   Tuvalet   x[-3.2,-1.2] z[7,9.5]        kapı z=8.2
//   Atölye    x[1.0,13.0] z[4,16]  (12x12, tavan 3.2, kolonlar 4 m)   kapı koridorun sağında z=10
//   Depo      x[7.0,13.0] z[16,20]         kapı atölyenin kuzeyinde x=10.5
public static class AtolyeKurucu
{
    const string KOK = "Assets/Bodycam";
    public static Transform kok, isiklar, esyalar;
    public static Dictionary<string, Material> M = new Dictionary<string, Material>();

    // ---------------- yardımcılar ----------------
    public static GameObject Kutu(string ad, Vector3 min, Vector3 max, Material m, Transform eb = null)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = ad;
        g.transform.SetParent(eb ?? kok); g.transform.position = (min + max) / 2; g.transform.localScale = max - min;
        g.GetComponent<Renderer>().sharedMaterial = m; g.isStatic = true; return g;
    }

    public struct Bosluk { public float bas, gen, alt, ust; public Bosluk(float b, float g, float a, float u) { bas = b; gen = g; alt = a; ust = u; } }

    /// <summary>Eksene hizalı duvar: x sabit (ekseni "z") ya da z sabit (ekseni "x"); boşluklar (kapı/pencere) duvar boyunca.</summary>
    public static void Duvar(string ad, char eksen, float sabit, float bas, float son, float y0, float y1, Material m, float kal = 0.2f, params Bosluk[] boslar)
    {
        var parcalar = new List<(float a, float b, float y0, float y1)>();
        var sirali = new List<Bosluk>(boslar); sirali.Sort((p, q) => p.bas.CompareTo(q.bas));
        float imlec = bas;
        foreach (var b in sirali)
        {
            if (b.bas > imlec) parcalar.Add((imlec, b.bas, y0, y1));
            if (b.alt > y0) parcalar.Add((b.bas, b.bas + b.gen, y0, b.alt));
            if (b.ust < y1) parcalar.Add((b.bas, b.bas + b.gen, b.ust, y1));
            imlec = b.bas + b.gen;
        }
        if (imlec < son) parcalar.Add((imlec, son, y0, y1));
        int i = 0;
        foreach (var p in parcalar)
        {
            Vector3 mn, mx;
            if (eksen == 'z') { mn = new Vector3(sabit - kal / 2, p.y0, p.a); mx = new Vector3(sabit + kal / 2, p.y1, p.b); }
            else { mn = new Vector3(p.a, p.y0, sabit - kal / 2); mx = new Vector3(p.b, p.y1, sabit + kal / 2); }
            Kutu($"{ad}_{i++}", mn, mx, m);
        }
    }

    public static Light Isik(string ad, LightType tip, Vector3 konum, Vector3 euler, float lumen, float kelvin, float menzil, bool golge = true)
    {
        var g = new GameObject(ad); g.transform.SetParent(isiklar); g.transform.position = konum; g.transform.eulerAngles = euler;
        var l = g.AddComponent<Light>(); l.type = tip; g.AddComponent<HDAdditionalLightData>();
        l.lightUnit = LightUnit.Lumen; l.intensity = lumen; l.useColorTemperature = true; l.colorTemperature = kelvin; l.color = Color.white;
        l.range = menzil; l.shadows = golge ? LightShadows.Soft : LightShadows.None;
        return l;
    }

    static GameObject Esya(string model, Vector3 konum, float yon = 0, Vector3? olcek = null)
    {
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{KOK}/Modeller/{model}.fbx");
        if (fbx == null) { Debug.LogError("HATA model yok " + model); return null; }
        var g = (GameObject)PrefabUtility.InstantiatePrefab(fbx); g.transform.SetParent(esyalar);
        g.transform.position = konum; g.transform.rotation = Quaternion.Euler(0, yon, 0);
        if (olcek.HasValue) g.transform.localScale = olcek.Value;
        foreach (var r in g.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string ad = mats[i] != null ? mats[i].name.Split(' ')[0] : "";
                if (M.TryGetValue(ad, out var yeni)) mats[i] = yeni;
            }
            r.sharedMaterials = mats;
            if (r.GetComponent<Collider>() == null) r.gameObject.AddComponent<MeshCollider>();
        }
        g.isStatic = true;
        return g;
    }

    public static void MalzemeleriHazirla()
    {
        Malzemeler.DokuAyarla(); AssetDatabase.Refresh();
        M["beton"] = Malzemeler.Al("concrete_floor_worn_001", 0.42f);
        M["duvar"] = Malzemeler.Al("concrete_wall_006", 0.40f);
        M["sivaBej"] = Malzemeler.Al("beige_wall_002", 0.45f);
        M["hasar"] = Malzemeler.Al("damaged_plaster", 0.35f);
        M["tavan"] = Malzemeler.Al("ceiling_interior", 0.5f);
        M["karo"] = Malzemeler.Al("dirty_tiles", 0.8f);
        M["sac"] = Malzemeler.Al("corrugated_iron_02", 0.7f);
        M["M_Ahsap"] = Malzemeler.Esya("M_Ahsap", "old_planks_02", 1.4f, Color.white);
        M["M_AhsapKoyu"] = Malzemeler.Esya("M_AhsapKoyu", "dark_wooden_planks", 1.2f, Color.white);
        M["M_Metal"] = Malzemeler.Esya("M_Metal", "metal_plate", 0.8f, Color.white);
        M["M_MetalBoyali"] = Malzemeler.Esya("M_MetalBoyali", "green_metal_rust", 1.0f, Color.white, 0f);
        M["M_Makine"] = Malzemeler.Esya("M_Makine", "metal_plate", 0.6f, new Color(0.86f, 0.82f, 0.70f), 0f, 0.15f);
        M["M_KumasKot"] = Malzemeler.Esya("M_KumasKot", "denim_fabric", 0.35f, Color.white, 0f);
        M["M_KumasDesen"] = Malzemeler.Esya("M_KumasDesen", "fabric_pattern_05", 0.3f, new Color(0.55f, 0.18f, 0.15f), 0f);
        M["M_KumasGri"] = Malzemeler.Esya("M_KumasGri", "denim_fabric", 0.35f, new Color(0.7f, 0.68f, 0.62f), 0f);
        M["M_Kapi"] = Malzemeler.Esya("M_Kapi", "distressed_painted_planks", 1.6f, Color.white, 0f);
        M["M_Karton"] = Malzemeler.Esya("M_Karton", null, 1f, new Color(0.52f, 0.40f, 0.27f), 0f, 0.15f);
        M["M_Plastik"] = Malzemeler.Esya("M_Plastik", null, 1f, new Color(0.04f, 0.04f, 0.045f), 0f, 0.35f);
        M["M_Floresan"] = Malzemeler.Isiyan("M_Floresan", new Color(0.92f, 1f, 0.96f), 2600f);
        M["M_FloresanKapali"] = Malzemeler.Esya("M_FloresanKapali", null, 1f, new Color(0.75f, 0.77f, 0.75f), 0f, 0.2f);
        M["M_Cam"] = Malzemeler.Cam();
        M["sokak"] = Malzemeler.Isiyan("M_SokakIsigi", new Color(1f, 0.55f, 0.2f), 60f);
        AssetDatabase.SaveAssets();
    }

    static void FloresanKur(Vector3 konum, float yon, bool yanik, bool titrek, float tavanY)
    {
        var f = Esya("Floresan", new Vector3(konum.x, tavanY - 0.55f, konum.z), yon);
        if (f == null) return;
        Renderer tup = null;
        foreach (var r in f.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) if (mats[i] == M["M_Floresan"]) { if (!yanik) mats[i] = M["M_FloresanKapali"]; tup = r; }
            r.sharedMaterials = mats;
        }
        if (!yanik && !titrek) return;
        var l = Isik("Floresan_Isik", LightType.Rectangle, new Vector3(konum.x, tavanY - 0.60f, konum.z), new Vector3(90, yon, 0), 3200, 4800, 9, false);
        l.areaSize = new Vector2(1.18f, 0.1f);
        if (titrek)
        {
            var t = f.AddComponent<FloresanTitreme>(); t.isik = l; t.tup = tup; t.acik = M["M_Floresan"]; t.kapali = M["M_FloresanKapali"];
        }
    }

    // ---------------- sahne ----------------
    [MenuItem("Bodycam/Atölyeyi Kur")]
    public static void Kur()
    {
        ShaderUtil.allowAsyncCompilation = false;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        M.Clear(); MalzemeleriHazirla();
        kok = new GameObject("Mekan").transform; isiklar = new GameObject("Isiklar").transform; esyalar = new GameObject("Esyalar").transform;
        const float H = 2.9f, HA = 3.2f;

        // --- merdiven boşluğu ---
        Kutu("Merdiven_Sahanlik", new Vector3(-1.2f, -3.3f, -6.5f), new Vector3(0f, -3.2f, -4.6f), M["beton"]);
        int basamak = 16; float yuk = 3.2f / basamak, dus = 0.27f;
        for (int i = 0; i < basamak; i++)
        {
            float z0 = -4.6f + i * dus, y = -3.2f + (i + 1) * yuk;
            Kutu($"Basamak_{i}", new Vector3(-1.2f, y - yuk - 0.12f, z0), new Vector3(0f, y, z0 + dus + 0.02f), M["beton"]);
        }
        Kutu("Merdiven_Ust", new Vector3(-1.2f, -0.1f, -0.3f), new Vector3(0f, 0f, 0f), M["beton"]);
        Duvar("Merdiven_D_Sol", 'z', -1.3f, -6.6f, 0f, -3.2f, H, M["duvar"]);
        Duvar("Merdiven_D_Sag", 'z', 0.1f, -6.6f, 0f, -3.2f, H, M["hasar"]);
        Duvar("Merdiven_D_Arka", 'x', -6.6f, -1.3f, 0.1f, -3.2f, H, M["duvar"], 0.2f, new Bosluk(-1.05f, 0.9f, -3.2f, -1.15f));
        Kutu("Merdiven_Tavan", new Vector3(-1.3f, H, -6.6f), new Vector3(0.1f, H + 0.1f, 0f), M["tavan"]);
        Esya("Kapi", new Vector3(-0.6f, -3.2f, -6.6f), 180);                                  // giriş kapısı (arkada, kapalı)
        Esya("KapiKanadi", new Vector3(-1.0f, -3.2f, -6.62f), 0);
        for (int i = 0; i < 9; i++)                                                           // korkuluk
        {
            float z = -4.5f + i * 0.5f, y = -3.2f + (z + 4.6f) / dus * yuk;
            var dikme = GameObject.CreatePrimitive(PrimitiveType.Cylinder); dikme.transform.SetParent(kok);
            dikme.transform.position = new Vector3(-0.08f, y + 0.45f, z); dikme.transform.localScale = new Vector3(0.025f, 0.45f, 0.025f);
            dikme.GetComponent<Renderer>().sharedMaterial = M["M_MetalBoyali"];
        }
        var kupeste = GameObject.CreatePrimitive(PrimitiveType.Cube); kupeste.transform.SetParent(kok);
        kupeste.transform.position = new Vector3(-0.08f, -3.2f + 1.6f + 0.92f, -2.45f); kupeste.transform.localScale = new Vector3(0.05f, 0.04f, 4.6f);
        kupeste.transform.rotation = Quaternion.Euler(-Mathf.Atan2(3.2f, 4.32f) * Mathf.Rad2Deg, 0, 0);
        kupeste.GetComponent<Renderer>().sharedMaterial = M["M_AhsapKoyu"];
        Isik("Merdiven_Ampul", LightType.Point, new Vector3(-0.6f, -0.6f, -5.8f), Vector3.zero, 420, 2600, 8);
        Esya("ElektrikPanosu", new Vector3(-1.18f, -2.0f, -5.4f), 90);

        // --- koridor ---
        Kutu("Koridor_Zemin", new Vector3(-1.2f, -0.1f, 0f), new Vector3(1.0f, 0f, 14f), M["karo"]);
        Kutu("Koridor_Tavan", new Vector3(-1.3f, H, 0f), new Vector3(1.1f, H + 0.1f, 14f), M["tavan"]);
        Duvar("Koridor_D_Sol", 'z', -1.3f, 0f, 14f, 0f, H, M["duvar"], 0.2f, new Bosluk(3.6f, 0.82f, 0f, 2.05f), new Bosluk(7.8f, 0.82f, 0f, 2.05f));
        Duvar("Koridor_D_Sag", 'z', 1.1f, -0.3f, 14f, 0f, H, M["hasar"], 0.2f, new Bosluk(9.6f, 0.82f, 0f, 2.05f));
        Duvar("Koridor_D_Son", 'x', 14.1f, -1.3f, 1.2f, 0f, H, M["duvar"]);
        Esya("Kapi", new Vector3(-1.3f, 0f, 4.01f), 90); Esya("KapiKanadi", new Vector3(-1.3f, 0f, 3.61f), -20);     // ofis kapısı aralık
        Esya("Kapi", new Vector3(-1.3f, 0f, 8.21f), 90); Esya("KapiKanadi", new Vector3(-1.3f, 0f, 7.81f), 90);      // tuvalet kapısı kapalı
        Esya("Kapi", new Vector3(1.1f, 0f, 10.01f), 90); Esya("KapiKanadi", new Vector3(1.1f, 0f, 10.42f), 150);     // atölye kapısı açık
        FloresanKur(new Vector3(-0.1f, 0, 2.5f), 0, true, false, H);
        FloresanKur(new Vector3(-0.1f, 0, 8.0f), 0, false, true, H);
        FloresanKur(new Vector3(-0.1f, 0, 12.5f), 0, false, false, H);
        Esya("Koli", new Vector3(0.6f, 0f, 5.5f), 12); Esya("Koli", new Vector3(0.65f, 0.30f, 5.45f), -8);
        Esya("Raf", new Vector3(-0.95f, 0f, 11.4f), 90);
        for (int i = 0; i < 4; i++) Esya(i % 2 == 0 ? "KumasTopu" : "KumasTopuDesen", new Vector3(-0.85f, 0.25f + i * 0.42f, 11.4f), 90, new Vector3(0.6f, 1, 1));

        // --- ofis ---
        Kutu("Ofis_Zemin", new Vector3(-5.2f, -0.1f, 1.5f), new Vector3(-1.2f, 0f, 6.5f), M["beton"]);
        Kutu("Ofis_Tavan", new Vector3(-5.3f, H, 1.4f), new Vector3(-1.2f, H + 0.1f, 6.6f), M["tavan"]);
        Duvar("Ofis_D_G", 'x', 1.4f, -5.3f, -1.2f, 0f, H, M["sivaBej"]);
        Duvar("Ofis_D_K", 'x', 6.6f, -5.3f, -1.2f, 0f, H, M["sivaBej"]);
        Duvar("Ofis_D_B", 'z', -5.3f, 1.4f, 6.6f, 0f, H, M["sivaBej"], 0.2f, new Bosluk(3.4f, 1.2f, 0.95f, 2.35f));
        Esya("Pencere", new Vector3(-5.3f, 0.95f, 4.0f), 90);
        Esya("DikisMasasi", new Vector3(-3.6f, 0f, 5.6f), 0);                                  // bozuk makine, ofiste tamir bekliyor
        Esya("Tabure", new Vector3(-3.6f, 0f, 4.9f), 20);
        Esya("Koli", new Vector3(-4.7f, 0f, 2.1f), 30); Esya("Koli", new Vector3(-4.2f, 0f, 2.0f), -15); Esya("Koli", new Vector3(-4.5f, 0.3f, 2.05f), 5);
        Isik("Ofis_MasaLambasi", LightType.Spot, new Vector3(-3.2f, 1.25f, 5.75f), new Vector3(80, 0, 0), 450, 2900, 6).spotAngle = 95f;

        // --- tuvalet ---
        Kutu("WC_Zemin", new Vector3(-3.2f, -0.1f, 7f), new Vector3(-1.2f, 0f, 9.5f), M["karo"]);
        Kutu("WC_Tavan", new Vector3(-3.3f, H, 6.6f), new Vector3(-1.2f, H + 0.1f, 9.6f), M["tavan"]);
        Duvar("WC_D_K", 'x', 9.6f, -3.3f, -1.2f, 0f, H, M["karo"]);
        Duvar("WC_D_B", 'z', -3.3f, 6.6f, 9.6f, 0f, H, M["karo"]);

        // --- atölye ---
        Kutu("Atolye_Zemin", new Vector3(1.0f, -0.1f, 4f), new Vector3(13f, 0f, 16f), M["beton"]);
        Kutu("Atolye_Tavan", new Vector3(1.0f, HA, 4f), new Vector3(13.1f, HA + 0.1f, 16.1f), M["tavan"]);
        Duvar("Atolye_D_G", 'x', 3.9f, 1.0f, 13.1f, 0f, HA, M["duvar"]);
        Duvar("Atolye_D_K", 'x', 16.1f, 1.0f, 13.1f, 0f, HA, M["duvar"], 0.2f, new Bosluk(10.1f, 0.82f, 0f, 2.05f));
        Duvar("Atolye_D_D", 'z', 13.1f, 3.9f, 16.1f, 0f, HA, M["hasar"], 0.2f,
              new Bosluk(5.4f, 1.2f, 1.0f, 2.4f), new Bosluk(9.4f, 1.2f, 1.0f, 2.4f), new Bosluk(13.4f, 1.2f, 1.0f, 2.4f));
        Kutu("Atolye_D_B_ust", new Vector3(1.0f, H, 3.9f), new Vector3(1.2f, HA, 16.1f), M["duvar"]);   // koridor tavanı ile atölye tavanı arası
        foreach (float z in new[] { 6.0f, 10.0f, 14.0f }) Esya("Pencere", new Vector3(13.1f, 1.0f, z), -90);
        for (int ix = 0; ix < 2; ix++) for (int iz = 0; iz < 2; iz++)                       // kolonlar
            Kutu($"Kolon_{ix}{iz}", new Vector3(5f + ix * 4f - 0.2f, 0f, 8f + iz * 4f - 0.2f), new Vector3(5f + ix * 4f + 0.2f, HA, 8f + iz * 4f + 0.2f), M["duvar"]);
        // dikiş makinesi sıraları (pencereye bakan iki sıra x 5)
        for (int sira = 0; sira < 2; sira++)
            for (int k = 0; k < 5; k++)
            {
                float x = 3.2f + sira * 4.6f, z = 5.6f + k * 2.0f;
                if (sira == 1 && k == 2) continue;                                            // boş yer (kolon yanı)
                Esya("DikisMasasi", new Vector3(x, 0f, z), -90 + Random.Range(-4f, 4f));
                Esya("Tabure", new Vector3(x - 0.75f, 0f, z + Random.Range(-0.2f, 0.2f)), Random.Range(0, 90));
            }
        // kumaş yığını ve koliler
        for (int i = 0; i < 6; i++) Esya(i % 3 == 0 ? "KumasTopuDesen" : "KumasTopu", new Vector3(11.8f, 0.12f + (i / 3) * 0.24f, 13.2f + (i % 3) * 0.26f), 0);
        for (int i = 0; i < 5; i++) Esya("Koli", new Vector3(11.6f + (i % 2) * 0.55f, (i / 2) * 0.3f, 6.2f), Random.Range(-10f, 10f));
        Esya("Raf", new Vector3(1.7f, 0f, 15.6f), 180); Esya("Raf", new Vector3(2.8f, 0f, 15.6f), 180);
        // floresanlar: 2 sıra x 3; çoğu kapalı (baskın: elektrik kesildi), biri titriyor, biri yanık
        float[] fx = { 3.2f, 7.8f }; float[] fz = { 6.6f, 10.0f, 13.4f };
        int n = 0;
        foreach (var x in fx) foreach (var z in fz) { FloresanKur(new Vector3(x, 0, z), 90, n == 5, n == 1, HA); n++; }
        // sokak lambası: pencerelerden turuncu sodyum ışığı + parmaklık gölgesi
        Kutu("Sokak_Parlama", new Vector3(22f, -6f, 0f), new Vector3(22.2f, 8f, 22f), M["sokak"]);
        foreach (float z in new[] { 6.0f, 10.0f, 14.0f })
        {
            var s = Isik("Sokak_Lambasi", LightType.Spot, new Vector3(17.5f, 4.8f, z + 0.8f), new Vector3(28, -95, 0), 9000, 2100, 22);
            s.spotAngle = 40f; s.innerSpotAngle = 20f;
        }

        // --- depo ---
        Kutu("Depo_Zemin", new Vector3(7f, -0.1f, 16f), new Vector3(13f, 0f, 20f), M["beton"]);
        Kutu("Depo_Tavan", new Vector3(6.9f, HA, 16f), new Vector3(13.1f, HA + 0.1f, 20.1f), M["tavan"]);
        Duvar("Depo_D_B", 'z', 6.9f, 16f, 20.1f, 0f, HA, M["duvar"]);
        Duvar("Depo_D_D", 'z', 13.1f, 16f, 20.1f, 0f, HA, M["duvar"]);
        Duvar("Depo_D_K", 'x', 20.1f, 6.9f, 13.1f, 0f, HA, M["sac"]);
        Esya("Kapi", new Vector3(10.51f, 0f, 16.1f), 0); Esya("KapiKanadi", new Vector3(10.11f, 0f, 16.1f), -100);
        for (int i = 0; i < 4; i++) Esya("Raf", new Vector3(7.6f, 0f, 16.8f + i * 1.05f), 90);
        for (int i = 0; i < 7; i++) Esya("Koli", new Vector3(12.2f - (i % 3) * 0.55f, (i / 3) * 0.3f, 19.3f), Random.Range(-15f, 15f));
        Isik("Depo_Ampul", LightType.Point, new Vector3(10f, 2.6f, 18f), Vector3.zero, 650, 2700, 8);

        // --- oyuncu + hacim ---
        OyuncuKur(new Vector3(-0.6f, -3.2f, -6.0f), 0f, $"{KOK}/Settings/BodycamProfil.asset");

        Directory.CreateDirectory($"{KOK}/Scenes");
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), $"{KOK}/Scenes/Atolye.unity");
        Debug.Log("TAMAM atölye kuruldu");
    }

    /// <summary>Oyuncu (göğüs kamerası, fener, kontrol, görüş modeli) ve küresel hacim.</summary>
    public static GameObject OyuncuKur(Vector3 konum, float yon, string profilYolu)
    {
        if (isiklar == null) isiklar = new GameObject("Isiklar").transform;
        var oyuncu = new GameObject("Oyuncu"); oyuncu.transform.SetPositionAndRotation(konum, Quaternion.Euler(0, yon, 0));
        var cc = oyuncu.AddComponent<CharacterController>(); cc.height = 1.8f; cc.center = new Vector3(0, 0.9f, 0); cc.radius = 0.3f; cc.stepOffset = 0.35f;
        var kamGo = new GameObject("BodycamKamera"); kamGo.transform.SetParent(oyuncu.transform, false); kamGo.tag = "MainCamera";
        var kam = kamGo.AddComponent<Camera>(); kam.fieldOfView = 72f; kam.nearClipPlane = 0.03f;   // dikey 72° → 16:9'da yatay ~105° (balıkgözü hissi lens efektinden); yakın kesme 3 cm: eller ve silah kesilmesin
        var hd = kamGo.AddComponent<HDAdditionalCameraData>(); hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing; hd.stopNaNs = true;
        kamGo.AddComponent<AudioListener>();
        var fener = Isik("Fener", LightType.Spot, Vector3.zero, Vector3.zero, 520, 6000, 25);
        fener.transform.SetParent(kamGo.transform, false); fener.transform.localPosition = new Vector3(0.07f, -0.10f, 0.52f); fener.transform.localRotation = Quaternion.identity;
        fener.spotAngle = 60f; fener.innerSpotAngle = 26f; fener.GetComponent<HDAdditionalLightData>().volumetricDimmer = 0.12f;
        var kontrol = oyuncu.AddComponent<BodycamKontrol>(); kontrol.kamera = kamGo.transform;
        kamGo.transform.localPosition = kontrol.gogusKonumu; kamGo.transform.localRotation = Quaternion.Euler(kontrol.gogusEgimi, 0, 0);
        oyuncu.AddComponent<BodycamArayuz>();
        GorusModeliKur(oyuncu, kamGo.transform, kontrol);
        var profil = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilYolu);
        var hacim = new GameObject("BodycamHacim").AddComponent<Volume>(); hacim.isGlobal = true; hacim.sharedProfile = profil;

        return oyuncu;
    }

    // ---------------- görüş modeli (eller + tabanca) ----------------
    static Texture2D Yildiz(string ad, int boy, bool delik)
    {
        string yol = $"{KOK}/Dokular/_uretilen_{ad}.png";
        var tx = new Texture2D(boy, boy, TextureFormat.RGBA32, false);
        var rnd = new System.Random(7);
        float[] kol = new float[9]; for (int i = 0; i < kol.Length; i++) kol[i] = 0.55f + 0.45f * (float)rnd.NextDouble();
        for (int y = 0; y < boy; y++) for (int x = 0; x < boy; x++)
        {
            float u = (x + 0.5f) / boy * 2 - 1, v = (y + 0.5f) / boy * 2 - 1, r = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u);
            float al;
            if (delik) al = Mathf.Clamp01((0.55f - r) * 6f) * (0.7f + 0.3f * Mathf.PerlinNoise(x * 0.3f, y * 0.3f));
            else { float k = kol[(int)((a + Mathf.PI) / (2 * Mathf.PI) * kol.Length) % kol.Length]; al = Mathf.Clamp01(1 - r / k) * Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 4.5f)), 0.6f) + Mathf.Clamp01(1 - r * 3.2f); al = Mathf.Clamp01(al); }
            tx.SetPixel(x, y, delik ? new Color(0.03f, 0.028f, 0.025f, al) : new Color(1f, 0.85f + 0.15f * (1 - r), 0.6f + 0.4f * (1 - r), al));
        }
        tx.Apply(); File.WriteAllBytes(yol, tx.EncodeToPNG()); AssetDatabase.ImportAsset(yol);
        var imp = (TextureImporter)AssetImporter.GetAtPath(yol); imp.alphaIsTransparency = true; imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
    }

    static void GorusModeliKur(GameObject oyuncu, Transform kam, BodycamKontrol kontrol)
    {
        M["M_SilahMetal"] = Malzemeler.Esya("M_SilahMetal", "metal_plate", 0.25f, new Color(0.11f, 0.11f, 0.12f), 1f, 0.1f);
        M["M_SilahPolimer"] = Malzemeler.Esya("M_SilahPolimer", "concrete_floor_worn_001", 0.06f, new Color(0.07f, 0.07f, 0.075f), 0f, 0.05f);
        M["M_Eldiven"] = Malzemeler.Esya("M_Eldiven", "denim_fabric", 0.08f, new Color(0.10f, 0.10f, 0.11f), 0f, 0.1f);
        M["M_CeketKolu"] = Malzemeler.Esya("M_CeketKolu", "denim_fabric", 0.12f, new Color(0.20f, 0.23f, 0.27f), 0f, 0.05f);
        M["M_Pirinc"] = Malzemeler.Esya("M_Pirinc", "metal_plate", 0.1f, new Color(0.85f, 0.62f, 0.32f), 1f, 0f);
        var gm = new GameObject("GorusModeli").transform; gm.SetParent(kam, false);
        var dz = new GameObject("Duzeltme").transform; dz.SetParent(gm, false);
        foreach (var ad in new[] { "Tabanca", "Eller" })
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{KOK}/Modeller/{ad}.fbx");
            var g = (GameObject)PrefabUtility.InstantiatePrefab(fbx); g.transform.SetParent(dz, false);
            foreach (var r in g.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) { string n = mats[i] != null ? mats[i].name.Split(' ')[0] : ""; if (M.TryGetValue(n, out var y)) mats[i] = y; }
                r.sharedMaterials = mats; r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
        // kovan şablonu (gizli)
        var kfbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{KOK}/Modeller/Kovan.fbx");
        var kovan = (GameObject)PrefabUtility.InstantiatePrefab(kfbx); kovan.name = "KovanSablon"; kovan.SetActive(false);
        foreach (var r in kovan.GetComponentsInChildren<Renderer>()) r.sharedMaterial = M["M_Pirinc"];
        kovan.AddComponent<CapsuleCollider>().radius = 0.005f;
        var s = oyuncu.AddComponent<SilahKontrol>(); s.govdeKontrol = kontrol; s.kovanOrnegi = kovan;
        s.Kur(dz);
        var alevM = new Material(Shader.Find("HDRP/Unlit")); alevM.name = "M_NamluAlevi";
        var yt = Yildiz("alev", 128, false);
        alevM.SetTexture("_UnlitColorMap", yt); alevM.SetColor("_UnlitColor", Color.white);
        alevM.SetFloat("_AlphaCutoffEnable", 1f); alevM.SetFloat("_AlphaCutoff", 0.25f);
        alevM.SetTexture("_EmissiveColorMap", yt); alevM.SetColor("_EmissiveColor", new Color(1f, 0.75f, 0.45f) * 4000f);
        HDMaterial.ValidateMaterial(alevM); AssetDatabase.CreateAsset(alevM, $"{KOK}/Malzemeler/M_NamluAlevi.mat"); s.AlevMalzemesi(alevM);
        var izM = new Material(Shader.Find("HDRP/Lit")); izM.name = "M_MermiIzi";
        izM.SetTexture("_BaseColorMap", Yildiz("iz", 64, true)); izM.SetFloat("_AlphaCutoffEnable", 1f); izM.SetFloat("_AlphaCutoff", 0.3f);
        HDMaterial.ValidateMaterial(izM); AssetDatabase.CreateAsset(izM, $"{KOK}/Malzemeler/M_MermiIzi.mat"); s.mermiIziMalzeme = izM;
    }

    public static void SilahGoruntule()
    {
        Kur();
        var oyuncu = GameObject.Find("Oyuncu"); var kam = oyuncu.GetComponentInChildren<Camera>();
        var hacim = Object.FindFirstObjectByType<Volume>();
        if (hacim.sharedProfile.TryGet<Exposure>(out var poz)) poz.adaptationMode.Override(AdaptationMode.Fixed);
        var ay = oyuncu.GetComponent<BodycamArayuz>(); ay.enabled = false; ay.enabled = true;
        var s = oyuncu.GetComponent<SilahKontrol>();
        void An(string ad, SilahKontrol.Durum d, float t, float tepme = 0, float aci = 0, bool bos = false, bool kilit = false)
        {
            s.TestSifirla(); if (tepme > 0) s.TestTepme(tepme, aci);
            s.Poz(d, t, kilit, bos);
            Cek(oyuncu, kam, new Vector3(-0.15f, 0f, 1.2f), 4, 4, ad, false);
        }
        An("silah_1_bekleme", SilahKontrol.Durum.Bosta, 0);
        An("silah_2_ates_alev", SilahKontrol.Durum.Ates, 0.015f, 0.6f, 40f);
        An("silah_3_surgu_geride", SilahKontrol.Durum.Ates, 0.03f, 1.0f, 70f);
        An("silah_4_sarjor_dusuyor", SilahKontrol.Durum.Sarjor, 0.40f, 0, 0, true);
        An("silah_5_sol_el_kemerde", SilahKontrol.Durum.Sarjor, 0.85f, 0, 0, true);
        An("silah_6_sarjor_giriyor", SilahKontrol.Durum.Sarjor, 1.25f, 0, 0, true);
        An("silah_7_surgu_cekiliyor", SilahKontrol.Durum.Sarjor, 1.64f, 0, 0, true);
        An("silah_8_bos_kilitli", SilahKontrol.Durum.Bosta, 0, 0, 0, false, true);
        Debug.Log("TAMAM silah görüntüleri");
    }

    public static void KurVeGoruntule()
    {
        Kur();
        var oyuncu = GameObject.Find("Oyuncu"); var kam = oyuncu.GetComponentInChildren<Camera>();
        var hacim = Object.FindFirstObjectByType<Volume>();
        if (hacim.sharedProfile.TryGet<Exposure>(out var poz)) poz.adaptationMode.Override(AdaptationMode.Fixed);
        var ay = oyuncu.GetComponent<BodycamArayuz>(); ay.enabled = false; ay.enabled = true;
        Cek(oyuncu, kam, new Vector3(-0.6f, -3.2f, -6.0f), 0, -12, "atolye_1_merdiven");
        Cek(oyuncu, kam, new Vector3(-0.2f, 0f, 0.6f), 0, 3, "atolye_2_koridor");
        Cek(oyuncu, kam, new Vector3(0.2f, 0f, 10.0f), 90, 5, "atolye_3_kapi");
        Cek(oyuncu, kam, new Vector3(2.0f, 0f, 5.0f), 55, 6, "atolye_4_salon");
        Cek(oyuncu, kam, new Vector3(10.5f, 0f, 15.2f), 0, 8, "atolye_5_depo");
        Cek(oyuncu, kam, new Vector3(-2.0f, 0f, 3.5f), -110, 6, "atolye_6_ofis");
        Debug.Log("TAMAM atölye görüntüleri");
    }

    static void Cek(GameObject oyuncu, Camera kam, Vector3 konum, float yon, float egim, string ad, bool _ = true)
    {
        oyuncu.transform.position = konum; oyuncu.transform.rotation = Quaternion.Euler(0, yon, 0);
        var k = oyuncu.GetComponent<BodycamKontrol>();
        kam.transform.localPosition = k.gogusKonumu; kam.transform.localRotation = Quaternion.Euler(k.gogusEgimi + egim, 0, 1.5f);
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32); kam.targetTexture = rt;
        for (int i = 0; i < 20; i++) kam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
        File.WriteAllBytes(Path.GetFullPath($"Logs/{ad}.png"), tex.EncodeToPNG());
        kam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt);
    }
}
