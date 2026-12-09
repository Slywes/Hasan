using UnityEngine;

/// <summary>
/// Ölen düşmanın üstünden mermi alma: cesede bakıp F basılı tut (1,2 sn, yeleğini ararsın) → elindeki silaha uygun şarjörler eklenir
/// (tüfek/AK: 1-2 şarjör; tabanca: 1; pompalı: 4-8 fişek). Her cesette bir kez. Asker.Ol ekler (düşman takımı).
/// </summary>
public class CesetMermi : MonoBehaviour, IEtkilesim
{
    bool alindi; Asker a;

    void Awake() { a = GetComponent<Asker>(); }
    void OnEnable() => Etkilesim.Ekle(this);
    void OnDisable() => Etkilesim.Cikar(this);

    public bool Uygun(Transform oyuncu, int takim) => !alindi && a && a.Olu && !a.Yarali && AktifSilah() && AktifSilah().yedek >= 0;
    public string Ipucu => Dil.D("Üstünü ara · mermi al", "Search body · take ammo");
    public float Sure => 1.2f;
    public Vector3 Konum => a && a.Gogus ? a.Gogus.position : transform.position + Vector3.up * 0.3f;
    public float Menzil => 1.7f;
    public void Iptal() { }
    public void Ilerle(float oran) { }

    static HazirSilah AktifSilah() { var y = FindFirstObjectByType<SilahYonetici>(); return y ? y.Aktif : null; }

    public void Tamam(Transform oyuncu)
    {
        var s = AktifSilah(); if (!s || alindi) return;
        alindi = true;
        int adet = s.sacma > 1 ? Random.Range(4, 9) : s.sarjorKapasite <= 17 ? s.sarjorKapasite : s.sarjorKapasite * Random.Range(1, 3);
        s.MermiEkle(adet);
        if (OyunSes.Ornek && OyunSes.Ornek.sarjor) OyunSes.Ornek.Cal3B(OyunSes.Ornek.sarjor, Konum, 0.6f);
        if (VantaHUD.Ornek) VantaHUD.Ipucu("", Dil.D($"+{adet} mermi", $"+{adet} rounds"), 2f);
        Etkilesim.Cikar(this);
    }
}
