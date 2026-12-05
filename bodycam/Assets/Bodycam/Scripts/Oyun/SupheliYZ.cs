using UnityEngine;

// Şüpheli yapay zekâsı.
// Silahlı: bekler → polisi görür ya da silah sesi duyar → döner, nişan alır → aralıklarla ateş eder (isabet şansı mesafeye bağlı).
// Kaçan: çömelmiş saklanır → silah sesi duyar ya da polis yaklaşırsa depo kapısına koşar ve kaybolur.
[RequireComponent(typeof(Supheli))]
public class SupheliYZ : MonoBehaviour
{
    public enum Tip { Silahli, Kacan }
    public Tip tip;
    public Transform oyuncuKam;
    public OyuncuCan can;
    public Vector3[] kacisYolu;
    public Material alevMalzeme;
    public float gorusMesafesi = 16f, gorusAcisi = 75f, kosuHizi = 3.4f;

    public bool Etkisiz => s != null && (s.vuruldu || kacti);
    public bool Kacti => kacti;

    enum D { Bekle, Fark, Nisan, Kac, Bitti }
    D d = D.Bekle;
    Supheli s; float farkSure, atesSure, atesAnim, gormedenSure, yol; int ates; bool kacti;
    Light namlu; GameObject alev; float alevSure;

    void Start()
    {
        s = GetComponent<Supheli>(); s.Hazirla();
        s.Durum(tip == Tip.Kacan ? "Crouch_Idle_Loop" : "Pistol_Idle_Loop", 0.02f, true, true);
        OyunSes.SilahSesi += Duydu;
        namlu = new GameObject("SupheliNamlu").AddComponent<Light>(); namlu.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
        namlu.type = LightType.Point; namlu.lightUnit = UnityEngine.Rendering.LightUnit.Lumen; namlu.intensity = 220; namlu.range = 5; namlu.color = new Color(1f, 0.72f, 0.4f); namlu.enabled = false;
        alev = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(alev.GetComponent<Collider>()); alev.transform.localScale = Vector3.one * 0.22f;
        alev.GetComponent<Renderer>().sharedMaterial = alevMalzeme; alev.SetActive(false);
    }

    void OnDestroy() { OyunSes.SilahSesi -= Duydu; }

    void Duydu(Vector3 p)
    {
        if (d != D.Bekle || s.vuruldu || Vector3.Distance(p, transform.position) > 30f) return;
        if (tip == Tip.Kacan) KacBasla(); else { d = D.Fark; farkSure = 0.45f; }
    }

    bool Goruyor()
    {
        if (!oyuncuKam || (can && can.olu)) return false;
        var goz = s.Kafa.position; var fark = oyuncuKam.position - goz;
        if (fark.magnitude > gorusMesafesi) return false;
        if (d == D.Bekle && Vector3.Angle(transform.forward, new Vector3(fark.x, 0, fark.z)) > gorusAcisi) return false;
        var bas = goz + fark.normalized * 0.35f;
        if (Physics.Linecast(bas, oyuncuKam.position, out var h) && !h.collider.transform.IsChildOf(oyuncuKam.root) && !h.collider.transform.IsChildOf(transform)) return false;
        return true;
    }

    void Don(float dt, float hiz = 6f)
    {
        var fark = oyuncuKam.position - transform.position; fark.y = 0;
        if (fark.sqrMagnitude < 0.01f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(fark), 1f - Mathf.Exp(-dt * hiz));
    }

    void KacBasla() { d = D.Kac; s.Durum("Sprint_Loop", 0.25f); if (OyunSes.Ornek) OyunSes.Ornek.Cal(OyunSes.Ornek.bagirDur, 0.9f); }

