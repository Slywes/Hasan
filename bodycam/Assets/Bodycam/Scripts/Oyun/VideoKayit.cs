using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Tanıtım videosu kaydı (yalnız editör testi: PlayerPrefs "videokayit"=1).
// Sanal klavye/fare oyunun kendi kontrollerini sürer: rota boyunca yürür, merdivenden iner, düşman görünce nişan alıp ateş eder.
// Oyun zamanı sabit adımla ilerler (Time.captureFramerate): yazılımsal GPU yavaş olsa da video akıcı çıkar.
// Her kare Logs/video/kare_00000.jpg; sesler olay listesi olarak Logs/video/olaylar.txt (sonra Araclar/video_ses.py miksajlar).
public class VideoKayit : MonoBehaviour
{
    public static bool Aktif; public static float Zaman;
    static readonly StringBuilder olaylar = new StringBuilder();
    const int FPS = 24, W = 1280, H = 720;
    const string KL = "Logs/video";

    Keyboard kb; Mouse ms; RenderTexture rt; Texture2D tex; int kare;
    int hedefI; float bekle; bool sol; float atesSure;
    Asker dusman; float taramaT;

    // rota: (konum, bu noktada bekleme sn) — batı doğma → merdiven → peron → vagon önü → doğu merdiven dibi
    static readonly (Vector3 p, float bekle)[] ROTA = {
        (new Vector3(-28.8f, 0, 0.1f), 0), (new Vector3(-27.4f, 0, 0f), 0), (new Vector3(-26.2f, 0, 0f), 0),
        (new Vector3(-16.5f, -6f, 0f), 0), (new Vector3(-14.5f, -6f, 1.8f), 0.6f), (new Vector3(-8f, -6f, 2.6f), 0),
        (new Vector3(-2f, -6f, 3.4f), 1.2f), (new Vector3(5f, -6f, 2.4f), 0), (new Vector3(11f, -6f, 1.5f), 0), (new Vector3(14.5f, -6f, 0f), 0),
    };

    public static void Olay(string tur, AudioClip c, float ses, float perde, Vector3? p)
    {
        if (!Aktif || !c) return;
        var ci = CultureInfo.InvariantCulture;
        olaylar.Append(string.Format(ci, "S|{0:F4}|{1}|{2}|{3:F3}|{4:F3}|{5}\n", Zaman, tur, c.name, ses, perde,
            p.HasValue ? string.Format(ci, "{0:F2},{1:F2},{2:F2}", p.Value.x, p.Value.y, p.Value.z) : "-"));
    }

