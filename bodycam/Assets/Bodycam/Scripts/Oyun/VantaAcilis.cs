using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

/// <summary>
/// Oyun açılışı (oturum başına bir kez, yalnız oyuncu sürümünde; düzenleyicide PlayerPrefs "acilis_test"=1 ile):
/// Terion intro (video) → Uyarı 1 (lisans · haklar · yapay zekâ notu) → Uyarı 2 (kurgu · 16+ · ışığa duyarlılık · kopya; kayıt/yükleme simgeleri)
/// → kulaklık önerisi → yalnız ilk açılışta 4 adımlı sihirbaz (dil, parlaklık, altyazılar, zorluk) → oyun.
/// Uyarılar 1,5 sn sonra bir tuşla geçilebilir. Bitince <see cref="Bitti"/> olayı çalışır.
/// </summary>
public class VantaAcilis : MonoBehaviour
{
    public static bool Acik { get; private set; }
    public static System.Action Bitti;
    static bool oynadi;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Baslat()
    {
        if (oynadi) return;
#if UNITY_EDITOR
        if (PlayerPrefs.GetInt("acilis_test", 0) != 1) return;
#endif
        if (PrologTest.Calisiyor || Application.isBatchMode) return;
        oynadi = true;
        var g = new GameObject("VantaAcilis"); DontDestroyOnLoad(g); g.AddComponent<VantaAcilis>();
    }

    static readonly string[] U1 = {
        "Bu yazılımın kullanımı, oyunla birlikte sunulan Son Kullanıcı Lisans Sözleşmesi'ne (EULA) tabidir. Oyunu yükleyerek, kopyalayarak veya oynayarak bu sözleşmenin tüm koşullarını kabul etmiş sayılırsınız. Sözleşmenin, davranış kurallarının veya diğer politikaların ihlali; oyuna, güncellemelere ya da çevrim içi hizmetlere erişimin kısıtlanmasına veya tamamen sonlandırılmasına yol açabilir.",
        "© 2026 Terion Interactive. VANTA, VANTA logosu, Terion Interactive adı ve logosu Terion Interactive'in ticari markalarıdır. Bu yazılım Unity® oyun motoru kullanılarak geliştirilmiştir; Unity, Unity Technologies'in tescilli ticari markasıdır. Oyunda kullanılan bazı üç boyutlu modeller, dokular, yazı tipleri, müzik ve ses efektleri Creative Commons (CC BY, CC0) ve benzeri lisanslar altında üçüncü taraflarca sağlanmıştır. Eser sahiplerinin tam listesi ve lisans bilgileri Ana Menü › Emeği Geçenler bölümünde yer almaktadır. Diğer tüm markalar ve ticari unvanlar ilgili sahiplerine aittir. Tüm hakları saklıdır.",
        "Bu oyundaki bazı karakter seslendirmeleri, ses efektleri ve görsel içerikler yapay zekâ araçları yardımıyla üretilmiş ve ekibimiz tarafından düzenlenmiştir.",
        "İndirilebilir içerikler, güncellemeler ve bazı ek özellikler internet bağlantısı gerektirebilir; tüm kullanıcılar için erişilebilir olmayabilir ve önceden bildirilerek değiştirilebilir veya sonlandırılabilir." };
    static readonly string[] U1_EN = {
        "Use of this software is subject to the End User License Agreement (EULA) supplied with the game. By installing, copying or playing the game you agree to all of its terms. Violation of the agreement, code of conduct or other policies may result in restriction or termination of access to the game, its updates or online services.",
        "© 2026 Terion Interactive. VANTA, the VANTA logo, the Terion Interactive name and logo are trademarks of Terion Interactive. This software was developed with the Unity® engine; Unity is a registered trademark of Unity Technologies. Some 3D models, textures, fonts, music and sound effects used in the game are provided by third parties under Creative Commons (CC BY, CC0) and similar licenses. The full list of authors and license details can be found in Main Menu › Credits. All other marks and trade names are the property of their respective owners. All rights reserved.",
        "Some character voices, sound effects and visual content in this game were produced with the help of AI tools and edited by our team.",
        "Downloadable content, updates and some additional features may require an internet connection, may not be available to all users, and may be changed or discontinued with prior notice." };
    static readonly string[] U2 = {
        "Bu video oyununun içeriği tamamen kurgudur. Oyunda yer alan olaylar, kişiler, askerî ve siyasi kurumlar, yerleşim yerleri ve operasyonlar hayal ürünüdür; gerçek kişi, kurum veya olaylarla herhangi bir benzerlik tamamen tesadüfidir. Oyunun yapımcıları ve yayıncıları, oyunda tasvir edilen hiçbir davranışı onaylamaz, desteklemez veya teşvik etmez.",
        "VANTA; yoğun şiddet, silahlı çatışma, kan, sorgu ve psikolojik baskı sahneleri ile ağır dil içerir. 16 yaş ve üzeri oyuncular için uygundur.",
        "Işığa duyarlılık uyarısı: Çok az sayıda kişi, daha önce hiç yaşamamış olsa bile, video oyunlarındaki yanıp sönen ışıklara, desenlere veya patlamalara maruz kaldığında nöbet geçirebilir. Oynarken baş dönmesi, görme bozukluğu, göz veya kas seğirmesi, bilinç kaybı ya da istemsiz hareketler yaşarsanız oyunu hemen bırakın ve bir doktora başvurun.",
        "İzinsiz kopyalama, tersine mühendislik, yeniden dağıtım, kamuya açık gösterim, kiralama, ücret karşılığı oynatma veya kopya korumasının aşılması kesinlikle yasaktır." };
    static readonly string[] U2_EN = {
        "The content of this video game is entirely fictional. The events, characters, military and political organisations, settlements and operations depicted are products of imagination; any resemblance to actual persons, organisations or events is purely coincidental. The makers and publishers of this game do not endorse, support or encourage any conduct depicted in it.",
        "VANTA contains intense violence, armed combat, blood, interrogation and psychological abuse, and strong language. Suitable for players aged 16 and over.",
        "Photosensitivity warning: A very small number of people may experience seizures when exposed to flashing lights, patterns or explosions in video games, even with no prior history. If you experience dizziness, altered vision, eye or muscle twitches, loss of awareness or involuntary movements while playing, stop immediately and consult a doctor.",
        "Unauthorised copying, reverse engineering, redistribution, public performance, rental, pay for play or circumvention of copy protection is strictly prohibited." };

