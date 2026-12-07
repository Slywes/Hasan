using System;
using UnityEngine;

// Oyun sesleri: silah, adım, şarjör, kapı, ortam döngüleri, replikler. Diğer bileşenler buradan çalar.
// Silah sesi olayı (SilahSesi) düşman yapay zekâsının "duyma"sını tetikler.
public class OyunSes : MonoBehaviour
{
    public static OyunSes Ornek;
    public static event Action<Vector3> SilahSesi;

    public AudioClip[] atis, adimBeton, adimKaro, adimMerdiven, adimToprak;
    public static AudioClip[] OzelAdim;   // haritaya özel zemin (Prolog: kum) — doluysa tüm adımlar bundan
    public static float OzelAdimSes = 1f;
    public AudioClip ortamYeralti, ortamSehir;   // metro haritası: yeraltı uğultusu, yüzeyde uzak şehir
    public AudioClip uzakAtis, kovan, sarjor, kapi, dusme, isabet, ortam, floresan, nefes, kulak, telsiz;
    public AudioClip bagirPolis, bagirDur, bagirKipirdama, telsizAtes, merkezCevap;
    public BodycamKontrol kontrol;
    public HazirSilah silah;
    public HazirSilah[] silahlar;
    public AudioClip bicakSavur, bicakSaplama;
    public AudioClip bosTik, fisek;
    public AudioClip[] kuyruk;      // atışın dış mekân yankı kuyruğu (ayrı katman: mekâna göre gürlük)
    [Header("Taktik (v0.10)")]
    public AudioClip patlama, patlamaUzak, flas, sisTislama, pimCek, kasik, kapiKapan, kapiCarp;
    public AudioClip bombaBip, bombaBipSon, bombaTus, bombaKuruldu, telKes, bombaCozuldu, isabetTik, kafaTik, oldurmeTik;
    public AudioClip[] sekme, kapiTekme, vizilti;
    public AudioClip kelepce, geceAc, geceKapa;

    AudioSource ikiBoyut, nefesKaynak, yuzeyKaynak, yeraltiKaynak, sehirKaynak;
    AudioReverbFilter yanki; float yeraltiOran;
    float oncekiFaz; float nefesHedef; float telsizSure = 18f;

    void Awake()
    {
        Ornek = this; ikiBoyut = gameObject.AddComponent<AudioSource>(); ikiBoyut.spatialBlend = 0; ikiBoyut.playOnAwake = false;
        // gerçek kayıtlar (Freesound CC0, Resources/Ortam2): kapı kırma tekme havuzuna eklenir, flaş sonrası kulak çınlaması
        var kk = Resources.Load<AudioClip>("Ortam2/kapi_kir");
        if (kk) { var l = new System.Collections.Generic.List<AudioClip>(kapiTekme ?? new AudioClip[0]) { kk }; kapiTekme = l.ToArray(); }
        var cn = Resources.Load<AudioClip>("Ortam2/cinlama"); if (cn && !kulak) kulak = cn;
        var fl = Resources.Load<AudioClip>("Ortam2/flas"); if (fl && !flas) flas = fl;
    }

