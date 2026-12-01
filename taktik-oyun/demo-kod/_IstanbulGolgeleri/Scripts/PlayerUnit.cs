using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace IstanbulGolgeleri
{
    public enum AbilityKind
    {
        MeleeLethal,   // kanca, şapka iğnesi
        MeleeKnockout, // kapış, kloroform
        Shout,         // nara
        ThrowBlind,    // kolonya şişesi
        Rifle,         // Mauser
        Clock,         // çalar saat
        Lockpick,      // maymuncuk
        Glance,        // taş / bozuk para: sadece baktırır
        Heal,          // sargı: yakındaki yaralıyı iyileştirir
        Sling,         // sapan (Selim): hedefi sersemletir
        Shotgun,       // çifte (Haldun): önündeki koniyi temizler, çok gürültülü
        Charm,         // sohbete tutma (Leyla, kılıkta): muhafızın bakışını kilitler
        Trap,          // tel tuzağı (Hilmi): ilk geçen muhafızı bayıltır
        Bahsis         // v2.0 bahşiş (Hilmi, gündüz): yanındaki sivil seçilen muhafızı lafa tutar
    }

    public enum AbilityTarget { Enemy, Point, Self, Interactable }

    /// <summary>Bir yeteneğin verisi. Karakterler bu tanımların listesiyle kurulur (veri odaklı).</summary>
    [Serializable]
    public class AbilityDef
    {
        public string name = "Yetenek";
        public AbilityKind kind;
        public float useTime = 0.5f;
        public float noise = 0f;
        public float range = 1.25f;
        public float radius = 0f;
        public float cooldown = 0f;
        public int ammo = -1; // -1 = sınırsız
        public bool worksOnElite = false;
        [TextArea] public string description = "";

        public AbilityTarget Target
        {
            get
            {
                switch (kind)
                {
                    case AbilityKind.MeleeLethal:
                    case AbilityKind.MeleeKnockout:
                    case AbilityKind.Rifle:
                    case AbilityKind.Charm:
                    case AbilityKind.Bahsis:
                    case AbilityKind.Sling: return AbilityTarget.Enemy;
                    case AbilityKind.ThrowBlind:
                    case AbilityKind.Shotgun:
                    case AbilityKind.Trap:
                    case AbilityKind.Glance:
                    case AbilityKind.Clock: return AbilityTarget.Point;
                    case AbilityKind.Lockpick: return AbilityTarget.Interactable;
                    default: return AbilityTarget.Self;
                }
            }
        }
    }

    public enum OrderType { None, Move, Ability, Interact, PickUp, TieUp }

    /// <summary>Yakın dövüş saldırısının bağlamı: süreyi, sesi ve sonucu değiştirir.</summary>
    public enum TakedownContext { Standard, Behind, LowBehind, Ambush, WaterEdge, Front, Blind, FromAbove }

    /// <summary>Bir emir. Plan Modu'nda kuyruğa alınır, normal oyunda hemen uygulanır.</summary>
    public struct Order
    {
        public OrderType type;
        public Vector3 point;
        public bool run;
        public int ability;
        public Enemy target;
        public Interactable interactable;
        /// <summary>Ctrl basılıyken verilen yakın dövüş emri: indirdikten sonra cesedi hemen omuzlar.</summary>
        public bool carryAfter;

        public static Order MoveTo(Vector3 p, bool run) => new Order { type = OrderType.Move, point = p, run = run };
        public static Order Use(int ability, Enemy target, Vector3 point, Interactable it) => new Order { type = OrderType.Ability, ability = ability, target = target, point = point, interactable = it };
        public static Order InteractWith(Interactable i) => new Order { type = OrderType.Interact, interactable = i };
        public static Order PickUpBody(Enemy e) => new Order { type = OrderType.PickUp, target = e };
        public static Order TieUpBody(Enemy e) => new Order { type = OrderType.TieUp, target = e };
    }

    /// <summary>
    /// Oynanabilir karakter. Tıkla-yürü, koşma, çömelme, veri odaklı yetenekler, etkileşim, ceset taşıma.
    /// </summary>
    public class PlayerUnit : MonoBehaviour
    {
        [Header("Kimlik")]
        public string displayName = "Haldun";
        public string role = "Yüzbaşı · Lider";
        public Color color = new Color(0.88f, 0.48f, 0.22f);
        public int maxHealth = 4;

        [Header("Hız")]
        public float walkSpeed = 3.5f;
        public float runSpeed = 6f;
        public float crouchSpeed = 2f;
        public float carrySpeed = 2.8f;
        public int carryCapacity = 2;
        [Tooltip("Sarmaşık, cumba ve saçaklara tırmanabilir (Leyla). Merdivenleri herkes kullanır.")]
        public bool climber = false;

        [Header("İmzalar (karaktere özel)")]
        [Tooltip("Liderlik: sahadayken Plan Modu'nda her karaktere ikinci bir emir verilebilir (Haldun).")]
        public bool leader = false;
        [Tooltip("Güç: yığın devirir, kilitli kapıyı omuzlar (gürültülü) (Haldun).")]
        public bool strong = false;
        [Tooltip("Kilit ve mekanizma: maymuncuk, telgraf hattı kesme (Hilmi).")]
        public bool canPick = false;
        [Tooltip("Kılık değiştirebilir ve belge okur (Leyla).")]
        public bool canDisguise = false;
        public bool canRead = false;
        [Tooltip("Mühimmat sandıklarından fazladan mermi (Hilmi).")]
        public int ammoBonus = 0;
        public Color disguiseColor = new Color(0.32f, 0.3f, 0.36f);

        [Header("Yoldaş (prolog)")]
        [Tooltip("Yapay zekâ kontrolünde: oyuncu seçemez, muhafızlar onu hedef almaz (yoldaş kuralı).")]
        public bool aiControlled = false;
        public bool selectable = true;
        public bool IgnoredByGuards => aiControlled;
        /// <summary>Eylem sırasında modelin pozu (stab, choke, aim, throw, kneel, interact, talk, shout, climb).</summary>
        public string ActionPose { get; private set; }
        bool HasMannequin => model != null && model.GetComponent<Mannequin>() != null;

        /// <summary>Kılıkta (Leyla): sıradan muhafızlar şüpheli bir şey yapmadıkça görmez. Subay 6 m'den tanır.</summary>
        public bool Disguised { get; private set; }
        /// <summary>Kılıktayken şüpheli davranış: koşmak, çömelmek, ceset taşımak, saldırmak.</summary>
        public bool SuspiciousNow => Running || Crouched || Carrying.Count > 0 || (InAction && pendingStands);

        // ---------------- v2.0 hamal küfesi (Haldun) ----------------
        /// <summary>Sırtında küfe: gündüz liman bölgesinde hamal sanılır. Şüpheli bir şey yapınca küfe düşer.</summary>
        public bool Hamal { get; private set; }
        GameObject kufeGorsel; float hamalHizTaban;
        public void SetHamal(bool on, string neden = null)
        {
            if (on == Hamal) return;
            Hamal = on;
            if (on)
            {
                hamalHizTaban = walkSpeed; walkSpeed *= 0.8f;
                if (kufeGorsel == null)
                {
                    kufeGorsel = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(kufeGorsel.GetComponent<Collider>());
                    kufeGorsel.name = "Kufe"; kufeGorsel.transform.SetParent(transform, false);
                    kufeGorsel.transform.localPosition = new Vector3(0f, 1.32f, -0.3f); kufeGorsel.transform.localScale = new Vector3(0.55f, 0.6f, 0.34f);
                    var r = kufeGorsel.GetComponent<Renderer>(); var c = new Color(0.45f, 0.32f, 0.18f);
                    r.material.color = c; if (r.material.HasProperty("_BaseColor")) r.material.SetColor("_BaseColor", c);
                }
                kufeGorsel.SetActive(true);
            }
            else
            {
                if (hamalHizTaban > 0f) walkSpeed = hamalHizTaban;
                if (kufeGorsel != null) kufeGorsel.SetActive(false);
                if (!string.IsNullOrEmpty(neden)) GameManager.Instance?.Push(neden, ToastKind.Warn);
            }
        }
        /// <summary>Hilmi'nin çalar saat ayarı (S'ye tekrar basınca 3 / 5 / 8 sn).</summary>
        public float clockDelay = 5f;
        Color[] origColors;

        [Header("Yetenekler (A / S / D)")]
        public List<AbilityDef> abilities = new List<AbilityDef>();

        [Header("Görsel")]
        public Transform model;

        public int Health { get; private set; }
        public bool IsDead { get; private set; }
        public bool Crouched { get; private set; }
        public bool Running { get; private set; }
        public Order CurrentOrder { get; private set; }
        public float ActionProgress => actionTotal > 0f ? 1f - actionTimer / actionTotal : 0f;
        /// <summary>Yakın dövüş eyleminin kurbanı (animasyon senkronu: kurban saldırganla birlikte tepki verir).</summary>
        public Enemy ActionVictim { get; private set; }
        public bool InAction => actionTimer > 0f;
        public readonly List<Enemy> Carrying = new List<Enemy>();

        float[] cooldowns = new float[0];
        int[] ammo = new int[0];

        /// <summary>Görünürlük açısından çömelmiş sayılır mı? Saldırırken ve ateş ederken ayağa kalkar.</summary>
        public bool IsCrouchedForVision => Crouched && !(InAction && pendingStands);

        NavMeshAgent agent;
        float actionTimer, actionTotal;
        bool pendingStands;
        Action pendingComplete;
        Vector3 faceTarget;
        bool hasFace;
        float repathTimer;
        float footstepTimer;

        public NavMeshAgent Agent => agent;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            maxHealth = Mathf.Max(1, maxHealth + Difficulty.HealthBonus);
            Health = maxHealth;
            InitAbilities();
        }

        void InitAbilities()
        {
            cooldowns = new float[abilities.Count];
            ammo = new int[abilities.Count];
            for (int i = 0; i < abilities.Count; i++) ammo[i] = abilities[i].ammo > 0 ? abilities[i].ammo + Difficulty.AmmoBonus : abilities[i].ammo;
            // v1.6: Sığınakta seçilen teçhizat
            string lo = Flow.Loadout;
            for (int i = 0; i < abilities.Count; i++)
            {
                var k = abilities[i].kind;
                if (lo == "fisek" && k == AbilityKind.Shotgun && ammo[i] > 0) ammo[i] += 1;
                if (lo == "tel" && k == AbilityKind.Trap && ammo[i] > 0) ammo[i] += 1;
            }
        }

        /// <summary>Teçhizata göre bekleme süresi (kolonya: −4 sn).</summary>
        public float CooldownFor(int i)
        {
            float cd = abilities[i].cooldown;
            if (Flow.Loadout == "kolonya" && abilities[i].kind == AbilityKind.ThrowBlind) cd = Mathf.Max(2f, cd - 4f);
            return cd;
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

        // ---------------- Sorgular ----------------
        public float CooldownLeft(int i) => i >= 0 && i < cooldowns.Length ? cooldowns[i] : 0f;
        public int AmmoLeft(int i) => i >= 0 && i < ammo.Length ? ammo[i] : -1;
        public bool HasAbility(AbilityKind k) { foreach (var a in abilities) if (a.kind == k) return true; return false; }

        /// <summary>Yetenek bu hedefe şu an kullanılabilir mi? Değilse nedeni döner.</summary>
        public string CanUse(int i, Enemy target, Vector3 point, Interactable it)
        {
            if (i < 0 || i >= abilities.Count) return "Yetenek yok";
            var a = abilities[i];
            if (IsDead) return "Düştü";
            if (Hamal) return "Önce küfeyi indir (bir yük yığınına tıkla)";
            if (cooldowns[i] > 0f) return a.name + " hazır değil (" + Mathf.CeilToInt(cooldowns[i]) + " sn)";
            if (a.ammo >= 0 && ammo[i] <= 0) return a.name + ": mermi kalmadı";
            if (Carrying.Count > 0 && a.kind != AbilityKind.Shout) return "Ceset taşırken kullanılamaz";
            switch (a.Target)
            {
                case AbilityTarget.Enemy:
                    if (target == null || target.IsDown) return "Bir muhafız seç";
                    if (target.elite && !a.worksOnElite && !target.IsVulnerable && a.kind != AbilityKind.Rifle && a.kind != AbilityKind.Sling && a.kind != AbilityKind.Charm)
                        return "Subaya işlemez: önce sersemlet (tüfek, sapan) ya da kör et (kolonya). Kanca her zaman işler";
                    if (a.kind == AbilityKind.Bahsis)
                    {
                        if (GunSaati.Instance != null && GunSaati.Instance.Yasak) return "Yasakta sokakta sivil yok";
                        if (target.InCombat) return "Alarmdayken kimse muhafıza yaklaşmaz";
                        var sv = Sivil.BahsisAlabilir(transform.position, 4f, target);
                        if (sv == null) return "Yakında para verecek boşta bir sivil yok (4 m)";
                        return null;
                    }
                    if (a.kind == AbilityKind.Charm)
                    {
                        if (!Disguised) return "Önce kılık gerekir: kıyafet sepetinden giyin";
                        if (target.elite) return "Subay kılığı tanır";
                        if (target.InCombat) return "Alarmdayken sohbet olmaz";
                        return null;
                    }
                    if (a.kind == AbilityKind.Rifle || a.kind == AbilityKind.Sling)
                    {
                        if (Flat(target.transform.position) > a.range) return "Menzil dışı";
                        if (!ClearShot(target)) return "Atış hattı kapalı";
                    }
                    return null;
                case AbilityTarget.Point:
                    return null;
                case AbilityTarget.Self:
                    if (a.kind == AbilityKind.Heal && HealTarget() == null) return "Yakında yaralı yok";
                    return null;
                case AbilityTarget.Interactable:
                    var door = it as LockedDoor;
                    if (door == null) return "Kilitli bir kapı seç";
                    if (!door.IsLocked) return "Kapı zaten açık";
                    return null;
                default:
                    return null;
            }
        }

        // ---------------- Bağlam hamleleri ----------------
        /// <summary>
        /// Saldırı nereden yapılıyor? from: saldırının yapılacağı konum (önizlemede tahmini yaklaşma noktası).
        /// Pusu: çuval yığınında çömelmişken yanından geçene. Suya çek: hedef su kenarındayken (öldürücü).
        /// Arkadan / alçaktan: hedefin sırtından. Önden: hedefin yüzüne doğru (yavaş, gürültülü).
        /// </summary>
        public TakedownContext ContextFor(AbilityDef a, Enemy t, Vector3 from)
        {
            if (t == null) return TakedownContext.Standard;
            if (from.y - t.transform.position.y > 1.5f && ZeminYuzeyi.Yuksekte(from)) return TakedownContext.FromAbove;
            if (Crouched && HidingSpot.ConcealmentAt(from) != null && FlatBetween(from, t.transform.position) <= a.range + 0.7f) return TakedownContext.Ambush;
            Vector3 wp;
            if (a.kind == AbilityKind.MeleeLethal && HidingSpot.NearWater(t.transform.position, 1.3f, out wp)) return TakedownContext.WaterEdge;
            if (t.IsBlind) return TakedownContext.Blind;
            Vector3 toMe = from - t.transform.position; toMe.y = 0f;
            Vector3 fwd = t.transform.forward; fwd.y = 0f;
            float ang = toMe.sqrMagnitude < 0.01f ? 180f : Vector3.Angle(fwd, toMe);
            if (ang > 110f) return Crouched ? TakedownContext.LowBehind : TakedownContext.Behind;
            if (ang < 60f && !t.InCombat) return TakedownContext.Front;
            return TakedownContext.Standard;
        }

        /// <summary>Önizleme için: karakter hedefe kendi tarafından yaklaşır.</summary>
        public TakedownContext PreviewContext(AbilityDef a, Enemy t)
        {
            if (t == null) return TakedownContext.Standard;
            Vector3 tp = t.transform.position;
            Vector3 from = transform.position;
            float d = FlatBetween(from, tp);
            bool ambushReach = Crouched && HidingSpot.ConcealmentAt(from) != null && d <= a.range + 0.7f;
            if (from.y - tp.y > 1.5f && ZeminYuzeyi.Yuksekte(from)) return TakedownContext.FromAbove;
            if (!ambushReach && d > a.range)
            {
                Vector3 dir = from - tp; dir.y = 0f;
                from = tp + dir.normalized * a.range;
            }
            return ContextFor(a, t, from);
        }

        public static string ContextName(TakedownContext c)
        {
            switch (c)
            {
                case TakedownContext.Behind: return "Arkadan (hızlı)";
                case TakedownContext.LowBehind: return "Alçaktan (sessiz)";
                case TakedownContext.Ambush: return "Pusu (çuvala çeker)";
                case TakedownContext.WaterEdge: return "Suya çek (ceset kalmaz)";
                case TakedownContext.Front: return "Önden (yavaş, gürültülü)";
                case TakedownContext.Blind: return "Kör muhafız (hızlı)";
                case TakedownContext.FromAbove: return "Yukarıdan atla (sessiz)";
                default: return "Yandan";
            }
        }

        public static float ContextTime(TakedownContext c)
        {
            switch (c)
            {
                case TakedownContext.Behind: return 0.85f;
                case TakedownContext.Ambush: return 0.7f;
                case TakedownContext.Blind: return 0.7f;
                case TakedownContext.Front: return 1.35f;
                case TakedownContext.FromAbove: return 0.8f;
                default: return 1f;
            }
        }

        public static float ContextNoise(TakedownContext c)
        {
            switch (c)
            {
                case TakedownContext.LowBehind: return 0.5f;
                case TakedownContext.Ambush: return 0.5f;
                case TakedownContext.Behind: return 0.85f;
                case TakedownContext.Front: return 1.7f;
                case TakedownContext.FromAbove: return 0.7f;
                default: return 1f;
            }
        }

        /// <summary>Sargı için: 2,5 m içindeki en yaralı takım arkadaşı (kendisi dahil).</summary>
        public PlayerUnit HealTarget()
        {
            PlayerUnit best = null; int worst = 0;
            foreach (var p in GameManager.Instance.Players)
            {
                if (p == null || p.IsDead || p.Health >= p.maxHealth) continue;
                if (FlatBetween(p.transform.position, transform.position) > 2.5f) continue;
                int miss = p.maxHealth - p.Health;
                if (miss > worst) { worst = miss; best = p; }
            }
            return best;
        }

        /// <summary>Tırmanma / inme: merdivenin öbür ucuna geçer (NavMesh adaları arasında).</summary>
        public void ClimbTo(Vector3 pos)
        {
            if (agent == null) { transform.position = pos; return; }
            NavMeshHit nh;
            Vector3 p = NavMesh.SamplePosition(pos, out nh, 1.5f, NavMesh.AllAreas) ? nh.position : pos;
            agent.Warp(p);
            agent.ResetPath();
            CurrentOrder = default;
        }

        public bool IsElevated => ZeminYuzeyi.Yuksekte(transform.position);     // v2.0: zemine göre (yokuş yüksek sayılmaz)

        public void SetDisguise(bool on)
        {
            Disguised = on && canDisguise;
            if (model == null) return;
            var mq = model.GetComponent<Mannequin>();
            if (mq != null) { mq.SetClothesColor(Disguised ? disguiseColor : mq.clothes); return; }
            var rs = model.GetComponentsInChildren<Renderer>();
            if (origColors == null || origColors.Length != rs.Length) { origColors = new Color[rs.Length]; for (int i = 0; i < rs.Length; i++) origColors[i] = rs[i].material.color; }
            for (int i = 0; i < rs.Length; i++) rs[i].material.color = Disguised ? (i == 0 ? disguiseColor : origColors[i] * 0.9f) : origColors[i];
        }

        public void CycleClockDelay()
        {
            clockDelay = clockDelay < 4f ? 5f : clockDelay < 6f ? 8f : 3f;
        }

        public void Heal(int amount) { if (!IsDead) Health = Mathf.Min(maxHealth, Health + amount); }

        /// <summary>Mermi / sargı sandığından ikmal. Dolu değilse true.</summary>
        public bool Refill(AbilityKind kind, int amount)
        {
            for (int i = 0; i < abilities.Count; i++)
            {
                if (abilities[i].kind != kind || abilities[i].ammo < 0) continue;
                int max = abilities[i].ammo + (kind == AbilityKind.Rifle ? ammoBonus : 0);
                if (ammo[i] >= max) return false;
                ammo[i] = Mathf.Min(max, ammo[i] + amount);
                return true;
            }
            return false;
        }

        public bool ClearShot(Enemy e)
        {
            Vector3 a = transform.position + Vector3.up * 1.4f, b = e.transform.position + Vector3.up * 1.3f;
            Vector3 d = b - a;
            return !Physics.Raycast(a, d.normalized, d.magnitude - 0.3f, Vision.ObstacleMask, QueryTriggerInteraction.Ignore);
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
                case OrderType.Ability:
                    string err = CanUse(o.ability, o.target, o.point, o.interactable);
                    if (err != null) { GameManager.Instance.Push(displayName + ": " + err, ToastKind.Warn); CurrentOrder = default; return; }
                    Running = false;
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
            ApplyPose();
            UpdateSpeed();
        }

        void ApplyPose()
        {
            if (model == null || IsDead) return;
            if (HasMannequin) { model.localScale = Vector3.one; model.localPosition = Vector3.zero; return; } // manken çömelmeyi kendisi oynatır
            model.localScale = new Vector3(model.localScale.x, Crouched ? 0.56f : 0.9f, model.localScale.z);
            model.localPosition = new Vector3(0f, Crouched ? 0.62f : 1f, 0f);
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
            if (Hamal && SuspiciousNow) SetHamal(false, displayName + " küfeyi yere attı: artık hamal sanılmaz.");
            float dt = Time.deltaTime;
            if (IsDead || dt <= 0f) return;
            for (int i = 0; i < cooldowns.Length; i++) if (cooldowns[i] > 0f) cooldowns[i] -= dt;
            if (invulnTimer > 0f) invulnTimer -= dt;

            if (InAction)
            {
                actionTimer -= dt;
                if (hasFace) Face(faceTarget);
                if (actionTimer <= 0f) CompleteAction();
                UpdateCarried();
                return;
            }

            var o = CurrentOrder;
            switch (o.type)
            {
                case OrderType.Move:
                    if (Arrived()) CurrentOrder = default;
                    break;
                case OrderType.Ability:
                    UpdateAbilityOrder(o);
                    break;
                case OrderType.Interact:
                    UpdateApproach(o.interactable != null ? o.interactable.InteractPosition : transform.position, 1.1f, () =>
                    {
                        var it = o.interactable;
                        if (it == null || !it.CanUse(this)) { CurrentOrder = default; return; }
                        ActionPose = it is Climbable ? "climb" : "interact"; BeginAction(it.UseTimeFor(this), false, it.transform.position, () => { if (it.CanUse(this)) it.Use(this); });
                    });
                    break;
                case OrderType.PickUp:
                    UpdateApproach(o.target != null ? o.target.transform.position : transform.position, 1.4f, () =>
                    {
                        var t = o.target;
                        if (t == null || !t.IsDown || t.CarriedBy != null || t.Sunk) { CurrentOrder = default; return; }
                        if (Carrying.Count >= carryCapacity) { GameManager.Instance.Push(displayName + " daha fazla taşıyamaz.", ToastKind.Warn); CurrentOrder = default; return; }
                        ActionPose = "kneel"; BeginAction(0.5f, false, t.transform.position, () =>
                        {
                            if (t.IsDown && t.CarriedBy == null) { Carrying.Add(t); t.PickUpBy(this); UpdateSpeed(); }
                        });
                    });
                    break;
                case OrderType.TieUp:
                    UpdateApproach(o.target != null ? o.target.transform.position : transform.position, 1.4f, () =>
                    {
                        var t = o.target;
                        if (t == null || !t.IsDown || !t.IsUnconscious || t.Tied || t.CarriedBy != null) { CurrentOrder = default; return; }
                        ActionPose = "kneel"; BeginAction(1.8f, false, t.transform.position, () =>
                        {
                            if (!t.IsUnconscious || t.Tied || t.CarriedBy != null) return;
                            t.TieUp();
                            GameManager.Instance.Push(displayName + " muhafızı bağladı. Artık ayılsa da kımıldayamaz.", ToastKind.Good);
                            Barks.Say(this, "tie");
                        });
                    });
                    break;
            }

            UpdateFootsteps(dt);
            UpdateCarried();
        }

        void UpdateAbilityOrder(Order o)
        {
            int i = o.ability;
            if (i < 0 || i >= abilities.Count) { CurrentOrder = default; return; }
            var a = abilities[i];
            switch (a.kind)
            {
                case AbilityKind.MeleeLethal:
                case AbilityKind.MeleeKnockout:
                {
                    var t = o.target;
                    if (t == null || t.IsDown) { CurrentOrder = default; Stop(); return; }
                    // Yüksekteyken hedef 4 m içindeyse aşağı atlayarak saldırır.
                    bool above = transform.position.y - t.transform.position.y > 1.5f && IsElevated;
                    UpdateApproach(t.transform.position, above ? 4f : a.range, () =>
                    {
                        if (CanUse(i, t, Vector3.zero, null) != null) { CurrentOrder = default; return; }
                        bool lethal = a.kind == AbilityKind.MeleeLethal;
                        var ctx = ContextFor(a, t, transform.position);
                        Vector3 hidePos = transform.position;
                        // Pusuda karakter saklandığı yerden çıkmaz: eylem boyunca görünmez kalır.
                        ActionPose = lethal ? "stab" : "choke"; ActionVictim = t; BeginAction(a.useTime * ContextTime(ctx), ctx != TakedownContext.Ambush, t.transform.position, () =>
                        {
                            if (t.IsDown || Flat(t.transform.position) > (ctx == TakedownContext.FromAbove ? 5f : a.range + 1.2f)) return;
                            if (ctx == TakedownContext.FromAbove)
                            {
                                Vector3 dir = transform.position - t.transform.position; dir.y = 0f;
                                Vector3 land = t.transform.position + (dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward) * 0.8f;
                                NavMeshHit nh;
                                if (NavMesh.SamplePosition(new Vector3(land.x, t.transform.position.y, land.z), out nh, 1.5f, NavMesh.AllAreas) && agent != null) agent.Warp(nh.position);
                            }
                            bool wasElite = t.elite;
                            if (lethal) t.Kill(false); else t.KnockOut(ctx == TakedownContext.Front);
                            AudioManager.Instance?.Play("thud", t.transform.position, 0.9f);
                            GameManager.Instance.HitStop(lethal ? 0.08f : 0.05f);
                            GameManager.Instance.Shake(ctx == TakedownContext.FromAbove ? 0.35f : 0.15f);
                            GameManager.Instance.TakedownCount++;
                            var gm = GameManager.Instance;
                            if (ctx == TakedownContext.FromAbove && wasElite) gm.FlagOfficerFromAbove = true;
                            Vector3 wp;
                            if (ctx == TakedownContext.WaterEdge && HidingSpot.NearWater(t.transform.position, 1.6f, out wp))
                            {
                                t.DragTo(wp, true);
                                Noise.Emit(wp, 3f, NoiseKind.Scuffle, true);
                                gm.Push("Suya çekti: ceset kalmadı.", ToastKind.Good);
                            }
                            else
                            {
                                Noise.Emit(t.transform.position, a.noise * ContextNoise(ctx), lethal ? NoiseKind.Kill : NoiseKind.Scuffle);
                                if (ctx == TakedownContext.Ambush)
                                {
                                    t.DragTo(hidePos, false);
                                    gm.Push("Pusu: muhafız çuvalın içine çekildi.", ToastKind.Good);
                                }
                                else if (ctx == TakedownContext.Front) gm.Push("Önden saldırı: boğuşma sesi çıktı.", ToastKind.Warn);
                            }
                            Barks.Say(this, lethal ? "takedown" : "knockout");
                            // Ctrl ile verildiyse: indir ve hemen omuzla (tek girdi)
                            if (o.carryAfter && !t.Sunk && !t.Hidden && t.CarriedBy == null && Carrying.Count < carryCapacity) { Carrying.Add(t); t.PickUpBy(this); UpdateSpeed(); }
                        });
                    });
                    break;
                }
                case AbilityKind.Rifle:
                {
                    var t = o.target;
                    Stop();
                    if (t == null || t.IsDown || CanUse(i, t, Vector3.zero, null) != null) { CurrentOrder = default; return; }
                    ActionPose = "aim"; BeginAction(a.useTime, true, t.transform.position, () =>
                    {
                        if (t.IsDown || !ClearShot(t)) return;
                        UseAmmo(i);
                        cooldowns[i] = CooldownFor(i);
                        Tracer.Spawn(transform.position + Vector3.up * 1.4f, t.transform.position + Vector3.up * 1.2f);
                        Noise.Emit(transform.position, a.noise, NoiseKind.Rifle);
                        if (t.elite)
                        {
                            // Subay zırhlı: ölmez, 4 sn sersemler. Bu sürede herkes indirebilir.
                            t.Stagger(4f);
                            GameManager.Instance.Push("Subay sersemledi! 4 sn içinde yakın dövüşle indir.", ToastKind.Warn);
                            Barks.Say(this, "shot");
                            return;
                        }
                        t.Kill(false);
                        GameManager.Instance.TakedownCount++;
                        Barks.Say(this, "shot");
                    });
                    break;
                }
                case AbilityKind.Bahsis:
                {
                    var t = o.target;
                    Stop();
                    if (t == null || t.IsDown || CanUse(i, t, Vector3.zero, null) != null) { CurrentOrder = default; return; }
                    var sv = Sivil.BahsisAlabilir(transform.position, 4f, t);
                    ActionPose = "talk"; BeginAction(a.useTime, false, sv.transform.position, () =>
                    {
                        if (t.IsDown || sv == null || !sv.Bahsis(t, a.radius > 0f ? a.radius : 10f)) return;
                        UseAmmo(i);
                        AudioManager.Instance?.Play("pebble", transform.position, 0.5f);
                        GameManager.Instance.Push(displayName + " bir sivile bahşiş verdi: " + t.DisplayName.ToLowerInvariant() + " birazdan lafa tutulacak.", ToastKind.Good);
                        Barks.Script(displayName, color, "Şu efendiye yolu sor bakalım, evlat. Uzun uzun anlatsın.", true);
                    });
                    break;
                }
                case AbilityKind.Charm:
                {
                    var t = o.target;
                    if (t == null || t.IsDown) { CurrentOrder = default; Stop(); return; }
                    if (t.EngagedBy == this) { t.Disengage(); CurrentOrder = default; return; }
                    UpdateApproach(t.transform.position, a.range, () =>
                    {
                        if (CanUse(i, t, Vector3.zero, null) != null) { CurrentOrder = default; return; }
                        ActionPose = "talk"; BeginAction(a.useTime, false, t.transform.position, () =>
                        {
                            if (t.IsDown || !Disguised) return;
                            t.Engage(this);
                            Barks.Say(this, "charm");
                        });
                    });
                    break;
                }
                case AbilityKind.Shotgun:
                {
                    Vector3 p = o.point;
                    Stop();
                    ActionPose = "aim"; BeginAction(a.useTime, true, p, () =>
                    {
                        UseAmmo(i);
                        cooldowns[i] = CooldownFor(i);
                        Vector3 dir = p - transform.position; dir.y = 0f;
                        if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
                        dir.Normalize();
                        Vector3 muzzle = transform.position + Vector3.up * 1.3f;
                        for (int k = -1; k <= 1; k++) Tracer.Spawn(muzzle, muzzle + Quaternion.Euler(0f, k * 22f, 0f) * dir * a.range);
                        int hits = 0;
                        foreach (var e in GameManager.Instance.Enemies.ToArray())
                        {
                            if (e == null || e.IsDown) continue;
                            Vector3 rel = e.transform.position - transform.position; rel.y = 0f;
                            if (rel.magnitude > a.range || Vector3.Angle(dir, rel) > 30f) continue;
                            if (Physics.Raycast(muzzle, (e.transform.position + Vector3.up * 1.2f - muzzle).normalized, rel.magnitude - 0.4f, Vision.ObstacleMask, QueryTriggerInteraction.Ignore)) continue;
                            if (e.elite) e.Stagger(4f);
                            else { e.Kill(false); GameManager.Instance.TakedownCount++; hits++; }
                        }
                        Noise.Emit(transform.position, a.noise, NoiseKind.Gunshot);
                        GameManager.Instance.Push("Çifte! " + (hits > 0 ? hits + " muhafız düştü. " : "") + "Bütün liman duydu.", ToastKind.Warn);
                        Barks.Say(this, "shotgun");
                    });
                    break;
                }
                case AbilityKind.Sling:
                {
                    var t = o.target;
                    if (t == null || t.IsDown) { CurrentOrder = default; Stop(); return; }
                    if (Flat(t.transform.position) > a.range || !ClearShot(t))
                    {
                        repathTimer -= Time.deltaTime;
                        if (repathTimer <= 0f || !agent.hasPath) { SetDestination(t.transform.position); repathTimer = 0.3f; }
                        return;
                    }
                    Stop();
                    ActionPose = "throw"; BeginAction(a.useTime, true, t.transform.position, () =>
                    {
                        if (t.IsDown) return;
                        cooldowns[i] = CooldownFor(i);
                        UseAmmo(i);
                        t.Stagger(a.radius > 0f ? a.radius : 3.5f);
                        Noise.Emit(t.transform.position, a.noise, NoiseKind.Glance, true);
                        Barks.Say(this, "sling");
                    });
                    break;
                }
                case AbilityKind.Heal:
                {
                    Stop();
                    var target = HealTarget();
                    if (target == null) { CurrentOrder = default; return; }
                    ActionPose = "kneel"; BeginAction(a.useTime, false, target.transform.position, () =>
                    {
                        var tt = HealTarget();
                        if (tt == null) return;
                        UseAmmo(i);
                        tt.Heal(1);
                        GameManager.Instance.Push(displayName + " sardı: " + tt.displayName + " +1 can.", ToastKind.Good);
                        Barks.Say(this, "heal");
                    });
                    break;
                }
                case AbilityKind.Shout:
                    Stop();
                    ActionPose = "shout"; BeginAction(a.useTime, true, transform.position + transform.forward, () =>
                    {
                        Noise.Emit(transform.position, a.radius, NoiseKind.Shout);
                        cooldowns[i] = CooldownFor(i);
                    });
                    break;
                case AbilityKind.ThrowBlind:
                case AbilityKind.Glance:
                case AbilityKind.Trap:
                case AbilityKind.Clock:
                {
                    Vector3 p = o.point;
                    if (Flat(p) > a.range)
                    {
                        repathTimer -= Time.deltaTime;
                        if (repathTimer <= 0f || !agent.hasPath) { SetDestination(p); repathTimer = 0.3f; }
                        return;
                    }
                    Stop();
                    ActionPose = a.kind == AbilityKind.Clock || a.kind == AbilityKind.Trap ? "kneel" : "throw"; BeginAction(a.useTime, a.kind != AbilityKind.Clock && a.kind != AbilityKind.Trap, p, () =>
                    {
                        cooldowns[i] = CooldownFor(i);
                        UseAmmo(i);
                        if (a.kind == AbilityKind.Trap)
                        {
                            Vector3 side = Vector3.Cross(Vector3.up, (p - transform.position).normalized);
                            TripWire.Spawn(p, side.sqrMagnitude > 0.01f ? Quaternion.LookRotation(side).eulerAngles.y : 0f);
                            GameManager.Instance.Push("Tel tuzağı kuruldu. İlk geçen muhafız düşüp bayılır.", ToastKind.Good);
                            Barks.Say(this, "trap");
                        }
                        else if (a.kind == AbilityKind.Glance)
                        {
                            NoiseRing.Spawn(p, a.radius, NoiseKind.Glance, new Color(0.85f, 0.85f, 0.6f));
                            Noise.Emit(p, a.radius, NoiseKind.Glance, false);
                        }
                        else if (a.kind == AbilityKind.ThrowBlind)
                        {
                            NoiseRing.Spawn(p, a.radius, NoiseKind.Scuffle, new Color(0.8f, 0.55f, 1f));
                            foreach (var e in GameManager.Instance.Enemies)
                                if (e != null && !e.IsDown && FlatBetween(e.transform.position, p) <= a.radius) e.Blind(4.5f);
                            Barks.Say(this, "blind");
                        }
                        else
                        {
                            AlarmClock.Spawn(p, clockDelay, a.radius);
                            Barks.Say(this, "clock");
                        }
                    });
                    break;
                }
                case AbilityKind.Lockpick:
                {
                    var door = o.interactable as LockedDoor;
                    if (door == null || !door.IsLocked) { CurrentOrder = default; return; }
                    UpdateApproach(door.InteractPosition, 1.1f, () =>
                    {
                        ActionPose = "kneel"; BeginAction(a.useTime, false, door.transform.position, () =>
                        {
                            door.Unlock();
                            Barks.Say(this, "lockpick");
                        });
                    });
                    break;
                }
            }
        }

        void UseAmmo(int i) { if (ammo[i] > 0) ammo[i]--; }

        void UpdateApproach(Vector3 target, float reach, Action onReach)
        {
            if (Flat(target) <= reach)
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
        void BeginAction(float time, bool stands, Vector3 face, Action onComplete)
        {
            actionTimer = actionTotal = Mathf.Max(0.05f, time);
            pendingStands = stands;
            pendingComplete = onComplete;
            faceTarget = face; hasFace = true;
            CurrentOrder = default;
        }

        void CompleteAction()
        {
            actionTimer = 0f;
            hasFace = false;
            var c = pendingComplete;
            pendingComplete = null;
            ActionPose = null;
            ActionVictim = null;
            pendingStands = false;
            c?.Invoke();
        }

        public void DropAll()
        {
            if (Carrying.Count == 0) return;
            bool hidden = false;
            for (int i = 0; i < Carrying.Count; i++)
            {
                var e = Carrying[i];
                if (e == null) continue;
                Vector3 p = transform.position + transform.right * (i == 0 ? 0.6f : -0.6f) - transform.forward * 0.4f;
                e.DropAt(p);
                hidden |= e.Hidden;
            }
            Carrying.Clear();
            UpdateSpeed();
            if (hidden) Barks.Say(this, "hidden");
        }

        // ---------------- Hasar ----------------
        float invulnTimer;
        public bool Invulnerable => invulnTimer > 0f;

        public void TakeHit(Enemy shooter)
        {
            if (IsDead || invulnTimer > 0f) return;
            invulnTimer = 1.2f; // vurulduktan sonra kısa dokunulmazlık (art arda iki kurşunla düşmesin)
            Health--;
            GameManager.Instance.Push(displayName + " vuruldu!", ToastKind.Alarm);
            if (Health <= 0)
            {
                IsDead = true;
                DropAll();
                if (agent != null && agent.enabled) agent.ResetPath();
                if (model != null) { model.localRotation = Quaternion.Euler(90f, 0f, 0f); model.localPosition = new Vector3(0f, HasMannequin ? 0.12f : 0.3f, 0f); }
                GameManager.Instance.OnPlayerDied(this);
            }
        }

        // ---------------- Kayıt ----------------
        public UnitSave Capture()
        {
            var s = new UnitSave { name = displayName, pos = transform.position, yaw = transform.eulerAngles.y, hp = Health, crouched = Crouched, disguised = Disguised, clockDelay = clockDelay };
            s.cooldowns.AddRange(cooldowns);
            s.ammo.AddRange(ammo);
            foreach (var e in Carrying) if (e != null) s.carrying.Add(e.id);
            return s;
        }

        public void Restore(UnitSave s, GameManager gm)
        {
            actionTimer = 0f; pendingComplete = null; pendingStands = false; hasFace = false; ActionVictim = null;
            CurrentOrder = default;
            Health = s.hp; IsDead = Health <= 0;
            for (int i = 0; i < cooldowns.Length && i < s.cooldowns.Count; i++) cooldowns[i] = s.cooldowns[i];
            for (int i = 0; i < ammo.Length && i < s.ammo.Count; i++) ammo[i] = s.ammo[i];
            Crouched = s.crouched;
            SetDisguise(s.disguised);
            if (s.clockDelay > 0f) clockDelay = s.clockDelay;
            if (model != null && !IsDead) { model.localRotation = Quaternion.identity; ApplyPose(); }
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
        float Flat(Vector3 p) { Vector3 d = p - transform.position; d.y = 0f; return d.magnitude; }
        static float FlatBetween(Vector3 a, Vector3 b) { Vector3 d = a - b; d.y = 0f; return d.magnitude; }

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
