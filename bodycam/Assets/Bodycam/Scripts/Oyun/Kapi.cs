using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Menteşeli kapı (iki yöne açılır: açanın tersine).
//   F kısa bas: aç / kapat.  F basılı tut: yavaşça aralar (bırakınca olduğu yerde kalır: aralık bırak, odayı kontrol et).
//   V (tekme): hızla çarparak açılır; arkasında duranı sendeletir; kanat bazen menteşeden kopar.
// Botlar yaklaşınca iterek açar. Yol ağı kapı kanadı olmadan pişirilir (kanatlar pişirmeden sonra eklenir).
public class Kapi : MonoBehaviour, IEtkilesim
{
    public static readonly List<Kapi> Hepsi = new List<Kapi>();
    public Transform kanat;                     // menteşe = bu nesnenin konumu; kanat yerel +X yönünde uzanır
    public float genislik = 1.1f, enCokAci = 100f;
    public bool kirilabilir = true;
    float aci, hedef, hiz = 220f; bool kirik;
    bool tutuyor; float basmaT; Transform acan;
    float botT; float sesT;

    void OnEnable() { Hepsi.Add(this); Etkilesim.Ekle(this); }
    void OnDisable() { Hepsi.Remove(this); Etkilesim.Cikar(this); }

    /// <summary>0: iki yöne de açılır; ±1: yalnız bu yöne (örn. odanın içine — kanat koridoru kapatmasın).</summary>
    public int zorunluYon;
    public bool Acik => kirik || Mathf.Abs(aci) > 80f;   // yarı aralık (45–80°) kanat 1,1 m boşluğun yarısını kapatıyordu
    public Vector3 Orta => Merkez;

    Vector3 Merkez => transform.position + transform.right * genislik * 0.5f + Vector3.up * 1.0f;

    /// <summary>Açanın bulunduğu tarafın tersine dön (+: kapının ön yüzünden uzağa).</summary>
    float Yon(Vector3 kimden) => Vector3.Dot(kimden - Merkez, transform.forward) > 0 ? -1f : 1f;

    public void Ac(Vector3 kimden, float derece, float donusHizi)
    {
        if (kirik) return;
        float y = zorunluYon != 0 ? zorunluYon : (Mathf.Abs(aci) > 5f ? Mathf.Sign(aci) : Yon(kimden));
        hedef = y * Mathf.Clamp(derece, 0, enCokAci); hiz = donusHizi;
    }

    public void Kapat(float donusHizi = 160f) { if (!kirik) { hedef = 0; hiz = donusHizi; } }

    public void Tekme(Transform kim)
    {
        if (kirik) return;
        var s = OyunSes.Ornek;
        if (s && s.kapiTekme != null && s.kapiTekme.Length > 0) s.Cal3B(s.kapiTekme[Random.Range(0, s.kapiTekme.Length)], Merkez, 1f, Random.Range(0.95f, 1.05f), 3f, 50f);
        OyunSes.SilahSesiYay(Merkez);
        foreach (var u in Uyum.Hepsi) if (u && (u.transform.position - Merkez).sqrMagnitude < 8f * 8f) u.MoralDus(0.08f, 0.2f);
        float y = zorunluYon != 0 ? zorunluYon : (Mathf.Abs(aci) > 5f ? Mathf.Sign(aci) : Yon(kim.position));
        // arkasındakiler sendeler
        var arka = Merkez - transform.forward * y * -0.8f;
        foreach (var b in Bot.Hepsi.ToArray())
        {
            if (!b) continue; var a = b.GetComponent<Asker>(); if (!a || a.Olu) continue;
            if (Vector3.Distance(a.transform.position + Vector3.up, Merkez + transform.forward * -y * 0.9f) < 1.4f) a.Itil((a.transform.position - kim.position).normalized, 8f);
        }
        if (kirilabilir && Random.value < 0.35f) { Kop(kim); return; }
        hedef = y * enCokAci * 0.95f; hiz = 900f;
        if (s) s.Cal3B(s.kapiCarp, Merkez, 0.8f, 1f, 3f, 45f);
    }

    void Kop(Transform kim)
    {
        kirik = true;
        kanat.SetParent(null, true);
        var rb = kanat.gameObject.AddComponent<Rigidbody>(); rb.mass = 25f;
        var ileri = (Merkez - kim.position); ileri.y = 0; ileri.Normalize();
        rb.AddForceAtPosition(ileri * 220f + Vector3.up * 30f, kanat.position + Vector3.up * 1.2f, ForceMode.Impulse);
        var s = OyunSes.Ornek; if (s) s.Cal3B(s.kapiCarp, Merkez, 1f, 0.85f, 3f, 50f);
        Etkilesim.Cikar(this);
    }

