using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

// Gece görüş gözlüğü (N). Varsayılan görünüm kullanıcının referans videosuna göre (CoD MW 2019 gece baskını hissi, özgün uygulama):
// tam ekran TURKUAZ fosfor, güçlü radyal vinyet (köşeler siyah), düşük gren, keskin görüntü; silah üstü dar IR spotu ekranın biraz sağında
// yumuşak bir ışık lekesi yapar (dışı çok karanlık); lambalarda küçük parlak leke + dar hâle; solda kazanç ölçeği, sol altta pil (GeceArayuz).
// Ayarlardan yeşil/beyaz fosfor ve Ready or Not tarzı çift tüp / tek tüp seçilir:
//  • takma (referans videodaki geçiş): 0,1–0,4 sn tüp gölgesi kadrajın üstünden iner, 0,4 sn tüp kenarları iki halka ve sıcak bulanık görüntü,
//    0,6 sn gri-beyaz beyazlama, 0,8–2,0 sn kazanç yüksekten hedefe iner (turkuaza döner); gösterge ilk andan görünür; çıkarma 0,25 sn
//  • lambalarda yatay anamorfik parlama; toz/duman/sis yoğunlaşınca kazanç düşer, görüntü yumuşar (sis bombası otomatik, TozEkle ile dışarıdan)
//  • tüplü kiplerde maske baş hareketine 0,08 sn gecikmeyle kayar, yürürken sallanır; görüş açısı %12 daralır; yakın nesneler bulanık
//  • görüntü BodycamSikistirma gölgelendiricisinde: otomatik kazanç (hızlı düşüş / yavaş artış), sert kenarlı hale, perdeleme parlaması,
//    orta gren + sintilasyon, yeşil (varsayılan) / beyaz fosfor
//  • oto-gating: kazanç bir anda düşünce kısa tık + titreme; açıkken çok kısık güç vızıltısı; fener + gözlük = ağır beyazlama
// Kızılötesi teçhizat yalnız gözlük gözdeyken görünür: kask IR aydınlatıcısı, silah IR lazeri (oyuncu + takım 0 botları),
// ekip omzunda IR strobe (1 Hz), atılabilir IR ışık çubuğu (K). Flaş bombası gözlükle daha uzun kör eder; fener açıkken perdeleme.
// Yalnız gözlük takılı haritalarda: GeceGorus.Takili (baskın: BaskinGorevi.gece; diğer modlar: sahnede GeceHaritasi).
public class GeceGorus : MonoBehaviour
{
    public static GeceGorus Ornek;
    public static bool Takili;                    // görev gözlüğü veriyor mu
    public static float HaritaKazanc = 1f;        // harita kalibrasyonu (0,7–1,3)
    /// <summary>0 turkuaz (varsayılan), 1 yeşil, 2 beyaz.</summary>
    public static int Fosfor { get => Mathf.Clamp(PlayerPrefs.GetInt("nvgfosfor", 0), 0, 2); set => PlayerPrefs.SetInt("nvgfosfor", Mathf.Clamp(value, 0, 2)); }
    public static readonly string[] FOSFOR_AD = { "TURKUAZ", "YEŞİL", "BEYAZ" };
    public static float Pil = 100f;               // gösterge: gözlük açıkken yavaşça azalır
    /// <summary>0 tam ekran (MW tarzı, varsayılan), 1 çift tüp (Ready or Not tarzı), 2 tek tüp.</summary>
    public static int Tup { get => Mathf.Clamp(PlayerPrefs.GetInt("nvgkip", 0), 0, 2); set => PlayerPrefs.SetInt("nvgkip", Mathf.Clamp(value, 0, 2)); }
    public static readonly string[] TUP_AD = { "TAM EKRAN", "ÇİFT TÜP", "TEK TÜP" };
    /// <summary>Gözlük gözdeyken realizm: nişan/arayüz öğeleri gizlenebilir (arayüz betikleri bakar).</summary>
    public static bool ArayuzGizli => Gorunur;
    /// <summary>Tüp gözde: kızılötesi ışıklar/lazerler görünür.</summary>
    public static bool Gorunur => Ornek && Ornek.inis >= 0.999f;
    /// <summary>Flaş bombası çarpanı (gözlük ışığı yükseltir: daha güçlü ve uzun kör eder).</summary>
    public static float FlasCarpani => Gorunur ? 1.4f : 1f;
    public static float FlasGucu(float guc) => Gorunur ? Mathf.Clamp01(guc * 1.3f + 0.2f) : guc;

