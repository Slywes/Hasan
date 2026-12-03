using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using A = AtolyeKurucu;

// Polis baskını haritası "Sedir Sokak No. 14" (gece 03:40). Tasarım: research_notes/Ready or Not harita tasarımı.md (Şablon A, özgün uyarlama).
// Koordinat: +X doğu, +Z kuzey; sokak güneyde. Ev 10 × 10,5 m iki kat (zemin 0, üst kat 2,9), doğusunda bitişik garaj, kuzeyinde arka bahçe.
// Zemin: hol (merdiven) · salon (TV, şilte) · paketleme odası · mutfak (ada tezgâh, arka kapı) · çamaşır odası (garaja geçiş) · garaj.
// Üst kat: koridor (merdiven boşluğu korkuluklu) · yatak odası + gömme dolap · çocuk odası · laboratuvar · banyo · depo · arka oda.
// Döngü: hol → salon → mutfak → paketleme → hol. Girişler: A ön kapı (açıkta, sokak lambası), B batı yan yol → bahçe → mutfak arka kapısı,
// C garaj yan kapısı (doğu şerit) → çamaşır dar boğazı; bahçeden garaja ve kulübeye de kapı var.
// Işık: turuncu sokak lambaları, veranda lambası, salonda titreyen TV, mutfakta arızalı floresan, laboratuvarda kırmızı lamba, bahçe projektörü, ay.
// Üst koridor, garaj, çamaşır, banyo zifiri karanlık: gece görüşü için.
public static class BaskinKurucu
{
    const string KOK = "Assets/Bodycam", FAB = "Assets/Fab/Baskin/";
    public const string SAHNE = KOK + "/Scenes/SedirSokak.unity", PROFIL = KOK + "/Settings/BaskinProfil.asset";
    const float KAT = 2.7f, UST = 2.9f, TAVAN2 = 5.5f, GARAJ_H = 3.0f;
    const float DK = 0.25f, IK = 0.12f;
    const float KAPI_H = 2.2f;

    static Transform esya, isik, nokta;
    static readonly List<(Vector3 p, float yon, float gen, bool metal)> kapilar = new List<(Vector3, float, float, bool)>();
    public static readonly List<(Vector3 p, float yon)> SupheliN = new List<(Vector3, float)>(), SivilN = new List<(Vector3, float)>(), DelilN = new List<(Vector3, float)>(), EkipN = new List<(Vector3, float)>();
    public static Vector3 OyuncuBas = new Vector3(0, 0, -10.5f);

    // ---------------- yardımcılar ----------------
    static Material Mat(string ad, float olcek, Color? ton = null) => Malzemeler.Al(ad, olcek, true, ton);
    static Material Renk(string ad, Color c, float puruz = 0.3f, float metal = 0f, bool saydam = false)
    {
        string yol = $"{KOK}/Malzemeler/{ad}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (!m) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, yol); }
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", puruz); m.SetFloat("_Metallic", metal);
        if (saydam) { m.SetFloat("_SurfaceType", 1); m.SetFloat("_BlendMode", 0); m.SetFloat("_EnableBlendModePreserveSpecularLighting", 1); }
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
    }
    static Material Ton(Material kaynak, string ad, Color ton)
    {
        string yol = $"{KOK}/Malzemeler/{ad}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(kaynak); AssetDatabase.CreateAsset(m, yol); }
        m.CopyPropertiesFromMaterial(kaynak); m.SetColor("_BaseColor", ton); EditorUtility.SetDirty(m); return m;
    }

    static GameObject K(string ad, float x0, float y0, float z0, float x1, float y1, float z1, Material m, Transform eb = null, bool carpis = true)
    {
        var g = A.Kutu(ad, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), m, eb ?? A.kok);
        if (!carpis) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    /// <summary>Duvardaki kapı boşluğu + kapı kaydı. eksen 'x': duvar z=sabit boyunca (menteşe bas'ta), 'z': duvar x=sabit boyunca.</summary>
    static A.Bosluk Kapi(char eksen, float sabit, float bas, float gen, float y0, bool metal = false)
    {
        var p = eksen == 'x' ? new Vector3(bas, y0, sabit) : new Vector3(sabit, y0, bas);
        kapilar.Add((p, eksen == 'x' ? 0f : -90f, gen, metal));
        return new A.Bosluk(bas, gen, y0, y0 + KAPI_H);
    }
    static A.Bosluk Acik(float bas, float gen, float y0, float h = 2.3f) => new A.Bosluk(bas, gen, y0, y0 + h);

    static Material camM, cerceveM, tahtaPencere, folyo;
    /// <summary>Pencere boşluğu + çerçeve + cam (çarpıştırıcısız; mermi ve görüş geçer). tip 0 cam, 1 tahtayla kapatılmış, 2 folyolu.</summary>
    static A.Bosluk Pencere(char eksen, float sabit, float bas, float gen, float y0, float alt = 0.9f, float ust = 2.1f, int tip = 0)
    {
        float a = y0 + alt, u = y0 + ust;
        void Parca(string ad, float s0, float s1, float h0, float h1, float k0, float k1, Material m, bool c = false)
        {
            if (eksen == 'x') K(ad, s0, h0, sabit + k0, s1, h1, sabit + k1, m, esya, c);
            else K(ad, sabit + k0, h0, s0, sabit + k1, h1, s1, m, esya, c);
        }
        Parca("Pencere_Esik", bas - 0.05f, bas + gen + 0.05f, a - 0.04f, a, -0.16f, 0.16f, cerceveM, true);
        Parca("Pencere_Ust", bas, bas + gen, u - 0.05f, u, -0.05f, 0.05f, cerceveM);
        Parca("Pencere_Sol", bas, bas + 0.05f, a, u, -0.05f, 0.05f, cerceveM);
        Parca("Pencere_Sag", bas + gen - 0.05f, bas + gen, a, u, -0.05f, 0.05f, cerceveM);
        Parca("Pencere_Orta", bas + gen / 2 - 0.025f, bas + gen / 2 + 0.025f, a, u, -0.04f, 0.04f, cerceveM);
        if (tip == 0) Parca("Pencere_Cam", bas + 0.05f, bas + gen - 0.05f, a, u - 0.05f, -0.008f, 0.008f, camM);
        else if (tip == 2) Parca("Pencere_Folyo", bas + 0.02f, bas + gen - 0.02f, a, u, 0.06f, 0.07f, folyo, true);
        else
        {
            Parca("Pencere_Cam", bas + 0.05f, bas + gen - 0.05f, a, u - 0.05f, -0.008f, 0.008f, camM);
            for (int i = 0; i < 4; i++) { float h = a + 0.12f + i * (u - a - 0.2f) / 3.2f; Parca("Pencere_Tahta", bas - 0.08f, bas + gen + 0.08f, h, h + 0.17f, 0.13f + i * 0.004f, 0.155f + i * 0.004f, tahtaPencere, true); }
        }
        return new A.Bosluk(bas, gen, a, u);
    }

    static Light Isik(string ad, LightType tip, Vector3 p, Vector3 euler, float lumen, float kelvin, float menzil, bool golge = false, Color? renk = null)
    {
        var l = A.Isik(ad, tip, p, euler, lumen, kelvin, menzil, golge);
        l.transform.SetParent(isik, true);
        if (renk.HasValue) { l.useColorTemperature = false; l.color = renk.Value; }
        if (golge) { var hd = l.GetComponent<HDAdditionalLightData>(); hd.shadowResolution.useOverride = true; hd.shadowResolution.@override = 512; }
        return l;
    }

