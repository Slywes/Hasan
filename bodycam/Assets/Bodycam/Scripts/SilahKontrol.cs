using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

// Görüş modeli (eller + tabanca) ve bütün tabanca animasyonları. Animasyonlar zamanın saf fonksiyonudur:
// Poz(durum, t) aynı girdiye her zaman aynı pozu verir; böylece oyunda Update ilerletir, testte istenen an dondurulup çekilir.
//   Ateş    : tetik çekilir → sürgü geri (kovan fırlar, namlu alevi) → sürgü ileri; tepme yayı ellere ve kameraya
//   Boş     : son mermide sürgü geride kilitli kalır
//   Şarjör  : tabanca yana yatar → düğme → şarjör düşer → sol el kemere iner, yeni şarjörle döner → iter → (boşsa) sürgüyü çeker-bırakır → kavrama
//   Nişan   : sağ tık, tabanca merkeze ve göz hizasına
public class SilahKontrol : MonoBehaviour
{
    public enum Durum { Bosta, Ates, Sarjor }
    [Header("Bağlantılar")]
    public BodycamKontrol govdeKontrol;
    public GameObject kovanOrnegi;
    [Header("Mermi")]
    public int sarjorKapasite = 15, mermi = 15;
    public float atisAraligi = 0.11f;
    [Header("Konumlar (kameraya göre)")]
    public Vector3 belKonum = new Vector3(0.085f, -0.205f, 0.40f);
    public Vector3 nisanKonum = new Vector3(0.0f, -0.115f, 0.33f);

    Transform duzeltme, tabanca, surgu, tetik, sarjor, mermiT, elR, elL;
    Vector3 surguBas, tetikBas, sarjorBas, elLBas; Quaternion tetikBasR, elLBasR;
    Vector3 ileriL, yukariL;                         // görüş modeli yerel eksenleri (namlu, yukarı)
    Light namluIsik; Transform namluUcu; Renderer alevR;
    float durumT, ates; Durum durum; bool kilitli, bosDegistir, sarjorDustu;
    Vector3 tepmeKonum, tepmeHiz; Vector3 tepmeAci, tepmeAciHiz;
    Vector3 salinim, salinimHiz; float nisan;
    Transform yeniSarjor;

    void Awake()
    {
        if (duzeltme == null)
        {
            var kam = GetComponentInChildren<Camera>(); var d = kam ? kam.transform.Find("GorusModeli/Duzeltme") : null;
            if (d) Kur(d);
        }
    }

    public void Kur(Transform kok)
    {
        duzeltme = kok;
        tabanca = Bul(kok, "Surgu").parent;
        surgu = Bul(kok, "Surgu"); tetik = Bul(kok, "Tetik"); sarjor = Bul(kok, "Sarjor"); mermiT = Bul(kok, "Mermi");
        elR = Bul(kok, "El_R"); elL = Bul(kok, "El_L");
        surguBas = surgu.localPosition; tetikBas = tetik.localPosition; tetikBasR = tetik.localRotation;
        sarjorBas = sarjor.localPosition; elLBas = elL.localPosition; elLBasR = elL.localRotation;
        // namlu ekseni: sürgünün en uzun ekseni, yönü sürgü merkezinin kabzaya göre olduğu taraf
        var mf = surgu.GetComponent<MeshFilter>(); var b = mf.sharedMesh.bounds;
        Vector3 ext = Vector3.Scale(b.size, surgu.localScale), c = surgu.localPosition + surgu.localRotation * Vector3.Scale(b.center, surgu.localScale);
        int ax = ext.x >= ext.y && ext.x >= ext.z ? 0 : (ext.y >= ext.z ? 1 : 2);
        Vector3 Eks(int i, float s) { var v = Vector3.zero; v[i] = Mathf.Sign(s); return v; }
        Vector3 ileriY = surgu.localRotation * Eks(ax, 1); ileriL = surgu.localRotation * Eks(ax, c[ax] == 0 ? 1 : c[ax]);
        int up = -1; float enb = -1; for (int i = 0; i < 3; i++) if (i != ax && Mathf.Abs(c[i]) > enb) { enb = Mathf.Abs(c[i]); up = i; }
        yukariL = Eks(up, c[up]);
        // namlu ucu: sürgünün en önü
        namluUcu = new GameObject("NamluUcu").transform; namluUcu.SetParent(tabanca, false);
        namluUcu.localPosition = c + ileriL * (ext[ax] * 0.5f + 0.01f);
        namluIsik = new GameObject("NamluAlevi").AddComponent<Light>(); namluIsik.transform.SetParent(namluUcu, false);
        namluIsik.type = LightType.Point; namluIsik.color = new Color(1f, 0.72f, 0.38f); namluIsik.range = 8f; namluIsik.intensity = 0; namluIsik.enabled = false;
        var hd = namluIsik.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
        namluIsik.lightUnit = LightUnit.Lumen;
        // alev: iki çapraz ışıyan dörtgen
        var alev = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(alev.GetComponent<Collider>());
        alev.name = "Alev"; alev.transform.SetParent(namluUcu, false); alev.transform.localScale = Vector3.one * 0.07f;
        alevR = alev.GetComponent<Renderer>(); alevR.enabled = false;
        // eksenleri kameraya hizala: namlu → +Z, yukarı → +Y
        duzeltme.localRotation = Quaternion.Inverse(Quaternion.LookRotation(ileriL, yukariL));
    }

