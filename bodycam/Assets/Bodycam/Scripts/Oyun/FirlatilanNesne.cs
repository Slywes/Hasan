using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

// Fırlatılmış bomba: zıplar (çarpma sesi), fünye dolunca etkisini yapar.
public class FirlatilanNesne : MonoBehaviour
{
    public Firlatma.Tur tur; public float gecen; public int takim; public string atan;
    bool bitti; float sesT; Rigidbody rb;
    static readonly float[] FUNYE = { 1.7f, 1.5f, 3.0f };   // flaş ve sis: fırlatmadan sonra; el bombası: pim çekildiğinden beri

    void Awake() { rb = GetComponent<Rigidbody>(); }

    void OnCollisionEnter(Collision c)
    {
        float v = c.relativeVelocity.magnitude; if (v < 1.2f || Time.time - sesT < 0.08f) return;
        sesT = Time.time; var s = OyunSes.Ornek;
        if (s && s.sekme != null && s.sekme.Length > 0) s.Cal3B(s.sekme[Random.Range(0, Mathf.Min(3, s.sekme.Length))], transform.position, Mathf.Clamp01(v / 9f), Random.Range(0.92f, 1.1f), 1.5f, 30f);
        if (Bot.Hepsi.Count > 0) foreach (var b in Bot.Hepsi) if (b && Vector3.Distance(b.transform.position, transform.position) < 9f) b.BombaDuydu(transform.position, tur, takim);
    }

    void Update()
    {
        if (bitti) return;
        gecen += Time.deltaTime;
        if (gecen < FUNYE[(int)tur]) return;
        bitti = true;
        var p = transform.position;
        switch (tur)
        {
            case Firlatma.Tur.ElBombasi:
                Patlayici.Patla(p, 7.5f, 170f, takim, atan, 1f);
                Destroy(gameObject);
                break;
            case Firlatma.Tur.Flas:
                FlasPatla(p);
                Destroy(gameObject, 0.05f);
                break;
            case Firlatma.Tur.Sis:
                gameObject.AddComponent<SisAlani>();
                break;
        }
    }

    void FlasPatla(Vector3 p)
    {
        if (BodycamEfekt.Ornek) BodycamEfekt.Ornek.Flas(p);
        var s = OyunSes.Ornek; if (s) s.Cal3B(s.flas, p, 1f, Random.Range(0.96f, 1.04f), 6f, 120f);
        OyunSes.SilahSesiYay(p);
        // oyuncu
        var kam = Camera.main;
        if (kam && Firlatma.Ornek && OyuncuHedef.Ornek && !OyuncuHedef.Ornek.Olu)
        {
            float guc = FlasGucu(p, kam.transform.position, kam.transform.forward);
            if (guc > 0.02f) { GeceGorus.Beyazlat(1f, 1.2f, 0.25f * guc); guc = GeceGorus.FlasGucu(guc); }   // gece görüşü ışığı yükseltir: daha güçlü, daha uzun
            Firlatma.Ornek.Kor(guc, Mathf.Lerp(1.2f, 4.5f, guc) * GeceGorus.FlasCarpani);
        }
        // uyum (şüpheli, sivil): sersemletme
        foreach (var u in Uyum.Hepsi.ToArray())
        {
            if (!u) continue; float g = FlasGucu(p, u.Gogus.position + Vector3.up * 0.4f, u.transform.forward);
            if (g > 0.1f) u.Sersemletildi(g);
        }
        // botlar
        foreach (var b in Bot.Hepsi.ToArray())
        {
            if (!b) continue; var a = b.GetComponent<Asker>(); if (!a || a.Olu) continue;
            var goz = a.Kafa ? a.Kafa.position : b.transform.position + Vector3.up * 1.6f;
            float guc = FlasGucu(p, goz, b.transform.forward);
            if (guc > 0.1f) b.Kor(Mathf.Lerp(1.0f, 4.0f, guc));
        }
    }

    /// <summary>Flaşın göze etkisi: görüş hattı açık mı, bakış yönüne açı, mesafe.</summary>
    public static float FlasGucu(Vector3 p, Vector3 goz, Vector3 ileri)
    {
        var fark = p - goz; float m = fark.magnitude; if (m > 22f) return 0;
        if (Physics.Linecast(p + Vector3.up * 0.08f, goz, out var h, ~0, QueryTriggerInteraction.Ignore) && h.collider.GetComponentInParent<IVurulabilir>() == null && h.distance < m - 0.3f) return 0;
        float aci = Vector3.Angle(ileri, fark);
        float acik = aci < 50f ? 1f : (aci < 100f ? Mathf.Lerp(1f, 0.35f, (aci - 50f) / 50f) : 0.18f);
        float mesafe = Mathf.Clamp01(1.15f - m / 20f);
        return Mathf.Clamp01(acik * mesafe);
    }
}