    static Bounds Sinir(GameObject g)
    {
        var rs = g.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToArray();
        if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.zero);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }

    /// <summary>Baskın modeli (glTF): tabanı p.y'de, yatay merkezi p.xz'de; en uzun yatay kenarı (ya da yukseklik=true ise boyu) "olcu" metreye ölçeklenir
    /// (bazı Sketchfab modelleri cm/mm ölçekli geldiği için ölçü her zaman elle verilir).</summary>
    static GameObject Koy(string rel, Vector3 p, float yon, float olcu, bool yukseklik = false, bool carpis = true, Transform eb = null)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(FAB + rel);
        if (!src) { Debug.LogError("HATA baskın modeli yok " + rel); return null; }
        var g = (GameObject)Object.Instantiate(src); g.name = Path.GetFileNameWithoutExtension(rel);
        g.transform.SetParent(eb ?? esya, true);
        foreach (var l in g.GetComponentsInChildren<Light>(true)) { var hd = l.GetComponent<HDAdditionalLightData>(); if (hd) Object.DestroyImmediate(hd); Object.DestroyImmediate(l); }
        foreach (var c in g.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c);
        g.transform.rotation = Quaternion.Euler(0, yon, 0) * g.transform.rotation;
        var b0 = Sinir(g); float m = yukseklik ? b0.size.y : Mathf.Max(b0.size.x, b0.size.z);
        if (m > 1e-4f) g.transform.localScale *= olcu / m;
        var b = Sinir(g);
        g.transform.position += new Vector3(p.x - b.center.x, p.y - b.min.y, p.z - b.center.z);
        if (carpis)
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh && !mf.GetComponent<Collider>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
        foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
        return g;
    }

    /// <summary>Üçgen prizma (çatı alınlığı): yz düzleminde üçgen, x0..x1 boyunca.</summary>
    static GameObject Alinlik(string ad, float x0, float x1, Vector2 a, Vector2 b, Vector2 c, Material m)
    {
        var g = new GameObject(ad); g.transform.SetParent(A.kok, false); g.isStatic = true;
        Vector3 V(float x, Vector2 q) => new Vector3(x, q.x, q.y);
        var v = new[] { V(x0, a), V(x0, b), V(x0, c), V(x1, a), V(x1, b), V(x1, c) };
        var mesh = new Mesh { name = ad };
        var dv = new List<Vector3>(); var tr = new List<int>(); var uv = new List<Vector2>();
        void Yuz(params int[] i) { int s = dv.Count; foreach (var k in i) { dv.Add(v[k]); uv.Add(new Vector2(v[k].z + v[k].x, v[k].y) * 0.5f); } for (int t = 1; t + 1 < i.Length; t++) { tr.Add(s); tr.Add(s + t); tr.Add(s + t + 1); } }
        Yuz(0, 2, 1); Yuz(3, 4, 5); Yuz(0, 1, 4, 3); Yuz(1, 2, 5, 4); Yuz(2, 0, 3, 5);
        mesh.SetVertices(dv); mesh.SetTriangles(tr, 0); mesh.SetUVs(0, uv); mesh.RecalculateNormals(); mesh.RecalculateBounds(); mesh.RecalculateTangents();
        Directory.CreateDirectory(KOK + "/Modeller/Uretilen");
        string yol = $"{KOK}/Modeller/Uretilen/{ad}.asset"; AssetDatabase.DeleteAsset(yol); AssetDatabase.CreateAsset(mesh, yol);
        g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = m;
        g.AddComponent<MeshCollider>().sharedMesh = mesh;
        return g;
    }

    static void N(List<(Vector3, float)> liste, float x, float y, float z, float yon) => liste.Add((new Vector3(x, y, z), yon));

    // =====================================================================
    public static AvluKurucu.Bilgi Kur()
    {
        ShaderUtil.allowAsyncCompilation = false;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        A.M.Clear(); A.MalzemeleriHazirla(); HaritaHazir.kuruldu = false;
        A.kok = new GameObject("Mekan").transform; A.isiklar = new GameObject("Isiklar").transform; A.esyalar = new GameObject("Esyalar").transform;
        esya = A.esyalar; isik = A.isiklar; nokta = new GameObject("BaskinNoktalari").transform;
        kapilar.Clear(); SupheliN.Clear(); SivilN.Clear(); DelilN.Clear(); EkipN.Clear();
        Malzemeler.DokuAyarla(); AssetDatabase.Refresh();

        // ---- malzemeler ----
        Material siva = Mat("painted_plaster_wall", 0.6f), sivaBej = Mat("beige_wall_002", 0.6f), sivaHasar = Mat("damaged_plaster", 0.7f),
                 tugla = Mat("red_brick_03", 0.5f), tavan = Mat("ceiling_interior", 0.5f), parke = Mat("dark_wooden_planks", 0.7f), tahta = Mat("old_planks_02", 0.6f),
                 karo = Mat("dirty_tiles", 0.8f), beyazKaro = Mat("long_white_tiles", 0.9f), griKaro = Mat("large_grey_tiles", 1.0f),
                 beton = Mat("concrete_floor_worn_001", 0.35f), betonDuvar = Mat("concrete_wall_006", 0.45f), asfalt = Mat("asphalt_02", 0.25f),
                 camur = Mat("brown_mud_leaves_01", 0.3f), boyaliTahta = Mat("distressed_painted_planks", 0.8f), sac = Mat("corrugated_iron_02", 0.6f),
                 kumas = Mat("fabric_pattern_05", 0.8f), metal = Mat("metal_plate", 0.5f), pas = Mat("rusty_metal_02", 0.5f);
        var cati = Ton(sac, "Baskin_Cati", new Color(0.32f, 0.2f, 0.17f));
        var disSiva = Ton(sivaBej, "Baskin_DisSiva", new Color(0.78f, 0.74f, 0.66f));
        var koyuAhsap = Ton(tahta, "Baskin_KoyuAhsap", new Color(0.35f, 0.24f, 0.16f));
        var tezgah = Ton(betonDuvar, "Baskin_Tezgah", new Color(0.22f, 0.22f, 0.23f));
        var dolap = Ton(boyaliTahta, "Baskin_Dolap", new Color(0.62f, 0.66f, 0.6f));
        var cit = Ton(boyaliTahta, "Baskin_Cit", new Color(0.55f, 0.45f, 0.36f));
        var kaldirim = Ton(beton, "Baskin_Kaldirim", new Color(0.72f, 0.72f, 0.7f));
        camM = Renk("Baskin_Cam", new Color(0.55f, 0.62f, 0.66f, 0.12f), 0.96f, 0f, true);
        cerceveM = Renk("Baskin_Cerceve", new Color(0.85f, 0.84f, 0.8f), 0.4f);
        tahtaPencere = tahta; folyo = Renk("Baskin_Folyo", new Color(0.8f, 0.8f, 0.8f), 0.75f, 1f);
        var beyaz = Renk("Baskin_BeyazEsya", new Color(0.86f, 0.86f, 0.84f), 0.6f, 0.2f);
        var siyah = Renk("Baskin_Siyah", new Color(0.03f, 0.03f, 0.035f), 0.5f);
        var paket = Renk("Baskin_Paket", new Color(0.92f, 0.92f, 0.9f), 0.2f);
        var yesilPara = Renk("Baskin_Para", new Color(0.35f, 0.45f, 0.3f), 0.25f);
        var oyuncakK = Renk("Baskin_OyuncakK", new Color(0.75f, 0.12f, 0.1f), 0.4f); var oyuncakM = Renk("Baskin_OyuncakM", new Color(0.12f, 0.3f, 0.75f), 0.4f); var oyuncakS = Renk("Baskin_OyuncakS", new Color(0.9f, 0.75f, 0.1f), 0.4f);
        var tvEkran = Malzemeler.Isiyan("Baskin_TVEkran", new Color(0.55f, 0.7f, 1f), 18f);
        var floresanAcik = Malzemeler.Isiyan("Baskin_FloresanAcik", new Color(0.95f, 1f, 0.95f), 40f);
        var floresanKapali = Malzemeler.Isiyan("Baskin_FloresanKapali", new Color(0.3f, 0.3f, 0.3f), 0.05f);
        var pencereSicak = Malzemeler.Isiyan("Baskin_KomsuPencere", new Color(1f, 0.72f, 0.4f), 6f);
        var pencereKoyu = Renk("Baskin_KoyuPencere", new Color(0.02f, 0.025f, 0.03f), 0.9f, 0.1f);

        // ================= zemin ve dış alan (üst yüzey yükseklikleri farklı: üst üste binen düzlemler titremesin) =================
        K("Zemin_Alt", -45, -0.6f, -45, 45, -0.08f, 45, camur);
        K("Sokak", -45, -0.08f, -17, 45, -0.05f, -8, asfalt);
        K("Kaldirim_K", -45, -0.08f, -8, 45, 0.1f, -6.2f, kaldirim);
        K("Kaldirim_G", -45, -0.08f, -19.8f, 45, 0.1f, -17, kaldirim);
        K("Bordur_K", -45, -0.08f, -8.05f, 45, 0.12f, -7.9f, beton);
        K("OnBahce", -8, -0.08f, -6.2f, 14, -0.03f, 0, camur);
        K("ArkaBahce", -8, -0.08f, 10.5f, 14, -0.03f, 23, camur);
        K("YanYol_B", -8, -0.08f, 0, -5, -0.03f, 10.5f, camur);
        K("YanSerit_D", 11.5f, -0.08f, -6.2f, 14, -0.02f, 10.5f, kaldirim);
        K("GarajYolu", 5, -0.08f, -6.2f, 11.5f, -0.02f, 3.5f, beton);
        K("BahceYolu", -0.9f, -0.08f, -6.2f, 0.9f, -0.01f, -2, kaldirim);
        K("ArkaSokak", -45, -0.08f, 23.2f, 45, -0.05f, 28, asfalt);

        // ================= ev: döşemeler =================
        K("Ev_Temel", -5.1f, -0.5f, -0.1f, 5.1f, -0.02f, 10.6f, betonDuvar);
        K("Zemin_Hol", -1.2f, -0.02f, 0, 1.2f, 0, 6, parke);
        K("Zemin_Salon", -5, -0.02f, 0, -1.2f, 0, 6, tahta);
        K("Zemin_Paketleme", 1.2f, -0.02f, 0, 5, 0, 7.5f, griKaro);
        K("Zemin_Mutfak", -5, -0.02f, 6, 1.2f, 0, 10.5f, karo);
        K("Zemin_Camasir", 1.2f, -0.02f, 7.5f, 5, 0, 10.5f, beton);
        K("Zemin_Garaj", 5, -0.3f, 3.5f, 11.5f, 0, 10.5f, beton);
        // üst kat döşemesi (merdiven boşluğu x[0,1.2] z[1,5]); alt yüzü tavan
        K("AraKat_B", -5, KAT, 0, 0, UST - 0.02f, 10.5f, tavan);
        K("AraKat_D", 1.2f, KAT, 0, 5, UST - 0.02f, 10.5f, tavan);
        K("AraKat_On", 0, KAT, 0, 1.2f, UST - 0.02f, 1, tavan);
        K("AraKat_Arka", 0, KAT, 5, 1.2f, UST - 0.02f, 10.5f, tavan);
        float u = UST;
        K("Zemin_Yatak", -5, u - 0.02f, 0, -1.2f, u, 6, parke);
        K("Zemin_Cocuk", -5, u - 0.02f, 6, -1.2f, u, 10.5f, tahta);
        K("Zemin_Koridor1", -1.2f, u - 0.02f, 0, 0, u, 5, parke);
        K("Zemin_Koridor2", -1.2f, u - 0.02f, 5, 1.2f, u, 8.6f, parke);
        K("Zemin_Nis", 0, u - 0.02f, 0, 1.2f, u, 1, parke);
        K("Zemin_Lab", 1.2f, u - 0.02f, 0, 5, u, 6.2f, karo);
        K("Zemin_Banyo", 1.2f, u - 0.02f, 6.2f, 3.6f, u, 8.6f, beyazKaro);
        K("Zemin_Depo", 3.6f, u - 0.02f, 6.2f, 5, u, 8.6f, beton);
        K("Zemin_ArkaOda", -1.2f, u - 0.02f, 8.6f, 5, u, 10.5f, tahta);
        K("UstTavan", -5.1f, TAVAN2, -0.1f, 5.1f, TAVAN2 + 0.15f, 10.6f, tavan);

        // ================= merdiven: 16 basamak, z 1 → 5, yükseklik 0 → 2,9 =================
        int nb = 16; float rise = UST / nb, run = 4f / nb;
        for (int i = 0; i < nb; i++) K($"Basamak_{i}", 0.02f, 0, 1 + i * run, 1.18f, (i + 1) * rise, 1 + (i + 1) * run, parke);
        K("Merdiven_Yan", 1.18f, 0, 1, 1.26f, UST, 5, siva);
        for (int i = 0; i <= 8; i++) { float z = 1.15f + i * 0.47f, y = (z - 1) / run * rise; K("Tirabzan_Dikme", 0.0f, y, z - 0.02f, 0.04f, y + 0.95f, z + 0.02f, koyuAhsap, esya, false); }
        var tir = K("Tirabzan", -0.01f, 0, 1, 0.05f, 0.06f, 5.0f, koyuAhsap, esya, false);
        tir.transform.position = new Vector3(0.02f, UST / 2 + 0.95f, 3f); tir.transform.localScale = new Vector3(0.06f, 0.06f, Mathf.Sqrt(16 + UST * UST)); tir.transform.rotation = Quaternion.Euler(-Mathf.Atan2(UST, 4f) * Mathf.Rad2Deg, 0, 0);
        // üst kat korkuluk (boşluğun batı ve güney kenarı)
        K("Korkuluk_B", -0.04f, u, 1, 0.04f, u + 1.0f, 5, koyuAhsap);
        K("Korkuluk_G", 0, u, 0.96f, 1.2f, u + 1.0f, 1.04f, koyuAhsap);

        // ================= dış duvarlar (kat kat; pencere ve kapılar) =================
        // güney (ön cephe) z=0
        A.Duvar("Dis_G0", 'x', 0, -5.1f, 5.1f, -0.02f, KAT + 0.2f, disSiva, DK,
            Pencere('x', 0, -4.3f, 1.2f, 0, tip: 1), Pencere('x', 0, -2.75f, 1.1f, 0), Kapi('x', 0, -0.42f, 0.85f, 0), Pencere('x', 0, 2.4f, 1.3f, 0));
        A.Duvar("Dis_G1", 'x', 0, -5.1f, 5.1f, KAT + 0.2f, TAVAN2 + 0.15f, disSiva, DK,
            Pencere('x', 0, -4.0f, 1.3f, u), Pencere('x', 0, 0.2f, 0.7f, u, 1.1f), Pencere('x', 0, 2.2f, 1.4f, u, tip: 2), Pencere('x', 0, 3.9f, 0.8f, u, tip: 2));
        // kuzey (arka) z=10.5
        A.Duvar("Dis_K0", 'x', 10.5f, -5.1f, 5.1f, -0.02f, KAT + 0.2f, disSiva, DK,
            Kapi('x', 10.5f, -2.6f, 0.85f, 0), Pencere('x', 10.5f, -0.6f, 1.4f, 0, 1.0f), Pencere('x', 10.5f, 3.0f, 0.8f, 0, 1.3f));
        A.Duvar("Dis_K1", 'x', 10.5f, -5.1f, 5.1f, KAT + 0.2f, TAVAN2 + 0.15f, disSiva, DK,
            Pencere('x', 10.5f, -4.0f, 1.2f, u), Pencere('x', 10.5f, 0.6f, 1.2f, u), Pencere('x', 10.5f, 3.2f, 1.1f, u));
        // batı x=-5
        A.Duvar("Dis_B0", 'z', -5, -0.1f, 10.6f, -0.02f, KAT + 0.2f, disSiva, DK, Pencere('z', -5, 3.6f, 1.2f, 0), Pencere('z', -5, 7.6f, 1.1f, 0));
        A.Duvar("Dis_B1", 'z', -5, -0.1f, 10.6f, KAT + 0.2f, TAVAN2 + 0.15f, disSiva, DK, Pencere('z', -5, 2.0f, 1.2f, u), Pencere('z', -5, 8.0f, 1.2f, u));
        // doğu x=5: z[0,3.5] dış cephe, z[3.5,10.5] garajla ortak (çamaşır → garaj kapısı)
        A.Duvar("Dis_D0", 'z', 5, -0.1f, 10.6f, -0.02f, KAT + 0.2f, disSiva, DK, Pencere('z', 5, 1.2f, 1.2f, 0), Kapi('z', 5, 8.2f, 0.85f, 0));
        A.Duvar("Dis_D1", 'z', 5, -0.1f, 10.6f, KAT + 0.2f, TAVAN2 + 0.15f, disSiva, DK, Pencere('z', 5, 2.0f, 1.2f, u, tip: 2));

        // ================= zemin kat iç duvarları =================
        A.Duvar("Ic_SalonHol", 'z', -1.2f, 0, 6, 0, KAT, siva, IK, Acik(1.6f, 1.6f, 0));
        A.Duvar("Ic_HolPaket", 'z', 1.2f, 0, 7.5f, 0, KAT, siva, IK, Kapi('z', 1.2f, 0.1f, 0.8f, 0), Kapi('z', 1.2f, 6.4f, 0.8f, 0));
        A.Duvar("Ic_MutfakCamasir", 'z', 1.2f, 7.5f, 10.5f, 0, KAT, sivaHasar, IK, Kapi('z', 1.2f, 8.6f, 0.8f, 0));
        A.Duvar("Ic_SalonMutfak", 'x', 6, -5, -1.2f, 0, KAT, siva, IK, Acik(-4.2f, 1.6f, 0));
        A.Duvar("Ic_HolMutfak", 'x', 6, -1.2f, 1.2f, 0, KAT, siva, IK, Kapi('x', 6, -1.0f, 0.8f, 0));
        A.Duvar("Ic_PaketCamasir", 'x', 7.5f, 1.2f, 5, 0, KAT, sivaHasar, IK);

        // ================= üst kat iç duvarları =================
        A.Duvar("Ust_YatakKoridor", 'z', -1.2f, 0, 10.5f, u, TAVAN2, siva, IK, Kapi('z', -1.2f, 3.6f, 0.8f, u), Kapi('z', -1.2f, 6.9f, 0.8f, u));
        A.Duvar("Ust_YatakCocuk", 'x', 6, -5, -1.2f, u, TAVAN2, siva, IK);
        A.Duvar("Ust_Dolap1", 'x', 4.6f, -5, -3.6f, u, TAVAN2, siva, IK);
        A.Duvar("Ust_Dolap2", 'z', -3.6f, 4.6f, 6, u, TAVAN2, siva, IK, Kapi('z', -3.6f, 4.75f, 0.7f, u));
        A.Duvar("Ust_KoridorLab", 'z', 1.2f, 0, 6.2f, u, TAVAN2, sivaHasar, IK, Kapi('z', 1.2f, 5.25f, 0.8f, u));
        A.Duvar("Ust_KoridorBanyo", 'z', 1.2f, 6.2f, 8.6f, u, TAVAN2, siva, IK, Kapi('z', 1.2f, 7.0f, 0.8f, u));
        A.Duvar("Ust_LabBanyo", 'x', 6.2f, 1.2f, 5, u, TAVAN2, sivaHasar, IK);
        A.Duvar("Ust_BanyoDepo", 'z', 3.6f, 6.2f, 8.6f, u, TAVAN2, siva, IK);
        A.Duvar("Ust_ArkaOda", 'x', 8.6f, -1.2f, 5, u, TAVAN2, siva, IK, Kapi('x', 8.6f, -0.6f, 0.8f, u), Kapi('x', 8.6f, 3.9f, 0.7f, u));

        // ================= çatı (kırma: mahya doğu-batı) =================
        float yarim = 5.25f + 0.45f, egim = 32f * Mathf.Deg2Rad, yuk = yarim * Mathf.Tan(egim), taban = TAVAN2 + 0.15f;
        foreach (int s in new[] { -1, 1 })
        {
            var c = K("Cati_" + (s < 0 ? "G" : "K"), 0, 0, 0, 1, 1, 1, cati);
            c.transform.localScale = new Vector3(10.9f, 0.12f, yarim / Mathf.Cos(egim) + 0.05f);
            c.transform.rotation = Quaternion.Euler(s * 32f, 0, 0);
            c.transform.position = new Vector3(0, taban + yuk / 2 + 0.06f, 5.25f + s * yarim / 2);
        }
        foreach (float x in new[] { -5.12f, 5.12f }) Alinlik("CatiAlinlik_" + (x < 0 ? "B" : "D"), x - 0.1f, x + 0.1f, new Vector2(taban, -0.1f), new Vector2(taban, 10.6f), new Vector2(taban + yuk - 0.05f, 5.25f), disSiva);
        K("Mahya", -5.45f, taban + yuk - 0.02f, 5.15f, 5.45f, taban + yuk + 0.1f, 5.35f, cati);
        K("Saçak_G", -5.45f, taban - 0.25f, -0.55f, 5.45f, taban - 0.17f, -0.12f, cerceveM, esya, false);
        K("Saçak_K", -5.45f, taban - 0.25f, 10.62f, 5.45f, taban - 0.17f, 11.05f, cerceveM, esya, false);
        K("Baca", -3.6f, taban + 0.5f, 7.2f, -2.9f, taban + yuk + 0.8f, 7.9f, tugla);

        // ================= veranda =================
        K("Veranda_Doseme", -2.6f, -0.12f, -2.1f, 2.6f, -0.01f, 0, koyuAhsap);
        foreach (float x in new[] { -2.45f, 2.3f }) K("Veranda_Direk", x, 0, -2.0f, x + 0.15f, KAT, -1.85f, cerceveM);
        K("Veranda_Cati", -2.8f, KAT, -2.3f, 2.8f, KAT + 0.12f, 0, cati);
        K("Veranda_Korkuluk_B", -2.45f, 0, -2.0f, -1.2f, 0.9f, -1.94f, cerceveM);
        K("Veranda_Korkuluk_D", 1.15f, 0, -2.0f, 2.45f, 0.9f, -1.94f, cerceveM);
        Koy("polyhaven/security_camera_01/security_camera_01_2k.gltf", new Vector3(0.9f, 2.35f, -0.25f), 200, 0.3f, carpis: false);
        K("TahliyeIhtari", -0.85f, 1.35f, -0.135f, -0.55f, 1.75f, -0.13f, paket, esya, false);   // kapının yanında yapıştırılmış kâğıt

        // ================= garaj =================
        A.Duvar("Garaj_G", 'x', 3.5f, 5, 11.6f, -0.3f, GARAJ_H, tugla, DK, new A.Bosluk(5.9f, 4.7f, -0.3f, 2.5f));
        K("Garaj_RuloKapi", 5.9f, -0.02f, 3.42f, 10.6f, 2.5f, 3.5f, Ton(sac, "Baskin_RuloKapi", new Color(0.62f, 0.62f, 0.6f)));
        K("Garaj_RuloKutu", 5.8f, 2.5f, 3.3f, 10.7f, 2.8f, 3.65f, metal);
        A.Duvar("Garaj_D", 'z', 11.5f, 3.4f, 10.6f, -0.3f, GARAJ_H, tugla, DK, Kapi('z', 11.5f, 5.0f, 0.85f, 0));
        A.Duvar("Garaj_K", 'x', 10.5f, 5.1f, 11.6f, -0.3f, GARAJ_H, tugla, DK, Pencere('x', 10.5f, 6.4f, 1.2f, 0, 1.2f, 2.0f), Kapi('x', 10.5f, 9.6f, 0.85f, 0));
        K("Garaj_Cati", 4.9f, GARAJ_H, 3.3f, 11.75f, GARAJ_H + 0.18f, 10.75f, cati);
        K("Garaj_Tavan", 5.1f, GARAJ_H - 0.02f, 3.6f, 11.4f, GARAJ_H, 10.4f, betonDuvar, esya, false);

        // ================= bahçe: çit, kulübe =================
        void Cit(char e, float sabit, float a, float b, params A.Bosluk[] bs) => A.Duvar("Cit", e, sabit, a, b, -0.05f, 1.8f, cit, 0.06f, bs);
        Cit('x', 0, -8, -5.1f, new A.Bosluk(-7.1f, 1.1f, -0.05f, 1.8f));     // batı yan yol kapısı (açık)
        Cit('z', -8, 0, 23);
        Cit('x', 23, -8, 14, new A.Bosluk(2f, 1.1f, -0.05f, 1.8f));          // arka sokak kapısı
        Cit('z', 14, -6.2f, 23);
        Cit('x', 10.5f, 11.6f, 14, new A.Bosluk(12.3f, 1f, -0.05f, 1.8f));   // doğu şerit → bahçe
        for (float x = -7.9f; x < 13.9f; x += 1.2f) K("Cit_Direk", x, -0.05f, 22.93f, x + 0.09f, 1.95f, 23.07f, koyuAhsap, esya, false);
        // kulübe 2,5 × 3
        A.Duvar("Kulube_G", 'x', 18, 7, 9.5f, -0.03f, 2.3f, boyaliTahta, 0.1f, Kapi('x', 18, 7.6f, 0.85f, -0.03f));
        A.Duvar("Kulube_K", 'x', 21, 7, 9.5f, -0.03f, 2.3f, boyaliTahta, 0.1f);
        A.Duvar("Kulube_B", 'z', 7, 18, 21, -0.03f, 2.3f, boyaliTahta, 0.1f);
        A.Duvar("Kulube_D", 'z', 9.5f, 18, 21, -0.03f, 2.3f, boyaliTahta, 0.1f, Pencere('z', 9.5f, 19.0f, 0.7f, 0, 1.1f, 1.7f));
        K("Kulube_Cati", 6.8f, 2.3f, 17.8f, 9.7f, 2.42f, 21.2f, sac);
        K("Kulube_Zemin", 7, -0.03f, 18, 9.5f, 0.0f, 21, tahta);
        // köpek kulübesi + boş zincir, kırık trambolin, mangal
        K("KopekKulubesi", 1.2f, 0, 19.8f, 2.2f, 0.9f, 20.9f, koyuAhsap);
        K("KopekKulubesi_Cati", 1.1f, 0.9f, 19.7f, 2.3f, 1.0f, 21.0f, cati);
        K("Zincir", 1.6f, 0.0f, 19.0f, 1.65f, 0.02f, 19.8f, metal, esya, false);
        for (int i = 0; i < 6; i++) { float a = i * 60 * Mathf.Deg2Rad; K("Trambolin_Ayak", -4 + Mathf.Cos(a) * 1.6f, 0, 16 + Mathf.Sin(a) * 1.6f, -3.95f + Mathf.Cos(a) * 1.6f, 0.75f, 16.05f + Mathf.Sin(a) * 1.6f, metal, esya, false); }
        var tram = K("Trambolin", -5.6f, 0.72f, 14.4f, -2.4f, 0.76f, 17.6f, siyah); tram.transform.rotation = Quaternion.Euler(6, 0, 4);
        K("Mangal", 4.5f, 0, 14.2f, 5.1f, 0.85f, 14.7f, pas);
        Koy("polyhaven/trashbag/trashbag_2k.gltf", new Vector3(6.0f, 0, 11.3f), 30, 0.6f);
        Koy("polyhaven/trashbag/trashbag_2k.gltf", new Vector3(6.6f, 0, 11.6f), 160, 0.55f);
        Koy("polyhaven/metal_trash_can/metal_trash_can_2k.gltf", new Vector3(11.0f, 0, 11.3f), 0, 0.6f);
        Koy("polyhaven/plastic_crate_01/plastic_crate_01_2k.gltf", new Vector3(3.6f, 0, 12.2f), 20, 0.42f);
        Koy("polyhaven/plastic_crate_01/plastic_crate_01_2k.gltf", new Vector3(3.6f, 0.27f, 12.2f), 50, 0.42f);
        Koy("polyhaven/security_light/security_light_2k.gltf", new Vector3(8.0f, 2.6f, 10.8f), 180, 0.4f, carpis: false);

        // ================= iç eşya (çevresel anlatım) =================
        // salon: şilte, kanepe, TV, pizza kutuları, çöp poşetleri — "TV hiç kapanmıyor"
        Koy("ortam/kirli_yatak/kirli_yatak.glb", new Vector3(-4.0f, 0, 3.4f), 90, 1.95f);
        Koy("polyhaven/sofa_02/sofa_02_2k.gltf", new Vector3(-2.4f, 0, 0.75f), 0, 1.8f);
        Koy("polyhaven/armchair_01/ArmChair_01_2k.gltf", new Vector3(-4.3f, 0, 0.9f), 40, 0.85f);
        K("TV_Sehpa", -2.6f, 0, 5.45f, -1.45f, 0.48f, 5.9f, koyuAhsap);
        K("TV", -2.5f, 0.48f, 5.68f, -1.55f, 1.02f, 5.76f, siyah);
        K("TV_Ekran", -2.46f, 0.51f, 5.675f, -1.59f, 0.99f, 5.68f, tvEkran, esya, false);
        K("Hali", -3.9f, 0, 1.6f, -1.6f, 0.012f, 4.9f, kumas, esya, false);
        for (int i = 0; i < 4; i++) K("PizzaKutusu", -3.2f + i * 0.08f, 0.012f + i * 0.04f, 4.3f + i * 0.05f, -2.85f + i * 0.08f, 0.05f + i * 0.04f, 4.65f + i * 0.05f, Ton(boyaliTahta, "Baskin_Karton", new Color(0.7f, 0.55f, 0.38f)), esya, false);
        Koy("polyhaven/trashbag/trashbag_2k.gltf", new Vector3(-4.6f, 0, 5.5f), 70, 0.55f);
        Koy("polyhaven/cardboard_box_01/cardboard_box_01_2k.gltf", new Vector3(-1.7f, 0, 3.9f), 15, 0.5f);
        // hol: ayakkabılar, askılık
        K("Askilik", -1.12f, 1.5f, 4.2f, -1.06f, 1.55f, 5.2f, koyuAhsap, esya, false);
        // paketleme odası: masa üstünde terazi, poşetler, para
        Koy("polyhaven/dining_table/dining_table_2k.gltf", new Vector3(3.1f, 0, 3.6f), 90, 2.2f);
        for (int i = 0; i < 14; i++) { float x = 2.75f + (i % 3) * 0.22f, z = 2.8f + (i / 3) * 0.32f; K("Paket", x, 0.88f, z, x + 0.16f, 0.94f, z + 0.12f, paket, esya, false); }
        K("Terazi", 3.2f, 0.88f, 4.2f, 3.45f, 0.93f, 4.45f, metal, esya, false);
        for (int i = 0; i < 3; i++) K("ParaDestesi", 3.4f + i * 0.17f, 0.88f, 3.2f, 3.55f + i * 0.17f, 0.92f, 3.27f, yesilPara, esya, false);
        Koy("polyhaven/plastic_crate_01/plastic_crate_01_2k.gltf", new Vector3(2.0f, 0, 3.0f), 0, 0.42f);
        Koy("polyhaven/plastic_crate_01/plastic_crate_01_2k.gltf", new Vector3(2.0f, 0, 4.4f), 90, 0.42f);
        Koy("polyhaven/plastic_crate_01/plastic_crate_01_2k.gltf", new Vector3(4.3f, 0, 3.7f), 10, 0.42f);
        Koy("polyhaven/cardboard_box_01/cardboard_box_01_2k.gltf", new Vector3(4.5f, 0, 6.8f), 0, 0.55f);
        Koy("polyhaven/cardboard_box_01/cardboard_box_01_2k.gltf", new Vector3(4.5f, 0.34f, 6.8f), 25, 0.5f);
        Koy("polyhaven/cardboard_box_01/cardboard_box_01_2k.gltf", new Vector3(3.9f, 0, 6.9f), 80, 0.5f);
        // mutfak: tezgâh, ocak, buzdolabı, ada (girişte ilk siper)
        K("Tezgah_Dolap", -1.6f, 0, 9.85f, 1.1f, 0.86f, 10.38f, dolap);
        K("Tezgah_Ust", -1.65f, 0.86f, 9.8f, 1.12f, 0.91f, 10.4f, tezgah);
        K("Evye", -0.35f, 0.88f, 9.92f, 0.35f, 0.915f, 10.28f, metal, esya, false);
        K("Tezgah_Dolap_D", 0.55f, 0, 7.2f, 1.08f, 0.86f, 9.8f, dolap);
        K("Tezgah_Ust_D", 0.5f, 0.86f, 7.15f, 1.12f, 0.91f, 9.85f, tezgah);
        Koy("polyhaven/electric_stove/electric_stove_2k.gltf", new Vector3(-4.3f, 0, 10.1f), 180, 0.62f);
        K("Buzdolabi", -3.75f, 0, 9.75f, -3.0f, 1.82f, 10.4f, beyaz);
        K("Ada", -3.3f, 0, 7.6f, -1.4f, 0.9f, 8.5f, dolap);
        K("Ada_Ust", -3.35f, 0.9f, 7.55f, -1.35f, 0.95f, 8.55f, tezgah);
        Koy("polyhaven/vintage_microwave/vintage_microwave_2k.gltf", new Vector3(0.8f, 0.91f, 8.0f), -90, 0.5f, carpis: false);
        Koy("polyhaven/metal_trash_can/metal_trash_can_2k.gltf", new Vector3(-4.6f, 0, 6.6f), 0, 0.42f);
        K("CocukCizimi", -3.6f, 1.1f, 9.74f, -3.3f, 1.4f, 9.745f, Ton(paket, "Baskin_Cizim", new Color(1f, 0.95f, 0.7f)), esya, false);   // buzdolabında çocuk çizimi, hemen yanında terazi
        K("Terazi_Mutfak", -2.6f, 0.95f, 7.8f, -2.35f, 1.0f, 8.05f, metal, esya, false);
        // çamaşır odası (dar boğaz)
        K("CamasirMakinesi", 4.25f, 0, 9.75f, 4.88f, 0.86f, 10.4f, beyaz);
        K("Kurutucu", 3.55f, 0, 9.75f, 4.18f, 0.86f, 10.4f, beyaz);
        Koy("polyhaven/trashbag/trashbag_2k.gltf", new Vector3(1.6f, 0, 10.1f), 0, 0.5f);
        K("Raf", 1.3f, 1.5f, 7.6f, 1.6f, 1.53f, 9.5f, koyuAhsap, esya, false);
        // garaj: tezgâh, raf, silah sandığı, palet, sigorta panosu (kapalı, karanlık)
        Koy("polyhaven/metal_office_desk/metal_office_desk_2k.gltf", new Vector3(10.9f, 0, 8.4f), -90, 1.9f);
        Koy("polyhaven/wooden_bookshelf_worn/wooden_bookshelf_worn_2k.gltf", new Vector3(6.4f, 0, 10.1f), 180, 1.3f);
        MetroKurucu.FabKoy("VV_WeaponBox1", new Vector3(8.0f, 0, 9.8f), 10, 1.1f);
        MetroKurucu.FabKoy("wooden_pallet_free", new Vector3(7.0f, 0, 5.2f), 0, 1.2f);
        MetroKurucu.FabKoy("VV_petrolcanister_a", new Vector3(5.6f, 0, 4.0f), 30, 0.4f);
        Koy("polyhaven/utility_box_01/utility_box_01_2k.gltf", new Vector3(5.3f, 1.2f, 6.2f), 90, 0.5f, carpis: false);
        Koy("polyhaven/cardboard_box_01/cardboard_box_01_2k.gltf", new Vector3(9.5f, 0, 4.2f), 10, 0.55f);
        Koy("polyhaven/cardboard_box_01/cardboard_box_01_2k.gltf", new Vector3(9.9f, 0, 4.5f), 70, 0.5f);
        K("YagLekesi", 7.5f, 0.002f, 6.3f, 9.2f, 0.006f, 8.0f, siyah, esya, false);
        // yatak odası: karyola, dolap, kasa (delil)
        Koy("polyhaven/old_bed_frame/old_bed_frame_2k.gltf", new Vector3(-3.1f, u, 2.0f), 0, 2.0f);
        Koy("polyhaven/drawer_cabinet/drawer_cabinet_2k.gltf", new Vector3(-1.7f, u, 0.6f), 180, 1.0f);
        MetroKurucu.FabKoy("VV_FootLocker", new Vector3(-4.5f, u, 0.6f), 90, 0.8f);
        K("Hali_Yatak", -4.4f, u, 0.5f, -1.8f, u + 0.012f, 3.6f, kumas, esya, false);
        Koy("polyhaven/cardboard_box_01/cardboard_box_01_2k.gltf", new Vector3(-4.4f, u, 5.3f), 0, 0.5f);   // gömme dolapta
        // çocuk odası: küçük yatak, kitaplık, oyuncaklar
        Koy("polyhaven/old_bed_frame/old_bed_frame_2k.gltf", new Vector3(-4.3f, u, 8.4f), 0, 1.7f);
        Koy("polyhaven/wooden_bookshelf_worn/wooden_bookshelf_worn_2k.gltf", new Vector3(-2.0f, u, 10.15f), 180, 1.0f);
        K("Oyuncak1", -2.9f, u, 7.0f, -2.6f, u + 0.3f, 7.3f, oyuncakK, esya, false);
        K("Oyuncak2", -2.5f, u, 7.4f, -2.3f, u + 0.2f, 7.6f, oyuncakM, esya, false);
        K("Oyuncak3", -3.3f, u, 7.6f, -3.05f, u + 0.15f, 7.85f, oyuncakS, esya, false);
        for (int i = 0; i < 5; i++) K("DuvarCizimi", -4.9f + 0.0f, u + 1.0f + (i % 2) * 0.35f, 6.6f + i * 0.4f, -4.88f, u + 1.3f + (i % 2) * 0.35f, 6.9f + i * 0.4f, i % 2 == 0 ? Ton(paket, "Baskin_Cizim", new Color(1f, 0.95f, 0.7f)) : paket, esya, false);
        // laboratuvar: hazır laboratuvar modeli + kırmızı lamba (folyolu pencereler)
        var lab = Koy("ortam/uyusturucu_lab/uyusturucu_lab.glb", new Vector3(3.1f, u, 3.1f), 0, 5.6f);
        if (lab) { var b = Sinir(lab); if (b.size.x > 3.6f || b.max.y > TAVAN2 + 0.1f) { float o = Mathf.Min(3.6f / b.size.x, (TAVAN2 - u - 0.05f) / b.size.y); lab.transform.localScale *= o; var b2 = Sinir(lab); lab.transform.position += new Vector3(3.1f - b2.center.x, u - b2.min.y, 3.1f - b2.center.z); } }
        MetroKurucu.FabKoy("VV_petrolcanister_a", new Vector3(4.6f, u, 5.7f), 0, 0.4f);
        MetroKurucu.FabKoy("VV_petrolcanister_a", new Vector3(4.2f, u, 5.8f), 40, 0.4f);
        // banyo: küvet (içinde bidon), klozet, lavabo
        K("Kuvet", 1.3f, u, 7.9f, 3.5f, u + 0.55f, 8.55f, beyaz);
        K("Kuvet_Ic", 1.4f, u + 0.15f, 7.98f, 3.4f, u + 0.56f, 8.47f, Ton(beyaz, "Baskin_KuvetIc", new Color(0.7f, 0.7f, 0.66f)), esya, false);
        MetroKurucu.FabKoy("VV_petrolcanister_a", new Vector3(2.0f, u + 0.15f, 8.2f), 70, 0.38f);
        K("Klozet", 3.05f, u, 6.35f, 3.5f, u + 0.42f, 6.95f, beyaz);
        K("Klozet_Rezervuar", 3.05f, u + 0.42f, 6.3f, 3.5f, u + 0.8f, 6.45f, beyaz);
        K("Lavabo", 1.35f, u + 0.75f, 6.4f, 1.85f, u + 0.88f, 6.85f, beyaz);
        // depo: koliler
        for (int i = 0; i < 5; i++) Koy("polyhaven/cardboard_box_01/cardboard_box_01_2k.gltf", new Vector3(3.9f + (i % 2) * 0.55f, u + (i / 2) * 0.34f, 7.8f + (i % 3) * 0.1f), i * 37, 0.5f);
        // arka oda: yerde şilte, kanepe, çöp
        Koy("ortam/kirli_yatak/kirli_yatak.glb", new Vector3(1.8f, u, 9.6f), 90, 1.9f);
        Koy("polyhaven/sofa_01/Sofa_01_2k.gltf", new Vector3(-0.3f, u, 10.0f), 180, 1.55f);
        Koy("polyhaven/trashbag/trashbag_2k.gltf", new Vector3(4.5f, u, 10.0f), 0, 0.5f);

        // ================= sokak: lambalar, araçlar, komşu evler =================
        foreach (float x in new[] { -13f, 3.5f, 20f })
        {
            Koy("polyhaven/street_lamp_01/street_lamp_01_2k.gltf", new Vector3(x, 0.1f, -7.0f), 0, 3.9f, yukseklik: true);
            var sl = Isik("SokakLambasi", LightType.Spot, new Vector3(x, 3.75f, -7.2f), new Vector3(90, 0, 0), 4200, 2100, 16, x == 3.5f);
            sl.spotAngle = 120; sl.innerSpotAngle = 60;
        }
        Koy("polyhaven/fire_hydrant/fire_hydrant_2k.gltf", new Vector3(-3.5f, 0.1f, -6.7f), 0, 0.7f, yukseklik: true);
        Koy("polyhaven/utility_box_01/utility_box_01_2k.gltf", new Vector3(13.2f, 0.1f, -6.6f), 0, 1.2f, yukseklik: true);
        // polis araçları (baskın ekibi sokağa yanaşmış; tepe lambaları çakıyor)
        var araclar = new GameObject("PolisAraclari").transform; araclar.SetParent(esya, false);
        void Cakar(GameObject arac, float h)
        {
            if (!arac) return; var b = Sinir(arac); var c = new Vector3(b.center.x, b.min.y + h, b.center.z);
            var r = Isik("Cakar_K", LightType.Point, c + arac.transform.right * 0.4f, Vector3.zero, 2600, 6500, 14, false, new Color(1f, 0.05f, 0.03f));
            var m = Isik("Cakar_M", LightType.Point, c - arac.transform.right * 0.4f, Vector3.zero, 3200, 6500, 14, false, new Color(0.08f, 0.2f, 1f));
            var cl = arac.AddComponent<CakarLamba>(); cl.kirmizi = new[] { r }; cl.mavi = new[] { m }; cl.hiz = 0.9f + Random.value * 0.3f;
        }
        Cakar(Koy("arac/polis_arabasi/polis_arabasi.glb", new Vector3(-6.5f, -0.05f, -12.2f), 90, 5.0f, eb: araclar), 1.65f);
        Cakar(Koy("arac/polis_arabasi/polis_arabasi.glb", new Vector3(-13.5f, -0.05f, -12.8f), 75, 5.0f, eb: araclar), 1.65f);
        var bearcat = Koy("arac/bearcat_g3/bearcat_g3.glb", new Vector3(7.5f, -0.05f, -12.0f), -90, 6.4f, eb: araclar);
        Koy("arac/swat_minibus/swat_minibus.glb", new Vector3(17.0f, -0.05f, -12.4f), -90, 6.4f, eb: araclar);
        if (bearcat) { var p = Isik("BearCat_Projektor", LightType.Spot, new Vector3(5.0f, 2.9f, -11.0f), Vector3.zero, 9000, 5600, 30, true); p.transform.LookAt(new Vector3(0, 1.5f, -0.5f)); p.spotAngle = 34; p.innerSpotAngle = 14; }
        // komşu evler (sokağı çerçeveler): loş ya da karanlık pencereler
        void Komsu(string ad, float x0, float z0, float x1, float z1, float h, int tohum)
        {
            K(ad, x0, -0.05f, z0, x1, h, z1, (tohum % 2 == 0) ? tugla : disSiva);
            K(ad + "_Cati", x0 - 0.3f, h, z0 - 0.3f, x1 + 0.3f, h + 0.25f, z1 + 0.3f, cati);
            var r = new System.Random(tohum);
            bool guney = z0 < -15f;   // sokağın karşısı: cephe kuzeye bakar
            float cz = guney ? z1 + 0.01f : z0 - 0.01f;
            for (float x = x0 + 1.2f; x < x1 - 1.2f; x += 2.6f)
                for (int k = 0; k < (h > 4 ? 2 : 1); k++)
                {
                    float y = 1.0f + k * 2.8f; var m = r.NextDouble() < 0.18 ? pencereSicak : pencereKoyu;
                    K(ad + "_Pencere", x, y, guney ? cz : cz - 0.02f, x + 1.1f, y + 1.2f, guney ? cz + 0.02f : cz, m, esya, false);
                }
        }
        Komsu("Komsu_B", -22, -1, -10, 11, 5.6f, 1);
        Komsu("Komsu_D", 16.5f, -1, 28, 10, 5.4f, 2);
        Komsu("Karsi_1", -24, -32, -9, -21, 5.8f, 3);
        Komsu("Karsi_2", -6, -31, 8, -21, 3.2f, 4);
        Komsu("Karsi_3", 11, -32, 27, -21, 6.0f, 5);
        Komsu("Arka_1", -20, 29, 0, 38, 5.5f, 6);
        Komsu("Arka_2", 3, 29, 22, 38, 5.5f, 7);
        // arka sokakta tek lamba
        var al = Isik("ArkaSokakLambasi", LightType.Spot, new Vector3(-6f, 3.6f, 25.5f), new Vector3(90, 0, 0), 2200, 2100, 13);
        al.spotAngle = 110;

        // ================= iç ışıklar (çoğu oda karanlık) =================
        var tv = Isik("TV_Isigi", LightType.Point, new Vector3(-2.0f, 0.85f, 5.2f), Vector3.zero, 160, 9000, 6, true, new Color(0.6f, 0.75f, 1f));
        var tvT = tv.gameObject.AddComponent<FloresanTitreme>(); tvT.isik = tv; tvT.bozukluk = 0.12f;
        var masa = Isik("Paketleme_Lamba", LightType.Point, new Vector3(3.0f, 1.55f, 3.4f), Vector3.zero, 420, 2700, 7, true);
        var flo = Isik("Mutfak_Floresan", LightType.Point, new Vector3(-2.0f, 2.5f, 8.2f), Vector3.zero, 1600, 4300, 9, true);
        var tup = K("Mutfak_Tup", -2.6f, 2.63f, 8.15f, -1.4f, 2.68f, 8.25f, floresanAcik, esya, false);
        var ft = flo.gameObject.AddComponent<FloresanTitreme>(); ft.isik = flo; ft.tup = tup.GetComponent<Renderer>(); ft.acik = floresanAcik; ft.kapali = floresanKapali; ft.bozukluk = 0.65f;
        var lamba = Isik("Lab_KirmiziLamba", LightType.Point, new Vector3(3.0f, TAVAN2 - 0.3f, 3.0f), Vector3.zero, 480, 2000, 7, true, new Color(1f, 0.12f, 0.05f));
        Isik("Yatak_Abajur", LightType.Point, new Vector3(-1.7f, u + 1.15f, 0.6f), Vector3.zero, 90, 2400, 4.5f);
        Isik("Cocuk_GeceLambasi", LightType.Point, new Vector3(-2.0f, u + 0.35f, 10.1f), Vector3.zero, 25, 6500, 3, false, new Color(0.55f, 0.75f, 1f));
        Isik("Veranda_Lamba", LightType.Point, new Vector3(0, 2.45f, -0.55f), Vector3.zero, 650, 2900, 8, true);
        var proj = Isik("Bahce_Projektor", LightType.Spot, new Vector3(8.0f, 2.75f, 10.95f), new Vector3(35, 0, 0), 3800, 5200, 20, true);
        proj.spotAngle = 95; proj.innerSpotAngle = 50;
        Isik("Kulube_Ampul", LightType.Point, new Vector3(8.2f, 2.1f, 19.5f), Vector3.zero, 120, 2500, 4);
        // garaj sigorta panosu: kesilirse evin bütün iç ışıkları söner
        var pano = K("SigortaPanosu", 5.13f, 1.25f, 7.0f, 5.25f, 1.85f, 7.45f, metal);
        var sp = pano.AddComponent<SigortaPanosu>();
        sp.isiklar = new[] { tv, masa, flo, lamba }.Concat(isik.GetComponentsInChildren<Light>().Where(l => l.name.StartsWith("Yatak_") || l.name.StartsWith("Cocuk_") || l.name.StartsWith("Veranda_") || l.name.StartsWith("Bahce_"))).ToArray();
        sp.isiyanlar = new[] { tup.GetComponent<Renderer>(), GameObject.Find("TV_Ekran").GetComponent<Renderer>() }; sp.sonukMalzeme = floresanKapali;

        // ================= ay + gece gökyüzü =================
        var ay = new GameObject("Ay").AddComponent<Light>(); ay.gameObject.AddComponent<HDAdditionalLightData>(); ay.transform.SetParent(isik);
        ay.type = LightType.Directional; ay.lightUnit = LightUnit.Lux; ay.intensity = 0.35f; ay.useColorTemperature = true; ay.colorTemperature = 7800; ay.color = Color.white;
        ay.shadows = LightShadows.Soft; ay.transform.rotation = Quaternion.Euler(38f, 145f, 0f);
        var ahd = ay.GetComponent<HDAdditionalLightData>(); ahd.shadowResolution.useOverride = true; ahd.shadowResolution.@override = 1024; ahd.angularDiameter = 0.5f;

        if (!File.Exists(PROFIL)) AssetDatabase.CopyAsset(KOK + "/Settings/BodycamProfil.asset", PROFIL);
        var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PROFIL);
        string hy = KOK + "/Hazir/HDRI/satara_night_no_lamps_2k.exr";
        AssetDatabase.ImportAsset(hy);
        var ti = (TextureImporter)AssetImporter.GetAtPath(hy);
        if (ti != null && ti.textureShape != TextureImporterShape.TextureCube) { ti.textureShape = TextureImporterShape.TextureCube; ti.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap; ti.SaveAndReimport(); }
        var sky = IsikGercekci.Bilesen<HDRISky>(prof);
        sky.hdriSky.Override(AssetDatabase.LoadAssetAtPath<Cubemap>(hy)); sky.exposure.Override(0f); sky.multiplier.Override(1f); sky.rotation.Override(40f);
        var ve = IsikGercekci.Bilesen<VisualEnvironment>(prof); ve.skyType.Override((int)SkyType.HDRI); ve.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
        if (prof.TryGet<GradientSky>(out var gs)) gs.active = false;
        var sis = IsikGercekci.Bilesen<Fog>(prof); sis.enabled.Override(true); sis.enableVolumetricFog.Override(true); sis.meanFreePath.Override(70f);
        sis.albedo.Override(new Color(0.75f, 0.78f, 0.85f)); sis.anisotropy.Override(0.6f); sis.baseHeight.Override(0f); sis.maximumHeight.Override(12f);
        EditorUtility.SetDirty(prof); AssetDatabase.SaveAssets();
        IsikGercekci.DisMekan = false;

        var oyuncu = A.OyuncuKur(OyuncuBas, 0, PROFIL);
        oyuncu.AddComponent<OyuncuItici>();
        var engel = oyuncu.AddComponent<UnityEngine.AI.NavMeshObstacle>(); engel.shape = UnityEngine.AI.NavMeshObstacleShape.Capsule; engel.radius = 0.35f; engel.height = 1.8f; engel.center = new Vector3(0, 0.9f, 0); engel.carving = false;
        var fener = GameObject.Find("Fener"); if (fener) fener.GetComponent<Light>().enabled = false;

        // ================= görev noktaları =================
        // şüpheliler (9 noktadan 3–5'i): salon, paketleme masası, mutfak, laboratuvar, yatak odası dolabı, garaj, kulübe, bahçede sigara, arka oda
        N(SupheliN, -3.4f, 0, 2.8f, 150); N(SupheliN, 3.1f, 0, 2.3f, 0); N(SupheliN, -0.8f, 0, 8.8f, 200); N(SupheliN, 2.6f, u, 1.0f, -30);
        N(SupheliN, -4.3f, u, 5.3f, 120); N(SupheliN, 8.6f, 0, 6.8f, 220); N(SupheliN, 8.3f, 0, 19.6f, 180); N(SupheliN, 1.8f, 0, 15.5f, 200); N(SupheliN, 2.4f, u, 9.4f, 200);
        // siviller (6 noktadan 2–3'ü): yatak odası, banyo, çocuk odası, çamaşır, salon koltuğu, arka oda
        N(SivilN, -2.9f, u, 3.6f, 90); N(SivilN, 2.4f, u, 7.2f, 0); N(SivilN, -3.4f, u, 9.6f, 160); N(SivilN, 2.6f, 0, 9.0f, 270); N(SivilN, -4.2f, 0, 1.4f, 60); N(SivilN, 0.6f, u, 9.6f, 180);
        // deliller (her nokta %60)
        N(DelilN, -4.5f, u + 0.55f, 0.6f, 0); N(DelilN, 3.6f, 0.95f, 4.0f, 30); N(DelilN, 0.7f, 0.92f, 10.0f, 0); N(DelilN, 10.8f, 0.8f, 8.6f, 90); N(DelilN, -2.4f, 0.96f, 8.0f, 0); N(DelilN, 3.5f, u + 0.02f, 7.6f, 0);
        // ekip: oyuncunun arkasında, sokakta
        N(EkipN, -1.2f, 0, -11.8f, 0); N(EkipN, 1.2f, 0, -11.8f, 0); N(EkipN, 0, 0, -13.0f, 0);

        Directory.CreateDirectory(KOK + "/Scenes");
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), SAHNE);
        Debug.Log($"BASKIN harita kuruldu kapı={kapilar.Count}");
        return new AvluKurucu.Bilgi
        {
            sinir = new Bounds(new Vector3(3, 2, 4), new Vector3(60, 12, 56)),
            dog0 = new[] { OyuncuBas }, dog1 = new[] { new Vector3(0, 0, 8) }, yon0 = 0, yon1 = 180,
            rota0 = new Vector3[0][], rota1 = new Vector3[0][],
            kapilar = kapilar.ToArray(),
        };
    }

    // =====================================================================
    // Görev kurulumu (OyunKur.Kur içinden, oyuncu/silah/ses kurulduktan sonra): yol ağı, kapılar, şablonlar, BaskinGorevi.
    public static BaskinGorevi GorevKur(GameObject oyuncu, Material alev, AvluKurucu.Bilgi hb)
    {
        TakimKur.AnimHazirla();
        var veri = TakimKur.NavMeshPisir(oyuncu, hb.sinir);
        TaktikKur.Kur(oyuncu, null, hb, veri);   // kapılar + fırlatılabilirler (yol ağından sonra: kapı kanatları ağı kesmesin)
        if (!oyuncu.GetComponent<OyuncuHedef>()) oyuncu.AddComponent<OyuncuHedef>();

        var sab = new GameObject("BaskinSablonlari").transform;
        var klipler = TakimKur.AskerKlipleri();
        var sesler = new[] { "tufek_seri_0", "tufek_seri_1", "tufek_0" }.Select(n => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Bodycam/Ses/Gercek/{n}.wav")).Where(c => c).ToArray();
        var kovan = GameObject.Find("KovanSablon");
        var supRota = SupheliN.Select(s => s.p).ToArray();

        // ---- SWAT ekibi şablonu ----
        var polis = SwatOperator("Siyah", sab);   // kullanıcının SWAT Operator modeli (depo dışı); yoksa eski SWAT modeli
        if (!polis) { polis = TakimKur.Olustur("SWAT", new Vector3(0, -50, 0), 0, 0, "SWAT_Sablon"); TakimKur.SilahGizle(polis, "SWAT"); }
        polis.transform.SetParent(sab, true); Asker.RagdollKur(polis);
        {
            var a = polis.AddComponent<Asker>(); a.takim = 0; a.klipler = klipler; a.ad = "SWAT";
            var (tf, nb) = TakimKur.Tufek("M4A1", 0.84f); tf.SetParent(polis.transform, true); a.silah = tf; a.namluBoyu = nb;
            Ajan(polis, 2.4f, 50);
            var b = polis.AddComponent<Bot>(); b.rota = new[] { OyuncuBas }; b.atisSesleri = sesler; b.alevMalzeme = alev; b.kovanOrnegi = kovan; b.tepki = 0.3f; b.cesur = true;
        }
        polis.SetActive(false);

        // ---- şüpheli ve sivil şablonları: NpcKurucu varsa (Rocketbox yüz ifadeli avatarlar) onu, yoksa yerleşik Rocketbox modellerini kullan ----
        var supheliler = new List<GameObject>(); var siviller = new List<GameObject>();
        var npc = System.Type.GetType("NpcKurucu, Assembly-CSharp-Editor");
        if (npc != null)
        {
            var ms = npc.GetMethod("SupheliSablonu"); var mc = npc.GetMethod("SivilSablonu"); var ml = npc.GetMethod("Avatarlar");
            string[] avatarlar = ml != null ? (string[])ml.Invoke(null, null) : null;
            if (ms != null && mc != null && avatarlar != null && avatarlar.Length > 0)
            {
                for (int i = 0; i < 4; i++) { var g = ms.Invoke(null, new object[] { avatarlar[i % avatarlar.Length], (SupheliDavranis.Arketip)(i % 5), i }) as GameObject; if (g) supheliler.Add(Sahnele(g, sab)); }
                for (int i = 0; i < 4; i++) { var g = mc.Invoke(null, new object[] { avatarlar[(i + 4) % avatarlar.Length], (Sivil.Tip)(i % 5), i }) as GameObject; if (g) siviller.Add(Sahnele(g, sab)); }
            }
        }
        if (supheliler.Count == 0)
        {
            var modeller = new[] { ("Male_Adult_07", "m013"), ("Male_Adult_08", "m014"), ("Male_Adult_05", "m009") };
            foreach (var (m, o) in modeller) supheliler.Add(SupheliYedek(m, o, sab, klipler, sesler, alev, kovan, supRota));
            foreach (var (m, o) in modeller) siviller.Add(SivilYedek(m, o, sab));
        }
        foreach (var g in supheliler.Concat(siviller)) foreach (var b in g.GetComponentsInChildren<Bot>(true)) { b.atisSesleri = sesler; b.alevMalzeme = alev; b.kovanOrnegi = kovan; if (b.rota == null || b.rota.Length == 0) b.rota = supRota; }

        // ---- delil şablonları ----
        var deliller = new List<GameObject>
        {
            Delil("Delil_Telefon", "Şüphelinin telefonu", new Vector3(0.075f, 0.012f, 0.155f), Renk("Baskin_Telefon", new Color(0.04f, 0.04f, 0.05f), 0.85f, 0.3f), sab),
            Delil("Delil_Para", "Para destesi", new Vector3(0.16f, 0.05f, 0.075f), Renk("Baskin_Para", new Color(0.35f, 0.45f, 0.3f), 0.25f), sab),
            Delil("Delil_Defter", "Hesap defteri", new Vector3(0.15f, 0.025f, 0.21f), Renk("Baskin_Defter", new Color(0.35f, 0.08f, 0.06f), 0.3f), sab),
            Delil("Delil_Numune", "Uyuşturucu numunesi", new Vector3(0.12f, 0.06f, 0.09f), Renk("Baskin_Paket", new Color(0.92f, 0.92f, 0.9f), 0.2f), sab),
        };

        // ---- noktalar ----
        Transform[] Noktalar(string ad, List<(Vector3 p, float yon)> l) => l.Select((x, i) =>
        {
            var t = new GameObject($"{ad}_{i}").transform; t.SetParent(nokta ? nokta : sab.parent, false);
            t.SetPositionAndRotation(x.p, Quaternion.Euler(0, x.yon, 0)); return t;
        }).ToArray();
        if (!nokta) nokta = new GameObject("BaskinNoktalari").transform;
        var gorev = new GameObject("BaskinGorevi").AddComponent<BaskinGorevi>();
        gorev.supheliNoktalari = Noktalar("SupheliNokta", SupheliN); gorev.sivilNoktalari = Noktalar("SivilNokta", SivilN);
        gorev.delilNoktalari = Noktalar("DelilNokta", DelilN); gorev.ekipNoktalari = Noktalar("EkipNokta", EkipN);
        gorev.supheliSablonlari = supheliler.ToArray(); gorev.sivilSablonlari = siviller.ToArray(); gorev.delilSablonlari = deliller.ToArray();
        gorev.polisSablonu = polis;
        var ob = new GameObject("OyuncuBaslangic").transform; ob.SetParent(nokta, false); ob.SetPositionAndRotation(OyuncuBas, Quaternion.identity); gorev.oyuncuBaslangic = ob;
        gorev.gece = true;
        // ---- giriş sinematiği: helikopter projektörü, sokağa giren zırhlı araç, kapıya yaklaşma ----
        var sin = gorev.gameObject.AddComponent<GirisSinematigi>();
        var bc = GameObject.Find("bearcat_g3");
        if (bc) { sin.arac = bc.transform; sin.aracSon = bc.transform.position; sin.aracBas = bc.transform.position + new Vector3(30f, 0, 0); }
        var heli = Koy("arac/md500/md500.glb", new Vector3(0, 24, 5), 0, 8.0f, carpis: false, eb: gorev.transform);
        if (heli)
        {
            sin.heli = heli.transform; foreach (var t in heli.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
            var hl = Isik("Heli_Projektor", LightType.Spot, new Vector3(0, 23, 5), new Vector3(90, 0, 0), 60000, 6000, 60, true);
            hl.transform.SetParent(gorev.transform, true); hl.spotAngle = 14; hl.innerSpotAngle = 6; hl.GetComponent<HDAdditionalLightData>().volumetricDimmer = 1.5f;
            sin.heliIsik = hl; heli.SetActive(false);
        }
        GirisSinematigi.Anahtar Ak(float t, Vector3 p, Vector3 b, float fov, bool kes = false) => new GirisSinematigi.Anahtar { t = t, konum = p, bakis = b, fov = fov, kesme = kes };
        sin.anahtarlar = new[]
        {
            Ak(0f, new Vector3(-22, 26, -20), new Vector3(0, 0, 5), 38), Ak(4.0f, new Vector3(-8, 22, -26), new Vector3(1, 0, 4), 34),
            Ak(4.0f, new Vector3(-3.5f, 1.1f, -15.5f), new Vector3(14, 1.2f, -12), 46, true), Ak(9.2f, new Vector3(-2.5f, 1.2f, -15.0f), new Vector3(7, 1.4f, -12), 40),
            Ak(9.2f, new Vector3(0.3f, 1.65f, -9.5f), new Vector3(0, 1.5f, 0), 52, true), Ak(14f, new Vector3(0.1f, 1.6f, -4.2f), new Vector3(0, 1.4f, 0), 48),
        };
        sin.heliSes = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Fab/Ses/Ortam/City/Ambience_Downtown_1.wav");
        gorev.sinematik = sin;
        // pozlama: gece dış mekân — karanlık karanlık kalsın (gece görüşü kendi kazancını uygular)
        var hacim = Object.FindObjectsByType<Volume>(FindObjectsSortMode.None).FirstOrDefault(v => v.isGlobal);
        if (hacim && hacim.sharedProfile.TryGet<Exposure>(out var poz))
        {
            poz.mode.Override(ExposureMode.Automatic); poz.limitMin.Override(-1.2f); poz.limitMax.Override(9f); poz.compensation.Override(-0.4f);
            EditorUtility.SetDirty(hacim.sharedProfile); AssetDatabase.SaveAssets();
        }
        Debug.Log($"BASKIN görev kuruldu şüpheli şablon={supheliler.Count} sivil şablon={siviller.Count} delil={deliller.Count} nokta ş={SupheliN.Count} s={SivilN.Count} d={DelilN.Count}");
        return gorev;
    }

    /// <summary>SWAT Operator (CGTrader, Mixamo iskeleti): Humanoid içe aktarım, HDRP Lit malzemeleri (BaseColor/Normal/MaskMap, kask ışıması), 1,80 m boy.</summary>
    public static GameObject SwatOperator(string desen, Transform eb)
    {
        const string D = "Assets/Fab/SWATOperator/Karakter";
        string fbx = $"{D}/SWAT_Operator.fbx";
        var mi = AssetImporter.GetAtPath(fbx) as ModelImporter; if (mi == null) { Debug.LogWarning("SWAT Operator modeli yok, eski SWAT kullanılıyor"); return null; }
        bool d = false;
        if (mi.animationType != ModelImporterAnimationType.Human) { mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; d = true; }
        if (mi.importAnimation) { mi.importAnimation = false; d = true; }
        if (mi.importCameras || mi.importLights) { mi.importCameras = false; mi.importLights = false; d = true; }
        if (d) mi.SaveAndReimport();
        Texture2D T(string ad, bool normal = false, bool dogrusal = false)
        {
            string y = $"{D}/Dokular/{desen}/{ad}.png"; var imp = AssetImporter.GetAtPath(y) as TextureImporter; if (imp == null) return null;
            bool c = false;
            if (normal && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; c = true; }
            if (dogrusal && imp.sRGBTexture) { imp.sRGBTexture = false; c = true; }
            if (c) imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(y);
        }
        Material M(string parca)
        {
            string y = $"{D}/M_SWATOp_{desen}_{parca}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(y);
            if (!m) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, y); }
            m.SetTexture("_BaseColorMap", T(parca + "_BaseColor")); m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_NormalMap", T(parca + "_Normal", true)); m.SetFloat("_NormalScale", 1f);
            var mask = T(parca + "_MaskMap", false, true); m.SetTexture("_MaskMap", mask);
            if (mask) { m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 1); m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", 1); m.SetFloat("_AORemapMin", 0); m.SetFloat("_AORemapMax", 1); }
            var em = T(parca + "_Emissive");
            if (em) { m.SetTexture("_EmissiveColorMap", em); m.SetColor("_EmissiveColorLDR", Color.white); m.SetFloat("_EmissiveIntensity", 2f); m.SetFloat("_UseEmissiveIntensity", 1f); m.SetColor("_EmissiveColor", Color.white * 2f); }
            HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
        }
        Material govde = M("Body"), kask = M("HeadGear");
        var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
        PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        g.name = "SWATOp_Sablon"; g.transform.SetParent(eb, false); g.transform.position = new Vector3(0, -50, 0);
        foreach (var r in g.GetComponentsInChildren<Renderer>())
        {
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++) { string n = ms[i] ? ms[i].name.ToLowerInvariant() : ""; ms[i] = n.Contains("head") || n.Contains("gear") ? kask : govde; }
            r.sharedMaterials = ms; r.shadowCastingMode = ShadowCastingMode.On; if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = false;
        }
        var an = g.GetComponent<Animator>() ?? g.AddComponent<Animator>();
        if (an.avatar == null) foreach (var o in AssetDatabase.LoadAllAssetsAtPath(fbx)) if (o is Avatar av) an.avatar = av;
        an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.runtimeAnimatorController = null;
        var kafa = an.GetBoneTransform(HumanBodyBones.Head);
        if (kafa) { float h = kafa.position.y - g.transform.position.y; if (h > 0.3f) g.transform.localScale *= 1.68f / h; }
        else Debug.LogError("HATA SWAT Operator avatarı kafa kemiği yok (Humanoid eşleşmedi)");
        return g;
    }

    static GameObject Sahnele(GameObject g, Transform eb)
    {
        if (PrefabUtility.IsPartOfPrefabAsset(g)) { g = (GameObject)PrefabUtility.InstantiatePrefab(g); }
        g.transform.SetParent(eb, true); g.SetActive(false); return g;
    }

    static void Ajan(GameObject g, float hiz, int oncelik)
    {
        var ag = g.AddComponent<UnityEngine.AI.NavMeshAgent>(); ag.radius = 0.3f; ag.height = 1.8f; ag.speed = hiz; ag.angularSpeed = 300; ag.acceleration = 9; ag.stoppingDistance = 0.4f; ag.autoBraking = true;
        ag.avoidancePriority = oncelik; ag.enabled = false;
    }

    /// <summary>Rocketbox avatarı (yüz kemikli, sansürsüz yüz) + sahne malzemeleri + ragdoll.</summary>
    static GameObject Rocketbox(string model, string onek, string ad, Transform eb)
    {
        const string RB = "Assets/Bodycam/Hazir/Rocketbox";
        string fbxYol = $"{RB}/{model}/{model}.fbx";
        AnimasyonKur.Hazirla(); AnimasyonKur.Humanoid(fbxYol, false);
        var op = (TextureImporter)AssetImporter.GetAtPath($"{RB}/{model}/Textures/{onek}_opacity_color.png");
        if (op != null && !op.alphaIsTransparency) { op.alphaIsTransparency = true; op.SaveAndReimport(); }
        Material govde = SupheliKur.Mat($"M_{model}_Govde", $"{onek}_body_color.png", false, model), bas = SupheliKur.Mat($"M_{model}_Bas", $"{onek}_head_color.png", false, model),
                 sac = SupheliKur.Mat($"M_{model}_Opaklik", $"{onek}_opacity_color.png", true, model);
        var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbxYol));
        PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        g.name = ad; g.transform.SetParent(eb, false); g.transform.position = new Vector3(0, -50, 0);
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
        return g;
    }

    static GameObject SupheliYedek(string model, string onek, Transform eb, AnimationClip[] klipler, AudioClip[] sesler, Material alev, GameObject kovan, Vector3[] rota)
    {
        var g = Rocketbox(model, onek, "Supheli_" + model, eb);
        var a = g.AddComponent<Asker>(); a.takim = 1; a.klipler = klipler; a.ad = "Şüpheli";
        var (tf, nb) = TakimKur.Tufek("AKM", 0.88f); tf.SetParent(g.transform, true); a.silah = tf; a.namluBoyu = nb;
        Ajan(g, 2.2f, 45);
        var b = g.AddComponent<Bot>(); b.rota = rota; b.atisSesleri = sesler; b.alevMalzeme = alev; b.kovanOrnegi = kovan; b.tepki = 0.55f; b.cesur = false;
        g.AddComponent<Uyum>(); g.AddComponent<Yuz>(); g.AddComponent<SupheliDavranis>();
        g.SetActive(false); return g;
    }

    static GameObject SivilYedek(string model, string onek, Transform eb)
    {
        var g = Rocketbox(model, onek, "Sivil_" + model, eb);
        Ajan(g, 2.6f, 60); g.GetComponent<UnityEngine.AI.NavMeshAgent>().stoppingDistance = 0.8f;
        g.AddComponent<Uyum>(); g.AddComponent<Yuz>();
        var s = g.AddComponent<Sivil>();
        AnimationClip C(string n) { var c = AnimasyonKur.Klip(n); if (!c) Debug.LogError("HATA sivil klibi yok " + n); return c; }
        s.animasyonlar = new[]
        {
            new Sivil.RolKlip { rol = Sivil.Rol.Bekle, klipler = new[] { C("Idle_Loop") } },
            new Sivil.RolKlip { rol = Sivil.Rol.Yuru, klipler = new[] { C("Walk_Loop") } },
            new Sivil.RolKlip { rol = Sivil.Rol.Kos, klipler = new[] { C("Jog_Fwd_Loop") } },
            new Sivil.RolKlip { rol = Sivil.Rol.Sin, klipler = new[] { C("Crouch_Idle_Loop") } },
            new Sivil.RolKlip { rol = Sivil.Rol.Vurulma, klipler = new[] { C("Hit_Chest") } },
        };
        g.SetActive(false); return g;
    }

    static GameObject Delil(string ad, string etiket, Vector3 boy, Material m, Transform eb)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = ad; g.transform.SetParent(eb, false);
        g.transform.localScale = boy; g.GetComponent<Renderer>().sharedMaterial = m;
        var c = g.GetComponent<BoxCollider>(); c.isTrigger = true;
        // modelin tabanı noktada dursun: kutu yarı boyu kadar yukarıda — alt nesne
        var kok = new GameObject(ad); kok.transform.SetParent(eb, false); g.transform.SetParent(kok.transform, false); g.transform.localPosition = new Vector3(0, boy.y / 2, 0); g.name = "Model";
        kok.AddComponent<global::Delil>().ad = etiket;
        kok.SetActive(false); return kok;
    }

    // ---------------- görsel denetim: haritayı kurup bakış noktalarından kare yakalar (Logs/baskin_harita) ----------------
    public static void KurVeGoruntule() { OyunKur.KurBaskin(); Goruntule(); }
    public static void Goruntule()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != SAHNE) EditorSceneManager.OpenScene(SAHNE, OpenSceneMode.Single);
        ShaderUtil.allowAsyncCompilation = false;
        Directory.CreateDirectory("Logs/baskin_harita");
        var sb = GameObject.Find("BaskinSablonlari"); if (sb) sb.SetActive(false);
        var oy = GameObject.Find("Oyuncu"); var oyKam = oy ? oy.GetComponentInChildren<Camera>() : null; if (oyKam) oyKam.enabled = false;
        var g = new GameObject("DenetimKamera"); var kam = g.AddComponent<Camera>(); kam.fieldOfView = 70; kam.nearClipPlane = 0.05f;
        g.AddComponent<HDAdditionalCameraData>();
        var lamba = new GameObject("DenetimLamba").AddComponent<Light>(); lamba.gameObject.AddComponent<HDAdditionalLightData>(); lamba.transform.SetParent(g.transform, false);
        lamba.type = LightType.Point; lamba.lightUnit = LightUnit.Lumen; lamba.intensity = 2500; lamba.range = 25; lamba.shadows = LightShadows.None;
        var bak = new (string ad, Vector3 p, Vector3 h)[]
        {
            ("01_sokak", new Vector3(-11, 6, -19), new Vector3(2, 2, 3)), ("02_on_cephe", new Vector3(0.4f, 1.7f, -10.5f), new Vector3(0, 1.8f, 0)),
            ("03_hol", new Vector3(-0.6f, 1.6f, 0.5f), new Vector3(-0.2f, 1.4f, 6)), ("04_salon", new Vector3(-1.5f, 1.6f, 0.5f), new Vector3(-4, 0.8f, 5)),
            ("05_mutfak", new Vector3(0.7f, 1.6f, 6.8f), new Vector3(-4, 1, 9.5f)), ("06_paketleme", new Vector3(1.6f, 1.6f, 0.6f), new Vector3(4, 0.8f, 5)),
            ("07_ust_koridor", new Vector3(-0.6f, 4.5f, 0.6f), new Vector3(-0.4f, 4.2f, 8)), ("08_lab", new Vector3(1.6f, 4.5f, 5.7f), new Vector3(4, 3.4f, 1)),
            ("09_garaj", new Vector3(5.8f, 1.6f, 9.8f), new Vector3(10, 0.8f, 5)), ("10_bahce", new Vector3(0, 1.7f, 21.5f), new Vector3(2, 1.6f, 10)),
            ("11_ustten", new Vector3(3, 32, -6), new Vector3(3, 0, 6)), ("12_merdiven", new Vector3(0.6f, 0.4f, 0.3f), new Vector3(0.6f, 3.2f, 5.5f)),
            ("13_yatak", new Vector3(-1.6f, 4.4f, 4.6f), new Vector3(-4, 3.2f, 1)), ("14_cocuk", new Vector3(-1.6f, 4.4f, 6.6f), new Vector3(-4.5f, 3.2f, 10)),
        };
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32); kam.targetTexture = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        foreach (var (ad, p, h) in bak)
            foreach (bool lambali in new[] { false, true })
            {
                kam.transform.position = p; kam.transform.LookAt(h); lamba.enabled = lambali;
                for (int i = 0; i < 20; i++) kam.Render();
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply(); RenderTexture.active = null;
                File.WriteAllBytes($"Logs/baskin_harita/{ad}{(lambali ? "_lamba" : "")}.png", tex.EncodeToPNG());
            }
        Object.DestroyImmediate(g); if (oyKam) oyKam.enabled = true; if (sb) sb.SetActive(true);
        Debug.Log("TAMAM baskın görüntü " + bak.Length);
    }
}
