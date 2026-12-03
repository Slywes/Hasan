using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Performans göstergesi (F3: kapalı → FPS → ayrıntılı) ve oturum kaydı.
// Kayıt: <kalıcı veri klasörü>/Performans/oturum_YYYY-AA-GG_SS-DD-ss.txt (Mac: ~/Library/Application Support/Hasan/Saha Kaydi/Performans).
// İçerik: donanım, ekran, ayarlar; harita başına FPS ortalaması / medyan / %1 ve %0,1 düşük, takılmalar, CPU (ana + çizim iş parçacığı)
// ve GPU kare süreleri (darboğaz tahmini), FPS dağılımı ve her 10 sn'lik bölümün konumu (yavaşlayan yer bulunabilsin).
// Yalnız oyun içi kareler ölçülür (menü açıkken ve yükleme karelerinde ölçüm yok).
public class Performans : MonoBehaviour
{
    public static Performans Ornek;
    public static string Klasor => Path.Combine(Application.persistentDataPath, "Performans");
    public static string SonDosya { get; private set; }

    // anlık
    float fpsYumusak = 60f, msYumusak = 16f, cpuMs, renderMs, gpuMs; bool gpuVar;
    readonly FrameTiming[] zamanlama = new FrameTiming[1];
    ProfilerRecorderSar bellek;

    // harita oturumu
    class Oturum
    {
        public string harita; public float basla; public readonly List<float> kare = new List<float>(20000);
        public double cpuTop, renderTop, gpuTop; public int zamanSay, gpuSay;
        public readonly List<string> bolum = new List<string>();
        public float bolumT; public readonly List<float> bolumKare = new List<float>(); public float bolumGpu; public int bolumGpuSay;
    }
    readonly List<Oturum> oturumlar = new List<Oturum>();
    Oturum su;
    float kayitT, yuklemeBekle;
    string dosya;
    GUIStyle stil, stilK;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Kur()
    {
        if (Ornek) return;
        var g = new GameObject("Performans"); DontDestroyOnLoad(g); g.AddComponent<Performans>();
    }

    void Awake()
    {
        Ornek = this;
        try { Directory.CreateDirectory(Klasor); } catch (System.Exception e) { Debug.LogWarning("Performans klasörü açılamadı: " + e.Message); }
        dosya = Path.Combine(Klasor, $"oturum_{System.DateTime.Now:yyyy-MM-dd_HH-mm-ss}.txt"); SonDosya = dosya;
        bellek = new ProfilerRecorderSar();
        SceneManager.sceneLoaded += (s, m) => YeniOturum(s.name);
        YeniOturum(SceneManager.GetActiveScene().name);
        EskiKayitlariSil();
    }

    static void EskiKayitlariSil()
    {
        try
        {   // en yeni 20 kayıt kalsın
            var eski = new DirectoryInfo(Klasor).GetFiles("oturum_*.txt").OrderByDescending(f => f.CreationTimeUtc).Skip(20);
            foreach (var f in eski) f.Delete();
        }
        catch { }
    }

    static string HaritaAdi(string sahne)
    {
        foreach (var h in OyunMenu.HARITALAR) if (h.sahne == sahne) return h.ad;
        return sahne;
    }

    void YeniOturum(string sahne)
    {
        su = new Oturum { harita = HaritaAdi(sahne), basla = Time.realtimeSinceStartup };
        oturumlar.Add(su); yuklemeBekle = 1.5f;   // yükleme sonrası ilk karelerin takılması ölçüme girmesin
    }

    bool Olcuyor => !OyunMenu.Acik && Time.timeScale > 0f && yuklemeBekle <= 0f;

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (dt <= 0f) return;
        yuklemeBekle -= dt;
        fpsYumusak = Mathf.Lerp(fpsYumusak, 1f / dt, 1f - Mathf.Exp(-dt * 4f));
        msYumusak = Mathf.Lerp(msYumusak, dt * 1000f, 1f - Mathf.Exp(-dt * 4f));

