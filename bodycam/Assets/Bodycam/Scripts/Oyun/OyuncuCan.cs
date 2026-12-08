using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

// Oyuncunun canı: vurulunca sarsıntı + kenarlarda kırmızı çerçeve; takım maçında ölünce yeniden doğar (doğma koruması),
// 5 sn hasar almayınca can yavaşça dolar. Görev kipinde (takım maçı yok) R ile yeniden başlar.
public class OyuncuCan : MonoBehaviour
{
    public float can = 100f;
    public float zirh;          // 0–100: gövde vuruşunun yarısını emer (raunt kiplerinde satın alınır)
    public bool kask;           // kafa vuruşunu bir kez hafifletir (botlar göğse nişan aldığından nadir)
    public bool olu;
    float kirmizi;
    Vignette vig; Color vigRenk; float vigYog;

    void Start()
    {
        if (!GetComponent<DusukCanSes>()) gameObject.AddComponent<DusukCanSes>();   // düşük canda kalp atışı + boğuk dünya
        var v = System.Array.Find(FindObjectsByType<Volume>(FindObjectsSortMode.None), x => x.isGlobal);   // yeraltı yerel hacmi değil, genel hacim
        if (v && v.profile.TryGet(out vig)) { vigRenk = vig.color.value; vigYog = vig.intensity.value; vig.color.overrideState = true; vig.intensity.overrideState = true; }
    }

    float koruma, sonHasar = -99f, sonCinlama = -99f;
    public Vector3 SonHasarYonu { get; private set; }
    public float SonHasarZamani => sonHasar;
    public static bool CanYenilenir = true;   // raunt kiplerinde can dolmaz
    public bool Korumali => koruma > 0;

    /// <summary>Yeniden doğma (takım deathmatch): can dolu, kontroller ve silahlar açık, mermiler dolu, kısa doğma koruması.</summary>
    public void YenidenDog(float korumaSure)
    {
        olu = false; can = 100f; kirmizi = 0f; koruma = korumaSure;
        var k = GetComponent<BodycamKontrol>(); if (k) k.enabled = true;
        foreach (var s in GetComponentsInChildren<HazirSilah>(true)) { s.enabled = true; s.mermi = s.sarjorKapasite; }
        var y = GetComponent<SilahYonetici>(); if (y) { y.enabled = true; if (y.Aktif) { y.Aktif.gameObject.SetActive(true); y.Aktif.Cek(); } }
    }

    /// <summary>Ses/söz sistemleri için: oyuncu hasar aldı (miktar).</summary>
    public static System.Action<float> HasarOlay;

    public void Hasar(float miktar, Vector3 nereden)
    {
        if (olu || koruma > 0) return;
        HasarOlay?.Invoke(miktar);
        if (zirh > 0) { float emilen = Mathf.Min(zirh, miktar * 0.5f); zirh -= emilen; miktar -= emilen; }
        Istatistik.Hasar(Istatistik.OyuncuAdi, Mathf.Min(miktar, Mathf.Max(0, can)));
        can -= miktar; kirmizi = 1f; sonHasar = Time.time; SonHasarYonu = nereden; IsabetGostergesi.Vuruldu(nereden, miktar);
        var k = GetComponent<BodycamKontrol>(); if (k) k.Sars(Mathf.Lerp(5f, 9f, Mathf.Clamp01(miktar / 40f)));
        var s = OyunSes.Ornek;
        if (s)
        {   // isabet: tok et darbesi + vücuttan gelen kısa "ıh" + kulak çınlaması (gürlük hasara göre)
            var et = VurusSes.Rastgele("et"); s.CalPerde(et ? et : s.isabet, 0.9f, Random.Range(0.75f, 0.9f));
            if (miktar > 12f && Random.value < 0.7f) s.CalPerde(VurusSes.Rastgele("inleme"), 0.35f, Random.Range(1.05f, 1.2f));
            if (Time.time - sonCinlama > 2.5f) { sonCinlama = Time.time; s.Cal(s.kulak, Mathf.Lerp(0.3f, 0.6f, Mathf.Clamp01(miktar / 40f))); }
        }
        var yara = GetComponent<OyuncuYara>(); if (yara) yara.Vuruldu(miktar, nereden);
        if (can <= 0) Ol();
    }

    void Ol()
    {
        olu = true;
        var oh = GetComponent<OyuncuHedef>(); Istatistik.Olum(Istatistik.OyuncuAdi, oh ? oh.takim : 0);
        var k = GetComponent<BodycamKontrol>(); if (k) k.enabled = false;
        foreach (var s in GetComponentsInChildren<HazirSilah>()) s.enabled = false;
        var y = GetComponent<SilahYonetici>(); if (y) y.enabled = false;
        if (TakimMaci.Ornek) { TakimMaci.Ornek.OyuncuOldu(); if (OyunArayuz.Ornek) OyunArayuz.Ornek.Mesaj("VURULDUN", 2.5f); }
        else if (FindFirstObjectByType<VantaHUD>()) VantaOlum.Goster();                                  // hikâye bölümü: VANTA ölüm ekranı
        else if (OyunArayuz.Ornek) OyunArayuz.Ornek.Mesaj("VURULDUN\nYeniden başlamak için R", 999f);
    }

    void Update()
    {
        koruma -= Time.deltaTime;
        if (CanYenilenir && !olu && can < 100f && Time.time - sonHasar > 5f) can = Mathf.Min(100f, can + 12f * Time.deltaTime);   // 5 sn hasarsız: can yavaşça dolar
        kirmizi = Mathf.MoveTowards(kirmizi, olu ? 0.9f : (can < 40 ? 0.25f : 0f), Time.deltaTime * (olu ? 0.5f : 0.6f));
        if (vig != null)
        {
            vig.color.value = Color.Lerp(vigRenk, new Color(0.55f, 0f, 0f), Mathf.Clamp01(kirmizi * 1.5f));
            vig.intensity.value = Mathf.Lerp(vigYog, 0.55f, kirmizi);
        }
        if (olu && !TakimMaci.Ornek && !VantaOlum.Acik && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void OnDestroy() { if (vig != null) { vig.color.value = vigRenk; vig.intensity.value = vigYog; } }
}
