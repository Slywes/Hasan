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
        public int AlarmCount { get; private set; }
        public int TakedownCount { get; set; }
        public float LastSaveRealtime { get; private set; } = -1f;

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
            Time.timeScale = 1f;
            Barks.Reset();
            BakeNavMesh();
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

            if (AlarmActive)
            {
                AlarmTimer -= Time.deltaTime;
                if (AlarmTimer <= 0f)
                {
                    AlarmActive = false;
                    foreach (var e in Enemies) if (e != null) e.OnAlarmEnded();
                    Push("Alarm söndü. Muhafızlar tetikte.", ToastKind.Good);
                }
            }

            // Ağır çekim: bir muhafız oyuncuyu fark etmek üzereyken
            bool detecting = false;
            PlayerUnit spotted = null;
            foreach (var e in Enemies)
                if (e != null && e.IsDetectingPlayer) { detecting = true; spotted = e.SeenPlayer; break; }
            bool wasSlow = SlowMotion;
            SlowMotion = detecting && !AlarmActive;
            if (SlowMotion && !wasSlow && spotted != null) Barks.Say(spotted, "spotted", true);
            Barks.Tick(this);
            if (!PlanMode && !GameOver) Time.timeScale = SlowMotion ? slowMotionScale : 1f;

            for (int i = Toasts.Count - 1; i >= 0; i--)
                if (Time.unscaledTime - Toasts[i].time > 3.2f) Toasts.RemoveAt(i);
        }

        // ---------------- Alarm ----------------
        public void RaiseAlarm(Vector3 pos, Enemy spotter)
        {
            if (GameOver) return;
            if (!AlarmActive)
            {
                AlarmCount++; Push("ALARM!", ToastKind.Alarm);
                foreach (var p in Players) if (p != null && !p.IsDead) { Barks.Say(p, "alarm", true); break; }
            }
            AlarmActive = true;
            AlarmTimer = alarmDuration;
            Alerted = true;
            foreach (var e in Enemies)
            {
                if (e == null || e.IsDown) continue;
                bool near = e == spotter || Vector3.Distance(e.transform.position, pos) < 25f;
                e.EnterAlarm(pos, near);
            }
        }

        public void RefreshAlarm(Vector3 pos)
        {
            if (!AlarmActive) return;
            AlarmTimer = alarmDuration;
        }

        // ---------------- Plan Modu ----------------
        public void SetPlanMode(bool on)
        {
            if (GameOver || Victory) return;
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
            Push("Görev tamamlandı!", ToastKind.Good);
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        // ---------------- Hızlı kayıt ----------------
        public void QuickSave()
        {
            if (GameOver || Victory) { Push("Şu an kayıt alınamaz.", ToastKind.Warn); return; }
            saveJson = SaveSystem.Capture(this);
            PlayerPrefs.SetString(PrefKey, saveJson);
            PlayerPrefs.Save();
            LastSaveRealtime = Time.realtimeSinceStartup;
            Push("Hızlı kayıt alındı.", ToastKind.Good);
        }

        public void QuickLoad()
        {
            string json = saveJson;
            if (string.IsNullOrEmpty(json)) json = PlayerPrefs.GetString(PrefKey, "");
            if (string.IsNullOrEmpty(json)) { Push("Henüz kayıt yok.", ToastKind.Warn); return; }
            GameOver = false;
            Victory = false;
            PlanMode = false;
            Time.timeScale = 1f;
            SaveSystem.Restore(this, json);
            if (LastSaveRealtime < 0f) LastSaveRealtime = Time.realtimeSinceStartup;
            Push("Kayıt yüklendi.", ToastKind.Info);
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
