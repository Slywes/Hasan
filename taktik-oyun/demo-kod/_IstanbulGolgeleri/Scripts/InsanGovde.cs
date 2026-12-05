using System.Collections.Generic;
using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// v2.0 · Gerçek insan modeli sürücüsü (Rocketbox + mocap). Mannequin'in "beyni" aynı kalır (poz, oyunculuk, konuşma);
    /// görüntü bu sınıfla gerçek modele geçer:
    ///  · Animator: hıza göre bekle-yürü-koş karışımı, çömelme, konuşma, oturma, kişiliğe göre bekleme çeşitleri.
    ///  · Kas pozları (HumanPoseHandler): paketlerde olmayan eylemler (bıçak, boğma, nişan, fırlatma, taşıma, kurban tepkisi).
    ///    Kasların yönü her modelde oyun başında ölçülür (kalibrasyon): pozlar modele göre ters dönmez.
    ///  · Ragdoll: ölüm ve bayılmada gerçek fizikle düşüş; oturunca donar. Taşınırken omuzda, bırakınca yeniden düşer.
    /// Model yoksa (varlıklar indirilmediyse) manken kullanılmaya devam eder.
    /// </summary>
    public class InsanGovde
    {
        public readonly GameObject root;
        public readonly Animator anim;
        public Transform Head, Neck, Chest, Hips, RHand, LHand, RUpperArm, LUpperArm, RFoot, LFoot;
        HumanPoseHandler hph;
        HumanPose hp;
        string curState = "";
        float stateLock;
        readonly List<Renderer> clothes = new List<Renderer>();

        // ---------------- Yükleme ----------------
        static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();
        public static GameObject Prefab(string role)
        {
            if (string.IsNullOrEmpty(role)) return null;
            if (cache.TryGetValue(role, out var p)) return p;
            p = Resources.Load<GameObject>("Insan/" + role);
            cache[role] = p;
            return p;
        }

        public static InsanGovde Create(Transform parent, string role, int layer)
        {
            var pf = Prefab(role);
            if (pf == null) return null;
            var go = Object.Instantiate(pf, parent, false);
            go.name = "Insan_" + role;
            go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity;
            SetLayer(go.transform, layer);
            var g = new InsanGovde(go);
            return g.anim != null && g.anim.avatar != null && g.anim.avatar.isHuman ? g : g.Fail();
        }

        InsanGovde Fail() { Object.Destroy(root); return null; }

        static void SetLayer(Transform t, int layer) { t.gameObject.layer = layer; for (int i = 0; i < t.childCount; i++) SetLayer(t.GetChild(i), layer); }

        InsanGovde(GameObject go)
        {
            root = go;
            anim = go.GetComponent<Animator>();
            if (anim == null || anim.avatar == null || !anim.avatar.isHuman) return;
            anim.applyRootMotion = false;
            Head = anim.GetBoneTransform(HumanBodyBones.Head); Neck = anim.GetBoneTransform(HumanBodyBones.Neck);
            Chest = anim.GetBoneTransform(HumanBodyBones.UpperChest) ?? anim.GetBoneTransform(HumanBodyBones.Chest) ?? anim.GetBoneTransform(HumanBodyBones.Spine);
            Hips = anim.GetBoneTransform(HumanBodyBones.Hips);
            RHand = anim.GetBoneTransform(HumanBodyBones.RightHand); LHand = anim.GetBoneTransform(HumanBodyBones.LeftHand);
            RUpperArm = anim.GetBoneTransform(HumanBodyBones.RightUpperArm); LUpperArm = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            RFoot = anim.GetBoneTransform(HumanBodyBones.RightFoot); LFoot = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
            hph = new HumanPoseHandler(anim.avatar, anim.transform);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                // Rocketbox her karakterde dört detay seviyesi taşır: sadece en yükseği (hipoly) görünsün, yoksa karakter çift görünür
                string n = r.name.ToLowerInvariant();
                if (n.Contains("poly") && !n.Contains("hipoly")) { r.gameObject.SetActive(false); continue; }
                if (!r.gameObject.activeInHierarchy) continue;
                clothes.Add(r); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            // ragdoll baştan kurulmaz: canlıyken kemiklerde fizik bileşeni olursa animasyonla kavga eder (titreme, yırtılma)
        }

        // ---------------- Görünüm ----------------
        /// <summary>Kıyafet tonu (muhafız hakisi, subay koyusu, kılık): gövde malzemesini çarpar.</summary>
        public void Tint(Color c)
        {
            var mpb = new MaterialPropertyBlock();
            foreach (var r in clothes)
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || !mats[i].name.ToLowerInvariant().Contains("body")) continue;
                    r.GetPropertyBlock(mpb, i); mpb.SetColor("_BaseColor", c); r.SetPropertyBlock(mpb, i);
                }
            }
        }

        public enum Hat { None, Fes, Kasket, Kep, SubayKep, Takke }
        /// <summary>Başa şapka (basit ama ölçekli geometri). Baş kemiğine bağlanır, modelin yukarısına göre hizalanır.</summary>
        public void AddHat(Hat h, Color c)
        {
            if (h == Hat.None || Head == null) return;
            var holder = new GameObject("Sapka").transform;
            holder.SetParent(Head, false);
            // baş kemiği ölçekli olabilir (3ds Max): şapkayı dünyada gerçek boyuna getir
            Vector3 ls = Head.lossyScale; holder.localScale = new Vector3(1f / Mathf.Max(1e-4f, Mathf.Abs(ls.x)), 1f / Mathf.Max(1e-4f, Mathf.Abs(ls.y)), 1f / Mathf.Max(1e-4f, Mathf.Abs(ls.z)));
            holder.rotation = root.transform.rotation;
            holder.position = HeadTop() + root.transform.forward * 0.005f;
            Mesh cyl = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            void Part(Vector3 lp, Vector3 s, Color col)
            {
                var g = new GameObject("Parca"); g.layer = root.layer; g.transform.SetParent(holder, false);
                g.transform.localPosition = lp; g.transform.localScale = s;
                g.AddComponent<MeshFilter>().sharedMesh = cyl;
                var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = HatMat(col);
            }
            switch (h)
            {
                case Hat.Fes: Part(new Vector3(0, 0.05f, 0), new Vector3(0.17f, 0.06f, 0.17f), c); Part(new Vector3(0, 0.1f, -0.03f), new Vector3(0.012f, 0.03f, 0.012f), Color.black); break;
                case Hat.Takke: Part(new Vector3(0, 0.0f, 0), new Vector3(0.2f, 0.035f, 0.2f), c); break;
                case Hat.Kasket: Part(new Vector3(0, 0.01f, 0), new Vector3(0.22f, 0.03f, 0.23f), c); Part(new Vector3(0, -0.01f, 0.1f), new Vector3(0.18f, 0.008f, 0.1f), c * 0.8f); break;
                case Hat.Kep: Part(new Vector3(0, 0.02f, 0), new Vector3(0.21f, 0.045f, 0.21f), c); Part(new Vector3(0, -0.015f, 0.11f), new Vector3(0.17f, 0.006f, 0.08f), Color.black * 0.9f + Color.white * 0.1f); break;
                case Hat.SubayKep: Part(new Vector3(0, 0.03f, 0), new Vector3(0.24f, 0.05f, 0.24f), c); Part(new Vector3(0, -0.012f, 0.11f), new Vector3(0.18f, 0.006f, 0.09f), Color.black); Part(new Vector3(0, 0.0f, 0), new Vector3(0.215f, 0.012f, 0.215f), new Color(0.85f, 0.65f, 0.2f)); break;
            }
        }

        /// <summary>Başın tepesi: baş kemiğinden yukarı doğru en uzak deri noktası yaklaşık 0,2 m (boya göre ölçeklenir).</summary>
        Vector3 HeadTop()
        {
            float h = 1.75f;
            if (Head != null) h = Mathf.Max(1.2f, (Head.position.y - root.transform.position.y) / 0.87f);
            return Head.position + root.transform.up * (0.105f * h / 1.75f);
        }

        static readonly Dictionary<Color, Material> hatMats = new Dictionary<Color, Material>();
        static Material HatMat(Color c)
        {
            if (hatMats.TryGetValue(c, out var m)) return m;
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            m = new Material(sh) { color = c }; m.SetFloat("_Smoothness", 0.15f);
            hatMats[c] = m; return m;
        }

        // ---------------- Animator ----------------
        public void UseUnscaledTime(bool on)
        {
            if (anim == null) return;
            var m = on ? AnimatorUpdateMode.UnscaledTime : AnimatorUpdateMode.Normal;
            if (anim.updateMode != m) anim.updateMode = m;
        }

        public bool HasState(string s) => anim != null && anim.HasState(0, Animator.StringToHash(s));

        /// <summary>Durum değiştir (yumuşak geçiş). Kısa eylem durumları (esneme vb.) süresince kilitlenir.</summary>
        public void Play(string state, float fade = 0.25f, float lockSeconds = 0f, bool force = false)
        {
            if (anim == null || !anim.enabled || state == curState) return;
            if (!force && Time.unscaledTime < stateLock && lockSeconds <= 0f) return;
            if (!HasState(state)) state = state.StartsWith("Comel") ? "ComelHareket" : "Hareket";
            if (state == curState) return;
            anim.CrossFadeInFixedTime(state, fade);
            curState = state;
            stateLock = lockSeconds > 0f ? Time.unscaledTime + lockSeconds : 0f;
        }
        public string State => curState;
        public bool Locked => Time.unscaledTime < stateLock;

        public void SetSpeed(float walk, float crouch)
        {
            if (anim == null) return;
            anim.SetFloat("Speed", walk, 0.12f, Time.deltaTime > 0f ? Time.deltaTime : Time.unscaledDeltaTime);
            anim.SetFloat("CrouchSpeed", crouch, 0.12f, Time.deltaTime > 0f ? Time.deltaTime : Time.unscaledDeltaTime);
        }

        // ---------------- Kas pozları ----------------
        // Anlamsal kaslar: +1 her zaman aynı anlama gelir (kol öne, kol yukarı, dirsek bükük, kalça öne, diz bükük, gövde öne eğik...).
        public enum K
        {
            RArmFwd, RArmUp, RElbow, RForeTwist, LArmFwd, LArmUp, LElbow, LForeTwist,
            RLegFwd, RKnee, LLegFwd, LKnee, SpineFwd, ChestFwd, SpineSide, SpineTwist, ChestTwist, HeadDown, HeadTurn, NeckDown, RHandDown, LHandDown
        }
        static readonly string[] Raw =
        {
            "Right Arm Front-Back", "Right Arm Down-Up", "Right Forearm Stretch", "Right Forearm Twist In-Out",
            "Left Arm Front-Back", "Left Arm Down-Up", "Left Forearm Stretch", "Left Forearm Twist In-Out",
            "Right Upper Leg Front-Back", "Right Lower Leg Stretch", "Left Upper Leg Front-Back", "Left Lower Leg Stretch",
            "Spine Front-Back", "Chest Front-Back", "Spine Left-Right", "Spine Twist Left-Right", "Chest Twist Left-Right",
            "Head Nod Down-Up", "Head Turn Left-Right", "Neck Nod Down-Up", "Right Hand Down-Up", "Left Hand Down-Up",
        };
        int[] idx; float[] sign;
        readonly float[] target = new float[Raw.Length], weight = new float[Raw.Length];
        float bodyDrop, bodyDropW;
        bool calibrated;

        /// <summary>Bu kare için bir kası hedefe çek (değer −1..1, ağırlık 0..1). Birden çok çağrıda en büyük ağırlık kazanır.</summary>
        public void Set(K k, float value, float w = 1f)
        {
            int i = (int)k;
            if (w < weight[i]) return;
            target[i] = Mathf.Clamp(value, -1f, 1f); weight[i] = Mathf.Clamp01(w);
        }
        /// <summary>Bu kare için gövdeyi alçalt (metre, çömelme / diz çökme).</summary>
        public void Drop(float meters, float w = 1f) { bodyDrop = meters; bodyDropW = Mathf.Max(bodyDropW, w); }

        void Calibrate()
        {
            calibrated = true;
            idx = new int[Raw.Length]; sign = new float[Raw.Length];
            var names = HumanTrait.MuscleName;
            for (int i = 0; i < Raw.Length; i++) { idx[i] = System.Array.IndexOf(names, Raw[i]); sign[i] = 1f; }
            if (hph == null) return;
            hph.GetHumanPose(ref hp);
            var rest = hp.muscles.Clone() as float[];
            Transform rt = anim.transform;
            Vector3 L(Transform t) => t != null ? rt.InverseTransformPoint(t.position) : Vector3.zero;
            Vector3 headFront = Head != null ? Head.InverseTransformDirection(rt.forward) * 0.25f : Vector3.forward;
            Vector3 HeadPt() => Head != null ? rt.InverseTransformPoint(Head.TransformPoint(headFront)) : Vector3.zero;
            Transform rLo = anim.GetBoneTransform(HumanBodyBones.RightUpperLeg), lLo = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            for (int i = 0; i < Raw.Length; i++)
            {
                if (idx[i] < 0) continue;
                float m1 = Measure(i, rest, +0.45f, L, HeadPt, rLo, lLo), m2 = Measure(i, rest, -0.45f, L, HeadPt, rLo, lLo);
                sign[i] = m1 >= m2 ? 1f : -1f;
            }
            hp.muscles = rest; hph.SetHumanPose(ref hp);
        }

        float Measure(int i, float[] rest, float delta, System.Func<Transform, Vector3> L, System.Func<Vector3> headPt, Transform rUpLeg, Transform lUpLeg)
        {
            var m = rest.Clone() as float[];
            m[idx[i]] = Mathf.Clamp(rest[idx[i]] + delta, -1f, 1f);
            hp.muscles = m; hph.SetHumanPose(ref hp);
            switch ((K)i)
            {
                case K.RArmFwd: return L(RHand).z;
                case K.LArmFwd: return L(LHand).z;
                case K.RArmUp: return L(RHand).y;
                case K.LArmUp: return L(LHand).y;
                case K.RElbow: return -Vector3.Distance(L(RUpperArm), L(RHand));
                case K.LElbow: return -Vector3.Distance(L(LUpperArm), L(LHand));
                case K.RLegFwd: return L(RFoot).z;
                case K.LLegFwd: return L(LFoot).z;
                case K.RKnee: return -Vector3.Distance(L(rUpLeg), L(RFoot));
                case K.LKnee: return -Vector3.Distance(L(lUpLeg), L(LFoot));
                case K.SpineFwd: case K.ChestFwd: return L(Head).z;
                case K.SpineSide: return L(Head).x;
                case K.SpineTwist: case K.ChestTwist: return -L(RUpperArm).z;
                case K.HeadDown: case K.NeckDown: return -headPt().y;
                case K.HeadTurn: return headPt().x;
                case K.RHandDown: case K.LHandDown: return -L((K)i == K.RHandDown ? RHand : LHand).y;
                default: return 0f; // bükülme (twist): yönü önemli değil
            }
        }

        /// <summary>Animator'dan sonra (LateUpdate) çağrılır: bu karede istenen kas hedeflerini uygular ve sıfırlar.</summary>
        public void ApplyMuscles()
        {
            if (hph == null || ragdollOn) { Clear(); return; }
            bool any = bodyDropW > 0.001f;
            for (int i = 0; i < weight.Length; i++) if (weight[i] > 0.001f) { any = true; break; }
            if (!any) return;
            if (!calibrated) Calibrate();
            hph.GetHumanPose(ref hp);
            for (int i = 0; i < Raw.Length; i++)
            {
                if (weight[i] <= 0.001f || idx[i] < 0) continue;
                int m = idx[i];
                // bükülme kası (stretch) ters: anlamsal "bükük" +1 → ham değer, kalibre edilmiş işaretle
                hp.muscles[m] = Mathf.Lerp(hp.muscles[m], target[i] * sign[i], weight[i]);
            }
            if (bodyDropW > 0.001f) hp.bodyPosition.y -= bodyDrop * bodyDropW / Mathf.Max(0.5f, anim.humanScale);
            hph.SetHumanPose(ref hp);
            Clear();
        }

        void Clear() { System.Array.Clear(weight, 0, weight.Length); bodyDropW = 0f; }

        // ---------------- Ragdoll ----------------
        readonly List<Rigidbody> bodies = new List<Rigidbody>();
        readonly List<Collider> cols = new List<Collider>();
        bool ragdollOn; float ragdollT;
        public bool RagdollOn => ragdollOn;

        void BuildRagdoll()
        {
            var map = new (HumanBodyBones b, HumanBodyBones child, HumanBodyBones parent, float mass, float radius)[]
            {
                (HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.LastBone, 12f, 0.14f),
                (HumanBodyBones.Chest, HumanBodyBones.Neck, HumanBodyBones.Hips, 12f, 0.15f),
                (HumanBodyBones.Head, HumanBodyBones.LastBone, HumanBodyBones.Chest, 5f, 0.11f),
                (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.Chest, 2.5f, 0.05f),
                (HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.LeftUpperArm, 2f, 0.045f),
                (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.Chest, 2.5f, 0.05f),
                (HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, HumanBodyBones.RightUpperArm, 2f, 0.045f),
                (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.Hips, 7f, 0.075f),
                (HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftUpperLeg, 4f, 0.055f),
                (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.Hips, 7f, 0.075f),
                (HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightUpperLeg, 4f, 0.055f),
            };
            var rbOf = new Dictionary<HumanBodyBones, Rigidbody>();
            foreach (var m in map)
            {
                var t = anim.GetBoneTransform(m.b);
                if (m.b == HumanBodyBones.Chest && t == null) t = anim.GetBoneTransform(HumanBodyBones.Spine);
                if (t == null) continue;
                var rb = t.gameObject.AddComponent<Rigidbody>();
                rb.mass = m.mass; rb.interpolation = RigidbodyInterpolation.None; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; rb.isKinematic = true;
                Collider c;
                Transform child = m.child != HumanBodyBones.LastBone ? anim.GetBoneTransform(m.child) : null;
                if (m.b == HumanBodyBones.Head)
                {
                    var s = t.gameObject.AddComponent<SphereCollider>(); s.radius = m.radius / Mathf.Max(0.0001f, t.lossyScale.x); s.center = t.InverseTransformPoint(t.position + root.transform.up * 0.09f); c = s;
                }
                else if (child != null)
                {
                    var cap = t.gameObject.AddComponent<CapsuleCollider>();
                    Vector3 local = t.InverseTransformPoint(child.position);
                    int axis = Mathf.Abs(local.x) > Mathf.Abs(local.y) ? (Mathf.Abs(local.x) > Mathf.Abs(local.z) ? 0 : 2) : (Mathf.Abs(local.y) > Mathf.Abs(local.z) ? 1 : 2);
                    cap.direction = axis; cap.center = local * 0.5f;
                    float sc = Mathf.Max(0.0001f, t.lossyScale.x);
                    cap.height = local.magnitude + m.radius * 2f / sc; cap.radius = m.radius / sc;
                    c = cap;
                }
                else { var b = t.gameObject.AddComponent<BoxCollider>(); b.size = Vector3.one * m.radius * 2f / Mathf.Max(0.0001f, t.lossyScale.x); c = b; }
                bodies.Add(rb); cols.Add(c); rbOf[m.b] = rb;
                if (m.parent != HumanBodyBones.LastBone && rbOf.TryGetValue(m.parent, out var prb))
                {
                    var j = t.gameObject.AddComponent<CharacterJoint>();
                    j.connectedBody = prb; j.enableProjection = true;
                    var lo = j.lowTwistLimit; lo.limit = -30f; j.lowTwistLimit = lo;
                    var hi = j.highTwistLimit; hi.limit = 30f; j.highTwistLimit = hi;
                    var s1 = j.swing1Limit; s1.limit = 40f; j.swing1Limit = s1;
                    var s2 = j.swing2Limit; s2.limit = 30f; j.swing2Limit = s2;
                }
            }
            // karakter kapsülleri ve ragdoll birbirini itmesin (ikisi de Ignore Raycast katmanında)
            Physics.IgnoreLayerCollision(root.layer, root.layer, true);
        }

        /// <summary>Ragdoll aç/kapa. Açınca animator durur, beden fizikle düşer; birkaç saniye sonra donar.</summary>
        bool ragdollBuilt;
        public void SetRagdoll(bool on, Vector3 push = default)
        {
            if (on && !ragdollBuilt) { ragdollBuilt = true; BuildRagdoll(); }
            ragdollOn = on;
            ragdollT = 0f;
            if (anim != null) anim.enabled = !on;
            foreach (var c in cols) if (c != null) c.enabled = on;
            foreach (var rb in bodies)
            {
                if (rb == null) continue;
                rb.isKinematic = !on;
                // yalnızca düşerken yumuşatma: canlıyken animator kemikleri sürer
                rb.interpolation = on ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
                if (on) { rb.linearVelocity = push; rb.angularVelocity = Vector3.zero; }
            }
            if (on && bodies.Count > 1 && push.sqrMagnitude > 0.01f) bodies[1].AddForce(push * 2f, ForceMode.VelocityChange);
            if (!on) curState = "";
        }

        /// <summary>Ragdoll yere oturunca dondur (kayıt, taşıma ve görüş için sabit dursun).</summary>
        public void TickRagdoll(float dt)
        {
            if (!ragdollOn) return;
            ragdollT += dt;
            if (ragdollT < 3f) return;
            bool still = true;
            foreach (var rb in bodies) if (rb != null && !rb.isKinematic && rb.linearVelocity.sqrMagnitude > 0.02f) { still = false; break; }
            if (still || ragdollT > 6f) foreach (var rb in bodies) if (rb != null) { rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.None; }
        }

        /// <summary>Ragdoll'un kalçası nerede (ceset konumu işaretleri için).</summary>
        public Vector3 HipsPosition => Hips != null ? Hips.position : root.transform.position;
    }
}
