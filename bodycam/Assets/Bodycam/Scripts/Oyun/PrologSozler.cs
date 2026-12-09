using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Prolog savaş sözleri (kullanıcının kayıtları, temiz): duruma göre kısa sözler; konuşanın ağzından 3B çalar, mekân yankısını
/// sahnedeki yankı alanları verir (bodrum taş oda, köy açık hava). Aynı söz üst üste gelmez; her konuşanın kendi bekleme süresi var.
///  • Deniz: F ile bağırma (polis sözleri yerine), şarjör, vurulma iniltisi, ilk temas
///  • Marcus: düşmanı görünce yön (önde/sağda/solda/çatıda), siper, düşen/temiz, oyuncu oyalanınca, yaralıysa, sivile nişan alınca
///  • Milisler (iki ses karışık): uyanınca "askerler geldi", çatışmada ateş/kolla/ilerle/çabuk, vurulunca, ölünce, kaybedince
///  • Köylü: oyuncu bakınca/bağırınca yalvarır; yardım ekibi: kurtarılınca ve konvoyda; pilot: konvoy ve son saniyeler
/// </summary>
public class PrologSozler : MonoBehaviour
{
    [System.Serializable] public class Soz { public string id, kim, tr; public AudioClip ses; }
    public Soz[] sozler;
    public PrologAkisi akis;
    public static PrologSozler Ornek;

    readonly Dictionary<string, List<Soz>> tablo = new Dictionary<string, List<Soz>>();
    readonly Dictionary<string, float> konusanSon = new Dictionary<string, float>();
    readonly Dictionary<string, Soz> sonSecilen = new Dictionary<string, Soz>();
    readonly HashSet<Asker> uyanik = new HashSet<Asker>();
    Transform oyuncu; OyuncuCan can; float durgunT, sonMarcusSoz = -99f, sonCatisma = -99f; Vector3 durgunNokta; int sonFaz = -1;
    bool ilkTemas, ekipKurtarildi, konvoySoz;

    void Awake()
    {
        Ornek = this;
        if (sozler != null) foreach (var s in sozler) if (s != null && s.ses) { if (!tablo.TryGetValue(s.id, out var l)) tablo[s.id] = l = new List<Soz>(); l.Add(s); }
    }

    void OnEnable()
    {
        Asker.VurulduOlay += Vuruldu; Asker.OlduOlay += Oldu; OyuncuCan.HasarOlay += OyuncuHasar;
        Bagirma.OyuncuSesi = p => Cal(Sec("b_d01", "b_d02", "b_d03", "b_d04", "b_d05"), p, 1f, 0f, true);
    }
    void OnDisable()
    {
        Asker.VurulduOlay -= Vuruldu; Asker.OlduOlay -= Oldu; OyuncuCan.HasarOlay -= OyuncuHasar;
        Bagirma.OyuncuSesi = null;
    }

    void Start()
    {
        var k = FindFirstObjectByType<BodycamKontrol>(); oyuncu = k ? k.transform : null; can = k ? k.GetComponent<OyuncuCan>() : null;
        var y = k ? k.GetComponent<SilahYonetici>() : null;
        if (y && y.silahlar != null) foreach (var s in y.silahlar) if (s) s.olay += SilahOlay;
        if (oyuncu) durgunNokta = oyuncu.position;
    }

    // ---------------------------------------------------------------- seçim ve çalma
    string Sec(params string[] idler) => idler[Random.Range(0, idler.Length)];

