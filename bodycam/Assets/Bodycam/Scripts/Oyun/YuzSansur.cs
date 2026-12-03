using System.Collections.Generic;
using UnityEngine;

// Yayınlanan bodycam görüntüsü gibi: ekranda görünen bütün askerlerin yüzü mozaikle örtülür (en yakın 8 yüz).
// Yüz bir duvarın arkasındaysa sansür kalkar; ölü askerlerin yüzü de örtülür.
// Polis baskınında (BaskinGorevi sahnede) sansür yok: yüz mimikleri oyunun parçası.
public class YuzSansur : MonoBehaviour
{
    public Camera kam;
    public static bool Kapali;                    // dışarıdan da kapatılabilir
    const int YUVA = 8;
    readonly List<(float d, Vector3 p)> adaylar = new List<(float, Vector3)>();
    bool temizlendi;

    void LateUpdate()
    {
        if (!kam) kam = Camera.main; if (!kam) return;
        if (Kapali || BaskinGorevi.Ornek)
        {   // bütün yuvaları bir kez boşalt
            if (!temizlendi) { for (int i = 0; i < YUVA; i++) BodycamSansur.Ayarla(i, kam, Vector3.zero, 0.11f, false); temizlendi = true; }
            return;
        }
        temizlendi = false;
        adaylar.Clear();
        var k = kam.transform.position;
        foreach (var a in FindObjectsByType<Asker>(FindObjectsSortMode.None))
        {
            if (!a.gameObject.activeInHierarchy || !a.Kafa) continue;
            var yuz = a.Kafa.position + a.Kafa.up * 0.05f;
            var v = kam.WorldToViewportPoint(yuz);
            if (v.z <= 0.05f || v.x < -0.1f || v.x > 1.1f || v.y < -0.1f || v.y > 1.1f || v.z > 70f) continue;
            if (Physics.Linecast(k, yuz, out var h, ~0, QueryTriggerInteraction.Ignore) && !h.collider.transform.IsChildOf(a.transform)) continue;
            adaylar.Add((v.z, yuz));
        }
        adaylar.Sort((x, y) => x.d.CompareTo(y.d));
        for (int i = 0; i < YUVA; i++)
            BodycamSansur.Ayarla(i, kam, i < adaylar.Count ? adaylar[i].p : Vector3.zero, 0.11f, i < adaylar.Count);   // yüz yarıçapı ~11 cm
    }
}