    public void AlevMalzemesi(Material m) { if (alevR) alevR.sharedMaterial = m; }

    static Transform Bul(Transform t, string ad)
    {
        if (t.name == ad) return t;
        foreach (Transform c in t) { var r = Bul(c, ad); if (r) return r; }
        return null;
    }

    void Update()
    {
        if (duzeltme == null) return;
        var m = Mouse.current; var k = Keyboard.current; float dt = Time.deltaTime;
        ates -= dt;
        if (durum == Durum.Bosta)
        {
            if (m != null && m.leftButton.isPressed && ates <= 0 && mermi > 0 && !kilitli) AtesEt();
            if (k != null && k.rKey.wasPressedThisFrame && mermi < sarjorKapasite + 1) SarjorDegistir();
        }
        nisan = Mathf.MoveTowards(nisan, m != null && m.rightButton.isPressed && durum != Durum.Sarjor ? 1 : 0, dt * 4f);
        // salınım (fare gecikmesi)
        Vector2 d = m != null ? m.delta.ReadValue() : Vector2.zero;
        Vector3 hedef = new Vector3(-d.x, -d.y, 0) * 0.00035f;
        salinimHiz += (hedef * 60f - salinim * 140f - salinimHiz * 16f) * dt; salinim += salinimHiz * dt;
        // tepme yayları
        tepmeHiz += (-tepmeKonum * 260f - tepmeHiz * 22f) * dt; tepmeKonum += tepmeHiz * dt;
        tepmeAciHiz += (-tepmeAci * 220f - tepmeAciHiz * 18f) * dt; tepmeAci += tepmeAciHiz * dt;
        durumT += dt;
        if (durum == Durum.Ates && durumT > 0.12f) durum = Durum.Bosta;
        if (durum == Durum.Sarjor && durumT > SarjorSure) SarjorBitti();
        if (durum == Durum.Sarjor && !sarjorDustu && durumT > 0.42f) SarjorDusur();
        Poz(durum, durumT);
    }

