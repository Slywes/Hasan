using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// VANTA ana menüsü (AnaMenu sahnesi, Build Settings'te ilk sıra). Tanıtım videosundaki "E" tasarımı:
/// arka planda yağmurlu liman penceresi olan çalışma odası (lamba hafifçe titrer, görüntü çok yavaş yaklaşır), solda kanı akan VANTA logosu,
/// altında maddeler: DEVAM ET · YENİ OYUN · BÖLÜM SEÇ · AYARLAR · EMEĞİ GEÇENLER · ÇIKIŞ.
/// Klavye (W/S, oklar, Enter, Esc), fare ve oyun kumandası. Açılış akışı (VantaAcilis) sürerken gizli bekler.
/// Kaynaklar: Resources/VantaHUD/Menu (arka_oda, logo_00..10, menu_dongu).
/// </summary>
public class VantaAnaMenu : MonoBehaviour
{
    enum Sayfa { Ana, Bolum, Ayar, Kredi, YeniOnay }
    Sayfa sayfa = Sayfa.Ana; float sayfaT, t, girisT = -1f, cikisT = -1f; string gidecek; int sec, bolumSec, ayarSat;
    Texture2D arka, solGolge, altGolge; readonly List<Texture2D> logo = new List<Texture2D>(); AudioSource muzik;
    Vector2 sonFare;

    static readonly Color KUM = VantaEkran.KUM, BEYAZ = VantaEkran.BEYAZ, SOLUK = VantaEkran.SOLUK, KIRMIZI = VantaEkran.KIRMIZI, KOYU = VantaEkran.KOYU;

    string[] Maddeler => new[] { Dil.D("DEVAM ET", "CONTINUE"), Dil.D("YENİ OYUN", "NEW GAME"), Dil.D("BÖLÜM SEÇ", "CHAPTER SELECT"),
                                 Dil.D("AYARLAR", "SETTINGS"), Dil.D("EMEĞİ GEÇENLER", "CREDITS"), Dil.D("ÇIKIŞ", "QUIT") };

    // bölümler: (numara, ad, Türkçe ad, yer, renk, sahne; null = gizli)
    static readonly (string no, string ad, string tr, string yer, Color renk, string sahne)[] BOLUM = {
        ("PROLOG", "STOPPED CLOCK", "Duran Saat", "Sınır köyü · gün batımı, kum fırtınası", new Color32(201, 161, 91, 255), "Prolog"),
        ("I", "CHAIN OF CUSTODY", "Delil Zinciri", "Sedir Sokak · gece 03:40", new Color32(224, 102, 43, 255), "SedirSokak"),
        ("II", "DEAD WEIGHT", "Ölü Ağırlık", "Konteyner limanı · gece, sis", new Color32(154, 74, 42, 255), null),
        ("III", "BLOOD DEBT", "Kan Borcu", "Eski şehir · sağanak", new Color32(232, 176, 74, 255), null),
        ("IV", "VANTABLACK", "Zifiri Siyah", "Pier 9 · gece → şafak", new Color32(200, 16, 46, 255), null) };

    static readonly (string rol, string ad)[] KREDI = {
        ("", "TERION INTERACTIVE"), ("sunar", ""), ("", ""), ("", "V A N T A"), ("", ""),
        ("YAPIM", "Terion Interactive"), ("OYUN TASARIMI", "Terion Interactive"), ("HİKÂYE VE SENARYO", "Terion Interactive"), ("", ""),
        ("KARAKTER MODELLERİ (CC-BY 4.0)", "Arjun P Krishna · iDuntthinkso · inked3D"), ("", "restore50 · XRProfXR · vrimen · Kuutti Siitonen"),
        ("", "Microsoft Rocketbox Avatar Library"), ("", ""),
        ("STÜDYO İNTROSU MODELLERİ (CC-BY 4.0)", "Diamonddogkz · pedrobelthori · javadbayat · hippostance"), ("", ""),
        ("DOKULAR VE GÖKYÜZÜ (CC0)", "Poly Haven · ambientCG"), ("SES EFEKTLERİ", "Pixabay topluluğu"), ("", ""),
        ("TEŞEKKÜRLER", "Oynadığın için.") };

