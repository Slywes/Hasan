using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// VANTA ölüm ekranı (hikâye bölümleri): oyuncu ölünce ağır çekim (1,6 sn) → kamera yere düşer, görüntü kararır ve solar →
/// ortada "VURULDUN", altında hikâyeden bir söz; seçenekler: SON KONTROL NOKTASI (yükleme ekranı yok, hızlı) · BÖLÜMÜ YENİDEN BAŞLAT · ANA MENÜ.
/// Klavye (W/S, Enter), fare, kumanda. OyuncuCan.Ol çağırır (takım maçı dışında, VantaHUD olan sahnelerde).
/// </summary>
public class VantaOlum : MonoBehaviour
{
    public static bool Acik { get; private set; }
    float t; int sec; string soz; bool secildi; Transform kam; Vector3 kamBas; Quaternion kamRot; float kamDus;
    static readonly string[] SOZ_TR = { "\"Kimse kahraman olmuyor bugün.\"", "\"Ben ne görürsem, sen de onu görüyorsun.\"", "\"Gireriz, alırız, çıkarız.\"", "\"Benimle kal, Deniz.\"", "\"Saatin durdu. Sen durmadın.\"" };
    static readonly string[] SOZ_EN = { "\"Nobody's a hero today.\"", "\"What I see, you see.\"", "\"In, grab, out.\"", "\"Stay with me, Deniz.\"", "\"Your clock stopped. You didn't.\"" };

    public static void Goster()
    {
        if (Acik) return;
        new GameObject("VantaOlum").AddComponent<VantaOlum>();
    }

    void Start()
    {
        Acik = true; int i = Random.Range(0, SOZ_TR.Length); soz = Dil.En ? SOZ_EN[i] : SOZ_TR[i];
        sec = VantaKayit.Var ? 0 : 1;
        var c = Camera.main; if (c) { kam = c.transform; kamBas = kam.localPosition; kamRot = kam.localRotation; kamDus = 1.2f + Random.Range(0f, 0.25f); }
        Time.timeScale = 0.3f; Time.fixedDeltaTime = 0.02f * 0.3f;
    }

    void OnDestroy() { Acik = false; Time.timeScale = 1f; Time.fixedDeltaTime = 0.02f; }