    void Start()
    {
        // referans (gece baskını, realism) ölçümüne göre gövdeli patlama/flaş/kapı kırma sesleri: alçak (0,2–0,7 kHz), uzun sönüm
        var pg = VurusSes.Rastgele("patlama_govde"); if (pg) { patlamaYakin = patlama; patlama = pg; }
        var fg = VurusSes.Rastgele("flas_govde"); if (fg) flas = fg;
        var kk = VurusSes.Dizi("kapi_kir"); if (kk.Length > 0) kapiTekme = kk;
        yuzeyKaynak = Dongu(ortam, 0.6f, null);
        yeraltiKaynak = Dongu(ortamYeralti, 0f, null);
        sehirKaynak = Dongu(ortamSehir, 0f, null);
        // yankı: dinleyiciye (kamera) eklenir; yeraltında beton istasyon yankısı, yüzeyde kapalı
        var dinleyici = FindFirstObjectByType<AudioListener>();
        if (dinleyici && ortamYeralti)
        {
            yanki = dinleyici.GetComponent<AudioReverbFilter>(); if (!yanki) yanki = dinleyici.gameObject.AddComponent<AudioReverbFilter>();
            yanki.reverbPreset = AudioReverbPreset.User; yanki.decayTime = 2.4f; yanki.decayHFRatio = 0.6f; yanki.reflectionsLevel = -400f; yanki.reverbLevel = 200f;
            yanki.reverbDelay = 0.03f; yanki.reflectionsDelay = 0.012f; yanki.diffusion = 100f; yanki.density = 100f; yanki.roomHF = -600f; yanki.room = -10000f; yanki.dryLevel = 0f;
        }
        nefesKaynak = Dongu(nefes, 0f, null, false);
        foreach (var f in FindObjectsByType<FloresanTitreme>(FindObjectsSortMode.None)) Dongu(floresan, 0.5f, f.transform);
        var liste = silahlar != null && silahlar.Length > 0 ? silahlar : (silah ? new[] { silah } : new HazirSilah[0]);
        foreach (var s in liste) { var s2 = s; s.olay += o => SilahOlayi(s2, o); }
    }

    AudioSource Dongu(AudioClip c, float ses, Transform yer, bool ortamSesi = true)
    {
        if (!c) return null;
        var go = new GameObject("SesDongu_" + c.name); go.transform.SetParent(yer ? yer : transform, false);
        var a = go.AddComponent<AudioSource>(); a.clip = c; a.loop = true; a.volume = ses; a.spatialBlend = yer ? 1 : 0;
        a.minDistance = 1.5f; a.maxDistance = 14f; a.rolloffMode = AudioRolloffMode.Linear;
        if (ortamSesi) { float k = Kalibre(c); ortamlar[a] = (ses, k); a.volume = ses * k; }
        a.Play();
        return a;
    }

    // ---- dinamik aralık: ortam/oda tonu ≈ −36 dBFS, atış tepesi ≈ −4 dBFS (≈30 dB); atışta ortam kısa süre bastırılır ----
    public static float OrtamHedefDb = -36f;
    public AudioClip patlamaYakin;               // gövdeli patlamanın üstüne yakın, parlak katman (Patlayici)
    readonly System.Collections.Generic.Dictionary<AudioSource, (float taban, float kal)> ortamlar = new System.Collections.Generic.Dictionary<AudioSource, (float, float)>();
    float ortamKisma;
    /// <summary>Döngünün çarpanı: tabanı 0,6 olan ana ortam sesi hedef seviyeye (RMS) oturur. Veri okunamazsa 0,25.</summary>
    static float Kalibre(AudioClip c)
    {
        try
        {
            int n = Mathf.Min(c.samples, c.frequency * 8) * c.channels; if (n <= 0) return 0.25f;
            var d = new float[n]; if (!c.GetData(d, 0)) return 0.25f;
            double t = 0; for (int i = 0; i < n; i++) t += d[i] * d[i];
            float db = 10f * Mathf.Log10((float)(t / n) + 1e-12f);
            return Mathf.Clamp(Mathf.Pow(10f, (OrtamHedefDb - db) / 20f) / 0.6f, 0.01f, 1.6f);
        }
        catch { return 0.25f; }
    }
    /// <summary>Atış/patlama anında ortamı bastır (0..1; 1 ≈ −10 dB, ~0,9 sn'de açılır).</summary>
    public void OrtamBastir(float g) { ortamKisma = Mathf.Max(ortamKisma, Mathf.Clamp01(g)); }
    float OrtamK(AudioSource a) => (ortamlar.TryGetValue(a, out var v) ? v.kal : 1f) * (1f - 0.68f * ortamKisma);

