using UnityEngine;
using UnityEngine.AI;

namespace IstanbulGolgeleri
{
    public enum OrderType { None, Move, Takedown, Shout, Interact, PickUp }

    /// <summary>Bir emir. Plan Modu'nda kuyruğa alınır, normal oyunda hemen uygulanır.</summary>
    public struct Order
    {
        public OrderType type;
        public Vector3 point;
        public bool run;
        public bool lethal;
        public Enemy target;
        public Interactable interactable;

        public static Order MoveTo(Vector3 p, bool run) => new Order { type = OrderType.Move, point = p, run = run };
        public static Order TakedownOf(Enemy e, bool lethal) => new Order { type = OrderType.Takedown, target = e, lethal = lethal };
        public static Order ShoutOrder() => new Order { type = OrderType.Shout };
        public static Order InteractWith(Interactable i) => new Order { type = OrderType.Interact, interactable = i };
        public static Order PickUpBody(Enemy e) => new Order { type = OrderType.PickUp, target = e };
    }

    /// <summary>
    /// Oynanabilir karakter (v0.1: Haldun). Tıkla-yürü, koşma, çömelme, etkisiz hâle getirme (kanca / kapış),
    /// nara, etkileşim, ceset taşıma (iki ceset).
    /// </summary>
    public class PlayerUnit : MonoBehaviour
    {
        [Header("Kimlik")]
        public string displayName = "Haldun";
        public string role = "Yüzbaşı · Lider";
        public int maxHealth = 4;

        [Header("Hız")]
        public float walkSpeed = 3.5f;
        public float runSpeed = 6f;
        public float crouchSpeed = 2f;
        public float carrySpeed = 2.8f;
        public int carryCapacity = 2;

        [Header("Yetenekler")]
        public float lethalTime = 0.7f;
        public float knockoutTime = 1.3f;
        public float lethalNoise = 2f;
        public float knockoutNoise = 1.5f;
        public float shoutRadius = 9f;
        public float shoutCooldown = 6f;

        [Header("Görsel")]
        public Transform model;

        public int Health { get; private set; }
        public bool IsDead { get; private set; }
        public bool Crouched { get; private set; }
        public bool Running { get; private set; }
        public Order CurrentOrder { get; private set; }
        public float ActionProgress => actionTotal > 0f ? 1f - actionTimer / actionTotal : 0f;
        public bool InAction => actionTimer > 0f;
        public float ShoutCooldownLeft { get; private set; }
        public readonly System.Collections.Generic.List<Enemy> Carrying = new System.Collections.Generic.List<Enemy>();

        /// <summary>Görünürlük açısından çömelmiş sayılır mı? Saldırırken ayağa kalkar.</summary>
        public bool IsCrouchedForVision => Crouched && !(InAction && pendingAction != OrderType.Interact);

        NavMeshAgent agent;
        float actionTimer, actionTotal;
        OrderType pendingAction = OrderType.None;
        Enemy pendingTarget;
        bool pendingLethal;
        Interactable pendingInteractable;
        float repathTimer;
        float footstepTimer;

        public NavMeshAgent Agent => agent;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            Health = maxHealth;
        }

        void OnEnable() { if (GameManager.Instance != null && !GameManager.Instance.Players.Contains(this)) GameManager.Instance.Players.Add(this); }
        void OnDisable() { if (GameManager.Instance != null) GameManager.Instance.Players.Remove(this); }

        void Start()
        {
            if (GameManager.Instance != null && !GameManager.Instance.Players.Contains(this)) GameManager.Instance.Players.Add(this);
            if (agent != null)
            {
                agent.enabled = true;
                agent.Warp(transform.position);
                agent.angularSpeed = 720f;
                agent.acceleration = 30f;
                agent.stoppingDistance = 0.1f;
                agent.autoBraking = true;
            }
            UpdateSpeed();
        }

        // ---------------- Emirler ----------------
        public void Issue(Order o)
        {
            if (IsDead || InAction) return;
            CurrentOrder = o;
            repathTimer = 0f;
            switch (o.type)
            {
                case OrderType.Move:
                    Running = o.run && !Crouched;
                    SetDestination(o.point);
                    break;
                case OrderType.Shout:
                    if (ShoutCooldownLeft > 0f) { GameManager.Instance.Push("Nara henüz hazır değil.", ToastKind.Warn); CurrentOrder = default; return; }
                    Stop();
                    BeginAction(OrderType.Shout, 0.4f);
                    break;
                default:
                    Running = false;
                    break;
            }
            UpdateSpeed();
        }

