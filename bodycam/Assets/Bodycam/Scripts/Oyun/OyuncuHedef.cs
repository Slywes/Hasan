using UnityEngine;

// Oyuncu, botların hedefi: takımı, nişan noktası (göğüs), vuruşu OyuncuCan'a iletir.
public class OyuncuHedef : MonoBehaviour, IVurulabilir
{
    public static OyuncuHedef Ornek;
    public int takim;
    public Transform NisanNoktasi { get; private set; }
    OyuncuCan can;
    public bool Olu => can && can.olu;
    public int Takim => takim;

    void Awake()
    {
        Ornek = this; can = GetComponent<OyuncuCan>();
        var n = new GameObject("NisanNoktasi").transform; n.SetParent(transform, false); n.localPosition = new Vector3(0, 1.25f, 0); NisanNoktasi = n;
    }

    public void Vur(float hasar, Vector3 nokta, Vector3 yon, int vuranTakim)
    {
        if (vuranTakim == takim || !can) return;
        if (BodycamEfekt.Ornek) BodycamEfekt.Ornek.Vurus(nokta, -yon);
        can.Hasar(hasar, nokta - yon * 5f);
    }
}
