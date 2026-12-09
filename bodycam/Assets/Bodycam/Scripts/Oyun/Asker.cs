using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Takım askeri (bot ya da ölünce izlenen arkadaş): humanoid animasyon karışımı, can, vuruş tepkisi, ragdoll, eldeki tüfek.
// Olu: savaş dışı (ölü ya da yerde yaralı); Yarali: yere yığılmış ama yaşıyor (Asker.Yarali.cs).
public partial class Asker : MonoBehaviour, IVurulabilir
{
    public int takim;
    public float can = 100f;
    public AnimationClip[] klipler;
    public Transform silah;                 // dünya tüfeği (kabza kökte, namlu +Z)
    public float namluBoyu = 0.45f;
    public string ad = "Asker";
    public bool Olu { get; private set; }
    /// <summary>Hikâye müttefiki (Marcus): vurulunca sendeler ama ölmez/yaralanmaz.</summary>
    public bool olumsuz;
    public int Takim => takim;
    public System.Action<Asker, int> oldu;  // (ölen, öldüren takım)

    Animator an; PlayableGraph graf; AnimationMixerPlayable karisim; AnimationClipPlayable[] oyn; float[] ag, hedefAg; bool grafVar; float gecisHiz = 4f;
    public string Durumu { get; private set; } = "";
    Transform sagEl, solEl, gogus, kafa, omurga; Rigidbody[] govdeler;
    float irkilme = -1; Vector3 irkilmeYon; Transform irkilmeKemik; float irkilmeGuc = 1f; public Vector3 nisanNoktasi; public float nisanAgirlik;
    public enum Uzuv { Govde, Kafa, Kol, Bacak }
    public float bacakYarasi, kolYarasi;    // sn: bacaktan vurulan topallar/yavaşlar, koldan vurulanın nişanı bozulur
    float tepme;
    // uzva göre tepkiler: kol sarkar (o koldan vurulunca), silah elden düşer, sendeleme (geri/yana itilme), topallama
    float kolSarkma; int kolTaraf;            // -1 sol, +1 sağ
    float sendeleme; Vector3 sendelemeYon;
    Vector3 sonSilahYon = Vector3.forward; Transform kalca;
    public bool Silahsiz { get; private set; }
    public Uzuv SonUzuv { get; private set; }
    bool olumAnim; float olumT;                 // ölüm animasyonu oynarken (ragdolldan önce)
    public bool Sendeliyor => sendeleme > 0;

    public Transform Kafa => kafa;
    public Transform Gogus => gogus;
    public Vector3 NamluUcu => silah ? silah.TransformPoint(0, 0.03f, namluBoyu) : (gogus ? gogus.position + transform.forward * 0.6f : transform.position + Vector3.up * 1.4f);
    public Vector3 NamluYonu => silah ? silah.forward : transform.forward;

    void Awake()
    {
        an = GetComponent<Animator>();
        sagEl = an.GetBoneTransform(HumanBodyBones.RightHand); solEl = an.GetBoneTransform(HumanBodyBones.LeftHand);
        gogus = an.GetBoneTransform(HumanBodyBones.UpperChest) ?? an.GetBoneTransform(HumanBodyBones.Chest);
        omurga = an.GetBoneTransform(HumanBodyBones.Spine); kafa = an.GetBoneTransform(HumanBodyBones.Head); kalca = an.GetBoneTransform(HumanBodyBones.Hips);
        govdeler = GetComponentsInChildren<Rigidbody>();
        foreach (var r in govdeler) { r.isKinematic = true; }
        GrafKur();
    }

    /// <summary>Takım arkadaşı (Marcus, ekip) oyuncunun kapsülünü durdurmasın: dar sokakta önüne geçip yolu kesiyordu. Mermiler yine çarpar.</summary>
    System.Collections.IEnumerator Start()
    {
        yield return null;   // OyuncuHedef.Ornek hazır olsun
        OyuncuyuEngelleme(transform);   // her asker (dost/düşman): yol ajanı fiziği yok sayıp kapsüle giriyor, oyuncu tepesine itiliyordu; mermi ışınları etkilenmez
    }

