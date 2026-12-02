using UnityEngine;

// Bıçakta tek el: animasyon sonrası sol kol kemiklerini küçültüp görünmez yapar.
public class KolGizle : MonoBehaviour
{
    public Transform[] kemikler;
    void LateUpdate() { Uygula(); }
    public void Uygula() { if (kemikler != null) foreach (var k in kemikler) if (k) k.localScale = Vector3.one * 0.0001f; }
}
