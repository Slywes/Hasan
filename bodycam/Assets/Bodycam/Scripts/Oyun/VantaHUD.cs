using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// VANTA oyun içi arayüzü — bütün bölümlerde ortak; sahnede bodycam oyuncusu varsa kendiliğinden kurulur.
/// Seçilen tipler (kullanıcı): 1B can · 2C zırh plakaları · 3A mermi · 4A silah kartı (kartsız, parlamalı çizim) · 6B görev · 7A düşük can.
///  • Sağ alt küme (TLOU tarzı): silah çizimi + "27 / 90" + ad · atış kipi; altında 3 bölmeli kum renkli plaka katmanı ve
///    nabızlı ince can çizgisi. Olay olunca (hasar, ateş, şarjör, silah) belirir, 4 sn sonra söner; can düşükse hep görünür.
///  • Silah değişince: büyük tatlı çizim sağdan kayarak gelir (arkasında yumuşak parlama), ad, tür, slot noktaları.
///  • Yeni hedef: üst ortada süslü çizgiler arasında "YENİ HEDEF" + başlık (harf aralığı açılarak belirir).
///  • Düşük can: kırmızı kenarlar kalp atışıyla nabız gibi atar (renk solması OyuncuYara'da).
///  • ESC (duraklatma): sağda görevler + kurtarılan / tutuklanan / kaybedilen kişiler.
/// Gerçekçi mermi sistemi yok: şarjör sayacı görünür, şarjör değişimi her zaman tam doldurur.
/// </summary>
public class VantaHUD : MonoBehaviour
{
    public static VantaHUD Ornek;
    /// <summary>Sinematik / özel sahneler oyun öğelerini (küme, kart, görev) gizleyebilir; altyazı, başlık ve kararma yine çizilir.</summary>
    public static bool Gizli;
    /// <summary>Tam ekran siyah (0..1) — sinematik geçişler, sesli giriş.</summary>
    public static float Karartma;

    // ---- nişangâh (CoD tarzı, dinamik açılma) — ayarlar menüsünden
    public static readonly string[] NISANGAH_AD = { "4 ÇİZGİ", "4 ÇİZGİ + NOKTA", "NOKTA", "DAİRE + NOKTA", "T", "KAPALI" };
    public static readonly string[] NISANGAH_RENK_AD = { "BEYAZ", "YEŞİL", "KIRMIZI", "SARI", "CAMGÖBEĞİ" };
    static readonly Color[] NISANGAH_RENK = { new Color(0.96f, 0.96f, 0.94f), new Color(0.35f, 1f, 0.45f), new Color(1f, 0.25f, 0.22f), new Color(1f, 0.88f, 0.25f), new Color(0.3f, 0.95f, 1f) };
    public static int NisangahStil { get => Mathf.Clamp(PlayerPrefs.GetInt("nisangah_stil", 0), 0, NISANGAH_AD.Length - 1); set => PlayerPrefs.SetInt("nisangah_stil", value); }
    public static int NisangahRenk { get => Mathf.Clamp(PlayerPrefs.GetInt("nisangah_renk", 0), 0, NISANGAH_RENK.Length - 1); set => PlayerPrefs.SetInt("nisangah_renk", value); }
    /// <summary>Dürbün açıkken (keskin nişancı) nişangâh çizilmez.</summary>
    public static bool DurbunAcik;
    float acilma;   // piksel: anlık nişangâh açıklığı (hareket + ateş)

    // altyazı: konuşan + metin (Türkçe arayüzde Türkçe), alt orta
    static string altKim, altMetin; static float altT = 99f, altSure;
    /// <summary>Alt ortada altyazı; kim: konuşanın adı (boş olabilir).</summary>
    public static void Altyazi(string kim, string metin, float sure) { altKim = kim; altMetin = metin; altSure = Mathf.Max(1.2f, sure); altT = 0f; }
    // tuş ipucu: "[F] Bağır"
    static string ipTus, ipMetin; static float ipT = 99f, ipSure;
    public static void Ipucu(string tus, string metin, float sure = 4f) { ipTus = tus; ipMetin = metin; ipSure = sure; ipT = 0f; }
    // bölüm başlık kartı: ortada büyük başlık (kum altını), sol altta daktilo satırı
    static string bsBuyuk, bsDaktilo; static float bsT = 99f, bsSure;
    public static void Baslik(string buyuk, string daktilo, float sure = 7f) { bsBuyuk = buyuk; bsDaktilo = daktilo; bsSure = sure; bsT = 0f; }

    // ---------- kendiliğinden kurulum ----------
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Baslat() { SceneManager.sceneLoaded += (_, __) => Kur(); Kur(); }
    static void Kur()
    {
        Gizli = false; Karartma = 0f; altT = ipT = bsT = 99f;
        if (Ornek || !Object.FindFirstObjectByType<BodycamKontrol>()) return;
        new GameObject("VantaHUD").AddComponent<VantaHUD>();
    }

    // ---------- silah bilgileri ----------
    struct SilahBilgi { public string ad, tur, cizim; public SilahBilgi(string a, string t, string c) { ad = a; tur = t; cizim = c; } }
    static readonly Dictionary<string, SilahBilgi> SILAH = new Dictionary<string, SilahBilgi>
    {
        { "Tufek",   new SilahBilgi("ACR", "TAARRUZ TÜFEĞİ", "tufek") },
        { "AK74",    new SilahBilgi("AK-74M", "TAARRUZ TÜFEĞİ", "ak") },
        { "Pompali", new SilahBilgi("BENELLI M4", "POMPALI", "pompali") },
        { "Tabanca", new SilahBilgi("GLOCK 17", "TABANCA", "tabanca") },
        { "Bicak",   new SilahBilgi("KARAMBİT", "BIÇAK", "bicak") },
        { "Vector",  new SilahBilgi("VECTOR", "HAFİF MAKİNELİ", null) },
        { "MP5",     new SilahBilgi("MP5", "HAFİF MAKİNELİ", null) },
    };
    SilahBilgi Bilgi(HazirSilah s) => s && SILAH.TryGetValue(s.ad, out var b) ? b : new SilahBilgi(s ? s.ad.ToUpperInvariant() : "", "", null);

