using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Oyuncunun F tuşuyla etkileştiği şeyler: rehine, bomba (kur/çöz), kapı.</summary>
public interface IEtkilesim
{
    bool Uygun(Transform oyuncu, int takim);   // bu oyuncu şu an bununla etkileşebilir mi (takım, durum)
    string Ipucu { get; }                      // ekranda: "Rehineyi götür"
    float Sure { get; }                        // 0: tek basış; > 0: basılı tutma süresi (sn)
    Vector3 Konum { get; }
    float Menzil { get; }
    void Tamam(Transform oyuncu);
    void Iptal();
    void Ilerle(float oran);                   // basılı tutarken 0..1 (ses/ışık için)
}

// Oyuncu etkileşimi: bakılan yöndeki en yakın uygun nesne; kısa basış ya da basılı tutma (ilerleme çubuğu).
// Basılı tutarken yürüme ve ateş kapalı (bomba kurma/çözme), bırakınca ya da uzaklaşınca iptal.
public class Etkilesim : MonoBehaviour
{
    public static readonly List<IEtkilesim> Hepsi = new List<IEtkilesim>();
    public static void Ekle(IEtkilesim e) { if (!Hepsi.Contains(e)) Hepsi.Add(e); }
    public static void Cikar(IEtkilesim e) => Hepsi.Remove(e);
    public static Etkilesim Ornek;
    public static float Ilerleme { get; private set; }
    public static bool Basili { get; private set; }
    /// <summary>Hikâye bölümleri bağırmayı açar (maçta GorevKarne açar).</summary>
    public static bool BagirmaAcik;
    /// <summary>Ekranda ipucu verilecek nesne (tutulan ya da bakılan); VantaHUD çizer.</summary>
    public IEtkilesim Gosterilen => tutulan ?? hedef;
    /// <summary>Etkileşilecek bir şey yokken bakılan yönde bağırılabilecek serbest biri var mı ("Bağır" ipucu).</summary>
    public bool BagirHedefi { get; private set; }

    IEtkilesim hedef, tutulan; float t;
    BodycamKontrol kontrol; OyuncuHedef oh; Camera kam;
    GUIStyle stil, kucuk;

    void Awake() { Ornek = this; BagirmaAcik = false; kontrol = GetComponent<BodycamKontrol>(); oh = GetComponent<OyuncuHedef>(); }

    IEtkilesim Bul()
    {
        if (!kam) kam = Camera.main; if (!kam) return null;
        IEtkilesim en = null; float enP = float.MaxValue;
        var goz = kam.transform.position; int takim = oh ? oh.takim : 0;
        for (int i = Hepsi.Count - 1; i >= 0; i--)
        {
            var e = Hepsi[i];
            if (e == null || (e is Object o && !o)) { Hepsi.RemoveAt(i); continue; }
            var fark = e.Konum - goz; float m = fark.magnitude;
            if (m > e.Menzil + 0.6f) continue;
            float aci = Vector3.Angle(kam.transform.forward, fark);
            if (aci > 55f && m > 1.0f) continue;
            if (!e.Uygun(transform, takim)) continue;
            float puan = m + aci * 0.02f;
            if (puan < enP) { enP = puan; en = e; }
        }
        return en;
    }

    void Update()
    {
        if (OyunMenu.Acik || (oh && oh.Olu)) { Birak(); hedef = null; return; }
        var k = Keyboard.current; bool bas = Tuslar.Basili("etkiles"), yeni = Tuslar.Basildi("etkiles");
        if (tutulan == null && Tasima.FMesgul) { hedef = null; return; }   // elde eşya var: F bırakır (Tasima)
        if (tutulan == null) hedef = Bul();
        if (tutulan != null)
        {
            bool gecerli = bas && tutulan.Uygun(transform, oh ? oh.takim : 0) && Vector3.Distance(tutulan.Konum, transform.position + Vector3.up) < tutulan.Menzil + 0.9f;
            if (!gecerli) { tutulan.Iptal(); Birak(); return; }
            t += Time.deltaTime; Ilerleme = Mathf.Clamp01(t / tutulan.Sure); tutulan.Ilerle(Ilerleme);
            if (t >= tutulan.Sure) { var e = tutulan; Birak(); e.Tamam(transform); }
            return;
        }
        if (Tuslar.Basildi("tekme") && Time.time - tekmeT > 0.8f && !HazirSilah.AtesYasak) Tekmele();
        bool bagir = GorevKarne.Aktif || BagirmaAcik;
        BagirHedefi = bagir && hedef == null && BagirilacakVar();
        if (yeni && hedef == null && bagir) { Bagirma.Oyuncu(transform); return; }
        if (yeni && hedef != null)
        {
            if (hedef.Sure <= 0f) hedef.Tamam(transform);
            else { tutulan = hedef; t = 0; Basili = true; if (kontrol) kontrol.YurumeAktif = false; HazirSilah.AtesYasak = true; }
        }
    }

