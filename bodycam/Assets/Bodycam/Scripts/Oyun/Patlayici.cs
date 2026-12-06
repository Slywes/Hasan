using UnityEngine;

// Patlama hasarı ve sarsıntısı (el bombası, bomba): mesafeyle azalan hasar, siper arkasında büyük ölçüde korunma,
// fizik itmesi (cesetler, düşen silahlar, kovanlar, eşyalar; kırılabilir eşyalar kırılır), oyuncuya yakınlığa göre sarsıntı,
// kulak çınlaması ve sağırlık (sesler boğuklaşır, OyuncuYara).
public static class Patlayici
{
    /// <summary>takim: atanın takımı (-1: herkese, ör. bomba). atan: istatistik için adı.</summary>
    public static void Patla(Vector3 p, float yaricap, float enCokHasar, int takim, string atan, float guc)
    {
        if (BodycamEfekt.Ornek) BodycamEfekt.Ornek.Patlama(p, guc);
        var s = OyunSes.Ornek;
        if (s)
        {
            var kam = Camera.main ? Camera.main.transform.position : p;
            float m = Vector3.Distance(kam, p);
            s.Cal3B(m < 25f ? s.patlama : s.patlamaUzak, p, 1f, Random.Range(0.94f, 1.04f), 6f, 140f);   // gövde: alçak, ~2 sn sönüm
            if (m < 25f && s.patlamaYakin) s.Cal3B(s.patlamaYakin, p, 0.55f, Random.Range(0.96f, 1.04f), 4f, 60f);   // yakın: parlak çatırtı
            s.OrtamBastir(Mathf.Clamp01(1.2f - m / 40f));
        }
        OyunSes.SilahSesiYay(p);
        var merkez = p + Vector3.up * 0.35f;

        void Dene(IVurulabilir v, Transform hedefNokta, Transform kok)
        {
            if (v == null || !hedefNokta) return;
            var hedef = hedefNokta.position; float d = Vector3.Distance(merkez, hedef);
            if (d > yaricap) return;
            float oran = Mathf.Pow(1f - d / yaricap, 1.4f);
            // siper: patlama ile hedef arasında katı engel varsa hasarın %20'si
            if (Physics.Linecast(merkez, hedef, out var h, ~0, QueryTriggerInteraction.Ignore) && !h.collider.transform.IsChildOf(kok) && h.collider.GetComponentInParent<IVurulabilir>() == null) oran *= 0.2f;
            float hasar = enCokHasar * oran; if (hasar < 2f) return;
            Istatistik.Atan = atan;
            v.Vur(hasar, hedef, (hedef - merkez).normalized, takim);
        }
        foreach (var b in Bot.Hepsi.ToArray()) { if (!b) continue; var a = b.GetComponent<Asker>(); if (a && !a.Olu) Dene(a, a.Gogus ? a.Gogus : a.transform, a.transform); }
        var o = OyuncuHedef.Ornek; if (o && !o.Olu) Dene(o, o.NisanNoktasi, o.transform);
        foreach (var r in Object.FindObjectsByType<Rehine>(FindObjectsSortMode.None)) if (r && !r.Olu) Dene(r, r.Gogus, r.transform);

        // fizik itmesi
        var kirilacak = new System.Collections.Generic.List<FizikNesne>();
        foreach (var c in Physics.OverlapSphere(merkez, yaricap * 0.8f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (c.attachedRigidbody && !c.attachedRigidbody.isKinematic) c.attachedRigidbody.AddExplosionForce(220f * guc, merkez, yaricap, 0.4f, ForceMode.Impulse);
            var f = c.GetComponentInParent<FizikNesne>(); if (f && !kirilacak.Contains(f)) kirilacak.Add(f);
        }
        foreach (var f in kirilacak) if (f) f.Patlama(merkez, yaricap);

        // oyuncu: sarsıntı + kulak çınlaması
        if (o)
        {
            float d = Vector3.Distance(o.transform.position, p);
            var k = o.GetComponent<BodycamKontrol>(); if (k) k.Sars(Mathf.Lerp(14f, 0f, d / (yaricap * 3.5f)) * guc);
            if (d < yaricap * 1.6f && s) s.Cal(s.kulak, Mathf.Lerp(0.8f, 0.1f, d / (yaricap * 1.6f)));
            var yara = o.GetComponent<OyuncuYara>(); if (yara && d < yaricap * 2.5f) yara.Sagirlas(Mathf.Lerp(1f, 0.2f, d / (yaricap * 2.5f)) * Mathf.Min(1f, guc));
        }
    }
}