    void Update()
    {
        if (kirik || !kanat) return;
        // oyuncu: basılı tutma = yavaş aralama
        if (tutuyor)
        {
            bool bas = Tuslar.Basili("etkiles");
            float sure = Time.time - basmaT;
            if (bas && sure > 0.22f)
            {
                if (Mathf.Abs(hedef) < 1f && acan) hedef = Yon(acan.position) * 2f;
                hedef = Mathf.MoveTowards(hedef, Mathf.Sign(hedef == 0 ? 1 : hedef) * enCokAci, 32f * Time.deltaTime); hiz = 60f;
                if (Time.time - sesT > 1.6f && OyunSes.Ornek) { sesT = Time.time; OyunSes.Ornek.Cal3B(OyunSes.Ornek.kapi, Merkez, 0.35f, 1.1f, 2f, 20f); }
            }
            else if (!bas)
            {
                tutuyor = false;
                if (sure <= 0.22f)
                {   // kısa basış: aç/kapat
                    if (Mathf.Abs(aci) > 20f) { Kapat(); if (OyunSes.Ornek) OyunSes.Ornek.Cal3B(OyunSes.Ornek.kapiKapan, Merkez, 0.7f, 1f, 2f, 30f); }
                    else { Ac(acan ? acan.position : Merkez + transform.forward, 95f, 240f); if (OyunSes.Ornek) OyunSes.Ornek.Cal3B(OyunSes.Ornek.kapi, Merkez, 0.6f, 1.15f, 2f, 30f); }
                }
            }
        }
        // botlar: yaklaşan, yürüyen bot kapıyı iterek açar
        botT -= Time.deltaTime;
        if (botT <= 0)
        {
            botT = 0.15f;
            if (Mathf.Abs(aci) < 70f)
                foreach (var b in Bot.Hepsi)
                {
                    if (!b) continue;
                    var ag = b.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (!ag || !ag.enabled || ag.velocity.sqrMagnitude < 0.2f) continue;
                    var p = b.transform.position + Vector3.up; if ((p - Merkez).sqrMagnitude > 1.8f * 1.8f) continue;
                    if (b.Alarmda && Random.value < 0.6f) { Tekme(b.transform); b.Asker.Tekmele(); break; }
                    Ac(b.transform.position, 95f, 300f);
                    if (OyunSes.Ornek && Time.time - sesT > 1f) { sesT = Time.time; OyunSes.Ornek.Cal3B(OyunSes.Ornek.kapi, Merkez, 0.5f, 1.2f, 2f, 30f); }
                    break;
                }
        }
        // dönüş: hedefe yaylı yaklaşma (çarparak açılınca hafif geri seker)
        float onceki = aci;
        aci = Mathf.MoveTowards(aci, hedef, hiz * Time.deltaTime);
        if (hiz > 600f && Mathf.Abs(aci - hedef) < 0.5f) { hedef -= Mathf.Sign(hedef) * 12f; hiz = 120f; }   // duvara çarpıp seker
        // oyuncuyu ezmesin: kanat oyuncuya dönerken çarparsa dur
        if (Mathf.Abs(aci - onceki) > 0.01f && OyuncuHedef.Ornek)
        {
            var o = OyuncuHedef.Ornek.transform.position;
            var kanatUcu = transform.position + Quaternion.Euler(0, aci, 0) * transform.right * genislik;
            var ab = kanatUcu - transform.position; float t = Mathf.Clamp01(Vector3.Dot(o - transform.position, ab) / ab.sqrMagnitude);
            var en = transform.position + ab * t; en.y = o.y;
            if ((en - o).sqrMagnitude < 0.3f * 0.3f && t > 0.15f) { aci = onceki; hedef = onceki; }
        }
        kanat.localRotation = Quaternion.Euler(0, aci, 0);
    }

    // ---------- etkileşim ----------
    public bool Uygun(Transform oyuncu, int takim) => !kirik;
    public string Ipucu => Mathf.Abs(aci) > 20f ? "Kapıyı kapat  ·  V: tekmele" : "Kapıyı aç (basılı: yavaşça arala)  ·  V: tekmele";
    public float Sure => 0f;
    public Vector3 Konum => Merkez + transform.right * 0f;
    public float Menzil => 1.9f;
    public void Tamam(Transform oyuncu) { tutuyor = true; basmaT = Time.time; acan = oyuncu; }
    public void Iptal() { }
    public void Ilerle(float oran) { }
}
