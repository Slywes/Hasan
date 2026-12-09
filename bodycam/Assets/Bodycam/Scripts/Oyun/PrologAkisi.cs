using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// PROLOG — STOPPED CLOCK akış yöneticisi (senaryo 03, P-1…P-7). Editörde PrologKurucu kurar.
///  P-1  sesli giriş: siyah ekran, rotor; Marcus–Deniz konuşması (altyazılı) → kapı açılır (ışık) → "STOPPED CLOCK" kartı
///  P-2  sur kapısı: Marcus "eğil, bak" → Q/E → Deniz pazar yerini söyler → Marcus geri sayar; erken ateşte azarlar
///  P-3  ara sokak: silahsız genç köylü → "F Bağır" → teslim; vurulursa Marcus sert tepki (sonda ek replik)
///  P-4  cami avlusu + bodrum: milisler, 4 yardım görevlisi (Dr. Bianchi) → kurtarma
///  P-5  kum fırtınası: konvoy yolu, milis takviyesi, pilotun uyarısı → son 50 m'de patlama (PrologPatlama)
///  P-6  Marcus geri döner (sesli sahne, bulanık görüş) · P-7 helikopter — yemin (siyah ekran) → "6 YIL SONRA"
/// Hedefler VantaGorev'e, replikler VantaHUD altyazısına gider.
/// </summary>
public class PrologAkisi : MonoBehaviour
{
    [System.Serializable] public class Replik { public string id, kim, en, tr; public float sure; public AudioClip ses; }
    public Replik[] replikler;
    public AudioClip rotor, telsizTik, kapiAcilis;
    public Transform marcus;                               // Bot (Takip) — sahnede
    public Asker[] milisPazar, milisSokak, milisAvlu, milisBodrum, milisTakviye;
    public Sivil koylu;                                    // P-3 silahsız genç
    public GameObject[] yardimEkibi;                       // P-4 bodrumdaki 4 kişi (ilki Dr. Bianchi)
    public Transform[] konvoy;                             // P-5 konvoy araçları (yol boyunca ilerler)
    public Vector3[] konvoyYolu;
    public PrologPatlama patlama;
    public Vector3 kapiNokta, pazarBakis, sokakNokta, avluNokta, merdivenNokta, rehineNokta, konvoyNokta, heliNokta;
    public string sonrakiSahne = "";
    public VantaVideoSinematik acilisVideo;                // Yeni Oyun → açılış sinematiği "SORGU" → P-1 (oturum başına bir kez)
    static bool acilisOynadi;

    BodycamKontrol oyuncu; OyuncuCan can; SilahYonetici yon; AudioSource konus, telsiz, ortam;
    readonly Dictionary<string, Replik> R = new Dictionary<string, Replik>();
    int faz; bool isaret, erkenAtes, sivilOldu, konvoyBasladi, bitti; float t0;
    public static PrologAkisi Ornek;
    /// <summary>Otomatik oynanış testi ve kayıt için: o anki aşama ve bölümün bitip bitmediği.</summary>
    public int Faz => faz; public bool Bitti => bitti;
    /// <summary>CoD tarzı hedef işareti: aşamanın gidilecek noktası (yoksa null).</summary>
    public Vector3? HedefNokta
    {
        get
        {
            switch (faz)
            {
                case 1: case 2: return kapiNokta;
                case 3: case 4: return pazarBakis;
                case 5: case 6: case 7: return koylu && koylu.isActiveAndEnabled && !koylu.Olu ? koylu.transform.position + Vector3.up * 1.2f : sokakNokta;
                case 8: return avluNokta;
                case 9: return merdivenNokta;
                case 10: return rehineNokta;
                case 12: return konvoyNokta;
                case 13: case 14: case 15: return heliNokta;
                default: return null;
            }
        }
    }
    /// <summary>Konuşma/telsiz çalıyor mu (müzik kısılır).</summary>
    public bool Konusuyor => (konus && konus.isPlaying) || (konus2 && konus2.isPlaying) || (telsiz && telsiz.isPlaying);
    public PrologMuzik muzik;
    int sonMuzikFaz = -1;

    void Awake()
    {
        Ornek = this;
        foreach (var r in replikler) if (r != null && !string.IsNullOrEmpty(r.id)) R[r.id] = r;
    }

