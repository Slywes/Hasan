using UnityEngine;

// Bomba kipi: Silahlı Grup (saldıran) bombayı A ya da B bölgesine kurar; Özel Harekât (savunan) çözer.
// Taşıyan ölünce bomba yere düşer, saldıranlardan biri üstünden geçince alır. Kurulunca 40 sn: bip sıklaşır, son saniyede uzun bip, patlar.
// Çözme 7 sn (çözme kitiyle 4 sn); yarıda bırakılırsa baştan başlar. Kurma 3,2 sn, kurarken yürünemez.
public class Bomba : MonoBehaviour, IEtkilesim
{
    public static Bomba Ornek;
    public enum Hal { Tasiniyor, Yerde, Kuruldu, Cozuldu, Patladi }
    public Hal hal = Hal.Yerde;
    public float sure = 40f, kurmaSure = 3.2f, cozmeSure = 7f, kitliCozme = 4f, yaricap = 13f;
    public Renderer led; public Light isik;
    public Asker TasiyanBot { get; private set; }
    public bool Oyuncuda { get; private set; }
    public int Bolge { get; private set; } = -1;
    public float Kalan { get; private set; }
    public Asker CozenBot { get; set; }
    public static System.Action<Bomba> Kuruldu, Cozuldu, Patladi;

    Renderer[] gorunum; float bipT, isikT; Material ledMat; Color ledRenk;
    bool cozuyorOyuncu; float sonTus;

    void Awake()
    {
        Ornek = this; gorunum = GetComponentsInChildren<Renderer>(true);
        if (led) { ledMat = led.material; ledRenk = ledMat.GetColor("_EmissiveColor"); }
        if (isik) isik.enabled = false;
    }
    void OnEnable() => Etkilesim.Ekle(this);
    void OnDisable() => Etkilesim.Cikar(this);

    void Goster(bool g) { foreach (var r in gorunum) if (r) r.enabled = g; }

    // ---------- taşıma ----------
    public void BotaVer(Asker a)
    {
        hal = Hal.Tasiniyor; TasiyanBot = a; Oyuncuda = false; Goster(true);
        var sirt = a.Gogus ? a.Gogus : a.transform;
        transform.SetParent(sirt, false);
        transform.position = sirt.position - a.transform.forward * 0.22f + Vector3.down * 0.05f; transform.rotation = a.transform.rotation;
        a.oldu += TasiyanOldu;
    }

    public void OyuncuyaVer()
    {
        hal = Hal.Tasiniyor; TasiyanBot = null; Oyuncuda = true; Goster(false);
        var o = OyuncuHedef.Ornek; if (o) { transform.SetParent(o.transform, false); transform.localPosition = new Vector3(0, 1.1f, -0.25f); }
        if (OyunArayuz.Ornek) OyunArayuz.Ornek.Mesaj("BOMBA SENDE\nBölgede F basılı tutarak kur", 3f);
    }

    void TasiyanOldu(Asker a, int vuran) { a.oldu -= TasiyanOldu; if (TasiyanBot == a && hal == Hal.Tasiniyor) Birak(a.transform.position + a.transform.forward * 0.3f); }

    public void OyuncuOldu() { if (Oyuncuda && hal == Hal.Tasiniyor) Birak(OyuncuHedef.Ornek.transform.position + OyuncuHedef.Ornek.transform.forward * 0.4f); }