    void GrafKur()
    {
        if (grafVar || klipler == null || klipler.Length == 0 || an == null) return;
        graf = PlayableGraph.Create("Asker_" + name); graf.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        var cikis = AnimationPlayableOutput.Create(graf, "c", an);
        karisim = AnimationMixerPlayable.Create(graf, klipler.Length);
        oyn = new AnimationClipPlayable[klipler.Length]; ag = new float[klipler.Length]; hedefAg = new float[klipler.Length];
        for (int i = 0; i < klipler.Length; i++) { oyn[i] = AnimationClipPlayable.Create(graf, klipler[i]); oyn[i].SetApplyFootIK(true); graf.Connect(oyn[i], 0, karisim, i); }
        cikis.SetSourcePlayable(karisim); graf.Play(); grafVar = true;
        Durum(klipler[0].name, 0.01f);
    }

    int Indeks(string a)
    {
        // Mixamo karşılığı varsa onu kullan (daha akıcı, motion-capture); yoksa eski klip
        if (MIXAMO.TryGetValue(a, out var m)) { int j = IndeksHam(m); if (j >= 0) return j; }
        return IndeksHam(a);
    }
    int IndeksHam(string a) { for (int i = 0; i < klipler.Length; i++) if (klipler[i] && klipler[i].name == a) return i; return -1; }
    static readonly System.Collections.Generic.Dictionary<string, string> MIXAMO = new System.Collections.Generic.Dictionary<string, string> {
        { "A_Rifle_Idle", "Rifle Idle" }, { "A_Walk_With_Rifle", "Rifle Walk" }, { "A_Rifle_Run_1", "Rifle Run" }, { "A_Rifle_Aiming_Idle", "Rifle Aiming Idle" },
        { "B_standing_firing", "Firing Rifle" }, { "B_crouch_firing", "Idle Crouching Aiming" }, { "B_throwing_nade", "Toss Grenade" }, { "A_Kicking", "Kicking" },
        { "B_death_from_front_headshot", "Death From Front Headshot" }, { "B_dying", "Dying" } };

    public void Durum(string a, float gecis = 0.25f, bool bastan = false)
    {
        if (!grafVar || Olu || a == Durumu && !bastan) return;
        int k = Indeks(a); if (k < 0) return;
        for (int i = 0; i < hedefAg.Length; i++) hedefAg[i] = i == k ? 1 : 0;
        gecisHiz = 1f / Mathf.Max(0.02f, gecis);
        if (bastan || a != Durumu) oyn[k].SetTime(bastan ? 0 : oyn[k].GetTime());
        Durumu = a;
    }

    public void Hiz(string a, float h) { int k = Indeks(a); if (k >= 0 && grafVar) oyn[k].SetSpeed(h); }

    void Update()
    {
        if (olumAnim) { olumT -= Time.deltaTime; if (olumT <= 0) RagdollaGec(olumNokta, olumYon); }
        if (Yarali) YaraliGuncelle();
        if (!grafVar || Olu && !olumAnim && !Yarali) return;
        float top = 0;
        for (int i = 0; i < ag.Length; i++) { ag[i] = Mathf.MoveTowards(ag[i], hedefAg[i], Time.deltaTime * gecisHiz); top += ag[i]; }
        for (int i = 0; i < ag.Length; i++) karisim.SetInputWeight(i, top > 0 ? ag[i] / top : 0);
    }

