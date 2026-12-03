using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Sivil (polis baskını): her biri farklı kişilikte.
//   tip Donar: silah sesi/polis görünce olduğu yerde siner, titrer
//   tip Kacar: tehditten uzağa panikle koşar, sonra bir köşede siner
//   tip Saklanir: hızla siper alıp gizlenir, polise yakalanınca yalvarır
//   tip Uyumsuz: bağırır, söylenir, kolay teslim olmaz (polis bağırdıkça yumuşar)
//   tip Rehine: bağlı ya da diz çökmüş başlar, kaçamaz; kurtarılmayı bekler
// Bağırılınca: şaşırır → eller havada → diz çöker (eller başta). Kelepçe: diz çökmüş, eller arkada. Vurulursa düşer (ragdoll).
// Animasyonlar rol başına birden çok seçenek olabilir; her sivil kendi tohumuna göre farklı birini, farklı hızda oynatır.
// Yüz (Yuz) ve ses (Telsiz.Bagir) duruma göre değişir.
public class Sivil : MonoBehaviour, IVurulabilir
{
    public static readonly List<Sivil> Hepsi = new List<Sivil>();
    public enum Tip { Donar, Kacar, Saklanir, Uyumsuz, Rehine }
    public enum Rol { Bekle, Konus, Yuru, Kos, Sin, ElKaldir, DizCok, Kelepceli, Saskin, Yalvar, Vurulma, Oturma }
    public Tip tip;
    [System.Serializable] public class RolKlip { public Rol rol; public AnimationClip[] klipler; }
    public RolKlip[] animasyonlar = new RolKlip[0];
    public float can = 100f;
    public int Takim => -2;
    public bool Olu { get; private set; }

    Uyum uyum; Yuz yuz; Animator an; NavMeshAgent ajan; Rigidbody[] govdeler;
    PlayableGraph graf; AnimationMixerPlayable mix; readonly List<AnimationClipPlayable> oyn = new List<AnimationClipPlayable>();
    readonly Dictionary<Rol, int> secim = new Dictionary<Rol, int>(); float[] ag = new float[0]; int aktif = -1;
    enum D { Sakin, Panik, Sinmis, Teslim, Kelepceli, Olu }
    D d = D.Sakin; float durT, sesT, tepkiGecikme, perde; Vector3 tehdit; System.Random rnd;
    Transform kolS, onKolS, elS, kolG, onKolG, elG, bas; float pozAgirlik; int pozTur;   // 0 yok, 1 eller havada, 2 eller başta, 3 eller arkada

    void Awake()
    {
        rnd = new System.Random(GetInstanceID() * 7919);
        uyum = GetComponent<Uyum>(); yuz = GetComponent<Yuz>(); an = GetComponent<Animator>(); ajan = GetComponent<NavMeshAgent>();
        govdeler = GetComponentsInChildren<Rigidbody>(); foreach (var r in govdeler) r.isKinematic = true;
        perde = 0.9f + (float)rnd.NextDouble() * 0.22f;
        tepkiGecikme = 0.15f + (float)rnd.NextDouble() * 0.5f;
        if (uyum)
        {
            uyum.supheli = false;
            uyum.moral = tip == Tip.Uyumsuz ? 0.75f + R(0.2f) : (tip == Tip.Rehine ? 0.15f : 0.3f + R(0.35f));
            uyum.TeslimOldu += _ => TeslimOl(); uyum.Kelepcelendi += _ => { d = D.Kelepceli; durT = 0; };
        }
        if (an)
        {
            kolS = an.GetBoneTransform(HumanBodyBones.LeftUpperArm); onKolS = an.GetBoneTransform(HumanBodyBones.LeftLowerArm); elS = an.GetBoneTransform(HumanBodyBones.LeftHand);
            kolG = an.GetBoneTransform(HumanBodyBones.RightUpperArm); onKolG = an.GetBoneTransform(HumanBodyBones.RightLowerArm); elG = an.GetBoneTransform(HumanBodyBones.RightHand);
            bas = an.GetBoneTransform(HumanBodyBones.Head);
            GrafKur();
        }
        if (tip == Tip.Rehine) { d = D.Teslim; if (uyum) uyum.hal = Uyum.Hal.Teslim; }
    }
    float R(float m) => (float)rnd.NextDouble() * m;

