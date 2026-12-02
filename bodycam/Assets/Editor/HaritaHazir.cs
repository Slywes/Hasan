using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Atölye haritasına hazır (Poly Haven CC0 + Sketchfab CC-BY) modelleri yerleştirir.
// Kendi kutu-modellerimizden gerçekçi olmayanları (makine, tabure, koli, raf, pano) taranmış/fotogrametrik modellerle değiştirir,
// üstüne dağınıklık (çöp, kasa, varil, kanepe, yatak...) ekler. Ölçeği bozuk glb'ler hedef boya göre normalize edilir.
public static class HaritaHazir
{
    const string PH = "Assets/Bodycam/Hazir/PolyHaven", SF = "Assets/Bodycam/Hazir/Sketchfab", KOK = "Assets/Bodycam";
    static Transform eb;
    public static bool kuruldu;
    static Camera teshisKam; static int teshisNo;

    public static void Teshis()
    {
        ShaderUtil.allowAsyncCompilation = false;
        AtolyeKurucu.Kur();
        Directory.CreateDirectory("Logs/teshis");
        var oy = GameObject.Find("Oyuncu"); teshisKam = oy.GetComponentInChildren<Camera>(); teshisKam.transform.SetParent(null);
        CekRT(teshisKam, Path.GetFullPath("Logs/teshis/_bos.jpg"), 320, 180, 1); Debug.Log("TESHIS bos sahne tamam");
        Kur(); teshisKam = null;
        var kam = oy.GetComponentInChildren<Camera>(true) ?? Object.FindFirstObjectByType<Camera>();
        kam.transform.SetParent(oy.transform, false);
        foreach (var (w, h, n) in new[] { (320, 180, 1), (320, 180, 8), (640, 360, 1), (1280, 720, 1), (1280, 720, 4) })
        { Debug.Log($"TESHIS deneme {w}x{h} x{n}"); Cek(oy, kam, new Vector3(2.0f, 0f, 4.8f), 50, 8, $"teshis/genis_{w}_{n}", w, h, n); Debug.Log("TESHIS ok"); }
        Cek(oy, kam, new Vector3(-0.2f, 0f, 0.4f), 2, 2, "teshis/genis_2");  Debug.Log("TESHIS genis 2 tamam");
        HazirSilahKur.Kur(oy); Debug.Log("TESHIS silah kuruldu");
        Cek(oy, kam, new Vector3(2.0f, 0f, 4.8f), 50, 8, "teshis/silahli_1", 1280, 720, 1);  Debug.Log("TESHIS silahli 1 tamam");
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene()); Debug.Log("TESHIS kaydedildi");
        Cek(oy, kam, new Vector3(2.0f, 0f, 4.8f), 50, 8, "teshis/silahli_2");  Debug.Log("TESHIS silahli 2 tamam");
        Debug.Log("TAMAM teshis");
    }

    static string Yol(string ad) => File.Exists($"{SF}/{ad}/{ad}.gltf") ? $"{SF}/{ad}/{ad}.gltf" : (File.Exists($"{SF}/{ad}.glb") ? $"{SF}/{ad}.glb" : $"{PH}/{ad}/{ad}.gltf");   // ayrı dokulu gltf: Unity dokuları sıkıştırır

    static Bounds Kutu(GameObject g)
    {
        Bounds b = default; bool ilk = true;
        foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (ilk) { b = r.bounds; ilk = false; } else b.Encapsulate(r.bounds); }
        return b;
    }

    /// <summary>
    /// Modeli koyar. olcu &gt; 0 ise: eksen 'y' → yükseklik, 'u' → en uzun yatay kenar = olcu (metre). olcu = 0 → model ölçeği korunur.
    /// Taban konum.y'ye oturur, yatay merkez konum.xz'ye gelir.
    /// </summary>
    public static GameObject Koy(string ad, Vector3 konum, float yon, float olcu = 0, char eksen = 'y', Transform ebeveyn = null, float egimX = 0, float egimZ = 0)
    {
        var a = AssetDatabase.LoadAssetAtPath<GameObject>(Yol(ad));
        if (a == null) { Debug.LogError("HATA hazır model yok " + ad + " " + Yol(ad)); return null; }
        var ic = (GameObject)Object.Instantiate(a);                    // kök düğümün kendi dönüşü (Z-yukarı düzeltmesi) korunsun
        var g = new GameObject(ad); g.transform.SetParent(ebeveyn ?? eb, false);
        ic.transform.SetParent(g.transform, false);
        var b = Kutu(g);
        if (olcu > 0)
        {
            float m = eksen == 'y' ? b.size.y : Mathf.Max(b.size.x, b.size.z);
            if (m > 1e-5f) g.transform.localScale = Vector3.one * (olcu / m);
        }
        g.transform.rotation = Quaternion.Euler(egimX, yon, egimZ);
        b = Kutu(g);
        g.transform.position += new Vector3(konum.x - b.center.x, konum.y - b.min.y, konum.z - b.center.z);
        foreach (var c in g.GetComponentsInChildren<Camera>()) Object.DestroyImmediate(c);      // glb içindeki kamera/ışıklar
        foreach (var l in g.GetComponentsInChildren<Light>()) Object.DestroyImmediate(l.gameObject);
        foreach (var r in g.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials; for (int i = 0; i < mats.Length; i++) mats[i] = Donustur(mats[i], ad); r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.On;
            if (r is MeshRenderer && r.GetComponent<Collider>() == null) r.gameObject.AddComponent<MeshCollider>();
        }
        foreach (var t in g.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
        if (teshisKam != null)
        {
            var bb = Kutu(g); Debug.Log($"TESHIS {ad} boyut={bb.size}");
            teshisKam.transform.position = bb.center + new Vector3(1.2f, 0.8f, -1.2f) * Mathf.Max(0.5f, bb.extents.magnitude);
            teshisKam.transform.LookAt(bb.center);
            CekRT(teshisKam, Path.GetFullPath($"Logs/teshis/{ad}_{teshisNo++}.jpg"), 320, 180, 1);
            Debug.Log("TESHIS tamam " + ad);
        }
        return g;
    }

    // ---- glTFast malzemelerini HDRP/Lit'e çevir (lavapipe glTF shader graph'larında çöküyor; ayrıca saydamlık yok) ----
    const string DON = "Assets/Bodycam/Hazir/_Donusum";
    static Dictionary<Material, Material> donusum = new Dictionary<Material, Material>();

    static Color[] Oku(Texture t, int w, int h, bool lineer)
    {
        var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, lineer ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB);
        Graphics.Blit(t, rt); var once = RenderTexture.active; RenderTexture.active = rt;
        var tx = new Texture2D(w, h, TextureFormat.RGBA32, false, lineer); tx.ReadPixels(new Rect(0, 0, w, h), 0, 0); tx.Apply();
        RenderTexture.active = once; RenderTexture.ReleaseTemporary(rt);
        var c = tx.GetPixels(); Object.DestroyImmediate(tx); return c;
    }

    static Texture2D Yaz(Color[] px, int w, int h, string yol, bool normal)
    {
        var tx = new Texture2D(w, h, TextureFormat.RGBA32, false, true); tx.SetPixels(px); tx.Apply();
        File.WriteAllBytes(yol, tx.EncodeToPNG()); Object.DestroyImmediate(tx);
        AssetDatabase.ImportAsset(yol);
        var imp = (TextureImporter)AssetImporter.GetAtPath(yol);
        imp.sRGBTexture = false; imp.maxTextureSize = 2048; if (normal) imp.textureType = TextureImporterType.NormalMap;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
    }

    public static Material Donustur(Material s, string onek)
    {
        if (s == null) return null;
        if (donusum.TryGetValue(s, out var d)) return d;
        Directory.CreateDirectory(DON);
        string ad = onek + "_" + System.Text.RegularExpressions.Regex.Replace(s.name, "[^A-Za-z0-9_]", "_");
        string yol = $"{DON}/{ad}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        // önbellekteki malzemenin dokusu kaybolmuşsa (kaynak model değişti) yeniden üret
        if (m != null && s.HasProperty("baseColorTexture") && s.GetTexture("baseColorTexture") && !m.GetTexture("_BaseColorMap")) { AssetDatabase.DeleteAsset(yol); m = null; }
        if (m == null)
        {
            Texture T(string p) => s.HasProperty(p) ? s.GetTexture(p) : null;
            float F(string p, float v) => s.HasProperty(p) ? s.GetFloat(p) : v;
            m = new Material(Shader.Find("HDRP/Lit"));
            var bc = s.HasProperty("baseColorFactor") ? s.GetColor("baseColorFactor") : Color.white; bc.a = 1;
            m.SetColor("_BaseColor", bc);
            var bt = T("baseColorTexture"); if (bt) m.SetTexture("_BaseColorMap", bt);
            float met = F("metallicFactor", 0), rough = F("roughnessFactor", 1);
            var nt = T("normalTexture");
            if (nt)
            {
                int w = Mathf.Min(nt.width, 2048), h = Mathf.Min(nt.height, 2048);
                m.SetTexture("_NormalMap", Yaz(Oku(nt, w, h, true), w, h, $"{DON}/{ad}_normal.png", true));
                m.SetFloat("_NormalScale", F("normalTexture_scale", 1));
            }
            var mr = T("metallicRoughnessTexture"); var ao = T("occlusionTexture");
            if (mr || ao)
            {
                var r0 = mr ? mr : ao; int w = Mathf.Min(r0.width, 2048), h = Mathf.Min(r0.height, 2048);
                var a = mr ? Oku(mr, w, h, true) : null; var o = ao ? (ao == mr ? a : Oku(ao, w, h, true)) : null;
                float aoGuc = F("occlusionTexture_strength", 1);
                var px = new Color[w * h];
                for (int i = 0; i < px.Length; i++)
                {
                    float mt = a != null ? a[i].b * met : met, rg = a != null ? a[i].g * rough : rough, oc = o != null ? Mathf.Lerp(1, o[i].r, aoGuc) : 1;
                    px[i] = new Color(mt, oc, 1, 1 - rg);
                }
                m.SetTexture("_MaskMap", Yaz(px, w, h, $"{DON}/{ad}_maske.png", false));
                m.SetFloat("_MetallicRemapMax", 1); m.SetFloat("_SmoothnessRemapMax", 1); m.SetFloat("_AORemapMax", 1);
            }
            else { m.SetFloat("_Metallic", met); m.SetFloat("_Smoothness", 1 - rough); }
            var et = T("emissiveTexture"); var ec = s.HasProperty("emissiveFactor") ? s.GetColor("emissiveFactor") : Color.black;
            if (et && ec.maxColorComponent > 0.01f) { m.SetTexture("_EmissiveColorMap", et); m.SetColor("_EmissiveColor", ec * 3f); }
            bool kesik = s.renderQueue >= 2450 || s.IsKeywordEnabled("_ALPHATEST_ON") || s.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT") || F("_Mode", 0) > 0.5f;
            if (kesik) { m.SetFloat("_AlphaCutoffEnable", 1); m.SetFloat("_AlphaCutoff", Mathf.Clamp(F("alphaCutoff", 0.5f), 0.3f, 0.6f)); }
            if (F("_CullMode", 2) < 0.5f || F("_Cull", 2) < 0.5f || s.doubleSidedGI) m.SetFloat("_DoubleSidedEnable", 1);
            HDMaterial.ValidateMaterial(m);
            AssetDatabase.CreateAsset(m, yol);
        }
        donusum[s] = m; return m;
    }

    static void Sil(Transform t) { if (t) Object.DestroyImmediate(t.gameObject); }

    /// <summary>JUKI taramasını tezgâhın üstüne, uzun ekseni tezgâh boyunca oturt.</summary>
    static void Makine(Transform tezgah)
    {
        var g = Koy("juki_dikis_makinesi", Vector3.zero, 0, 0.52f, 'u');
        if (g == null) return;
        var b = Kutu(g); g.transform.rotation = Quaternion.identity;
        float ek = b.size.z > b.size.x ? 90 : 0;                                   // uzun kenar yerel X olsun
        float yon = tezgah.eulerAngles.y + ek + 180;                                // ön yüz (iğne tarafı) operatöre
        g.transform.rotation = Quaternion.Euler(0, yon, 0);
        b = Kutu(g);
        Vector3 ust = tezgah.position + Vector3.up * 0.768f + tezgah.forward * 0.02f;
        g.transform.position += new Vector3(ust.x - b.center.x, ust.y - b.min.y, ust.z - b.center.z);
    }

    public static void Kur()
    {
        AssetDatabase.Refresh(); donusum.Clear();
        var esyalar = GameObject.Find("Esyalar").transform;
        eb = new GameObject("HazirEsyalar").transform;
        var rnd = new System.Random(11);
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        // --- eski kutu modellerin yerine ---
        var cocuklar = new List<Transform>(); foreach (Transform t in esyalar) cocuklar.Add(t);
        int koliSay = 0, tabureSay = 0;
        var tezgahFbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{KOK}/Modeller/Tezgah.fbx");
        foreach (var t in cocuklar)
        {
            string n = t.name; Vector3 p = t.position; float y = t.eulerAngles.y;
            if (n == "DikisMasasi")
            {
                var tz = (GameObject)PrefabUtility.InstantiatePrefab(tezgahFbx); tz.transform.SetParent(esyalar);
                tz.transform.SetPositionAndRotation(p, t.rotation);
                foreach (var r in tz.GetComponentsInChildren<Renderer>())
                {
                    var src = t.GetComponentInChildren<Renderer>().sharedMaterials; var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) foreach (var s in src) if (s && mats[i] && mats[i].name.StartsWith(s.name.Split(' ')[0])) mats[i] = s;
                    r.sharedMaterials = mats; r.gameObject.AddComponent<MeshCollider>();
                }
                Makine(tz.transform); Sil(t);
            }
            else if (n == "Tabure") { Koy((tabureSay++ % 3 == 2) ? "metal_stool_02" : "metal_stool_01", new Vector3(p.x, 0, p.z) + Vector3.up * p.y, y); Sil(t); }
            else if (n == "Koli")
            {
                if (p.y > 0.1f) { Sil(t); continue; }                                       // üstteki koliyi taranmış yığın karşılar
                Koy((koliSay++ % 2 == 0) ? "cardboard_box_01" : "cardboard_box_01", p, y + R(-10, 10));
                if (koliSay % 3 == 0) Koy("cardboard_box_01", p + Vector3.up * 0.33f, y + R(-25, 25));
                Sil(t);
            }
            else if (n == "Raf" && p.z > 15f) { Koy("worn_metal_rack", p, y); Sil(t); }
            else if (n == "ElektrikPanosu") { Koy("eski_sigorta_kutusu", p + Vector3.right * 0.02f, y - 90, 0.62f); Sil(t); }
        }

        // --- merdiven boşluğu (giriş): moloz, çöp poşetleri, eski kapı yaslanmış ---
        Koy("beton_moloz", new Vector3(-0.85f, -3.2f, -6.05f), 30, 0.45f);
        Koy("trashbag", new Vector3(-0.35f, -3.2f, -6.25f), 70);
        Koy("cop_poselleri", new Vector3(-0.95f, -3.2f, -5.0f), 0, 0.85f, 'u');
        Koy("pasli_yangin_tupu", new Vector3(-1.08f, -1.15f, -4.3f), 90, 0.55f);
        Koy("fire_alarm", new Vector3(-1.18f, -1.7f, -6.0f), 90);
        Koy("modular_electric_cables", new Vector3(-1.15f, 2.2f, -3.0f), 90);

        // --- koridor ---
        Koy("plastic_crate_01", new Vector3(0.62f, 0f, 6.6f), 8);
        Koy("plastic_crate_02", new Vector3(0.62f, 0.31f, 6.62f), -5);
        Koy("plastic_broom", new Vector3(0.9f, 0f, 3.2f), 0, 0, 'y', null, -8f, 0f);
        Koy("metal_trash_can", new Vector3(-0.95f, 0f, 1.0f), 20);
        Koy("eski_kagit_koliler", new Vector3(0.45f, 0f, 12.8f), 40, 1.1f, 'u');
        Koy("korean_fire_extinguisher_01", new Vector3(-1.07f, 0f, 6.3f), 90);
        Koy("pull_chain_light_socket", new Vector3(-0.1f, 2.9f, 5.2f), 0);
        Koy("modular_industrial_pipes_01", new Vector3(0.85f, 2.35f, 7.0f), 0);

        // --- ofis: masa, deri koltuk, vantilatör, çekmece dolabı, işçi köşesi (kanepe) ---
        Koy("metal_office_desk", new Vector3(-2.3f, 0f, 2.25f), 180);
        Koy("eski_deri_ofis_koltugu", new Vector3(-2.3f, 0f, 2.95f), 180, 0.82f);
        Koy("masa_vantilatoru", new Vector3(-1.8f, 0.76f, 2.0f), 200, 0.32f);
        Koy("drawer_cabinet", new Vector3(-1.55f, 0f, 1.75f), 180);
        Koy("eski_kanepe", new Vector3(-4.6f, 0f, 5.6f), 90, 1.9f, 'u');
        Koy("plastic_monobloc_chair_01", new Vector3(-4.1f, 0f, 3.6f), 60);
        Koy("power_box_01", new Vector3(-1.42f, 1.4f, 6.45f), 180);
        Koy("plastic_bottle_gallon", new Vector3(-1.6f, 0f, 6.2f), 0);
        Koy("hanging_industrial_lamp", new Vector3(-3.2f, 2.0f, 4.0f), 0);

        // --- atölye: askılıklar, kumaş paketleri, çöp, kasa, varil ---
        Koy("askilik", new Vector3(11.6f, 0f, 9.0f), 90, 1.75f);
        Koy("askili_kiyafetler", new Vector3(11.6f, 0.45f, 9.0f), 90, 1.4f, 'u');
        Koy("askilik", new Vector3(11.6f, 0f, 11.2f), 90, 1.75f);
        Koy("cop_yigini_tarama", new Vector3(2.0f, 0f, 4.6f), 200, 1.3f, 'u');
        Koy("trashbag", new Vector3(12.4f, 0f, 4.5f), 10);
        Koy("trashbag", new Vector3(12.0f, 0f, 4.6f), 130);
        Koy("plastic_crate_01", new Vector3(5.6f, 0f, 9.2f), 15);
        Koy("plastic_crate_02", new Vector3(9.6f, 0f, 12.6f), -20);
        Koy("cement_bag", new Vector3(1.6f, 0f, 13.0f), 80);
        Koy("spray_paint_bottles", new Vector3(1.75f, 1.02f, 15.55f), 180);
        Koy("plastic_bottle_gallon", new Vector3(5.5f, 0f, 7.6f), 0);
        Koy("metal_trash_can", new Vector3(8.6f, 0f, 4.5f), 0);
        Koy("korean_fire_extinguisher_01", new Vector3(1.25f, 0f, 9.0f), -90);
        Koy("modular_industrial_pipes_01", new Vector3(12.85f, 2.8f, 10f), 90);
        Koy("modular_electric_cables", new Vector3(7f, 3.05f, 10f), 0);
        Koy("fire_alarm", new Vector3(1.25f, 1.6f, 10.9f), -90);
        Koy("eski_yatak", new Vector3(12.0f, 0f, 14.6f), 0, 1.9f, 'u');              // işçiler burada uyuyor
        Koy("plastic_monobloc_chair_01", new Vector3(10.5f, 0f, 7.4f), 200);

        // --- depo: paletler, briket, endüstriyel paket (varil/tüp), arabası, kepenk ---
        Koy("palet", new Vector3(11.8f, 0f, 17.3f), 90, 1.2f, 'u');
        Koy("insaat_paleti_tarama", new Vector3(9.4f, 0f, 19.2f), 15, 1.15f, 'u');
        Koy("endustriyel_paket", new Vector3(10.3f, 0f, 19.55f), 180, 2.6f, 'u');
        Koy("industrial_storage_cart", new Vector3(9.0f, 0f, 17.4f), 35);
        Koy("barrel_03", new Vector3(12.55f, 0f, 16.6f), 0);
        Koy("wooden_crate_01", new Vector3(12.4f, 0f, 18.4f), 12);
        Koy("rollershutter_door", new Vector3(10f, 0f, 20.0f), 180, 2.9f);
        Koy("hanging_industrial_lamp", new Vector3(10f, 2.3f, 18f), 0);

        kuruldu = true;
        Debug.Log($"TAMAM hazır eşyalar yerleşti: {eb.childCount} model");
    }

    static void HazirlaVeKur(out GameObject oyuncu, out Camera kam)
    {
        AtolyeKurucu.Kur();
        Kur();
        oyuncu = GameObject.Find("Oyuncu"); kam = oyuncu.GetComponentInChildren<Camera>();
        HazirSilahKur.Kur(oyuncu);
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        var hacim = Object.FindFirstObjectByType<Volume>();
        if (hacim.sharedProfile.TryGet<Exposure>(out var poz)) poz.adaptationMode.Override(AdaptationMode.Fixed);
        var ay = oyuncu.GetComponent<BodycamArayuz>(); ay.enabled = false; ay.enabled = true;
    }

    public static void Goruntule()
    {
        ShaderUtil.allowAsyncCompilation = false;
        HazirlaVeKur(out var oyuncu, out var kam);
        var h = oyuncu.GetComponentInChildren<HazirSilah>();
        var bekle = h.anim.GetClip(HazirSilah.Klip(h.anim, "FPS_Pistol_Idle"));
        void C(Vector3 k, float yon, float egim, string ad)
        {
            bekle.SampleAnimation(h.gameObject, 0.3f);
            h.transform.localPosition = h.temelKonum; h.transform.localRotation = h.temelDonus;
            foreach (var smr in h.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.forceMatrixRecalculationPerRender = true;
            Cek(oyuncu, kam, k, yon, egim, ad);
        }
        C(new Vector3(-0.6f, -3.2f, -6.2f), 10, -8, "harita_1_giris");
        C(new Vector3(-0.5f, -1.6f, -3.6f), 0, -18, "harita_2_merdiven");
        C(new Vector3(-0.2f, 0f, 0.4f), 2, 2, "harita_3_koridor");
        C(new Vector3(-1.0f, 0f, 3.9f), -115, 6, "harita_4_ofis");
        C(new Vector3(0.3f, 0f, 10.1f), 92, 4, "harita_5_atolye_kapi");
        C(new Vector3(2.0f, 0f, 4.8f), 50, 8, "harita_6_atolye_salon");
        C(new Vector3(4.2f, 0f, 9.6f), -30, 22, "harita_7_makine_yakin");
        C(new Vector3(9.2f, 0f, 6.5f), 30, 6, "harita_8_askilik");
        C(new Vector3(10.5f, 0f, 15.4f), 5, 8, "harita_9_depo");
        Debug.Log("TAMAM harita görüntüleri");
    }

    public static void Cek(GameObject oyuncu, Camera kam, Vector3 konum, float yon, float egim, string ad, int w = 1280, int hgt = 720, int tekrar = 16)
    {
        oyuncu.transform.position = konum; oyuncu.transform.rotation = Quaternion.Euler(0, yon, 0);
        var k = oyuncu.GetComponent<BodycamKontrol>();
        kam.transform.localPosition = k.gogusKonumu; kam.transform.localRotation = Quaternion.Euler(k.gogusEgimi + egim, 0, 1.5f);
        CekRT(kam, Path.GetFullPath($"Logs/{ad}.png"), w, hgt, tekrar);
    }

    static RenderTexture rtOnbellek;
    public static float CekRT(Camera kam, string dosya, int w, int hgt, int tekrar)
    {
        if (rtOnbellek == null || rtOnbellek.width != w) { if (rtOnbellek) Object.DestroyImmediate(rtOnbellek); rtOnbellek = new RenderTexture(w, hgt, 24, RenderTextureFormat.ARGB32); }
        kam.targetTexture = rtOnbellek;
        for (int i = 0; i < tekrar; i++) kam.Render();
        RenderTexture.active = rtOnbellek;
        var tex = new Texture2D(w, hgt, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, hgt), 0, 0); tex.Apply();
        if (dosya != null) File.WriteAllBytes(dosya, dosya.EndsWith(".jpg") ? tex.EncodeToJPG(92) : tex.EncodeToPNG());
        // merkez ağırlıklı ortalama parlaklık (doğrusal)
        var px = tex.GetPixels32(); double top = 0, agr = 0;
        for (int y = hgt / 8; y < hgt * 7 / 8; y += 6) for (int x = w / 8; x < w * 7 / 8; x += 6)
        {
            var c = px[y * w + x]; float l = (0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b) / 255f; l = l * l * 0.9f + l * 0.1f;   // ~sRGB → doğrusal
            float dx = (x - w * 0.5f) / w, dy = (y - hgt * 0.5f) / hgt, a = 1f - Mathf.Clamp01((dx * dx + dy * dy) * 3f);
            top += l * a; agr += a;
        }
        Object.DestroyImmediate(tex);
        kam.targetTexture = null; RenderTexture.active = null;
        return (float)(top / System.Math.Max(agr, 1e-6));
    }

}
