using System;
using System.Collections.Generic;
using UnityEngine;

namespace IstanbulGolgeleri
{
    // =====================================================================================
    //  PROLOG "16 MART" — gri kutu (v0.7)
    //  Akış: IntroSequence ("Üç Yüz") → TutorialDirector (9 öğretici bölüm) → ClosingSequence ("16 Mart")
    //  Tasarım: docs/07-hikaye-kitabi.md (Prolog) ve docs/13-ogretici-tasarimi.md
    // =====================================================================================

    /// <summary>Selim'in yapay zekâsı: Haldun'u takip eder, onunla çömelir, saklanır. Muhafızlar onu hedef almaz.</summary>
    public class CompanionAI : MonoBehaviour
    {
        public PlayerUnit unit;
        public PlayerUnit leader;
        public bool following = true;
        public bool hasGoal;
        public Vector3 goal;
        public bool hideAtGoal = true;
        float tick;
        bool hiddenAtGoal;

        void Update()
        {
            if (unit == null || !unit.aiControlled || unit.IsDead) return;
            tick -= Time.deltaTime;
            if (tick > 0f) return;
            tick = 0.35f;

            if (hasGoal)
            {
                if (Flat(unit.transform.position, goal) > 0.7f) { if (!unit.InAction) unit.Issue(Order.MoveTo(goal, false)); }
                else if (hideAtGoal && !hiddenAtGoal)
                {
                    hiddenAtGoal = true;
                    foreach (var r in unit.GetComponentsInChildren<Renderer>()) r.enabled = false; // kayığa bindi
                }
                return;
            }
            if (hiddenAtGoal) { hiddenAtGoal = false; foreach (var r in unit.GetComponentsInChildren<Renderer>()) r.enabled = true; }
            if (!following || leader == null || leader.IsDead) return;

            if (unit.Crouched != leader.Crouched) unit.ToggleCrouch();
            Vector3 lp = leader.transform.position;
            Vector3 target = lp - leader.transform.forward * 1.8f + leader.transform.right * 0.9f;
            var spot = HidingSpot.ConcealmentAt(lp);
            if (spot != null) target = spot.transform.position + (spot.transform.position - lp) * 0.3f; // aynı çuvala saklanır
            if (Flat(unit.transform.position, lp) > 30f) { unit.ClimbTo(target); return; } // takıldıysa yanına ışınlan
            if (Flat(unit.transform.position, target) > 1.2f && !unit.InAction) unit.Issue(Order.MoveTo(target, false));
        }