        public void ToggleCrouch()
        {
            if (IsDead) return;
            Crouched = !Crouched;
            if (Crouched) Running = false;
            if (model != null)
            {
                model.localScale = new Vector3(1f, Crouched ? 0.62f : 1f, 1f);
                model.localPosition = new Vector3(0f, Crouched ? 0.62f : 1f, 0f);
            }
            UpdateSpeed();
        }

        public void CancelOrder()
        {
            if (InAction) return;
            CurrentOrder = default;
            Stop();
        }

        // ---------------- Güncelleme ----------------
        void Update()
        {
            float dt = Time.deltaTime;
            if (IsDead || dt <= 0f) return;
            if (ShoutCooldownLeft > 0f) ShoutCooldownLeft -= dt;

            if (InAction)
            {
                actionTimer -= dt;
                if (pendingTarget != null) Face(pendingTarget.transform.position);
                if (actionTimer <= 0f) CompleteAction();
                UpdateCarried();
                return;
            }

            switch (CurrentOrder.type)
            {
                case OrderType.Move:
                    if (Arrived()) CurrentOrder = default;
                    break;
                case OrderType.Takedown:
                    UpdateApproach(CurrentOrder.target != null ? CurrentOrder.target.transform.position : transform.position, 1.25f, () =>
                    {
                        var t = CurrentOrder.target;
                        if (t == null || t.IsDown) { CurrentOrder = default; return; }
                        if (t.elite && !CurrentOrder.lethal)
                        {
                            GameManager.Instance.Push("Subay kapışla bayıltılamaz. Kanca kullan.", ToastKind.Warn);
                            CurrentOrder = default; return;
                        }
                        pendingTarget = t; pendingLethal = CurrentOrder.lethal;
                        BeginAction(OrderType.Takedown, CurrentOrder.lethal ? lethalTime : knockoutTime);
                    });
                    break;
                case OrderType.Interact:
                    UpdateApproach(CurrentOrder.interactable != null ? CurrentOrder.interactable.InteractPosition : transform.position, 1.1f, () =>
                    {
                        var it = CurrentOrder.interactable;
                        if (it == null || !it.CanUse(this)) { CurrentOrder = default; return; }
                        pendingInteractable = it;
                        BeginAction(OrderType.Interact, it.useTime);
                    });
                    break;
                case OrderType.PickUp:
                    UpdateApproach(CurrentOrder.target != null ? CurrentOrder.target.transform.position : transform.position, 1.4f, () =>
                    {
                        var t = CurrentOrder.target;
                        if (t == null || !t.IsDown || t.CarriedBy != null || t.Sunk) { CurrentOrder = default; return; }
                        if (Carrying.Count >= carryCapacity) { GameManager.Instance.Push("Daha fazla taşıyamaz.", ToastKind.Warn); CurrentOrder = default; return; }
                        pendingTarget = t;
                        BeginAction(OrderType.PickUp, 0.5f);
                    });
                    break;
            }

            UpdateFootsteps(dt);
            UpdateCarried();
        }

        void UpdateApproach(Vector3 target, float reach, System.Action onReach)
        {
            Vector3 d = target - transform.position; d.y = 0f;
            if (d.magnitude <= reach)
            {
                Stop();
                onReach();
                return;
            }
            repathTimer -= Time.deltaTime;
            if (repathTimer <= 0f || !agent.hasPath)
            {
                SetDestination(target);
                repathTimer = 0.2f;
            }
        }

        void UpdateFootsteps(float dt)
        {
            bool moving = agent != null && agent.enabled && agent.velocity.sqrMagnitude > 0.5f;
            if (!moving || !Running) { footstepTimer = 0f; return; }
            footstepTimer -= dt;
            if (footstepTimer <= 0f)
            {
                Noise.Emit(transform.position, 3.5f, NoiseKind.Footstep, true);
                footstepTimer = 0.5f;
            }
        }

        void UpdateCarried()
        {
            for (int i = 0; i < Carrying.Count; i++)
            {
                var e = Carrying[i];
                if (e == null) continue;
                Vector3 back = -transform.forward * 0.25f + transform.right * (i == 0 ? 0.15f : -0.15f);
                e.FollowCarrier(transform.position + back + Vector3.up * (Crouched ? 0.9f : 1.35f) + Vector3.up * i * 0.35f,
                                transform.rotation * Quaternion.Euler(0f, 90f, 0f));
            }
        }

        // ---------------- Eylemler ----------------
        void BeginAction(OrderType type, float time)
        {
            pendingAction = type;
            actionTimer = actionTotal = time;
            CurrentOrder = default;
        }