    public void AtesEt()
    {
        durum = Durum.Ates; durumT = 0; ates = atisAraligi; mermi--;
        tepmeHiz += new Vector3(Random.Range(-0.15f, 0.15f), 0.35f, -1.6f);
        tepmeAciHiz += new Vector3(-95f, Random.Range(-25f, 25f), Random.Range(-30f, 30f));
        if (govdeKontrol) govdeKontrol.Sars(0.9f);
        if (mermi == 0) kilitli = true;
        if (kovanOrnegi) Invoke(nameof(KovanFirlat), 0.02f);
        // vuruş: kameradan ışın
        var kam = Camera.main.transform;
        if (Physics.Raycast(kam.position, kam.forward, out var hit, 200f))
        {
            var iz = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(iz.GetComponent<Collider>());
            iz.transform.position = hit.point + hit.normal * 0.002f; iz.transform.rotation = Quaternion.LookRotation(-hit.normal);
            iz.transform.localScale = Vector3.one * 0.03f; iz.GetComponent<Renderer>().sharedMaterial = mermiIziMalzeme;
            if (hit.rigidbody) hit.rigidbody.AddForceAtPosition(kam.forward * 400f, hit.point);
            hit.collider.SendMessageUpwards("Vurul", hit, SendMessageOptions.DontRequireReceiver);
        }
    }
    public Material mermiIziMalzeme;

    void KovanFirlat()
    {
        var k = Instantiate(kovanOrnegi, surgu.position + surgu.TransformDirection(Vector3.zero), tabanca.rotation);
        k.SetActive(true);
        var rb = k.GetComponent<Rigidbody>() ?? k.AddComponent<Rigidbody>(); rb.mass = 0.012f;
        var kam = Camera.main.transform;
        rb.linearVelocity = kam.right * Random.Range(1.6f, 2.4f) + kam.up * Random.Range(1.0f, 1.6f) - kam.forward * 0.3f;
        rb.angularVelocity = Random.insideUnitSphere * 30f;
        Destroy(k, 8f);
    }

    float SarjorSure => bosDegistir ? 2.35f : 1.95f;
    public void SarjorDegistir() { durum = Durum.Sarjor; durumT = 0; bosDegistir = kilitli; sarjorDustu = false; }

    void SarjorDusur()
    {
        sarjorDustu = true;
        var eski = Instantiate(sarjor.gameObject, sarjor.position, sarjor.rotation);
        var rb = eski.AddComponent<Rigidbody>(); rb.mass = 0.08f; eski.AddComponent<BoxCollider>();
        rb.linearVelocity = -Camera.main.transform.up * 1.2f; Destroy(eski, 10f);
    }

    void SarjorBitti() { durum = Durum.Bosta; mermi = kilitli ? sarjorKapasite : sarjorKapasite + 1; kilitli = false; }

