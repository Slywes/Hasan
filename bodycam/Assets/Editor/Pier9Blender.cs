using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using A = AtolyeKurucu;

// VANTA — Pier 9, Blender'dan gelen sahneler (Araclar/vanta_kit/*.py → DISA=… GLB → Assets/Fab/Vanta/pier9_blender/).
// Blender (x, y, z-yukarı) → glTF (Y-yukarı) → glTFast → Unity (x, y-yukarı, z). Konumlar bina planına göre (m).
//  · Pier9_Ic  : oynanabilir iç mekân — lobi, operasyon merkezi, brifing, cephanelik, Kenan'ın ofisi, sunucu odası
//  · Pier9_Dis : sinematik dış görünüm — bina, kampüs, araçlar, rıhtım, şehir
public static class Pier9Blender
{
    const string G = "Assets/Fab/Vanta/pier9_blender/";
    public const string SAHNE_IC = "Assets/Vanta/Scenes/Pier9_Ic.unity", SAHNE_DIS = "Assets/Vanta/Scenes/Pier9_Dis.unity";
    const float KH = 4.2f;

    // (dosya, bina planındaki ofset: Blender yerel x → +ox, Blender yerel y → +oz, kat yüksekliği → oy)
    static readonly (string dosya, Vector3 ofset)[] IC = {
        ("lobi.gltf", new Vector3(0, 0, 0)),
        ("ops.gltf", new Vector3(0, 2 * KH, 0)),
        ("oda_brifing.gltf", new Vector3(24, KH, 14)),
        ("oda_cephanelik.gltf", new Vector3(26, 0, 14.5f)),
        ("oda_kenan.gltf", new Vector3(22, 2 * KH, 16)),
        ("oda_sunucu.gltf", new Vector3(22, 2 * KH, 1)),
        ("oda_garaj.gltf", new Vector3(24.5f, 0, 0.4f)),          // zemin, koridorun güneyi (kapı x25.5–26.9; kepenk güneyde, dışarı)
        ("oda_dolap.gltf", new Vector3(24.5f, KH, 0.4f)),         // 1. kat: ekip dolapları, Marcus'un dolabı (kapı x29.9–31.1)
        ("oda_dinlenme.gltf", new Vector3(31.9f, KH, 0.4f)),      // 1. kat: dinlenme + mutfak (kapı x32.5–33.7)
        ("oda_cati.gltf", new Vector3(0, 3 * KH, 0)),              // çatı terası: heli pisti, antenler, radom (merdiven kulesinden çıkılır)
    };

