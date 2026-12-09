using UnityEngine;

// Garajdaki sigorta panosu (baskın oynanış seçeneği): F basılı tutulunca evin elektriği kesilir.
// Bütün iç lambalar, TV ve floresan söner; ev karanlığa gömülür — gece görüşü takımın avantajı olur.
// İçerideki şüpheliler kesintiyi fark eder (alarm), siviller paniğe kapılabilir. Bir kez kesilir.
public class SigortaPanosu : MonoBehaviour, IEtkilesim
{
    public Light[] isiklar;
    public Renderer[] isiyanlar; public Material sonukMalzeme;
    public bool Kesik { get; private set; }

    void OnEnable() => Etkilesim.Ekle(this);
    void OnDisable() => Etkilesim.Cikar(this);

    public bool Uygun(Transform oyuncu, int takim) => !Kesik && takim == 0;
    public string Ipucu => "Sigortayı kapat · evin elektriğini kes";
    public float Sure => 1.2f;
    public Vector3 Konum => transform.position;
    public float Menzil => 1.8f;
    public void Iptal() { }
    public void Ilerle(float oran) { }

    public void Tamam(Transform oyuncu)
    {
        Kesik = true;
        foreach (var l in isiklar)
        {
            if (!l) continue;
            var t = l.GetComponent<FloresanTitreme>(); if (t) t.enabled = false;
            l.enabled = false;
        }
        if (sonukMalzeme) foreach (var r in isiyanlar) if (r) r.sharedMaterial = sonukMalzeme;
        foreach (var f in FindObjectsByType<FloresanTitreme>(FindObjectsSortMode.None)) if (f.tup && System.Array.IndexOf(isiyanlar, f.tup) >= 0) f.enabled = false;
        var s = OyunSes.Ornek;
        if (s) { s.Cal3B(s.kapiKapan ? s.kapiKapan : s.dusme, transform.position, 0.8f, 0.6f, 2f, 25f); OyunSes.SilahSesiYay(transform.position); if (s.merkezCevap) s.Cal(s.merkezCevap, 0.5f); }
        if (OyunArayuz.Ornek) OyunArayuz.Ornek.Mesaj("ELEKTRİK KESİLDİ · EV KARANLIKTA", 2.5f);
        if (BaskinGorevi.Ornek) BaskinGorevi.Ornek.GorevSesi("sigorta");
    }
}
