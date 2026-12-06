using UnityEngine;

/// <summary>
/// Pier 9 canlı ekranları: güvenlik kameraları (CCTV) ve dron görüntüsü gerçek oyun kameralarından RenderTexture'a çizilir.
/// Kameralar kapalı durur; burada sırayla, saniyede <see cref="fps"/> kare elle çizilir (HDRP'de her kameranın her karede çizilmesi pahalı).
/// Dron kamerası yavaşça döner (gözetleme taraması), CCTV kameraları hafifçe sağa-sola tarar.
/// </summary>
public class CanliEkran : MonoBehaviour
{
    public Camera[] kameralar = new Camera[0];
    public float fps = 8f;
    public Transform dron; public Vector3 dronMerkez; public float dronYaricap = 4f, dronHiz = 6f;
    public float taramaAci = 18f, taramaHiz = 0.25f;

    Quaternion[] ilkYon; float sayac; int sira;

    void Start()
    {
        ilkYon = new Quaternion[kameralar.Length];
        for (int i = 0; i < kameralar.Length; i++) if (kameralar[i]) { kameralar[i].enabled = false; ilkYon[i] = kameralar[i].transform.rotation; }
    }

    void Update()
    {
        float t = Time.time;
        for (int i = 0; i < kameralar.Length; i++)
        {
            var k = kameralar[i]; if (!k || k.transform == dron) continue;
            k.transform.rotation = ilkYon[i] * Quaternion.Euler(0, Mathf.Sin(t * taramaHiz + i * 1.7f) * taramaAci, 0);
        }
        if (dron)
        {
            float a = t * dronHiz * Mathf.Deg2Rad;
            dron.position = dronMerkez + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * dronYaricap;
            dron.rotation = Quaternion.LookRotation((dronMerkez + Vector3.down * 7f) - dron.position);
        }
        if (kameralar.Length == 0) return;
        sayac += Time.deltaTime * fps * kameralar.Length;
        while (sayac >= 1f) { sayac -= 1f; sira = (sira + 1) % kameralar.Length; if (kameralar[sira]) kameralar[sira].Render(); }
    }
}