    void Start()
    {
        oyuncu = FindFirstObjectByType<BodycamKontrol>(); can = oyuncu ? oyuncu.GetComponent<OyuncuCan>() : null; yon = oyuncu ? oyuncu.GetComponent<SilahYonetici>() : null;
        konus = Kaynak(false); konus2 = Kaynak(false); telsiz = Kaynak(true); ortam = Kaynak(false); ortam.loop = true;
        VantaGorev.Temizle();
        if (marcus && marcus.GetComponent<Asker>()) marcus.GetComponent<Asker>().olumsuz = true;   // Marcus hikâye boyunca ölmez
        // CoD kampanyası: bol cephane (12 yedek şarjör; ölen düşmandan da şarjör alınır)
        if (yon && yon.silahlar != null) foreach (var sl in yon.silahlar) if (sl && !sl.yakin && sl.yedek >= 0 && sl.yedek < sl.sarjorKapasite * 12) { sl.sarjorlar = null; sl.yedek = sl.sarjorKapasite * 12; }
        Bot.Baskin = false;
        Bot.Aktif = true;
        Etkilesim.BagirmaAcik = true;          // sivile "F Bağır" (ipucu yalnız bakınca)
        VantaHUD.BolumNo = "PROLOG"; VantaHUD.BolumAd = "STOPPED CLOCK"; VantaHUD.BolumAlt = Dil.D("Duran Saat · Kal'at Sefid", "Stopped Clock · Kal'at Sefid");
        VantaHUD.BolumRenk = new Color(201f / 255f, 161f / 255f, 91f / 255f);
        VantaHUD.DefterBaslik = "18:12 · Kal'at Sefid"; VantaHUD.DefterSoz = Dil.D("\"Gireriz, alırız, çıkarız.\"", "\"In, grab, out.\"");
        VantaHUD.BolumIlerleme = 0f;                      // Marcus yürür; milisler pusuda (Bot.pusu) — Marcus'un işaretiyle uyanır
        if (patlama) patlama.bitince.AddListener(() => StartCoroutine(P6P7()));
        if (muzik) muzik.Iste(PrologMuzik.Durum.Yok);
        KonvoyGoster(false);                   // konvoy köye bodrum sırasında (görüş dışında) gelir
        var kayit = VantaKayit.Yuklenecek;
        if (kayit != null && kayit.sahne == UnityEngine.SceneManagement.SceneManager.GetActiveScene().name) { VantaKayit.Yuklenecek = null; KayittanDevam(kayit); }
        else if (PrologTest.Calisiyor || PrologOto.Calisiyor || PlayerPrefs.GetInt("prolog_atla_giris", 0) == 1) { faz = 1; GirisBitti(); }
        else if (acilisVideo && !acilisOynadi && VantaVideoSinematik.Var(acilisVideo.dosya))
        {   // Yeni Oyun: içerik uyarısı (sorgu sahnesi) → açılış sinematiği → P-1
            VantaKayit.YeniOyun();
            acilisOynadi = true; VantaHUD.Karartma = 1f; VantaHUD.Gizli = true; if (oyuncu) oyuncu.enabled = false;
            VantaIcerikUyari.Goster(karart => { acilisVideo.karart = karart; acilisVideo.Oynat(() => { BodycamKontrol.Duraklatildi = false; StartCoroutine(P1()); }); });
        }
        else StartCoroutine(P1());
    }

    void KonvoyGoster(bool v) { if (konvoy != null) foreach (var k in konvoy) if (k) k.gameObject.SetActive(v); }

    /// <summary>Otomatik kayıt (kontrol noktası): sağ üstte V simgesi.</summary>
    void Kontrol(string yer) => VantaKayit.Kaydet("PROLOG", yer, faz);

    /// <summary>Kayıttan devam: oyuncu/silah/hedefler geri gelir; geçilmiş aşamaların düşmanları ve kişileri sahneden kalkar.</summary>
    void KayittanDevam(VantaKayit.Veri v)
    {
        acilisOynadi = true;
        VantaKayit.Uygula(v, oyuncu);
        faz = v.faz; t0 = Time.time; isaret = faz >= 3;
        VantaHUD.Gizli = false; VantaHUD.Karartma = 0f; if (oyuncu) oyuncu.enabled = true;
        void Kapat(Asker[] g) { if (g != null) foreach (var a in g) if (a) a.gameObject.SetActive(false); }
        if (faz >= 5) Kapat(milisPazar);
        if (faz >= 8) { Kapat(milisSokak); if (koylu) koylu.gameObject.SetActive(false); }
        if (faz >= 12) { Kapat(milisAvlu); Kapat(milisBodrum); rehineGizle = true; KonvoyGoster(true); }
        if (marcus && oyuncu)
        {
            var hedef = oyuncu.transform.position + oyuncu.transform.right * 1.6f;
            var ag = marcus.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (ag && ag.enabled && UnityEngine.AI.NavMesh.SamplePosition(hedef, out var nh, 3f, UnityEngine.AI.NavMesh.AllAreas)) ag.Warp(nh.position); else marcus.position = hedef;
        }
        Debug.Log($"PROLOG kayıttan devam: faz {faz} · {v.yer}");
    }