        void CompleteAction()
        {
            actionTimer = 0f;
            var type = pendingAction;
            pendingAction = OrderType.None;
            var gm = GameManager.Instance;
            switch (type)
            {
                case OrderType.Takedown:
                    if (pendingTarget != null && !pendingTarget.IsDown)
                    {
                        Vector3 d = pendingTarget.transform.position - transform.position; d.y = 0f;
                        if (d.magnitude <= 1.9f)
                        {
                            if (pendingLethal) pendingTarget.Kill(false); else pendingTarget.KnockOut();
                            gm.TakedownCount++;
                            Noise.Emit(pendingTarget.transform.position, pendingLethal ? lethalNoise : knockoutNoise,
                                       pendingLethal ? NoiseKind.Kill : NoiseKind.Scuffle);
                        }
                    }
                    break;
                case OrderType.Shout:
                    Noise.Emit(transform.position, shoutRadius, NoiseKind.Shout);
                    ShoutCooldownLeft = shoutCooldown;
                    break;
                case OrderType.Interact:
                    if (pendingInteractable != null && pendingInteractable.CanUse(this)) pendingInteractable.Use(this);
                    break;
                case OrderType.PickUp:
                    if (pendingTarget != null && pendingTarget.IsDown && pendingTarget.CarriedBy == null)
                    {
                        Carrying.Add(pendingTarget);
                        pendingTarget.PickUpBy(this);
                        UpdateSpeed();
                    }
                    break;
            }
            pendingTarget = null;
            pendingInteractable = null;
        }

        public void DropAll()
        {
            if (Carrying.Count == 0) return;
            for (int i = 0; i < Carrying.Count; i++)
            {
                var e = Carrying[i];
                if (e == null) continue;
                Vector3 p = transform.position + transform.right * (i == 0 ? 0.6f : -0.6f) - transform.forward * 0.4f;
                e.DropAt(p);
            }
            Carrying.Clear();
            UpdateSpeed();
        }

        // ---------------- Hasar ----------------
        public void TakeHit(Enemy shooter)
        {
            if (IsDead) return;
            Health--;
            GameManager.Instance.Push(displayName + " vuruldu!", ToastKind.Alarm);
            if (Health <= 0)
            {
                IsDead = true;
                DropAll();
                if (agent != null && agent.enabled) agent.ResetPath();
                if (model != null) { model.localRotation = Quaternion.Euler(90f, 0f, 0f); model.localPosition = new Vector3(0f, 0.3f, 0f); }
                GameManager.Instance.OnPlayerDied(this);
            }
        }

        // ---------------- Kayıt ----------------
        public UnitSave Capture()
        {
            var s = new UnitSave { name = displayName, pos = transform.position, yaw = transform.eulerAngles.y, hp = Health, crouched = Crouched, shoutCd = ShoutCooldownLeft };
            foreach (var e in Carrying) if (e != null) s.carrying.Add(e.id);
            return s;
        }

        public void Restore(UnitSave s, GameManager gm)
        {
            actionTimer = 0f; pendingAction = OrderType.None; pendingTarget = null; pendingInteractable = null;
            CurrentOrder = default;
            Health = s.hp; IsDead = Health <= 0; ShoutCooldownLeft = s.shoutCd;
            if (Crouched != s.crouched) ToggleCrouch();
            if (model != null && !IsDead) { model.localRotation = Quaternion.identity; model.localPosition = new Vector3(0f, Crouched ? 0.62f : 1f, 0f); }
            transform.rotation = Quaternion.Euler(0f, s.yaw, 0f);
            if (agent != null) { agent.enabled = true; agent.Warp(s.pos); agent.ResetPath(); }
            else transform.position = s.pos;
            Carrying.Clear();
            foreach (var id in s.carrying)
            {
                var e = gm.FindEnemy(id);
                if (e != null) { Carrying.Add(e); e.AttachCarrier(this); }
            }
            UpdateSpeed();
            UpdateCarried();
        }

        // ---------------- Yardımcılar ----------------
        void UpdateSpeed()
        {
            if (agent == null) return;
            float s = Crouched ? crouchSpeed : (Running ? runSpeed : walkSpeed);
            if (Carrying.Count > 0) s = Mathf.Min(s, carrySpeed);
            agent.speed = s;
        }

        void SetDestination(Vector3 p)
        {
            if (agent == null || !agent.enabled) return;
            agent.isStopped = false;
            NavMeshHit hit;
            if (NavMesh.SamplePosition(p, out hit, 2f, NavMesh.AllAreas)) agent.SetDestination(hit.position);
        }

        void Stop()
        {
            if (agent != null && agent.enabled) agent.ResetPath();
        }

        bool Arrived()
        {
            if (agent == null || !agent.enabled) return true;
            if (agent.pathPending) return false;
            return !agent.hasPath || agent.remainingDistance <= 0.15f;
        }

        void Face(Vector3 p)
        {
            Vector3 d = p - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.001f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 720f * Time.deltaTime);
        }
    }
}
