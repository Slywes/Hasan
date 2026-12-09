using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Prolog P-5: helikoptere son 50 m'de patlama — kesme yok, oyuncunun gözünden:
///  1) patlama sesi + beyaz parlama, kamera savrulur, zaman ağırlaşır (≈1,5 sn ağır çekim)
///  2) Deniz yere düşer: yüzüstü, kalkamaz (yalnız sürünür); kulak çınlaması, sesler çok boğuk, görüş kararıp açılır (bilinç dalgaları)
///  3) <see cref="sure"/> sn sonra (ya da sürünerek hedefe varınca) <see cref="bitince"/> → Marcus'un dönüşü sinematiği
/// Tetik: oyuncu <see cref="yaricap"/> içine girince (bir kez).
/// </summary>
public class PrologPatlama : MonoBehaviour
{
    public float yaricap = 5f, sure = 14f;
    public Vector3 hedef;   // helikopter (PrologAkisKur atar)
    public AudioClip patlamaSesi;
    public UnityEvent bitince;
    Transform oyuncu; BodycamKontrol kontrol; float t = -1f; AudioSource cinlama; Texture2D beyaz;

    void Start()
    {
        kontrol = FindFirstObjectByType<BodycamKontrol>(); if (kontrol) oyuncu = kontrol.transform; beyaz = Texture2D.whiteTexture;
        // kulak çınlaması: 3,9 kHz + hafif vuruşlu 4,2 kHz, yavaş sönen
        int sr = 44100, n = sr * 9; var d = new float[n];
        for (int i = 0; i < n; i++) { float x = i / (float)sr; d[i] = (Mathf.Sin(2 * Mathf.PI * 3900 * x) * 0.6f + Mathf.Sin(2 * Mathf.PI * 4210 * x) * 0.25f) * Mathf.Exp(-x * 0.32f) * Mathf.Min(1f, x * 20f) * 0.35f; }
        var c = AudioClip.Create("KulakCinlamasi", n, 1, sr, false); c.SetData(d, 0);
        cinlama = gameObject.AddComponent<AudioSource>(); cinlama.clip = c; cinlama.spatialBlend = 0; cinlama.playOnAwake = false; cinlama.bypassListenerEffects = true;
    }

    void Update()
    {
        if (!oyuncu) return;
        if (t < 0f)
        {
            var d = oyuncu.position - transform.position; d.y = 0;
            // yarıçap içine girince; ya da oyuncu patlama noktasını geçip helikoptere (hedef) patlamadan daha yakınsa (yoldan sapınca hiç tetiklenmiyordu)
            bool gecti = hedef != Vector3.zero && Vector3.Distance(oyuncu.position, hedef) < Vector3.Distance(transform.position, hedef) - 2f;
            if (d.magnitude > yaricap && !gecti) return;
            t = 0f; Patla();
        }
        t += Time.unscaledDeltaTime;
        // zaman: 0,1–1,6 sn arası ağır çekim, sonra normale yumuşak dönüş
        Time.timeScale = t < 0.1f ? 1f : t < 1.6f ? 0.3f : Mathf.Min(1f, 0.3f + (t - 1.6f) * 0.7f);
        Time.fixedDeltaTime = 0.02f * Time.timeScale;
        // sağırlık: hemen tam, 10 sn'de kısmen açılır
        KumFirtinasi.EkBogulma = Mathf.Clamp01(1f - Mathf.Max(0f, t - 2f) / 14f);
        if (t >= sure && t - Time.unscaledDeltaTime < sure) { BodycamKontrol.KalkmaKilidi = false; KumFirtinasi.EkBogulma = 0f; bitince?.Invoke(); enabled = false; Time.timeScale = 1f; Time.fixedDeltaTime = 0.02f; }
    }

    void Patla()
    {
        if (PrologMuzik.Ornek) PrologMuzik.Ornek.Sustur();   // patlama: müzik anında kesilir, yalnız çınlama
        var s = OyunSes.Ornek;
        var ses = patlamaSesi ? patlamaSesi : (s ? s.patlama : null);
        if (ses) AudioSource.PlayClipAtPoint(ses, transform.position + Vector3.up, 1f);
        if (s) s.OrtamBastir(1f);
        if (kontrol) { kontrol.Sars(14f); kontrol.Tepme(-12f, Random.Range(-8f, 8f), 0.6f, 0.2f); kontrol.ZorlaYuzustu(); }
        BodycamKontrol.KalkmaKilidi = true;
        cinlama.Play();
    }

    void OnGUI()
    {
        if (t < 0f || Event.current.type != EventType.Repaint) return;
        // beyaz parlama → kararma dalgaları (bilinç gidip gelir) → kenarlar koyu kırmızı
        float flas = Mathf.Clamp01(1f - t / 0.9f);
        float dalga = t < 1f ? 0f : Mathf.Clamp01(0.55f + 0.45f * Mathf.Sin(t * 1.3f)) * Mathf.Clamp01(1.2f - t / sure);
        GUI.color = new Color(1f, 0.97f, 0.9f, flas); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), beyaz);
        GUI.color = new Color(0.05f, 0.02f, 0.01f, dalga * 0.75f); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), beyaz);
        float k = Screen.height * (0.18f + 0.1f * dalga);
        GUI.color = new Color(0.25f, 0.02f, 0.0f, 0.55f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, k), beyaz); GUI.DrawTexture(new Rect(0, Screen.height - k, Screen.width, k), beyaz);
        GUI.DrawTexture(new Rect(0, 0, k * 0.8f, Screen.height), beyaz); GUI.DrawTexture(new Rect(Screen.width - k * 0.8f, 0, k * 0.8f, Screen.height), beyaz);
        GUI.color = Color.white;
    }

    void OnDisable() { if (t >= 0f) { Time.timeScale = 1f; Time.fixedDeltaTime = 0.02f; } }
}
