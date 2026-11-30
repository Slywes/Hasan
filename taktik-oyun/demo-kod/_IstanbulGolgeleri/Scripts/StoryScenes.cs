using System;
using System.Collections.Generic;
using UnityEngine;

namespace IstanbulGolgeleri
{
    [Serializable]
    public class StoryLine
    {
        public string speaker;
        [TextArea] public string text;
        public float duration = 3.5f;
        public StoryLine() { }
        public StoryLine(string speaker, string text, float duration = 3.5f) { this.speaker = speaker; this.text = text; this.duration = duration; }
    }

    /// <summary>
    /// Oyun içi sahne oynatıcı (v1.4): zaman durur, kamera konuşulan yere yaklaşır, siyah şeritler, replikler sırayla.
    /// Space / Enter: sonraki replik · Esc: sahneyi geç. Bitince kamera yumuşakça oyun açısına döner.
    /// Oynanan sahneler kayda girer: yükleyince tekrar oynamaz.
    /// </summary>
    public class ScenePlayer : MonoBehaviour
    {
        public static ScenePlayer Instance { get; private set; }
        public bool Playing { get; private set; }

        List<StoryLine> lines;
        int index; float t, curDur = 3.5f;
        Vector3 focus; float closeDist, closePitch;
        Vector3 fromPos; Quaternion fromRot;
        IsoCamera iso; PlayerController ctrl; HUD hud;
        int phase; // 0 yaklaş, 1 konuş, 2 dön
        float phaseT;
        GUIStyle nameSt, textSt, hintSt;
        Action onDone;
        // v1.5 çekim dili: konuşana kesme
        bool cutValid; CineCam.Kind cutKind; float cutSide = 1f; Mannequin cutSpeaker, cutListener;

        static readonly Dictionary<string, Color> colors = new Dictionary<string, Color>
        {
            ["Haldun"] = new Color(0.88f, 0.48f, 0.22f), ["Leyla"] = new Color(0.7f, 0.42f, 0.85f), ["Hilmi"] = new Color(0.25f, 0.72f, 0.66f),
            ["Selim"] = new Color(0.95f, 0.8f, 0.3f), ["Hasan"] = new Color(0.8f, 0.72f, 0.55f), ["Nuri Baba"] = new Color(0.75f, 0.68f, 0.5f),
        };

        void Awake() { Instance = this; }

        public void Play(string id, List<StoryLine> sceneLines, Vector3 focusPoint, float distance = 10f, float pitch = 38f, Action done = null)
        {
            var gm = GameManager.Instance;
            if (Playing || gm == null || gm.PlayedScenes.Contains(id)) return;
            gm.PlayedScenes.Add(id);
            iso = FindFirstObjectByType<IsoCamera>(); ctrl = FindFirstObjectByType<PlayerController>(); hud = FindFirstObjectByType<HUD>();
            if (iso == null) return;
            lines = sceneLines; index = 0; t = 0f; focus = focusPoint; closeDist = distance; closePitch = pitch; onDone = done;
            fromPos = iso.transform.position; fromRot = iso.transform.rotation;
            Playing = true; phase = 0; phaseT = 0f;
            if (gm.PlanMode) gm.SetPlanMode(false);
            gm.CinematicPause = true; Time.timeScale = 0f;
            iso.enabled = false;
            if (ctrl != null) { ctrl.Planned.Clear(); ctrl.enabled = false; }
            if (hud != null) hud.hidden = true;
        }

