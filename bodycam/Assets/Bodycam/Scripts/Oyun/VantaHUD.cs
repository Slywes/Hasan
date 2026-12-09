using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// VANTA oyun içi arayüzü — bütün bölümlerde ortak; sahnede bodycam oyuncusu varsa kendiliğinden kurulur. GL ile çizilir (OnGUI ya da RenderTexture).
/// Onaylanan son tasarım (gerçek boyut):
///  • Sağ alt küme: 3A mermi (silah çizimi + fişek + büyük sayı + yedek şarjör simgeleri, altında ad · kip) · 2B zırh (plaka + "2/3" + kum renkli 3 bölme)
///    · 1A can (kalp + çubuk, kayıp kırmızı iz olarak erir; EKG yok). Olay olunca belirir, 4 sn boşta kalınca söner; can düşükse hep görünür.
///  • B2 düşük can: saydam kırmızı damar dokusu (~%32) + kenar kararması + hafif nabız; renk solması OyuncuYara'da. Sağ altta kalp yok.
///  • 5A altyazı: konuşan kendi renginde, telsiz repliklerinde telsiz simgesi; ayarlar: açık/kapalı, boy, ad, arka plan.
///  • B tuş ipucu: yuvarlak kabarcık + basılı tutma halkası; yalnız etkileşilebilir şeye bakarken (sivile "Bağır").
///  • 6B yeni hedef bildirimi (üst orta) · 4A silah değişim kartı · CoD tarzı dinamik nişangâh (6 stil, 5 renk).
///  • ESC (hikâye): solda ana menü tarzı liste + bölüm adı, sağda Deniz'in defteri (hedefler + İNSANLAR).
/// Gerçekçi mermi sistemi yok: şarjör değişimi her zaman tam doldurur.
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
    static string altKim, altMetin; static float altT = 99f, altSure; static bool altTelsiz;
    /// <summary>Alt ortada altyazı; kim: konuşanın adı (boş olabilir).</summary>
    public static void Altyazi(string kim, string metin, float sure, bool telsiz = false) { altKim = kim; altMetin = metin; altSure = Mathf.Max(1.2f, sure); altT = 0f; altTelsiz = telsiz; }
    // tuş ipucu: "[F] Bağır"
    static string ipTus, ipMetin; static float ipT = 99f, ipSure;
    public static void Ipucu(string tus, string metin, float sure = 4f) { ipTus = tus; ipMetin = metin; ipSure = sure; ipT = 0f; }
    // bölüm başlık kartı: ortada büyük başlık (kum altını), sol altta daktilo satırı
    static string bsBuyuk, bsDaktilo, bsUst, bsAlt; static float bsT = 99f, bsSure;
    /// <summary>Bölüm kartı: ust = küçük üst satır ("PROLOG", "BÖLÜM I"), buyuk = ad, alt = yerel ad ("Duran Saat"), daktilo = sol alt yer/saat.</summary>
    public static void Baslik(string buyuk, string daktilo, float sure = 7f, string ust = null, string alt = null) { bsBuyuk = buyuk; bsDaktilo = daktilo; bsSure = sure; bsUst = ust; bsAlt = alt; bsT = 0f; }
    // otomatik kayıt göstergesi: sağ üst (silah kümesi sağ altta, görev bildirimi üst ortada, altyazı alt ortada — çakışmaz)
    static float kayitT = 99f;
    /// <summary>"KAYDEDİLİYOR · Kontrol noktası" — VANTA V simgesi alttan dolar; en az 1,5 sn görünür.</summary>
    public static void KayitGoster() { kayitT = 0f; }

    // ---------- kendiliğinden kurulum ----------
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Baslat() { SceneManager.sceneLoaded += (_, __) => Kur(); Kur(); }
    static void Kur()
    {
        Gizli = false; Karartma = 0f; altT = ipT = bsT = 99f; kayitT = 99f;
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
    Font barlow, interInce, interOrta, bebas, mono, cinzel;
    Texture2D parlama, vinyet, egim, damar, vLogo; readonly Dictionary<string, Texture2D> cizimler = new Dictionary<string, Texture2D>(), ikonlar = new Dictionary<string, Texture2D>();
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
        cinzel = Resources.Load<Font>("VantaHUD/Yazi/Cinzel");
        foreach (var ad in new[] { "tufek", "ak", "pompali", "tabanca", "bicak" }) { var t = Resources.Load<Texture2D>("VantaHUD/Silahlar/" + ad); if (t) cizimler[ad] = t; }
        foreach (var ad in new[] { "kalp", "plaka", "fisek", "sarjor", "telsiz", "megafon", "egil", "saat" }) { var t = Resources.Load<Texture2D>("VantaHUD/Ikon/" + ad); if (t) ikonlar[ad] = t; }
        damar = Resources.Load<Texture2D>("VantaHUD/damar_kenar"); vLogo = Resources.Load<Texture2D>("VantaHUD/Ikon/v_logo");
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
        // sabit adımlı kayıtta (Time.captureFramerate) HUD süreleri oyun zamanıyla aksın; normalde duraklatmadan bağımsız gerçek zaman
        float dt = Time.captureFramerate > 0 ? Time.deltaTime : Time.unscaledDeltaTime;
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
        altT += dt; ipT += dt; bsT += dt; kayitT += dt;
        IpucuGuncelle(dt);
        DurakGirdi();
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
            HedefIsareti(W, H);
        }
        if (Karartma > 0.001f) Kutu(new Rect(-2, -2, W + 4, H + 4), new Color(0, 0, 0, Mathf.Clamp01(Karartma)), 0);
        BaslikKarti(W, H);
        AltyaziCiz(W, H);
        KayitCiz(W, H);
        if (oyun) IpucuCiz(W, H);
    }

    // ---- CoD tarzı hedef işareti: bir sonraki görev noktası (elmas + metre); ekran dışındaysa kenarda yön gösterir
    void HedefIsareti(float W, float H)
    {
        var akis = PrologAkisi.Ornek; if (!akis || akis.Bitti) return;
        var h = akis.HedefNokta; var kam = Camera.main; if (!h.HasValue || !kam) return;
        var hedef = h.Value + Vector3.up * 1.0f; float m = Vector3.Distance(kam.transform.position, hedef);
        if (m < 3f) return;
        var v = kam.WorldToViewportPoint(hedef); bool arkada = v.z < 0f;
        if (arkada) { v.x = 1f - v.x; v.y = 1f - v.y; }
        float x = v.x * W, y = (1f - v.y) * H, kenar = 60f * u;
        bool disarida = arkada || x < kenar || x > W - kenar || y < kenar || y > H - kenar;
        if (disarida)
        {   // ekranın merkezinden hedef yönüne, kenarda dur
            var yon = new Vector2(x - W * 0.5f, y - H * 0.5f); if (arkada && yon.sqrMagnitude < 1f) yon = new Vector2(0, H);
            yon.Normalize(); float sx = (W * 0.5f - kenar) / Mathf.Max(0.001f, Mathf.Abs(yon.x)), sy = (H * 0.5f - kenar) / Mathf.Max(0.001f, Mathf.Abs(yon.y));
            float t = Mathf.Min(sx, sy); x = W * 0.5f + yon.x * t; y = H * 0.5f + yon.y * t;
        }
        // nişan alırken ortadaysa saydamlaşır (görüşü kapatmasın)
        float a = 0.9f; var s = Aktif; if (s && s.NisanOran > 0.5f && Mathf.Abs(x - W * 0.5f) < 90f * u && Mathf.Abs(y - H * 0.5f) < 90f * u) a = 0.25f;
        var renk = new Color(1f, 0.82f, 0.25f, a); float d = 9f * u;
        // elmas: 45° döndürülmüş iki üçgen yerine küçük kare + gölge
        Kutu(new Rect(x - d - 1.5f * u, y - d - 1.5f * u, 2 * d + 3f * u, 2 * d + 3f * u), new Color(0, 0, 0, 0.35f * a), 3f * u);
        Kutu(new Rect(x - d, y - d, 2 * d, 2 * d), renk, 3f * u);
        Kutu(new Rect(x - d * 0.4f, y - d * 0.4f, d * 0.8f, d * 0.8f), new Color(0.1f, 0.08f, 0.02f, a), 1.5f * u);
        Yazi(new Rect(x - 60f * u, y + d + 4f * u, 120f * u, 26f * u), Mathf.RoundToInt(m) + " m", sAd, new Color(1f, 1f, 1f, a), TextAnchor.UpperCenter);
    }

    // ---- bölüm başlığı: büyük harf aralıklı başlık + sol altta daktilo
    void BaslikKarti(float W, float H)
    {
        if (bsT > bsSure || string.IsNullOrEmpty(bsBuyuk)) return;
        float a = Mathf.Clamp01(bsT / 1.2f) * Mathf.Clamp01((bsSure - bsT) / 1.2f);
        float acil = 1f - Mathf.Pow(1f - Mathf.Clamp01(bsT / 2.5f), 3f);
        var st = new Stil { f = bebas ? bebas : barlow, boy = Mathf.RoundToInt(150f * u) };
        Yazi(new Rect(0, H * 0.5f - 80 * u, W, 160 * u), bsBuyuk, st, new Color(KUM.r * 1.05f, KUM.g * 1.02f, KUM.b, a), TextAnchor.MiddleCenter, Mathf.Lerp(40f, 14f, acil) * u);
        if (!string.IsNullOrEmpty(bsUst))
        {   // üst satır: kırmızı çizgiler arasında aralıklı küçük yazı, başlıktan önce belirir
            float au = Mathf.Clamp01(bsT / 0.8f) * Mathf.Clamp01((bsSure - bsT) / 1.2f);
            var us = new Stil { f = barlow ? barlow : interOrta, boy = Mathf.RoundToInt(26f * u) };
            Yazi(new Rect(0, H * 0.5f - 128 * u, W, 36 * u), bsUst, us, new Color(KREM.r, KREM.g, KREM.b, au), TextAnchor.MiddleCenter, 9f * u);
            float cw = Mathf.Lerp(0f, 90f, acil) * u, cy = H * 0.5f - 110 * u, gw = (bsUst.Length * 26f * 0.62f + bsUst.Length * 9f) * u * 0.5f + 24 * u;
            var o = GUI.color; GUI.color = new Color(0.78f, 0.06f, 0.18f, au);
            GUI.DrawTexture(new Rect(W * 0.5f - gw - cw, cy, cw, 2 * u), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(W * 0.5f + gw, cy, cw, 2 * u), Texture2D.whiteTexture); GUI.color = o;
        }
        if (!string.IsNullOrEmpty(bsAlt))
        {
            float aa = Mathf.Clamp01((bsT - 1.0f) / 1.0f) * Mathf.Clamp01((bsSure - bsT) / 1.2f);
            var als = new Stil { f = interOrta, boy = Mathf.RoundToInt(24f * u) };
            Yazi(new Rect(0, H * 0.5f + 78 * u, W, 36 * u), bsAlt, als, new Color(KREM.r, KREM.g, KREM.b, aa * 0.85f), TextAnchor.MiddleCenter, 4f * u);
        }
        if (!string.IsNullOrEmpty(bsDaktilo))
        {
            float n = Mathf.Max(0f, (bsT - 1.4f) * 22f); int k = Mathf.Min(bsDaktilo.Length, (int)n);
            string ss = bsDaktilo.Substring(0, k) + ((k < bsDaktilo.Length && (int)(bsT * 6) % 2 == 0) ? "▌" : "");
            var ms = new Stil { f = mono ? mono : interOrta, boy = Mathf.RoundToInt(22f * u) };
            Yazi(new Rect(70 * u, H - 110 * u, W, 30 * u), ss, ms, new Color(KREM.r, KREM.g, KREM.b, a), TextAnchor.MiddleLeft, 1.5f * u);
        }
    }

    // ---- otomatik kayıt (sağ üst): koyu yumuşak hap + dolan V + "KAYDEDİLİYOR" / "Kontrol noktası"
    void KayitCiz(float W, float H)
    {
        const float SURE = 2.4f; if (kayitT > SURE) return;
        float a = Mathf.Clamp01(kayitT / 0.2f) * Mathf.Clamp01((SURE - kayitT) / 0.4f);
        var hap = new Rect(W - 226f * u, 34f * u, 186f * u, 58f * u);
        Kutu(hap, new Color(0, 0, 0, 0.45f * a), 29f * u);
        if (vLogo)
        {
            var r = new Rect(W - 210f * u, 44f * u, 30f * u, 30f * u);
            Resim(r, vLogo, new Color(KUM.r, KUM.g, KUM.b, 0.25f * a));
            float d = Mathf.Clamp01(0.06f + 0.88f * Mathf.Clamp01(kayitT / 1.5f));
            Resim(new Rect(r.x, r.yMax - r.height * d, r.width, r.height * d), vLogo, new Color(KUM.r, KUM.g, KUM.b, a), new Rect(0, 0, 1, d));
        }
        Yazi(new Rect(W - 172f * u, 44f * u, 140f * u, 20f * u), Dil.D("KAYDEDİLİYOR", "SAVING"), sAd, new Color(BEYAZ_.r, BEYAZ_.g, BEYAZ_.b, a), TextAnchor.MiddleLeft, 1.5f * u);
        Yazi(new Rect(W - 172f * u, 64f * u, 140f * u, 16f * u), Dil.D("Kontrol noktası", "Checkpoint"), sMini, new Color(KREM.r, KREM.g, KREM.b, 0.6f * a), TextAnchor.MiddleLeft, 0.5f * u);
    }
    static readonly Color BEYAZ_ = new Color(0.94f, 0.92f, 0.88f);

    // ---- 5A altyazı: konuşanın adı kendi renginde, telsiz repliklerinde telsiz simgesi.
    // Ayarlar (OYUN sekmesi): açık/kapalı, boy (küçük/orta/büyük), konuşanın adı, arka plan (yok/yarı saydam/koyu).
    public static bool AltyaziAcik { get => PlayerPrefs.GetInt("altyazi_acik", 1) == 1; set => PlayerPrefs.SetInt("altyazi_acik", value ? 1 : 0); }
    public static int AltyaziBoy { get => Mathf.Clamp(PlayerPrefs.GetInt("altyazi_boy", 1), 0, 2); set => PlayerPrefs.SetInt("altyazi_boy", value); }
    public static bool AltyaziAd { get => PlayerPrefs.GetInt("altyazi_ad", 1) == 1; set => PlayerPrefs.SetInt("altyazi_ad", value ? 1 : 0); }
    public static int AltyaziArka { get => Mathf.Clamp(PlayerPrefs.GetInt("altyazi_arka", 1), 0, 2); set => PlayerPrefs.SetInt("altyazi_arka", value); }
    public static readonly string[] ALTYAZI_BOY_AD = { "KÜÇÜK", "ORTA", "BÜYÜK" }, ALTYAZI_ARKA_AD = { "YOK", "YARI SAYDAM", "KOYU" };
    static readonly Dictionary<string, Color> KONUSAN_RENK = new Dictionary<string, Color>
    {
        { "MARCUS", new Color(0.85f, 0.70f, 0.45f) }, { "DENİZ", new Color(0.62f, 0.78f, 0.93f) }, { "DENIZ", new Color(0.62f, 0.78f, 0.93f) },
        { "PİLOT", new Color(0.62f, 0.86f, 0.56f) }, { "PILOT", new Color(0.62f, 0.86f, 0.56f) }, { "DR. BIANCHI", new Color(0.92f, 0.64f, 0.58f) },
        { "KENAN", new Color(0.80f, 0.74f, 0.95f) }, { "SORGUCU", new Color(0.78f, 0.78f, 0.76f) }, { "INTERROGATOR", new Color(0.78f, 0.78f, 0.76f) },
    };
    static Color KonusanRenk(string kim) => kim != null && KONUSAN_RENK.TryGetValue(kim.ToUpperInvariant(), out var c) ? c : KUM;
    Stil sAltMetin, sAltAd; int altBoyStil = -1;
    readonly List<string> altSatir = new List<string>(4);

    void AltyaziCiz(float W, float H)
    {
        if (!AltyaziAcik || altT > altSure || string.IsNullOrEmpty(altMetin)) return;
        int boy = AltyaziBoy;
        if (altBoyStil != boy || sAltMetin == null)
        {
            float c = boy == 0 ? 0.85f : boy == 2 ? 1.25f : 1f;
            sAltMetin = new Stil { f = interOrta ? interOrta : barlow, boy = Mathf.Max(8, Mathf.RoundToInt(21f * c * u)) };
            sAltAd = new Stil { f = barlow, boy = Mathf.Max(8, Mathf.RoundToInt(16f * c * u)) };
            altBoyStil = boy;
        }
        float a = Mathf.Clamp01(altT / 0.15f) * Mathf.Clamp01((altSure - altT) / 0.3f);
        float olc = sAltMetin.boy / (21f * u);
        bool ad = AltyaziAd && !string.IsNullOrEmpty(altKim);
        Texture ti = altTelsiz && ikonlar.TryGetValue("telsiz", out var tt) ? tt : null;
        float ih = 18f * u * olc, iw = ti ? ih * ti.width / ti.height + 10f * u : 0f;
        float kw = ad ? YaziGenislik(altKim, sAltAd, 3f * u) + 14f * u : 0f;
        // satırlara böl (en geniş satır ekranın ~%60'ı)
        float maxW = W * 0.6f - iw - kw;
        altSatir.Clear();
        var kelimeler = altMetin.Split(' '); string sat = "";
        foreach (var k in kelimeler)
        {
            string dene = sat.Length == 0 ? k : sat + " " + k;
            if (sat.Length > 0 && YaziGenislik(dene, sAltMetin, 0f) > maxW) { altSatir.Add(sat); sat = k; } else sat = dene;
        }
        if (sat.Length > 0) altSatir.Add(sat);
        float tw = 0f; foreach (var s in altSatir) tw = Mathf.Max(tw, YaziGenislik(s, sAltMetin, 0f));
        float lh = sAltMetin.boy * 1.45f, pad = 18f * u, bh = lh * altSatir.Count + 12f * u;
        float bw = iw + kw + tw + pad * 2f;
        float yAlt = H - 112f * u, y0 = yAlt - bh;
        int arka = AltyaziArka;
        if (arka > 0) Kutu(new Rect(W * 0.5f - bw * 0.5f, y0, bw, bh), new Color(0, 0, 0, (arka == 1 ? 0.42f : 0.78f) * a), 8f * u);
        float x = W * 0.5f - bw * 0.5f + pad, ilk = y0 + 6f * u;
        if (ti) Resim(new Rect(x, ilk + lh * 0.5f - ih * 0.5f, iw - 10f * u, ih), ti, new Color(1, 1, 1, a));
        if (ad) Yazi(new Rect(x + iw, ilk, kw, lh), altKim.ToUpperInvariant(), sAltAd, new Color(KonusanRenk(altKim).r, KonusanRenk(altKim).g, KonusanRenk(altKim).b, a), TextAnchor.MiddleLeft, 3f * u, arka == 0);
        for (int i = 0; i < altSatir.Count; i++)
            Yazi(new Rect(x + iw + kw, ilk + i * lh, tw + 4, lh), altSatir[i], sAltMetin, new Color(KREM.r, KREM.g, KREM.b, a), TextAnchor.MiddleLeft, 0f, arka == 0);
    }

    // ---- B tuş ipucu: yuvarlak kabarcık (tuş daire içinde, çevresinde basılı tutma halkası) + yanında koyu hap: simge + eylem (+ "BASILI TUT").
    // Yalnız etkileşilebilir bir şeye bakarken görünür (kapı, rehine, eşya; serbest sivil → "Bağır"); Ipucu() ile verilen ipucu da aynı çizimi kullanır.
    float ipAlfa, ipGOran; string ipGTus, ipGMetin, ipGIkon; bool ipGTut;

    void IpucuGuncelle(float dt)
    {
        bool goster = false;
        var et = Etkilesim.Ornek;
        string tus = Tuslar.TusAdi("etkiles").ToUpperInvariant();
        if (et && et.isActiveAndEnabled && et.Gosterilen != null)
        {
            var e = et.Gosterilen; ipGTus = tus; ipGMetin = e.Ipucu; ipGTut = e.Sure > 0f; ipGOran = Etkilesim.Ilerleme; ipGIkon = null; goster = true;
        }
        else if (et && et.isActiveAndEnabled && et.BagirHedefi) { ipGTus = tus; ipGMetin = Dil.D("Bağır", "Shout"); ipGIkon = "megafon"; ipGTut = false; ipGOran = 0f; goster = true; }
        else if (ipT < ipSure && !string.IsNullOrEmpty(ipMetin)) { ipGTus = ipTus; ipGMetin = ipMetin; ipGIkon = null; ipGTut = false; ipGOran = 0f; goster = true; }
        ipAlfa = Mathf.MoveTowards(ipAlfa, goster ? 1f : 0f, dt * (goster ? 7f : 4f));
    }

    void IpucuCiz(float W, float H)
    {
        if (ipAlfa < 0.01f || string.IsNullOrEmpty(ipGMetin)) return;
        float a = ipAlfa, cy = H * 0.6f;
        float tusW = YaziGenislik(ipGTus, sIpTus, 0f);
        float r = Mathf.Max(17f * u, tusW * 0.5f + 8f * u);
        Texture ik = ipGIkon != null && ikonlar.TryGetValue(ipGIkon, out var t) ? t : null;
        float ikH = 18f * u, ikW = ik ? ikH * ik.width / ik.height : 0f;
        float tw = YaziGenislik(ipGMetin, sIpucu, 0f);
        string tutYazi = Dil.D("BASILI TUT", "HOLD");
        float bw2 = ipGTut ? YaziGenislik(tutYazi, sMini, 2.5f * u) + 12f * u : 0f;
        float hapW = 16f * u + (ik ? ikW + 8f * u : 0f) + tw + bw2 + 16f * u, hapH = 30f * u;
        float top = 2f * r + 10f * u + hapW, x0 = W * 0.5f - top * 0.5f, cx = x0 + r;
        // daire: koyu dolgu, soluk iz halkası, kum rengi (basılı tutarken dolan) halka
        Kutu(new Rect(cx - r, cy - r, 2f * r, 2f * r), new Color(0.07f, 0.06f, 0.05f, 0.8f * a), r);
        Halka(cx, cy, r, 2.4f * u, new Color(KREM.r, KREM.g, KREM.b, 0.22f * a), 1f);
        Halka(cx, cy, r, 2.4f * u, new Color(KUM.r, KUM.g, KUM.b, a), ipGTut ? ipGOran : 1f);
        Yazi(new Rect(cx - r, cy - r, 2f * r, 2f * r), ipGTus, sIpTus, new Color(KREM.r, KREM.g, KREM.b, a), TextAnchor.MiddleCenter, 0f, false);
        // hap
        float hx = cx + r + 10f * u;
        Kutu(new Rect(hx, cy - hapH * 0.5f, hapW, hapH), new Color(0.07f, 0.06f, 0.05f, 0.72f * a), hapH * 0.5f);
        float x = hx + 16f * u;
        if (ik) { Resim(new Rect(x, cy - ikH * 0.5f, ikW, ikH), ik, new Color(1, 1, 1, a)); x += ikW + 8f * u; }
        Yazi(new Rect(x, cy - hapH * 0.5f, tw + 4, hapH), ipGMetin, sIpucu, new Color(KREM.r, KREM.g, KREM.b, a), TextAnchor.MiddleLeft, 0f, false);
        x += tw + 12f * u;
        if (ipGTut) Yazi(new Rect(x, cy - hapH * 0.5f, bw2, hapH), tutYazi, sMini, new Color(KUM.r, KUM.g, KUM.b, 0.85f * a), TextAnchor.MiddleLeft, 2.5f * u, false);
    }

    /// <summary>İnce halka; oran: saat 12'den saat yönünde dolan kısım (0..1).</summary>
    void Halka(float cx, float cy, float r, float kal, Color c, float oran)
    {
        if (oran <= 0.001f || c.a <= 0.001f) return;
        RenkMat().SetPass(0);
        int n = Mathf.Max(6, Mathf.CeilToInt(64 * oran));
        float r0 = r - kal * 0.5f, r1 = r + kal * 0.5f;
        GL.Begin(GL.TRIANGLES); GL.Color(VantaEkran.G(c));
        for (int i = 0; i < n; i++)
        {
            float a0 = (-90f + 360f * oran * i / n) * Mathf.Deg2Rad, a1 = (-90f + 360f * oran * (i + 1) / n) * Mathf.Deg2Rad;
            var p0 = new Vector2(cx + Mathf.Cos(a0) * r0, cy + Mathf.Sin(a0) * r0); var p1 = new Vector2(cx + Mathf.Cos(a0) * r1, cy + Mathf.Sin(a0) * r1);
            var q0 = new Vector2(cx + Mathf.Cos(a1) * r0, cy + Mathf.Sin(a1) * r0); var q1 = new Vector2(cx + Mathf.Cos(a1) * r1, cy + Mathf.Sin(a1) * r1);
            GL.Vertex3(p0.x, p0.y, 0); GL.Vertex3(p1.x, p1.y, 0); GL.Vertex3(q1.x, q1.y, 0);
            GL.Vertex3(p0.x, p0.y, 0); GL.Vertex3(q1.x, q1.y, 0); GL.Vertex3(q0.x, q0.y, 0);
        }
        GL.End();
    }

    // ---- nişangâh: kalçadan atışta görünür, nişan alınca (ADS) söner; hareket ve seri ateşle açılır
    void Nisangah(float W, float H)
    {
        int stil = NisangahStil; if (stil == 5 || DurbunAcik) return;
        var s = Aktif; if (!s) return;
        float ads = Mathf.Clamp01((s.nisan - 0.55f) / 0.35f);
        if (s.Degistiriyor) ads = Mathf.Max(ads, 0.6f);
        // CoD: tam nişanda ekranın ortasında küçük kırmızı nokta (holografik işaretle çakışır; nişangâh gövdesi görüşü kapatsa da nişan noktası hep görünür)
        if (BodycamKontrol.FPSProfil && ads > 0.9f && !s.yakin)
        {
            float kd = Mathf.Max(5f, 7f * u), kx = W * 0.5f, ky = H * 0.5f;
            Kutu(new Rect(kx - kd * 0.5f - 1f, ky - kd * 0.5f - 1f, kd + 2f, kd + 2f), new Color(0f, 0f, 0f, 0.35f), kd);
            Kutu(new Rect(kx - kd * 0.5f, ky - kd * 0.5f, kd, kd), new Color(1f, 0.12f, 0.08f, 0.95f), kd);
        }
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

    // ---- B2 düşük can: saydam kırmızı damar dokusu (~%32) + kenar kararması + hafif kalp atışı nabzı (renk solması OyuncuYara'da)
    void DusukCan(float W, float H)
    {
        if (!can) return;
        float k = Mathf.Clamp01((35f - can.can) / 28f); if (k <= 0f) return;
        float f = nabizFaz % 1f, vurus = Mathf.Exp(-f * 9f) + 0.55f * Mathf.Exp(-Mathf.Max(0f, f - 0.18f) * 11f) * (f > 0.18f ? 1f : 0f);
        var tam = new Rect(0, 0, W, H);
        Resim(tam, vinyet, new Color(0.30f, 0.0f, 0.0f, Mathf.Clamp01(k * (0.40f + 0.12f * vurus))));
        if (damar) Resim(tam, damar, new Color(1f, 1f, 1f, Mathf.Clamp01(k * 0.32f * (0.85f + 0.15f * vurus))));
    }

    // ---- sağ alt küme: 3A mermi (çizim + fişek + sayı + şarjör simgeleri) · 2B zırh (plaka + "2/3" + 3 bölme) · 1A can (kalp + çubuk; kayıp kırmızı iz olarak erir)
    void Kume(float W, float H)
    {
        float a = kumeAlfa; if (a < 0.01f) return;
        float R = W - 48f * u, alt = H - 38f * u;
        float sayiW = 30f * u, barW = 200f * u, barH = 5f * u;
        float barR = R - sayiW - 8f * u, barX = barR - barW, hx = barX - 25f * u;
        // 1A can
        float cyCan = alt - 12f * u;
        float oran = can ? Mathf.Clamp01(canGor / 100f) : 1f, iz = can ? Mathf.Clamp01(izCan / 100f) : 1f;
        bool dusuk = can && can.can < 30f;
        float vur = Mathf.Exp(-(nabizFaz % 1f) * 8f);
        Color dolgu = dusuk ? Color.Lerp(KREM, KIRMIZI, 0.45f + 0.35f * vur) : KREM;
        if (ikonlar.TryGetValue("kalp", out var kalp))
        {
            float kh = 22f * u * (1f + (dusuk ? 0.12f : 0.04f) * vur), kw = kh * kalp.width / kalp.height;
            Resim(new Rect(hx - kw * 0.5f, cyCan - kh * 0.5f, kw, kh), kalp, new Color(1, 1, 1, a));
        }
        float by = cyCan - barH * 0.5f;
        Kutu(new Rect(barX, by, barW, barH), new Color(KREM.r, KREM.g, KREM.b, 0.18f * a), barH * 0.5f);
        if (iz > oran + 0.002f) Kutu(new Rect(barX + barW * oran - barH, by, barW * (iz - oran) + barH, barH), new Color(KIRMIZI.r, KIRMIZI.g, KIRMIZI.b, 0.85f * a), barH * 0.5f);
        if (oran > 0.002f) Kutu(new Rect(barX, by, barW * oran, barH), new Color(dolgu.r, dolgu.g, dolgu.b, a), barH * 0.5f);
        if (can) Yazi(new Rect(barR + 8f * u, cyCan - 10f * u, sayiW, 20f * u), Mathf.CeilToInt(Mathf.Max(0f, can.can)).ToString(), sAd, new Color(KREM.r, KREM.g, KREM.b, 0.85f * a), TextAnchor.MiddleLeft, 1.5f * u);
        // 2B zırh
        if (can)
        {
            float cyZ = alt - 38f * u;
            int plaka = Mathf.Clamp(Mathf.CeilToInt(can.zirh / 33.34f - 0.001f), 0, 3);
            if (ikonlar.TryGetValue("plaka", out var pt)) { float ph = 17f * u, pw = ph * pt.width / pt.height; Resim(new Rect(hx - pw * 0.5f, cyZ - ph * 0.5f, pw, ph), pt, new Color(1, 1, 1, a)); }
            Yazi(new Rect(hx + 13f * u, cyZ - 9f * u, 40f * u, 18f * u), $"{plaka}/3", sAd, new Color(KUM.r, KUM.g, KUM.b, a), TextAnchor.MiddleLeft, 2f * u);
            float sx = barX + 30f * u, top = R - sx, ara = 5f * u, pH = 3.5f * u, pW = (top - ara * 2f) / 3f;
            for (int i = 0; i < 3; i++)
            {
                float dol = Mathf.Clamp01((can.zirh - i * 33.34f) / 33.34f);
                var pr = new Rect(sx + i * (pW + ara), cyZ - pH * 0.5f, pW, pH);
                float fl = plakaFlas[i]; if (fl > 0f) pr.x += Mathf.Sin(Time.unscaledTime * 90f) * 2.5f * u * fl;
                Kutu(pr, new Color(KUM.r, KUM.g, KUM.b, 0.2f * a), pH * 0.5f);
                if (dol > 0f) Kutu(new Rect(pr.x, pr.y, pr.width * dol, pr.height), new Color(KUM.r, KUM.g, KUM.b, a), pH * 0.5f);
                if (fl > 0f) Kutu(new Rect(pr.x - 2 * u, pr.y - 2 * u, pr.width + 4 * u, pr.height + 4 * u), Color.Lerp(KIRMIZI, Color.white, fl * 0.6f) * new Color(1, 1, 1, fl * a), pH);
            }
        }
        // 3A mermi
        var s = Aktif; if (!s) return;
        var b = Bilgi(s);
        float etY = alt - 62f * u;
        string kip = s.yakin ? Dil.D("YAKIN DÖVÜŞ", "MELEE") : s.otomatik ? Dil.D("OTOMATİK", "AUTO") : s.sacma > 1 ? Dil.D("POMPA", "PUMP") : Dil.D("TEK ATIŞ", "SEMI");
        Yazi(new Rect(R - 400f * u, etY - 8f * u, 400f * u, 16f * u), $"{b.ad}  ·  {kip}", sMini, new Color(KREM.r, KREM.g, KREM.b, 0.6f * a), TextAnchor.MiddleRight, 3f * u);
        float sayiAlt = etY - 12f * u, x = R;
        if (!s.yakin)
        {
            // yedek: şarjör simgeleri (yedek ÷ kapasite, yukarı yuvarlanır), en çok 4 + "+n"
            if (s.yedek >= 0)
            {
                int kap = Mathf.Max(1, s.sarjorKapasite), sj = Mathf.CeilToInt(s.yedek / (float)kap), g = Mathf.Min(sj, 4);
                if (sj > 4) { string ek = "+" + (sj - 4); float ew = YaziGenislik(ek, sAd, 0f); Yazi(new Rect(x - ew, sayiAlt - 24f * u, ew, 20f * u), ek, sAd, new Color(KREM.r, KREM.g, KREM.b, 0.6f * a), TextAnchor.LowerRight); x -= ew + 4f * u; }
                ikonlar.TryGetValue("sarjor", out var mt);
                float mh = 20f * u, mw = mt ? mh * mt.width / mt.height : 7f * u;
                for (int i = 0; i < Mathf.Max(g, 1); i++)
                {
                    x -= mw; var mr = new Rect(x, sayiAlt - mh - 6f * u, mw, mh);
                    float ma = g == 0 ? 0.22f : 1f;   // yedek bitti: soluk boş şarjör
                    if (mt) Resim(mr, mt, new Color(1, 1, 1, ma * a)); else Kutu(mr, new Color(0.62f, 0.7f, 0.82f, ma * a), 2f * u);
                    x -= 3f * u;
                }
                x -= 8f * u;
            }
            float bos = s.mermi <= Mathf.Max(2, s.sarjorKapasite / 5) ? 1f : 0f;
            var mc = Color.Lerp(KREM, KIRMIZI, bos * 0.8f);
            string m = s.mermi.ToString();
            float ms = YaziGenislik(m, sBuyuk, 0f), sic = atisVurgu * 3f * u;
            Yazi(new Rect(x - ms, sayiAlt - 60f * u - sic, ms, 60f * u), m, sBuyuk, new Color(mc.r, mc.g, mc.b, a), TextAnchor.LowerRight);
            x -= ms + 8f * u;
            if (ikonlar.TryGetValue("fisek", out var ft)) { float fh = 30f * u, fw = fh * ft.width / ft.height; Resim(new Rect(x - fw, sayiAlt - fh - 8f * u, fw, fh), ft, new Color(1, 1, 1, a)); x -= fw + 12f * u; }
        }
        // silah çizimi (değişim kartı açıkken gizli)
        if (b.cizim != null && cizimler.TryGetValue(b.cizim, out var tx) && kartT > 2.3f)
        {
            float ch = 44f * u, cw = ch * tx.width / tx.height; if (cw > 170f * u) { cw = 170f * u; ch = cw * tx.height / tx.width; }
            Resim(new Rect(x - cw, sayiAlt - ch - 6f * u, cw, ch), tx, new Color(1, 1, 1, a));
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
        if (parlama) Resim(new Rect(cx - 520f * u, y - 40f * u, 1040f * u, 190f * u), parlama, new Color(0, 0, 0, 0.42f * a));   // parlak zeminde okunurluk: yumuşak koyu bant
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

    // ---- ESC (hikâye kipi): solda ana menü tarzı liste (Cinzel, koyu geçiş, VANTA, kırmızı noktalı ayraç, bölüm no + adı bölüm renginde),
    //      sağda Deniz'in defteri (kareli sayfa, bant, durmuş saat; kutucuklu hedefler + İNSANLAR fotoğraf kartları). Fare ve klavye ile seçilir.
    //      Diğer kiplerde (maç) sol tarafı OyunMenu çizer; burada yalnız defter.
    public static string BolumNo = "PROLOG", BolumAd = "STOPPED CLOCK", BolumAlt = "Duran Saat · Kal'at Sefid";
    public static string DefterBaslik = "06:12 · Kal'at Sefid", DefterSoz = "\"Gireriz, alırız, çıkarız.\"";
    public static Color BolumRenk = new Color(201f / 255f, 161f / 255f, 91f / 255f);
    /// <summary>Bölüm ilerlemesi 0..1 (ESC'nin altında yüzde); eksiyse gösterilmez.</summary>
    public static float BolumIlerleme = -1f;
    static readonly Color MUREKKEP = new Color(0.16f, 0.15f, 0.14f), MAVI = new Color(0.20f, 0.36f, 0.66f);
    int durakSec; bool durakOnce; Vector2 fareOnce; readonly Rect[] durakKutu = new Rect[5];
    string[] DurakSecenek => Dil.En ? new[] { "CONTINUE", "SETTINGS", "CONTROLS", "RESTART CHAPTER", "MAIN MENU" } : new[] { "DEVAM ET", "AYARLAR", "KONTROLLER", "BÖLÜMÜ YENİDEN BAŞLAT", "ANA MENÜ" };
    static bool HikayeDurak => OyunMenu.DurakAcik && OyunMenu.Ornek && OyunMenu.Ornek.hikaye;

    void DurakGirdi()
    {
        bool acik = HikayeDurak;
        if (acik && !durakOnce) durakSec = 0;
        durakOnce = acik; if (!acik) return;
        var kb = Keyboard.current; var ms = Mouse.current; int once = durakSec;
        if (kb != null)
        {
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) durakSec = (durakSec + 1) % 5;
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) durakSec = (durakSec + 4) % 5;
            if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) { DurakSec(durakSec); return; }
        }
        if (ms != null)
        {
            var p = ms.position.ReadValue(); bool oynadi = (p - fareOnce).sqrMagnitude > 1f; fareOnce = p; p.y = Screen.height - p.y;
            for (int i = 0; i < 5; i++)
                if (durakKutu[i].Contains(p))
                {
                    if (oynadi) durakSec = i;
                    if (ms.leftButton.wasPressedThisFrame) { DurakSec(i); return; }
                }
        }
        if (durakSec != once) Cal(sDegistir, 0.18f);
    }

    void DurakSec(int i)
    {
        var m = OyunMenu.Ornek; if (!m) return;
        Cal(sDegistir, 0.4f);
        switch (i) { case 0: m.Devam(); break; case 1: m.AyarAc(); break; case 2: m.KontrolAc(); break; case 3: m.BolumuYenidenBaslat(); break; case 4: m.AnaMenuyeDon(); break; }
    }

    void DurakPaneli(float W, float H)
    {
        if (!(OyunMenu.Ornek && OyunMenu.Ornek.hikaye)) { Defter(W, H); return; }
        Kutu(new Rect(-2, -2, W + 4, H + 4), new Color(0, 0, 0, 0.38f), 0);
        Resim(new Rect(0, 0, W * 0.5f, H), egim, new Color(0.025f, 0.02f, 0.018f, 0.96f));
        float x = 110f * u, y = H * 0.19f;
        Yazi(new Rect(x, y, 700f * u, 90f * u), "VANTA", sCinzelBuyuk, KREM, TextAnchor.UpperLeft, 16f * u);
        y += 104f * u;
        Kutu(new Rect(x, y, 64f * u, 1.2f * u), new Color(KREM.r, KREM.g, KREM.b, 0.35f), 0);
        Kutu(new Rect(x + 74f * u, y - 2.4f * u, 6f * u, 6f * u), KIRMIZI, 3f * u);
        Kutu(new Rect(x + 90f * u, y, 64f * u, 1.2f * u), new Color(KREM.r, KREM.g, KREM.b, 0.35f), 0);
        y += 26f * u;
        Yazi(new Rect(x, y, 900f * u, 30f * u), $"{BolumNo}  ·  {BolumAd}", sCinzelOrta, BolumRenk, TextAnchor.UpperLeft, 4f * u);
        y += 36f * u;
        Yazi(new Rect(x, y, 900f * u, 22f * u), BolumAlt, sAlt, new Color(KREM.r, KREM.g, KREM.b, 0.6f), TextAnchor.UpperLeft, 1f * u);
        y += 84f * u;
        var sec = DurakSecenek;
        float tire = YaziGenislik("—  ", sCinzelMenu, 3f * u);
        for (int i = 0; i < 5; i++)
        {
            var r = new Rect(x - 24f * u, y, 560f * u, 44f * u); durakKutu[i] = r;
            bool s = i == durakSec;
            if (s) Yazi(new Rect(x - tire, y, 900f * u, 44f * u), $"—  {sec[i]}  —", sCinzelMenu, KIRMIZI, TextAnchor.MiddleLeft, 3f * u);
            else Yazi(new Rect(x, y, 900f * u, 44f * u), sec[i], sCinzelMenu, new Color(KREM.r, KREM.g, KREM.b, 0.78f), TextAnchor.MiddleLeft, 3f * u);
            y += 54f * u;
        }
        if (BolumIlerleme >= 0f)
        {
            float py = H - 110f * u;
            Yazi(new Rect(x, py, 500f * u, 18f * u), Dil.D("BÖLÜM İLERLEMESİ", "CHAPTER PROGRESS") + $"   %{Mathf.RoundToInt(Mathf.Clamp01(BolumIlerleme) * 100f)}", sMini, new Color(KREM.r, KREM.g, KREM.b, 0.55f), TextAnchor.MiddleLeft, 3f * u);
            Kutu(new Rect(x, py + 26f * u, 260f * u, 2f * u), new Color(KREM.r, KREM.g, KREM.b, 0.18f), 1f * u);
            Kutu(new Rect(x, py + 26f * u, 260f * u * Mathf.Clamp01(BolumIlerleme), 2f * u), BolumRenk, 1f * u);
        }
        Defter(W, H);
    }

    // Deniz'in defteri: kareli sayfa, kırmızı kenar çizgisi, bant, spiral delikleri; durmuş saat + başlık + söz; kutucuklu hedefler; İNSANLAR kartları
    void Defter(float W, float H)
    {
        var hedefler = VantaGorev.Hedefler; var kisiler = VantaGorev.Kisiler;
        float pw = 470f * u, kartW = 122f * u, kartH = 136f * u, kartAra = 14f * u;
        int sira = kisiler.Count > 0 ? Mathf.CeilToInt(kisiler.Count / 3f) : 0;
        float ph = 26f * u + 80f * u + Mathf.Max(1, hedefler.Count) * 32f * u + (sira > 0 ? 18f * u + 28f * u + sira * (kartH + kartAra) : 0f) + 34f * u;
        ph = Mathf.Max(ph, 420f * u);
        float px = W - 96f * u - pw, py = Mathf.Max(60f * u, H * 0.5f - ph * 0.5f);
        Kutu(new Rect(px + 7f * u, py + 9f * u, pw, ph), new Color(0, 0, 0, 0.38f), 6f * u);
        Kutu(new Rect(px, py, pw, ph), new Color(0.945f, 0.918f, 0.85f, 1f), 4f * u);
        var kare = new Color(0.45f, 0.58f, 0.78f, 0.16f); float g = 22f * u;
        for (float gx = px + g; gx < px + pw - 1f; gx += g) Kutu(new Rect(gx, py, 1f * u, ph), kare, 0);
        for (float gy = py + g; gy < py + ph - 1f; gy += g) Kutu(new Rect(px, gy, pw, 1f * u), kare, 0);
        Kutu(new Rect(px + 36f * u, py, 1.4f * u, ph), new Color(0.86f, 0.36f, 0.30f, 0.55f), 0);
        for (int i = 0; i < 3; i++) Kutu(new Rect(px - 18f * u, py + ph * (0.2f + 0.3f * i) - 6f * u, 12f * u, 12f * u), new Color(0.06f, 0.05f, 0.05f, 0.95f), 6f * u);
        Kutu(new Rect(px + pw - 150f * u, py - 12f * u, 104f * u, 24f * u), new Color(0.87f, 0.75f, 0.52f, 0.78f), 2f * u);
        // başlık
        float x = px + 54f * u, y = py + 26f * u;
        float sx = x;
        if (ikonlar.TryGetValue("saat", out var st)) { float sh = 40f * u, sw = sh * st.width / st.height; Resim(new Rect(x, y, sw, sh), st, new Color(1, 1, 1, 1)); sx = x + sw + 12f * u; }
        Yazi(new Rect(sx, y - 2f * u, pw, 30f * u), DefterBaslik, sDefterBaslik, MUREKKEP, TextAnchor.UpperLeft, 1.5f * u, false);
        Yazi(new Rect(sx, y + 30f * u, pw, 20f * u), DefterSoz, sAlt, new Color(MUREKKEP.r, MUREKKEP.g, MUREKKEP.b, 0.6f), TextAnchor.UpperLeft, 0f, false);
        y += 80f * u;
        if (hedefler.Count == 0) { Yazi(new Rect(x, y, pw, 26f * u), "—", sDefterYazi, new Color(MUREKKEP.r, MUREKKEP.g, MUREKKEP.b, 0.5f), TextAnchor.UpperLeft, 0f, false); y += 32f * u; }
        foreach (var h in hedefler)
        {
            float kb = 17f * u; var kr = new Rect(x, y + 3f * u, kb, kb);
            Kutu(kr, MUREKKEP, 2f * u); Kutu(new Rect(kr.x + 1.6f * u, kr.y + 1.6f * u, kb - 3.2f * u, kb - 3.2f * u), new Color(0.945f, 0.918f, 0.85f, 1f), 1.2f * u);
            if (h.bitti) Yazi(new Rect(kr.x - 1f * u, kr.y - 4f * u, kb + 4f * u, kb + 4f * u), "✓", sDefterYazi, MAVI, TextAnchor.MiddleCenter, 0f, false);
            Yazi(new Rect(x + 28f * u, y, pw - 90f * u, 24f * u), h.baslik, sDefterYazi, h.bitti ? new Color(MUREKKEP.r, MUREKKEP.g, MUREKKEP.b, 0.5f) : MUREKKEP, TextAnchor.UpperLeft, 0f, false);
            y += 32f * u;
        }
        if (sira == 0) return;
        y += 18f * u;
        Yazi(new Rect(x, y, pw, 18f * u), Dil.D("İNSANLAR", "PEOPLE"), sMini, new Color(MUREKKEP.r, MUREKKEP.g, MUREKKEP.b, 0.6f), TextAnchor.UpperLeft, 4f * u, false);
        y += 28f * u;
        for (int i = 0; i < kisiler.Count; i++)
        {
            var k = kisiler[i];
            var r = new Rect(x + (i % 3) * (kartW + kartAra), y + (i / 3) * (kartH + kartAra), kartW, kartH);
            Kutu(new Rect(r.x + 3f * u, r.y + 4f * u, r.width, r.height), new Color(0, 0, 0, 0.18f), 3f * u);
            Kutu(r, new Color(0.985f, 0.975f, 0.95f, 1f), 3f * u);
            var fr = new Rect(r.x + 8f * u, r.y + 8f * u, r.width - 16f * u, r.height - 52f * u);
            Kutu(fr, new Color(0.86f, 0.83f, 0.77f, 1f), 1f * u);
            var sil = new Color(0.73f, 0.69f, 0.63f, 1f);
            float bas = fr.width * 0.26f;
            Kutu(new Rect(fr.center.x - bas * 0.5f, fr.y + fr.height * 0.18f, bas, bas), sil, bas * 0.5f);
            Kutu(new Rect(fr.center.x - fr.width * 0.34f, fr.y + fr.height * 0.18f + bas * 0.92f, fr.width * 0.68f, fr.yMax - (fr.y + fr.height * 0.18f + bas * 0.92f)), sil, fr.width * 0.3f);
            var (etiket, renk) = k.durum == VantaGorev.Durum.Kurtarildi ? (Dil.D("KURTARILDI", "RESCUED"), new Color(0.24f, 0.52f, 0.28f))
                               : k.durum == VantaGorev.Durum.Tutuklandi ? (Dil.D("TUTUKLANDI", "ARRESTED"), new Color(0.66f, 0.48f, 0.16f)) : (Dil.D("KAYBEDİLDİ", "LOST"), new Color(0.72f, 0.2f, 0.16f));
            Yazi(new Rect(r.x + 9f * u, fr.yMax + 6f * u, r.width - 12f * u, 20f * u), k.ad, sKart, MUREKKEP, TextAnchor.UpperLeft, 0f, false);
            Yazi(new Rect(r.x + 9f * u, fr.yMax + 26f * u, r.width - 12f * u, 14f * u), etiket, sMini, renk, TextAnchor.UpperLeft, 2f * u, false);
        }
    }

    // ---------------------------------------------------------------- yardımcılar (GL: ekran ya da RenderTexture)
    Material renkMat;
    Material RenkMat()
    {
        if (!renkMat)
        {
            renkMat = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave };
            renkMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); renkMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            renkMat.SetInt("_Cull", 0); renkMat.SetInt("_ZWrite", 0); renkMat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
        }
        return renkMat;
    }
    void Resim(Rect r, Texture t, Color c, Rect? uv = null)
    {
        if (!t) return;
        Graphics.DrawTexture(r, t, uv ?? new Rect(0, 0, 1, 1), 0, 0, 0, 0, VantaEkran.G(c) * 0.5f);   // DrawTexture'da nötr renk 0,5
    }

    static readonly List<Vector2> kenar = new List<Vector2>(64);
    /// <summary>Yuvarlak köşeli dolu kutu: merkezden yelpaze + 1 px yumuşak kenar (anti-alias).</summary>
    void Kutu(Rect r, Color c, float yaricap)
    {
        if (r.width <= 0f || r.height <= 0f || c.a <= 0.001f) return;
        c = VantaEkran.G(c);   // doğrusal renk uzayı: IMGUI/GL renkleri soluk (kırmızı pembe) çıkmasın
        float y = Mathf.Clamp(yaricap, 0f, Mathf.Min(r.width, r.height) * 0.5f);
        kenar.Clear();
        int n = y > 0.5f ? Mathf.Clamp(Mathf.CeilToInt(y * 0.8f), 3, 12) : 1;
        Vector2[] mer = { new Vector2(r.xMax - y, r.y + y), new Vector2(r.xMax - y, r.yMax - y), new Vector2(r.x + y, r.yMax - y), new Vector2(r.x + y, r.y + y) };
        float[] bas = { -90f, 0f, 90f, 180f };
        for (int k = 0; k < 4; k++)
            for (int i = 0; i <= n; i++) { float aci = (bas[k] + 90f * i / n) * Mathf.Deg2Rad; kenar.Add(mer[k] + new Vector2(Mathf.Cos(aci), Mathf.Sin(aci)) * y); }
        var m = r.center; var c0 = new Color(c.r, c.g, c.b, 0f);
        RenkMat().SetPass(0);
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
    Stil sBuyuk, sKucuk, sAd, sBaslik, sAlt, sListe, sMini, sIpucu, sIpTus, sCinzelBuyuk, sCinzelOrta, sCinzelMenu, sDefterBaslik, sDefterYazi, sKart;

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
        GL.Begin(GL.QUADS); GL.Color(VantaEkran.G(c));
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
        sBuyuk = S(interInce, 56); sKucuk = S(interInce, 24); sAd = S(barlow, 15); sBaslik = S(barlow, 40); sAlt = S(interOrta, 16); sListe = S(interOrta, 20);
        sMini = S(barlow, 12); sIpucu = S(interOrta, 19); sIpTus = S(barlow, 20);
        var cz = cinzel ? cinzel : barlow; sCinzelBuyuk = S(cz, 78); sCinzelOrta = S(cz, 22); sCinzelMenu = S(cz, 26);
        sDefterBaslik = S(barlow, 30); sDefterYazi = S(interOrta, 18); sKart = S(interOrta, 14);
        altBoyStil = -1;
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
        // ESC sol geçişi: solda koyu, sağa doğru saydam
        egim = new Texture2D(256, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int x = 0; x < 256; x++) { float t = x / 255f; egim.SetPixel(x, 0, new Color(1, 1, 1, t < 0.55f ? 1f : Mathf.Pow(1f - (t - 0.55f) / 0.45f, 1.6f))); }
        egim.Apply();
    }
}
