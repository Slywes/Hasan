using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Prolog çevresi: köy vadisinin dışında ufka kadar uzanan kum tepeleri (dümdüz ufuk yerine).
/// Köy arazisi (Blender "Arazi": Unity x -50..158, z -80..80, kenarlarında 18 m'ye çıkan vadi duvarı) dokunulmadan kalır;
/// tepe alanı bu dikdörtgenin dışında başlar, duvarın arkasından yükselir, 1,6 km'ye kadar sürer.
/// Biçim: rüzgâr yönüne (doğudan) uzanan sırt tepeleri (barkan benzeri) + geniş dalgalanma; doku köy arazisinin kumu (dünya ölçekli UV).
/// Gölge düşürür ama çarpışma yok (oyuncu vadiden çıkamaz); statik.
/// </summary>
public static class PrologCevreKur
{
    const float X0 = -50f, X1 = 158f, Z0 = -80f, Z1 = 80f;   // köy arazisi

    static float Tepe(float x, float z)
    {
        // rüzgâra dik sırtlar: x ekseni boyunca sıkışık, z boyunca uzun
        float sirt = 1f - Mathf.Abs(Mathf.PerlinNoise(x * 0.0042f + 13.1f, z * 0.0016f + 4.7f) * 2f - 1f);
        sirt = sirt * sirt * (3f - 2f * sirt);
        float genis = Mathf.PerlinNoise(x * 0.0011f + 71.3f, z * 0.0011f + 9.2f);
        float ince = Mathf.PerlinNoise(x * 0.012f + 3.3f, z * 0.012f + 8.8f) - 0.5f;
        return sirt * Mathf.Lerp(10f, 38f, genis) + genis * 18f + ince * 4f;
    }

    public static void Kur(Transform kok)
    {
        var arazi = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(r => r.name == "Arazi");
        var mat = arazi ? arazi.sharedMaterial : null;
        const float R = 1600f, ADIM = 16f; int N = Mathf.RoundToInt(2 * R / ADIM);
        float cx = (X0 + X1) * 0.5f, cz = (Z0 + Z1) * 0.5f;
        var v = new Vector3[(N + 1) * (N + 1)]; var uv = new Vector2[v.Length]; var icerde = new bool[v.Length];
        for (int j = 0; j <= N; j++)
            for (int i = 0; i <= N; i++)
            {
                float x = cx - R + i * ADIM, z = cz - R + j * ADIM;
                // köy dikdörtgenine uzaklık (dışarıda pozitif)
                float dx = Mathf.Max(X0 - x, 0f, x - X1), dz = Mathf.Max(Z0 - z, 0f, z - Z1), d = Mathf.Sqrt(dx * dx + dz * dz);
                float giris = Mathf.SmoothStep(0f, 1f, d / 220f);                       // vadi duvarının arkasından yavaşça yükselir
                float uzak = 1f - Mathf.SmoothStep(0f, 1f, (Mathf.Max(Mathf.Abs(x - cx), Mathf.Abs(z - cz)) - (R - 260f)) / 260f);   // en dışta sönümlenir
                float h = 6f + Tepe(x, z) * giris * uzak;
                int k = j * (N + 1) + i; v[k] = new Vector3(x, h, z); uv[k] = new Vector2(x, z) / 9f; icerde[k] = d < 1f;
            }
        var tri = new System.Collections.Generic.List<int>();
        for (int j = 0; j < N; j++)
            for (int i = 0; i < N; i++)
            {
                int a = j * (N + 1) + i, b = a + 1, c = a + N + 1, e = c + 1;
                if (icerde[a] && icerde[b] && icerde[c] && icerde[e]) continue;                // köy arazisinin altı boş
                tri.AddRange(new[] { a, c, b, b, c, e });
            }
        var m = new Mesh { name = "UfukTepeleri", indexFormat = IndexFormat.UInt32, vertices = v, uv = uv, triangles = tri.ToArray() };
        m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, "Assets/Vanta/Prolog_UfukTepeleri.asset");
        var g = new GameObject("UfukTepeleri"); g.transform.SetParent(kok, true);
        g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off;   // alçak akşam güneşini kapatıp köyü gölgede bırakıyordu
        GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic);
        Debug.Log($"PROLOGCEVRE ufuk tepeleri: {v.Length} köşe, {tri.Count / 3} üçgen, malzeme {(mat ? mat.name : "YOK")}");
    }

    /// <summary>Oynanabilir alan: x -49..120, z -62..72 (iniş tepesi, köy, konvoy yolu ve tahliye helikopteri içeride).
    /// Dört görünmez duvar (60 m yüksek, çarpışma var, görüntü yok) + son çare OyunSiniri (dışarı/aşağı düşerse son güvenli noktaya).</summary>
    public static void Sinir(Transform kok)
    {
        const float x0 = -49f, x1 = 120f, z0 = -62f, z1 = 72f, H = 60f, K = 2f;
        var s = new GameObject("OyunSiniri").transform; s.SetParent(kok, true);
        void Duvar(string ad, Vector3 merkez, Vector3 boy) { var g = new GameObject(ad); g.transform.SetParent(s, true); g.transform.position = merkez; g.AddComponent<BoxCollider>().size = boy; }
        Duvar("Sinir_Bati", new Vector3(x0 - K / 2, H / 2 - 10f, (z0 + z1) / 2), new Vector3(K, H, z1 - z0 + 2 * K));
        Duvar("Sinir_Dogu", new Vector3(x1 + K / 2, H / 2 - 10f, (z0 + z1) / 2), new Vector3(K, H, z1 - z0 + 2 * K));
        Duvar("Sinir_Guney", new Vector3((x0 + x1) / 2, H / 2 - 10f, z0 - K / 2), new Vector3(x1 - x0 + 2 * K, H, K));
        Duvar("Sinir_Kuzey", new Vector3((x0 + x1) / 2, H / 2 - 10f, z1 + K / 2), new Vector3(x1 - x0 + 2 * K, H, K));
        var os = s.gameObject.AddComponent<OyunSiniri>();
        os.alan = new Bounds(new Vector3((x0 + x1) / 2, 10f, (z0 + z1) / 2), new Vector3(x1 - x0 + 6f, 100f, z1 - z0 + 6f)); os.dusmeY = -20f;
        Debug.Log("PROLOGCEVRE sınır duvarları kuruldu");
    }
}