        public void SendTo(Vector3 p, bool hide) { hasGoal = true; goal = p; hideAtGoal = hide; tick = 0f; }
        public void ClearGoal() { hasGoal = false; tick = 0f; }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }
    }

    /// <summary>
    /// Açılış sinematiği "Üç Yüz" (gri kutu). Kamera çekimden çekime kayar, altyazılar ve isim kartları çıkar,
    /// son çekim kesintisiz olarak oyun kamerasının konumunda biter. Space / Enter / Esc ile geçilir.
    /// </summary>
    public class IntroSequence : MonoBehaviour
    {
        /// <summary>Çekim içinde bir figürün yürüyüşü (sinematik anlatı: figürler yer değiştirir, döner, oturur).</summary>
        [Serializable]
        public class ActorMove
        {
            public Transform actor;
            public Vector3 from, to;
            public float start, end = 2f;
            [Tooltip("Yürürken poz (boş: yürüyüş)")] public string poseDuring = "";
            [Tooltip("Varınca poz (boş: ayakta)")] public string poseAfter = "";
            public bool setYawAfter; public float yawAfter;
        }

        [Serializable]
        public class Shot
        {
            public Vector3 from, to, lookFrom, lookTo;
            public float duration = 4f;
            public bool black;
            [TextArea] public string caption;
            public string cardTitle, cardSub;
            public string[] speakers = new string[0];
            public string[] lines = new string[0];
            public Transform mover;
            public Vector3 moverFrom, moverTo;
            public ActorMove[] moves = new ActorMove[0];
            [Tooltip("Çekim başında gizlenecek / gösterilecek nesneler (ör. kayıktaki figürler iskeleye çıkınca)")]
            public GameObject[] hide = new GameObject[0], show = new GameObject[0];
            [Header("Kamera dili (v1.5)")]
            [Tooltip("Konuşmalarda otomatik çekim / karşı çekim (omuz üstü, yakın plan, ikili)")] public bool coverage = true;
            [Tooltip("Görüş açısı başı / sonu (küçük = tele, yakın; büyük = geniş)")] public float fovFrom = 30f, fovTo = 30f;
            [Tooltip("El kamerası salınımı (derece)")] public float handheld = 0.35f;
            [Tooltip("Kamera hareketli nesneyle (kayık) birlikte gider")] public bool followMover;
            [Tooltip("Bakış bu nesneyi izler")] public Transform track; public Vector3 trackOffset;
        }

        public Transform rig;
        public IsoCamera iso;
        public HUD hud;
        public PlayerController controller;
        public TutorialDirector director;
        public List<Shot> shots = new List<Shot>();
        [Header("Sinematik ışık (v1.5): sahne karanlıkta kaybolmasın")]
        [Tooltip("Sinematik boyunca ortam ışığı çarpanı")] public float ambientBoost = 2.2f;
        [Tooltip("Sadece sinematikte yanan set ışıkları")] public Light[] cinemaLights = new Light[0];
        [Tooltip("Sinematik bitince gizlenecek set nesneleri")] public GameObject[] hideOnFinish = new GameObject[0];

        public bool Playing { get; private set; }
        int index; float t;
        float shotDur; float[] lineStart = new float[0]; int lastLine = -1;
        Color savedAmbient; bool ambientSaved;
        Camera cam; float savedFov = 30f;
        CineCam.Kind cutKind; float cutSide = 1f; bool cutValid; int cutLine = -1;
        GUIStyle capSt, cardT, cardS, lineSt, hintSt, nameSt;

        void Start()
        {
            var gm = GameManager.Instance;
            if (shots.Count == 0 || rig == null || Flow.SkipIntro) { Playing = true; Finish(); return; }
            Playing = true;
            if (iso != null) iso.enabled = false;
            if (controller != null) controller.enabled = false;
            if (hud != null) hud.hidden = true;
            if (gm != null) gm.CinematicPause = true;
            Time.timeScale = 0f;
            savedAmbient = RenderSettings.ambientLight; ambientSaved = true;
            cam = rig.GetComponentInChildren<Camera>(); if (cam != null) savedFov = cam.fieldOfView;
            RenderSettings.ambientLight = savedAmbient * ambientBoost;
            foreach (var l in cinemaLights) if (l != null) l.enabled = true;
            BeginShot();
        }

        void BeginShot()
        {
            var s = shots[index];
            t = 0f; lastLine = -1; cutLine = -1;
            foreach (var g in s.hide) if (g != null) g.SetActive(false);
            foreach (var g in s.show) if (g != null) g.SetActive(true);
            // Replik süreleri: çekime eşit bölünür, seslendirme daha uzunsa uzar
            int n = s.lines.Length;
            lineStart = new float[n + 1];
            float per = n > 0 ? s.duration / n : 0f, acc = 0f;
            for (int i = 0; i < n; i++)
            {
                lineStart[i] = acc;
                string who = i < s.speakers.Length ? s.speakers[i] : "";
                var clip = VoiceOver.Enabled ? VoiceOver.Find(who, s.lines[i]) : null;
                acc += Mathf.Max(per, clip != null ? clip.length + 0.35f : 0f);
            }
            if (n > 0) lineStart[n] = acc;
            shotDur = Mathf.Max(s.duration, acc);
            ApplyShot(0f);
        }

        void Update()
        {
            if (!Playing) return;
            if (GameInput.Down(GKey.Escape)) { Finish(); return; }
            bool skip = GameInput.Down(GKey.Space) || GameInput.Down(GKey.Enter);
            t += Time.unscaledDeltaTime;
            var s = shots[index];
            if (skip)
            {
                // önce sıradaki repliğe, replik kalmadıysa sonraki çekime
                if (lastLine >= 0 && lastLine + 1 < s.lines.Length) t = lineStart[lastLine + 1];
                else t = shotDur;
            }
            ApplyShot(Mathf.Min(t, shotDur));
            if (t >= shotDur)
            {
                FinishMoves(s);
                index++;
                if (index >= shots.Count) { Finish(); return; }
                BeginShot();
            }
        }

        void ApplyShot(float time)
        {
            var s = shots[index];
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / Mathf.Max(0.01f, shotDur)));
            if (s.mover != null) s.mover.position = Vector3.Lerp(s.moverFrom, s.moverTo, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / shotDur)));
            foreach (var m in s.moves) ApplyMove(m, time);
            // replik değişti: seslendir ve konuşanı oynat
            if (s.lines.Length > 0)
            {
                int li = 0;
                for (int i = 0; i < s.lines.Length; i++) if (time >= lineStart[i]) li = i;
                if (li != lastLine)
                {
                    lastLine = li;
                    string who = li < s.speakers.Length ? s.speakers[li] : "";
                    float dur = lineStart[li + 1] - lineStart[li];
                    if (!string.IsNullOrEmpty(who))
                    {
                        float vo = VoiceOver.Play(who, s.lines[li], dur);
                        if (vo <= 0f) AudioManager.Instance?.Babble(who, s.lines[li].Length, false);
                    }
                    else VoiceOver.Stop();
                }
            }
            Vector3 pos = Vector3.Lerp(s.from, s.to, k);
            Vector3 look = Vector3.Lerp(s.lookFrom, s.lookTo, k);
            if (s.followMover && s.mover != null) { Vector3 dm = s.mover.position - s.moverFrom; pos += dm; look += dm; }
            if (s.track != null) look = s.track.position + s.trackOffset;
            float fov = Mathf.Lerp(s.fovFrom, s.fovTo, k);
            // Konuşma: konuşana kesme (çekim / karşı çekim), replik boyunca yavaş itme
            if (s.coverage && lastLine >= 0 && lastLine < s.lines.Length && Coverage(s, lastLine, pos, time, out var cp, out var cl, out var cf)) { pos = cp; look = cl; fov = cf; }
            rig.position = pos;
            Vector3 d = look - pos;
            if (d.sqrMagnitude > 0.001f) rig.rotation = Quaternion.LookRotation(d) * CineCam.Handheld(s.handheld, index * 3.1f);
            if (cam != null) cam.fieldOfView = fov;
        }

        bool Coverage(Shot s, int li, Vector3 basePos, float time, out Vector3 pos, out Vector3 look, out float fov)
        {
            pos = look = Vector3.zero; fov = 30f;
            string who = li < s.speakers.Length ? s.speakers[li] : "";
            var sp = Mannequin.FindActor(who);
            if (sp == null) return false;
            var ls = Mannequin.NearestOther(sp, 7f);
            if (cutLine != li)
            {
                cutLine = li;
                float side = CineCam.SideOf(sp, ls, s.from);
                cutValid = CineCam.Pick(sp, ls, li, side, out cutKind, out cutSide);
            }
            if (!cutValid) return false;
            CineCam.Frame(sp, ls, cutKind, cutSide, out pos, out look, out fov);
            float lp = Mathf.Clamp01((time - lineStart[li]) / Mathf.Max(0.1f, lineStart[li + 1] - lineStart[li]));
            pos = Vector3.Lerp(pos, pos + (look - pos).normalized * 0.35f, Mathf.SmoothStep(0f, 1f, lp)); // yavaş itme
            return true;
        }

        static void ApplyMove(ActorMove m, float time)
        {
            if (m == null || m.actor == null || time < m.start) return;
            var man = m.actor.GetComponentInChildren<Mannequin>();
            float k = Mathf.Clamp01((time - m.start) / Mathf.Max(0.01f, m.end - m.start));
            Vector3 p = Vector3.Lerp(m.from, m.to, k);
            Vector3 dir = m.to - m.from; dir.y = 0f;
            if (k < 1f)
            {
                m.actor.position = p;
                if (dir.sqrMagnitude > 0.01f) m.actor.rotation = Quaternion.Slerp(m.actor.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
                if (man != null) man.fixedPose = m.poseDuring;
            }
            else ArriveMove(m, man);
        }

        static void ArriveMove(ActorMove m, Mannequin man)
        {
            m.actor.position = m.to;
            if (m.setYawAfter) m.actor.rotation = Quaternion.Euler(0f, m.yawAfter, 0f);
            if (man != null) man.fixedPose = m.poseAfter;
        }

        static void FinishMoves(Shot s)
        {
            foreach (var m in s.moves) if (m != null && m.actor != null) ArriveMove(m, m.actor.GetComponentInChildren<Mannequin>());
        }

        void Finish()
        {
            if (!Playing && director != null && director.Begun) return;
            Playing = false;
            VoiceOver.Stop();
            if (ambientSaved) { RenderSettings.ambientLight = savedAmbient; ambientSaved = false; }
            if (cam != null) cam.fieldOfView = savedFov;
            foreach (var l in cinemaLights) if (l != null) l.enabled = false;
            // Esc ile geçildiyse kalan çekimlerin gizle/göster adımlarını uygula (oyuncular görünür kalsın)
            for (int i = Mathf.Max(0, index + 1); i < shots.Count; i++)
            {
                foreach (var g in shots[i].hide) if (g != null) g.SetActive(false);
                foreach (var g in shots[i].show) if (g != null) g.SetActive(true);
                FinishMoves(shots[i]);
            }
            if (index < shots.Count) FinishMoves(shots[index]);
            foreach (var g in hideOnFinish) if (g != null) g.SetActive(false);
            var gm = GameManager.Instance;
            if (gm != null) gm.CinematicPause = false;
            Time.timeScale = 1f;
            if (iso != null) iso.enabled = true;
            if (controller != null) controller.enabled = true;
            if (hud != null) hud.hidden = false;
            if (director != null) director.Begin();
            if (!Flow.SkipIntro) Flow.RequestAutosave(1.5f); // bölüm başı otomatik kaydı
            enabled = false;
        }

        void OnGUI()
        {
            if (!Playing) return;
            float sc = Mathf.Clamp(Screen.height / 1080f, 0.55f, 2.5f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1f));
            float W = Screen.width / sc, H = Screen.height / sc;
            if (capSt == null)
            {
                capSt = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter, wordWrap = true, normal = { textColor = new Color(0.93f, 0.87f, 0.78f) } };
                cardT = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.95f, 0.72f, 0.29f) } };
                cardS = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Italic, normal = { textColor = new Color(0.93f, 0.87f, 0.78f) } };
                lineSt = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.UpperCenter, wordWrap = true, richText = true, normal = { textColor = new Color(0.95f, 0.92f, 0.86f) } };
                nameSt = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.95f, 0.72f, 0.29f) } };
                hintSt = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleRight, normal = { textColor = new Color(1f, 1f, 1f, 0.5f) } };
            }
            lineSt.fontSize = Mathf.RoundToInt(18f * GameSettings.SubtitleScale); nameSt.fontSize = Mathf.RoundToInt(15f * GameSettings.SubtitleScale);
            var s = shots[index];
            Color prev = GUI.color;
            float bar = H * 0.11f;
            GUI.color = Color.black;
            if (s.black) GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
            else { GUI.DrawTexture(new Rect(0, 0, W, bar), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(0, H - bar, W, bar), Texture2D.whiteTexture); }
            // çekim geçişlerinde kısa karartma
            float edge = Mathf.Min(Mathf.Clamp01(t / 0.45f), Mathf.Clamp01((shotDur - t) / 0.35f));
            if (!s.black && edge < 1f) { GUI.color = new Color(0f, 0f, 0f, 1f - edge); GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture); }
            GUI.color = prev;

            float fadeIn = Mathf.Clamp01(t / 0.6f), fadeOut = Mathf.Clamp01((shotDur - t) / 0.5f);
            float a = Mathf.Min(fadeIn, fadeOut);
            GUI.color = new Color(1f, 1f, 1f, a);
            if (!string.IsNullOrEmpty(s.caption))
            {
                Rect r = s.black ? new Rect(W * 0.15f, H * 0.42f, W * 0.7f, 80f) : new Rect(W * 0.1f, 14f, W * 0.8f, bar - 20f);
                GUI.Label(r, s.caption, s.black ? new GUIStyle(capSt) { fontSize = 26 } : capSt);
            }
            if (s.lines.Length > 0 && lastLine >= 0)
            {
                int li = lastLine;
                float la = Mathf.Clamp01((t - lineStart[li]) / 0.25f) * fadeOut;
                GUI.color = new Color(1f, 1f, 1f, la);
                string who = li < s.speakers.Length ? s.speakers[li] : "";
                if (who != "") GUI.Label(new Rect(W * 0.15f, H - bar + 6f, W * 0.7f, 22f), who, nameSt);
                string text = who == "" ? "<i>" + s.lines[li] + "</i>" : s.lines[li];
                GUI.Label(new Rect(W * 0.12f, H - bar + (who != "" ? 28f : 18f), W * 0.76f, bar - 30f), text, lineSt);
            }
            if (!string.IsNullOrEmpty(s.cardTitle) && t > shotDur * 0.35f)
            {
                float ca = Mathf.Clamp01((t - shotDur * 0.35f) / 0.4f) * fadeOut;
                GUI.color = new Color(1f, 1f, 1f, ca);
                GUI.Label(new Rect(W * 0.07f, H * 0.55f, W * 0.6f, 44f), s.cardTitle, cardT);
                GUI.Label(new Rect(W * 0.07f, H * 0.55f + 44f, W * 0.6f, 30f), s.cardSub, cardS);
            }
            GUI.color = prev;
            GUI.Label(new Rect(W - 380f, H - 22f, 360f, 18f), "Space: devam · Esc: sinematiği geç", hintSt);
        }
    }

    /// <summary>
    /// Prolog öğreticisi: 9 bölüm (13-ogretici-tasarimi.md §3). Her bölümün girişte otomatik kaydı, fısıltıları, kartları,
    /// başarı koşulu ve kademeli yardımı var. Fark edilmek oyunu bitirmez: bölüm başındaki otomatik kayda dönülür.
    /// </summary>
    public class TutorialDirector : MonoBehaviour
    {
        public PlayerUnit haldun, selim;
        public CompanionAI companion;
        public ClosingSequence closing;
        public PlayerController controller;
        public Vector3 boatPoint;
        public Vector3 exitCenter;
        public float exitRadius = 2.2f;

        public bool Begun { get; private set; }
        public int Step => step;
        int step = 0;
        float stepTime, stepRealStart, failTimer = -1f;
        int fails, helpLevel;
        bool crouchedOnce, finished;
        string snapshot;

        struct Pending { public float at; public string who; public string text; public bool whisper; }
        readonly List<Pending> pending = new List<Pending>();

        static readonly Color HasanC = new Color(0.8f, 0.72f, 0.55f);
        static readonly Color SelimC = new Color(0.95f, 0.8f, 0.3f);
        static readonly Color HaldunC = new Color(0.88f, 0.48f, 0.22f);

        public static readonly string[] Objectives =
        {
            "",
            "Kulübeden çık: sandık sırasına kadar yürü ve bir kez çömel (C).",
            "Fenerli bekçinin önünden fark edilmeden geç. Çizgili bölgede çömel, fenerin ışığından uzak dur.",
            "Kaydet (F5 / K). Her riskli hamleden önce.",
            "Geçidi tutan muhafızı naranla (D) yerinden ayır ve geçitten geç.",
            "Sırtı dönük askeri etkisiz hâle getir: A Kanca (öldürür) ya da S Kapış (bayıltır).",
            "Cesedi sakla: çuvala ya da suya bırak. Devriye yaklaşıyor!",
            "Devriyeyi aş. Vinçteki yükü üstüne bırakabilirsin.",
            "İki muhafız birbirini görüyor. Selim'in sapanıyla birini sersemlet, ötekini Haldun alsın: Space ile plan, Enter ile uygula.",
            "Son sandık kayıkta. Kayığa ulaş.",
        };

        PlayerController Ctrl => controller != null ? controller : FindFirstObjectByType<PlayerController>();
        Enemy G(string id) => GameManager.Instance.FindEnemy(id);

        public void Begin()
        {
            if (Begun) return;
            Begun = true;
            var gm = GameManager.Instance;
            gm.SuppressEndScreen = true;
            Enter(1, false);
        }

        void Update()
        {
            if (!Begun || finished || PauseMenu.Open) return;
            var gm = GameManager.Instance;
            if (gm == null) return;
            InfoCards.Tick(gm.PlanMode || gm.GameOver); // prologda kartları bu yönetici ilerletir
            float now = Time.unscaledTime;
            for (int i = pending.Count - 1; i >= 0; i--)
                if (now >= pending[i].at) { var p = pending[i]; pending.RemoveAt(i); Barks.Script(p.who, ColorOf(p.who), p.text, p.whisper); }

            // Oyuncu F9 ile başka bir adımın kaydını yüklediyse senaryo o adıma geçer.
            if (gm.ScriptStep > 0 && gm.ScriptStep != step && failTimer < 0f) Enter(gm.ScriptStep, true);

            // Yumuşak başarısızlık: alarm ya da düşme → bölüm başına dön
            if ((gm.AlarmActive || gm.GameOver) && step >= 2)
            {
                if (failTimer < 0f)
                {
                    failTimer = 2.5f;
                    Say("Selim", gm.GameOver ? "Abi! ABİ!" : step == 8 ? "Aynı anda dedim abi!" : "Abi gördüler! Geri çekil!", false);
                    gm.Push("Fark edildin. Bölümün başına dönülüyor...", ToastKind.Alarm);
                }
                failTimer -= Time.unscaledDeltaTime;
                if (failTimer <= 0f)
                {
                    failTimer = -1f;
                    fails++;
                    gm.LoadSnapshot(snapshot);
                    Ctrl?.Planned.Clear();
                    FailHelp();
                }
                return;
            }

            stepTime += Time.deltaTime;
            if (haldun != null && haldun.Crouched) crouchedOnce = true;
            UpdateCards();
            if (Done()) { Enter(step + 1, false); return; }
            if (helpLevel == 0 && stepTime > 40f) { helpLevel = 1; Help1(); }
            else if (helpLevel == 1 && stepTime > 80f) { helpLevel = 2; Help2(); }
        }

        // ---------------- Adımlar ----------------
        void Enter(int n, bool fromLoad)
        {
            var gm = GameManager.Instance;
            if (n > 9) { Finish(); return; }
            step = n; gm.ScriptStep = n;
            stepTime = 0f; helpLevel = 0; stepRealStart = Time.realtimeSinceStartup;
            if (!fromLoad) fails = 0;
            gm.objectiveText = Objectives[n];
            pending.Clear();

            // Kalıcı etkisi olan kurulumlar anlık görüntüden ÖNCE yapılır (yüklenince tekrar etmesin diye kayda girsinler).
            if (!fromLoad)
            {
                switch (n)
                {
                    case 6: { var g4 = G("g4"); if (g4 != null) g4.SetWait(20f); break; } // devriye ~30 sn sonra gelir
                    case 8:
                        if (selim != null) { selim.aiControlled = false; selim.selectable = true; }
                        if (companion != null) companion.following = false;
                        break;
                    case 9:
                        if (selim != null) { selim.aiControlled = true; selim.selectable = false; }
                        if (companion != null) { companion.following = false; companion.SendTo(boatPoint, true); }
                        if (Ctrl != null && haldun != null) Ctrl.Select(haldun, false);
                        break;
                }
                snapshot = SaveSystem.Capture(gm);
            }
            else snapshot = SaveSystem.Capture(gm);

            if (fromLoad) ApplyStepFlags(n);

            switch (n)
            {
                case 1:
                    Say("Hasan", "Yüzbaşım, sandıklar hazır. Ama yolda iki asker var.", false, 0.5f);
                    Say("Hasan", "Yorgo'nun kayığı iskelenin ucunda. Beşe kadar bitmeli.", false, 4.5f);
                    InfoCards.Show("p_hareket");
                    break;
                case 2:
                    Say("Selim", "Abi, şu bekçi... Çizgili yerde eğilirsen görmez.", true, 0.3f);
                    Say("Selim", "Fenerin ışığına da girme. Işıkta eğilmek kurtarmaz.", true, 4f);
                    InfoCards.Show("koni");
                    break;
                case 3:
                    Say("Selim", "Abi, Hasan Ağabey hep der: her işe başlamadan derin bir nefes.", true, 0.3f);
                    InfoCards.Show("kayit");
                    break;
                case 4:
                    Say("Selim", "Geçitte biri var. Abi, bir bağır da şu tarafa baksın.", true, 0.3f);
                    InfoCards.Show("nara");
                    break;
                case 5:
                    Say("Selim", "Sırtı bize dönük. Sigara içiyor.", true, 0.3f);
                    Say("Selim", "Hasan Ağabey derdi ki öldürmek zorunda değilsin. Uyutmak da bir yoldur.", true, 3.5f);
                    InfoCards.Show("kanca");
                    break;
                case 6:
                    Say("Selim", "Abi, onu orada bırakırsan görürler! Devriye geliyor!", true, 0.3f);
                    InfoCards.Show("ceset");
                    break;
                case 7:
                    Say("Selim", "Abi... o vincin halatı biraz çürük duruyor, değil mi?", true, 0.5f);
                    InfoCards.Show("kaza");
                    break;
                case 8:
                    Say("Selim", "Abi, ben şunu sapanla oyalarım, sen ötekini al. Aynı anda!", true, 0.3f);
                    InfoCards.Show("plan");
                    InfoCards.Show("sapan");
                    break;
                case 9:
                    Say("Haldun", "Kayığa bin, Selim. Yorgo'yla git.", true, 0.3f);
                    Say("Selim", "Ama abi, ben de...", true, 2.6f);
                    Say("Haldun", "Bin dedim.", true, 4.8f);
                    break;
            }
            if (!fromLoad && n > 1) gm.Push("Otomatik kayıt · Bölüm " + n + "/9", ToastKind.Info);
        }

        /// <summary>Kayıttan yüklenince adımın bayraklarını (Selim'in kontrolü) yeniden kur.</summary>
        void ApplyStepFlags(int n)
        {
            if (selim == null || companion == null) return;
            if (n < 8) { selim.aiControlled = true; selim.selectable = false; companion.following = true; companion.ClearGoal(); }
            else if (n == 8) { selim.aiControlled = false; selim.selectable = true; companion.following = false; companion.ClearGoal(); }
            else { selim.aiControlled = true; selim.selectable = false; companion.following = false; companion.SendTo(boatPoint, true); }
        }

        bool Done()
        {
            var gm = GameManager.Instance;
            float x = haldun != null ? haldun.transform.position.x : -999f;
            switch (step)
            {
                case 1: return x > -35f && crouchedOnce;
                case 2: return x > -19f;
                case 3: return gm.LastSaveRealtime > stepRealStart || stepTime > 60f || x > -12f;
                case 4: { var g2 = G("g2"); return x > -4f || (g2 != null && g2.IsDown); }
                case 5: { var g3 = G("g3"); return g3 != null && g3.IsDown; }
                case 6: { var g3 = G("g3"); return g3 != null && g3.CarriedBy == null && (g3.Hidden || g3.Sunk); }
                case 7: { var g4 = G("g4"); return (g4 != null && g4.IsDown) || x > 22f; }
                case 8: { var a = G("g5"); var b = G("g6"); return a != null && b != null && a.IsDown && b.IsDown; }
                case 9:
                {
                    if (haldun == null) return false;
                    Vector3 d = haldun.transform.position - exitCenter; d.y = 0f;
                    return d.magnitude <= exitRadius;
                }
            }
            return false;
        }

        void UpdateCards()
        {
            var gm = GameManager.Instance;
            foreach (var e in gm.Enemies) if (e != null && e.IsDetectingPlayer) { InfoCards.Show("fark"); break; }
            if (haldun != null && Lamp.IsLitAt(haldun.transform.position)) InfoCards.Show("fener");
            foreach (var e in gm.Enemies)
            {
                if (e == null || !e.IsDown || e.Sunk) continue;
                if (e.IsUnconscious && !e.Tied) { InfoCards.Show("bagla"); InfoCards.Show("ayilma"); }
            }
            var c = Ctrl;
            if (c != null && c.HoverEnemy != null && c.TargetingAbility >= 0 && c.Selected != null && c.TargetingAbility < c.Selected.abilities.Count)
            {
                var k = c.Selected.abilities[c.TargetingAbility].kind;
                if (k == AbilityKind.MeleeLethal || k == AbilityKind.MeleeKnockout) InfoCards.Show("baglam");
            }
            if (step == 4 && stepTime > 6f) InfoCards.Show("ses");
            if (step >= 4 && haldun != null && haldun.Crouched && HidingSpot.IsInsideConcealment(haldun.transform.position)) InfoCards.Show("pusu");
        }

        void Help1()
        {
            switch (step)
            {
                case 1: Say("Hasan", "Yüzbaşım, sandıklar beklemez. Sandık sırasına yürü, bir de çömel.", false); break;
                case 2: Say("Selim", "Uzaktan geç abi, suyun kenarından, eğilerek.", true); break;
                case 3: Say("Selim", "Abi, F5. Sonra pişman olmayalım.", true); break;
                case 4: Say("Selim", "Önce şu çuvallara saklan, sonra bağır. Gelince yanından geçersin.", true); break;
                case 5: Say("Selim", "Arkasından yaklaş abi, çömelerek. Sonra A ya da S.", true); break;
                case 6: Say("Selim", "Çuvallar şurada abi! Ya da suya at. Tıkla, al, E ile bırak.", true); break;
                case 7: Say("Selim", "Kolu çek abi, tam altına gelince.", true); break;
                case 8: Say("Selim", "Abi, Space'e bas, bana sapanı söyle, sen de ötekine git. Sonra Enter!", true); break;
                case 9: Say("Haldun", "(Kayığın başındaki nöbetçi... Arkasından dolanmalıyım.)", true); break;
            }
        }

        void Help2()
        {
            switch (step)
            {
                case 1: InfoCards.ForceShow("p_hareket"); break;
                case 2: InfoCards.ForceShow("koni"); VisionCone.ShowAll = true; GameManager.Instance.Push("Bütün koniler açıldı (V ile kapatabilirsin).", ToastKind.Info); break;
                case 4: InfoCards.ForceShow("nara"); break;
                case 5: InfoCards.ForceShow("kanca"); break;
                case 6: InfoCards.ForceShow("ceset"); break;
                case 7: InfoCards.ForceShow("kaza"); break;
                case 8: InfoCards.ForceShow("plan"); InfoCards.ForceShow("sapan"); break;
            }
        }

        void FailHelp()
        {
            stepTime = 0f; helpLevel = 0;
            if (step == 2 && fails >= 2) Say("Selim", "Ona fazla yaklaştın abi. Uzaktan, eğilerek.", true, 0.5f);
            if (step == 6) Say("Hasan", "(Görmüşlerdi... Bu sefer cesedi saklamalıyım.)", true, 0.5f);
            if (fails >= 3) { Help2(); }
        }

        void Finish()
        {
            if (finished) return;
            finished = true;
            if (closing != null) closing.Play();
            else GameManager.Instance.FinishScripted();
        }

        void Say(string who, string text, bool whisper, float delay = 0f)
        {
            pending.Add(new Pending { at = Time.unscaledTime + delay, who = who, text = text, whisper = whisper });
        }

        static Color ColorOf(string who) => who == "Hasan" ? HasanC : who == "Selim" ? SelimC : HaldunC;
    }

    /// <summary>Kapanış "16 Mart" (gri kutu): rıhtımın üstünde dönen kamera, slaytlar, siyah ekran, oyunun adı.</summary>
    public class ClosingSequence : MonoBehaviour
    {
        [Serializable]
        public class Slide
        {
            public string speaker;
            [TextArea] public string text;
            public float duration = 4f;
            public bool black;
        }

        public Transform rig;
        public IsoCamera iso;
        public HUD hud;
        public PlayerController controller;
        public Vector3 orbitCenter;
        public float orbitRadius = 34f, orbitHeight = 20f;
        public List<Slide> slides = new List<Slide>();
        [Tooltip("Slaytlar bitince standart görev sonu ekranına (istatistik, rozetler) dön")]
        public bool returnToHud = false;

        bool playing, done;
        int index; float t, angle;
        int voicedIndex = -1; float slideDur = 4f;
        GUIStyle txt, who, title, sub;

        public void Play()
        {
            var gm = GameManager.Instance;
            gm.FinishScripted();
            gm.CinematicPause = true;
            if (iso != null) iso.enabled = false;
            if (controller != null) controller.enabled = false;
            if (hud != null) hud.hidden = true;
            playing = true; index = 0; t = 0f; angle = 0f;
        }

        void Update()
        {
            if (!playing) return;
            angle += Time.unscaledDeltaTime * 6f;
            Vector3 off = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, orbitHeight, -orbitRadius);
            if (rig != null) { rig.position = orbitCenter + off; rig.rotation = Quaternion.LookRotation(orbitCenter - rig.position); }
            if (done)
            {
                if (GameInput.Down(GKey.R)) GameManager.Instance.Restart();
                return;
            }
            t += Time.unscaledDeltaTime;
            if (index < slides.Count && index != voicedIndex)
            {
                voicedIndex = index; slideDur = slides[index].duration;
                var sl = slides[index];
                if (!string.IsNullOrEmpty(sl.speaker)) { float vo = VoiceOver.Play(sl.speaker, sl.text, sl.duration); if (vo > 0f) slideDur = Mathf.Max(sl.duration, vo + 0.5f); }
                else VoiceOver.Stop();
            }
            if (GameInput.Down(GKey.Space) || GameInput.Down(GKey.Enter)) t = 999f;
            if (index < slides.Count && t >= slideDur) { index++; t = 0f; }
            if (index >= slides.Count)
            {
                done = true;
                if (returnToHud)
                {
                    playing = false;
                    var gm = GameManager.Instance;
                    gm.SuppressEndScreen = false;
                    if (hud != null) hud.hidden = false;
                    if (controller != null) controller.enabled = true;
                    if (iso != null) iso.enabled = true;
                }
            }
        }

        void OnGUI()
        {
            if (!playing) return;
            float sc = Mathf.Clamp(Screen.height / 1080f, 0.55f, 2.5f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1f));
            float W = Screen.width / sc, H = Screen.height / sc;
            if (txt == null)
            {
                txt = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter, wordWrap = true, normal = { textColor = new Color(0.93f, 0.87f, 0.78f) } };
                who = new GUIStyle(txt) { fontSize = 18, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.95f, 0.72f, 0.29f) } };
                title = new GUIStyle(txt) { fontSize = 44, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.95f, 0.72f, 0.29f) } };
                sub = new GUIStyle(txt) { fontSize = 16 };
            }
            Color prev = GUI.color;
            float bar = H * 0.11f;
            GUI.color = Color.black;
            bool black = done || (index < slides.Count && slides[index].black);
            if (black) GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
            else { GUI.DrawTexture(new Rect(0, 0, W, bar), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(0, H - bar, W, bar), Texture2D.whiteTexture); }
            GUI.color = prev;
            if (done)
            {
                var gm = GameManager.Instance;
                GUI.Label(new Rect(0, H * 0.32f, W, 70f), "İSTANBUL GÖLGELERİ", title);
                GUI.Label(new Rect(0, H * 0.32f + 76f, W, 30f), "Prolog tamamlandı · \"16 Mart\"", txt);
                int m = Mathf.FloorToInt(gm.PlayTime / 60f), s = Mathf.FloorToInt(gm.PlayTime % 60f);
                GUI.Label(new Rect(0, H * 0.32f + 130f, W, 24f), "Süre: " + m + ":" + s.ToString("00") + "   ·   Alarm: " + gm.AlarmCount + "   ·   Etkisiz: " + gm.TakedownCount, sub);
                GUI.Label(new Rect(0, H * 0.32f + 170f, W, 24f), "Sırada: Chapter 1 \"Galata'nın Gecesi\"", sub);
                float bw = 190f, bx = W * 0.5f - (bw * 3f + 20f) * 0.5f, by = H * 0.32f + 220f;
                if (UIKit.BoxButton(new Rect(bx, by, bw, 36f), "Chapter 1'e geç", true, Flow.InBuild("Ch1_Galata"))) Flow.ContinueFromCurrent();
                if (UIKit.BoxButton(new Rect(bx + bw + 10f, by, bw, 36f), "Prologu tekrar oyna")) gm.Restart();
                if (UIKit.BoxButton(new Rect(bx + (bw + 10f) * 2f, by, bw, 36f), "Ana menü")) Flow.ToMenu();
                return;
            }
            var sl = slides[index];
            float a = Mathf.Min(Mathf.Clamp01(t / 0.6f), Mathf.Clamp01((slideDur - t) / 0.5f));
            GUI.color = new Color(1f, 1f, 1f, a);
            if (sl.black)
                GUI.Label(new Rect(W * 0.15f, H * 0.4f, W * 0.7f, 120f), sl.text, new GUIStyle(txt) { fontSize = 26 });
            else
            {
                if (!string.IsNullOrEmpty(sl.speaker)) GUI.Label(new Rect(W * 0.1f, H - bar - 70f, W * 0.8f, 26f), sl.speaker, who);
                GUI.Label(new Rect(W * 0.1f, H - bar - 44f, W * 0.8f, 40f + bar), sl.text, txt);
            }
            GUI.color = prev;
        }
    }
}
