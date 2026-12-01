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

    void Update()
    {
        var k = Keyboard.current; var m = Mouse.current;
        float dt = Time.deltaTime;
        // bakış
        if (m != null)
        {
            Vector2 d = m.delta.ReadValue() * hassasiyet;
            transform.Rotate(0, d.x, 0);
            egim = Mathf.Clamp(egim - d.y, -egimSiniri, egimSiniri);
        }
        // hareket
        Vector2 g = Vector2.zero; bool kos = false, comel = false;
        if (k != null)
        {
            g.x = (k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0);
            g.y = (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0);
            kos = k.leftShiftKey.isPressed && g.y > 0; comel = k.leftCtrlKey.isPressed || k.cKey.isPressed;
        }
        float hiz = comel ? comelme : (kos ? kosu : yuruyus);
        Vector3 yon = (transform.right * g.x + transform.forward * g.y);
        if (yon.sqrMagnitude > 1) yon.Normalize();
        if (cc.isGrounded) dikeyHiz = -1f; else dikeyHiz -= yercekimi * dt;
        cc.Move((yon * hiz + Vector3.up * dikeyHiz) * dt);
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
        Vector3 konum = gogusKonumu + bob + new Vector3(0, nefes - comelOran * 0.45f + basamak, 0) + sarsinti * 0.02f;
        kamera.localPosition = konum;
        float roll = c * yuvarlanma * (hareket + kosuEk * 1.8f) + nx * 1.2f + sarsinti.x * 6f - donusYatma;
        float pitch = egim + gogusEgimi + Mathf.Abs(s) * 0.8f * hareket + ny * 1.0f - sarsinti.y * 8f + egimYay + basamak * 60f;
        float yaw = nx * 0.8f + sarsinti.z * 4f + bakisYaw;
        kamera.localRotation = Quaternion.Euler(pitch, yaw, roll);
    }
}
