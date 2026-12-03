using UnityEngine;

// Delil: şüphelinin düşürdüğü silah ya da haritadaki kanıt (telefon, para, defter). F ile toplanır, karneye yazılır.
public class Delil : MonoBehaviour, IEtkilesim
{
    public string ad = "Silah";
    void OnEnable() => Etkilesim.Ekle(this);
    void OnDisable() => Etkilesim.Cikar(this);
    public bool Uygun(Transform oyuncu, int takim) => takim == 0 && GorevKarne.Aktif;
    public string Ipucu => $"Delili topla · {ad}";
    public float Sure => 0.6f;
    public Vector3 Konum { get { var r = GetComponentInChildren<Renderer>(); return r ? r.bounds.center : transform.position; } }
    public float Menzil => 1.6f;
    public void Tamam(Transform oyuncu)
    {
        BaskinGorevi.sonDelilAdi = ad; GorevKarne.Delil();
        if (OyunSes.Ornek) OyunSes.Ornek.Cal(OyunSes.Ornek.sarjor, 0.5f);
        if (OyunArayuz.Ornek) OyunArayuz.Ornek.Mesaj($"DELİL TOPLANDI · {ad.ToUpperInvariant()}", 1.8f);
        Destroy(gameObject);
    }
    public void Iptal() { }
    public void Ilerle(float oran) { }
}