    void OnEnable() { Hepsi.Add(this); OyunSes.SilahSesi += SesDuydu; }
    void OnDisable() { Hepsi.Remove(this); OyunSes.SilahSesi -= SesDuydu; }
    void OnDestroy() { if (graf.IsValid()) graf.Destroy(); }

    void Start()
    {
        if (ajan && !ajan.enabled) { ajan.enabled = true; if (NavMesh.SamplePosition(transform.position, out var h, 2f, ~0)) ajan.Warp(h.position); }
        if (ajan) { ajan.isStopped = true; ajan.speed = 1.3f; }
        if (yuz) yuz.bakisHedefi = Camera.main ? Camera.main.transform : null;
    }

    void GrafKur()
    {
        graf = PlayableGraph.Create("Sivil_" + name); graf.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        var o = AnimationPlayableOutput.Create(graf, "c", an);
        int n = 0; foreach (var rk in animasyonlar) if (rk.klipler != null) n += rk.klipler.Length;
        mix = AnimationMixerPlayable.Create(graf, Mathf.Max(1, n)); ag = new float[Mathf.Max(1, n)];
        int i = 0;
        foreach (var rk in animasyonlar)
        {
            if (rk.klipler == null || rk.klipler.Length == 0) continue;
            int sec = rnd.Next(rk.klipler.Length);                       // bu sivilin bu rol için seçtiği varyant
            for (int k = 0; k < rk.klipler.Length; k++)
            {
                var c = rk.klipler[k]; var p = AnimationClipPlayable.Create(graf, c); p.SetApplyFootIK(true);
                p.SetSpeed(0.88f + R(0.24f)); p.SetTime(R(c ? c.length : 1f));   // kişiye özgü hız ve faz
                graf.Connect(p, 0, mix, i); oyn.Add(p);
                if (k == sec) secim[rk.rol] = i;
                i++;
            }
        }
        o.SetSourcePlayable(mix); graf.Play();
        Oynat(tip == Tip.Rehine ? Rol.DizCok : (R(1f) < 0.35f ? Rol.Konus : Rol.Bekle));
    }

    bool Var(Rol r) => secim.ContainsKey(r);
    void Oynat(Rol r, bool bastan = false)
    {
        // rol yoksa yakın bir role düş
        if (!Var(r)) r = r switch { Rol.Konus => Rol.Bekle, Rol.DizCok => Var(Rol.Sin) ? Rol.Sin : Rol.Bekle, Rol.Kelepceli => Var(Rol.DizCok) ? Rol.DizCok : Rol.Sin, Rol.ElKaldir => Rol.Bekle, Rol.Yalvar => Var(Rol.DizCok) ? Rol.DizCok : Rol.Sin, Rol.Saskin => Rol.Bekle, Rol.Kos => Rol.Yuru, Rol.Oturma => Rol.Bekle, _ => Rol.Bekle };
        if (!Var(r)) return;
        int i = secim[r]; if (i == aktif && !bastan) return;
        aktif = i; if (bastan && i < oyn.Count) oyn[i].SetTime(0);
    }

    void SesDuydu(Vector3 p)
    {
        if (Olu || d == D.Kelepceli || d == D.Teslim) return;
        float m = Vector3.Distance(p, transform.position); if (m > 28f) return;
        tehdit = p; if (uyum) uyum.MoralDus(0.06f, 0.2f);
        if (d == D.Sakin) Invoke(nameof(Tepki), tepkiGecikme);
    }

    /// <summary>Polis bağırdı (oyuncu ya da takım): uyum zarı. Dışarıdan çağrılır (Bagirma).</summary>
    public void Bagirildi(Vector3 kaynak, int bakan)
    {
        if (Olu || !uyum) return;
        tehdit = kaynak;
        if (d == D.Sakin) Tepki();
        bool teslim = uyum.Bagirildi(kaynak, bakan, tip == Tip.Uyumsuz ? 0.09f : 0.2f);
        if (!teslim) Soyle(tip == Tip.Uyumsuz ? "sivil_defol" : "sivil_ne_oluyor");
    }