    public void Cal(AudioClip c, float ses = 1f) { if (c) { ikiBoyut.PlayOneShot(c, ses); VideoKayit.Olay("2B", c, ses, 1f, null); } }
    // perdeli çalma: PlayOneShot kaynağın perdesini anlık okur, bu yüzden her atış için havuzdan ayrı kaynak
    AudioSource[] havuz; int havuzI;
    public void CalPerde(AudioClip c, float ses, float perde)
    {
        if (!c) return;
        if (havuz == null) { havuz = new AudioSource[8]; for (int i = 0; i < havuz.Length; i++) { havuz[i] = gameObject.AddComponent<AudioSource>(); havuz[i].spatialBlend = 0; havuz[i].playOnAwake = false; } }
        var a = havuz[havuzI = (havuzI + 1) % havuz.Length]; a.pitch = perde; a.PlayOneShot(c, ses); VideoKayit.Olay("2B", c, ses, perde, null);
    }
    public void Cal3B(AudioClip c, Vector3 p, float ses = 1f) => Cal3B(c, p, ses, 1f, 2f, 60f);
    /// <summary>Konumlu ses: perde, yakın/uzak mesafe (m) ayarlı; duvar arkasındaysa boğuklaşır (Bogukluk).</summary>
    public AudioSource Cal3B(AudioClip c, Vector3 p, float ses, float perde, float yakin, float uzak)
    {
        if (!c) return null;
        VideoKayit.Olay("3B", c, ses, 1f, p);
        var go = new GameObject("Ses3B"); go.transform.position = p;
        var a = go.AddComponent<AudioSource>(); a.clip = c; a.spatialBlend = 1; a.volume = ses; a.pitch = perde; a.minDistance = yakin; a.maxDistance = uzak;
        a.rolloffMode = AudioRolloffMode.Logarithmic; a.dopplerLevel = 0;
        var dinleyici = Camera.main ? Camera.main.transform.position : transform.position;
        float gecikme = Vector3.Distance(p, dinleyici) / 343f;   // ses hızı: uzak atış önce görülür, sonra duyulur
        Bogukluk(go, p, dinleyici);
        a.PlayDelayed(gecikme);
        Destroy(go, c.length / Mathf.Max(0.1f, perde) + gecikme + 0.1f);
        return a;
    }

    /// <summary>Ses boğulması: dinleyiciyle kaynak arasında duvar/zemin varsa alçak geçiren süzgeç (kalın duvar → daha boğuk) ve hafif kısılma.</summary>
    public static void Bogukluk(GameObject kaynak, Vector3 p, Vector3 dinleyici)
    {
        var fark = dinleyici - p; float m = fark.magnitude; if (m < 1.5f) return;
        int engel = 0; var yon = fark / m; var bas = p + yon * 0.3f;
        // en çok 3 engel say (her biri ayrı duvar)
        for (int i = 0; i < 3; i++)
        {
            if (!Physics.Raycast(bas, yon, out var h, Vector3.Distance(bas, dinleyici) - 0.4f, ~0, QueryTriggerInteraction.Ignore)) break;
            if (h.collider.GetComponentInParent<IVurulabilir>() != null || h.rigidbody) { bas = h.point + yon * 0.05f; continue; }   // insanlar/eşyalar sesi kesmez
            engel++; bas = h.point + yon * 0.35f;
        }
        if (engel == 0) return;
        var lp = kaynak.AddComponent<AudioLowPassFilter>(); lp.cutoffFrequency = engel == 1 ? 1600f : (engel == 2 ? 700f : 380f); lp.lowpassResonanceQ = 1f;
        var a = kaynak.GetComponent<AudioSource>(); if (a) a.volume *= engel == 1 ? 0.75f : 0.55f;
    }
    static AudioClip Rastgele(AudioClip[] d) => d != null && d.Length > 0 ? d[UnityEngine.Random.Range(0, d.Length)] : null;

    public static void SilahSesiYay(Vector3 p) => SilahSesi?.Invoke(p);

