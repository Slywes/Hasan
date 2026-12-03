using System.Collections.Generic;
using UnityEngine;

// Uyum (teslim olma) sistemi — polis baskını. Şüpheli (silahlı) ve sivillerde ortak:
//  • moral (0..1): bağırma, kapı kırma, silah sesi, flaş, yakın isabet, polisle yüz yüze gelmek düşürür; kendi ateş etmesi ve
//    polisin göremediği yerde olmak yükseltir. Bağırınca (görüş hattı + 15 m) zar: P(teslim) = 1 − moral (bakan polis sayısıyla artar).
//  • teslim → kelepçe (F basılı 1,4 sn) → merkeze bildir (F). Ölü/etkisiz şüpheli de bildirilir.
//  • yaralı (Asker yere yığıldı, silahsız, tehdit değil): kelepçelenebilir (yaralı gözaltı); kelepçelenmezse kan kaybından ölebilir.
//  • sahte teslim: bir kez zar; polis 3 sn göremezse teslimden çıkıp silaha davranabilir (yalnız şüpheli).
// Davranışı taşıyan bileşen (Bot/Asker ya da Sivil) Hal'i okur; sesler ve yüz ifadeleri buradan tetiklenir.
public class Uyum : MonoBehaviour, IEtkilesim
{
    public static readonly List<Uyum> Hepsi = new List<Uyum>();
    public enum Hal { Serbest, Teslim, Kelepceli, Etkisiz, Yarali }
    public bool supheli;                        // silahlı şüpheli mi (değilse sivil/rehine)
    public float moral = 0.8f, stres;
    [Range(0, 1)] public float sahteTeslimSansi = 0.12f;
    public string ad = "Kişi";
    public Hal hal;
    public bool Raporlandi { get; private set; }
    public float SonBagirilma { get; private set; } = -99f;
    public float SonTehdit { get; set; } = -99f;    // polise silah doğrulttu/ateş etti (ROE: tehditse ateş serbest)
    public bool Silahli { get; set; }               // elinde silah var mı (düşürünce false)
    public System.Action<Uyum> TeslimOldu, Kelepcelendi, TeslimdenCikti;
    public System.Action<Uyum, float> Sersemledi;   // flaş/sersemletici (yüz ve beden tepkisi için)
    public bool SahteTeslim => sahte;               // sahte teslim (yüzde küçümseme/kaçamak bakış ipucu)
    public Yuz yuz;
    public Transform Gogus { get { var an = GetComponent<Animator>(); var g = an ? an.GetBoneTransform(HumanBodyBones.Chest) : null; return g ? g : transform; } }

    bool sahteZarAtildi, sahte; float gorulmemeT;

    void OnEnable() { Hepsi.Add(this); Etkilesim.Ekle(this); }
    void OnDisable() { Hepsi.Remove(this); Etkilesim.Cikar(this); }
    void Awake() { if (!yuz) yuz = GetComponent<Yuz>(); Silahli = supheli; }

    /// <summary>Polis bağırdı. bakan: bu kişiye bakan polis sayısı. guc: tek bağırışın moral etkisi (~0.12).</summary>
    public bool Bagirildi(Vector3 kaynak, int bakan, float guc = 0.12f)
    {
        if (hal != Hal.Serbest) return false;
        SonBagirilma = Time.time;
        moral = Mathf.Clamp01(moral - guc * (1f + 0.25f * Mathf.Max(0, bakan - 1)));
        stres = Mathf.Clamp01(stres + 0.15f);
        if (yuz) { yuz.Goster(supheli ? Yuz.Ifade.Ofke : Yuz.Ifade.Saskin, 0.8f); yuz.Stres = stres; }
        if (Random.value < 1f - moral) { Teslim(); return true; }
        return false;
    }

    /// <summary>Moral hasarı (flaş, kapı kırma, silah sesi, yakın isabet, yaralanma).</summary>
    public void MoralDus(float m, float s = 0.1f)
    {
        if (hal != Hal.Serbest) return;
        moral = Mathf.Clamp01(moral - m); stres = Mathf.Clamp01(stres + s);
        if (yuz) yuz.Stres = stres;
    }
    public void MoralArt(float m) { if (hal == Hal.Serbest) moral = Mathf.Clamp01(moral + m); }

    /// <summary>Sersemletme (flaş/sersemletici): moral düşer ve ayrıca teslim zarı atılır.</summary>
    public void Sersemletildi(float guc)
    {
        MoralDus(0.25f * guc, 0.3f);
        Sersemledi?.Invoke(this, guc);
        if (hal == Hal.Serbest && Random.value < (1f - moral) * 0.8f) Teslim();
    }

