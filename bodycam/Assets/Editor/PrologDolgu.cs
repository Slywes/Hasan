using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Prolog köyünü doldurur (oyuncu testi: "harita bomboş, oyun gibi değil"):
///  • duvar diplerine eşya kümeleri (varil, bidon, sandık, kasa, lastik, çömlek, sepet, tabure, bank...) — sokak ortası ve kapı önleri boş kalır
///  • açık alanlara araçlar (branda örtülü araba, yanmış SUV enkazı) ve beton barikatlar
/// Poly Haven CC0 modelleri (Assets/Bodycam/Hazir/PolyHaven). Yol ağı pişirilmeden önce çağrılır: botlar eşyaların etrafından dolaşır.
/// </summary>
public static class PrologDolgu
{
    const string PH = "Assets/Bodycam/Hazir/PolyHaven/";
    // (ad, küme olasılığı ağırlığı, en çok küme boyu)
    static readonly (string ad, float agirlik, int kume)[] ESYA = {
        ("barrel_stove", 1.0f, 1), ("wooden_barrels_01", 0.8f, 1), ("metal_jerrycan", 1.2f, 3), ("metal_jerrycan_green", 1.0f, 3), ("plastic_jerrycan", 1.0f, 3),
        ("old_military_crate", 1.0f, 2), ("wooden_military_crate", 1.0f, 2), ("wooden_crate_02", 1.0f, 3), ("plastic_crate_02", 1.0f, 3), ("ammo_box", 0.6f, 2),
        ("old_tyre", 1.0f, 3), ("propane_tank", 0.7f, 2), ("wooden_bucket_01", 0.8f, 2), ("ceramic_pot", 1.0f, 3), ("jug_01", 0.8f, 3), ("planter_pot_clay", 0.8f, 2),
        ("wicker_basket_02", 0.8f, 2), ("painted_wooden_bench", 0.5f, 1), ("wooden_stool_01", 0.7f, 2), ("hand_truck", 0.4f, 1),
    };

    static GameObject Yukle(string ad) => AssetDatabase.LoadAssetAtPath<GameObject>(PH + ad + "/" + ad + ".gltf");

