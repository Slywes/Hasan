using UnityEngine;

// Gece haritası işareti: sahnede bulunursa gece görüş gözlüğü takılı gelir (N ile açılır) — takım maçı / diğer bodycam modları için.
// Baskın görevinde gerek yok (BaskinGorevi.gece). İstenirse oyun gözlük gözde başlar.
public class GeceHaritasi : MonoBehaviour
{
    public bool baslangictaAcik;
    [Range(0.7f, 1.3f)] public float kazanc = 1f;   // harita kalibrasyonu: gözlük bu haritada fazla parlak/karanlıksa
    void Awake() { GeceGorus.Takili = true; }
}
