using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Şüpheli: bekleme animasyonu (Rocketbox, Legacy klip) + sağ kolla nişan (iki kemikli yönelim) + vurulunca ragdoll.
// Ragdoll gövdeleri kemiklerin üzerinde, vurulana kadar kinematik (animasyonu izler).
public class Supheli : MonoBehaviour, IVurulabilir
{
    public AnimationClip bekleme;               // eski (Legacy) yedek
    public AnimationClip[] klipler;             // Quaternius UAL (humanoid, CC0)
    PlayableGraph graf; AnimationMixerPlayable karisim; AnimationClipPlayable[] oynaticilar;
    float[] agirlik, hedefAg; float gecisHizi = 4f; bool grafVar;
    public string SuankiDurum { get; private set; } = "";
    public Transform hedef;                     // polisin göğüs kamerası
    public Transform tabanca;
    [Range(0, 1)] public float nisan;           // 0: kol aşağıda, 1: tabanca polise doğrultulmuş
    public bool vuruldu;                        // isabet aldı (ateşi keser)
    bool ragdoll; float irkilme = -1, yerdeSure; bool golYapildi;
    readonly List<(Vector3 n, Vector3 y, float g)> bekleyenDarbe = new List<(Vector3, Vector3, float)>();
    Vector3 irkilmeYon;
    public System.Action<string> olay;

    Transform kafa, sagUst, sagOn, sagEl, solUst, solOn, gogus;
    Rigidbody[] govdeler; float t; bool hazir;
    Quaternion tabancaDuzeltme = Quaternion.identity;

    public Transform Kafa { get { Hazirla(); return kafa; } }

    Transform Kemik(string ad)
    {
        foreach (var k in GetComponentsInChildren<Transform>()) if (k.name == ad) return k;
        Debug.LogError("HATA kemik yok " + ad); return null;
    }

    public void Hazirla()
    {
        if (hazir) return; hazir = true;
        kafa = Kemik("Bip01 Head"); gogus = Kemik("Bip01 Spine2");
        sagUst = Kemik("Bip01 R UpperArm"); sagOn = Kemik("Bip01 R Forearm"); sagEl = Kemik("Bip01 R Hand");
        solUst = Kemik("Bip01 L UpperArm"); solOn = Kemik("Bip01 L Forearm");
        govdeler = GetComponentsInChildren<Rigidbody>();
        foreach (var r in govdeler) { r.isKinematic = true; r.interpolation = RigidbodyInterpolation.None; }
        if (tabanca)
        {
            // tabancanın en uzun yerel ekseni namlu: onu +Z'ye çeviren düzeltme
            var mf = tabanca.GetComponentInChildren<MeshFilter>();
            if (mf) { var s = mf.sharedMesh.bounds.size; tabancaDuzeltme = s.x > s.z && s.x > s.y ? Quaternion.Euler(0, -90, 0) : (s.y > s.z ? Quaternion.Euler(90, 0, 0) : Quaternion.identity); }
        }
    }

    void GrafKur()
    {
        if (grafVar || klipler == null || klipler.Length == 0) return;
        var an = GetComponent<Animator>(); if (an == null) return;
        graf = PlayableGraph.Create("Supheli"); graf.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        var cikis = AnimationPlayableOutput.Create(graf, "cikis", an);
        karisim = AnimationMixerPlayable.Create(graf, klipler.Length);
        oynaticilar = new AnimationClipPlayable[klipler.Length]; agirlik = new float[klipler.Length]; hedefAg = new float[klipler.Length];
        for (int i = 0; i < klipler.Length; i++)
        {
            var c = AnimationClipPlayable.Create(graf, klipler[i]); c.SetApplyFootIK(true); oynaticilar[i] = c;
            graf.Connect(c, 0, karisim, i);
        }
        cikis.SetSourcePlayable(karisim); graf.Play(); grafVar = true;
    }

    int Indeks(string ad) { for (int i = 0; i < klipler.Length; i++) if (klipler[i] && klipler[i].name == ad) return i; Debug.LogError("HATA klip yok " + ad); return -1; }