    AudioSource konus2;
    IEnumerator Sondur(AudioSource a, float sure)
    {
        float v0 = a.volume;
        for (float t = 0; t < sure && a.isPlaying; t += Time.unscaledDeltaTime) { a.volume = v0 * (1f - t / sure); yield return null; }
        a.Stop(); a.volume = v0;
    }

    AudioSource Kaynak(bool radyo)
    {
        var g = new GameObject(radyo ? "Telsiz" : "Konusma"); g.transform.SetParent(transform, false);
        var a = g.AddComponent<AudioSource>(); a.spatialBlend = 0; a.playOnAwake = false; a.bypassListenerEffects = !radyo; a.volume = 1f; a.bypassReverbZones = true;   // hikâye replikleri mekân yankısıyla pişirildi: sahne yankı alanı ikinci kez eklemesin
        if (radyo) { var hp = g.AddComponent<AudioHighPassFilter>(); hp.cutoffFrequency = 420f; var lp = g.AddComponent<AudioLowPassFilter>(); lp.cutoffFrequency = 3400f; var d = g.AddComponent<AudioDistortionFilter>(); d.distortionLevel = 0.35f; }
        return a;
    }

    string Ad(string kim) => kim == "MARCUS" ? "MARCUS" : kim == "DENIZ" ? "DENİZ" : kim == "PILOT" ? Dil.D("PİLOT", "PILOT") : kim == "BIANCHI" ? "DR. BIANCHI" : kim;

    /// <summary>Repliği çalar, altyazısını gösterir; süresi kadar bekler (+ ara).</summary>
    IEnumerator Soyle(string id, float ara = 0.35f)
    {
        if (!R.TryGetValue(id, out var r)) { Debug.LogWarning("PROLOG replik yok " + id); yield break; }
        bool radyo = r.kim == "PILOT";
        if (radyo && telsizTik) telsiz.PlayOneShot(telsizTik, 0.6f);
        var kaynak = radyo ? telsiz : konus;
        if (r.ses)
        {   // doğal geçiş: önceki replik hâlâ çalıyorsa kesilmez, ikinci kaynakta sönerek biter
            if (kaynak.isPlaying)
            {
                if (!radyo) { var eski = konus; konus = konus2; konus2 = eski; kaynak = konus; StartCoroutine(Sondur(konus2, 0.25f)); }
                else StartCoroutine(Sondur(telsiz, 0.12f));
            }
            kaynak.volume = 1f; kaynak.clip = r.ses; kaynak.Play();
        }
        float sure = r.ses ? r.ses.length : Mathf.Max(1.5f, r.sure);
        VantaHUD.Altyazi(Ad(r.kim), Dil.D(r.tr, r.en), sure, radyo);
        // kayıtlarda ~0,3 sn nefes payı + ~0,45 sn kuyruk var: sıradaki replik kuyruk sönerken gelir (doğal konuşma boşluğu)
        yield return new WaitForSecondsRealtime(Mathf.Max(0.6f, sure - 0.3f) + ara);
    }