    void Tepki()
    {
        if (Olu || d != D.Sakin) return;
        Oynat(Rol.Saskin, true); durT = 0.6f;
        if (yuz) yuz.Goster(Yuz.Ifade.Saskin, 1f);
        switch (tip)
        {
            case Tip.Donar: d = D.Sinmis; break;
            case Tip.Uyumsuz: d = D.Panik; if (yuz) yuz.Goster(Yuz.Ifade.Ofke, 0.9f); Soyle("sivil_defol"); break;
            default: d = D.Panik; Soyle("sivil_yardim"); KacisNoktasi(); break;
        }
    }

    Vector3 kacis;
    void KacisNoktasi()
    {
        var uzak = transform.position - tehdit; uzak.y = 0; if (uzak.sqrMagnitude < 0.01f) uzak = -transform.forward;
        kacis = transform.position;
        for (int i = 0; i < 8; i++)
        {
            var p = transform.position + Quaternion.Euler(0, Random.Range(-70f, 70f), 0) * uzak.normalized * Random.Range(6f, 14f);
            if (NavMesh.SamplePosition(p, out var h, 3f, ~0)) { kacis = h.position; break; }
        }
        if (tip == Tip.Saklanir && Siper.Ara(transform.position, tehdit + Vector3.up * 1.3f, 9f, out var s)) kacis = s.gizlen;
    }

    void TeslimOl()
    {
        CancelInvoke(nameof(Tepki));
        d = D.Teslim; durT = 0; if (ajan && ajan.isOnNavMesh) ajan.isStopped = true;
        Oynat(Rol.ElKaldir, true); Soyle(R(1f) < 0.5f ? "rehine_tamam" : "rehine_yardim");
    }

    void Soyle(string anahtar) { if (Time.time - sesT < 3.5f) return; sesT = Time.time; Telsiz.Bagir(bas ? bas.position : transform.position + Vector3.up * 1.6f, anahtar, 0.9f, perde); if (yuz) { yuz.konusma = 1f; Invoke(nameof(Sus), 1.6f); } }
    void Sus() { if (yuz) yuz.konusma = 0f; }

    void Update()
    {
        if (Olu) return;
        float dt = Time.deltaTime; durT += dt;
        for (int i = 0; i < ag.Length; i++) { ag[i] = Mathf.MoveTowards(ag[i], i == aktif ? 1f : 0f, dt * 4f); if (mix.IsValid()) mix.SetInputWeight(i, ag[i]); }
        float v = ajan && ajan.enabled ? ajan.velocity.magnitude : 0f;
        switch (d)
        {
            case D.Sakin:
                pozTur = 0;
                if (PolisYakin(9f)) Tepki();
                break;
            case D.Panik:
                if (tip == Tip.Uyumsuz)
                {   // söylenir, polise döner, ara sıra geri adım
                    Bak(tehdit); pozTur = 0; Oynat(Rol.Bekle);
                    if (durT > 2.5f && R(1f) < dt) Soyle("sivil_defol");
                    break;
                }
                if (durT < 0.6f) break;   // şaşırma
                if (ajan && ajan.isOnNavMesh)
                {
                    ajan.isStopped = false; ajan.speed = 3.6f + R(0.8f); ajan.SetDestination(kacis);
                    Oynat(v > 2.2f ? Rol.Kos : Rol.Yuru);
                    if (!ajan.pathPending && ajan.remainingDistance < 0.8f) { d = D.Sinmis; durT = 0; ajan.isStopped = true; }
                }
                if (yuz) yuz.Goster(Yuz.Ifade.Korku, 1f);
                break;
            case D.Sinmis:
                if (ajan && ajan.isOnNavMesh) ajan.isStopped = true;
                Oynat(Rol.Sin); pozTur = 0;
                if (yuz) yuz.Karisim(Yuz.Ifade.Korku, 1f, Yuz.Ifade.Yalvar, 0.4f);
                if (durT > 4f && R(1f) < dt * 0.15f) Soyle("sivil_yardim");
                break;
            case D.Teslim:
                if (ajan && ajan.isOnNavMesh) ajan.isStopped = true;
                // eller havada → diz çök, eller başta
                if (durT < 1.4f && tip != Tip.Rehine) { Oynat(Rol.ElKaldir); pozTur = 1; }
                else { Oynat(Var(Rol.DizCok) ? Rol.DizCok : Rol.Sin); pozTur = 2; }
                Bak(tehdit);
                if (yuz) yuz.Karisim(Yuz.Ifade.Korku, 0.8f, Yuz.Ifade.Yalvar, 0.8f);
                break;
            case D.Kelepceli:
                if (ajan && ajan.isOnNavMesh) ajan.isStopped = true;
                Oynat(Rol.Kelepceli); pozTur = 3;
                if (yuz) yuz.Karisim(Yuz.Ifade.Korku, 0.35f, Yuz.Ifade.Yalvar, 0.3f);
                break;
        }
    }

