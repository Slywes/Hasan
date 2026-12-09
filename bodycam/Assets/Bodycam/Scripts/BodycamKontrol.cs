using UnityEngine;
using UnityEngine.InputSystem;

// Göğse takılı vücut kamerası ile birinci şahıs kontrol.
// Kamera üst göğüste (1,56 m; 1,80 m boyda göz ~1,66 m), hafif sağda; yürüyüşte adım ritminde sallanır, nefesle kıpırdar,
// ateşte ve darbede "travma" sarsıntısı (travma², kare hızından bağımsız) alır. Fare bakışı gövdeyi döndürür, eğim kamerada.
[RequireComponent(typeof(CharacterController))]
[DefaultExecutionOrder(900)]   // kare sonu fırlama kilidi diğer betiklerden sonra çalışsın
public class BodycamKontrol : MonoBehaviour
{
    [Header("Hareket (m/s)")]
    public float yuruyus = 2.9f, kosu = 5.2f, comelme = 1.6f, yercekimi = 9.81f;   // taktik yürüyüş ~2,8–3,0, koşu ~5 m/s (Arma/Squad ölçümleri)
    [Header("Bakış")]
    public float hassasiyet = 0.08f, egimSiniri = 75f;
    [Header("Kamera bağlantısı (göğüs)")]
    public Vector3 gogusKonumu = new Vector3(0.06f, 1.64f, 0.10f);   // göz hizasına yakın (1,80 m boyda göz ~1,66 m): karakter kısa hissettirmesin
    public float gogusEgimi = 3f;                       // kamera göğüste hafif aşağı bakar
    [Header("Sallantı")]
    public float adimBoyu = 0.85f, dikeySallanti = 0.014f, yanSallanti = 0.011f, yuvarlanma = 0.8f;   // sakin, mide bulandırmayan sallantı

    public Transform kamera;
    public float AdimFazi => adimFazi;
    public float Hareket { get; private set; }
    CharacterController cc;
    float egim, dikeyHiz, adimFazi, comelOran;
    Vector3 sarsinti, sarsintiHiz;
    float gurultuT;
    float oncekiHiz, egimYay, egimYayHiz, oncekiYaw, donusYatma, oncekiY; bool ilkKare = true;

    /// <summary>FPS profili (VANTA): kamera göz hizasında ve ortada, göğüs eğimi yok; sallantı sakin; serbest nişan kapalı
    /// (mermi her zaman nişangâhın ortasına). Kapalıysa eski bodycam göğüs kamerası.</summary>
    public static bool FPSProfil = true;

    void Awake()
    {
        if (FPSProfil)
        {
            gogusKonumu = new Vector3(0f, 1.66f, 0.04f); gogusEgimi = 0f;
            dikeySallanti = 0.0085f; yanSallanti = 0.0055f; yuvarlanma = 0.15f;
            yuruyus = 4.6f; kosu = 6.9f; comelme = 2.6f;   // CoD: temel ~4,8 m/s, koşu ~7 m/s (bodycam taktik yürüyüşü 2,9 idi)
            nisanAlaniYatay = 0f; nisanAlaniDikey = 0f;
        }
        cc = GetComponent<CharacterController>();
        if (cc) { ccBoy = cc.height; ccMerkez = cc.center; }
        can = GetComponent<OyuncuCan>();
        if (kamera == null) kamera = GetComponentInChildren<Camera>().transform;
        if (Application.isPlaying && !GetComponent<KameraFov>()) gameObject.AddComponent<KameraFov>();
        Cursor.lockState = CursorLockMode.Locked;
    }

    // travma sarsıntısı (Squirrel Eiserloh / Vlambeer yaklaşımı): olaylar travma ekler, sarsıntı = travma², gürültüyle
    float travma, travmaT;
    public void Sars(float guc)   // silah tepmesi (≈1,2–7), isabet alma (≈7), düşme
    {
        travma = Mathf.Min(1f, travma + guc * 0.07f);
    }

    // kamera tepmesi: namlu kalkışının kameraya düşen payı (derece); bir kısmı kalıcı (nişan yukarı kayar), kalanı yayla geri gelir
    Vector2 kamTepme, kamTepmeHiz; float kamToparlanma = 0.08f;
    public void Tepme(float dikey, float yatay, float toparlanmaYariOmur, float kaliciPay = 0.35f)
    {
        float y = Random.Range(-yatay, yatay);
        kamTepme += new Vector2(dikey * (1f - kaliciPay), y * (1f - kaliciPay));
        egim = Mathf.Clamp(egim - dikey * kaliciPay, -egimSiniri, egimSiniri);
        transform.Rotate(0, y * kaliciPay, 0);
        kamToparlanma = toparlanmaYariOmur;
    }