    void Start()
    {
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true; Time.timeScale = 1f;
        arka = Resources.Load<Texture2D>("VantaHUD/Menu/arka_oda");
        for (int i = 0; i <= 10; i++) { var l = Resources.Load<Texture2D>($"VantaHUD/Menu/logo_{i:00}"); if (l) logo.Add(l); }
        solGolge = Egim(256, 1, x => Mathf.Lerp(0.82f, 0f, Mathf.SmoothStep(0, 1, x / 0.62f)));   // solda okunaklı alan
        altGolge = Egim(1, 128, y => Mathf.Lerp(0.55f, 0f, y));
        var mc = Resources.Load<AudioClip>("VantaHUD/Menu/menu_dongu");
        if (mc) { muzik = gameObject.AddComponent<AudioSource>(); muzik.clip = mc; muzik.loop = true; muzik.spatialBlend = 0; muzik.volume = 0f; muzik.Play(); }
        AudioListener.volume = PlayerPrefs.GetFloat("ses", 0.9f);
        sec = VantaKayit.Var ? 0 : 1;
    }

    static Texture2D Egim(int w, int h, System.Func<float, float> a)
    {
        var d = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) d.SetPixel(x, y, new Color(0.02f, 0.02f, 0.025f, a(w > 1 ? x / (w - 1f) : y / (h - 1f))));
        d.Apply(); return d;
    }

    bool Bekle => VantaAcilis.Acik || VantaYukleme.Yukleniyor;

    void Update()
    {
        if (dogrudan) return;
        if (Bekle) { girisT = -1f; return; }
        if (girisT < 0) { girisT = 0; sayfaT = 0; }
        float dt = Time.unscaledDeltaTime; t += dt; girisT += dt; sayfaT += dt;
        if (muzik) muzik.volume = Mathf.MoveTowards(muzik.volume, cikisT >= 0 ? 0f : 0.33f * PlayerPrefs.GetFloat("muzik", 0.8f), dt * 0.25f);
        if (cikisT >= 0) { cikisT += dt; if (cikisT > 0.9f) Git(); return; }
        Girdi();
    }

    // ---------------------------------------------------------------- girdi
    void Girdi()
    {
        var k = Keyboard.current; var g = Gamepad.current;
        bool yukari = (k != null && (k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame)) || (g != null && g.dpad.up.wasPressedThisFrame);
        bool asagi = (k != null && (k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame)) || (g != null && g.dpad.down.wasPressedThisFrame);
        bool sol = (k != null && (k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame)) || (g != null && g.dpad.left.wasPressedThisFrame);
        bool sag = (k != null && (k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame)) || (g != null && g.dpad.right.wasPressedThisFrame);
        bool tamam = (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) || (g != null && g.buttonSouth.wasPressedThisFrame);
        bool geri = (k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.buttonEast.wasPressedThisFrame);
        int y = (asagi ? 1 : 0) - (yukari ? 1 : 0), x = (sag ? 1 : 0) - (sol ? 1 : 0);
        switch (sayfa)
        {
            case Sayfa.Ana:
                if (y != 0) { do sec = (sec + y + 6) % 6; while (sec == 0 && !VantaKayit.Var); }
                if (tamam) Sec(sec);
                break;
            case Sayfa.Bolum:
                if (x != 0) bolumSec = Mathf.Clamp(bolumSec + x, 0, BOLUM.Length - 1);
                if (tamam && BOLUM[bolumSec].sahne != null) Basla(BOLUM[bolumSec].sahne, true);
                if (geri) Ac(Sayfa.Ana);
                break;
            case Sayfa.Ayar:
                if (y != 0) ayarSat = (ayarSat + y + AYAR_SAYI) % AYAR_SAYI;
                if (x != 0) AyarDegistir(ayarSat, x);
                if (geri) { PlayerPrefs.Save(); Ac(Sayfa.Ana); }
                break;
            case Sayfa.Kredi:
                if (geri || tamam) Ac(Sayfa.Ana);
                break;
            case Sayfa.YeniOnay:
                if (tamam) Basla("Prolog", true);
                if (geri) Ac(Sayfa.Ana);
                break;
        }
    }

    void Ac(Sayfa s) { sayfa = s; sayfaT = 0; }

    void Sec(int i)
    {
        switch (i)
        {
            case 0: if (VantaKayit.Var) { gidecek = null; cikisT = 0; } break;          // devam: kararınca kayıttan
            case 1: if (VantaKayit.Var) Ac(Sayfa.YeniOnay); else Basla("Prolog", true); break;
            case 2: Ac(Sayfa.Bolum); break;
            case 3: Ac(Sayfa.Ayar); break;
            case 4: Ac(Sayfa.Kredi); break;
            case 5: gidecek = "<cikis>"; cikisT = 0; break;
        }
    }

    void Basla(string sahne, bool yeni) { if (yeni) VantaKayit.YeniOyun(); gidecek = sahne; cikisT = 0; }

    void Git()
    {
        cikisT = -1f;
        if (gidecek == "<cikis>") { Application.Quit(); return; }
        if (gidecek == null) { if (!VantaKayit.Devam()) DogrudanAc("Prolog"); }       // devam: yükleme ekranıyla
        else if (gidecek == "Prolog") DogrudanAc("Prolog");                              // oyuna ilk başlayış: yükleme ekranı yok, karanlıktan doğrudan
        else VantaYukleme.Yukle(gidecek);
    }

    bool dogrudan;
    /// <summary>Yükleme ekranı olmadan: menü siyahta kalır, sahne arka planda yüklenir ve açılır (içerik uyarısı + açılış videosu sahnede gelir).</summary>
    void DogrudanAc(string sahne)
    {
        dogrudan = true; if (muzik) muzik.Stop();
        UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(sahne);
    }

    // ---------------------------------------------------------------- ayarlar
    const int AYAR_SAYI = 12;
    string AyarAd(int i) => i switch
    {
        0 => Dil.D("Dil", "Language"), 1 => Dil.D("Zorluk", "Difficulty"), 2 => Dil.D("Fare hassasiyeti", "Mouse sensitivity"),
        3 => Dil.D("Görüş açısı", "Field of view"), 4 => Dil.D("Ana ses", "Master volume"), 5 => Dil.D("Müzik", "Music"),
        6 => Dil.D("Parlaklık", "Brightness"), 7 => Dil.D("Altyazılar", "Subtitles"), 8 => Dil.D("Altyazı boyu", "Subtitle size"),
        9 => Dil.D("İçerik uyarıları", "Content warnings"), 11 => Dil.D("Silah boyutu", "Weapon FOV"), _ => Dil.D("Grafik kalitesi", "Graphics quality")
    };
    // (değer metni, kaydırıcı oranı; -1 = seçenek)
    (string, float) AyarDeger(int i)
    {
        switch (i)
        {
            case 0: return (Dil.En ? "ENGLISH" : "TÜRKÇE", -1);
            case 1: { int z = Mathf.Clamp(PlayerPrefs.GetInt("zorluk", 1), 0, 2); return (z == 0 ? Dil.D("HİKÂYE", "STORY") : z == 1 ? Dil.D("GERÇEKÇİ", "REALISTIC") : Dil.D("VANTA", "VANTA"), -1); }
            case 2: { float f = PlayerPrefs.GetFloat("fare", 1f); return (f.ToString("0.00"), Mathf.InverseLerp(0.2f, 3f, f)); }
            case 3: { float f = PlayerPrefs.GetFloat("fov", 78f); return (f.ToString("0") + "°", Mathf.InverseLerp(60f, 95f, f)); }
            case 4: { float f = PlayerPrefs.GetFloat("ses", 0.9f); return ("%" + Mathf.RoundToInt(f * 100), f); }
            case 5: { float f = PlayerPrefs.GetFloat("muzik", 0.8f); return ("%" + Mathf.RoundToInt(f * 100), f); }
            case 6: { float f = PlayerPrefs.GetFloat("parlaklik", 0.5f); return ("%" + Mathf.RoundToInt(f * 100), f); }
            case 7: return (VantaHUD.AltyaziAcik ? Dil.D("AÇIK", "ON") : Dil.D("KAPALI", "OFF"), -1);
            case 8: return (VantaHUD.AltyaziBoy == 0 ? Dil.D("KÜÇÜK", "SMALL") : VantaHUD.AltyaziBoy == 1 ? Dil.D("ORTA", "MEDIUM") : Dil.D("BÜYÜK", "LARGE"), -1);
            case 9: return (PlayerPrefs.GetInt("icerik_uyari", 1) == 1 ? Dil.D("AÇIK", "ON") : Dil.D("KAPALI", "OFF"), -1);
            case 11: return (HazirSilah.SilahBoyu == 0 ? Dil.D("BÜYÜK", "NARROW") : HazirSilah.SilahBoyu == 1 ? Dil.D("NORMAL", "DEFAULT") : Dil.D("KÜÇÜK", "WIDE"), -1);
            default: return (Dil.En ? new[] { "LOW", "MEDIUM", "HIGH", "ULTRA" }[GrafikAyar.OnAyar] : GrafikAyar.ON_AYAR[GrafikAyar.OnAyar], -1);
        }
    }
    void AyarDegistir(int i, int x)
    {
        switch (i)
        {
            case 0: Dil.En = !Dil.En; break;
            case 1: PlayerPrefs.SetInt("zorluk", Mathf.Clamp(PlayerPrefs.GetInt("zorluk", 1) + x, 0, 2)); Bot.Zorluk = PlayerPrefs.GetInt("zorluk", 1); break;
            case 2: PlayerPrefs.SetFloat("fare", Mathf.Clamp(PlayerPrefs.GetFloat("fare", 1f) + x * 0.05f, 0.2f, 3f)); break;
            case 3: PlayerPrefs.SetFloat("fov", Mathf.Clamp(PlayerPrefs.GetFloat("fov", 78f) + x, 60f, 95f)); break;
            case 4: { float f = Mathf.Clamp01(PlayerPrefs.GetFloat("ses", 0.9f) + x * 0.05f); PlayerPrefs.SetFloat("ses", f); AudioListener.volume = f; break; }
            case 5: PlayerPrefs.SetFloat("muzik", Mathf.Clamp01(PlayerPrefs.GetFloat("muzik", 0.8f) + x * 0.05f)); break;
            case 6: { float f = Mathf.Clamp01(PlayerPrefs.GetFloat("parlaklik", 0.5f) + x * 0.05f); PlayerPrefs.SetFloat("parlaklik", f); VantaAcilis.ParlaklikUygula(f); break; }
            case 7: VantaHUD.AltyaziAcik = !VantaHUD.AltyaziAcik; break;
            case 8: VantaHUD.AltyaziBoy = Mathf.Clamp(VantaHUD.AltyaziBoy + x, 0, 2); break;
            case 9: PlayerPrefs.SetInt("icerik_uyari", PlayerPrefs.GetInt("icerik_uyari", 1) == 1 ? 0 : 1); break;
            case 11: HazirSilah.SilahBoyu = (HazirSilah.SilahBoyu + (x < 0 ? 2 : 1)) % 3; break;
            default: GrafikAyar.OnAyar = (GrafikAyar.OnAyar + (x < 0 ? 3 : 1)) % 4; GrafikAyar.Uygula(); break;
        }
    }

    // ---------------------------------------------------------------- çizim
    void OnGUI()
    {
        GUI.depth = 10;
        VantaEkran.Siyah(1f);
        if (Bekle || dogrudan) return;
        float u = VantaEkran.U, gir = VantaEkran.Yumusak(girisT / 1.6f);
        // arka plan: kaplayan oda resmi, çok yavaş yaklaşma, lamba titremesi
        if (arka)
        {
            float z = 1.02f + Mathf.Min(t, 90f) * 0.0006f, oran = (float)arka.width / arka.height;
            float w = Mathf.Max(Screen.width, Screen.height * oran) * z, h = w / oran;
            float titre = 1f + 0.025f * Mathf.Sin(t * 7.3f) + 0.015f * Mathf.Sin(t * 13.1f); if (Mathf.Repeat(t, 9.7f) < 0.06f) titre *= 0.78f;
            var o = GUI.color; float p = gir * Mathf.Clamp01(titre);
            GUI.color = new Color(p, p, p, 1f);
            GUI.DrawTexture(new Rect((Screen.width - w) * 0.62f, (Screen.height - h) * 0.45f, w, h), arka);
            GUI.color = o;
        }
        GUI.DrawTexture(new Rect(0, 0, Screen.width * 0.75f, Screen.height), solGolge);
        GUI.DrawTexture(new Rect(0, Screen.height * 0.78f, Screen.width, Screen.height * 0.22f), altGolge);
        if (sayfa != Sayfa.Ana && sayfa != Sayfa.YeniOnay) VantaEkran.Kutu(VantaEkran.R(560, -10, 1400, 1100), new Color(0.02f, 0.02f, 0.025f, 0.86f * VantaEkran.Yumusak(sayfaT / 0.35f)));

        AnaCiz();
        switch (sayfa)
        {
            case Sayfa.Bolum: BolumCiz(); break;
            case Sayfa.Ayar: AyarCiz(); break;
            case Sayfa.Kredi: KrediCiz(); break;
            case Sayfa.YeniOnay: OnayCiz(); break;
        }
        // sürüm ve tuş ipuçları
        VantaEkran.Metin(VantaEkran.R(40, 1040, 600, 24), "v0.9.2 · Terion Interactive", VantaEkran.Yazi.Ince, 13, new Color(KOYU.r, KOYU.g, KOYU.b, gir * 0.8f));
        if (cikisT >= 0) VantaEkran.Siyah(Mathf.Clamp01(cikisT / 0.8f));
    }

    const float MCX = 330f;
    void AnaCiz()
    {
        float u = VantaEkran.U;
        // logo: ilk 2,5 sn kan akar (11 kare), sonra durur
        if (logo.Count > 0)
        {
            var l = logo[Mathf.Clamp(Mathf.FloorToInt(Mathf.Clamp01((girisT - 0.4f) / 2.5f) * (logo.Count - 1)), 0, logo.Count - 1)];
            float gen = 440f, yuk = gen * l.height / l.width; var o = GUI.color;
            GUI.color = new Color(1, 1, 1, VantaEkran.Yumusak(girisT / 1.0f));
            GUI.DrawTexture(VantaEkran.R(MCX - gen / 2, 140, gen, yuk), l); GUI.color = o;
            // kırmızı ayraç
            float e = VantaEkran.Yumusak((girisT - 0.6f) / 0.5f), cy = 140 + yuk * 0.62f + 34, w = 150 * e;
            VantaEkran.Kutu(VantaEkran.R(MCX - 14 - w, cy, w, 2), new Color(KIRMIZI.r, KIRMIZI.g, KIRMIZI.b, e));
            VantaEkran.Kutu(VantaEkran.R(MCX + 14, cy, w, 2), new Color(KIRMIZI.r, KIRMIZI.g, KIRMIZI.b, e));
            VantaEkran.Kutu(VantaEkran.R(MCX - 4, cy - 3, 8, 8), new Color(KIRMIZI.r, KIRMIZI.g, KIRMIZI.b, e));
        }
        var m = Maddeler; float y = 470; var fare = Event.current.mousePosition; bool fareOynadi = (fare - sonFare).sqrMagnitude > 1f;
        bool ana = sayfa == Sayfa.Ana;
        for (int i = 0; i < m.Length; i++)
        {
            float tt = VantaEkran.Yumusak((girisT - 0.9f - i * 0.12f) / 0.45f) * (ana || sayfa == Sayfa.YeniOnay ? 1f : 0.35f);
            bool pasif = i == 0 && !VantaKayit.Var, s = i == sec && ana;
            var r = VantaEkran.R(MCX - 200, y, 400, 46);
            if (ana && !pasif && cikisT < 0 && r.Contains(fare))
            {
                if (fareOynadi) sec = i;
                if (Event.current.type == EventType.MouseDown && Event.current.button == 0) { sec = i; Sec(i); Event.current.Use(); }
            }
            float boy = s ? 30 : 26; var c = pasif ? new Color(KOYU.r, KOYU.g, KOYU.b, 0.5f) : s ? BEYAZ : SOLUK;
            VantaEkran.Metin(r, m[i], VantaEkran.Yazi.Cinzel, boy, new Color(c.r, c.g, c.b, c.a * tt), TextAnchor.MiddleCenter);
            if (s && tt > 0.5f)
            {
                float tw = VantaEkran.Genislik(m[i], VantaEkran.Yazi.Cinzel, boy), cx = r.center.x, cy = r.center.y + 2 * u, e2 = VantaEkran.Yumusak(Mathf.Repeat(t, 99f) * 4f);
                VantaEkran.Kutu(new Rect(cx - tw / 2 - (12 + 18 * e2) * u, cy, 18 * e2 * u, 2 * u), KIRMIZI);
                VantaEkran.Kutu(new Rect(cx + tw / 2 + 12 * u, cy, 18 * e2 * u, 2 * u), KIRMIZI);
            }
            y += 60;
        }
        sonFare = fare;
        // son kayıt satırı (devam varsa)
        if (ana && VantaKayit.Var)
        {
            var v = VantaKayit.Oku(); float a = VantaEkran.Yumusak((girisT - 1.8f) / 0.5f) * 0.9f;
            if (v != null) VantaEkran.Metin(VantaEkran.R(MCX - 300, 860, 600, 24), $"{v.bolum}  ·  {v.yer}".ToUpperInvariant(), VantaEkran.Yazi.Ince, 15, new Color(0.45f, 0.43f, 0.41f, a), TextAnchor.MiddleCenter);
        }
        if (ana) Ipucu(Dil.D("ENTER  SEÇ", "ENTER  SELECT"));
    }

    void Baslik(string s, string alt, float x = 660)
    {
        float e = VantaEkran.Yumusak(sayfaT / 0.4f);
        VantaEkran.Metin(VantaEkran.R(x - 20 * (1 - e), 140, 1200, 60), s, VantaEkran.Yazi.Cinzel, 42, new Color(BEYAZ.r, BEYAZ.g, BEYAZ.b, e));
        VantaEkran.Kutu(VantaEkran.R(x, 200, 90 * e, 2), KIRMIZI);
        if (!string.IsNullOrEmpty(alt)) VantaEkran.Metin(VantaEkran.R(x, 212, 1200, 30), alt, VantaEkran.Yazi.Ince, 17, new Color(SOLUK.r, SOLUK.g, SOLUK.b, e));
    }

    void Ipucu(string s, float x = 660) => VantaEkran.Metin(VantaEkran.R(sayfa == Sayfa.Ana ? MCX - 300 : x, 930, sayfa == Sayfa.Ana ? 600 : 1200, 24), s, VantaEkran.Yazi.Ince, 15,
        new Color(0.43f, 0.41f, 0.38f, VantaEkran.Yumusak((sayfaT - 0.8f) / 0.4f)), sayfa == Sayfa.Ana ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft);

    void BolumCiz()
    {
        Baslik(Dil.D("BÖLÜM SEÇ", "CHAPTER SELECT"), Dil.D("Operasyonu seç", "Choose an operation"));
        var fare = Event.current.mousePosition;
        for (int i = 0; i < BOLUM.Length; i++)
        {
            var b = BOLUM[i]; float tt = VantaEkran.Yumusak((sayfaT - 0.3f - i * 0.1f) / 0.45f); if (tt <= 0) continue;
            bool s = i == bolumSec, acik = b.sahne != null;
            var r = VantaEkran.R(660 + i * 232, 270 + (1 - tt) * 40 - (s ? 14 : 0), 212, 560);
            if (r.Contains(fare)) { if (Event.current.type == EventType.MouseMove) bolumSec = i; if (Event.current.type == EventType.MouseDown) { bolumSec = i; if (acik) Basla(b.sahne, true); Event.current.Use(); } }
            VantaEkran.Kutu(r, new Color(0.08f, 0.07f, 0.067f, 0.92f * tt));
            var kenar = s ? b.renk : new Color(0.24f, 0.22f, 0.2f); kenar.a = tt; float k = (s ? 2 : 1) * VantaEkran.U;
            VantaEkran.Kutu(new Rect(r.x, r.y, r.width, k), kenar); VantaEkran.Kutu(new Rect(r.x, r.yMax - k, r.width, k), kenar);
            VantaEkran.Kutu(new Rect(r.x, r.y, k, r.height), kenar); VantaEkran.Kutu(new Rect(r.xMax - k, r.y, k, r.height), kenar);
            var renk = b.renk; renk.a = tt * (acik ? 1f : 0.35f); VantaEkran.Kutu(new Rect(r.x, r.y, r.width, 6 * VantaEkran.U), renk);
            if (arka)
            {   // kart görseli: oda resminden bölüm rengine boyanmış kesit (yer tutucu operasyon fotoğrafı)
                var o = GUI.color; GUI.color = new Color(b.renk.r * (acik ? 1.1f : 0.4f), b.renk.g * (acik ? 1.1f : 0.4f), b.renk.b * (acik ? 1.1f : 0.4f), tt);
                GUI.DrawTextureWithTexCoords(new Rect(r.x + 12 * VantaEkran.U, r.y + 22 * VantaEkran.U, r.width - 24 * VantaEkran.U, 250 * VantaEkran.U), arka, new Rect(0.36f + i * 0.08f, 0.45f, 0.16f, 0.33f));
                GUI.color = o;
            }
            float al = acik ? tt : tt * 0.47f, x0 = r.x / VantaEkran.U; float bx = 660 + i * 232 + 16, by = 270 + (1 - tt) * 40 - (s ? 14 : 0);
            VantaEkran.Metin(VantaEkran.R(bx, by + 290, 190, 30), b.no, VantaEkran.Yazi.Cinzel, 20, new Color(b.renk.r, b.renk.g, b.renk.b, al));
            VantaEkran.Metin(VantaEkran.R(bx, by + 322, 190, 60), b.ad, VantaEkran.Yazi.Cinzel, b.ad.Length > 12 ? 19 : 22, new Color(BEYAZ.r, BEYAZ.g, BEYAZ.b, al), TextAnchor.UpperLeft, true);
            VantaEkran.Metin(VantaEkran.R(bx, by + 386, 190, 30), b.tr, VantaEkran.Yazi.Ince, 16, new Color(SOLUK.r, SOLUK.g, SOLUK.b, al));
            VantaEkran.Metin(VantaEkran.R(bx, by + 490, 190, 50), b.yer, VantaEkran.Yazi.Ince, 12, new Color(0.43f, 0.41f, 0.38f, al), TextAnchor.UpperLeft, true);
            if (!acik)
            {
                var dr = VantaEkran.R(bx + 30, by + 120, 130, 46); var kr = new Color(0.67f, 0.08f, 0.11f, 0.8f * tt);
                Matrix4x4 m = GUI.matrix; GUIUtility.RotateAroundPivot(-12f, dr.center);
                VantaEkran.Kutu(new Rect(dr.x, dr.y, dr.width, 3), kr); VantaEkran.Kutu(new Rect(dr.x, dr.yMax - 3, dr.width, 3), kr);
                VantaEkran.Kutu(new Rect(dr.x, dr.y, 3, dr.height), kr); VantaEkran.Kutu(new Rect(dr.xMax - 3, dr.y, 3, dr.height), kr);
                VantaEkran.Metin(dr, Dil.D("GİZLİ", "CLASSIFIED"), VantaEkran.Yazi.Orta, 22, kr, TextAnchor.MiddleCenter);
                GUI.matrix = m;
            }
        }
        Ipucu(Dil.D("◂ ▸  SEÇ        ENTER  OYNA        ESC  GERİ", "◂ ▸  SELECT        ENTER  PLAY        ESC  BACK"));
    }

    void AyarCiz()
    {
        Baslik(Dil.D("AYARLAR", "SETTINGS"), Dil.D("Değişiklikler hemen uygulanır", "Changes apply immediately"));
        var fare = Event.current.mousePosition; float u = VantaEkran.U;
        for (int i = 0; i < AYAR_SAYI; i++)
        {
            float y = 280 + i * 60, tt = VantaEkran.Yumusak((sayfaT - 0.35f - i * 0.05f) / 0.4f); if (tt <= 0) continue;
            var satir = VantaEkran.R(650, y - 12, 1150, 50);
            if (satir.Contains(fare))
            {
                if (Event.current.type == EventType.MouseMove) ayarSat = i;
                if (Event.current.type == EventType.MouseDown) { ayarSat = i; AyarDegistir(i, fare.x > satir.center.x + 300 * u || Event.current.button == 0 ? 1 : -1); if (Event.current.button == 1) AyarDegistir(i, -2); Event.current.Use(); }
            }
            bool s = i == ayarSat;
            if (s) VantaEkran.Kutu(satir, new Color(0.24f, 0.04f, 0.06f, 0.6f * tt));
            VantaEkran.Metin(VantaEkran.R(670 - 20 * (1 - tt), y, 500, 30), AyarAd(i), VantaEkran.Yazi.Ince, 20, s ? new Color(BEYAZ.r, BEYAZ.g, BEYAZ.b, tt) : new Color(0.75f, 0.72f, 0.69f, tt));
            var (deg, oran) = AyarDeger(i);
            if (oran >= 0)
            {
                VantaEkran.Kutu(VantaEkran.R(1260, y + 12, 380, 2), new Color(0.31f, 0.29f, 0.27f, tt));
                VantaEkran.Kutu(VantaEkran.R(1260, y + 11, 380 * oran * tt, 3), new Color(KIRMIZI.r, KIRMIZI.g, KIRMIZI.b, tt));
                VantaEkran.Kutu(VantaEkran.R(1260 + 380 * oran * tt - 6, y + 6, 12, 12), new Color(BEYAZ.r, BEYAZ.g, BEYAZ.b, tt));
                VantaEkran.Metin(VantaEkran.R(1670, y, 120, 30), deg, VantaEkran.Yazi.Orta, 18, new Color(BEYAZ.r, BEYAZ.g, BEYAZ.b, tt));
            }
            else
            {
                VantaEkran.Metin(VantaEkran.R(1440, y, 300, 30), deg, VantaEkran.Yazi.Orta, 18, new Color(BEYAZ.r, BEYAZ.g, BEYAZ.b, tt), TextAnchor.UpperRight);
                if (s) { VantaEkran.Metin(VantaEkran.R(1400, y, 30, 30), "‹", VantaEkran.Yazi.Orta, 20, KIRMIZI); VantaEkran.Metin(VantaEkran.R(1752, y, 30, 30), "›", VantaEkran.Yazi.Orta, 20, KIRMIZI); }
            }
        }
        Ipucu(Dil.D("▴ ▾  SATIR        ◂ ▸  DEĞİŞTİR        ESC  GERİ", "▴ ▾  ROW        ◂ ▸  CHANGE        ESC  BACK"));
    }

    void KrediCiz()
    {
        Baslik(Dil.D("EMEĞİ GEÇENLER", "CREDITS"), "", 620);
        float y = 900 - Mathf.Max(0, sayfaT - 0.6f) * 60f, toplam = 0;
        foreach (var (rol, ad) in KREDI) toplam += rol != "" && ad != "" ? 70 : 44;
        if (y + toplam < 240) { sayfaT = 0.6f; y = 900; }    // döngü
        foreach (var (rol, ad) in KREDI)
        {
            if (y > 240 && y < 980)
            {
                float a = Mathf.Min(1, (y - 240) / 80, (980 - y) / 80);
                if (rol != "") VantaEkran.Metin(VantaEkran.R(620, y, 1200, 26), rol, VantaEkran.Yazi.Ince, 15, new Color(SOLUK.r, SOLUK.g, SOLUK.b, a), TextAnchor.UpperCenter);
                if (ad != "") VantaEkran.Metin(VantaEkran.R(620, y + (rol != "" ? 24 : 0), 1200, 40), ad, VantaEkran.Yazi.Cinzel, rol == "" && ad == ad.ToUpperInvariant() ? 26 : 22, new Color(BEYAZ.r, BEYAZ.g, BEYAZ.b, a), TextAnchor.UpperCenter);
            }
            y += rol != "" && ad != "" ? 70 : 44;
        }
        Ipucu(Dil.D("ESC  GERİ", "ESC  BACK"), 620);
    }

    void OnayCiz()
    {
        float e = VantaEkran.Yumusak(sayfaT / 0.3f);
        VantaEkran.Siyah(0.6f * e);
        var r = VantaEkran.R(560, 400, 800, 260);
        VantaEkran.Kutu(r, new Color(0.05f, 0.045f, 0.045f, 0.96f * e)); VantaEkran.Kutu(new Rect(r.x, r.y, r.width, 3 * VantaEkran.U), new Color(KIRMIZI.r, KIRMIZI.g, KIRMIZI.b, e));
        VantaEkran.Metin(VantaEkran.R(600, 430, 720, 50), Dil.D("YENİ OYUN", "NEW GAME"), VantaEkran.Yazi.Cinzel, 30, new Color(BEYAZ.r, BEYAZ.g, BEYAZ.b, e), TextAnchor.UpperCenter);
        VantaEkran.Metin(VantaEkran.R(620, 495, 680, 80), Dil.D("Kayıtlı ilerlemen yedeğe alınacak ve Prolog'dan başlayacaksın.", "Your saved progress will be backed up and you will start from the Prologue."),
            VantaEkran.Yazi.Ince, 18, new Color(SOLUK.r, SOLUK.g, SOLUK.b, e), TextAnchor.UpperCenter, true);
        VantaEkran.Metin(VantaEkran.R(600, 600, 720, 30), Dil.D("ENTER  BAŞLA        ESC  VAZGEÇ", "ENTER  START        ESC  CANCEL"), VantaEkran.Yazi.Orta, 15, new Color(KUM.r, KUM.g, KUM.b, e), TextAnchor.UpperCenter);
        if (Event.current.type == EventType.MouseDown) { if (r.Contains(Event.current.mousePosition)) Basla("Prolog", true); else Ac(Sayfa.Ana); Event.current.Use(); }
    }
}