    bool PolisYakin(float r)
    {
        var o = OyuncuHedef.Ornek; if (o && !o.Olu && o.takim == 0 && (o.transform.position - transform.position).sqrMagnitude < r * r) { tehdit = o.transform.position; return true; }
        return false;
    }

    void Bak(Vector3 p) { var f = p - transform.position; f.y = 0; if (f.sqrMagnitude > 0.05f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(f), 1f - Mathf.Exp(-Time.deltaTime * 3f)); }

    // kemik pozları: eller havada / başta / arkada (animasyon üstüne, ağırlıkla)
    void LateUpdate()
    {
        if (Olu || !an) return;
        pozAgirlik = Mathf.MoveTowards(pozAgirlik, pozTur == 0 ? 0f : 1f, Time.deltaTime * 4f);
        if (pozAgirlik <= 0.001f || !bas) return;
        foreach (int taraf in new[] { -1, 1 })
        {
            var ust = taraf < 0 ? kolS : kolG; var alt = taraf < 0 ? onKolS : onKolG; var el = taraf < 0 ? elS : elG;
            if (!ust || !alt || !el) continue;
            var sag = transform.right * taraf; Vector3 dirsekYon, elHedef;
            if (pozTur == 1) { dirsekYon = (sag * 0.85f + Vector3.up * 0.5f).normalized; elHedef = alt.position + (Vector3.up * 0.95f + sag * 0.1f).normalized * 0.28f; }      // eller havada
            else if (pozTur == 2) { dirsekYon = (sag * 0.8f + Vector3.up * 0.55f + transform.forward * 0.15f).normalized; elHedef = bas.position + Vector3.up * 0.13f - transform.forward * 0.03f + sag * 0.02f; }   // eller başta
            else { dirsekYon = (sag * 0.35f - Vector3.up * 0.75f - transform.forward * 0.55f).normalized; elHedef = an.GetBoneTransform(HumanBodyBones.Hips).position - transform.forward * 0.22f + sag * 0.04f + Vector3.up * 0.05f; }   // eller arkada
            var sUst = ust.rotation; var sAlt = alt.rotation;
            ust.rotation = Quaternion.FromToRotation(alt.position - ust.position, dirsekYon) * ust.rotation;
            alt.rotation = Quaternion.FromToRotation(el.position - alt.position, elHedef - alt.position) * alt.rotation;
            ust.rotation = Quaternion.Slerp(sUst, ust.rotation, pozAgirlik); alt.rotation = Quaternion.Slerp(sAlt, alt.rotation, pozAgirlik);
        }
    }

    public void Vur(float hasar, Vector3 nokta, Vector3 yon, int vuranTakim)
    {
        if (Olu) return;
        if (bas && Vector3.Distance(nokta, bas.position) < 0.15f) hasar = 999f;
        can -= hasar;
        if (BodycamEfekt.Ornek) BodycamEfekt.Ornek.Kan(nokta, yon);
        if (uyum) GorevKarne.Isabet(uyum, can <= 0 && vuranTakim == 0);
        if (can <= 0) { Ol(nokta, yon); return; }
        Oynat(Rol.Vurulma, true); durT = 0; if (yuz) yuz.Goster(Yuz.Ifade.Aci, 1f);
        if (d == D.Sakin) { tehdit = nokta - yon * 5f; Tepki(); }
    }

    void Ol(Vector3 nokta, Vector3 yon)
    {
        Olu = true; d = D.Olu; if (uyum) uyum.Etkisiz(); if (yuz) yuz.enabled = false;
        if (graf.IsValid()) graf.Destroy(); if (an) an.enabled = false; if (ajan) ajan.enabled = false;
        foreach (var r in govdeler) { r.isKinematic = false; r.linearVelocity = yon * 1.2f; }
        if (OyunSes.Ornek) OyunSes.Ornek.Cal3B(OyunSes.Ornek.dusme, transform.position, 0.9f);
    }
}