    void SilahOlayi(HazirSilah s, string o)
    {
        if (o == "ates")
        {
            // katmanlar: gövde patlaması (seri başı daha gür ve dolgun) + yakın mekanizma "klik"i + mekâna göre yankı kuyruğu
            // susturuculu: tok gövde, baskın mekanik "klak", kısa oda yankısı; susturucusuz: sağır edici, ardından kulak tıkanır ve ortam kısılır
            bool ilk = s.Seri <= 1, sus = s.Susturuculu;
            var a = sus ? VurusSes.Rastgele(s.ad == "Tabanca" ? "sus_tabanca" : "sus_tufek") : null;
            if (!a) a = Rastgele(s.atisSesleri != null && s.atisSesleri.Length > 0 ? s.atisSesleri : atis);
            CalPerde(a, (ilk ? 1f : 0.9f) * (sus ? 0.85f : 1f), UnityEngine.Random.Range(0.95f, 1.05f) * (ilk ? 0.97f : 1f));   // her atış biraz farklı
            OrtamBastir(sus ? 0.6f : 1f);
            var mek = VurusSes.Rastgele(sus ? "sus_mekanik" : "mekanik"); if (!mek) mek = VurusSes.Rastgele("mekanik"); if (mek) CalPerde(mek, sus ? 0.85f : (s.ad == "Tabanca" ? 0.5f : 0.42f), UnityEngine.Random.Range(0.92f, 1.1f) * (s.ad == "Tabanca" ? 1.1f : 0.9f) * (sus ? 0.9f : 1f));
            bool uzun = s.ad != "Tabanca";                               // tüfek/pompalı: daha uzun, pes kuyruk
            if (yeraltiOran < 0.5f)                                      // yeraltında yankı filtresi zaten var
            {
                float k = Kapalilik, dis = (1f - k) * (1f - yeraltiOran), ic = k * (1f - yeraltiOran);
                var kd = kuyruk != null && kuyruk.Length > 0 ? Rastgele(kuyruk) : VurusSes.Rastgele("kuyruk_dis");
                if (dis > 0.05f) CalPerde(kd, (uzun ? 0.6f : 0.42f) * dis * (sus ? 0.25f : 1f), uzun ? 0.85f : UnityEngine.Random.Range(0.97f, 1.03f));
                if (ic > 0.05f) CalPerde(VurusSes.Rastgele(sus ? "kuyruk_ic_0" : "kuyruk_ic"), (uzun ? 0.75f : 0.6f) * ic * (ilk ? 1f : 0.85f) * (sus ? 0.35f : 1f), (uzun ? 0.88f : 1f) * UnityEngine.Random.Range(0.97f, 1.03f) * (sus ? 1.1f : 1f));
            }
            if (!sus)
            {
                SilahSesiYay(transform.position);
                float k = Mathf.Max(Kapalilik, yeraltiOran);
                StartCoroutine(Sagirlik((uzun ? 0.3f : 0.2f) + 0.35f * k, 0.25f + 0.35f * k));   // patlamanın hemen ardından: kulak tıkanır, ortam kısılır
                if (k > 0.55f && Time.time - sonCinlama > 5f) { sonCinlama = Time.time; Cal(kulak, 0.12f + 0.1f * k); }
            }
            else foreach (var b in Bot.Hepsi) if (b) b.SesDuydu(transform.position, 12f);   // susturuculu atış yalnız yakından duyulur
            if (!s.kovanOrnegi) { sonKovan = s.kovanSesi ? s.kovanSesi : kovan; Invoke(nameof(KovanCal), UnityEngine.Random.Range(0.45f, 0.6f)); }   // kovan varsa yere düşünce kendi çalar (KovanSes)
            nefesHedef = 1f;
        }
        else if (o == "bicak") Cal(bicakSavur, 0.8f);
        else if (o == "bicak_et") Cal(bicakSaplama ? bicakSaplama : isabet, 0.9f);
        else if (o == "bicak_duvar") Cal(kovan, 0.6f);
        else if (o == "fisek") Cal(fisek ? fisek : sarjor, 0.6f);
        else if (o.StartsWith("sarjor"))
        {
            if (s.sesCikar && s.sesTak)
            {   // animasyona zamanlı mekanik sesler: çıkar → tak → (boşsa) sürgü
                bool tam = o == "sarjor_tam"; float L = Mathf.Max(0.8f, s.KlipUzunlugu(tam ? s.kTam : s.kKolay));
                StartCoroutine(Gecikmeli(s.sesCikar, L * (tam ? 0.12f : 0.16f), 0.8f));
                StartCoroutine(Gecikmeli(s.sesTak, L * (tam ? 0.48f : 0.56f), 0.9f));
                if (tam && s.sesSurgu) StartCoroutine(Gecikmeli(s.sesSurgu, L * 0.8f, 0.85f));
            }
            else Cal(s.sarjorSesi ? s.sarjorSesi : sarjor, 0.9f);
        }
        else if (o == "cek" && s.sesSurgu) StartCoroutine(Gecikmeli(s.sesSurgu, 0.12f, 0.45f));
        else if (o == "susturucu") { StartCoroutine(Gecikmeli(s.sesTak ? s.sesTak : (fisek ? fisek : sarjor), 0.25f, 0.4f)); StartCoroutine(Gecikmeli(VurusSes.Rastgele("mekanik"), 0.5f, 0.35f)); }   // susturucuyu namluya vidalama
    }
    System.Collections.IEnumerator Gecikmeli(AudioClip c, float t, float ses) { yield return new WaitForSeconds(t); CalPerde(c, ses, UnityEngine.Random.Range(0.97f, 1.03f)); }
    AudioClip sonKovan; float sonCinlama = -99f, kisma, temelSes = -1f;

