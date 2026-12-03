using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Silah değiştirme: 1 tüfek, 2 tabanca, 3 pompalı, 4 AK, 5 bıçak · fare tekerleği ile sırayla.
// Değiştirirken eski silah aşağı-sağa iner (0,22 sn), yenisi aşağıdan kalkar (0,32 sn) ve çekme animasyonunu oynatır.
// Geçiş sırasında ateş edilemez; yeni bir seçim gelirse sıraya alınır.
public class SilahYonetici : MonoBehaviour
{
    public HazirSilah[] silahlar;
    public int aktif;
    public float indirmeSure = 0.22f, kaldirmaSure = 0.32f;
    public HazirSilah Aktif => silahlar != null && silahlar.Length > 0 ? silahlar[aktif] : null;
    // raunt kiplerinde sahiplik: tabanca (1) ve bıçak (4) her zaman; tüfek (0), pompalı (2), AK74 (3) satın alınır.
    // Takım ölüm maçında hepsi sahipli. Birincil silah aynı anda tek olur (yenisi eskisinin yerini alır).
    public bool[] sahip;
    public static readonly int[] BIRINCIL = { 0, 2, 3, 5, 6 };   // 5 Vector, 6 MP5 (baskın teçhizatı)
    public bool Sahip(int i) => sahip == null || sahip.Length != silahlar.Length || sahip[i];
    public int Birincil { get { foreach (int i in BIRINCIL) if (i < silahlar.Length && Sahip(i)) return i; return -1; } }

    /// <summary>Raunt kipi: yalnız tabanca + bıçak (ölünce ya da maç başında).</summary>
    public void Sifirla(bool hepsi)
    {
        sahip = new bool[silahlar.Length];
        for (int i = 0; i < sahip.Length; i++) sahip[i] = hepsi || i == 1 || i == 4;
        foreach (var s in silahlar) if (s) s.mermi = s.sarjorKapasite;
        if (!Sahip(aktif)) AnindaSec(1);
    }

    /// <summary>Satın alma: birincil silahı verir (varsa eskisini bırakır), eline alır, şarjör dolu.</summary>
    public void Ver(int i)
    {
        if (sahip == null || sahip.Length != silahlar.Length) Sifirla(false);
        if (System.Array.IndexOf(BIRINCIL, i) >= 0) foreach (int b in BIRINCIL) if (b < sahip.Length) sahip[b] = false;
        sahip[i] = true; if (silahlar[i]) silahlar[i].mermi = silahlar[i].sarjorKapasite;
        Sec(i);
    }

    /// <summary>Baskın teçhizatı: yalnız seçilen birincil + tabanca + bıçak; seçilen silah elde.</summary>
    public void Techizat(int birincil)
    {
        sahip = new bool[silahlar.Length];
        for (int i = 0; i < sahip.Length; i++) sahip[i] = i == 1 || i == 4 || i == birincil;
        foreach (var s in silahlar) if (s) s.mermi = s.sarjorKapasite;
        AnindaSec(birincil < silahlar.Length && silahlar[birincil] ? birincil : 1);
    }

    /// <summary>Geçiş animasyonu olmadan anında değiştir (raunt başı).</summary>
    public void AnindaSec(int i)
    {
        StopAllCoroutines(); Degistiriyor = false; bekleyen = -1;
        for (int k = 0; k < silahlar.Length; k++) if (silahlar[k]) { silahlar[k].indirme = 0; silahlar[k].gameObject.SetActive(k == i); }
        aktif = i; if (OyunMenu.Ornek) OyunMenu.Ornek.silah = silahlar[i];
        if (silahlar[i]) silahlar[i].Cek();
    }

    int SonrakiSahip(int yon)
    {
        int n = silahlar.Length;
        for (int k = 1; k <= n; k++) { int i = ((aktif + yon * k) % n + n) % n; if (Sahip(i) && silahlar[i]) return i; }
        return aktif;
    }
    public bool Degistiriyor { get; private set; }
    int bekleyen = -1;

    void Start()
    {
        for (int i = 0; i < silahlar.Length; i++) if (silahlar[i]) silahlar[i].gameObject.SetActive(i == aktif);
        if (Aktif) { Aktif.Cek(); StartCoroutine(Kaldir(Aktif)); }
    }

    public void Sec(int i)
    {
        if (i < 0 || i >= silahlar.Length || silahlar[i] == null || !Sahip(i)) return;
        if (Degistiriyor) { bekleyen = i; return; }
        if (i == aktif) return;
        StartCoroutine(Degistir(i));
    }

    IEnumerator Degistir(int i)
    {
        Degistiriyor = true;
        var eski = silahlar[aktif]; eski.enabled = false;           // inerken ateş/şarjör yok
        for (float t = 0; t < indirmeSure; t += Time.deltaTime) { eski.indirme = t / indirmeSure; eski.Uygula(); yield return null; }
        eski.indirme = 0; eski.enabled = true; eski.gameObject.SetActive(false);
        aktif = i; var yeni = silahlar[aktif];
        yeni.indirme = 1f; yeni.gameObject.SetActive(true); yeni.Cek();
        if (OyunMenu.Ornek) OyunMenu.Ornek.silah = yeni;
        yield return Kaldir(yeni);
        Degistiriyor = false;
        if (bekleyen >= 0) { int b = bekleyen; bekleyen = -1; Sec(b); }
    }

    IEnumerator Kaldir(HazirSilah s)
    {
        for (float t = 0; t < kaldirmaSure; t += Time.deltaTime) { s.indirme = 1f - t / kaldirmaSure; yield return null; }
        s.indirme = 0;
    }

    void Update()
    {
        if (OyunMenu.Acik || BodycamKontrol.Duraklatildi) return;
        var k = Keyboard.current; var m = Mouse.current;
        if (k != null)
        {
            if (k.digit1Key.wasPressedThisFrame) Sec(0);
            if (k.digit2Key.wasPressedThisFrame) Sec(1);
            if (k.digit3Key.wasPressedThisFrame) Sec(2);
            if (k.digit4Key.wasPressedThisFrame) Sec(3);
            if (k.digit5Key.wasPressedThisFrame) Sec(4);
            if (k.digit6Key.wasPressedThisFrame && silahlar.Length > 5 && Sahip(5)) Sec(5);
            if (k.digit7Key.wasPressedThisFrame && silahlar.Length > 6 && Sahip(6)) Sec(6);
        }
        if (m != null)
        {
            float t = m.scroll.ReadValue().y;
            if (t > 0.1f) Sec(SonrakiSahip(1)); else if (t < -0.1f) Sec(SonrakiSahip(-1));
        }
    }
}