    void LateUpdate()
    {
        if (Yarali) { YaraliPoz(); return; }
        if (Olu) return;
        AyakIK();
        // nişan: gövde (omurga + göğüs) hedefe doğru eğilir/döner
        if (nisanAgirlik > 0.01f && omurga && gogus)
        {
            var yon = nisanNoktasi - gogus.position;
            var ileri = transform.forward;
            float yaw = Vector3.SignedAngle(Vector3.ProjectOnPlane(ileri, Vector3.up), Vector3.ProjectOnPlane(yon, Vector3.up), Vector3.up);
            float pitch = -Mathf.Atan2(yon.y, new Vector2(yon.x, yon.z).magnitude) * Mathf.Rad2Deg;
            yaw = Mathf.Clamp(yaw, -50, 50); pitch = Mathf.Clamp(pitch, -40, 40);
            var q = Quaternion.AngleAxis(yaw * 0.5f * nisanAgirlik, Vector3.up) * Quaternion.AngleAxis(pitch * 0.5f * nisanAgirlik, transform.right);
            omurga.rotation = q * omurga.rotation; gogus.rotation = q * gogus.rotation;
        }
        bacakYarasi = Mathf.Max(0, bacakYarasi - Time.deltaTime); kolYarasi = Mathf.Max(0, kolYarasi - Time.deltaTime);
        if (irkilme >= 0)
        {
            // vuruş tepkisi: isabet alan uzuv darbe yönünde savrulur, gövde ve baş sarsılır (0,3 sn)
            irkilme += Time.deltaTime; float k = Mathf.Sin(Mathf.Clamp01(irkilme / 0.3f) * Mathf.PI) * irkilmeGuc;
            var eksen = Vector3.Cross(Vector3.up, irkilmeYon).normalized;
            if (gogus) gogus.rotation = Quaternion.AngleAxis(12f * k, eksen) * gogus.rotation;
            if (kafa) kafa.rotation = Quaternion.AngleAxis(16f * k, eksen) * kafa.rotation;
            if (irkilmeKemik && irkilmeKemik != gogus && irkilmeKemik != kafa) irkilmeKemik.rotation = Quaternion.AngleAxis(35f * k, eksen) * irkilmeKemik.rotation;
            if (irkilme > 0.3f) irkilme = -1;
        }
        // bacak yarası: diz hafif bükük, gövde öne eğik; yürürken topallar (her adımda kalça çöker, gövde yana yatar)
        if (bacakYarasi > 0 && omurga) omurga.rotation = Quaternion.AngleAxis(10f * Mathf.Clamp01(bacakYarasi), transform.right) * omurga.rotation;
        var ajan = GetComponent<UnityEngine.AI.NavMeshAgent>(); float yurHiz = ajan && ajan.enabled ? ajan.velocity.magnitude : 0f;
        if (bacakYarasi > 0 && kalca && yurHiz > 0.2f)
        {
            float faz = Time.time * 7.5f, cokme = Mathf.Max(0, Mathf.Sin(faz));
            kalca.position += Vector3.down * cokme * 0.06f * Mathf.Clamp01(bacakYarasi);
            if (omurga) omurga.rotation = Quaternion.AngleAxis(cokme * 7f, transform.forward) * omurga.rotation;
        }
        // sendeleme: darbe yönünde gövde geriye/yana savrulur, birkaç adım geri itilir (0,55 sn)
        if (sendeleme > 0)
        {
            sendeleme -= Time.deltaTime; float u = 1f - Mathf.Clamp01(sendeleme / 0.55f), egri = Mathf.Sin(u * Mathf.PI);
            var eksen = Vector3.Cross(Vector3.up, sendelemeYon).normalized;
            if (omurga) omurga.rotation = Quaternion.AngleAxis(16f * egri, eksen) * omurga.rotation;
            if (kalca) kalca.position += sendelemeYon * 0.06f * egri;
            if (ajan && ajan.enabled && ajan.isOnNavMesh && u < 0.5f) ajan.Move(sendelemeYon * Time.deltaTime * 1.3f * (1f - u * 2f));
        }
        // kol sarkması: vurulan kolun üst kolu aşağı düşer, ön kol gevşer
        if (kolSarkma > 0 && an)
        {
            kolSarkma -= Time.deltaTime;
            float w = Mathf.Clamp01((2.6f - kolSarkma) / 0.12f) * Mathf.Clamp01(kolSarkma / 0.5f);
            var ust = an.GetBoneTransform(kolTaraf < 0 ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
            var alt = an.GetBoneTransform(kolTaraf < 0 ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
            if (ust && alt)
            {
                var simdi = (alt.position - ust.position).normalized;
                var hedef = (Vector3.down + transform.forward * 0.15f + transform.right * kolTaraf * 0.1f).normalized;
                ust.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(simdi, hedef), w * 0.9f) * ust.rotation;
                var el = an.GetBoneTransform(kolTaraf < 0 ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                if (el) { var s2 = (el.position - alt.position).normalized; alt.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(s2, hedef), w * 0.8f) * alt.rotation; }
            }
        }
        tepme = Mathf.MoveTowards(tepme, 0, Time.deltaTime * 12f);
        SilahYerlestir();
    }

    // ---- ayak IK ----
    float kalcaIn;
    void AyakIK()
    {
        if (!an || !kalca) return;
        var ajan = GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ajan && ajan.enabled && ajan.velocity.magnitude > 3f) return;   // koşarken gerek yok
        var sol = (an.GetBoneTransform(HumanBodyBones.LeftUpperLeg), an.GetBoneTransform(HumanBodyBones.LeftLowerLeg), an.GetBoneTransform(HumanBodyBones.LeftFoot));
        var sag = (an.GetBoneTransform(HumanBodyBones.RightUpperLeg), an.GetBoneTransform(HumanBodyBones.RightLowerLeg), an.GetBoneTransform(HumanBodyBones.RightFoot));
        if (!sol.Item3 || !sag.Item3) return;
        float taban = transform.position.y;
        float Fark(Transform ayak, out Vector3 hedef)
        {
            hedef = ayak.position; float yuk = ayak.position.y - taban;               // animasyondaki ayak yüksekliği (düz zemine göre)
            if (!Physics.Raycast(ayak.position + Vector3.up * 0.55f, Vector3.down, out var h, 1.3f, ~0, QueryTriggerInteraction.Ignore) || h.collider.transform.IsChildOf(transform)) return 0f;
            hedef = new Vector3(ayak.position.x, h.point.y + yuk, ayak.position.z);
            return Mathf.Clamp(hedef.y - ayak.position.y, -0.45f, 0.45f);
        }
        float fs = Fark(sol.Item3, out var hs), fg = Fark(sag.Item3, out var hg);
        float istenen = Mathf.Min(0f, Mathf.Min(fs, fg));
        kalcaIn = Mathf.Lerp(kalcaIn, istenen, 1f - Mathf.Exp(-Time.deltaTime * 12f));
        if (Mathf.Abs(kalcaIn) < 0.005f && Mathf.Abs(fs) < 0.02f && Mathf.Abs(fg) < 0.02f) return;
        kalca.position += Vector3.up * kalcaIn;
        IkiKemik(sol.Item1, sol.Item2, sol.Item3, hs);
        IkiKemik(sag.Item1, sag.Item2, sag.Item3, hg);
    }