    public void Teslim()
    {
        if (hal != Hal.Serbest) return;
        hal = Hal.Teslim;
        if (supheli && !sahteZarAtildi) { sahteZarAtildi = true; sahte = Random.value < sahteTeslimSansi; }
        if (yuz) yuz.Karisim(Yuz.Ifade.Korku, 0.8f, Yuz.Ifade.Yalvar, 0.6f);
        TeslimOldu?.Invoke(this);
        GorevKarne.Olay(GorevKarne.Tur.Teslim, this);
    }

    /// <summary>Yere yığıldı (Asker çağırır): silahsız, tehdit değil; kelepçe bekler.</summary>
    public void Yaralandi()
    {
        if (hal == Hal.Kelepceli || hal == Hal.Etkisiz) return;
        hal = Hal.Yarali; Silahli = false; sahte = false; stres = 1f;
        if (yuz) { yuz.Karisim(Yuz.Ifade.Korku, 1f, Yuz.Ifade.Yalvar, 0.5f); yuz.Stres = 1f; }
    }

    public void Kelepcele(string kim)
    {
        if (hal != Hal.Teslim && hal != Hal.Yarali) return;
        bool yarali = hal == Hal.Yarali;
        hal = Hal.Kelepceli; sahte = false;
        if (yuz) yuz.Karisim(Yuz.Ifade.Korku, 0.4f, Yuz.Ifade.Yalvar, 0.3f);
        if (OyunSes.Ornek) OyunSes.Ornek.Cal3B(OyunSes.Ornek.kelepce ? OyunSes.Ornek.kelepce : OyunSes.Ornek.kovan, transform.position + Vector3.up, 0.8f, 1f, 1.5f, 12f);
        Kelepcelendi?.Invoke(this);
        GorevKarne.Olay(yarali ? GorevKarne.Tur.YaraliGozalti : GorevKarne.Tur.Kelepce, this, kim);
    }

    public void Etkisiz() { if (hal != Hal.Etkisiz) { hal = Hal.Etkisiz; if (yuz) yuz.enabled = false; } }

    public void Raporla(string kim)
    {
        if (Raporlandi || hal == Hal.Serbest || hal == Hal.Teslim) return;
        Raporlandi = true;
        GorevKarne.Olay(GorevKarne.Tur.Rapor, this, kim);
        if (Telsiz.Ornek) Telsiz.Ornek.Merkez(supheli ? (hal == Hal.Etkisiz ? "rapor_etkisiz" : "rapor_supheli") : "rapor_sivil");
    }

    void Update()
    {
        if (hal != Hal.Teslim || !sahte) return;
        // sahte teslim: hiçbir polis görmüyorsa 3 sn sonra teslimden çık
        bool gorulen = PolisGoruyor();
        gorulmemeT = gorulen ? 0f : gorulmemeT + Time.deltaTime;
        if (gorulmemeT > 3f)
        {
            hal = Hal.Serbest; sahte = false; moral = Mathf.Max(moral, 0.55f);
            if (yuz) yuz.Goster(Yuz.Ifade.Ofke, 1f);
            TeslimdenCikti?.Invoke(this);
        }
    }

    public bool PolisGoruyor()
    {
        var goz = transform.position + Vector3.up * 1.5f;
        var o = OyuncuHedef.Ornek;
        if (o && !o.Olu && o.takim == 0 && Gorur(goz, o.NisanNoktasi.position, o.transform)) return true;
        foreach (var b in Bot.Hepsi) if (b && b.Asker && !b.Asker.Olu && b.Asker.takim == 0 && b.Asker.Kafa && Gorur(goz, b.Asker.Kafa.position, b.transform)) return true;
        return false;
    }

    bool Gorur(Vector3 a, Vector3 b, Transform kok)
    {
        if ((a - b).sqrMagnitude > 22f * 22f) return false;
        return !Physics.Linecast(a, b, out var h, ~0, QueryTriggerInteraction.Ignore) || h.collider.transform.IsChildOf(kok) || h.collider.transform.IsChildOf(transform);
    }

    // ---------- oyuncu etkileşimi: kelepçe, bildir ----------
    bool KelepceBekler => hal == Hal.Teslim || hal == Hal.Yarali;
    public bool Uygun(Transform oyuncu, int takim) => takim == 0 && (KelepceBekler || (hal != Hal.Serbest && !Raporlandi));
    public string Ipucu => hal == Hal.Yarali ? $"Kelepçele (yaralı) · {ad}" : (hal == Hal.Teslim ? $"Kelepçele · {ad}" : $"Merkeze bildir · {ad}");
    public float Sure => KelepceBekler ? 1.4f : 0f;
    public Vector3 Konum => Gogus.position;
    public float Menzil => 1.7f;
    public void Tamam(Transform oyuncu) { if (KelepceBekler) Kelepcele(Istatistik.OyuncuAdi); else Raporla(Istatistik.OyuncuAdi); }
    public void Iptal() { }
    public void Ilerle(float oran) { if (oran < 0.05f && hal == Hal.Teslim && OyunSes.Ornek && OyunSes.Ornek.kelepce) { } }
}
