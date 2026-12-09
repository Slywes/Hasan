using UnityEngine;

/// <summary>Gaz lambası / ateş titremesi: ışık şiddeti yavaş Perlin dalgalanması (ateşte daha güçlü ve hızlı), ara sıra kısa sönükleşme.</summary>
[RequireComponent(typeof(Light))]
public class IsikTitreme : MonoBehaviour
{
    public bool ates;
    Light l; float temel, tohum;

    void Start() { l = GetComponent<Light>(); temel = l.intensity; tohum = Random.value * 100f; }

    void Update()
    {
        float h = ates ? 3.2f : 1.3f, g = ates ? 0.35f : 0.1f;
        float n = Mathf.PerlinNoise(tohum, Time.time * h) - 0.5f + (Mathf.PerlinNoise(tohum + 7f, Time.time * h * 3.1f) - 0.5f) * 0.4f;
        l.intensity = temel * (1f + n * 2f * g);
    }
}
