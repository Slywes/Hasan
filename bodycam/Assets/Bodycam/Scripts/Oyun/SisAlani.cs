using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

// Sis bombası: 15 sn yoğun duman (HDRP yerel hacimsel sis + alfa kesmeli bulutlar), botların ve nişan yardımının görüşünü keser.
public class SisAlani : MonoBehaviour
{
    public static readonly List<SisAlani> Hepsi = new List<SisAlani>();
    public const float YARICAP = 3.6f, SURE = 15f;
    float t; LocalVolumetricFog sis; Vector3 merkez; AudioSource tislama; float bulutT;
    static Texture3D maske;

    public static bool Engelliyor(Vector3 a, Vector3 b)
    {
        foreach (var s in Hepsi)
        {
            if (!s || s.t < 1.0f || s.t > SURE + 1.5f) continue;
            var ab = b - a; float l = ab.magnitude; if (l < 0.01f) continue;
            float k = Mathf.Clamp(Vector3.Dot(s.merkez - a, ab / l), 0, l);
            if ((a + ab / l * k - s.merkez).sqrMagnitude < s.Yaricap * s.Yaricap) return true;
        }
        return false;
    }
    float Yaricap => YARICAP * Mathf.Clamp01(t / 2f) * (t > SURE ? Mathf.Clamp01(1f - (t - SURE) / 3f) : 1f);

    void Start()
    {
        Hepsi.Add(this);
        var rb = GetComponent<Rigidbody>(); if (rb) { rb.linearVelocity *= 0.2f; rb.linearDamping = 3f; }
        merkez = transform.position + Vector3.up * 1.4f;
        var g = new GameObject("SisHacmi"); g.transform.position = merkez;
        sis = g.AddComponent<LocalVolumetricFog>();
        var pr = sis.parameters; pr.albedo = new Color(0.78f, 0.78f, 0.76f); pr.meanFreePath = 60f; pr.size = Vector3.one * 0.1f;
        pr.falloffMode = LocalVolumetricFogFalloffMode.Exponential; pr.positiveFade = Vector3.one * 0.45f; pr.negativeFade = Vector3.one * 0.45f;
        pr.volumeMask = Maske(); pr.textureScrollingSpeed = new Vector3(0.02f, 0.06f, 0.015f); pr.textureTiling = Vector3.one; pr.distanceFadeStart = 60; pr.distanceFadeEnd = 80;
        sis.parameters = pr;
        var s = OyunSes.Ornek;
        if (s && s.sisTislama) { tislama = s.Cal3B(s.sisTislama, transform.position, 0.8f, 1f, 2f, 30f); }
    }

    static Texture3D Maske()
    {
        if (maske) return maske;
        const int N = 32; maske = new Texture3D(N, N, N, TextureFormat.R8, false) { wrapMode = TextureWrapMode.Repeat };
        var px = new Color[N * N * N]; var r = new System.Random(5);
        float o1 = (float)r.NextDouble() * 10, o2 = (float)r.NextDouble() * 10;
        for (int z = 0; z < N; z++) for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
        {
            float a = Mathf.PerlinNoise(x * 0.18f + o1, y * 0.18f + z * 0.11f) * 0.6f + Mathf.PerlinNoise(z * 0.21f + o2, x * 0.13f + y * 0.07f) * 0.4f;
            px[x + y * N + z * N * N] = new Color(Mathf.Clamp01(a * 1.4f - 0.15f), 0, 0, 0);
        }
        maske.SetPixels(px); maske.Apply(); return maske;
    }

    void Update()
    {
        t += Time.deltaTime;
        float boy = 2f * Yaricap * 1.25f;
        if (sis) { var pr = sis.parameters; pr.size = new Vector3(boy, boy * 0.75f, boy); pr.meanFreePath = Mathf.Lerp(60f, 1.1f, Mathf.Clamp01(t / 1.8f)) * (t > SURE ? 1f + (t - SURE) * 4f : 1f); sis.parameters = pr; }
        // bulutlar: ilk 4 sn'de yığılır, sonra arada bir tazelenir
        bulutT -= Time.deltaTime;
        if (t < SURE && bulutT <= 0 && BodycamEfekt.Ornek)
        {
            bulutT = t < 4f ? 0.12f : 0.7f;
            BodycamEfekt.Ornek.SisBulutu(merkez + new Vector3(Random.Range(-1f, 1f), Random.Range(-0.9f, 0.6f), Random.Range(-1f, 1f)) * Yaricap * 0.8f, Mathf.Max(0.5f, SURE - t + 2f));
        }
        if (t > SURE + 3.5f) { Hepsi.Remove(this); if (sis) Destroy(sis.gameObject); Destroy(gameObject); }
    }

    void OnDestroy() { Hepsi.Remove(this); if (sis) Destroy(sis.gameObject); }
}
