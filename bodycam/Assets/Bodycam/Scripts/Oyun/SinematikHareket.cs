using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>Motor içi sinematikte zamana bağlı hareket edenler (araç, kepenk, yürüyen ekip). VantaSinematik her karede Uygula(t) çağırır;
/// editörde kare kare kayıtta da aynı t verilir → her seferinde aynı görüntü (deterministik).</summary>
public interface ISinematikZaman { void Uygula(float t); void Bitti(); }

/// <summary>
/// Anahtar zamanlarda verilen noktalar arasında yumuşak hareket. İsteğe bağlı:
///  · yoneBak: hareket yönüne döner (yürüyen kişi)
///  · yuruKlip / durKlip: hareket ederken yürüme klibi, dururken bekleme klibi örneklenir (Animator kapalı, zaman tabanlı)
///  · oncesiGizli: ilk anahtardan önce görünmez (araçtan inen ekip)
///  · bitinceGizle: sinematik bitince kapanır (ekip brifinge gitti)
/// </summary>
public class SinematikHareket : MonoBehaviour, ISinematikZaman
{
    public float[] zaman = new float[0];
    public Vector3[] nokta = new Vector3[0];
    public bool yumusak = true, yoneBak, oncesiGizli, bitinceGizle;
    public AnimationClip yuruKlip, durKlip;
    public float adimHizi = 1.0f;   // yürüme klibinin oynatma hızı
    Renderer[] rs; Animator an; Quaternion sonYon; bool yonVar;
    PlayableGraph graf; AnimationClipPlayable pYuru, pDur; AnimationMixerPlayable mix; float yuruAgirlik;

    void Awake()
    {
        rs = GetComponentsInChildren<Renderer>(true); an = GetComponent<Animator>();
        if (an && (yuruKlip || durKlip))   // insansı (Humanoid) klipler Playables ile elle değerlendirilir (SampleAnimation insansı desteklemez)
        {
            an.applyRootMotion = false;
            graf = PlayableGraph.Create("Sinematik_" + name); graf.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mix = AnimationMixerPlayable.Create(graf, 2);
            AnimationPlayableOutput.Create(graf, "cikis", an).SetSourcePlayable(mix);
            if (yuruKlip) { pYuru = AnimationClipPlayable.Create(graf, yuruKlip); graf.Connect(pYuru, 0, mix, 0); }
            if (durKlip) { pDur = AnimationClipPlayable.Create(graf, durKlip); graf.Connect(pDur, 0, mix, 1); }
        }
    }
    void OnDestroy() { if (graf.IsValid()) graf.Destroy(); }

    Vector3 Konum(float t, out bool hareket)
    {
        hareket = false;
        if (nokta.Length == 0) return transform.position;
        if (t <= zaman[0]) return nokta[0];
        for (int i = 0; i + 1 < zaman.Length; i++)
        {
            if (t > zaman[i + 1]) continue;
            float u = Mathf.InverseLerp(zaman[i], zaman[i + 1], t); if (yumusak) u = u * u * (3 - 2 * u);
            hareket = (nokta[i + 1] - nokta[i]).sqrMagnitude > 1e-4f;
            return Vector3.Lerp(nokta[i], nokta[i + 1], u);
        }
        return nokta[nokta.Length - 1];
    }

    public void Uygula(float t)
    {
        if (rs == null) Awake();
        bool gorunur = !(oncesiGizli && zaman.Length > 0 && t < zaman[0]);
        foreach (var r in rs) if (r) r.enabled = gorunur;
        var p = Konum(t, out bool hareket);
        if (yoneBak)
        {
            var ileri = Konum(t + 0.25f, out _) - p; ileri.y = 0;
            if (ileri.sqrMagnitude > 1e-5f) { sonYon = Quaternion.LookRotation(ileri.normalized); yonVar = true; }
            if (yonVar) transform.rotation = sonYon;
        }
        if (graf.IsValid())
        {
            float faz = (GetInstanceID() & 7) * 0.13f;
            yuruAgirlik = hareket ? 1f : 0f;   // deterministik: hareket ederken yürüme, dururken bekleme
            if (pYuru.IsValid()) pYuru.SetTime((t * adimHizi + faz) % Mathf.Max(0.01f, yuruKlip.length));
            if (pDur.IsValid()) pDur.SetTime((t + faz) % Mathf.Max(0.01f, durKlip.length));
            mix.SetInputWeight(0, pYuru.IsValid() ? yuruAgirlik : 0f); mix.SetInputWeight(1, pDur.IsValid() ? 1f - yuruAgirlik : 0f);
            graf.Evaluate(0f);
        }
        transform.position = p;   // klip örneklemesi kökü oynatmasın diye en sonda
        if (yoneBak && yonVar) transform.rotation = sonYon;
    }

    public void Bitti() { if (bitinceGizle) gameObject.SetActive(false); }
}

/// <summary>Sinematikte kapı: verilen anda açılır (oyunda Kapi.Ac ile, editör kaydında kanat doğrudan döner); sinematik bitince kapanır.</summary>
public class SinematikKapi : MonoBehaviour, ISinematikZaman
{
    public Kapi kapi; public float acT = 0f, sure = 1.2f, derece = 95f; public Vector3 acanYonu = Vector3.forward;
    bool acildi;
    public void Uygula(float t)
    {
        if (!kapi || !kapi.kanat) return;
        if (Application.isPlaying) { if (!acildi && t >= acT) { acildi = true; kapi.Ac(kapi.transform.position - acanYonu, derece, derece / sure); } }
        else { float u = Mathf.Clamp01((t - acT) / sure); u = u * u * (3 - 2 * u); kapi.kanat.localRotation = Quaternion.Euler(0, derece * u, 0); }
    }
    public void Bitti() { if (kapi) kapi.Kapat(); }
}
