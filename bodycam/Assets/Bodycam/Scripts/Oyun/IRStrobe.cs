using UnityEngine;
using UnityEngine.Rendering;

// Kızılötesi dost tanıma strobu: ekip arkadaşının sol omzunda, saniyede bir kısa çakan ışık.
// Yalnız gece görüşü gözdeyken görünür; çakarken çevresini hafifçe aydınlatır.
public class IRStrobe : MonoBehaviour
{
    public Asker asker;
    public float aralik = 1.0f, cakma = 0.045f;   // 1 Hz, ~40 ms
    Transform kure; Light isik; float faz;

    void Start() { Kur(); faz = Random.value * aralik; }

    public void Kur()
    {
        if (kure) return;
        var k = GameObject.CreatePrimitive(PrimitiveType.Sphere); k.name = "IRStrobe";
        if (Application.isPlaying) Destroy(k.GetComponent<Collider>()); else DestroyImmediate(k.GetComponent<Collider>());
        kure = k.transform; kure.SetParent(transform, false); kure.localScale = Vector3.one * 0.035f;
        var r = k.GetComponent<Renderer>(); r.sharedMaterial = GeceGorus.NoktaMalzeme; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        isik = new GameObject("IRStrobeIsik").AddComponent<Light>(); isik.transform.SetParent(kure, false);
        isik.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
        isik.type = LightType.Point; isik.lightUnit = LightUnit.Lumen; isik.intensity = 10f; isik.range = 3.5f; isik.color = new Color(0.92f, 0.95f, 1f); isik.shadows = LightShadows.None;
        Ayarla(false);
    }

    void Ayarla(bool yan) { if (kure.gameObject.activeSelf != yan) kure.gameObject.SetActive(yan); }

    /// <summary>Omuz noktası (göğüs kemiğinden yukarı-sola-geriye).</summary>
    public Vector3 Konum()
    {
        var g = asker && asker.Gogus ? asker.Gogus.position : transform.position + Vector3.up * 1.35f;
        return g + transform.up * 0.17f - transform.right * 0.17f - transform.forward * 0.06f;
    }

    void LateUpdate()
    {
        if (!kure) return;
        bool yan = GeceGorus.Gorunur && !(asker && asker.Olu) && Mathf.Repeat(Time.time + faz, aralik) < cakma;
        Ayarla(yan);
        if (yan) kure.position = Konum();
    }

    /// <summary>Editör vitrini: çakma anını zorla.</summary>
    public void Zorla(bool yan) { Kur(); Ayarla(yan); kure.position = Konum(); }
}
