using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Gece görüş gözlüğü (N): kask montajlı tüp iner/kalkar (0,35 sn), açılışta ısınma parlaması.
// Görüntü BodycamSikistirma gölgelendiricisinde: otomatik kazanç, hale, sintilasyon, yeşil/beyaz fosfor, çift/tek tüp.
// Kızılötesi teçhizat yalnız gözlük gözdeyken görünür: kask IR aydınlatıcısı, silah IR lazeri (oyuncu + takım 0 botları),
// ekip omzunda IR strobe, atılabilir IR ışık çubuğu (K). Flaş bombası gözlükle çok daha uzun kör eder; fener açıkken beyazlama.
// Yalnız gözlük takılı haritalarda: GeceGorus.Takili (baskın: BaskinGorevi.gece; diğer modlar: sahnede GeceHaritasi).
public class GeceGorus : MonoBehaviour
{
    public static GeceGorus Ornek;
    public static bool Takili;                    // görev gözlüğü veriyor mu
    public static bool BeyazFosfor { get => PlayerPrefs.GetInt("beyazfosfor", 0) == 1; set => PlayerPrefs.SetInt("beyazfosfor", value ? 1 : 0); }
    public static bool CiftTup { get => PlayerPrefs.GetInt("nvgtup", 1) == 1; set => PlayerPrefs.SetInt("nvgtup", value ? 1 : 0); }
    /// <summary>Tüp gözde: kızılötesi ışıklar/lazerler görünür.</summary>
    public static bool Gorunur => Ornek && Ornek.inis > 0.9f;
    /// <summary>Flaş bombası çarpanı (gözlük ışığı yükseltir: daha güçlü ve uzun kör eder).</summary>
    public static float FlasCarpani => Gorunur ? 2.4f : 1f;
    public static float FlasGucu(float guc) => Gorunur ? Mathf.Clamp01(guc * 1.5f + 0.25f) : guc;

