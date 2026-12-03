using UnityEngine;

// Silahlı şüpheli (polis baskını): Asker + Bot + Uyum üstüne davranış katmanı.
// Arketipler: Saldirgan (bağırınca öfkelenir, saldırır), Korkak (kaçar/saklanır, kolay teslim), Sinsi (çömelip pusu kurar),
//             Profesyonel (siper alır, geri çekilir), Delirmis (polise koşar).
// Teslim: silahı bırakır (delil), eller havada → diz çöker (eller başta). Kelepçe: diz çökmüş, eller arkada.
// Sahte teslim: polis görmezse silahına davranır (yerdeki silah yakınsa alır, değilse kaçar).
// Moral: vurulunca, arkadaşı ölünce, flaşta, kapı kırılınca düşer; ateş ederken artar. Polise silah doğrultmak "tehdit" sayılır (ROE).
[DefaultExecutionOrder(100)]
public class SupheliDavranis : MonoBehaviour
{
    public enum Arketip { Saldirgan, Korkak, Sinsi, Profesyonel, Delirmis }
    public Arketip arketip;
    Asker a; Bot b; Uyum u; Yuz yuz; Animator an;
    Transform kolS, onKolS, elS, kolG, onKolG, elG, bas, kalca;
    float pozAg, teslimT, sesT; int poz; Transform birakilanSilah; float perde;

    void Awake()
    {
        a = GetComponent<Asker>(); b = GetComponent<Bot>(); u = GetComponent<Uyum>(); yuz = GetComponent<Yuz>(); an = GetComponent<Animator>();
        if (an)
        {
            kolS = an.GetBoneTransform(HumanBodyBones.LeftUpperArm); onKolS = an.GetBoneTransform(HumanBodyBones.LeftLowerArm); elS = an.GetBoneTransform(HumanBodyBones.LeftHand);
            kolG = an.GetBoneTransform(HumanBodyBones.RightUpperArm); onKolG = an.GetBoneTransform(HumanBodyBones.RightLowerArm); elG = an.GetBoneTransform(HumanBodyBones.RightHand);
            bas = an.GetBoneTransform(HumanBodyBones.Head); kalca = an.GetBoneTransform(HumanBodyBones.Hips);
        }
        perde = 0.88f + Random.value * 0.2f;
        if (u)
        {
            u.supheli = true; u.Silahli = true; u.ad = a ? a.ad : name;
            u.moral = arketip switch { Arketip.Korkak => Random.Range(0.45f, 0.65f), Arketip.Saldirgan => Random.Range(0.7f, 0.9f), Arketip.Delirmis => 0.95f, Arketip.Profesyonel => Random.Range(0.75f, 0.9f), _ => Random.Range(0.6f, 0.85f) };
            u.sahteTeslimSansi = arketip == Arketip.Sinsi ? 0.3f : (arketip == Arketip.Saldirgan ? 0.15f : 0.06f);
            u.TeslimOldu += _ => Teslim(); u.Kelepcelendi += _ => { poz = 3; }; u.TeslimdenCikti += _ => TeslimdenCik();
        }
        if (a) a.oldu += (x, t) => { if (u) u.Etkisiz(); foreach (var d in FindObjectsByType<SupheliDavranis>(FindObjectsSortMode.None)) if (d != this && d.u && Vector3.Distance(d.transform.position, transform.position) < 12f) d.u.MoralDus(0.2f, 0.25f); };
        if (b && arketip == Arketip.Delirmis) b.cesur = true;
        if (b && arketip == Arketip.Korkak) b.cesur = false;
    }

    void Start() { if (yuz) yuz.bakisHedefi = Camera.main ? Camera.main.transform : null; }