    // ---- oyun kontrolü (Bodycam tarzı): serbest nişan, eğilme, serbest bakış, ivmeli hareket, dayanıklılık ----
    public static bool Duraklatildi;
    public static bool KalkmaKilidi;          // senaryo: yaralı oyuncu yalnız sürünebilir (Prolog patlaması)
    public void ZorlaYuzustu() { if (!Yuzustu) YuzustuDegistir(); }
    // ---- ortam (KumFirtinasi vb. ayarlar): yumuşak zemin + rüzgâr → ağır, zorlu yürüyüş ----
    public static float ZeminHiz = 1f;        // kumda yürüyüş/koşu hızı çarpanı
    public static float ZeminIvme = 1f;       // ivmelenme çarpanı (düşük = kütle hissi: geç kalkar, geç durur)
    public static float ZeminYorgunluk = 1f;  // koşuda dayanıklılık tüketimi çarpanı
    public static float AdimAgirlik = 0f;     // 0..1: adımda kamera daha derin çöker (ayak kuma gömülür), adım kısalır
    public static Vector3 Ruzgar;             // dünya uzayında rüzgâr itmesi (m/s); yürüyüşe eklenir
    public static float RuzgarSarsinti = 0f;  // 0..1: rüzgâr darbesiyle gövde/kamera sarsılır
    [Header("Oyun")]
    public float fareCarpani = 1f;                      // menüden ayarlanır (PlayerPrefs "fare")
    public float nisanAlaniYatay = 1.4f, nisanAlaniDikey = 0.9f, yatmaMesafe = 0.38f, yatmaAci = 13f;   // serbest nişan: kalçada 3°×2°, nişanda kapalı
    public Vector2 NisanKayma { get; private set; }     // silahın ekranda serbest dolaşma açısı (derece)
    public Vector2 BasKayma { get; private set; }       // serbest bakış (Alt): baş gövdeden bağımsız
    public float Yatma { get; private set; }            // -1 sol, +1 sağ
    float ruzgarT;
    public float Dayaniklilik { get; private set; } = 1f;
    public bool NisanAliyor { get; private set; }
    public bool Kosuyor { get; private set; }
    public bool YurumeAktif = true;
    Vector3 yatayHizV; Vector2 fareYumusak; float yatmaHedef; bool fareUyarisi;

    void Start() { fareCarpani = PlayerPrefs.GetFloat("fare", 1f); }

    // Unity: bir collider kapatılıp açılınca IgnoreCollision sıfırlanır → tırmanma/ışınlama sonrası askerler, cesetler ve siviller
    // oyuncuyu yeniden iterek tepelerine çıkarıyordu ("havaya uçma"). Denetleyici her açıldığında yok sayma yeniden uygulanır.
    Vector3? sonGecKonum; Vector3 guncellemeSonu;
    bool bilesenYazildi;
    void LateUpdate()
    {
        // fırlama kilidi (kare sonu): güncellemeden sonra başka bir şey oyuncuyu yatayda kıpırdatmadan >0,6 m yukarı taşıdıysa geri al
        float dyB = transform.position.y - guncellemeSonu.y;
        float dxB = new Vector2(transform.position.x - guncellemeSonu.x, transform.position.z - guncellemeSonu.z).magnitude;
        if (sonGecKonum.HasValue && dyB > 0.6f && dxB < 1f && asmaT < 0f)
        {
            if (Time.time - firlamaLogT > 1f)
            {
                firlamaLogT = Time.time; Debug.Log($"[FIRLAMA_BASKA_BETIK] engellendi dy={dyB:F2} konum={transform.position:F1}");
                if (!bilesenYazildi) { bilesenYazildi = true; var sb = new System.Text.StringBuilder(); foreach (var c in GetComponents<Component>()) sb.Append(c.GetType().Name).Append(' '); Debug.Log("[FIRLAMA_BASKA_BETIK] bileşenler: " + sb); }
            }
            transform.position = new Vector3(transform.position.x, guncellemeSonu.y, transform.position.z); Physics.SyncTransforms();
        }
        sonGecKonum = transform.position;
    }
    bool ccAcikti; float firlamaLogT; string sonCarpan = "-";
    void OnControllerColliderHit(ControllerColliderHit h) { if (h.collider) sonCarpan = h.collider.name + (h.collider.transform.parent ? "/" + h.collider.transform.parent.name : "") + $" n.y={h.normal.y:F2}"; }
    void CarpismaYenile()
    {
        if (!cc) return;
        foreach (var a in Object.FindObjectsByType<Asker>(FindObjectsSortMode.None)) foreach (var c in a.GetComponentsInChildren<Collider>(true)) if (c && c != cc) Physics.IgnoreCollision(c, cc, true);
        foreach (var sv in Object.FindObjectsByType<Sivil>(FindObjectsSortMode.None)) foreach (var c in sv.GetComponentsInChildren<Collider>(true)) if (c && c != cc) Physics.IgnoreCollision(c, cc, true);
    }

