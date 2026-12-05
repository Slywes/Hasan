using UnityEngine;

// Silaha takılı nişan lazeri. Kızılötesi kipte (varsayılan) yalnız gece görüşü gözdeyken görünür: ince soluk ışın + parlak nokta.
// Kaynak: oyuncunun etkin silahı (yonetici) ya da bir botun tüfeği (asker). Malzeme pozlamadan etkilenmez.
// Görünür kip (kizilotesi = false) gündüz lazeri içindir; şu an oyunda kullanılmıyor (kullanıcı isteğiyle kaldırıldı).
public class Lazer : MonoBehaviour
{
    public SilahYonetici yonetici;   // oyuncu
    public Asker asker;              // bot
    public Material malzeme, noktaMalzeme;
    public bool kizilotesi = true, acik = true;
    LineRenderer cizgi; Transform nokta; bool kurulu;
    static readonly RaycastHit[] vurus = new RaycastHit[24];

    void Start() { Kur(); }

    public void Kur()
    {
        if (kurulu) return; kurulu = true;
        if (!malzeme) malzeme = GeceGorus.IsinMalzeme;
        if (!noktaMalzeme) noktaMalzeme = kizilotesi ? GeceGorus.NoktaMalzeme : malzeme;
        var cg = new GameObject("LazerIsin"); cg.transform.SetParent(transform, false);
        cizgi = cg.AddComponent<LineRenderer>();
        cizgi.sharedMaterial = malzeme; cizgi.positionCount = 2; cizgi.useWorldSpace = true;
        cizgi.startWidth = 0.004f; cizgi.endWidth = 0.035f;   // uzakta da en az ~1 piksel (kesik kesik görünmesin) cizgi.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; cizgi.receiveShadows = false;
        cizgi.numCapVertices = 2; cizgi.enabled = false;
        var k = GameObject.CreatePrimitive(PrimitiveType.Sphere); Yok(k.GetComponent<Collider>()); k.name = "LazerNokta"; nokta = k.transform; nokta.localScale = Vector3.one * 0.018f;
        var r = k.GetComponent<Renderer>(); r.sharedMaterial = noktaMalzeme; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; k.SetActive(false);
    }

    static void Yok(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
    void OnDestroy() { if (nokta) Yok(nokta.gameObject); }

    bool Kaynak(out Vector3 o, out Vector3 d)
    {
        o = d = Vector3.zero;
        if (yonetici)
        {
            var s = yonetici.Aktif;
            if (!s || s.yakin || !s.isActiveAndEnabled || !s.gameObject.activeInHierarchy || yonetici.Degistiriyor) return false;
            o = s.NamluNoktasi; d = s.NamluYonu; return true;
        }
        if (asker)
        {
            if (asker.Olu || asker.Silahsiz || !asker.silah) return false;
            o = asker.NamluUcu; d = asker.NamluYonu; return true;
        }
        return false;
    }

    void LateUpdate()
    {
        if (!kurulu) return;
        Vector3 o = default, d = default;
        bool g = acik && (!kizilotesi || GeceGorus.Gorunur) && Kaynak(out o, out d);
        if (!g) { Goster(false); return; }
        Guncelle(o, d, Camera.main ? Camera.main.transform.position : o);
    }

    public void Goster(bool g) { Kur(); if (cizgi.enabled != g) cizgi.enabled = g; if (nokta.gameObject.activeSelf != g) nokta.gameObject.SetActive(g); }

    /// <summary>Işını o noktasından d yönüne çiz (editör vitrini de çağırır).</summary>
    public void Guncelle(Vector3 o, Vector3 d, Vector3 bakan)
    {
        Kur(); Goster(true);
        Vector3 son = o + d * 120f; nokta.position = son;
        int n = Physics.RaycastNonAlloc(o + d * 0.05f, d, vurus, 120f, ~0, QueryTriggerInteraction.Ignore);
        float enYakin = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            var h = vurus[i];
            if (h.distance >= enYakin || h.collider.transform.IsChildOf(transform.root)) continue;   // kendi gövdesi
            enYakin = h.distance; son = h.point; nokta.position = h.point + h.normal * 0.004f;
        }
        cizgi.SetPosition(0, o); cizgi.SetPosition(1, Vector3.Distance(o, son) > 30f ? o + d * 30f : son);   // ışın ~30 m'de havada kaybolur, nokta görünür
        cizgi.endWidth = Mathf.Clamp(Mathf.Min(Vector3.Distance(o, son), 30f) * 0.0022f, 0.005f, 0.07f);   // uzak uç en az ~1 piksel
        float m = Vector3.Distance(bakan, nokta.position);
        nokta.localScale = Vector3.one * Mathf.Clamp(m * 0.0035f, 0.008f, 0.05f);   // uzakta da seçilebilir
    }
}