    /// <summary>Sözü çal: konum (3B, ağızdan) ya da oyuncu (2B'ye yakın). bekleme: aynı konuşan için en kısa ara.</summary>
    public bool Cal(string id, Vector3 p, float ses = 1f, float bekleme = 2.5f, bool altyazi = false, bool oyuncuSesi = false)
    {
        if (!tablo.TryGetValue(id, out var l) || l.Count == 0) return false;
        var kim = l[0].kim;
        if (konusanSon.TryGetValue(kim, out var t) && Time.time - t < bekleme) return false;
        if (akis && akis.Konusuyor && kim != "MILIS") return false;     // hikâye diyaloğunun üstüne konuşma
        // oyun testi: sesler üst üste biniyordu, Marcus durmadan konuşuyordu → her söz arasında genel boşluk (milis 2,5 sn, diğerleri 7 sn)
        float bosluk = kim == "MILIS" ? 2.5f : 7f;
        if (Time.time - sonHerhangi < bosluk && bekleme > 0f) return false;
        Soz s = l[Random.Range(0, l.Count)];
        if (l.Count > 1 && sonSecilen.TryGetValue(id, out var son) && son == s) s = l[(l.IndexOf(s) + 1) % l.Count];   // milis: iki ses sırayla karışık
        sonSecilen[id] = s; konusanSon[kim] = Time.time; sonHerhangi = Time.time;
        var g = new GameObject("Soz_" + id); g.transform.position = p;
        var a = g.AddComponent<AudioSource>(); a.clip = s.ses; a.volume = ses; a.pitch = Random.Range(0.97f, 1.03f);
        bool ben = kim == "DENIZ" || oyuncuSesi;
        a.spatialBlend = ben ? 0.2f : 1f; a.rolloffMode = AudioRolloffMode.Logarithmic; a.minDistance = ben ? 3f : 2.2f; a.maxDistance = 70f;
        a.dopplerLevel = 0f; a.reverbZoneMix = 1f;                      // mekân yankısı: sahnedeki yankı alanlarından
        if (kim == "PILOT") { a.spatialBlend = 0f; var hp = g.AddComponent<AudioHighPassFilter>(); hp.cutoffFrequency = 420f; var lp = g.AddComponent<AudioLowPassFilter>(); lp.cutoffFrequency = 3400f; var ds = g.AddComponent<AudioDistortionFilter>(); ds.distortionLevel = 0.35f; a.reverbZoneMix = 0f; }
        a.Play(); Destroy(g, s.ses.length + 0.5f);
        if (altyazi && !string.IsNullOrEmpty(s.tr) && (kim == "MARCUS" || kim == "DENIZ" || kim == "PILOT"))
            VantaHUD.Altyazi(kim == "MARCUS" ? "MARCUS" : kim == "DENIZ" ? "DENİZ" : Dil.D("PİLOT", "PILOT"), s.tr, s.ses.length + 0.2f, kim == "PILOT");
        return true;
    }

    Vector3 Agiz(Transform t) { var a = t ? t.GetComponentInChildren<Animator>() : null; var b = a && a.isHuman ? a.GetBoneTransform(HumanBodyBones.Head) : null; return b ? b.position : (t ? t.position + Vector3.up * 1.6f : Vector3.zero); }
    Vector3 Ben => Camera.main ? Camera.main.transform.position : (oyuncu ? oyuncu.position + Vector3.up * 1.6f : Vector3.zero);
    Vector3 MarcusAgiz => akis && akis.marcus ? Agiz(akis.marcus) : Ben;
    float sonHerhangi = -99f;
    // Marcus en çok 18 sn'de bir konuşur (oyuncu testi: "Marcus sürekli konuşuyor")
    bool MarcusSoyle(string id, float bekleme = 4f, bool altyazi = true) { bekleme = Mathf.Max(bekleme, 18f); if (Time.time - sonMarcusSoz < bekleme) return false; if (Cal(id, MarcusAgiz, 1f, bekleme, altyazi)) { sonMarcusSoz = Time.time; return true; } return false; }

    // ---------------------------------------------------------------- olaylar
    void SilahOlay(string o)
    {
        if ((o == "sarjor_tam" || o == "sarjor_kolay") && Time.time - sonCatisma < 8f && Random.value < 0.5f) Cal("b_d07", Ben, 0.9f, 6f);
    }

    void OyuncuHasar(float m)
    {
        if (!can) return;
        Cal(can.can - m < 25f ? "b_d11" : Sec("b_d09", "b_d10"), Ben, 0.9f, 1.2f);
        if (can.can - m < 35f && Random.value < 0.6f) MarcusSoyle("b_m16", 12f);
    }

    void Vuruldu(Asker a)
    {
        if (!a) return;
        if (a.takim != 0) { Cal(Random.value < 0.5f ? "b_k07" : "b_k08", Agiz(a.transform), 1f, 0.8f); sonCatisma = Time.time; }
        else if (akis && akis.marcus && a.transform == akis.marcus) MarcusSoyle("b_m17", 10f);
    }

    void Oldu(Asker a)
    {
        if (!a || a.takim == 0) return;
        Cal("b_k09", Agiz(a.transform), 1f, 0.3f); sonCatisma = Time.time;
        // grup temizlendi mi
        bool kalan = false; foreach (var b in Bot.Hepsi) if (b && !b.pusu && b.Asker != null && !b.Asker.Olu && b.Asker.takim != 0 && b.gameObject.activeInHierarchy && oyuncu && (b.transform.position - oyuncu.position).sqrMagnitude < 45f * 45f) { kalan = true; break; }
        if (!kalan) Invoke(nameof(TemizSoyle), 1.2f);
        else if (Random.value < 0.35f) Invoke(nameof(DustuSoyle), 0.6f);
    }
    void TemizSoyle() { if (Random.value < 0.5f) MarcusSoyle("b_m09", 3f); else MarcusSoyle("b_m10", 3f); }
    void DustuSoyle() => MarcusSoyle("b_m08", 5f);

