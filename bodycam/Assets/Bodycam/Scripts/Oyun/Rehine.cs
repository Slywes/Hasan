using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Rehine kipi: Silahlı Grup'un tuttuğu sivil. Özel Harekât'tan biri yanına gelip F'ye basınca (bot da olur) peşine takılır,
// kurtarma bölgesine ulaşınca raunt kazanılır. Götüren ölürse olduğu yerde çömelir. Kurşun her iki takımdan da işler;
// rehine ölürse raunt öldürmeyen takıma gider. Elleri başının üstünde (kemik düzeyinde poz).
public class Rehine : MonoBehaviour, IVurulabilir, IEtkilesim
{
    public static Rehine Ornek;
    public AnimationClip[] klipler;        // 0 çömel bekle, 1 yürü, 2 koş, 3 vurulma, 4 ayakta bekle
    public float can = 100f;
    public enum Hal { Bekliyor, Takip, Kurtarildi, Olu }
    public Hal hal = Hal.Bekliyor;
    public Transform Kurtarici { get; private set; }
    public bool Olu => hal == Hal.Olu;
    public int Takim => -2;
    public Transform Gogus => gogus ? gogus : transform;
    public static System.Action<Rehine, int> Oldu;   // (rehine, vuran takım)

    Animator an; PlayableGraph graf; AnimationMixerPlayable karisim; AnimationClipPlayable[] oyn; float[] ag = new float[0]; int durum = -1;
    NavMeshAgent ajan; Transform gogus, kafa; Rigidbody[] govdeler; float yolT, vurulmaT;

    void Awake()
    {
        Ornek = this;
        an = GetComponent<Animator>(); ajan = GetComponent<NavMeshAgent>();
        if (an) { gogus = an.GetBoneTransform(HumanBodyBones.Chest); kafa = an.GetBoneTransform(HumanBodyBones.Head); }
        govdeler = GetComponentsInChildren<Rigidbody>(); foreach (var r in govdeler) r.isKinematic = true;
        if (an && klipler != null && klipler.Length > 0)
        {
            graf = PlayableGraph.Create("Rehine"); graf.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var c = AnimationPlayableOutput.Create(graf, "c", an); karisim = AnimationMixerPlayable.Create(graf, klipler.Length);
            oyn = new AnimationClipPlayable[klipler.Length]; ag = new float[klipler.Length];
            for (int i = 0; i < klipler.Length; i++) { if (!klipler[i]) continue; oyn[i] = AnimationClipPlayable.Create(graf, klipler[i]); oyn[i].SetApplyFootIK(true); graf.Connect(oyn[i], 0, karisim, i); }
            c.SetSourcePlayable(karisim); graf.Play(); Durum(0);
        }
    }

    void Start()
    {
        if (ajan && !ajan.enabled) { ajan.enabled = true; if (NavMesh.SamplePosition(transform.position, out var h, 2f, ~0)) ajan.Warp(h.position); }
        if (ajan) ajan.isStopped = true;
    }

    void OnEnable() => Etkilesim.Ekle(this);
    void OnDisable() => Etkilesim.Cikar(this);
    void OnDestroy() { if (graf.IsValid()) graf.Destroy(); if (Ornek == this) Ornek = null; }

    void Durum(int i) { if (i == durum || oyn == null || i >= oyn.Length || !oyn[i].IsValid()) return; durum = i; if (i == 3) oyn[i].SetTime(0); }

    /// <summary>Götüren (oyuncu ya da Özel Harekât botu) rehineyi peşine takar.</summary>
    public void Goturmeye(Transform kim)
    {
        if (hal == Hal.Olu || hal == Hal.Kurtarildi) return;
        hal = Hal.Takip; Kurtarici = kim;
        if (ajan && ajan.isOnNavMesh) ajan.isStopped = false;
    }

    public void Birak() { if (hal == Hal.Takip) { hal = Hal.Bekliyor; Kurtarici = null; if (ajan && ajan.isOnNavMesh) ajan.isStopped = true; } }

    public void Kurtar() { hal = Hal.Kurtarildi; Kurtarici = null; if (ajan && ajan.isOnNavMesh) ajan.isStopped = true; }

    bool KurtariciCanli()
    {
        if (!Kurtarici) return false;
        var a = Kurtarici.GetComponent<Asker>(); if (a) return !a.Olu && a.gameObject.activeInHierarchy;
        var o = Kurtarici.GetComponent<OyuncuHedef>(); if (o) return !o.Olu;
        return true;
    }