    void Update()
    {
        float dt = Time.unscaledDeltaTime; t += dt;
        if (t > 1.6f && Time.timeScale < 1f) { Time.timeScale = 0f; }                 // ağır çekim biter, dünya donar
        // kamera yere çöker ve yana yatar (gövde düşüşü)
        if (kam && t < 1.6f)
        {
            float e = VantaEkran.Yumusak(t / 1.4f);
            kam.localPosition = kamBas + Vector3.down * kamDus * e;
            kam.localRotation = kamRot * Quaternion.Euler(-12f * e, 0f, 62f * e);
        }
        if (t > 1.6f) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        if (t < 2.6f || secildi) return;
        var k = Keyboard.current; var g = Gamepad.current;
        bool yuk = (k != null && (k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame)) || (g != null && g.dpad.up.wasPressedThisFrame);
        bool asg = (k != null && (k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame)) || (g != null && g.dpad.down.wasPressedThisFrame);
        bool tamam = (k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.rKey.wasPressedThisFrame)) || (g != null && g.buttonSouth.wasPressedThisFrame);
        int y = (asg ? 1 : 0) - (yuk ? 1 : 0);
        if (y != 0) { do sec = (sec + y + 3) % 3; while (sec == 0 && !VantaKayit.Var); }
        if (tamam) Sec(sec);
    }

    string[] Maddeler => new[] { Dil.D("SON KONTROL NOKTASI", "LAST CHECKPOINT"), Dil.D("BÖLÜMÜ YENİDEN BAŞLAT", "RESTART CHAPTER"), Dil.D("ANA MENÜ", "MAIN MENU") };

    void Sec(int i)
    {
        secildi = true; Time.timeScale = 1f; Time.fixedDeltaTime = 0.02f;
        string sahne = SceneManager.GetActiveScene().name;
        switch (i)
        {
            case 0:
                var v = VantaKayit.Oku();
                if (v != null && v.sahne == sahne) VantaKayit.Yuklenecek = v;               // aynı sahne: kontrol noktasından
                SceneManager.LoadScene(sahne); break;                                       // hızlı: yükleme ekranı yok
            case 1: VantaKayit.Yuklenecek = null; SceneManager.LoadScene(sahne); break;
            default: SceneManager.LoadScene(0); break;
        }
    }

    void OnGUI()
    {
        GUI.depth = -50;
        float kar = Mathf.Clamp01((t - 0.3f) / 1.8f);
        VantaEkran.Kutu(new Rect(-2, -2, Screen.width + 4, Screen.height + 4), new Color(0.06f, 0.0f, 0.005f, kar * 0.55f));   // önce koyu kırmızı
        VantaEkran.Siyah(Mathf.Clamp01((t - 1.2f) / 1.4f) * 0.82f);                                                           // sonra siyaha
        float a = VantaEkran.Yumusak((t - 1.7f) / 0.9f); if (a <= 0) return;
        VantaEkran.Metin(VantaEkran.R(0, 330, 1920, 40), (string.IsNullOrEmpty(VantaHUD.BolumNo) ? "" : VantaHUD.BolumNo + "  ·  " + VantaHUD.BolumAd), VantaEkran.Yazi.Orta, 16,
            new Color(VantaEkran.SOLUK.r, VantaEkran.SOLUK.g, VantaEkran.SOLUK.b, a * 0.8f), TextAnchor.MiddleCenter);
        VantaEkran.Metin(VantaEkran.R(0, 370, 1920, 110), Dil.D("VURULDUN", "YOU WERE KILLED"), VantaEkran.Yazi.Cinzel, 78,
            new Color(VantaEkran.BEYAZ.r, VantaEkran.BEYAZ.g, VantaEkran.BEYAZ.b, a), TextAnchor.MiddleCenter);
        float cz = 120 * a; var kr = VantaEkran.KIRMIZI; kr.a = a;
        VantaEkran.Kutu(VantaEkran.R(960 - 14 - cz, 492, cz, 2), kr); VantaEkran.Kutu(VantaEkran.R(960 + 14, 492, cz, 2), kr); VantaEkran.Kutu(VantaEkran.R(956, 489, 8, 8), kr);
        float a2 = VantaEkran.Yumusak((t - 2.2f) / 0.8f);
        VantaEkran.Metin(VantaEkran.R(0, 515, 1920, 40), soz, VantaEkran.Yazi.Ince, 21, new Color(0.72f, 0.69f, 0.65f, a2), TextAnchor.MiddleCenter);
        var m = Maddeler; var fare = Event.current.mousePosition;
        for (int i = 0; i < m.Length; i++)
        {
            float ta = VantaEkran.Yumusak((t - 2.6f - i * 0.12f) / 0.4f); if (ta <= 0) continue;
            bool pasif = i == 0 && !VantaKayit.Var, s = i == sec;
            var r = VantaEkran.R(660, 620 + i * 58, 600, 46);
            if (!secildi && !pasif && t > 2.6f && r.Contains(fare))
            {
                if (Event.current.type == EventType.MouseMove) sec = i;
                if (Event.current.type == EventType.MouseDown && Event.current.button == 0) { sec = i; Sec(i); Event.current.Use(); }
            }
            var c = pasif ? VantaEkran.KOYU : s ? VantaEkran.BEYAZ : VantaEkran.SOLUK; c.a = ta * (pasif ? 0.5f : 1f);
            VantaEkran.Metin(r, m[i], VantaEkran.Yazi.Cinzel, s ? 26 : 22, c, TextAnchor.MiddleCenter);
            if (s && !pasif)
            {
                float tw = VantaEkran.Genislik(m[i], VantaEkran.Yazi.Cinzel, 26), u = VantaEkran.U;
                VantaEkran.Kutu(new Rect(r.center.x - tw / 2 - 40 * u, r.center.y, 26 * u, 2 * u), VantaEkran.KIRMIZI);
                VantaEkran.Kutu(new Rect(r.center.x + tw / 2 + 14 * u, r.center.y, 26 * u, 2 * u), VantaEkran.KIRMIZI);
            }
        }
        if (secildi) VantaEkran.Siyah(1f);
    }
}
