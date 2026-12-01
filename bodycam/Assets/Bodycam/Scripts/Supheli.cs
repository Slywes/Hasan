using System.Collections.Generic;
using UnityEngine;

// Şüpheli: bekleme animasyonu (Rocketbox, Legacy klip) + sağ kolla nişan (iki kemikli yönelim) + vurulunca ragdoll.
// Ragdoll gövdeleri kemiklerin üzerinde, vurulana kadar kinematik (animasyonu izler).
public class Supheli : MonoBehaviour
{
    public AnimationClip bekleme;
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
        if (bekleme) bekleme.SampleAnimation(gameObject, t % bekleme.length);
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
    public void Vurul(RaycastHit h) { Vur(h.point, (h.point - Camera.main.transform.position).normalized); }

    public void Vur(Vector3 nokta, Vector3 yon)
    {
        Hazirla();
        if (BodycamEfekt.Ornek) BodycamEfekt.Ornek.Kan(nokta, yon);
        if (!vuruldu) { vuruldu = true; irkilme = 0; irkilmeYon = yon; olay?.Invoke("vurus"); }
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
