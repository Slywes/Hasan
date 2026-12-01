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

    /// <summary>Kayıt dosyası sayıları kullandığı için yeni durumlar hep sona eklenir.</summary>
    public enum EnemyState { Routine, Investigate, Alarm, Down, RunToBell }

    /// <summary>
    /// Muhafız yapay zekâsı v0.3 "Yaşayan Muhafızlar":
    ///  - devriye / nöbet, görüş ve ses, sarı dolumla fark etme, araştırma, ceset bulma
    ///  - kişilik (Dikkatli, Tembel, Korkak, Cesur, Meraklı) algıyı ve kararları değiştirir
    ///  - ekip iletişimi: fark eden bağırır, yakındakiler gelir, biri alarm çanına koşar
    ///  - bölgelere bölünmüş arama (saklanma yerleri dahil), yoklamada kaybolanları arama
    ///  - sönen feneri fark edip yeniden yakma
    /// </summary>
    public class Enemy : MonoBehaviour
    {
        [Header("Kimlik")]
        public string id = "m1";
        public bool elite = false;
        public Trait trait = Trait.Normal;
        [Tooltip("Yerinden ayrılmaz: yem seslerine (nara, saat, taş) sadece başını çevirir. Cesede ve alarma yine tepki verir.")]
        public bool stationary = false;
        [Tooltip("0 = varsayılan. Çatı nişancısı: dar (40°) ve uzun (18 m) koni.")]
        public float fovOverride = 0f;
        public float rangeOverride = 0f;
        public string typeName = "";
        [Tooltip("Yoklamayı bu muhafız yapar (nöbetçi çavuş). Yoksa subay yapar.")]
        public bool rollCaller = false;
        [Tooltip("Sahne başında ceset olarak başlar (Ch1: Çavuş Hasan'ın naaşı). Bulunmuş sayılır, alarm vermez.")]
        public bool startDead = false;
        [Tooltip("Yoldaş (eş) muhafızın kimliği. Eşini en son gördüğü yerde bulamazsa şüphelenir; sese birlikte gelirler.")]
        public string buddyId = "";

        [Header("Rutin")]
        public List<RoutePoint> route = new List<RoutePoint>();
        public float walkSpeed = 1.8f;
        public float runSpeed = 4.2f;

        [Header("Fener (fenerli devriye)")]
        [Tooltip("0 = fenersiz. Önündeki halkayı aydınlatır: orada çömelen herkese görünür.")]
        public float lanternRadius = 0f;
        public Light lantern;

        [Header("Görsel")]
        public Transform model; // gövde (yatırma / renk için)

        // --- çalışma durumu ---
        public EnemyState State { get; private set; } = EnemyState.Routine;
        public bool IsDown => State == EnemyState.Down;
        public bool InCombat => State == EnemyState.Alarm || State == EnemyState.RunToBell;
        public bool IsDead { get; private set; }
        public bool IsUnconscious { get; private set; }
        public bool Hidden { get; private set; }
        public bool Sunk { get; private set; }
        public bool Accident { get; private set; }
        public bool Discovered { get; set; }
        /// <summary>Yoklamada eksik olduğu fark edildi (bir kez sayılır).</summary>
        public bool Missed { get; set; }
        /// <summary>Bağlandı: ayılsa da kımıldayamaz.</summary>
        public bool Tied { get; private set; }
        public PlayerUnit CarriedBy { get; private set; }
        public float DetectProgress { get; private set; }
        public bool IsDetectingPlayer => !InCombat && State != EnemyState.Down && seenPlayer != null && DetectProgress > 0.01f;
        public bool SeesPlayerNow => seenPlayer != null;
        public PlayerUnit SeenPlayer => seenPlayer;
        public bool IsBlind => blindTimer > 0f;
        /// <summary>Sersemledi (tüfek subayı sersemletir): görmez, kımıldamaz, herkesin yakın dövüşüne açıktır.</summary>
        public bool IsStaggered => blindTimer > 0f && staggered;
        /// <summary>Kör ya da sersem: subaylar bile herkesin yakın dövüşüne açıktır.</summary>
        public bool IsVulnerable => blindTimer > 0f;
        public float VulnerableTimeLeft => blindTimer;
        /// <summary>Yem seslerine gitmez (subay ya da sabit nöbetçi).</summary>
        public bool HoldsPost => elite || stationary;
        bool staggered;
        bool sawAttacker;
        Enemy reviveTarget;
        float headReturnYaw; bool headRestore;
        public float WakeTimeLeft => IsUnconscious ? wakeTimer : 0f;
        public bool IsRelighting => relightLamp != null;
        /// <summary>Fener ışığının merkezi (muhafızın 2,5 m önü).</summary>
        public Vector3 LanternCenter { get { Vector3 f = transform.forward; f.y = 0f; return transform.position + f.normalized * 2.5f; } }
        public bool LanternLit => lanternRadius > 0f && !IsDown;
        bool hasQueuedAlarm; Vector3 queuedAlarm;
        bool restoredBeforeStart;
        Enemy buddy;
        Vector3 buddyLastSeen;
        bool buddyEverSeen, buddyMissNoticed;
        float buddyCheck;
        public Enemy Buddy { get { if (buddy == null && !string.IsNullOrEmpty(buddyId) && GameManager.Instance != null) buddy = GameManager.Instance.FindEnemy(buddyId); return buddy; } }
        PlayerUnit engagedBy;
        /// <summary>Leyla'yla sohbette: bakışı ona kilitli, yerinden ayrılmaz.</summary>
        public PlayerUnit EngagedBy => engagedBy;

        public void Engage(PlayerUnit p)
        {
            if (IsDown || InCombat) return;
            ReleaseLamp();
            engagedBy = p;
            DetectProgress = 0f;
            StopMoving();
            Barks.Guard(this, "charm", true);
        }

        // v2.0 bahşiş: bir sivil lafa tutuyor (bakışı sivilde, yerinden ayrılmaz)
        Transform oyalayan; float oyalanSure;
        public bool Oyalaniyor => oyalayan != null;
        public void Oyalan(Transform sivil, float saniye)
        {
            if (IsDown || InCombat) return;
            ReleaseLamp();
            oyalayan = sivil; oyalanSure = saniye; DetectProgress = 0f;
            StopMoving();
        }

        public void Disengage()
        {
            if (engagedBy == null) return;
            engagedBy = null;
            if (State == EnemyState.Routine && route.Count > 0) GoTo(route[routeIndex].position, walkSpeed);
        }
        /// <summary>Yeni doğan muhafız (takviye): ilk karede alarma katılır.</summary>
        public void QueueAlarm(Vector3 p) { hasQueuedAlarm = true; queuedAlarm = p; }
        public Vector3 PostPosition => route.Count > 0 ? route[0].position : spawnPos;
        public string DisplayName => !string.IsNullOrEmpty(typeName) ? typeName : elite ? "Subay" : stationary ? "Nöbetçi" : "Muhafız";
        float blindTimer;

        NavMeshAgent agent;
        int routeIndex;
        float waitTimer;
        bool arrived;
        float lookTimer;
        float lookTotal = 4f;
        float baseYaw;
        float desiredYaw;
        bool hasDesiredYaw;
        Vector3 investigatePoint;
        Vector3 lastKnown;
        Vector3 spawnPos;
        float searchTimer;
        float aimTimer;
        float wakeTimer;
        float turnHeadTimer;
        float lampCheckTimer;
        float ringTimer;
        AlarmBell runBell;
        Lamp relightLamp;
        PlayerUnit seenPlayer;
        Enemy seenBody;
        Renderer[] renderers;
        Color[] baseColors;

        public NavMeshAgent Agent => agent;

        /// <summary>Arayüzde gösterilen kısa durum.</summary>
        public string StateLabel
        {
            get
            {
                if (State == EnemyState.Down)
                {
                    if (IsDead) return Sunk ? "Suya gömüldü" : Accident ? "Kazada öldü" : "Ölü";
                    if (Tied) return "Bağlı · kımıldayamaz" + (Hidden ? " (saklı)" : "");
                    return "Baygın · " + Mathf.CeilToInt(wakeTimer) + " sn sonra ayılır · T: bağla";
                }
                if (engagedBy != null) return "Leyla'yla sohbette · bakışı ona kilitli";
                if (oyalayan != null) return "Bir sivil lafa tutuyor · bakışı onda";
                if (IsStaggered) return "Sersem · " + Mathf.CeilToInt(blindTimer) + " sn (herkes indirebilir)";
                if (IsBlind) return "Kör (kolonya) · " + Mathf.CeilToInt(blindTimer) + " sn";
                switch (State)
                {
                    case EnemyState.RunToBell: return arrived ? "Çanı çalıyor!" : "Alarm çanına koşuyor!";
                    case EnemyState.Alarm: return seenPlayer != null ? "Ateş ediyor" : "Arıyor";
                    case EnemyState.Investigate: return reviveTarget != null ? "Bayılan arkadaşını uyandırmaya gidiyor!" : relightLamp != null ? "Feneri yakmaya gidiyor" : "Araştırıyor";
                    default: return route.Count > 1 && route[0].position != route[route.Count - 1].position ? "Devriyede" : "Nöbette";
                }
            }
        }

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            CacheRenderers();
            spawnPos = transform.position;
        }

        void CacheRenderers()
        {
            renderers = GetComponentsInChildren<Renderer>();
            baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) baseColors[i] = renderers[i].material.color;
        }

        void OnEnable() { if (GameManager.Instance != null && !GameManager.Instance.Enemies.Contains(this)) GameManager.Instance.Enemies.Add(this); }
        void OnDisable() { if (GameManager.Instance != null) GameManager.Instance.Enemies.Remove(this); }

        void Start()
        {
            if (GameManager.Instance != null && !GameManager.Instance.Enemies.Contains(this)) GameManager.Instance.Enemies.Add(this);
            CacheRenderers(); // manken parçaları Awake'ten sonra kurulmuş olabilir
            if (startDead && !restoredBeforeStart)
            {
                IsDead = true; IsUnconscious = false; Discovered = true; State = EnemyState.Down;
                if (agent != null) agent.enabled = false;
                SetLyingPose(true); Tint(0.5f);
                return;
            }
            if (restoredBeforeStart)
            {
                // Kayıttan yüklenen takviye: durumu Restore kurdu, üstüne yazma.
                if (agent != null) { agent.angularSpeed = 360f; agent.acceleration = 12f; agent.stoppingDistance = 0.15f; }
                return;
            }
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
            lampCheckTimer = GameRandom.Value * 0.3f;
            if (route.Count > 0) { routeIndex = 0; GoTo(route[0].position, walkSpeed); }
            if (hasQueuedAlarm) { hasQueuedAlarm = false; EnterAlarm(queuedAlarm, true); }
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
                if (blindTimer <= 0f)
                {
                    staggered = false;
                    if (State == EnemyState.RunToBell && runBell != null) GoTo(runBell.InteractPosition, runSpeed * 1.05f);
                    else if (State != EnemyState.Alarm) StartInvestigate(transform.position, false, false);
                }
                return;
            }

            Perceive(dt);
            if (State == EnemyState.Down) return;

            // Sohbete tutulmuş: Leyla'ya bakar, kımıldamaz. Leyla uzaklaşır, kılığı düşer ya da alarm olursa biter.
            if (engagedBy != null)
            {
                Vector3 dd = engagedBy.transform.position - transform.position; dd.y = 0f;
                if (engagedBy.IsDead || !engagedBy.Disguised || dd.magnitude > 3.2f || InCombat) Disengage();
                else
                {
                    StopMoving();
                    SetDesiredYaw(YawTo(engagedBy.transform.position));
                    ApplyRotation(dt);
                    return;
                }
            }

            // Bahşişle gelen sivil lafa tutuyor: ona bakar, kımıldamaz
            if (oyalayan != null)
            {
                oyalanSure -= dt;
                Vector3 od = oyalayan.position - transform.position; od.y = 0f;
                if (oyalanSure <= 0f || InCombat || !oyalayan.gameObject.activeInHierarchy || od.magnitude > 3f)
                {
                    oyalayan = null;
                    if (State == EnemyState.Routine && route.Count > 0) GoTo(route[routeIndex].position, walkSpeed);
                }
                else { StopMoving(); SetDesiredYaw(YawTo(oyalayan.position)); ApplyRotation(dt); return; }
            }

            // Baş çevirme (taş, para, subay/nöbetçi için nara): devriye durur, bakar, sonra eski yönüne döner.
            if (turnHeadTimer > 0f)
            {
                turnHeadTimer -= dt;
                bool pause = State == EnemyState.Routine;
                if (agent != null && agent.enabled) agent.isStopped = pause && turnHeadTimer > 0f;
                if (turnHeadTimer <= 0f && headRestore) { headRestore = false; SetDesiredYaw(headReturnYaw); if (State == EnemyState.Routine && !arrived && route.Count > 0) GoTo(route[routeIndex].position, walkSpeed); }
                if (pause && turnHeadTimer > 0f) { ApplyRotation(dt); return; }
            }

            switch (State)
            {
                case EnemyState.Routine: UpdateRoutine(dt); break;
                case EnemyState.Investigate: UpdateInvestigate(dt); break;
                case EnemyState.Alarm: UpdateAlarm(dt); break;
                case EnemyState.RunToBell: UpdateRunToBell(dt); break;
            }

            ApplyRotation(dt);
        }

        // ---------------- Algı ----------------
        void Perceive(float dt)
        {
            var gm = GameManager.Instance;
            PlayerUnit best = null; float bestDist = float.MaxValue; bool bestLit = false;
            foreach (var p in gm.Players)
            {
                if (p == null || p.IsDead || p.IgnoredByGuards) continue;
                Vector3 pp = p.transform.position;
                float d = FlatDistance(pp);
                // Kılık: sıradan muhafız şüpheli bir şey yapmayan Leyla'yı görmezden gelir. Subay 6 m'den tanır.
                if (p.Disguised && !p.SuspiciousNow && !(elite && d < 6f) && !InCombat) continue;
                // v2.0 gündüz kuralı: sivil bölgede şüpheli bir şey yapmayan ya da kalabalığa karışan görülmez (yasak başlayınca biter)
                if (!InCombat && !gm.AlarmActive && SivilKural.Gormezden(p, elite, d)) continue;
                bool lit = Lamp.IsLitAt(pp);
                // Arama sırasında dibine kadar gelen muhafız, çuvalın içinde de olsa seni bulur.
                bool touch = State == EnemyState.Alarm && d < 1.8f;
                if (touch || Vision.CanSee(this, pp, p.IsCrouchedForVision, false, lit))
                {
                    if (d < bestDist) { bestDist = d; best = p; bestLit = lit; }
                }
            }
            seenPlayer = best;
            seenBody = null;

            if (best != null)
            {
                if (InCombat)
                {
                    lastKnown = best.transform.position;
                    gm.RefreshAlarm(lastKnown);
                    DetectProgress = bestDist;
                    return;
                }
                float rate = Vision.DetectRate * Traits.DetectMul(trait) * Difficulty.DetectMul;
                if (gm.Alerted) rate *= 1.3f;
                if (elite) rate *= 1.2f;
                if (State == EnemyState.Investigate) rate *= 1.3f;
                if (bestLit) rate *= 1.4f;
                DetectProgress = Mathf.Min(DetectProgress + rate * dt, Vision.RangeOf(this) + 1f);
                if (DetectProgress >= bestDist)
                {
                    if (best.Disguised) { best.SetDisguise(false); gm.Push(best.displayName + "'nın kılığı açığa çıktı!", ToastKind.Alarm); }
                    Barks.Guard(this, "spot", true);
                    gm.RaiseAlarm(best.transform.position, this, DisplayName + " (" + Traits.Name(trait) + ") " + best.displayName + "'u gördü · " + Mathf.RoundToInt(bestDist) + " m · " + (bestLit ? "ışıktaydı" : best.IsCrouchedForVision ? (bestDist <= Vision.Near ? "çok yakındı" : "çömelmişti ama yüksekte değildi") : "ayaktaydı"));
                }
                return;
            }

            if (!InCombat)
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
                    DetectProgress = Mathf.Min(DetectProgress + Vision.DetectRate * Traits.DetectMul(trait) * dt, Vision.RangeOf(this) + 1f);
                    if (DetectProgress >= bd)
                    {
                        body.Discovered = true;
                        DetectProgress = 0f;
                        if (body.Accident)
                        {
                            Barks.Guard(this, "accident", true);
                            gm.Push("Bir muhafız kaza yerini inceliyor.", ToastKind.Warn);
                            ReleaseLamp();
                            StartInvestigate(body.transform.position, true, false);
                        }
                        else if (body.IsUnconscious)
                        {
                            // Bayılan / bağlı arkadaşını bulan muhafız önce onu uyandırır, sonra alarm verir. Arada durdurabilirsin.
                            Barks.Guard(this, "body_ko", true);
                            gm.Push("Bir muhafız bayılan arkadaşını buldu! Uyandırmadan durdur.", ToastKind.Alarm);
                            ReleaseLamp();
                            reviveTarget = body;
                            StartInvestigate(body.transform.position, true, false);
                        }
                        else
                        {
                            Barks.Guard(this, "body", true);
                            gm.Push("Bir muhafız ceset buldu!", ToastKind.Alarm);
                            gm.RaiseAlarm(body.transform.position, this, DisplayName + " saklanmamış bir ceset buldu");
                        }
                    }
                    return;
                }

                // Yoldaş kontrolü: eşini en son gördüğü yere bakıyor ve eşi orada değilse şüphelenir.
                buddyCheck -= dt;
                if (buddyCheck <= 0f && Buddy != null && !buddyMissNoticed && reviveTarget == null)
                {
                    buddyCheck = 0.4f;
                    var b = Buddy;
                    if (!b.IsDown)
                    {
                        if (Vision.CanSee(this, b.transform.position, false, false)) { buddyLastSeen = b.transform.position; buddyEverSeen = true; }
                    }
                    else if (buddyEverSeen && !b.Hidden && !b.Sunk && Vision.CanSee(this, b.transform.position, false, true))
                    {
                        // eşi yerde ve görünüyor: ceset kuralı zaten işler
                    }
                    else if (buddyEverSeen && Vision.CanSee(this, buddyLastSeen, false, false))
                    {
                        buddyMissNoticed = true;
                        ReleaseLamp();
                        Barks.Guard(this, "buddy_missing", true);
                        gm.Push(DisplayName + " eşinin kaybolduğunu fark etti! Bakmaya gidiyor.", ToastKind.Warn);
                        gm.MarkAlerted();
                        StartInvestigate(buddyLastSeen, false, false);
                        lookTotal = 6f;
                        return;
                    }
                }

                // Sönen fener: nöbetteki muhafız fark eder ve yakmaya gider.
                if (State == EnemyState.Routine)
                {
                    lampCheckTimer -= dt;
                    if (lampCheckTimer <= 0f)
                    {
                        lampCheckTimer = 0.3f;
                        Lamp l = FindDarkLamp();
                        if (l != null)
                        {
                            l.ClaimedBy = this;
                            relightLamp = l;
                            Barks.Guard(this, "lamp");
                            StartInvestigate(l.InteractPosition, false, false);
                        }
                    }
                }
            }

            DetectProgress = Mathf.Max(0f, DetectProgress - Vision.DetectDecay * dt);
        }

        Lamp FindDarkLamp()
        {
            float maxD = Traits.LampNoticeRange(trait, Vision.RangeOf(this));
            Vector3 eye = transform.position + Vector3.up * Vision.EyeHeight;
            Vector3 fwd = transform.forward; fwd.y = 0f;
            foreach (var l in Lamp.All)
            {
                if (l == null || l.Lit || l.ClaimedBy != null || (l.saateBagli && !GunSaati.FenerVakti)) continue;
                Vector3 flat = l.transform.position - transform.position; flat.y = 0f;
                float d = flat.magnitude;
                if (d > maxD) continue;
                if (d > 1f && Vector3.Angle(fwd, flat) > Vision.FovOf(this) * 0.5f) continue;
                // Fener başı yüksekte: arada duvar yoksa görünür.
                Vector3 head = l.transform.position + Vector3.up * 3.3f;
                Vector3 dir = head - eye; float len = dir.magnitude;
                if (len > 0.8f && Physics.Raycast(eye, dir / len, len - 0.8f, Vision.ObstacleMask, QueryTriggerInteraction.Ignore)) continue;
                return l;
            }
            return null;
        }

        void ReleaseRevive()
        {
            // Uyandırılmadan kalan arkadaş yeniden bulunabilir.
            if (reviveTarget != null && reviveTarget.IsDown) reviveTarget.Discovered = false;
            reviveTarget = null;
        }

        void ReleaseLamp()
        {
            if (relightLamp != null && relightLamp.ClaimedBy == this) relightLamp.ClaimedBy = null;
            relightLamp = null;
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
        void StartInvestigate(Vector3 point, bool run, bool bark)
        {
            State = EnemyState.Investigate;
            investigatePoint = point;
            lookTimer = 0f;
            float speed = run ? runSpeed : trait == Trait.Tembel ? walkSpeed : walkSpeed * 1.3f;
            GoTo(point, speed);
            if (bark) Barks.Guard(this, "investigate");
        }

        /// <summary>Eşinin araştırmasına katılır.</summary>
        public void AssistInvestigate(Vector3 p)
        {
            if (IsDown || InCombat) return;
            ReleaseLamp();
            StartInvestigate(p, false, false);
            Barks.Guard(this, "assist");
        }

        /// <summary>Yoklamada cevap vermeyen arkadaşının nöbet yerine bakmaya gider.</summary>
        public void CheckOnMissing(Vector3 post)
        {
            if (IsDown || InCombat) return;
            ReleaseLamp();
            StartInvestigate(post, false, false);
            Barks.Guard(this, "search_missing");
        }

        void UpdateInvestigate(float dt)
        {
            if (!arrived)
            {
                if (ReachedDestination(1.2f))
                {
                    arrived = true;
                    lookTotal = reviveTarget != null ? 3f : relightLamp != null ? (trait == Trait.Dikkatli ? 3f : 1.6f) : Traits.LookTime(trait);
                    lookTimer = lookTotal;
                    baseYaw = reviveTarget != null ? YawTo(reviveTarget.transform.position) : relightLamp != null ? YawTo(relightLamp.transform.position) : transform.eulerAngles.y;
                    StopMoving();
                }
                return;
            }
            lookTimer -= dt;
            float ph = 1f - lookTimer / Mathf.Max(0.1f, lookTotal);
            if (reviveTarget != null && (!reviveTarget.IsDown || !reviveTarget.IsUnconscious || reviveTarget.CarriedBy != null || reviveTarget.Sunk))
            {
                // arkadaşı götürüldü: şüphelenip etrafı araştırır
                reviveTarget = null; lookTimer = Traits.LookTime(trait); lookTotal = lookTimer;
            }
            if (reviveTarget != null || relightLamp != null) SetDesiredYaw(baseYaw);
            else SetDesiredYaw(baseYaw + (ph < 0.33f ? 0f : ph < 0.66f ? 80f : -80f));
            if (lookTimer <= 0f)
            {
                if (reviveTarget != null)
                {
                    var t = reviveTarget; reviveTarget = null;
                    t.Revive();
                    Barks.Guard(this, "revived", true);
                    GameManager.Instance.RaiseAlarm(t.transform.position, this, DisplayName + " bayılan arkadaşını uyandırdı");
                    return;
                }
                if (relightLamp != null)
                {
                    relightLamp.Relight();
                    relightLamp = null;
                    Barks.Guard(this, "relight");
                }
                else Barks.Guard(this, "giveup");
                ResumeRoutine();
            }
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
            ReleaseLamp();
            ReleaseRevive();
            DetectProgress = 0f;
            if (State == EnemyState.RunToBell) { lastKnown = pos; return; } // koşucu yolundan dönmez
            State = EnemyState.Alarm;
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

        float AimTime => (trait == Trait.Cesur ? 0.6f : trait == Trait.Korkak ? 1.1f : 0.8f) * Difficulty.AimMul;

        void UpdateAlarm(float dt)
        {
            if (seenPlayer != null && !seenPlayer.IsDead)
            {
                StopMoving();
                SetDesiredYaw(YawTo(seenPlayer.transform.position));
                aimTimer += dt;
                if (aimTimer >= AimTime)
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
                // Arama noktalarını yönetici paylaştırır: herkes farklı bir yere, saklanma yerleri dahil.
                Vector3 next;
                if (GameManager.Instance.NextSearchPoint(this, out next)) GoTo(next, runSpeed * 0.8f);
                searchTimer = 2.5f;
            }
        }

        // ---------------- Çana koşma ----------------
        public void BecomeRunner(AlarmBell bell)
        {
            if (IsDown || bell == null) return;
            ReleaseLamp();
            State = EnemyState.RunToBell;
            runBell = bell;
            ringTimer = 0f;
            DetectProgress = 0f;
            GoTo(bell.InteractPosition, runSpeed * 1.05f);
            Barks.Guard(this, "runner", true);
        }

        void UpdateRunToBell(float dt)
        {
            var gm = GameManager.Instance;
            if (runBell == null || gm.BellRung) { runBell = null; EnterAlarmFromRun(); return; }
            if (!arrived)
            {
                if (ReachedDestination(0.6f))
                {
                    arrived = true;
                    StopMoving();
                    ringTimer = runBell.ringDuration;
                    SetDesiredYaw(YawTo(runBell.transform.position));
                }
                return;
            }
            SetDesiredYaw(YawTo(runBell.transform.position));
            ringTimer -= dt;
            if (ringTimer > 0f) return;
            var b = runBell; runBell = null;
            if (!b.TryRing(this))
            {
                Barks.Guard(this, "ropecut", true);
                gm.Push("Koşucu çanın ipini kesik buldu! Genel alarm yok.", ToastKind.Good);
            }
            EnterAlarmFromRun();
        }

        void EnterAlarmFromRun()
        {
            State = EnemyState.Alarm;
            searchTimer = 0f; aimTimer = 0f;
            GoTo(lastKnown, runSpeed);
        }

        // ---------------- Ses ----------------
        public void OnNoise(Vector3 pos, NoiseKind kind)
        {
            if (IsDown || State == EnemyState.RunToBell) return; // koşucu hiçbir şeye bakmaz
            if (State == EnemyState.Alarm)
            {
                if (kind != NoiseKind.Footstep && kind != NoiseKind.Glance) { lastKnown = pos; GoTo(pos, runSpeed); }
                return;
            }
            if (reviveTarget != null && kind != NoiseKind.Gunshot) return; // arkadaşını uyandırmaya odaklı
            if (kind == NoiseKind.Glance)
            {
                // Taş / bozuk para: sadece başını çevirir. Meraklı ise gidip bakar.
                if (trait == Trait.Merakli && !HoldsPost && State == EnemyState.Routine) { ReleaseLamp(); StartInvestigate(pos, false, true); return; }
                TurnHead(pos, 3f);
                return;
            }
            if (kind == NoiseKind.Gunshot)
            {
                GameManager.Instance.RaiseAlarm(pos, this, DisplayName + " silah sesi duydu");
                return;
            }
            if (kind == NoiseKind.Footstep && trait == Trait.Tembel) return;
            if (HoldsPost && (kind == NoiseKind.Shout || kind == NoiseKind.Clock || kind == NoiseKind.Footstep))
            {
                // Subay ve sabit nöbetçi yerinden ayrılmaz, sadece başını çevirir.
                TurnHead(pos, 2.5f);
                return;
            }
            ReleaseLamp();
            bool run = kind == NoiseKind.Kill || kind == NoiseKind.Crash || kind == NoiseKind.Rifle || trait == Trait.Cesur;
            StartInvestigate(pos, run, true);
            // İkili araştırma: yakındaki boştaki eşi de gelir (biraz geriden)
            var bd = Buddy;
            if (bd != null && !bd.IsDown && bd.State == EnemyState.Routine && !bd.HoldsPost && bd.EngagedBy == null && FlatDistance(bd.transform.position) < 12f)
                bd.AssistInvestigate(pos + (bd.transform.position - pos).normalized * 1.8f);
        }

        /// <summary>Senaryo: nöbet noktasında beklediği süreyi değiştirir (prologda devriyeyi zamanında yola çıkarmak için).</summary>
        public void SetWait(float seconds)
        {
            if (State == EnemyState.Routine && arrived) waitTimer = seconds;
        }

        void TurnHead(Vector3 pos, float seconds)
        {
            if (!headRestore) { headReturnYaw = hasDesiredYaw ? desiredYaw : transform.eulerAngles.y; headRestore = true; }
            turnHeadTimer = seconds;
            SetDesiredYaw(YawTo(pos));
        }

        // ---------------- Körlük (kolonya) ----------------
        public void Blind(float seconds)
        {
            if (IsDown) return;
            if (blindTimer <= 0f) Barks.Guard(this, "blind", true);
            blindTimer = Mathf.Max(blindTimer, seconds);
            DetectProgress = 0f;
        }

        /// <summary>Sersemletme (tüfek subaya): görmez, kımıldamaz, süre bitene kadar herkes indirebilir.</summary>
        public void Stagger(float seconds)
        {
            if (IsDown) return;
            Barks.Guard(this, "stagger", true);
            staggered = true;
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

        /// <param name="sawAttacker">Saldıranı gördüyse ayılınca alarm verir; görmediyse sessizce yerine döner.</param>
        public void KnockOut(bool sawAttacker = false)
        {
            if (IsDown) return;
            this.sawAttacker = sawAttacker || InCombat;
            IsUnconscious = true; IsDead = false; Accident = false;
            wakeTimer = 45f;
            GoDown();
        }

        void GoDown()
        {
            bool wasRunner = State == EnemyState.RunToBell;
            bool wasEngaged = engagedBy != null;
            engagedBy = null;
            ReleaseLamp();
            ReleaseRevive();
            staggered = false; blindTimer = 0f;
            runBell = null;
            State = EnemyState.Down;
            DetectProgress = 0f;
            seenPlayer = null;
            if (agent != null && agent.enabled) { agent.ResetPath(); agent.enabled = false; }
            SetLyingPose(true, true); // düşüş animasyonu
            Tint(IsDead ? 0.45f : 0.7f);
            if (lantern != null) lantern.enabled = false;
            if (wasRunner) GameManager.Instance.Push("Koşucu durduruldu! Çan çalmadı.", ToastKind.Good);
            GameManager.Instance.OnEnemyDown(this, wasEngaged);
        }

        void UpdateDown(float dt)
        {
            if (!IsUnconscious || Sunk || Tied) return;
            wakeTimer -= dt;
            if (wakeTimer <= 0f && CarriedBy == null) WakeUp();
        }

        void WakeUp()
        {
            IsUnconscious = false;
            Tied = false;
            Hidden = false;
            Discovered = false;
            SetLyingPose(false, true); // kalkış animasyonu
            Tint(1f);
            if (lantern != null) lantern.enabled = true;
            if (agent != null) { agent.enabled = true; agent.Warp(transform.position); }
            if (sawAttacker)
            {
                GameManager.Instance.Push("Bayılan muhafız ayıldı ve saldıranı hatırlıyor! Muhafızlar tetikte.", ToastKind.Warn);
                GameManager.Instance.MarkAlerted();
                Barks.Guard(this, "wake", true);
                StartInvestigate(transform.position, false, false);
            }
            else
            {
                // Saldıranı görmedi: utanır, kimseye söylemez, yerine döner (D3 / ST kuralı).
                GameManager.Instance.Push("Bir muhafız ayıldı. Seni görmediği için sessizce yerine dönüyor.", ToastKind.Info);
                Barks.Guard(this, "wake_quiet", true);
                ResumeRoutine();
            }
            sawAttacker = false;
        }

        /// <summary>Arkadaşı tarafından uyandırıldı / çözüldü.</summary>
        public void Revive()
        {
            if (!IsDown || !IsUnconscious) return;
            sawAttacker = true;
            wakeTimer = 0f;
            Tied = false;
            WakeUp();
        }

        /// <summary>Baygın muhafızı bağla: bir daha ayılmaz.</summary>
        public void TieUp()
        {
            if (!IsDown || !IsUnconscious || Tied) return;
            Tied = true;
            Tint(0.6f);
        }

        /// <summary>Tuzak kazası: suya düşer, ceset kalmaz.</summary>
        public void FallIntoWater()
        {
            if (IsDown) return;
            IsDead = true; IsUnconscious = false; Accident = true;
            GoDown();
            Sunk = true; Hidden = true;
            SetVisible(false);
            AudioManager.Instance?.Play("splash", transform.position, 1f);
        }

        /// <summary>Bağlam hamlesi sonrası: pusuda çuvalın içine çekilir ya da su kenarında suya çekilir.</summary>
        public void DragTo(Vector3 pos, bool intoWater)
        {
            if (!IsDown) return;
            transform.position = ZeminYuzeyi.Yere(pos);
            if (intoWater)
            {
                Sunk = true; Hidden = true; IsDead = true; IsUnconscious = false;
                SetVisible(false);
                AudioManager.Instance?.Play("splash", transform.position, 0.9f);
                return;
            }
            Hidden = HidingSpot.At(transform.position) != null;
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
            transform.position = ZeminYuzeyi.Yere(pos);
            SetLyingPose(true);
            HidingSpot spot = HidingSpot.At(transform.position);
            Hidden = spot != null;
            if (spot != null && spot.kind == HidingKind.Water)
            {
                Sunk = true;
                IsUnconscious = false;
                IsDead = true;
                SetVisible(false);
                AudioManager.Instance?.Play("splash", transform.position, 0.9f);
                GameManager.Instance.Push("Ceset suya bırakıldı.", ToastKind.Good);
            }
            else if (spot != null)
            {
                if (spot.kind == HidingKind.Container) AudioManager.Instance?.Play("sandik_kapa", transform.position, 0.7f);
                GameManager.Instance.Push("Ceset saklandı: " + spot.label, ToastKind.Good);
            }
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
                lastKnown = lastKnown, investigatePoint = investigatePoint, lookTimer = lookTimer, baseYaw = baseYaw, blind = blindTimer,
                saw = sawAttacker, staggered = staggered, reviveTarget = reviveTarget != null ? reviveTarget.id : "",
                buddyMiss = buddyMissNoticed, buddySeen = buddyEverSeen, buddyLast = buddyLastSeen,
                tied = Tied, missed = Missed, relightLamp = relightLamp != null ? relightLamp.id : "", ringTimer = ringTimer, lookTotal = lookTotal
            };
        }

        public void Restore(EnemySave s)
        {
            ReleaseLamp();
            reviveTarget = null;
            engagedBy = null;
            restoredBeforeStart = true;
            State = (EnemyState)s.state;
            sawAttacker = s.saw; staggered = s.staggered; buddyMissNoticed = s.buddyMiss; buddyEverSeen = s.buddySeen; buddyLastSeen = s.buddyLast; turnHeadTimer = 0f; headRestore = false;
            if (!string.IsNullOrEmpty(s.reviveTarget)) reviveTarget = GameManager.Instance.FindEnemy(s.reviveTarget);
            IsDead = s.dead; IsUnconscious = s.unconscious; Hidden = s.hidden; Sunk = s.sunk; Accident = s.accident;
            Discovered = s.discovered; wakeTimer = s.wakeTimer; DetectProgress = s.detect; Missed = s.missed; Tied = s.tied;
            routeIndex = Mathf.Clamp(s.routeIndex, 0, Mathf.Max(0, route.Count - 1));
            arrived = s.arrived; waitTimer = s.waitTimer; lastKnown = s.lastKnown; investigatePoint = s.investigatePoint;
            lookTimer = s.lookTimer; lookTotal = s.lookTotal > 0f ? s.lookTotal : 4f; baseYaw = s.baseYaw;
            hasDesiredYaw = false; aimTimer = 0f; searchTimer = 0f; blindTimer = s.blind; ringTimer = s.ringTimer;
            runBell = State == EnemyState.RunToBell ? GameManager.Instance.Bell : null;
            if (!string.IsNullOrEmpty(s.relightLamp))
                foreach (var l in Lamp.All) if (l != null && l.id == s.relightLamp) { relightLamp = l; l.ClaimedBy = this; break; }
            CarriedBy = null;
            transform.position = s.pos;
            transform.rotation = Quaternion.Euler(0f, s.yaw, 0f);
            SetVisible(!Sunk);
            if (lantern != null) lantern.enabled = State != EnemyState.Down;
            if (State == EnemyState.Down)
            {
                if (agent != null && agent.enabled) agent.enabled = false;
                SetLyingPose(true);
                Tint(IsDead ? 0.45f : Tied ? 0.6f : 0.7f);
            }
            else
            {
                SetLyingPose(false);
                Tint(1f);
                if (agent != null) { agent.enabled = true; agent.Warp(s.pos); }
                bool keepArrived = arrived;
                if (State == EnemyState.Routine && route.Count > 0 && !keepArrived) GoTo(route[routeIndex].position, walkSpeed);
                else if (State == EnemyState.Investigate && !keepArrived) GoTo(investigatePoint, walkSpeed * 1.3f);
                else if (State == EnemyState.Alarm) GoTo(lastKnown, runSpeed);
                else if (State == EnemyState.RunToBell && runBell != null && !keepArrived) GoTo(runBell.InteractPosition, runSpeed * 1.05f);
                else StopMoving();
                arrived = keepArrived && State != EnemyState.Alarm;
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

        // v1.5: yere düşüş ve kalkış animasyonu
        float lieT = -1f, lieDur; bool lieDown;
        Quaternion lieFromRot, lieToRot; Vector3 lieFromPos, lieToPos;

        void SetLyingPose(bool lying, bool animate = false)
        {
            if (model == null) return;
            var mq = model.GetComponent<Mannequin>();
            if (mq != null && mq.IsHuman) { lieT = -1f; return; } // v2.0: gerçek insan modeli ragdoll ile kendisi düşer
            bool man = mq != null; // manken ayak tabanından, eski kapsül ortasından döner
            // yüzüstü ya da sırtüstü: kimliğe göre sabit (kayıttan yükleyince aynı kalır)
            float sign = (id != null && (id.Length % 2 == 0)) ? 1f : -1f;
            Quaternion rot = lying ? Quaternion.Euler(90f * sign, 0f, 0f) : Quaternion.identity;
            Vector3 pos = lying ? new Vector3(0f, man ? 0.12f : 0.3f, 0f) : new Vector3(0f, man ? 0f : 1f, 0f);
            if (animate && man && gameObject.activeInHierarchy)
            {
                lieFromRot = model.localRotation; lieFromPos = model.localPosition;
                lieToRot = rot; lieToPos = pos; lieDown = lying;
                lieDur = lying ? 0.55f : 0.9f; lieT = 0f;
                return;
            }
            lieT = -1f;
            model.localRotation = rot;
            model.localPosition = pos;
        }

        void LateUpdate()
        {
            if (lieT < 0f || model == null) return;
            lieT += Time.deltaTime;
            float k = Mathf.Clamp01(lieT / lieDur);
            float a;
            if (lieDown)
            {
                // önce dizler çözülür (yavaş), sonra yerçekimiyle hızlanarak devrilir, sonunda hafif seker
                a = k < 0.3f ? Mathf.Lerp(0f, 0.12f, k / 0.3f) : Mathf.Lerp(0.12f, 1f, Mathf.Pow((k - 0.3f) / 0.7f, 2f));
                if (k >= 1f) a = 1f;
                float bounce = k > 0.85f ? Mathf.Sin((k - 0.85f) / 0.15f * Mathf.PI) * 0.05f : 0f;
                model.localRotation = Quaternion.SlerpUnclamped(lieFromRot, lieToRot, a - bounce);
                model.localPosition = Vector3.Lerp(lieFromPos, lieToPos, a) + Vector3.down * (k < 0.3f ? 0.18f * (k / 0.3f) : 0.18f * (1f - a));
            }
            else
            {
                a = Mathf.SmoothStep(0f, 1f, k); // sendeleyerek doğrulur
                model.localRotation = Quaternion.Slerp(lieFromRot, lieToRot, a);
                model.localPosition = Vector3.Lerp(lieFromPos, lieToPos, a);
            }
            if (k >= 1f) { model.localRotation = lieToRot; model.localPosition = lieToPos; lieT = -1f; }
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
