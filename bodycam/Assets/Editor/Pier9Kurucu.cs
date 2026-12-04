using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using A = AtolyeKurucu;

// VANTA — Pier 9 (VANTA karargâhı, eski gümrük binası). Bölüm 1 açılışı (gezilir) ve Bölüm 4A (karanlıkta basılır).
// Tasarım: research_notes/Hikaye/10 Harita Tasarimi - Prolog ve Pier 9.md
// Koordinat: +X doğu, +Z kuzey (liman kuzeyde). Bina 40 × 24 m, 3 kat (kat yüksekliği 4,2 m), kuzeyinde rıhtım.
// Zemin: lobi/gümrük salonu (x 0–24) · garaj (x 24–40, z 0–14) · cephanelik (x 24–34, z 14–24) · merdiven (x 34–40, z 14–24)
// 1. kat: brifing (x 0–14, z 12–24) · ofisler (x 14–26) · soyunma (x 26–34) · koridor (z 9–12) · mutfak/dinlenme (x 0–14, z 0–9) · arşiv (x 14–34, z 0–9)
// 2. kat: operasyon merkezi (x 0–20, z 9–24) · Kenan'ın ofisi (x 20–30, z 12–24) · sunucu odası (x 20–34, z 0–9) · koridor
public static class Pier9Kurucu
{
    const string KOK = "Assets/Bodycam", FAB = "Assets/Fab/Vanta/pier9/", ESKI = "Assets/Fab/Baskin/";
    public const string SAHNE = "Assets/Vanta/Scenes/Pier9.unity", PROFIL = KOK + "/Settings/VantaProfil.asset";
    const float KH = 4.2f, DK = 0.35f, IK = 0.15f, W = 40f, D = 24f;
    static Transform esya, isik;
    static readonly List<string> eksik = new List<string>();