    /// <summary>İki kemikli IK: üst-alt bacak, uç (ayak) hedefe; diz karakterin önüne doğru bükülür.</summary>
    void IkiKemik(Transform ust, Transform alt, Transform uc, Vector3 hedef)
    {
        if (!ust || !alt || !uc) return;
        float a = Vector3.Distance(ust.position, alt.position), b = Vector3.Distance(alt.position, uc.position);
        var h = hedef - ust.position; float c = Mathf.Clamp(h.magnitude, Mathf.Abs(a - b) + 0.01f, a + b - 0.005f);
        var d = h.normalized;
        var ipucu = Vector3.ProjectOnPlane(transform.forward, d).normalized; if (ipucu.sqrMagnitude < 0.01f) ipucu = transform.forward;
        float cosA = Mathf.Clamp((a * a + c * c - b * b) / (2f * a * c), -1f, 1f), sinA = Mathf.Sqrt(1f - cosA * cosA);
        var dizHedef = ust.position + (d * cosA + ipucu * sinA) * a;
        ust.rotation = Quaternion.FromToRotation(alt.position - ust.position, dizHedef - ust.position) * ust.rotation;
        alt.rotation = Quaternion.FromToRotation(uc.position - alt.position, hedef - alt.position) * alt.rotation;
    }

    // tüfek: kabza sağ elde, namlu sol ele doğru (animasyon paketleri tüfekle kaydedildi; eller zaten tutuş pozunda)
    void SilahYerlestir()
    {
        if (!silah || !sagEl || !solEl) return;
        var ileri = (solEl.position - sagEl.position);
        if (ileri.sqrMagnitude < 1e-4f) return;
        ileri.Normalize();
        if (kolSarkma > 0) ileri = Vector3.Slerp(sonSilahYon, (transform.forward * 0.6f + Vector3.down * 0.8f).normalized, 0.5f).normalized;   // tek elle: namlu aşağı sarkar
        else sonSilahYon = ileri;
        var yukari = Vector3.ProjectOnPlane(gogus ? gogus.up : Vector3.up, ileri).normalized;
        if (yukari.sqrMagnitude < 0.01f) yukari = Vector3.up;
        silah.rotation = Quaternion.AngleAxis(-tepme * 6f, Vector3.Cross(ileri, yukari)) * Quaternion.LookRotation(ileri, yukari);
        silah.position = sagEl.position - ileri * 0.02f - silah.forward * tepme * 0.03f;
    }

    public void AtesTepme() { tepme = 1f; }
    public void Tekmele() => Durum("A_Kicking", 0.1f, true);

