using System.IO;
using System.Linq;
using UnityEngine;

// Otomatik oyun testi: "-ototest [taraf] [sure] [klasor]" ile açılırsa maçı kendiliğinden başlatır,
// belirli aralıklarla ekran görüntüsü alır, yaşayan sayılarını günlüğe yazar ve süre dolunca çıkar.
[DefaultExecutionOrder(-200)]
public class OtoTest : MonoBehaviour
{
    float sure = 60, aralik = 4, t, sonrakiCek = 3, sonrakiLog; string klasor = "ototest"; int kare;
    bool aktif;

    void Awake()
    {
        var a = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(a, "-ototest"); if (i < 0) { enabled = false; return; }
        aktif = true;
        if (a.Length > i + 1 && int.TryParse(a[i + 1], out var tr)) OyunMenu.SecilenTaraf = tr;
        if (a.Length > i + 2 && float.TryParse(a[i + 2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var s)) sure = s;
        if (a.Length > i + 3) klasor = a[i + 3];
        Directory.CreateDirectory(klasor);
        OyunMenu.MacSuruyor = true;
        Time.maximumDeltaTime = 0.2f;   // yazılımsal GPU'da kare başına en çok 0,2 sn oyun zamanı
        Debug.Log($"OTOTEST basladi taraf={OyunMenu.SecilenTaraf} sure={sure}");
    }

    void Update()
    {
        if (!aktif) return;
        t = Time.timeSinceLevelLoad;     // oyun zamanı (yavaş makinede de aynı akış)
        if (t >= sonrakiCek) { sonrakiCek += aralik; ScreenCapture.CaptureScreenshot(Path.Combine(klasor, $"kare_{kare++:000}.png")); }
        if (t >= sonrakiLog)
        {
            sonrakiLog += 2f;
            var m = TakimMaci.Ornek;
            if (m) Debug.Log($"OTOTEST t={t:F0} fps={1f / Mathf.Max(Time.unscaledDeltaTime, 1e-4f):F1} oh={m.takim0.Count(x => x && x.gameObject.activeInHierarchy && !x.Olu)} sg={m.takim1.Count(x => x && x.gameObject.activeInHierarchy && !x.Olu)} oyuncuOlu={(OyuncuHedef.Ornek && OyuncuHedef.Ornek.Olu)} " +
                string.Join(" ", Bot.Hepsi.Take(3).Select(b => $"{b.name}:{b.transform.position.x:F1},{b.transform.position.z:F1}")));
        }
        if (t >= sure) { Debug.Log("OTOTEST bitti"); Application.Quit(); }
    }
}
