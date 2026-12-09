using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using A = AtolyeKurucu;

// VANTA — Prolog "Kal'at Sefid" (Araclar/vanta_kit/prolog_koy.py → DISA → Assets/Fab/Vanta/prolog/prolog_koy.gltf).
// Blender (x, y, z-yukarı) → Unity (x, z, y). Oyuncu iniş tepesinde (A) başlar; köye inerken kum fırtınası yükselir.
public static class PrologKurucu
{
    const string G = "Assets/Fab/Vanta/prolog/";
    public const string SAHNE = "Assets/Vanta/Scenes/Prolog.unity";
    static Vector3 U(float bx, float by, float h = 0) => new Vector3(bx, h, by);

    static void DokuAyarla(string dosya)
    {
        string klasor = G + Path.GetFileNameWithoutExtension(dosya) + "_doku"; if (!AssetDatabase.IsValidFolder(klasor)) return; int n = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { klasor }))
        {
            var yol = AssetDatabase.GUIDToAssetPath(guid); var ti = AssetImporter.GetAtPath(yol) as TextureImporter; if (ti == null) continue;
            string ad = Path.GetFileNameWithoutExtension(yol).ToLowerInvariant(); bool d = false;
            if ((ad.Contains("normal") || ad.Contains("_nor")) && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; d = true; }
            if ((ad.Contains("puruz") || ad.Contains("rough") || ad.Contains("metal") || ad.Contains("ao")) && ti.sRGBTexture) { ti.sRGBTexture = false; d = true; }
            if (ti.textureCompression != TextureImporterCompression.CompressedHQ) { ti.textureCompression = TextureImporterCompression.CompressedHQ; d = true; }
            if (ti.maxTextureSize > 2048) { ti.maxTextureSize = 2048; d = true; }
            if (d) { ti.SaveAndReimport(); n++; }
        }
        if (n > 0) AssetDatabase.ImportAsset(G + dosya, ImportAssetOptions.ForceUpdate);
    }

    static GameObject Yerlestir(string dosya, Transform eb)
    {
        DokuAyarla(dosya);
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(G + dosya); if (!src) { Debug.LogError("HATA prolog glTF yok " + G + dosya); return null; }
        var g = (GameObject)Object.Instantiate(src, eb); g.name = Path.GetFileNameWithoutExtension(dosya);
        g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 180, 0));   // glTFast: Blender (x, y) → Unity (−x, −z) → karşı dönüş
        foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!mf.sharedMesh) continue; mf.gameObject.isStatic = true;
            string ad = mf.gameObject.name;
            string ak = ad.ToLowerInvariant();
            bool carpismasiz = new[] { "cali", "kilim", "tente", "_mal", "kuruot", "surot", "shrub", "grass", "rooibos", "camasir", "ip", "tel", "yaprak", "kiris", "oluk" }.Any(k => ak.StartsWith(k) || ak.Contains(k.StartsWith("_") ? k : "_" + k) || ak.Contains(k + "_"));   // "_mal" için "__mal" aranıyordu: tezgâh malları çarpışmalı kalıyordu   // bitki/kumaş/tel içinden geçilir; duvardan taşan çatı kirişleri (vigas, ~1,9 m) ve oluklar başa takılıyordu
            if (!carpismasiz && mf.sharedMesh.bounds.size.magnitude > 0.25f && !mf.GetComponent<Collider>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            // ince levhalar (kapı kanatları 7 cm, yarı açık olanlar sokağa taşıyor): NavMesh vokselleri bunları kaçırıyordu → oyuncu takılıyor, yol haritası geçilebilir sanıyordu.
            // Kaplama kutusu: mesh sınırlarının tamamı, en ince ekseni en az 0,35 m (yol haritası görsün, ajanlar dolaşsın)
            // bodrum merdiveni korkuluğu Blender'da girişin (kuzey ucu) önüne konmuştu: merdivene girilemiyordu, güneydeki 3 m'lik boşluk açıktı → güney kenarına taşı
            if (ad.StartsWith("MerdivenKorkuluk") && mf.GetComponent<Renderer>().bounds.center.z > 24f) { mf.transform.position += new Vector3(0f, 0f, -4.55f); Debug.Log("PROLOG merdiven korkuluğu güney kenarına taşındı"); }
            if (ad.EndsWith("_Kapi") || ad.Contains("_Kapi."))
            {
                foreach (var c in mf.GetComponents<Collider>()) Object.DestroyImmediate(c);
                KapiKutusu(mf);
            }
        }
        foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
        return g;
    }

    /// <summary>Kapı kanadına yönlü kutu: köşeler glTF'te dünya ekseninde pişmiş olabilir, çapraz (yarı açık) kanadın eksen hizalı kutusu
    /// bütün kapı boşluğunu/sokağı kapatıyordu (oto oynanış köy girişinde takılıyordu). Yatay düzlemde en uzun kenar yönü bulunur,
    /// kutu o yöne döndürülmüş alt nesneye konur; kalınlık en az 0,35 m.</summary>
    static void KapiKutusu(MeshFilter mf)
    {
        // Bir "_Kapi" örgüsü birden çok kanat içerebilir (Ev0/Ev1_Kapi: köyün her yanına dağılmış kanatlar tek örgüde).
        // Üçgenler bağlı parçalara ayrılır (aynı konumdaki köşeler birleşik sayılır), her kanada kendi yönünde kutu.
        var mesh = mf.sharedMesh; var v = mesh.vertices; var t = mesh.triangles; if (v.Length < 3) return;
        var ana = new int[v.Length]; for (int i = 0; i < ana.Length; i++) ana[i] = i;
        int Bul(int a) { while (ana[a] != a) { ana[a] = ana[ana[a]]; a = ana[a]; } return a; }
        void Birles(int a, int b) { a = Bul(a); b = Bul(b); if (a != b) ana[a] = b; }
        var konum = new System.Collections.Generic.Dictionary<Vector3Int, int>();
        for (int i = 0; i < v.Length; i++) { var k = Vector3Int.RoundToInt(v[i] * 1000f); if (konum.TryGetValue(k, out var o)) Birles(i, o); else konum[k] = i; }
        for (int i = 0; i < t.Length; i += 3) { Birles(t[i], t[i + 1]); Birles(t[i], t[i + 2]); }
        var gruplar = new System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<Vector3>>();
        for (int i = 0; i < v.Length; i++) { int r = Bul(i); if (!gruplar.TryGetValue(r, out var l)) gruplar[r] = l = new System.Collections.Generic.List<Vector3>(); l.Add(v[i]); }
        var tr = mf.transform; float olcek = Mathf.Max(1e-4f, (Mathf.Abs(tr.lossyScale.x) + Mathf.Abs(tr.lossyScale.z)) * 0.5f), enAz = 0.35f / olcek;
        int adet = 0;
        foreach (var l in gruplar.Values)
        {
            if (l.Count < 4) continue;
            Vector3 ort = Vector3.zero; foreach (var p in l) ort += p; ort /= l.Count;
            float sxx = 0, szz = 0, sxz = 0; foreach (var p in l) { float dx = p.x - ort.x, dz = p.z - ort.z; sxx += dx * dx; szz += dz * dz; sxz += dx * dz; }
            float aci = 0.5f * Mathf.Atan2(2f * sxz, sxx - szz) * Mathf.Rad2Deg;
            var don = Quaternion.Euler(0, -aci, 0); var ters = Quaternion.Inverse(don);
            Vector3 mn = Vector3.one * 1e9f, mx = -Vector3.one * 1e9f;
            foreach (var p in l) { var q = ters * (p - ort); mn = Vector3.Min(mn, q); mx = Vector3.Max(mx, q); }
            var boy = mx - mn; if (boy.magnitude * olcek < 0.3f) continue;   // kol, menteşe gibi kırıntılar
            boy = new Vector3(Mathf.Max(boy.x, enAz), boy.y, Mathf.Max(boy.z, enAz));
            var g = new GameObject("KapiKutu"); g.isStatic = true; g.transform.SetParent(tr, false);
            // kutu 2,5 m yukarı uzatılır: ~2 m'lik kanadın tepesine kapsül itilip oradan çatılara çıkılıyordu (oto oynanışta tek karede +2,5 m sıçrama)
            float ek = 2.5f / Mathf.Max(1e-4f, Mathf.Abs(tr.lossyScale.y));
            g.transform.localPosition = ort + don * ((mn + mx) * 0.5f) + Vector3.up * (ek * 0.5f); g.transform.localRotation = don; g.transform.localScale = Vector3.one;
            g.AddComponent<BoxCollider>().size = boy + Vector3.up * ek; adet++;
        }
        Debug.Log($"PROLOG kapikutu {mf.name}: {gruplar.Count} parça → {adet} kutu");
    }

    /// <summary>Cami bodrumu: menteşeli ahşap kapılar (yavaş aç / aralık / tekme; Kapi bileşeni) + sıcak fener ışıkları.
    /// Kot, Blender'daki "BodrumZemin" nesnesinin üst yüzünden okunur.</summary>
    /// <summary>Bodrum merdiveni ağzını aç: (1) arazi ızgarası Blender'daki boşluğa tam oturmamış, üst basamakların üstünü örtüyordu;
    /// (2) korkuluk (sur örgüsüne birleşmiş) girişin önündeydi. İkisinin de merdiven dikdörtgenindeki üçgenleri silinir
    /// (güney/düşme kenarını zaten cami avlu duvarı kapatıyor).</summary>
    static void MerdivenAc(Transform e)
    {
        var basamaklar = e.GetComponentsInChildren<Renderer>(true).Where(r => r.name.StartsWith("BodrumBasamak")).ToArray();
        if (basamaklar.Length == 0) { Debug.LogWarning("PROLOG merdiven basamağı yok"); return; }
        var b = basamaklar[0].bounds; foreach (var r in basamaklar) b.Encapsulate(r.bounds);
        float x0 = b.min.x, x1 = b.max.x, z0 = b.min.z - 0.4f, z1 = b.max.z + 0.05f, ust = b.max.y;   // ağız: basamak genişliği × (alt basamak önü .. üst basamak)
        bool Ic(Vector3 p) => p.x > x0 && p.x < x1 && p.z > z0 && p.z < z1;
        int Kes(MeshFilter mf, System.Func<Vector3, Vector3, Vector3, bool> sil)
        {
            var m = Object.Instantiate(mf.sharedMesh); m.name = mf.sharedMesh.name + "_merdiven"; var v = m.vertices; var tr = mf.transform; int adet = 0;
            var w = new Vector3[v.Length]; for (int i = 0; i < v.Length; i++) w[i] = tr.TransformPoint(v[i]);
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var t = m.GetTriangles(s); var kal = new System.Collections.Generic.List<int>(t.Length);
                for (int i = 0; i < t.Length; i += 3) { if (sil(w[t[i]], w[t[i + 1]], w[t[i + 2]])) { adet++; continue; } kal.Add(t[i]); kal.Add(t[i + 1]); kal.Add(t[i + 2]); }
                m.SetTriangles(kal, s);
            }
            if (adet == 0) { Object.DestroyImmediate(m); return 0; }
            var yol = "Assets/Bodycam/Navigasyon/" + m.name + ".asset"; AssetDatabase.DeleteAsset(yol); AssetDatabase.CreateAsset(m, yol);
            mf.sharedMesh = m; var mc = mf.GetComponent<MeshCollider>(); if (mc) { mc.sharedMesh = null; mc.sharedMesh = m; }
            return adet;
        }
        int arazi = 0, korkuluk = 0;
        foreach (var mf in e.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!mf.sharedMesh) continue;
            if (mf.name == "Arazi") arazi += Kes(mf, (a, c, d) => (Ic(a) || Ic(c) || Ic(d) || Ic((a + c + d) / 3f)) && Mathf.Max(a.y, c.y, d.y) > ust - 1.5f);
            else if (mf.name.StartsWith("Sur")) korkuluk += Kes(mf, (a, c, d) =>
            {   // korkuluk: merdivenin kuzey ucunda, avlu kotundan 0,9 m'ye kadar
                var o = (a + c + d) / 3f; if (o.y < ust - 0.4f || o.y > ust + 1.5f || o.z > b.max.z + 0.6f) return false;
                // merdiven genişliğinde korkuluğun tamamı; iki yandaki merdiven duvarlarının üstünde yalnız korkuluğun kuzey kısmı
                // (duvar uç yüzleri z≈24,9'da kalır: silinince duvar içi boş kalıyor, oyuncu içine sıkışıyordu)
                return (o.x > x0 && o.x < x1 && o.z > b.max.z + 0.02f) || (o.x > x0 - 0.45f && o.x < x1 + 0.45f && o.z > b.max.z + 0.16f);
            });
        }
        // merdiven duvarlarının (0,5 m) üstüne görünmez engel: oyuncu duvar tepesine çıkıp (rüzgâr/atlama) orada takılıyor ya da boşluğa yandan düşüyordu
        foreach (float xd in new[] { x0 - 0.2f, x1 + 0.2f })
        {
            var g = new GameObject("MerdivenDuvarEngel"); g.isStatic = true; g.transform.SetParent(e, false);
            float zg0 = 20.4f, zg1 = b.max.z + 0.12f;
            g.transform.position = new Vector3(xd, ust + 1.6f, (zg0 + zg1) * 0.5f);
            g.AddComponent<BoxCollider>().size = new Vector3(0.42f, 2.6f, zg1 - zg0);
        }
        // görünmez rampa: basamak burunlarından geçen eğik düzlem; kapsül basamak yüzlerine takılıp yukarı çıkamıyordu (iniş oluyordu, çıkış olmuyordu)
        {
            var alt = new Vector3((x0 + x1) * 0.5f, b.min.y + 0.02f, b.min.z);                        // en alt basamağın önü, bodrum zemini
            var ustN = new Vector3((x0 + x1) * 0.5f, ust + 0.3f, b.max.z + 0.05f);                    // en üst basamağın arkası, avlu kotu
            var yonR = ustN - alt; float boyR = yonR.magnitude;
            var g = new GameObject("MerdivenRampa"); g.isStatic = true; g.transform.SetParent(e, false);
            g.transform.rotation = Quaternion.LookRotation(yonR.normalized, Vector3.up);
            g.transform.position = (alt + ustN) * 0.5f - g.transform.up * 0.05f;                       // üst yüzü burun çizgisinde
            g.AddComponent<BoxCollider>().size = new Vector3(x1 - x0, 0.1f, boyR);
            Debug.Log($"PROLOG merdiven rampası: eğim {Mathf.Atan2(yonR.y, new Vector2(yonR.x, yonR.z).magnitude) * Mathf.Rad2Deg:F1}°, boy {boyR:F1} m");
        }
        Physics.SyncTransforms();
        Debug.Log($"PROLOG merdiven ağzı açıldı: arazi {arazi} üçgen, korkuluk {korkuluk} üçgen silindi (x {x0:F1}..{x1:F1}, z {z0:F1}..{z1:F1}, üst {ust:F2})");
    }

    static void Bodrum(Transform e)
    {
        var zemin = e.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("BodrumZemin"));
        if (!zemin || !zemin.GetComponent<Renderer>()) { Debug.LogWarning("PROLOG bodrum zemini yok"); return; }
        float zb = zemin.GetComponent<Renderer>().bounds.max.y;
        // bodrum parçaları birleştirmenin dışında kalır; çarpışmaları yoksa ekle (oyuncu basabilsin, yerleşim ışınları zemini görsün)
        foreach (var t in e.GetComponentsInChildren<MeshFilter>(true))
            if (t.name.StartsWith("Bodrum") && !t.GetComponent<Collider>()) t.gameObject.AddComponent<MeshCollider>();
        MerdivenAc(e);
        var kok = new GameObject("BodrumKapilar").transform; kok.SetParent(e, false);
        var ahsap = Malzemeler.Al("dark_wooden_planks", 1f, false, new Color(0.5f, 0.42f, 0.34f));
        var kasa = new Material(Shader.Find("HDRP/Lit")); kasa.SetColor("_BaseColor", new Color(0.12f, 0.09f, 0.06f)); kasa.SetFloat("_Smoothness", 0.2f);
        void LK(Transform eb, string ad, Vector3 m, Vector3 b, Material mt, bool carp = true)
        { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = ad; g.transform.SetParent(eb, false); g.transform.localPosition = m; g.transform.localScale = b; g.GetComponent<Renderer>().sharedMaterial = mt; if (!carp) Object.DestroyImmediate(g.GetComponent<Collider>()); }
        const bool BODRUM_KAPILARI = false;   // kanatlar ya koridoru kapatıyor ya da odadaki eşyaya takılıp açılmıyordu → kapı boşluğu açık (CoD akışı)
        foreach (var (ad, x) in new[] { ("RehineOdasi", 70.2f), ("Depo", 73.8f) })
        {
            if (!BODRUM_KAPILARI) continue;
            var m = new GameObject("Kapi_" + ad).transform; m.SetParent(kok, false); m.position = new Vector3(x, zb, 16.0f); m.rotation = Quaternion.Euler(0, -90, 0);
            var kanat = new GameObject("Kanat").transform; kanat.SetParent(m, false); float h = 2.05f, gen = 1.1f, w = gen - 0.03f;
            LK(kanat, "Panel", new Vector3(w / 2 + 0.015f, h / 2 + 0.01f, 0), new Vector3(w, h, 0.05f), ahsap);
            LK(kanat, "Kol", new Vector3(w - 0.1f, 1.0f, 0.05f), new Vector3(0.1f, 0.03f, 0.04f), kasa, false);
            var k = m.gameObject.AddComponent<Kapi>(); k.kanat = kanat; k.genislik = gen; k.kirilabilir = true;
            k.zorunluYon = ad == "RehineOdasi" ? -1 : 1;   // kanat odanın içine açılır (rehine odası batıda, depo doğuda); koridoru kapatmaz
        }
        foreach (var (p, lm) in new[] { (new Vector3(72f, zb + 1.1f, 15.5f), 380f), (new Vector3(66.5f, zb + 2.2f, 17f), 260f), (new Vector3(77f, zb + 2.2f, 17f), 220f) })
        {
            var l = new GameObject("BodrumFener").AddComponent<Light>(); l.gameObject.AddComponent<HDAdditionalLightData>(); l.transform.SetParent(A.isiklar, true); l.transform.position = p;
            l.type = LightType.Point; l.lightUnit = LightUnit.Lumen; l.intensity = lm * 1.8f; l.useColorTemperature = true; l.colorTemperature = 2100; l.range = 8f; l.shadows = LightShadows.Soft;
            l.gameObject.AddComponent<IsikTitreme>();
        }
        // bodrum yerel pozlama hacmi: dış akşam pozlaması (alt sınır EV 9,6) fener ışığındaki odayı zifiri gösteriyordu; içeride göz alışır
        {
            string bp = "Assets/Bodycam/Settings/PrologBodrumProfil.asset"; AssetDatabase.DeleteAsset(bp);
            var bprof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(bprof, bp);
            var bpoz = bprof.Add<Exposure>(true); bpoz.mode.Override(ExposureMode.AutomaticHistogram); bpoz.limitMin.Override(4.5f); bpoz.limitMax.Override(9f); bpoz.compensation.Override(0.3f);
            AssetDatabase.AddObjectToAsset(bpoz, bprof); AssetDatabase.SaveAssets();
            var bv = new GameObject("BodrumPozlama"); bv.transform.SetParent(kok, false); bv.transform.position = new Vector3(72f, zb + 1.6f, 16f);
            bv.layer = 2; var bc = bv.AddComponent<BoxCollider>();   // Ignore Raycast: mermi/bakış ışınları takılmasın
            bc.isTrigger = true; bc.size = new Vector3(18f, 3.6f, 9f);
            var vol = bv.AddComponent<Volume>(); vol.isGlobal = false; vol.priority = 20; vol.blendDistance = 1.5f; vol.sharedProfile = bprof;
        }
        Debug.Log($"PROLOG bodrum kot {zb:0.00}, 2 kapı, 3 fener");
    }

    [MenuItem("VANTA/Prolog Kur")]
    public static void Kur()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        A.kok = new GameObject("Mekan").transform; A.isiklar = new GameObject("Isiklar").transform; A.esyalar = new GameObject("Esyalar").transform;
        Yerlestir("prolog_koy.gltf", A.kok);
        Bodrum(A.kok);
        // şafak güneşi: alçak (7°), doğudan, turuncu; kum fırtınası ilerledikçe sis onu söndürür
        var gun = new GameObject("Gunes").AddComponent<Light>(); gun.gameObject.AddComponent<HDAdditionalLightData>(); gun.type = LightType.Directional; gun.transform.SetParent(A.isiklar, true);
        gun.lightUnit = LightUnit.Lux; gun.intensity = 22000f; gun.useColorTemperature = true; gun.colorTemperature = 4200;   // AKŞAM (18:12): batıda, ufka 4° yakın; atmosfer (fiziksel gökyüzü) ışığı ayrıca kızartıp kısar   // gerçekçi sabah: güçlü, hafif sıcak (3500 K her şeyi sarıya boyuyordu)
        gun.shadows = LightShadows.Soft;   // (önceden yorumun içinde kalmıştı: güneş gölge düşürmüyordu)
        gun.transform.rotation = Quaternion.LookRotation(new Vector3(0.95f, -0.15f, 0.26f));   // batıdan doğuya, ~9°: uzun akşam gölgeleri ama köy güneşte
        {   // keskin ama yumuşak kenarlı uzun şafak gölgeleri, güneş huzmesi (hacimsel sis içinde)
            var hd = gun.GetComponent<HDAdditionalLightData>(); hd.SetShadowResolution(4096); hd.angularDiameter = 1.2f; hd.volumetricDimmer = 1.4f;
            hd.shadowDimmer = 1f;
        }
        // gökyüzü dolgu ışığı (gölgede kalan duvarlar simsiyah olmasın): batıdan, soğuk, gölgesiz, zayıf
        var dolgu = new GameObject("GokDolgu").AddComponent<Light>(); dolgu.gameObject.AddComponent<HDAdditionalLightData>(); dolgu.type = LightType.Directional; dolgu.transform.SetParent(A.isiklar, true);
        dolgu.lightUnit = LightUnit.Lux; dolgu.intensity = 1500f; dolgu.useColorTemperature = true; dolgu.colorTemperature = 8500; dolgu.shadows = LightShadows.None;
        dolgu.transform.rotation = Quaternion.LookRotation(new Vector3(-0.6f, -0.6f, -0.45f));   // güneşin karşısından (doğu göğü): güneşe sırtı dönük yüzler aydınlanır
        // hacim: dış profilden kopya (gökyüzü + pozlama), kum rengi sis; şiddeti KumFirtinasi sürer
        var vg = new GameObject("Hacim"); var vol = vg.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 10;   // bodycam efekt hacminin üstünde (sis/pozlama burada)
        // ana dış profilin derin kopyası (alt bileşenler dahil; Instantiate bileşenleri paylaşıyordu → kaynak profil bozulurdu)
        string py = "Assets/Bodycam/Settings/PrologProfil.asset"; AssetDatabase.DeleteAsset(py); AssetDatabase.CopyAsset(Pier9Kurucu.PROFIL, py); AssetDatabase.ImportAsset(py);
        var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(py);
        var sis = IsikGercekci.Bilesen<Fog>(prof);
        sis.enabled.Override(true); sis.enableVolumetricFog.Override(true); sis.meanFreePath.Override(260f); sis.albedo.Override(new Color(0.8f, 0.72f, 0.62f)); sis.baseHeight.Override(0f); sis.maximumHeight.Override(30f);
        var poz = IsikGercekci.Bilesen<Exposure>(prof); poz.mode.Override(ExposureMode.AutomaticHistogram); poz.limitMin.Override(9.6f); poz.limitMax.Override(14f); poz.compensation.Override(-0.4f);   // akşam: otomatik pozlama karanlığı gündüze çeviremesin (alt sınır EV 10,8) poz.histogramPercentages.Override(new Vector2(40f, 85f));   // kum ve gök beyaza kaçıyordu: belirgin kısık   // parlak çöl sabahı EV 15+: üst sınır 14 görüntüyü patlatıyordu
        var il = IsikGercekci.Bilesen<IndirectLightingController>(prof); il.indirectDiffuseLightingMultiplier.Override(1.25f);   // 1,6 gölgeleri düzleştiriyordu
        var ton = IsikGercekci.Bilesen<Tonemapping>(prof); ton.mode.Override(TonemappingMode.ACES);
        if (prof.TryGet<VolumetricClouds>(out var vc)) vc.active = false;   // toz pusu var, bulut gerekmez
        // derinlik ve gölge: uzun gölge mesafesi + 4 kademe, temas gölgeleri (eşya/insan ayak dibi), ortam kapatma (duvar dipleri, kapı içleri), dolaylı ışık sekmesi
        var gol = IsikGercekci.Bilesen<HDShadowSettings>(prof); gol.maxShadowDistance.Override(220f); gol.cascadeShadowSplitCount.Override(4);
        var temas = IsikGercekci.Bilesen<ContactShadows>(prof); temas.enable.Override(true); temas.length.Override(0.45f); temas.opacity.Override(0.9f); temas.maxDistance.Override(60f);
        var ao = IsikGercekci.Bilesen<ScreenSpaceAmbientOcclusion>(prof); ao.intensity.Override(1.5f); ao.radius.Override(1.6f); ao.directLightingStrength.Override(0.25f);
        var gi = IsikGercekci.Bilesen<GlobalIllumination>(prof); gi.enable.Override(true);
        sis.anisotropy.Override(0.65f); sis.depthExtent.Override(140f); sis.globalLightProbeDimmer.Override(0.8f);
        var blm = IsikGercekci.Bilesen<Bloom>(prof); blm.intensity.Override(0.16f); blm.scatter.Override(0.65f); blm.threshold.Override(1.1f);
        var rk = IsikGercekci.Bilesen<ColorAdjustments>(prof); rk.contrast.Override(16f); rk.saturation.Override(0f); rk.colorFilter.Override(new Color(1f, 0.985f, 0.96f));   // sepya filtre kaldırıldı
        var vig = IsikGercekci.Bilesen<Vignette>(prof); vig.intensity.Override(0.18f); vig.smoothness.Override(0.5f);
        // ---- görüntü kalitesi: gölgelendirme, derinlik, renk (gerçekçi çöl sabahı)
        // mikro gölgeler: normal haritalardaki girintiler kendi gölgesini düşürür (kerpiç, taş, kum dokusu derinleşir)
        var mg = IsikGercekci.Bilesen<MicroShadowing>(prof); mg.enable.Override(true); mg.opacity.Override(0.85f);
        // ortam kapatma: duvar dipleri, kapı içleri, sokak köşeleri; temas gölgeleri biraz uzun
        ao.intensity.Override(1.8f); ao.radius.Override(2.2f); ao.directLightingStrength.Override(0.4f);
        temas.length.Override(0.6f);
        // renk derecelendirme: gölgeler hafif soğuk/mavimsi (gök yansıması), parlak alanlar sıcak altın; beyaz dengesi doğal
        var smh = IsikGercekci.Bilesen<ShadowsMidtonesHighlights>(prof);
        smh.shadows.Override(new Vector4(0.94f, 0.98f, 1.06f, -0.02f)); smh.midtones.Override(new Vector4(1.0f, 1.0f, 0.99f, 0f)); smh.highlights.Override(new Vector4(1.05f, 1.01f, 0.95f, 0f));
        var wb = IsikGercekci.Bilesen<WhiteBalance>(prof); wb.temperature.Override(-4f); wb.tint.Override(0f);
        var lgg = IsikGercekci.Bilesen<LiftGammaGain>(prof); lgg.lift.Override(new Vector4(1f, 1f, 1.02f, -0.015f)); lgg.gamma.Override(new Vector4(1f, 1f, 1f, 0.01f));
        rk.saturation.Override(6f); rk.contrast.Override(14f);
        // derinlik: hacimsel pus ışığı huzme olarak taşır, uzaklar soluklaşır (atmosferik perspektif)
        sis.anisotropy.Override(0.72f); sis.depthExtent.Override(220f);
        var gren = IsikGercekci.Bilesen<FilmGrain>(prof); gren.intensity.Override(0f); gren.active = false;   // temiz FPS görüntüsü (oyuncu testi: bulanık/kalitesiz görünüyordu)
        if (prof.TryGet<MotionBlur>(out var hb0)) hb0.active = false;
        EditorUtility.SetDirty(prof); AssetDatabase.SaveAssets(); vol.sharedProfile = prof;

        // oyuncu: iniş tepesi (A), köy kapısına (B) bakar
        var oy = A.OyuncuKur(U(76f, -47f, 9f), Mathf.Atan2(40f - 76f, -18f + 47f) * Mathf.Rad2Deg, "Assets/Bodycam/Settings/VantaIcProfil.asset");   // bodycam kamera efektleri
        {   // kamera profili: hareket bulanıklığı ve film greni kapalı (klasik FPS, net görüntü)
            var ic = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Bodycam/Settings/VantaIcProfil.asset");
            if (ic) { if (ic.TryGet<MotionBlur>(out var hb)) hb.active = false; if (ic.TryGet<FilmGrain>(out var fg2)) fg2.active = false; if (ic.TryGet<ChromaticAberration>(out var ca)) ca.active = false; EditorUtility.SetDirty(ic); AssetDatabase.SaveAssets(); }
        }
        foreach (var hd in oy.GetComponentsInChildren<HDAdditionalCameraData>(true)) { hd.stopNaNs = true; hd.volumeLayerMask |= 1 << 2; }   // bodrum pozlama hacmi Ignore Raycast katmanında: kamera onu da okusun (yoksa bodrum zifiri kalıyordu)
        // tam donanım (bütün bölümlerde ortak): ACR + Glock 17 + karambit, 3 yedek şarjör, 3 zırh plakası; VantaHUD kendiliğinden kurulur
        OyunKur.Donat(oy, 0, 6, 100f);   // CoD: 6 yedek şarjör + ölen düşmandan cephane
        HudDokulari();
        // kum fırtınası: bölge bazlı şiddet (A sakin → B → C → batı sokakları → konvoy yolu tam fırtına)
        var fg = new GameObject("KumFirtinasi"); var kf = fg.AddComponent<KumFirtinasi>(); kf.hacim = vol; kf.oyuncu = oy.transform; kf.kumVFX = AssetDatabase.LoadAssetAtPath<UnityEngine.VFX.VisualEffectAsset>("Assets/Vanta/VFX/Ornek/VFX/Smoke.vfx");
        string S = "Assets/Vanta/Ses/Prolog/";
        // adım: sıkışmış toprak üstünde bot (8 çeşit, tekrar hissi yok); paket yoksa eski 4 kum sesi
        kf.kumAdim = Enumerable.Range(1, 8).Select(i => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Essential_Footsteps_SFX_SK/Dirt/Footsteps/Footstep_Dirt_Boots_Walk_{i}.wav")).Where(c => c).ToArray();
        if (kf.kumAdim.Length < 4) kf.kumAdim = Enumerable.Range(0, 4).Select(i => AssetDatabase.LoadAssetAtPath<AudioClip>($"{S}adim_kum_{i}.ogg")).Where(c => c).ToArray();
        kf.firtinaDongu = AssetDatabase.LoadAssetAtPath<AudioClip>(S + "firtina_dongu.ogg"); kf.hafifRuzgar = AssetDatabase.LoadAssetAtPath<AudioClip>(S + "ruzgar_hafif.ogg");
        kf.kumCarpma = AssetDatabase.LoadAssetAtPath<AudioClip>(S + "kum_carpma.ogg");
        kf.bolgeMerkez = new[] { U(78, -52), U(40, -22), U(40, 5), U(0, 25), U(-30, 40) };
        kf.bolgeSiddet = new[] { 0.12f, 0.22f, 0.32f, 0.6f, 0.95f };
        kf.siddet = 0.12f; kf.hedef = 0.12f;
        // P-5: tahliye helikopterine son ~50 m'de patlama (konvoy yolunda); sonra sürünme → Marcus'un dönüşü (sinematik, sonra eklenecek)
        var pg = new GameObject("PrologPatlama"); pg.transform.position = U(-36f, 48f); var pp = pg.AddComponent<PrologPatlama>(); pp.yaricap = 10f; pp.sure = 14f;
        PrologCevreKur.Kur(A.kok);                 // ufka kadar kum tepeleri
        PrologCevreKur.Sinir(A.kok);
        PrologCevreKur.Lambalar(A.kok);            // akşam: gaz lambaları ve ateş varilleri               // oynanabilir alan: görünmez duvarlar + düşme koruması
        PrologSavasKur.Kur(A.kok, U(40f, -21f));   // savaş alanı dekoru: NavMesh pişirilmeden önce (kum torbaları engel)
        PrologDolgu.Kur(A.kok);   // köy dolgusu (eşya, araç, barikat) — yol ağı pişirilmeden önce
        PrologAkisKur.Kur(oy);   // Marcus, milisler, köylü, yardım ekibi, konvoy, replikler, akış (patlama kurulduktan sonra)
        new GameObject("PrologTest").AddComponent<PrologTest>();   // yalnız oynatma testinde çalışır
        Directory.CreateDirectory(Path.GetDirectoryName(SAHNE));
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), SAHNE);
        var liste = EditorBuildSettings.scenes.ToList(); if (!liste.Any(s => s.path == SAHNE)) { liste.Add(new EditorBuildSettingsScene(SAHNE, true)); EditorBuildSettings.scenes = liste.ToArray(); }
        Debug.Log("PROLOG sahne kuruldu");
    }
    /// <summary>HUD silah çizimleri, simgeler ve damar dokusu: saydam kenar temiz, mip yok, sıkıştırmasız (proje geneli yeniden içe aktarmayı tetiklememek için postprocessor değil).</summary>
    public static void HudDokulari()
    {
        AssetDatabase.Refresh();
        var dosyalar = Directory.GetFiles("Assets/Vanta/Arayuz/Resources/VantaHUD/Silahlar", "*.png")
            .Concat(Directory.GetFiles("Assets/Vanta/Arayuz/Resources/VantaHUD/Ikon", "*.png")).Append("Assets/Vanta/Arayuz/Resources/VantaHUD/damar_kenar.png");
        foreach (var y in dosyalar)
        {
            var t = AssetImporter.GetAtPath(y.Replace("\\", "/")) as TextureImporter; if (t == null || (t.alphaIsTransparency && !t.mipmapEnabled)) continue;
            t.alphaIsTransparency = true; t.mipmapEnabled = false; t.npotScale = TextureImporterNPOTScale.None; t.textureCompression = TextureImporterCompression.Uncompressed; t.wrapMode = TextureWrapMode.Clamp; t.SaveAndReimport();
        }
    }

    public static void KurCik() { Kur(); if (Application.isBatchMode) EditorApplication.Exit(0); }

    /// <summary>Oynatma testi: HUD olaylarını tetikleyip Logs/prologtest/*.png kaydeder (KALSIN=1 ile çalıştır).</summary>
    /// <summary>Otomatik oynanış: mantık kipi (kamera kapalı, hızlı; Logs/prologoto_ozet.txt). PROLOG_VIDEO=1 → kareler Logs/prologvideo; PROLOG_SURE: oyun saniyesi sınırı.</summary>
    public static void OynaOto()
    {
        EditorSceneManager.OpenScene(SAHNE, OpenSceneMode.Single);
        new GameObject("PrologOto").AddComponent<PrologOto>();   // sahneye kaydedilmez; yalnız bu oyun oturumu
        bool vid = System.Environment.GetEnvironmentVariable("PROLOG_VIDEO") == "1";
        PlayerPrefs.SetInt("prologoto", 1); PlayerPrefs.SetInt("prologoto_video", vid ? 1 : 0);
        var sure = System.Environment.GetEnvironmentVariable("PROLOG_SURE"); if (!string.IsNullOrEmpty(sure)) PlayerPrefs.SetFloat("prologoto_sure", float.Parse(sure, System.Globalization.CultureInfo.InvariantCulture));
        PlayerPrefs.Save();
        EditorApplication.isPlaying = true;
    }

    public static void OynaTest()
    {
        EditorSceneManager.OpenScene(SAHNE, OpenSceneMode.Single);
        if (Directory.Exists("Logs/prologtest")) Directory.Delete("Logs/prologtest", true);
        PlayerPrefs.SetInt("prologtest", 1); PlayerPrefs.Save();
        EditorApplication.isPlaying = true;
    }

    /// <summary>Önizleme: köyden bakışlar; PROLOG_SIDDET ortam değişkeni fırtına şiddetini sabitler (0..1).</summary>
    public static void Goruntule()
    {
        EditorSceneManager.OpenScene(SAHNE, OpenSceneMode.Single); ShaderUtil.allowAsyncCompilation = false; Directory.CreateDirectory("Logs/prolog");
        var oy = GameObject.Find("Oyuncu"); if (oy) { foreach (var c in oy.GetComponentsInChildren<Camera>()) c.enabled = false; foreach (var r in oy.GetComponentsInChildren<Renderer>()) r.enabled = false; }
        float s = float.Parse(System.Environment.GetEnvironmentVariable("PROLOG_SIDDET") ?? "0.15", System.Globalization.CultureInfo.InvariantCulture);
        var vol = Object.FindFirstObjectByType<Volume>(); if (vol && vol.sharedProfile.TryGet<Fog>(out var sis)) { sis.meanFreePath.Override(Mathf.Lerp(140f, 7f, Mathf.Pow(s, 0.7f))); sis.albedo.Override(Color.Lerp(new Color(0.85f, 0.68f, 0.5f), new Color(0.62f, 0.45f, 0.3f), s)); sis.maximumHeight.Override(Mathf.Lerp(30f, 120f, s)); }
        var g = new GameObject("K"); var kam = g.AddComponent<Camera>(); kam.fieldOfView = 62; kam.nearClipPlane = 0.05f; kam.farClipPlane = 2000; g.AddComponent<HDAdditionalCameraData>().stopNaNs = true;
        float Y(Vector3 p) => Physics.Raycast(p + Vector3.up * 50, Vector3.down, out var h, 100) ? h.point.y : 0;
        var bak = new (string ad, Vector3 p, Vector3 h)[] {
            ("1_tepe", U(76, -47), U(40, -18, 3)), ("2_kapi", U(44, -38), U(40, -16, 3)), ("3_meydan", U(40, -9), U(42, 15, 2.2f)), ("4_cami", U(52, 12), U(80, 30, 8)),
            ("5_avlu", U(67, 26), U(73, 21, 0f)), ("6_heli", U(70, -46), U(82, -56, 2f)) };
        var sadece = System.Environment.GetEnvironmentVariable("PROLOG_BAK");
        foreach (var (ad, p0, h) in bak)
        {
            if (!string.IsNullOrEmpty(sadece) && !sadece.Split(',').Any(x => ad.StartsWith(x + "_"))) continue;
            var p = new Vector3(p0.x, Y(p0) + 1.7f, p0.z); g.transform.SetPositionAndRotation(p, Quaternion.LookRotation(h - p));
            var kf = Object.FindFirstObjectByType<KumFirtinasi>(); if (kf) kf.Onizle(Mathf.Max(s, 0.35f), p);   // savrulan kum ve toz perdesi görünsün
            var rt = new RenderTexture(1280, 720, 24); kam.targetTexture = rt; for (int i = 0; i < 16; i++) kam.Render();
            RenderTexture.active = rt; var tx = new Texture2D(1280, 720, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tx.Apply(); RenderTexture.active = null;
            File.WriteAllBytes($"Logs/prolog/{ad}_{s:0.00}.jpg", tx.EncodeToJPG(90)); Debug.Log("PROLOG bakış " + ad);
        }
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }
}