    public void Birak(Vector3 p)
    {
        if (TasiyanBot) TasiyanBot.oldu -= TasiyanOldu;
        hal = Hal.Yerde; TasiyanBot = null; Oyuncuda = false; transform.SetParent(null, true); Goster(true);
        if (Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out var h, 4f, ~0, QueryTriggerInteraction.Ignore)) p = h.point;
        transform.position = p + Vector3.up * 0.05f; transform.rotation = Quaternion.Euler(0, Random.Range(0, 360f), 0);
        if (OyunSes.Ornek) OyunSes.Ornek.Cal3B(OyunSes.Ornek.sekme != null && OyunSes.Ornek.sekme.Length > 3 ? OyunSes.Ornek.sekme[3] : OyunSes.Ornek.dusme, transform.position, 0.6f);
    }

    // ---------- kurma / çözme ----------
    public void Kur(Vector3 p, int bolge, string kuran)
    {
        if (TasiyanBot) TasiyanBot.oldu -= TasiyanOldu;
        hal = Hal.Kuruldu; Bolge = bolge; Kalan = sure; TasiyanBot = null; Oyuncuda = false;
        transform.SetParent(null, true); Goster(true);
        if (Physics.Raycast(p + Vector3.up * 1f, Vector3.down, out var h, 3f, ~0, QueryTriggerInteraction.Ignore)) p = h.point;
        transform.position = p + Vector3.up * 0.04f; transform.rotation = Quaternion.Euler(0, Random.Range(0, 360f), 0);
        bipT = 0.2f;
        var s = OyunSes.Ornek; if (s) s.Cal3B(s.bombaKuruldu, transform.position, 0.9f, 1f, 3f, 40f);
        if (isik) isik.enabled = true;
        Istatistik.Al(kuran, 1);
        Kuruldu?.Invoke(this);
    }

    public void Coz()
    {
        if (hal != Hal.Kuruldu) return;
        hal = Hal.Cozuldu; if (isik) isik.enabled = false; if (ledMat) ledMat.SetColor("_EmissiveColor", Color.black);
        var s = OyunSes.Ornek; if (s) { s.Cal3B(s.telKes, transform.position, 1f, 1f, 2f, 25f); s.Cal3B(s.bombaCozuldu, transform.position, 0.8f, 1f, 2f, 30f); }
        Cozuldu?.Invoke(this);
    }

    void Patla()
    {
        hal = Hal.Patladi; if (isik) isik.enabled = false; Goster(false);
        Patlayici.Patla(transform.position, yaricap, 500f, -1, "BOMBA", 2.2f);
        Patladi?.Invoke(this);
    }

    void Update()
    {
        if (hal != Hal.Kuruldu) return;
        Kalan -= Time.deltaTime;
        if (Kalan <= 0) { Patla(); return; }
        // bip: 1 sn aralıktan 0,12 sn'ye sıklaşır; son 1 sn uzun bip
        bipT -= Time.deltaTime;
        if (bipT <= 0)
        {
            var s = OyunSes.Ornek;
            if (Kalan <= 1.05f) { if (s) s.Cal3B(s.bombaBipSon, transform.position, 1f, 1f, 3f, 45f); bipT = 99f; }
            else { if (s) s.Cal3B(s.bombaBip, transform.position, 0.9f, 1f, 3f, 45f); float u = 1f - Kalan / sure; bipT = Mathf.Lerp(1.0f, 0.12f, u * u); }
            isikT = 0.08f;
        }
        isikT -= Time.deltaTime;
        bool yanik = isikT > 0 || Kalan <= 1.05f;
        if (isik) isik.intensity = yanik ? 140f : 8f;
        if (ledMat) ledMat.SetColor("_EmissiveColor", ledRenk * (yanik ? 1f : 0.08f));
    }

    // ---------- oyuncu etkileşimi (F) ----------
    int OyuncuTakim => OyuncuHedef.Ornek ? OyuncuHedef.Ornek.takim : 0;
    public bool Uygun(Transform oyuncu, int takim)
    {
        var m = TakimMaci.Ornek; if (!m || m.SecilenMod != TakimMaci.Mod.Bomba || !m.Canli) return false;
        if (hal == Hal.Yerde) return takim == TakimMaci.SALDIRAN_BOMBA;
        if (hal == Hal.Tasiniyor && Oyuncuda) return m.BolgeBul(oyuncu.position) >= 0;
        if (hal == Hal.Kuruldu) return takim != TakimMaci.SALDIRAN_BOMBA && !CozenBot;
        return false;
    }
    public string Ipucu => hal == Hal.Yerde ? "Bombayı al" : (hal == Hal.Tasiniyor ? "Bombayı kur" : (TakimMaci.Ornek && TakimMaci.Ornek.OyuncuKit ? "Bombayı çöz (kit)" : "Bombayı çöz"));
    public float Sure => hal == Hal.Yerde ? 0f : (hal == Hal.Tasiniyor ? kurmaSure : (TakimMaci.Ornek && TakimMaci.Ornek.OyuncuKit ? kitliCozme : cozmeSure));
    public Vector3 Konum => hal == Hal.Tasiniyor && Oyuncuda && Camera.main ? Camera.main.transform.position + Camera.main.transform.forward * 0.6f : transform.position;
    public float Menzil => hal == Hal.Kuruldu ? 1.5f : 1.6f;
    public void Tamam(Transform oyuncu)
    {
        if (hal == Hal.Yerde) { OyuncuyaVer(); return; }
        if (hal == Hal.Tasiniyor) { var m = TakimMaci.Ornek; Kur(oyuncu.position + oyuncu.forward * 0.35f, m ? m.BolgeBul(oyuncu.position) : 0, Istatistik.OyuncuAdi); if (m) m.Para(300, "bomba kuruldu"); return; }
        if (hal == Hal.Kuruldu) { cozuyorOyuncu = false; Coz(); if (TakimMaci.Ornek) TakimMaci.Ornek.Para(300, "bomba çözüldü"); }
    }
    public void Iptal() { cozuyorOyuncu = false; }
    public void Ilerle(float oran)
    {
        var s = OyunSes.Ornek; if (!s) return;
        if (hal == Hal.Tasiniyor && oran < 0.02f && Time.time - sonTus > 1f) { sonTus = Time.time; s.Cal(s.bombaTus, 0.7f); }
        if (hal == Hal.Kuruldu && Time.time - sonTus > 0.9f) { sonTus = Time.time; s.Cal(s.telKes, 0.35f); cozuyorOyuncu = true; }
    }
    public bool OyuncuCozuyor => cozuyorOyuncu && Etkilesim.Basili;
}
