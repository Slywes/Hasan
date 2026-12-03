using UnityEngine;

// Boş kovan: yere düşünce yüzeye göre çınlar (betonda parlak, metalde tiz, ahşapta tok, toprakta neredeyse sessiz); ilk iki sekme duyulur.
public class KovanSes : MonoBehaviour
{
    public AudioClip[] sesler;
    int sekme; float sonT = -1;

    void OnCollisionEnter(Collision c)
    {
        if (sekme >= 2 || Time.time - sonT < 0.06f || c.relativeVelocity.magnitude < 0.6f) return;
        if (c.collider.GetComponentInParent<OyuncuHedef>() || c.collider.GetComponentInParent<HazirSilah>()) return;
        sonT = Time.time; sekme++;
        if (sesler == null || sesler.Length == 0) return;
        var m = Yuzey.Bul(c.collider);
        float ses = sekme == 1 ? 0.45f : 0.22f, perde = Random.Range(0.94f, 1.08f), kesim = 0f;
        switch (m)
        {
            case Malzeme.Metal: perde *= 1.25f; ses *= 1.1f; break;
            case Malzeme.Ahsap: case Malzeme.Karton: perde *= 0.8f; kesim = 2200f; ses *= 0.75f; break;
            case Malzeme.Toprak: perde *= 0.7f; kesim = 900f; ses *= 0.3f; break;
            case Malzeme.Et: return;
        }
        VurusSes.Havuz3B(sesler[Random.Range(0, sesler.Length)], transform.position, ses, perde, 0.6f, 10f, kesim);
    }
}