    /// <summary>Animasyon durumuna geç (yumuşak geçiş). bastan: klibi başa sar.</summary>
    public void Durum(string ad, float gecis = 0.25f, bool bastan = true, bool aniden = false)
    {
        GrafKur(); if (!grafVar) return;
        int k = Indeks(ad); if (k < 0) return;
        for (int i = 0; i < hedefAg.Length; i++) hedefAg[i] = i == k ? 1 : 0;
        gecisHizi = 1f / Mathf.Max(0.02f, gecis);
        if (bastan) oynaticilar[k].SetTime(0);
        if (aniden) for (int i = 0; i < agirlik.Length; i++) agirlik[i] = hedefAg[i];
        SuankiDurum = ad;
    }

    public void KlipHizi(string ad, float h) { GrafKur(); if (!grafVar) return; int k = Indeks(ad); if (k >= 0) oynaticilar[k].SetSpeed(h); }

    void AnimIlerlet(float dt)
    {
        if (!grafVar) { if (bekleme) bekleme.SampleAnimation(gameObject, t % bekleme.length); return; }
        float top = 0;
        for (int i = 0; i < agirlik.Length; i++) { agirlik[i] = Mathf.MoveTowards(agirlik[i], hedefAg[i], dt * gecisHizi); top += agirlik[i]; }
        for (int i = 0; i < agirlik.Length; i++) karisim.SetInputWeight(i, top > 0 ? agirlik[i] / top : 0);
        graf.Evaluate(dt);
    }

    void OnDestroy() { if (grafVar) graf.Destroy(); }

    static void Hizala(Transform a, Transform b, Vector3 hedefYon, float w)
    {
        var q = Quaternion.FromToRotation(b.position - a.position, hedefYon);
        a.rotation = Quaternion.Slerp(Quaternion.identity, q, w) * a.rotation;
    }

    public void Adim(float dt)
    {
        Hazirla();
        if (ragdoll)
        {
            yerdeSure += dt;
            if (!golYapildi && yerdeSure > 1.4f && BodycamEfekt.Ornek) { golYapildi = true; BodycamEfekt.Ornek.KanGolu(gogus.position, 0.95f); }
            return;
        }
        t += dt;
        if (irkilme >= 0 && grafVar)
        {
            // vurulma: Hit_Chest klibi + hafif yordamsal savrulma; 0,22 sn sonra beden fiziğe geçer
            irkilme += dt;
            AnimIlerlet(dt);
            float k = Mathf.Sin(Mathf.Clamp01(irkilme / 0.22f) * Mathf.PI * 0.5f);
            var eksen = Vector3.Cross(Vector3.up, irkilmeYon).normalized;
            gogus.rotation = Quaternion.AngleAxis(12f * k, eksen) * gogus.rotation;
            kafa.rotation = Quaternion.AngleAxis(18f * k, eksen) * kafa.rotation;
            TabancaYerlestir();
            if (irkilme >= 0.22f) { RagdollBaslat(); if (grafVar) { graf.Destroy(); grafVar = false; } }
            return;
        }
        if (irkilme >= 0)
        {
            // vurulma irkilmesi: gövde darbe yönünde geriye savrulur, baş sarsılır, kol düşer; 0,18 sn sonra bedeni fizik devralır
            irkilme += dt; nisan = Mathf.Max(0, nisan - dt * 6f);
            if (bekleme) bekleme.SampleAnimation(gameObject, t % bekleme.length);
            float k = Mathf.Sin(Mathf.Clamp01(irkilme / 0.18f) * Mathf.PI * 0.5f);
            var eksen = Vector3.Cross(Vector3.up, irkilmeYon).normalized;
            gogus.rotation = Quaternion.AngleAxis(22f * k, eksen) * gogus.rotation;
            kafa.rotation = Quaternion.AngleAxis(30f * k, eksen) * kafa.rotation;
            sagUst.rotation = Quaternion.AngleAxis(-35f * k, eksen) * sagUst.rotation;
            TabancaYerlestir();
            if (irkilme >= 0.18f) RagdollBaslat();
            return;
        }
        AnimIlerlet(dt);
        if (hedef != null && nisan > 0.001f)
        {
            float w = Mathf.SmoothStep(0, 1, nisan);
            // gövde hafifçe hedefe döner, sağ kol tam uzanır, dirsek hafif kırık
            Vector3 yon = hedef.position - gogus.position; yon.y = 0;
            var govdeDon = Quaternion.FromToRotation(Vector3.ProjectOnPlane(transform.forward, Vector3.up), yon);
            gogus.rotation = Quaternion.Slerp(Quaternion.identity, govdeDon, 0.35f * w) * gogus.rotation;
            Vector3 hedefYon = (hedef.position + Vector3.down * 0.15f - sagUst.position).normalized;
            Hizala(sagUst, sagOn, hedefYon, w);
            Hizala(sagOn, sagEl, hedefYon, w);
            // sol el destek için yukarı (iki el tutuş yaklaşık)
            Vector3 destek = (sagEl.position - solUst.position).normalized;
            Hizala(solUst, solOn, Vector3.Slerp(destek, hedefYon, 0.4f), w * 0.85f);
            Hizala(solOn, Kemik2(solOn), (sagEl.position - solOn.position).normalized, w * 0.85f);
            if (tepmeT >= 0)
            {   // kendi atışının tepmesi: önkol ve bilek yukarı sıçrar
                tepmeT += dt; float k = Mathf.Exp(-tepmeT * 10f) * Mathf.Min(1f, tepmeT * 60f);
                var eksen = Vector3.Cross(hedefYon, Vector3.up).normalized;
                sagOn.rotation = Quaternion.AngleAxis(-22f * k, eksen) * sagOn.rotation;
                gogus.rotation = Quaternion.AngleAxis(-5f * k, eksen) * gogus.rotation;
            }
        }
        TabancaYerlestir();
    }