    public bool Acik { get; private set; }
    public const float TAKMA_SURE = 0.6f, CIKARMA_SURE = 0.25f;
    float griBeyaz, griTut, toz, sis, sisT;
    Light ir; float inis, isinma, beyazlat, beyazTut, beyazSure, taramaT, gatingT, titreT, temelFov = -1f;
    Vector2 kayma; Quaternion sonDon; float yurumeFaz;
    BodycamSikistirma efekt; Volume hacim; DepthOfField odak; Bloom bloom; Camera kam;
    AudioSource vizilti, tik, vinlama; readonly float[] kazGecmis = new float[24]; readonly float[] kazZaman = new float[24]; int kazI;
    int cubukKalan = 4;

    void Awake() { Ornek = this; }

    // her sahnede oyuncu kamerası varsa kendiliğinden kurulur (harita kurucularına dokunmadan)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bagla() { SceneManager.sceneLoaded -= SahneYuklendi; SceneManager.sceneLoaded += SahneYuklendi; }
    static void SahneYuklendi(Scene s, LoadSceneMode m)
    {
        if (m != LoadSceneMode.Single) return;
        var gh = Object.FindAnyObjectByType<GeceHaritasi>();
        Takili = gh || (BaskinGorevi.Ornek && BaskinGorevi.Ornek.gece);
        HaritaKazanc = gh ? gh.kazanc : 1f;
        if (!Ornek && Object.FindAnyObjectByType<BodycamKontrol>()) new GameObject("GeceGorus").AddComponent<GeceGorus>();
        if (gh && gh.baslangictaAcik && Ornek && !Ornek.Acik) Ornek.Acik = true;
    }

    void Start()
    {
        kam = Camera.main; if (!kam) return;
        sonDon = kam.transform.rotation;
        ir = IRAydinlaticiKur(kam.transform);
        var v = System.Array.Find(FindObjectsByType<Volume>(FindObjectsSortMode.None), x => x.isGlobal && x.profile && x.profile.Has<BodycamSikistirma>());
        if (v) v.profile.TryGet(out efekt);
        // gözlük açıkken: yakın bulanıklık (NVG sonsuza odaklı), genel bloom çok düşük — kendi hacmi, ağırlığı tüp görünürlüğü
        hacim = gameObject.AddComponent<Volume>(); hacim.isGlobal = true; hacim.priority = 30; hacim.weight = 0;
        var p = ScriptableObject.CreateInstance<VolumeProfile>(); hacim.sharedProfile = p;
        odak = p.Add<DepthOfField>(); odak.focusMode.Override(DepthOfFieldMode.Manual);
        odak.nearFocusStart.Override(0.8f); odak.nearFocusEnd.Override(2.0f); odak.nearMaxBlur = 6f; odak.farFocusStart.Override(900f); odak.farFocusEnd.Override(1000f);
        bloom = p.Add<Bloom>(); bloom.intensity.Override(0.08f);
        // sesler: güç vızıltısı (~10 kHz, çok kısık) ve oto-gating tıkı — kodla üretilir
        vizilti = Kaynak("NVG_Vizilti", Vizilti(), true); tik = Kaynak("NVG_Tik", Tik(), false); vinlama = Kaynak("NVG_Vinlama", Vinlama(), false);
        // oyuncunun silahına IR lazer
        var oh = OyuncuHedef.Ornek; var yon = oh ? oh.GetComponentInChildren<SilahYonetici>() : FindAnyObjectByType<SilahYonetici>();
        if (yon && !yon.GetComponent<Lazer>()) { var lz = yon.gameObject.AddComponent<Lazer>(); lz.yonetici = yon; lz.kizilotesi = true; }
    }

    /// <summary>Silah üstü kızılötesi aydınlatıcı: dar (~40°) yumuşak kenarlı spot, ekranın biraz sağında leke; yalnız gözlük gözdeyken yanar.</summary>
    public static Light IRAydinlaticiKur(Transform kam)
    {
        var l = new GameObject("KizilotesiAydinlatici").AddComponent<Light>(); l.transform.SetParent(kam, false);
        l.transform.localPosition = new Vector3(0.16f, -0.12f, 0.25f); l.transform.localRotation = Quaternion.Euler(-1f, 3.5f, 0f);
        l.gameObject.AddComponent<HDAdditionalLightData>();
        l.type = LightType.Spot; l.lightUnit = LightUnit.Lumen; l.intensity = 120; l.spotAngle = 50; l.innerSpotAngle = 4; l.range = 28; l.color = new Color(0.92f, 0.95f, 1f); l.shadows = LightShadows.None;
        // yakın dolgu: aydınlatıcının saçılması silahı ve elleri okunaklı yapar
        var d = new GameObject("KizilotesiYakinDolgu").AddComponent<Light>(); d.transform.SetParent(l.transform.parent, false); d.transform.localPosition = new Vector3(0f, 0.08f, -0.08f);
        d.gameObject.AddComponent<HDAdditionalLightData>(); d.transform.SetParent(l.transform, true);
        d.type = LightType.Point; d.lightUnit = LightUnit.Lumen; d.intensity = 1.2f; d.range = 1.3f; d.color = l.color; d.shadows = LightShadows.None;
        l.gameObject.SetActive(false);
        return l;
    }

