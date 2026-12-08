using UnityEngine;

/// <summary>
/// Görüş açısı hissi: nişan alırken hafif yakınlaşma (demir nişangâh/holografik ~1,15×, dürbünlü keskin ~2,2×),
/// koşarken açı biraz genişler (hız hissi).
/// Temel açı menüdeki "fov" ayarından okunur; BodycamKontrol ekler. Gece görüşü takılıyken devre dışı (o kendi açısını yönetir).
/// </summary>
[DefaultExecutionOrder(200)]
public class KameraFov : MonoBehaviour
{
    public float nisanCarpan = 0.87f, durbunCarpan = 0.45f, kosuEk = 4f;
    Camera kam; BodycamKontrol k; SilahYonetici y; float temel, oran = 1f, ek, okumaT;

    void Start()
    {
        kam = GetComponentInChildren<Camera>(); k = GetComponent<BodycamKontrol>();
        if (!kam) { enabled = false; return; }
        temel = PlayerPrefs.GetFloat("fov", kam.fieldOfView);
    }

    void LateUpdate()
    {
        if (!kam || Time.timeScale < 0.01f || GeceGorus.Gorunur) return;   // gece görüşü takılıyken açıyı o yönetir
        if ((okumaT -= Time.unscaledDeltaTime) < 0f) { okumaT = 0.5f; temel = PlayerPrefs.GetFloat("fov", temel); if (!y) y = FindFirstObjectByType<SilahYonetici>(); }
        var s = y ? y.Aktif : null;
        float n = s ? Mathf.SmoothStep(0f, 1f, s.NisanOran) : 0f;
        float hedefOran = Mathf.Lerp(1f, s && Balistik.TipBul(s) == Balistik.Tip.Keskin ? durbunCarpan : nisanCarpan, n);
        oran = Mathf.Lerp(oran, hedefOran, 1f - Mathf.Exp(-Time.deltaTime * 14f));
        float hedefEk = k ? k.KosuOran * kosuEk * (1f - n) : 0f;
        ek = Mathf.Lerp(ek, hedefEk, 1f - Mathf.Exp(-Time.deltaTime * 5f));
        kam.fieldOfView = Mathf.Clamp(temel * oran + ek, 15f, 100f);
    }
}