        void Update()
        {
            if (!Playing) return;
            float dt = Time.unscaledDeltaTime;
            phaseT += dt;
            Quaternion closeRot = Quaternion.Euler(closePitch, iso.yaw + 18f, 0f);
            Vector3 closePos = focus + Vector3.up * 1.2f - closeRot * Vector3.forward * closeDist;
            if (phase == 0)
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(phaseT / 0.9f));
                iso.transform.position = Vector3.Lerp(fromPos, closePos, k);
                iso.transform.rotation = Quaternion.Slerp(fromRot, closeRot, k);
                if (phaseT >= 0.9f) { phase = 1; phaseT = 0f; t = 0f; Babble(); }
                return;
            }
            if (phase == 1)
            {
                t += dt;
                if (cutValid && cutSpeaker != null)
                {
                    CineCam.Frame(cutSpeaker, cutListener, cutKind, cutSide, out var cp, out var cl, out var cf);
                    float lp = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.5f, curDur)));
                    cp = Vector3.Lerp(cp, cp + (cl - cp).normalized * 0.3f, lp);
                    iso.transform.position = cp;
                    iso.transform.rotation = Quaternion.LookRotation(cl - cp) * CineCam.Handheld(0.3f, index);
                    if (iso.cam != null) iso.cam.fieldOfView = cf;
                }
                else
                {
                    iso.transform.position = Vector3.Lerp(iso.transform.position, closePos + new Vector3(Mathf.Sin(Time.unscaledTime * 0.3f), 0f, 0f) * 0.4f, 1f - Mathf.Exp(-1.5f * dt));
                    iso.transform.rotation = Quaternion.Slerp(iso.transform.rotation, closeRot, 1f - Mathf.Exp(-4f * dt));
                    if (iso.cam != null) iso.cam.fieldOfView = Mathf.Lerp(iso.cam.fieldOfView, iso.fieldOfView, 1f - Mathf.Exp(-4f * dt));
                }
                bool next = GameInput.Down(GKey.Space) || GameInput.Down(GKey.Enter) || GameInput.LeftDown;
                if (GameInput.Down(GKey.Escape)) { index = lines.Count; }
                else if (next || t >= curDur) { index++; t = 0f; if (index < lines.Count) Babble(); }
                if (index >= lines.Count) { phase = 2; phaseT = 0f; fromPos = iso.transform.position; fromRot = iso.transform.rotation; }
                return;
            }
            // dönüş
            iso.GetPose(out var backPos, out var backRot);
            float kb = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(phaseT / 0.8f));
            iso.transform.position = Vector3.Lerp(fromPos, backPos, kb);
            iso.transform.rotation = Quaternion.Slerp(fromRot, backRot, kb);
            if (iso.cam != null) iso.cam.fieldOfView = Mathf.Lerp(iso.cam.fieldOfView, iso.fieldOfView, kb);
            if (phaseT >= 0.8f) Finish();
        }

        void Babble()
        {
            if (lines == null || index >= lines.Count) return;
            var l = lines[index];
            curDur = l.duration;
            ChooseCut(l.speaker);
            if (string.IsNullOrEmpty(l.speaker)) { VoiceOver.Stop(); return; }
            float vo = VoiceOver.Play(l.speaker, l.text, l.duration);
            if (vo > 0f) curDur = Mathf.Max(l.duration, vo + 0.45f);
            else AudioManager.Instance?.Babble(l.speaker, l.text.Length, false);
        }

        /// <summary>Konuşan sahnede yakınsa ona kes (omuz üstü / yakın plan / ikili). Anlatıcı satırlarında genel çekim.</summary>
        void ChooseCut(string speaker)
        {
            cutValid = false; cutSpeaker = null;
            if (string.IsNullOrEmpty(speaker)) return;
            var sp = Mannequin.FindActor(speaker);
            if (sp == null || Flat(sp.transform.position, focus) > 12f) return;
            var ls = Mannequin.NearestOther(sp, 6f);
            Quaternion closeRot = Quaternion.Euler(closePitch, iso.yaw + 18f, 0f);
            Vector3 refPos = focus + Vector3.up * 1.2f - closeRot * Vector3.forward * closeDist; // 180° kuralı: açılış çekiminin tarafı
            float side = CineCam.SideOf(sp, ls, refPos);
            if (CineCam.Pick(sp, ls, index, side, out cutKind, out cutSide)) { cutValid = true; cutSpeaker = sp; cutListener = ls; }
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        void Finish()
        {
            Playing = false;
            VoiceOver.Stop();
            if (iso.cam != null) iso.cam.fieldOfView = iso.fieldOfView;
            var gm = GameManager.Instance;
            gm.CinematicPause = false;
            Time.timeScale = 1f;
            iso.enabled = true;
            if (ctrl != null) ctrl.enabled = true;
            if (hud != null) hud.hidden = false;
            onDone?.Invoke();
        }

        void OnGUI()
        {
            if (!Playing || phase == 2 || lines == null) return;
            float sc = Mathf.Clamp(Screen.height / 1080f, 0.55f, 2.5f);
            Matrix4x4 oldM = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1f));
            float W = Screen.width / sc, H = Screen.height / sc;
            if (nameSt == null)
            {
                nameSt = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                textSt = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.UpperCenter, wordWrap = true, normal = { textColor = new Color(0.93f, 0.89f, 0.82f) } };
                hintSt = new GUIStyle(GUI.skin.label) { fontSize = 11, alignment = TextAnchor.MiddleRight, normal = { textColor = new Color(1f, 1f, 1f, 0.45f) } };
            }
            nameSt.fontSize = Mathf.RoundToInt(16f * GameSettings.SubtitleScale); textSt.fontSize = Mathf.RoundToInt(18f * GameSettings.SubtitleScale);
            float bar = H * 0.12f * Mathf.Clamp01(phase == 0 ? phaseT / 0.5f : 1f);
            Color prev = GUI.color;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, W, bar), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, H - bar, W, bar), Texture2D.whiteTexture);
            GUI.color = prev;
            if (phase != 1 || index >= lines.Count) { GUI.matrix = oldM; return; }
            var l = lines[index];
            float a = Mathf.Clamp01(t / 0.3f);
            GUI.color = new Color(1f, 1f, 1f, a);
            bool narration = string.IsNullOrEmpty(l.speaker);
            if (!narration)
            {
                Color c; if (!colors.TryGetValue(l.speaker, out c)) c = new Color(0.75f, 0.78f, 0.65f);
                GUI.Label(new Rect(W * 0.15f, H - bar - 70f, W * 0.7f, 22f), l.speaker, new GUIStyle(nameSt) { normal = { textColor = c } });
            }
            GUI.Label(new Rect(W * 0.15f, H - bar - 46f, W * 0.7f, 70f), narration ? "<i>" + l.text + "</i>" : l.text, new GUIStyle(textSt) { richText = true, fontStyle = narration ? FontStyle.Italic : FontStyle.Normal });
            GUI.color = prev;
            GUI.Label(new Rect(W - 330f, H - 24f, 310f, 18f), "Space: devam · Esc: geç", hintSt);
            GUI.matrix = oldM;
        }
    }

    /// <summary>
    /// Kulak misafiri: iki muhafız kendi aralarında konuşur. Bir karakter yakınındaysa ve kimse seni fark etmek üzere değilse
    /// konuşmayı duyarsın (oyun durmaz). Hikâye ve ipucu taşır. Muhafızlardan biri görevinden ayrılırsa konuşma kesilir.
    /// </summary>
    public class Eavesdrop : MonoBehaviour
    {
        public string sceneId = "kulak";
        public string guardA, guardB;
        public float radius = 10f;
        public List<StoryLine> lines = new List<StoryLine>();
        int index = -1; float next;
        bool done;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || done || gm.CinematicPause) return;
            if (gm.PlayedScenes.Contains(sceneId)) { done = true; return; }
            var a = gm.FindEnemy(guardA); var b = gm.FindEnemy(guardB);
            if (a == null || b == null) return;
            bool ok = !a.IsDown && !b.IsDown && !a.InCombat && !b.InCombat && a.State == EnemyState.Routine && b.State == EnemyState.Routine && a.EngagedBy == null && b.EngagedBy == null;
            if (!ok) { if (index >= 0) { index = -1; } return; }
            Vector3 mid = (a.transform.position + b.transform.position) * 0.5f;
            bool near = false;
            foreach (var p in gm.Players) if (p != null && !p.IsDead && Vector3.Distance(p.transform.position, mid) < radius) { near = true; break; }
            bool danger = false;
            foreach (var e in gm.Enemies) if (e != null && e.IsDetectingPlayer) { danger = true; break; }
            if (index < 0)
            {
                if (!near || danger) return;
                index = 0; next = Time.time + 0.6f;
                gm.Push("Kulak misafiri: muhafızlar konuşuyor...", ToastKind.Info);
                return;
            }
            if (Time.time < next) return;
            if (index >= lines.Count) { done = true; gm.PlayedScenes.Add(sceneId); return; }
            var l = lines[index];
            bool first = index % 2 == 0;
            var who = first ? a : b;
            Barks.Script(string.IsNullOrEmpty(l.speaker) ? (first ? a.DisplayName : b.DisplayName + " (öteki)") : l.speaker, new Color(0.72f, 0.78f, 0.62f), l.text, false,
                         string.IsNullOrEmpty(l.speaker) ? (first ? "MuhafizA" : "MuhafizB") : null);
            // konuşan muhafız el kol hareketi yapar (adı muhafızın kendi adı)
            var clip = VoiceOver.Find(string.IsNullOrEmpty(l.speaker) ? (first ? "MuhafizA" : "MuhafizB") : l.speaker, l.text);
            var wm = who.GetComponentInChildren<Mannequin>();
            if (wm != null) Mannequin.SetSpeaker(wm, clip != null ? clip.length : 2.4f);
            next = Time.time + Mathf.Max(2.6f, l.duration, clip != null ? clip.length + 0.5f : 0f);
            index++;
        }
    }
}