    /// <summary>İsabet noktasına en yakın kemiğe göre uzuv.</summary>
    (Uzuv, Transform) UzuvBul(Vector3 nokta)
    {
        Transform en = null; float d = float.MaxValue; Uzuv u = Uzuv.Govde;
        foreach (var (b, uz) in new[] { (HumanBodyBones.Head, Uzuv.Kafa), (HumanBodyBones.Neck, Uzuv.Kafa), (HumanBodyBones.Chest, Uzuv.Govde), (HumanBodyBones.Spine, Uzuv.Govde), (HumanBodyBones.Hips, Uzuv.Govde),
                                       (HumanBodyBones.LeftUpperArm, Uzuv.Kol), (HumanBodyBones.LeftLowerArm, Uzuv.Kol), (HumanBodyBones.RightUpperArm, Uzuv.Kol), (HumanBodyBones.RightLowerArm, Uzuv.Kol),
                                       (HumanBodyBones.LeftUpperLeg, Uzuv.Bacak), (HumanBodyBones.LeftLowerLeg, Uzuv.Bacak), (HumanBodyBones.RightUpperLeg, Uzuv.Bacak), (HumanBodyBones.RightLowerLeg, Uzuv.Bacak) })
        {
            var t = an ? an.GetBoneTransform(b) : null; if (!t) continue;
            var c = t.childCount > 0 ? (t.position + t.GetChild(0).position) * 0.5f : t.position;   // kemiğin ortası
            float e = (c - nokta).sqrMagnitude; if (e < d) { d = e; en = t; u = uz; }
        }
        return (u, en);
    }

    /// <summary>Ses/söz sistemleri için: asker vuruldu (ölmeden) / öldü.</summary>
    public static System.Action<Asker> VurulduOlay, OlduOlay;
    public int SonVuranTakim { get; private set; } = -1; public Vector3 SonOlumNokta { get; private set; }

    public void Vur(float hasar, Vector3 nokta, Vector3 yon, int vuranTakim)
    {
        if (vuranTakim == takim) return;
        if (!Olu && !Yarali) VurulduOlay?.Invoke(this);
        if (Yarali) { YaraliVur(hasar, nokta, yon, vuranTakim); return; }
        if (Olu) { var (cu, ck) = UzuvBul(nokta); if (cu != Uzuv.Govde && ck && Balistik.Parcalar(hasar)) Parcala(ck, nokta, yon); CesetVur(nokta, yon); return; }   // cesette de kopar
        var (uzuv, kemik) = UzuvBul(nokta); SonUzuv = uzuv;
        float onceki = can;
        switch (uzuv)
        {
            case Uzuv.Kafa: can = 0; break;                                                   // kafa: anında
            case Uzuv.Bacak: can -= hasar * 0.7f; bacakYarasi = 6f; sendeleme = 0.55f; sendelemeYon = Duz(yon) * 0.6f + transform.forward * -0.2f; break;   // dizi çöker, topallar
            case Uzuv.Kol:
                can -= hasar * 0.6f; kolYarasi = 3f; kolSarkma = 2.6f;
                kolTaraf = kemik && (kemik == an.GetBoneTransform(HumanBodyBones.LeftUpperArm) || kemik == an.GetBoneTransform(HumanBodyBones.LeftLowerArm)) ? -1 : 1;
                if (can > 0 && Random.value < (kolTaraf > 0 ? 0.5f : 0.25f)) SilahDusur(yon);   // tetik eli vurulursa silah çoğu zaman düşer
                break;
            default: can -= hasar; sendeleme = 0.45f; sendelemeYon = Duz(yon); break;            // gövde: geri sendeler
        }
        Istatistik.Hasar(ad, onceki - Mathf.Max(0, can)); if (can <= 0) Istatistik.KafaVurusu = uzuv == Uzuv.Kafa;
        if (BodycamEfekt.Ornek) { BodycamEfekt.Ornek.Kan(nokta, yon); if (uzuv == Uzuv.Kafa) BodycamEfekt.Ornek.Kan(nokta + yon * 0.1f, yon); }
        EtSesi(nokta, uzuv == Uzuv.Kafa);
        irkilme = 0; irkilmeYon = yon; irkilmeKemik = kemik; irkilmeGuc = uzuv == Uzuv.Kafa ? 1.6f : 1f;
        if (olumsuz) { can = Mathf.Max(can, 40f); var bt = GetComponent<Bot>(); if (bt) bt.Vuruldu(yon); return; }   // hikâye müttefiki ölmez
        if (uzuv != Uzuv.Govde && kemik && Balistik.Parcalar(hasar)) { Parcala(kemik, nokta, yon); if (uzuv != Uzuv.Kafa) can -= 35f; }   // pompalı yakın / keskin: uzuv kopar (kan kaybı)
        if (YaralanmaliMi(uzuv, onceki)) { Yaralan(nokta, yon, vuranTakim); return; }
        if (can <= 0) Ol(nokta, yon * (uzuv == Uzuv.Kafa ? 1.3f : 1f), vuranTakim);
        else { var bot = GetComponent<Bot>(); if (bot) bot.Vuruldu(yon); var uy = GetComponent<Uyum>(); if (uy) uy.MoralDus(uzuv == Uzuv.Kafa ? 0.5f : 0.3f, 0.3f); }
    }

