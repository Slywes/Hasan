using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

// Hazır (CC BY) FPS tabanca paketi + bizim bodycam sistemlerimiz.
// Paketin animasyonları (bekleme, yürüme, ateş, şarjör: kolay/tam) Legacy Animation ile oynatılır;
// üstüne bizim katmanlar: tepme yayı, kamera sarsıntısı, namlu alevi + ışığı, kovan fırlatma, fare salınımı, gövde sallanması, vuruş izi.
// "elle" kipinde (senaryo kaydı, editör) klipler kemik düzeyinde örneklenip karıştırılır; zaman dışarıdan ilerletilir.
public class HazirSilah : MonoBehaviour
{
    public BodycamKontrol govdeKontrol;
    public Animation anim;
    public Renderer[] silahParcalari;              // namlu ucu/kovan penceresi tahmini için
    public GameObject kovanOrnegi;
    public Material alevMalzeme, mermiIziMalzeme;
    public int sarjorKapasite = 15, mermi = 15;
    public int yedek = -1;                        // yedek mermi (-1: sınırsız). Sınırlıysa şarjörler ayrı ayrı sayılır (sarjorlar): yarım şarjör değiştirilirse içindeki mermi kaybolmaz, çantaya döner
    [System.NonSerialized] public System.Collections.Generic.List<int> sarjorlar;
    /// <summary>Yerden/cesetten mermi: yeni şarjörler olarak eklenir.</summary>
    public void MermiEkle(int adet) { if (yedek < 0 || adet <= 0) return; if (sarjorlar == null) { sarjorlar = new System.Collections.Generic.List<int>(); int y = yedek; while (y > 0) { int m = Mathf.Min(sarjorKapasite, y); sarjorlar.Add(m); y -= m; } } while (adet > 0) { int m = Mathf.Min(sarjorKapasite, adet); sarjorlar.Add(m); adet -= m; } yedek = 0; foreach (var m in sarjorlar) yedek += m; }
    public float atisAraligi = 0.16f;
    [Header("Silah tanımı (animasyon adlarında aranan parçalar)")]
    public string ad = "Tabanca";
    public string kBekle = "FPS_Pistol_Idle", kYuru = "FPS_Pistol_Walk", kKos = "", kAtes = "FPS_Pistol_Fire", kKolay = "Reload_easy", kTam = "Reload_full", kCek = "";
    public bool otomatik, tekTekDoldur;
    public bool yakin;                          // bıçak: mermi yok, kısa menzilli saplama
    public float yakinMenzil = 1.7f;
    public string[] yakinKlipleri;              // animasyonlu bıçak: rastgele savurma klipleri (Knife FPS paketi)
    public int sacma = 1;                       // pompalı: bir atışta birden çok saçma
    public float hasar = 45f, sapma = 0.6f, tepmeCarpani = 1f, sarsinti = 4.5f;
    [Header("Kamera tepmesi (derece) ve toparlanma yarı ömrü (sn)")]
    public float kameraTepme = 2.0f, kameraYatay = 0.35f, kameraToparlanma = 0.06f;   // tabanca; tüfekler SilahKur'da
    [Header("Nişan yardımı (görünmez mıknatıslık, derece)")]
    public float miknatisKalca = 2f, miknatisNisan = 0.7f;
    public AudioClip[] atisSesleri;
    public AudioClip sarjorSesi, kovanSesi;
    public AudioClip sesCikar, sesTak, sesSurgu;   // şarjör çıkar / tak / sürgü-kurma (animasyona zamanlı)
    public int takim;                           // dost ateşi yok
    public Vector3 pivot;                       // dönüşlerin merkezi: silahın kabzası (üst nesne uzayında)
    public Vector3 temelKonum; public Quaternion temelDonus = Quaternion.identity;
    public bool elle;
    Quaternion sonDon = Quaternion.identity;
    /// <summary>Namlunun dünya yönü (serbest nişan, tepme ve duruş dahil).</summary>
    public Vector3 NamluYonu { get { var kam = transform.parent; return kam ? kam.rotation * (sonDon * Quaternion.Inverse(temelDonus) * Vector3.forward) : transform.forward; } }
    [Range(0, 1)] public float nisan = 0.3f;
    /// <summary>FPS kalça pozisyonu: alçak tutuş ile nişan arasındaki oran (silah ekranda, namlu ileri) + ek kaydırma.</summary>
    public const float KALCA = 0.5f;
    /// <summary>Nişangâh gövdesinin alt ağı (SilahKur ayırır): CoD tarzı tam nişanda gizlenir, hedef görünür kalır.</summary>
    public int govdeAlt = -1; public Renderer govdeR; public Material gizliMat;
    Material govdeAsil; bool govdeGizli;
    Renderer isaretR; bool isaretArandi;
    void GovdeGuncelle(float n)
    {
        if (Application.isPlaying && BodycamKontrol.FPSProfil)
        {
            if (!isaretArandi) { isaretArandi = true; var t = transform.GetComponentsInChildren<Transform>(true); foreach (var x in t) if (x.name == "NisangahIsareti") { isaretR = x.GetComponent<Renderer>(); break; } }
            if (isaretR && isaretR.enabled) isaretR.enabled = false;   // nişan noktası HUD'da (silah nişanda aşağı indiği için model işareti ortada kalmaz)
        }
        if (!Application.isPlaying || govdeAlt < 0 || !govdeR || !gizliMat) return;
        bool gizle = false;   // nişangâh gizleme kapalı: görüşü kapatan tüfeğin arka kısmıydı → nişanda silah aşağı iner (aşağıda)
        if (gizle == govdeGizli) return;
        var m = govdeR.sharedMaterials; if (govdeAlt >= m.Length) return;
        if (!govdeAsil) govdeAsil = m[govdeAlt];
        m[govdeAlt] = gizle ? gizliMat : govdeAsil; govdeR.sharedMaterials = m; govdeGizli = gizle;
    }
    /// <summary>Silah boyutu (menü: 0 Dar = büyük silah, 1 Normal, 2 Geniş = küçük silah; varsayılan Geniş).</summary>
    public static int SilahBoyu { get => Mathf.Clamp(PlayerPrefs.GetInt("silahfov", 2), 0, 2); set => PlayerPrefs.SetInt("silahfov", value); }
    static readonly Vector3[] SILAH_UZAK = { Vector3.zero, new Vector3(0.006f, -0.006f, 0.035f), new Vector3(0.012f, -0.012f, 0.07f) };
    static Vector3 SilahUzaklik => SILAH_UZAK[SilahBoyu];
    float duvarK;   // 0..1: önündeki duvara yakınlık (namlu kalkar)
    public Vector3 kalcaEk = new Vector3(0.05f, -0.035f, -0.03f);    // 0: alçak tutuş (namlu aşağı, sağ alt), 1: nişan (kollar uzanır, silah ortaya)
    float nisanYumusak = 0.3f;
    public void NisanAyarla(float v) { nisan = nisanYumusak = v; }
    public float NisanOran => nisanYumusak;
    [Range(0, 1)] public float indirme;          // 1: silah aşağıda (değiştirme sırasında), 0: elde
    // duruşlar (üst nesne uzayında): alçak tutuş ↔ nişan; tabanca için varsayılanlar, tüfekler SilahKur'da ayarlanır
    public Vector3 alcakKonum = new Vector3(0.035f, -0.075f, -0.01f), nisanKonum = new Vector3(-0.022f, -0.01f, 0.085f);
    public Vector3 alcakAci = new Vector3(24f, -10f, -9f), nisanAci = new Vector3(-2.5f, 0f, 0f);
    Quaternion oncekiKam; bool kamIlk = true;
    Vector3 atalet, ataletHiz;                  // dönüşte silah bakışın gerisinde kalır (derece)
    public System.Action<string> olay;             // "ates", "kovan", "sarjor_tam", "sarjor_kolay" (ses için)
    public static bool AtesYasak;                  // raunt hazırlığı, bomba kurma/çözme, satın alma menüsü
    /// <summary>Süren seride kaçıncı atış (1: ilk atış — en isabetli, en dolgun ses).</summary>
    public int Seri { get; private set; }
    float sonAtisT = -9f, seriYon = 1f, isikGuc;
    [Header("Susturucu (T: tak / çıkar; baskında varsayılan takılı)")]
    public bool susturucuTakilabilir = true;
    bool? susturucu;
    public bool SusturucuOlabilir => susturucuTakilabilir && !yakin && sacma <= 1;
    /// <summary>Susturucu takılı mı: oyuncu seçmediyse polis baskınında takılı, takım maçında çıkarılmış.</summary>
    public bool Susturuculu { get => SusturucuOlabilir && (susturucu ?? (Bot.Baskin || GorevKarne.Aktif)); set => susturucu = value; }

