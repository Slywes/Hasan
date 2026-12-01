using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Bodycam sekansı: önceden yazılmış rota üzerinde oyuncuyu kare kare yürütür, silahı ateşler/şarjör değiştirir,
// her kareyi göğüs kamerasından çizip Logs/sekans/ içine yazar. Ses için olay listesi (adım, atış, şarjör...) olaylar.txt'ye.
// Sonra Araclar/sekans_ses.py sesi üretir, ffmpeg ile mp4 olur.
public static class SekansKayit
{
    struct A { public float t, yaw, egim; public Vector3 p; public A(float t, float x, float y, float z, float yaw, float egim) { this.t = t; p = new Vector3(x, y, z); this.yaw = yaw; this.egim = egim; } }

    // rota: zaman (s), konum (m), gövde yönü (°), bakış eğimi (° + aşağı)
    static readonly A[] ROTA = {
        new A( 0.0f, -0.60f, -3.2f, -6.20f,   0f,  -4f),   // giriş sahanlığı, kapı arkada kapandı
        new A( 1.6f, -0.60f, -3.2f, -6.15f,  18f, -14f),   // yukarı bak: merdiven boşluğu
        new A( 2.6f, -0.60f, -3.2f, -5.20f,   2f,  -9f),
        new A( 3.2f, -0.60f, -3.2f, -4.60f,   0f, -12f),
        new A( 5.6f, -0.62f, -1.6f, -2.44f,  -6f, -16f),   // merdiven ortası
        new A( 8.0f, -0.55f,  0.0f, -0.20f,   4f,  -4f),   // üst kat
        new A( 9.0f, -0.30f,  0.0f,  0.80f,   0f,   2f),
        new A(11.4f, -0.20f,  0.0f,  3.30f,  -8f,   3f),
        new A(12.5f, -0.20f,  0.0f,  4.10f, -62f,   5f),   // aralık ofis kapısına bak
        new A(13.6f, -0.15f,  0.0f,  5.00f, -15f,   3f),
        new A(14.6f, -0.10f,  0.0f,  6.50f,   2f,   2f),
        new A(16.5f, -0.10f,  0.0f,  9.00f,  12f,   3f),
        new A(17.5f, -0.10f,  0.0f,  9.95f,  62f,   4f),
        new A(18.3f,  0.30f,  0.0f, 10.00f,  90f,   4f),   // atölye kapısı
        new A(19.6f,  1.40f,  0.0f, 10.00f,  90f,   5f),
        new A(20.6f,  2.00f,  0.0f, 10.00f,  72f,   6f),
        new A(22.0f,  2.00f,  0.0f, 10.00f,  28f,   7f),   // sola tara
        new A(23.3f,  2.00f,  0.0f, 10.00f, 122f,   6f),   // sağa tara
        new A(24.4f,  2.00f,  0.0f, 10.00f,  54f,   2f),   // depo kapısında hareket
        new A(29.8f,  2.00f,  0.0f, 10.00f,  50f,   3f),   // ateş + şarjör
        new A(30.4f,  2.00f,  0.0f, 10.15f,  25f,   4f),
        new A(32.8f,  2.00f,  0.0f, 14.20f,   2f,   5f),
        new A(33.7f,  2.40f,  0.0f, 14.90f,  70f,   5f),
        new A(38.4f,  9.80f,  0.0f, 14.90f,  84f,   4f),
        new A(39.3f, 10.40f,  0.0f, 15.30f,  22f,   4f),
        new A(40.4f, 10.50f,  0.0f, 16.50f,   0f,   5f),   // depo
        new A(41.6f, 10.50f,  0.0f, 16.90f, -38f,   6f),
        new A(43.1f, 10.50f,  0.0f, 16.90f,  38f,   5f),
        new A(44.6f, 10.50f,  0.0f, 16.95f,   2f,   2f),
        new A(46.0f, 10.50f,  0.0f, 16.95f,   0f,   2f),
    };
    static readonly float[] ATESLER = { 24.9f, 25.25f, 25.62f };
    const float SARJOR = 26.3f;

    static float Hermite(float t, int i, System.Func<A, float> f)
    {
        A a = ROTA[i], b = ROTA[i + 1]; float u = (t - a.t) / (b.t - a.t);
        float Teg(int k)
        {
            if (k <= 0 || k >= ROTA.Length - 1) return 0;
            float d0 = f(ROTA[k]) - f(ROTA[k - 1]), d1 = f(ROTA[k + 1]) - f(ROTA[k]);
            if (Mathf.Abs(d0) < 1e-4f || Mathf.Abs(d1) < 1e-4f || Mathf.Sign(d0) != Mathf.Sign(d1)) return 0;   // dur/dön noktalarında aşma olmasın
            return (f(ROTA[k + 1]) - f(ROTA[k - 1])) / (ROTA[k + 1].t - ROTA[k - 1].t);
        }
        float h = b.t - a.t, m0 = Teg(i) * h, m1 = Teg(i + 1) * h;
        float u2 = u * u, u3 = u2 * u;
        return (2 * u3 - 3 * u2 + 1) * f(a) + (u3 - 2 * u2 + u) * m0 + (-2 * u3 + 3 * u2) * f(b) + (u3 - u2) * m1;
    }