    /// <summary>Toz/duman ekle (ör. isabette sıva tozu, patlama): miktar 0..1, ~2,5 sn'de söner.</summary>
    public static void TozEkle(float miktar) { if (Ornek) Ornek.toz = Mathf.Clamp01(Mathf.Max(Ornek.toz, miktar)); }

    /// <summary>Dışarıdan beyazlatma (flaş, patlama): guc 0..1; tut sn tam, sonra sure sn'de söner.</summary>
    public static void Beyazlat(float guc, float sure, float tut = 0f)
    {
        if (!Gorunur) return;
        var o = Ornek; o.beyazlat = Mathf.Max(o.beyazlat, guc); o.beyazSure = Mathf.Max(sure, 0.05f); o.beyazTut = Mathf.Max(o.beyazTut, tut);
    }

    void Update()
    {
        var k = Keyboard.current;
        bool olu = OyuncuHedef.Ornek && OyuncuHedef.Ornek.Olu;
        if (Takili && Tuslar.Basildi("gece") && !OyunMenu.Acik && !olu) Degistir();
        if ((!Takili || olu) && Acik) Degistir();
        if (Takili && k != null && k.kKey.wasPressedThisFrame && !OyunMenu.Acik && !olu && Acik && cubukKalan > 0) CubukAt();
        float dt = Time.deltaTime;

        bool onceGor = Gorunur;
        inis = Mathf.MoveTowards(inis, Acik ? 1f : 0f, dt / (Acik ? TAKMA_SURE : CIKARMA_SURE));
        if (!onceGor && Gorunur) { isinma = 1f; griBeyaz = 1f; griTut = 0.1f; BodycamSikistirma.Sifirla = true; }   // 0,6 sn: gri-beyaz beyazlama
        if (griTut > 0) griTut -= dt; else griBeyaz = Mathf.MoveTowards(griBeyaz, 0f, dt / 0.15f);
        if (griBeyaz <= 0f) isinma = Mathf.MoveTowards(isinma, 0f, dt / 1.2f);   // 0,8–2,0 sn: kazanç yüksekten hedefe iner
        if (!Acik) { isinma = 0f; griBeyaz = 0f; }
        // toz/duman: sis bombası içinde ya da bakış hattında → kazanç düşer, görüntü yumuşar
        if ((sisT -= dt) <= 0 && kam)
        {
            sisT = 0.2f; float h = 0f; var kp = kam.transform.position;
            foreach (var sa in SisAlani.Hepsi) if (sa) h = Mathf.Max(h, 1f - Vector3.Distance(kp, sa.transform.position + Vector3.up * 1.2f) / (SisAlani.YARICAP * 1.3f));
            if (SisAlani.Engelliyor(kp, kp + kam.transform.forward * 8f)) h = Mathf.Max(h, 0.6f);
            sis = Mathf.Clamp01(h);
        }
        toz = Mathf.MoveTowards(toz, 0f, dt / 2.5f);
        if (beyazTut > 0) beyazTut -= dt; else beyazlat = Mathf.MoveTowards(beyazlat, 0f, dt / Mathf.Max(beyazSure, 0.05f));
        titreT -= dt;

        // oto-gating: kazanç 0,3 sn'de 2 EV'den fazla düşerse tık + 1-2 karelik titreme
        float lk = Mathf.Log(Mathf.Max(BodycamSikistirma.SonKazanc, 0.01f), 2f);
        kazGecmis[kazI] = lk; kazZaman[kazI] = Time.time; kazI = (kazI + 1) % kazGecmis.Length;
        float enCok = lk; for (int i = 0; i < kazGecmis.Length; i++) if (Time.time - kazZaman[i] < 0.3f) enCok = Mathf.Max(enCok, kazGecmis[i]);
        gatingT -= dt;
        if (Gorunur && enCok - lk > 2f && gatingT <= 0) { gatingT = 0.5f; titreT = 0.04f; if (tik) tik.PlayOneShot(tik.clip, 0.5f); }

        var ar = OyunArayuz.Ornek;
        bool fener = ar && ar.fener && ar.fener.enabled;
        float yika = Mathf.Max(beyazlat, fener ? 0.45f : 0f) + (titreT > 0 ? 0.08f : 0f);   // fener NVG ile kullanılmaz: ağır beyazlama

        if (kam)
        {
            // tüp maskesi: baş dönüşüne gecikmeli kayma + yürüyüş sallanması
            var d = Quaternion.Inverse(sonDon) * kam.transform.rotation; sonDon = kam.transform.rotation;
            var e = d.eulerAngles; float yaw = Mathf.DeltaAngle(0, e.y) / Mathf.Max(dt, 1e-4f), pitch = Mathf.DeltaAngle(0, e.x) / Mathf.Max(dt, 1e-4f);
            var hedef = Tup == 0 ? Vector2.zero : Vector2.ClampMagnitude(new Vector2(-yaw, pitch) * 0.0001f, 0.015f);
            var cc = OyuncuHedef.Ornek ? OyuncuHedef.Ornek.GetComponent<CharacterController>() : null;
            float hiz = cc ? new Vector2(cc.velocity.x, cc.velocity.z).magnitude : 0f;
            yurumeFaz += dt * 1.8f * Mathf.PI * 2f;
            if (Tup != 0) hedef.y += Mathf.Sin(yurumeFaz) * 0.004f * Mathf.Clamp01(hiz / 4f);
            kayma = Vector2.Lerp(kayma, hedef, 1f - Mathf.Exp(-dt / 0.08f));
            // tüplü kiplerde görüş açısı %12 daralır (menüdeki açı temel alınır)
            if (inis <= 0f || temelFov < 0) temelFov = kam.fieldOfView;
            if (inis > 0f) kam.fieldOfView = temelFov * (Gorunur && Tup != 0 ? 0.88f : 1f);
        }
        if (efekt != null)
        {
            efekt.gece.Override(inis); efekt.geceFosfor.Override(Fosfor);
            efekt.geceTup.Override(Tup == 0 ? 2f : (Tup == 1 ? 1f : 0f));
            efekt.geceIsinma.Override(isinma * isinma); efekt.geceGriBeyaz.Override(Mathf.Max(griBeyaz, isinma * isinma * 0.55f)); efekt.geceSis.Override(Mathf.Clamp01(Mathf.Max(sis, toz))); efekt.geceBeyazlat.Override(Mathf.Clamp01(yika));   // oturma sırasında soluk gri-turkuaz → kontrast gelir
            efekt.geceHedef.Override(0.3f * HaritaKazanc); efekt.geceKazancEnAz.Override(0.12f); efekt.geceKayma.Override(kayma);
            efekt.geceKalicilik.Override(GrafikAyar.OnAyar > 0 ? 0.08f : 0f);   // düşük ön ayarda iz kapalı (bir geçiş az)
            if (inis > 0.001f) efekt.yogunluk.Override(1f);
            else if (efekt.yogunluk.value > 0 && !KameraEfektiAcik()) efekt.yogunluk.Override(0f);
        }
        if (hacim) { hacim.weight = Gorunur ? 1f : 0f; odak.active = Tup != 0; bloom.intensity.Override(Tup == 0 ? 0.08f : 0.04f); }   // tam ekran: keskin, lambalarda dar hâle; tüp: yakın bulanık
        if (vizilti) { if (Gorunur && !vizilti.isPlaying) vizilti.Play(); else if (!Gorunur && vizilti.isPlaying) vizilti.Stop(); }
        if (ir && ir.gameObject.activeSelf != Gorunur) ir.gameObject.SetActive(Gorunur);
        if (inis > 0f)
        {   // gösterge (ilk andan): kazanç ölçeği (log) ve pil
            float kz = Mathf.Max(BodycamSikistirma.SonKazanc, 0.01f), en = efekt != null ? efekt.geceKazancEnAz.value : 4f, ec = efekt != null ? efekt.geceKazancEnCok.value : 120f;
            Pil = Mathf.Max(5f, Pil - dt / 60f);
            GeceArayuz.Guncelle(Mathf.InverseLerp(Mathf.Log(en), Mathf.Log(ec), Mathf.Log(kz)), 1f / kz, Mathf.CeilToInt(Pil));
        }
        // takım 0 botlarına IR lazer + omuz strobe (yarım saniyede bir tara)
        if (Takili && (taramaT -= dt) <= 0)
        {
            taramaT = 0.5f;
            foreach (var b in Bot.Hepsi)
            {
                if (!b) continue; var a = b.GetComponent<Asker>();
                if (!a || a.takim != 0 || a.GetComponent<IRStrobe>()) continue;
                var lz = a.gameObject.AddComponent<Lazer>(); lz.asker = a; lz.kizilotesi = true;
                a.gameObject.AddComponent<IRStrobe>().asker = a;
            }
        }
    }

