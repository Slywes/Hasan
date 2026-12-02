using UnityEngine;
using UnityEngine.InputSystem;

// Göğse takılı vücut kamerası ile birinci şahıs kontrol.
// Kamera baş değil göğüs hizasında (1,38 m), hafif sağda; yürüyüşte adım ritminde sallanır, nefesle kıpırdar,
// koşuda ve darbede sarsılır. Fare bakışı gövdeyi döndürür, eğim kamerada.
[RequireComponent(typeof(CharacterController))]
public class BodycamKontrol : MonoBehaviour
{
    [Header("Hareket (m/s)")]
    public float yuruyus = 1.7f, kosu = 4.4f, comelme = 0.9f, yercekimi = 9.81f;
    [Header("Bakış")]
    public float hassasiyet = 0.08f, egimSiniri = 75f;
    [Header("Kamera bağlantısı (göğüs)")]
    public Vector3 gogusKonumu = new Vector3(0.10f, 1.38f, 0.12f);
    public float gogusEgimi = 6f;                       // kamera göğüste hafif aşağı bakar
    [Header("Sallantı")]
    public float adimBoyu = 0.72f, dikeySallanti = 0.028f, yanSallanti = 0.022f, yuvarlanma = 1.6f;

    public Transform kamera;
    public float AdimFazi => adimFazi;
    public float Hareket { get; private set; }
    CharacterController cc;
    float egim, dikeyHiz, adimFazi, comelOran;
    Vector3 sarsinti, sarsintiHiz;
    float gurultuT;
    float oncekiHiz, egimYay, egimYayHiz, oncekiYaw, donusYatma, oncekiY; bool ilkKare = true;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        if (kamera == null) kamera = GetComponentInChildren<Camera>().transform;
        Cursor.lockState = CursorLockMode.Locked;
    }

    public void Sars(float guc)   // silah tepmesi, düşme, çarpma
    {
        sarsintiHiz += new Vector3(Random.Range(-1f, 1f), Random.Range(0.4f, 1f), Random.Range(-1f, 1f)) * guc;
    }

    // ---- oyun kontrolü (Bodycam tarzı): serbest nişan, eğilme, serbest bakış, ivmeli hareket, dayanıklılık ----
    public static bool Duraklatildi;
    [Header("Oyun")]
    public float fareCarpani = 1f;                      // menüden ayarlanır (PlayerPrefs "fare")
    public float nisanAlaniYatay = 6f, nisanAlaniDikey = 4f, yatmaMesafe = 0.30f, yatmaAci = 13f;
    public Vector2 NisanKayma { get; private set; }     // silahın ekranda serbest dolaşma açısı (derece)
    public Vector2 BasKayma { get; private set; }       // serbest bakış (Alt): baş gövdeden bağımsız
    public float Yatma { get; private set; }            // -1 sol, +1 sağ
    public float Dayaniklilik { get; private set; } = 1f;
    public bool NisanAliyor { get; private set; }
    public bool Kosuyor { get; private set; }
    public bool YurumeAktif = true;
    Vector3 yatayHizV; Vector2 fareYumusak; float yatmaHedef; bool fareUyarisi;

    void Start() { fareCarpani = PlayerPrefs.GetFloat("fare", 1f); }

    void Update()
    {
        var k = Keyboard.current; var m = Mouse.current;
        float dt = Time.deltaTime;
        if (m == null && !fareUyarisi) { fareUyarisi = true; Debug.LogWarning("GIRDI fare bulunamadı (Mouse.current boş)"); }
        if (Duraklatildi) { KameraGuncelle(dt, new Vector3(cc.velocity.x, 0, cc.velocity.z).magnitude, false); return; }
        if (m != null && m.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        NisanAliyor = m != null && m.rightButton.isPressed;

        // --- fare: önce serbest nişan alanı, taşan kısım gövdeyi/eğimi döndürür; Alt basılıyken yalnız baş döner ---
        Vector2 ham = Vector2.zero;
        if (m != null) ham = m.delta.ReadValue();
        else if (Pointer.current != null) ham = Pointer.current.delta.ReadValue();
        fareYumusak = Vector2.Lerp(fareYumusak, ham, 1f - Mathf.Exp(-dt * 40f));
        Vector2 d = fareYumusak * 0.09f * fareCarpani;
        bool serbestBakis = k != null && (k.leftAltKey.isPressed || k.rightAltKey.isPressed);
        float donusOnce = transform.eulerAngles.y;
        if (serbestBakis)
        {
            BasKayma = new Vector2(Mathf.Clamp(BasKayma.x + d.x, -75f, 75f), Mathf.Clamp(BasKayma.y - d.y, -45f, 45f));
        }
        else
        {
            BasKayma = Vector2.Lerp(BasKayma, Vector2.zero, 1f - Mathf.Exp(-dt * 8f));
            float alanX = NisanAliyor ? nisanAlaniYatay * 0.25f : nisanAlaniYatay, alanY = NisanAliyor ? nisanAlaniDikey * 0.25f : nisanAlaniDikey;
            var n = NisanKayma + new Vector2(d.x, -d.y);
            float tasX = n.x - Mathf.Clamp(n.x, -alanX, alanX), tasY = n.y - Mathf.Clamp(n.y, -alanY, alanY);
            n = new Vector2(Mathf.Clamp(n.x, -alanX, alanX), Mathf.Clamp(n.y, -alanY, alanY));
            // nişan alanı kendiliğinden yavaşça merkeze döner (gövde silahı takip eder)
            var merkez = Vector2.Lerp(n, Vector2.zero, 1f - Mathf.Exp(-dt * 1.5f)); var fark = n - merkez;
            NisanKayma = merkez;
            transform.Rotate(0, tasX + fark.x, 0);
            egim = Mathf.Clamp(egim + tasY + fark.y, -egimSiniri, egimSiniri);
        }
        Shader.SetGlobalFloat("_BodycamDonusHiz", Mathf.DeltaAngle(donusOnce, transform.eulerAngles.y) / Mathf.Max(dt, 1e-4f));

        // --- eğilme (Q/E): kademeli, duvara girmez ---
        yatmaHedef = 0;
        if (k != null) { if (k.qKey.isPressed) yatmaHedef -= 1; if (k.eKey.isPressed) yatmaHedef += 1; }
        if (yatmaHedef != 0)
        {
            var bas = transform.position + Vector3.up * 1.45f;
            if (Physics.SphereCast(bas, 0.14f, transform.right * Mathf.Sign(yatmaHedef), out var duvar, yatmaMesafe + 0.1f, ~0, QueryTriggerInteraction.Ignore))
                yatmaHedef *= Mathf.Clamp01((duvar.distance - 0.05f) / yatmaMesafe);
        }
        Yatma = Mathf.MoveTowards(Yatma, yatmaHedef, dt * 2.4f);

        // --- hareket: ivmeli; koşu dayanıklılık harcar ---
        Vector2 g = Vector2.zero; bool kos = false, comel = false;
        if (k != null && YurumeAktif)
        {
            g.x = (k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0);
            g.y = (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0);
            comel = k.leftCtrlKey.isPressed || k.cKey.isPressed;
            kos = k.leftShiftKey.isPressed && g.y > 0 && !comel && !NisanAliyor && Dayaniklilik > 0.08f;
        }
        Kosuyor = kos;
        Dayaniklilik = Mathf.Clamp01(Dayaniklilik + (kos ? -0.17f : 0.10f) * dt);
        float hiz = comel ? comelme : (kos ? kosu : (NisanAliyor ? yuruyus * 0.7f : yuruyus));
        if (Mathf.Abs(Yatma) > 0.3f) hiz = Mathf.Min(hiz, yuruyus * 0.6f);
        Vector3 yon = (transform.right * g.x + transform.forward * g.y);
        if (yon.sqrMagnitude > 1) yon.Normalize();
        float ivme = yon.sqrMagnitude > 0.01f ? 7f : 10f;
        yatayHizV = Vector3.MoveTowards(yatayHizV, yon * hiz, ivme * dt);
        if (cc.isGrounded) dikeyHiz = -1f; else dikeyHiz -= yercekimi * dt;
        cc.Move((yatayHizV + Vector3.up * dikeyHiz) * dt);
        KameraGuncelle(dt, new Vector3(cc.velocity.x, 0, cc.velocity.z).magnitude, comel);
    }

    public float Egim { get => egim; set => egim = value; }

    /// <summary>Göğüs kamerasını hıza göre salla (oyun içinde Update'ten, senaryo kaydında dışarıdan çağrılır).</summary>
    public void KameraGuncelle(float dt, float yatayHiz, bool comel, float bakisYaw = 0)
    {
        // gövde dinamiği: hızlanınca geri, yavaşlayınca öne yalpalama; dönüşte içe yatma; merdivende basamak sarsıntısı
        if (ilkKare) { oncekiHiz = yatayHiz; oncekiYaw = transform.eulerAngles.y; oncekiY = transform.position.y; ilkKare = false; }
        float ivme = Mathf.Clamp((yatayHiz - oncekiHiz) / Mathf.Max(dt, 1e-4f), -6f, 6f); oncekiHiz = yatayHiz;
        egimYayHiz += ((-ivme * 0.9f - egimYay) * 55f - egimYayHiz * 9f) * dt; egimYay += egimYayHiz * dt;
        float yawHiz = Mathf.DeltaAngle(oncekiYaw, transform.eulerAngles.y) / Mathf.Max(dt, 1e-4f); oncekiYaw = transform.eulerAngles.y;
        donusYatma = Mathf.Lerp(donusYatma, Mathf.Clamp(yawHiz * 0.03f, -5f, 5f), 1f - Mathf.Exp(-dt * 6f));
        float dikeyHizK = (transform.position.y - oncekiY) / Mathf.Max(dt, 1e-4f); oncekiY = transform.position.y;
        float merdiven = Mathf.Clamp01(Mathf.Abs(dikeyHizK) * 2.5f);

        // adım ritmi
        adimFazi += yatayHiz / adimBoyu * Mathf.PI * dt;
        float hareket = Mathf.Clamp01(yatayHiz / yuruyus); Hareket = hareket;
        float kosuEk = Mathf.Clamp01((yatayHiz - yuruyus) / (kosu - yuruyus));
        comelOran = Mathf.MoveTowards(comelOran, comel ? 1 : 0, dt * 3f);

        // nefes ve el titremesi (düşük frekanslı gürültü)
        gurultuT += dt;
        float nx = (Mathf.PerlinNoise(gurultuT * 0.35f, 0.1f) - 0.5f), ny = (Mathf.PerlinNoise(0.7f, gurultuT * 0.3f) - 0.5f);
        float nefes = Mathf.Sin(gurultuT * 1.6f) * 0.004f;

        // sarsıntı yayı (sönümlü)
        sarsintiHiz += (-sarsinti * 90f - sarsintiHiz * 12f) * dt;
        sarsinti += sarsintiHiz * dt;

        float s = Mathf.Sin(adimFazi), c = Mathf.Cos(adimFazi * 0.5f);
        Vector3 bob = new Vector3(c * yanSallanti, -Mathf.Abs(s) * dikeySallanti * 2f + dikeySallanti, 0) * (hareket + kosuEk * 1.4f);
        bob *= 1f + merdiven * 0.7f;
        float basamak = -Mathf.Pow(Mathf.Abs(s), 10f) * 0.018f * merdiven;                 // ayak basamağa vurunca kısa sarsıntı
        nefes *= 1f + (1f - Dayaniklilik) * 2.5f; nx *= 1f + (1f - Dayaniklilik) * 1.8f; ny *= 1f + (1f - Dayaniklilik) * 1.8f;
        Vector3 yatmaKonum = new Vector3(Yatma * yatmaMesafe, -Mathf.Abs(Yatma) * 0.05f, 0);
        Vector3 konum = gogusKonumu + bob + yatmaKonum + new Vector3(0, nefes - comelOran * 0.45f + basamak, 0) + sarsinti * 0.02f;
        kamera.localPosition = konum;
        float roll = c * yuvarlanma * (hareket + kosuEk * 1.8f) + nx * 1.2f + sarsinti.x * 6f - donusYatma;
        float pitch = egim + gogusEgimi + Mathf.Abs(s) * 0.8f * hareket + ny * 1.0f - sarsinti.y * 8f + egimYay + basamak * 60f;
        float yaw = nx * 0.8f + sarsinti.z * 4f + bakisYaw;
        kamera.localRotation = Quaternion.Euler(pitch + BasKayma.y, yaw + BasKayma.x, roll - Yatma * yatmaAci);
    }
}