    // sıkıştırma: susturucusuz atıştan ~60 ms sonra (atışın kendisi gür kalsın) dinleyici sesi kısılır, kulak tıkanır; ~0,7 sn'de açılır
    System.Collections.IEnumerator Sagirlik(float sagir, float kis)
    {
        yield return new WaitForSeconds(0.06f);
        if (OyuncuYara.Ornek) OyuncuYara.Ornek.Sagirlas(sagir);
        if (kisma <= 0.001f) temelSes = AudioListener.volume;
        kisma = Mathf.Max(kisma, kis);
    }
    void KovanCal() => Cal(sonKovan ? sonKovan : kovan, 0.5f);
    public void Bos() { var b = bosTik ? bosTik : VurusSes.Rastgele("bos_tik"); CalPerde(b ? b : kovan, 0.55f, UnityEngine.Random.Range(0.96f, 1.05f)); }

    /// <summary>0: açık alan, 1: kapalı oda (tavan + çevredeki duvarlar; atış kuyruğu buna göre seçilir).</summary>
    public static float Kapalilik { get; private set; }
    float mekanT;
    void MekanAlgisi()
    {
        var kam = Camera.main; if (!kam) return;
        var p = kam.transform.position; int duvar = 0;
        bool tavan = Physics.Raycast(p, Vector3.up, 12f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < 8; i++) { var y = Quaternion.Euler(0, i * 45f, 0) * Vector3.forward; if (Physics.Raycast(p, y, 9f, ~0, QueryTriggerInteraction.Ignore)) duvar++; }
        float hedef = (tavan ? 0.5f : 0f) + duvar / 8f * 0.5f;
        Kapalilik = Mathf.Lerp(Kapalilik, hedef, 0.5f);
    }
    public void MerkezCevap() => Cal(merkezCevap, 0.8f);

