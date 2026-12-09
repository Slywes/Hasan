using System.Collections;
using UnityEngine;

/// <summary>
/// Prolog uyumlu müzik (kullanıcının parçaları, düşük seviye): duruma göre bölüm seçer, iki kaynak arasında yumuşak çapraz geçiş yapar.
///  • Keşif: Open World Shadows'un sakin açılışı · Çatışma: Monumental Rumble orta kısmı · Bodrum: Underground Blues açılışı
///  • Konvoy/fırtına: Underground Blues finali · Kapanış (P-6/P-7): Shadow Protocol teması
/// Çatışma: uyanık, canlı bir milis oyuncuya 40 m içindeyse; temizlenince 6 sn sonra keşfe döner.
/// Diyalog (Marcus, Deniz, pilot) sırasında müzik ~%45'e iner. Patlamada anında susar. Ana seviye: ayar "muzik" × 0,22.
/// </summary>
public class PrologMuzik : MonoBehaviour
{
    public enum Durum { Yok, Kesif, Catisma, Bodrum, Konvoy, Kapanis }
    [System.Serializable] public class Bolum { public AudioClip klip; public float bas, son; }
    public Bolum kesif, catisma, bodrum, konvoy, kapanis;
    public float temelSes = 0.22f;
    public static PrologMuzik Ornek;

    AudioSource[] kaynak = new AudioSource[2]; int aktif; Durum durum = Durum.Yok, istenen = Durum.Yok;
    float catismaBitti = -99f; bool susturuldu;
    readonly float[] hedefSes = new float[2];

    void Awake()
    {
        Ornek = this;
        for (int i = 0; i < 2; i++)
        {
            var a = gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; a.loop = false; a.spatialBlend = 0f; a.volume = 0f;
            a.bypassListenerEffects = true; a.ignoreListenerPause = false; kaynak[i] = a;
        }
    }

    /// <summary>Bölüm yöneticisi (PrologAkisi) aşamaya göre çağırır.</summary>
    public void Iste(Durum d) { istenen = d; susturuldu = false; }
    /// <summary>Patlama: müzik anında kesilir.</summary>
    public void Sustur() { susturuldu = true; foreach (var a in kaynak) { a.Stop(); a.volume = 0; } durum = Durum.Yok; }

    Bolum Al(Durum d) => d switch { Durum.Kesif => kesif, Durum.Catisma => catisma, Durum.Bodrum => bodrum, Durum.Konvoy => konvoy, Durum.Kapanis => kapanis, _ => null };

    void Update()
    {
        if (susturuldu) return;
        // keşif sırasında çatışma algısı (bodrum/konvoy kendi parçasını korur)
        var d = istenen;
        if (d == Durum.Kesif)
        {
            if (CatismaVar()) catismaBitti = Time.time;
            if (Time.time - catismaBitti < 6f) d = Durum.Catisma;
        }
        if (d != durum) Gec(d);
        // diyalog ve kullanıcı ayarı
        float diyalog = PrologAkisi.Ornek && PrologAkisi.Ornek.Konusuyor ? 0.45f : 1f;
        float ayar = PlayerPrefs.GetFloat("muzik", 0.8f);
        for (int i = 0; i < 2; i++)
        {
            var a = kaynak[i]; float h = hedefSes[i] * temelSes * ayar * diyalog;
            a.volume = Mathf.MoveTowards(a.volume, h, Time.unscaledDeltaTime * (h > a.volume ? 0.08f : 0.12f));   // ~3-4 sn çapraz geçiş
            if (a.isPlaying && hedefSes[i] <= 0f && a.volume <= 0.001f) a.Stop();
            // bölüm sonu: başa dön (bölüm içinde döngü; kısa yumuşak geçiş için 2 sn önce ikinci kaynağa geç)
            if (i == aktif && a.isPlaying && durum != Durum.Yok)
            {
                var b = Al(durum); if (b != null && b.klip && a.time >= Mathf.Min(b.son, b.klip.length) - 2.5f) Gec(durum, true);
            }
        }
    }

    void Gec(Durum d, bool donguYenile = false)
    {
        durum = d;
        hedefSes[aktif] = 0f;                                 // eskisi söner
        var b = Al(d); if (b == null || !b.klip) return;
        aktif = 1 - aktif; var a = kaynak[aktif];
        a.clip = b.klip; a.time = Mathf.Clamp(b.bas, 0f, b.klip.length - 1f); a.volume = 0f; a.Play();
        hedefSes[aktif] = 1f;
    }

    static bool CatismaVar()
    {
        var o = OyuncuHedef.Ornek; if (!o) return false;
        foreach (var b in Bot.Hepsi)
        {
            if (!b || b.pusu || b.Asker == null || b.Asker.Olu || b.Asker.takim == 0 || !b.gameObject.activeInHierarchy) continue;
            if ((b.transform.position - o.transform.position).sqrMagnitude < 40f * 40f) return true;
        }
        return false;
    }
}