    public bool Acik { get; private set; }
    public const float INIS_SURE = 0.35f;
    Light ir; float inis, isinma, beyazlat, beyazlatSure, taramaT; BodycamSikistirma efekt;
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
        if (!Ornek && Object.FindAnyObjectByType<BodycamKontrol>()) new GameObject("GeceGorus").AddComponent<GeceGorus>();
        if (gh && gh.baslangictaAcik && Ornek && !Ornek.Acik) Ornek.Acik = true;
    }

    void Start()
    {
        var kam = Camera.main; if (!kam) return;
        ir = IRAydinlaticiKur(kam.transform);
        var v = System.Array.Find(FindObjectsByType<Volume>(FindObjectsSortMode.None), x => x.isGlobal);
        if (v) v.profile.TryGet(out efekt);
        // oyuncunun silahına IR lazer
        var oh = OyuncuHedef.Ornek; var yon = oh ? oh.GetComponentInChildren<SilahYonetici>() : FindAnyObjectByType<SilahYonetici>();
        if (yon && !yon.GetComponent<Lazer>()) { var lz = yon.gameObject.AddComponent<Lazer>(); lz.yonetici = yon; lz.kizilotesi = true; }
    }

    /// <summary>Kask kızılötesi aydınlatıcısı: geniş, yumuşak spot; yalnız gözlük gözdeyken yanar (çıplak gözle karanlık kalır).</summary>
    public static Light IRAydinlaticiKur(Transform kam)
    {
        var l = new GameObject("KizilotesiAydinlatici").AddComponent<Light>(); l.transform.SetParent(kam, false); l.transform.localPosition = new Vector3(0.05f, 0.09f, 0.02f);
        l.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
        l.type = LightType.Spot; l.lightUnit = LightUnit.Lumen; l.intensity = 12; l.spotAngle = 110; l.innerSpotAngle = 30; l.range = 30; l.color = new Color(0.92f, 0.95f, 1f); l.shadows = LightShadows.None; l.enabled = false;
        return l;
    }

    /// <summary>Dışarıdan beyazlatma (flaş, patlama): guc 0..1, sure sn.</summary>
    public static void Beyazlat(float guc, float sure)
    {
        if (!Gorunur) return;
        Ornek.beyazlat = Mathf.Max(Ornek.beyazlat, guc); Ornek.beyazlatSure = Mathf.Max(sure, 0.05f);
    }

    void Update()
    {
        var k = Keyboard.current;
        bool olu = OyuncuHedef.Ornek && OyuncuHedef.Ornek.Olu;
        if (Takili && k != null && k.nKey.wasPressedThisFrame && !OyunMenu.Acik && !olu) Degistir();
        if ((!Takili || olu) && Acik) Degistir();
        if (Takili && k != null && k.kKey.wasPressedThisFrame && !OyunMenu.Acik && !olu && Acik && cubukKalan > 0) CubukAt();

        float onceki = inis;
        inis = Mathf.MoveTowards(inis, Acik ? 1f : 0f, Time.deltaTime / INIS_SURE);
        if (onceki < 1f && inis >= 1f) { isinma = 1f; BodycamSikistirma.Sifirla = true; }   // tüp yerine oturdu: ısınma parlaması
        isinma = Mathf.MoveTowards(isinma, 0f, Time.deltaTime / 0.7f);
        beyazlat = Mathf.MoveTowards(beyazlat, 0f, Time.deltaTime / Mathf.Max(beyazlatSure, 0.05f));
        var ar = OyunArayuz.Ornek;
        bool fener = ar && ar.fener && ar.fener.enabled;
        float yika = Mathf.Max(beyazlat, fener ? 0.16f : 0f);   // fener + gözlük: görüntü yıkanır

        if (efekt != null)
        {
            efekt.gece.Override(inis); efekt.geceBeyaz.Override(BeyazFosfor ? 1f : 0f); efekt.geceTup.Override(CiftTup ? 1f : 0f);
            efekt.geceIsinma.Override(isinma * isinma); efekt.geceBeyazlat.Override(yika);
            efekt.geceKalicilik.Override(GrafikAyar.OnAyar > 0 ? 0.7f : 0f);   // düşük ön ayarda iz kapalı (bir geçiş az)
            if (inis > 0.001f) efekt.yogunluk.Override(1f);
            else if (efekt.yogunluk.value > 0 && !KameraEfektiAcik()) efekt.yogunluk.Override(0f);
        }
        if (ir) ir.enabled = Gorunur;
        // takım 0 botlarına IR lazer + omuz strobe (yarım saniyede bir tara)
        if (Takili && (taramaT -= Time.deltaTime) <= 0)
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
    }

    void CubukAt()
    {
        var kam = Camera.main; if (!kam) return;
        cubukKalan--;
        var c = IRCubuk.Olustur(kam.transform.position + kam.transform.forward * 0.4f - kam.transform.up * 0.15f);
        var rb = c.GetComponent<Rigidbody>();
        rb.linearVelocity = (kam.transform.forward + Vector3.up * 0.25f).normalized * 9f; rb.angularVelocity = Random.insideUnitSphere * 12f;
        if (OyuncuHedef.Ornek) foreach (var col in OyuncuHedef.Ornek.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c.GetComponent<Collider>(), col);
    }

    // ---- kızılötesi malzemeleri (Resources/KizilOtesi; yoksa çalışma anında üretilir) ----
    static Material isinM, noktaM;
    public static Material IsinMalzeme => isinM ? isinM : (isinM = Malzeme("M_IR_Isin", 0.05f));
    public static Material NoktaMalzeme => noktaM ? noktaM : (noktaM = Malzeme("M_IR_Nokta", 1.2f));
    static Material Malzeme(string ad, float parlak)
    {
        var m = Resources.Load<Material>("KizilOtesi/" + ad);
        if (m) return m;
        var sh = Shader.Find("HDRP/Unlit"); if (!sh) return null;
        m = new Material(sh) { name = ad };
        m.SetColor("_UnlitColor", Color.black); m.SetColor("_EmissiveColor", new Color(0.9f, 0.95f, 1f) * parlak);
        m.SetFloat("_EmissiveExposureWeight", 0f); m.SetFloat("_UseEmissiveIntensity", 0f);
        UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(m);
        return m;
    }
}
