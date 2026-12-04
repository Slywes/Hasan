using UnityEngine;

/// <summary>Polis/ekip aracı tepe lambası: kırmızı-mavi sırayla çakar (çift flaş). Işığın rengi ve gücü burada sürülür.</summary>
[RequireComponent(typeof(Light))]
public class TepeLamba : MonoBehaviour
{
    public float guc = 400f, periyot = 0.9f, faz;
    public bool mavi;
    Light l;

    void Awake() { l = GetComponent<Light>(); l.color = mavi ? new Color(0.15f, 0.35f, 1f) : new Color(1f, 0.08f, 0.05f); }

    void Update()
    {
        float t = Mathf.Repeat(Time.time / periyot + faz + (mavi ? 0.5f : 0f), 1f);
        bool acik = (t < 0.08f) || (t > 0.16f && t < 0.24f);   // çift flaş
        l.intensity = acik ? guc : 0f;
    }
}