    static void Rota(float t, out Vector3 p, out float yaw, out float egim)
    {
        int i = 0; while (i < ROTA.Length - 2 && t > ROTA[i + 1].t) i++;
        t = Mathf.Clamp(t, ROTA[0].t, ROTA[ROTA.Length - 1].t);
        p = new Vector3(Hermite(t, i, a => a.p.x), Hermite(t, i, a => a.p.y), Hermite(t, i, a => a.p.z));
        yaw = Hermite(t, i, a => a.yaw); egim = Hermite(t, i, a => a.egim);
    }

    public static void Kaydet() { Calistir(false); }
    public static void Onizle() { Calistir(true); }

    static void Calistir(bool onizleme)
    {
        ShaderUtil.allowAsyncCompilation = false;
        AtolyeKurucu.Kur(); HaritaHazir.Kur();
        var oyuncu = GameObject.Find("Oyuncu"); var kam = oyuncu.GetComponentInChildren<Camera>();
        var h = HazirSilahKur.Kur(oyuncu);
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        var hacim = Object.FindFirstObjectByType<Volume>();
        if (hacim.sharedProfile.TryGet<Exposure>(out var poz)) poz.adaptationMode.Override(AdaptationMode.Fixed);
        var ay = oyuncu.GetComponent<BodycamArayuz>(); ay.enabled = false; ay.enabled = true;
        var kk = oyuncu.GetComponent<BodycamKontrol>(); kk.kamera = kam.transform;
        oyuncu.GetComponent<CharacterController>().enabled = false;
        var floresan = Object.FindObjectsByType<FloresanTitreme>(FindObjectsSortMode.None);
        Physics.simulationMode = SimulationMode.Script;
        Random.InitState(1147);
        h.elle = true; h.mermi = ATESLER.Length; h.Hazirla();
        foreach (var smr in h.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.forceMatrixRecalculationPerRender = true;

        const int FPS = 24; float dt = 1f / FPS;
        float son = ROTA[ROTA.Length - 1].t;
        string dizin = Path.GetFullPath("Logs/sekans"); Directory.CreateDirectory(dizin);
        foreach (var f in Directory.GetFiles(dizin)) File.Delete(f);
        var olaylar = new StringBuilder();
        float t = 0; h.olay = o => olaylar.AppendLine(o == "sarjor_tam" ? $"{t:F3} {o} {h.KlipUzunlugu("Reload_full"):F3}" : $"{t:F3} {o}");
        int atesNo = 0; bool sarjorYapildi = false; float oncekiFaz = 0;
        Rota(0, out var oncekiP, out var oncekiYaw, out var oncekiEgim);
        int N = Mathf.CeilToInt(son * FPS);
        int[] onizKare = { 30, 130, 230, 300, 420, 470, 545, 600, 660, 760, 880, 1010 };
        var sure = System.Diagnostics.Stopwatch.StartNew();
        for (int f = 0; f <= N; f++)
        {
            t = f * dt;
            Rota(t, out var p, out var yaw, out var egim);
            oyuncu.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
            kk.Egim = egim;
            float hiz = new Vector2(p.x - oncekiP.x, p.z - oncekiP.z).magnitude / dt;
            kk.KameraGuncelle(dt, hiz, false);
            // adım sesi: adım fazı her π'de bir ayak yere basar
            if (Mathf.Floor(kk.AdimFazi / Mathf.PI) > Mathf.Floor(oncekiFaz / Mathf.PI)) olaylar.AppendLine($"{t:F3} adim {(p.y < -0.05f ? "merdiven" : (p.z < 0.0f || (p.x < 1.0f && p.z < 14f) ? "karo" : "beton"))} {hiz:F2}");
            oncekiFaz = kk.AdimFazi;
            bool atesBas = atesNo < ATESLER.Length && t >= ATESLER[atesNo];
            if (atesBas) atesNo++;
            bool sarjorBas = !sarjorYapildi && t >= SARJOR; if (sarjorBas) { sarjorYapildi = true; olaylar.AppendLine($"{t:F3} sarjor_uzunluk {h.KlipUzunlugu("Reload_full"):F3}"); }
            var fare = new Vector2(Mathf.DeltaAngle(oncekiYaw, yaw), -(egim - oncekiEgim)) / 0.08f;
            h.Adim(dt, fare, atesBas, sarjorBas);
            foreach (var fl in floresan) fl.Ilerlet(dt);
            ay.Ilerlet(dt);
            Physics.Simulate(dt);
            oncekiP = p; oncekiYaw = yaw; oncekiEgim = egim;
            if (onizleme && System.Array.IndexOf(onizKare, f) < 0) continue;
            HaritaHazir.CekRT(kam, onizleme ? Path.GetFullPath($"Logs/sekans_oniz_{f:0000}.png") : $"{dizin}/k{f:0000}.jpg", 1280, 720, f == 0 || onizleme ? 10 : 1);
            if (f % 48 == 0) Debug.Log($"GORUNTU kare {f}/{N}  {sure.Elapsed.TotalSeconds:F0}s");
        }
        File.WriteAllText(Path.GetFullPath("Logs/sekans_olaylar.txt"), olaylar.ToString());
        Debug.Log($"TAMAM sekans {N + 1} kare, {son:F1} s");
    }
}