    // ---------------------------------------------------------------- sürekli denetimler
    float denetimT;
    void Update()
    {
        if (!oyuncu || !akis) return;
        denetimT -= Time.deltaTime; if (denetimT > 0) return; denetimT = 0.3f;
        int faz = akis.Faz;
        // milisler: uyanınca bağırır, çatışmada ara ara emir verir; Marcus görünce yön söyler
        foreach (var b in Bot.Hepsi)
        {
            if (!b || b.Asker == null || b.Asker.Olu || b.Asker.takim == 0 || !b.gameObject.activeInHierarchy || b.pusu) continue;
            var a = b.Asker; var ap = Agiz(a.transform);
            float m = (a.transform.position - oyuncu.position).magnitude; if (m > 55f) continue;
            if (uyanik.Add(a))
            {
                Cal(Random.value < 0.6f ? "b_k05" : "b_k01", ap, 1f, 1.5f); sonCatisma = Time.time;
                if (!ilkTemas) { ilkTemas = true; if (Random.value < 0.5f) Cal("b_d06", Ben, 0.9f, 4f); }
                MarcusSoyle(YonSozu(a.transform.position), 3f);
            }
            else if (Random.value < 0.035f) { Cal(Sec("b_k02", "b_k03", "b_k04", "b_k10", "b_k06"), ap, 1f, 4f); sonCatisma = Time.time; }
        }
        bool catisma = Time.time - sonCatisma < 6f;
        if (catisma && Random.value < 0.02f) MarcusSoyle(Sec("b_m05", "b_m06", "b_m07"), 9f);
        // köylü: oyuncu bakınca/yaklaşınca yalvarır; teslim olunca ağlar
        if (akis.koylu && akis.koylu.isActiveAndEnabled && !akis.koylu.Olu)
        {
            var kp = Agiz(akis.koylu.transform); float m = (kp - Ben).magnitude;
            var uy = akis.koylu.GetComponent<Uyum>(); bool teslim = uy && uy.hal != Uyum.Hal.Serbest;
            if (m < 14f && Camera.main && Vector3.Angle(Camera.main.transform.forward, kp - Ben) < 12f && !teslim)
            {
                Cal(Sec("b_y01", "b_y02", "b_y03"), kp, 1f, 3.2f);
                if (Random.value < 0.25f && Tuslar.Nisan) MarcusSoyle("b_m18", 8f);   // sivile nişan alındı
            }
            else if (teslim && m < 10f && Random.value < 0.05f) Cal("b_y04", kp, 0.8f, 6f);
        }
        // yardım ekibi: kurtarılınca (P-4 sonu) ve konvoyda
        if (faz >= 12 && !ekipKurtarildi && akis.yardimEkibi != null && akis.yardimEkibi.Length > 0)
        {
            ekipKurtarildi = true; int i = 0;
            foreach (var id in new[] { "b_e01", "b_e02", "b_e03" })
            { var g = akis.yardimEkibi[Mathf.Min(i++, akis.yardimEkibi.Length - 1)]; if (g && g.activeInHierarchy) { var p = Agiz(g.transform); StartCoroutine(Gecikmeli(id, p, 1.2f + i * 2.6f)); } }
        }
        if (faz >= 13 && !soylendi.Contains("b_p01")) BirKez("b_p01");      // hikâye telsizi bitince
        if (faz >= 13 && !konvoySoz) { konvoySoz = true; StartCoroutine(Gecikmeli("b_e04", Ben + Vector3.left * 2f, 6f)); }
        if (faz >= 13 && akis.heliNokta != Vector3.zero)
        {
            float h = (oyuncu.position - akis.heliNokta).magnitude;
            if (h < 120f && h > 60f) BirKez("b_p02"); else if (h <= 60f) BirKez("b_p03");
        }
        // oyuncu oyalanıyor (çatışma yokken aynı yerde 30 sn): Marcus çağırır
        if (faz != sonFaz) { sonFaz = faz; durgunT = 0; durgunNokta = oyuncu.position; }
        if ((oyuncu.position - durgunNokta).sqrMagnitude > 4f) { durgunT = 0; durgunNokta = oyuncu.position; } else durgunT += 0.3f;
        if (durgunT > 75f && !catisma && faz != 11) { durgunT = 0; MarcusSoyle(Sec("b_m14", "b_m11", "b_m13"), 20f); }
    }

    readonly HashSet<string> soylendi = new HashSet<string>();
    void BirKez(string id) { if (!soylendi.Contains(id) && Cal(id, Ben, 1f, 0f, true)) soylendi.Add(id); }

    System.Collections.IEnumerator Gecikmeli(string id, Vector3 p, float t) { yield return new WaitForSeconds(t); Cal(id, p, 1f, 0f); }

    /// <summary>Düşmanın oyuncuya göre yönü: çatıda (≥2,2 m yukarıda), önde, sağda, solda.</summary>
    string YonSozu(Vector3 d)
    {
        if (d.y - oyuncu.position.y > 2.2f) return "b_m04";
        var f = d - oyuncu.position; f.y = 0; float aci = Vector3.SignedAngle(oyuncu.forward, f, Vector3.up);
        return Mathf.Abs(aci) < 40f ? "b_m01" : aci > 0 ? "b_m02" : "b_m03";
    }
}
