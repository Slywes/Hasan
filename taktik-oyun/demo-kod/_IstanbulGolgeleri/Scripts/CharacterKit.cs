using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace IstanbulGolgeleri
{
    // Karakter imzalarına bağlı dünya nesneleri (v0.8). Her biri sadece bir karakterin işine yarar:
    // "Bu kümeyi kim çözer?" sorusunun farklı cevapları burada doğar.

    /// <summary>Kıyafet sepeti (Leyla): hizmetçi kıyafetini giyer ya da çıkarır.</summary>
    public class DisguiseCrate : Interactable
    {
        public override bool CanUse(PlayerUnit u) => u != null && u.canDisguise && u.Carrying.Count == 0;
        public override string WhyNot(PlayerUnit u) => u != null && !u.canDisguise ? "Bu kıyafetler sadece Leyla'ya olur." : null;

        public override void Use(PlayerUnit u)
        {
            u.SetDisguise(!u.Disguised);
            GameManager.Instance.Push(u.Disguised ? u.displayName + " hizmetçi kıyafetini giydi. Koşma, çömelme, ceset taşıma: yoksa kılık bozulur. Subay 6 m'den tanır."
                                                  : u.displayName + " kılığını çıkardı.", ToastKind.Good);
            if (u.Disguised) Barks.Say(u, "disguise", true);
        }

        protected override void Start() { base.Start(); label = "Kıyafet sepeti (Leyla: kılık)"; }
    }

    /// <summary>Devrilebilir sandık yığını (Haldun): bir yöne devrilir, altında kalan muhafızlar "kaza" ile ölür.</summary>
    public class TopplingStack : Interactable
    {
        public Transform stack;
        public Vector3 fallDirection = Vector3.forward;
        public float fallLength = 3.6f;
        public float laneWidth = 1.8f;
        bool fallen;
        Vector3 restPos; Quaternion restRot;
        PlayerUnit user;

        public override bool StateFlag { get => fallen; set => SetFallen(value, false); }
        public override bool CanUse(PlayerUnit u) => !fallen && u != null && u.strong;
        public override string WhyNot(PlayerUnit u) => !fallen && u != null && !u.strong ? "Çok ağır. Sadece Haldun devirebilir." : null;

        void Awake() { if (stack != null) { restPos = stack.position; restRot = stack.rotation; } }

        public override void Use(PlayerUnit u)
        {
            if (fallen) return;
            user = u;
            SetFallen(true, true);
        }

        void SetFallen(bool f, bool animate)
        {
            fallen = f;
            label = f ? "Devrilmiş yığın" : "Yığını devir (Haldun · kaza)";
            StopAllCoroutines();
            if (stack == null) return;
            if (!f) { stack.position = restPos; stack.rotation = restRot; return; }
            if (animate) StartCoroutine(Fall());
            else Pose(1f);
        }

        void Pose(float k)
        {
            Vector3 dir = fallDirection; dir.y = 0f; dir.Normalize();
            Vector3 axis = Vector3.Cross(Vector3.up, dir);
            float h = stack.localScale.y;
            // tabandaki ön kenarın etrafında döner
            Vector3 pivot = new Vector3(restPos.x, 0f, restPos.z) + dir * stack.localScale.z * 0.5f;
            Quaternion r = Quaternion.AngleAxis(90f * k, axis);
            stack.rotation = r * restRot;
            stack.position = pivot + r * (restPos - pivot);
            if (k >= 1f) stack.position = new Vector3(stack.position.x, Mathf.Max(stack.position.y, stack.localScale.z * 0.5f), stack.position.z);
        }

        IEnumerator Fall()
        {
            Noise.Emit(transform.position, 4f, NoiseKind.Scuffle, true);
            float t = 0f;
            while (t < 1f) { t += Time.deltaTime / 0.55f; Pose(Mathf.Clamp01(t * t)); yield return null; }
            Vector3 dir = fallDirection; dir.y = 0f; dir.Normalize();
            Vector3 origin = new Vector3(restPos.x, 0f, restPos.z);
            int n = 0;
            foreach (var e in GameManager.Instance.Enemies.ToArray())
            {
                if (e == null || e.IsDown) continue;
                Vector3 rel = e.transform.position - origin; rel.y = 0f;
                float along = Vector3.Dot(rel, dir), side = Mathf.Abs(Vector3.Dot(rel, Vector3.Cross(Vector3.up, dir)));
                if (along < 0.3f || along > fallLength + 0.4f || side > laneWidth * 0.5f) continue;
                e.Kill(true); GameManager.Instance.TakedownCount++; n++;
            }
            Noise.Emit(origin + dir * fallLength * 0.6f, 8f, NoiseKind.Crash, true);
            if (n > 0) { GameManager.Instance.Push("Kaza: yığın " + n + " muhafızın üstüne devrildi.", ToastKind.Good); if (user != null) Barks.Say(user, "accident", true); }
        }
    }

    /// <summary>Telgraf kutusu (Hilmi): hattı keser. Çan çalsa da kışladan takviye gelmez.</summary>
    public class TelegraphBox : Interactable
    {
        bool cut;
        public override bool StateFlag { get => cut; set { cut = value; Apply(); } }
        public override bool CanUse(PlayerUnit u) => !cut && u != null && u.canPick;
        public override string WhyNot(PlayerUnit u) => !cut && u != null && !u.canPick ? "Telgraf düzeneği. Sadece Hilmi güvenle kesebilir." : null;

        public override void Use(PlayerUnit u)
        {
            cut = true;
            Apply();
            GameManager.Instance.Push("Telgraf hattı kesildi: çan çalsa da kışladan takviye gelmeyecek.", ToastKind.Good);
            Barks.Say(u, "wirecut", true);
        }

        void Apply()
        {
            label = cut ? "Telgraf kutusu (hat kesik)" : "Telgraf hattını kes (Hilmi)";
            var rp = FindFirstObjectByType<ReinforcementPoint>();
            if (rp != null) rp.lineCut = cut;
        }

        protected override void Start() { base.Start(); Apply(); }
    }

    /// <summary>Gizli not (Leyla): Fransızca yazılmış. Sadece Leyla okur, isteğe bağlı hedef.</summary>
    public class SecretNote : Interactable
    {
        public static readonly List<SecretNote> All = new List<SecretNote>();
        [TextArea] public string content = "\"Sevkiyat Salı gecesi Tophane'den. Liste bende. — S.B.\"";
        [Tooltip("Okuyan karakterin yüksek sesle söylediği çeviri (seslendirilir)")] [TextArea] public string readAloud = "";
        bool read;
        public bool IsRead => read;
        protected override void OnEnable() { base.OnEnable(); if (!All.Contains(this)) All.Add(this); }
        protected override void OnDisable() { base.OnDisable(); All.Remove(this); }
        public override bool StateFlag { get => read; set { read = value; label = read ? "Okunmuş not" : "Fransızca not (Leyla okur)"; } }
        public override bool CanUse(PlayerUnit u) => !read && u != null && u.canRead;
        public override string WhyNot(PlayerUnit u) => !read && u != null && !u.canRead ? "Fransızca bir not. Sadece Leyla okuyabilir." : null;

        public override void Use(PlayerUnit u)
        {
            StateFlag = true;
            var gm = GameManager.Instance;
            gm.Push("Gizli not okundu: " + content, ToastKind.Good);
            if (!string.IsNullOrEmpty(readAloud)) Barks.Script(u.displayName, u.color, readAloud, true); // v1.7: Leyla çevirerek fısıldar
            else Barks.Say(u, "note", true);
        }

        protected override void Start() { base.Start(); StateFlag = read; }
    }

    /// <summary>Tel tuzağı (Hilmi): iki kazık arasına gerilmiş tel. İlk geçen muhafız düşer ve bayılır (sessiz).</summary>
    public class TripWire : MonoBehaviour
    {
        public float radius = 0.85f;
        static Material mat;

        public static TripWire Spawn(Vector3 pos, float yaw)
        {
            var go = new GameObject("TelTuzagi");
            go.transform.position = new Vector3(pos.x, 0f, pos.z);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.layer = Vision.IgnoreRaycastLayer;
            var tw = go.AddComponent<TripWire>();
            if (mat == null) mat = new Material(GameManager.LineMaterial) { color = new Color(0.75f, 0.75f, 0.7f) };
            for (int s = -1; s <= 1; s += 2)
            {
                var stake = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(stake.GetComponent<Collider>());
                stake.transform.SetParent(go.transform, false);
                stake.transform.localPosition = new Vector3(0f, 0.15f, s * 0.8f);
                stake.transform.localScale = new Vector3(0.06f, 0.3f, 0.06f);
                stake.GetComponent<Renderer>().sharedMaterial = mat;
                stake.layer = Vision.IgnoreRaycastLayer;
            }
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false; lr.positionCount = 2; lr.widthMultiplier = 0.02f;
            lr.SetPosition(0, new Vector3(0f, 0.2f, -0.8f)); lr.SetPosition(1, new Vector3(0f, 0.2f, 0.8f));
            lr.material = GameManager.LineMaterial; lr.startColor = lr.endColor = new Color(0.85f, 0.85f, 0.8f, 0.9f);
            return tw;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            foreach (var e in gm.Enemies)
            {
                if (e == null || e.IsDown) continue;
                // Tel boyunca (1,6 m) ve 0,4 m kalınlıkta bir şerit
                Vector3 rel = transform.InverseTransformPoint(e.transform.position);
                if (Mathf.Abs(rel.z) > 0.95f || Mathf.Abs(rel.x) > 0.45f) continue;
                e.KnockOut(false);
                gm.TakedownCount++;
                Noise.Emit(transform.position, 2f, NoiseKind.Scuffle, true);
                gm.Push("Tel tuzağı: muhafız takılıp düştü, bayıldı.", ToastKind.Good);
                Destroy(gameObject);
                return;
            }
        }
    }
}