    float tepmeT = -1;
    public void AtesTepme() { tepmeT = 0; }

    Transform solEl;
    Transform Kemik2(Transform on) { if (solEl == null) solEl = Kemik("Bip01 L Hand"); return solEl; }

    void TabancaYerlestir()
    {
        if (!tabanca || ragdoll) return;
        Vector3 kol = (sagEl.position - sagOn.position).normalized;
        Vector3 yukari = Vector3.Cross(kol, Vector3.Cross(Vector3.up, kol)).normalized;
        if (yukari.sqrMagnitude < 0.01f) yukari = Vector3.up;
        tabanca.rotation = Quaternion.LookRotation(kol, yukari) * tabancaDuzeltme;
        tabanca.position = sagEl.position + kol * 0.07f - yukari * 0.02f;
    }

    /// <summary>Polisin mermisi (HazirSilah raycast'i SendMessageUpwards ile çağırır).</summary>
    public int takim = 1;
    public int Takim => takim;
    public void Vur(float hasar, Vector3 nokta, Vector3 yon, int vuranTakim) { if (vuranTakim != takim) Vur(nokta, yon); }
    public void Vurul(RaycastHit h) { Vur(h.point, (h.point - Camera.main.transform.position).normalized); }

    public void Vur(Vector3 nokta, Vector3 yon)
    {
        Hazirla();
        if (BodycamEfekt.Ornek) BodycamEfekt.Ornek.Kan(nokta, yon);
        if (!vuruldu) { vuruldu = true; irkilme = 0; irkilmeYon = yon; olay?.Invoke("vurus"); nisan = 0; if (grafVar) Durum("Hit_Chest", 0.06f); }
        bekleyenDarbe.Add((nokta, yon, ragdoll ? 18f : 30f));
        if (ragdoll) DarbeleriUygula();
    }

    void DarbeleriUygula()
    {
        foreach (var (nokta, yon, g) in bekleyenDarbe)
        {
            Rigidbody en = null; float d = float.MaxValue;
            foreach (var r in govdeler) { float e = (r.worldCenterOfMass - nokta).sqrMagnitude; if (e < d) { d = e; en = r; } }
            if (en) en.AddForceAtPosition(yon * g, nokta, ForceMode.Impulse);
        }
        bekleyenDarbe.Clear();
    }

    void RagdollBaslat()
    {
        ragdoll = true; var yon = irkilmeYon;
        {
            foreach (var r in govdeler) { r.isKinematic = false; r.linearVelocity = yon * 0.8f; r.angularVelocity = Vector3.zero; }
            if (tabanca)
            {
                tabanca.SetParent(null, true);
                var rb = tabanca.gameObject.AddComponent<Rigidbody>(); rb.mass = 0.9f;
                if (!tabanca.GetComponentInChildren<Collider>()) tabanca.gameObject.AddComponent<BoxCollider>();
                rb.linearVelocity = yon * 1.5f + Vector3.up * 1.2f + Random.insideUnitSphere * 0.6f; rb.angularVelocity = Random.insideUnitSphere * 8f;
            }
        }
        DarbeleriUygula();
    }