    static bool KameraEfektiAcik() => KameraAyar.Lens > 0.001f || KameraAyar.Gren > 0.001f || KameraAyar.Keskin > 0.001f || KameraAyar.Damga;

    public void Degistir()
    {
        Acik = !Acik;
        var s = OyunSes.Ornek; if (s) s.Cal(Acik ? s.geceAc : s.geceKapa, 0.6f);
        if (Acik && vinlama) vinlama.PlayOneShot(vinlama.clip, 0.35f);   // gözlük güç alıyor: kısa yükselen vınlama
    }

    void CubukAt()
    {
        if (!kam) return;
        cubukKalan--;
        var c = IRCubuk.Olustur(kam.transform.position + kam.transform.forward * 0.4f - kam.transform.up * 0.15f);
        var rb = c.GetComponent<Rigidbody>();
        rb.linearVelocity = (kam.transform.forward + Vector3.up * 0.25f).normalized * 9f; rb.angularVelocity = Random.insideUnitSphere * 12f;
        if (OyuncuHedef.Ornek) foreach (var col in OyuncuHedef.Ornek.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c.GetComponent<Collider>(), col);
    }

    // ---- kodla üretilen sesler ----
    AudioSource Kaynak(string ad, AudioClip c, bool dongu)
    {
        var a = new GameObject(ad).AddComponent<AudioSource>(); a.transform.SetParent(transform, false);
        a.clip = c; a.loop = dongu; a.spatialBlend = 0f; a.playOnAwake = false; a.volume = dongu ? 0.03f : 1f;   // vızıltı ~−30 dB
        return a;
    }
    static AudioClip Vizilti()
    {
        int hz = 44100, n = hz; var d = new float[n]; var r = new System.Random(7);
        for (int i = 0; i < n; i++) d[i] = Mathf.Sin(2f * Mathf.PI * 10500f * i / hz) * 0.6f + Mathf.Sin(2f * Mathf.PI * 11200f * i / hz) * 0.25f + ((float)r.NextDouble() - 0.5f) * 0.15f;
        var c = AudioClip.Create("NVG_Vizilti", n, 1, hz, false); c.SetData(d, 0); return c;
    }
    static AudioClip Vinlama()
    {
        int hz = 44100, n = (int)(hz * 0.45f); var d = new float[n]; float faz = 0;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n; float f = Mathf.Lerp(6000f, 13500f, Mathf.Sqrt(t)); faz += 2f * Mathf.PI * f / hz;
            d[i] = Mathf.Sin(faz) * 0.5f * Mathf.Clamp01(t * 12f) * (1f - t * 0.6f);
        }
        var c = AudioClip.Create("NVG_Vinlama", n, 1, hz, false); c.SetData(d, 0); return c;
    }
    static AudioClip Tik()
    {
        int hz = 44100, n = hz / 25; var d = new float[n]; var r = new System.Random(3);
        for (int i = 0; i < n; i++) { float t = (float)i / n; d[i] = (((float)r.NextDouble() - 0.5f) * 0.8f + Mathf.Sin(2f * Mathf.PI * 3200f * i / hz) * 0.5f) * Mathf.Exp(-t * 9f); }
        var c = AudioClip.Create("NVG_Tik", n, 1, hz, false); c.SetData(d, 0); return c;
    }

    // ---- kızılötesi malzemeleri (Resources/KizilOtesi; yoksa çalışma anında üretilir) ----
    static Material isinM, noktaM;
    public static Material IsinMalzeme => isinM ? isinM : (isinM = Malzeme("M_IR_Isin", 0.04f));
    public static Material NoktaMalzeme => noktaM ? noktaM : (noktaM = Malzeme("M_IR_Nokta", 1.2f));
    static Material Malzeme(string ad, float parlak)
    {
        var m = Resources.Load<Material>("KizilOtesi/" + ad);
        if (m) return m;
        var sh = Shader.Find("HDRP/Unlit"); if (!sh) return null;
        m = new Material(sh) { name = ad };
        m.SetColor("_UnlitColor", Color.black); m.SetColor("_EmissiveColor", new Color(0.9f, 0.95f, 1f) * parlak);
        m.SetFloat("_EmissiveExposureWeight", 0f); m.SetFloat("_UseEmissiveIntensity", 0f);
        HDMaterial.ValidateMaterial(m);
        return m;
    }
}
