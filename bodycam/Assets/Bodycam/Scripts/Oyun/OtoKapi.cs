using UnityEngine;

// Polis yaklaşınca kapıyı omzuyla iter: kanat yaylanarak açılır, gıcırtı + çarpma sesi, hafif sarsıntı.
public class OtoKapi : MonoBehaviour
{
    public Transform oyuncu;
    public float kapali = 270f, acik = -98f, mesafe = 1.25f;
    float t = -1;

    void Start() { transform.rotation = Quaternion.Euler(0, kapali, 0); }

    void Update()
    {
        if (t < 0 && oyuncu && Vector3.Distance(new Vector3(oyuncu.position.x, transform.position.y, oyuncu.position.z), transform.position) < mesafe)
        {
            t = 0;
            if (OyunSes.Ornek) OyunSes.Ornek.Cal3B(OyunSes.Ornek.kapi, transform.position, 0.9f);
            var k = oyuncu.GetComponent<BodycamKontrol>(); if (k) k.Sars(0.8f);
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;   // açılırken polisi itmesin
        }
        if (t >= 0)
        {
            t += Time.deltaTime; float u = t / 0.9f, ac = 1f - Mathf.Exp(-u * 4f) * Mathf.Cos(u * 5f);
            transform.rotation = Quaternion.Euler(0, kapali + acik * Mathf.Clamp(ac, 0, 1.06f), 0);
            if (t > 2f) { foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = true; enabled = false; }
        }
    }
}
