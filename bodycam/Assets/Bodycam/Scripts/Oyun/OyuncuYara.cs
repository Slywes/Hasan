using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Oyuncunun vurulma ve yaralanma hissi:
//  • isabet anı: kulaklar tıkanır (dinleyicide alçak geçiren süzgeç), görüntü kısa bulanır ve kararır, renk kaçar, kromatik sapma
//  • can azaldıkça: kalp atışı (hızlanır), ağır nefes, renk solar; ağır yarada topallama (yavaşlama + adımda çökme) ve nişan titremesi
//  • patlama yakınında sağırlık (Patlayici çağırır)
public class OyuncuYara : MonoBehaviour
{
    public static OyuncuYara Ornek;
    OyuncuCan can; BodycamKontrol kontrol;
    float darbe, sagirlik, kalpT;
    float temelYuruyus = -1, temelKosu = -1;
    AudioLowPassFilter kulakSuzgec; AudioSource kalpKaynak;
    Volume hacim; ColorAdjustments renk; ChromaticAberration kroma; DepthOfField odak; VolumeProfile profil;

    /// <summary>0..1: ağır yara düzeyi (can 60'ın altında başlar, 15'te tam).</summary>
    public float Yara => can && !can.olu ? Mathf.Clamp01((60f - can.can) / 45f) : 0f;
    /// <summary>Nişan titremesi (derece): ağır yara + taze darbe.</summary>
    public static float Titreme => Ornek && !BodycamKontrol.FPSProfil ? Ornek.Yara * 0.9f + Ornek.darbe * 1.4f : 0f;
    /// <summary>OyunSes nefes döngüsü için (0..1).</summary>
    public static float Nefes => Ornek ? Mathf.Max(Ornek.Yara * 0.8f, Ornek.darbe * 0.6f) : 0f;

    void Awake() { Ornek = this; can = GetComponent<OyuncuCan>(); kontrol = GetComponent<BodycamKontrol>(); }

    void Start()
    {
        var dinleyici = FindFirstObjectByType<AudioListener>();
        if (dinleyici) { kulakSuzgec = dinleyici.GetComponent<AudioLowPassFilter>(); if (!kulakSuzgec) kulakSuzgec = dinleyici.gameObject.AddComponent<AudioLowPassFilter>(); kulakSuzgec.cutoffFrequency = 22000f; kulakSuzgec.lowpassResonanceQ = 1f; }
        kalpKaynak = gameObject.AddComponent<AudioSource>(); kalpKaynak.spatialBlend = 0; kalpKaynak.playOnAwake = false;
        // yara görüntüsü: ağırlığı 0 iken kapalı, yüksek öncelikli genel hacim
        var g = new GameObject("YaraHacmi"); g.transform.SetParent(transform, false);
        hacim = g.AddComponent<Volume>(); hacim.isGlobal = true; hacim.priority = 40; hacim.weight = 0; hacim.enabled = false;
        profil = ScriptableObject.CreateInstance<VolumeProfile>(); hacim.profile = profil;
        renk = profil.Add<ColorAdjustments>(); renk.saturation.Override(-70f); renk.postExposure.Override(-0.9f); renk.colorFilter.Override(new Color(1f, 0.82f, 0.8f));
        kroma = profil.Add<ChromaticAberration>(); kroma.intensity.Override(0.9f);
        odak = profil.Add<DepthOfField>(); odak.focusMode.Override(DepthOfFieldMode.Manual);
        odak.nearFocusStart.Override(0f); odak.nearFocusEnd.Override(0.05f); odak.farFocusStart.Override(0.6f); odak.farFocusEnd.Override(3f);
    }

    void OnDestroy() { if (profil) Destroy(profil); if (kontrol && temelYuruyus > 0) { kontrol.yuruyus = temelYuruyus; kontrol.kosu = temelKosu; } }

