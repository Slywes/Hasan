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
        if (!GetComponent<DusukCanSes>()) gameObject.AddComponent<DusukCanSes>();
        if (!GetComponent<Bastirma>()) gameObject.AddComponent<Bastirma>();   // yakından geçen mermi   // düşük canda kalp atışı + boğuk dünya
        var v = System.Array.Find(FindObjectsByType<Volume>(FindObjectsSortMode.None), x => x.isGlobal);   // yeraltı yerel hacmi değil, genel hacim
        if (v && v.profile.TryGet(out vig)) { vigRenk = vig.color.value; vigYog = vig.intensity.value; vig.color.overrideState = true; vig.intensity.overrideState = true; }
    }

    float koruma, sonHasar = -99f, sonCinlama = -99f;
    // ---- yaralar: kanama (bandajla durur), bacak yarası (topallama)
    public float BacakYarasi;                 // sn: bacaktan vurulunca topallar, koşamaz
    public float Kanama { get; private set; } // saniyede can kaybı (0: yok)
    public int Bandaj = 3; float bandajT; const float BANDAJ_SURE = 3f;
    public bool BandajSariyor => bandajT > 0f;
    /// <summary>Ağır gövde isabeti kanatır: hasar 18+ → ~0,5-1,2 can/sn (üst üste binerse artar, en çok 2,5).</summary>
    public void KanamaBaslat(float hasar) { if (BodycamKontrol.FPSProfil || PlayerPrefs.GetInt("zorluk", 1) == 0) return; Kanama = Mathf.Min(2.5f, Kanama + Mathf.Lerp(0.5f, 1.2f, Mathf.InverseLerp(18f, 50f, hasar))); }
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
        var k = GetComponent<BodycamKontrol>(); if (k) k.Sars(Mathf.Lerp(5f, 9f, Mathf.Clamp01(miktar / 40f)) * (BodycamKontrol.FPSProfil ? (k.NisanAliyor ? 0.3f : 0.6f) : 1f));   // CoD: nişandayken vurulma sarsıntısı (flinch) az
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
        float sinir = BodycamKontrol.FPSProfil ? 100f : (Kanama > 0f ? 0f : Balistik.CanDolmaSiniri);   // CoD: can tamamen dolar                                 // kanarken dolmaz; Gerçekçi'de %60'a kadar
        if (CanYenilenir && !olu && can < sinir && Time.time - sonHasar > (BodycamKontrol.FPSProfil ? 4f : 5f)) can = Mathf.Min(sinir, can + (BodycamKontrol.FPSProfil ? 30f : 12f) * Time.deltaTime);   // 5 sn hasarsız: can yavaşça dolar
        if (!olu)
        {
            BacakYarasi = Mathf.Max(0f, BacakYarasi - Time.deltaTime);
            if (Kanama > 0f)
            {
                can -= Kanama * Time.deltaTime; Kanama = Mathf.Max(0.35f, Kanama - 0.02f * Time.deltaTime);   // yavaşlar ama durmaz
                if (can <= 0f) { can = 0f; Ol(); }
            }
            // B basılı tut: bandaj (3 sn, ateş edilemez); kanama durur, can +15
            var kb = Keyboard.current; bool basili = kb != null && kb.bKey.isPressed && Bandaj > 0 && (Kanama > 0f || can < Balistik.CanDolmaSiniri);
            if (basili) { bandajT += Time.deltaTime; if (bandajT >= BANDAJ_SURE) { bandajT = 0f; Bandaj--; Kanama = 0f; can = Mathf.Min(100f, can + 15f); if (VantaHUD.Ornek) VantaHUD.Ipucu("", Dil.D("Bandaj sarıldı", "Bandaged") + $" · {Bandaj}", 2f); } }
            else bandajT = 0f;
        }
        kirmizi = Mathf.MoveTowards(kirmizi, olu ? 0.9f : (can < 40 ? 0.25f : 0f), Time.deltaTime * (olu ? 0.5f : 0.6f));
        if (vig != null)
        {
            vig.color.value = Color.Lerp(vigRenk, new Color(0.55f, 0f, 0f), Mathf.Clamp01(kirmizi * 1.5f));
            vig.intensity.value = Mathf.Lerp(vigYog, 0.55f, kirmizi);
        }
        if (olu && !TakimMaci.Ornek && !VantaOlum.Acik && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void OnGUI()
    {
        if (olu || (Kanama <= 0f && bandajT <= 0f)) return;
        // sol altta: kanama damlası + "B BANDAJ" (bandaj sarılırken dolan çubuk)
        float u = Screen.height / 1080f, a = 0.65f + 0.35f * Mathf.Sin(Time.time * 4f);
        var r = new Rect(40 * u, Screen.height - 150 * u, 360 * u, 30 * u);
        var o = GUI.color; GUI.color = new Color(0.8f, 0.05f, 0.08f, Kanama > 0f ? a : 0.8f);
        GUI.DrawTexture(new Rect(r.x, r.y + 4 * u, 14 * u, 20 * u), Texture2D.whiteTexture);
        GUI.color = new Color(0.92f, 0.9f, 0.86f, 0.9f);
        var st = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(18 * u) };
        GUI.Label(new Rect(r.x + 26 * u, r.y, r.width, r.height), bandajT > 0f ? Dil.D("BANDAJ SARILIYOR", "BANDAGING") : (Bandaj > 0 ? Dil.D($"KANAMA  ·  B basılı tut: bandaj ({Bandaj})", $"BLEEDING  ·  hold B: bandage ({Bandaj})") : Dil.D("KANAMA  ·  bandaj yok", "BLEEDING  ·  no bandages")), st);
        if (bandajT > 0f) { GUI.color = new Color(0.79f, 0.63f, 0.36f, 0.9f); GUI.DrawTexture(new Rect(r.x + 26 * u, r.y + 28 * u, 200 * u * (bandajT / BANDAJ_SURE), 3 * u), Texture2D.whiteTexture); }
        GUI.color = o;
    }

    void OnDestroy() { if (vig != null) { vig.color.value = vigRenk; vig.intensity.value = vigYog; } }
}
