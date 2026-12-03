using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using A = AtolyeKurucu;

// v0.8 harita: "Metro İnşaatı" (≈84 × 52 m, iki kat).
// Yüzey (y=0): yarım kalmış istasyon girişinin çevresinde şantiye — konteynerler, beton borular, tuğla paletleri, trafo binası.
// Yeraltı (y=-6): ada peronlu metro istasyonu; kuzey hatta duran vagon, güney hat çukuru (uçlardaki rampayla inilir).
// Batı (Özel Harekât) ve doğu (Silahlı Grup) doğma noktalarının hemen önünde birer merdiven ağzı: her takım iki kattan da ilerleyebilir.
// Modeller: kullanıcının Fab'den indirdiği paketler (depo dışı; bkz. FabDonustur.KLASORLER).
public static class MetroKurucu
{
    const string KOK = "Assets/Bodycam";
    public const string SAHNE = KOK + "/Scenes/Metro.unity", PROFIL = KOK + "/Settings/MetroProfil.asset", IC_PROFIL = KOK + "/Settings/MetroIcProfil.asset";
    const string VAGON = "Assets/Fab/Prefab/Vagon.prefab";

    // ölçüler
    const float BK_GORUNTU = 3.65f;
    const float PERON = -6f, CUKUR = -7.2f, TAVAN = -1f;       // peron üstü, ray yatağı, salon tavanı
    const float SX = 32f, SZ = 11f;                           // salon yarı boyları
    const float PZ = 5f;                                      // ada peron yarı genişliği
    const float MB = 26f, MA = 16f, MG = 2.2f;                 // merdiven: üst ağzı |x|=26, alt ucu |x|=16, yarı genişlik
    const float AGIZ = 20f;                                   // tavan açıklığı |x| 20..26.5 (baş yüksekliği)

    static Dictionary<string, string> prefablar;
    static Transform fabKok;

    // ---------- yardımcılar ----------
    static Material Mat(string ad, float olcek, Color? ton = null) => Malzemeler.Al(ad, olcek, true, ton);
    static Material Renkli(Material kaynak, string ad, Color ton)
    {
        string yol = $"{KOK}/Malzemeler/{ad}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(kaynak); AssetDatabase.CreateAsset(m, yol); }
        m.CopyPropertiesFromMaterial(kaynak); m.SetColor("_BaseColor", ton); EditorUtility.SetDirty(m); return m;
    }

    static void PrefablariTara()
    {
        prefablar = new Dictionary<string, string>();
        foreach (var yol in AssetDatabase.FindAssets("t:Prefab", FabDonustur.Mevcut()).Select(AssetDatabase.GUIDToAssetPath))
        {
            var ad = Path.GetFileNameWithoutExtension(yol);
            if (yol.Contains("/URP_") || ad.StartsWith("URP_")) continue;
            if (!prefablar.ContainsKey(ad)) prefablar[ad] = yol;
        }
    }