    void Update()
    {
        // adımlar: adım fazı her π'de bir
        if (kontrol)
        {
            float faz = kontrol.AdimFazi;
            if (Mathf.Floor(faz / Mathf.PI) > Mathf.Floor(oncekiFaz / Mathf.PI))
            {
                var p = kontrol.transform.position;
                AudioClip[] d;
                if (ortamYeralti)   // metro haritası: zemin türü konuma göre
                {
                    bool merdiven = p.y < -0.3f && p.y > -5.6f && Mathf.Abs(p.z) < 2.2f && Mathf.Abs(p.x) > 15.5f && Mathf.Abs(p.x) < 26.5f;
                    bool toprak = p.y > -0.5f && Mathf.Abs(p.x) < 16f && Mathf.Abs(p.z) < 18f;
                    d = merdiven && adimMerdiven != null && adimMerdiven.Length > 0 ? adimMerdiven : p.y < -3f ? adimKaro : toprak && adimToprak != null && adimToprak.Length > 0 ? adimToprak : adimBeton;
                }
                else d = p.y < -0.05f ? adimMerdiven : (p.x < 1.0f && p.z < 14f && p.z > 0f) ? adimKaro : adimBeton;
                // ahşap zemin (baskın evleri): ahşap adım + ara sıra gıcırtı
                bool ahsap = Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out var zh, 0.8f, ~0, QueryTriggerInteraction.Ignore) && Yuzey.Bul(zh.collider) == Malzeme.Ahsap;
                var ad = ahsap ? VurusSes.Dizi("adim_ahsap") : null;
                if (ad != null && ad.Length > 0) d = ad;
                if (OzelAdim != null && OzelAdim.Length > 0) { d = OzelAdim; CalPerde(Rastgele(d), (0.4f + 0.3f * Mathf.Clamp01(kontrol.Hareket)) * OzelAdimSes, UnityEngine.Random.Range(0.9f, 1.08f)); }
                else Cal(Rastgele(d), 0.35f + 0.25f * Mathf.Clamp01(kontrol.Hareket));
                if (ahsap && UnityEngine.Random.value < (kontrol.Kosuyor ? 0.35f : 0.2f)) CalPerde(VurusSes.Rastgele("gicirti"), 0.18f + 0.12f * Mathf.Clamp01(kontrol.Hareket), UnityEngine.Random.Range(0.9f, 1.1f));
            }
            oncekiFaz = faz;
        }
        // ortam geçişi: merdivenden inerken yüzey sesi kısılır, metro uğultusu ve yankı açılır
        if (kontrol && ortamYeralti)
        {
            float y = kontrol.transform.position.y;
            yeraltiOran = Mathf.MoveTowards(yeraltiOran, Mathf.InverseLerp(-1.2f, -4.8f, y), Time.deltaTime * 0.8f);
            if (yuzeyKaynak) yuzeyKaynak.volume = 0.45f * (1f - yeraltiOran) * OrtamK(yuzeyKaynak);
            if (sehirKaynak) sehirKaynak.volume = 0.18f * (1f - yeraltiOran) * OrtamK(sehirKaynak);
            if (yeraltiKaynak) yeraltiKaynak.volume = 0.55f * yeraltiOran * OrtamK(yeraltiKaynak);
            if (yanki) yanki.room = Mathf.Lerp(-10000f, -700f, yeraltiOran);
        }
        mekanT -= Time.deltaTime; if (mekanT <= 0) { mekanT = 0.25f; MekanAlgisi(); }
        ortamKisma = Mathf.MoveTowards(ortamKisma, 0f, Time.deltaTime * 1.1f);
        foreach (var kv in ortamlar)
        {   // metroda yüzey/yeraltı/şehir döngülerini aşağıdaki geçiş kısmı sürer
            if (!kv.Key || (ortamYeralti && (kv.Key == yuzeyKaynak || kv.Key == sehirKaynak || kv.Key == yeraltiKaynak))) continue;
            kv.Key.volume = kv.Value.taban * OrtamK(kv.Key);
        }
        if (kisma > 0f && temelSes >= 0f)
        {
            kisma = Mathf.MoveTowards(kisma, 0f, Time.deltaTime * 0.9f);
            AudioListener.volume = temelSes * (1f - kisma);
            if (kisma <= 0f) { AudioListener.volume = temelSes; temelSes = -1f; }
        }
        telsizSure -= Time.deltaTime;
        if (telsizSure <= 0 && !BodycamKontrol.Duraklatildi) { telsizSure = UnityEngine.Random.Range(25f, 45f); Cal(telsiz, 0.35f); }   // omuz telsizinden uzak anonslar
        if (nefesKaynak)
        {   // nefes: ateş sonrası gerginlik + koşu yorgunluğu (koşunca yükselir ve hızlanır, dinlenince sakinleşir)
            nefesHedef = Mathf.MoveTowards(nefesHedef, 0, Time.deltaTime / 9f);
            float yorgun = kontrol ? 1f - kontrol.Dayaniklilik : 0f;
            float yara = OyuncuYara.Nefes;   // yaralıyken ağır, hızlı nefes
            nefesKaynak.volume = Mathf.Lerp(nefesKaynak.volume, Mathf.Max(Mathf.Max(nefesHedef * 0.35f, yorgun * 0.55f), yara * 0.6f), Time.deltaTime * 2f);
            nefesKaynak.pitch = Mathf.Lerp(nefesKaynak.pitch, 1f + Mathf.Max(yorgun * 0.3f, yara * 0.25f), Time.deltaTime);
        }
    }
}
