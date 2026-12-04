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
        ("lobi.glb", new Vector3(0, 0, 0)),
        ("ops.glb", new Vector3(0, 2 * KH, 0)),
        ("oda_brifing.glb", new Vector3(24, KH, 14)),
        ("oda_cephanelik.glb", new Vector3(26, 0, 14.5f)),
        ("oda_kenan.glb", new Vector3(22, 2 * KH, 16)),
        ("oda_sunucu.glb", new Vector3(22, 2 * KH, 1)),
    };

    static GameObject Yerlestir(string dosya, Vector3 ofset, Transform ebeveyn)
    {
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
        Debug.Log($"PIER9B {dosya} sınır min={bb.min} max={bb.max} renderer={rs.Length}");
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
        void Koridor(string ad, float x0, float x1, float z0, float z1, float y, float tavanY, bool guneyDuvar)
        {
            K(ad + "_Zemin", x0, y - 0.1f, z0, x1, y, z1, zemin);
            K(ad + "_Tavan", x0, tavanY, z0, x1, tavanY + 0.1f, z1, tavan);
            if (guneyDuvar) K(ad + "_GuneyDuvar", x0, y, z0 - 0.2f, x1, tavanY, z0, duvar);
            K(ad + "_Led", x0 + 0.5f, tavanY - 0.04f, (z0 + z1) / 2 - 0.05f, x1 - 0.5f, tavanY, (z0 + z1) / 2 + 0.05f, led);
            for (float x = x0 + 2; x < x1; x += 4) Isik(e, $"{ad}_Isik{x}", LightType.Point, new Vector3(x, tavanY - 0.3f, (z0 + z1) / 2), 1400, 4200, 7);
        }
        Koridor("ZeminKoridor", 24.3f, 39.2f, 8.2f, 14.0f, 0f, 3.6f, true);
        Koridor("Kat1Koridor", 24.3f, 39.2f, 8.2f, 13.8f, KH, KH + 3.4f, true);
        Koridor("Kat2Koridor", 20.0f, 39.2f, 8.2f, 15.8f, 2 * KH, 2 * KH + 3.4f, false);
        K("Kat2ArkaDuvar", 36.4f, 2 * KH, 8.0f, 39.2f, 2 * KH + 3.4f, 8.2f, duvar);   // sunucu odasının doğusu
        // merdiven kulesi
        float x0 = 39.2f, xm = 41.9f, x1 = 44.6f, zA = 9.8f, zB = 13.4f, run = (zB - zA) / 12f, rise = KH / 2f / 12f;
        for (int kat = 0; kat < 2; kat++)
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
        K("Sahanlik2", x0, 2 * KH - 0.1f, 8.2f, x1, 2 * KH, zA, zemin);
        K("KuleDoguDuvar", x1, 0, 8.0f, x1 + 0.2f, 3 * KH, 15.6f, duvar); K("KuleKuzeyDuvar", x0, 0, 15.4f, x1, 3 * KH, 15.6f, duvar); K("KuleGuneyDuvar", x0, 0, 8.0f, x1, 3 * KH, 8.2f, duvar);
        K("KuleCati", x0, 3 * KH, 8.0f, x1 + 0.2f, 3 * KH + 0.2f, 15.6f, tavan);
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

    [MenuItem("VANTA/Pier 9 (Blender) İç Kur")]
    public static void KurIc()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        A.kok = new GameObject("Mekan").transform; A.isiklar = new GameObject("Isiklar").transform; A.esyalar = new GameObject("Esyalar").transform;
        foreach (var (d, o) in IC) Yerlestir(d, o, A.kok);
        Baglantilar(A.kok);
        Personel(A.kok);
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
        Alan("BrifingTavan", new Vector3(31, KH + 3.45f, 19), 12, 7, 26000, 4000);
        Alan("CephanelikTavan", new Vector3(32, 3.3f, 19), 10, 7, 11000, 5000);
        Alan("KenanTavan", new Vector3(26, 2 * KH + 3.3f, 19), 6, 4, 9000, 3300);
        Alan("SunucuTavan", new Vector3(29, 2 * KH + 3.1f, 4.5f), 12, 2, 10000, 8000);
        Profil(false);
        YerelPozlama("CephanelikPozlama", new Vector3(26, 0, 14.5f), new Vector3(38, 3.5f, 23.5f), -1.4f);   // gri beton oda otomatik pozlamada beyaza kaçıyordu
        var oy = A.OyuncuKur(new Vector3(12, 0, 1.5f), 0, "Assets/Bodycam/Settings/VantaIcProfil.asset");
        foreach (var hd in oy.GetComponentsInChildren<HDAdditionalCameraData>(true)) hd.stopNaNs = true;
        Directory.CreateDirectory(Path.GetDirectoryName(SAHNE_IC));
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), SAHNE_IC);
        Debug.Log("PIER9B iç sahne kuruldu");
    }

    [MenuItem("VANTA/Pier 9 (Blender) Dış Kur")]
    public static void KurDis()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        A.kok = new GameObject("Mekan").transform; A.isiklar = new GameObject("Isiklar").transform; A.esyalar = new GameObject("Esyalar").transform;
        Yerlestir("dis.glb", Vector3.zero, A.kok);
        var gun = new GameObject("Gunes").AddComponent<Light>(); gun.gameObject.AddComponent<HDAdditionalLightData>(); gun.type = LightType.Directional;
        gun.lightUnit = LightUnit.Lux; gun.intensity = 4f; gun.useColorTemperature = true; gun.colorTemperature = 9500; gun.transform.rotation = Quaternion.Euler(12, 235, 0);
        Profil(true);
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
            ("11_brifing_dinleyici", new Vector3(36.6f, KH + 2.2f, 15.2f), new Vector3(27f, KH + 0.9f, 19f)),
        };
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
        var rt = new RenderTexture(1280, 720, 24); kam.targetTexture = rt; var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        foreach (var (ad, p, h) in bak)
        {
            kam.transform.position = p; kam.transform.LookAt(h);
            for (int i = 0; i < 16; i++) kam.Render();
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); RenderTexture.active = null;
            File.WriteAllBytes($"Logs/pier9b/{ad}.png", tex.EncodeToPNG());
        }
        Debug.Log("TAMAM pier9b görüntü " + bak.Length);
    }
    public static void KurIcGoruntule() { KurIc(); IcGoruntule(); if (Application.isBatchMode) EditorApplication.Exit(0); }
}