    void Update()
    {
        if (cc) { if (cc.enabled && !ccAcikti) CarpismaYenile(); ccAcikti = cc.enabled; }
        guncellemeSonu = transform.position;
        // teşhis: önceki karenin sonundan bu yana (fizik adımı / başka betik) oyuncu yukarı taşındıysa yaz
        if (sonGecKonum.HasValue && transform.position.y - sonGecKonum.Value.y > 0.6f && asmaT < 0f
            && new Vector2(transform.position.x - sonGecKonum.Value.x, transform.position.z - sonGecKonum.Value.z).magnitude < 1f)
        {
            if (Time.time - firlamaLogT > 1f) { firlamaLogT = Time.time; Debug.Log($"[FIRLAMA_KARE_ARASI] engellendi dy={transform.position.y - sonGecKonum.Value.y:F2} konum={transform.position:F1} cc={cc && cc.enabled} son çarpan={sonCarpan}"); }
            transform.position = new Vector3(transform.position.x, sonGecKonum.Value.y, transform.position.z); Physics.SyncTransforms();
        }
        var k = Keyboard.current; var m = Mouse.current;
        float dt = Time.deltaTime;
        if (m == null && !fareUyarisi) { fareUyarisi = true; Debug.LogWarning("GIRDI fare bulunamadı (Mouse.current boş)"); }
        if (Duraklatildi) { KameraGuncelle(dt, new Vector3(cc.velocity.x, 0, cc.velocity.z).magnitude, false); return; }
        if (m != null && m.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        NisanAliyor = Tuslar.Nisan;

        // --- fare: önce serbest nişan alanı, taşan kısım gövdeyi/eğimi döndürür; Alt basılıyken yalnız baş döner ---
        Vector2 ham = Vector2.zero;
        if (m != null) ham = m.delta.ReadValue();
        else if (Pointer.current != null) ham = Pointer.current.delta.ReadValue();
        ham += Tuslar.KolBakis(Time.unscaledDeltaTime);   // kumanda sağ çubuk
        fareYumusak = Yay.Yaklas(fareYumusak, ham, 0.012f, dt);   // çok hafif: gecikme hissettirmeden titreşimi alır
        Vector2 d = fareYumusak * 0.09f * fareCarpani * (FPSProfil && NisanAliyor ? 0.8f : 1f);   // nişanda hassasiyet biraz düşer (CoD)
        bool serbestBakis = k != null && (Tuslar.Basili("serbest") || k.rightAltKey.isPressed);
        float donusOnce = transform.eulerAngles.y;
        if (serbestBakis)
        {
            BasKayma = new Vector2(Mathf.Clamp(BasKayma.x + d.x, -75f, 75f), Mathf.Clamp(BasKayma.y - d.y, -45f, 45f));
        }
        else
        {
            BasKayma = Yay.Yaklas(BasKayma, Vector2.zero, 0.09f, dt);
            float alanX = NisanAliyor ? 0f : nisanAlaniYatay, alanY = NisanAliyor ? 0f : nisanAlaniDikey;
            var n = NisanKayma + new Vector2(d.x, -d.y);
            float tasX = n.x - Mathf.Clamp(n.x, -alanX, alanX), tasY = n.y - Mathf.Clamp(n.y, -alanY, alanY);
            n = new Vector2(Mathf.Clamp(n.x, -alanX, alanX), Mathf.Clamp(n.y, -alanY, alanY));
            // nişan alanı kendiliğinden yavaşça merkeze döner (gövde silahı takip eder)
            // kamera fareyi geciktirmeden izler (hantallık hissi buradan geliyordu)
            var merkez = Yay.Yaklas(n, Vector2.zero, NisanAliyor ? 0.05f : 0.16f, dt); var fark = n - merkez;
            NisanKayma = merkez;
            transform.Rotate(0, tasX + fark.x, 0);
            egim = Mathf.Clamp(egim + tasY + fark.y, -egimSiniri, egimSiniri);
        }
        Shader.SetGlobalFloat("_BodycamDonusHiz", Mathf.DeltaAngle(donusOnce, transform.eulerAngles.y) / Mathf.Max(dt, 1e-4f));

        // --- eğilme (Q/E): kademeli, duvara girmez ---
        yatmaHedef = 0;
        if (Tuslar.Basili("egilsol")) yatmaHedef -= 1; if (Tuslar.Basili("egilsag")) yatmaHedef += 1;
        if (yatmaHedef != 0)
        {
            var bas = transform.position + Vector3.up * 1.45f;
            if (Physics.SphereCast(bas, 0.14f, transform.right * Mathf.Sign(yatmaHedef), out var duvar, yatmaMesafe + 0.1f, ~0, QueryTriggerInteraction.Ignore))
                yatmaHedef *= Mathf.Clamp01((duvar.distance - 0.05f) / yatmaMesafe);
        }
        Yatma = Yay.Yaklas(Yatma, yatmaHedef, 0.045f, dt);   // eğilme ~0,2 sn, yumuşak başlayıp yumuşak biter

        // --- M3: yüzüstü (Z), engel aşma (Boşluk) ---
        if (YurumeAktif && Tuslar.Basildi("yuzustu") && !KalkmaKilidi) YuzustuDegistir();
        if (asmaT >= 0) { AsmaIlerle(dt); KameraGuncelle(dt, 1.2f, false); return; }
        bool zipla = false;
        if (YurumeAktif && Tuslar.Basildi("atla") && !Yuzustu && !EngelAs() && cc && cc.isGrounded && comelOran < 0.5f) zipla = true;   // klasik FPS: engel yoksa zıpla

        // --- hareket: ivmeli; koşu dayanıklılık harcar ---
        Vector2 g = Vector2.zero; bool kos = false, comel = false;
        if (k != null && YurumeAktif)
        {
            g = Tuslar.Hareket();
            comel = Tuslar.Basili("comel") || k.cKey.isPressed;
            kos = Tuslar.Basili("kos") && g.y > 0 && !comel && !NisanAliyor && Dayaniklilik > 0.08f;
        }
        Kosuyor = kos;
        Dayaniklilik = Mathf.Clamp01(Dayaniklilik + (kos ? -0.17f * ZeminYorgunluk : 0.10f / Mathf.Max(1f, ZeminYorgunluk * 0.8f)) * dt);
        if (Yuzustu) { kos = false; Kosuyor = false; }
        float hiz = comel ? comelme : (kos ? kosu : (NisanAliyor ? yuruyus * (FPSProfil ? 0.55f : 0.62f) : yuruyus));
        if (Mathf.Abs(Yatma) > 0.3f) hiz = Mathf.Min(hiz, yuruyus * 0.75f);
        if (Yuzustu) hiz = NisanAliyor ? 0.35f : 0.75f;                                 // sürünme
        Topal = can ? Mathf.Max(Mathf.Clamp01((55f - can.can) / 40f), can.BacakYarasi > 0f ? 0.8f : 0f) : 0f;   // can 55'in altında ya da bacaktan vurulunca topallar
        if (FPSProfil) Topal = 0f;   // CoD: topallama yok
        if (Topal > 0) { hiz *= Mathf.Lerp(1f, 0.62f, Topal); if (kos) hiz = Mathf.Min(hiz, kosu * Mathf.Lerp(1f, 0.6f, Topal)); }
        Vector3 yon = (transform.right * g.x + transform.forward * g.y);
        if (yon.sqrMagnitude > 1) yon.Normalize();
        if (!FPSProfil) hiz *= ZeminHiz;   // CoD: kum/zemin yavaşlatmaz
        // rüzgâra karşı yürümek yavaşlatır, rüzgârla birlikte hafif hızlandırır
        if (!FPSProfil && Ruzgar.sqrMagnitude > 0.01f && yon.sqrMagnitude > 0.01f) hiz *= Mathf.Clamp(1f + Vector3.Dot(yon.normalized, Ruzgar) * 0.06f, 0.6f, 1.15f);
        float ivme = (yon.sqrMagnitude > 0.01f ? (FPSProfil ? 34f : 24f) : (FPSProfil ? 40f : 30f)) * (FPSProfil ? 1f : ZeminIvme);   // CoD: anında kalkış/duruş   // çevik: ~0,2 sn'de tam hız; kumda ağır
        yatayHizV = Vector3.MoveTowards(yatayHizV, yon * hiz, ivme * dt);
        // iniş: düşüş hızına göre kamera çöker (diz kırılır) ve yayla toparlanır; sert düşüşte sarsıntı + iniş sesi
        if (cc.isGrounded && !oncekiYerde && dikeyHiz < -3.5f)
        {
            float inisG = Mathf.Clamp01((-dikeyHiz - 3.5f) / 8f);
            inisDus = Mathf.Max(inisDus, 0.05f + 0.12f * inisG); travma = Mathf.Max(travma, 0.25f * inisG);
            if (OyunSes.Ornek && OyunSes.Ornek.dusme) OyunSes.Ornek.Cal3B(OyunSes.Ornek.dusme, transform.position, 0.25f + 0.5f * inisG);
        }
        oncekiYerde = cc.isGrounded;
        if (cc.isGrounded) dikeyHiz = -1f; else dikeyHiz -= yercekimi * dt;
        if (zipla) dikeyHiz = 4.4f;   // ~1 m zıplama
        var itme = FPSProfil ? Vector3.zero : Ruzgar * (Yuzustu ? 0.05f : (comel ? 0.12f : 0.22f));   // rüzgâr gövdeyi iter (çömelince az)
        itme = Vector3.ClampMagnitude(itme, 1.1f);                                 // fırtına darbesi en çok ~1,1 m/s iter
        if (yatayHizV.sqrMagnitude > 0.04f)
        {   // yürürken rüzgâr yavaşlatır ama geri sürüklemez: karşı bileşen yürüyüş hızının en çok %55'i (oyuncu fırtınada ilerleyemiyordu)
            var ileri = yatayHizV.normalized; float karsi = -Vector3.Dot(itme, ileri), sinir = yatayHizV.magnitude * 0.55f;
            if (karsi > sinir) itme += ileri * (karsi - sinir);
        }
        var hareketOnce = transform.position;
        cc.Move((yatayHizV + itme + Vector3.up * dikeyHiz) * dt);
        // fırlama kilidi: tek karede zıplama + basamak payının ötesinde yukarı kayma fizik çözücüsünün itmesidir (oyuncu bir şeyin
        // içine girince tepesine fırlatılıyordu, "havaya uçma") → geri alınır, kaynağı loga yazılır
        float dy = transform.position.y - hareketOnce.y, yatayYol = new Vector2(transform.position.x - hareketOnce.x, transform.position.z - hareketOnce.z).magnitude;
        float izin = Mathf.Max(0f, dikeyHiz * dt) + cc.stepOffset + 0.12f + yatayYol * 1.05f;   // rampa/merdiven: 45°'ye kadar serbest (düşük FPS'te de)
        if (dy > izin && asmaT < 0f)
        {
            transform.position = new Vector3(transform.position.x, hareketOnce.y + Mathf.Max(0f, dikeyHiz * dt), transform.position.z);
            Physics.SyncTransforms();
            if (Time.time - firlamaLogT > 1f) { firlamaLogT = Time.time; Debug.Log($"[FIRLAMA] engellendi dy={dy:F2} konum={transform.position:F1} son çarpan={sonCarpan}"); }
        }
        guncellemeSonu = transform.position;
        KameraGuncelle(dt, new Vector3(cc.velocity.x, 0, cc.velocity.z).magnitude, comel);
    }

    // ---------- M3: yüzüstü, engel aşma, topallama ----------
    bool oncekiYerde = true; float inisDus;
    OyuncuCan can; float ccBoy = 1.8f; Vector3 ccMerkez = new Vector3(0, 0.9f, 0);
    public bool Yuzustu { get; private set; }
    public float YuzustuOran { get; private set; }
    public float Topal { get; private set; }
    float asmaT = -1f, asmaSure; Vector3 asmaBas, asmaTepe, asmaSon;
    public bool EngelAsiyor => asmaT >= 0;

    void YuzustuDegistir()
    {
        if (!cc) return;
        if (!Yuzustu) { Yuzustu = true; cc.height = 0.6f; cc.center = new Vector3(ccMerkez.x, 0.3f + (ccMerkez.y - ccBoy * 0.5f), ccMerkez.z); Sars(2f); return; }
        // kalkmadan önce baş üstü boş mu
        var alt = transform.position + Vector3.up * 0.35f;
        if (Physics.SphereCast(alt, cc.radius * 0.9f, Vector3.up, out _, ccBoy - 0.6f, ~0, QueryTriggerInteraction.Ignore)) return;
        Yuzustu = false; cc.height = ccBoy; cc.center = ccMerkez;
    }

    /// <summary>Önde 0,35–1,15 m yüksekliğinde, üstü boş bir engel varsa üstünden atlar (~0,5 sn).</summary>
    float sonAsma = -9f;
    bool EngelAs()
    {
        if (!cc || !cc.isGrounded || Time.time - sonAsma < 0.7f) return false;   // zincirleme tırmanma yok
        var ileri = transform.forward; var ayak = transform.position;
        // engel: diz-bel hizasında önde bir şey var
        if (!Physics.Raycast(ayak + Vector3.up * 0.5f, ileri, out var on, 0.9f, ~0, QueryTriggerInteraction.Ignore)) return false;
        // engelin üstü: önün biraz ilerisinden aşağı ışın
        var ust = on.point + ileri * 0.25f; ust.y = ayak.y + 1.4f;
        if (!Physics.Raycast(ust, Vector3.down, out var tepe, 1.4f, ~0, QueryTriggerInteraction.Ignore)) return false;
        float yuk = tepe.point.y - ayak.y; if (yuk < 0.35f || yuk > 1.15f || tepe.normal.y < 0.7f) return false;
        // karşı taraf: engelin ötesine yer var mı (en fazla 1 m kalınlık)
        Vector3 son = Vector3.zero; bool bulundu = false;
        for (float d = 0.5f; d <= 1.3f; d += 0.2f)
        {
            var p = on.point + ileri * d; p.y = tepe.point.y + 0.3f;
            if (Physics.CheckSphere(p + Vector3.up * 0.3f, 0.25f, ~0, QueryTriggerInteraction.Ignore)) return false;   // üstte kafa çarpar
            if (Physics.Raycast(p, Vector3.down, out var yer, 2.2f, ~0, QueryTriggerInteraction.Ignore) && yer.point.y < tepe.point.y - 0.3f)
            { son = yer.point + ileri * 0.35f; bulundu = true; break; }
        }
        if (!bulundu)
        {
            // üstüne çık (masa, sandık): yüzey en az ~0,6 m geniş olmalı ve üstünde ayakta duracak boşluk olmalı (duvar tepesine tırmanmak yok)
            son = tepe.point + ileri * 0.35f; var yan = Vector3.Cross(Vector3.up, ileri);
            foreach (var o in new[] { yan * 0.3f, -yan * 0.3f, ileri * 0.3f })
                if (!Physics.Raycast(son + o + Vector3.up * 0.5f, Vector3.down, out var yh, 0.9f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(yh.point.y - tepe.point.y) > 0.15f) return false;
            float r = cc.radius * 0.9f;
            if (Physics.CheckCapsule(son + Vector3.up * (r + 0.08f), son + Vector3.up * (ccBoy - r), r, ~0, QueryTriggerInteraction.Ignore)) return false;
        }
        sonAsma = Time.time;
        asmaBas = ayak; asmaTepe = new Vector3(tepe.point.x, tepe.point.y + 0.05f, tepe.point.z); asmaSon = son;
        asmaSure = Mathf.Lerp(0.42f, 0.62f, Mathf.InverseLerp(0.35f, 1.15f, yuk)); asmaT = 0; cc.enabled = false; Sars(3f);
        var ses = OyunSes.Ornek; if (ses && ses.dusme) ses.Cal3B(ses.dusme, transform.position, 0.35f, 1.3f, 1f, 12f);
        return true;
    }

    void AsmaIlerle(float dt)
    {
        asmaT += dt; float u = Mathf.Clamp01(asmaT / asmaSure);
        // iki parçalı yay: tepeye çık, karşıya in; ortada en yüksek
        Vector3 p = u < 0.5f ? Vector3.Lerp(asmaBas, asmaTepe, Mathf.SmoothStep(0, 1, u * 2f)) : Vector3.Lerp(asmaTepe, asmaSon, Mathf.SmoothStep(0, 1, u * 2f - 1f));
        p.y += Mathf.Sin(u * Mathf.PI) * 0.18f;
        transform.position = p;
        if (u >= 1f) { asmaT = -1f; cc.enabled = true; yatayHizV = transform.forward * yuruyus * 0.6f; Sars(2.5f); }
    }

    public float Egim { get => egim; set => egim = value; }
    public float ComelOran => comelOran;
    public float KosuOran { get; private set; }          // 0..1 yumuşak (silah koşu pozu, adım uzunluğu)
    public float NefesDalga { get; private set; }        // -0,6..0,6 (silah da nefesle kalkar)
    float nefesFazi, nefesHizi = 1.6f, yanYatma;

    /// <summary>Göğüs kamerasını hıza göre salla (oyun içinde Update'ten, senaryo kaydında dışarıdan çağrılır).</summary>
    public void KameraGuncelle(float dt, float yatayHiz, bool comel, float bakisYaw = 0)
    {
        // gövde dinamiği: hızlanınca geri, yavaşlayınca öne yalpalama; dönüşte içe yatma; merdivende basamak sarsıntısı
        if (ilkKare) { oncekiHiz = yatayHiz; oncekiYaw = transform.eulerAngles.y; oncekiY = transform.position.y; ilkKare = false; }
        float ivme = Mathf.Clamp((yatayHiz - oncekiHiz) / Mathf.Max(dt, 1e-4f), -6f, 6f); oncekiHiz = yatayHiz;
        Yay.Kritik(ref egimYay, ref egimYayHiz, -ivme * 0.35f, 0.12f, dt);                 // hızlanınca hafif geri, durunca hafif öne
        float yawHiz = Mathf.DeltaAngle(oncekiYaw, transform.eulerAngles.y) / Mathf.Max(dt, 1e-4f); oncekiYaw = transform.eulerAngles.y;
        donusYatma = Yay.Yaklas(donusYatma, Mathf.Clamp(yawHiz * 0.012f, -2.5f, 2.5f), 0.1f, dt);
        float dikeyHizK = (transform.position.y - oncekiY) / Mathf.Max(dt, 1e-4f); oncekiY = transform.position.y;
        float merdiven = Mathf.Clamp01(Mathf.Abs(dikeyHizK) * 2.5f);

        // adım ritmi: koşuda adım uzar (kadans çılgınca artmasın)
        float kosuEk = Mathf.Clamp01((yatayHiz - yuruyus) / (kosu - yuruyus));
        KosuOran = Yay.Yaklas(KosuOran, kosuEk, 0.12f, dt);
        adimFazi += yatayHiz / (Mathf.Lerp(adimBoyu, adimBoyu * 1.45f, KosuOran) * (1f - (FPSProfil ? 0f : AdimAgirlik) * 0.25f)) * Mathf.PI * dt;   // kumda adım kısalır
        float hareket = Mathf.Clamp01(yatayHiz / yuruyus); Hareket = hareket;
        // yan adım: gövde adım yönüne hafif yatar
        float yanHiz = Vector3.Dot(cc ? cc.velocity : Vector3.zero, transform.right);
        yanYatma = Yay.Yaklas(yanYatma, Mathf.Clamp(-yanHiz * 0.55f, -1.8f, 1.8f), 0.12f, dt);
        comelOran = Yay.Yaklas(comelOran, comel ? 1 : 0, 0.07f, dt);   // çömelme/kalkma ~0,25 sn, yumuşak
        YuzustuOran = Yay.Yaklas(YuzustuOran, Yuzustu ? 1 : 0, 0.14f, dt);   // yere yatma ~0,5 sn

        // nefes: dinlenirken ~15/dk sakin, koşudan sonra ~35/dk derin; göğüs kalkar, kamera hafif yukarı bakar
        gurultuT += dt;
        float nx = (Mathf.PerlinNoise(gurultuT * 0.35f, 0.1f) - 0.5f), ny = (Mathf.PerlinNoise(0.7f, gurultuT * 0.3f) - 0.5f);
        float yorgun = 1f - Dayaniklilik;
        nefesHizi = Yay.Yaklas(nefesHizi, Mathf.Lerp(1.6f, 3.7f, Mathf.Max(yorgun, KosuOran * 0.6f)), 0.8f, dt);
        nefesFazi += nefesHizi * dt;
        float nefesDalga = Mathf.Sin(nefesFazi) * 0.5f + Mathf.Sin(nefesFazi * 2f + 1.2f) * 0.12f;   // nefes alma uzun, verme kısa
        NefesDalga = nefesDalga;
        float nefes = nefesDalga * Mathf.Lerp(0.006f, 0.016f, yorgun) * (1f - hareket * 0.5f);

        // travma sarsıntısı: sarsıntı = travma² × yüksek frekanslı gürültü; travma saniyede ~1,4 azalır
        travma = Mathf.Max(0, travma - dt * 1.4f); travmaT += dt * 22f;
        float t2 = travma * travma;
        sarsinti = new Vector3(Mathf.PerlinNoise(travmaT, 1.3f) - 0.5f, Mathf.PerlinNoise(4.1f, travmaT) - 0.5f, Mathf.PerlinNoise(travmaT, 7.7f) - 0.5f) * 2f * t2;
        // kamera tepmesi yayla geri gelir (kalıcı pay Tepme() içinde eğime işlendi)
        Yay.Kritik(ref kamTepme, ref kamTepmeHiz, Vector2.zero, kamToparlanma, dt);

        // yumuşak adım eğrisi: sin² (ayak basınca keskin kırılma yok), yan salınım yarım frekansta (sekiz çizer)
        float s = Mathf.Sin(adimFazi), c = Mathf.Cos(adimFazi * 0.5f), s2 = s * s;
        float adimG = hareket + KosuOran * 1.5f;
        Vector3 bob = new Vector3(c * yanSallanti * (1f + KosuOran * 0.6f + AdimAgirlik * 0.8f), -s2 * dikeySallanti * (2f + (FPSProfil ? 0f : AdimAgirlik) * 2.2f) + dikeySallanti, 0) * adimG;   // kumda ağır, derin adım
        bob *= 1f + merdiven * 0.7f;
        float basamak = -Mathf.Pow(s2, 5f) * 0.018f * merdiven;                 // ayak basamağa vurunca kısa sarsıntı
        nefes *= 1f + (1f - Dayaniklilik) * 2.5f; nx *= 1f + (1f - Dayaniklilik) * 1.8f; ny *= 1f + (1f - Dayaniklilik) * 1.8f;
        Vector3 yatmaKonum = new Vector3(Yatma * yatmaMesafe, -Mathf.Abs(Yatma) * 0.05f, 0);
        // topallama: sakat bacağa basınca kamera düşer ve yana yatar (adım çiftinin biri)
        float topalDus = Topal > 0 ? Mathf.Pow(Mathf.Max(0, Mathf.Sin(adimFazi * 0.5f)), 6f) * 0.06f * Topal * hareket : 0f;
        Vector3 konum = gogusKonumu + bob * (1f - YuzustuOran * 0.6f) + yatmaKonum + new Vector3(0, nefes - comelOran * 0.45f * (1f - YuzustuOran) - YuzustuOran * 1.12f + basamak - topalDus, 0) + sarsinti * 0.02f;
        inisDus = Mathf.MoveTowards(inisDus, 0f, dt * 0.5f) * Mathf.Exp(-dt * 6f);
        konum.y -= inisDus;
        kamera.localPosition = konum;
        ruzgarT += dt * (1.5f + RuzgarSarsinti * 4f);
        float darbe = RuzgarSarsinti * (Mathf.PerlinNoise(ruzgarT, 3.3f) - 0.5f) * 2f;   // rüzgâr darbesi: gövde sallanır
        float roll = c * yuvarlanma * (hareket + KosuOran * 1.8f) * (1f + AdimAgirlik * 0.6f) + nx * 1.2f + sarsinti.x * 5f - donusYatma + yanYatma + topalDus * 45f + darbe * 2.2f;
        float fp = FPSProfil ? 0.45f : 1f;   // FPS: adım eğimi, koşu eğilmesi ve gürültü daha sakin
        float pitch = egim + gogusEgimi + s2 * 0.8f * fp * hareket + ny * 1.0f * fp - sarsinti.y * 4f + egimYay + basamak * 60f - kamTepme.x
                      + KosuOran * 3.5f * fp - nefesDalga * Mathf.Lerp(0.25f, 0.9f, yorgun) * (1f - hareket * 0.5f);   // koşuda öne eğilir; nefeste göğüs kalkar
        float yaw = nx * 0.8f + sarsinti.z * 3f + bakisYaw + kamTepme.y + darbe * 0.9f;
        kamera.localRotation = Quaternion.Euler(pitch + BasKayma.y, yaw + BasKayma.x, roll - Yatma * yatmaAci);
    }
}
