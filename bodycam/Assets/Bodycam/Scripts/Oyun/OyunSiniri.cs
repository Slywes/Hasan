using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Oynanabilir alan sınırı (hikâye bölümleri): kurucu görünmez duvarları ayrıca koyar; bu bileşen son çare:
/// oyuncu sınır kutusunun dışına çıkarsa ya da zeminin altına düşerse (duvar arası sıkışma, çarpışmasız köşe) yarım saniyede bir
/// kaydedilen son güvenli noktaya (NavMesh üstü, yere basarken) geri alınır. Ekran kısa kararır.
/// </summary>
public class OyunSiniri : MonoBehaviour
{
    public Bounds alan = new Bounds(Vector3.zero, Vector3.one * 1000f);
    public float dusmeY = -25f;
    CharacterController cc; Vector3 guvenli; float kayitT, karartT;

    void Start()
    {
        var k = FindFirstObjectByType<BodycamKontrol>(); cc = k ? k.GetComponent<CharacterController>() : null;
        if (cc) guvenli = cc.transform.position;
    }

    void Update()
    {
        if (!cc || !cc.enabled) return;
        var p = cc.transform.position;
        bool disari = !alan.Contains(p) || p.y < dusmeY;
        if (disari)
        {
            cc.enabled = false; cc.transform.position = guvenli + Vector3.up * 0.1f; cc.enabled = true;
            karartT = 0.6f; Debug.Log($"[SINIR] oyuncu alan dışına çıktı ({p:F1}) → {guvenli:F1}");
            return;
        }
        kayitT -= Time.deltaTime;
        if (kayitT <= 0f && cc.isGrounded)
        {
            kayitT = 0.5f;
            if (NavMesh.SamplePosition(p, out var h, 1.2f, NavMesh.AllAreas)) guvenli = new Vector3(h.position.x, Mathf.Max(h.position.y, p.y), h.position.z);
        }
        karartT -= Time.unscaledDeltaTime;
    }

    void OnGUI()
    {
        if (karartT <= 0f) return;
        GUI.depth = -40; VantaEkran.Siyah(Mathf.Clamp01(karartT / 0.6f));
    }
}
