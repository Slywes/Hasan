using System;
using UnityEngine;

// Oyun sesleri: silah, adım, şarjör, kapı, ortam döngüleri, replikler. Diğer bileşenler buradan çalar.
// Silah sesi olayı (SilahSesi) düşman yapay zekâsının "duyma"sını tetikler.
public class OyunSes : MonoBehaviour
{
    public static OyunSes Ornek;
    public static event Action<Vector3> SilahSesi;

    public AudioClip[] atis, adimBeton, adimKaro, adimMerdiven, adimToprak;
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

    void Awake() { Ornek = this; ikiBoyut = gameObject.AddComponent<AudioSource>(); ikiBoyut.spatialBlend = 0; ikiBoyut.playOnAwake = false; }

    void Start()
    {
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
        nefesKaynak = Dongu(nefes, 0f, null);
        foreach (var f in FindObjectsByType<FloresanTitreme>(FindObjectsSortMode.None)) Dongu(floresan, 0.5f, f.transform);
        var liste = silahlar != null && silahlar.Length > 0 ? silahlar : (silah ? new[] { silah } : new HazirSilah[0]);
        foreach (var s in liste) { var s2 = s; s.olay += o => SilahOlayi(s2, o); }
    }

    AudioSource Dongu(AudioClip c, float ses, Transform yer)
    {
        if (!c) return null;
        var go = new GameObject("SesDongu_" + c.name); go.transform.SetParent(yer ? yer : transform, false);
        var a = go.AddComponent<AudioSource>(); a.clip = c; a.loop = true; a.volume = ses; a.spatialBlend = yer ? 1 : 0;
        a.minDistance = 1.5f; a.maxDistance = 14f; a.rolloffMode = AudioRolloffMode.Linear; a.Play();
        return a;
    }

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
            var a = Rastgele(s.atisSesleri != null && s.atisSesleri.Length > 0 ? s.atisSesleri : atis);
            CalPerde(a, 1f, UnityEngine.Random.Range(0.95f, 1.05f));   // her atış biraz farklı
            if (kuyruk != null && kuyruk.Length > 0 && yeraltiOran < 0.5f)   // dış mekân yankı kuyruğu yalnız yüzeyde (yeraltında yankı filtresi var)
            {
                bool uzun = s.ad != "Tabanca";                           // tüfek/pompalı: daha uzun, pes kuyruk
                CalPerde(Rastgele(kuyruk), (uzun ? 0.6f : 0.42f) * (1f - yeraltiOran), uzun ? 0.85f : UnityEngine.Random.Range(0.97f, 1.03f));
            }
            SilahSesiYay(transform.position);
            sonKovan = s.kovanSesi ? s.kovanSesi : kovan;
            Invoke(nameof(KovanCal), UnityEngine.Random.Range(0.45f, 0.6f));
            nefesHedef = 1f;
        }
        else if (o == "bicak") Cal(bicakSavur, 0.8f);
        else if (o == "isabet") { if (Time.time - sonIsabet > 0.06f) { sonIsabet = Time.time; Cal(bicakSaplama ? bicakSaplama : isabet, 0.35f); } }   // isabet onayı: boğuk et sesi (vuruş işareti yok)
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
    }
    System.Collections.IEnumerator Gecikmeli(AudioClip c, float t, float ses) { yield return new WaitForSeconds(t); CalPerde(c, ses, UnityEngine.Random.Range(0.97f, 1.03f)); }
    AudioClip sonKovan; float sonIsabet;
    void KovanCal() => Cal(sonKovan ? sonKovan : kovan, 0.5f);
    public void Bos() => Cal(bosTik ? bosTik : kovan, 0.5f);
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
                Cal(Rastgele(d), 0.35f + 0.25f * Mathf.Clamp01(kontrol.Hareket));
            }
            oncekiFaz = faz;
        }
        // ortam geçişi: merdivenden inerken yüzey sesi kısılır, metro uğultusu ve yankı açılır
        if (kontrol && ortamYeralti)
        {
            float y = kontrol.transform.position.y;
            yeraltiOran = Mathf.MoveTowards(yeraltiOran, Mathf.InverseLerp(-1.2f, -4.8f, y), Time.deltaTime * 0.8f);
            if (yuzeyKaynak) yuzeyKaynak.volume = 0.45f * (1f - yeraltiOran);
            if (sehirKaynak) sehirKaynak.volume = 0.18f * (1f - yeraltiOran);
            if (yeraltiKaynak) yeraltiKaynak.volume = 0.55f * yeraltiOran;
            if (yanki) yanki.room = Mathf.Lerp(-10000f, -700f, yeraltiOran);
        }
        telsizSure -= Time.deltaTime;
        if (telsizSure <= 0 && !BodycamKontrol.Duraklatildi) { telsizSure = UnityEngine.Random.Range(25f, 45f); Cal(telsiz, 0.35f); }   // omuz telsizinden uzak anonslar
        if (nefesKaynak)
        {   // nefes: ateş sonrası gerginlik + koşu yorgunluğu (koşunca yükselir ve hızlanır, dinlenince sakinleşir)
            nefesHedef = Mathf.MoveTowards(nefesHedef, 0, Time.deltaTime / 9f);
            float yorgun = kontrol ? 1f - kontrol.Dayaniklilik : 0f;
            nefesKaynak.volume = Mathf.Lerp(nefesKaynak.volume, Mathf.Max(nefesHedef * 0.35f, yorgun * 0.55f), Time.deltaTime * 2f);
            nefesKaynak.pitch = Mathf.Lerp(nefesKaynak.pitch, 1f + yorgun * 0.3f, Time.deltaTime);
        }
    }
}