    void Awake()
    {
        if (PlayerPrefs.GetInt("videokayit", 0) != 1) { enabled = false; return; }
        PlayerPrefs.DeleteKey("videokayit"); PlayerPrefs.Save();
        Aktif = true; Zaman = 0; olaylar.Clear();
        if (Directory.Exists(KL)) Directory.Delete(KL, true);
        Directory.CreateDirectory(KL);
        Time.captureFramerate = FPS;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        kb = InputSystem.AddDevice<Keyboard>("VideoKlavye"); ms = InputSystem.AddDevice<Mouse>("VideoFare");
        kb.MakeCurrent(); ms.MakeCurrent();
        rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32); tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        Debug.Log("VIDEO kayıt başladı");
    }

    IEnumerator Start()
    {
        yield return null;
        var can = FindFirstObjectByType<OyuncuCan>(); if (can) can.YenidenDog(9999f);   // tanıtım: oyuncu ölmez
        var s = OyunSes.Ornek;
        if (s) olaylar.Append($"L|{(s.ortam ? s.ortam.name : "-")}|{(s.ortamYeralti ? s.ortamYeralti.name : "-")}|{(s.ortamSehir ? s.ortamSehir.name : "-")}\n");
        hazir = true;
    }

    bool hazir;
    void LateUpdate() { if (hazir) Yaz(); }   // toplu modda WaitForEndOfFrame tetiklenmiyor: kare sonunda elle çiz
    void OnDestroy() { Kapat(); }
    void OnApplicationQuit() { Kapat(); }
    bool kapandi;
    void Kapat()
    {
        if (!Aktif || kapandi) return; kapandi = true;
        File.WriteAllText(Path.Combine(KL, "olaylar.txt"), olaylar.ToString());
        Debug.Log($"VIDEO bitti kare={kare}");
    }

    Transform Oyuncu => OyuncuHedef.Ornek ? OyuncuHedef.Ornek.transform : null;

    void Update()
    {
        Zaman += Time.deltaTime;
        var o = Oyuncu; if (!o) return;
        var kam = Camera.main ? Camera.main.transform : o;
        var ci = CultureInfo.InvariantCulture;
        float yo = Mathf.InverseLerp(-1.2f, -4.8f, o.position.y);
        olaylar.Append(string.Format(ci, "F|{0:F4}|{1:F2}|{2:F2}|{3:F2}|{4:F1}|{5:F3}\n", Zaman, o.position.x, o.position.y, o.position.z, kam.eulerAngles.y, yo));

        // düşman taraması (görüş hattı açık, 32 m içinde, önümüzde)
        taramaT -= Time.deltaTime;
        if (taramaT <= 0)
        {
            taramaT = 0.25f; dusman = null; float enIyi = 1e9f;
            foreach (var a in FindObjectsByType<Asker>(FindObjectsSortMode.None))
            {
                if (a.Olu || a.takim == 0 || !a.gameObject.activeInHierarchy) continue;
                var hedef = a.transform.position + Vector3.up * 1.3f; var yon = hedef - kam.position; float m = yon.magnitude;
                if (m > 32f || Vector3.Angle(kam.forward, yon) > 70f) continue;
                if (Physics.Raycast(kam.position, yon / m, out var h, m, ~0, QueryTriggerInteraction.Ignore) && !h.collider.transform.IsChildOf(a.transform)) continue;
                if (m < enIyi) { enIyi = m; dusman = a; }
            }
        }

        Key[] tuslar = new Key[0]; bool sag = false; Vector2 fare = Vector2.zero; sol = false;
        float hedefYaw, hedefEgim = 2f;
        if (dusman)
        {   // çatışma: dur, nişan al, hedefe dönünce ateş
            var hp = dusman.transform.position + Vector3.up * 1.25f; var yon = hp - kam.position;
            hedefYaw = Mathf.Atan2(yon.x, yon.z) * Mathf.Rad2Deg; hedefEgim = -Mathf.Atan2(yon.y, new Vector2(yon.x, yon.z).magnitude) * Mathf.Rad2Deg;
            sag = true;
            float hata = Mathf.Abs(Mathf.DeltaAngle(kam.eulerAngles.y, hedefYaw)) + Mathf.Abs(Mathf.DeltaAngle(kam.eulerAngles.x, hedefEgim));
            atesSure = hata < 3.5f ? atesSure + Time.deltaTime : 0f;
            if (atesSure > 0.25f) sol = (kare / 3) % 4 != 3;   // kısa seriler
        }
        else
        {
            atesSure = 0;
            var r = ROTA[Mathf.Min(hedefI, ROTA.Length - 1)];
            var fark = r.p - o.position; fark.y = 0;
            hedefYaw = Mathf.Atan2(fark.x, fark.z) * Mathf.Rad2Deg;
            bool merdiven = o.position.y < -0.2f && o.position.y > -5.7f;
            hedefEgim = merdiven ? 12f : 3f;
            if (hedefI >= ROTA.Length) { hedefYaw = o.eulerAngles.y + Mathf.Sin(Zaman * 0.6f) * 40f; }   // rota bitti: etrafı tara
            else if (fark.magnitude < 0.7f)
            {
                bekle += Time.deltaTime;
                if (r.bekle > 0 && bekle < r.bekle) hedefYaw = o.eulerAngles.y + 35f;   // durup yana bak (vagon, turnike)
                else { hedefI++; bekle = 0; }
            }
            else if (Mathf.Abs(Mathf.DeltaAngle(o.eulerAngles.y, hedefYaw)) < 50f) tuslar = new[] { Key.W };
        }
        // fareyle dön: hatanın bir kısmı kadar (1° ≈ 11 birim fare hareketi)
        float hy = Mathf.DeltaAngle(kam.eulerAngles.y, hedefYaw), he = Mathf.DeltaAngle(kam.eulerAngles.x, hedefEgim);
        float kazanc = dusman ? 0.32f : 0.18f;
        fare = new Vector2(Mathf.Clamp(hy * 11f * kazanc, -70f, 70f), Mathf.Clamp(-he * 11f * kazanc, -50f, 50f));

        var ks = new KeyboardState(tuslar);
        InputSystem.QueueStateEvent(kb, ks);
        var mstate = new MouseState { delta = fare }.WithButton(MouseButton.Right, sag).WithButton(MouseButton.Left, sol);
        InputSystem.QueueStateEvent(ms, mstate);
    }

    void Yaz()
    {
        var k = Camera.main; if (!k) return;
        var eski = k.targetTexture; k.targetTexture = rt; k.Render(); k.targetTexture = eski;
        var on = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = on;
        File.WriteAllBytes(Path.Combine(KL, $"kare_{kare:00000}.jpg"), tex.EncodeToJPG(92));
        kare++;
        if (kare % 48 == 0) { Debug.Log($"VIDEO kare={kare} t={Zaman:F1}"); File.WriteAllText(Path.Combine(KL, "olaylar.txt"), olaylar.ToString()); }
    }
}
