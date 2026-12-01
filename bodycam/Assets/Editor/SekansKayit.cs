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
        new A(22.0f,  2.00f,  0.0f, 10.00f,  14f,   7f),   // sola tara
        new A(23.3f,  2.00f,  0.0f, 10.00f, 122f,   6f),   // sağa tara (fener şüpheliyi yalar)
        new A(24.1f,  2.00f,  0.0f, 10.00f,  81f,   0f),   // geri döner: şüpheli fenerde
        new A(24.6f,  2.00f,  0.0f, 10.00f,  77.3f, -7.5f), // nişan
        new A(25.6f,  2.00f,  0.0f, 10.00f,  77.3f, -6.5f),
        new A(26.6f,  2.00f,  0.0f, 10.00f,  79f,    6f),  // yerdeki şüpheliye
        new A(28.6f,  2.00f,  0.0f, 10.00f,  78f,    9f),  // şarjör
        new A(29.2f,  2.30f,  0.0f, 10.40f,  70f,    9f),
        new A(30.2f,  3.30f,  0.0f, 10.60f,  76f,   11f),
        new A(31.4f,  4.10f,  0.0f, 10.60f,  74f,   18f),
        new A(32.6f,  4.75f,  0.0f, 10.65f,  84f,   32f),  // şüphelinin başında
        new A(35.0f,  4.85f,  0.0f, 10.65f,  76f,   54f),   // dik aşağı: yerdeki şüpheli ve kendi ayakları
        new A(37.0f,  4.85f,  0.0f, 10.65f,  91f,   38f),
        new A(38.0f,  4.85f,  0.0f, 10.65f,  86f,   31f),
        new A(40.0f,  4.85f,  0.0f, 10.65f,  82f,   30f),
    };
    static readonly float[] ATESLER = { 24.75f, 25.05f, 25.4f };
    const float SARJOR = 26.6f;
    static readonly Vector3 SUPHELI = new Vector3(6.0f, 0f, 10.9f);
    static readonly Vector3 SUPHELI_BAS = new Vector3(8.4f, 0f, 9.3f);
    const float SUPHELI_BELIR = 21.95f, SUPHELI_DUR = 23.5f, SUPHELI_NISAN = 23.95f, SUPHELI_ATES = 24.62f;

    // polisin silah duruşu: 0 alçak tutuş, 1 nişan
    static readonly (float t, float n)[] DURUS = { (0f, 0.15f), (8f, 0.2f), (17f, 0.35f), (19f, 0.5f), (23.8f, 0.55f), (24.3f, 1f), (26.4f, 1f), (26.7f, 0.6f), (28.4f, 0.75f), (29.2f, 0.55f), (32.0f, 0.95f), (40f, 0.95f) };
    static float Durus(float t)
    {
        for (int i = 0; i < DURUS.Length - 1; i++)
            if (t <= DURUS[i + 1].t) return Mathf.Lerp(DURUS[i].n, DURUS[i + 1].n, Mathf.SmoothStep(0, 1, (t - DURUS[i].t) / (DURUS[i + 1].t - DURUS[i].t)));
        return DURUS[DURUS.Length - 1].n;
    }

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

    public static void Kaydet() { Calistir(false, 0, int.MaxValue, "Logs/sekans"); }
    public static void KaydetTest() { Calistir(false, 500, 760, "Logs/sekans_test"); }
    public static void Onizle() { Calistir(true, 0, int.MaxValue, null); }

    static void Calistir(bool onizleme, int ilkKare, int sonKare, string dizinAd)
    {
        ShaderUtil.allowAsyncCompilation = false;
        AtolyeKurucu.Kur(); HaritaHazir.Kur();
        var oyuncu = GameObject.Find("Oyuncu"); var kam = oyuncu.GetComponentInChildren<Camera>();
        var h = HazirSilahKur.Kur(oyuncu);
        SupheliKur.GoruntuAyari();
        float supYon = Mathf.Atan2(2.0f - SUPHELI.x, 10.0f - SUPHELI.z) * Mathf.Rad2Deg;
        var sup = SupheliKur.Kur(SUPHELI, supYon, kam.transform);
        sup.gameObject.SetActive(false); if (sup.tabanca) sup.tabanca.gameObject.SetActive(false);
        var efekt = EfektKur.Kur();
        IsikSekmesi.LambaSekmeleri();
        var polisGovde = SupheliKur.PolisGovdeKur(oyuncu);
        var sekmeler = kam.gameObject.AddComponent<IsikSekmesi>(); sekmeler.fener = GameObject.Find("Fener").GetComponent<Light>();
        var supIsik = new GameObject("SupheliNamluIsigi").AddComponent<Light>(); supIsik.gameObject.AddComponent<HDAdditionalLightData>();
        supIsik.type = LightType.Point; supIsik.lightUnit = LightUnit.Lumen; supIsik.intensity = 220; supIsik.color = new Color(1f, 0.72f, 0.4f); supIsik.range = 5; supIsik.enabled = false;
        var supAlev = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(supAlev.GetComponent<Collider>());
        supAlev.GetComponent<Renderer>().sharedMaterial = h.alevMalzeme; supAlev.transform.localScale = Vector3.one * 0.22f; supAlev.SetActive(false);
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        var hacim = Object.FindFirstObjectByType<Volume>();
        hacim.sharedProfile.TryGet<Exposure>(out var poz);
        float ev = 2.5f;                                 // kendi otomatik pozlamamız (EV100, büyük = karanlık)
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
        string dizin = Path.GetFullPath(dizinAd ?? "Logs/sekans_oniz");
        if (!onizleme) { Directory.CreateDirectory(dizin); foreach (var f in Directory.GetFiles(dizin)) File.Delete(f); }
        const int ISINMA = 30;                           // ilk kareden önce pozlamanın oturması için çizilip atılan kareler
        var olaylar = new StringBuilder();
        float t = 0; sup.olay = o => olaylar.AppendLine($"{t:F3} {o}");
        h.olay = o => olaylar.AppendLine(o == "sarjor_tam" ? $"{t:F3} {o} {h.KlipUzunlugu("Reload_full"):F3}" : $"{t:F3} {o}");
        int atesNo = 0; bool sarjorYapildi = false; float oncekiFaz = 0;
        Rota(0, out var oncekiP, out var oncekiYaw, out var oncekiEgim);
        int N = Mathf.Min(Mathf.CeilToInt(son * FPS), sonKare);
        int[] onizKare = { 300, 830, 840, 850 };
        var sure = System.Diagnostics.Stopwatch.StartNew();
        for (int f = 0; f <= N; f++)
        {
            t = f * dt;
            Rota(t, out var p, out var yaw, out var egim);
            oyuncu.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
            kk.Egim = egim;
            float hiz = new Vector2(p.x - oncekiP.x, p.z - oncekiP.z).magnitude / dt;
            kk.KameraGuncelle(dt, hiz, false);
            polisGovde.Adim(dt, hiz);
            // adım sesi: adım fazı her π'de bir ayak yere basar
            if (Mathf.Floor(kk.AdimFazi / Mathf.PI) > Mathf.Floor(oncekiFaz / Mathf.PI)) olaylar.AppendLine($"{t:F3} adim {(p.y < -0.05f ? "merdiven" : (p.z < 0.0f || (p.x < 1.0f && p.z < 14f) ? "karo" : "beton"))} {hiz:F2}");
            oncekiFaz = kk.AdimFazi;
            bool atesBas = atesNo < ATESLER.Length && t >= ATESLER[atesNo];
            if (atesBas) atesNo++;
            bool sarjorBas = !sarjorYapildi && t >= SARJOR; if (sarjorBas) { sarjorYapildi = true; olaylar.AppendLine($"{t:F3} sarjor_uzunluk {h.KlipUzunlugu("Reload_full"):F3}"); }
            var fare = new Vector2(Mathf.DeltaAngle(oncekiYaw, yaw), -(egim - oncekiEgim)) / 0.08f;
            // şüpheli: sol taramada (görüş dışında) belirir, fener bulunca tabancayı kaldırır, bir el ateş eder
            // şüpheli: sol taramada (görüş dışında) belirir, kolonların arasından yürür; "Polis!" bağırışıyla durur, döner, nişan alır, ateş eder
            if (!sup.gameObject.activeSelf && t >= SUPHELI_BELIR)
            {
                sup.gameObject.SetActive(true); if (sup.tabanca) sup.tabanca.gameObject.SetActive(true);
                sup.Durum("Walk_Loop", 0.02f, true, true); sup.KlipHizi("Walk_Loop", 1.25f);
            }
            if (sup.gameObject.activeSelf && !sup.vuruldu)
            {
                Vector3 yolYon = SUPHELI - SUPHELI_BAS; float yolYaw = Mathf.Atan2(yolYon.x, yolYon.z) * Mathf.Rad2Deg;
                var polis = kam.transform.position; float polisYaw = Mathf.Atan2(polis.x - SUPHELI.x, polis.z - SUPHELI.z) * Mathf.Rad2Deg;
                if (t < SUPHELI_DUR)
                {
                    float u = Mathf.Clamp01((t - SUPHELI_BELIR) / (SUPHELI_DUR - SUPHELI_BELIR)); u = 1f - (1f - u) * (1f - u) * 0.6f - 0.4f * (1f - u);
                    sup.transform.SetPositionAndRotation(Vector3.Lerp(SUPHELI_BAS, SUPHELI, u), Quaternion.Euler(0, yolYaw, 0));
                }
                else
                {
                    if (sup.SuankiDurum == "Walk_Loop") sup.Durum("Pistol_Idle_Loop", 0.3f);
                    if (t >= SUPHELI_NISAN && sup.SuankiDurum == "Pistol_Idle_Loop") sup.Durum("Pistol_Aim_Neutral", 0.3f);
                    float d = Mathf.SmoothStep(0, 1, (t - SUPHELI_DUR) / 0.55f);
                    sup.transform.SetPositionAndRotation(SUPHELI, Quaternion.Euler(0, Mathf.LerpAngle(yolYaw, polisYaw, d), 0));
                }
                sup.nisan = 0.6f * Mathf.Clamp01((t - SUPHELI_NISAN) / 0.4f);
            }
            if (sup.gameObject.activeSelf) sup.Adim(dt);
            bool supAtes = !sup.vuruldu && t >= SUPHELI_ATES && t - dt < SUPHELI_ATES;
            supIsik.enabled = supAtes; supAlev.SetActive(supAtes);
            if (supAtes && sup.tabanca)
            {
                sup.AtesTepme(); sup.Durum("Pistol_Shoot", 0.05f);
                // şüphelinin mermisi polisin yanındaki tezgâha saplanır (görüş içinde toz + parça)
                var hedefNokta = new Vector3(3.05f, 0.80f, 9.85f);
                if (Physics.Raycast(sup.tabanca.position, (hedefNokta - sup.tabanca.position).normalized, out var sh, 10f)) efekt.Vurus(sh.point, sh.normal);
                efekt.Duman(sup.tabanca.position, (kam.transform.position - sup.tabanca.position).normalized);
                var uc = sup.tabanca.position + (kam.transform.position - sup.tabanca.position).normalized * 0.22f;
                supIsik.transform.position = uc; supAlev.transform.position = uc;
                supAlev.transform.rotation = Quaternion.LookRotation(uc - kam.transform.position) * Quaternion.Euler(0, 0, Random.Range(0, 360f));
                olaylar.AppendLine($"{t:F3} supheli_ates");
            }
            Physics.SyncTransforms();
            bool onceVurulmus = sup.vuruldu;
            h.nisan = Durus(t);
            h.Adim(dt, fare, atesBas, sarjorBas);
            if (atesBas && !onceVurulmus && !sup.vuruldu && sup.gameObject.activeSelf)
            {   // göğüs kamerası namluyla aynı hizada değil; ilk mermi göğse isabet eder
                var gogus = sup.Kafa.position + Vector3.down * 0.42f;
                sup.Vur(gogus, (gogus - kam.transform.position).normalized);
            }
            if (sup.gameObject.activeSelf)
            {
                var yuz = sup.Kafa.position + Vector3.up * 0.06f;
                bool gorunur = !Physics.Linecast(kam.transform.position, yuz, out var engel) || engel.collider.transform.IsChildOf(sup.transform) || (sup.tabanca && engel.collider.transform.IsChildOf(sup.tabanca));
                BodycamSansur.Ayarla(0, kam, yuz, 0.16f, gorunur);
                if (onizleme && System.Array.IndexOf(onizKare, f) >= 0) Debug.Log($"SANSUR f={f} gorunur={gorunur} engel={(engel.collider ? engel.collider.name : "-")} v={Shader.GetGlobalVector("_BodycamSansur0")} aktif={hacim.sharedProfile.Has<BodycamSansur>()}");
            }
            else BodycamSansur.Ayarla(0, kam, Vector3.zero, 0, false);
            foreach (var fl in floresan) fl.Ilerlet(dt);
            ay.Ilerlet(dt);
            efekt.Adim(dt, kam);
            sekmeler.Guncelle();
            Physics.Simulate(dt);
            oncekiP = p; oncekiYaw = yaw; oncekiEgim = egim;
            if (onizleme && f == 840)
            {   // hata ayıklama: polisin bedenini yandan çek
                var dk = new GameObject("DebugKam").AddComponent<Camera>(); dk.gameObject.AddComponent<HDAdditionalCameraData>();
                dk.transform.position = oyuncu.transform.position + oyuncu.transform.right * 1.8f + Vector3.up * 1.1f + oyuncu.transform.forward * 0.6f;
                dk.transform.LookAt(oyuncu.transform.position + Vector3.up * 0.8f); dk.fieldOfView = 60;
                HaritaHazir.CekRT(dk, Path.GetFullPath("Logs/debug_govde.png"), 960, 540, 6); Object.DestroyImmediate(dk.gameObject);
                var ay2 = polisGovde.GetComponentsInChildren<Transform>(); foreach (var tt in ay2) if (tt.name.Contains("Foot") || tt.name == "Bip01 Pelvis") Debug.Log($"GOVDE {tt.name} {tt.position} kam={kam.transform.position}");
            }
            bool cizilecek = onizleme ? System.Array.IndexOf(onizKare, f) >= 0 : f >= ilkKare - ISINMA;
            if (!cizilecek) continue;
            bool kaydet = onizleme || f >= ilkKare;
            poz.fixedExposure.Override(ev);
            bool flas = atesBas || supAtes;
            string yol = !kaydet ? null : onizleme ? Path.GetFullPath($"Logs/sekans_oniz_{f:0000}.png") : $"{dizin}/k{f:0000}.jpg";
            float L = HaritaHazir.CekRT(kam, yol, 1280, 720, onizleme ? 6 : (f == ilkKare - ISINMA ? 6 : 1));
            // pozlama denetleyicisi: ekran ortalaması hedefe; parlağa hızlı, karanlığa yavaş uyum; namlu alevi karelerini yok say
            if (!flas && L > 1e-4f)
            {
                float hata = Mathf.Log(L / 0.11f, 2f);
                float hiz2 = (!kaydet || onizleme) ? 0.65f : 1f - Mathf.Exp(-dt * (hata > 0 ? 2.6f : 1.2f));
                ev = Mathf.Clamp(ev + hata * hiz2, -4f, 12f);
            }
            if (f % 48 == 0) Debug.Log($"GORUNTU kare {f}/{N}  {sure.Elapsed.TotalSeconds:F0}s");
        }
        File.WriteAllText(Path.GetFullPath(dizinAd == "Logs/sekans_test" ? "Logs/sekans_test_olaylar.txt" : "Logs/sekans_olaylar.txt"), olaylar.ToString());
        Debug.Log($"TAMAM sekans {N + 1} kare, {son:F1} s");
    }
}
