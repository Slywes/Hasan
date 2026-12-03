using System.Collections;
using UnityEngine;

// Baskın ses ambiyansı (Freesound CC0 kayıtları, Resources/Ortam2):
//  · dışarıda gece ortamı (cırcır böcekleri, uzak trafik), içeride boğuk; evde buzdolabı uğultusu ve TV cızırtısı (konumlu)
//  · uzakta ara ara köpek havlaması ve siren; baskın boyunca evin üstünde dönen polis helikopteri (konumlu, Doppler)
//  · dinamik müzik: sakin gerilim katmanı; silah sesi duyulunca çatışma katmanı yükselir, 18 sn sessizlikte geri iner
//  · can düşükken kalp atışı
public class Ambiyans : MonoBehaviour
{
    public static Ambiyans Ornek;
    AudioSource dis, gerilim, catisma, kalp, heli;
    Transform kam, heliT; float catismaT = -99f, kopekT, sirenT, heliA;
    AudioClip[] kopekler, sirenler;
    public Vector3 merkez = new Vector3(0, 0, 6);

    static AudioClip Y(string ad) => Resources.Load<AudioClip>("Ortam2/" + ad);

    void Awake() { Ornek = this; }

    void OnEnable() => OyunSes.SilahSesi += SilahDuydu;
    void OnDisable() => OyunSes.SilahSesi -= SilahDuydu;
    void SilahDuydu(Vector3 p) { if (Aktif) catismaT = Time.time; }
    bool baskinKip;   // baskın: tam ambiyans; takım maçı (metro haritaları): yalnız müzik, kalp, uzak siren
    bool Aktif => baskinKip ? (BaskinGorevi.Ornek && BaskinGorevi.Ornek.SuFaz == BaskinGorevi.Faz.Baskin) : (TakimMaci.Ornek && !OyunMenu.Acik);

    AudioSource Kaynak(AudioClip c, float v, bool dongu = true, float uzaysal = 0f)
    {
        var a = gameObject.AddComponent<AudioSource>(); a.clip = c; a.loop = dongu; a.volume = v; a.spatialBlend = uzaysal; a.playOnAwake = false;
        if (c && dongu) { a.time = Random.Range(0f, Mathf.Max(0, c.length - 1f)); a.Play(); }
        return a;
    }

    AudioSource Konumlu(string ad, Vector3 p, AudioClip c, float v, float yakin, float uzak)
    {
        if (!c) return null;
        var g = new GameObject("Ses_" + ad); g.transform.SetParent(transform); g.transform.position = p;
        var a = g.AddComponent<AudioSource>(); a.clip = c; a.loop = true; a.volume = v; a.spatialBlend = 1f; a.rolloffMode = AudioRolloffMode.Logarithmic;
        a.minDistance = yakin; a.maxDistance = uzak; a.dopplerLevel = 0.6f; a.time = Random.Range(0f, Mathf.Max(0, c.length - 1f)); a.Play();
        return a;
    }