    // ---------- renkler ----------
    static readonly Color KREM = new Color(0.937f, 0.902f, 0.824f), KUM = new Color(0.85f, 0.70f, 0.45f), KIRMIZI = new Color(0.88f, 0.33f, 0.24f), GOLGE = new Color(0f, 0f, 0f, 0.45f);

    // ---------- durum ----------
    BodycamKontrol kontrol; OyuncuCan can; SilahYonetici yon; HazirSilah tekSilah; VantaSinematik[] sinematikler;
    Font barlow, interInce, interOrta, bebas, mono;
    Texture2D parlama, vinyet, ekg; readonly Dictionary<string, Texture2D> cizimler = new Dictionary<string, Texture2D>();
    AudioSource ses; AudioClip sHedef, sPlaka, sDegistir;

    float sonOlay = -99f, kumeAlfa, canGor = 100f, izCan = 100f, izBekle, oncekiCan = -1f, oncekiZirh = -1f;
    int oncekiMermi = -1, oncekiAktif = -1; HazirSilah oncekiSilah;
    float kartT = 99f; HazirSilah kartSilah;
    readonly float[] plakaFlas = new float[3];
    float nabizFaz, sonAtis; float atisVurgu;
    VantaGorev.Hedef toastHedef; float toastT = 99f; bool toastBitti;
    readonly Queue<(VantaGorev.Hedef h, bool bitti)> toastSira = new Queue<(VantaGorev.Hedef, bool)>();

    void Awake() { Ornek = this; }
    void OnDestroy() { if (Ornek == this) Ornek = null; VantaGorev.YeniHedef -= HedefGeldi; VantaGorev.HedefBitti -= HedefBitti; }

    void Start()
    {
        kontrol = FindFirstObjectByType<BodycamKontrol>();
        if (kontrol) { can = kontrol.GetComponent<OyuncuCan>(); yon = kontrol.GetComponent<SilahYonetici>(); tekSilah = kontrol.GetComponentInChildren<HazirSilah>(true); }
        sinematikler = FindObjectsByType<VantaSinematik>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        barlow = Resources.Load<Font>("VantaHUD/Yazi/BarlowCondensed-SemiBold");
        interInce = Resources.Load<Font>("VantaHUD/Yazi/InterDisplay-Light");
        interOrta = Resources.Load<Font>("VantaHUD/Yazi/Inter-Medium");
        bebas = Resources.Load<Font>("VantaHUD/Yazi/BebasNeue-Regular"); mono = Resources.Load<Font>("VantaHUD/Yazi/JetBrainsMono-Regular");
        foreach (var ad in new[] { "tufek", "ak", "pompali", "tabanca", "bicak" }) { var t = Resources.Load<Texture2D>("VantaHUD/Silahlar/" + ad); if (t) cizimler[ad] = t; }
        sHedef = Resources.Load<AudioClip>("VantaHUD/Ses/hedef"); sPlaka = Resources.Load<AudioClip>("VantaHUD/Ses/plaka"); sDegistir = Resources.Load<AudioClip>("VantaHUD/Ses/degistir");
        ses = gameObject.AddComponent<AudioSource>(); ses.spatialBlend = 0; ses.playOnAwake = false; ses.bypassListenerEffects = true; ses.ignoreListenerPause = true;
        DokulariUret();
        VantaGorev.YeniHedef += HedefGeldi; VantaGorev.HedefBitti += HedefBitti;
        if (can) { canGor = izCan = can.can; }
    }

    HazirSilah Aktif => yon ? yon.Aktif : tekSilah;