    void Teslim()
    {
        teslimT = 0; poz = 1;
        if (b) b.enabled = false;
        var ag = GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ag && ag.isOnNavMesh) ag.isStopped = true;
        birakilanSilah = a ? a.SilahiBirak(transform.forward * 0.6f) : null;
        if (birakilanSilah && !birakilanSilah.GetComponent<Delil>()) birakilanSilah.gameObject.AddComponent<Delil>().ad = "Şüpheli silahı";
        if (u) u.Silahli = false;
        Soyle(Random.value < 0.5f ? "supheli_tamam" : "supheli_ates_etme");
    }

    void TeslimdenCik()
    {
        poz = 0;
        // yerdeki silahı yakınsa geri al, değilse kaçar (Bot silahsız modda)
        if (birakilanSilah && Vector3.Distance(birakilanSilah.position, transform.position) < 2.5f && a) { a.SilahiAl(birakilanSilah); Destroy(birakilanSilah.GetComponent<Delil>()); if (u) u.Silahli = true; }
        if (b) b.enabled = true;
        Soyle("supheli_defol");
    }

    void Soyle(string k) { if (Time.time - sesT < 3f) return; sesT = Time.time; Telsiz.Bagir(bas ? bas.position : transform.position + Vector3.up * 1.6f, k, 0.95f, perde); if (yuz) { yuz.konusma = 1f; Invoke(nameof(Sus), 1.4f); } }
    void Sus() { if (yuz) yuz.konusma = 0; }

    void Update()
    {
        if (!a || a.Olu || !u) return;
        // tehdit: polis gördüğü ve nişan aldığı sürece (ROE)
        if (b && b.enabled && b.Catisiyor && Time.time - b.SonAtes < 1.5f) u.SonTehdit = Time.time;
        if (b && b.enabled && b.Catisiyor) u.MoralArt(Time.deltaTime * 0.01f);
        if (yuz)
        {
            if (u.hal == Uyum.Hal.Serbest) { if (b && b.Catisiyor) yuz.Goster(arketip == Arketip.Korkak ? Yuz.Ifade.Korku : Yuz.Ifade.Bagir, 0.9f); else if (b && b.Alarmda) yuz.Goster(arketip == Arketip.Korkak ? Yuz.Ifade.Korku : Yuz.Ifade.Ofke, 0.5f); else yuz.Goster(Yuz.Ifade.Notr, 0); }
            yuz.Stres = u.stres;
        }
        if (u.hal == Uyum.Hal.Serbest && b && b.Catisiyor && Random.value < Time.deltaTime * 0.08f) Soyle(arketip == Arketip.Korkak ? "supheli_yaklasma" : "supheli_defol");
        if (u.hal == Uyum.Hal.Teslim)
        {
            teslimT += Time.deltaTime;
            poz = teslimT < 1.3f ? 1 : 2;
            a.Durum(teslimT < 1.3f ? "A_Rifle_Idle" : "B_crouch_firing", 0.35f);
        }
        else if (u.hal == Uyum.Hal.Kelepceli) a.Durum("B_crouch_firing", 0.3f);
    }

    // kemik pozu: eller havada / başta / arkada (Asker'in LateUpdate'inden sonra)
    void LateUpdate()
    {
        if (!a || a.Olu || !an || !bas) return;
        pozAg = Mathf.MoveTowards(pozAg, poz == 0 ? 0f : 1f, Time.deltaTime * 4f);
        if (pozAg <= 0.001f) return;
        foreach (int taraf in new[] { -1, 1 })
        {
            var ust = taraf < 0 ? kolS : kolG; var alt = taraf < 0 ? onKolS : onKolG; var el = taraf < 0 ? elS : elG;
            if (!ust || !alt || !el) continue;
            var sag = transform.right * taraf; Vector3 dirsek, hedef;
            if (poz == 1) { dirsek = (sag * 0.85f + Vector3.up * 0.5f).normalized; hedef = alt.position + (Vector3.up * 0.95f + sag * 0.1f).normalized * 0.28f; }
            else if (poz == 2) { dirsek = (sag * 0.8f + Vector3.up * 0.55f + transform.forward * 0.15f).normalized; hedef = bas.position + Vector3.up * 0.13f - transform.forward * 0.03f + sag * 0.02f; }
            else { dirsek = (sag * 0.35f - Vector3.up * 0.75f - transform.forward * 0.55f).normalized; hedef = (kalca ? kalca.position : transform.position + Vector3.up) - transform.forward * 0.22f + sag * 0.04f + Vector3.up * 0.05f; }
            var su = ust.rotation; var sa = alt.rotation;
            ust.rotation = Quaternion.FromToRotation(alt.position - ust.position, dirsek) * ust.rotation;
            alt.rotation = Quaternion.FromToRotation(el.position - alt.position, hedef - alt.position) * alt.rotation;
            ust.rotation = Quaternion.Slerp(su, ust.rotation, pozAg); alt.rotation = Quaternion.Slerp(sa, alt.rotation, pozAg);
        }
    }
}
