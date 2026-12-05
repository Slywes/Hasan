using System;
using System.Collections.Generic;
using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>Yan hedef (v1.7): metin, tamamlandı mı, ilerleme ("1/3"). Durum dünyadan okunur, ayrıca kaydedilmez.</summary>
    public class SideObjective
    {
        public string id, text;
        public Func<bool> done;
        public Func<string> progress;
        public SideObjective(string id, string text, Func<bool> done, Func<string> progress = null) { this.id = id; this.text = text; this.done = done; this.progress = progress; }
    }

    /// <summary>Chapter 1 yan hedeflerinin durumu (rozetler, akış ve sığınak buradan okur).</summary>
    public static class Ch1State
    {
        public static bool PrisonersFreed { get { var p = UnityEngine.Object.FindFirstObjectByType<PrisonerPen>(); return p != null && p.Freed; } }
        public static int PostersTorn { get { int n = 0; foreach (var p in Poster.All) if (p != null && p.Torn) n++; return n; } }
        public static int PostersTotal => Poster.All.Count;
        public static bool SecretRouteUsed { get { foreach (var p in UnityEngine.Object.FindObjectsByType<Passage>(FindObjectsSortMode.None)) if (p.Used) return true; return false; } }
        public static bool SewerUsed { get { foreach (var p in UnityEngine.Object.FindObjectsByType<Passage>(FindObjectsSortMode.None)) if (p.Used && p.id.StartsWith("ch1_lagim")) return true; return false; } }
        public static bool BoatUsed { get { foreach (var p in UnityEngine.Object.FindObjectsByType<Passage>(FindObjectsSortMode.None)) if (p.Used && p.id.StartsWith("ch1_kayik")) return true; return false; } }
    }

    /// <summary>
    /// Gizli geçit (v1.7): lağım kapağı, kayık, kömürlük... İlk açılışı belirli bir karakter yapar (Haldun kapağı kaldırır),
    /// sonra herkes kullanır. Kullanan diğer uca ışınlanır (yolculuk süresi eylem süresidir). Çift yönlü olabilir.
    /// </summary>
    public class Passage : Interactable
    {
        public enum Need { Anyone, Strong, Climber, Picker }
        public Need need = Need.Anyone;
        public Transform destination;
        public Passage linked;            // öbür uç (açılınca o da açılır)
        public Transform lid;             // açılınca kenara kayan kapak
        public string openLabel = "Geçidi kullan", closedLabel = "Kapağı kaldır (Haldun)";
        public float travelTime = 2.5f, openTime = 1.2f, openNoise = 3f;
        [TextArea] public string openMessage = "Geçit açıldı.";
        [Tooltip("Baştan açık (kayık gibi)")] public bool startOpen;
        bool open;
        public bool Used { get; private set; }

        public override bool StateFlag { get => open; set => SetOpen(value, false); }
        public override int StateValue { get => (open ? 1 : 0) | (Used ? 2 : 0); set { SetOpen((value & 1) != 0, false); Used = (value & 2) != 0; } }

        bool Meets(PlayerUnit u) => need == Need.Anyone || (need == Need.Strong && u.strong) || (need == Need.Climber && u.climber) || (need == Need.Picker && u.canPick);
        public override bool CanUse(PlayerUnit u) => u != null && destination != null && u.Carrying.Count == 0 && (open || Meets(u));
        public override string WhyNot(PlayerUnit u)
        {
            if (u == null) return null;
            if (u.Carrying.Count > 0) return "Ceset taşırken geçilmez.";
            if (!open && !Meets(u)) return need == Need.Strong ? "Kapak çok ağır: önce Haldun kaldırmalı." : need == Need.Picker ? "Kilitli: önce Hilmi açmalı." : need == Need.Climber ? "Önce Leyla tırmanıp açmalı." : null;
            return null;
        }
        public override float UseTimeFor(PlayerUnit u) => open ? travelTime : openTime;

        public override void Use(PlayerUnit u)
        {
            if (!open)
            {
                SetOpen(true, true);
                if (openNoise > 0f) Noise.Emit(transform.position, openNoise, NoiseKind.Scuffle, true);
                GameManager.Instance.Push(openMessage, ToastKind.Good);
                return; // açmak bir eylem, geçmek ikinci eylem
            }
            Used = true; if (linked != null) linked.Used = true;
            u.ClimbTo(destination.position);
            GameManager.Instance.Push(u.displayName + " gizli yoldan geçti.", ToastKind.Info);
        }

        void SetOpen(bool v, bool propagate)
        {
            open = v;
            label = open ? openLabel : closedLabel;
            if (lid != null) lid.localPosition = open ? new Vector3(0.8f, 0f, 0f) : Vector3.zero;
            if (propagate && linked != null && linked.open != v) linked.SetOpen(v, false);
        }

        void Awake() { open = startOpen; }
        protected override void Start() { base.Start(); SetOpen(open, false); }
    }

    /// <summary>Duvardaki işgal bildirisi (v1.7): yırtılabilir. Hafif ses çıkarır. Yırtılanlar yan hedefe sayılır.</summary>
    public class Poster : Interactable
    {
        public GameObject visual;
        bool torn;
        public bool Torn => torn;
        public static readonly List<Poster> All = new List<Poster>();
        public override bool StateFlag { get => torn; set { torn = value; Apply(); } }
        public override bool CanUse(PlayerUnit u) => !torn;
        public override void Use(PlayerUnit u)
        {
            torn = true; Apply();
            Noise.Emit(transform.position, 2.5f, NoiseKind.Scuffle, true);
            AudioManager.Instance?.Play("paper", transform.position, 0.9f);
            int n = 0; foreach (var p in All) if (p != null && p.torn) n++;
            GameManager.Instance.Push("Bildiri yırtıldı (" + n + "/" + All.Count + ").", ToastKind.Good);
            if (u != null) Barks.Script(u.displayName, u.color, n == All.Count ? "Bu şehir uyumaz." : u.displayName == "Leyla" ? "Geçici işgal... Göreceğiz." : u.displayName == "Hilmi" ? "Kâğıt kâğıttır, evlat." : "Bir gecede sahibi değişmez bu şehrin.", true);
        }
        void Apply() { if (visual != null) visual.SetActive(!torn); label = torn ? "Yırtık bildiri" : "Bildiriyi yırt"; }
        protected override void OnEnable() { base.OnEnable(); if (!All.Contains(this)) All.Add(this); }
        protected override void OnDisable() { base.OnDisable(); All.Remove(this); }
        protected override void Start() { base.Start(); Apply(); }
    }

    /// <summary>
    /// Tutuklu kafesi (v1.7): kafesin kapısı açılınca (Hilmi sessiz, Haldun gürültülü) tutuklular teşekkür eder ve
    /// suya doğru kaçar. Kayıttan kapı açık yüklenirse tutuklular hemen kaybolur.
    /// </summary>
    public class PrisonerPen : MonoBehaviour
    {
        public LockedDoor door;
        public Transform[] prisoners = new Transform[0];
        public Vector3[] fleePath = new Vector3[0];
        public Vector3 sceneFocus;
        bool fleeing, gone; float t;
        public bool Freed => door != null && !door.IsLocked;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || door == null || gone) return;
            if (door.IsLocked) return;
            if (!fleeing)
            {
                fleeing = true; t = 0f;
                if (gm.PlayedScenes.Contains("ch1_kafes")) { Vanish(); return; } // kayıttan: zaten kaçmışlar
                if (!gm.AlarmActive)
                    ScenePlayer.Instance?.Play("ch1_kafes", new List<StoryLine>
                    {
                        new StoryLine("Tutuklu", "Allah razı olsun... Kimsiniz siz?", 3f),
                        new StoryLine("Haldun", "Kim olduğumuzun önemi yok. Suya inin, iskelenin altından Kasımpaşa'ya yüzün.", 4f),
                        new StoryLine("Tutuklu", "Sabah olunca herkese anlatacağım. Bu şehir uyumaz.", 3.5f),
                        new StoryLine("Leyla", "Anlatma. Sadece yaşa.", 2.5f),
                    }, sceneFocus, 8f, 40f);
                else gm.PlayedScenes.Add("ch1_kafes");
                gm.Push("Tutuklular serbest! Suya doğru kaçıyorlar.", ToastKind.Good);
                foreach (var p in prisoners) { var m = p != null ? p.GetComponentInChildren<Mannequin>() : null; if (m != null) m.fixedPose = ""; }
            }
            if (gm.CinematicPause) return;
            t += Time.deltaTime;
            bool allDone = true;
            for (int i = 0; i < prisoners.Length; i++)
            {
                var p = prisoners[i];
                if (p == null || !p.gameObject.activeSelf) continue;
                float my = t - i * 0.6f; // sırayla çıkarlar
                if (my <= 0f) { allDone = false; continue; }
                float dist = my * 3.8f;
                Vector3 pos = PathPoint(dist, i, out bool end, out Vector3 dir);
                p.position = pos;
                if (dir.sqrMagnitude > 0.01f) p.rotation = Quaternion.Slerp(p.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-10f * Time.deltaTime));
                if (end) { p.gameObject.SetActive(false); AudioManager.Instance?.Play("splash", pos, 0.8f); }
                else allDone = false;
            }
            if (allDone) gone = true;
        }

        Vector3[] starts;
        void Start() { starts = new Vector3[prisoners.Length]; for (int i = 0; i < prisoners.Length; i++) if (prisoners[i] != null) starts[i] = prisoners[i].position; }

        /// <summary>Kendi yerinden başlayıp kaçış yolunu izler (yan yana dağılmaları için küçük kaydırma).</summary>
        Vector3 PathPoint(float dist, int i, out bool end, out Vector3 dir)
        {
            Vector3 offset = new Vector3((i - 1) * 0.7f, 0f, 0f);
            Vector3 a = starts != null && i < starts.Length ? starts[i] : fleePath[0];
            float acc = 0f;
            for (int k = 0; k < fleePath.Length; k++)
            {
                Vector3 b = fleePath[k] + offset;
                float seg = Vector3.Distance(a, b);
                if (acc + seg >= dist) { end = false; dir = b - a; dir.y = 0f; return Vector3.Lerp(a, b, (dist - acc) / Mathf.Max(0.01f, seg)); }
                acc += seg; a = b;
            }
            end = true; dir = Vector3.zero;
            return a;
        }

        void Vanish() { gone = true; foreach (var p in prisoners) if (p != null) p.gameObject.SetActive(false); }
    }

    /// <summary>
    /// Ortam olayı (v1.7): yakına gelince oyun durmadan oynayan kısa bir konuşma (ör. oğlunu soran anne ile nöbetçi).
    /// Konuşanlar: "guard:k12" muhafız kimliği ya da set figürünün adı. Muhafız alarmda / yerdeyse olay oynamaz.
    /// </summary>
    public class AmbientScene : MonoBehaviour
    {
        [Serializable] public class Beat { public string who, display, text; public float duration = 3.2f; }
        public string sceneId = "olay";
        public float radius = 12f;
        public List<Beat> beats = new List<Beat>();
        int index = -1; float next; bool done;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || done || gm.CinematicPause || PauseMenu.Open) return;
            if (gm.PlayedScenes.Contains(sceneId)) { done = true; return; }
            if (index < 0)
            {
                if (gm.AlarmActive) return;
                bool near = false;
                foreach (var p in gm.Players) if (p != null && !p.IsDead && Vector3.Distance(p.transform.position, transform.position) < radius) { near = true; break; }
                if (!near) return;
                index = 0; next = Time.time + 0.3f;
            }
            if (Time.time < next) return;
            if (index >= beats.Count) { done = true; gm.PlayedScenes.Add(sceneId); return; }
            var bt = beats[index];
            Mannequin m = null;
            if (bt.who.StartsWith("guard:"))
            {
                var e = gm.FindEnemy(bt.who.Substring(6));
                if (e == null || e.IsDown || e.InCombat) { done = true; gm.PlayedScenes.Add(sceneId); return; } // konuşma kesildi
                m = e.GetComponentInChildren<Mannequin>();
            }
            else m = Mannequin.FindActor(bt.who);
            var clip = VoiceOver.Find(bt.who.StartsWith("guard:") ? "MuhafizA" : bt.who, bt.text);
            Barks.Script(bt.display, bt.who.StartsWith("guard:") ? new Color(0.72f, 0.78f, 0.62f) : new Color(0.85f, 0.75f, 0.6f), bt.text, false, bt.who.StartsWith("guard:") ? "MuhafizA" : bt.who);
            if (m != null) Mannequin.SetSpeaker(m, clip != null ? clip.length : bt.duration);
            next = Time.time + Mathf.Max(bt.duration, clip != null ? clip.length + 0.5f : 0f);
            index++;
        }
    }
}