    string cBekle, cYuru, cAtes, cKolay, cTam, cKos, cCek;
    float ates; bool degistiriyor, hazir;
    Vector3 tepme, tepmeHiz, tepmeAci, tepmeAciHiz, salinim, salinimHiz;
    Light namluIsik; Transform alev; Renderer alevR; float alevSure;
    // elle kip
    string ozel; float tOzel, tTemel, wYuru;
    Transform[] kemik; Vector3[] pA, pB, pC; Quaternion[] rA, rB, rC;

    public static string Klip(Animation a, string parca, string haric = ".00")
    {
        if (string.IsNullOrEmpty(parca)) return null;
        string yedek = null;
        foreach (AnimationState s in a)
        {
            if (!s.name.Contains(parca) || s.name.Contains(haric)) continue;
            if (s.name.Contains("Camera")) { yedek ??= s.name; continue; }   // kamera animasyonu değil, kol/silah iskeleti
            return s.name;
        }
        return yedek;
    }

    static void Yok(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

    void Start() { Hazirla(); }

    public void Hazirla()
    {
        if (hazir) return; hazir = true;
        cBekle = Klip(anim, kBekle); cYuru = Klip(anim, kYuru); cAtes = Klip(anim, kAtes); cKos = Klip(anim, kKos); cCek = Klip(anim, kCek);
        cKolay = Klip(anim, kKolay); cTam = Klip(anim, kTam) ?? cKolay;
        foreach (var c in new[] { cBekle, cYuru, cKos }) if (c != null) { anim[c].wrapMode = WrapMode.Loop; anim[c].layer = 0; }
        foreach (var c in new[] { cAtes, cKolay, cTam, cCek }) if (c != null) { anim[c].wrapMode = WrapMode.Once; anim[c].layer = 1; }
        if (!elle) anim.Play(cBekle);
        else
        {
            anim.enabled = false;
            kemik = anim.GetComponentsInChildren<Transform>(); int n = kemik.Length;
            pA = new Vector3[n]; pB = new Vector3[n]; pC = new Vector3[n]; rA = new Quaternion[n]; rB = new Quaternion[n]; rC = new Quaternion[n];
        }
        namluIsik = new GameObject("NamluIsigi").AddComponent<Light>(); namluIsik.transform.SetParent(transform, false);
        namluIsik.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
        namluIsik.type = LightType.Point; namluIsik.lightUnit = LightUnit.Lumen; namluIsik.color = new Color(1f, 0.7f, 0.38f); namluIsik.range = 4; namluIsik.enabled = false;
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Yok(q.GetComponent<Collider>()); alev = q.transform; alev.SetParent(transform, false);
        alev.localScale = Vector3.one * 0.09f; alevR = q.GetComponent<Renderer>(); alevR.sharedMaterial = alevMalzeme; alevR.enabled = false;
        alevR.shadowCastingMode = ShadowCastingMode.Off;
    }

    public Vector3 NamluNoktasi => NamluUcu(out _);
    Vector3 NamluUcu(out Vector3 ileri)
    {
        var kam = Camera.main.transform; ileri = kam.forward;
        float enIleri = float.MinValue; Vector3 uc = transform.position;
        foreach (var r in silahParcalari)
        {
            var b = r.bounds;
            for (int i = 0; i < 8; i++)
            {
                var p = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, ((i & 4) >> 1) - 1));
                float d = Vector3.Dot(p - kam.position, kam.forward);
                if (d > enIleri) { enIleri = d; uc = p; }
            }
        }
        var tum = silahParcalari[0].bounds; foreach (var r in silahParcalari) tum.Encapsulate(r.bounds);
        var merkez = tum.center + kam.up * tum.extents.y * 0.55f;
        return merkez + kam.forward * Vector3.Dot(uc - merkez, kam.forward);
    }

    void Update()
    {
        var m = Mouse.current; var k = Keyboard.current;
        // oyun: sağ tık nişan; yürürken alçak tutuş
        // Bodycam tarzı: boşta alçak tutuş (silah sağ altta, görüş açık), sağ tık tam nişan; koşarken daha da aşağı
        // FPS: boşta kalça pozisyonu (silah sağ altta görünür, namlu ileri); koşarken alçak; sağ tık tam nişan
        float kalca = BodycamKontrol.FPSProfil ? KALCA : 0.12f;
        nisan = Tuslar.Nisan ? 1f : (govdeKontrol && govdeKontrol.Kosuyor ? 0f : (govdeKontrol && govdeKontrol.Hareket > 0.3f ? kalca * 0.85f : kalca));
        bool atesBas = !AtesYasak && !Tasima.Tasiyor && !Tasima.FMesgul && (otomatik ? Tuslar.Ates : Tuslar.AtesBasildi);
        if (atesBas && mermi <= 0 && Tuslar.AtesBasildi && OyunSes.Ornek) OyunSes.Ornek.Bos();
        // T: susturucu tak / çıkar (kısa süre ateş edilemez)
        if (Tuslar.Basildi("susturucu") && !AtesYasak && SusturucuOlabilir && !OzelOynuyor && !degistiriyor && !OyunMenu.Acik)
        {
            Susturuculu = !Susturuculu; ates = 0.7f; olay?.Invoke("susturucu");
            if (OyunArayuz.Ornek) OyunArayuz.Ornek.Mesaj(Susturuculu ? "SUSTURUCU TAKILDI" : "SUSTURUCU ÇIKARILDI", 1.2f);
        }
        Adim(Time.deltaTime, (m != null ? m.delta.ReadValue() : Vector2.zero) + Tuslar.KolBakis(Time.deltaTime), atesBas, !AtesYasak && Tuslar.Basildi("sarjor"));
    }

    public bool OzelOynuyor => elle ? ozel != null : (cAtes != null && anim.IsPlaying(cAtes)) || (cKolay != null && anim.IsPlaying(cKolay)) || (cTam != null && anim.IsPlaying(cTam)) || (cCek != null && anim.IsPlaying(cCek));
    public bool Degistiriyor => degistiriyor;

    /// <summary>Silahı çekme animasyonu (silah değiştirince).</summary>
    public void Cek() { Hazirla(); degistiriyor = false; if (Application.isPlaying) olay?.Invoke("cek"); if (cCek != null) { if (elle) { ozel = cCek; tOzel = 0; } else { anim.Stop(); anim.Play(cBekle); anim.Play(cCek); } } }
    public float KlipUzunlugu(string parca) { var c = Klip(anim, parca); return c != null ? anim[c].length : 0; }

    public void Adim(float dt, Vector2 fare, bool atesBas, bool sarjorBas)
    {
        Hazirla();
        alevSure -= dt; if (alevSure <= 0) alevR.enabled = false;
        // namlu ışığı: anlık parlama, ~60 ms'de söner (açma/kapama yerine)
        if (namluIsik.enabled) { namluIsik.intensity = Mathf.MoveTowards(namluIsik.intensity, 0, isikGuc * dt / 0.06f); if (namluIsik.intensity <= 1f) namluIsik.enabled = false; }
        ates -= dt;
        if (degistiriyor && !OzelOynuyor)
        {
            if (tekTekDoldur)
            {   // pompalı: fişekler tek tek; ateşe basınca kesilir
                if (yedek != 0) { mermi = Mathf.Min(sarjorKapasite, mermi + 1); if (yedek > 0) yedek--; olay?.Invoke("fisek"); }
                if (mermi < sarjorKapasite && !atesBas && yedek != 0) Oynat(cKolay); else degistiriyor = false;
            }
            else
            {
                degistiriyor = false; int hedef = sarjorKapasite + (mermi > 0 ? 1 : 0);
                if (yedek < 0) mermi = hedef;
                else
                {   // gerçekçi şarjör: çıkan şarjör (içindeki mermiyle) çantaya döner, en dolu şarjör takılır; namludaki fişek kalır
                    if (sarjorlar == null) { sarjorlar = new System.Collections.Generic.List<int>(); int ky = yedek; while (ky > 0) { int km = Mathf.Min(sarjorKapasite, ky); sarjorlar.Add(km); ky -= km; } }
                    int namlu = mermi > 0 ? 1 : 0, cikan = mermi - namlu;
                    if (cikan > 0) sarjorlar.Add(cikan);
                    int enDolu = -1; for (int si = 0; si < sarjorlar.Count; si++) if (enDolu < 0 || sarjorlar[si] > sarjorlar[enDolu]) enDolu = si;
                    if (enDolu >= 0) { mermi = namlu + sarjorlar[enDolu]; sarjorlar.RemoveAt(enDolu); } else mermi = namlu;
                    yedek = 0; foreach (var sm in sarjorlar) yedek += sm;
                }
            }
        }
        if (!degistiriyor)
        {
            if (atesBas && ates <= 0 && mermi > 0 && duvarK < 0.6f) Ates();   // namlu duvara dayalıyken ateş yok
            if (sarjorBas && mermi <= sarjorKapasite && yedek != 0) SarjorDegistir();
        }
        float hiz = govdeKontrol ? govdeKontrol.Hareket : 0;
        if (elle) ElleAnim(dt, hiz);
        else if (cYuru != null)
        {
            float kos = govdeKontrol && govdeKontrol.Kosuyor && cKos != null ? 1f : 0f;
            anim.Blend(cYuru, hiz * (1 - kos), 0.25f); anim.Blend(cBekle, (1 - hiz) * (1 - kos), 0.25f);
            if (cKos != null) anim.Blend(cKos, kos, 0.3f);
        }
        salinimHiz += (new Vector3(-fare.x, -fare.y, 0) * 0.02f - salinim * 140f - salinimHiz * 16f) * dt; salinim += salinimHiz * dt;
        tepmeHiz += (-tepme * 400f - tepmeHiz * 22f) * dt; tepme += tepmeHiz * dt;
        tepmeAciHiz += (-tepmeAci * 400f - tepmeAciHiz * 22f) * dt; tepmeAci += tepmeAciHiz * dt;
        // atalet: kameranın açısal hızına karşı yay (derece)
        var kamT = Camera.main ? Camera.main.transform : transform.parent;
        if (kamT)
        {
            if (kamIlk) { oncekiKam = kamT.rotation; kamIlk = false; }
            var fark = Quaternion.Inverse(oncekiKam) * kamT.rotation; oncekiKam = kamT.rotation;
            var e = fark.eulerAngles; Vector3 hizAci = new Vector3(Mathf.DeltaAngle(0, e.x), Mathf.DeltaAngle(0, e.y), 0) / Mathf.Max(dt, 1e-4f);
            Vector3 hedefAtalet = Vector3.ClampMagnitude(new Vector3(-hizAci.x * 0.028f, -hizAci.y * 0.032f, -hizAci.y * 0.02f), 6f);
            ataletHiz += ((hedefAtalet - atalet) * 230f - ataletHiz * 24f) * dt; atalet += ataletHiz * dt;   // hafif, çabuk toparlanan atalet
        }
        nisanYumusak = Mathf.MoveTowards(nisanYumusak, nisan, dt * (BodycamKontrol.FPSProfil ? 4f : 5f));   // nişana ~0,25 sn (CoD tüfek: 250–350 ms)
        Uygula();
    }

    void Al(string klip, float t, Vector3[] p, Quaternion[] r)
    {
        var c = anim.GetClip(klip); c.SampleAnimation(anim.gameObject, Mathf.Clamp(t, 0, c.length));
        for (int i = 0; i < kemik.Length; i++) { p[i] = kemik[i].localPosition; r[i] = kemik[i].localRotation; }
    }

    void ElleAnim(float dt, float hiz)
    {
        wYuru = Mathf.MoveTowards(wYuru, hiz, dt * 4f); tTemel += dt;
        float LB = anim[cBekle].length; Al(cBekle, tTemel % LB, pA, rA);
        if (cYuru != null && wYuru > 0.001f)
        {
            float LY = anim[cYuru].length; Al(cYuru, (tTemel * (0.6f + 0.6f * hiz)) % LY, pB, rB);
            for (int i = 0; i < kemik.Length; i++) { pA[i] = Vector3.Lerp(pA[i], pB[i], wYuru); rA[i] = Quaternion.Slerp(rA[i], rB[i], wYuru); }
        }
        float w = 0;
        if (ozel != null)
        {
            tOzel += dt; float L = anim[ozel].length;
            if (tOzel >= L) ozel = null;
            else
            {
                Al(ozel, tOzel, pC, rC);
                w = (ozel == cAtes ? 1f : Mathf.Clamp01(tOzel / 0.12f)) * Mathf.Clamp01((L - tOzel) / 0.2f);
            }
        }
        for (int i = 0; i < kemik.Length; i++)
        {
            kemik[i].localPosition = w > 0 ? Vector3.Lerp(pA[i], pC[i], w) : pA[i];
            kemik[i].localRotation = w > 0 ? Quaternion.Slerp(rA[i], rC[i], w) : rA[i];
        }
    }

    public void Uygula()
    {
        float faz = govdeKontrol ? govdeKontrol.AdimFazi : 0, hz = govdeKontrol ? govdeKontrol.Hareket : 0;
        float n = Mathf.SmoothStep(0, 1, nisanYumusak), al = 1 - n;
        GovdeGuncelle(n);
        // adım: kollar gövdeyle birlikte sallanır (nişandayken daha az)
        float kosu = govdeKontrol ? govdeKontrol.KosuOran : 0f, nfs = govdeKontrol ? govdeKontrol.NefesDalga : 0f;
        float bobG = hz * (1f - (BodycamKontrol.FPSProfil ? 0.9f : 0.55f) * n) * (1f + kosu * 0.8f);   // CoD: nişanda silah neredeyse sabit
        float sn = Mathf.Sin(faz), sn2 = sn * sn, cy = Mathf.Cos(faz * 0.5f);
        // yumuşak sekiz: yatayda yarım frekans, dikeyde sin² (adım vuruşunda kırılma yok), hafif gecikmeli (eller gövdeyi izler)
        Vector3 bob = new Vector3(cy * 0.014f, -sn2 * 0.012f + 0.005f, -sn2 * 0.004f) * bobG;
        Vector3 bobAci = new Vector3(sn2 * 1.1f, cy * 0.9f, cy * 1.6f) * bobG;
        // nefes: silah göğüsle kalkar-iner (nişanda az)
        bob += new Vector3(0, nfs * 0.0035f, 0) * (1f - 0.7f * n); bobAci += new Vector3(-nfs * 0.6f, 0, 0) * (1f - 0.7f * n);
        // koşu pozu: namlu aşağı ve içe, silah göğse çekilir (nişan alınırsa iptal)
        float kp = kosu * (1f - n);
        bob += new Vector3(-0.03f, -0.045f, -0.03f) * kp; bobAci += new Vector3(14f, -24f, 16f) * kp;
        // duvara yaklaşınca namlu kalkar ve silah göğse çekilir (namlu duvarın içine girmez); çok yakında ateş edilmez
        if (Application.isPlaying && Camera.main)
        {
            var ck = Camera.main.transform; float boy = yakin ? 0.4f : (sarjorKapasite <= 17 ? 0.5f : 0.8f);
            float hd = boy; if (BodycamKontrol.FPSProfil) boy = 0.01f;   // CoD: duvara yaklaşınca namlu kalkmaz
            if (Physics.SphereCast(ck.position, 0.07f, ck.forward, out var dh, boy, ~0, QueryTriggerInteraction.Ignore) && !dh.collider.transform.IsChildOf(transform.root)) hd = dh.distance;
            duvarK = Mathf.MoveTowards(duvarK, Mathf.Clamp01(1f - hd / boy), Time.deltaTime * 4f);
        }
        bob += new Vector3(0.01f, 0.025f, -0.12f) * duvarK; bobAci += new Vector3(-42f, 14f, 6f) * duvarK;
        // alçak tutuş ↔ nişan
        Vector3 durusKonum = Vector3.Lerp(alcakKonum, nisanKonum, n);
        if (BodycamKontrol.FPSProfil) durusKonum += kalcaEk * Mathf.Clamp01(1f - Mathf.Abs(n - KALCA) / KALCA);   // kalçada silah sağa-aşağı açılır (nişanda ortaya gelir)
        // CoD "silah görüş açısı (geniş)": kalçada silah biraz uzakta ve sağ altta durur (ekranın ~üçte biri), nişanda tam yerine gelir
        if (BodycamKontrol.FPSProfil) durusKonum += SilahUzaklik * (1f - n);
        // CoD nişan: tam nişanda silah ekran ortasının altına iner, orta tamamen açık; nişan noktası HUD'daki kırmızı nokta
        if (BodycamKontrol.FPSProfil && !yakin) durusKonum += Vector3.down * 0.045f * n;
        Vector3 durusAci = Vector3.Lerp(alcakAci, nisanAci, n);
        Vector3 ataletKonum = new Vector3(atalet.y * 0.0016f, -atalet.x * 0.0012f, 0);
        // serbest nişan (silah ekranda dolaşır) + serbest bakışın tersi (baş dönerken silah gövdeyle kalır) + yorgunluk sallantısı
        Quaternion ek = Quaternion.identity;
        if (govdeKontrol)
        {
            var nk = govdeKontrol.NisanKayma; var bk = govdeKontrol.BasKayma;
            float yorgun = 1f - govdeKontrol.Dayaniklilik, tz = Time.time;
            var sallanti = new Vector3((Mathf.PerlinNoise(tz * 0.7f, 3.1f) - 0.5f), (Mathf.PerlinNoise(5.3f, tz * 0.6f) - 0.5f), 0) * (BodycamKontrol.FPSProfil ? 0f : 0.35f + yorgun * 3f);   // CoD: yorgunluk sallantısı yok
            // yaralıyken nişan titrer (hızlı, düzensiz)
            float tit = Application.isPlaying && !BodycamKontrol.FPSProfil ? OyuncuYara.Titreme : 0f;
            if (tit > 0.001f) sallanti += new Vector3(Mathf.PerlinNoise(tz * 6.5f, 1.7f) - 0.5f, Mathf.PerlinNoise(2.9f, tz * 7.3f) - 0.5f, 0) * tit * 2f;
            ek = Quaternion.Euler(0, -bk.x, 0) * Quaternion.Euler(-bk.y, 0, 0) * Quaternion.Euler(-nk.y + sallanti.y, nk.x + sallanti.x, 0);
        }
        // silah değiştirme: inen silah aşağı-sağa döner, gelen aşağıdan kalkar (indirme 0..1, SilahYonetici sürer)
        float ie = indirme * indirme * (3f - 2f * indirme);
        var don = ek * temelDonus * Quaternion.Euler(durusAci + bobAci + atalet + tepmeAci + new Vector3(salinim.y * 200f, -salinim.x * 250f, 0) + new Vector3(38f, -12f, -18f) * ie);
        transform.localRotation = don; sonDon = don;
        // dönüşler kabza etrafında: kabzanın yeri yalnız öteleme ile değişir
        transform.localPosition = temelKonum + durusKonum + bob + ataletKonum + salinim * 0.5f + new Vector3(0, tepme.y, tepme.z) + temelDonus * pivot - don * pivot + new Vector3(0.04f, -0.22f, -0.06f) * ie;
    }

    void Oynat(string c)
    {
        if (c == null) return;
        if (elle) { ozel = c; tOzel = 0; }
        else { anim.Stop(c); anim.Play(c); }
    }

    public void Ates()
    {
        Hazirla();
        if (yakin) { Sapla(); return; }
        ates = atisAraligi; mermi--;
        // seri: ilk atış isabetli ve "tok", seri uzadıkça tepme büyür ve namlu bir yana kayar (seri başına rastgele yön)
        float simdi = Application.isPlaying ? Time.time : sonAtisT + 1f;
        if (simdi - sonAtisT < atisAraligi * 1.9f + 0.05f) Seri++; else { Seri = 1; seriYon = Random.value < 0.5f ? -1f : 1f; }
        sonAtisT = simdi;
        float seriK = Mathf.Clamp01((Seri - 1) / 6f);
        float tepK = (Seri == 1 ? 1.1f : Mathf.Lerp(0.92f, 1.35f, seriK)) * (Susturuculu ? 0.9f : 1f);
        Oynat(cAtes); olay?.Invoke("ates");
        tepmeHiz += new Vector3(Random.Range(-0.08f, 0.08f), 0.35f, -1.3f) * tepmeCarpani * tepK;                 // ~3,5 cm geri, ~1 cm yukarı
        tepmeAciHiz += new Vector3(-Random.Range(150f, 180f), Random.Range(-14f, 14f), Random.Range(-22f, 22f)) * tepmeCarpani * tepK;   // silahın kendi kalkışı (kameraya düşen pay ayrı)
        if (govdeKontrol)
        {
            govdeKontrol.Sars(sarsinti * (Seri == 1 ? 1.2f : 1f));
            // kısa ve sert: kamera az kalkar, hızla toparlanır; kalıcı kayma az
            govdeKontrol.Tepme(kameraTepme * (nisanYumusak > 0.8f ? 0.8f : 1f) * tepK, kameraYatay * (1f + seriK * 0.8f), kameraToparlanma * 0.75f, 0.22f);
            if (Seri > 1 && Application.isPlaying) govdeKontrol.transform.Rotate(0, seriYon * kameraYatay * 0.35f * seriK, 0);   // seri sürüklenmesi
        }
        var uc = NamluUcu(out var ileri);
        isikGuc = Random.Range(200f, 340f) * (sacma > 1 ? 1.4f : 1f) * (Susturuculu ? 0.15f : 1f);   // susturucu: alev ve parlama neredeyse yok
        alev.localScale = Vector3.one * (Susturuculu ? 0.035f : 0.09f);
        namluIsik.transform.position = uc + ileri * 0.05f; namluIsik.enabled = true; namluIsik.intensity = isikGuc; namluIsik.range = Random.Range(4f, 6f);
        namluIsik.color = Color.Lerp(new Color(1f, 0.62f, 0.3f), new Color(1f, 0.78f, 0.48f), Random.value);
        alev.position = uc + ileri * 0.03f; alev.rotation = Quaternion.LookRotation(-ileri) * Quaternion.Euler(0, 0, Random.Range(0, 360f)); alevR.enabled = true;
        alevSure = 0.035f;
        if (BodycamEfekt.Ornek) BodycamEfekt.Ornek.Duman(uc + ileri * 0.02f, ileri);
        if (kovanOrnegi)
        {
            var kam = Camera.main.transform;
            var kv = Instantiate(kovanOrnegi, uc - ileri * 0.09f + kam.right * 0.012f, Random.rotation); kv.SetActive(true);
            var rb = kv.GetComponent<Rigidbody>() ?? kv.AddComponent<Rigidbody>(); rb.mass = 0.012f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearVelocity = kam.right * Random.Range(1.6f, 2.4f) + kam.up * Random.Range(1.0f, 1.6f) - kam.forward * 0.3f;
            rb.angularVelocity = Random.insideUnitSphere * 30f;
            if (Application.isPlaying)
            {
                Destroy(kv, 8f);
                var ks = kv.GetComponent<KovanSes>(); if (!ks) ks = kv.AddComponent<KovanSes>();
                var os = OyunSes.Ornek; ks.sesler = kovanSesi ? new[] { kovanSesi } : (os && os.kovan ? new[] { os.kovan } : null);
            }
        }
        var c = Camera.main.transform;
        var anaYon = Application.isPlaying ? NamluYonu : c.forward;
        float sp = sapma * (nisanYumusak > 0.8f ? (BodycamKontrol.FPSProfil ? 0.08f : 0.35f) : 1f) * (govdeKontrol ? 1f + govdeKontrol.Hareket * 0.8f : 1f) * (1f + Mathf.Min(Seri - 1, 8) * 0.07f) * (BodycamKontrol.FPSProfil ? 1f : Bastirma.SapmaCarpani);   // bastırma altında nişan dağılır
        for (int sc = 0; sc < Mathf.Max(1, sacma); sc++)
        {
        var atisYon = Quaternion.AngleAxis(Random.Range(0f, sp), Quaternion.LookRotation(anaYon) * Quaternion.Euler(0, 0, Random.Range(0, 360f)) * Vector3.up) * anaYon;
        if (Application.isPlaying) atisYon = Miknatis(c.position, atisYon);
        // mermi delme: ince ahşap/alçı/cam/kapıdan hasar kaybederek geçer (en çok 2 kez); metal ve beton durdurur
        var vurlar = Physics.RaycastAll(c.position, atisYon, 200f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(vurlar, (x, y) => x.distance.CompareTo(y.distance));
        float carpan = 1f; int delme = 0;
        foreach (var hit in vurlar)
        {
            if (hit.collider.transform.IsChildOf(transform.root)) continue;   // kendi gövdemiz
            var hedef = hit.collider.GetComponentInParent<IVurulabilir>();
            if (hedef != null)
            {
                // ROE, vuruştan önceki hale göre (bu kurşunla yaralanan, "yaralıya ateş" sayılmasın)
                var hk = hedef as Asker; var uy = hk ? hk.GetComponent<Uyum>() : null; var halOnce = uy ? uy.hal : Uyum.Hal.Serbest; bool oluOnce = hk && hk.Olu && !hk.Yarali;
                Istatistik.Atan = Istatistik.OyuncuAdi; hedef.Vur(Balistik.OyuncuHasari(this, hasar, hit.distance) * carpan, hit.point, atisYon, takim);   // mermi tipine göre mesafe düşüşü
                if (hedef.Takim != takim && !oluOnce) { olay?.Invoke("isabet"); IsabetGostergesi.Isabet(hedef, hit.point); }
                if (uy && !oluOnce) GorevKarne.Isabet(uy, hk.Olu && !hk.Yarali, halOnce);
                else if (hedef.Takim == takim && hedef is Asker) GorevKarne.Olay(GorevKarne.Tur.DostAtes, null);
                break;
            }
            if (Application.isPlaying)
            {   // yüzey: ses + parçacık + delik + itme / kırma
                Baskila(c.position, atisYon, hit.distance);
                hit.collider.SendMessageUpwards("Vurul", hit, SendMessageOptions.DontRequireReceiver);
                Yuzey.Isabet(hit, atisYon, sacma > 1 ? 4f : 10f, true, mermiIziMalzeme);
                if (Delinir(hit, atisYon, ref carpan, ref delme)) continue;
                break;
            }
            var iz = GameObject.CreatePrimitive(PrimitiveType.Quad); Yok(iz.GetComponent<Collider>());
            iz.transform.position = hit.point + hit.normal * 0.002f; iz.transform.rotation = Quaternion.LookRotation(-hit.normal);
            iz.transform.localScale = Vector3.one * 0.03f; iz.GetComponent<Renderer>().sharedMaterial = mermiIziMalzeme;
            bool canli = hit.collider.GetComponentInParent<Supheli>() != null;
            if (canli) Yok(iz); else if (BodycamEfekt.Ornek) BodycamEfekt.Ornek.Vurus(hit.point, hit.normal, hit.collider);
            hit.collider.SendMessageUpwards("Vurul", hit, SendMessageOptions.DontRequireReceiver);
            if (hit.rigidbody && !hit.rigidbody.isKinematic) { hit.rigidbody.AddForceAtPosition(atisYon * (sacma > 1 ? 4f : 10f), hit.point, ForceMode.Impulse); if (iz) iz.transform.SetParent(hit.collider.transform, true); }
            break;
        }
        }
    }

    static readonly string[] DELINIR = { "wood", "plank", "ahsap", "tahta", "door", "kapi", "plaster", "siva", "drywall", "glass", "cam", "panel", "karton", "cardboard" };
    /// <summary>Delinebilir ince yüzey mi (ad + kalınlık &lt; 25 cm)? Delinirse hasar çarpanı %55'e düşer.</summary>
    static bool Delinir(RaycastHit hit, Vector3 yon, ref float carpan, ref int delme)
    {
        if (delme >= 2) return false;
        var r = hit.collider.GetComponent<Renderer>() ?? hit.collider.GetComponentInParent<Renderer>();
        string ad = ((r && r.sharedMaterial ? r.sharedMaterial.name : "") + " " + hit.collider.name).ToLowerInvariant();
        bool tur = false; foreach (var k in DELINIR) if (ad.Contains(k)) { tur = true; break; }
        if (!tur) return false;
        var bas = hit.point + yon * 0.35f;
        if (hit.collider.Raycast(new Ray(bas, -yon), out var cikis, 0.35f) && 0.35f - cikis.distance > 0.25f) return false;   // kalın
        delme++; carpan *= 0.55f; return true;
    }

    // bıçak: öne hamle + yana savurma (kodla), menzil içindeki hedefe hasar
    void Sapla()
    {
        ates = atisAraligi; olay?.Invoke("bicak");
        if (yakinKlipleri != null && yakinKlipleri.Length > 0)
        {   // gerçek savurma animasyonu; vuruş, bıçağın hedefe ulaştığı ana denk gelsin diye kısa gecikmeyle
            Oynat(yakinKlipleri[Random.Range(0, yakinKlipleri.Length)]);
            tepmeHiz += new Vector3(0, 0.05f, 0.6f);
            if (govdeKontrol) govdeKontrol.Sars(0.5f);
            if (Application.isPlaying) StartCoroutine(GecikmeliSapla(0.14f)); else SaplaVurus();
            return;
        }
        bool sag = Random.value > 0.5f;
        tepmeHiz += new Vector3(sag ? -0.9f : 0.9f, 0.25f, 3.2f);                       // öne ~8 cm
        tepmeAciHiz += new Vector3(Random.Range(380f, 460f), sag ? -520f : 520f, sag ? 380f : -380f);
        if (govdeKontrol) govdeKontrol.Sars(1.2f);
        SaplaVurus();
    }

    System.Collections.IEnumerator GecikmeliSapla(float t) { yield return new WaitForSeconds(t); SaplaVurus(); if (govdeKontrol) govdeKontrol.Sars(0.6f); }

    void SaplaVurus()
    {
        var c = Camera.main.transform;
        if (Physics.SphereCast(c.position, 0.12f, c.forward, out var hit, yakinMenzil, ~0, QueryTriggerInteraction.Ignore))
        {
            var hedef = hit.collider.GetComponentInParent<IVurulabilir>();
            if (hedef != null) { Istatistik.Atan = Istatistik.OyuncuAdi; hedef.Vur(hasar, hit.point, c.forward, takim); olay?.Invoke("bicak_et"); IsabetGostergesi.Isabet(hedef, hit.point); }
            else { olay?.Invoke("bicak_duvar"); if (BodycamEfekt.Ornek) BodycamEfekt.Ornek.Vurus(hit.point, hit.normal); }
        }
    }

    /// <summary>Nişangâhsız oyunda yardım: mermi yönüne çok yakın (kalçada 2°, nişanda 0,7°) görünen bir düşman varsa
    /// atış o hedefe doğru hafifçe bükülür. Hedef büyümez, mermi eğrilmez; yalnız "neredeyse isabet" isabete döner.</summary>
    Vector3 Miknatis(Vector3 kaynak, Vector3 yon)
    {
        float koni = nisanYumusak > 0.8f ? miknatisNisan : miknatisKalca, enAci = koni; Vector3 enYon = yon; bool bulundu = false;
        foreach (var b in Bot.Hepsi)
        {
            if (!b) continue; var a = b.GetComponent<Asker>(); if (!a || a.Olu || a.takim == takim) continue;
            foreach (var t in new[] { a.Gogus, a.Kafa })
            {
                if (!t) continue; var d = t.position - kaynak; float m = d.magnitude; if (m > 70f) continue;
                float aci = Vector3.Angle(yon, d); if (aci >= enAci) continue;
                if (Physics.Linecast(kaynak, t.position, out var h, ~0, QueryTriggerInteraction.Ignore) && !h.collider.transform.IsChildOf(a.transform)) continue;
                if (SisAlani.Engelliyor(kaynak, t.position)) continue;
                enAci = aci; enYon = d / m; bulundu = true;
            }
        }
        return bulundu ? Vector3.RotateTowards(yon, enYon, enAci * Mathf.Deg2Rad * 0.85f, 0) : yon;
    }

    /// <summary>Oyuncunun mermisi düşman botun yakınından geçti: baskı (sipere iter, isabetini bozar).</summary>
    void Baskila(Vector3 kaynak, Vector3 yon, float menzil)
    {
        foreach (var b in Bot.Hepsi)
        {
            if (!b || b.Asker == null || b.Asker.Olu || b.Asker.takim == takim || !b.Asker.Gogus) continue;
            var gp = b.Asker.Gogus.position; float t = Vector3.Dot(gp - kaynak, yon); if (t < 1f || t > menzil + 1f) continue;
            if (Vector3.Distance(kaynak + yon * t, gp) < 1.6f) b.Bastir(kaynak, 0.3f);
        }
    }

    public void SarjorDegistir()
    {
        if (yakin) { if (cKolay != null && !OzelOynuyor) Oynat(cKolay); return; }   // bıçakta R: inceleme animasyonu
        degistiriyor = true; bool bos = mermi == 0; var c = bos ? cTam : cKolay;
        Oynat(c); olay?.Invoke(bos ? "sarjor_tam" : "sarjor_kolay");
    }
}