    void Update()
    {
        if (hal == Hal.Olu) return;
        float dt = Time.deltaTime;
        // ağırlık geçişi
        for (int i = 0; i < ag.Length; i++) { ag[i] = Mathf.MoveTowards(ag[i], i == durum ? 1 : 0, dt * 5f); if (karisim.IsValid()) karisim.SetInputWeight(i, ag[i]); }
        vurulmaT -= dt;
        if (hal == Hal.Takip && !KurtariciCanli()) Birak();
        if (hal == Hal.Takip && ajan && ajan.isOnNavMesh)
        {
            var hedef = Kurtarici.position - Kurtarici.forward * 1.1f;
            float m = Vector3.Distance(transform.position, Kurtarici.position);
            ajan.speed = m > 4.5f ? 3.8f : 2.4f; ajan.stoppingDistance = 1.0f;
            yolT -= dt; if (yolT <= 0) { yolT = 0.3f; ajan.SetDestination(hedef); }
        }
        float v = ajan && ajan.enabled ? ajan.velocity.magnitude : 0;
        if (vurulmaT > 0) Durum(3);
        else if (hal == Hal.Bekliyor) Durum(0);
        else if (hal == Hal.Kurtarildi) Durum(v > 0.2f ? 1 : 4);
        else Durum(v > 3f ? 2 : (v > 0.15f ? 1 : 4));
        if (oyn != null)
        {
            if (oyn.Length > 1 && oyn[1].IsValid()) oyn[1].SetSpeed(Mathf.Clamp(v / 1.3f, 0.6f, 1.6f));
            if (oyn.Length > 2 && oyn[2].IsValid()) oyn[2].SetSpeed(Mathf.Clamp(v / 3.4f, 0.7f, 1.3f));
        }
    }

    // eller başın üstünde: üst kol yana-yukarı, ön kol başa doğru
    void LateUpdate()
    {
        if (hal == Hal.Olu || !an || hal == Hal.Kurtarildi) return;
        foreach (int taraf in new[] { -1, 1 })
        {
            var ust = an.GetBoneTransform(taraf < 0 ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
            var alt = an.GetBoneTransform(taraf < 0 ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
            var el = an.GetBoneTransform(taraf < 0 ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            if (!ust || !alt || !el || !kafa) continue;
            var sag = transform.right * taraf;
            var hedefUst = (sag * 0.8f + Vector3.up * 0.55f + transform.forward * 0.15f).normalized;
            ust.rotation = Quaternion.FromToRotation(alt.position - ust.position, hedefUst) * ust.rotation;
            var tepe = kafa.position + Vector3.up * 0.13f - transform.forward * 0.03f + sag * 0.02f;
            alt.rotation = Quaternion.FromToRotation(el.position - alt.position, tepe - alt.position) * alt.rotation;
        }
    }

    public void Vur(float hasar, Vector3 nokta, Vector3 yon, int vuranTakim)
    {
        if (hal == Hal.Olu) return;
        if (kafa && Vector3.Distance(nokta, kafa.position) < 0.16f) hasar = 999f;
        can -= hasar; vurulmaT = 0.45f;
        if (BodycamEfekt.Ornek) BodycamEfekt.Ornek.Kan(nokta, yon);
        if (can <= 0) Ol(nokta, yon, vuranTakim);
    }

    void Ol(Vector3 nokta, Vector3 yon, int vuranTakim)
    {
        hal = Hal.Olu; Kurtarici = null;
        if (graf.IsValid()) graf.Destroy(); if (an) an.enabled = false;
        if (ajan) ajan.enabled = false;
        foreach (var r in govdeler) { r.isKinematic = false; r.linearVelocity = yon * 1.2f; }
        if (OyunSes.Ornek) OyunSes.Ornek.Cal3B(OyunSes.Ornek.dusme, transform.position, 0.9f);
        Oldu?.Invoke(this, vuranTakim);
    }

    // ---------- oyuncu etkileşimi ----------
    public bool Uygun(Transform oyuncu, int takim)
    {
        var m = TakimMaci.Ornek; if (!m || m.SecilenMod != TakimMaci.Mod.Rehine || !m.Canli) return false;
        if (hal == Hal.Olu || hal == Hal.Kurtarildi || takim != TakimMaci.SALDIRAN_REHINE) return false;
        return !(hal == Hal.Takip && Kurtarici && Kurtarici != oyuncu && KurtariciCanli());
    }
    public string Ipucu => hal == Hal.Takip ? "Rehineye beklemesini söyle" : "Rehineyi götür";
    public float Sure => 0f;
    public Vector3 Konum => Gogus.position;
    public float Menzil => 1.9f;
    public void Tamam(Transform oyuncu)
    {
        if (hal == Hal.Takip && Kurtarici == oyuncu) { Birak(); return; }
        Goturmeye(oyuncu);
        if (OyunArayuz.Ornek) OyunArayuz.Ornek.Mesaj("REHİNE SENİ TAKİP EDİYOR\nKurtarma bölgesine götür", 3f);
    }
    public void Iptal() { }
    public void Ilerle(float oran) { }
}