    /// <summary>OyuncuCan.Hasar çağırır: miktar (hasar), kaynak (ateş yeri).</summary>
    public void Vuruldu(float miktar, Vector3 kaynak)
    {
        float g = Mathf.Clamp01(miktar / 35f);
        darbe = Mathf.Min(1f, darbe + 0.45f + g * 0.4f);
        sagirlik = Mathf.Max(sagirlik, 0.45f + g * 0.4f);
        // irkilme: kamera darbe yönünden kaçar
        if (kontrol)
        {
            var yerel = transform.InverseTransformDirection(transform.position - kaynak); float yan = Mathf.Clamp(yerel.x, -1f, 1f);
            kontrol.Tepme(Random.Range(1.5f, 3f) * (0.6f + g), 1.2f + Mathf.Abs(yan) * 2f, 0.14f, 0.1f);
        }
    }

    public void Sagirlas(float guc) { sagirlik = Mathf.Max(sagirlik, Mathf.Clamp01(guc)); }

    void Update()
    {
        float dt = Time.deltaTime, yara = Yara;
        darbe = Mathf.MoveTowards(darbe, 0, dt * 1.1f);
        sagirlik = Mathf.MoveTowards(sagirlik, 0, dt * 0.45f);
        bool olu = can && can.olu;
        // kulak: tıkanma (ölünce tamamen boğuk)
        if (kulakSuzgec) kulakSuzgec.cutoffFrequency = olu ? 600f : Mathf.Lerp(22000f, 650f, Mathf.Pow(sagirlik, 0.7f));
        // görüntü
        float w = olu ? 0f : Mathf.Clamp01(darbe * 0.9f + yara * 0.45f);
        if (hacim)
        {
            hacim.weight = w; hacim.enabled = w > 0.01f;
            if (odak != null) { odak.farFocusStart.value = Mathf.Lerp(8f, 0.6f, darbe); odak.farFocusEnd.value = Mathf.Lerp(30f, 3f, darbe); odak.active = darbe > 0.05f && !BodycamKontrol.FPSProfil; }   // CoD: vurulunca bulanıklık yok
        }
        // kalp atışı: can 45'in altında, yara arttıkça hızlı ve gür
        if (!olu && can && can.can < 45f)
        {
            kalpT -= dt;
            if (kalpT <= 0)
            {
                float k = Mathf.Clamp01((45f - can.can) / 35f);
                kalpT = Mathf.Lerp(0.95f, 0.5f, k);
                var c = VurusSes.Rastgele("kalp"); if (c) kalpKaynak.PlayOneShot(c, Mathf.Lerp(0.25f, 0.8f, k));
            }
        }
        // topallama: hız düşer (raunt kiplerinde can dolmadığı için kalıcı)
        if (kontrol)
        {
            if (temelYuruyus < 0) { temelYuruyus = kontrol.yuruyus; temelKosu = kontrol.kosu; }
            float yavas = Mathf.Max(yara * 0.4f, darbe * 0.5f);
            kontrol.yuruyus = temelYuruyus * (1f - yavas); kontrol.kosu = temelKosu * (1f - Mathf.Max(yara * 0.5f, darbe * 0.6f));
        }
    }

    // topallama: bir ayağa basarken kamera çöker ve yana yatar (BodycamKontrol'ün kamerasının üstüne, her karede yeniden)
    void LateUpdate()
    {
        if (!kontrol || !kontrol.kamera) return;
        float yara = Yara; if (yara < 0.05f || kontrol.Hareket < 0.1f) return;
        float faz = kontrol.AdimFazi; bool sol = ((int)Mathf.Floor(faz / Mathf.PI) & 1) == 0;
        if (!sol) return;
        float c = Mathf.Pow(Mathf.Abs(Mathf.Sin(faz)), 3f) * yara * Mathf.Clamp01(kontrol.Hareket);
        kontrol.kamera.localPosition += Vector3.down * c * 0.045f;
        kontrol.kamera.localRotation *= Quaternion.Euler(c * 1.5f, 0, c * 3f);
    }

    // isabet anında kenarlardan kararma (bayılma eşiği)
    void OnGUI()
    {
        if (darbe < 0.02f || (can && can.olu)) return;
        GUI.color = new Color(0.05f, 0, 0, darbe * 0.35f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
