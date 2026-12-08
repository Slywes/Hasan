using UnityEngine;

/// <summary>
/// Düşük can ses hissi: can %35'in altına inince kulakta kalp atışı (can azaldıkça hızlanır ve güçlenir), dünya boğuklaşır
/// (dinleyicideki alçak geçirgen süzgeç; hikâye replikleri ve telsiz bypassListenerEffects ile etkilenmez) ve hafif nefes ağırlaşması.
/// Can geri dolunca birkaç saniyede normale döner. Oyuncuya OyuncuCan.Start ekler.
/// </summary>
public class DusukCanSes : MonoBehaviour
{
    const float ESIK = 35f;
    /// <summary>Dinleyici süzgecine önerilen kesim (Hz); kum fırtınası sahnesinde KumFirtinasi kendi boğulmasıyla en düşüğünü alır.</summary>
    public static float Kesim = 22000f;
    OyuncuCan can; AudioSource kalp; AudioLowPassFilter suzgec; AudioClip vurus; float faz, etki;

    void Start()
    {
        can = GetComponent<OyuncuCan>();
        vurus = KalpSesi();
        kalp = gameObject.AddComponent<AudioSource>(); kalp.spatialBlend = 0f; kalp.playOnAwake = false; kalp.bypassListenerEffects = true; kalp.bypassReverbZones = true; kalp.priority = 10;
        var dinleyici = FindFirstObjectByType<AudioListener>();
        if (dinleyici) { suzgec = dinleyici.GetComponent<AudioLowPassFilter>() ?? dinleyici.gameObject.AddComponent<AudioLowPassFilter>(); suzgec.cutoffFrequency = 22000f; suzgec.lowpassResonanceQ = 1f; }
    }

    /// <summary>"Lub-dub": iki kısa, pes darbe (40-60 Hz gövde + hafif tık), yapay üretilir.</summary>
    static AudioClip KalpSesi()
    {
        int sr = 44100, n = (int)(sr * 0.55f); var d = new float[n];
        void Darbe(float bas, float frek, float guc)
        {
            int b = (int)(bas * sr);
            for (int i = 0; i < (int)(0.16f * sr) && b + i < n; i++)
            {
                float t = i / (float)sr, zarf = Mathf.Exp(-t * 28f) * (1f - Mathf.Exp(-t * 600f));
                d[b + i] += guc * zarf * (Mathf.Sin(2 * Mathf.PI * frek * t * (1f - t * 1.2f)) + 0.25f * Mathf.Sin(2 * Mathf.PI * frek * 2.1f * t));
            }
        }
        Darbe(0f, 52f, 0.9f); Darbe(0.24f, 44f, 0.65f);
        var c = AudioClip.Create("KalpAtisi", n, 1, sr, false); c.SetData(d, 0); return c;
    }

    void Update()
    {
        if (!can) return;
        float hedef = can.olu ? 0f : Mathf.Clamp01((ESIK - can.can) / ESIK);              // 0: sağlıklı · 1: ölüm eşiği
        etki = Mathf.MoveTowards(etki, hedef, Time.deltaTime * (hedef > etki ? 1.5f : 0.25f));   // çabuk gelir, yavaş geçer
        Kesim = etki <= 0.001f ? 22000f : Mathf.Lerp(5200f, 900f, etki);
        if (suzgec && !KumFirtinasi.Var) suzgec.cutoffFrequency = Kesim;
        if (etki <= 0.01f) { faz = 0.9f; return; }
        faz += Time.deltaTime * Mathf.Lerp(82f, 145f, etki) / 60f;                          // nabız: 82 → 145
        if (faz >= 1f) { faz -= 1f; kalp.PlayOneShot(vurus, Mathf.Lerp(0.25f, 0.85f, etki) * PlayerPrefs.GetFloat("ses_efekt", 1f)); }
    }

    void OnDisable() { Kesim = 22000f; if (suzgec && !KumFirtinasi.Var) suzgec.cutoffFrequency = 22000f; }
}
