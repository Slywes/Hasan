using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// Gri kutu aşaması için işlevsel arayüz (IMGUI). Yerleşim 10-arayuz-tasarimi.md ile aynı:
    /// sol kadro sütunu, sol alt büyük portre, alt orta yetenek çubuğu, üst sistem çubuğu, sağ üst bildirimler,
    /// alt ortada konuşma (fısıltı) altyazıları. Görsel dil dikey kesitte uGUI / UI Toolkit ile yeniden yapılacak.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        public PlayerController controller;

        GUIStyle box, label, small, big, button, toastStyle, center;
        Texture2D panelTex, accentTex, dimTex, planFrameTex, slowFrameTex;
        Rect abilityBarRect, portraitRect, topBarRect, partyRect;
        static readonly Color Gold = new Color(0.95f, 0.72f, 0.29f);
        static readonly Color Paper = new Color(0.93f, 0.87f, 0.78f);

        void Awake()
        {
            panelTex = Solid(new Color(0.06f, 0.08f, 0.13f, 0.82f));
            accentTex = Solid(new Color(0.95f, 0.72f, 0.29f, 0.9f));
            dimTex = Solid(new Color(0f, 0f, 0f, 0.55f));
            planFrameTex = Solid(new Color(0.5f, 0.7f, 1f, 0.8f));
            slowFrameTex = Solid(new Color(1f, 0.85f, 0.2f, 0.5f));
        }

        static Texture2D Solid(Color c) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t; }
        readonly System.Collections.Generic.Dictionary<Color, Texture2D> texCache = new System.Collections.Generic.Dictionary<Color, Texture2D>();
        Texture2D Tex(Color c) { Texture2D t; if (!texCache.TryGetValue(c, out t)) { t = Solid(c); texCache[c] = t; } return t; }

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
            return abilityBarRect.Contains(gui) || portraitRect.Contains(gui) || topBarRect.Contains(gui) || partyRect.Contains(gui);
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
            GUI.Label(new Rect(topBarRect.x + 10f, topBarRect.y + 5f, 540f, 22f), "Kaydet: F5 / K   ·   Yükle: F9 / L   ·   " + saveInfo + "   ·   Yardım: H", small);

            // ---- durum rozeti ----
            string status; Color sc;
            if (gm.AlarmActive) { status = "ALARM " + Mathf.CeilToInt(gm.AlarmTimer) + " sn"; sc = new Color(0.95f, 0.3f, 0.25f); }
            else if (gm.Alerted) { status = "Muhafızlar tetikte"; sc = new Color(1f, 0.75f, 0.3f); }
            else { status = "Fark edilmedin"; sc = new Color(0.55f, 0.9f, 0.55f); }
            GUI.Box(new Rect(W - 230f, 8f, 220f, 30f), GUIContent.none, box);
            GUI.Label(new Rect(W - 230f, 8f, 220f, 30f), status, new GUIStyle(center) { normal = { textColor = sc } });

            // ---- görev ----
            GUI.Box(new Rect(10f, 8f, 360f, 54f), GUIContent.none, box);
            GUI.Label(new Rect(20f, 12f, 340f, 20f), "GÖREV", new GUIStyle(small) { normal = { textColor = Gold }, fontStyle = FontStyle.Bold });
            GUI.Label(new Rect(20f, 30f, 340f, 30f), gm.HasDocument ? "✔ Defter alındı. Ekibi iskeledeki kayığa ulaştır." : gm.objectiveText, small);

            // ---- bildirimler ----
            float ty = 46f;
            foreach (var t in gm.Toasts)
            {
                Color c = t.kind == ToastKind.Alarm ? new Color(1f, 0.6f, 0.55f) : t.kind == ToastKind.Good ? new Color(0.65f, 0.95f, 0.6f) : t.kind == ToastKind.Warn ? new Color(1f, 0.82f, 0.45f) : Paper;
                GUI.Label(new Rect(W - 330f, ty, 320f, 28f), t.text, new GUIStyle(toastStyle) { normal = { background = panelTex, textColor = c } });
                ty += 32f;
            }

            // ---- sol kadro sütunu ----
            float py = 76f;
            partyRect = new Rect(10f, py, 170f, gm.Players.Count * 60f);
            for (int i = 0; i < gm.Players.Count; i++)
            {
                var p = gm.Players[i];
                if (p == null) continue;
                Rect r = new Rect(10f, py + i * 60f, 170f, 54f);
                if (p == u) GUI.DrawTexture(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), accentTex);
                GUI.Box(r, GUIContent.none, box);
                GUI.DrawTexture(new Rect(r.x + 6f, r.y + 6f, 42f, 42f), Tex(p.IsDead ? Color.gray : p.color));
                GUI.Label(new Rect(r.x + 6f, r.y + 6f, 42f, 42f), p.displayName.Substring(0, 1), new GUIStyle(center) { fontSize = 22, normal = { textColor = new Color(0.1f, 0.08f, 0.06f) } });
                GUI.Label(new Rect(r.x + 54f, r.y + 4f, 110f, 20f), (i + 1) + "  " + p.displayName, new GUIStyle(label) { fontStyle = FontStyle.Bold });
                for (int h = 0; h < p.maxHealth; h++) GUI.DrawTexture(new Rect(r.x + 54f + h * 16f, r.y + 26f, 12f, 5f), h < p.Health ? accentTex : dimTex);
                string ps = p.IsDead ? "Düştü" : controller.Planned.ContainsKey(p) ? "PLAN ✓" : p.InAction ? "Eylemde" : p.Crouched ? "Çömelmiş" : "";
                GUI.Label(new Rect(r.x + 54f, r.y + 33f, 110f, 18f), ps, small);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) controller.Select(p);
            }

            if (u != null)
            {
                // ---- sol alt büyük portre ----
                portraitRect = new Rect(10f, H - 130f, 230f, 120f);
                GUI.Box(portraitRect, GUIContent.none, box);
                GUI.DrawTexture(new Rect(20f, H - 120f, 64f, 64f), Tex(u.color));
                GUI.Label(new Rect(20f, H - 120f, 64f, 64f), u.displayName.Substring(0, 1), new GUIStyle(center) { fontSize = 34, normal = { textColor = new Color(0.1f, 0.08f, 0.06f) } });
                GUI.Label(new Rect(94f, H - 122f, 140f, 24f), u.displayName, big);
                GUI.Label(new Rect(94f, H - 98f, 140f, 20f), u.role, small);
                for (int i = 0; i < u.maxHealth; i++) GUI.DrawTexture(new Rect(94f + i * 22f, H - 74f, 18f, 7f), i < u.Health ? accentTex : dimTex);
                string st = u.IsDead ? "Düştü" : u.InAction ? "Eylemde" : u.Carrying.Count > 0 ? "Taşıyor (" + u.Carrying.Count + ")" : u.Crouched ? "Çömelmiş" : u.Running ? "Koşuyor" : "Ayakta";
                GUI.Label(new Rect(20f, H - 50f, 210f, 20f), st, small);
                if (u.InAction)
                {
                    GUI.DrawTexture(new Rect(20f, H - 28f, 210f, 6f), dimTex);
                    GUI.DrawTexture(new Rect(20f, H - 28f, 210f * u.ActionProgress, 6f), accentTex);
                }

                // ---- alt orta yetenek çubuğu ----
                string[] keys = { "A", "S", "D" };
                int nAb = Mathf.Min(3, u.abilities.Count);
                float bw = 100f, bh = 54f, gap = 6f; int n = nAb + 3;
                float totalW = n * bw + (n - 1) * gap + 20f;
                abilityBarRect = new Rect(W * 0.5f - totalW * 0.5f, H - bh - 30f, totalW, bh + 20f);
                GUI.Box(abilityBarRect, GUIContent.none, box);
                float x = abilityBarRect.x + 10f, y = abilityBarRect.y + 10f;
                for (int i = 0; i < nAb; i++)
                {
                    var a = u.abilities[i];
                    string extra = "";
                    if (u.CooldownLeft(i) > 0f) extra += " " + Mathf.CeilToInt(u.CooldownLeft(i)) + "s";
                    if (a.ammo >= 0) extra += " (" + u.AmmoLeft(i) + ")";
                    bool active = controller.TargetingAbility == i;
                    bool usable = u.CooldownLeft(i) <= 0f && (a.ammo < 0 || u.AmmoLeft(i) > 0);
                    GUI.enabled = usable || active;
                    if (AbilityButton(new Rect(x, y, bw, bh), keys[i], a.name + extra, active, a.description)) controller.BeginAbility(i);
                    GUI.enabled = true;
                    x += bw + gap;
                }
                if (AbilityButton(new Rect(x, y, bw, bh), "C", u.Crouched ? "Kalk" : "Çömel", u.Crouched, "Çizgili bölgede ve sandık arkasında çömelen görünmez.")) u.ToggleCrouch();
                x += bw + gap;
                if (AbilityButton(new Rect(x, y, bw, bh), "E", u.Carrying.Count > 0 ? "Bırak" : "Taşı", u.Carrying.Count > 0, "Cesedi taşı / bırak. Çuvala, sandığa ya da suya bırakılırsa gizlenir.")) controller.CarryKey();
                x += bw + gap;
                if (AbilityButton(new Rect(x, y, bw, bh), "Space", gm.PlanMode ? "Uygula" : "Plan", gm.PlanMode, "Zamanı durdur, her karaktere bir emir ver, hepsi aynı anda başlasın.")) controller.TogglePlan(gm);

                // tooltip
                if (!string.IsNullOrEmpty(GUI.tooltip))
                {
                    var tip = new GUIStyle(toastStyle) { wordWrap = true, fontSize = 12 };
                    GUI.Label(new Rect(abilityBarRect.x, abilityBarRect.y - 46f, abilityBarRect.width, 40f), GUI.tooltip, tip);
                }
            }

            // ---- konuşma altyazıları ----
            float sy = H - 150f;
            for (int i = Barks.Recent.Count - 1; i >= 0; i--)
            {
                var l = Barks.Recent[i];
                float age = Time.unscaledTime - l.time;
                float alpha = Mathf.Clamp01(1.4f - age / 4f);
                var ns = new GUIStyle(center) { alignment = TextAnchor.MiddleRight, fontSize = 15, normal = { textColor = new Color(l.color.r, l.color.g, l.color.b, alpha) } };
                var ts = new GUIStyle(center) { alignment = TextAnchor.MiddleLeft, fontSize = 15, fontStyle = l.whisper ? FontStyle.Italic : FontStyle.Normal,
                                                normal = { textColor = new Color(Paper.r, Paper.g, Paper.b, (l.whisper ? 0.7f : 1f) * alpha) } };
                GUI.Label(new Rect(W * 0.5f - 420f, sy, 160f, 24f), l.speaker + ":", ns);
                GUI.Label(new Rect(W * 0.5f - 252f, sy, 600f, 24f), l.whisper ? "(fısıltı) " + l.text : l.text, ts);
                sy -= 26f;
            }

            // ---- ipucu ----
            if (!string.IsNullOrEmpty(controller.Hint))
            {
                var hs = new GUIStyle(center) { normal = { textColor = controller.HintValid ? new Color(0.75f, 1f, 0.7f) : new Color(1f, 0.6f, 0.55f) } };
                GUI.Box(new Rect(W * 0.5f - 330f, 46f, 660f, 30f), GUIContent.none, box);
                GUI.Label(new Rect(W * 0.5f - 330f, 46f, 660f, 30f), controller.Hint, hs);
            }

            if (gm.PlanMode) Frame(planFrameTex);
            else if (gm.SlowMotion) Frame(slowFrameTex);

            if (controller.ShowHelp) DrawHelp(W, H);

            if (gm.GameOver) DrawEnd(W, H, "Görev Başarısız", "Ekipten biri düştü.\n\nF9 / L: son kayda dön   ·   R: baştan başla", new Color(1f, 0.55f, 0.5f), gm);
            else if (gm.Victory) DrawEnd(W, H, "Görev Tamamlandı", "Sevk defteri ele geçirildi.\n\nR: baştan başla", new Color(0.65f, 0.95f, 0.6f), gm);
        }

        bool AbilityButton(Rect r, string key, string text, bool active, string tip)
        {
            if (active) GUI.DrawTexture(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), accentTex);
            return GUI.Button(r, new GUIContent(text + "\n<" + key + ">", tip), button);
        }

        void Frame(Texture2D t)
        {
            float W = Screen.width, H = Screen.height, th = 5f;
            GUI.DrawTexture(new Rect(0, 0, W, th), t);
            GUI.DrawTexture(new Rect(0, H - th, W, th), t);
            GUI.DrawTexture(new Rect(0, 0, th, H), t);
            GUI.DrawTexture(new Rect(W - th, 0, th, H), t);
        }

        void DrawHelp(float W, float H)
        {
            Rect r = new Rect(W * 0.5f - 320f, H * 0.5f - 250f, 640f, 500f);
            GUI.Box(r, GUIContent.none, box);
            GUILayout.BeginArea(new Rect(r.x + 20f, r.y + 14f, r.width - 40f, r.height - 28f));
            GUILayout.Label("Kontroller", big);
            string[] rows =
            {
                "1 / 2 / 3: Haldun / Leyla / Hilmi (iki kez bas: kamerayı odakla) · Tab: sıradaki",
                "Sol tık: yürü / etkileşim / ceset al · Shift + sol tık: koş (gürültülü)",
                "A / S / D: seçili karakterin yetenekleri · Sağ tık / Esc: iptal",
                "C: çömel · E: ceset taşı / bırak · Space: Plan Modu",
                "F5 / K: kayıt · F9 / L: yükle · V: koniler · H: yardım",
                "Kamera: ok tuşları / ekran kenarı / orta tuş · Z / X: döndür · tekerlek: yakınlaştır · G: odakla",
                "",
                "Haldun: A Kanca (subaylar dahil) · S Kapış (bayılt) · D Nara (sese çek) · 2 ceset taşır",
                "Leyla: A Şapka iğnesi · S Kloroform · D Kolonya (alandakileri kör eder) · en hızlısı",
                "Hilmi: A Mauser (uzaktan, 3 mermi) · S Çalar saat (5 sn sonra çalar) · D Maymuncuk",
                "",
                "Çizgili bölgede çömelen görünmez. Saldırmak ve ateş etmek ayağa kaldırır.",
                "Muhafızın yanında karakterler fısıldar, dibindeyken susar.",
                "Plan Modu'nda her karaktere bir emir ver: Space ile hepsi aynı anda başlar."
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

        static string FormatAgo(float s) => s < 60f ? Mathf.FloorToInt(s) + " sn önce" : Mathf.FloorToInt(s / 60f) + " dk önce";
        static string FormatTime(float s) { int m = Mathf.FloorToInt(s / 60f), sec = Mathf.FloorToInt(s % 60f); return m + ":" + sec.ToString("00"); }
    }
}
