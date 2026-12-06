using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace IstanbulGolgeleri
{
    public enum ToastKind { Info, Good, Warn, Alarm }

    /// <summary>
    /// Oyunun merkezi: birim listeleri, alarm durumu, Plan Modu, ağır çekim, hızlı kayıt, bildirimler.
    /// Sahnedeki NavMesh'i oyun başında kendisi pişirir (ek paket gerekmez).
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Alan")]
        public Vector3 navBoundsCenter = Vector3.zero;
        public Vector3 navBoundsSize = new Vector3(80f, 20f, 80f);

        [Header("Ayarlar")]
        public float alarmDuration = 25f;
        public float slowMotionScale = 0.4f;
        public string objectiveText = "Depodaki sevk defterini al ve iskeledeki kayığa ulaş.";

        [Header("Muhafız düzeni (v0.3)")]
        [Tooltip("Fark eden muhafızın bağırışını duyup gelenlerin yarıçapı")]
        public float shoutRadius = 15f;
        [Tooltip("Subayın yoklama aralığı (sn). Alarm sırasında sayaç durur.")]
        public float rollCallInterval = 100f;
        [Tooltip("Çan çalınca genel alarmın süresi")]
        public float bellAlarmDuration = 40f;

        [Header("Bitiş ekranı")]
        public string victoryTitle = "Görev Tamamlandı";
        [TextArea] public string victoryBody = "Sevk defteri ele geçirildi.\n\nR: baştan başla";
        /// <summary>Senaryo kendi bitiş / başarısızlık akışını yönetiyorsa standart pencere çıkmaz.</summary>
        public bool SuppressEndScreen { get; set; }
        /// <summary>Senaryo adımı (prolog öğreticisi). Kayda girer, yüklenince senaryo o adıma döner.</summary>
        public int ScriptStep { get; set; }
        /// <summary>Oynanmış hikâye sahneleri (kayda girer, yükleyince tekrar oynamaz).</summary>
        public readonly HashSet<string> PlayedScenes = new HashSet<string>();
        public int SecretsFound { get { int n = 0; foreach (var s in SecretNote.All) if (s != null && s.IsRead) n++; return n; } }
        public int SecretsTotal => SecretNote.All.Count;
        /// <summary>Sinematik oynarken zaman durur; yönetici zaman ölçeğine dokunmaz.</summary>
        public bool CinematicPause { get; set; }

        public readonly List<PlayerUnit> Players = new List<PlayerUnit>();
        public readonly List<Enemy> Enemies = new List<Enemy>();
        public readonly List<Interactable> Interactables = new List<Interactable>();

        public bool AlarmActive { get; private set; }
        public float AlarmTimer { get; private set; }
        public bool Alerted { get; private set; }
        public bool PlanMode { get; private set; }
        public bool SlowMotion { get; private set; }
        public bool GameOver { get; private set; }
        public bool Victory { get; private set; }
        public bool HasDocument { get; set; }
        public float PlayTime { get; private set; }
        /// <summary>Duraklatma menüsü açık (v1.6): zaman durur, oyun girdisi kapanır.</summary>
        public bool Paused { get; set; }
        public int AlarmCount { get; private set; }
        public int TakedownCount { get; set; }
        public float LastSaveRealtime { get; private set; } = -1f;

        public AlarmBell Bell { get; private set; }
        public ReinforcementPoint Reinforcements { get; private set; }
        public bool BellRung { get; private set; }
        public float RollCallTimer { get; private set; }
        public Vector3 LastAlarmPos { get; private set; }
        public string LastAlarmReason { get; private set; } = "";

        [Header("Görev sonu")]
        [Tooltip("Görev sonunda rozetler değerlendirilsin mi (rıhtım testi evet, prolog hayır)")]
        public bool useBadges = false;
        [Tooltip("Rozet seti: rihtim, ch1")]
        public string badgeSet = "rihtim";
        [Tooltip("Sol üstte görevin altında gösterilen isteğe bağlı hedef")]
        public string optionalText = "";
        /// <summary>Yan hedefler (v1.7): bölüm yöneticisi doldurur, durumları dünyadan okunur.</summary>
        public readonly List<SideObjective> Sides = new List<SideObjective>();
        public int SidesDone { get { int n = 0; foreach (var s in Sides) if (s.done()) n++; return n; } }
        public bool OptionalDone { get; set; }
        public int LampsOut { get; set; }
        [Tooltip("Şafağa kalan süre (sn). 0 = sayaç yok. Süre dolunca devriyeler artar.")]
        public float dawnSeconds = 0f;
        public float DawnLeft { get; private set; } = -1f;
        public bool DawnArrived { get; private set; }
        public event System.Action OnDawn;
        public int RollCallCaught { get; set; }
        public int Kills { get; set; }
        public int Knockouts { get; set; }
        public int Accidents { get; set; }
        public int SaveCount { get; private set; }
        public int LoadCount { get; private set; }
        public bool FlagOfficerFromAbove { get; set; }
        public bool FlagCharmTakedown { get; set; }
        public bool FlagTriple { get; set; }
        public List<Badges.Badge> BadgeResults { get; private set; }
        /// <summary>N basılıyken zaman 3 kat hızlı akar (devriye izlemek için). Plan, ağır çekim ve alarmda kapalı.</summary>
        public bool FastForward { get; set; }
        readonly List<float> downTimes = new List<float>();

        /// <summary>Her muhafız yere düştüğünde çağrılır (istatistik ve rozetler).</summary>
        public void OnEnemyDown(Enemy e, bool wasEngaged)
        {
            if (e.IsDead && e.Accident) Accidents++;
            else if (e.IsDead) Kills++;
            else Knockouts++;
            if (wasEngaged) FlagCharmTakedown = true;
            float now = Time.time;
            downTimes.Add(now);
            downTimes.RemoveAll(t => now - t > 1f);
            if (downTimes.Count >= 3) FlagTriple = true;
        }

        /// <summary>Yoklamayı yapan subay (ayakta olan ilk elit). Yoksa yoklama yapılmaz.</summary>
        public Enemy Officer
        {
            get
            {
                bool hasCaller = false;
                foreach (var e in Enemies) if (e != null && e.rollCaller) { hasCaller = true; if (!e.IsDown) return e; }
                if (hasCaller) return null;
                foreach (var e in Enemies) if (e != null && e.elite && !e.IsDown) return e;
                return null;
            }
        }
        /// <summary>Şu an alarm çanına koşan muhafız.</summary>
        public Enemy Runner { get { foreach (var e in Enemies) if (e != null && e.State == EnemyState.RunToBell) return e; return null; } }

        readonly List<Vector3> searchPoints = new List<Vector3>();
        readonly List<bool> searchTaken = new List<bool>();
        Vector3 searchCenter = new Vector3(9999f, 0f, 9999f);

        public struct Toast { public string text; public ToastKind kind; public float time; }
        public readonly List<Toast> Toasts = new List<Toast>();

        static Material lineMat;
        public static Material LineMaterial
        {
            get
            {
                if (lineMat == null)
                {
                    Shader s = Shader.Find("Sprites/Default");
                    lineMat = new Material(s);
                }
                return lineMat;
            }
        }

        string saveJson;
        const string PrefKey = "IstanbulGolgeleri_QuickSave";
        NavMeshDataInstance navInstance;

        void Awake()
        {
            Instance = this;
            EnemyFactory.Tracked.Clear();
            if (GetComponent<ErrorOverlay>() == null) gameObject.AddComponent<ErrorOverlay>();
            if (GetComponent<AudioManager>() == null) gameObject.AddComponent<AudioManager>();
            if (GetComponent<ScenePlayer>() == null) gameObject.AddComponent<ScenePlayer>();
            if (GetComponent<PauseMenu>() == null) gameObject.AddComponent<PauseMenu>();
            GameSettings.ApplyOnce();
            ObjectiveItem.BaseObjective = null;
            Time.timeScale = 1f;
            Barks.Reset();
            BakeNavMesh();
            RollCallTimer = rollCallInterval;
            GameRandom.Seed(0x19200316u);
        }

        void Start()
        {
            Bell = FindFirstObjectByType<AlarmBell>();
            Reinforcements = FindFirstObjectByType<ReinforcementPoint>();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (navInstance.valid) navInstance.Remove();
        }

        void BakeNavMesh()
        {
            var sources = new List<NavMeshBuildSource>();
            var markups = new List<NavMeshBuildMarkup>();
            var bounds = new Bounds(navBoundsCenter, navBoundsSize);
            int mask = ~(1 << Vision.IgnoreRaycastLayer);
            NavMeshBuilder.CollectSources(bounds, mask, NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);
            // Kilitli kapılar NavMesh'e pişirilmez: kapalıyken NavMeshObstacle ile yolu keserler, açılınca yol açılır.
            sources.RemoveAll(s => s.component != null && s.component.GetComponentInParent<LockedDoor>() != null);
            NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = 0.35f;
            settings.agentHeight = 1.8f;
            settings.agentClimb = 0.3f;
            settings.agentSlope = 45f;
            NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            if (data != null) navInstance = NavMesh.AddNavMeshData(data);
            else Debug.LogWarning("NavMesh pişirilemedi.");
        }

        void Update()
        {
            if (!GameOver && !Victory) PlayTime += Time.deltaTime;
            if (dawnSeconds > 0f && !DawnArrived && !GameOver && !Victory && !CinematicPause)
            {
                if (DawnLeft < 0f) DawnLeft = dawnSeconds;
                DawnLeft -= Time.deltaTime;
                if (DawnLeft <= 0f)
                {
                    DawnLeft = 0f; DawnArrived = true; Alerted = true;
                    Push("Sabah ezanı okunuyor: sokağa çıkma yasağı devriyeleri ikiye katlandı!", ToastKind.Alarm);
                    OnDawn?.Invoke();
                }
            }

            if (AlarmActive)
            {
                AlarmTimer -= Time.deltaTime;
                if (AlarmTimer <= 0f)
                {
                    AlarmActive = false;
                    foreach (var e in Enemies) if (e != null) e.OnAlarmEnded();
                    Push(BellRung ? "Genel alarm söndü. Çan yeniden çalınabilir, muhafızlar tetikte." : "Alarm söndü. Muhafızlar tetikte.", ToastKind.Good);
                    BellRung = false;
                    searchCenter = new Vector3(9999f, 0f, 9999f);
                }
            }
            else if (!GameOver && !Victory)
            {
                // Yoklama sayacı sadece sakin zamanda işler.
                RollCallTimer -= Time.deltaTime;
                if (RollCallTimer <= 0f) { RollCall(); RollCallTimer = rollCallInterval; }
            }

            // Ağır çekim: bir muhafız oyuncuyu fark etmek üzereyken
            bool detecting = false;
            PlayerUnit spotted = null;
            foreach (var e in Enemies)
                if (e != null && e.IsDetectingPlayer) { detecting = true; spotted = e.SeenPlayer; break; }
            bool wasSlow = SlowMotion;
            SlowMotion = detecting && !AlarmActive;
            if (SlowMotion && !wasSlow && spotted != null) { Barks.Say(spotted, "spotted", true); AudioManager.Instance?.Play2D("sting", 0.45f); }
            Barks.Tick(this);
            UpdateReplayCheck();
            if (hitStop > 0f) hitStop -= Time.unscaledDeltaTime;
            if (!PlanMode && !GameOver && !CinematicPause && !Victory && !Paused) Time.timeScale = hitStop > 0f ? 0.05f : SlowMotion ? slowMotionScale : (FastForward && !AlarmActive ? 3f : 1f);

            for (int i = Toasts.Count - 1; i >= 0; i--)
                if (Time.unscaledTime - Toasts[i].time > 3.2f) Toasts.RemoveAt(i);
        }

        // ---------------- Alarm ----------------
        /// <summary>
        /// Bir muhafız seni fark etti (ya da ceset buldu / silah sesi duydu).
        /// Çan varsa ve çalmadıysa: YEREL alarm. Fark eden bağırır, sadece bağırışı duyanlar gelir, biri çana koşar.
        /// Çan çaldıysa ya da haritada çan yoksa: GENEL alarm, herkes harekete geçer.
        /// </summary>
        public void RaiseAlarm(Vector3 pos, Enemy spotter, string reason = null)
        {
            if (GameOver) return;
            bool global = BellRung || Bell == null;
            bool first = !AlarmActive;
            if (first)
            {
                AlarmCount++;
                AudioManager.Instance?.Play("whistle", spotter != null ? spotter.transform.position : pos, 0.9f, 0.05f, 60f);
                // "Neden yakalandım": kim, neyi gördü / duydu (D-19)
                if (!string.IsNullOrEmpty(reason)) { LastAlarmReason = reason; Push("Neden: " + reason, ToastKind.Warn); }
                Push(global ? "ALARM!" : "Fark edildin! Muhafız yardım çağırıyor.", ToastKind.Alarm);
                foreach (var p in Players) if (p != null && !p.IsDead) { Barks.Say(p, "alarm", true); break; }
            }
            AlarmActive = true;
            Sivil.Panik(pos, 16f, "alarm", false);    // v2.0: alarm yerinin çevresindeki siviller kaçar
            AlarmTimer = Mathf.Max(AlarmTimer, global ? bellAlarmDuration : alarmDuration);
            Alerted = true;
            LastAlarmPos = pos;
            ResetSearch(pos);

            if (global)
            {
                foreach (var e in Enemies)
                {
                    if (e == null || e.IsDown) continue;
                    e.EnterAlarm(pos, e == spotter || FlatDist(e.transform.position, pos) < 30f);
                }
                return;
            }

            Vector3 c = spotter != null ? spotter.transform.position : pos;
            if (spotter != null && spotter.State != EnemyState.Alarm && spotter.State != EnemyState.RunToBell)
            {
                NoiseRing.Spawn(c, shoutRadius, NoiseKind.Shout, new Color(1f, 0.4f, 0.3f));
                Barks.Guard(spotter, "shout", false);
            }
            var group = new List<Enemy>();
            foreach (var e in Enemies)
            {
                if (e == null || e.IsDown) continue;
                if (e == spotter || FlatDist(e.transform.position, c) <= shoutRadius * Traits.HearingMul(e.trait))
                {
                    group.Add(e);
                    e.EnterAlarm(pos, true);
                }
            }
            TrySendRunner(group, spotter);
        }

        /// <summary>Alarm grubundan çana en uygun muhafızı gönderir. Korkaklar ilk gönüllüdür; cesurlar ve subay gitmez.</summary>
        void TrySendRunner(List<Enemy> group, Enemy spotter)
        {
            if (Bell == null || !Bell.Usable || BellRung || Runner != null) return;
            Enemy pick = null; float best = float.MaxValue;
            foreach (var e in group)
            {
                if (e.IsDown || e.elite || e.trait == Trait.Cesur) continue;
                float score = FlatDist(e.transform.position, Bell.InteractPosition);
                if (e.trait == Trait.Korkak) score -= 1000f;
                if (e == spotter && group.Count > 1) score += 12f; // gören, gözünü senden ayırmamayı tercih eder
                if (score < best) { best = score; pick = e; }
            }
            if (pick == null) return;
            pick.BecomeRunner(Bell);
            Push("Bir muhafız alarm çanına koşuyor! Çalmadan durdur!", ToastKind.Alarm);
            foreach (var p in Players) if (p != null && !p.IsDead) { Barks.Say(p, "runner", true, false); break; }
        }

        /// <summary>Koşucu çanı çaldı: genel alarm.</summary>
        public void OnBellRung(Enemy ringer)
        {
            if (!AlarmActive) AlarmCount++;
            BellRung = true;
            AlarmActive = true;
            AlarmTimer = bellAlarmDuration;
            Alerted = true;
            Push("ÇAN ÇALIYOR! Bütün muhafızlar alarmda.", ToastKind.Alarm);
            if (Bell != null) NoiseRing.Spawn(Bell.transform.position, 30f, NoiseKind.Gunshot, new Color(1f, 0.3f, 0.25f));
            Barks.Guard(ringer, "bell", true);
            foreach (var p in Players) if (p != null && !p.IsDead) { Barks.Say(p, "bell", true, false); break; }
            ResetSearch(LastAlarmPos);
            foreach (var e in Enemies.ToArray())
            {
                if (e == null || e.IsDown || e == ringer) continue;
                e.EnterAlarm(LastAlarmPos, FlatDist(e.transform.position, LastAlarmPos) < 30f);
            }
            if (Reinforcements != null) Reinforcements.Trigger(LastAlarmPos);
        }

        public void RefreshAlarm(Vector3 pos)
        {
            if (!AlarmActive) return;
            AlarmTimer = Mathf.Max(AlarmTimer, BellRung ? bellAlarmDuration : alarmDuration);
            LastAlarmPos = pos;
            if (FlatDist(pos, searchCenter) > 6f) ResetSearch(pos);
        }

        public void MarkAlerted() { Alerted = true; }

        // ---------------- His (v1.3) ----------------
        float hitStop;
        /// <summary>İndirmede kısa donma: vuruşa ağırlık verir.</summary>
        public void HitStop(float seconds) { hitStop = Mathf.Max(hitStop, seconds); }
        /// <summary>Kamera sarsıntısı (0–1).</summary>
        public void Shake(float amount) { var iso = FindFirstObjectByType<IsoCamera>(); if (iso != null) iso.AddTrauma(amount); }

        static float FlatDist(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        // ---------------- Paylaştırılmış arama ----------------
        /// <summary>
        /// Son görülen yerin çevresinde arama noktaları üretir: yakındaki saklanma yerleri (çuval, sandık) ve
        /// iki halka. Her muhafız sıradaki boş noktayı alır, böylece herkes aynı yere koşmaz.
        /// </summary>
        void ResetSearch(Vector3 center)
        {
            searchCenter = center;
            searchPoints.Clear(); searchTaken.Clear();
            foreach (var h in HidingSpot.All)
            {
                if (h == null || h.kind == HidingKind.Water) continue;
                if (FlatDist(h.transform.position, center) > 14f) continue;
                AddSearchPoint(h.transform.position);
            }
            for (int ring = 0; ring < 2; ring++)
            {
                float r = ring == 0 ? 4.5f : 9f;
                int n = ring == 0 ? 5 : 8;
                float off = GameRandom.Value * 360f;
                for (int i = 0; i < n; i++)
                {
                    float a = (off + i * 360f / n) * Mathf.Deg2Rad;
                    AddSearchPoint(center + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
                }
            }
        }

        void AddSearchPoint(Vector3 p)
        {
            NavMeshHit hit;
            if (!NavMesh.SamplePosition(new Vector3(p.x, 0f, p.z), out hit, 2f, NavMesh.AllAreas)) return;
            searchPoints.Add(hit.position); searchTaken.Add(false);
        }

        public bool NextSearchPoint(Enemy e, out Vector3 point)
        {
            point = e.transform.position;
            if (searchPoints.Count == 0) ResetSearch(LastAlarmPos);
            int bi = -1; float bd = float.MaxValue;
            for (int i = 0; i < searchPoints.Count; i++)
            {
                if (searchTaken[i]) continue;
                float d = FlatDist(e.transform.position, searchPoints[i]);
                if (d < bd) { bd = d; bi = i; }
            }
            if (bi < 0)
            {
                // Hepsi bakıldı: arama alanını genişletip yeniden dağıt.
                ResetSearch(LastAlarmPos);
                if (searchPoints.Count == 0) return false;
                bi = GameRandom.Range(0, searchPoints.Count);
            }
            searchTaken[bi] = true;
            point = searchPoints[bi];
            return true;
        }

        // ---------------- Yoklama ----------------
        /// <summary>
        /// Subay ara ara yoklama yapar. Etkisiz hâle getirilmiş (bulunmamış) muhafızlar "cevap vermedi" sayılır:
        /// muhafızlar tetikte olur ve her kayıp için biri onun nöbet yerine bakmaya gider. Subay yoksa yoklama yapılmaz.
        /// </summary>
        void RollCall()
        {
            var officer = Officer;
            if (officer == null)
            {
                Push("Yoklama saati geçti ama subay yok: yoklama yapılmadı.", ToastKind.Good);
                return;
            }
            var missing = new List<Enemy>();
            foreach (var e in Enemies)
                if (e != null && e != officer && e.IsDown && !e.Missed && !e.Discovered) missing.Add(e);
            if (missing.Count == 0)
            {
                Barks.Guard(officer, "rollcall_ok", true);
                Push("Yoklama: herkes yerinde.", ToastKind.Info);
                return;
            }
            Barks.Guard(officer, "rollcall_missing", true);
            Alerted = true;
            RollCallCaught++;
            Push("Yoklama: " + missing.Count + " muhafız cevap vermedi! Kayıpları aramaya çıkıyorlar.", ToastKind.Warn);
            foreach (var p in Players) if (p != null && !p.IsDead) { Barks.Say(p, "rollcall", true, false); break; }
            var used = new List<Enemy>();
            foreach (var m in missing)
            {
                m.Missed = true;
                Enemy searcher = null; float bd = float.MaxValue;
                foreach (var e in Enemies)
                {
                    if (e == null || e.IsDown || e.elite || e.InCombat || used.Contains(e)) continue;
                    float d = FlatDist(e.transform.position, m.PostPosition);
                    if (d < bd) { bd = d; searcher = e; }
                }
                if (searcher == null) continue;
                used.Add(searcher);
                searcher.CheckOnMissing(m.PostPosition);
            }
        }

        public void ApplyGuardState(bool bellRung, float rollCallTimer)
        {
            BellRung = bellRung;
            RollCallTimer = rollCallTimer >= 0f ? rollCallTimer : rollCallInterval;
            searchCenter = new Vector3(9999f, 0f, 9999f);
            searchPoints.Clear(); searchTaken.Clear();
        }

        // ---------------- Plan Modu ----------------
        public void SetPlanMode(bool on)
        {
            if (GameOver || Victory || CinematicPause) return;
            PlanMode = on;
            Time.timeScale = on ? 0f : (SlowMotion ? slowMotionScale : 1f);
        }

        // ---------------- Sonuç ----------------
        public void OnPlayerDied(PlayerUnit u)
        {
            if (GameOver) return;
            GameOver = true;
            Time.timeScale = 0f;
            Push(u.displayName + " düştü. F9 / L ile son kayda dön.", ToastKind.Alarm);
        }

        public void OnVictory()
        {
            if (Victory) return;
            Victory = true;
            Time.timeScale = 0f;
            if (useBadges) BadgeResults = Badges.Evaluate(this);
            Flow.CompleteCurrent(this);
            Push("Görev tamamlandı!", ToastKind.Good);
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        // ---------------- Tekrar testi (F8) ----------------
        // Determinizm denetimi: anlık görüntü al → 8 sn oynat → muhafız konumlarını kaydet → görüntüye dön → 8 sn oynat → karşılaştır.
        // Oyuncu bu sırada hiçbir şeye dokunmamalı. Fizik ve NavMesh kare süresine bağlı olduğu için küçük sapma normaldir.
        int replayPhase;
        float replayTimer;
        string replayJson;
        readonly List<Vector3> replayA = new List<Vector3>();
        public bool ReplayRunning => replayPhase > 0;

        public void StartReplayCheck()
        {
            if (replayPhase > 0 || GameOver || Victory || PlanMode) return;
            replayJson = SaveSystem.Capture(this);
            replayPhase = 1; replayTimer = 8f;
            Push("Tekrar testi başladı: 16 sn hiçbir şeye dokunma.", ToastKind.Info);
        }

        void UpdateReplayCheck()
        {
            if (replayPhase == 0) return;
            replayTimer -= Time.deltaTime;
            if (replayTimer > 0f) return;
            if (replayPhase == 1)
            {
                replayA.Clear();
                foreach (var e in Enemies) replayA.Add(e != null ? e.transform.position : Vector3.zero);
                SaveSystem.Restore(this, replayJson);
                replayPhase = 2; replayTimer = 8f;
                return;
            }
            float worst = 0f; string who = "";
            for (int i = 0; i < Enemies.Count && i < replayA.Count; i++)
            {
                if (Enemies[i] == null) continue;
                float d = FlatDist(Enemies[i].transform.position, replayA[i]);
                if (d > worst) { worst = d; who = Enemies[i].id; }
            }
            replayPhase = 0;
            string verdict = worst < 0.35f ? "iyi" : worst < 1.5f ? "küçük sapma" : "SAPMA VAR";
            Push("Tekrar testi: en büyük sapma " + worst.ToString("0.00") + " m" + (who != "" ? " (" + who + ")" : "") + " · " + verdict, worst < 1.5f ? ToastKind.Good : ToastKind.Alarm);
            Debug.Log("[Tekrar testi] en büyük sapma " + worst + " m, muhafız " + who);
        }

        // ---------------- Hızlı kayıt ----------------
        public void QuickSave()
        {
            if (GameOver || Victory) { Push("Şu an kayıt alınamaz.", ToastKind.Warn); return; }
            saveJson = SaveSystem.Capture(this);
            SaveCount++;
            PlayerPrefs.SetString(PrefKey, saveJson);
            PlayerPrefs.Save();
            SaveSlots.Write(SaveSlots.Quick, this); // v1.6: menüden "Devam et" de bulsun
            LastSaveRealtime = Time.realtimeSinceStartup;
            Push("Hızlı kayıt alındı.", ToastKind.Good);
        }

        public void QuickLoad()
        {
            string json = saveJson;
            if (string.IsNullOrEmpty(json)) json = PlayerPrefs.GetString(PrefKey, "");
            if (string.IsNullOrEmpty(json)) { var q = SaveSlots.Read(SaveSlots.Quick); if (q != null && q.scene == UnityEngine.SceneManagement.SceneManager.GetActiveScene().name) json = q.json; }
            if (string.IsNullOrEmpty(json)) { Push("Henüz kayıt yok.", ToastKind.Warn); return; }
            GameOver = false;
            Victory = false;
            PlanMode = false;
            Time.timeScale = 1f;
            LoadCount++;
            SaveSystem.Restore(this, json);
            if (LastSaveRealtime < 0f) LastSaveRealtime = Time.realtimeSinceStartup;
            Push("Kayıt yüklendi.", ToastKind.Info);
        }

        /// <summary>Senaryonun kendi anlık görüntüsünü yükler (oyuncunun hızlı kaydını bozmadan).</summary>
        public void LoadSnapshot(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            GameOver = false; Victory = false; PlanMode = false;
            Time.timeScale = 1f;
            SaveSystem.Restore(this, json);
        }

        /// <summary>Senaryo bitişi (prolog sonu): zaman durur, bitiş ekranı senaryodan gelir.</summary>
        public void FinishScripted()
        {
            Flow.CompleteCurrent(this);
            Victory = true;
            Time.timeScale = 0f;
        }

        public void ApplyDawn(float left, bool arrived) { DawnLeft = left; DawnArrived = arrived; }

        public void ApplyStats(int kills, int kos, int acc, bool fAbove, bool fCharm, bool fTriple)
        {
            Kills = kills; Knockouts = kos; Accidents = acc; FlagOfficerFromAbove = fAbove; FlagCharmTakedown = fCharm; FlagTriple = fTriple;
            downTimes.Clear();
        }

        public void ApplyGlobalState(bool alarm, float alarmTimer, bool alerted, bool hasDoc, float playTime, int alarms, int takedowns)
        {
            AlarmActive = alarm; AlarmTimer = alarmTimer; Alerted = alerted; HasDocument = hasDoc;
            PlayTime = playTime; AlarmCount = alarms; TakedownCount = takedowns;
        }

        // ---------------- Bildirimler ----------------
        public void Push(string text, ToastKind kind = ToastKind.Info)
        {
            Toasts.Add(new Toast { text = text, kind = kind, time = Time.unscaledTime });
            if (Toasts.Count > 6) Toasts.RemoveAt(0);
        }

        public Enemy FindEnemy(string id)
        {
            foreach (var e in Enemies) if (e != null && e.id == id) return e;
            return null;
        }

        public PlayerUnit FindPlayer(string name)
        {
            foreach (var p in Players) if (p != null && p.displayName == name) return p;
            return null;
        }
    }
}
