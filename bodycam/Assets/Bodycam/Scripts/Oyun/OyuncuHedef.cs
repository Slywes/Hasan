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
        // isabet yüksekliğine göre uzuv: kafa (kask: ×2,2; tüfekle yine ölümcül) · bacak (×0,65, topallatır) · gövde (ağır isabet kanatır)
        float y = nokta.y - transform.position.y;
        if (y > 1.5f) hasar *= 2.2f;
        else if (y < 0.85f) { hasar *= 0.65f; can.BacakYarasi = Mathf.Max(can.BacakYarasi, 6f); }
        else if (hasar >= 18f) can.KanamaBaslat(hasar);
        can.Hasar(hasar, nokta - yon * 5f);
    }
}
