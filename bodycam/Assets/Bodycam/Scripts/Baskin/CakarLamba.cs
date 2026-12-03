using UnityEngine;

// Polis aracı tepe lambası: kırmızı / mavi ışıklar sırayla çakar (çift çakma deseni). Sokaktaki evlerin cephesine yansır.
public class CakarLamba : MonoBehaviour
{
    public Light[] kirmizi, mavi;
    public float hiz = 1f, faz;
    float[] kTepe, mTepe;

    void Start()
    {
        kTepe = System.Array.ConvertAll(kirmizi ?? new Light[0], l => l ? l.intensity : 0);
        mTepe = System.Array.ConvertAll(mavi ?? new Light[0], l => l ? l.intensity : 0);
        faz += Random.value;
        foreach (var l in mavi ?? new Light[0]) if (l) l.enabled = true;
    }

    // 0.0–0.5 kırmızı (iki çakma), 0.5–1.0 mavi (iki çakma)
    static float Desen(float t) { t %= 0.5f; return (t < 0.08f || (t > 0.16f && t < 0.24f)) ? 1f : 0.04f; }

    void Update()
    {
        float t = (Time.time * hiz * 0.9f + faz) % 1f;
        float k = t < 0.5f ? Desen(t) : 0.04f, m = t >= 0.5f ? Desen(t - 0.5f) : 0.04f;
        for (int i = 0; i < kTepe.Length; i++) if (kirmizi[i]) kirmizi[i].intensity = kTepe[i] * k;
        for (int i = 0; i < mTepe.Length; i++) if (mavi[i]) mavi[i].intensity = mTepe[i] * m;
    }
}