    void HedefGeldi(VantaGorev.Hedef h) { toastSira.Enqueue((h, false)); }
    void HedefBitti(VantaGorev.Hedef h) { toastSira.Enqueue((h, true)); }
    void Olay() { sonOlay = Time.time; }
    void Cal(AudioClip c, float v) { if (c && ses) ses.PlayOneShot(c, v); }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        // can: yumuşak gösterim + geride kalan iz (kayıp bir an durur, sonra erir)
        if (can)
        {
            float c = Mathf.Max(0f, can.can);
            if (oncekiCan >= 0f && c < oncekiCan - 0.01f) { Olay(); izBekle = 0.55f; }
            if (oncekiCan >= 0f && c > oncekiCan + 0.5f) Olay();
            oncekiCan = c;
            canGor = Mathf.MoveTowards(canGor, c, dt * 160f);
            izBekle -= dt; if (izBekle <= 0f) izCan = Mathf.MoveTowards(izCan, c, dt * 30f); if (izCan < c) izCan = c;
            // zırh plakası kırıldı mı (her plaka 33,3)
            float z = can.zirh;
            if (oncekiZirh >= 0f)
            {
                int once = Mathf.CeilToInt(oncekiZirh / 33.34f - 0.001f), simdi = Mathf.CeilToInt(z / 33.34f - 0.001f);
                for (int i = simdi; i < once && i < 3; i++) { plakaFlas[i] = 1f; Cal(sPlaka, 0.8f); }
                if (Mathf.Abs(z - oncekiZirh) > 0.01f) Olay();
            }
            oncekiZirh = z;
        }
        for (int i = 0; i < 3; i++) plakaFlas[i] = Mathf.Max(0f, plakaFlas[i] - dt * 1.6f);
        // silah ve mermi
        var s = Aktif;
        int aktifNo = yon ? yon.aktif : 0;
        if (s != oncekiSilah || aktifNo != oncekiAktif)
        {
            if (oncekiSilah != null) { kartT = 0f; kartSilah = s; Cal(sDegistir, 0.6f); }
            oncekiSilah = s; oncekiAktif = aktifNo; Olay();
        }
        if (s && s.mermi != oncekiMermi) { if (oncekiMermi >= 0 && s.mermi < oncekiMermi) { sonAtis = Time.time; atisVurgu = 1f; } oncekiMermi = s.mermi; Olay(); }
        if (s && s.Degistiriyor) Olay();
        atisVurgu = Mathf.MoveTowards(atisVurgu, 0f, dt * 6f);
        kartT += dt;
        // kümenin görünürlüğü
        bool hep = can && can.can < 50f;
        float hedefA = (Time.time - sonOlay < 4f || hep) ? 1f : 0f;
        kumeAlfa = Mathf.MoveTowards(kumeAlfa, hedefA, dt * (hedefA > kumeAlfa ? 5f : 0.9f));
        // nabız: can düştükçe hızlanır (72 → 150 vuruş/dk)
        float k = can ? Mathf.Clamp01(1f - can.can / 100f) : 0f;
        nabizFaz += dt * Mathf.Lerp(72f, 150f, k) / 60f;
        altT += dt; ipT += dt; bsT += dt;
        // görev bildirimi sırası
        toastT += dt;
        if (toastT > 6.2f && toastSira.Count > 0) { var (h, b) = toastSira.Dequeue(); toastHedef = h; toastBitti = b; toastT = 0f; Cal(sHedef, b ? 0.5f : 0.8f); }
    }

    bool SinematikVar()
    {
        if (sinematikler != null) foreach (var v in sinematikler) if (v && v.Oynuyor) return true;
        return false;
    }

    bool Gorunur()
    {
        if (!kontrol) return false;
        if (OyunMenu.Acik && !OyunMenu.DurakAcik) return false;
        return true;
    }

    // ---------------------------------------------------------------- çizim
    float u;
    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || !Gorunur()) return;
        GUI.depth = 10;
        GL.PushMatrix(); GL.LoadPixelMatrix(0, Screen.width, Screen.height, 0);
        Ciz(Screen.width, Screen.height);
        GL.PopMatrix();
    }

    /// <summary>Bütün HUD'u etkin hedefe (ekran ya da RenderTexture) çizer; GL piksel matrisi (sol üst köken) kurulu olmalı.</summary>
    public void Ciz(float W, float H)
    {
        if (sBuyuk == null || stilH != (int)H) Stiller((int)H);
        u = H / 1080f;
        if (OyunMenu.DurakAcik) { DurakPaneli(W, H); return; }
        bool oyun = !Gizli && !SinematikVar() && !(can && can.olu) && kontrol.isActiveAndEnabled;
        if (oyun)
        {
            DusukCan(W, H);
            Nisangah(W, H);
            Kume(W, H);
            SilahKarti(W, H);
            GorevBildirimi(W, H);
        }
        if (Karartma > 0.001f) Kutu(new Rect(-2, -2, W + 4, H + 4), new Color(0, 0, 0, Mathf.Clamp01(Karartma)), 0);
        BaslikKarti(W, H);
        AltyaziCiz(W, H);
        if (oyun) IpucuCiz(W, H);
    }

    // ---- bölüm başlığı: büyük harf aralıklı başlık + sol altta daktilo
    void BaslikKarti(float W, float H)
    {
        if (bsT > bsSure || string.IsNullOrEmpty(bsBuyuk)) return;
        float a = Mathf.Clamp01(bsT / 1.2f) * Mathf.Clamp01((bsSure - bsT) / 1.2f);
        float acil = 1f - Mathf.Pow(1f - Mathf.Clamp01(bsT / 2.5f), 3f);
        var st = new Stil { f = bebas ? bebas : barlow, boy = Mathf.RoundToInt(150f * u) };
        Yazi(new Rect(0, H * 0.5f - 80 * u, W, 160 * u), bsBuyuk, st, new Color(KUM.r * 1.05f, KUM.g * 1.02f, KUM.b, a), TextAnchor.MiddleCenter, Mathf.Lerp(40f, 14f, acil) * u);
        if (!string.IsNullOrEmpty(bsDaktilo))
        {
            float n = Mathf.Max(0f, (bsT - 1.4f) * 22f); int k = Mathf.Min(bsDaktilo.Length, (int)n);
            string ss = bsDaktilo.Substring(0, k) + ((k < bsDaktilo.Length && (int)(bsT * 6) % 2 == 0) ? "▌" : "");
            var ms = new Stil { f = mono ? mono : interOrta, boy = Mathf.RoundToInt(22f * u) };
            Yazi(new Rect(70 * u, H - 110 * u, W, 30 * u), ss, ms, new Color(KREM.r, KREM.g, KREM.b, a), TextAnchor.MiddleLeft, 1.5f * u);
        }
    }

    // ---- altyazı
    void AltyaziCiz(float W, float H)
    {
        if (altT > altSure || string.IsNullOrEmpty(altMetin)) return;
        float a = Mathf.Clamp01(altT / 0.15f) * Mathf.Clamp01((altSure - altT) / 0.3f);
        float y = H - 150f * u;
        float tw = YaziGenislik(altMetin, sListe, 0f), kw = string.IsNullOrEmpty(altKim) ? 0f : YaziGenislik(altKim, sAd, 3f * u) + 14f * u;
        float bw = Mathf.Min(W * 0.8f, tw + kw + 48f * u);
        Kutu(new Rect(W * 0.5f - bw * 0.5f, y - 6 * u, bw, 38 * u), new Color(0, 0, 0, 0.42f * a), 8f * u);
        float x = W * 0.5f - (tw + kw) * 0.5f;
        if (kw > 0f) Yazi(new Rect(x, y - 6 * u, kw, 38 * u), altKim, sAd, new Color(KUM.r, KUM.g, KUM.b, a), TextAnchor.MiddleLeft, 3f * u, false);
        Yazi(new Rect(x + kw, y - 6 * u, tw + 4, 38 * u), altMetin, sListe, new Color(KREM.r, KREM.g, KREM.b, a), TextAnchor.MiddleLeft, 0f, false);
    }

    // ---- tuş ipucu
    void IpucuCiz(float W, float H)
    {
        if (ipT > ipSure || string.IsNullOrEmpty(ipMetin)) return;
        float a = Mathf.Clamp01(ipT / 0.25f) * Mathf.Clamp01((ipSure - ipT) / 0.4f);
        float y = H - 225f * u, kh = 30f * u;
        float tw = YaziGenislik(ipMetin, sListe, 0f), kw = Mathf.Max(kh, YaziGenislik(ipTus, sAd, 0f) + 16f * u);
        float x = W * 0.5f - (kw + 12f * u + tw) * 0.5f;
        Kutu(new Rect(x - 1.5f * u, y - 1.5f * u, kw + 3f * u, kh + 3f * u), new Color(KREM.r, KREM.g, KREM.b, 0.85f * a), 6f * u);
        Kutu(new Rect(x, y, kw, kh), new Color(0.08f, 0.07f, 0.06f, 0.9f * a), 5f * u);
        Yazi(new Rect(x, y, kw, kh), ipTus, sAd, new Color(KREM.r, KREM.g, KREM.b, a), TextAnchor.MiddleCenter, 0f, false);
        Yazi(new Rect(x + kw + 12f * u, y, tw + 4, kh), ipMetin, sListe, new Color(KREM.r, KREM.g, KREM.b, a), TextAnchor.MiddleLeft);
    }

    // ---- nişangâh: kalçadan atışta görünür, nişan alınca (ADS) söner; hareket ve seri ateşle açılır
    void Nisangah(float W, float H)
    {
        int stil = NisangahStil; if (stil == 5 || DurbunAcik) return;
        var s = Aktif; if (!s) return;
        float ads = Mathf.Clamp01((s.nisan - 0.55f) / 0.35f);
        if (s.Degistiriyor) ads = Mathf.Max(ads, 0.6f);
        float a = 1f - ads; if (a < 0.02f) return;
        // açılma: silahın sapması (derece) → piksel; hareket, koşu ve seri ateş büyütür
        var kam = Camera.main; float fov = kam ? kam.fieldOfView : 70f;
        float derece = s.yakin ? 0.6f : s.sapma * (1f + (kontrol ? kontrol.Hareket * 1.4f + (kontrol.Kosuyor ? 1.5f : 0f) : 0f)) + atisVurgu * 1.6f + Mathf.Min(s.Seri, 8) * 0.12f * (Time.time - sonAtis < 0.35f ? 1f : 0f);
        float hedefPx = Mathf.Tan(derece * Mathf.Deg2Rad) * (H * 0.5f) / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
        acilma = Mathf.Lerp(acilma, hedefPx, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 14f));
        float bosluk = Mathf.Max(5f * u, acilma), uz = 9f * u, kal = 2f * u;
        var c = NISANGAH_RENK[NisangahRenk]; c.a = 0.92f * a; var g = new Color(0, 0, 0, 0.55f * a);
        float cx = W * 0.5f, cy = H * 0.5f;
        void Cizgi(Rect r) { Kutu(new Rect(r.x - 1f * u, r.y - 1f * u, r.width + 2f * u, r.height + 2f * u), g, 0.6f * u); Kutu(r, c, 0.4f * u); }
        void Nokta(float boy) { Kutu(new Rect(cx - boy * 0.5f - 1f * u, cy - boy * 0.5f - 1f * u, boy + 2f * u, boy + 2f * u), g, boy); Kutu(new Rect(cx - boy * 0.5f, cy - boy * 0.5f, boy, boy), c, boy * 0.5f); }
        if (stil == 0 || stil == 1 || stil == 4)
        {
            if (stil != 4) Cizgi(new Rect(cx - kal * 0.5f, cy - bosluk - uz, kal, uz));      // üst (T'de yok)
            Cizgi(new Rect(cx - kal * 0.5f, cy + bosluk, kal, uz));                        // alt
            Cizgi(new Rect(cx - bosluk - uz, cy - kal * 0.5f, uz, kal));                   // sol
            Cizgi(new Rect(cx + bosluk, cy - kal * 0.5f, uz, kal));                        // sağ
            if (stil == 1) Nokta(3f * u);
        }
        else if (stil == 2) Nokta(4.5f * u);
        else if (stil == 3)
        {
            float r = bosluk + 6f * u; int n = 40;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n; var p = new Vector2(cx + Mathf.Cos(a0) * r, cy + Mathf.Sin(a0) * r);
                Kutu(new Rect(p.x - 1.2f * u, p.y - 1.2f * u, 2.4f * u, 2.4f * u), c, 1.2f * u);
            }
            Nokta(3.5f * u);
        }
    }

    // ---- 7A: düşük can — kırmızı kenarlar kalp atışıyla atar
    void DusukCan(float W, float H)
    {
        if (!can) return;
        float k = Mathf.Clamp01((35f - can.can) / 28f); if (k <= 0f) return;
        float f = nabizFaz % 1f, vurus = Mathf.Exp(-f * 9f) + 0.55f * Mathf.Exp(-Mathf.Max(0f, f - 0.18f) * 11f) * (f > 0.18f ? 1f : 0f);
        Resim(new Rect(0, 0, W, H), vinyet, new Color(0.55f, 0.02f, 0.0f, Mathf.Clamp01(k * (0.42f + 0.33f * vurus))));
    }

    // ---- sağ alt küme: 3A mermi + 2C zırh + 1B can
    void Kume(float W, float H)
    {
        float a = kumeAlfa; if (a < 0.01f) return;
        float R = W - 54f * u, alt = H - 46f * u;
        // 1B can çizgisi + nabız
        float barW = 250f * u, barH = 5f * u, barY = alt - barH;
        float barX = R - barW;
        float oran = can ? Mathf.Clamp01(canGor / 100f) : 1f, iz = can ? Mathf.Clamp01(izCan / 100f) : 1f;
        bool dusuk = can && can.can < 30f;
        float vur = Mathf.Exp(-(nabizFaz % 1f) * 8f);
        Color dolgu = dusuk ? Color.Lerp(KREM, KIRMIZI, 0.55f + 0.45f * vur) : KREM;
        Kutu(new Rect(barX, barY, barW, barH), new Color(KREM.r, KREM.g, KREM.b, 0.22f * a), barH * 0.5f);
        Kutu(new Rect(barX, barY, barW * iz, barH), new Color(1f, 0.93f, 0.85f, 0.45f * a), barH * 0.5f);
        Resim(new Rect(barX - 8 * u, barY - 8 * u, barW * oran + 16 * u, barH + 16 * u), parlama, new Color(dolgu.r, dolgu.g, dolgu.b, 0.35f * a));
        Kutu(new Rect(barX, barY, barW * oran, barH), new Color(dolgu.r, dolgu.g, dolgu.b, a), barH * 0.5f);
        // nabız (EKG): kalp atışıyla kayar
        float eW = 62f * u, eH = 24f * u; var er = new Rect(barX - eW - 12f * u, barY + barH * 0.5f - eH * 0.5f, eW, eH);
        Resim(er, ekg, new Color(dolgu.r, dolgu.g, dolgu.b, a * (0.75f + 0.25f * vur)), new Rect(-(nabizFaz % 1f), 0, 1, 1));
        // 2C zırh: can çizgisinin üstünde 3 bölmeli katman
        if (can)
        {
            float pY = barY - 9f * u, pH = 3.2f * u, ara = 4f * u, pW = (barW - ara * 2) / 3f;
            for (int i = 0; i < 3; i++)
            {
                float dol = Mathf.Clamp01((can.zirh - i * 33.34f) / 33.34f);
                var pr = new Rect(barX + i * (pW + ara), pY, pW, pH);
                float fl = plakaFlas[i]; if (fl > 0f) pr.x += Mathf.Sin(Time.unscaledTime * 90f) * 2.5f * u * fl;
                Kutu(pr, new Color(KUM.r, KUM.g, KUM.b, 0.2f * a), pH * 0.5f);
                if (dol > 0f) Kutu(new Rect(pr.x, pr.y, pr.width * dol, pr.height), new Color(KUM.r, KUM.g, KUM.b, a), pH * 0.5f);
                if (fl > 0f) Kutu(new Rect(pr.x - 2 * u, pr.y - 2 * u, pr.width + 4 * u, pr.height + 4 * u), Color.Lerp(KIRMIZI, Color.white, fl * 0.6f) * new Color(1, 1, 1, fl * a), pH);
            }
        }
        // 3A mermi: çizim + "27 / 90" + ad · kip
        var s = Aktif; if (!s) return;
        var b = Bilgi(s);
        float ustY = barY - 28f * u;   // etiket satırının altı
        string kip = s.yakin ? "YAKIN DÖVÜŞ" : s.otomatik ? "OTOMATİK" : s.sacma > 1 ? "POMPA" : "TEK ATIŞ";
        Yazi(new Rect(R - 400 * u, ustY - 20 * u, 400 * u, 20 * u), $"{b.ad}  ·  {kip}", sAd, new Color(KREM.r, KREM.g, KREM.b, 0.62f * a), TextAnchor.LowerRight, 3f * u);
        float sayiAlt = ustY - 22f * u, sagX = R;
        if (!s.yakin)
        {
            string yed = s.yedek >= 0 ? $"/ {s.yedek}" : "";
            var ys = YaziGenislik(yed, sKucuk, 0f);
            if (yed.Length > 0) Yazi(new Rect(sagX - ys, sayiAlt - 30 * u, ys, 30 * u), yed, sKucuk, new Color(KREM.r, KREM.g, KREM.b, 0.62f * a), TextAnchor.LowerRight);
            sagX -= ys + (yed.Length > 0 ? 8f * u : 0f);
            float bos = s.mermi <= Mathf.Max(2, s.sarjorKapasite / 5) ? 1f : 0f;
            var mc = Color.Lerp(KREM, KIRMIZI, bos * 0.8f);
            string m = s.mermi.ToString();
            var ms = YaziGenislik(m, sBuyuk, 0f);
            float sic = atisVurgu * 3f * u;
            Yazi(new Rect(sagX - ms, sayiAlt - 66 * u - sic, ms, 66 * u), m, sBuyuk, new Color(mc.r, mc.g, mc.b, a), TextAnchor.LowerRight);
            sagX -= ms + 18f * u;
        }
        // küçük çizim (kart açıkken gizli)
        if (b.cizim != null && cizimler.TryGetValue(b.cizim, out var tx) && kartT > 2.3f)
        {
            float ch = 50f * u, cw = ch * tx.width / tx.height; if (cw > 190f * u) { cw = 190f * u; ch = cw * tx.height / tx.width; }
            Resim(new Rect(sagX - cw, sayiAlt - ch - 4 * u, cw, ch), tx, new Color(1, 1, 1, a));
        }
    }

    // ---- 4A: silah değişim kartı (kartsız; çizim kendi parlamasıyla)
    void SilahKarti(float W, float H)
    {
        if (kartT > 2.6f || !kartSilah) return;
        var b = Bilgi(kartSilah);
        float gir = Mathf.Clamp01(kartT / 0.28f), cik = Mathf.Clamp01((2.6f - kartT) / 0.45f), a = Mathf.Min(gir, cik);
        float e = 1f - Mathf.Pow(1f - gir, 3f), kay = (1f - e) * 70f * u;
        float R = W - 54f * u + kay, alt = H - 46f * u - 130f * u;
        float y = alt;
        // slot noktaları
        if (yon && yon.silahlar != null)
        {
            var sahip = new List<int>(); for (int i = 0; i < yon.silahlar.Length; i++) if (yon.silahlar[i] && yon.Sahip(i)) sahip.Add(i);
            float x = R; for (int j = sahip.Count - 1; j >= 0; j--)
            {
                bool akt = sahip[j] == yon.aktif; float w = akt ? 26f * u : 10f * u;
                x -= w; Kutu(new Rect(x, y - 6 * u, w, 6 * u), new Color(KREM.r, KREM.g, KREM.b, (akt ? 1f : 0.3f) * a), 3f * u); x -= 7f * u;
            }
            y -= 16f * u;
        }
        Yazi(new Rect(R - 500 * u, y - 18 * u, 500 * u, 18 * u), b.tur, sAd, new Color(KREM.r, KREM.g, KREM.b, 0.6f * a), TextAnchor.LowerRight, 3f * u);
        y -= 20f * u;
        Yazi(new Rect(R - 500 * u, y - 36 * u, 500 * u, 36 * u), b.ad, sBaslik, new Color(KREM.r, KREM.g, KREM.b, a), TextAnchor.LowerRight, 2f * u);
        y -= 44f * u;
        if (b.cizim != null && cizimler.TryGetValue(b.cizim, out var tx))
        {
            float ch = 120f * u, cw = ch * tx.width / tx.height; if (cw > 420f * u) { cw = 420f * u; ch = cw * tx.height / tx.width; }
            float pop = 1f + 0.06f * Mathf.Sin(Mathf.Clamp01(kartT / 0.35f) * Mathf.PI);
            var r = new Rect(R - cw * pop, y - ch * pop, cw * pop, ch * pop);
            Resim(r, tx, new Color(1, 1, 1, a));
        }
    }

    // ---- 6B: yeni hedef — üst orta, sinematik
    void GorevBildirimi(float W, float H)
    {
        if (toastHedef == null || toastT > 6f) return;
        float a = Mathf.Clamp01(toastT / 0.5f) * Mathf.Clamp01((6f - toastT) / 1f);
        float acil = 1f - Mathf.Pow(1f - Mathf.Clamp01(toastT / 1.1f), 3f);
        float y = 56f * u, cx = W * 0.5f;
        string ust = toastBitti ? "HEDEF TAMAMLANDI" : "YENİ HEDEF";
        float uw = YaziGenislik(ust, sAd, 4f * u);
        float cizgi = 80f * u * acil;
        Kutu(new Rect(cx - uw * 0.5f - 14 * u - cizgi, y + 9 * u, cizgi, 1.2f * u), new Color(KREM.r, KREM.g, KREM.b, 0.6f * a), 0);
        Kutu(new Rect(cx + uw * 0.5f + 14 * u, y + 9 * u, cizgi, 1.2f * u), new Color(KREM.r, KREM.g, KREM.b, 0.6f * a), 0);
        Yazi(new Rect(cx - 300 * u, y, 600 * u, 20 * u), ust, sAd, new Color(KUM.r, KUM.g, KUM.b, a), TextAnchor.MiddleCenter, 4f * u);
        float aralik = Mathf.Lerp(14f, 3f, acil) * u;
        string bas = (toastBitti ? "✓  " : "") + toastHedef.baslik.ToUpperInvariant();
        Yazi(new Rect(cx - 700 * u, y + 24 * u, 1400 * u, 48 * u), bas, sBaslik, new Color(KREM.r, KREM.g, KREM.b, a), TextAnchor.MiddleCenter, aralik, true);
        if (!string.IsNullOrEmpty(toastHedef.alt) && !toastBitti)
            Yazi(new Rect(cx - 600 * u, y + 76 * u, 1200 * u, 24 * u), toastHedef.alt, sAlt, new Color(KREM.r, KREM.g, KREM.b, 0.65f * a * acil), TextAnchor.MiddleCenter);
    }

    // ---- ESC: görevler + kişiler
    void DurakPaneli(float W, float H)
    {
        float x = W * 0.6f, y = H * 0.16f, w = W * 0.32f;
        int satir = Mathf.Max(1, VantaGorev.Hedefler.Count) + (VantaGorev.Kisiler.Count > 0 ? VantaGorev.Kisiler.Count + 2 : 0);
        float h = 90f * u + satir * 44f * u;
        Kutu(new Rect(x - 28 * u, y - 24 * u, w + 56 * u, h + 48 * u), new Color(0.05f, 0.04f, 0.035f, 0.55f), 14f * u);
        Yazi(new Rect(x, y, w, 30 * u), "GÖREVLER", sBaslik, KREM, TextAnchor.UpperLeft, 3f * u);
        Kutu(new Rect(x, y + 42 * u, 60 * u, 2 * u), KUM, 1f * u);
        y += 62f * u;
        if (VantaGorev.Hedefler.Count == 0) { Yazi(new Rect(x, y, w, 26 * u), "—", sListe, new Color(1, 1, 1, 0.5f), TextAnchor.UpperLeft); y += 44f * u; }
        foreach (var g in VantaGorev.Hedefler)
        {
            var c = g.bitti ? new Color(KREM.r, KREM.g, KREM.b, 0.45f) : KREM;
            Yazi(new Rect(x, y, 30 * u, 26 * u), g.bitti ? "✓" : "•", sListe, g.bitti ? KUM : KREM, TextAnchor.UpperLeft);
            Yazi(new Rect(x + 28 * u, y, w - 28 * u, 26 * u), g.baslik, sListe, c, TextAnchor.UpperLeft);
            if (!string.IsNullOrEmpty(g.alt)) Yazi(new Rect(x + 28 * u, y + 22 * u, w - 28 * u, 20 * u), g.alt, sAlt, new Color(KREM.r, KREM.g, KREM.b, 0.5f), TextAnchor.UpperLeft);
            y += 44f * u;
        }
        if (VantaGorev.Kisiler.Count == 0) return;
        y += 16f * u;
        Yazi(new Rect(x, y, w, 24 * u), "KİŞİLER", sAd, new Color(KUM.r, KUM.g, KUM.b, 1f), TextAnchor.UpperLeft, 4f * u);
        y += 30f * u;
        foreach (var k in VantaGorev.Kisiler)
        {
            var (etiket, renk) = k.durum == VantaGorev.Durum.Kurtarildi ? ("KURTARILDI", new Color(0.55f, 0.78f, 0.55f)) : k.durum == VantaGorev.Durum.Tutuklandi ? ("TUTUKLANDI", KUM) : ("KAYBEDİLDİ", KIRMIZI);
            Kutu(new Rect(x + 4 * u, y + 9 * u, 8 * u, 8 * u), renk, 4f * u);
            Yazi(new Rect(x + 28 * u, y, w * 0.6f, 26 * u), k.ad, sListe, KREM, TextAnchor.UpperLeft);
            Yazi(new Rect(x, y + 3 * u, w, 26 * u), etiket, sAd, renk, TextAnchor.UpperRight, 3f * u);
            y += 34f * u;
        }
    }

    // ---------------------------------------------------------------- yardımcılar (GL: ekran ya da RenderTexture)
    Material renkMat;
    void Resim(Rect r, Texture t, Color c, Rect? uv = null)
    {
        if (!t) return;
        Graphics.DrawTexture(r, t, uv ?? new Rect(0, 0, 1, 1), 0, 0, 0, 0, c * 0.5f);   // DrawTexture'da nötr renk 0,5
    }

    static readonly List<Vector2> kenar = new List<Vector2>(64);
    /// <summary>Yuvarlak köşeli dolu kutu: merkezden yelpaze + 1 px yumuşak kenar (anti-alias).</summary>
    void Kutu(Rect r, Color c, float yaricap)
    {
        if (r.width <= 0f || r.height <= 0f || c.a <= 0.001f) return;
        if (!renkMat)
        {
            renkMat = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave };
            renkMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); renkMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            renkMat.SetInt("_Cull", 0); renkMat.SetInt("_ZWrite", 0); renkMat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
        }
        float y = Mathf.Clamp(yaricap, 0f, Mathf.Min(r.width, r.height) * 0.5f);
        kenar.Clear();
        int n = y > 0.5f ? Mathf.Clamp(Mathf.CeilToInt(y * 0.8f), 3, 12) : 1;
        Vector2[] mer = { new Vector2(r.xMax - y, r.y + y), new Vector2(r.xMax - y, r.yMax - y), new Vector2(r.x + y, r.yMax - y), new Vector2(r.x + y, r.y + y) };
        float[] bas = { -90f, 0f, 90f, 180f };
        for (int k = 0; k < 4; k++)
            for (int i = 0; i <= n; i++) { float aci = (bas[k] + 90f * i / n) * Mathf.Deg2Rad; kenar.Add(mer[k] + new Vector2(Mathf.Cos(aci), Mathf.Sin(aci)) * y); }
        var m = r.center; var c0 = new Color(c.r, c.g, c.b, 0f);
        renkMat.SetPass(0);
        GL.Begin(GL.TRIANGLES);
        for (int i = 0; i < kenar.Count; i++)
        {
            var p = kenar[i]; var q = kenar[(i + 1) % kenar.Count];
            GL.Color(c); GL.Vertex3(m.x, m.y, 0); GL.Vertex3(p.x, p.y, 0); GL.Vertex3(q.x, q.y, 0);
            // yumuşak kenar şeridi: dışa 1 px, saydama
            var np = (p - m); var nq = (q - m);
            var dp = p + Yon(p, r, y) * 0.9f; var dq = q + Yon(q, r, y) * 0.9f;
            GL.Color(c); GL.Vertex3(p.x, p.y, 0); GL.Vertex3(q.x, q.y, 0); GL.Color(c0); GL.Vertex3(dq.x, dq.y, 0);
            GL.Color(c); GL.Vertex3(p.x, p.y, 0); GL.Color(c0); GL.Vertex3(dq.x, dq.y, 0); GL.Vertex3(dp.x, dp.y, 0);
        }
        GL.End();
    }

    static Vector2 Yon(Vector2 p, Rect r, float y)
    {   // kenar noktasının dış normali (köşede yay merkezinden, düz kenarda eksene dik)
        var ic = new Vector2(Mathf.Clamp(p.x, r.x + y, r.xMax - y), Mathf.Clamp(p.y, r.y + y, r.yMax - y));
        var d = p - ic; if (d.sqrMagnitude < 1e-6f) { var cc = r.center; d = p - cc; d = Mathf.Abs(d.x / r.width) > Mathf.Abs(d.y / r.height) ? new Vector2(Mathf.Sign(d.x), 0) : new Vector2(0, Mathf.Sign(d.y)); }
        return d.normalized;
    }

    // ---- yazı: yazı tipi atlasından glifler (IMGUI gerektirmez)
    class Stil { public Font f; public int boy; }
    Stil sBuyuk, sKucuk, sAd, sBaslik, sAlt, sListe;

    float YaziGenislik(string s, Stil st, float aralik)
    {
        if (st == null || !st.f || string.IsNullOrEmpty(s)) return 0;
        st.f.RequestCharactersInTexture(s, st.boy);
        float t = 0; int n = 0;
        foreach (var ch in s) { if (st.f.GetCharacterInfo(ch, out var ci, st.boy)) t += ci.advance; t += aralik; n++; }
        return n > 0 ? t - aralik : 0f;
    }

    /// <summary>Gölgeli yazı; aralik: harf aralığı (px).</summary>
    void Yazi(Rect r, string s, Stil st, Color c, TextAnchor hiza, float aralik = 0f, bool gol = true)
    {
        if (st == null || !st.f || string.IsNullOrEmpty(s) || c.a <= 0.001f) return;
        float tw = YaziGenislik(s, st, aralik);
        int h = (int)hiza;   // 0..8: Upper/Middle/Lower × Left/Center/Right
        int yat = h % 3, dik = h / 3;
        float x = yat == 0 ? r.x : yat == 2 ? r.xMax - tw : r.center.x - tw * 0.5f;
        float taban = dik == 0 ? r.y + st.boy * 0.8f : dik == 2 ? r.yMax - st.boy * 0.1f : r.center.y + st.boy * 0.35f;
        if (gol) Glifler(s, st, x + 1.5f * u, taban + 2f * u, aralik, new Color(0, 0, 0, GOLGE.a * c.a));
        Glifler(s, st, x, taban, aralik, c);
    }

    void Glifler(string s, Stil st, float x, float taban, float aralik, Color c)
    {
        st.f.RequestCharactersInTexture(s, st.boy);
        st.f.material.SetPass(0);
        GL.Begin(GL.QUADS); GL.Color(c);
        foreach (var ch in s)
        {
            if (!st.f.GetCharacterInfo(ch, out var ci, st.boy)) { x += aralik; continue; }
            float x0 = x + ci.minX, x1 = x + ci.maxX, y0 = taban - ci.maxY, y1 = taban - ci.minY;
            GL.TexCoord(ci.uvTopLeft); GL.Vertex3(x0, y0, 0);
            GL.TexCoord(ci.uvTopRight); GL.Vertex3(x1, y0, 0);
            GL.TexCoord(ci.uvBottomRight); GL.Vertex3(x1, y1, 0);
            GL.TexCoord(ci.uvBottomLeft); GL.Vertex3(x0, y1, 0);
            x += ci.advance + aralik;
        }
        GL.End();
    }

    int stilH;
    void Stiller(int H)
    {
        stilH = H; float uu = H / 1080f;
        Stil S(Font f, float boy) => new Stil { f = f, boy = Mathf.Max(8, Mathf.RoundToInt(boy * uu)) };
        sBuyuk = S(interInce, 64); sKucuk = S(interInce, 24); sAd = S(barlow, 16); sBaslik = S(barlow, 40); sAlt = S(interOrta, 16); sListe = S(interOrta, 20);
    }

    void DokulariUret()
    {
        // yumuşak parlama (çizgi arkası)
        int n = 64; parlama = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float dx = Mathf.Abs(x + 0.5f - n * 0.5f) / (n * 0.5f), dy = Mathf.Abs(y + 0.5f - n * 0.5f) / (n * 0.5f);
            float d = Mathf.Max(dx * dx, dy) ; parlama.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1f - d), 2f)));
        }
        parlama.Apply();
        // düşük can kenar kararması
        n = 256; vinyet = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f, r = Mathf.Sqrt(dx * dx * 0.8f + dy * dy * 1.1f);
            vinyet.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((r - 0.55f) / 0.6f))));
        }
        vinyet.Apply();
        // EKG dalgası (yatayda tekrar eder)
        int ew = 256, eh = 64; ekg = new Texture2D(ew, eh, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
        var px = new Color[ew * eh]; for (int i = 0; i < px.Length; i++) px[i] = new Color(1, 1, 1, 0);
        float Dalga(float t)
        {   // P · QRS · T
            float v = 0f;
            v += 0.10f * Mathf.Exp(-Mathf.Pow((t - 0.30f) / 0.025f, 2));
            v -= 0.12f * Mathf.Exp(-Mathf.Pow((t - 0.40f) / 0.008f, 2));
            v += 0.80f * Mathf.Exp(-Mathf.Pow((t - 0.43f) / 0.010f, 2));
            v -= 0.25f * Mathf.Exp(-Mathf.Pow((t - 0.46f) / 0.010f, 2));
            v += 0.18f * Mathf.Exp(-Mathf.Pow((t - 0.62f) / 0.040f, 2));
            return v;
        }
        float onceki = Dalga(0f);
        for (int x = 0; x < ew; x++)
        {
            float t = x / (float)ew, v = Dalga(t);
            float y0 = eh * 0.38f + onceki * eh * 0.55f, y1 = eh * 0.38f + v * eh * 0.55f;
            float lo = Mathf.Min(y0, y1) - 2.2f, hi = Mathf.Max(y0, y1) + 2.2f;
            for (int y = Mathf.Max(0, (int)lo); y < Mathf.Min(eh, (int)hi + 1); y++)
            {
                float d = y < Mathf.Min(y0, y1) ? Mathf.Min(y0, y1) - y : y > Mathf.Max(y0, y1) ? y - Mathf.Max(y0, y1) : 0f;
                float al = Mathf.Clamp01(2.2f - d) / 2.2f; al = Mathf.Clamp01(al * 1.6f);
                var p = px[y * ew + x]; p.a = Mathf.Max(p.a, al); px[y * ew + x] = p;
            }
            onceki = v;
        }
        ekg.SetPixels(px); ekg.Apply();
    }
}
