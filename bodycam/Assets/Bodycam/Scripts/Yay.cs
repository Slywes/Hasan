using UnityEngine;

// Kare hızından bağımsız yumuşatma ve yay yardımcıları.
// Kritik sönümlü yay: Daniel Holden, "Spring-It-On" (theorangeduck.com). Yarı ömür (sn): hedefe olan farkın yarıya inme süresi.
public static class Yay
{
    const float LN2x4 = 4f * 0.69314718f;
    static float HizliNegExp(float x) => 1f / (1f + x + 0.48f * x * x + 0.235f * x * x * x);

    /// <summary>Kritik sönümlü yay: x hedefe aşmadan, yarı ömürle yaklaşır; v hız durumudur.</summary>
    public static void Kritik(ref float x, ref float v, float hedef, float yariOmur, float dt)
    {
        float y = LN2x4 / (yariOmur + 1e-5f) / 2f;
        float j0 = x - hedef, j1 = v + j0 * y, e = HizliNegExp(y * dt);
        x = e * (j0 + j1 * dt) + hedef;
        v = e * (v - j1 * y * dt);
    }

    public static void Kritik(ref Vector3 x, ref Vector3 v, Vector3 hedef, float yariOmur, float dt)
    {
        float y = LN2x4 / (yariOmur + 1e-5f) / 2f, e = HizliNegExp(y * dt);
        var j0 = x - hedef; var j1 = v + j0 * y;
        x = e * (j0 + j1 * dt) + hedef;
        v = e * (v - j1 * y * dt);
    }

    public static void Kritik(ref Vector2 x, ref Vector2 v, Vector2 hedef, float yariOmur, float dt)
    {
        float y = LN2x4 / (yariOmur + 1e-5f) / 2f, e = HizliNegExp(y * dt);
        var j0 = x - hedef; var j1 = v + j0 * y;
        x = e * (j0 + j1 * dt) + hedef;
        v = e * (v - j1 * y * dt);
    }

    /// <summary>Sönümlü yay (aşma payı var): frekans (Hz) ve sönüm oranı ζ (1 = kritik). Atalet "aşıp geri yaylanma" için.</summary>
    public static void Sonumlu(ref Vector3 x, ref Vector3 v, Vector3 hedef, float frekans, float zeta, float dt)
    {
        float w = 2f * Mathf.PI * frekans;
        // yarı-örtük Euler: büyük dt'de de kararlı
        float f = 1f + 2f * dt * zeta * w, ww = w * w, hww = dt * ww, hhww = dt * hww, det = 1f / (f + hhww);
        var detX = f * x + dt * v + hhww * hedef; var detV = v + hww * (hedef - x);
        x = detX * det; v = detV * det;
    }

    /// <summary>Kare hızından bağımsız yaklaşma (lerp yerine): yarı ömürde fark yarıya iner.</summary>
    public static float Yaklas(float a, float hedef, float yariOmur, float dt) => Mathf.Lerp(hedef, a, Mathf.Pow(2f, -dt / Mathf.Max(1e-4f, yariOmur)));
    public static Vector2 Yaklas(Vector2 a, Vector2 hedef, float yariOmur, float dt) => Vector2.Lerp(hedef, a, Mathf.Pow(2f, -dt / Mathf.Max(1e-4f, yariOmur)));
    public static Vector3 Yaklas(Vector3 a, Vector3 hedef, float yariOmur, float dt) => Vector3.Lerp(hedef, a, Mathf.Pow(2f, -dt / Mathf.Max(1e-4f, yariOmur)));
}
