using System;
using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>Oyuncu ayarları (v1.6). PlayerPrefs'te saklanır, değişince hemen uygulanır.</summary>
    public static class GameSettings
    {
        static float F(string k, float d) => PlayerPrefs.GetFloat("ig_set_" + k, d);
        static void SetF(string k, float v) { PlayerPrefs.SetFloat("ig_set_" + k, v); }
        static bool B(string k, bool d) => PlayerPrefs.GetInt("ig_set_" + k, d ? 1 : 0) == 1;
        static void SetB(string k, bool v) { PlayerPrefs.SetInt("ig_set_" + k, v ? 1 : 0); }

        public static float Master { get => F("master", 0.9f); set { SetF("master", Mathf.Clamp01(value)); AudioListener.volume = Master; } }
        public static float Music { get => F("music", 0.7f); set => SetF("music", Mathf.Clamp01(value)); }
        public static float Sfx { get => F("sfx", 0.9f); set => SetF("sfx", Mathf.Clamp01(value)); }
        public static float UiScale { get => F("ui", 1f); set => SetF("ui", Mathf.Clamp(value, 0.75f, 1.4f)); }
        public static float SubtitleScale { get => F("sub", 1f); set => SetF("sub", Mathf.Clamp(value, 0.8f, 1.6f)); }
        public static bool SubtitleBack { get => B("subbg", true); set => SetB("subbg", value); }
        public static float CameraSpeed { get => F("camspd", 1f); set => SetF("camspd", Mathf.Clamp(value, 0.5f, 2f)); }
        public static bool EdgePan { get => B("edge", true); set => SetB("edge", value); }
        public static bool VSync { get => B("vsync", true); set { SetB("vsync", value); QualitySettings.vSyncCount = value ? 1 : 0; } }

        static bool applied;
        /// <summary>Oyun başında bir kez: ses ve dikey eşitleme.</summary>
        public static void ApplyOnce()
        {
            if (applied) return;
            applied = true;
            AudioListener.volume = Master;
            QualitySettings.vSyncCount = VSync ? 1 : 0;
        }
    }

    /// <summary>
    /// Menülerin ortak çizim dili (v1.6): 1080 sanal yükseklikte ölçekli IMGUI, gradyan paneller, altın vurgu,
    /// fareyle ve klavyeyle çalışan düğme, kaydırıcı, aç/kapa ve seçici.
    /// </summary>
    public static class UIKit
    {
        public static readonly Color Gold = new Color(0.95f, 0.72f, 0.29f);
        public static readonly Color Paper = new Color(0.93f, 0.89f, 0.82f);
        public static readonly Color Muted = new Color(0.66f, 0.64f, 0.6f);
        public static readonly Color Red = new Color(0.9f, 0.4f, 0.32f);
        static GUIStyle label, small, title, big, button, center;
        static Texture2D white;
        public static float Scale { get; private set; } = 1f;

        /// <summary>Ölçekli çizimi başlatır, sanal genişlik ve yüksekliği döndürür.</summary>
        public static Vector2 Begin(float extraScale = 1f)
        {
            Init();
            Scale = Mathf.Clamp(Screen.height / 1080f, 0.55f, 2.5f) * extraScale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1f));
            return new Vector2(Screen.width / Scale, Screen.height / Scale);
        }
        public static void End() { GUI.matrix = Matrix4x4.identity; }

        static void Init()
        {
            if (label != null) return;
            white = Texture2D.whiteTexture;
            label = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true, richText = true, normal = { textColor = Paper } };
            small = new GUIStyle(label) { fontSize = 12, normal = { textColor = Muted } };
            title = new GUIStyle(label) { fontSize = 22, fontStyle = FontStyle.Bold, normal = { textColor = Gold } };
            big = new GUIStyle(label) { fontSize = 54, fontStyle = FontStyle.Bold, wordWrap = false, normal = { textColor = Paper } };
            button = new GUIStyle(label) { fontSize = 19, wordWrap = false, alignment = TextAnchor.MiddleLeft };
            center = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
        }

        public static GUIStyle Label(int size = 15, Color? c = null, TextAnchor a = TextAnchor.UpperLeft, bool bold = false)
        {
            Init();
            return new GUIStyle(label) { fontSize = size, alignment = a, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, normal = { textColor = c ?? Paper } };
        }
        public static GUIStyle Small => Init2(small);
        public static GUIStyle Title => Init2(title);
        public static GUIStyle Big => Init2(big);
        static GUIStyle Init2(GUIStyle s) { Init(); return s ?? label; }

        public static void Rect(Rect r, Color c) { Color p = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = p; }

        public static void Panel(Rect r, float alpha = 1f)
        {
            Color p = GUI.color; GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(r, HudArt.Gradient(new Color(0.12f, 0.12f, 0.16f, 0.93f), new Color(0.035f, 0.04f, 0.065f, 0.95f)));
            GUI.color = p;
            Rect(new Rect(r.x, r.y, r.width, 1f), new Color(1f, 0.9f, 0.7f, 0.14f * alpha));
            Rect(new Rect(r.x, r.yMax - 1f, r.width, 1f), new Color(1f, 1f, 1f, 0.07f * alpha));
            Rect(new Rect(r.x, r.y, 1f, r.height), new Color(1f, 1f, 1f, 0.07f * alpha));
            Rect(new Rect(r.xMax - 1f, r.y, 1f, r.height), new Color(1f, 1f, 1f, 0.07f * alpha));
            Color g = new Color(Gold.r, Gold.g, Gold.b, 0.55f * alpha); const float L = 8f;
            Rect(new Rect(r.x, r.y, L, 1f), g); Rect(new Rect(r.x, r.y, 1f, L), g);
            Rect(new Rect(r.xMax - L, r.y, L, 1f), g); Rect(new Rect(r.xMax - 1f, r.y, 1f, L), g);
            Rect(new Rect(r.x, r.yMax - 1f, L, 1f), g); Rect(new Rect(r.x, r.yMax - L, 1f, L), g);
            Rect(new Rect(r.xMax - L, r.yMax - 1f, L, 1f), g); Rect(new Rect(r.xMax - 1f, r.yMax - L, 1f, L), g);
        }

        static string hot; // klavye/fare odağındaki öğe
        static void Click() { AudioManager.Instance?.Play2D("paper", 0.35f * GameSettings.Sfx, 1.4f); }

        /// <summary>Menü düğmesi: üstüne gelince altın çizgi ve hafif zemin. Tıklanırsa true.</summary>
        public static bool Button(Rect r, string text, bool enabled = true, string sub = null, int size = 19)
        {
            Init();
            bool over = enabled && r.Contains(Event.current.mousePosition);
            if (over && hot != text) { hot = text; AudioManager.Instance?.Play2D("pebble", 0.12f * GameSettings.Sfx, 1.8f); }
            if (over) { Rect(r, new Color(1f, 0.85f, 0.55f, 0.07f)); Rect(new Rect(r.x, r.y + 4f, 3f, r.height - 8f), Gold); }
            var st = new GUIStyle(button) { fontSize = size, normal = { textColor = !enabled ? new Color(0.5f, 0.5f, 0.5f) : over ? Gold : Paper } };
            GUI.Label(new Rect(r.x + 14f, r.y, r.width - 18f, sub != null ? r.height * 0.62f : r.height), text, st);
            if (sub != null) GUI.Label(new Rect(r.x + 14f, r.y + r.height * 0.55f, r.width - 18f, r.height * 0.45f), sub, new GUIStyle(small) { fontSize = 11, wordWrap = false, clipping = TextClipping.Clip });
            if (enabled && GUI.Button(r, GUIContent.none, GUIStyle.none)) { Click(); return true; }
            return false;
        }

        /// <summary>Küçük kutulu düğme (Evet / Hayır, sekmeler).</summary>
        public static bool BoxButton(Rect r, string text, bool selected = false, bool enabled = true)
        {
            Init();
            bool over = enabled && r.Contains(Event.current.mousePosition);
            Rect(r, selected ? new Color(0.28f, 0.21f, 0.09f, 0.95f) : over ? new Color(0.2f, 0.2f, 0.24f, 0.95f) : new Color(0.13f, 0.14f, 0.18f, 0.95f));
            if (selected) Rect(new Rect(r.x, r.yMax - 2f, r.width, 2f), Gold);
            GUI.Label(r, text, new GUIStyle(center) { fontSize = 14, wordWrap = false, normal = { textColor = !enabled ? new Color(0.5f, 0.5f, 0.5f) : selected || over ? Gold : Paper } });
            if (enabled && GUI.Button(r, GUIContent.none, GUIStyle.none)) { Click(); return true; }
            return false;
        }

        static string dragging;
        /// <summary>Kaydırıcı: tıkla ya da sürükle. Değeri döndürür.</summary>
        public static float Slider(Rect r, string text, float v, float min, float max, Func<float, string> fmt)
        {
            Init();
            GUI.Label(new Rect(r.x, r.y, r.width * 0.42f, r.height), text, new GUIStyle(label) { alignment = TextAnchor.MiddleLeft, wordWrap = false });
            Rect track = new Rect(r.x + r.width * 0.44f, r.y + r.height * 0.5f - 2f, r.width * 0.42f, 4f);
            Rect hit = new Rect(track.x - 6f, r.y, track.width + 12f, r.height);
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && hit.Contains(e.mousePosition)) { dragging = text; e.Use(); }
            if (e.rawType == EventType.MouseUp && dragging == text) { dragging = null; Click(); }
            if (dragging == text && (e.type == EventType.MouseDrag || e.type == EventType.MouseDown || e.type == EventType.Repaint || e.type == EventType.Layout))
                v = Mathf.Lerp(min, max, Mathf.Clamp01((e.mousePosition.x - track.x) / track.width));
            float k = Mathf.InverseLerp(min, max, v);
            Rect(track, new Color(1f, 1f, 1f, 0.15f));
            Rect(new Rect(track.x, track.y, track.width * k, track.height), Gold);
            Rect(new Rect(track.x + track.width * k - 5f, track.y - 6f, 10f, 16f), hit.Contains(e.mousePosition) || dragging == text ? Paper : new Color(0.85f, 0.8f, 0.72f));
            GUI.Label(new Rect(track.xMax + 10f, r.y, r.xMax - track.xMax - 10f, r.height), fmt(v), new GUIStyle(small) { fontSize = 13, alignment = TextAnchor.MiddleRight, normal = { textColor = Paper } });
            return v;
        }

        /// <summary>Aç / kapa.</summary>
        public static bool Toggle(Rect r, string text, bool v)
        {
            Init();
            GUI.Label(new Rect(r.x, r.y, r.width * 0.6f, r.height), text, new GUIStyle(label) { alignment = TextAnchor.MiddleLeft, wordWrap = false });
            Rect box = new Rect(r.xMax - 64f, r.y + r.height * 0.5f - 11f, 64f, 22f);
            if (BoxButton(box, v ? "Açık" : "Kapalı", v)) v = !v;
            return v;
        }

        /// <summary>Seçici: ‹ değer ›</summary>
        public static int Selector(Rect r, string text, string[] options, int idx)
        {
            Init();
            GUI.Label(new Rect(r.x, r.y, r.width * 0.42f, r.height), text, new GUIStyle(label) { alignment = TextAnchor.MiddleLeft, wordWrap = false });
            float x = r.x + r.width * 0.44f, w = r.xMax - x;
            if (BoxButton(new Rect(x, r.y + r.height * 0.5f - 11f, 26f, 22f), "‹")) idx = (idx - 1 + options.Length) % options.Length;
            if (BoxButton(new Rect(r.xMax - 26f, r.y + r.height * 0.5f - 11f, 26f, 22f), "›")) idx = (idx + 1) % options.Length;
            GUI.Label(new Rect(x + 30f, r.y, w - 60f, r.height), options[Mathf.Clamp(idx, 0, options.Length - 1)], new GUIStyle(center) { fontSize = 14, wordWrap = false, normal = { textColor = Gold } });
            return idx;
        }

        public static void Divider(float x, float y, float w) { Rect(new Rect(x, y, w, 1f), new Color(1f, 1f, 1f, 0.08f)); }

        public static string Time(float s) { int h = Mathf.FloorToInt(s / 3600f), m = Mathf.FloorToInt(s % 3600f / 60f); return h > 0 ? h + " sa " + m + " dk" : m + " dk"; }
    }

    /// <summary>Ayarlar paneli: ana menüde ve duraklatma menüsünde aynı. Sekmeler: Ses, Oynanış, Görüntü, Kontroller.</summary>
    public static class SettingsPanel
    {
        static int tab;
        static readonly string[] tabs = { "Ses", "Oynanış", "Görüntü", "Kontroller" };
        static Vector2 scroll;

        public static void Draw(Rect r)
        {
            UIKit.Panel(r);
            GUI.Label(new Rect(r.x + 24f, r.y + 16f, 300f, 30f), "Ayarlar", UIKit.Title);
            float tw = (r.width - 48f) / tabs.Length;
            for (int i = 0; i < tabs.Length; i++)
                if (UIKit.BoxButton(new Rect(r.x + 24f + i * tw, r.y + 54f, tw - 6f, 28f), tabs[i], tab == i)) tab = i;
            float x = r.x + 28f, w = r.width - 56f, y = r.y + 100f, h = 34f;
            switch (tab)
            {
                case 0:
                    GameSettings.Master = UIKit.Slider(new Rect(x, y, w, h), "Genel ses", GameSettings.Master, 0f, 1f, Pct); y += h + 6f;
                    GameSettings.Music = UIKit.Slider(new Rect(x, y, w, h), "Müzik", GameSettings.Music, 0f, 1f, Pct); y += h + 6f;
                    GameSettings.Sfx = UIKit.Slider(new Rect(x, y, w, h), "Efektler", GameSettings.Sfx, 0f, 1f, Pct); y += h + 6f;
                    VoiceOver.Volume = UIKit.Slider(new Rect(x, y, w, h), "Seslendirme", VoiceOver.Volume, 0f, 1f, Pct); y += h + 6f;
                    VoiceOver.Enabled = UIKit.Toggle(new Rect(x, y, w, h), "Seslendirme (kapalıysa mırıltı)", VoiceOver.Enabled); y += h + 6f;
                    AudioManager.MusicOn = UIKit.Toggle(new Rect(x, y, w, h), "Müzik (M)", AudioManager.MusicOn); y += h + 14f;
                    GUI.Label(new Rect(x, y, w, 40f), "Seslendirme geçicidir (Piper TTS, ticari olmayan lisans). Gerçek seslendirme sonraki sürümlerde.", UIKit.Small);
                    break;
                case 1:
                {
                    int d = UIKit.Selector(new Rect(x, y, w, h), "Zorluk", new[] { "Kolay", "Normal", "Zor" }, (int)Difficulty.Current);
                    if (d != (int)Difficulty.Current) Difficulty.Current = (Difficulty.Level)d;
                    y += h; GUI.Label(new Rect(x, y, w, 36f), Difficulty.Describe() + " (can ve mermi bölüm başında uygulanır)", UIKit.Small); y += 40f;
                    bool cards = UIKit.Toggle(new Rect(x, y, w, h), "Bilgi kartları (I)", InfoCards.Enabled); if (cards != InfoCards.Enabled) InfoCards.ToggleEnabled(); y += h + 6f;
                    GameSettings.SubtitleScale = UIKit.Slider(new Rect(x, y, w, h), "Altyazı boyutu", GameSettings.SubtitleScale, 0.8f, 1.6f, v => Mathf.RoundToInt(v * 100f) + "%"); y += h + 6f;
                    GameSettings.SubtitleBack = UIKit.Toggle(new Rect(x, y, w, h), "Altyazı arka planı", GameSettings.SubtitleBack); y += h + 6f;
                    GameSettings.CameraSpeed = UIKit.Slider(new Rect(x, y, w, h), "Kamera kaydırma hızı", GameSettings.CameraSpeed, 0.5f, 2f, v => v.ToString("0.0") + "×"); y += h + 6f;
                    GameSettings.EdgePan = UIKit.Toggle(new Rect(x, y, w, h), "Ekran kenarıyla kaydırma", GameSettings.EdgePan);
                    break;
                }
                case 2:
                {
                    GameSettings.UiScale = UIKit.Slider(new Rect(x, y, w, h), "Arayüz boyutu", GameSettings.UiScale, 0.75f, 1.4f, v => Mathf.RoundToInt(v * 100f) + "%"); y += h + 6f;
                    bool fs = UIKit.Toggle(new Rect(x, y, w, h), "Tam ekran", Screen.fullScreen); if (fs != Screen.fullScreen) Screen.fullScreen = fs; y += h + 6f;
                    var res = Screen.resolutions;
                    if (res.Length > 0)
                    {
                        string[] names = new string[res.Length]; int cur = res.Length - 1;
                        for (int i = 0; i < res.Length; i++) { names[i] = res[i].width + " × " + res[i].height; if (res[i].width == Screen.width && res[i].height == Screen.height) cur = i; }
                        int ni = UIKit.Selector(new Rect(x, y, w, h), "Çözünürlük", names, cur);
                        if (ni != cur) Screen.SetResolution(res[ni].width, res[ni].height, Screen.fullScreen);
                        y += h + 6f;
                    }
                    var q = QualitySettings.names;
                    if (q.Length > 0)
                    {
                        int qi = UIKit.Selector(new Rect(x, y, w, h), "Görüntü kalitesi", q, QualitySettings.GetQualityLevel());
                        if (qi != QualitySettings.GetQualityLevel()) QualitySettings.SetQualityLevel(qi, true);
                        y += h + 6f;
                    }
                    GameSettings.VSync = UIKit.Toggle(new Rect(x, y, w, h), "Dikey eşitleme (V-Sync)", GameSettings.VSync);
                    break;
                }
                default:
                {
                    Rect view = new Rect(x, y, w, r.yMax - y - 20f);
                    scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, w - 20f, Controls.Length * 24f + 10f), false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
                    for (int i = 0; i < Controls.Length; i++)
                    {
                        if (i % 2 == 0) UIKit.Rect(new Rect(0, i * 24f, w - 20f, 24f), new Color(1f, 1f, 1f, 0.03f));
                        GUI.Label(new Rect(8f, i * 24f, 170f, 24f), Controls[i][0], UIKit.Label(14, UIKit.Gold, TextAnchor.MiddleLeft, true));
                        GUI.Label(new Rect(180f, i * 24f, w - 210f, 24f), Controls[i][1], UIKit.Label(14, null, TextAnchor.MiddleLeft));
                    }
                    GUI.EndScrollView();
                    break;
                }
            }
        }

        static string Pct(float v) => Mathf.RoundToInt(v * 100f) + "%";

        public static readonly string[][] Controls =
        {
            new[] { "Sol tık", "Seç / hedef / yürü (çift tık: koş)" }, new[] { "Sağ tık", "Hedeflemeyi iptal / plandaki emri sil" },
            new[] { "1 · 2 · 3", "Karakter seç" }, new[] { "Tab", "Sıradaki karakter" },
            new[] { "A · S · D · F", "Yetenekler" }, new[] { "Ctrl + saldırı", "İndir ve hemen omuzla" },
            new[] { "C", "Çömel / kalk" }, new[] { "E", "Ceset taşı / bırak" }, new[] { "T", "Baygın muhafızı bağla" },
            new[] { "Space", "Plan modu (zaman durur)" }, new[] { "Enter", "Planı uygula / kartı kapat" },
            new[] { "Shift + 1/2/3", "Tek karakterin planını uygula" }, new[] { "Backspace", "Planları sil" },
            new[] { "Q (basılı)", "Göz: bütün görüş alanları" }, new[] { "H (basılı)", "Etkileşimleri vurgula" },
            new[] { "V", "Bütün konileri göster" }, new[] { "Oklar / ekran kenarı", "Kamerayı kaydır" },
            new[] { "Tekerlek", "Yakınlaştır" }, new[] { "N", "Hızlandır (3×)" },
            new[] { "F5 / K", "Hızlı kayıt" }, new[] { "F9 / L", "Hızlı yükleme" },
            new[] { "J", "Bilgi defteri" }, new[] { "I", "Bilgi kartlarını aç / kapat" },
            new[] { "M", "Müzik aç / kapat" }, new[] { "F1", "Yardım" }, new[] { "Esc / P", "Duraklat" },
        };
    }
}