    /// <summary>İtilme (tekme, kapı çarpması, yakın patlama): sendeler, gövde sarsılır; az hasar.</summary>
    public void Itil(Vector3 yon, float hasar)
    {
        if (Olu) return;
        sendeleme = 0.6f; sendelemeYon = Duz(yon); irkilme = 0; irkilmeYon = yon; irkilmeKemik = gogus; irkilmeGuc = 1.2f;
        if (hasar > 0 && !olumsuz) { float onceki = can; can -= hasar; Istatistik.Hasar(ad, onceki - Mathf.Max(0, can)); if (can <= 0) Ol(transform.position + Vector3.up, yon, -1); }
    }

    static Vector3 Duz(Vector3 v) { v.y = 0; return v.sqrMagnitude > 1e-4f ? v.normalized : Vector3.zero; }

    /// <summary>Teslim olurken silahı yere bırakır (delil olur). Dönüş: bırakılan silah.</summary>
    public Transform SilahiBirak(Vector3 itme)
    {
        if (!silah || Silahsiz) return null;
        var s = silah; SilahDusur(itme * 0.4f); return s;
    }

    /// <summary>Yerdeki silahını geri alır (sahte teslim).</summary>
    public void SilahiAl(Transform s)
    {
        if (!s) return;
        var fn = s.GetComponent<FizikNesne>(); if (fn) Destroy(fn);
        var rb = s.GetComponent<Rigidbody>(); if (rb) Destroy(rb);
        s.SetParent(transform, true); silah = s; Silahsiz = false;
    }