    // ------------------------------------------------------------------ P-1
    IEnumerator P1()
    {
        VantaHUD.Karartma = 1f; VantaHUD.Gizli = true; if (oyuncu) oyuncu.enabled = false;
        if (rotor) { ortam.clip = rotor; ortam.volume = 0.55f; ortam.Play(); }
        // kural: açılış sinematiği biter → helikopterde, siyah ekranda ortada tek başına büyük PROLOG
        yield return new WaitForSecondsRealtime(1.2f);
        VantaHUD.Baslik(Dil.D("PROLOG", "PROLOGUE"), "", 5.5f);
        yield return new WaitForSecondsRealtime(6.2f);
        // siyah ekran yerine helikopterden yaklaşma çekimi (oyuncu testi: "kapkaranlık ekran, oraya sahne eklememişiz")
        var hava = StartCoroutine(HavadanYaklasma());
        for (float t = 0; t < 1.5f; t += Time.unscaledDeltaTime) { VantaHUD.Karartma = 1f - t / 1.5f; yield return null; }
        VantaHUD.Karartma = 0f;
        foreach (var id in new[] { "p1_01", "p1_02", "p1_03", "p1_04", "p1_05", "p1_06", "p1_07", "p1_08" }) yield return Soyle(id, id == "p1_05" ? 0.9f : 0.45f);
        for (float t = 0; t < 1.2f; t += Time.unscaledDeltaTime) { VantaHUD.Karartma = t / 1.2f; yield return null; }
        VantaHUD.Karartma = 1f; havaBitti = true; yield return hava;
        // kapı açılır: kum ve ışık içeri dolar
        if (kapiAcilis) konus.PlayOneShot(kapiAcilis, 0.9f);
        for (float t = 0; t < 1.6f; t += Time.unscaledDeltaTime) { VantaHUD.Karartma = 1f - t / 1.6f; ortam.volume = Mathf.Lerp(0.55f, 0.25f, t / 1.6f); yield return null; }
        VantaHUD.Karartma = 0f;
        // kural: kontrol oyuncuya geçtiği an STOPPED CLOCK (adı + yer/saat daktilosu)
        GirisBitti();
        VantaHUD.Baslik("STOPPED CLOCK", Dil.D("KAL'AT SEFİD · 18:12 · 6 YIL ÖNCE", "KAL'AT SEFID · 18:12 · SIX YEARS AGO"), 8f, null, Dil.En ? null : "Duran Saat");
        for (float t = 0; t < 6f; t += Time.unscaledDeltaTime) { ortam.volume = Mathf.Lerp(0.25f, 0f, t / 6f); yield return null; }
        ortam.Stop();
    }