        // CPU / GPU kare süreleri (Player ayarlarında "Frame Timing Stats" açık; GPU süresi Metal/Vulkan/D3D'de gelir)
        FrameTimingManager.CaptureFrameTimings();
        if (FrameTimingManager.GetLatestTimings(1, zamanlama) > 0)
        {
            var z = zamanlama[0];
            cpuMs = Mathf.Lerp(cpuMs, (float)z.cpuMainThreadFrameTime, 0.1f);
            renderMs = Mathf.Lerp(renderMs, (float)z.cpuRenderThreadFrameTime, 0.1f);
            gpuVar = z.gpuFrameTime > 0.0001;
            if (gpuVar) gpuMs = Mathf.Lerp(gpuMs, (float)z.gpuFrameTime, 0.1f);
            if (Olcuyor && su != null)
            {
                su.cpuTop += z.cpuMainThreadFrameTime; su.renderTop += z.cpuRenderThreadFrameTime; su.zamanSay++;
                if (gpuVar) { su.gpuTop += z.gpuFrameTime; su.gpuSay++; su.bolumGpu += (float)z.gpuFrameTime; su.bolumGpuSay++; }
            }
        }

        if (Olcuyor && su != null)
        {
            su.kare.Add(dt * 1000f); su.bolumKare.Add(dt);
            su.bolumT += dt;
            if (su.bolumT >= 10f) BolumYaz();
        }

        var k = Keyboard.current;
        if (k != null && k.f3Key.wasPressedThisFrame) GrafikAyar.Gosterge++;

