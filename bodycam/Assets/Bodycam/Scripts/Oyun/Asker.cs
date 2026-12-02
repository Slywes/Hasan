using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Takım askeri (bot ya da ölünce izlenen arkadaş): humanoid animasyon karışımı, can, vuruş tepkisi, ragdoll, eldeki tüfek.
public class Asker : MonoBehaviour, IVurulabilir
{
    public int takim;
    public float can = 100f;
    public AnimationClip[] klipler;
    public Transform silah;                 // dünya tüfeği (kabza kökte, namlu +Z)
    public float namluBoyu = 0.45f;
    public string ad = "Asker";
    public bool Olu { get; private set; }
    public int Takim => takim;
    public System.Action<Asker, int> oldu;  // (ölen, öldüren takım)

    Animator an; PlayableGraph graf; AnimationMixerPlayable karisim; AnimationClipPlayable[] oyn; float[] ag, hedefAg; bool grafVar; float gecisHiz = 4f;
    public string Durumu { get; private set; } = "";
    Transform sagEl, solEl, gogus, kafa, omurga; Rigidbody[] govdeler;
    float irkilme = -1; Vector3 irkilmeYon; public Vector3 nisanNoktasi; public float nisanAgirlik;
    float tepme;

    public Transform Kafa => kafa;
    public Transform Gogus => gogus;
    public Vector3 NamluUcu => silah ? silah.TransformPoint(0, 0.03f, namluBoyu) : (gogus ? gogus.position + transform.forward * 0.6f : transform.position + Vector3.up * 1.4f);
    public Vector3 NamluYonu => silah ? silah.forward : transform.forward;

    void Awake()
    {
        an = GetComponent<Animator>();
        sagEl = an.GetBoneTransform(HumanBodyBones.RightHand); solEl = an.GetBoneTransform(HumanBodyBones.LeftHand);
        gogus = an.GetBoneTransform(HumanBodyBones.UpperChest) ?? an.GetBoneTransform(HumanBodyBones.Chest);
        omurga = an.GetBoneTransform(HumanBodyBones.Spine); kafa = an.GetBoneTransform(HumanBodyBones.Head);
        govdeler = GetComponentsInChildren<Rigidbody>();
        foreach (var r in govdeler) { r.isKinematic = true; }
        GrafKur();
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

    int Indeks(string a) { for (int i = 0; i < klipler.Length; i++) if (klipler[i] && klipler[i].name == a) return i; return -1; }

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
        if (!grafVar || Olu) return;
        float top = 0;
        for (int i = 0; i < ag.Length; i++) { ag[i] = Mathf.MoveTowards(ag[i], hedefAg[i], Time.deltaTime * gecisHiz); top += ag[i]; }
        for (int i = 0; i < ag.Length; i++) karisim.SetInputWeight(i, top > 0 ? ag[i] / top : 0);
    }

    void LateUpdate()
    {
        if (Olu) return;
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
        if (irkilme >= 0)
        {
            irkilme += Time.deltaTime; float k = Mathf.Sin(Mathf.Clamp01(irkilme / 0.12f) * Mathf.PI) ;
            var eksen = Vector3.Cross(Vector3.up, irkilmeYon).normalized;
            if (gogus) gogus.rotation = Quaternion.AngleAxis(14f * k, eksen) * gogus.rotation;
            if (kafa) kafa.rotation = Quaternion.AngleAxis(18f * k, eksen) * kafa.rotation;
            if (irkilme > 0.25f) irkilme = -1;
        }
        tepme = Mathf.MoveTowards(tepme, 0, Time.deltaTime * 12f);
        SilahYerlestir();
    }

    // tüfek: kabza sağ elde, namlu sol ele doğru (animasyon paketleri tüfekle kaydedildi; eller zaten tutuş pozunda)
    void SilahYerlestir()
    {
        if (!silah || !sagEl || !solEl) return;
        var ileri = (solEl.position - sagEl.position);
        if (ileri.sqrMagnitude < 1e-4f) return;
        ileri.Normalize();
        var yukari = Vector3.ProjectOnPlane(gogus ? gogus.up : Vector3.up, ileri).normalized;
        if (yukari.sqrMagnitude < 0.01f) yukari = Vector3.up;
        silah.rotation = Quaternion.AngleAxis(-tepme * 6f, Vector3.Cross(ileri, yukari)) * Quaternion.LookRotation(ileri, yukari);
        silah.position = sagEl.position - ileri * 0.02f - silah.forward * tepme * 0.03f;
    }

    public void AtesTepme() { tepme = 1f; }

    public void Vur(float hasar, Vector3 nokta, Vector3 yon, int vuranTakim)
    {
        if (Olu || vuranTakim == takim) return;
        bool kafaVurus = kafa && Vector3.Distance(nokta, kafa.position + Vector3.up * 0.06f) < 0.16f;
        can -= hasar * (kafaVurus ? 3f : 1f);
        if (BodycamEfekt.Ornek) BodycamEfekt.Ornek.Kan(nokta, yon);
        irkilme = 0; irkilmeYon = yon;
        if (can <= 0) Ol(nokta, yon, vuranTakim);
    }

    void Ol(Vector3 nokta, Vector3 yon, int vuranTakim)
    {
        Olu = true; nisanAgirlik = 0;
        if (grafVar) { graf.Destroy(); grafVar = false; }
        if (an) an.enabled = false;
        var ag = GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ag) ag.enabled = false;
        foreach (var r in govdeler) { r.isKinematic = false; r.linearVelocity = yon * 1.2f; }
        Rigidbody en = null; float d = float.MaxValue;
        foreach (var r in govdeler) { float e = (r.worldCenterOfMass - nokta).sqrMagnitude; if (e < d) { d = e; en = r; } }
        if (en) en.AddForceAtPosition(yon * 45f, nokta, ForceMode.Impulse);
        if (silah)
        {
            silah.SetParent(null, true);
            if (!silah.GetComponent<Collider>()) { var bc = silah.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0, namluBoyu * 0.4f); bc.size = new Vector3(0.06f, 0.15f, namluBoyu * 1.6f); }
            var rb = silah.gameObject.AddComponent<Rigidbody>(); rb.mass = 3.5f; rb.linearVelocity = yon * 1.5f + Vector3.up; rb.angularVelocity = Random.insideUnitSphere * 5f;
            silah = null;
        }
        if (OyunSes.Ornek) OyunSes.Ornek.Cal3B(OyunSes.Ornek.dusme, transform.position, 0.9f);
        oldu?.Invoke(this, vuranTakim);
    }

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