    int ekran;          // 0 video, 1 uyarı1, 2 uyarı2, 3 kulaklık, 4..7 sihirbaz, 8 bitiş
    float t, a; bool gec;
    int dilSec, sat, boy, zorluk = 1; float parlak = 0.5f;
    VantaVideoSinematik video;

    IEnumerator Start()
    {
        Acik = true; BodycamKontrol.Duraklatildi = true;
        dilSec = Dil.En ? 1 : 0; parlak = PlayerPrefs.GetFloat("parlaklik", 0.5f); boy = VantaHUD.AltyaziBoy; zorluk = Mathf.Clamp(PlayerPrefs.GetInt("zorluk", 1), 0, 2);
        // Terion intro
        if (VantaVideoSinematik.Var("Sinematik/terion_intro.mp4"))
        {
            video = gameObject.AddComponent<VantaVideoSinematik>(); video.dosya = "Sinematik/terion_intro.mp4";
            bool bitti = false; video.Oynat(() => bitti = true); while (!bitti) yield return null;
        }
        yield return Ekran(1, 9f); yield return Ekran(2, 10f); yield return Ekran(3, 3.6f);
        if (PlayerPrefs.GetInt("ilk_acilis_tamam", 0) != 1)
        {
            for (ekran = 4; ekran <= 7;) { t = 0; gec = false; while (!gec) yield return null; }
            PlayerPrefs.SetInt("ilk_acilis_tamam", 1); PlayerPrefs.Save();
        }
        ekran = 8; t = 0; while (t < 0.6f) yield return null;
        Acik = false; BodycamKontrol.Duraklatildi = OyunMenu.Acik; Bitti?.Invoke(); Destroy(gameObject);
    }