        kayitT += dt;
        if (kayitT > 60f) { kayitT = 0; Yaz(); }   // çökmeye karşı dakikada bir
    }

    void BolumYaz()
    {
        var ci = CultureInfo.InvariantCulture;
        float ort = su.bolumKare.Count / Mathf.Max(0.001f, su.bolumKare.Sum());
        float min = 1f / Mathf.Max(0.0001f, su.bolumKare.Max());
        var o = OyuncuHedef.Ornek ? OyuncuHedef.Ornek.transform : null;
        string konum = o ? string.Format(ci, "({0:F0}, {1:F0}, {2:F0}) yön {3:F0}°", o.position.x, o.position.y, o.position.z, o.eulerAngles.y) : "-";
        string gpu = su.bolumGpuSay > 0 ? string.Format(ci, "{0:F1}", su.bolumGpu / su.bolumGpuSay) : "-";
        int bot = Bot.Hepsi.Count(b => b && b.isActiveAndEnabled);
        su.bolum.Add(string.Format(ci, "  {0,6:F0} sn  FPS ort {1,5:F0}  en düşük {2,5:F0}  GPU {3,5} ms  bot {4,2}  {5}", Time.realtimeSinceStartup - su.basla, ort, min, gpu, bot, konum));
        su.bolumT = 0; su.bolumKare.Clear(); su.bolumGpu = 0; su.bolumGpuSay = 0;
    }

    void OnApplicationQuit() => Yaz();
    void OnApplicationPause(bool p) { if (p) Yaz(); }

    /// <summary>Kaydı diske yazar (dakikada bir, çıkışta ve menüden istenince).</summary>
    public void Yaz()
    {
        try { File.WriteAllText(dosya, Rapor()); }
        catch (System.Exception e) { Debug.LogWarning("Performans kaydı yazılamadı: " + e.Message); }
    }

    static float Yuzdelik(List<float> sirali, float p) => sirali.Count == 0 ? 0 : sirali[Mathf.Clamp((int)(sirali.Count * p), 0, sirali.Count - 1)];

    public string Rapor()
    {
        var ci = CultureInfo.InvariantCulture; var s = new StringBuilder();
        s.AppendLine("SAHA KAYDI · performans kaydı");
        s.AppendLine($"Sürüm {Application.version} · {System.DateTime.Now:yyyy-MM-dd HH:mm}");
        s.AppendLine();
        s.AppendLine("DONANIM");
        s.AppendLine($"  Cihaz      : {SystemInfo.deviceModel}");
        s.AppendLine($"  İşlemci    : {SystemInfo.processorType} · {SystemInfo.processorCount} çekirdek");
        s.AppendLine($"  Bellek     : {SystemInfo.systemMemorySize} MB");
        s.AppendLine($"  Ekran kartı: {SystemInfo.graphicsDeviceName} · {SystemInfo.graphicsMemorySize} MB · {SystemInfo.graphicsDeviceType}");
        s.AppendLine($"  İşletim s. : {SystemInfo.operatingSystem}");
        s.AppendLine();
        s.AppendLine("EKRAN VE AYARLAR");
        s.AppendLine(string.Format(ci, "  Ekran      : {0}×{1} · {2:F0} Hz · {3}", Screen.width, Screen.height, Screen.currentResolution.refreshRateRatio.value, Screen.fullScreenMode));
        s.AppendLine(string.Format(ci, "  Ön ayar    : {0} · iç çözünürlük %{1:F0} ({2}×{3}) · kalite varlığı {4}", GrafikAyar.ON_AYAR[GrafikAyar.OnAyar], GrafikAyar.Olcek * 100f,
            Mathf.RoundToInt(Screen.width * GrafikAyar.Olcek), Mathf.RoundToInt(Screen.height * GrafikAyar.Olcek), QualitySettings.names[QualitySettings.GetQualityLevel()]));
        s.AppendLine($"  Eşitleme   : dikey eşitleme {(GrafikAyar.DikeyEsitleme ? "açık" : "kapalı")} · FPS sınırı {(GrafikAyar.FPS_SINIR[GrafikAyar.FpsSinirI] == 0 ? "yok" : GrafikAyar.FPS_SINIR[GrafikAyar.FpsSinirI].ToString())}");
        s.AppendLine(string.Format(ci, "  Diğer      : hareket bulanıklığı {0:F2} · görüş açısı {1:F0}° · bellek {2}", PlayerPrefs.GetFloat("bulaniklik", 0f), PlayerPrefs.GetFloat("fov", 72f), bellek.Metin()));
        foreach (var o in oturumlar)
        {
            if (o.kare.Count < 30) continue;
            var sirali = new List<float>(o.kare); sirali.Sort();
            float toplam = o.kare.Sum(), ort = 1000f * o.kare.Count / toplam;
            float medyan = 1000f / Yuzdelik(sirali, 0.5f), d1 = 1000f / Yuzdelik(sirali, 0.99f), d01 = 1000f / Yuzdelik(sirali, 0.999f);
            int takilma = o.kare.Count(x => x > 50f), buyuk = o.kare.Count(x => x > 100f);
            s.AppendLine();
            s.AppendLine($"HARİTA: {o.harita}  ({toplam / 1000f:F0} sn oyun, {o.kare.Count} kare)");
            s.AppendLine(string.Format(ci, "  FPS        : ortalama {0:F1} · medyan {1:F1} · %1 düşük {2:F1} · %0,1 düşük {3:F1}", ort, medyan, d1, d01));
            s.AppendLine(string.Format(ci, "  Kare süresi: ortalama {0:F1} ms · en uzun {1:F0} ms · takılma (>50 ms) {2} · büyük takılma (>100 ms) {3}", toplam / o.kare.Count, sirali[sirali.Count - 1], takilma, buyuk));
            if (o.zamanSay > 0)
            {
                double cpu = o.cpuTop / o.zamanSay, rnd = o.renderTop / o.zamanSay, gpu = o.gpuSay > 0 ? o.gpuTop / o.gpuSay : -1;
                string darbogaz = gpu < 0 ? "GPU süresi alınamadı" : (gpu > cpu && gpu > rnd ? "GPU (ekran kartı) — çözünürlük ölçeğini ya da ön ayarı düşürmek en çok kazandırır" : "CPU (işlemci) — botlar/fizik/çizim çağrıları");
                s.AppendLine(string.Format(ci, "  CPU / GPU  : ana iş parçacığı {0:F1} ms · çizim iş parçacığı {1:F1} ms · GPU {2} ms → darboğaz: {3}", cpu, rnd, gpu < 0 ? "-" : gpu.ToString("F1", ci), darbogaz));
            }
            int n = o.kare.Count; float Oran(System.Func<float, bool> f) => 100f * o.kare.Count(f) / n;
            s.AppendLine(string.Format(ci, "  Dağılım    : <30 FPS %{0:F1} · 30–45 %{1:F1} · 45–60 %{2:F1} · 60–90 %{3:F1} · 90+ %{4:F1}",
                Oran(x => x > 33.3f), Oran(x => x <= 33.3f && x > 22.2f), Oran(x => x <= 22.2f && x > 16.7f), Oran(x => x <= 16.7f && x > 11.1f), Oran(x => x <= 11.1f)));
            if (o.bolum.Count > 0) { s.AppendLine("  Bölümler (10 sn):"); foreach (var b in o.bolum) s.AppendLine(b); }
        }
        return s.ToString();
    }

    void OnGUI()
    {
        int g = GrafikAyar.Gosterge; if (g == 0) return;
        float h = Screen.height;
        if (stil == null)
        {
            stil = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(h / 52f), fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft, richText = true };
            stil.normal.textColor = Color.white;
            stilK = new GUIStyle(stil) { fontSize = Mathf.RoundToInt(h / 70f), fontStyle = FontStyle.Normal };
        }
        string renk = fpsYumusak >= 55 ? "#9BE58A" : (fpsYumusak >= 35 ? "#F2D16B" : "#F27A6B");
        var r = new Rect(10, 8, h * 0.62f, g == 1 ? h * 0.04f : h * 0.17f);
        GUI.color = new Color(0, 0, 0, 0.45f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
        GUI.Label(new Rect(r.x + 8, r.y + 2, r.width, h * 0.04f), $"<color={renk}>{fpsYumusak:F0} FPS</color>  {msYumusak:F1} ms", stil);
        if (g < 2) return;
        string darbogaz = !gpuVar ? "" : (gpuMs > cpuMs && gpuMs > renderMs ? "  →  GPU sınırlı" : "  →  CPU sınırlı");
        var dr = DynamicResolutionHandler.instance;
        float olc = dr != null ? dr.GetCurrentScale() : 1f;
        string m = $"CPU {cpuMs:F1} ms · çizim {renderMs:F1} ms · GPU {(gpuVar ? gpuMs.ToString("F1") : "-")} ms{darbogaz}\n" +
                   $"{Screen.width}×{Screen.height} · iç %{olc * 100f:F0} · {GrafikAyar.ON_AYAR[GrafikAyar.OnAyar]} · bot {Bot.Hepsi.Count}\n" +
                   $"{SystemInfo.graphicsDeviceName}\nF3: gösterge · kayıt: {Path.GetFileName(dosya)}";
        GUI.Label(new Rect(r.x + 8, r.y + h * 0.04f, r.width - 12, r.height), m, stilK);
    }

    /// <summary>Bellek sayaçları (yayın derlemesinde de çalışan "System Used Memory").</summary>
    class ProfilerRecorderSar
    {
        Unity.Profiling.ProfilerRecorder sistem;
        public ProfilerRecorderSar() { try { sistem = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "System Used Memory"); } catch { } }
        public string Metin() => sistem.Valid && sistem.CurrentValue > 0 ? $"{sistem.CurrentValue / (1024 * 1024)} MB kullanımda" : "-";
    }
}
