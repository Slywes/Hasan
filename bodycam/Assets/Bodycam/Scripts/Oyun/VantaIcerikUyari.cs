using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Ağır içerik uyarısı (sorgu / işkence sahnelerinden önce, oturumda bir kez): "DEVAM ET" ya da "SAHNEYİ KARART".
/// Karartılırsa sahne yalnız ses (+ altyazı) ile ilerler. Ayarlar › Arayüz › İçerik uyarıları ile kapatılabilir (PlayerPrefs "icerik_uyari").
/// </summary>
public class VantaIcerikUyari : MonoBehaviour
{
    public static bool Acik { get => PlayerPrefs.GetInt("icerik_uyari", 1) == 1; set => PlayerPrefs.SetInt("icerik_uyari", value ? 1 : 0); }
    Action<bool> bitince; int sec; float t, cik = -1f; readonly Rect[] kutu = new Rect[2];

    /// <summary>Uyarıyı gösterir; bitince(karart) çağrılır. Uyarılar kapalıysa hemen bitince(false).</summary>
    public static void Goster(Action<bool> bitince)
    {
        if (!Acik) { bitince(false); return; }
        var g = new GameObject("VantaIcerikUyari"); g.AddComponent<VantaIcerikUyari>().bitince = bitince;
        BodycamKontrol.Duraklatildi = true; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
    }

    void Update()
    {
        t += Time.unscaledDeltaTime;
        if (cik >= 0f) { cik += Time.unscaledDeltaTime; if (cik > 0.5f) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; var b = bitince; Destroy(gameObject); b?.Invoke(sec == 1); } return; }
        if (t < 0.8f) return;
        var k = Keyboard.current; var m = Mouse.current;
        if (k != null)
        {
            if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) sec = 1 - sec;
            if (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) cik = 0f;
        }
        if (m != null)
        {
            var p = m.position.ReadValue(); p.y = Screen.height - p.y;
            for (int i = 0; i < 2; i++) if (kutu[i].Contains(p)) { sec = i; if (m.leftButton.wasPressedThisFrame) cik = 0f; }
        }
    }

    void OnGUI()
    {
        GUI.depth = -150;
        float a = Mathf.Min(VantaEkran.Yumusak(t / 0.6f), cik >= 0 ? 1f - cik / 0.5f : 1f);
        VantaEkran.Siyah(1f);
        VantaEkran.Orta(330, Dil.D("İÇERİK UYARISI", "CONTENT WARNING"), VantaEkran.Yazi.Cinzel, 34, A(VantaEkran.BEYAZ, a));
        VantaEkran.Kutu(VantaEkran.R(900, 395, 120, 2), A(VantaEkran.KIRMIZI, a));
        VantaEkran.Metin(VantaEkran.R(480, 440, 960, 200), Dil.D(
            "Bu bölüm sorgu, işkence ve ağır psikolojik baskı içeren sahneler barındırır. Sahne hikâyenin bir parçasıdır ve atlanamaz; ancak dilerseniz görüntüler kararartılarak yalnızca ses ve altyazı ile ilerleyebilir.",
            "This chapter contains scenes of interrogation, torture and severe psychological abuse. The scene is part of the story and cannot be skipped; if you prefer, the picture can be blacked out so it plays with audio and subtitles only."),
            VantaEkran.Yazi.Ince, 24, A(VantaEkran.KREM, a), TextAnchor.UpperLeft, true);
        string[] m = { Dil.D("DEVAM ET", "CONTINUE"), Dil.D("SAHNEYİ KARART", "BLACK OUT SCENE") };
        for (int i = 0; i < 2; i++)
        {
            kutu[i] = VantaEkran.R(540 + i * 440, 650, 400, 56);
            var o = GUI.color; GUI.color = new Color(1, 1, 1, a); VantaEkran.Secili(kutu[i], m[i], VantaEkran.Yazi.Cinzel, i == sec ? 28 : 24, i == sec); GUI.color = o;
        }
        VantaEkran.Orta(1080 - 110, Dil.D("Bu uyarı Ayarlar › Arayüz › İçerik uyarıları ile kapatılabilir.", "This warning can be turned off in Settings › Interface › Content warnings."), VantaEkran.Yazi.Orta, 16, A(VantaEkran.KOYU, a));
    }

    static Color A(Color c, float a) { c.a *= a; return c; }
}