    bool BagirilacakVar()
    {
        if (!kam) return false;
        var goz = kam.transform.position; var ileri = kam.transform.forward;
        foreach (var u in Uyum.Hepsi)
        {
            if (!u || u.hal != Uyum.Hal.Serbest || !u.isActiveAndEnabled) continue;
            var f = u.Konum - goz; float m = f.magnitude;
            if (m > 14f || Vector3.Angle(ileri, f) > Mathf.Lerp(18f, 8f, m / 14f)) continue;
            if (Physics.Linecast(goz, u.Konum, out var h, ~0, QueryTriggerInteraction.Ignore) && !h.collider.transform.IsChildOf(u.transform)) continue;
            return true;
        }
        return false;
    }

    float tekmeT;
    /// <summary>V: önündeki kapıyı ya da düşmanı tekmeler.</summary>
    void Tekmele()
    {
        tekmeT = Time.time; if (!kam) kam = Camera.main; if (!kam) return;
        if (kontrol) kontrol.Sars(2.2f);
        var bas = kam.transform.position - Vector3.up * 0.5f; var yon = Vector3.ProjectOnPlane(kam.transform.forward, Vector3.up).normalized;
        if (Physics.SphereCast(bas, 0.25f, yon, out var h, 1.5f, ~0, QueryTriggerInteraction.Ignore))
        {
            var kapi = h.collider.GetComponentInParent<Kapi>();
            if (kapi)
            {   // ağır çarpma katmanı: tok gövde darbesi + omuza/göğse sarsıntı
                kapi.Tekme(transform);
                VurusSes.Havuz3B(VurusSes.Rastgele("tekme_kapi"), h.point, 0.8f, Random.Range(0.88f, 1f), 2f, 40f);
                if (OyunSes.Ornek) OyunSes.Ornek.OrtamBastir(0.7f);
                if (kontrol) kontrol.Sars(3.5f);
                return;
            }
            var a = h.collider.GetComponentInParent<Asker>();
            if (a && !a.Olu && a.takim != (oh ? oh.takim : 0))
            {
                Istatistik.Atan = Istatistik.OyuncuAdi; a.Itil(yon, 12f);
                if (OyunSes.Ornek) OyunSes.Ornek.Cal3B(OyunSes.Ornek.isabet, h.point, 0.7f);
                return;
            }
            if (h.rigidbody && !h.rigidbody.isKinematic)
            {   // eşya: tekmeyle savrulur (hafif eşya uçar, ağır eşya kayar)
                h.rigidbody.AddForceAtPosition((yon + Vector3.up * 0.25f) * Mathf.Clamp(h.rigidbody.mass * 4.5f, 3f, 160f), h.point, ForceMode.Impulse);
                FizikNesne.OyuncuDokundu(h.rigidbody);
            }
            if (OyunSes.Ornek && OyunSes.Ornek.kapiTekme != null && OyunSes.Ornek.kapiTekme.Length > 0) OyunSes.Ornek.Cal3B(OyunSes.Ornek.kapiTekme[0], h.point, 0.35f, 1.3f, 2f, 20f);
        }
    }

    void Birak()
    {
        if (tutulan != null || Basili)
        {
            if (kontrol) kontrol.YurumeAktif = !TakimMaci.HareketKilitli;
            HazirSilah.AtesYasak = TakimMaci.AtesKilitli;
        }
        tutulan = null; t = 0; Ilerleme = 0; Basili = false;
    }

    void OnGUI()
    {
        if (VantaHUD.Ornek) return;   // ipucunu VantaHUD çizer (B: yuvarlak kabarcık + basılı tutma halkası)
        var e = tutulan ?? hedef; if (e == null || OyunMenu.Acik) return;
        float w = Screen.width, h = Screen.height;
        if (stil == null)
        {
            stil = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(h / 46f), fontStyle = FontStyle.Bold };
            stil.normal.textColor = new Color(0.95f, 0.95f, 0.92f);
            kucuk = new GUIStyle(stil) { fontSize = Mathf.RoundToInt(h / 70f), fontStyle = FontStyle.Normal };
        }
        var r = new Rect(w * 0.35f, h * 0.62f, w * 0.3f, h * 0.045f);
        GUI.color = new Color(0, 0, 0, 0.45f); GUI.DrawTexture(new Rect(r.x, r.y, r.width, r.height + (tutulan != null ? h * 0.02f : 0)), Texture2D.whiteTexture); GUI.color = Color.white;
        GUI.Label(r, (e.Sure > 0 ? "[F basılı tut]  " : "[F]  ") + e.Ipucu, stil);
        if (tutulan != null)
        {
            var c = new Rect(r.x + 8, r.yMax + 2, (r.width - 16), h * 0.008f);
            GUI.color = new Color(1, 1, 1, 0.2f); GUI.DrawTexture(c, Texture2D.whiteTexture);
            GUI.color = new Color(0.95f, 0.62f, 0.22f); GUI.DrawTexture(new Rect(c.x, c.y, c.width * Ilerleme, c.height), Texture2D.whiteTexture); GUI.color = Color.white;
        }
    }
}
