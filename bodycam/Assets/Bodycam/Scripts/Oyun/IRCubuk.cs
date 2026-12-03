using UnityEngine;
using UnityEngine.Rendering;

// Kızılötesi kimyasal ışık çubuğu (cyalume): oyuncu K ile atar (görev başına 4). Odayı "temizlendi" diye işaretlemek için.
// Yalnız gece görüşüyle görünür; çevresini zayıfça aydınlatır.
public class IRCubuk : MonoBehaviour
{
    Renderer r; Light isik;

    public static GameObject Olustur(Vector3 p)
    {
        var c = GameObject.CreatePrimitive(PrimitiveType.Capsule); c.name = "IRIsikCubugu";
        c.transform.position = p; c.transform.localScale = new Vector3(0.022f, 0.06f, 0.022f);
        var rb = c.AddComponent<Rigidbody>(); rb.mass = 0.05f; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; rb.linearDamping = 0.2f; rb.angularDamping = 0.6f;
        c.AddComponent<IRCubuk>();
        return c;
    }

    void Awake() { Kur(); }

    void Kur()
    {
        if (r) return;
        r = GetComponent<Renderer>(); r.sharedMaterial = GeceGorus.NoktaMalzeme; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        isik = new GameObject("IRCubukIsik").AddComponent<Light>(); isik.transform.SetParent(transform, false);
        isik.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
        isik.type = LightType.Point; isik.lightUnit = LightUnit.Lumen; isik.intensity = 4f; isik.range = 5f; isik.color = new Color(0.92f, 0.95f, 1f); isik.shadows = LightShadows.None;
        r.enabled = isik.enabled = GeceGorus.Gorunur;
    }

    public void Ayarla(bool g) { Kur(); if (r.enabled != g) { r.enabled = g; isik.enabled = g; } }
    void LateUpdate() { Ayarla(GeceGorus.Gorunur); }
}
