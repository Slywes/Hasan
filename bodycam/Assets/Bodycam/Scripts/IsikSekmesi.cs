using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Sahte dolaylı ışık (yazılım GPU'sunda gerçek GI pahalı):
// 1) Fener sekmesi: fenerin çarptığı yüzeyden geri yansıyan yumuşak, gölgesiz ışık; yakın duvarı aydınlatınca çevre de görünür.
// 2) Lamba sekmesi: yanan her lambanın altında zeminden yansıyan zayıf dolgu (tavan ve duvarlar tam siyah kalmaz).
public class IsikSekmesi : MonoBehaviour
{
    public Light fener;
    public float yansitma = 0.16f;                 // ortalama yüzey albedosu × sekme verimi
    Light sekme;

    static Light Yeni(string ad, Transform eb, Color renk, float menzil)
    {
        var g = new GameObject(ad); g.transform.SetParent(eb, false);
        var l = g.AddComponent<Light>(); g.AddComponent<HDAdditionalLightData>();
        l.type = LightType.Point; l.lightUnit = LightUnit.Lumen; l.shadows = LightShadows.None; l.color = renk; l.range = menzil;
        var hd = g.GetComponent<HDAdditionalLightData>(); hd.affectsVolumetric = false;
        return l;
    }

    void Update() { if (Application.isPlaying) Guncelle(); }

    public void Guncelle()
    {
        if (fener == null) return;
        if (sekme == null) sekme = Yeni("FenerSekmesi", transform, new Color(1f, 0.95f, 0.88f), 6f);
        var f = fener.transform;
        if (fener.enabled && Physics.Raycast(f.position, f.forward, out var h, 18f))
        {
            float uzak = Mathf.Max(h.distance, 0.4f);
            sekme.enabled = true;
            sekme.transform.position = h.point + h.normal * Mathf.Min(0.5f, uzak * 0.4f) - f.forward * 0.15f;
            // fener ışığı yüzeye ne kadar yayıldıysa o kadar ışık geri döner; çok yakında tavan sınırı
            sekme.intensity = fener.intensity * yansitma * Mathf.Clamp(2.2f / uzak, 0.3f, 1.4f);
            sekme.range = Mathf.Clamp(uzak * 1.6f + 2f, 3f, 9f);
        }
        else sekme.enabled = false;
    }

    /// <summary>Yanan lambalara zemin sekmesi ekle (sahne kurulumunda bir kez).</summary>
    public static void LambaSekmeleri()
    {
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.name.Contains("Sekme") || l.name == "Fener" || l.name.Contains("Namlu") || l.name == "EfektIsik") continue;
            if (l.type == LightType.Directional) continue;
            bool sokak = l.name.Contains("Sokak");
            Vector3 p = l.transform.position;
            if (sokak)
            {   // pencereden giren sodyum ışığı: içerideki zemine düşen lekenin sekmesi
                var s = Yeni("SokakSekmesi", l.transform.parent, new Color(1f, 0.6f, 0.3f), 7f);
                s.transform.position = new Vector3(11.8f, 0.5f, p.z - 0.8f); s.intensity = 70f;
                continue;
            }
            if (!Physics.Raycast(p, Vector3.down, out var h, 6f)) continue;
            var y = Yeni(l.name + "_Sekme", l.transform.parent, Color.Lerp(l.color, new Color(0.9f, 0.85f, 0.78f), 0.5f), 7f);
            y.transform.position = h.point + Vector3.up * 0.45f;
            y.intensity = l.intensity * 0.06f;
            var titrek = l.GetComponentInParent<FloresanTitreme>();
            if (titrek == null) foreach (var ft in Object.FindObjectsByType<FloresanTitreme>(FindObjectsSortMode.None)) if (ft.isik == l) titrek = ft;
            if (titrek) titrek.sekme = y;
        }
    }
}