    // ---------- ragdoll kurulum (editörden çağrılır) ----------
    public static void RagdollKur(GameObject kok)
    {
        Transform K(string ad) { foreach (var k in kok.GetComponentsInChildren<Transform>()) if (k.name == ad) return k; return null; }
        var govde = new Dictionary<Transform, Rigidbody>();
        var tumCol = new List<Collider>();
        Rigidbody Ekle(Transform b, float kutle, Transform ebeveyn, float sw, float twL, float twH)
        {
            var rb = b.gameObject.AddComponent<Rigidbody>(); rb.mass = kutle; rb.isKinematic = true;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; rb.linearDamping = 0.05f; rb.angularDamping = 0.8f;
            govde[b] = rb;
            if (ebeveyn != null)
            {
                var j = b.gameObject.AddComponent<CharacterJoint>(); j.connectedBody = govde[ebeveyn]; j.enableProjection = true;
                j.axis = Vector3.right; j.swingAxis = Vector3.forward;
                j.lowTwistLimit = new SoftJointLimit { limit = twL }; j.highTwistLimit = new SoftJointLimit { limit = twH };
                j.swing1Limit = new SoftJointLimit { limit = sw }; j.swing2Limit = new SoftJointLimit { limit = sw };
            }
            return rb;
        }
        void Kapsul(Transform a, Transform b, float r, float uzat = 1f)
        {
            var c = a.gameObject.AddComponent<CapsuleCollider>();
            Vector3 yerel = a.InverseTransformPoint(b.position) * uzat;
            int ek = 0; float m = Mathf.Abs(yerel.x); if (Mathf.Abs(yerel.y) > m) { ek = 1; m = Mathf.Abs(yerel.y); } if (Mathf.Abs(yerel.z) > m) { ek = 2; m = Mathf.Abs(yerel.z); }
            float olc = a.lossyScale.x;
            c.direction = ek; c.center = yerel * 0.5f; c.height = m + 2 * r / olc; c.radius = r / olc; tumCol.Add(c);
        }
        void Kure(Transform a, Vector3 dunyaMerkez, float r)
        {
            var c = a.gameObject.AddComponent<SphereCollider>(); c.center = a.InverseTransformPoint(dunyaMerkez); c.radius = r / a.lossyScale.x; tumCol.Add(c);
        }
        Transform pelvis = K("Bip01 Pelvis"), sp2 = K("Bip01 Spine2"), boyun = K("Bip01 Neck"), kafa = K("Bip01 Head");
        Ekle(pelvis, 12f, null, 0, 0, 0); Kure(pelvis, pelvis.position, 0.14f);
        Ekle(sp2, 15f, pelvis, 25, -15, 20); Kapsul(sp2, boyun, 0.15f);
        Ekle(kafa, 5f, sp2, 30, -30, 30); Kure(kafa, kafa.position + Vector3.up * 0.08f, 0.11f);
        foreach (var y in new[] { "L", "R" })
        {
            Transform ui = K($"Bip01 {y} Thigh"), dz = K($"Bip01 {y} Calf"), ay = K($"Bip01 {y} Foot");
            Ekle(ui, 7f, pelvis, 40, -20, 70); Kapsul(ui, dz, 0.085f);
            Ekle(dz, 4f, ui, 5, -80, 0); Kapsul(dz, ay, 0.06f);
            Transform ust = K($"Bip01 {y} UpperArm"), on = K($"Bip01 {y} Forearm"), el = K($"Bip01 {y} Hand");
            Ekle(ust, 2.5f, sp2, 60, -60, 60); Kapsul(ust, on, 0.055f);
            Ekle(on, 2f, ust, 10, -90, 0); Kapsul(on, el, 0.045f, 1.35f);
        }
        for (int i = 0; i < tumCol.Count; i++) for (int j = i + 1; j < tumCol.Count; j++) Physics.IgnoreCollision(tumCol[i], tumCol[j]);
    }
}