    void AtesEt()
    {
        ates++; atesAnim = 0.6f;
        s.AtesTepme(); s.Durum("Pistol_Shoot", 0.05f);
        var uc = s.tabanca ? s.tabanca.position : s.Kafa.position + transform.forward * 0.5f;
        var hedef = oyuncuKam.position + Vector3.down * 0.25f;
        float mesafe = Vector3.Distance(uc, hedef);
        // isabet: yakında yüksek; ilk atış çoğu zaman ıskalar (panik), polisin canı 100 → yaklaşık 3 isabet
        float sapma = Mathf.Lerp(1.5f, 6f, Mathf.InverseLerp(3f, 14f, mesafe)) * (ates == 1 ? 2.2f : 1f);
        var yon = Quaternion.Euler(Random.Range(-sapma, sapma), Random.Range(-sapma, sapma), 0) * (hedef - uc).normalized;
        if (Physics.Raycast(uc + yon * 0.3f, yon, out var h, 60f))
        {
            if (h.collider.transform.IsChildOf(oyuncuKam.root)) { if (can) can.Hasar(34f, uc); }
            else if (BodycamEfekt.Ornek) BodycamEfekt.Ornek.Vurus(h.point, h.normal);
        }
        namlu.transform.position = uc + yon * 0.2f; namlu.enabled = true;
        alev.transform.position = uc + yon * 0.2f; alev.transform.rotation = Quaternion.LookRotation(alev.transform.position - oyuncuKam.position) * Quaternion.Euler(0, 0, Random.Range(0, 360f)); alev.SetActive(true);
        alevSure = 0.04f;
        if (BodycamEfekt.Ornek) BodycamEfekt.Ornek.Duman(uc, yon);
        if (OyunSes.Ornek) OyunSes.Ornek.Cal3B(OyunSes.Ornek.uzakAtis, uc, 1f);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (OyunMenu.Acik) return;
        alevSure -= dt; if (alevSure <= 0 && namlu) { namlu.enabled = false; alev.SetActive(false); }
        if (kacti) return;
        if (s.vuruldu) { if (d != D.Bitti) { d = D.Bitti; if (OyunSes.Ornek) OyunSes.Ornek.Cal3B(OyunSes.Ornek.dusme, transform.position, 1f); } s.Adim(dt); return; }
        switch (d)
        {
            case D.Bekle:
                if (Goruyor())
                {
                    if (tip == Tip.Kacan) { if (Vector3.Distance(oyuncuKam.position, transform.position) < 7f) KacBasla(); }
                    else { d = D.Fark; farkSure = 0.7f; }
                }
                break;
            case D.Fark:
                Don(dt); farkSure -= dt;
                if (farkSure <= 0) { d = D.Nisan; s.Durum("Pistol_Aim_Neutral", 0.3f); atesSure = Random.Range(0.6f, 1.0f); }
                break;
            case D.Nisan:
                Don(dt, 8f); s.nisan = Mathf.MoveTowards(s.nisan, 0.6f, dt * 2f);
                atesAnim -= dt; if (atesAnim <= 0 && s.SuankiDurum == "Pistol_Shoot") s.Durum("Pistol_Aim_Neutral", 0.15f);
                bool gor = Goruyor(); gormedenSure = gor ? 0 : gormedenSure + dt;
                atesSure -= dt;
                if (gor && atesSure <= 0) { AtesEt(); atesSure = Random.Range(0.8f, 1.5f); }
                break;
            case D.Kac:
                if (kacisYolu == null || kacisYolu.Length < 2) { kacti = true; gameObject.SetActive(false); return; }
                yol += kosuHizi * dt; float kalan = yol; int seg = 0;
                while (seg < kacisYolu.Length - 1 && kalan > Vector3.Distance(kacisYolu[seg], kacisYolu[seg + 1])) { kalan -= Vector3.Distance(kacisYolu[seg], kacisYolu[seg + 1]); seg++; }
                if (seg >= kacisYolu.Length - 1) { kacti = true; gameObject.SetActive(false); return; }
                var yon = (kacisYolu[seg + 1] - kacisYolu[seg]).normalized;
                transform.SetPositionAndRotation(kacisYolu[seg] + yon * kalan, Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(yon), 1f - Mathf.Exp(-dt * 10f)));
                break;
        }
        s.Adim(dt);
    }
}