    IEnumerator Ekran(int e, float sure)
    {
        ekran = e; t = 0; gec = false;
        while (t < sure && !gec) yield return null;
        float kalan = 0.45f; while (kalan > 0) { kalan -= Time.unscaledDeltaTime; a = Mathf.Min(a, kalan / 0.45f); yield return null; }
    }

    void Update()
    {
        t += Time.unscaledDeltaTime;
        if (ekran >= 1 && ekran <= 3) { a = VantaEkran.Yumusak(t / 0.45f); if (t > 1.5f && HerhangiTus()) gec = true; return; }
        if (ekran < 4 || ekran > 7) return;
        a = VantaEkran.Yumusak(t / 0.3f);
        var k = Keyboard.current; if (k == null) return;
        int y = k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame ? 1 : k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame ? -1 : 0;
        int dk = k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame ? 1 : k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame ? -1 : 0;
        switch (ekran)
        {
            case 4: if (y != 0 || dk != 0) dilSec = 1 - dilSec; break;
            case 5: if (y != 0) { parlak = Mathf.Clamp01(parlak + y * 0.04f); ParlaklikUygula(parlak); } break;
            case 6:
                sat = (sat + dk + 4) % 4;
                if (y != 0)
                {
                    if (sat == 0) VantaHUD.AltyaziAcik = !VantaHUD.AltyaziAcik;
                    else if (sat == 1) { boy = (boy + y + 3) % 3; VantaHUD.AltyaziBoy = boy; }
                    else if (sat == 2) VantaHUD.AltyaziAd = !VantaHUD.AltyaziAd;
                    else VantaHUD.AltyaziArka = (VantaHUD.AltyaziArka + y + 3) % 3;
                }
                break;
            case 7: if (y != 0) zorluk = Mathf.Clamp(zorluk + y, 0, 2); break;
        }
        if (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)
        {
            if (ekran == 4 && Dil.En != (dilSec == 1)) Dil.En = dilSec == 1;
            if (ekran == 5) PlayerPrefs.SetFloat("parlaklik", parlak);
            if (ekran == 7) { PlayerPrefs.SetInt("zorluk", zorluk); Bot.Zorluk = zorluk; }
            ekran++; gec = true;
        }
        if (k.escapeKey.wasPressedThisFrame && ekran > 4) { ekran--; gec = true; }
    }

    static bool HerhangiTus()
    {
        var k = Keyboard.current; var m = Mouse.current;
        return (k != null && k.anyKey.wasPressedThisFrame) || (m != null && m.leftButton.wasPressedThisFrame);
    }