    static Material Mat(string ad, float olcek, Color? ton = null) => Malzemeler.Al(ad, olcek, true, ton);
    static Material Renk(string ad, Color c, float puruz = 0.4f, float metal = 0f, Color? isima = null)
    {
        string yol = $"{KOK}/Malzemeler/Vanta_{ad}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (!m) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, yol); }
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", puruz); m.SetFloat("_Metallic", metal);
        if (isima.HasValue) { m.SetColor("_EmissiveColor", isima.Value); m.EnableKeyword("_EMISSIVE_COLOR_MAP"); m.SetFloat("_UseEmissiveIntensity", 0f); }
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
    }
    static GameObject K(string ad, float x0, float y0, float z0, float x1, float y1, float z1, Material m, bool carpis = true)
    {
        var g = A.Kutu(ad, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), m, A.kok);
        if (!carpis) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }
    static A.Bosluk Kapi(float bas, float y0, float gen = 1.2f, float h = 2.4f) => new A.Bosluk(bas, gen, y0, y0 + h);
    static A.Bosluk Pen(float bas, float y0, float gen = 2.4f, float alt = 1.0f, float ust = 3.6f) => new A.Bosluk(bas, gen, y0 + alt, y0 + ust);

    static Light Isik(string ad, LightType tip, Vector3 p, float lumen, float kelvin, float menzil, bool golge = false, float aci = 0f)
    {
        var l = A.Isik(ad, tip, p, tip == LightType.Spot ? new Vector3(90, 0, 0) : Vector3.zero, lumen, kelvin, menzil, golge);
        l.transform.SetParent(isik, true);
        if (tip == LightType.Spot && aci > 0) { l.spotAngle = aci; l.innerSpotAngle = aci * 0.55f; }
        return l;
    }

    static Bounds Sinir(GameObject g)
    {
        var rs = g.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
        if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.zero);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }
    /// <summary>glTF yerleştir: tabanı p.y'de, yatay merkezi p.xz'de; en uzun yatay kenar (ya da yukseklik ise boy) 'olcu' metre.</summary>
    static GameObject Koy(string yol, Vector3 p, float yon, float olcu, bool yukseklik = false, bool carpis = true)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
        if (!src) { eksik.Add(yol); Debug.LogWarning("PIER9 model yok " + yol); return null; }
        var g = (GameObject)Object.Instantiate(src); g.name = Path.GetFileNameWithoutExtension(yol);
        g.transform.SetParent(esya, true);
        foreach (var l in g.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);
        foreach (var c in g.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c);
        g.transform.rotation = Quaternion.Euler(0, yon, 0) * g.transform.rotation;
        var b0 = Sinir(g); float m = yukseklik ? b0.size.y : Mathf.Max(b0.size.x, b0.size.z);
        if (m > 1e-4f) g.transform.localScale *= olcu / m;
        var b = Sinir(g);
        g.transform.position += new Vector3(p.x - b.center.x, p.y - b.min.y, p.z - b.center.z);
        if (carpis) foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh && !mf.GetComponent<Collider>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
        foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
        return g;
    }
    static GameObject P(string ad, Vector3 p, float yon, float olcu, bool yuk = false, bool carpis = true) => Koy($"{FAB}{ad}/{ad}.glb", p, yon, olcu, yuk, carpis);

    // merdiven: x0–x1 genişlik, z0'dan z1'e yükselen basamaklar, y0'dan y1'e
    static void Merdiven(string ad, float x0, float x1, float z0, float z1, float y0, float y1, Material m)
    {
        int n = Mathf.RoundToInt((y1 - y0) / 0.175f); float dz = (z1 - z0) / n, dy = (y1 - y0) / n;
        for (int i = 0; i < n; i++) K($"{ad}_{i}", x0, y0, z0 + i * dz, x1, y0 + (i + 1) * dy, z0 + (i + 1) * dz, m);
    }

    [MenuItem("VANTA/Pier 9 Kur")]
    public static void Kur()
    {
        ShaderUtil.allowAsyncCompilation = false; eksik.Clear();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        A.M.Clear(); A.MalzemeleriHazirla(); HaritaHazir.kuruldu = false;
        A.kok = new GameObject("Mekan").transform; A.isiklar = new GameObject("Isiklar").transform; A.esyalar = new GameObject("Esyalar").transform;
        esya = A.esyalar; isik = A.isiklar;
        Malzemeler.DokuAyarla(); AssetDatabase.Refresh();

        // ---- malzemeler ----
        Material tugla = Mat("red_brick_03", 0.45f), tuglaIc = Mat("red_brick_03", 0.5f, new Color(0.82f, 0.72f, 0.66f)),
                 beton = Mat("concrete_floor_worn_001", 0.3f), betonDuvar = Mat("concrete_wall_008", 0.4f), siva = Mat("painted_plaster_wall", 0.5f, new Color(0.84f, 0.84f, 0.82f)),
                 parke = Mat("dark_wooden_planks", 0.55f), tahta = Mat("old_planks_02", 0.5f, new Color(0.55f, 0.42f, 0.3f)), tavan = Mat("ceiling_interior", 0.4f),
                 karo = Mat("large_grey_tiles", 0.7f), asfalt = Mat("asphalt_02", 0.22f), sac = Mat("corrugated_iron_02", 0.5f, new Color(0.35f, 0.38f, 0.4f));
        var celik = Renk("Celik", new Color(0.13f, 0.14f, 0.15f), 0.45f, 0.9f);
        var yesilCelik = Renk("YesilKolon", new Color(0.16f, 0.24f, 0.2f), 0.35f, 0.6f);
        var cam = Renk("Cam", new Color(0.05f, 0.07f, 0.09f), 0.95f, 0.2f);
        var cerceve = Renk("Cerceve", new Color(0.08f, 0.09f, 0.1f), 0.5f, 0.8f);
        var ekran = Renk("Ekran", new Color(0.02f, 0.03f, 0.04f), 0.9f, 0f, new Color(0.25f, 0.45f, 0.55f) * 6f);
        var ekranHarita = Renk("EkranHarita", new Color(0.02f, 0.03f, 0.04f), 0.9f, 0f, new Color(0.15f, 0.55f, 0.4f) * 5f);
        var kirmizi = Renk("VantaKirmizi", new Color(0.78f, 0.06f, 0.18f), 0.4f);
        var halı = Renk("Hali", new Color(0.12f, 0.13f, 0.15f), 0.1f);

        float y1 = KH, y2 = 2 * KH, y3 = 3 * KH;

        // ---- dış zemin: rıhtım ve sokak ----
        K("Sokak", -30, -0.3f, -20, 70, 0, 0, asfalt);
        K("Rihtim", -30, -0.3f, D, 70, 0, D + 22, beton);
        K("Deniz", -60, -2.2f, D + 22, 100, -2.0f, D + 140, Renk("Deniz", new Color(0.02f, 0.05f, 0.07f), 0.96f, 0.1f), false);
        K("RihtimKenari", -30, -2.2f, D + 21.6f, 70, 0, D + 22, betonDuvar);

        // ---- döşemeler / tavanlar ----
        K("Zemin_Lobi", 0, -0.1f, 0, 24, 0, D, karo);
        K("Zemin_Garaj", 24, -0.1f, 0, W, 0, D, beton);
        K("Doseme1", 0, y1 - 0.3f, 0, W, y1, D, beton, true);
        K("Doseme1_Parke", 0, y1, 9, 34, y1 + 0.02f, D, parke, false);
        K("Doseme2", 0, y2 - 0.3f, 0, W, y2, D, beton, true);
        K("Doseme2_Hali", 0, y2, 9, 30, y2 + 0.02f, D, halı, false);
        K("Cati", -0.5f, y3, -0.5f, W + 0.5f, y3 + 0.4f, D + 0.5f, sac);
        // merdiven boşluğu: döşemelerde açıklık (x 34–40, z 14–24) — döşemeyi parçalı kur
        foreach (var t in new[] { "Doseme1", "Doseme2" }) { var g = GameObject.Find(t); if (g) Object.DestroyImmediate(g); }
        foreach (var (ad, yy) in new[] { ("Doseme1", y1), ("Doseme2", y2) })
        {
            K(ad + "_A", 0, yy - 0.3f, 0, 34, yy, D, beton);
            K(ad + "_B", 34, yy - 0.3f, 0, W, yy, 14, beton);
        }
        // tavan kirişleri (gümrük salonu: açıkta demir kirişler, ahşap tavan)
        K("Lobi_Tavan", 0, y1 - 0.32f, 0, 24, y1 - 0.3f, D, tahta, false);
        for (float x = 2; x < 24; x += 4) K("Kiris_L" + x, x - 0.15f, y1 - 0.75f, 0, x + 0.15f, y1 - 0.32f, D, celik, false);

        // ---- dış duvarlar (tuğla) ----
        for (int kat = 0; kat < 3; kat++)
        {
            float y0 = kat * KH, yt = y0 + KH;
            var gPen = new List<A.Bosluk>(); for (float x = 1.5f; x < W - 3; x += 4f) gPen.Add(kat == 0 && x > 8 && x < 14 ? Kapi(x, y0, 3.0f, 3.2f) : Pen(x, y0));
            A.Duvar($"DisG_{kat}", 'x', 0, 0, W, y0, yt, tugla, DK, kat == 0 ? gPen.Where(b => b.bas < 22 || b.bas > 38).Append(new A.Bosluk(27, 6, 0, 3.6f)).ToArray() : gPen.ToArray());
            var kPen = new List<A.Bosluk>(); for (float x = 1.5f; x < W - 3; x += 4f) kPen.Add(kat == 0 && x > 26 && x < 32 ? new A.Bosluk(x, 3.4f, y0, y0 + 3.4f) : Pen(x, y0));
            A.Duvar($"DisK_{kat}", 'x', D, 0, W, y0, yt, tugla, DK, kPen.ToArray());
            A.Duvar($"DisB_{kat}", 'z', 0, 0, D, y0, yt, tugla, DK, Pen(3, y0), Pen(9, y0), Pen(15, y0), Pen(20, y0, 2.0f));
            A.Duvar($"DisD_{kat}", 'z', W, 0, D, y0, yt, tugla, DK, Pen(3, y0), Pen(9, y0), Pen(18, y0));
        }
        // pencere camları ve çerçeveler (çarpıştırıcısız)
        foreach (var r in A.kok.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Dis")).ToArray()) { }
        void Cam(char eksen, float sabit, float bas, float gen, float a, float u)
        {
            if (eksen == 'x') { K("Cam", bas, a, sabit - 0.02f, bas + gen, u, sabit + 0.02f, cam, false); K("Kayit", bas + gen / 2 - 0.04f, a, sabit - 0.05f, bas + gen / 2 + 0.04f, u, sabit + 0.05f, cerceve, false); K("KayitY", bas, (a + u) / 2 - 0.04f, sabit - 0.05f, bas + gen, (a + u) / 2 + 0.04f, sabit + 0.05f, cerceve, false); }
            else { K("Cam", sabit - 0.02f, a, bas, sabit + 0.02f, u, bas + gen, cam, false); K("Kayit", sabit - 0.05f, a, bas + gen / 2 - 0.04f, sabit + 0.05f, u, bas + gen / 2 + 0.04f, cerceve, false); }
        }
        for (int kat = 0; kat < 3; kat++)
        {
            float y0 = kat * KH;
            for (float x = 1.5f; x < W - 3; x += 4f)
            {
                if (!(kat == 0 && ((x > 8 && x < 14) || (x > 22 && x < 38)))) Cam('x', 0, x, 2.4f, y0 + 1, y0 + 3.6f);
                if (!(kat == 0 && x > 26 && x < 32)) Cam('x', D, x, 2.4f, y0 + 1, y0 + 3.6f);
            }
            foreach (var z in new[] { 3f, 9f, 15f }) { Cam('z', 0, z, 2.4f, y0 + 1, y0 + 3.6f); Cam('z', W, z, 2.4f, y0 + 1, y0 + 3.6f); }
        }

        // ---- zemin kat iç bölmeleri ----
        A.Duvar("Z_GarajLobi", 'z', 24, 0, D, 0, KH, tuglaIc, IK, Kapi(4, 0, 3.6f, 3.4f), Kapi(18, 0));
        A.Duvar("Z_Cephanelik", 'x', 14, 24, 34, 0, KH, betonDuvar, IK, Kapi(30, 0, 1.4f));
        A.Duvar("Z_CephanelikD", 'z', 34, 14, D, 0, KH, betonDuvar, IK, Kapi(15, 0));
        // demir kolonlar (lobi)
        for (float x = 6; x < 24; x += 6) for (float z = 6; z < D; z += 6) K($"Kolon_{x}_{z}", x - 0.22f, 0, z - 0.22f, x + 0.22f, y1 - 0.3f, z + 0.22f, yesilCelik);
        // güvenlik bankosu, VANTA duvarı
        K("Banko", 9, 0, 4, 15, 1.1f, 5.2f, Renk("Banko", new Color(0.18f, 0.18f, 0.19f), 0.5f, 0.3f));
        K("Banko_Ust", 8.9f, 1.1f, 3.9f, 15.1f, 1.15f, 5.3f, celik);
        K("VantaDuvar", 7, 0.5f, D - IK - 0.06f, 17, 3.5f, D - IK - 0.02f, Renk("VantaPano", new Color(0.03f, 0.03f, 0.035f), 0.6f), false);
        K("VantaCizgi", 11.96f, 0.8f, D - IK - 0.09f, 12.04f, 3.2f, D - IK - 0.05f, kirmizi, false);

        // ---- 1. kat ----
        A.Duvar("K1_Koridor", 'x', 9, 0, 34, y1, y2, siva, IK, Kapi(5, y1), Kapi(18, y1), Kapi(28, y1));
        A.Duvar("K1_KoridorK", 'x', 12, 0, 34, y1, y2, siva, IK, Kapi(6, y1, 1.6f), Kapi(19, y1), Kapi(29, y1));
        A.Duvar("K1_Brifing", 'z', 14, 12, D, y1, y2, Mat("concrete_wall_006", 0.45f), IK);
        A.Duvar("K1_Soyunma", 'z', 26, 12, D, y1, y2, siva, IK);
        A.Duvar("K1_SoyunmaD", 'z', 34, 0, D, y1, y2, siva, IK, Kapi(10, y1, 1.4f));
        A.Duvar("K1_Mutfak", 'z', 14, 0, 9, y1, y2, siva, IK);
        K("K1_Tavan", 0, y2 - 0.62f, 9, 34, y2 - 0.6f, D, tavan, false);
        // ---- 2. kat ----
        A.Duvar("K2_Koridor", 'x', 9, 0, 34, y2, y3, siva, IK, Kapi(26, y2), Kapi(8, y2, 1.6f));
        A.Duvar("K2_Ops", 'z', 20, 9, D, y2, y3, Renk("CamBolme", new Color(0.12f, 0.14f, 0.16f), 0.9f, 0.4f), 0.06f, Kapi(11, y2, 1.2f), new A.Bosluk(14, 9, y2 + 1.0f, y2 + 3.2f));
        A.Duvar("K2_Kenan", 'z', 30, 9, D, y2, y3, siva, IK, Kapi(11, y2));
        A.Duvar("K2_Sunucu", 'z', 20, 0, 9, y2, y3, betonDuvar, IK);
        A.Duvar("K2_SunucuD", 'z', 34, 0, D, y2, y3, siva, IK, Kapi(10, y2, 1.4f));
        K("K2_Tavan", 0, y3 - 0.42f, 0, 34, y3 - 0.4f, D, tavan, false);

        // ---- merdiven (x 34–40, z 14–24): iki kol ----
        var basamak = Renk("Basamak", new Color(0.3f, 0.3f, 0.31f), 0.3f, 0.2f);
        Merdiven("Merd_Z1", 34.3f, 37f, 14.2f, 23.0f, 0, y1, basamak); K("Sahanlik1", 34.3f, y1 - 0.3f, 23f, 39.7f, y1, 23.8f, basamak);
        Merdiven("Merd_12", 37f, 39.7f, 23.0f, 14.2f, y1, y2, basamak);
        // geri dönüş için ters merdiven: z 23 → 14,2 (azalan z) — basamakları elle
        foreach (var t in A.kok.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Merd_12")).ToArray()) Object.DestroyImmediate(t.gameObject);
        { int n = Mathf.RoundToInt(KH / 0.175f); float dz = (23f - 14.2f) / n, dy = KH / n; for (int i = 0; i < n; i++) K($"Merd_12_{i}", 37f, y1, 23f - (i + 1) * dz, 39.7f, y1 + (i + 1) * dy, 23f - i * dz, basamak); }
        K("Sahanlik2", 34.3f, y2 - 0.3f, 13.4f, 39.7f, y2, 14.2f, basamak);
        Merdiven("Merd_2C", 34.3f, 37f, 14.2f, 23.0f, y2, y3 - 0.4f, basamak);
        K("Korkuluk", 36.95f, 0, 14.2f, 37.05f, y3 - 0.4f, 23f, celik);

        // ---- eşyalar: zemin ----
        var bearcat = Koy(ESKI + "arac/bearcat_g3/bearcat_g3.glb", new Vector3(29, 0, 6), 90, 6.2f);
        var minibus = Koy(ESKI + "arac/swat_minibus/swat_minibus.glb", new Vector3(36, 0, 6), 90, 5.6f);
        for (int i = 0; i < 3; i++) P("sunucu_kabini", new Vector3(25.2f, 0, 16f + i * 2.2f), 90, 2.0f, true); // cephanelik rafları yerine kabin (geçici)
        P("dosya_dolabi", new Vector3(31f, 0, 21f), 180, 2.2f, true);
        P("su_sebili", new Vector3(16.5f, 0, 22.8f), 180, 1.4f, true);
        P("soyunma_banki", new Vector3(12, 0, 15), 0, 1.7f);
        P("soyunma_banki", new Vector3(12, 0, 9), 0, 1.7f);

        // ---- eşyalar: 1. kat brifing ----
        P("toplanti_masasi", new Vector3(7, y1, 18), 90, 6.0f);
        P("sorusturma_panosu", new Vector3(13.75f, y1 + 0.9f, 18), 90, 2.4f, false, false);
        K("BrifingEkran", 0.2f, y1 + 1.0f, 14.5f, 0.28f, y1 + 3.2f, 21.5f, ekranHarita, false);
        P("beyaz_tahta", new Vector3(7, y1 + 1.0f, D - IK - 0.05f), 180, 2.2f, false, false);
        // ofisler
        for (int i = 0; i < 3; i++) P("ofis_esyalari", new Vector3(17f + i * 3.2f, y1, 19.5f), 0, 2.9f);
        // soyunma
        for (int i = 0; i < 5; i++) P("soyunma_odasi", new Vector3(27.4f + i * 1.3f, y1, D - IK - 0.6f), 180, 1.8f, true);
        P("soyunma_banki", new Vector3(30f, y1, 18.5f), 0, 1.7f);
        // mutfak/dinlenme
        K("Tezgah", 0.4f, y1, 1, 1.0f, y1 + 0.92f, 8, Renk("Tezgah", new Color(0.22f, 0.22f, 0.23f), 0.6f));
        P("su_sebili", new Vector3(12.8f, y1, 1.2f), 0, 1.4f, true);
        // arşiv
        P("dosya_dolabi", new Vector3(20f, y1, 4.5f), 0, 2.2f, true);
        P("dosya_dolabi", new Vector3(28f, y1, 4.5f), 0, 2.2f, true);

        // ---- 2. kat: operasyon merkezi ----
        K("EkranDuvari", 0.2f, y2 + 0.8f, 11, 0.3f, y2 + 3.4f, 22, ekran, false);
        for (int i = 0; i < 4; i++) for (int j = 0; j < 2; j++) P("ofis_esyalari", new Vector3(5f + i * 3.6f, y2, 13f + j * 5f), 270, 2.9f);
        // Kenan'ın ofisi
        P("ofis_esyalari", new Vector3(26f, y2, 20f), 180, 2.9f);
        P("dosya_dolabi", new Vector3(28.6f, y2, 13.5f), 270, 2.2f, true);
        // sunucu odası
        for (int i = 0; i < 6; i++) { P("sunucu_kabini", new Vector3(22f + i * 1.5f, y2, 2.2f), 0, 2.0f, true); P("sunucu_kabini", new Vector3(22f + i * 1.5f, y2, 6.4f), 180, 2.0f, true); }

        // ---- ışıklar: B1 (sıcak, gece yarısı mesai) ----
        for (float x = 4; x < 24; x += 8) for (float z = 4; z < D; z += 8)
        {
            P("tavan_lambasi", new Vector3(x, y1 - 1.6f, z), 0, 1.25f, true, false);
            Isik($"Lobi_{x}_{z}", LightType.Spot, new Vector3(x, y1 - 1.75f, z), 2600, 3000, 14, x == 12 && z == 12, 110);
        }
        for (float x = 4; x < 34; x += 7) { Isik($"K1Kor_{x}", LightType.Point, new Vector3(x, y2 - 0.9f, 10.5f), 700, 4000, 7); Isik($"K2Kor_{x}", LightType.Point, new Vector3(x, y3 - 0.7f, 4.5f), 600, 4200, 7); }
        foreach (var (x, z) in new[] { (4f, 18f), (10f, 18f) }) { P("tavan_lambasi", new Vector3(x, y2 - 1.8f, z), 0, 1.25f, true, false); Isik($"Brif_{x}", LightType.Spot, new Vector3(x, y2 - 1.95f, z), 2200, 2900, 10, x == 4, 100); }
        for (float x = 17; x < 26; x += 4) Isik($"Ofis_{x}", LightType.Point, new Vector3(x, y2 - 0.9f, 18), 900, 3800, 8);
        Isik("Soyunma", LightType.Point, new Vector3(30, y2 - 0.9f, 18), 1100, 5200, 9);
        Isik("Mutfak", LightType.Point, new Vector3(7, y2 - 0.9f, 4.5f), 1000, 3600, 9);
        for (float x = 4; x < 20; x += 5) Isik($"Ops_{x}", LightType.Point, new Vector3(x, y3 - 0.7f, 16), 900, 5600, 9);
        Isik("Kenan", LightType.Spot, new Vector3(25, y3 - 0.6f, 18), 1400, 3000, 9, true, 90);
        Isik("Sunucu", LightType.Point, new Vector3(27, y3 - 0.7f, 4.5f), 600, 7500, 9);
        Isik("Merdiven", LightType.Point, new Vector3(37, y2 + 1.5f, 18), 800, 4000, 10);
        Isik("Garaj", LightType.Point, new Vector3(32, y1 - 0.8f, 7), 2200, 4500, 16, true);
        // dışarı: liman ışıkları
        for (float x = -10; x < 60; x += 14) Isik($"Liman_{x}", LightType.Spot, new Vector3(x, 9, D + 12), 9000, 2100, 30, false, 80);
        var ay = new GameObject("Ay").AddComponent<Light>(); ay.gameObject.AddComponent<HDAdditionalLightData>(); ay.transform.SetParent(isik);
        ay.type = LightType.Directional; ay.lightUnit = LightUnit.Lux; ay.intensity = 0.3f; ay.useColorTemperature = true; ay.colorTemperature = 7800; ay.color = Color.white;
        ay.shadows = LightShadows.Soft; ay.transform.rotation = Quaternion.Euler(35f, 200f, 0f);

        // ---- profil: gece gökyüzü, hafif sis ----
        if (!File.Exists(PROFIL)) AssetDatabase.CopyAsset(KOK + "/Settings/BaskinProfil.asset", PROFIL);
        { var p0 = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PROFIL); if (p0 && p0.TryGet<BodycamSikistirma>(out var bs)) { bs.active = false; EditorUtility.SetDirty(p0); } }   // VANTA bodycam değil: damga/sıkıştırma kapalı
        var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PROFIL);
        string hy = KOK + "/Hazir/HDRI/satara_night_no_lamps_2k.exr";
        var sky = IsikGercekci.Bilesen<HDRISky>(prof); sky.hdriSky.Override(AssetDatabase.LoadAssetAtPath<Cubemap>(hy)); sky.exposure.Override(0f);
        var ve = IsikGercekci.Bilesen<VisualEnvironment>(prof); ve.skyType.Override((int)SkyType.HDRI); ve.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
        var sis = IsikGercekci.Bilesen<Fog>(prof); sis.enabled.Override(true); sis.enableVolumetricFog.Override(true); sis.meanFreePath.Override(60f); sis.maximumHeight.Override(14f);
        if (prof.TryGet<Exposure>(out var poz)) { poz.mode.Override(ExposureMode.AutomaticHistogram); poz.limitMin.Override(-1f); poz.limitMax.Override(10f); poz.compensation.Override(-0.3f); poz.histogramPercentages.Override(new Vector2(55, 97)); }
        EditorUtility.SetDirty(prof); AssetDatabase.SaveAssets();
        IsikGercekci.DisMekan = false;

        var oyuncu = A.OyuncuKur(new Vector3(12, 0, 2), 0, PROFIL);
        foreach (var hd in oyuncu.GetComponentsInChildren<HDAdditionalCameraData>(true)) hd.stopNaNs = true;   // bazı glTF malzemeleri NaN üretiyor: kare kararmasın
        var fener = GameObject.Find("Fener"); if (fener) fener.GetComponent<Light>().enabled = false;

        Directory.CreateDirectory(Path.GetDirectoryName(SAHNE));
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), SAHNE);
        Debug.Log($"PIER9 kuruldu eksik={eksik.Count} {string.Join(",", eksik)}");
    }

    public static void GoruntuleCik() { Goruntule(); if (Application.isBatchMode) EditorApplication.Exit(0); }
    public static void KurGoruntule() { Kur(); Goruntule(); if (Application.isBatchMode) EditorApplication.Exit(0); }
    public static void KurPisirGoruntule()
    {
        Kur();
        EditorSceneManager.OpenScene(SAHNE, OpenSceneMode.Single);
        MetroKurucu.ApvPisir();
        Goruntule();
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    public static void Goruntule()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != SAHNE) EditorSceneManager.OpenScene(SAHNE, OpenSceneMode.Single);
        ShaderUtil.allowAsyncCompilation = false;
        Directory.CreateDirectory("Logs/pier9");
        var oy = GameObject.Find("Oyuncu"); var oyKam = oy ? oy.GetComponentInChildren<Camera>() : null; if (oyKam) oyKam.enabled = false;
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => oy && r.transform.IsChildOf(oy.transform))) r.enabled = false;
        var g = new GameObject("DenetimKamera"); var kam = g.AddComponent<Camera>(); kam.fieldOfView = 72; kam.nearClipPlane = 0.05f; g.AddComponent<HDAdditionalCameraData>().stopNaNs = true;
        float y1 = KH, y2 = 2 * KH;
        var bak = new (string ad, Vector3 p, Vector3 h)[]
        {
            ("01_dis_sokak", new Vector3(-10, 3, -16), new Vector3(20, 6, 8)),
            ("02_dis_rihtim", new Vector3(50, 4, D + 18), new Vector3(20, 5, D)),
            ("03_lobi", new Vector3(2, 1.7f, 2), new Vector3(16, 1.6f, 20)),
            ("04_lobi_vanta", new Vector3(12, 1.7f, 8), new Vector3(12, 2, D)),
            ("05_garaj", new Vector3(25, 1.8f, 1.5f), new Vector3(36, 1, 10)),
            ("06_brifing", new Vector3(12.5f, y1 + 1.7f, 13), new Vector3(2, y1 + 1.2f, 20)),
            ("07_ofisler", new Vector3(15, y1 + 1.7f, 13), new Vector3(24, y1 + 1, 21)),
            ("08_soyunma", new Vector3(27, y1 + 1.7f, 13), new Vector3(32, y1 + 1, D)),
            ("09_koridor1", new Vector3(1, y1 + 1.7f, 10.5f), new Vector3(33, y1 + 1.5f, 10.5f)),
            ("10_operasyon", new Vector3(18.5f, y2 + 1.7f, 10.5f), new Vector3(2, y2 + 1.5f, 18)),
            ("11_kenan", new Vector3(21, y2 + 1.7f, 13), new Vector3(28, y2 + 1, 21)),
            ("12_sunucu", new Vector3(21, y2 + 1.7f, 4.3f), new Vector3(33, y2 + 1, 4.3f)),
            ("13_merdiven", new Vector3(35.5f, 1.7f, 14.8f), new Vector3(35.5f, y1, 23)),
            ("14_ustten", new Vector3(20, 40, -18), new Vector3(20, 0, 12)),
        };
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32); kam.targetTexture = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        foreach (var (ad, p, h) in bak)
        {
            kam.transform.position = p; kam.transform.LookAt(h);
            for (int i = 0; i < 20; i++) kam.Render();
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply(); RenderTexture.active = null;
            File.WriteAllBytes($"Logs/pier9/{ad}.png", tex.EncodeToPNG());
        }
        Object.DestroyImmediate(g); if (oyKam) oyKam.enabled = true;
        Debug.Log("TAMAM pier9 görüntü " + bak.Length);
    }
}