    bool havaBitti;
    /// <summary>Helikopter yaklaşma çekimi: çölün üzerinden alçalarak köye süzülen geçici kamera (oyuncu kamerası bu sırada kapalı).</summary>
    IEnumerator HavadanYaklasma()
    {
        var g = new GameObject("HelikopterKamera"); var k = g.AddComponent<Camera>(); k.fieldOfView = 55f; k.nearClipPlane = 0.3f; k.farClipPlane = 3000f; k.depth = 60;
        var hd = g.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>(); hd.volumeLayerMask = ~0;
        var oyKam = oyuncu ? oyuncu.GetComponentInChildren<Camera>() : null; if (oyKam) oyKam.enabled = false;
        var bas = new Vector3(260f, 75f, -190f); var son = new Vector3(96f, 26f, -64f); var bak = new Vector3(48f, 4f, 8f);
        float t = 0f, sure = 42f;
        while (!havaBitti)
        {
            t += Time.unscaledDeltaTime; float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / sure));
            var p = Vector3.Lerp(bas, son, u) + new Vector3(Mathf.Sin(t * 0.7f) * 1.2f, Mathf.Sin(t * 1.1f) * 0.6f, 0f);   // helikopter salınımı
            g.transform.position = p;
            g.transform.rotation = Quaternion.LookRotation(bak - p) * Quaternion.Euler(Mathf.Sin(t * 0.9f) * 0.8f, 0f, Mathf.Sin(t * 0.5f) * 2.5f);
            yield return null;
        }
        if (oyKam) oyKam.enabled = true;
        Destroy(g);
    }

    void GirisBitti()
    {
        VantaHUD.Gizli = false; VantaHUD.Karartma = 0f; if (oyuncu) oyuncu.enabled = true;
        faz = 1; t0 = Time.time;
        VantaGorev.Ekle("kapi", Dil.D("Köye gir", "Enter the village"), Dil.D("Sur kapısı · Marcus'un solunda kal", "Village gate · stay on Marcus's left"));
        Kontrol(Dil.D("Köy girişi", "Village gate"));
    }

    // ------------------------------------------------------------------ akış
    int sonMermi = -1;
    // CoD: ölen düşmanın üstünden geçince cephane alınır (bir kez)
    readonly System.Collections.Generic.List<Asker> yagma = new System.Collections.Generic.List<Asker>();
    void OlenDusman(Asker a) { if (a && a.takim != 0) yagma.Add(a); }
    void OnEnable() { Asker.OlduOlay += OlenDusman; }
    void OnDisable() { Asker.OlduOlay -= OlenDusman; }
    void CephaneTopla()
    {
        if (yagma.Count == 0 || !yon || yon.silahlar == null) return;
        var p = oyuncu.transform.position;
        for (int i = yagma.Count - 1; i >= 0; i--)
        {
            var a = yagma[i]; if (!a) { yagma.RemoveAt(i); continue; }
            var ap = a.Gogus ? a.Gogus.position : a.transform.position;
            if (new Vector2(ap.x - p.x, ap.z - p.z).sqrMagnitude > 2.4f * 2.4f || Mathf.Abs(ap.y - p.y) > 2.2f) continue;
            yagma.RemoveAt(i);
            int toplam = 0;
            foreach (var s in yon.silahlar) if (s && !s.yakin && s.yedek >= 0) { s.MermiEkle(s.sarjorKapasite); toplam += s.sarjorKapasite; }
            if (toplam > 0) { VantaHUD.Ipucu("", Dil.D("+ Şarjör", "+ Magazine"), 1.4f); if (OyunSes.Ornek) OyunSes.Ornek.Cal(OyunSes.Ornek.isabetTik, 0.35f); }
        }
    }

    void Update()
    {
        if (!oyuncu || bitti) return;
        CephaneTopla();
        VantaHUD.BolumIlerleme = Mathf.Clamp01(faz / 15f);
        if (muzik && faz != sonMuzikFaz)
        {   // aşamaya göre müzik: köy keşfi (çatışma kendiliğinden), bodrum, konvoy/fırtına
            sonMuzikFaz = faz;
            muzik.Iste(faz >= 9 && faz <= 11 ? PrologMuzik.Durum.Bodrum : faz >= 12 ? PrologMuzik.Durum.Konvoy : PrologMuzik.Durum.Kesif);
        }
        var p = oyuncu.transform.position;
        // erken ateş: Marcus'un işaretinden önce mermi azalırsa
        var s = yon ? yon.Aktif : null; int m = s ? s.mermi : -1;
        bool atesEtti = sonMermi >= 0 && m >= 0 && m < sonMermi && !(s && s.Degistiriyor); sonMermi = m;
        if (koylu && !sivilOldu && koylu.Olu) { sivilOldu = true; StartCoroutine(SivilVuruldu()); }

        switch (faz)
        {
            case 1: if (Yatay(p, kapiNokta) < 9f) { faz = 2; StartCoroutine(P2()); } break;
            case 2: if (atesEtti && !isaret) { erkenAtes = true; isaret = true; Uyandir(milisPazar); } break;
            case 3: if (Temiz(milisPazar)) { faz = 4; StartCoroutine(P2Bitti()); } break;
            case 5: if (koylu && Yatay(p, koylu.transform.position) < 10f) { faz = 6; StartCoroutine(P3()); } else if (!koylu && Yatay(p, sokakNokta) < 8f) { faz = 7; StartCoroutine(P3Son()); } break;
            case 8: if (Yatay(p, avluNokta) < 16f) Uyandir(milisAvlu); if (Yatay(p, avluNokta) < 11f) { faz = 9; VantaGorev.Ekle("bodrum", Dil.D("Bodruma in", "Go down to the basement"), Dil.D("Cami avlusu · merdiven", "Mosque courtyard · stairs")); } break;
            case 9: if (Vector3.Distance(p, merdivenNokta) < 3.5f) { faz = 10; Uyandir(milisBodrum); StartCoroutine(Soyle("p4_01")); VantaGorev.Tamamla("bodrum"); VantaGorev.Ekle("temizle", Dil.D("Bodrumu temizle", "Clear the basement"), Dil.D("Yardım ekibi içeride", "Aid workers are inside")); } break;
            case 10: if (Temiz(milisBodrum) && Vector3.Distance(p, rehineNokta) < 4.5f) { faz = 11; StartCoroutine(P4()); } break;
            case 12: if (Yatay(p, konvoyNokta) < 12f) { faz = 13; StartCoroutine(P5()); } break;
        }
        if (konvoyBasladi) KonvoyIlerle();
        // pusudaki milis: oyuncu 11 m'ye gelirse ya da yanındaki uyanmışsa uyanır
        YakinUyandir(milisPazar, p); YakinUyandir(milisSokak, p); YakinUyandir(milisAvlu, p); YakinUyandir(milisBodrum, p);
        if (rehineGizle && Vector3.Distance(p, rehineNokta) > 16f) { rehineGizle = false; if (yardimEkibi != null) foreach (var g in yardimEkibi) if (g) g.SetActive(false); }
    }

    bool rehineGizle;
    static void Uyandir(Asker[] dizi) { if (dizi == null) return; foreach (var a in dizi) if (a) { var b = a.GetComponent<Bot>(); if (b) b.pusu = false; } }
    static void YakinUyandir(Asker[] dizi, Vector3 p)
    {
        if (dizi == null) return; bool biri = false;
        foreach (var a in dizi) if (a && !a.Olu) { var b = a.GetComponent<Bot>(); if (b && (!b.pusu || Vector3.Distance(a.transform.position, p) < 11f)) biri = true; }
        if (biri) Uyandir(dizi);
    }

    static float Yatay(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }
    static bool Temiz(Asker[] dizi) { if (dizi == null) return true; foreach (var a in dizi) if (a && !a.Olu) return false; return true; }

    // ------------------------------------------------------------------ P-2
    IEnumerator P2()
    {
        VantaGorev.Tamamla("kapi");
        yield return Soyle("p2_01");
        VantaGorev.Ekle("gozetle", Dil.D("Duvarın arkasından meydanı gözetle", "Scout the square from cover"), Dil.D("Q / E ile eğil", "Lean with Q / E"));
        float bekle = 0f;
        while (bekle < 12f && Mathf.Abs(oyuncu.Yatma) < 0.5f && !isaret) { bekle += Time.unscaledDeltaTime; yield return null; }
        if (!isaret) { yield return Soyle("p2_02"); yield return Soyle("p2_03"); }
        VantaGorev.Tamamla("gozetle");
        VantaGorev.Ekle("pazar", Dil.D("Pazar yerini temizle", "Clear the market square"), Dil.D("İki silahlı · arabanın arkası", "Two armed · behind the car"));
        if (!isaret)
        {
            // geri sayım: oyuncu "şimdi"den önce ateş ederse azar
            if (R.TryGetValue("p2_04", out var r) && r.ses) { konus.clip = r.ses; konus.Play(); VantaHUD.Altyazi("MARCUS", Dil.D(r.tr, r.en), r.ses.length + 0.3f); }
            float sure = R.TryGetValue("p2_04", out var r2) && r2.ses ? r2.ses.length : 3.5f;
            for (float t = 0; t < sure && !isaret; t += Time.unscaledDeltaTime) yield return null;
            if (erkenAtes) { StartCoroutine(Sondur(konus, 0.15f)); yield return new WaitForSecondsRealtime(0.6f); yield return Soyle("p2_05"); }
            isaret = true; Uyandir(milisPazar);
        }
        else if (erkenAtes) { yield return new WaitForSecondsRealtime(0.8f); yield return Soyle("p2_05"); }
        faz = 3;
    }

    IEnumerator P2Bitti()
    {
        VantaGorev.Tamamla("pazar");
        yield return new WaitForSecondsRealtime(1.2f);
        yield return Soyle("p2_06");
        VantaGorev.Ekle("sokak", Dil.D("Ara sokaklardan camiye ilerle", "Move through the alleys to the mosque"), Dil.D("Herkes düşman değil", "Not everybody's the enemy"));
        faz = 5; Kontrol(Dil.D("Pazar yeri", "Market square"));
    }

    // ------------------------------------------------------------------ P-3
    IEnumerator P3()
    {
        var uy = koylu ? koylu.GetComponent<Uyum>() : null;
        float t = 0;
        while (t < 14f && koylu && !koylu.Olu && !(uy && uy.hal != Uyum.Hal.Serbest)) { t += Time.unscaledDeltaTime; yield return null; }
        if (koylu && !koylu.Olu)
        {
            yield return Soyle("p3_01");
            yield return Soyle("p3_02", 0.8f);
        }
        yield return P3Son();
    }

    IEnumerator SivilVuruldu()
    {
        yield return new WaitForSecondsRealtime(0.5f);
        StartCoroutine(Sondur(konus, 0.12f)); yield return new WaitForSecondsRealtime(0.15f); yield return Soyle("p3_03");
        VantaGorev.Kisi(Dil.D("Genç köylü", "Young villager"), VantaGorev.Durum.Kaybedildi);
    }

    IEnumerator P3Son()
    {
        while (konus.isPlaying) yield return null;
        VantaGorev.Tamamla("sokak");
        yield return Soyle("p3_04");
        faz = 8; Kontrol(Dil.D("Sokak", "Street"));
    }

    // ------------------------------------------------------------------ P-4
    IEnumerator P4()
    {
        VantaGorev.Tamamla("temizle");
        yield return Soyle("p4_02"); yield return Soyle("p4_03"); yield return Soyle("p4_04", 0.6f);
        VantaGorev.Ekle("tahliye", Dil.D("Yardım ekibiyle konvoya ulaş", "Get the aid workers to the convoy"), Dil.D("Köyün batısı · fırtına yaklaşıyor", "West of the village · storm incoming"));
        // yardım ekibi Marcus'la çıkar (oyuncu bodrumdan uzaklaşınca görüş dışında konvoya biner)
        rehineGizle = true;
        KonvoyGoster(true);
        faz = 12; Kontrol(Dil.D("Bodrum · tahliye", "Basement · evacuation"));
    }

    // ------------------------------------------------------------------ P-5
    IEnumerator P5()
    {
        VantaGorev.Tamamla("tahliye");
        // ekip araçlara biner (görüş dışı): kurtarılanlar listesine
        string[] adlar = { "Dr. Bianchi", "Lena Hartmann", "Samir Haddad", "Ana Ruiz" };
        for (int i = 0; i < adlar.Length; i++) VantaGorev.Kisi(adlar[i], VantaGorev.Durum.Kurtarildi);
        konvoyBasladi = true;
        if (milisTakviye != null) foreach (var a in milisTakviye) if (a) { a.gameObject.SetActive(true); }
        Uyandir(milisTakviye);
        yield return Soyle("p5_01");
        VantaGorev.Ekle("heli", Dil.D("Helikoptere ulaş", "Reach the helicopter"), Dil.D("300 m · konvoyun yanında kal", "300 m · stay with the convoy"));
        yield return new WaitForSecondsRealtime(14f);
        yield return Soyle("p5_02");
    }

    int konvoyHedef = 1;
    void KonvoyIlerle()
    {
        if (konvoy == null || konvoyYolu == null || konvoyYolu.Length < 2 || konvoyHedef >= konvoyYolu.Length) return;
        // oyuncu 22 m'den fazla geride kalırsa konvoy bekler
        var on = konvoy[0]; if (!on) return;
        if (Yatay(oyuncu.transform.position, on.position) > 22f) return;
        var hedef = konvoyYolu[konvoyHedef];
        for (int i = 0; i < konvoy.Length; i++)
        {
            var k = konvoy[i]; if (!k) continue;
            var h = i == 0 ? hedef : konvoy[i - 1].position - konvoy[i - 1].forward * 9f;
            var d = h - k.position; d.y = 0; if (d.magnitude < 0.3f) continue;
            var yonu = Quaternion.LookRotation(d.normalized, Vector3.up);
            k.rotation = Quaternion.RotateTowards(k.rotation, yonu, 35f * Time.deltaTime);
            // önünde oyuncu varsa dur (araç oyuncunun içinden geçip onu kapsülünde sıkıştırıyor / yukarı fırlatıyordu); arkadakiler de bekler
            var oyY = oyuncu.transform.position - k.position; oyY.y = 0;
            if (oyY.magnitude < 5.5f && Vector3.Dot(oyY.normalized, k.forward) > 0.3f) break;   // araç merkezinden 5,5 m (tampon ~2,5 m önde)
            var yeni = k.position + k.forward * Mathf.Min(d.magnitude, 3.2f * Time.deltaTime);
            // yalnız araziye otur: ışın aracın kendi tavanına/üstündeki oyuncuya çarpıyor, araç her karede yükselip oyuncuyu 10+ m fırlatıyordu
            foreach (var hit in Physics.RaycastAll(yeni + Vector3.up * 30f, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider.name.Contains("Arazi")) { yeni.y = hit.point.y; break; }
            k.position = yeni;
        }
        if (Yatay(on.position, hedef) < 1.5f) konvoyHedef++;
    }

    // ------------------------------------------------------------------ P-6 / P-7
    IEnumerator P6P7()
    {
        VantaGorev.Tamamla("heli");
        VantaHUD.Gizli = true; if (oyuncu) oyuncu.enabled = false;
        // Marcus kumun içinden çıkar: oyuncunun önüne
        if (marcus)
        {
            // Marcus fırtınanın içinden yürüyerek gelir (14 m önden), oyuncunun yanına diz çöker
            var b = marcus.GetComponent<Bot>(); if (b) b.enabled = false;
            var ag = marcus.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ag) ag.enabled = false;
            var ma = marcus.GetComponent<Asker>();
            var kam = Camera.main.transform; var f = kam.forward; f.y = 0; if (f.sqrMagnitude < 0.01f) f = oyuncu.transform.forward; f.Normalize();
            Vector3 Yer(Vector3 p) => Physics.Raycast(p + Vector3.up * 20f, Vector3.down, out var h, 60f, ~0, QueryTriggerInteraction.Ignore) ? h.point : p;
            var bas = Yer(oyuncu.transform.position + f * 14f); var son = Yer(oyuncu.transform.position + f * 1.8f);
            marcus.position = bas; marcus.rotation = Quaternion.LookRotation(-f);
            if (ma) ma.Durum("A_Walk_With_Rifle", 0.2f, true);
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 6.5f)   // ~6,5 sn: bulanık, kumun içinden beliren siluet
            {
                var p = Vector3.Lerp(bas, son, Mathf.SmoothStep(0f, 1f, t)); marcus.position = Yer(p);
                yield return null;
            }
            if (ma) ma.Durum("Kneeling Idle", 0.4f);   // yanına diz çöker (Mixamo; yoksa bekleme)
            yield return new WaitForSecondsRealtime(0.8f);
        }
        yield return Soyle("p6_01"); yield return Soyle("p6_02"); yield return Soyle("p6_03"); yield return Soyle("p6_04", 0.8f);
        for (float t = 0; t < 1.2f; t += Time.unscaledDeltaTime) { VantaHUD.Karartma = t / 1.2f * 0.85f; yield return null; }
        yield return Soyle("p6_05", 1.0f);
        for (float t = 0; t < 1.5f; t += Time.unscaledDeltaTime) { VantaHUD.Karartma = Mathf.Lerp(0.85f, 1f, t / 1.5f); yield return null; }
        VantaHUD.Karartma = 1f;
        // P-7: helikopter kabini (siyah ekran, boğuk rotor)
        if (rotor) { ortam.clip = rotor; ortam.volume = 0.0f; ortam.Play(); for (float t = 0; t < 2f; t += Time.unscaledDeltaTime) { ortam.volume = t / 2f * 0.35f; yield return null; } }
        KumFirtinasi.EkBogulma = 0.35f;
        if (muzik) muzik.Iste(PrologMuzik.Durum.Kapanis);   // helikopterde: tema, alçak sesle
        foreach (var id in new[] { "p7_01", "p7_02", "p7_03", "p7_04", "p7_05" }) yield return Soyle(id, id == "p7_03" ? 1.0f : 0.6f);
        if (sivilOldu) yield return Soyle("p7_06", 1.0f);
        yield return new WaitForSecondsRealtime(1.5f);
        for (float t = 0; t < 2f; t += Time.unscaledDeltaTime) { ortam.volume = Mathf.Lerp(0.35f, 0f, t / 2f); yield return null; }
        ortam.Stop(); KumFirtinasi.EkBogulma = 0f;
        VantaHUD.Baslik(Dil.D("6 YIL SONRA", "SIX YEARS LATER"), "", 5f);
        yield return new WaitForSecondsRealtime(5.5f);
        bitti = true;
        Debug.Log("PROLOG bitti" + (sivilOldu ? " (sivil kaybı)" : ""));
        if (!string.IsNullOrEmpty(sonrakiSahne) && Application.CanStreamedLevelBeLoaded(sonrakiSahne))
        {   // bölüm sonu kaydı (sonraki bölümün başı) + yükleme ekranı
            VantaKayit.Kaydet(Dil.D("BÖLÜM 1", "CHAPTER 1"), "Pier 9", 0, sonrakiSahne);
            VantaYukleme.Yukle(sonrakiSahne);
        }
        else
        {   // sonraki bölüm bu derlemede yok (oyun testi paketi): "devam edecek" ve ana menü
            VantaHUD.Baslik(Dil.D("DEVAM EDECEK", "TO BE CONTINUED"), "", 5f);
            yield return new WaitForSecondsRealtime(6f);
            Time.timeScale = 1f; UnityEngine.SceneManagement.SceneManager.LoadScene(0);
        }
    }

    /// <summary>Test / hata ayıklama: belirli faza atla.</summary>
    public void FazAtla(int f) { faz = f; }
}
