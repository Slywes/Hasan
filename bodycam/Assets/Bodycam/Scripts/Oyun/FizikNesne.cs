using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Fiziksel eşya (sandalye, şişe, kutu, kova ...): Rigidbody + kütle önayarı, malzeme sesi, isteğe bağlı kırılma.
//  • mermi isabetinde itilir ve hasar alır (kırılabilirse kırılıp parçalara ayrılır), patlamada savrulur
//  • çarpınca hıza göre ses (havuzlu 3B kaynak, malzemeye göre); oyuncunun düşürdüğü/fırlattığı eşyanın sesi düşman botları meraklandırır
//  • F ile elle tutulur (Tasima), sol tıkla fırlatılır; fırlatılan eşya çarptığı kişiyi kısa süre sersemletir
//  • orta/ağır eşyada NavMeshObstacle (yalnız dururken oyar): botlar etrafından dolaşır, NavMesh bozulmaz
public class FizikNesne : MonoBehaviour, IEtkilesim
{
    public enum Agirlik { Hafif, Orta, Agir }
    public static readonly List<FizikNesne> Hepsi = new List<FizikNesne>();
    public Agirlik agirlik = Agirlik.Hafif;
    public Malzeme malzeme = Malzeme.Ahsap;
    public bool kirilabilir;
    public float dayanim = 40f;            // mermi başına ~25-45; kırılabilir değilse yalnız itilir
    public bool tasinabilir = true;         // F ile alınabilir (en çok 15 kg)
    public string ad;

    Rigidbody rb; float sesT, firlatmaT = -99f, oyuncuT = -99f, olusT; int atanTakim; string atan; bool kirildi;
    public Rigidbody Govde => rb;
    public bool Firlatildi => Time.time - firlatmaT < 3f;