    /// <summary>.gltf'in yanındaki ayrı dokular (&lt;ad&gt;_doku/): normal haritası türü, doğrusal (sRGB değil) veri haritaları, sıkıştırma.
    /// glTFast bunları Unity doku varlığı olarak kullanır → BC7/DXT sıkıştırılmış (GLB'ye gömülü doku ham RGBA32 kalıyordu: bellek ×4–8).</summary>
    static void DokuAyarla(string dosya)
    {
        string klasor = G + Path.GetFileNameWithoutExtension(dosya) + "_doku";
        if (!AssetDatabase.IsValidFolder(klasor)) return;
        int n = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { klasor }))
        {
            var yol = AssetDatabase.GUIDToAssetPath(guid); var ti = AssetImporter.GetAtPath(yol) as TextureImporter; if (ti == null) continue;
            string ad = Path.GetFileNameWithoutExtension(yol).ToLowerInvariant(); bool d = false;
            bool normal = ad.Contains("normal") || ad.Contains("_nor"), veri = ad.Contains("puruz") || ad.Contains("rough") || ad.Contains("metal") || ad.Contains("_arm") || ad.Contains("ao");
            if (normal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; d = true; }
            if (veri && ti.sRGBTexture) { ti.sRGBTexture = false; d = true; }
            if (ti.textureCompression != TextureImporterCompression.CompressedHQ) { ti.textureCompression = TextureImporterCompression.CompressedHQ; d = true; }
            if (ti.maxTextureSize > 2048) { ti.maxTextureSize = 2048; d = true; }
            if (d) { ti.SaveAndReimport(); n++; }
        }
        if (n > 0) AssetDatabase.ImportAsset(G + dosya, ImportAssetOptions.ForceUpdate);   // malzemeler güncel dokuyu görsün
        Debug.Log($"PIER9B doku ayarı {dosya}: {n} doku yeniden içe aktarıldı");
    }

    static GameObject Yerlestir(string dosya, Vector3 ofset, Transform ebeveyn)
    {
        if (dosya.EndsWith(".gltf")) DokuAyarla(dosya);
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(G + dosya);
        if (!src) { Debug.LogError("HATA GLB yok " + G + dosya); return null; }
        var g = (GameObject)Object.Instantiate(src, ebeveyn); g.name = Path.GetFileNameWithoutExtension(dosya);
        // glTFast içe aktarımı Blender (x, y) → Unity (−x, −z) veriyor (Y ekseni etrafında 180°; ayna değil) → karşı dönüş
        g.transform.SetPositionAndRotation(ofset, Quaternion.Euler(0, 180, 0));
        foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!mf.sharedMesh) continue;
            var b = mf.sharedMesh.bounds.size;
            if (b.magnitude > 0.3f && !mf.gameObject.GetComponent<Collider>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            mf.gameObject.isStatic = true;
        }
        foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
        var rs = g.GetComponentsInChildren<Renderer>(); var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
        var ornek = rs.SelectMany(r => r.sharedMaterials).Where(m => m).SelectMany(m => m.GetTexturePropertyNames().Select(m.GetTexture)).OfType<Texture2D>().FirstOrDefault(t => t.width >= 1024);
        Debug.Log($"PIER9B {dosya} sınır min={bb.min} max={bb.max} renderer={rs.Length} örnek doku={(ornek ? ornek.name + " " + ornek.format + " " + ornek.width : "yok")}");
        return g;
    }

    static Light Isik(Transform e, string ad, LightType tip, Vector3 p, float lumen, float kelvin, float menzil, Vector3? yon = null, float aci = 0f, bool golge = false)
    {
        var l = A.Isik(ad, tip, p, Vector3.zero, lumen, kelvin, menzil, golge); l.transform.SetParent(e, true);
        if (yon.HasValue) l.transform.rotation = Quaternion.LookRotation(yon.Value);
        if (tip == LightType.Spot && aci > 0) { l.spotAngle = aci; l.innerSpotAngle = aci * 0.6f; }
        return l;
    }

    static void Profil(bool dis)
    {
        string yol = dis ? Pier9Kurucu.PROFIL : "Assets/Bodycam/Settings/VantaIcProfil.asset";
        if (!dis && !File.Exists(yol)) AssetDatabase.CopyAsset(Pier9Kurucu.PROFIL, yol);
        var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(yol);
        if (!dis)
        {   // iç mekân: gökyüzü yalnız camdan; pozlama iç mekâna göre, sis kapalı
            if (prof.TryGet<Fog>(out var f)) f.enabled.Override(false);
            if (prof.TryGet<VolumetricClouds>(out var vc)) vc.active = false;   // iç mekânda bulut gerekmez (ve lavapipe'ta siyah kare yapar)
            if (prof.TryGet<Exposure>(out var e)) { e.mode.Override(ExposureMode.AutomaticHistogram); e.limitMin.Override(2f); e.limitMax.Override(9f); e.compensation.Override(0.0f); }
            // gerçekçilik: dolaylı ışık sekmesi (SSGI), yansıma (SSR: cilalı zemin, cam, ekran), temas gölgeleri (masa/koltuk/insan ayağı), oda köşelerinde AO
            var ssgi = IsikGercekci.Bilesen<GlobalIllumination>(prof); ssgi.enable.Override(true);
            var ssr = IsikGercekci.Bilesen<ScreenSpaceReflection>(prof); ssr.enabled.Override(true);
            var temas = IsikGercekci.Bilesen<ContactShadows>(prof); temas.enable.Override(true); temas.length.Override(0.3f); temas.opacity.Override(0.95f);
            var ao = IsikGercekci.Bilesen<ScreenSpaceAmbientOcclusion>(prof); ao.intensity.Override(1.6f); ao.radius.Override(1.2f); ao.directLightingStrength.Override(0.35f);
            var blm = IsikGercekci.Bilesen<Bloom>(prof); blm.intensity.Override(0.12f); blm.scatter.Override(0.6f); blm.threshold.Override(1.2f);
            var ton = IsikGercekci.Bilesen<Tonemapping>(prof); ton.mode.Override(TonemappingMode.ACES);
            var vig = IsikGercekci.Bilesen<Vignette>(prof); vig.intensity.Override(0.18f);
            EditorUtility.SetDirty(prof); AssetDatabase.SaveAssets();
        }
        var v = new GameObject("GlobalVolume").AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = prof;
    }

    /// <summary>Oda sınırında yerel hacim: yalnız pozlama telafisi (otomatik pozlamanın karanlık odayı aşırı açmasını önler).</summary>
    static void YerelPozlama(string ad, Vector3 mn, Vector3 mx, float telafi)
    {
        string yol = $"Assets/Bodycam/Settings/Vanta_{ad}.asset";
        var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(yol);
        if (!prof) { prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, yol); }
        if (!prof.TryGet<Exposure>(out var e)) e = prof.Add<Exposure>(true);
        e.mode.Override(ExposureMode.AutomaticHistogram); e.compensation.Override(telafi); e.limitMin.Override(2f); e.limitMax.Override(9f);
        EditorUtility.SetDirty(prof); AssetDatabase.SaveAssets();
        var g = new GameObject(ad); g.transform.position = (mn + mx) / 2;
        var b = g.AddComponent<BoxCollider>(); b.isTrigger = true; b.size = mx - mn;
        var v = g.AddComponent<Volume>(); v.isGlobal = false; v.blendDistance = 1.5f; v.priority = 10; v.sharedProfile = prof;
    }

    static Material Mt(string ad, Color c, float puruz, float metal = 0f, Color? isima = null)
    {
        string yol = $"Assets/Bodycam/Malzemeler/Vanta_P9B_{ad}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (!m) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, yol); }
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", puruz); m.SetFloat("_Metallic", metal);
        if (isima.HasValue) { m.SetColor("_EmissiveColor", isima.Value); m.SetFloat("_UseEmissiveIntensity", 0f); }
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
    }
    /// <summary>Koridorlar + zikzak merdiven kulesi: odaların kapı açıklıklarını birbirine bağlar.
    /// Zemin koridoru x24–39 z8.2–14 (lobi doğu kapısı z11.5–13.5, cephanelik kapısı z14.5 x30–31.4);
    /// 1. kat koridoru aynı izde y4.2 (brifing kapısı x25–26.2); 2. kat x20–39 z8.2–15.8 (ops kapısı x20 z10–11.4, Kenan x25–26.2 z16, sunucu x28–29.4 z8).
    /// Merdiven kulesi x39.2–44.6 z8.2–15.4: her kat iki kol (12 basamak × 0,175 m × 0,3 m), ara sahanlık z13.4–15.4.</summary>
    static void Baglantilar(Transform e)
    {
        // gerçek PBR dokular (Poly Haven CC0), dünya izdüşümlü (triplanar): kutular gerilmez
        var zemin = Malzemeler.Al("concrete_floor_worn_001", 0.5f, true, new Color(0.42f, 0.44f, 0.47f), 0.6f);
        var duvar = Malzemeler.Al("painted_plaster_wall", 0.5f, true, new Color(0.62f, 0.63f, 0.66f), 0.6f);
        var tavan = Malzemeler.Al("ceiling_interior", 0.5f, true, new Color(0.3f, 0.3f, 0.32f), 0.8f);
        var basamak = Malzemeler.Al("concrete_wall_006", 0.6f, true, new Color(0.35f, 0.35f, 0.37f), 1f);
        var led = Mt("KoridorLED", Color.white, 0.5f, 0f, new Color(1f, 0.95f, 0.88f) * 600f);
        var kupeste = Mt("Kupeste", new Color(0.05f, 0.05f, 0.055f), 0.5f, 0.9f);
        void K(string ad, float x0, float y0, float z0, float x1, float y1, float z1, Material m) => A.Kutu(ad, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), m, e);
        void Koridor(string ad, float x0, float x1, float z0, float z1, float y, float tavanY, bool guneyDuvar, params float[] kapi)
        {
            K(ad + "_Zemin", x0, y - 0.1f, z0, x1, y, z1, zemin);
            K(ad + "_Tavan", x0, tavanY, z0, x1, tavanY + 0.1f, z1, tavan);
            if (guneyDuvar)   // güney duvarı; kapi = (x başı, x sonu) çiftleri → 2,3 m kapı boşluğu + lento
            {
                float im = x0;
                for (int i = 0; i + 1 < kapi.Length; i += 2)
                {
                    K(ad + "_GuneyDuvar" + i, im, y, z0 - 0.2f, kapi[i], tavanY, z0, duvar);
                    K(ad + "_Lento" + i, kapi[i], y + 2.3f, z0 - 0.2f, kapi[i + 1], tavanY, z0, duvar); im = kapi[i + 1];
                }
                K(ad + "_GuneyDuvarSon", im, y, z0 - 0.2f, x1, tavanY, z0, duvar);
            }
            K(ad + "_Led", x0 + 0.5f, tavanY - 0.04f, (z0 + z1) / 2 - 0.05f, x1 - 0.5f, tavanY, (z0 + z1) / 2 + 0.05f, led);
            for (float x = x0 + 2; x < x1; x += 4) Isik(e, $"{ad}_Isik{x}", LightType.Point, new Vector3(x, tavanY - 0.3f, (z0 + z1) / 2), 1400, 4200, 7);
        }
        Koridor("ZeminKoridor", 24.3f, 39.2f, 8.2f, 14.0f, 0f, 3.6f, true, 25.5f, 26.9f);                  // garaj kapısı
        Koridor("Kat1Koridor", 24.3f, 39.2f, 8.2f, 13.8f, KH, KH + 3.4f, true, 29.9f, 31.1f, 32.5f, 33.7f);  // dolap odası, dinlenme
        Koridor("Kat2Koridor", 20.0f, 39.2f, 8.2f, 15.8f, 2 * KH, 2 * KH + 3.4f, false);
        K("Kat2ArkaDuvar", 36.4f, 2 * KH, 8.0f, 39.2f, 2 * KH + 3.4f, 8.2f, duvar);   // sunucu odasının doğusu
        // merdiven kulesi
        float x0 = 39.2f, xm = 41.9f, x1 = 44.6f, zA = 9.8f, zB = 13.4f, run = (zB - zA) / 12f, rise = KH / 2f / 12f;
        for (int kat = 0; kat < 3; kat++)   // 3. kol çatıya çıkar
        {
            float y0 = kat * KH;
            K($"Sahanlik{kat}", x0, y0 - 0.1f, 8.2f, x1, y0, zA, zemin);                       // kat sahanlığı (koridora açılır)
            K($"AraSahanlik{kat}", x0, y0 + KH / 2 - 0.1f, zB, x1, y0 + KH / 2, 15.4f, zemin);  // ara sahanlık
            for (int i = 0; i < 12; i++)
            {
                float za = zA + i * run, ya = y0 + (i + 1) * rise;       // kol A: z artar, yükselir
                K($"BasamakA{kat}_{i}", x0, y0, za, xm - 0.05f, ya, za + run, basamak);
                float zb = zB - (i + 1) * run, yb = y0 + KH / 2 + (i + 1) * rise;   // kol B: z azalır, yükselir
                K($"BasamakB{kat}_{i}", xm + 0.05f, y0 + KH / 2, zb, x1, yb, zb + run, basamak);
            }
            K($"Ayirici{kat}", xm - 0.05f, y0, zA, xm + 0.05f, y0 + KH, zB, kupeste);
            Isik(e, $"MerdivenIsik{kat}", LightType.Point, new Vector3((x0 + x1) / 2, y0 + 3.2f, 12f), 2200, 4000, 9);
        }
        K("Sahanlik3", x0, 3 * KH - 0.1f, 8.2f, x1, 3 * KH, zA, zemin);   // çatı çıkışı (batıya, terasa açılır)
        float tepe = 3 * KH + 3.2f;
        K("KuleDoguDuvar", x1, 0, 8.0f, x1 + 0.2f, tepe, 15.6f, duvar); K("KuleKuzeyDuvar", x0, 0, 15.4f, x1, tepe, 15.6f, duvar); K("KuleGuneyDuvar", x0, 0, 8.0f, x1, tepe, 8.2f, duvar);
        K("KuleCati", x0, tepe, 8.0f, x1 + 0.2f, tepe + 0.2f, 15.6f, tavan);
        K("CatiKapiLento", x0 - 0.2f, 3 * KH + 2.3f, 8.2f, x0, tepe, 15.4f, duvar);   // çatı kapısının üstü
        Isik(e, "CatiCikisIsik", LightType.Point, new Vector3(41.9f, 3 * KH + 2.8f, 9f), 1500, 3800, 8);
    }

    [System.Serializable] class NpcKayit { public string tur, ad, kip; public float[] konum; public float rotz; }
    [System.Serializable] class NpcDosya { public NpcKayit[] kisiler; }
    const string NPC_VERI = "Assets/Vanta/Veri/pier9_npc/";

    static AnimationClip[] Klipler(bool kadin, params string[] adlar) =>
        adlar.Select(a => NpcKurucu.Klip((kadin ? "f_" : "m_") + a) ?? NpcKurucu.Klip((kadin ? "m_" : "f_") + a)).Where(c => c).ToArray();

    /// <summary>Yaşayan merkez: Blender sahnelerinin kaydettiği kişiler (Assets/Vanta/Veri/pier9_npc/*.json) animasyonlu NPC olur
    /// (Rocketbox personel / VANTA desenli SWAT Operator), artı koridorlarda volta atanlar. Blender → Unity: (x, y, z) → ofset + (x, z, y);
    /// Blender'da −Y'ye bakan karakter rotz kadar dönmüş → Unity yönü (sin r, 0, −cos r).</summary>
    static void Personel(Transform e)
    {
        var kok = new GameObject("Personel").transform; kok.SetParent(e, false);
        var swatSablon = new Dictionary<string, GameObject>();
        int n = 0, tohum = 9;
        GameObject Kur(string tur, string ad, Vector3 p, Vector3 yon, string kip, Vector3[] yol = null)
        {
            GameObject g; bool kadin = false;
            if (tur == "swat")
            {
                if (!swatSablon.TryGetValue(ad, out var s)) { s = BaskinKurucu.SwatOperator(ad, kok); swatSablon[ad] = s; }
                if (!s) return null;
                g = Object.Instantiate(s, kok); g.name = "VANTA_Operator_" + n;
            }
            else
            {
                g = NpcKurucu.Govde(ad, $"Personel_{ad}_{n}"); if (!g) return null; g.transform.SetParent(kok, true);
                var ag = g.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ag) Object.DestroyImmediate(ag);
                kadin = NpcKurucu.Kadin(ad);
            }
            g.transform.SetPositionAndRotation(p, Quaternion.LookRotation(yon.sqrMagnitude > 0 ? yon.normalized : Vector3.forward));
            var npc = g.AddComponent<MerkezNpc>(); npc.tohum = ++tohum * 7919;
            npc.klipler = kip switch
            {
                "otur" => Klipler(kadin, "sit_chair_idle_neutral_01", "sit_chair_idle_look_around", "sit_chair_idle_waiting_01"),
                "konus" => Klipler(kadin, "gestic_talk_neutral_01", "gestic_talk_excited_01", "gestic_talk_neutral_01", "idle_neutral_01"),
                _ when tur == "swat" => Klipler(false, "idle_look_around_01", "idle_look_around_02", "idle_breathe_01", "idle_neutral_01"),
                _ => Klipler(kadin, "idle_neutral_01", "idle_look_around_01", "idle_breathe_01", "idle_waiting_01", "gestic_talk_neutral_01"),
            };
            npc.yuruKlip = Klipler(kadin, "walk_neutral").FirstOrDefault();
            if (yol != null) { npc.yol = yol; npc.hiz = 1.3f; }
            // editörde (önizleme / sahne açılışı) poz: ilk klibin rastgele bir anı
            var ilk = yol != null ? npc.yuruKlip : npc.klipler.FirstOrDefault();
            if (ilk) ilk.SampleAnimation(g, (n * 1.37f) % ilk.length);
            g.transform.SetPositionAndRotation(p, Quaternion.LookRotation(yon.sqrMagnitude > 0 ? yon.normalized : Vector3.forward));
            n++; return g;
        }
        foreach (var (dosya, ofset) in IC)
        {
            var yolJ = NPC_VERI + Path.GetFileNameWithoutExtension(dosya) + ".json";
            if (!File.Exists(yolJ)) { Debug.LogWarning("PIER9B NPC verisi yok " + yolJ); continue; }
            var d = JsonUtility.FromJson<NpcDosya>(File.ReadAllText(yolJ));
            foreach (var k in d.kisiler)
            {
                var p = ofset + new Vector3(k.konum[0], k.konum[2], k.konum[1]);
                float r = k.rotz * Mathf.Deg2Rad; var yon = new Vector3(Mathf.Sin(r), 0, -Mathf.Cos(r));
                if (k.kip == "yuru") Kur(k.tur, k.ad, p, yon, "dur", new[] { p, new Vector3(4, p.y, 7), new Vector3(19, p.y, 7) });
                else Kur(k.tur, k.ad, p, yon, k.kip);
            }
        }
        // koridorlarda volta atanlar (yaşayan merkez): devriye, evrak taşıyan personel
        Kur("swat", "VANTA_gece", new Vector3(25, 0, 11), Vector3.right, "dur", new[] { new Vector3(25, 0, 11), new Vector3(38.5f, 0, 11) });
        Kur("rb", "Male_Adult_06", new Vector3(38, KH, 10.5f), Vector3.left, "dur", new[] { new Vector3(38, KH, 10.5f), new Vector3(25.5f, KH, 10.5f) });
        Kur("rb", "Female_Adult_04", new Vector3(21, 2 * KH, 12.5f), Vector3.right, "dur", new[] { new Vector3(21, 2 * KH, 12.5f), new Vector3(38, 2 * KH, 12.5f), new Vector3(28.7f, 2 * KH, 9.2f) });
        foreach (var s in swatSablon.Values) if (s) Object.DestroyImmediate(s);
        Debug.Log($"PIER9B personel {n} kişi");
    }

    /// <summary>Canlı ekranlar: CCTV ve dron malzemeli ekranlar (Blender'daki Ekran_cctv*/Ekran_iha*) gerçek oyun kameralarının RenderTexture'ını gösterir.</summary>
    static void CanliEkranlar(Transform e)
    {
        const string D = "Assets/Vanta/Veri/ekran/"; Directory.CreateDirectory(D);
        var kok = new GameObject("CanliKameralar").transform; kok.SetParent(e, false);
        var tanim = new (string ad, Vector3 p, Vector3 h)[] {
            ("CCTV_Lobi", new Vector3(1.0f, 6.4f, 0.8f), new Vector3(12, 0, 11)),
            ("CCTV_ZeminKoridor", new Vector3(24.6f, 3.3f, 8.6f), new Vector3(38, 0.5f, 12)),
            ("CCTV_Cephanelik", new Vector3(37.4f, 3.1f, 15.0f), new Vector3(29, 0.6f, 22)),
            ("CCTV_Kat2", new Vector3(38.9f, 2 * KH + 3.1f, 15.4f), new Vector3(22, 2 * KH, 10.5f)),
            ("IHA", new Vector3(16, 7.6f, 8), new Vector3(12, 0, 8)),
        };
        var kams = new List<Camera>(); var rts = new List<RenderTexture>();
        foreach (var (ad, p, h) in tanim)
        {
            var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(D + ad + ".renderTexture");
            if (!rt) { rt = new RenderTexture(640, 360, 24, RenderTextureFormat.ARGB32) { name = ad }; AssetDatabase.CreateAsset(rt, D + ad + ".renderTexture"); }
            var g = new GameObject(ad); g.transform.SetParent(kok, false); g.transform.position = p; g.transform.LookAt(h);
            var k = g.AddComponent<Camera>(); k.fieldOfView = ad == "IHA" ? 50 : 78; k.nearClipPlane = 0.1f; k.farClipPlane = 80; k.targetTexture = rt; k.enabled = false;
            var hd = g.AddComponent<HDAdditionalCameraData>(); hd.stopNaNs = true; hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.None;
            // güvenlik kamerası görüntüsü: ağır ekran-uzayı efektleri kapalı (bellek + performans; CCTV zaten düz görüntü)
            hd.customRenderingSettings = true; var fs = hd.renderingPathCustomFrameSettings; var mk = hd.renderingPathCustomFrameSettingsOverrideMask;
            foreach (var f in new[] { FrameSettingsField.SSGI, FrameSettingsField.SSR, FrameSettingsField.Volumetrics, FrameSettingsField.VolumetricClouds, FrameSettingsField.ContactShadows, FrameSettingsField.MotionVectors, FrameSettingsField.TransparentSSR })
            { mk.mask[(uint)f] = true; fs.SetEnabled(f, false); }
            hd.renderingPathCustomFrameSettings = fs; hd.renderingPathCustomFrameSettingsOverrideMask = mk;
            kams.Add(k); rts.Add(rt);
        }
        var ce = kok.gameObject.AddComponent<CanliEkran>(); ce.kameralar = kams.ToArray(); ce.dron = kams[4].transform; ce.dronMerkez = new Vector3(12, 7.6f, 8); ce.dronYaricap = 4f;
        // ekran malzemelerini değiştir: aynı parlaklık, ışıyan doku = kamera görüntüsü
        var kopya = new Dictionary<(Material, int), Material>(); int sayi = 0, cctvSira = 0;
        foreach (var r in e.GetComponentsInChildren<Renderer>(true))
        {
            var ms = r.sharedMaterials; bool d = false;
            for (int i = 0; i < ms.Length; i++)
            {
                if (!ms[i]) continue; string n = ms[i].name.ToLowerInvariant();
                int idx = n.Contains("cctv") ? (cctvSira++ % 4) : n.Contains("iha") ? 4 : -1; if (idx < 0) continue;
                if (!kopya.TryGetValue((ms[i], idx), out var m))
                {
                    m = new Material(ms[i]) { name = $"Vanta_P9B_Canli_{tanim[idx].ad}" };
                    foreach (var tp in m.GetTexturePropertyNames()) if (tp.ToLowerInvariant().Contains("emissi") || tp.ToLowerInvariant().Contains("basecolor") || tp == "baseColorTexture") if (m.GetTexture(tp)) m.SetTexture(tp, rts[idx]);
                    string yol = $"Assets/Bodycam/Malzemeler/{m.name}_{kopya.Count}.mat"; AssetDatabase.DeleteAsset(yol); AssetDatabase.CreateAsset(m, yol);
                    kopya[(ms[i], idx)] = m;
                }
                ms[i] = m; d = true; sayi++;
            }
            if (d) r.sharedMaterials = ms;
        }
        // geri kalan ekranlar: harita kayar, veri akar, pano titreşir
        var akis = kok.gameObject.AddComponent<EkranAkis>();
        foreach (var r in e.GetComponentsInChildren<Renderer>(true))
        {
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                if (!ms[i]) continue; string n = ms[i].name.ToLowerInvariant(); if (!n.Contains("ekran")) continue;
                EkranAkis.Tur? tur = n.Contains("harita") ? EkranAkis.Tur.Harita : n.Contains("veri") ? EkranAkis.Tur.Veri : (n.Contains("pano") || n.Contains("grafik") || n.Contains("yuz") || n.Contains("bekleme")) ? EkranAkis.Tur.Pano : (EkranAkis.Tur?)null;
                if (tur.HasValue) akis.ekranlar.Add(new EkranAkis.Ekran { r = r, malzeme = i, tur = tur.Value });
            }
        }
        Debug.Log($"PIER9B canlı ekran {sayi} yüzey, {kams.Count} kamera, akan ekran {akis.ekranlar.Count}");
    }

    /// <summary>Kapı kanatları (oyunun Kapi sistemi: F aç/kapat, basılı tut aralık bırak, V tekme). Açıklıklar Blender sahnelerindeki kapı boşlukları.
    /// mentese: menteşe köşesi (dünya), yon: kanadın uzandığı yön için Y dönüşü (0 → +X, −90 → +Z).</summary>
    static void Kapilar(Transform e)
    {
        var kok = new GameObject("Kapilar").transform; kok.SetParent(e, false);
        var ahsap = Malzemeler.Al("dark_wooden_planks", 1f, false, new Color(0.55f, 0.5f, 0.46f));
        var celik = Mt("KapiCelik", new Color(0.07f, 0.075f, 0.08f), 0.45f, 0.85f);
        var kasaM = Mt("KapiKasa", new Color(0.04f, 0.04f, 0.045f), 0.5f, 0.9f);
        var kolM = Mt("KapiKolu", new Color(0.6f, 0.6f, 0.58f), 0.75f, 1f);
        void LK(Transform eb, string ad, Vector3 merkez, Vector3 boyut, Material m, bool carp = true)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = ad; g.transform.SetParent(eb, false); g.transform.localPosition = merkez; g.transform.localScale = boyut;
            g.GetComponent<Renderer>().sharedMaterial = m; if (!carp) Object.DestroyImmediate(g.GetComponent<Collider>());
        }
        var liste = new (string ad, Vector3 mentese, float yon, float gen, bool metal)[] {
            ("Lobi_Koridor_A", new Vector3(24.15f, 0, 11.5f), -90, 1.0f, false), ("Lobi_Koridor_B", new Vector3(24.15f, 0, 12.5f), -90, 1.0f, false),
            ("Ops", new Vector3(20.0f, 2 * KH, 10.0f), -90, 1.4f, false),
            ("Brifing", new Vector3(25.0f, KH, 14.0f), 0, 1.2f, false),
            ("Cephanelik", new Vector3(30.0f, 0, 14.5f), 0, 1.4f, true),
            ("Kenan", new Vector3(25.0f, 2 * KH, 16.0f), 0, 1.2f, false),
            ("Sunucu", new Vector3(28.0f, 2 * KH, 8.0f), 0, 1.4f, true),
            ("Garaj", new Vector3(25.5f, 0, 8.0f), 0, 1.4f, true),
            ("Dolap", new Vector3(29.9f, KH, 8.0f), 0, 1.2f, false),
            ("Dinlenme", new Vector3(32.5f, KH, 8.0f), 0, 1.2f, false),
        };
        foreach (var (ad, p, yon, gen, metal) in liste)
        {
            var m = new GameObject("Kapi_" + ad).transform; m.SetParent(kok, false); m.position = p; m.rotation = Quaternion.Euler(0, yon, 0);
            var kanat = new GameObject("Kanat").transform; kanat.SetParent(m, false);
            float h = 2.24f, w = gen - 0.03f;
            LK(kanat, "Panel", new Vector3(w / 2 + 0.015f, h / 2 + 0.01f, 0), new Vector3(w, h, 0.05f), metal ? celik : ahsap);
            if (metal) LK(kanat, "Pencere", new Vector3(w / 2, 1.55f, 0), new Vector3(0.18f, 0.5f, 0.055f), kasaM, false);   // dar tel camlı göz
            foreach (float z in new[] { -0.05f, 0.05f }) LK(kanat, "Kol", new Vector3(w - 0.1f, 1.02f, z), new Vector3(0.13f, 0.025f, 0.03f), kolM, false);
            LK(m, "Kasa_Sol", new Vector3(-0.03f, h / 2 + 0.03f, 0), new Vector3(0.06f, h + 0.06f, 0.14f), kasaM);
            LK(m, "Kasa_Sag", new Vector3(gen + 0.03f, h / 2 + 0.03f, 0), new Vector3(0.06f, h + 0.06f, 0.14f), kasaM);
            var k = m.gameObject.AddComponent<Kapi>(); k.kanat = kanat; k.genislik = gen; k.kirilabilir = !metal;
        }
        Debug.Log($"PIER9B kapı {liste.Length}");
    }

    // ======================= sinematikler =======================
    static VantaSinematik.Cekim Cek(string ad, Vector3 p, Vector3 h, float sure, float ilerle, float yana, float fov, string baslik = null, string alt = null, bool siyah = false)
    {
        var ileri = (h - p).normalized; var sag = Vector3.Cross(Vector3.up, ileri).normalized;
        var son = p + (h - p) * ilerle + sag * yana;
        return new VantaSinematik.Cekim { ad = ad, sure = sure, bas = p, basBakis = h, son = son, sonBakis = h + sag * yana * 0.4f, fov = fov, baslik = baslik, alt = alt, siyahGecis = siyah };
    }
    /// <summary>Dış giriş sinematiği (~30 sn): liman arkasından gün batımı → kuşbakışı kampüs → rıhtım vinçleri → sokak → çakarlı araçlar → giriş. Sonra iç sahne.</summary>
    static void DisSinematik()
    {
        var d = JsonUtility.FromJson<KameraDosya>(File.ReadAllText("Assets/Vanta/Veri/pier9_isik/dis_kamera.json"));
        VantaSinematik.Cekim K(string ad, float sure, float ilerle, float yana, string b = null, string a = null, bool siyah = false)
        {
            var k = d.kameralar.First(x => x.ad == ad); var p = new Vector3(k.konum[0], k.konum[2], k.konum[1]); var yon = new Vector3(k.ileri[0], k.ileri[2], k.ileri[1]);
            return Cek(ad, p, p + yon * 40f, sure, ilerle * 0.025f, yana, k.fov, b, a, siyah);
        }
        var g = new GameObject("Sinematik_Giris"); var s = g.AddComponent<VantaSinematik>();
        s.cekimler = new[] {
            K("arka", 6.5f, 1.2f, 3f, "PIER 9", "VANTA OPERASYON MERKEZİ  ·  LİMAN BÖLGESİ  ·  19:42"),
            K("uzak", 5f, 0.8f, -6f, null, null, true),
            K("rihtim", 4.5f, 0.6f, 4f, null, null, true),
            K("sokak", 5f, 1.4f, 0f, null, null, true),
            K("araclar", 4f, 0.5f, -1.2f, null, null, true),
            K("giris", 5.5f, 2.2f, 0f, "VANTA", "İstihbarat · Müdahale · Gözetim", true),
        };
        s.sonrakiSahne = Path.GetFileNameWithoutExtension(SAHNE_IC);
        // en başta: açılış sinematiği "SORGU" (Blender CGI + jenerik + tema müziği, StreamingAssets/Sinematik/acilis_sorgu.mp4; yoksa atlanır)
        var ag = new GameObject("Sinematik_Acilis_Sorgu"); var av = ag.AddComponent<VantaVideoSinematik>(); av.dosya = "Sinematik/acilis_sorgu.mp4"; s.oncekiVideo = av;
    }
    /// <summary>İç varış sinematiği (~40 sn, motor içi): gece, iki zırhlı araç rıhtım yolundan gelir, garaj kepengi açılır, araçlar girer;
    /// ekip iner, koridordan lobiye yürür → operasyon merkezi çekimleri → 1-1 brifing videosu → kontrol oyuncuda.</summary>
    static void IcSinematik(GameObject oyuncu)
    {
        var g = new GameObject("Sinematik_Varis"); var s = g.AddComponent<VantaSinematik>(); s.oyuncu = oyuncu;
        var vg = new GameObject("Sinematik_Brifing_1_1"); var v = vg.AddComponent<VantaVideoSinematik>(); v.dosya = "Sinematik/brifing_1_1.mp4"; s.sonrakiVideo = v;
        float y2 = 2 * KH;
        Transform Bul(Transform kok, string ad) { foreach (var x in kok.GetComponentsInChildren<Transform>(true)) if (x.name == ad) return x; return null; }
        var garaj = A.kok.Find("oda_garaj");
        // ---- araçlar: 34 m geriden (rıhtım yolu) gelir, kepenk önünde yavaşlar, garaja girip park eder
        for (int i = 0; i < 2; i++)
        {
            var arac = garaj ? Bul(garaj, "ZirhliArac" + i) : null; if (!arac) { Debug.LogWarning("PIER9B sinematik: araç yok ZirhliArac" + i); continue; }
            foreach (var x in arac.GetComponentsInChildren<Transform>(true)) x.gameObject.isStatic = false;
            var rs = arac.GetComponentsInChildren<Renderer>(); var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
            var p0 = arac.position; float gec = i * 1.2f;
            var h = arac.gameObject.AddComponent<SinematikHareket>();
            h.zaman = new[] { 0f + gec, 6.5f + gec, 8.0f + gec, 12.0f + gec }; h.nokta = new[] { p0 + new Vector3(0, 0, -36), p0 + new Vector3(0, 0, -10), p0 + new Vector3(0, 0, -7.5f), p0 };
            foreach (var dx in new[] { -0.75f, 0.75f })   // farlar (araçla gelir)
            {
                var fg = new GameObject("Far"); fg.transform.SetParent(arac, false); fg.transform.position = new Vector3(bb.center.x + dx, 1.15f, bb.max.z - 0.1f); fg.transform.rotation = Quaternion.LookRotation(new Vector3(0, -0.08f, 1));
                var l = fg.AddComponent<Light>(); fg.AddComponent<HDAdditionalLightData>(); l.type = LightType.Spot; l.spotAngle = 55; l.innerSpotAngle = 25; l.range = 35;
                l.lightUnit = LightUnit.Lumen; l.intensity = 9000; l.useColorTemperature = true; l.colorTemperature = 5600; l.shadows = LightShadows.Soft;
            }
        }
        // ---- kepenk: araçlar gelirken açılır
        var kep = garaj ? Bul(garaj, "Kepenk") : null;
        if (kep)
        {
            foreach (var x in kep.GetComponentsInChildren<Transform>(true)) x.gameObject.isStatic = false;
            var h = kep.gameObject.AddComponent<SinematikHareket>(); var p0 = kep.position;
            h.zaman = new[] { 2.0f, 6.0f }; h.nokta = new[] { p0, p0 + new Vector3(0, 3.45f, 0) };
        }
        else Debug.LogWarning("PIER9B sinematik: kepenk yok");
        // ---- dışarısı: rıhtım yolu (asfalt), sodyum sokak lambaları
        var asfalt = Malzemeler.Al("asphalt_02", 0.25f, true, new Color(0.35f, 0.35f, 0.36f), 1f);
        A.Kutu("DisYol", new Vector3(18, -0.1f, -48), new Vector3(46, 0, 0.3f), asfalt, A.kok);
        foreach (var (x, z) in new[] { (22f, -8f), (41f, -18f), (22f, -30f) })
            Isik(A.isiklar, $"SokakLamba{x}{z}", LightType.Spot, new Vector3(x, 7, z), 12000, 2200, 22, Vector3.down, 100, true);
        // ---- ekip: araçların yanından iner → kuzeye → garaj kapısı → koridor → lobi
        var walk = NpcKurucu.Klip("m_walk_neutral"); var idle = NpcKurucu.Klip("m_idle_neutral_01");
        Vector3 Y(float x, float z) => new Vector3(x, 0, z);
        var ortak = new[] { Y(26.2f, 7.6f), Y(26.2f, 9.2f), Y(26.2f, 11.0f), Y(24.6f, 12.4f), Y(20f, 12.4f), Y(14f, 10.6f), Y(9f, 8.6f) };
        var ekip = new (Vector3 bas, Vector3[] ara, float t0)[] {
            (Y(29.8f, 4.6f), new[] { Y(29.9f, 7.4f) }, 12.6f), (Y(29.8f, 3.0f), new[] { Y(30.1f, 7.6f) }, 13.3f),
            (Y(33.8f, 5.0f), new[] { Y(33.8f, 7.5f), Y(30.4f, 7.4f) }, 13.6f), (Y(33.8f, 3.4f), new[] { Y(33.6f, 7.6f), Y(30.6f, 7.6f) }, 14.3f),
            (Y(33.9f, 2.0f), new[] { Y(33.9f, 7.4f), Y(30.8f, 7.5f) }, 15.0f) };
        Transform onde = null; int n = 0;
        var sablon = BaskinKurucu.SwatOperator("VANTA_gece", A.kok);
        foreach (var (bas, ara, t0) in ekip)
        {
            if (!sablon) break;
            var op = Object.Instantiate(sablon, A.kok); op.name = "Ekip_" + n;
            var yol = new List<Vector3> { bas }; yol.AddRange(ara); yol.AddRange(ortak.Select((q, j) => q + new Vector3(0, 0, (n % 2 == 0 ? 0.35f : -0.35f) * (j > 2 ? 1 : 0))));
            var zs = new List<float> { t0 }; float tt = t0 + 0.6f;   // inip bir an durur
            zs[0] = t0; var yol2 = new List<Vector3> { yol[0], yol[0] }; zs.Add(tt);
            for (int j = 1; j < yol.Count; j++) { tt += Vector3.Distance(yol[j - 1], yol[j]) / 1.45f; zs.Add(tt); yol2.Add(yol[j]); }
            var h = op.AddComponent<SinematikHareket>(); h.zaman = zs.ToArray(); h.nokta = yol2.ToArray(); h.yumusak = false; h.yoneBak = true;
            h.oncesiGizli = true; h.bitinceGizle = true; h.yuruKlip = walk; h.durKlip = idle; h.adimHizi = 1.05f;
            op.transform.position = bas; if (n == 0) onde = op.transform; n++;
        }
        if (sablon) Object.DestroyImmediate(sablon);
        Debug.Log($"PIER9B sinematik ekip {n} kişi");
        // ekip geçerken kapılar açılır (garaj → koridor, koridor → lobi), sinematik bitince kapanır
        foreach (var (kad, acT, yon) in new[] { ("Kapi_Garaj", 15.6f, Vector3.forward), ("Kapi_Lobi_Koridor_A", 19.2f, Vector3.left), ("Kapi_Lobi_Koridor_B", 19.4f, Vector3.left) })
        {
            var kt = Bul(A.kok, kad); var kp = kt ? kt.GetComponent<Kapi>() : null; if (!kp) { Debug.LogWarning("PIER9B sinematik: kapı yok " + kad); continue; }
            var sk = kt.gameObject.AddComponent<SinematikKapi>(); sk.kapi = kp; sk.acT = acT; sk.acanYonu = yon;
        }
        var gu = new Vector3(0, 1.3f, 0);
        var ekipCek = new VantaSinematik.Cekim { ad = "ekip", sure = 6f, bas = new Vector3(37.6f, 1.75f, 7.2f), son = new Vector3(36.4f, 1.7f, 7.3f), basBakis = gu, sonBakis = gu, fov = 42, takip = onde, siyahGecis = true };
        var koridorCek = new VantaSinematik.Cekim { ad = "koridor", sure = 6f, bas = new Vector3(21.0f, 1.65f, 12.6f), son = new Vector3(20.2f, 1.65f, 12.4f), basBakis = gu, sonBakis = gu, fov = 46, takip = onde, siyahGecis = true };
        s.cekimler = new[] {
            Cek("yol", new Vector3(20.5f, 1.4f, -13f), new Vector3(31.5f, 1.6f, -2f), 7f, 0.12f, 0.8f, 50, "PIER 9", "VANTA karargâhı  ·  Araç girişi  ·  19:44"),
            Cek("garaj", new Vector3(38.2f, 1.55f, 7.4f), new Vector3(30.5f, 1.3f, 0.8f), 5.5f, 0.08f, -0.4f, 48, null, null, true),
            ekipCek, koridorCek,
            Cek("lobi", new Vector3(12, 1.7f, 0.8f), new Vector3(12, 3f, 16), 5.5f, 0.18f, 0f, 55, null, "Kat 0  ·  Lobi", true),
            Cek("ops", new Vector3(19.4f, y2 + 2.35f, 22.6f), new Vector3(0, y2 + 2f, 15.8f), 5.5f, 0.15f, -1.5f, 55, "OPERASYON MERKEZİ", "Kat 2  ·  7/24 gözetim", true),
            Cek("duvar", new Vector3(9f, y2 + 1.8f, 16.5f), new Vector3(0.5f, y2 + 2.2f, 16.5f), 4f, 0.35f, 0f, 50, null, null, true),
        };
        // ekip çekimi araç parkından sonra (≈ 12.5 sn) başlasın: yol 7 + garaj 5.5 = 12.5 ✓
    }
    /// <summary>Editörde sinematiği kare kare çizer (Logs/sinematik_&lt;ad&gt;/k#####.jpg + kareler.json: siyah örtü, başlık) → ffmpeg ile videoya.</summary>
    public static void SinematikKaydet(string sahne, string ad, float fps, int w, int h)
    {
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single); ShaderUtil.allowAsyncCompilation = false;
        var s = Object.FindFirstObjectByType<VantaSinematik>(); string kl = "Logs/sinematik_" + ad; Directory.CreateDirectory(kl);
        foreach (var f in Directory.GetFiles(kl)) File.Delete(f);
        bool lava = SystemInfo.graphicsDeviceName.ToLowerInvariant().Contains("llvmpipe") || SystemInfo.graphicsDeviceName.ToLowerInvariant().Contains("lavapipe");
        if (lava)
        {
            foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)) if (v.sharedProfile && v.sharedProfile.TryGet<VolumetricClouds>(out var vc)) vc.active = false;
            var opak = new Material(Shader.Find("HDRP/Lit")); opak.SetColor("_BaseColor", new Color(0.04f, 0.05f, 0.06f)); opak.SetFloat("_Smoothness", 0.95f);
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            { var ms = r.sharedMaterials; bool deg = false; for (int i = 0; i < ms.Length; i++) if (ms[i] && (ms[i].name.StartsWith("Cam") || ms[i].name.StartsWith("Buzlu") || ms[i].name.ToLowerInvariant().Contains("glass"))) { ms[i] = opak; deg = true; } if (deg) r.sharedMaterials = ms; }
        }
        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
        var go = new GameObject("KayitKamera"); var kam = go.AddComponent<Camera>(); kam.nearClipPlane = 0.1f; kam.farClipPlane = 3000f; var hd = go.AddComponent<HDAdditionalCameraData>(); hd.stopNaNs = true;
        var rt = new RenderTexture(w, h, 24); kam.targetTexture = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        int n = Mathf.CeilToInt(s.Toplam * fps); var sb = new System.Text.StringBuilder("[");
        var anlar = System.Environment.GetEnvironmentVariable("SIN_ANLAR");   // "3,9.5,14" → yalnız bu saniyeler (hızlı kontrol)
        var secili = string.IsNullOrEmpty(anlar) ? null : anlar.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        if (secili != null) n = secili.Length;
        for (int i = 0; i < n; i++)
        {
            float tz = secili != null ? secili[i] : i / fps;
            s.Hareketler(tz); var (p, r, fov, siyah, b, a) = s.Poz(tz);
            kam.transform.SetPositionAndRotation(p, r); kam.fieldOfView = fov;
            for (int j = 0; j < (i == 0 ? 12 : 2); j++) kam.Render();
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = null;
            File.WriteAllBytes($"{kl}/k{i:D5}.jpg", tex.EncodeToJPG(92));
            sb.Append($"{(i > 0 ? "," : "")}{{\"siyah\":{siyah.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)},\"baslik\":\"{b ?? ""}\",\"alt\":\"{a ?? ""}\"}}");
            if (i % 24 == 0) Debug.Log($"SINEMATIK {ad} {i}/{n}");
        }
        File.WriteAllText($"{kl}/kareler.json", sb.Append("]").ToString());
        Debug.Log($"TAMAM sinematik {ad} {n} kare");
    }
    public static void DisSinematikKaydet() { SinematikKaydet(SAHNE_DIS, "dis", float.Parse(System.Environment.GetEnvironmentVariable("SIN_FPS") ?? "8"), 960, 540); if (Application.isBatchMode) EditorApplication.Exit(0); }
    public static void IcSinematikKaydet() { int gw = int.Parse(System.Environment.GetEnvironmentVariable("SIN_GEN") ?? "960"); SinematikKaydet(SAHNE_IC, "ic", float.Parse(System.Environment.GetEnvironmentVariable("SIN_FPS") ?? "8"), gw, gw * 9 / 16); if (Application.isBatchMode) EditorApplication.Exit(0); }

    /// <summary>İki sahne derleme listesinde: dış sinematik → iç sahne geçişi çalışsın.</summary>
    static void DerlemeListesi()
    {
        var l = EditorBuildSettings.scenes.ToList();
        foreach (var y in new[] { SAHNE_DIS, SAHNE_IC }) if (!l.Any(x => x.path == y)) l.Add(new EditorBuildSettingsScene(y, true));
        EditorBuildSettings.scenes = l.ToArray();
    }

    [MenuItem("VANTA/Pier 9 (Blender) İç Kur")]
    public static void KurIc()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        A.kok = new GameObject("Mekan").transform; A.isiklar = new GameObject("Isiklar").transform; A.esyalar = new GameObject("Esyalar").transform;
        foreach (var (d, o) in IC) Yerlestir(d, o, A.kok);
        Baglantilar(A.kok);
        Personel(A.kok);
        CanliEkranlar(A.kok);
        Kapilar(A.kok);
        var I = A.isiklar;
        // lobi: atriyum + logo duvarı + anma duvarı
        for (int i = 0; i < 3; i++) Isik(I, $"LobiAsili{i}", LightType.Point, new Vector3(12, 6.6f, 3 + i * 4), 6000, 4200, 16);
        Isik(I, "LogoYikama", LightType.Spot, new Vector3(12, 8.2f, 13), 9000, 3500, 14, new Vector3(0, -1, 0.45f), 60, true);
        Isik(I, "AnmaSpot", LightType.Spot, new Vector3(2.5f, 8.2f, 5.9f), 4000, 3800, 12, new Vector3(-0.55f, -1, 0), 40, true);
        // operasyon merkezi: doğrusal LED sıraları + video duvarı yansıması
        for (float x = 3; x < 20; x += 4) Isik(I, $"OpsLed{x}", LightType.Point, new Vector3(x, 2 * KH + 3.7f, 16.5f), 3500, 4500, 10);
        Isik(I, "VideoDuvar", LightType.Spot, new Vector3(0.8f, 2 * KH + 2.3f, 16.5f), 5000, 8500, 14, Vector3.right, 120);
        // odalar
        Isik(I, "Brifing", LightType.Point, new Vector3(31, KH + 3.3f, 19), 6000, 4000, 12);
        Isik(I, "Cephanelik", LightType.Point, new Vector3(32, 3.1f, 19), 6000, 5500, 12, null, 0, true);
        Isik(I, "Kenan", LightType.Spot, new Vector3(26, 2 * KH + 3.2f, 20), 3000, 3200, 8, Vector3.down, 80, true);
        Isik(I, "Sunucu", LightType.Point, new Vector3(29, 2 * KH + 2.9f, 4.5f), 3000, 9000, 10);
        // Blender'daki gibi geniş yumuşak tavan ışıkları (HDRP dikdörtgen alan ışığı), aşağı bakar
        void Alan(string ad, Vector3 p, float en, float boy, float lumen, float kelvin, bool golge = true)
        {
            var g = new GameObject(ad); g.transform.SetParent(I, false); g.transform.position = p; g.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            var l = g.AddComponent<Light>(); g.AddComponent<HDAdditionalLightData>(); l.type = LightType.Rectangle; l.areaSize = new Vector2(en, boy);
            l.lightUnit = LightUnit.Lumen; l.intensity = lumen * 0.35f; l.useColorTemperature = true; l.colorTemperature = kelvin; l.range = 18f;
            l.shadows = golge ? LightShadows.Soft : LightShadows.None;   // yumuşak alan gölgesi (masa altı, koltuk, insan)
        }
        for (int i = 0; i < 3; i++) Alan($"LobiTavan{i}", new Vector3(12, 6.7f, 3 + i * 4), 20, 1.2f, 30000, 4000, i == 1);
        Alan("LobiGaleri", new Vector3(20.5f, 8.2f, 9), 6, 12, 15000, 4000, false);
        for (float x = 3; x < 20; x += 4) Alan($"OpsTavan{x}", new Vector3(x, 2 * KH + 3.65f, 16.5f), 0.6f, 13, 9000, 4500, x == 11);
        {   // video duvarının ekran ışığı odaya vurur (HDRP'de ışıyan yüzey kendiliğinden aydınlatmaz): 12 × 3,2 m dikdörtgen, soğuk mavi
            var g = new GameObject("VideoDuvarIsigi"); g.transform.SetParent(I, false); g.transform.SetPositionAndRotation(new Vector3(0.7f, 2 * KH + 2.3f, 16.5f), Quaternion.LookRotation(Vector3.right));
            var l = g.AddComponent<Light>(); g.AddComponent<HDAdditionalLightData>(); l.type = LightType.Rectangle; l.areaSize = new Vector2(12f, 3.2f);
            l.lightUnit = LightUnit.Lumen; l.intensity = 7000f; l.useColorTemperature = true; l.colorTemperature = 9500; l.color = new Color(0.75f, 0.88f, 1f); l.range = 22f; l.shadows = LightShadows.None;
        }
        Alan("BrifingTavan", new Vector3(31, KH + 3.45f, 19), 12, 7, 26000, 4000);
        Alan("CephanelikTavan", new Vector3(32, 3.3f, 19), 10, 7, 11000, 5000);
        Alan("KenanTavan", new Vector3(26, 2 * KH + 3.3f, 19), 6, 4, 9000, 3300);
        Alan("SunucuTavan", new Vector3(29, 2 * KH + 3.1f, 4.5f), 12, 2, 10000, 8000);
        Alan("GarajTavan", new Vector3(31.75f, 3.9f, 4.2f), 12, 3, 12000, 2700);                 // sodyum sarısı
        Alan("DolapTavan", new Vector3(28.1f, KH + 3.1f, 4.2f), 4, 4, 5000, 5200);
        Isik(I, "MarcusDolabi", LightType.Point, new Vector3(27.05f, KH + 1.9f, 7.2f), 120, 3000, 1.5f);   // Marcus'un açık dolabının içi
        // çatı terası (gece): ay ışığı + projektörler + radom yıkama
        { var ay = A.Isik("CatiAy", LightType.Directional, new Vector3(20, 3 * KH + 30, 12), new Vector3(50, -30, 0), 1f, 9000, 0, true); ay.transform.SetParent(I, true); ay.lightUnit = LightUnit.Lux; ay.intensity = 6f; ay.color = new Color(0.75f, 0.85f, 1f); }
        Isik(I, "CatiProjektorDirek", LightType.Spot, new Vector3(30, 3 * KH + 7, 20), 30000, 6500, 40, new Vector3(-18, -7, -8), 55, true);
        Isik(I, "CatiProjektorKule", LightType.Spot, new Vector3(38.6f, 3 * KH + 3.2f, 8.4f), 20000, 6500, 35, new Vector3(-26, -3.2f, 3.6f), 55, true);
        Isik(I, "RadomYikama", LightType.Spot, new Vector3(38.6f, 3 * KH + 3f, 16), 1500, 3200, 12, new Vector3(-1, -0.3f, -1), 50);
        for (int i = 0; i < 4; i++) Isik(I, $"CatiAplik{i}", LightType.Spot, new Vector3(4 + i * 10, 3 * KH + 1.0f, 0.3f), 4000, 3000, 14, new Vector3(0, -0.6f, 1), 80);   // parapet aplikleri: zemini yalar
        Alan("DinlenmeTavan", new Vector3(35.4f, KH + 3.1f, 4.2f), 4, 4, 6000, 3000);          // sıcak
        Profil(false);
        YerelPozlama("CephanelikPozlama", new Vector3(26, 0, 14.5f), new Vector3(38, 3.5f, 23.5f), -1.4f);   // gri beton oda otomatik pozlamada beyaza kaçıyordu
        var oy = A.OyuncuKur(new Vector3(12, 0, 1.5f), 0, "Assets/Bodycam/Settings/VantaIcProfil.asset");
        foreach (var hd in oy.GetComponentsInChildren<HDAdditionalCameraData>(true)) hd.stopNaNs = true;
        IcSinematik(oy); DerlemeListesi();
        Directory.CreateDirectory(Path.GetDirectoryName(SAHNE_IC));
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), SAHNE_IC);
        Debug.Log("PIER9B iç sahne kuruldu");
    }

    [System.Serializable] class IsikKayit { public string ad, tur, sekil; public float[] konum, yon, renk, boy; public float guc, koni; }
    [System.Serializable] class IsikDosya { public IsikKayit[] isiklar; }
    /// <summary>Blender sahnesindeki ışıklar (disa_aktar.py → Assets/Vanta/Veri/pier9_isik/&lt;sahne&gt;.json) HDRP ışığı olarak.
    /// Blender (x,y,z) → Unity (x,z,y) + ofset; güç W → lümen (≈ ×40, Blender'ın sahne ölçeğine göre ayarlı); güneş atlanır (sahnenin kendi güneşi var).</summary>
    static int IsiklariKur(string sahne, Vector3 ofset, Transform eb, float carpan = 40f, int golgeli = 12)
    {
        var yol = "Assets/Vanta/Veri/pier9_isik/" + sahne + ".json"; if (!File.Exists(yol)) { Debug.LogWarning("PIER9B ışık verisi yok " + yol); return 0; }
        var d = JsonUtility.FromJson<IsikDosya>(File.ReadAllText(yol)); var kok = new GameObject("Isiklar_" + sahne).transform; kok.SetParent(eb, false);
        // en güçlü birkaç ışık gölge düşürür (bellek/performans)
        // bina İÇİ alan ışıkları atlanır: gölgesiz dikdörtgen ışık duvardan geçip dış zemini yakıyor; pencereleri zaten ışıyan cam aydınlatıyor
        bool Ic(string a) => a.Contains("_Ic") || a.StartsWith("IcAlan") || a.StartsWith("KutuIc");
        var sirali = d.isiklar.Where(k => k.tur != "SUN" && !(k.tur == "AREA" && Ic(k.ad))).OrderByDescending(k => k.guc).ToList(); int n = 0;
        // atlanan bina içi ışıklarının yerine: yan binaların (hangar, veri merkezi, lojistik, deniz birimi) dört cephesine yer projektörü
        foreach (var k in d.isiklar.Where(k => k.tur == "AREA" && k.ad.Contains("_Ic") && k.ad.EndsWith("0")))
        {
            var c = ofset + new Vector3(k.konum[0], 0, k.konum[1]); float hx = k.boy[0] / 2 + 5f, hz = k.boy[1] / 2 + 5f;
            foreach (var (dx, dz) in new[] { (1f, 0f), (-1f, 0f), (0f, 1f), (0f, -1f) })
            {
                var pp = c + new Vector3(dx * hx, 0.4f, dz * hz); var hedef = c + new Vector3(dx * (hx - 5f), 5f, dz * (hz - 5f));
                var gp = new GameObject($"YanCephe_{k.ad}_{dx}{dz}"); gp.transform.SetParent(kok, false); gp.transform.position = pp; gp.transform.rotation = Quaternion.LookRotation(hedef - pp);
                var lp = gp.AddComponent<Light>(); gp.AddComponent<HDAdditionalLightData>(); lp.type = LightType.Spot; lp.spotAngle = 95; lp.innerSpotAngle = 50;
                lp.lightUnit = LightUnit.Lumen; lp.intensity = 9000; lp.useColorTemperature = true; lp.colorTemperature = 4000; lp.range = 30; lp.shadows = LightShadows.None;
            }
        }
        foreach (var k in sirali)
        {
            var g = new GameObject(k.ad); g.transform.SetParent(kok, false);
            g.transform.position = ofset + new Vector3(k.konum[0], k.konum[2], k.konum[1]);
            var yon = new Vector3(k.yon[0], k.yon[2], k.yon[1]); if (yon.sqrMagnitude > 1e-4f) g.transform.rotation = Quaternion.LookRotation(yon);
            var l = g.AddComponent<Light>(); g.AddComponent<HDAdditionalLightData>();
            l.type = k.tur == "SPOT" ? LightType.Spot : k.tur == "AREA" ? LightType.Rectangle : LightType.Point;
            if (l.type == LightType.Spot) { l.spotAngle = Mathf.Clamp(k.koni, 1, 179); l.innerSpotAngle = l.spotAngle * 0.7f; }
            if (l.type == LightType.Rectangle) l.areaSize = new Vector2(Mathf.Max(0.05f, k.boy[0]), Mathf.Max(0.05f, k.boy[1]));
            l.lightUnit = LightUnit.Lumen; l.intensity = k.guc * carpan * (l.type == LightType.Rectangle ? 0.08f : 1f); l.color = new Color(k.renk[0], k.renk[1], k.renk[2]);
            l.range = Mathf.Clamp(Mathf.Sqrt(k.guc) * 3f, 6f, 60f);
            l.shadows = n < golgeli && l.type != LightType.Rectangle ? LightShadows.Soft : LightShadows.None; n++;
            if (k.ad.StartsWith("CepheYika")) l.intensity *= 4f;   // cephe yıkama: dar koni, bina yüzünü okutur
            if (k.ad.StartsWith("TepeLamba"))
            {   // çakar: kırmızı-mavi çift flaş (oyunda); editör/önizlemede yarım güç sabit
                var tl = g.AddComponent<TepeLamba>(); tl.mavi = k.renk[2] > k.renk[0]; tl.guc = k.guc * carpan * 1.2f; tl.faz = (n % 7) * 0.13f;
                l.intensity = tl.guc * 0.35f; l.range = 9f; l.shadows = LightShadows.None;
            }
        }
        Debug.Log($"PIER9B ışık {sahne}: {n}");
        return n;
    }

    [System.Serializable] class KameraKayit { public string ad; public float[] konum, ileri, yukari; public float fov; }
    [System.Serializable] class KameraDosya { public KameraKayit[] kameralar; }
    /// <summary>Dış sahne önizlemesi: Blender'daki sinematik kamera açılarından (pier9_isik/dis_kamera.json).</summary>
    public static void DisGoruntule()
    {
        EditorSceneManager.OpenScene(SAHNE_DIS, OpenSceneMode.Single); ShaderUtil.allowAsyncCompilation = false; Directory.CreateDirectory("Logs/pier9b_dis");
        var d = JsonUtility.FromJson<KameraDosya>(File.ReadAllText("Assets/Vanta/Veri/pier9_isik/dis_kamera.json"));
        bool lava = SystemInfo.graphicsDeviceName.ToLowerInvariant().Contains("llvmpipe") || SystemInfo.graphicsDeviceName.ToLowerInvariant().Contains("lavapipe");
        if (lava)
        {   // lavapipe: hacimsel bulut siyah kare, saydam cam bozuk piksel → yalnız önizlemede kapat (sahne kaydedilmez)
            foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)) if (v.sharedProfile && v.sharedProfile.TryGet<VolumetricClouds>(out var vc)) vc.active = false;
            var opak = new Material(Shader.Find("HDRP/Lit")); opak.SetColor("_BaseColor", new Color(0.04f, 0.05f, 0.06f)); opak.SetFloat("_Smoothness", 0.95f);
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            { var ms = r.sharedMaterials; bool deg = false; for (int i = 0; i < ms.Length; i++) if (ms[i] && (ms[i].name.StartsWith("Cam") || ms[i].name.ToLowerInvariant().Contains("glass"))) { ms[i] = opak; deg = true; } if (deg) r.sharedMaterials = ms; }
        }
        var g = new GameObject("K"); var kam = g.AddComponent<Camera>(); kam.nearClipPlane = 0.1f; kam.farClipPlane = 3000f; var hd = g.AddComponent<HDAdditionalCameraData>(); hd.stopNaNs = true;
        var rt = new RenderTexture(1280, 720, 24); kam.targetTexture = rt; var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        var secim = System.Environment.GetEnvironmentVariable("ONIZ_LISTE");
        foreach (var k in d.kameralar)
        {
            if (!string.IsNullOrEmpty(secim) && !secim.Split(',').Any(x => k.ad.Contains(x))) continue;
            kam.transform.position = new Vector3(k.konum[0], k.konum[2], k.konum[1]);
            kam.transform.rotation = Quaternion.LookRotation(new Vector3(k.ileri[0], k.ileri[2], k.ileri[1]), new Vector3(k.yukari[0], k.yukari[2], k.yukari[1]));
            kam.fieldOfView = k.fov;
            for (int i = 0; i < 16; i++) kam.Render();
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); RenderTexture.active = null;
            File.WriteAllBytes($"Logs/pier9b_dis/{k.ad}.png", tex.EncodeToPNG());
        }
        Debug.Log("TAMAM pier9b dış görüntü " + d.kameralar.Length);
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }
    public static void KurDisCik() { KurDis(); if (Application.isBatchMode) EditorApplication.Exit(0); }

    [MenuItem("VANTA/Pier 9 (Blender) Dış Kur")]
    public static void KurDis()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        A.kok = new GameObject("Mekan").transform; A.isiklar = new GameObject("Isiklar").transform; A.esyalar = new GameObject("Esyalar").transform;
        Yerlestir("dis.gltf", Vector3.zero, A.kok);
        IsiklariKur("dis", Vector3.zero, A.isiklar, 3f);
        // cephe projektörleri: karargâh binası gece sokak tarafından direklerle yıkanır (ön cephe Blender y=0 → Unity z=0, sokak z≈−10)
        for (int i = 0; i < 4; i++)
        {
            float x = 4f + i * 10.7f; var pp = new Vector3(x, 8.5f, -11f);
            var gp = new GameObject($"CepheProjektor{i}"); gp.transform.SetParent(A.isiklar, false); gp.transform.position = pp; gp.transform.rotation = Quaternion.LookRotation(new Vector3(x, 7f, 0f) - pp);
            var lp = gp.AddComponent<Light>(); gp.AddComponent<HDAdditionalLightData>(); lp.type = LightType.Spot; lp.spotAngle = 75; lp.innerSpotAngle = 40;
            lp.lightUnit = LightUnit.Lumen; lp.intensity = 22000; lp.useColorTemperature = true; lp.colorTemperature = 4200; lp.range = 40; lp.shadows = i % 2 == 0 ? LightShadows.Soft : LightShadows.None;
        }
        var gun = new GameObject("Gunes").AddComponent<Light>(); gun.gameObject.AddComponent<HDAdditionalLightData>(); gun.type = LightType.Directional;
        gun.lightUnit = LightUnit.Lux; gun.intensity = 400f; gun.useColorTemperature = true; gun.colorTemperature = 3400; gun.transform.rotation = Quaternion.LookRotation(new Vector3(0.342f, 0.03f, 0.940f));   // güneş ufkun ~2° altında: mavi saat, ışık gökyüzünden (Blender: güneş gücü 0, Nishita)   // Blender sahnesindeki güneş: ufkun 1,2° üstü (akşam), Nishita ile aynı yön
        DisSinematik(); DerlemeListesi();
        Profil(true);
        {   // gökyüzü ışığı cepheleri okutsun (Blender'da Nishita + sis bunu yapıyordu): dolaylı ışık çarpanı, yerel değil küresel
            var v = Object.FindObjectsByType<Volume>(FindObjectsSortMode.None).First(x => x.isGlobal);
            var prof = Object.Instantiate(v.sharedProfile); prof.name = "VantaDisProfil";
            var il = prof.TryGet<IndirectLightingController>(out var x0) ? x0 : prof.Add<IndirectLightingController>(true);
            il.indirectDiffuseLightingMultiplier.Override(2.5f); il.reflectionLightingMultiplier.Override(1.5f);
            if (prof.TryGet<Exposure>(out var poz)) poz.compensation.Override(0.8f);
            if (prof.TryGet<Fog>(out var sis)) { sis.enabled.Override(true); sis.meanFreePath.Override(260f); sis.baseHeight.Override(0f); sis.maximumHeight.Override(40f); sis.enableVolumetricFog.Override(true); }
            string py = "Assets/Bodycam/Settings/VantaDisProfil.asset"; AssetDatabase.DeleteAsset(py); AssetDatabase.CreateAsset(prof, py); v.sharedProfile = prof;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(SAHNE_DIS));
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), SAHNE_DIS);
        Debug.Log("PIER9B dış sahne kuruldu");
    }

    /// <summary>Önizleme: iç sahneden altı açı (lavapipe'ta bulut/saydam cam devre dışı bırakılır).</summary>
    public static void IcGoruntule()
    {
        EditorSceneManager.OpenScene(SAHNE_IC, OpenSceneMode.Single); ShaderUtil.allowAsyncCompilation = false;
        Directory.CreateDirectory("Logs/pier9b");
        var oy = GameObject.Find("Oyuncu"); var ok_ = oy ? oy.GetComponentInChildren<Camera>() : null; if (ok_) ok_.enabled = false;
        if (oy) foreach (var r in oy.GetComponentsInChildren<Renderer>()) r.enabled = false;
        var g = new GameObject("K"); var kam = g.AddComponent<Camera>(); kam.fieldOfView = 70; kam.nearClipPlane = 0.05f; var hd = g.AddComponent<HDAdditionalCameraData>(); hd.stopNaNs = true;
        var bak = new (string ad, Vector3 p, Vector3 h)[] {
            ("1_lobi_giris", new Vector3(12, 1.7f, 0.8f), new Vector3(12, 3, 16)),
            ("2_lobi_galeri", new Vector3(22.5f, 5.9f, 2.6f), new Vector3(6, 1.4f, 12.5f)),
            ("3_ops_genel", new Vector3(19.4f, 2 * KH + 2.35f, 22.6f), new Vector3(0, 2 * KH + 2, 15.8f)),
            ("4_brifing", new Vector3(24.8f, KH + 2.6f, 14.6f), new Vector3(37, KH + 1.5f, 19.5f)),
            ("5_cephanelik", new Vector3(27.2f, 2.4f, 15), new Vector3(34, 1.2f, 22.9f)),
            ("6_kenan", new Vector3(22.7f, 2 * KH + 1.75f, 16.5f), new Vector3(27.6f, 2 * KH + 1.4f, 21.9f)),
            ("7_zemin_koridor", new Vector3(22.0f, 1.7f, 12.5f), new Vector3(39f, 1.4f, 11f)),
            ("8_merdiven", new Vector3(40.5f, 1.7f, 8.8f), new Vector3(40.5f, 2.6f, 14.5f)),
            ("9_kat2_koridor", new Vector3(38.5f, 2 * KH + 1.7f, 9.0f), new Vector3(20f, 2 * KH + 1.4f, 12.5f)),
            ("10_ops_operator", new Vector3(14.6f, 2 * KH + 1.9f, 9.6f), new Vector3(9f, 2 * KH + 0.9f, 15f)),
            ("13_cctv_lobi", new Vector3(1.0f, 6.4f, 0.8f), new Vector3(12, 0, 11)),
            ("14_cctv_cephanelik", new Vector3(37.4f, 3.1f, 15.0f), new Vector3(29, 0.6f, 22)),
            ("15_kapi_cephanelik", new Vector3(30.7f, 1.6f, 11.0f), new Vector3(30.7f, 1.2f, 14.5f)),
            ("12_video_duvari", new Vector3(9f, 2 * KH + 1.8f, 16.5f), new Vector3(0.5f, 2 * KH + 2.2f, 16.5f)),
            ("11_brifing_dinleyici", new Vector3(36.6f, KH + 2.2f, 15.2f), new Vector3(27f, KH + 0.9f, 19f)),
            ("16_garaj", new Vector3(38.3f, 2.2f, 7.4f), new Vector3(28.5f, 1.0f, 1.9f)),
            ("17_dolap_marcus", new Vector3(25.4f, KH + 1.6f, 1.6f), new Vector3(27.6f, KH + 1.2f, 7.4f)),
            ("18_dinlenme", new Vector3(32.7f, KH + 1.65f, 1.2f), new Vector3(37.9f, KH + 1.2f, 6.8f)),
            ("19_kat1_koridor_kapilar", new Vector3(38.5f, KH + 1.7f, 11.5f), new Vector3(29f, KH + 1.2f, 8.3f)),
            ("20_cati", new Vector3(38f, 3 * KH + 1.7f, 1.0f), new Vector3(12f, 3 * KH + 0.5f, 14f)),
        };
        var sadece = System.Environment.GetEnvironmentVariable("PIER9_BAK");   // "16,17" → yalnız bu bakışlar
        if (!string.IsNullOrEmpty(sadece)) { var s_ = sadece.Split(','); bak = bak.Where(b => s_.Any(x => b.ad.StartsWith(x + "_"))).ToArray(); }
        // lavapipe: saydam malzemeler bozuk piksel → önizlemede opak koyu cam (sahne kaydedilmez)
        if (SystemInfo.graphicsDeviceName.ToLowerInvariant().Contains("llvmpipe") || SystemInfo.graphicsDeviceName.ToLowerInvariant().Contains("lavapipe"))
        {
            var opak = new Material(Shader.Find("HDRP/Lit")); opak.SetColor("_BaseColor", new Color(0.03f, 0.04f, 0.05f)); opak.SetFloat("_Smoothness", 0.95f);
            int n = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var ms = r.sharedMaterials; bool d = false;
                for (int i = 0; i < ms.Length; i++)
                    if (ms[i] && (ms[i].name.StartsWith("Cam") || ms[i].name.StartsWith("Buzlu") || ms[i].name.ToLowerInvariant().Contains("glass"))) { ms[i] = opak; d = true; n++; }   // yalnız cam (logo/yazı kesik kenarlı, dokunulmaz)
                if (d) r.sharedMaterials = ms;
            }
            Debug.Log("ONIZLEME saydam → opak: " + n);
        }
        var rt = new RenderTexture(1280, 720, 24); kam.targetTexture = rt;
        // canlı ekranlara bir kare: lavapipe'ta her ek HDRP kamerası bellek ayırır (OOM) → CCTV görüntüsünü önizleme kamerasıyla çizip ekran dokusuna kopyala
        if (System.Environment.GetEnvironmentVariable("CCTV_ONIZLE") != null) foreach (var ce in Object.FindObjectsByType<CanliEkran>(FindObjectsSortMode.None))
            foreach (var k in ce.kameralar)
            {
                if (!k || !k.targetTexture) continue;
                kam.transform.SetPositionAndRotation(k.transform.position, k.transform.rotation); kam.fieldOfView = k.fieldOfView;
                for (int i = 0; i < 6; i++) kam.Render();
                Graphics.Blit(rt, k.targetTexture);
            }
        kam.fieldOfView = 70; var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        var secim = System.Environment.GetEnvironmentVariable("ONIZ_LISTE");   // örn. "1_,3_,5_": bellek için önizlemeyi parçalara böl
        foreach (var (ad, p, h) in bak)
        {
            if (!string.IsNullOrEmpty(secim) && !secim.Split(',').Any(x => ad.StartsWith(x))) continue;
            kam.transform.position = p; kam.transform.LookAt(h);
            for (int i = 0; i < 16; i++) kam.Render();
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); RenderTexture.active = null;
            File.WriteAllBytes($"Logs/pier9b/{ad}.png", tex.EncodeToPNG());
        }
        Debug.Log("TAMAM pier9b görüntü " + bak.Length);
    }
    public static void IcGoruntuleCik() { IcGoruntule(); if (Application.isBatchMode) EditorApplication.Exit(0); }   // kurulu sahneden yalnız önizleme (bellek: ayrı süreç)
    public static void KurIcCik() { KurIc(); if (Application.isBatchMode) EditorApplication.Exit(0); }
    public static void KurIcGoruntule() { KurIc(); IcGoruntule(); if (Application.isBatchMode) EditorApplication.Exit(0); }
}
