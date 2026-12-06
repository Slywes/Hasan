using System;
using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// Duraklatma menüsü (v1.6): Esc / P. Devam · Kaydet (3 yuva) · Yükle (otomatik, hızlı, 3 yuva) · Ayarlar · Kontroller ·
    /// Bölümü yeniden başlat · Ana menü · Masaüstüne çık. Tehlikeli seçenekler onay ister. Zaman durur, kamera donar.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public static bool Open { get; private set; }
        static PauseMenu inst;

        enum Page { Main, Save, Load, Settings, Controls }
        Page page;
        string confirmText; Action confirmAction;
        float prevScale = 1f; int openedFrame;
        IsoCamera iso; bool isoWasEnabled;
        SaveSlots.Meta[] cache = new SaveSlots.Meta[SaveSlots.Count];

        void Awake() { inst = this; Open = false; }
        void OnDestroy() { if (inst == this) { inst = null; Open = false; } }

        /// <summary>Oyuncu denetçisi iptal edecek bir şey bulamazsa Esc buraya gelir.</summary>
        public static void Toggle() { if (inst == null) return; if (Open) inst.Back(); else inst.Show(); }

        public static bool CanOpen
        {
            get
            {
                var gm = GameManager.Instance;
                if (gm == null || gm.CinematicPause || gm.Victory || gm.GameOver || Flow.Loading) return false;
                if (ScenePlayer.Instance != null && ScenePlayer.Instance.Playing) return false;
                return true;
            }
        }

        void Show()
        {
            if (!CanOpen) return;
            var gm = GameManager.Instance;
            if (gm.PlanMode) gm.SetPlanMode(false);
            Open = true; page = Page.Main; confirmText = null; openedFrame = Time.frameCount;
            prevScale = Time.timeScale; Time.timeScale = 0f;
            gm.Paused = true;
            iso = FindFirstObjectByType<IsoCamera>();
            if (iso != null) { isoWasEnabled = iso.enabled; iso.enabled = false; }
            Refresh();
            AudioManager.Instance?.Play2D("paper", 0.4f * GameSettings.Sfx, 1f);
        }

        void Close()
        {
            Open = false; confirmText = null;
            var gm = GameManager.Instance;
            if (gm != null) gm.Paused = false;
            Time.timeScale = prevScale <= 0f ? 1f : prevScale;
            if (iso != null && isoWasEnabled) iso.enabled = true;
        }

        void Back()
        {
            if (confirmText != null) { confirmText = null; return; }
            if (page != Page.Main) { page = Page.Main; return; }
            Close();
        }

        void Refresh() { for (int i = 0; i < SaveSlots.Count; i++) cache[i] = SaveSlots.Read(i); }

        void Update()
        {
            if (!Open || Time.frameCount == openedFrame) return;
            if (GameInput.Down(GKey.Escape) || GameInput.Down(GKey.P)) Back();
        }

        void Ask(string text, Action a) { confirmText = text; confirmAction = a; }

        void OnGUI()
        {
            if (!Open) return;
            GUI.depth = -100;
            Vector2 sz = UIKit.Begin();
            float W = sz.x, H = sz.y;
            UIKit.Rect(new Rect(0, 0, W, H), new Color(0.01f, 0.015f, 0.03f, 0.72f));
            var gm = GameManager.Instance;

            // Sol sütun
            Rect left = new Rect(60f, H * 0.5f - 290f, 360f, 580f);
            UIKit.Panel(left);
            GUI.Label(new Rect(left.x + 26f, left.y + 22f, 300f, 34f), "Duraklatıldı", UIKit.Label(28, UIKit.Gold, TextAnchor.UpperLeft, true));
            GUI.Label(new Rect(left.x + 26f, left.y + 60f, 310f, 20f), Flow.CurrentTitle, UIKit.Label(14, UIKit.Paper));
            if (gm != null) GUI.Label(new Rect(left.x + 26f, left.y + 82f, 310f, 46f), gm.objectiveText, UIKit.Small);
            UIKit.Divider(left.x + 20f, left.y + 134f, left.width - 40f);
            float y = left.y + 146f, bh = 44f;
            if (UIKit.Button(new Rect(left.x + 10f, y, left.width - 20f, bh), "Devam et")) Close(); y += bh;
            if (UIKit.Button(new Rect(left.x + 10f, y, left.width - 20f, bh), "Kaydet")) { page = Page.Save; Refresh(); } y += bh;
            if (UIKit.Button(new Rect(left.x + 10f, y, left.width - 20f, bh), "Yükle")) { page = Page.Load; Refresh(); } y += bh;
            if (UIKit.Button(new Rect(left.x + 10f, y, left.width - 20f, bh), "Ayarlar")) page = Page.Settings; y += bh;
            if (UIKit.Button(new Rect(left.x + 10f, y, left.width - 20f, bh), "Kontroller")) page = Page.Controls; y += bh;
            UIKit.Divider(left.x + 20f, y + 6f, left.width - 40f); y += 14f;
            if (UIKit.Button(new Rect(left.x + 10f, y, left.width - 20f, bh), "Bölümü yeniden başlat")) Ask("Bölüm baştan başlasın mı? Kaydedilmemiş ilerleme kaybolur.", () => { Close(); gm.Restart(); }); y += bh;
            if (UIKit.Button(new Rect(left.x + 10f, y, left.width - 20f, bh), "Ana menü")) Ask("Ana menüye dönülsün mü? Kaydedilmemiş ilerleme kaybolur.", () => { Close(); Flow.ToMenu(); }); y += bh;
            if (UIKit.Button(new Rect(left.x + 10f, y, left.width - 20f, bh), "Masaüstüne çık")) Ask("Oyundan çıkılsın mı?", Quit);
            GUI.Label(new Rect(left.x + 26f, left.yMax - 30f, 310f, 20f), "Esc / P: geri", UIKit.Small);

            // Sağ alan
            Rect right = new Rect(left.xMax + 24f, left.y, Mathf.Min(720f, W - left.xMax - 84f), 580f);
            switch (page)
            {
                case Page.Save: Slots(right, true); break;
                case Page.Load: Slots(right, false); break;
                case Page.Settings: SettingsPanel.Draw(right); break;
                case Page.Controls: Controls(right); break;
                default: Summary(right, gm); break;
            }

            if (confirmText != null) Confirm(W, H);
            UIKit.End();
        }

        void Summary(Rect r, GameManager gm)
        {
            if (gm == null) return;
            UIKit.Panel(r, 0.85f);
            GUI.Label(new Rect(r.x + 24f, r.y + 18f, r.width - 48f, 30f), "Bu gece", UIKit.Title);
            float y = r.y + 64f;
            void Row(string a, string b) { GUI.Label(new Rect(r.x + 28f, y, 220f, 22f), a, UIKit.Label(14, UIKit.Muted)); GUI.Label(new Rect(r.x + 250f, y, r.width - 280f, 22f), b, UIKit.Label(14)); y += 26f; }
            Row("Süre", UIKit.Time(gm.PlayTime) + "  (" + Mathf.FloorToInt(gm.PlayTime) + " sn)");
            Row("Zorluk", Difficulty.Name);
            Row("Alarm", gm.AlarmCount.ToString());
            Row("Öldürme / bayıltma / kaza", gm.Kills + " / " + gm.Knockouts + " / " + gm.Accidents);
            Row("Kayıt / yükleme", gm.SaveCount + " / " + gm.LoadCount);
            if (gm.SecretsTotal > 0) Row("Gizli notlar", gm.SecretsFound + " / " + gm.SecretsTotal);
            if (!string.IsNullOrEmpty(gm.optionalText)) Row("İsteğe bağlı", (gm.OptionalDone ? "✓ " : "") + gm.optionalText);
            if (!string.IsNullOrEmpty(Flow.Loadout)) Row("Teçhizat", Siginak.LoadoutName(Flow.Loadout));
            y += 10f;
            UIKit.Divider(r.x + 24f, y, r.width - 48f); y += 14f;
            GUI.Label(new Rect(r.x + 28f, y, r.width - 56f, 60f), "İpucu: riskli bir hamleden önce F5 ile hızlı kayıt al. Plan modunda (Space) birbirini gören muhafızları aynı anda indirebilirsin.", UIKit.Small);
        }

        void Slots(Rect r, bool saving)
        {
            UIKit.Panel(r);
            GUI.Label(new Rect(r.x + 24f, r.y + 18f, r.width - 48f, 30f), saving ? "Kaydet" : "Yükle", UIKit.Title);
            GUI.Label(new Rect(r.x + 24f, r.y + 50f, r.width - 48f, 20f), saving ? "Bir yuva seç. Doluysa üzerine yazılır." : "Yüklenecek kaydı seç.", UIKit.Small);
            float y = r.y + 84f, h = 82f;
            int[] order = saving ? new[] { 1, 2, 3 } : new[] { SaveSlots.Auto, SaveSlots.Quick, 1, 2, 3 };
            if (!saving) h = 86f;
            foreach (int s in order)
            {
                var m = cache[s];
                Rect row = new Rect(r.x + 18f, y, r.width - 36f, h - 8f);
                UIKit.Rect(row, new Color(1f, 1f, 1f, 0.035f));
                bool can = saving || m != null;
                string head = SaveSlots.Name(s) + (m != null ? "  ·  " + m.title : "  ·  boş");
                string sub = m != null ? m.date + "  ·  " + UIKit.Time(m.playSeconds) + "\n" + m.objective : (saving ? "Buraya kaydetmek için tıkla." : "");
                bool over = can && row.Contains(Event.current.mousePosition);
                if (over) UIKit.Rect(new Rect(row.x, row.y, 3f, row.height), UIKit.Gold);
                GUI.Label(new Rect(row.x + 14f, row.y + 6f, row.width - 28f, 22f), head, UIKit.Label(16, over ? UIKit.Gold : can ? UIKit.Paper : UIKit.Muted, TextAnchor.UpperLeft, true));
                GUI.Label(new Rect(row.x + 14f, row.y + 30f, row.width - 28f, row.height - 32f), sub, UIKit.Label(12, UIKit.Muted));
                if (can && GUI.Button(row, GUIContent.none, GUIStyle.none))
                {
                    int slot = s;
                    if (saving)
                    {
                        Action save = () => { SaveSlots.Write(slot, GameManager.Instance); Refresh(); GameManager.Instance.Push(SaveSlots.Name(slot) + " kaydedildi.", ToastKind.Good); };
                        if (m != null) Ask(SaveSlots.Name(slot) + " dolu. Üzerine yazılsın mı?", save); else save();
                    }
                    else Ask(SaveSlots.Name(slot) + " yüklensin mi? Kaydedilmemiş ilerleme kaybolur.", () => { var mm = SaveSlots.Read(slot); Close(); Flow.LoadSave(mm); });
                }
                y += h;
            }
        }

        void Controls(Rect r)
        {
            UIKit.Panel(r);
            GUI.Label(new Rect(r.x + 24f, r.y + 18f, r.width - 48f, 30f), "Kontroller", UIKit.Title);
            var c = SettingsPanel.Controls;
            int half = (c.Length + 1) / 2;
            for (int i = 0; i < c.Length; i++)
            {
                float x = r.x + 24f + (i < half ? 0f : r.width * 0.5f - 12f), y = r.y + 64f + (i % half) * 30f;
                GUI.Label(new Rect(x, y, 130f, 26f), c[i][0], UIKit.Label(13, UIKit.Gold, TextAnchor.MiddleLeft, true));
                GUI.Label(new Rect(x + 132f, y, r.width * 0.5f - 170f, 26f), c[i][1], UIKit.Label(13, null, TextAnchor.MiddleLeft));
            }
        }

        void Confirm(float W, float H)
        {
            UIKit.Rect(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, 0.5f));
            Rect r = new Rect(W * 0.5f - 230f, H * 0.5f - 85f, 460f, 170f);
            UIKit.Panel(r);
            GUI.Label(new Rect(r.x + 26f, r.y + 24f, r.width - 52f, 70f), confirmText, UIKit.Label(16, null, TextAnchor.UpperCenter));
            if (UIKit.BoxButton(new Rect(r.x + 60f, r.yMax - 56f, 150f, 34f), "Evet")) { var a = confirmAction; confirmText = null; a?.Invoke(); }
            if (UIKit.BoxButton(new Rect(r.xMax - 210f, r.yMax - 56f, 150f, 34f), "Vazgeç")) confirmText = null;
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