    /// <summary>Silah elden düşer (koldan vuruş): fizikli düşer, asker silahsız kalır (kaçar, ateş edemez).</summary>
    void SilahDusur(Vector3 yon)
    {
        if (!silah || Silahsiz) return;
        var dusen = silah;
        Silahsiz = true;
        silah.SetParent(null, true); Destroy(silah.gameObject, 30f);
        if (!silah.GetComponent<Collider>()) { var bc = silah.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0, namluBoyu * 0.4f); bc.size = new Vector3(0.06f, 0.15f, namluBoyu * 1.6f); }
        OyuncuyuEngelleme(silah); var rb = silah.gameObject.AddComponent<Rigidbody>(); rb.mass = 3.5f; rb.linearVelocity = yon * 1.2f + Vector3.up * 0.6f; rb.angularVelocity = Random.insideUnitSphere * 6f;
        silah = null;
        if (OyunSes.Ornek) OyunSes.Ornek.Cal3B(OyunSes.Ornek.dusme, transform.position, 0.5f);
        // düşen silah yüzeyde metal çınlaması çıkarır; baskında delil olur
        var fn = dusen.gameObject.AddComponent<FizikNesne>(); fn.malzeme = Malzeme.Metal; fn.agirlik = FizikNesne.Agirlik.Hafif; fn.tasinabilir = false;
        if (GetComponent<Uyum>() && !dusen.GetComponent<Delil>()) dusen.gameObject.AddComponent<Delil>().ad = "Şüpheli silahı";
    }

    /// <summary>Yere düşen silah oyuncunun yolunu kapatmasın (üstünden geçilir); mermi ve fizik yine çarpar.</summary>
    static void OyuncuyuEngelleme(Transform t)
    {
        var oy = OyuncuHedef.Ornek ? OyuncuHedef.Ornek.GetComponent<CharacterController>() : null;
        if (oy && t) foreach (var c in t.GetComponentsInChildren<Collider>()) if (c) Physics.IgnoreCollision(c, oy, true);
    }

    void Ol(Vector3 nokta, Vector3 yon, int vuranTakim)
    {
        // yaralıyken ölüm: istatistik ve olay yaralanınca yazıldıysa ikinci kez yazılmaz
        bool sayildi = Yarali && yaraliSayildi; bool yaralidan = Yarali; Yarali = false;
        Olu = true; nisanAgirlik = 0; if (!sayildi) Istatistik.Olum(ad, takim);
        SonVuranTakim = vuranTakim; SonOlumNokta = nokta;
        OlduOlay?.Invoke(this);
        var ag = GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ag) ag.enabled = false;
        // ölüm animasyonu seçimi: önden vurulduysa ve klip varsa kısa animasyon, sonra ragdoll
        bool onden = Vector3.Dot(Duz(yon), transform.forward) < 0.2f;
        string klip = null;
        float yan = Vector3.Dot(Duz(yon), transform.right);
        if (SonUzuv == Uzuv.Kafa) klip = onden ? (Random.value < 0.7f ? "B_death_from_front_headshot" : null) : (IndeksHam("Death From Back Headshot") >= 0 ? "Death From Back Headshot" : null);
        else if (!onden && IndeksHam("Death From The Back") >= 0 && Random.value < 0.7f) klip = Random.value < 0.5f ? "Death From The Back" : "Falling Forward Death";   // arkadan: öne kapaklanır
        else if (Mathf.Abs(yan) > 0.6f && IndeksHam("Death From Right") >= 0 && Random.value < 0.6f) klip = "Death From Right";
        else if (onden && SonUzuv == Uzuv.Govde && IndeksHam("Falling Back Death") >= 0 && Random.value < 0.4f) klip = "Falling Back Death";
        else if (Durumu == "B_crouch_firing") klip = "B_crouch_death";
        else if (SonUzuv == Uzuv.Bacak) klip = "B_dying";
        else klip = Random.value < 0.6f ? (onden ? "B_dying" : null) : null;
        if (yaralidan) klip = null;   // zaten yerde: doğrudan gevşer
        if (klip != null && grafVar && Indeks(klip) >= 0)
        {
            olumAnim = true; olumT = SonUzuv == Uzuv.Kafa ? 0.35f : Random.Range(0.55f, 0.85f); if (!klip.StartsWith("B_")) olumT = Random.Range(1.0f, 1.5f);   // Mixamo yönlü ölüm: düşüşün çoğu animasyonla, sonra ragdoll
            int k = Indeks(klip); for (int i = 0; i < hedefAg.Length; i++) hedefAg[i] = i == k ? 1 : 0;
            gecisHiz = 1f / 0.1f; oyn[k].SetTime(0); oyn[k].SetSpeed(1f); Durumu = klip;
            olumNokta = nokta; olumYon = yon * 0.5f;
        }
        else RagdollaGec(nokta, yon);
        if (silah)
        {
            silah.SetParent(null, true); Destroy(silah.gameObject, 30f);
            if (!silah.GetComponent<Collider>()) { var bc = silah.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0, namluBoyu * 0.4f); bc.size = new Vector3(0.06f, 0.15f, namluBoyu * 1.6f); }
            OyuncuyuEngelleme(silah); var rb = silah.gameObject.AddComponent<Rigidbody>(); rb.mass = 3.5f; rb.linearVelocity = yon * 1.5f + Vector3.up; rb.angularVelocity = Random.insideUnitSphere * 5f;
            var fn = silah.gameObject.AddComponent<FizikNesne>(); fn.malzeme = Malzeme.Metal; fn.tasinabilir = false;
            silah = null;
        }
        if (OyunSes.Ornek && !yaralidan) OyunSes.Ornek.Cal3B(OyunSes.Ornek.dusme, transform.position, 0.9f);
        if (!yaralidan) Invoke(nameof(KanGolu), 1.4f);
        if (!sayildi) oldu?.Invoke(this, vuranTakim);
        if (takim != 0 && !GetComponent<CesetMermi>()) gameObject.AddComponent<CesetMermi>();   // üstü aranabilir: mermi
    }

    Vector3 olumNokta, olumYon;
    void RagdollaGec(Vector3 nokta, Vector3 yon)
    {
        olumAnim = false;
        if (grafVar) { graf.Destroy(); grafVar = false; }
        if (an) an.enabled = false;
        foreach (var r in govdeler) { r.isKinematic = false; r.linearVelocity = yon * 1.2f; }
        // ölü beden oyuncuyu durdurmasın (dar sokakta yolu kapatıyordu): oyuncunun karakter denetleyicisiyle çarpışma yok, mermiler yine isabet eder
        var oy = OyuncuHedef.Ornek ? OyuncuHedef.Ornek.GetComponent<CharacterController>() : null;
        if (oy) foreach (var c in GetComponentsInChildren<Collider>()) if (c && c != oy) Physics.IgnoreCollision(c, oy, true);
        Rigidbody en = null; float d = float.MaxValue;
        foreach (var r in govdeler) { float e = (r.worldCenterOfMass - nokta).sqrMagnitude; if (e < d) { d = e; en = r; } }
        if (en) en.AddForceAtPosition(yon * 45f, nokta, ForceMode.Impulse);
    }

    void KanGolu() { var k = an ? an.GetBoneTransform(HumanBodyBones.Chest) : null; if (BodycamEfekt.Ornek && k) BodycamEfekt.Ornek.KanGolu(k.position, 1.1f); }

    void OnDestroy() { if (grafVar) graf.Destroy(); }

    // ---------- humanoid ragdoll (editörden) ----------
    public static void RagdollKur(GameObject kok)
    {
        var an = kok.GetComponent<Animator>();
        Transform B(HumanBodyBones b) => an.GetBoneTransform(b);
        var govde = new Dictionary<Transform, Rigidbody>();
        Rigidbody Ekle(Transform t, float kutle, Transform eb, float sw, float twL, float twH)
        {
            if (!t) return null;
            var rb = t.gameObject.AddComponent<Rigidbody>(); rb.mass = kutle; rb.isKinematic = true; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.linearDamping = 0.05f; rb.angularDamping = 0.9f; govde[t] = rb;
            if (eb && govde.ContainsKey(eb))
            {
                var j = t.gameObject.AddComponent<CharacterJoint>(); j.connectedBody = govde[eb]; j.enableProjection = true;
                j.lowTwistLimit = new SoftJointLimit { limit = twL }; j.highTwistLimit = new SoftJointLimit { limit = twH };
                j.swing1Limit = new SoftJointLimit { limit = sw }; j.swing2Limit = new SoftJointLimit { limit = sw };
            }
            return rb;
        }
        void Kapsul(Transform a, Transform b, float r)
        {
            if (!a || !b) return;
            var c = a.gameObject.AddComponent<CapsuleCollider>();
            Vector3 y = a.InverseTransformPoint(b.position); float olc = a.lossyScale.x;
            int ek = 0; float m = Mathf.Abs(y.x); if (Mathf.Abs(y.y) > m) { ek = 1; m = Mathf.Abs(y.y); } if (Mathf.Abs(y.z) > m) { ek = 2; m = Mathf.Abs(y.z); }
            c.direction = ek; c.center = y * 0.5f; c.height = m + 2 * r / olc; c.radius = r / olc;
        }
        void Kure(Transform a, Vector3 dunya, float r) { if (!a) return; var c = a.gameObject.AddComponent<SphereCollider>(); c.center = a.InverseTransformPoint(dunya); c.radius = r / a.lossyScale.x; }
        var kalca = B(HumanBodyBones.Hips); var gog = B(HumanBodyBones.Chest); var kf = B(HumanBodyBones.Head); var boyun = B(HumanBodyBones.Neck);
        Ekle(kalca, 12, null, 0, 0, 0); Kure(kalca, kalca.position, 0.15f);
        Ekle(gog, 15, kalca, 25, -20, 20); Kapsul(gog, boyun ? boyun : kf, 0.17f);
        Ekle(kf, 5, gog, 35, -35, 35); Kure(kf, kf.position + Vector3.up * 0.08f, 0.12f);
        foreach (var (ust, alt, el, kol) in new[] { (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, true), (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, true),
                                                   (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, false), (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, false) })
        {
            Transform u = B(ust), a = B(alt), e = B(el);
            Ekle(u, kol ? 2.5f : 8f, kol ? gog : kalca, kol ? 70 : 50, -40, kol ? 60 : 30); Kapsul(u, a, kol ? 0.06f : 0.09f);
            Ekle(a, kol ? 1.8f : 5f, u, 10, kol ? -5 : -100, kol ? 120 : 5); Kapsul(a, e, kol ? 0.05f : 0.07f);
        }
    }
}
