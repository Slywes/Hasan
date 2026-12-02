using UnityEngine;
using UnityEngine.InputSystem;

// Silaha takılı lazer (L ile aç/kapa): nişangâhsız oyunda nişan yardımı. Işın namludan çıkar, çarptığı yerde parlak nokta.
// Malzeme pozlamadan etkilenmez (gündüz de, karanlıkta da aynı parlaklıkta görünür).
public class Lazer : MonoBehaviour
{
    public SilahYonetici yonetici;
    public Material malzeme;
    public bool acik;
    LineRenderer cizgi; Transform nokta;

    void Start()
    {
        cizgi = gameObject.AddComponent<LineRenderer>();
        cizgi.sharedMaterial = malzeme; cizgi.positionCount = 2; cizgi.useWorldSpace = true;
        cizgi.startWidth = 0.0025f; cizgi.endWidth = 0.004f; cizgi.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; cizgi.receiveShadows = false;
        cizgi.numCapVertices = 2; cizgi.enabled = false;
        var k = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(k.GetComponent<Collider>()); nokta = k.transform; nokta.localScale = Vector3.one * 0.018f;
        var r = k.GetComponent<Renderer>(); r.sharedMaterial = malzeme; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; k.SetActive(false);
        acik = PlayerPrefs.GetInt("lazer", 1) == 1;
    }

    void LateUpdate()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.lKey.wasPressedThisFrame && !OyunMenu.Acik) { acik = !acik; PlayerPrefs.SetInt("lazer", acik ? 1 : 0); }
        var s = yonetici ? yonetici.Aktif : null;
        bool goster = acik && s && !s.yakin && s.isActiveAndEnabled && s.gameObject.activeInHierarchy;
        cizgi.enabled = goster; nokta.gameObject.SetActive(goster);
        if (!goster) return;
        var o = s.NamluNoktasi; var d = s.NamluYonu;
        Vector3 son = o + d * 80f;
        var vur = Physics.RaycastAll(o + d * 0.05f, d, 80f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(vur, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var h in vur)
        {
            if (h.collider.transform.IsChildOf(transform.root)) continue;   // oyuncunun kendisi
            son = h.point; nokta.position = h.point + h.normal * 0.004f; break;
        }
        if (vur.Length == 0) nokta.position = son;
        cizgi.SetPosition(0, o); cizgi.SetPosition(1, son);
        float m = Vector3.Distance(Camera.main ? Camera.main.transform.position : o, nokta.position);
        nokta.localScale = Vector3.one * Mathf.Clamp(m * 0.004f, 0.01f, 0.06f);   // uzakta da seçilebilir
    }
}
