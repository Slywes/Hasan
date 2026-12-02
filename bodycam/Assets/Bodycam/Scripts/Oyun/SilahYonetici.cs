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
    public bool Degistiriyor { get; private set; }
    int bekleyen = -1;

    void Start()
    {
        for (int i = 0; i < silahlar.Length; i++) if (silahlar[i]) silahlar[i].gameObject.SetActive(i == aktif);
        if (Aktif) { Aktif.Cek(); StartCoroutine(Kaldir(Aktif)); }
    }

    public void Sec(int i)
    {
        if (i < 0 || i >= silahlar.Length || silahlar[i] == null) return;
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
        }
        if (m != null)
        {
            float t = m.scroll.ReadValue().y;
            if (t > 0.1f) Sec((aktif + 1) % silahlar.Length); else if (t < -0.1f) Sec((aktif + silahlar.Length - 1) % silahlar.Length);
        }
    }
}