    /// <summary>Parlaklık (0..1, 0,5 nötr): genel hacimde Color Adjustments → post exposure −1..+1 EV.</summary>
    public static void ParlaklikUygula(float p)
    {
        foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
        {
            if (!v.isGlobal || !v.profile) continue;
            if (!v.profile.TryGet<UnityEngine.Rendering.HighDefinition.ColorAdjustments>(out var ca)) ca = v.profile.Add<UnityEngine.Rendering.HighDefinition.ColorAdjustments>(true);
            ca.active = true; ca.postExposure.Override((p - 0.5f) * 2f); break;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void ParlaklikHerSahnede() { UnityEngine.SceneManagement.SceneManager.sceneLoaded += (_, __) => ParlaklikUygula(PlayerPrefs.GetFloat("parlaklik", 0.5f)); ParlaklikUygula(PlayerPrefs.GetFloat("parlaklik", 0.5f)); }

    // ---------------------------------------------------------------- çizim
    void OnGUI()
    {
        if (ekran == 0) return;                        // video kendi çizer
        GUI.depth = -150;
        VantaEkran.Siyah(1f);
        float aa = ekran == 8 ? 1f - VantaEkran.Yumusak(t / 0.6f) : a;
        if (ekran == 8) return;
        var renkK = A(VantaEkran.KREM, aa);
        if (ekran == 1 || ekran == 2)
        {
            var p = ekran == 1 ? (Dil.En ? U1_EN : U1) : (Dil.En ? U2_EN : U2);
            float y = ekran == 2 ? 130f : 190f;
            foreach (var s in p)
            {
                var r = VantaEkran.R(170, y, 1580, 400); float h = VantaEkran.Yukseklik(s, VantaEkran.Yazi.Ince, 25, r.width);
                VantaEkran.Metin(new Rect(r.x, r.y, r.width, h), s, VantaEkran.Yazi.Ince, 25, renkK, TextAnchor.UpperLeft, true);
                y += h / VantaEkran.U + 22f;
            }
            if (ekran == 2)
            {
                VantaEkran.V(VantaEkran.R(166, 1080 - 234, 34, 34), true, Mathf.Repeat(t * 0.55f, 1.15f), aa);
                VantaEkran.Metin(VantaEkran.R(216, 1080 - 230, 1500, 34), Dil.D("Kayıt simgesi görünürken oyunu veya bilgisayarınızı kapatmayın.", "Do not quit the game or turn off your computer while the save icon is showing."), VantaEkran.Yazi.Ince, 23, renkK);
                VantaEkran.V(VantaEkran.R(166, 1080 - 182, 34, 34), false, Mathf.Repeat(t * 0.7f, 1f), aa);
                VantaEkran.Metin(VantaEkran.R(216, 1080 - 178, 1500, 34), Dil.D("Yükleme simgesi görünürken oyunu veya bilgisayarınızı kapatmayın.", "Do not quit the game or turn off your computer while the loading icon is showing."), VantaEkran.Yazi.Ince, 23, renkK);
            }
            return;
        }
        if (ekran == 3)
        {
            Kulaklik(aa);
            VantaEkran.Orta(620, Dil.D("En iyi deneyim için kulaklık önerilir.", "Headphones are recommended for the best experience."), VantaEkran.Yazi.Ince, 34, A(VantaEkran.BEYAZ, aa));
            VantaEkran.Orta(680, Dil.D("VANTA'da telsiz, ayak sesleri ve çatışmanın yönü hayatta kalmanızı belirler.", "In VANTA, radio calls, footsteps and the direction of fire keep you alive."), VantaEkran.Yazi.Orta, 20, A(VantaEkran.SOLUK, aa));
            return;
        }
        // sihirbaz
        int adim = ekran - 4;
        VantaEkran.Orta(90, "V A N T A", VantaEkran.Yazi.Cinzel, 30, A(VantaEkran.BEYAZ, aa));
        for (int i = 0; i < 4; i++) { var r = VantaEkran.R(960 - 66 + i * 40, 160, 12, 12); VantaEkran.Kutu(r, A(i == adim ? VantaEkran.KIRMIZI : new Color32(70, 66, 62, 255), aa)); }
        string[] bas = { Dil.D("DİL  ·  LANGUAGE", "LANGUAGE  ·  DİL"), Dil.D("PARLAKLIK", "BRIGHTNESS"), Dil.D("ALTYAZILAR", "SUBTITLES"), Dil.D("ZORLUK", "DIFFICULTY") };
        string[] alt = { Dil.D("Oyun ve altyazı dili.", "Game and subtitle language."), Dil.D("Soldaki V harfi zar zor görünene kadar ayarlayın.", "Adjust until the left V is barely visible."),
                         Dil.D("Diyaloglar ve telsiz konuşmaları için.", "For dialogue and radio chatter."), Dil.D("Kal'at Sefid sizi nasıl karşılasın?", "How should Kal'at Sefid greet you?") };
        VantaEkran.Orta(230, bas[adim], VantaEkran.Yazi.Cinzel, 40, A(VantaEkran.BEYAZ, aa));
        VantaEkran.Orta(295, alt[adim], VantaEkran.Yazi.Orta, 20, A(VantaEkran.SOLUK, aa));
        VantaEkran.Orta(1080 - 90, Dil.D("ENTER  devam      ←  →  değiştir      ESC  geri", "ENTER  continue      ←  →  change      ESC  back"), VantaEkran.Yazi.Orta, 16, A(VantaEkran.KOYU, aa));
        if (adim == 0) { string[] m = { "TÜRKÇE", "ENGLISH" }; for (int i = 0; i < 2; i++) VantaEkran.Secili(VantaEkran.R(560, 440 + i * 78, 800, 50), m[i], VantaEkran.Yazi.Cinzel, i == dilSec ? 34 : 30, i == dilSec); }
        else if (adim == 1)
        {
            int[] temel = { 22, 60, 9 }; string[] ac = { Dil.D("zar zor görünmeli", "barely visible"), Dil.D("net görünmeli", "clearly visible"), Dil.D("görünmemeli", "not visible") };
            for (int i = 0; i < 3; i++)
            {
                var r = VantaEkran.R(420 + i * 380, 420, 320, 260); VantaEkran.Kutu(r, new Color(0.016f, 0.016f, 0.016f, aa));
                float d = temel[i] / 255f * (0.55f + parlak); VantaEkran.Metin(r, "V", VantaEkran.Yazi.Cinzel, 120, new Color(d, d, d, aa), TextAnchor.MiddleCenter);
                VantaEkran.Metin(VantaEkran.R(420 + i * 380, 690, 320, 30), ac[i], VantaEkran.Yazi.Orta, 17, A(VantaEkran.SOLUK, aa), TextAnchor.UpperCenter);
            }
            var cr = VantaEkran.R(580, 788, 760, 4); VantaEkran.Kutu(cr, A(new Color32(70, 66, 62, 255), aa)); VantaEkran.Kutu(new Rect(cr.x, cr.y, cr.width * parlak, cr.height), A(VantaEkran.KUM, aa));
            VantaEkran.Kutu(new Rect(cr.x + cr.width * parlak - 10 * VantaEkran.U, cr.y - 9 * VantaEkran.U, 20 * VantaEkran.U, 22 * VantaEkran.U), A(VantaEkran.BEYAZ, aa));
            VantaEkran.Metin(VantaEkran.R(1370, 776, 120, 30), $"%{Mathf.RoundToInt(parlak * 100)}", VantaEkran.Yazi.Orta, 18, A(VantaEkran.BEYAZ, aa));
        }
        else if (adim == 2)
        {
            string[] ad = { Dil.D("ALTYAZI", "SUBTITLES"), Dil.D("BOYUT", "SIZE"), Dil.D("KONUŞANIN ADI", "SPEAKER NAME"), Dil.D("ARKA PLAN", "BACKGROUND") };
            string acik = Dil.D("AÇIK", "ON"), kapali = Dil.D("KAPALI", "OFF");
            string[] deg = { VantaHUD.AltyaziAcik ? acik : kapali, VantaHUD.ALTYAZI_BOY_AD[VantaHUD.AltyaziBoy], VantaHUD.AltyaziAd ? acik : kapali, VantaHUD.ALTYAZI_ARKA_AD[VantaHUD.AltyaziArka] };
            for (int i = 0; i < 4; i++)
            {
                bool s = i == sat; float yy = 400 + i * 62;
                VantaEkran.Metin(VantaEkran.R(600, yy, 500, 40), ad[i], VantaEkran.Yazi.Orta, 22, A(s ? VantaEkran.BEYAZ : VantaEkran.SOLUK, aa));
                VantaEkran.Metin(VantaEkran.R(900, yy - 2, 420, 40), $"‹   {deg[i]}   ›", VantaEkran.Yazi.Cinzel, 24, A(s ? VantaEkran.KUM : VantaEkran.BEYAZ, aa), TextAnchor.UpperRight);
                if (s) VantaEkran.Kutu(VantaEkran.R(560, yy + 13, 25, 2), A(VantaEkran.KIRMIZI, aa));
            }
            float olc = VantaHUD.AltyaziBoy == 0 ? 0.85f : VantaHUD.AltyaziBoy == 2 ? 1.25f : 1f;
            if (VantaHUD.AltyaziAcik)
            {
                string ornek = (VantaHUD.AltyaziAd ? "MARCUS   " : "") + Dil.D("Alçak dur. Duvarın arkası. Sol köşeye eğil, bak.", "Stay low. Behind the wall. Lean left, take a look.");
                float w = VantaEkran.Genislik(ornek, VantaEkran.Yazi.Ince, 26 * olc) / VantaEkran.U;
                if (VantaHUD.AltyaziArka > 0) VantaEkran.Kutu(VantaEkran.R(960 - w / 2 - 26, 686, w + 52, 60 * olc), new Color(0, 0, 0, (VantaHUD.AltyaziArka == 1 ? 0.42f : 0.78f) * aa));
                VantaEkran.Metin(VantaEkran.R(0, 700, 1920, 50), ornek, VantaEkran.Yazi.Ince, 26 * olc, A(VantaEkran.BEYAZ, aa), TextAnchor.UpperCenter);
            }
        }
        else
        {
            string[] ad = { Dil.D("HİKÂYE", "STORY"), "OPERATÖR", "VANTA" };
            string[] ac = { Dil.D("Hikâyeyi yaşamak isteyenler için. Düşmanlar daha az isabetli, can daha hızlı dolar.", "For those who want to live the story. Enemies are less accurate, health recovers faster."),
                            Dil.D("Önerilen. Dengeli çatışma; hatalar cezalandırılır ama affedilir.", "Recommended. Balanced combat; mistakes are punished but forgiven."),
                            Dil.D("Gerçekçi. Birkaç isabet öldürür, nişan yardımı yok, düşmanlar yan sarar.", "Realistic. A few hits kill, no aim assist, enemies flank.") };
            for (int i = 0; i < 3; i++)
            {
                bool s = i == zorluk; var r = VantaEkran.R(360 + i * 410, 400, 380, 300);
                VantaEkran.Kutu(r, A(s ? new Color32(34, 28, 22, 255) : new Color32(20, 18, 16, 255), aa));
                if (s) { VantaEkran.Kutu(new Rect(r.x, r.y, r.width, 2), A(VantaEkran.KUM, aa)); VantaEkran.Kutu(new Rect(r.x, r.yMax - 2, r.width, 2), A(VantaEkran.KUM, aa)); }
                VantaEkran.Metin(new Rect(r.x, r.y + 40 * VantaEkran.U, r.width, 50 * VantaEkran.U), ad[i], VantaEkran.Yazi.Cinzel, 32, A(s ? VantaEkran.BEYAZ : VantaEkran.SOLUK, aa), TextAnchor.UpperCenter);
                VantaEkran.Metin(new Rect(r.x + 34 * VantaEkran.U, r.y + 120 * VantaEkran.U, r.width - 68 * VantaEkran.U, 160 * VantaEkran.U), ac[i], VantaEkran.Yazi.Orta, 19, A(s ? VantaEkran.KREM : VantaEkran.SOLUK, aa), TextAnchor.UpperLeft, true);
            }
            VantaEkran.Orta(750, Dil.D("Zorluk istediğiniz zaman Ayarlar'dan değiştirilebilir.", "Difficulty can be changed at any time in Settings."), VantaEkran.Yazi.Orta, 17, A(VantaEkran.KOYU, aa));
        }
    }

    static Texture2D kulaklikDoku;
    void Kulaklik(float aa)
    {
        if (!kulaklikDoku) kulaklikDoku = Resources.Load<Texture2D>("VantaHUD/Ikon/kulaklik");
        if (kulaklikDoku) { var o = GUI.color; GUI.color = A(VantaEkran.KREM, aa); GUI.DrawTexture(VantaEkran.R(830, 330, 260, 260), kulaklikDoku); GUI.color = o; }
    }

    static Color A(Color c, float a) { c.a *= a; return c; }
}