    static Bounds Sinir(GameObject g)
    {
        var rs = g.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToArray();
        if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.zero);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }

    /// <summary>Fab hazır modelini koyar: tabanı p.y'de, yatay merkezi p.xz'de; çarpıştırıcısı yoksa ağ çarpıştırıcısı; eksik betikler ve ışıklar temizlenir.
    /// olcu>0: en uzun yatay kenar bu boya ölçeklenir.</summary>
    public static GameObject FabKoy(string ad, Vector3 p, float yon, float olcu = 0, bool carpis = true)
    {
        if (prefablar == null) PrefablariTara();
        if (!prefablar.TryGetValue(ad, out var yol)) { Debug.LogError("HATA fab prefab yok " + ad); return null; }
        var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(yol));
        PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        g.transform.SetParent(fabKok, true);
        foreach (var t in g.GetComponentsInChildren<Transform>(true)) GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
        foreach (var l in g.GetComponentsInChildren<Light>(true)) { var hd = l.GetComponent<HDAdditionalLightData>(); if (hd) Object.DestroyImmediate(hd); Object.DestroyImmediate(l); }
        foreach (var c in g.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c);
        foreach (var rp in g.GetComponentsInChildren<ReflectionProbe>(true)) Object.DestroyImmediate(rp.gameObject);
        g.transform.rotation = Quaternion.Euler(0, yon, 0) * g.transform.rotation;
        if (olcu > 0)
        {
            var b0 = Sinir(g); float m = Mathf.Max(b0.size.x, b0.size.z);
            if (m > 0.01f) g.transform.localScale *= olcu / m;
        }
        var b = Sinir(g);
        g.transform.position += new Vector3(p.x - b.center.x, p.y - b.min.y, p.z - b.center.z);
        if (carpis)
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh || mf.GetComponent<Collider>() || mf.GetComponentInParent<LODGroup>() && !mf.name.ToUpper().Contains("LOD0") && mf.name.ToUpper().Contains("LOD")) continue;
                var r = mf.GetComponent<Renderer>(); if (!r || !r.enabled) continue;
                mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }
        foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
        foreach (var r in g.GetComponentsInChildren<Renderer>(true)) if (r.gameObject.layer == SilahKur.GORUS_KATMANI) r.gameObject.layer = 0;
        foreach (var r in g.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) if (m && m.shader && !m.shader.name.StartsWith("HDRP")) FabDonustur.Cevir(m);   // gözden kaçan eski malzeme (pembe görünmesin)
        if (yol.Contains("NY_Subway")) IsimaKis(g, ad.Contains("Information") ? 0.015f : 0.2f);   // bilgi panosu ekranları göz alıcı renk blokları yapıyordu   // ekranlar pozlamayı bozacak kadar parlak
        Debug.Log($"FAB {ad} boyut={Sinir(g).size} merkez={Sinir(g).center}");
        return g;
    }

    /// <summary>Ekran/ışıklı pano malzemelerinin ışımasını kısar (kopya malzeme; asıl paket malzemesi değişmez).</summary>
    static void IsimaKis(GameObject g, float oran)
    {
        if (!g) return;
        Directory.CreateDirectory("Assets/Fab/Prefab/Kisik");
        foreach (var r in g.GetComponentsInChildren<Renderer>(true))
        {
            var ms = r.sharedMaterials; bool degisti = false;
            for (int i = 0; i < ms.Length; i++)
            {
                var m = ms[i]; if (!m || !m.HasProperty("_EmissiveColor") || m.GetColor("_EmissiveColor").maxColorComponent < 0.001f) continue;
                string yol = $"Assets/Fab/Prefab/Kisik/{m.name}_k{Mathf.RoundToInt(oran * 100)}.mat";
                var k = AssetDatabase.LoadAssetAtPath<Material>(yol);
                if (!k)
                {
                    k = new Material(m);
                    if (oran <= 0.02f) { k.SetColor("_EmissiveColor", Color.black); k.SetColor("_EmissiveColorLDR", Color.black); k.SetTexture("_EmissiveColorMap", null); k.SetFloat("_EmissiveIntensity", 0f); }
                    else { k.SetColor("_EmissiveColor", m.GetColor("_EmissiveColor") * oran); if (k.HasProperty("_EmissiveIntensity")) k.SetFloat("_EmissiveIntensity", k.GetFloat("_EmissiveIntensity") * oran); }
                    UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(k);
                    AssetDatabase.CreateAsset(k, yol);
                }
                ms[i] = k; degisti = true;
            }
            if (degisti) r.sharedMaterials = ms;
        }
    }

    /// <summary>Bir modeli bir doğru boyunca yan yana dizer (çit, bariyer).</summary>
    static void Dizi(string ad, Vector3 bas, Vector3 son, float yon, float bosluk = 0f)
    {
        var ornek = FabKoy(ad, bas, yon); if (!ornek) return;
        var y = (son - bas); float L = y.magnitude; var d = y / L;
        var b = Sinir(ornek); float boy = Mathf.Max(0.3f, Mathf.Abs(Vector3.Dot(b.size, new Vector3(Mathf.Abs(d.x), 0, Mathf.Abs(d.z))))) + bosluk;
        ornek.transform.position += d * (boy / 2);
        for (float s = boy * 1.5f; s < L; s += boy) FabKoy(ad, bas + d * s, yon);
    }

    /// <summary>Delikli yatay levha: [xmin,xmax]×[zmin,zmax] alanını deliklerin dışında kalan kutularla doldurur.</summary>
    static void DelikliLevha(string ad, float y0, float y1, Material m, Rect alan, params Rect[] delikler)
    {
        var xs = new List<float> { alan.xMin, alan.xMax };
        foreach (var d in delikler) { xs.Add(Mathf.Clamp(d.xMin, alan.xMin, alan.xMax)); xs.Add(Mathf.Clamp(d.xMax, alan.xMin, alan.xMax)); }
        xs = xs.Distinct().OrderBy(v => v).ToList();
        int n = 0;
        for (int i = 0; i < xs.Count - 1; i++)
        {
            float xa = xs[i], xb = xs[i + 1], xm = (xa + xb) / 2; if (xb - xa < 0.01f) continue;
            var kesik = delikler.Where(d => xm > d.xMin && xm < d.xMax).OrderBy(d => d.yMin).ToList();
            float z = alan.yMin;
            foreach (var d in kesik) { if (d.yMin > z) A.Kutu($"{ad}_{n++}", new Vector3(xa, y0, z), new Vector3(xb, y1, d.yMin), m); z = Mathf.Max(z, d.yMax); }
            if (z < alan.yMax) A.Kutu($"{ad}_{n++}", new Vector3(xa, y0, z), new Vector3(xb, y1, alan.yMax), m);
        }
    }

    /// <summary>Merdiven: görünür basamaklar (çarpıştırıcısız) + görünmez eğik rampa (yürüme ve NavMesh için).</summary>
    static void Merdiven(string ad, float xUst, float xAlt, float yUst, float yAlt, float z0, float z1, Material basamak, Material burun)
    {
        int n = Mathf.RoundToInt((yUst - yAlt) / 0.175f); float dx = (xAlt - xUst) / n, dy = (yUst - yAlt) / n;
        for (int i = 0; i < n; i++)
        {
            float xa = xUst + dx * i, xb = xa + dx, yt = yUst - dy * i;   // i. basamak üst yüzü yt
            var k = A.Kutu($"{ad}_Basamak_{i}", new Vector3(Mathf.Min(xa, xb), yAlt - 0.3f, z0), new Vector3(Mathf.Max(xa, xb), yt, z1), basamak);
            Object.DestroyImmediate(k.GetComponent<Collider>());
            var kb = A.Kutu($"{ad}_Burun_{i}", new Vector3(Mathf.Min(xa, xb), yt - 0.012f, z0 + 0.05f), new Vector3(Mathf.Max(xa, xb), yt + 0.004f, z1 - 0.05f), burun);
            kb.transform.localScale = new Vector3(0.06f, 0.016f, z1 - z0 - 0.1f); kb.transform.position = new Vector3(xa + dx * 0.05f, yt - 0.004f, (z0 + z1) / 2);
            Object.DestroyImmediate(kb.GetComponent<Collider>());
        }
        // rampa: basamak burunlarını birleştiren düzlem
        var bas = new Vector3(xUst, yUst, (z0 + z1) / 2); var son = new Vector3(xAlt, yAlt, (z0 + z1) / 2);
        var r = GameObject.CreatePrimitive(PrimitiveType.Cube); r.name = ad + "_Rampa"; r.transform.SetParent(A.kok);
        float L = Vector3.Distance(bas, son); var yonu = (son - bas).normalized;
        r.transform.position = (bas + son) / 2 - Vector3.up * 0.05f;
        r.transform.rotation = Quaternion.LookRotation(yonu, Vector3.up) * Quaternion.Euler(0, 90, 0);
        r.transform.localScale = new Vector3(L + 0.4f, 0.1f, z1 - z0);
        Object.DestroyImmediate(r.GetComponent<MeshRenderer>()); r.isStatic = true;
    }

    /// <summary>Herhangi yatay yönde merdiven: görünür basamaklar + görünmez rampa.</summary>
    static void Merdiven2(string ad, Vector3 ust, Vector3 alt, float gen, Material basamak, Material burun)
    {
        var yatay = alt - ust; yatay.y = 0; float L = yatay.magnitude; var d = yatay / L;
        float yuk = ust.y - alt.y; int n = Mathf.Max(2, Mathf.RoundToInt(yuk / 0.175f)); float kos = L / n, dy = yuk / n;
        var don = Quaternion.LookRotation(d, Vector3.up);
        for (int i = 0; i < n; i++)
        {
            float yt = ust.y - dy * i, y0 = alt.y - 0.3f;
            var k = GameObject.CreatePrimitive(PrimitiveType.Cube); k.name = $"{ad}_Basamak_{i}"; k.transform.SetParent(A.kok);
            var mrk = ust + d * (kos * (i + 0.5f)); mrk.y = (yt + y0) / 2;
            k.transform.SetPositionAndRotation(mrk, don); k.transform.localScale = new Vector3(gen, yt - y0, kos);
            k.GetComponent<Renderer>().sharedMaterial = basamak; Object.DestroyImmediate(k.GetComponent<Collider>()); k.isStatic = true;
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube); b.name = $"{ad}_Burun_{i}"; b.transform.SetParent(A.kok);
            b.transform.SetPositionAndRotation(ust + d * (kos * i + 0.03f) + Vector3.up * (yt - ust.y - 0.004f), don); b.transform.localScale = new Vector3(gen - 0.1f, 0.016f, 0.06f);
            b.GetComponent<Renderer>().sharedMaterial = burun; Object.DestroyImmediate(b.GetComponent<Collider>()); b.isStatic = true;
        }
        var r = GameObject.CreatePrimitive(PrimitiveType.Cube); r.name = ad + "_Rampa"; r.transform.SetParent(A.kok);
        var u = ust - Vector3.up * 0.05f; var a2 = alt - Vector3.up * 0.05f;
        r.transform.position = (u + a2) / 2; r.transform.rotation = Quaternion.LookRotation((a2 - u).normalized, Vector3.up);
        r.transform.localScale = new Vector3(gen, 0.1f, Vector3.Distance(u, a2) + 0.4f);
        Object.DestroyImmediate(r.GetComponent<MeshRenderer>()); r.isStatic = true;
    }

    static void EgikKutu(string ad, Vector3 bas, Vector3 son, float kalinlik, float genislik, Material m, bool carpis = true)
    {
        var r = GameObject.CreatePrimitive(PrimitiveType.Cube); r.name = ad; r.transform.SetParent(A.kok);
        r.transform.position = (bas + son) / 2; r.transform.rotation = Quaternion.LookRotation((son - bas).normalized, Vector3.up) * Quaternion.Euler(0, 90, 0);
        r.transform.localScale = new Vector3(Vector3.Distance(bas, son), kalinlik, genislik);
        r.GetComponent<Renderer>().sharedMaterial = m; r.isStatic = true; if (!carpis) Object.DestroyImmediate(r.GetComponent<Collider>());
    }

    /// <summary>Fab metro vagonu: paketin örnek sahnesindeki hazır vagon (kamera/ışık/sunum nesneleri hariç) tek prefab olarak saklanır.</summary>
    static GameObject VagonPrefab()
    {
        var hazir = AssetDatabase.LoadAssetAtPath<GameObject>(VAGON); if (hazir) return hazir;
        string sahne = "Assets/Subway Full Package/SubwayTrain/Scenes/Subway_train.unity";
        if (!File.Exists(sahne)) { Debug.LogError("HATA vagon sahnesi yok"); return null; }
        var aktif = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var s = EditorSceneManager.OpenScene(sahne, OpenSceneMode.Additive);
        var kok = new GameObject("Vagon");
        foreach (var r in s.GetRootGameObjects())
        {
            if (r.name != "[ASSETS]") continue;                                // [CAMERA], [LIGHT], [PROBES] hariç
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(r, aktif); r.transform.SetParent(kok.transform, true);
        }
        EditorSceneManager.CloseScene(s, true);
        foreach (var t in kok.GetComponentsInChildren<Transform>(true)) GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
        foreach (var l in kok.GetComponentsInChildren<Light>(true)) { var hd = l.GetComponent<HDAdditionalLightData>(); if (hd) Object.DestroyImmediate(hd); Object.DestroyImmediate(l); }
        foreach (var rp in kok.GetComponentsInChildren<ReflectionProbe>(true)) Object.DestroyImmediate(rp.gameObject);
        foreach (var v in kok.GetComponentsInChildren<Volume>(true)) Object.DestroyImmediate(v.gameObject);
        foreach (var t in kok.GetComponentsInChildren<Transform>(true).Where(t => t && t.name.StartsWith("Presentation")).ToArray()) if (t) Object.DestroyImmediate(t.gameObject);
        Directory.CreateDirectory("Assets/Fab/Prefab");
        var p = PrefabUtility.SaveAsPrefabAsset(kok, VAGON); Object.DestroyImmediate(kok);
        return p;
    }

    public static AvluKurucu.Bilgi Kur()
    {
        ShaderUtil.allowAsyncCompilation = false;
        FabDonustur.Hepsi();   // HDRP'de çalışmayan paket malzemelerini çevir (çalışanlara dokunmaz)
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        A.M.Clear(); A.MalzemeleriHazirla(); HaritaHazir.kuruldu = false;
        A.kok = new GameObject("Mekan").transform; A.isiklar = new GameObject("Isiklar").transform; A.esyalar = new GameObject("Esyalar").transform;
        fabKok = new GameObject("FabModeller").transform; prefablar = null;
        Malzemeler.DokuAyarla(); AssetDatabase.Refresh();

        Material asfalt = Mat("asphalt_02", 0.25f), beton = Mat("concrete_floor_worn_001", 0.35f), camur = Mat("brown_mud_leaves_01", 0.3f),
                 tugla = Mat("red_brick_03", 0.5f), karo = Mat("long_white_tiles", 0.9f), tavan = Mat("ceiling_interior", 0.5f),
                 betonDuvar = Mat("concrete_wall_008", 0.4f), betonDuvar2 = Mat("concrete_wall_006", 0.45f), sac = Mat("metal_plate", 0.5f),
                 pas = Mat("rusty_metal_02", 0.5f), izgara = Mat("metal_grate_rusty", 0.5f), peronZemin = Mat("large_grey_tiles", 1.2f);
        Material sari = Renkli(sac, "Peron_Sari", new Color(1.6f, 1.2f, 0.15f)), koyu = A.M["M_Metal"];
        var floresan = Malzemeler.Isiyan("Floresan_Metro", new Color(1f, 0.97f, 0.9f), 9f); var sondu = Malzemeler.Isiyan("Floresan_Sonuk", new Color(0.3f, 0.3f, 0.3f), 0.05f);

        // ================= YERALTI: istasyon salonu =================
        A.Kutu("Salon_Taban", new Vector3(-SX, CUKUR - 0.4f, -SZ), new Vector3(SX, CUKUR, SZ), beton);                 // ray yatağı
        A.Kutu("Ada_Peron", new Vector3(-SX + 2, CUKUR, -PZ), new Vector3(SX - 2, PERON, PZ), peronZemin);
        foreach (int sx in new[] { -1, 1 })                                                                             // uçlarda hattın üstünden geçen bakım yolu
            A.Kutu($"Uc_Gecit_{sx}", new Vector3(sx > 0 ? SX - 2 : -SX, CUKUR, -SZ), new Vector3(sx > 0 ? SX : -SX + 2, PERON, SZ), beton);
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })                                        // çukurdan bakım yoluna rampa
        {
            float x0 = sx * (SX - 6), x1 = sx * (SX - 2), z0 = sz > 0 ? PZ + 0.6f : -SZ + 0.6f, z1 = sz > 0 ? SZ - 0.6f : -PZ - 0.6f;
            EgikKutu($"Cukur_Rampa_{sx}_{sz}", new Vector3(x0, CUKUR - 0.05f, (z0 + z1) / 2), new Vector3(x1, PERON - 0.05f, (z0 + z1) / 2), 0.1f, z1 - z0, izgara);
        }
        A.Duvar("Salon_K", 'x', SZ, -SX, SX, CUKUR, TAVAN, karo, 0.3f);
        A.Duvar("Salon_G", 'x', -SZ, -SX, SX, CUKUR, TAVAN, karo, 0.3f, new A.Bosluk(0.95f, 2.65f, CUKUR, CUKUR + 3.1f));   // servis koridoru kapısı
        A.Duvar("Salon_B", 'z', -SX, -SZ, SZ, CUKUR, TAVAN, betonDuvar, 0.3f, new A.Bosluk(PZ + 1.5f, 4.5f, CUKUR, CUKUR + 4.2f), new A.Bosluk(-PZ - 6f, 4.5f, CUKUR, CUKUR + 4.2f));
        A.Duvar("Salon_D", 'z', SX, -SZ, SZ, CUKUR, TAVAN, betonDuvar, 0.3f, new A.Bosluk(PZ + 1.5f, 4.5f, CUKUR, CUKUR + 4.2f), new A.Bosluk(-PZ - 6f, 4.5f, CUKUR, CUKUR + 4.2f));
        foreach (int sx in new[] { -1, 1 })                                                                             // tünel ağızları: karanlık, 6 m sonra kapalı
            foreach (float zc in new[] { PZ + 3.75f, -PZ - 3.75f })
            {
                float x = sx * SX;
                A.Kutu($"Tunel_Taban_{sx}_{zc}", new Vector3(Mathf.Min(x, x + sx * 6), CUKUR - 0.4f, zc - 2.25f), new Vector3(Mathf.Max(x, x + sx * 6), PERON, zc + 2.25f), beton);   // tünel tabanı bakım yolu hizasında (çukura düşen tuzağa düşmesin)
                A.Kutu($"Tunel_Tavan_{sx}_{zc}", new Vector3(Mathf.Min(x, x + sx * 6), CUKUR + 4.2f, zc - 2.4f), new Vector3(Mathf.Max(x, x + sx * 6), CUKUR + 4.5f, zc + 2.4f), betonDuvar2);
                A.Kutu($"Tunel_K_{sx}_{zc}", new Vector3(Mathf.Min(x, x + sx * 6), CUKUR, zc + 2.25f), new Vector3(Mathf.Max(x, x + sx * 6), CUKUR + 4.2f, zc + 2.5f), betonDuvar2);
                A.Kutu($"Tunel_G_{sx}_{zc}", new Vector3(Mathf.Min(x, x + sx * 6), CUKUR, zc - 2.5f), new Vector3(Mathf.Max(x, x + sx * 6), CUKUR + 4.2f, zc - 2.25f), betonDuvar2);
                A.Kutu($"Tunel_Son_{sx}_{zc}", new Vector3(x + sx * 6 - 0.2f, CUKUR, zc - 2.5f), new Vector3(x + sx * 6 + 0.2f, CUKUR + 4.5f, zc + 2.5f), koyu);
            }
        // tavan (iç yüz) — merdiven ağızlarında açıklık
        var agizlar = new[] { new Rect(-MB, -MG, MB - AGIZ, 2 * MG), new Rect(AGIZ, -MG, MB - AGIZ, 2 * MG) };
        DelikliLevha("Salon_Tavan", TAVAN - 0.05f, TAVAN, tavan, new Rect(-SX, -SZ, 2 * SX, 2 * SZ), agizlar);
        // raylar
        foreach (float zc in new[] { PZ + 3.75f, -PZ - 3.75f })
            foreach (float o in new[] { -0.72f, 0.72f })
            {
                A.Kutu($"Ray_{zc}_{o}", new Vector3(-SX - 6, CUKUR, zc + o - 0.04f), new Vector3(SX + 6, CUKUR + 0.16f, zc + o + 0.04f), koyu);
                for (float x = -SX + 0.6f; x < SX; x += 1.2f)
                    if (o < 0) { var tr = A.Kutu("Travers", new Vector3(x - 0.12f, CUKUR, zc - 1.25f), new Vector3(x + 0.12f, CUKUR + 0.08f, zc + 1.25f), betonDuvar2); Object.DestroyImmediate(tr.GetComponent<Collider>()); }
            }
        // peron ortasında güney çukurundan perona basamaklar (servis yolundan gelen perona çıkabilsin)
        Merdiven2("Cukur_Basamak", new Vector3(-0.5f, PERON, -PZ + 0.02f), new Vector3(-0.5f, CUKUR, -PZ - 2.1f), 2.2f, betonDuvar2, sari);
        // peron kenarı sarı şerit, kolonlar
        foreach (int sz in new[] { -1, 1 })
        {
            var s = A.Kutu($"Peron_Serit_{sz}", new Vector3(-SX + 2, PERON, sz * PZ - 0.45f * sz - 0.0f), new Vector3(SX - 2, PERON + 0.006f, sz * PZ), sari);
            s.transform.position = new Vector3(0, PERON + 0.003f, sz * (PZ - 0.25f)); s.transform.localScale = new Vector3(2 * SX - 4, 0.006f, 0.5f);
            Object.DestroyImmediate(s.GetComponent<Collider>());
            for (float x = -24; x <= 24; x += 8) A.Kutu($"Kolon_{x}_{sz}", new Vector3(x - 0.35f, PERON, sz * 3.9f - 0.35f), new Vector3(x + 0.35f, TAVAN, sz * 3.9f + 0.35f), karo);
        }
        // merdiven kuyuları (ada peronun ortasında, iki uçta): çevresi karo duvar, giriş alt uçtan
        foreach (int sx in new[] { -1, 1 })
        {
            float xu = sx * MB, xa = sx * MA;
            Merdiven($"Merdiven_{sx}", xu, xa, 0f, PERON, -MG + 0.1f, MG - 0.1f, betonDuvar2, koyu);
            A.Duvar($"Kuyu_K_{sx}", 'x', MG + 0.1f, Mathf.Min(xu, xa), Mathf.Max(xu, xa), PERON, TAVAN, karo, 0.2f);
            A.Duvar($"Kuyu_G_{sx}", 'x', -MG - 0.1f, Mathf.Min(xu, xa), Mathf.Max(xu, xa), PERON, TAVAN, karo, 0.2f);
            A.Duvar($"Kuyu_Son_{sx}", 'z', xu + sx * 0.15f, -MG - 0.2f, MG + 0.2f, PERON, 0f, karo, 0.3f);
            // korkuluk (merdiven boyunca, iki yanda)
            foreach (float z in new[] { MG - 0.05f, -MG + 0.05f })
                EgikKutu($"Korkuluk_{sx}_{z}", new Vector3(xu, 0.95f, z), new Vector3(xa, PERON + 0.95f, z), 0.05f, 0.05f, koyu, false);
            // turnike hattı ve bilet otomatı
            FabKoy("P_HDRP_RSG_Subway_Turnstile_Separate_01", new Vector3(sx * 12.5f, PERON, -2.6f), 90);
            FabKoy("P_HDRP_RSG_Subway_Ticket_Vending_01", new Vector3(sx * 12.5f, PERON, 3.9f), sx > 0 ? 180 : 0);
            FabKoy("SM_Crate_01c", new Vector3(sx * 7.5f, PERON, 0.3f), 90);   // bilgi panosu kaldırıldı (ekranı renkli blok yapıyordu)
            FabKoy(sx > 0 ? "P_HDRP_RSG_Subway_Vending_Machine_Snacks" : "P_HDRP_RSG_Subway_Vending_Machine_Water", new Vector3(sx * 3.2f, PERON, -3.3f), 0);
            FabKoy("P_HDRP_RSG_Subway_Help_Point_01", new Vector3(sx * 20f, PERON, -4.5f), 0);
            FabKoy("P_HDRP_RSG_Subway_Charging_01", new Vector3(sx * 20f, PERON, 4.5f), 180);
            FabKoy("Metro Fan", new Vector3(sx * (SX - 0.6f), -4.2f, 0f), sx > 0 ? -90 : 90);
        }
        FabKoy("P_HDRP_RSG_Subway_Lightbox_01", new Vector3(0, PERON, 3.6f), 180);
        FabKoy("SM_Crate_01a", new Vector3(-1.5f, PERON, 1.5f), 20); FabKoy("SM_Boxes_02a", new Vector3(1.6f, PERON, -1.2f), -15);
        FabKoy("SM_ConstructionPylons_01a", new Vector3(-9.5f, PERON, -4.2f), 0); FabKoy("SM_ConstructionPylons_01b", new Vector3(10.4f, PERON, 4.3f), 40);
        FabKoy("Concrete_Barrier_1", new Vector3(-4f, CUKUR, -PZ - 3.75f), 90); FabKoy("Metal_Barrier_1", new Vector3(6f, CUKUR, -PZ - 3.75f), 90);
        FabKoy("SM_OilBarrel_01a", new Vector3(-14f, CUKUR, -SZ + 1f), 0); FabKoy("SM_PlasticBarrel_01a", new Vector3(15f, CUKUR, -SZ + 1.1f), 30);

        // vagon: kuzey hatta, rayların üstünde
        var vp = VagonPrefab();
        if (vp)
        {
            var v = (GameObject)PrefabUtility.InstantiatePrefab(vp); v.transform.SetParent(fabKok);
            var b = Sinir(v); if (b.size.z > b.size.x) { v.transform.rotation = Quaternion.Euler(0, 90, 0); b = Sinir(v); }
            v.transform.position += new Vector3(-2f - b.center.x, CUKUR + 0.16f - b.min.y, PZ + 3.75f - b.center.z);
            foreach (var mf in v.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh && !mf.GetComponent<Collider>() && mf.GetComponent<Renderer>() && !mf.name.StartsWith("TX_") && mf.sharedMesh.bounds.size.magnitude > 0.4f && !mf.name.Contains("LOD1") && !mf.name.Contains("LOD2"))
                    mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            foreach (var t in v.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
            Debug.Log($"METRO vagon boyut={Sinir(v).size}");
        }

        // yeraltı ışıkları: peron üstünde floresan sırası, hat duvarında aplikler
        int li = 0;
        for (float x = -28; x <= 28; x += 4)
            foreach (float z in new[] { -2.9f, 2.9f })
            {
                if (Mathf.Abs(x) > AGIZ - 1 && Mathf.Abs(x) < MB + 1 && Mathf.Abs(z) < MG + 1) continue;
                var f = A.Kutu("Floresan", new Vector3(x - 0.65f, TAVAN - 0.1f, z - 0.07f), new Vector3(x + 0.65f, TAVAN - 0.05f, z + 0.07f), floresan); Object.DestroyImmediate(f.GetComponent<Collider>());
                bool golgeli = li % 3 == 0;
                var l = A.Isik("Peron_Lamba", LightType.Spot, new Vector3(x, TAVAN - 0.15f, z), new Vector3(90, 0, 0), 3350, 4000, 12, golgeli);   // T8 36 W floresan: 3350 lm, 4000 K
                l.spotAngle = 125; l.innerSpotAngle = 60;   // zeminde belirgin ışık havuzları, aralarda gölge
                var lhd = l.GetComponent<HDAdditionalLightData>(); lhd.shapeRadius = 0.15f;   // tüp boyu: yumuşak gölge kenarı
                if (golgeli) { lhd.shadowResolution.useOverride = true; lhd.shadowResolution.@override = 512; }
                if (li == 9 || li == 22)   // arızalı floresan: söner, çakar
                { var ft = f.AddComponent<FloresanTitreme>(); ft.isik = l; ft.tup = f.GetComponent<Renderer>(); ft.acik = floresan; ft.kapali = sondu; ft.bozukluk = 0.35f; }
                li++;
            }
        for (float x = -26; x <= 26; x += 8)
            foreach (int sz in new[] { -1, 1 })
            {
                var f = A.Kutu("Aplik", new Vector3(x - 0.4f, -3.3f, sz * (SZ - 0.2f) - 0.08f), new Vector3(x + 0.4f, -3.2f, sz * (SZ - 0.2f) + 0.08f), floresan); Object.DestroyImmediate(f.GetComponent<Collider>());
                var l = A.Isik("Hat_Lamba", LightType.Point, new Vector3(x, -3.45f, sz * (SZ - 0.5f)), Vector3.zero, 500, 3800, 8, false);
            }
        // sekme dolgusu: zeminden tavana yansıyan ışığı taklit eden zayıf, gölgesiz, sıcak ışıklar (fırınlanmış GI yerine)
        for (float x = -24; x <= 24; x += 8)
        {
            A.Isik("Sekme_Peron", LightType.Point, new Vector3(x, PERON + 0.4f, 0), Vector3.zero, 320, 3600, 9, false);
            foreach (int sz in new[] { -1, 1 }) A.Isik("Sekme_Hat", LightType.Point, new Vector3(x + 4, CUKUR + 0.5f, sz * (PZ + 3.5f)), Vector3.zero, 120, 3400, 6, false);
        }
        // vagon içi tavan ışığı (açık kapılardan dışarı süzülür)
        foreach (float x in new[] { -8f, -2f, 4f }) A.Isik("Vagon_Ici", LightType.Point, new Vector3(x, CUKUR + 3.3f, PZ + 3.75f), Vector3.zero, 450, 5200, 5, false);
        // gerçek zamanlı yansıma probları: metal ve karo gökyüzünü değil istasyonu yansıtsın (açılışta bir kez çizilir)
        foreach (float x in new[] { -21f, 0f, 21f })
        {
            var pg = new GameObject("Yansima_Probu"); pg.transform.SetParent(A.isiklar); pg.transform.position = new Vector3(x, PERON + 1.8f, 0);
            pg.AddComponent<ReflectionProbe>(); var hp = pg.AddComponent<HDAdditionalReflectionData>();
            hp.mode = ProbeSettings.Mode.Realtime; hp.realtimeMode = ProbeSettings.RealtimeMode.OnEnable;
            hp.influenceVolume.shape = InfluenceShape.Box; hp.influenceVolume.boxSize = new Vector3(22f, TAVAN - CUKUR + 0.5f, 2 * SZ);
            hp.influenceVolume.boxBlendDistancePositive = Vector3.one * 2f; hp.influenceVolume.boxBlendDistanceNegative = Vector3.one * 2f;
            pg.transform.position = new Vector3(x, (TAVAN + CUKUR) / 2, 0);
        }
        foreach (int sx in new[] { -1, 1 })
        {
            var l = A.Isik("Merdiven_Lamba", LightType.Spot, new Vector3(sx * 18f, TAVAN - 0.2f, 0), new Vector3(90, 0, 0), 1400, 4300, 8, true); l.spotAngle = 140;
            var t = A.Isik("Tunel_Lamba", LightType.Point, new Vector3(sx * (SX + 3), CUKUR + 3.8f, PZ + 3.75f), Vector3.zero, 220, 3000, 6, false);
            var t2 = A.Isik("Tunel_Lamba", LightType.Point, new Vector3(sx * (SX + 3), CUKUR + 3.8f, -PZ - 3.75f), Vector3.zero, 220, 3000, 6, false);
        }

        // ================= YÜZEY: şantiye (kompakt 68 × 44 m) =================
        const float GX = 34f, GZ = 22f;
        // servis kuyusu (üçüncü yol): yüzeyden güney ray çukuruna inen merdiven (x -9 → +1), dipte salona açılan kısa koridor
        const float KZ0 = -14.4f, KZ1 = -12.6f;
        var delik = new[] { new Rect(-MB, -MG - 0.1f, MB - AGIZ, 2 * MG + 0.2f), new Rect(AGIZ, -MG - 0.1f, MB - AGIZ, 2 * MG + 0.2f), new Rect(-9f, KZ0, 4.5f, KZ1 - KZ0) };
        DelikliLevha("Zemin", TAVAN, 0f, asfalt, new Rect(-GX - 2, -GZ - 2, 2 * GX + 4, 2 * GZ + 4), delik);
        A.Kutu("Toprak_Orta", new Vector3(-13, 0, -21), new Vector3(13, 0.015f, -4), camur);
        A.Kutu("Toprak_Kuzey", new Vector3(-19, 0, 14), new Vector3(19, 0.015f, 21), camur);
        A.Kutu("Beton_Bati", new Vector3(-GX, 0, -9), new Vector3(-27, 0.02f, 9), beton);
        A.Kutu("Beton_Dogu", new Vector3(27, 0, -9), new Vector3(GX, 0.02f, 9), beton);
        A.Duvar("Cevre_K", 'x', GZ + 0.2f, -GX - 0.4f, GX + 0.4f, 0, 4, tugla, 0.4f);
        A.Duvar("Cevre_G", 'x', -GZ - 0.2f, -GX - 0.4f, GX + 0.4f, 0, 4, tugla, 0.4f);
        A.Duvar("Cevre_B", 'z', -GX - 0.2f, -GZ - 0.2f, GZ + 0.2f, 0, 4, tugla, 0.4f);
        A.Duvar("Cevre_D", 'z', GX + 0.2f, -GZ - 0.2f, GZ + 0.2f, 0, 4, tugla, 0.4f);

        // merdiven ağızları: korkuluk (giriş batıdan/doğudan), saçak, parlak ağız lambası (oyuncuyu yönlendirir)
        foreach (int sx in new[] { -1, 1 })
        {
            float x0 = sx * MB, x1 = sx * AGIZ;
            foreach (float z in new[] { -MG - 0.15f, MG + 0.15f })
                A.Kutu($"Agiz_Duvar_{sx}_{z}", new Vector3(Mathf.Min(x0, x1), 0, z - 0.12f), new Vector3(Mathf.Max(x0, x1), 1.05f, z + 0.12f), betonDuvar);
            A.Kutu($"Agiz_Son_{sx}", new Vector3(x1 - 0.12f, 0, -MG - 0.27f), new Vector3(x1 + 0.12f, 1.05f, MG + 0.27f), betonDuvar);
            A.Kutu($"Sacak_{sx}", new Vector3(Mathf.Min(x0, x1) - 0.4f, 3.1f, -MG - 0.6f), new Vector3(Mathf.Max(x0, x1) + 0.4f, 3.25f, MG + 0.6f), sac);
            foreach (float xx in new[] { x0, x1 }) foreach (float z in new[] { -MG - 0.4f, MG + 0.4f })
                    A.Kutu($"Sacak_Direk", new Vector3(xx - 0.08f, 1.05f, z - 0.08f), new Vector3(xx + 0.08f, 3.1f, z + 0.08f), koyu);
            var ml = A.Isik("Agiz_Lamba", LightType.Spot, new Vector3((x0 + x1) / 2, 3.0f, 0), new Vector3(90, 0, 0), 2600, 4000, 9, true); ml.spotAngle = 120;
            FabKoy("Metal_Barrier_2", new Vector3(sx * 28f, 0, -5f), 90); FabKoy("Metal_Barrier_2", new Vector3(sx * 28f, 0, 5f), 90);
        }

        // --- orta: yarım kalmış iki katlı beton bina (x -9..9, z 3..13; üst kat 3,4 m) ---
        const float BK = 3.4f;
        A.Kutu("Bina_Taban", new Vector3(-9.2f, 0, 2.8f), new Vector3(9.2f, 0.15f, 13.2f), beton);
        foreach (float x in new[] { -9f, -3f, 3f, 9f }) foreach (float z in new[] { 3f, 8f, 13f })
                A.Kutu("Bina_Kolon", new Vector3(x - 0.2f, 0.15f, z - 0.2f), new Vector3(x + 0.2f, BK, z + 0.2f), betonDuvar2);
        DelikliLevha("Bina_UstKat", BK, BK + 0.25f, beton, new Rect(-9.2f, 2.8f, 18.4f, 10.4f), new Rect(1.6f, 2.8f, 7.0f, 1.9f));
        Merdiven2("Bina_Merdiven", new Vector3(8.6f, BK + 0.25f, 3.75f), new Vector3(2.2f, 0.15f, 3.75f), 1.5f, betonDuvar2, koyu);
        A.Duvar("Bina_Parapet_K", 'x', 12.95f, -9.2f, 9.2f, BK + 0.25f, BK + 1.25f, betonDuvar, 0.2f, new A.Bosluk(-1.5f, 3f, BK + 0.25f, BK + 0.75f));
        A.Duvar("Bina_Parapet_B", 'z', -9.05f, 2.8f, 13.2f, BK + 0.25f, BK + 1.25f, betonDuvar, 0.2f, new A.Bosluk(6f, 2.5f, BK + 0.25f, BK + 1.25f));
        A.Duvar("Bina_Parapet_D", 'z', 9.05f, 4.8f, 13.2f, BK + 0.25f, BK + 1.25f, betonDuvar, 0.2f);
        A.Duvar("Bina_Tugla_1", 'x', 8f, -9f, -3f, 0.15f, BK, tugla, 0.25f, new A.Bosluk(-7.2f, 1.25f, 0.15f, 2.3f));            // yarım örülmüş tuğla duvarlar
        A.Duvar("Bina_Tugla_2", 'z', 0f, 8f, 13f, 0.15f, 2.2f, tugla, 0.25f, new A.Bosluk(9.6f, 1.3f, 0.15f, 2.2f));
        A.Duvar("Bina_Tugla_3", 'x', 13f, 3f, 9f, 0.15f, 1.4f, tugla, 0.25f);
        FabKoy("SM_BrickPaletteStack_01a", new Vector3(-6f, 0.15f, 5.2f), 10); FabKoy("SM_CinderStack_Pallete_01a", new Vector3(5f, 0.15f, 10f), 0);
        FabKoy("SM_ConcreteBag_03a", new Vector3(-5.5f, 0.15f, 11f), 20); FabKoy("SM_Ladder_01b", new Vector3(-1f, 0.15f, 12.5f), 0);
        FabKoy("SM_Plywood_04a", new Vector3(6.5f, BK + 0.25f, 11.5f), 30); FabKoy("SM_Boxes_02a", new Vector3(-6f, BK + 0.25f, 9f), 0); FabKoy("SM_CableReel_01a", new Vector3(-2f, BK + 0.25f, 6f), 40);
        FabKoy("SM_LightGenerator_01b", new Vector3(-12.5f, 0, 9f), 90);
        // iskele (kuzey yüzü)
        foreach (float x in new[] { -8f, -4f, 0f, 4f }) { FabKoy("SM_Structural_Beam_01b", new Vector3(x, 0, 13.9f), 0); }
        FabKoy("SM_Structural_Beam_01d", new Vector3(-6f, 3.7f, 13.9f), 0); FabKoy("SM_Structural_Beam_01d", new Vector3(2f, 3.7f, 13.9f), 0);
        var bl = A.Isik("Bina_Lamba", LightType.Spot, new Vector3(0, BK - 0.2f, 8f), new Vector3(90, 0, 0), 1800, 4200, 8, true); bl.spotAngle = 120;

        // --- kuzey: konteyner labirenti + trafo ---
        FabKoy("SM_FreightContainer_01a", new Vector3(-14f, 0, 16.5f), 0); FabKoy("SM_FreightContainer_01a", new Vector3(-14f, 2.62f, 16.5f), 3);
        FabKoy("SM_FreightContainer_01a", new Vector3(-5f, 0, 18.5f), 90);
        FabKoy("SM_FreightContainer_01a", new Vector3(6f, 0, 16.5f), 0);
        FabKoy("SM_FreightContainer_01a", new Vector3(15f, 0, 18.5f), 90); FabKoy("SM_FreightContainer_01a", new Vector3(15f, 2.62f, 18.5f), 88);
        FabKoy("SM_Electrical_Substation", new Vector3(-26f, 0, 17.5f), 180, 0);
        FabKoy("SM_PortableWaterTank_01a", new Vector3(1f, 0, 20.5f), 0); FabKoy("SM_Rebar_01a", new Vector3(10f, 0, 20.5f), 0); FabKoy("SM_Tarp_01b", new Vector3(-9f, 0, 20.5f), 0);
        FabKoy("SM_asset_04", new Vector3(25f, 0, 17f), -20);

        // --- batı/doğu kanatlar: siperler ---
        FabKoy("SM_ConcretePipe_02a", new Vector3(-15f, 0, -1f), 90); FabKoy("SM_ConcretePipe_03a", new Vector3(15f, 0, 1f), 30);
        FabKoy("Concrete_Barrier_2", new Vector3(-17f, 0, 5.5f), 90); FabKoy("Concrete_Barrier_3", new Vector3(17f, 0, -5.5f), 90);
        FabKoy("SM_BrickPaletteStack_01c", new Vector3(17f, 0, 6f), -10); FabKoy("SM_BrickPaletteStack_01b", new Vector3(-17f, 0, -6f), 80);
        FabKoy("SM_OilBarrel_01a", new Vector3(-12f, 0, -1.5f), 0); FabKoy("SM_OilBarrel_01a", new Vector3(-11.3f, 0, -0.9f), 0); FabKoy("SM_GasCan_01a", new Vector3(-12.6f, 0, -0.7f), 30);
        FabKoy("SM_LightGenerator_01a", new Vector3(13f, 0, -2f), -90);
        FabKoy("SM_Trafficbarrier_01a", new Vector3(-22f, 0, -12f), 90); FabKoy("SM_Trafficbarrier_01a", new Vector3(22f, 0, 12f), 90);
        FabKoy("SM_Roadblock_01a", new Vector3(-23f, 0, 11f), 0); FabKoy("SM_Roadblock_02a", new Vector3(23f, 0, -11f), 0);

        // --- güney: servis kuyusu ağzı, kazı alanı, konteyner, şantiye tuvaletleri ---
        A.Duvar("Kuyu_Agiz_K", 'x', KZ1 + 0.12f, -9.2f, -4.3f, 0, 1.05f, betonDuvar, 0.24f);
        A.Duvar("Kuyu_Agiz_G", 'x', KZ0 - 0.12f, -9.2f, -4.3f, 0, 1.05f, betonDuvar, 0.24f);
        A.Kutu("Kuyu_Agiz_Son", new Vector3(-4.42f, 0, KZ0 - 0.24f), new Vector3(-4.18f, 1.05f, KZ1 + 0.24f), betonDuvar);
        var kl = A.Isik("Kuyu_Lamba", LightType.Spot, new Vector3(-7f, 3.2f, (KZ0 + KZ1) / 2), new Vector3(90, 0, 0), 2200, 4000, 10, true); kl.spotAngle = 110;
        FabKoy("SM_LightGenerator_01b", new Vector3(-11.5f, 0, -16f), 0); FabKoy("SM_ConstructionPylons_01a", new Vector3(-10f, 0, -12f), 0); FabKoy("SM_ConstructionPylons_01b", new Vector3(-10.2f, 0, -15f), 20);
        FabKoy("SM_FreightContainer_01a", new Vector3(7f, 0, -16f), 90); FabKoy("SM_FreightContainer_01a", new Vector3(12f, 0, -8.5f), 180);
        FabKoy("SM_Dumpster_01a", new Vector3(-16f, 0, -19.5f), 0); FabKoy("SM_Portapotty_01a", new Vector3(17.2f, 0, -20.5f), 0); FabKoy("SM_Portapotty_01b", new Vector3(18.7f, 0, -20.5f), 0);
        FabKoy("SM_ConcreteMixer_01a", new Vector3(1f, 0, -19f), 40); FabKoy("SM_WheelBarrel_01a", new Vector3(3f, 0, -18f), 120); FabKoy("SM_Spool_01b", new Vector3(-1.5f, 0, -8f), 60);
        FabKoy("SM_ConcretePipe_01a", new Vector3(3f, 0, -6f), 0); FabKoy("SM_CinderStack_Pallete_01a", new Vector3(-4f, 0, -6.5f), 0);
        FabKoy("SM_asset_03", new Vector3(24f, 0, -17f), 160); FabKoy("Concrete_Barrier_1", new Vector3(-2f, 0, -12f), 90);

        // --- çevre: şantiye çiti, sokak lambaları, sarmaşık ---
        Dizi("SM_construction_fence_01a", new Vector3(-12f, 0, 21.4f), new Vector3(12f, 0, 21.4f), 0);
        foreach (var x in new[] { -24f, 0f, 24f }) { FabKoy("Street_Light_A_01", new Vector3(x, 0, GZ - 0.8f), 180); FabKoy("Street_Light_A_01", new Vector3(x, 0, -GZ + 0.8f), 0); }
        FabKoy("SM_ivy_03", new Vector3(-30f, 0, GZ - 0.4f), 0); FabKoy("SM_ivy_05", new Vector3(28f, 0, -GZ + 0.4f), 180); FabKoy("SM_ivy_01", new Vector3(GX - 0.4f, 0, 10f), -90);
        // doğma bölgeleri (doğma kümeleri): takım sandıkları, projektör
        foreach (int sx in new[] { -1, 1 })
        {
            FabKoy("VV_MilitaryCrate", new Vector3(sx * 31.5f, 0, 8.5f), 0); FabKoy("VV_Weapon_Supply_Crate", new Vector3(sx * 31.8f, 0, -8.5f), 90);
            FabKoy("VV_ammo_crate", new Vector3(sx * 29.5f, 0, -10f), 20); FabKoy("VV_Medical_Crate", new Vector3(sx * 29.8f, 0, 10.2f), 0);
            FabKoy("SM_Light_Stand_02a", new Vector3(sx * 33.2f, 0, 5.5f), sx > 0 ? -120 : 120);   // doğma noktalarının dışında
        }
        // duvar dışı arka plan binaları
        HaritaHazir.Koy("sovyet_apartman", new Vector3(-8f, 0, 44f), 180, 40f, 'x', A.esyalar); HaritaHazir.Koy("sovyet_apartman", new Vector3(58f, 0, 4f), -90, 40f, 'x', A.esyalar);
        HaritaHazir.Koy("endustri_bina", new Vector3(-50f, 0, 0f), 90, 22f, 'x', A.esyalar); HaritaHazir.Koy("depo_bina", new Vector3(10f, 0, -38f), 0, 30f, 'x', A.esyalar);

        // ================= servis kuyusu (yeraltı kısmı) =================
        Merdiven2("Servis_Merdiven", new Vector3(-9f, 0f, (KZ0 + KZ1) / 2), new Vector3(1f, CUKUR, (KZ0 + KZ1) / 2), KZ1 - KZ0 - 0.2f, betonDuvar2, koyu);
        A.Kutu("Servis_Dip", new Vector3(0.8f, CUKUR - 0.4f, KZ0), new Vector3(3.6f, CUKUR, -SZ), beton);
        A.Duvar("Servis_G", 'x', KZ0 - 0.15f, -9.4f, 3.75f, CUKUR - 0.4f, 0f, betonDuvar2, 0.3f);
        A.Duvar("Servis_K", 'x', KZ1 + 0.15f, -9.4f, 0.8f, CUKUR - 0.4f, TAVAN, betonDuvar2, 0.3f);
        A.Kutu("Servis_Bas", new Vector3(-9.6f, CUKUR - 0.4f, KZ0 - 0.3f), new Vector3(-9.2f, 0f, KZ1 + 0.3f), betonDuvar2);
        A.Kutu("Servis_Son", new Vector3(3.6f, CUKUR - 0.4f, KZ0 - 0.3f), new Vector3(3.9f, TAVAN, -SZ), betonDuvar2);
        A.Kutu("Servis_Koridor_B", new Vector3(0.65f, CUKUR - 0.4f, KZ1), new Vector3(0.95f, TAVAN, -SZ), betonDuvar2);
        A.Kutu("Servis_Tavan", new Vector3(-4.5f, TAVAN - 0.05f, KZ0 - 0.3f), new Vector3(3.9f, TAVAN, -SZ), tavan);
        var sl = A.Isik("Servis_Lamba", LightType.Point, new Vector3(2.2f, CUKUR + 2.6f, -12.6f), Vector3.zero, 700, 3600, 6, false);
        var sl2 = A.Isik("Servis_Lamba", LightType.Point, new Vector3(-3.5f, -3.4f, (KZ0 + KZ1) / 2), Vector3.zero, 500, 3600, 6, false);
        // ================= güneş + gökyüzü =================
        var gunes = new GameObject("Gunes").AddComponent<Light>(); gunes.gameObject.AddComponent<HDAdditionalLightData>(); gunes.transform.SetParent(A.isiklar);
        gunes.type = LightType.Directional; gunes.lightUnit = LightUnit.Lux; gunes.intensity = 90000f; gunes.useColorTemperature = true; gunes.colorTemperature = 5600; gunes.color = Color.white;
        gunes.shadows = LightShadows.Soft; gunes.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
        var ghd = gunes.GetComponent<HDAdditionalLightData>(); ghd.shadowResolution.useOverride = true; ghd.shadowResolution.@override = 2048; ghd.angularDiameter = 0.53f;

        if (!File.Exists(PROFIL)) AssetDatabase.CopyAsset(KOK + "/Settings/BodycamProfil.asset", PROFIL);
        var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PROFIL);
        string hy = KOK + "/Hazir/HDRI/factory_yard_2k.exr";
        var ti = (TextureImporter)AssetImporter.GetAtPath(hy);
        if (ti.textureShape != TextureImporterShape.TextureCube) { ti.textureShape = TextureImporterShape.TextureCube; ti.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap; ti.SaveAndReimport(); }
        var sky = IsikGercekci.Bilesen<HDRISky>(p);
        sky.hdriSky.Override(AssetDatabase.LoadAssetAtPath<Cubemap>(hy)); sky.exposure.Override(13.5f); sky.multiplier.Override(1f); sky.rotation.Override(120f);
        var ve = IsikGercekci.Bilesen<VisualEnvironment>(p); ve.skyType.Override((int)SkyType.HDRI); ve.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
        if (p.TryGet<GradientSky>(out var gs)) gs.active = false;
        EditorUtility.SetDirty(p); AssetDatabase.SaveAssets();
        IsikGercekci.DisMekan = true;
        var oyuncu = A.OyuncuKur(new Vector3(-30f, 0, 0), 90, PROFIL);
        oyuncu.AddComponent<OyuncuItici>();
        var engel = oyuncu.AddComponent<UnityEngine.AI.NavMeshObstacle>(); engel.shape = UnityEngine.AI.NavMeshObstacleShape.Capsule; engel.radius = 0.35f; engel.height = 1.8f; engel.center = new Vector3(0, 0.9f, 0); engel.carving = false;
        var fener = GameObject.Find("Fener"); if (fener) fener.GetComponent<Light>().enabled = false;

        Directory.CreateDirectory(KOK + "/Scenes");
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), SAHNE);

        var bilgi = new AvluKurucu.Bilgi
        {
            sinir = new Bounds(new Vector3(0, -3, 0), new Vector3(2 * SX + 16, 22, 2 * GZ + 4)),
            dog0 = new[] { new Vector3(-30.5f, 0, -3.5f), new Vector3(-30.5f, 0, 3.5f), new Vector3(-32.5f, 0, -1.5f), new Vector3(-32.5f, 0, 1.5f), new Vector3(-29.5f, 0, 0f) },
            dog1 = new[] { new Vector3(30.5f, 0, -3.5f), new Vector3(30.5f, 0, 3.5f), new Vector3(32.5f, 0, -1.5f), new Vector3(32.5f, 0, 1.5f), new Vector3(29.5f, 0, 0f) },
            yon0 = 90, yon1 = -90,
        };
        Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        Vector3[] Ayna(Vector3[] r) => r.Select(v => new Vector3(-v.x, v.y, v.z)).ToArray();
        var kuzey = new[] { V(-29, 0, 8), V(-18, 0, 12), V(-9, 0, 15.2f), V(0, 0, 15.2f), V(9, 0, 15.2f), V(19, 0, 11), V(29, 0, 7) };
        var orta = new[] { V(-29, 0, -5), V(-13, 0, 6), V(-6, 0, 6), V(3, 0, 9.5f), V(12, 0, 6), V(29, 0, -4) };
        var guney = new[] { V(-29, 0, -8), V(-14, 0, -10), V(-4, 0, -9.5f), V(5, 0, -10), V(15, 0, -14), V(29, 0, -8) };
        var alt = new[] { V(-28, 0, 0), V(-14, PERON, 2.0f), V(-2, PERON, 2.6f), V(10, PERON, 2.4f), V(15, PERON, 0f), V(28, 0, 0) };
        var servis = new[] { V(-29, 0, -8), V(-11, 0, (KZ0 + KZ1) / 2), V(2.2f, CUKUR, -12.4f), V(1f, CUKUR, -8f), V(-0.5f, PERON, -3.5f), V(15, PERON, 0f), V(28, 0, 0) };
        bilgi.rota0 = new[] { kuzey, alt, guney, servis, orta };
        var servis1 = new[] { V(29, 0, -8), V(12, 0, -12.5f), V(-11, 0, (KZ0 + KZ1) / 2), V(2.2f, CUKUR, -12.4f), V(1f, CUKUR, -8f), V(-0.5f, PERON, -3.5f), V(-15, PERON, 0f), V(-28, 0, 0) };   // kuyu yalnız batıda
        bilgi.rota1 = new[] { Ayna(kuzey), Ayna(alt), Ayna(guney), servis1, Ayna(orta) };
        // raunt kipleri: A = yarım binanın kuzeybatı odası (yüzey), B = peronun batı yarısı, sandığın yanı (yeraltı)
        bilgi.bomba = new[] { V(-4.5f, 0.15f, 10.6f), V(-8.5f, PERON, -1.2f) };
        bilgi.rehine = new[] { V(5f, 0.15f, 11f), V(9.5f, PERON, -1.5f), V(14f, 0, -14f) };   // binanın doğu odası, peronun doğusu, güneydoğu kazı alanı
        bilgi.kurtarma = V(-30.5f, 0, 0); bilgi.kurtarmaBoyut = new Vector3(8f, 4f, 17f);
        bilgi.kapilar = new[] { (V(-7.2f, 0.15f, 8f), 0f, 1.25f, false), (V(0f, 0.15f, 9.6f), -90f, 1.3f, false),
                                (V(0.95f, CUKUR, -SZ), 0f, 1.32f, true), (V(3.6f, CUKUR, -SZ), 180f, 1.32f, true) };   // bina iç kapıları, servis koridoru çift kanat
        // teşhis: HDRP'de çalışmayan (pembe) malzemeler
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            foreach (var m in r.sharedMaterials)
                if (m && (!m.shader || !m.shader.isSupported || m.shader.name.Contains("Error") || (!m.shader.name.StartsWith("HDRP") && !m.shader.name.StartsWith("Shader Graphs") && !m.shader.name.StartsWith("Hidden/Bodycam"))))
                    Debug.Log($"PEMBE {r.name} malzeme={m.name} shader={(m.shader ? m.shader.name : "yok")} yol={AssetDatabase.GetAssetPath(m)}");
        Debug.Log("TAMAM metro kuruldu");
        return bilgi;
    }

    public const string SAHNE2 = KOK + "/Scenes/Istasyon.unity";

    /// <summary>İkinci harita "Metro İstasyonu" (tamamen yeraltı, ≈60 × 22 m, iki kat):
    /// ada peron (y 0) + iki hatta kaydırılmış iki tren; uzun duvarlar boyunca galeriler (y 4) ve ortada köprü;
    /// uçlarda gişe katları (doğma noktaları, turnikeler) ve perona inen merdivenler; ray çukurları alçak yan yol.</summary>
    public static AvluKurucu.Bilgi KurIstasyon()
    {
        ShaderUtil.allowAsyncCompilation = false;
        FabDonustur.Hepsi();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        A.M.Clear(); A.MalzemeleriHazirla(); HaritaHazir.kuruldu = false;
        A.kok = new GameObject("Mekan").transform; A.isiklar = new GameObject("Isiklar").transform; A.esyalar = new GameObject("Esyalar").transform;
        fabKok = new GameObject("FabModeller").transform; prefablar = null;
        Malzemeler.DokuAyarla(); AssetDatabase.Refresh();
        Material beton = Mat("concrete_floor_worn_001", 0.35f), karo = Mat("long_white_tiles", 0.9f), tavan = Mat("ceiling_interior", 0.5f),
                 betonDuvar = Mat("concrete_wall_008", 0.4f), betonDuvar2 = Mat("concrete_wall_006", 0.45f), sac = Mat("metal_plate", 0.5f),
                 izgara = Mat("metal_grate_rusty", 0.5f), peronZemin = Mat("large_grey_tiles", 1.2f), tugla = Mat("red_brick_03", 0.5f);
        Material sari = Renkli(sac, "Peron_Sari", new Color(1.6f, 1.2f, 0.15f)), koyu = A.M["M_Metal"];
        var floresan = Malzemeler.Isiyan("Floresan_Metro", new Color(1f, 0.97f, 0.9f), 9f); var sondu = Malzemeler.Isiyan("Floresan_Sonuk", new Color(0.3f, 0.3f, 0.3f), 0.05f);
        const float X = 30f, Z = 11f, P = 5f, C = -1.2f, G = 4f, T = 7.5f;   // salon yarı boyları, ada peron yarı genişliği, çukur, galeri katı, tavan
        const float GZ0 = 7.5f;                                                // galeri iç kenarı |z|

        // --- peron katı ---
        A.Kutu("Salon_Taban", new Vector3(-X - 6, C - 0.4f, -Z), new Vector3(X + 6, C, Z), beton);
        A.Kutu("Ada_Peron", new Vector3(-X + 2, C, -P), new Vector3(X - 2, 0, P), peronZemin);
        foreach (int sx in new[] { -1, 1 })
        {
            A.Kutu($"Uc_Gecit_{sx}", new Vector3(sx > 0 ? X - 2 : -X, C, -Z), new Vector3(sx > 0 ? X : -X + 2, 0, Z), beton);
            foreach (int sz in new[] { -1, 1 })
            {
                float x0 = sx * (X - 6), x1 = sx * (X - 2), z0 = sz > 0 ? P + 0.6f : -Z + 0.6f, z1 = sz > 0 ? Z - 0.6f : -P - 0.6f;
                EgikKutu($"Cukur_Rampa_{sx}_{sz}", new Vector3(x0, C - 0.05f, (z0 + z1) / 2), new Vector3(x1, -0.05f, (z0 + z1) / 2), 0.1f, z1 - z0, izgara);
            }
        }
        A.Duvar("Salon_K", 'x', Z, -X - 6, X + 6, C, T, karo, 0.3f);
        A.Duvar("Salon_G", 'x', -Z, -X - 6, X + 6, C, T, karo, 0.3f);
        A.Duvar("Salon_B", 'z', -X - 6, -Z, Z, C, T, betonDuvar, 0.3f);
        A.Duvar("Salon_D", 'z', X + 6, -Z, Z, C, T, betonDuvar, 0.3f);
        A.Kutu("Salon_Tavan", new Vector3(-X - 6, T, -Z), new Vector3(X + 6, T + 0.3f, Z), tavan);
        foreach (float zc in new[] { P + 3f, -P - 3f })
            foreach (float o in new[] { -0.72f, 0.72f })
            {
                A.Kutu($"Ray_{zc}_{o}", new Vector3(-X - 6, C, zc + o - 0.04f), new Vector3(X + 6, C + 0.16f, zc + o + 0.04f), koyu);
                if (o < 0) for (float x = -X + 0.6f; x < X; x += 1.2f) { var tr = A.Kutu("Travers", new Vector3(x - 0.12f, C, zc - 1.25f), new Vector3(x + 0.12f, C + 0.08f, zc + 1.25f), betonDuvar2); Object.DestroyImmediate(tr.GetComponent<Collider>()); }
            }
        foreach (int sz in new[] { -1, 1 })
        {
            var s2 = A.Kutu($"Peron_Serit_{sz}", Vector3.zero, Vector3.one, sari); s2.transform.position = new Vector3(0, 0.003f, sz * (P - 0.25f)); s2.transform.localScale = new Vector3(2 * X - 4, 0.006f, 0.5f); Object.DestroyImmediate(s2.GetComponent<Collider>());
            foreach (float x in new[] { -20f, -14f, 14f, 20f }) A.Kutu($"Kolon_{x}_{sz}", new Vector3(x - 0.35f, 0, sz * 3.9f - 0.35f), new Vector3(x + 0.35f, T, sz * 3.9f + 0.35f), karo);   // köprü ve merdivenlerin önü açık
        }

        // --- galeriler (y 4) + köprü ---
        foreach (int sz in new[] { -1, 1 })
        {
            float zi = sz * GZ0, zo = sz * Z;
            A.Kutu($"Galeri_{sz}", new Vector3(-X + 6, G - 0.3f, Mathf.Min(zi, zo)), new Vector3(X - 6, G, Mathf.Max(zi, zo)), beton);
            A.Kutu($"Galeri_Alt_{sz}", new Vector3(-X + 6, G - 0.32f, Mathf.Min(zi, zo)), new Vector3(X - 6, G - 0.3f, Mathf.Max(zi, zo)), tavan);
            // korkuluk: cam yerine çelik + alçak beton (atış ve görüş açık)
            A.Duvar($"Galeri_Parapet_{sz}", 'x', zi - sz * 0.1f, -X + 6, X - 6, G, G + 0.55f, betonDuvar2, 0.2f, new A.Bosluk(-2.5f, 5f, G, G + 0.55f));
            A.Kutu($"Galeri_Tirabzan_{sz}", new Vector3(-X + 6, G + 1.0f, zi - sz * 0.1f - 0.04f), new Vector3(X - 6, G + 1.06f, zi - sz * 0.1f + 0.04f), koyu);
            for (float x = -X + 6; x <= X - 6; x += 3f) { var d = A.Kutu("Tirabzan_Dikme", new Vector3(x - 0.03f, G + 0.55f, zi - sz * 0.1f - 0.03f), new Vector3(x + 0.03f, G + 1.0f, zi - sz * 0.1f + 0.03f), koyu); Object.DestroyImmediate(d.GetComponent<Collider>()); }
            for (float x = -18; x <= 18; x += 12) A.Kutu($"Galeri_Kolon_{x}_{sz}", new Vector3(x - 0.3f, C, zi - 0.3f), new Vector3(x + 0.3f, G - 0.3f, zi + 0.3f), betonDuvar2);
        }
        A.Kutu("Kopru", new Vector3(-2.5f, G - 0.3f, -GZ0), new Vector3(2.5f, G, GZ0), beton);
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })   // merdiven ağızlarında (z ±1,1) boşluk
            A.Kutu($"Kopru_Parapet_{sx}_{sz}", new Vector3(sx * 2.5f - 0.1f, G, sz > 0 ? 1.15f : -GZ0), new Vector3(sx * 2.5f + 0.1f, G + 0.9f, sz > 0 ? GZ0 : -1.15f), betonDuvar2);
        // peron ortasından köprüye iki merdiven (köprünün iki yanına)
        foreach (int sx in new[] { -1, 1 })
        {
            Merdiven2($"Kopru_Merdiven_{sx}", new Vector3(sx * 2.5f, G, 0f), new Vector3(sx * 10.5f, 0f, 0f), 2.0f, betonDuvar2, koyu);
            A.Kutu($"Kopru_Merdiven_Yan_{sx}_K", new Vector3(Mathf.Min(sx * 2.5f, sx * 10.5f), 0, 1.1f), new Vector3(Mathf.Max(sx * 2.5f, sx * 10.5f), 1.0f, 1.25f), betonDuvar2);
            A.Kutu($"Kopru_Merdiven_Yan_{sx}_G", new Vector3(Mathf.Min(sx * 2.5f, sx * 10.5f), 0, -1.25f), new Vector3(Mathf.Max(sx * 2.5f, sx * 10.5f), 1.0f, -1.1f), betonDuvar2);
        }

        // --- uçlarda gişe katları (y 4, |x| 24..30) + perona inen merdiven ---
        foreach (int sx in new[] { -1, 1 })
        {
            float xi = sx * (X - 6), xo = sx * (X + 6);
            // zemin: merdiven boşluğu (z 1.6..8.6 boyunca |x| 26..28)
            DelikliLevha($"Gise_Kat_{sx}", G - 0.3f, G, beton, new Rect(Mathf.Min(xi, xo), -Z, 12f, 2 * Z), new Rect(sx > 0 ? X - 3.5f : -X + 1.5f, -0.9f, 2f, 7.6f));
            Merdiven2($"Gise_Merdiven_{sx}", new Vector3(sx * (X - 2.5f), G, 6.6f), new Vector3(sx * (X - 2.5f), 0f, -0.9f), 1.8f, betonDuvar2, sari);
            A.Kutu($"Gise_Bosluk_Korkuluk_{sx}", new Vector3(sx > 0 ? X - 3.6f : -X + 1.4f, G, -1.0f), new Vector3(sx > 0 ? X - 3.4f : -X + 1.6f, G + 1.0f, 6.7f), koyu);
            // gişe hattı: turnikeler ve otomatlar (galerilere geçiş)
            FabKoy("P_HDRP_RSG_Subway_Turnstile_Separate_01", new Vector3(sx * (X + 1.5f), G, -4.8f), 0);   // gişe hattı (galeri girişlerini kapatmaz)
            FabKoy("P_HDRP_RSG_Subway_Ticket_Vending_01", new Vector3(sx * (X + 5.4f), G, 6f), sx > 0 ? -90 : 90);
            FabKoy("P_HDRP_RSG_Subway_Ticket_Vending_01", new Vector3(sx * (X + 5.4f), G, 3.5f), sx > 0 ? -90 : 90);
            FabKoy("P_HDRP_RSG_Subway_Vending_Machine_Water", new Vector3(sx * (X + 5.3f), G, -4f), sx > 0 ? -90 : 90);
            FabKoy("P_HDRP_RSG_Subway_Vending_Machine_Snacks", new Vector3(sx * (X + 5.3f), G, -6.2f), sx > 0 ? -90 : 90);
            FabKoy("P_HDRP_RSG_Subway_Help_Point_01", new Vector3(sx * (X + 1f), G, -10.6f), 0);
            FabKoy("VV_MilitaryCrate", new Vector3(sx * (X + 4f), G, -9.2f), 0);
            FabKoy("Metro Fan", new Vector3(sx * (X + 5.6f), 1.2f, 0f), sx > 0 ? -90 : 90);
            for (float z = -8; z <= 8; z += 4) { var l = A.Isik("Gise_Lamba", LightType.Spot, new Vector3(sx * (X + 2f), T - 0.2f, z), new Vector3(90, 0, 0), 2400, 5000, 10, z == 0); l.spotAngle = 130; var f = A.Kutu("Floresan", new Vector3(sx * (X + 2f) - 0.65f, T - 0.1f, z - 0.07f), new Vector3(sx * (X + 2f) + 0.65f, T - 0.05f, z + 0.07f), floresan); Object.DestroyImmediate(f.GetComponent<Collider>()); }
        }

        // --- trenler: kuzeyde batıya, güneyde doğuya kaydırılmış ---
        var vp = VagonPrefab();
        if (vp)
            foreach (var (zc, xc) in new[] { (P + 3f, -8f), (-P - 3f, 8f) })
            {
                var v = (GameObject)PrefabUtility.InstantiatePrefab(vp); v.transform.SetParent(fabKok);
                var b = Sinir(v); if (b.size.z > b.size.x) { v.transform.rotation = Quaternion.Euler(0, 90, 0); b = Sinir(v); }
                v.transform.position += new Vector3(xc - b.center.x, C + 0.16f - b.min.y, zc - b.center.z);
                foreach (var mf in v.GetComponentsInChildren<MeshFilter>(true))
                    if (mf.sharedMesh && !mf.GetComponent<Collider>() && mf.GetComponent<Renderer>() && !mf.name.StartsWith("TX_") && mf.sharedMesh.bounds.size.magnitude > 0.4f && !mf.name.Contains("LOD1") && !mf.name.Contains("LOD2"))
                        mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                foreach (var t in v.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
                foreach (float x in new[] { xc - 6f, xc, xc + 6f }) A.Isik("Vagon_Ici", LightType.Point, new Vector3(x, C + 3.3f, zc), Vector3.zero, 450, 5200, 5, false);
            }

        // --- peron eşyaları, siperler ---
        FabKoy("P_HDRP_RSG_Subway_Lightbox_01", new Vector3(-16f, 0, 3.6f), 180); FabKoy("P_HDRP_RSG_Subway_Lightbox_01", new Vector3(16f, 0, -3.6f), 0);
        FabKoy("P_HDRP_RSG_Subway_Charging_01", new Vector3(-6f, 0, -4.5f), 0); FabKoy("P_HDRP_RSG_Subway_Charging_01", new Vector3(6f, 0, 4.5f), 180);
        FabKoy("SM_Crate_01a", new Vector3(-14f, 0, -2.5f), 20); FabKoy("SM_Crate_01b", new Vector3(14f, 0, 2.5f), -10); FabKoy("SM_Boxes_02a", new Vector3(-20f, 0, 1.5f), 0); FabKoy("SM_Boxes_04a", new Vector3(20f, 0, -1.5f), 0);
        FabKoy("SM_ConstructionPylons_01a", new Vector3(-23f, 0, 3.5f), 0); FabKoy("SM_ConstructionPylons_01b", new Vector3(23f, 0, -3.5f), 30);
        FabKoy("Concrete_Barrier_1", new Vector3(-12f, C, -8f), 90); FabKoy("Metal_Barrier_1", new Vector3(12f, C, 8f), 90);
        FabKoy("SM_OilBarrel_01a", new Vector3(-18f, C, -10.2f), 0); FabKoy("SM_PlasticBarrel_01a", new Vector3(18f, C, 10.2f), 30);
        FabKoy("SM_Boxes_02a", new Vector3(-10f, G, 9.5f), 0); FabKoy("SM_Crate_01a", new Vector3(10f, G, -9.4f), 10); FabKoy("SM_CableReel_01a", new Vector3(16f, G, 9.4f), 0); FabKoy("SM_Plywood_04a", new Vector3(-16f, G, -10.5f), 0);

        // --- ışıklar: peron floresanları (bir kısmı gölgeli, ikisi arızalı), galeri altı, galeri üstü ---
        int li = 0;
        for (float x = -26; x <= 26; x += 4)
            foreach (float z in new[] { -2.9f, 2.9f })
            {
                if (Mathf.Abs(x) < 11 && Mathf.Abs(z) < 3.2f && Mathf.Abs(x) > 2) continue;
                var f = A.Kutu("Floresan", new Vector3(x - 0.65f, T - 0.1f, z - 0.07f), new Vector3(x + 0.65f, T - 0.05f, z + 0.07f), floresan); Object.DestroyImmediate(f.GetComponent<Collider>());
                bool golgeli = li % 3 == 0;
                var l = A.Isik("Peron_Lamba", LightType.Spot, new Vector3(x, T - 0.15f, z), new Vector3(90, 0, 0), 3350, 5000, 12, golgeli); l.spotAngle = 125; l.innerSpotAngle = 60;
                var lhd = l.GetComponent<HDAdditionalLightData>(); lhd.shapeRadius = 0.15f; if (golgeli) { lhd.shadowResolution.useOverride = true; lhd.shadowResolution.@override = 512; }
                if (li == 7 || li == 18) { var ft = f.AddComponent<FloresanTitreme>(); ft.isik = l; ft.tup = f.GetComponent<Renderer>(); ft.acik = floresan; ft.kapali = sondu; ft.bozukluk = 0.35f; }
                li++;
            }
        foreach (int sz in new[] { -1, 1 })
            for (float x = -22; x <= 22; x += 8)
            {
                var f = A.Kutu("Galeri_Alti_Floresan", new Vector3(x - 0.6f, G - 0.4f, sz * 9.2f - 0.07f), new Vector3(x + 0.6f, G - 0.35f, sz * 9.2f + 0.07f), floresan); Object.DestroyImmediate(f.GetComponent<Collider>());
                A.Isik("Galeri_Alti", LightType.Spot, new Vector3(x, G - 0.45f, sz * 9.2f), new Vector3(90, 0, 0), 1500, 5000, 7, false).spotAngle = 140;
                A.Isik("Galeri_Ustu", LightType.Spot, new Vector3(x + 4, T - 0.2f, sz * 9.3f), new Vector3(90, 0, 0), 2000, 5000, 9, x == -6 || x == 10).spotAngle = 130;
            }
        // gerçek zamanlı yansıma probları
        foreach (float x in new[] { -20f, 0f, 20f })
        {
            var pg = new GameObject("Yansima_Probu"); pg.transform.SetParent(A.isiklar); pg.transform.position = new Vector3(x, 3f, 0);
            pg.AddComponent<ReflectionProbe>(); var hp = pg.AddComponent<HDAdditionalReflectionData>();
            hp.mode = ProbeSettings.Mode.Realtime; hp.realtimeMode = ProbeSettings.RealtimeMode.OnEnable;
            hp.influenceVolume.shape = InfluenceShape.Box; hp.influenceVolume.boxSize = new Vector3(22f, T - C + 0.5f, 2 * Z);
        }

        // gökyüzü yok (kapalı istasyon); hacim profili Metro'nunki
        string profil2 = KOK + "/Settings/IstasyonProfil.asset";   // ayrı profil: Metro İnşaatı'nın dış mekân ayarlarını bozmasın
        if (!File.Exists(profil2)) AssetDatabase.CopyAsset(KOK + "/Settings/BodycamProfil.asset", profil2);
        IsikGercekci.DisMekan = false;
        {   // nötr renk: kopyalanan profildeki sıcak beyaz ayarı / renk filtresi sıfırlanır
            var pr2 = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profil2);
            if (pr2.TryGet<WhiteBalance>(out var wb)) { wb.temperature.Override(-18f); wb.tint.Override(2f); }   // kamera otomatik beyaz dengesi: floresan sarısını nötrler
            if (pr2.TryGet<ColorAdjustments>(out var ca)) ca.colorFilter.Override(Color.white);
            if (pr2.TryGet<SplitToning>(out var st)) st.active = false;
            EditorUtility.SetDirty(pr2);
        }
        var oyuncu = A.OyuncuKur(new Vector3(-X - 3f, G, 8f), 90, profil2);
        oyuncu.AddComponent<OyuncuItici>();
        var engel = oyuncu.AddComponent<UnityEngine.AI.NavMeshObstacle>(); engel.shape = UnityEngine.AI.NavMeshObstacleShape.Capsule; engel.radius = 0.35f; engel.height = 1.8f; engel.center = new Vector3(0, 0.9f, 0); engel.carving = false;
        var fener = GameObject.Find("Fener"); if (fener) fener.GetComponent<Light>().enabled = false;
        Directory.CreateDirectory(KOK + "/Scenes");
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), SAHNE2);

        Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        Vector3[] Ayna(Vector3[] r) => r.Select(v => new Vector3(-v.x, v.y, v.z)).ToArray();
        var bilgi = new AvluKurucu.Bilgi
        {
            sinir = new Bounds(new Vector3(0, 3, 0), new Vector3(2 * X + 16, 14, 2 * Z + 2)),
            dog0 = new[] { V(-X - 3f, G, 8.5f), V(-X - 3f, G, -6.5f), V(-X - 1f, G, 9.5f), V(-X - 1.5f, G, -2.5f), V(-X - 4f, G, 1.5f) },
            dog1 = new[] { V(X + 3f, G, 8.5f), V(X + 3f, G, -6.5f), V(X + 1f, G, 9.5f), V(X + 1.5f, G, -2.5f), V(X + 4f, G, 1.5f) },
            yon0 = 90, yon1 = -90,
        };
        var peron = new[] { V(-X - 2, G, 7.5f), V(-X + 2.5f, G, 7f), V(-X + 2.5f, 0, -1.5f), V(-14, 0, 2.5f), V(0, 0, -3.8f), V(14, 0, 2.5f), V(X - 2.5f, 0, -1.5f), V(X - 2.5f, G, 7f), V(X + 2, G, 7.5f) };
        var kuzeyGaleri = new[] { V(-X - 2, G, 9.5f), V(-X + 4, G, 9.4f), V(-10, G, 9.3f), V(0, G, 9.3f), V(10, G, 9.3f), V(X - 4, G, 9.4f), V(X + 2, G, 9.5f) };
        var guneyGaleri = kuzeyGaleri.Select(v => new Vector3(v.x, v.y, -v.z)).ToArray();
        var kopru = new[] { V(-X - 2, G, -9.5f), V(-12, G, -9.3f), V(0, G, -5f), V(0, G, 0f), V(9.5f, 0, 0f), V(18, 0, 2.5f), V(X - 2.5f, 0, -1.5f), V(X - 2.5f, G, 7f) };
        var cukur = new[] { V(-X - 2, G, 7.5f), V(-X + 2.5f, 0, -1.5f), V(-X + 1f, 0, -8f), V(-X + 7, C, -8f), V(0, C, -8f), V(X - 7, C, -8f), V(X - 1f, 0, -8f), V(X - 2.5f, 0, -1.5f), V(X - 2.5f, G, 7f) };
        bilgi.rota0 = new[] { peron, kuzeyGaleri, guneyGaleri, kopru, cukur };
        bilgi.rota1 = new[] { Ayna(peron), Ayna(kuzeyGaleri), Ayna(guneyGaleri), Ayna(kopru), Ayna(cukur) };
        // raunt kipleri: A = peronun batı yarısı, B = kuzey galerinin batısı; rehine doğuda; kurtarma batı gişe katı
        bilgi.bomba = new[] { V(-9f, 0, 1.5f), V(-13f, G, 9.3f) };
        bilgi.rehine = new[] { V(9f, 0, -1.5f), V(13f, G, -9.3f), V(X - 4f, 0, -1.5f) };
        bilgi.kurtarma = V(-X - 3f, G, 1.5f); bilgi.kurtarmaBoyut = new Vector3(9f, 3f, 20f);
        Debug.Log("TAMAM istasyon kuruldu");
        return bilgi;
    }

    public static void IstasyonGoruntule()
    {
        KurIstasyon();
        var oyuncu = GameObject.Find("Oyuncu"); var kam = oyuncu.GetComponentInChildren<Camera>();
        var eski = kam.transform.Find("GorusModeli"); if (eski) eski.gameObject.SetActive(false);
        SupheliKur.GoruntuAyari(); YeraltiHacmi(new Vector3(0, 3f, 0), new Vector3(80f, 14f, 24f));
        var gv = System.Array.Find(Object.FindObjectsByType<Volume>(FindObjectsSortMode.None), x => x.isGlobal);
        gv.sharedProfile.TryGet<Exposure>(out var poz); poz.mode.Override(ExposureMode.Automatic); poz.adaptationMode.Override(AdaptationMode.Fixed);
        HaritaHazir.Cek(oyuncu, kam, new Vector3(-33f, 4f, 8.5f), 90, 4, "ist_1", 1280, 720, 8);
        HaritaHazir.Cek(oyuncu, kam, new Vector3(-20f, 4f, 9.3f), 100, 8, "ist_2", 1280, 720, 8);
        HaritaHazir.Cek(oyuncu, kam, new Vector3(0f, 4f, -6f), 0, 12, "ist_3", 1280, 720, 8);
        HaritaHazir.Cek(oyuncu, kam, new Vector3(-14f, 0f, 2f), 80, 2, "ist_4", 1280, 720, 8);
        Debug.Log("TAMAM istasyon görüntü");
    }

    /// <summary>Yeraltı yerel hacmi: gökyüzü dolgusu kısılır, pozlama iç mekâna uyar (merdivenden inerken göz alışır gibi). Sahne kurulumunun EN SONUNDA çağrılır.</summary>
    public static void YeraltiHacmi() => YeraltiHacmi(new Vector3(0, (CUKUR + TAVAN) / 2 - 0.5f, 0), new Vector3(2 * SX + 12, TAVAN - CUKUR + 1f, 2 * SZ));
    public static void YeraltiHacmi(Vector3 merkez, Vector3 boyut)
    {
        var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(IC_PROFIL);
        if (!p) { p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, IC_PROFIL); }
        var il = IsikGercekci.Bilesen<IndirectLightingController>(p); il.indirectDiffuseLightingMultiplier.Override(0.12f); il.reflectionLightingMultiplier.Override(1f);
        var sis = IsikGercekci.Bilesen<Fog>(p);   // tozlu yeraltı havası: lamba ve merdiven ağzındaki güneş huzmeleri görünür
        sis.enabled.Override(true); sis.enableVolumetricFog.Override(true); sis.meanFreePath.Override(55f); sis.albedo.Override(new Color(0.8f, 0.78f, 0.74f)); sis.anisotropy.Override(0.55f);
        sis.baseHeight.Override(2f); sis.maximumHeight.Override(4f);
        var ao = IsikGercekci.Bilesen<ScreenSpaceAmbientOcclusion>(p); ao.intensity.Override(2.2f); ao.radius.Override(1.5f);
        var cs = IsikGercekci.Bilesen<ContactShadows>(p); cs.enable.Override(true); cs.length.Override(0.25f); cs.opacity.Override(0.9f);
        var poz = IsikGercekci.Bilesen<Exposure>(p); poz.mode.Override(ExposureMode.Automatic); poz.limitMin.Override(1.5f); poz.limitMax.Override(9f); poz.compensation.Override(0.3f);
        EditorUtility.SetDirty(p); AssetDatabase.SaveAssets();
        var g = new GameObject("YeraltiHacim"); g.layer = 2;
        var v = g.AddComponent<Volume>(); v.isGlobal = false; v.priority = 10; v.blendDistance = 2.5f; v.sharedProfile = p;
        var k = g.AddComponent<BoxCollider>(); k.isTrigger = true; k.center = merkez; k.size = boyut;
    }

    /// <summary>Önceden hesaplanmış dolaylı ışık (Adaptive Probe Volumes): lambaların ve güneşin duvardan/zeminden sekmesi.
    /// Işıklar "Mixed" (doğrudan ışık gerçek zamanlı + gölge, sekme pişmiş). Ağlar ışık haritası değil prob kullanır (UV gerekmez).
    /// Sahne kaydedilmiş olmalı. Dönüş: başarılı mı.</summary>
    public static readonly HashSet<string> ApvAtla = new HashSet<string>();
    public static bool ApvPisir()
    {
        var sahne = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(sahne.path)) { Debug.LogError("HATA APV: sahne kaydedilmemiş"); return false; }
        var zaman = System.Diagnostics.Stopwatch.StartNew();
        // 1) global prob hacmi
        var pvGo = GameObject.Find("APV_Hacim") ?? new GameObject("APV_Hacim");
        var pv = pvGo.GetComponent<ProbeVolume>() ?? pvGo.AddComponent<ProbeVolume>(); pv.mode = ProbeVolume.Mode.Global;
        // 2) ışıklar Mixed, ağlar prob ile aydınlanır
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.name.StartsWith("Sekme")) { Object.DestroyImmediate(l.gameObject); continue; }   // sahte sekme dolguları artık gereksiz
            if (l.name == "Fener" || l.name.Contains("Namlu") || l.name == "EfektIsik") continue;
            if (ApvAtla.Contains(l.name)) { l.lightmapBakeType = LightmapBakeType.Realtime; continue; }   // söndürülebilen iç lambalar (baskın sigortası): sekmesi pişmesin
            l.lightmapBakeType = LightmapBakeType.Mixed;
        }
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (!r.gameObject.isStatic) continue;
            r.receiveGI = ReceiveGI.LightProbes;
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, GameObjectUtility.GetStaticEditorFlags(r.gameObject) | StaticEditorFlags.ContributeGI);
        }
        // 3) ışık ayarları
        Lightmapping.TryGetLightingSettings(out var ls);
        if (!ls || !AssetDatabase.Contains(ls))
        {
            string ly = KOK + "/Settings/MetroIsik.lighting";
            ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(ly);
            if (!ls) { ls = new LightingSettings(); AssetDatabase.CreateAsset(ls, ly); }
            Lightmapping.lightingSettings = ls;
        }
        ls.bakedGI = true; ls.realtimeGI = false; ls.mixedBakeMode = MixedLightingMode.IndirectOnly;
        ls.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
        ls.directSampleCount = 16; ls.indirectSampleCount = 128; ls.environmentSampleCount = 128; ls.maxBounces = 3;
        EditorUtility.SetDirty(ls);
        // 4) pişirme seti: prob aralığı 1 m (geometri yakını) – 9 m (açık alan)
        string sy = KOK + "/Settings/MetroAPV.asset";
        var set = AssetDatabase.LoadAssetAtPath<ProbeVolumeBakingSet>(sy);
        if (!set) { set = ScriptableObject.CreateInstance<ProbeVolumeBakingSet>(); AssetDatabase.CreateAsset(set, sy); }
        set.minDistanceBetweenProbes = 1f; set.simplificationLevels = 2; set.minRendererVolumeSize = 0.25f; set.skyOcclusion = false;
        string guid = AssetDatabase.AssetPathToGUID(sahne.path);
        bool eklendi = set.TryAddScene(guid);
        EditorUtility.SetDirty(set); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(sahne); EditorSceneManager.SaveScene(sahne);
        Debug.Log($"APV pişirme başlıyor (sahne eklendi={eklendi})");
        bool ok = Lightmapping.Bake();
        EditorSceneManager.SaveScene(sahne);
        Debug.Log($"APV pişirme bitti ok={ok} süre={zaman.Elapsed.TotalSeconds:F0} sn");
        return ok;
    }

    /// <summary>Pişmiş Metro sahnesini açıp görüntüler (pişirme ayrı süreçte; bellek).</summary>
    public static void ApvGoruntule()
    {
        ShaderUtil.allowAsyncCompilation = false;
        EditorSceneManager.OpenScene(SAHNE, OpenSceneMode.Single);
        var oyuncu = GameObject.Find("Oyuncu"); var kam = oyuncu.GetComponentInChildren<Camera>();
        var eski = kam.transform.Find("GorusModeli"); if (eski) eski.gameObject.SetActive(false);
        var gv = System.Array.Find(Object.FindObjectsByType<Volume>(FindObjectsSortMode.None), x => x.isGlobal);
        gv.sharedProfile.TryGet<Exposure>(out var poz); poz.mode.Override(ExposureMode.Automatic); poz.adaptationMode.Override(AdaptationMode.Fixed);
        HaritaHazir.Cek(oyuncu, kam, new Vector3(-15f, PERON, 0), 90, 3, "apv_1");
        HaritaHazir.Cek(oyuncu, kam, new Vector3(-10f, PERON, 4f), 60, 3, "apv_2");
        HaritaHazir.Cek(oyuncu, kam, new Vector3(-27f, CUKUR, -7.5f), 90, 3, "apv_3");
        HaritaHazir.Cek(oyuncu, kam, new Vector3(-28f, 0, 0), 90, 18, "apv_4");
        HaritaHazir.Cek(oyuncu, kam, new Vector3(-18f, 0, 12f), 110, 3, "apv_5");
        HaritaHazir.Cek(oyuncu, kam, new Vector3(5f, PERON, -1f), -100, 3, "apv_6");
        Debug.Log("TAMAM apv görüntü");
    }

    public static void ApvTest()
    {
        ShaderUtil.allowAsyncCompilation = false;
        Kur();
        var oyuncu = GameObject.Find("Oyuncu"); var kam = oyuncu.GetComponentInChildren<Camera>();
        var eski = kam.transform.Find("GorusModeli"); if (eski) eski.gameObject.SetActive(false);
        SupheliKur.GoruntuAyari(); YeraltiHacmi();
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        ApvPisir();
        var gv = System.Array.Find(Object.FindObjectsByType<Volume>(FindObjectsSortMode.None), x => x.isGlobal);
        gv.sharedProfile.TryGet<Exposure>(out var poz); poz.mode.Override(ExposureMode.Automatic); poz.adaptationMode.Override(AdaptationMode.Fixed);
        HaritaHazir.Cek(oyuncu, kam, new Vector3(-15f, PERON, 0), 90, 3, "apv_1");
        HaritaHazir.Cek(oyuncu, kam, new Vector3(-10f, PERON, 4f), 60, 3, "apv_2");
        HaritaHazir.Cek(oyuncu, kam, new Vector3(-27f, CUKUR, -7.5f), 90, 3, "apv_3");
        HaritaHazir.Cek(oyuncu, kam, new Vector3(-28f, 0, 0), 90, 18, "apv_4");
        HaritaHazir.Cek(oyuncu, kam, new Vector3(-18f, 0, 12f), 110, 3, "apv_5");
        HaritaHazir.Cek(oyuncu, kam, new Vector3(5f, PERON, -1f), -100, 3, "apv_6");
        Debug.Log("TAMAM apv test");
    }

    /// <summary>Görsel test: yüzeyden ve yeraltından bakışlar.</summary>
    public static void Goruntule()
    {
        Kur();
        var oyuncu = GameObject.Find("Oyuncu"); var kam = oyuncu.GetComponentInChildren<Camera>();
        var eski = kam.transform.Find("GorusModeli"); if (eski) eski.gameObject.SetActive(false);
        SupheliKur.GoruntuAyari();
        YeraltiHacmi();   // genel ayarlar yapıldıktan sonra (ilk bulunan hacim genel hacim olsun)
        var gv = System.Array.Find(Object.FindObjectsByType<Volume>(FindObjectsSortMode.None), x => x.isGlobal);
        gv.sharedProfile.TryGet<Exposure>(out var poz); poz.mode.Override(ExposureMode.Automatic); poz.adaptationMode.Override(AdaptationMode.Fixed);
        HaritaHazir.Cek(oyuncu, kam, new Vector3(-30f, 0, 0), 90, 3, "metro_1");
        HaritaHazir.Cek(oyuncu, kam, new Vector3(-14f, 0, 4f), 60, 2, "metro_2");
        HaritaHazir.Cek(oyuncu, kam, new Vector3(-6f, BK_GORUNTU, 11f), 140, 6, "metro_3");
        HaritaHazir.Cek(oyuncu, kam, new Vector3(-12f, 0, -13.5f), 90, 25, "metro_4");
        HaritaHazir.Cek(oyuncu, kam, new Vector3(2.2f, CUKUR, -12.2f), 0, 3, "metro_5");
        HaritaHazir.Cek(oyuncu, kam, new Vector3(-10f, PERON, 3f), 70, 3, "metro_6");
        HaritaHazir.Cek(oyuncu, kam, new Vector3(-20f, 0, 15.5f), 90, 3, "metro_7");
        HaritaHazir.Cek(oyuncu, kam, new Vector3(5f, PERON, -1f), -100, 3, "metro_8");
        Debug.Log("TAMAM metro görüntü");
    }
}