    public static float Kutle(Agirlik a) => a == Agirlik.Hafif ? 1.2f : (a == Agirlik.Orta ? 7f : 35f);

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (!rb) { rb = gameObject.AddComponent<Rigidbody>(); rb.mass = Kutle(agirlik); }
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        if (rb.collisionDetectionMode == CollisionDetectionMode.Discrete) rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        if (!GetComponentInChildren<Collider>())
        {
            var b = SinirlarYerel(); var bc = gameObject.AddComponent<BoxCollider>(); bc.center = b.center; bc.size = Vector3.Max(b.size, Vector3.one * 0.02f);
        }
        foreach (var mc in GetComponentsInChildren<MeshCollider>()) if (!mc.convex) mc.convex = true;
        olusT = Time.time;
    }

    void Start()
    {
        if (agirlik != Agirlik.Hafif && !GetComponent<NavMeshObstacle>())
        {
            var b = SinirlarYerel(); var o = gameObject.AddComponent<NavMeshObstacle>();
            o.shape = NavMeshObstacleShape.Box; o.center = b.center; o.size = b.size; o.carving = true; o.carveOnlyStationary = true;
        }
        if (string.IsNullOrEmpty(ad)) ad = AdTemizle(name);
    }

    void OnEnable() { Hepsi.Add(this); if (tasinabilir) Etkilesim.Ekle(this); }
    void OnDisable() { Hepsi.Remove(this); Etkilesim.Cikar(this); }

    static string AdTemizle(string s)
    {
        s = s.Replace("(Clone)", "").Replace("_", " ").Trim();
        int i = s.IndexOf(" ("); if (i > 0) s = s.Substring(0, i);
        return s.Length > 22 ? s.Substring(0, 22) : s;
    }

    /// <summary>Renderer sınırları (yerel uzayda, kabaca).</summary>
    public Bounds SinirlarYerel()
    {
        var rs = GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return new Bounds(Vector3.zero, Vector3.one * 0.2f);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        var c = transform.InverseTransformPoint(b.center); var s = transform.InverseTransformVector(b.size);
        return new Bounds(c, new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)));
    }

    public Vector3 Merkez { get { var rs = GetComponentInChildren<Renderer>(); return rs ? rs.bounds.center : transform.position; } }

    /// <summary>Oyuncu bu eşyaya dokundu (itme, tutma, mermi): sesi bir süre "oyuncu kaynaklı" sayılır.</summary>
    public void OyuncuDokundu() { oyuncuT = Time.time; }
    public static void OyuncuDokundu(Rigidbody r) { if (r) { var f = r.GetComponent<FizikNesne>(); if (f) f.OyuncuDokundu(); } }

    public void Firlat(int takim, string kim) { firlatmaT = Time.time; atanTakim = takim; atan = kim; oyuncuT = Time.time; }

    // ---------- çarpışma ----------
    void OnCollisionEnter(Collision c)
    {
        if (kirildi || Time.time - olusT < 0.5f) return;   // sahne açılışında yerleşme sesleri yok
        float v = c.relativeVelocity.magnitude;
        // fırlatılan eşya birine çarptı: sersemletir
        if (Firlatildi && v > 2.5f)
        {
            var a = c.collider.GetComponentInParent<Asker>();
            if (a && !a.Olu && a.takim != atanTakim)
            {
                Istatistik.Atan = atan; a.Itil(c.relativeVelocity.normalized * -1f, agirlik == Agirlik.Hafif ? 2f : 6f);
                var b = a.GetComponent<Bot>(); if (b) b.Kor(agirlik == Agirlik.Hafif ? 1.2f : 1.8f);
                var u = a.GetComponent<Uyum>(); if (u) u.Sersemletildi(0.4f);
                VurusSes.Havuz3B(VurusSes.Rastgele("et"), c.GetContact(0).point, 0.5f, 0.8f, 1.5f, 18f);
                firlatmaT = -99f;
            }
            else { var u = c.collider.GetComponentInParent<Uyum>(); if (u) { u.Sersemletildi(0.4f); firlatmaT = -99f; } }
        }
        if (v < 0.9f || Time.time - sesT < 0.09f) return;
        sesT = Time.time;
        var p = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
        float guc = Mathf.Clamp01((v - 0.9f) / (agirlik == Agirlik.Hafif ? 5f : 4f));
        Cal(p, guc);
        if (kirilabilir && v > (malzeme == Malzeme.Cam ? 4.5f : 9f)) { Kir(c.relativeVelocity.normalized * -1f); return; }
        // oyuncunun düşürdüğü/fırlattığı eşyanın sesi: düşman botları sese gider (dikkat dağıtma)
        if (guc > 0.25f && Time.time - oyuncuT < 4f) Gurultu(p, 5f + guc * 9f + (agirlik == Agirlik.Agir ? 4f : 0f));
    }

    void Cal(Vector3 p, float guc)
    {
        AudioClip k = null; float perde = Random.Range(0.92f, 1.08f);
        switch (malzeme)
        {
            case Malzeme.Metal:
                var s = OyunSes.Ornek; k = s && s.sekme != null && s.sekme.Length > 0 && Random.value < 0.6f ? s.sekme[Random.Range(0, s.sekme.Length)] : VurusSes.Rastgele("carp_metal");
                break;
            case Malzeme.Cam: k = VurusSes.Rastgele("carp_sise"); break;
            case Malzeme.Plastik: k = VurusSes.Rastgele("carp_plastik"); break;
            case Malzeme.Karton: k = VurusSes.Rastgele("carp_karton"); break;
            case Malzeme.Beton: k = VurusSes.Rastgele("beton"); perde *= 0.7f; break;
            default: k = VurusSes.Rastgele("carp_ahsap"); break;
        }
        // ağır eşya pes, hafif eşya tiz
        perde *= agirlik == Agirlik.Hafif ? 1.15f : (agirlik == Agirlik.Agir ? 0.78f : 1f);
        VurusSes.Havuz3B(k, p, Mathf.Lerp(0.12f, 0.95f, guc), perde, 1f, 18f + guc * 10f);
    }

    /// <summary>Düşman botları ses kaynağına yönelir (oyuncunun takımı dışındakiler).</summary>
    public static void Gurultu(Vector3 p, float menzil)
    {
        var o = OyuncuHedef.Ornek; int takim = o ? o.takim : 0;
        foreach (var b in Bot.Hepsi) if (b && b.Asker && !b.Asker.Olu && b.Asker.takim != takim) b.SesDuydu(p, menzil);
    }

    // ---------- mermi, patlama ----------
    public void MermiIsabet(RaycastHit h, Vector3 yon, float itme, bool oyuncu)
    {
        if (kirildi) return;
        if (oyuncu) oyuncuT = Time.time;
        rb.AddForceAtPosition(yon * itme * (agirlik == Agirlik.Hafif ? 0.6f : 1f), h.point, ForceMode.Impulse);
        dayanim -= Random.Range(25f, 45f);
        if (kirilabilir && dayanim <= 0) Kir(yon);
    }

    public void Patlama(Vector3 merkez, float yaricap)
    {
        if (kirilabilir && Vector3.Distance(merkez, transform.position) < yaricap * 0.6f) Kir((transform.position - merkez).normalized);
    }

    /// <summary>Kırıl: malzemenin sesiyle parçalara ayrılır (cam kırığı ya da kıymık/plastik parçaları), nesne yok olur.</summary>
    public void Kir(Vector3 yon)
    {
        if (kirildi) return; kirildi = true;
        var p = Merkez; var b = SinirlarYerel(); float boy = Mathf.Clamp(b.size.magnitude * 0.25f, 0.02f, 0.18f);
        var r = GetComponentInChildren<Renderer>(); var mat = r ? r.sharedMaterial : null;
        if (malzeme == Malzeme.Cam) VurusSes.Havuz3B(VurusSes.Rastgele("cam_kir"), p, 1f, Random.Range(0.92f, 1.1f), 1.5f, 30f);
        else Cal(p, 1f);
        int adet = Mathf.Clamp(Mathf.RoundToInt(b.size.magnitude * 18f), 6, 18);
        Yuzey.CamKirigi(p, Vector3.up, yon, adet, mat, boy);
        if (Time.time - oyuncuT < 4f) Gurultu(p, 14f);
        if (Tasima.Ornek && Tasima.Ornek.Tutulan == this) Tasima.Ornek.Birak(false);
        Destroy(gameObject);
    }

    // ---------- F ile alma (IEtkilesim) ----------
    public bool Uygun(Transform oyuncu, int takim)
    {
        if (!tasinabilir || !rb || rb.isKinematic || rb.mass > 15f || kirildi || !Tasima.Ornek || Tasima.Ornek.Tutulan) return false;
        var kam = Camera.main; if (!kam) return false;
        // yalnız doğrudan bakılan eşya (kapı, şüpheli gibi diğer etkileşimleri gölgelemesin)
        return Physics.Raycast(kam.transform.position, kam.transform.forward, out var h, 2.3f, ~0, QueryTriggerInteraction.Ignore) && h.collider.GetComponentInParent<FizikNesne>() == this;
    }
    public string Ipucu => $"Al · {ad}";
    public float Sure => 0f;
    public Vector3 Konum => Merkez;
    public float Menzil => 1.9f;
    public void Tamam(Transform oyuncu) { if (Tasima.Ornek) Tasima.Ornek.Al(this); }
    public void Iptal() { }
    public void Ilerle(float oran) { }

    /// <summary>Sahnedeki serbest rijit gövdelere (eşyalar) FizikNesne ekler: haritaya dokunmadan çarpışma sesi, alma ve kırılma.</summary>
    public static void SahneyiTara()
    {
        foreach (var r in Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
        {
            if (!r || r.isKinematic || r.GetComponent<FizikNesne>() || r.GetComponentInParent<IVurulabilir>() != null || r.GetComponent<FirlatilanNesne>()) continue;
            if (r.GetComponentInParent<Asker>() || r.GetComponentInParent<Kapi>() || r.mass < 0.05f) continue;
            var c = r.GetComponentInChildren<Collider>(); var m = c ? Yuzey.Bul(c) : Malzeme.Ahsap; if (m == Malzeme.Et) m = Malzeme.Ahsap;
            var f = r.gameObject.AddComponent<FizikNesne>();   // alanlar Start'tan önce ayarlanır (engel/ad Start'ta)
            f.agirlik = r.mass < 4f ? Agirlik.Hafif : (r.mass < 20f ? Agirlik.Orta : Agirlik.Agir);
            f.tasinabilir = r.mass <= 15f; f.malzeme = m; f.kirilabilir = m == Malzeme.Cam;
        }
    }
}
