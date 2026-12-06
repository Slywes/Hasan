using System.Collections.Generic;
using UnityEngine;

// Vuruş hissi ses bankası: Ses/Gercek/Resources/VurusSes altındaki kısa kayıtlar (Araclar/vurus_sesler.py üretir).
// Çalışma anında ada göre yüklenir ("et" → et_0, et_1 ...). Sahneye bağlantı gerekmez; her kipte (TDM, raunt, baskın) çalışır.
// Fizik çarpışma sesleri için küçük bir 3B kaynak havuzu (sürekli GameObject açıp kapamamak için).
public static class VurusSes
{
    static readonly Dictionary<string, AudioClip[]> onbellek = new Dictionary<string, AudioClip[]>();

    /// <summary>"onek" tek dosya ya da onek_0, onek_1 ... dizisi.</summary>
    public static AudioClip[] Dizi(string onek)
    {
        if (onbellek.TryGetValue(onek, out var d)) return d;
        var liste = new List<AudioClip>();
        var tek = Resources.Load<AudioClip>("VurusSes/" + onek); if (tek) liste.Add(tek);
        for (int i = 0; i < 12; i++) { var c = Resources.Load<AudioClip>($"VurusSes/{onek}_{i}"); if (c) liste.Add(c); else break; }
        d = liste.ToArray(); onbellek[onek] = d; return d;
    }

    public static AudioClip Rastgele(string onek) { var d = Dizi(onek); return d.Length > 0 ? d[Random.Range(0, d.Length)] : null; }

    // ---- 3B havuz (çarpışma, kovan): en çok 16 eş zamanlı ses; en eskisi kesilir ----
    static AudioSource[] havuz; static int havuzI; static Transform havuzKok;
    public static AudioSource Havuz3B(AudioClip c, Vector3 p, float ses, float perde, float yakin = 1f, float uzak = 22f, float alcakGecis = 0f)
    {
        if (!c || ses <= 0.01f || !Application.isPlaying) return null;
        if (havuz == null || !havuzKok)
        {
            havuzKok = new GameObject("VurusSesHavuzu").transform; Object.DontDestroyOnLoad(havuzKok.gameObject);
            havuz = new AudioSource[16];
            for (int i = 0; i < havuz.Length; i++)
            {
                var g = new GameObject("k" + i); g.transform.SetParent(havuzKok, false);
                var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 1; a.rolloffMode = AudioRolloffMode.Logarithmic; a.dopplerLevel = 0;
                g.AddComponent<AudioLowPassFilter>().cutoffFrequency = 22000f;
                havuz[i] = a;
            }
        }
        var k = havuz[havuzI = (havuzI + 1) % havuz.Length];
        k.transform.position = p; k.clip = c; k.volume = ses; k.pitch = perde; k.minDistance = yakin; k.maxDistance = uzak;
        // duvar arkası boğukluk + istenen alçak geçiren (toprağa düşen kovan vb.)
        var lp = k.GetComponent<AudioLowPassFilter>(); float kesim = alcakGecis > 0 ? alcakGecis : 22000f;
        var kam = Camera.main;
        if (kam)
        {
            var dn = kam.transform.position; var fark = dn - p; float m = fark.magnitude;
            if (m > 1.5f && Physics.Raycast(p + fark / m * 0.3f, fark / m, out var h, m - 0.7f, ~0, QueryTriggerInteraction.Ignore) && !h.rigidbody && h.collider.GetComponentInParent<IVurulabilir>() == null)
            { kesim = Mathf.Min(kesim, 1400f); k.volume *= 0.7f; }
        }
        lp.cutoffFrequency = kesim;
        k.Play();
        VideoKayit.Olay("3B", c, ses, perde, p);
        return k;
    }
}
