using System;
using UnityEngine;

// Oyun sesleri: silah, adım, şarjör, kapı, ortam döngüleri, replikler. Diğer bileşenler buradan çalar.
// Silah sesi olayı (SilahSesi) düşman yapay zekâsının "duyma"sını tetikler.
public class OyunSes : MonoBehaviour
{
    public static OyunSes Ornek;
    public static event Action<Vector3> SilahSesi;

    public AudioClip[] atis, adimBeton, adimKaro, adimMerdiven;
    public AudioClip uzakAtis, kovan, sarjor, kapi, dusme, isabet, ortam, floresan, nefes, kulak, telsiz;
    public AudioClip bagirPolis, bagirDur, bagirKipirdama, telsizAtes, merkezCevap;
    public BodycamKontrol kontrol;
    public HazirSilah silah;
    public HazirSilah[] silahlar;
    public AudioClip bicakSavur, bicakSaplama;
    public AudioClip bosTik, fisek;
    public AudioClip[] kuyruk;      // atışın dış mekân yankı kuyruğu (ayrı katman: mekâna göre gürlük)

    AudioSource ikiBoyut, nefesKaynak;
    float oncekiFaz; float nefesHedef; float telsizSure = 18f;

    void Awake() { Ornek = this; }

    void Start()
    {
        ikiBoyut = gameObject.AddComponent<AudioSource>(); ikiBoyut.spatialBlend = 0; ikiBoyut.playOnAwake = false;
        Dongu(ortam, 0.6f, null);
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

    public void Cal(AudioClip c, float ses = 1f) { if (c) ikiBoyut.PlayOneShot(c, ses); }
    public void Cal3B(AudioClip c, Vector3 p, float ses = 1f)
    {
        if (!c) return;
        var go = new GameObject("Ses3B"); go.transform.position = p;
        var a = go.AddComponent<AudioSource>(); a.clip = c; a.spatialBlend = 1; a.volume = ses; a.minDistance = 2f; a.maxDistance = 40f; a.Play();
        Destroy(go, c.length + 0.1f);
    }
    static AudioClip Rastgele(AudioClip[] d) => d != null && d.Length > 0 ? d[UnityEngine.Random.Range(0, d.Length)] : null;

    public static void SilahSesiYay(Vector3 p) => SilahSesi?.Invoke(p);

    void SilahOlayi(HazirSilah s, string o)
    {
        if (o == "ates")
        {
            var a = Rastgele(s.atisSesleri != null && s.atisSesleri.Length > 0 ? s.atisSesleri : atis);
            ikiBoyut.pitch = UnityEngine.Random.Range(0.96f, 1.04f); Cal(a, 1f); ikiBoyut.pitch = 1f;   // her atış biraz farklı
            if (kuyruk != null && kuyruk.Length > 0) Cal(Rastgele(kuyruk), 0.45f);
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
        else if (o.StartsWith("sarjor")) Cal(s.sarjorSesi ? s.sarjorSesi : sarjor, 0.9f);
    }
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
                var d = p.y < -0.05f ? adimMerdiven : (p.x < 1.0f && p.z < 14f && p.z > 0f) ? adimKaro : adimBeton;
                Cal(Rastgele(d), 0.35f + 0.25f * Mathf.Clamp01(kontrol.Hareket));
            }
            oncekiFaz = faz;
        }
        telsizSure -= Time.deltaTime;
        if (telsizSure <= 0 && !BodycamKontrol.Duraklatildi) { telsizSure = UnityEngine.Random.Range(25f, 45f); Cal(telsiz, 0.35f); }   // omuz telsizinden uzak anonslar
        if (nefesKaynak) { nefesHedef = Mathf.MoveTowards(nefesHedef, 0, Time.deltaTime / 9f); nefesKaynak.volume = Mathf.Lerp(nefesKaynak.volume, nefesHedef * 0.35f, Time.deltaTime * 2f); }
    }
}
