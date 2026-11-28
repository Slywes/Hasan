using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// Gri kutu aşaması için işlevsel arayüz (IMGUI). Yerleşim 10-arayuz-tasarimi.md ile aynı:
    /// sol alt portre, alt orta yetenek çubuğu, üst sistem çubuğu, sağ üst bildirimler.
    /// Görsel dil dikey kesitte uGUI / UI Toolkit ile yeniden yapılacak.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        public PlayerController controller;

        GUIStyle box, label, small, big, button, toastStyle, center;
        Texture2D panelTex, accentTex, dimTex;
        Rect abilityBarRect, portraitRect, topBarRect;
        static readonly Color Gold = new Color(0.95f, 0.72f, 0.29f);
        static readonly Color Paper = new Color(0.93f, 0.87f, 0.78f);

        void Awake()
        {
            panelTex = Solid(new Color(0.06f, 0.08f, 0.13f, 0.82f));
            accentTex = Solid(new Color(0.95f, 0.72f, 0.29f, 0.9f));
            dimTex = Solid(new Color(0f, 0f, 0f, 0.55f));
        }

        static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t;
        }

        void InitStyles()
        {
            if (box != null) return;
            box = new GUIStyle(GUI.skin.box) { normal = { background = panelTex }, padding = new RectOffset(10, 10, 8, 8) };
            label = new GUIStyle(GUI.skin.label) { fontSize = 14, normal = { textColor = Paper }, wordWrap = true };
            small = new GUIStyle(label) { fontSize = 12, normal = { textColor = new Color(0.75f, 0.72f, 0.66f) } };
            big = new GUIStyle(label) { fontSize = 20, fontStyle = FontStyle.Bold, normal = { textColor = Gold } };
            center = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, fontSize = 15, fontStyle = FontStyle.Bold };
            button = new GUIStyle(GUI.skin.button) { fontSize = 13, normal = { textColor = Paper }, hover = { textColor = Gold }, wordWrap = true };
            toastStyle = new GUIStyle(label) { fontSize = 14, padding = new RectOffset(10, 10, 6, 6), normal = { background = panelTex, textColor = Paper } };
        }

        public bool IsMouseOverHud(Vector2 screenMouse)
        {
            Vector2 gui = new Vector2(screenMouse.x, Screen.height - screenMouse.y);
            return abilityBarRect.Contains(gui) || portraitRect.Contains(gui) || topBarRect.Contains(gui);
        }

        void OnGUI()
        {
            var gm = GameManager.Instance;
            if (gm == null || controller == null) return;
            InitStyles();
            var u = controller.Selected;
            float W = Screen.width, H = Screen.height;

            // ---- üst sistem çubuğu ----
            string saveInfo = gm.LastSaveRealtime < 0f ? "Henüz kayıt yok" : "Son kayıt: " + FormatAgo(Time.realtimeSinceStartup - gm.LastSaveRealtime);
            topBarRect = new Rect(W * 0.5f - 280f, 8f, 560f, 30f);
            GUI.Box(topBarRect, GUIContent.none, box);
            GUI.Label(new Rect(topBarRect.x + 10f, topBarRect.y + 5f, 540f, 22f),
                "Kaydet: F5 / K   ·   Yükle: F9 / L   ·   " + saveInfo + "   ·   Yardım: H", small);

            // ---- durum rozeti ----
            string status; Color sc;
            if (gm.AlarmActive) { status = "ALARM " + Mathf.CeilToInt(gm.AlarmTimer) + " sn"; sc = new Color(0.95f, 0.3f, 0.25f); }
            else if (gm.Alerted) { status = "Muhafızlar tetikte"; sc = new Color(1f, 0.75f, 0.3f); }
            else { status = "Fark edilmedin"; sc = new Color(0.55f, 0.9f, 0.55f); }
            var stStyle = new GUIStyle(center) { normal = { textColor = sc } };
            GUI.Box(new Rect(W - 230f, 8f, 220f, 30f), GUIContent.none, box);
            GUI.Label(new Rect(W - 230f, 8f, 220f, 30f), status, stStyle);

            // ---- görev ----
            GUI.Box(new Rect(10f, 8f, 360f, 54f), GUIContent.none, box);
            GUI.Label(new Rect(20f, 12f, 340f, 20f), "GÖREV", new GUIStyle(small) { normal = { textColor = Gold }, fontStyle = FontStyle.Bold });
            GUI.Label(new Rect(20f, 30f, 340f, 30f), gm.HasDocument ? "✔ Defter alındı. İskeledeki kayığa ulaş." : gm.objectiveText, small);

            // ---- bildirimler ----
            float ty = 46f;
            foreach (var t in gm.Toasts)
            {
                Color c = t.kind == ToastKind.Alarm ? new Color(1f, 0.6f, 0.55f) : t.kind == ToastKind.Good ? new Color(0.65f, 0.95f, 0.6f) : t.kind == ToastKind.Warn ? new Color(1f, 0.82f, 0.45f) : Paper;
                var ts = new GUIStyle(toastStyle) { normal = { background = panelTex, textColor = c } };
                GUI.Label(new Rect(W - 330f, ty, 320f, 28f), t.text, ts);
                ty += 32f;
            }

            if (u != null)
            {
                // ---- sol alt portre ----
                portraitRect = new Rect(10f, H - 130f, 230f, 120f);
                GUI.Box(portraitRect, GUIContent.none, box);
                GUI.DrawTexture(new Rect(20f, H - 120f, 64f, 64f), accentTex);
                GUI.Label(new Rect(20f, H - 120f, 64f, 64f), u.displayName.Substring(0, 1), new GUIStyle(center) { fontSize = 34, normal = { textColor = new Color(0.1f, 0.08f, 0.06f) } });
                GUI.Label(new Rect(94f, H - 122f, 140f, 24f), u.displayName, big);
                GUI.Label(new Rect(94f, H - 98f, 140f, 20f), u.role, small);
                for (int i = 0; i < u.maxHealth; i++)
                    GUI.DrawTexture(new Rect(94f + i * 22f, H - 74f, 18f, 7f), i < u.Health ? accentTex : dimTex);
                string st = u.IsDead ? "Düştü" : u.InAction ? "Eylemde" : u.Carrying.Count > 0 ? "Taşıyor (" + u.Carrying.Count + ")" : u.Crouched ? "Çömelmiş" : u.Running ? "Koşuyor" : "Ayakta";
                GUI.Label(new Rect(20f, H - 50f, 210f, 20f), st, small);
                if (u.InAction)
                {
                    GUI.DrawTexture(new Rect(20f, H - 28f, 210f, 6f), dimTex);
                    GUI.DrawTexture(new Rect(20f, H - 28f, 210f * u.ActionProgress, 6f), accentTex);
                }

                // ---- alt orta yetenek çubuğu ----
                float bw = 96f, bh = 54f, gap = 6f; int n = 6;
                float totalW = n * bw + (n - 1) * gap + 20f;
                abilityBarRect = new Rect(W * 0.5f - totalW * 0.5f, H - bh - 30f, totalW, bh + 20f);
                GUI.Box(abilityBarRect, GUIContent.none, box);
                float x = abilityBarRect.x + 10f, y = abilityBarRect.y + 10f;
                if (AbilityButton(new Rect(x, y, bw, bh), "1", "Kanca", controller.Mode == Targeting.Lethal)) controller.ToggleMode(Targeting.Lethal);
                x += bw + gap;
                if (AbilityButton(new Rect(x, y, bw, bh), "2", "Kapış", controller.Mode == Targeting.Knockout)) controller.ToggleMode(Targeting.Knockout);
                x += bw + gap;
                string shoutLabel = u.ShoutCooldownLeft > 0f ? "Nara " + Mathf.CeilToInt(u.ShoutCooldownLeft) + "s" : "Nara";
                if (AbilityButton(new Rect(x, y, bw, bh), "3", shoutLabel, controller.Mode == Targeting.Shout)) controller.ToggleMode(Targeting.Shout);
                x += bw + gap;
                if (AbilityButton(new Rect(x, y, bw, bh), "C", u.Crouched ? "Kalk" : "Çömel", u.Crouched)) u.ToggleCrouch();
                x += bw + gap;
                if (AbilityButton(new Rect(x, y, bw, bh), "E", u.Carrying.Count > 0 ? "Bırak" : "Taşı", u.Carrying.Count > 0)) controller.CarryKey();
                x += bw + gap;
                if (AbilityButton(new Rect(x, y, bw, bh), "Space", gm.PlanMode ? "Uygula" : "Plan", gm.PlanMode)) controller.TogglePlan(gm);
            }

            // ---- ipucu ----
            if (!string.IsNullOrEmpty(controller.Hint))
            {
                var hs = new GUIStyle(center) { normal = { textColor = controller.HintValid ? new Color(0.75f, 1f, 0.7f) : new Color(1f, 0.6f, 0.55f) } };
                GUI.Box(new Rect(W * 0.5f - 300f, 46f, 600f, 30f), GUIContent.none, box);
                GUI.Label(new Rect(W * 0.5f - 300f, 46f, 600f, 30f), controller.Hint, hs);
            }

            // ---- Plan Modu ve ağır çekim çerçeveleri ----
            if (gm.PlanMode) Frame(new Color(0.5f, 0.7f, 1f, 0.8f));
            else if (gm.SlowMotion) Frame(new Color(1f, 0.85f, 0.2f, 0.5f));

            // ---- yardım ----
            if (controller.ShowHelp) DrawHelp(W, H);

            // ---- sonuç ekranları ----
            if (gm.GameOver) DrawEnd(W, H, "Görev Başarısız", (u != null ? u.displayName : "Karakter") + " düştü.\n\nF9 / L: son kayda dön   ·   R: baştan başla", new Color(1f, 0.55f, 0.5f), gm);
            else if (gm.Victory) DrawEnd(W, H, "Görev Tamamlandı", "Sevk defteri ele geçirildi.\n\nR: baştan başla", new Color(0.65f, 0.95f, 0.6f), gm);
        }

        bool AbilityButton(Rect r, string key, string text, bool active)
        {
            if (active) GUI.DrawTexture(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), accentTex);
            bool clicked = GUI.Button(r, text + "\n<" + key + ">", button);
            return clicked;
        }

        Texture2D planFrameTex, slowFrameTex;

        void Frame(Color c)
        {
            if (planFrameTex == null) planFrameTex = Solid(new Color(0.5f, 0.7f, 1f, 0.8f));
            if (slowFrameTex == null) slowFrameTex = Solid(new Color(1f, 0.85f, 0.2f, 0.5f));
            var t = c.b > 0.5f ? planFrameTex : slowFrameTex;
            float W = Screen.width, H = Screen.height, th = 5f;
            GUI.DrawTexture(new Rect(0, 0, W, th), t);
            GUI.DrawTexture(new Rect(0, H - th, W, th), t);
            GUI.DrawTexture(new Rect(0, 0, th, H), t);
            GUI.DrawTexture(new Rect(W - th, 0, th, H), t);
        }

        void DrawHelp(float W, float H)
        {
            Rect r = new Rect(W * 0.5f - 300f, H * 0.5f - 230f, 600f, 460f);
            GUI.Box(r, GUIContent.none, box);
            GUILayout.BeginArea(new Rect(r.x + 20f, r.y + 14f, r.width - 40f, r.height - 28f));
            GUILayout.Label("Kontroller", big);
            string[] rows =
            {
                "Sol tık: yürü · Shift + sol tık: koş (gürültülü!)",
                "1: Kanca (öldürücü, subaylar dahil) · 2: Kapış (bayıltma) · 3: Nara (dikkat dağıtma)",
                "C: çömel / kalk · E: ceset taşı / bırak (en fazla 2)",
                "Space: Plan Modu (zaman durur, emir ver, Space ile uygula)",
                "F5 / K: hızlı kayıt · F9 / L: hızlı yükle",
                "WASD: kamerayı kaydır · Z / X: döndür · Tekerlek: yakınlaştır · Orta tuş: sürükle · F: odaklan",
                "V: tüm koniler / sadece fare altındaki · Sağ tık / Esc: iptal",
                "",
                "Düz renkli koni: her durumda görülürsün.",
                "Çizgili bölge: çömelirsen görünmezsin. Saldırmak seni ayağa kaldırır.",
                "Sandık arkası çömelen karakteri gizler. Çuval yığınının içinde çömelen görünmez.",
                "Sarı dolum sana ulaşırsa alarm çalar. Zaman yavaşlar: kaçmak için fırsatın var.",
                "Ceset bulunursa alarm. Çuvala, sandığa ya da suya sakla.",
                "Vinçteki sandık bir kaza fırsatı: kolu çek."
            };
            foreach (var s in rows) GUILayout.Label(s, label);
            GUILayout.EndArea();
        }

        void DrawEnd(float W, float H, string title, string body, Color c, GameManager gm)
        {
            GUI.DrawTexture(new Rect(0, 0, W, H), dimTex);
            Rect r = new Rect(W * 0.5f - 260f, H * 0.5f - 130f, 520f, 260f);
            GUI.Box(r, GUIContent.none, box);
            GUI.Label(new Rect(r.x, r.y + 20f, r.width, 36f), title, new GUIStyle(center) { fontSize = 26, normal = { textColor = c } });
            GUI.Label(new Rect(r.x + 30f, r.y + 70f, r.width - 60f, 80f), body, new GUIStyle(center) { fontStyle = FontStyle.Normal });
            string stats = "Süre: " + FormatTime(gm.PlayTime) + "   ·   Alarm: " + gm.AlarmCount + "   ·   Etkisiz: " + gm.TakedownCount;
            GUI.Label(new Rect(r.x, r.y + 190f, r.width, 30f), stats, new GUIStyle(center) { fontSize = 13, fontStyle = FontStyle.Normal, normal = { textColor = Paper } });
        }

        static string FormatAgo(float s)
        {
            if (s < 60f) return Mathf.FloorToInt(s) + " sn önce";
            return Mathf.FloorToInt(s / 60f) + " dk önce";
        }

        static string FormatTime(float s)
        {
            int m = Mathf.FloorToInt(s / 60f), sec = Mathf.FloorToInt(s % 60f);
            return m + ":" + sec.ToString("00");
        }
    }
}