    static float Rf(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

    /// <summary>Zemin noktası: yalnız arazi (dam/çatı değil).</summary>
    static bool Zemin(float x, float z, out Vector3 p)
    {
        p = default;
        var hs = Physics.RaycastAll(new Vector3(x, 90f, z), Vector3.down, 200f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).ToArray();
        if (hs.Length == 0 || !hs[0].collider.name.Contains("Arazi")) return false;   // üstte başka şey var (ev, dam): sokak değil
        p = hs[0].point; return true;
    }

    static Transform Koy(GameObject kaynak, Vector3 p, float yaw, Transform eb, float hedefBoy = 0f)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(kaynak); g.transform.SetParent(eb, true);
        g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
        var rs = g.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) { Object.DestroyImmediate(g); return null; }
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        if (hedefBoy > 0f) { float u = Mathf.Max(b.size.x, b.size.z); if (u > 0.1f) g.transform.localScale *= hedefBoy / u; b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); }
        g.transform.position += Vector3.up * (p.y - b.min.y);                       // tabanı zemine
        b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        bool kucuk = b.size.y < 0.7f && Mathf.Max(b.size.x, b.size.z) < 0.8f;
        foreach (var r in rs) r.shadowCastingMode = kucuk ? ShadowCastingMode.Off : ShadowCastingMode.On;   // FPS: küçük eşya gölge düşürmez
        var bc = g.AddComponent<BoxCollider>(); bc.center = g.transform.InverseTransformPoint(b.center);
        var ls = g.transform.lossyScale; bc.size = new Vector3(b.size.x / Mathf.Max(1e-4f, ls.x), b.size.y / Mathf.Max(1e-4f, ls.y), b.size.z / Mathf.Max(1e-4f, ls.z));
        foreach (var t in g.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
        return g.transform;
    }

    public static void Kur(Transform kok)
    {
        var eb = new GameObject("Dolgu").transform; eb.SetParent(kok, false);
        var esya = ESYA.Select(e => (e.ad, e.agirlik, e.kume, go: Yukle(e.ad))).Where(e => e.go).ToArray();
        if (esya.Length == 0) { Debug.LogWarning("PROLOGDOLGU model yok (Poly Haven indirilmemiş)"); return; }
        float topW = esya.Sum(e => e.agirlik);
        var r = new System.Random(4242); Physics.SyncTransforms();
        var konan = new List<Vector3>(); int kume = 0, adet = 0;
        // korunacak noktalar (kapılar, merdiven ağzı, hikâye noktaları): 3 m içine eşya konmaz
        var koru = new List<Vector3> { new Vector3(40, 0, -21), new Vector3(40, 0, 5), new Vector3(58, 0, 22), new Vector3(76, 0, 23.5f), new Vector3(72, 0, 24.5f), new Vector3(16, 0, 21) };
        foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)) if (c.name.Contains("KapiKutu") || c.name.Contains("KapiBosluk")) koru.Add(c.bounds.center);
        var yonler = Enumerable.Range(0, 8).Select(i => Quaternion.Euler(0, i * 45f, 0) * Vector3.forward).ToArray();
        for (int dene = 0; dene < 2500 && kume < 70; dene++)
        {
            float x = Rf(r, -12f, 96f), z = Rf(r, -24f, 46f);
            if (!Zemin(x, z, out var p)) continue;
            // en yakın duvar (1,4 m içinde, dik yüzey)
            RaycastHit duvar = default; bool var_ = false;
            foreach (var y in yonler)
                if (Physics.Raycast(p + Vector3.up * 0.6f, y, out var h, 1.4f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(h.normal.y) < 0.3f && !h.collider.name.Contains("Arazi") && (!var_ || h.distance < duvar.distance)) { duvar = h; var_ = true; }
            if (!var_) continue;
            var n = duvar.normal; n.y = 0; n.Normalize();
            var tab = new Vector3(duvar.point.x, p.y, duvar.point.z) + n * 0.45f;
            if (!Zemin(tab.x, tab.z, out tab)) continue;
            // sokak açık kalsın: duvardan karşıya en az 2,4 m boş
            if (Physics.Raycast(tab + Vector3.up * 0.6f, n, 2.4f, ~0, QueryTriggerInteraction.Ignore)) continue;
            if (koru.Any(k => new Vector2(k.x - tab.x, k.z - tab.z).sqrMagnitude < 9f)) continue;
            if (konan.Any(k => (k - tab).sqrMagnitude < 4f)) continue;
            if (new Vector2(tab.x - 16f, tab.z - 21f).sqrMagnitude < 64f) continue;   // konvoy alanı (araçlar burada durur) açık kalsın
            // küme: aynı türden 1..n parça, duvar boyunca dizili
            float sec = Rf(r, 0, topW); var e = esya[0]; foreach (var ee in esya) { if (sec < ee.agirlik) { e = ee; break; } sec -= ee.agirlik; }
            int say = 1 + r.Next(e.kume); var yan = Vector3.Cross(Vector3.up, n);
            for (int i = 0; i < say; i++)
            {
                var q = tab + yan * ((i - (say - 1) * 0.5f) * 0.55f) + n * Rf(r, -0.05f, 0.15f);
                if (!Zemin(q.x, q.z, out q)) continue;
                if (Koy(e.go, q, Rf(r, 0, 360f), eb)) adet++;
            }
            konan.Add(tab); kume++;
            Physics.SyncTransforms();
        }

        // araçlar ve barikatlar: açık alanlar (meydan kenarı, kapı dışı, konvoy yolu kıyısı)
        var araba = Yukle("covered_car"); var suv = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Fab/Vanta/arac/koruma_suv/koruma_suv.glb");
        var bariyer = Yukle("concrete_road_barrier"); var bariyer2 = Yukle("concrete_road_barrier_02");
        int arac = 0;
        foreach (var (x, z, yaw, tur) in new[] { (33f, -2f, 20f, 0), (48f, -28f, 100f, 0), (88f, 8f, -30f, 1), (60f, 34f, 95f, 0) })
        {
            if (!Zemin(x, z, out var p)) continue;
            var kaynak = tur == 0 ? araba : suv; if (!kaynak) continue;
            var t = Koy(kaynak, p, yaw, eb, tur == 0 ? 4.6f : 4.9f);
            if (t && tur == 1) foreach (var rr in t.GetComponentsInChildren<Renderer>())   // yanmış enkaz: kara, mat
            {
                var mats = rr.sharedMaterials.Select(m => { if (!m) return m; var k = new Material(m); foreach (var ad in new[] { "_BaseColor", "baseColorFactor", "_Color" }) if (k.HasProperty(ad)) k.SetColor(ad, new Color(0.07f, 0.065f, 0.06f)); if (k.HasProperty("_Smoothness")) k.SetFloat("_Smoothness", 0.1f); return k; }).ToArray();
                rr.sharedMaterials = mats;
            }
            if (t) arac++;
        }
        int bar = 0;
        foreach (var (x, z, yaw) in new[] { (34f, -27f, 15f), (46f, -27f, -10f), (30f, 10f, 0f) })
        {
            if (!Zemin(x, z, out var p)) continue;
            var k = (bar % 2 == 0 ? bariyer : bariyer2) ?? bariyer; if (!k) continue;
            if (Koy(k, p, yaw, eb)) bar++;
        }
        Debug.Log($"PROLOGDOLGU {kume} küme / {adet} eşya, {arac} araç, {bar} barikat");
    }
}
