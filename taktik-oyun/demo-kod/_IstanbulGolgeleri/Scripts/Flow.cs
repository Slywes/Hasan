using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// Oyun akışı (v1.6): bölüm sırası, kilit açma, bölümler arası kalıcı bayraklar (HASAN_GOMULDU...), ilişki puanları,
    /// teçhizat seçimi, kararmalı sahne geçişi ve kayıttan yükleme (başka sahnedeki kayıt için önce sahne açılır, sonra kayıt uygulanır).
    /// </summary>
    public static class Flow
    {
        public class Chapter
        {
            public string id, title, subtitle, scene, blurb;
            public Chapter(string id, string title, string subtitle, string scene, string blurb) { this.id = id; this.title = title; this.subtitle = subtitle; this.scene = scene; this.blurb = blurb; }
        }

        public const string MenuScene = "AnaMenu";
        public static readonly Chapter[] Chapters =
        {
            new Chapter("prolog", "Prolog", "16 Mart", "Prolog_Rihtim", "Rıhtım, işgalin arifesi. Haldun ve Selim, Çavuş Hasan'ın sevkiyatı. Öğretici bölüm."),
            new Chapter("ch1", "Chapter 1", "Galata'nın Gecesi", "Ch1_Galata", "Sokağa çıkma yasağı. Üç yabancı, bir sevk defteri ve Hasan'ın naaşı."),
            new Chapter("siginak1", "Sığınak", "Nuri Baba'nın Kahvehanesi", "Siginak", "Bölümler arası: ekiple konuş, teçhizat seç, sıradaki işe hazırlan."),
            new Chapter("ch2", "Chapter 2", "Pera'da Bir Gece", null, "Pera Palas'ta balo. Yapım aşamasında."),
        };

        public static Chapter ByScene(string scene) { foreach (var c in Chapters) if (c.scene == scene) return c; return null; }
        public static Chapter ById(string id) { foreach (var c in Chapters) if (c.id == id) return c; return null; }
        public static Chapter Current => ByScene(SceneManager.GetActiveScene().name);
        public static string CurrentTitle { get { var c = Current; return c != null ? c.title + (c.subtitle != null ? " · " + c.subtitle : "") : SceneManager.GetActiveScene().name; } }

        // ---------------- İlerleme ----------------
        public static bool IsUnlocked(string id) => id == "prolog" || PlayerPrefs.GetInt("ig_open_" + id, 0) == 1;
        public static void Unlock(string id) { PlayerPrefs.SetInt("ig_open_" + id, 1); PlayerPrefs.Save(); }
        public static bool Flag(string name) => PlayerPrefs.GetInt("ig_flag_" + name, 0) == 1;
        public static void SetFlag(string name, bool v) { PlayerPrefs.SetInt("ig_flag_" + name, v ? 1 : 0); PlayerPrefs.Save(); }
        public static int Relation(string who) => PlayerPrefs.GetInt("ig_rel_" + who, 0);
        public static void AddRelation(string who, int d) { PlayerPrefs.SetInt("ig_rel_" + who, Relation(who) + d); PlayerPrefs.Save(); }
        /// <summary>Sığınakta seçilen teçhizat: "fisek" (Haldun +1 çifte), "kolonya" (Leyla kolonya bekleme −4 sn), "tel" (Hilmi +1 tel).</summary>
        public static string Loadout { get => PlayerPrefs.GetString("ig_loadout", ""); set { PlayerPrefs.SetString("ig_loadout", value ?? ""); PlayerPrefs.Save(); } }

        /// <summary>Yeni oyun: hikâye bayrakları, ilişkiler ve teçhizat sıfırlanır (açılan bölümler kalır).</summary>
        public static void ResetStory()
        {
            foreach (var f in new[] { "HASAN_GOMULDU", "MAHPUS_KURTARILDI", "BILDIRI_YIRTILDI", "NOTLAR_OKUNDU", "LEYLA_SUPHE", "SIGINAK_LEYLA", "SIGINAK_HILMI", "SIGINAK_NURI", "SIGINAK_HALDUN", "SIGINAK_CENAZE", "SIGINAK_GAZETE" }) PlayerPrefs.DeleteKey("ig_flag_" + f);
            foreach (var w in new[] { "Leyla", "Hilmi", "Nuri" }) PlayerPrefs.DeleteKey("ig_rel_" + w);
            PlayerPrefs.DeleteKey("ig_loadout");
            PlayerPrefs.Save();
        }

        /// <summary>Bölüm bitti: sıradakini aç, bölüme özel kalıcı sonuçları yaz. Birden çok çağrılabilir.</summary>
        public static void CompleteCurrent(GameManager gm)
        {
            var c = Current;
            if (c == null) return;
            if (c.id == "prolog") Unlock("ch1");
            if (c.id == "ch1")
            {
                Unlock("siginak1");
                if (gm != null) SetFlag("HASAN_GOMULDU", gm.OptionalDone);
                SetFlag("MAHPUS_KURTARILDI", Ch1State.PrisonersFreed);
                SetFlag("BILDIRI_YIRTILDI", Ch1State.PostersTotal > 0 && Ch1State.PostersTorn >= Ch1State.PostersTotal);
                if (gm != null) SetFlag("NOTLAR_OKUNDU", gm.SecretsTotal > 0 && gm.SecretsFound >= gm.SecretsTotal);
            }
        }

        public static Chapter NextAfter(string scene)
        {
            for (int i = 0; i < Chapters.Length - 1; i++) if (Chapters[i].scene == scene) return Chapters[i + 1];
            return null;
        }
        public static bool InBuild(string scene) => !string.IsNullOrEmpty(scene) && Application.CanStreamedLevelBeLoaded(scene);

        // ---------------- Sahne geçişi ----------------
        public static string PendingSnapshot { get; internal set; }
        /// <summary>Kayıttan yükleniyor: açılış sinematiği atlanır.</summary>
        public static bool SkipIntro { get; internal set; }
        public static bool Loading => FlowRunner.Busy;

        public static void LoadScene(string scene, string snapshot = null)
        {
            if (!InBuild(scene)) { Debug.LogWarning("[Akış] Sahne derleme listesinde yok: " + scene + ". Menüden ilgili sahneyi kur."); return; }
            PendingSnapshot = snapshot;
            SkipIntro = !string.IsNullOrEmpty(snapshot);
            FlowRunner.Ensure().Go(scene);
        }

        public static void NewGame() { ResetStory(); LoadScene(Chapters[0].scene); }
        public static void ToMenu() { if (InBuild(MenuScene)) LoadScene(MenuScene); else SceneManager.LoadScene(0); }
        public static void Continue() { var m = SaveSlots.Latest(); if (m != null) LoadSave(m); }
        public static void LoadSave(SaveSlots.Meta m)
        {
            if (m == null) return;
            var gm = GameManager.Instance;
            if (gm != null && m.scene == SceneManager.GetActiveScene().name && !string.IsNullOrEmpty(m.json))
            {
                gm.LoadSnapshot(m.json);
                gm.Push("Kayıt yüklendi: " + m.title, ToastKind.Info);
                return;
            }
            LoadScene(m.scene, m.json);
        }

        /// <summary>Bölüm sonu "Devam": sıradaki bölüm (yapımdaysa ana menü).</summary>
        public static void ContinueFromCurrent()
        {
            var next = NextAfter(SceneManager.GetActiveScene().name);
            if (next != null && InBuild(next.scene)) LoadScene(next.scene); else ToMenu();
        }

        // ---------------- Otomatik kayıt ----------------
        public static void RequestAutosave(float delay) => FlowRunner.Ensure().Autosave(delay);
    }

    /// <summary>Kararmalı geçiş, bekleyen kaydı uygulama ve otomatik kayıt (sahneler arasında yaşar).</summary>
    public class FlowRunner : MonoBehaviour
    {
        static FlowRunner inst;
        public static bool Busy => inst != null && inst.busy;
        bool busy; float fade; float autosaveAt = -1f;

        public static FlowRunner Ensure()
        {
            if (inst != null) return inst;
            var go = new GameObject("Akis");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<FlowRunner>();
            return inst;
        }

        public void Go(string scene) { if (!busy) StartCoroutine(Run(scene)); }

        IEnumerator Run(string scene)
        {
            busy = true;
            VoiceOver.Stop();
            for (float t = 0f; t < 0.45f; t += Time.unscaledDeltaTime) { fade = t / 0.45f; yield return null; }
            fade = 1f;
            Time.timeScale = 1f;
            var op = SceneManager.LoadSceneAsync(scene);
            while (op != null && !op.isDone) yield return null;
            // sahne kuruldu: NavMesh, muhafızlar ve oyuncular kayıt olsun diye birkaç kare bekle
            yield return null; yield return null; yield return null;
            var gm = GameManager.Instance;
            if (gm != null && !string.IsNullOrEmpty(Flow.PendingSnapshot))
            {
                gm.LoadSnapshot(Flow.PendingSnapshot);
                gm.Push("Kayıt yüklendi.", ToastKind.Info);
            }
            Flow.PendingSnapshot = null;
            for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime) { fade = 1f - t / 0.6f; yield return null; }
            fade = 0f;
            Flow.SkipIntro = false;
            busy = false;
        }

        public void Autosave(float delay) { autosaveAt = Time.unscaledTime + delay; }

        void Update()
        {
            if (autosaveAt < 0f || Time.unscaledTime < autosaveAt) return;
            var gm = GameManager.Instance;
            if (gm == null) { autosaveAt = -1f; return; }
            if (gm.CinematicPause || gm.AlarmActive || gm.GameOver || gm.Victory || PauseMenu.Open || busy) { autosaveAt = Time.unscaledTime + 2f; return; }
            autosaveAt = -1f;
            SaveSlots.Write(SaveSlots.Auto, gm);
            gm.Push("Otomatik kayıt alındı.", ToastKind.Info);
        }

        void OnGUI()
        {
            if (fade <= 0.001f) return;
            GUI.depth = -1000;
            Color p = GUI.color; GUI.color = new Color(0f, 0f, 0f, fade);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = p;
        }
    }

    /// <summary>
    /// Kayıt yuvaları (v1.6): otomatik (0), üç elle yuva (1–3) ve hızlı kayıt (4). Her yuva bir JSON dosyası:
    /// {persistentDataPath}/kayit/yuva_N.json. İçinde sahne, bölüm adı, hedef, tarih, oynama süresi ve anlık görüntü.
    /// </summary>
    public static class SaveSlots
    {
        public const int Auto = 0, Quick = 4, Count = 5;

        [Serializable]
        public class Meta
        {
            public int slot;
            public string scene, title, objective, date;
            public long ticks;
            public float playSeconds;
            public string json;
        }

        static string Dir => Path.Combine(Application.persistentDataPath, "kayit");
        static string PathOf(int slot) => Path.Combine(Dir, "yuva_" + slot + ".json");
        public static string Name(int slot) => slot == Auto ? "Otomatik kayıt" : slot == Quick ? "Hızlı kayıt" : "Yuva " + slot;

        public static void Write(int slot, GameManager gm)
        {
            if (gm == null) return;
            try
            {
                Directory.CreateDirectory(Dir);
                var m = new Meta
                {
                    slot = slot,
                    scene = SceneManager.GetActiveScene().name,
                    title = Flow.CurrentTitle,
                    objective = gm.objectiveText,
                    date = DateTime.Now.ToString("d MMMM yyyy, HH:mm", new System.Globalization.CultureInfo("tr-TR")),
                    ticks = DateTime.Now.Ticks,
                    playSeconds = gm.PlayTime,
                    json = SaveSystem.Capture(gm),
                };
                string tmp = PathOf(slot) + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(m));
                if (File.Exists(PathOf(slot))) File.Delete(PathOf(slot));
                File.Move(tmp, PathOf(slot)); // yarım yazılmış kayıt olmasın
            }
            catch (Exception e) { Debug.LogWarning("[Kayıt] yazılamadı: " + e.Message); }
        }

        public static Meta Read(int slot)
        {
            try
            {
                string p = PathOf(slot);
                if (!File.Exists(p)) return null;
                var m = JsonUtility.FromJson<Meta>(File.ReadAllText(p));
                if (m != null) m.slot = slot;
                return m;
            }
            catch (Exception e) { Debug.LogWarning("[Kayıt] okunamadı: " + e.Message); return null; }
        }

        public static Meta Latest()
        {
            Meta best = null;
            for (int i = 0; i < Count; i++) { var m = Read(i); if (m != null && Flow.InBuild(m.scene) && (best == null || m.ticks > best.ticks)) best = m; }
            return best;
        }

        public static void Delete(int slot) { try { if (File.Exists(PathOf(slot))) File.Delete(PathOf(slot)); } catch { } }
    }
}
