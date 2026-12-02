using UnityEngine;
using UnityEngine.InputSystem;

// Silah değiştirme: 1 tüfek, 2 tabanca, 3 pompalı, 4 AK, 5 bıçak · fare tekerleği ile sırayla.
// Değiştirirken eski silah iner, yenisi çekme animasyonuyla gelir.
public class SilahYonetici : MonoBehaviour
{
    public HazirSilah[] silahlar;
    public int aktif;
    public HazirSilah Aktif => silahlar != null && silahlar.Length > 0 ? silahlar[aktif] : null;
    float gecis;

    void Start()
    {
        for (int i = 0; i < silahlar.Length; i++) if (silahlar[i]) silahlar[i].gameObject.SetActive(i == aktif);
        if (Aktif) Aktif.Cek();
    }

    public void Sec(int i)
    {
        if (i < 0 || i >= silahlar.Length || i == aktif || silahlar[i] == null || gecis > 0) return;
        silahlar[aktif].gameObject.SetActive(false);
        aktif = i; silahlar[aktif].gameObject.SetActive(true); silahlar[aktif].Cek();
        gecis = 0.35f;
        if (OyunMenu.Ornek) OyunMenu.Ornek.silah = Aktif;
    }

    void Update()
    {
        gecis -= Time.deltaTime;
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