    void Start()
    {
        baskinKip = BaskinGorevi.Ornek != null;
        bool yagmur = HavaDurumu.Yagmurlu && baskinKip;
        if (baskinKip) dis = Kaynak(Y(HavaDurumu.Gunduz ? "gece_ortam_2" : "gece_ortam_1"), yagmur ? 0.12f : 0.32f);
        gerilim = Kaynak(Y("muzik_gerilim"), 0f); catisma = Kaynak(Y("muzik_catisma"), 0f); kalp = Kaynak(Y("kalp"), 0f);
        kopekler = new[] { Y("kopek_1"), Y("kopek_2"), Y("kopek_3") }; sirenler = new[] { Y("siren_1"), Y("siren_2") };
        kopekT = baskinKip ? Random.Range(6f, 15f) : float.MaxValue; sirenT = Random.Range(25f, 50f);
        if (!baskinKip) return;
        // ev içi konumlu kaynaklar: buzdolabı ve TV (adla bulunur)
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            string n = t.name.ToLowerInvariant();
            if ((n.Contains("fridge") || n.Contains("refrigerator") || n.Contains("buzdolab")) && !GameObject.Find("Ses_buzdolabi")) Konumlu("buzdolabi", t.position + Vector3.up, Y("buzdolabi"), 0.45f, 1f, 9f);
            if (n == "tv" && t.GetComponent<Light>() && !GameObject.Find("Ses_tv")) Konumlu("tv", t.position, Y("tv"), 0.22f, 1f, 8f);
        }
        // helikopter: evin üstünde geniş daire (yalnız gece baskınında)
        if (!HavaDurumu.Gunduz)
        {
            heli = Konumlu("heli", merkez + Vector3.up * 55f, Y("heli_dongu"), 0.0f, 25f, 260f);
            if (heli) { heliT = heli.transform; heli.spread = 60f; }
        }
    }

    void Update()
    {
        if (!kam && Camera.main) kam = Camera.main.transform;
        float dt = Time.deltaTime;
        bool baskin = Aktif;
        bool ic = kam && Physics.Raycast(kam.position, Vector3.up, 25f, ~0, QueryTriggerInteraction.Ignore);
        if (dis) dis.volume = Mathf.MoveTowards(dis.volume, (HavaDurumu.Yagmurlu ? 0.12f : 0.32f) * (ic ? 0.35f : 1f), dt * 0.4f);
        if (!baskinKip) sirenT = ic && sirenT < 5f ? 30f : sirenT;   // yeraltında siren duyulmaz
        // müzik katmanları
        bool cat = baskin && Time.time - catismaT < 18f;
        float hedefG = baskin ? (cat ? 0.05f : 0.16f) : 0f, hedefC = cat ? 0.34f : 0f;
        if (gerilim) gerilim.volume = Mathf.MoveTowards(gerilim.volume, hedefG * MuzikSes, dt * 0.08f);
        if (catisma) catisma.volume = Mathf.MoveTowards(catisma.volume, hedefC * MuzikSes, dt * (cat ? 0.6f : 0.05f));
        // kalp
        var can = OyuncuHedef.Ornek ? OyuncuHedef.Ornek.GetComponent<OyuncuCan>() : null;
        float kh = can && !OyuncuHedef.Ornek.Olu ? Mathf.Clamp01((40f - can.can) / 30f) * 0.6f : 0f;
        if (kalp) kalp.volume = Mathf.MoveTowards(kalp.volume, kh, dt * 0.5f);
        // uzak olaylar
        if ((kopekT -= dt) <= 0) { kopekT = Random.Range(14f, 38f); Uzak(kopekler, 40f, 0.5f); }
        if ((sirenT -= dt) <= 0) { sirenT = Random.Range(45f, 110f); Uzak(sirenler, 180f, 0.28f); }
        // helikopter dairesi
        if (heliT)
        {
            heliA += dt * 0.09f;
            heliT.position = merkez + new Vector3(Mathf.Cos(heliA) * 70f, 55f + Mathf.Sin(heliA * 2.3f) * 4f, Mathf.Sin(heliA) * 70f);
            heli.volume = Mathf.MoveTowards(heli.volume, baskin ? 0.55f : 0.25f, dt * 0.2f);
        }
    }

    void Uzak(AudioClip[] cs, float mesafe, float v)
    {
        if (cs == null || cs.Length == 0 || !kam) return;
        var c = cs[Random.Range(0, cs.Length)]; if (!c) return;
        float a = Random.Range(0f, Mathf.PI * 2f);
        var g = new GameObject("UzakSes"); g.transform.position = kam.position + new Vector3(Mathf.Cos(a), 0.1f, Mathf.Sin(a)) * mesafe;
        var s = g.AddComponent<AudioSource>(); s.clip = c; s.spatialBlend = 0.85f; s.volume = v; s.minDistance = mesafe * 0.5f; s.maxDistance = mesafe * 4f;
        s.pitch = Random.Range(0.93f, 1.05f);
        float sure = Mathf.Min(c.length, Random.Range(6f, 14f));
        s.time = c.length > sure + 1f ? Random.Range(0f, c.length - sure) : 0f; s.Play();
        StartCoroutine(Sondur(s, sure)); Destroy(g, sure + 0.2f);
    }

    static IEnumerator Sondur(AudioSource s, float sure)
    {
        float v = s.volume, t = 0; s.volume = 0;
        while (s && t < sure) { t += Time.deltaTime; s.volume = v * Mathf.Clamp01(t / 0.8f) * Mathf.Clamp01((sure - t) / 1.2f); yield return null; }
    }

    /// <summary>Ayarlardaki müzik seviyesi (0–1).</summary>
    public static float MuzikSes => PlayerPrefs.GetFloat("muzik", 0.8f);

    /// <summary>Sinematik vuruşu (başlık anında).</summary>
    public static void Vurgu(string ad, float v = 0.6f)
    {
        var c = Y(ad); if (!c) return;
        var g = new GameObject("Vurgu"); var s = g.AddComponent<AudioSource>(); s.clip = c; s.volume = v * MuzikSes; s.spatialBlend = 0; s.ignoreListenerPause = true; s.Play();
        Destroy(g, c.length + 0.3f);
    }
}
