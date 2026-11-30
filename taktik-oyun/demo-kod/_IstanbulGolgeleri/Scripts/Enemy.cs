using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace IstanbulGolgeleri
{
    [Serializable]
    public class RoutePoint
    {
        public Vector3 position;
        public float wait = 2f;
        public float lookYaw = 0f; // beklerken bakılan yön (derece, dünya Y ekseni)
    }

    public enum EnemyState { Routine, Investigate, Alarm, Down }

    /// <summary>
    /// Muhafız yapay zekâsı v0.1: devriye / nöbet, algı (görüş ve ses), sarı dolumla fark etme,
    /// araştırma, alarm ve arama, ceset bulma. Bayıltılabilir ve öldürülebilir; cesedi taşınabilir.
    /// </summary>
    public class Enemy : MonoBehaviour
    {
        [Header("Kimlik")]
        public string id = "m1";
        public bool elite = false;

        [Header("Rutin")]
        public List<RoutePoint> route = new List<RoutePoint>();
        public float walkSpeed = 1.8f;
        public float runSpeed = 4.2f;

        [Header("Görsel")]
        public Transform model; // gövde (yatırma / renk için)

        // --- çalışma durumu ---
        public EnemyState State { get; private set; } = EnemyState.Routine;
        public bool IsDown => State == EnemyState.Down;
        public bool IsDead { get; private set; }
        public bool IsUnconscious { get; private set; }
        public bool Hidden { get; private set; }
        public bool Sunk { get; private set; }
        public bool Accident { get; private set; }
        public bool Discovered { get; set; }
        public PlayerUnit CarriedBy { get; private set; }
        public float DetectProgress { get; private set; }
        public bool IsDetectingPlayer => State != EnemyState.Alarm && State != EnemyState.Down && seenPlayer != null && DetectProgress > 0.01f;
        public bool SeesPlayerNow => seenPlayer != null;
        public PlayerUnit SeenPlayer => seenPlayer;
        public bool IsBlind => blindTimer > 0f;
        float blindTimer;

        NavMeshAgent agent;
        int routeIndex;
        float waitTimer;
        bool arrived;
        float lookTimer;
        float baseYaw;
        float desiredYaw;
        bool hasDesiredYaw;
        Vector3 investigatePoint;
        Vector3 lastKnown;
        float searchTimer;
        float aimTimer;
        float wakeTimer;
        float turnHeadTimer;
        PlayerUnit seenPlayer;
        Enemy seenBody;
        Renderer[] renderers;
        Color[] baseColors;
        System.Random rng;

        public NavMeshAgent Agent => agent;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            renderers = GetComponentsInChildren<Renderer>();
            baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) baseColors[i] = renderers[i].material.color;
            rng = new System.Random(id.GetHashCode());
        }

        void OnEnable() { if (GameManager.Instance != null && !GameManager.Instance.Enemies.Contains(this)) GameManager.Instance.Enemies.Add(this); }
        void OnDisable() { if (GameManager.Instance != null) GameManager.Instance.Enemies.Remove(this); }

        void Start()
        {
            if (GameManager.Instance != null && !GameManager.Instance.Enemies.Contains(this)) GameManager.Instance.Enemies.Add(this);
            if (agent != null)
            {
                agent.enabled = true;
                agent.Warp(transform.position);
                agent.speed = walkSpeed;
                agent.angularSpeed = 360f;
                agent.acceleration = 12f;
                agent.stoppingDistance = 0.15f;
            }
            baseYaw = transform.eulerAngles.y;
            if (route.Count > 0) { routeIndex = 0; GoTo(route[0].position, walkSpeed); }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (State == EnemyState.Down)
            {
                UpdateDown(dt);
                return;
            }

            if (blindTimer > 0f)
            {
                blindTimer -= dt;
                seenPlayer = null;
                DetectProgress = Mathf.Max(0f, DetectProgress - Vision.DetectDecay * dt);
                StopMoving();
                SetDesiredYaw(transform.eulerAngles.y + 30f);
                ApplyRotation(dt);
                if (blindTimer <= 0f) StartInvestigate(transform.position, false);
                return;
            }

            Perceive(dt);
            if (State == EnemyState.Down) return;

            switch (State)
            {
                case EnemyState.Routine: UpdateRoutine(dt); break;
                case EnemyState.Investigate: UpdateInvestigate(dt); break;
                case EnemyState.Alarm: UpdateAlarm(dt); break;
            }

            if (turnHeadTimer > 0f) turnHeadTimer -= dt;
            ApplyRotation(dt);
        }

        // ---------------- Algı ----------------
        void Perceive(float dt)
        {
            var gm = GameManager.Instance;
            PlayerUnit best = null; float bestDist = float.MaxValue;
            foreach (var p in gm.Players)
            {
                if (p == null || p.IsDead) continue;
                if (Vision.CanSee(this, p.transform.position, p.IsCrouchedForVision, false))
                {
                    float d = FlatDistance(p.transform.position);
                    if (d < bestDist) { bestDist = d; best = p; }
                }
            }
            seenPlayer = best;
            seenBody = null;

            if (best != null)
            {
                if (State == EnemyState.Alarm)
                {
                    lastKnown = best.transform.position;
                    gm.RefreshAlarm(lastKnown);
                    DetectProgress = bestDist;
                    return;
                }
                float rate = Vision.DetectRate;
                if (gm.Alerted) rate *= 1.3f;
                if (elite) rate *= 1.2f;
                if (State == EnemyState.Investigate) rate *= 1.3f;
                DetectProgress = Mathf.Min(DetectProgress + rate * dt, Vision.RangeOf(this) + 1f);
                if (DetectProgress >= bestDist)
                {
                    gm.RaiseAlarm(best.transform.position, this);
                }
                return;
            }

            if (State != EnemyState.Alarm)
            {
                Enemy body = null; float bd = float.MaxValue;
                foreach (var e in gm.Enemies)
                {
                    if (e == null || e == this || !e.IsDown || e.Discovered || e.Hidden || e.CarriedBy != null) continue;
                    if (Vision.CanSee(this, e.transform.position, false, true))
                    {
                        float d = FlatDistance(e.transform.position);
                        if (d < bd) { bd = d; body = e; }
                    }
                }
                if (body != null)
                {
                    seenBody = body;
                    DetectProgress = Mathf.Min(DetectProgress + Vision.DetectRate * dt, Vision.RangeOf(this) + 1f);
                    if (DetectProgress >= bd)
                    {
                        body.Discovered = true;
                        DetectProgress = 0f;
                        if (body.Accident)
                        {
                            gm.Push("Bir muhafız kaza yerini inceliyor.", ToastKind.Warn);
                            StartInvestigate(body.transform.position, true);
                        }
                        else
                        {
                            gm.Push("Bir muhafız ceset buldu!", ToastKind.Alarm);
                            gm.RaiseAlarm(body.transform.position, this);
                        }
                    }
                    return;
                }
            }

            DetectProgress = Mathf.Max(0f, DetectProgress - Vision.DetectDecay * dt);
        }

        float FlatDistance(Vector3 p) { Vector3 d = p - transform.position; d.y = 0f; return d.magnitude; }

        // ---------------- Rutin ----------------
        void UpdateRoutine(float dt)
        {
            if (route.Count == 0) return;
            RoutePoint rp = route[routeIndex];
            if (!arrived)
            {
                if (ReachedDestination())
                {
                    arrived = true;
                    waitTimer = rp.wait;
                    SetDesiredYaw(rp.lookYaw);
                }
            }
            else
            {
                waitTimer -= dt;
                if (waitTimer <= 0f)
                {
                    routeIndex = (routeIndex + 1) % route.Count;
                    GoTo(route[routeIndex].position, walkSpeed);
                }
            }
        }

        // ---------------- Araştırma ----------------
        void StartInvestigate(Vector3 point, bool run)
        {
            State = EnemyState.Investigate;
            investigatePoint = point;
            lookTimer = 0f;
            GoTo(point, run ? runSpeed : walkSpeed * 1.3f);
        }

        void UpdateInvestigate(float dt)
        {
            if (!arrived)
            {
                if (ReachedDestination(1.2f))
                {
                    arrived = true;
                    lookTimer = 4f;
                    baseYaw = transform.eulerAngles.y;
                    StopMoving();
                }
                return;
            }
            lookTimer -= dt;
            float ph = 4f - lookTimer;
            SetDesiredYaw(baseYaw + (ph < 1.3f ? 0f : ph < 2.6f ? 80f : -80f));
            if (lookTimer <= 0f) ResumeRoutine();
        }

        void ResumeRoutine()
        {
            State = EnemyState.Routine;
            hasDesiredYaw = false;
            if (route.Count > 0) GoTo(route[routeIndex].position, walkSpeed);
        }

        // ---------------- Alarm ----------------
        public void EnterAlarm(Vector3 pos, bool respond)
        {
            if (IsDown) return;
            State = EnemyState.Alarm;
            DetectProgress = 0f;
            lastKnown = respond ? pos : transform.position;
            searchTimer = respond ? 0f : 999f;
            aimTimer = 0f;
            if (respond) GoTo(pos, runSpeed); else StopMoving();
        }

        public void OnAlarmEnded()
        {
            if (IsDown) return;
            if (State == EnemyState.Alarm) ResumeRoutine();
            DetectProgress = 0f;
        }

        void UpdateAlarm(float dt)
        {
            if (seenPlayer != null && !seenPlayer.IsDead)
            {
                StopMoving();
                SetDesiredYaw(YawTo(seenPlayer.transform.position));
                aimTimer += dt;
                if (aimTimer >= 0.8f)
                {
                    aimTimer = -0.6f;
                    Noise.Emit(transform.position, 14f, NoiseKind.Gunshot);
                    seenPlayer.TakeHit(this);
                }
                return;
            }
            if (aimTimer > 0f) aimTimer = 0f;
            if (aimTimer < 0f) aimTimer = Mathf.Min(0f, aimTimer + dt);

            if (agent.enabled && agent.hasPath && !ReachedDestination(1f)) return;
            searchTimer -= dt;
            SetDesiredYaw(transform.eulerAngles.y + 45f);
            if (searchTimer <= 0f)
            {
                Vector3 offset = new Vector3((float)(rng.NextDouble() * 2 - 1), 0f, (float)(rng.NextDouble() * 2 - 1)) * 5f;
                NavMeshHit hit;
                if (NavMesh.SamplePosition(lastKnown + offset, out hit, 3f, NavMesh.AllAreas)) GoTo(hit.position, runSpeed * 0.8f);
                searchTimer = 3f;
            }
        }

        // ---------------- Ses ----------------
        public void OnNoise(Vector3 pos, NoiseKind kind)
        {
            if (IsDown) return;
            if (State == EnemyState.Alarm)
            {
                if (kind != NoiseKind.Footstep) { lastKnown = pos; GoTo(pos, runSpeed); }
                return;
            }
            if (kind == NoiseKind.Gunshot)
            {
                GameManager.Instance.RaiseAlarm(pos, this);
                return;
            }
            if (elite && (kind == NoiseKind.Shout || kind == NoiseKind.Clock))
            {
                // Subay yerinden ayrılmaz, sadece başını çevirir.
                turnHeadTimer = 2.5f;
                SetDesiredYaw(YawTo(pos));
                return;
            }
            StartInvestigate(pos, kind == NoiseKind.Kill || kind == NoiseKind.Crash || kind == NoiseKind.Rifle);
        }

        // ---------------- Körlük (kolonya) ----------------
        public void Blind(float seconds)
        {
            if (IsDown) return;
            blindTimer = Mathf.Max(blindTimer, seconds);
            DetectProgress = 0f;
        }

        // ---------------- Etkisiz hâle getirilme ----------------
        public void Kill(bool accident)
        {
            if (IsDown) return;
            IsDead = true; IsUnconscious = false; Accident = accident;
            GoDown();
        }

        public void KnockOut()
        {
            if (IsDown) return;
            IsUnconscious = true; IsDead = false; Accident = false;
            wakeTimer = 45f;
            GoDown();
        }

        void GoDown()
        {
            State = EnemyState.Down;
            DetectProgress = 0f;
            seenPlayer = null;
            if (agent != null && agent.enabled) { agent.ResetPath(); agent.enabled = false; }
            SetLyingPose(true);
            Tint(IsDead ? 0.45f : 0.7f);
        }

        void UpdateDown(float dt)
        {
            if (!IsUnconscious || Sunk) return;
            wakeTimer -= dt;
            if (wakeTimer <= 0f && CarriedBy == null) WakeUp();
        }

        void WakeUp()
        {
            IsUnconscious = false;
            Hidden = false;
            Discovered = false;
            SetLyingPose(false);
            Tint(1f);
            if (agent != null) { agent.enabled = true; agent.Warp(transform.position); }
            GameManager.Instance.Push("Bayılan bir muhafız ayıldı!", ToastKind.Warn);
            StartInvestigate(transform.position, false);
        }

        // ---------------- Taşıma / saklama ----------------
        public void PickUpBy(PlayerUnit p)
        {
            CarriedBy = p;
            Hidden = false;
        }

        public void DropAt(Vector3 pos)
        {
            CarriedBy = null;
            transform.position = new Vector3(pos.x, 0f, pos.z);
            SetLyingPose(true);
            HidingSpot spot = HidingSpot.At(transform.position);
            Hidden = spot != null;
            if (spot != null && spot.kind == HidingKind.Water)
            {
                Sunk = true;
                IsUnconscious = false;
                IsDead = true;
                SetVisible(false);
                GameManager.Instance.Push("Ceset suya bırakıldı.", ToastKind.Good);
            }
            else if (spot != null) GameManager.Instance.Push("Ceset saklandı: " + spot.label, ToastKind.Good);
        }

        public void FollowCarrier(Vector3 pos, Quaternion rot)
        {
            transform.position = pos;
            transform.rotation = rot;
        }

        // ---------------- Kayıt ----------------
        public EnemySave Capture()
        {
            return new EnemySave
            {
                id = id, pos = transform.position, yaw = transform.eulerAngles.y, state = (int)State,
                routeIndex = routeIndex, arrived = arrived, waitTimer = waitTimer, dead = IsDead, unconscious = IsUnconscious,
                hidden = Hidden, sunk = Sunk, accident = Accident, discovered = Discovered, wakeTimer = wakeTimer,
                carriedBy = CarriedBy != null ? CarriedBy.displayName : "", detect = DetectProgress,
                lastKnown = lastKnown, investigatePoint = investigatePoint, lookTimer = lookTimer, baseYaw = baseYaw, blind = blindTimer
            };
        }

        public void Restore(EnemySave s)
        {
            State = (EnemyState)s.state;
            IsDead = s.dead; IsUnconscious = s.unconscious; Hidden = s.hidden; Sunk = s.sunk; Accident = s.accident;
            Discovered = s.discovered; wakeTimer = s.wakeTimer; DetectProgress = s.detect;
            routeIndex = Mathf.Clamp(s.routeIndex, 0, Mathf.Max(0, route.Count - 1));
            arrived = s.arrived; waitTimer = s.waitTimer; lastKnown = s.lastKnown; investigatePoint = s.investigatePoint;
            lookTimer = s.lookTimer; baseYaw = s.baseYaw; hasDesiredYaw = false; aimTimer = 0f; searchTimer = 0f; blindTimer = s.blind;
            CarriedBy = null;
            transform.position = s.pos;
            transform.rotation = Quaternion.Euler(0f, s.yaw, 0f);
            SetVisible(!Sunk);
            if (State == EnemyState.Down)
            {
                if (agent != null && agent.enabled) agent.enabled = false;
                SetLyingPose(true);
                Tint(IsDead ? 0.45f : 0.7f);
            }
            else
            {
                SetLyingPose(false);
                Tint(1f);
                if (agent != null) { agent.enabled = true; agent.Warp(s.pos); }
                if (State == EnemyState.Routine && route.Count > 0 && !arrived) GoTo(route[routeIndex].position, walkSpeed);
                else if (State == EnemyState.Investigate && !arrived) GoTo(investigatePoint, walkSpeed * 1.3f);
                else if (State == EnemyState.Alarm) GoTo(lastKnown, runSpeed);
                else StopMoving();
            }
        }

        public void AttachCarrier(PlayerUnit p) { CarriedBy = p; }

        // ---------------- Yardımcılar ----------------
        void GoTo(Vector3 pos, float speed)
        {
            arrived = false;
            hasDesiredYaw = false;
            if (agent == null || !agent.enabled) return;
            agent.isStopped = false;
            agent.speed = speed;
            agent.updateRotation = true;
            agent.SetDestination(pos);
        }

        void StopMoving()
        {
            if (agent == null || !agent.enabled) return;
            agent.ResetPath();
        }

        bool ReachedDestination(float tolerance = 0.3f)
        {
            if (agent == null || !agent.enabled) return true;
            if (agent.pathPending) return false;
            return agent.remainingDistance <= Mathf.Max(agent.stoppingDistance, tolerance);
        }

        float YawTo(Vector3 p)
        {
            Vector3 d = p - transform.position; d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) return transform.eulerAngles.y;
            return Quaternion.LookRotation(d).eulerAngles.y;
        }

        void SetDesiredYaw(float yaw) { desiredYaw = yaw; hasDesiredYaw = true; }

        void ApplyRotation(float dt)
        {
            bool moving = agent != null && agent.enabled && agent.hasPath && agent.velocity.sqrMagnitude > 0.05f;
            if (moving && turnHeadTimer <= 0f) { if (agent != null) agent.updateRotation = true; return; }
            if (!hasDesiredYaw) return;
            if (agent != null && agent.enabled) agent.updateRotation = false;
            Quaternion target = Quaternion.Euler(0f, desiredYaw, 0f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, 200f * dt);
        }

        void SetLyingPose(bool lying)
        {
            if (model == null) return;
            model.localRotation = lying ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;
            model.localPosition = lying ? new Vector3(0f, 0.3f, 0f) : new Vector3(0f, 1f, 0f);
        }

        void Tint(float k)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                Color c = baseColors[i] * k; c.a = 1f;
                renderers[i].material.color = c;
            }
        }

        void SetVisible(bool v)
        {
            foreach (var r in renderers) if (r != null) r.enabled = v;
            var cone = GetComponentInChildren<VisionCone>();
            if (cone != null) cone.enabled = v;
        }
    }
}
