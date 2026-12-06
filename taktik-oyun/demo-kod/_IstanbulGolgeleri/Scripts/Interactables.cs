using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace IstanbulGolgeleri
{
    /// <summary>Etkileşime girilebilen her şeyin ortak tabanı (kapı, kol, belge, kaza tetikleyicisi...).</summary>
    public abstract class Interactable : MonoBehaviour
    {
        public string id = "etkilesim";
        public string label = "Etkileşim";
        public Transform interactPoint;
        public float useTime = 0.6f;

        public Vector3 InteractPosition => interactPoint != null ? interactPoint.position : transform.position;
        public virtual bool CanUse(PlayerUnit u) => true;
        /// <summary>Kullanamıyorsa nedeni (ipucunda ve tıklayınca gösterilir). Null: söylenecek bir şey yok.</summary>
        public virtual string WhyNot(PlayerUnit u) => null;
        /// <summary>Kullanım süresi karaktere göre değişebilir (maymuncuk 2 sn, omuzlama 0,8 sn).</summary>
        public virtual float UseTimeFor(PlayerUnit u) => useTime;
        public abstract void Use(PlayerUnit u);
        public virtual bool StateFlag { get => false; set { } }
        /// <summary>İkiden fazla durumu olan nesneler için (kayıt). Varsayılan: StateFlag.</summary>
        public virtual int StateValue { get => StateFlag ? 1 : 0; set => StateFlag = value != 0; }

        protected virtual void OnEnable() { if (GameManager.Instance != null && !GameManager.Instance.Interactables.Contains(this)) GameManager.Instance.Interactables.Add(this); }
        protected virtual void OnDisable() { if (GameManager.Instance != null) GameManager.Instance.Interactables.Remove(this); }
        protected virtual void Start() { if (GameManager.Instance != null && !GameManager.Instance.Interactables.Contains(this)) GameManager.Instance.Interactables.Add(this); }
    }

    /// <summary>
    /// Çevresel kaza: vinçte asılı sandık. Kol çekilince sandık düşer, altındakileri "kaza" olarak öldürür.
    /// Kaza cesetleri alarm değil araştırma başlatır.
    /// </summary>
    public class HangingCrate : Interactable
    {
        public Transform crate;
        public LineRenderer rope;
        public Transform ropeTop;
        public float killRadius = 1.6f;
        bool dropped;
        Vector3 hangPosition;
        PlayerUnit user;

        public override bool StateFlag { get => dropped; set => SetDropped(value); }

        void Awake() { if (crate != null) hangPosition = crate.position; }

        public override bool CanUse(PlayerUnit u) => !dropped;

        public override void Use(PlayerUnit u)
        {
            if (dropped) return;
            dropped = true;
            user = u;
            StartCoroutine(Fall());
        }

        IEnumerator Fall()
        {
            Vector3 start = crate.position;
            Vector3 end = new Vector3(start.x, crate.localScale.y * 0.5f, start.z);
            float t = 0f;
            if (rope != null) rope.enabled = false;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.45f;
                crate.position = Vector3.Lerp(start, end, t * t);
                yield return null;
            }
            crate.position = end;
            int hits = 0;
            foreach (var e in GameManager.Instance.Enemies)
            {
                if (e == null || e.IsDown) continue;
                Vector3 d = e.transform.position - end; d.y = 0f;
                if (d.magnitude <= killRadius) { e.Kill(true); hits++; GameManager.Instance.TakedownCount++; }
            }
            Noise.Emit(end, 7f, NoiseKind.Crash);
            EnableObstacle(true);
            GameManager.Instance.Push(hits > 0 ? "Kaza! Sandık bir muhafızın üstüne düştü." : "Sandık yere çakıldı.", hits > 0 ? ToastKind.Good : ToastKind.Warn);
            if (hits > 0 && user != null) Barks.Say(user, "accident", true);
        }

        void SetDropped(bool v)
        {
            StopAllCoroutines();
            dropped = v;
            if (crate == null) return;
            crate.position = v ? new Vector3(hangPosition.x, crate.localScale.y * 0.5f, hangPosition.z) : hangPosition;
            if (rope != null) rope.enabled = !v;
            EnableObstacle(v);
        }

        void EnableObstacle(bool v)
        {
            var obs = crate.GetComponent<NavMeshObstacle>();
            if (obs != null) obs.enabled = v;
            var col = crate.GetComponent<Collider>();
            if (col != null) col.enabled = v;
        }

        void LateUpdate()
        {
            if (rope != null && rope.enabled && ropeTop != null && crate != null)
            {
                rope.SetPosition(0, ropeTop.position);
                rope.SetPosition(1, crate.position + Vector3.up * crate.localScale.y * 0.5f);
            }
        }
    }

    /// <summary>Görev eşyası (sevk defteri). Alınınca görev ilerler.</summary>
    public class ObjectiveItem : Interactable
    {
        bool taken;
        [TextArea] public string pickupMessage = "sevk defterini aldı! Şimdi iskeledeki kayığa.";
        [TextArea] public string objectiveAfter = "Defter alındı. Ekibi iskeledeki kayığa ulaştır.";
        public static string BaseObjective;
        public override bool StateFlag
        {
            get => taken;
            set
            {
                taken = value; gameObject.SetActive(!value);
                var gm = GameManager.Instance;
                if (gm != null) { if (BaseObjective == null) BaseObjective = gm.objectiveText; gm.objectiveText = value ? objectiveAfter : BaseObjective; }
            }
        }
        public override bool CanUse(PlayerUnit u) => !taken;
        public override void Use(PlayerUnit u)
        {
            var gm = GameManager.Instance;
            if (BaseObjective == null) BaseObjective = gm.objectiveText;
            taken = true;
            gm.HasDocument = true;
            gm.objectiveText = objectiveAfter;
            gm.Push(u.displayName + " " + pickupMessage, ToastKind.Good);
            Barks.Say(GameManager.Instance.FindPlayer("Haldun") ?? u, "doc", true);
            gameObject.SetActive(false);
        }

        void Update()
        {
            transform.Rotate(0f, 60f * Time.deltaTime, 0f, Space.World);
        }
    }

    /// <summary>Çıkış bölgesi. Belge alınmışsa ve oyuncu içindeyse görev biter.</summary>
    [RequireComponent(typeof(Collider))]
    public class ExitZone : MonoBehaviour
    {
        float warnCooldown;
        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Victory || gm.GameOver) return;
            warnCooldown -= Time.unscaledDeltaTime;
            Bounds b = GetComponent<Collider>().bounds; b.Expand(new Vector3(0f, 4f, 0f));
            int alive = 0, inside = 0;
            foreach (var p in gm.Players)
            {
                if (p == null || p.IsDead) continue;
                alive++;
                if (b.Contains(p.transform.position)) inside++;
            }
            if (inside == 0) return;
            if (!gm.HasDocument) { if (warnCooldown <= 0f) { gm.Push("Sevk defteri olmadan gidemeyiz!", ToastKind.Warn); warnCooldown = 4f; } return; }
            if (inside == alive) gm.OnVictory();
            else if (warnCooldown <= 0f) { gm.Push("Herkes çıkışa ulaşmalı (" + inside + "/" + alive + ").", ToastKind.Warn); warnCooldown = 4f; }
        }
    }
}