    static float S(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

    /// <summary>Saf poz: durum ve geçen süreye göre bütün parçaları yerleştirir.</summary>
    public void Poz(Durum dr, float t, bool testKilitli = false, bool testBos = false)
    {
        bool kil = kilitli || testKilitli;
        // gövde sallanması (yürüme)
        float faz = govdeKontrol ? govdeKontrol.AdimFazi : 0f, hiz = govdeKontrol ? govdeKontrol.Hareket : 0f;
        Vector3 bob = new Vector3(Mathf.Cos(faz * 0.5f) * 0.012f, -Mathf.Abs(Mathf.Sin(faz)) * 0.010f, 0) * hiz;
        float nefes = Mathf.Sin(Time.time * 1.5f) * 0.0025f;
        Vector3 konum = Vector3.Lerp(belKonum, nisanKonum, nisan) + bob + salinim + new Vector3(0, nefes, 0) + tepmeKonum * 0.05f;
        Quaternion don = Quaternion.Euler(tepmeAci.x * 0.06f + salinim.y * 400f, tepmeAci.y * 0.05f - salinim.x * 500f, tepmeAci.z * 0.05f + salinim.x * 300f);

        // şarjör değiştirme hareketleri
        float yat = 0, inis = 0, solCek = 0, solDon = 0, sarjorIn = 0, sarjorYeni = 1, surguCek = 0, dugme = 0;
        if (dr == Durum.Sarjor)
        {
            float T = bosDegistir || testBos ? 2.35f : 1.95f;
            yat = S(0.0f, 0.25f, t) * (1 - S(T - 0.35f, T - 0.05f, t));                          // tabanca yana yatar
            inis = yat;
            dugme = S(0.25f, 0.32f, t) * (1 - S(0.40f, 0.48f, t));                               // şarjör düğmesi
            sarjorIn = S(0.30f, 0.42f, t);                                                       // eski şarjör aşağı kayar (0,42'de düşer)
            solCek = S(0.15f, 0.45f, t) * (1 - S(1.05f, 1.30f, t));                              // sol el kemere iner, döner
            solDon = S(0.45f, 0.70f, t) * (1 - S(0.80f, 1.05f, t));
            sarjorYeni = t < 0.42f ? 1 : S(1.05f, 1.32f, t);                                     // yeni şarjör kabzaya girer
            if (bosDegistir || testBos) surguCek = S(1.50f, 1.68f, t) * (1 - S(1.72f, 1.78f, t));  // sürgüyü çek-bırak
        }
        konum += new Vector3(-0.02f * yat, -0.035f * inis, -0.03f * yat);
        don *= Quaternion.Euler(-8f * yat, -18f * yat, 32f * yat);
        duzeltme.parent.localPosition = konum; duzeltme.parent.localRotation = don;

        // tetik ve sürgü (atış)
        float tetikCek = dr == Durum.Ates ? S(0.0f, 0.03f, t) * (1 - S(0.05f, 0.11f, t)) : 0f;
        float surguGeri = dr == Durum.Ates ? S(0.0f, 0.025f, t) * (1 - S(0.035f, 0.09f, t)) : 0f;
        if (kil && !(dr == Durum.Sarjor && t > 1.70f)) surguGeri = Mathf.Max(surguGeri, dr == Durum.Ates && t < 0.035f ? surguGeri : 1f);
        surguGeri = Mathf.Max(surguGeri, surguCek * 1.1f);
        surgu.localPosition = surguBas - ileriL * 0.028f * surguGeri;
        tetik.localPosition = tetikBas - ileriL * 0.004f * tetikCek;
        // şarjör: aşağı kay / yeni şarjör aşağıdan girer
        float sarjorAsagi = dr == Durum.Sarjor ? (t < 0.42f ? sarjorIn * 0.05f : (1 - sarjorYeni) * 0.11f) : 0f;
        sarjor.localPosition = sarjorBas - yukariL * sarjorAsagi;
        sarjor.gameObject.SetActive(!(dr == Durum.Sarjor && t >= 0.42f && t < 0.62f));
        if (mermiT) mermiT.gameObject.SetActive(!(mermi == 0 && dr != Durum.Sarjor));
        // sol el: kavramadan çıkar, aşağı ve dışa iner (kemer), döner, şarjörü iter; boşsa sürgüyü kavrar
        Vector3 solHedef = elLBas + new Vector3(-0.10f, -0.22f, -0.05f) * solCek + new Vector3(0, 0.02f, 0) * dugme;
        if (surguCek > 0) solHedef = Vector3.Lerp(solHedef, elLBas + yukariL * 0.07f - ileriL * (0.02f + 0.03f * surguCek), Mathf.Min(1, surguCek * 3));
        elL.localPosition = solHedef;
        elL.localRotation = elLBasR * Quaternion.Euler(35f * solDon, -20f * solCek, 40f * solCek);
        // yeni şarjör sol eldeyken: eski şarjör nesnesi yeniden kullanılır (gizle/göster yukarıda)

        // namlu alevi
        bool alev = dr == Durum.Ates && t < 0.035f;
        if (namluIsik) { namluIsik.enabled = alev; namluIsik.intensity = alev ? 12000f : 0; }
        if (alevR) { alevR.enabled = alev; if (alev) alevR.transform.localRotation = Quaternion.LookRotation(-ileriL) * Quaternion.Euler(0, 0, Random.Range(0, 360f)); }
    }

    // test çekimleri için: tepme/salınım değerlerini doğrudan ver
    public void TestTepme(float geri, float aci) { tepmeKonum = new Vector3(0, 0.2f * geri, -geri); tepmeAci = new Vector3(-aci, 0, aci * 0.2f); }
    public void TestSifirla() { tepmeKonum = tepmeHiz = tepmeAci = tepmeAciHiz = salinim = salinimHiz = Vector3.zero; nisan = 0; durum = Durum.Bosta; }
}
