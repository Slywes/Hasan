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
        [Tooltip("Sinematik sırasında arayüzü gizler")]
        public bool hidden = false;
        [Tooltip("Demo haritasının bağlama duyarlı bilgi kartları (prologda öğretici yöneticisi kullanılır)")]
        public bool demoHints = true;

        GUIStyle box, label, small, big, button, toastStyle, center;
        Texture2D panelTex, accentTex, dimTex, planFrameTex, slowFrameTex;
        Rect abilityBarRect, portraitRect, topBarRect, partyRect, cardRect, journalRect;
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

        void Start()
        {
            // Demo haritasının bağlama duyarlı bilgi kartı tetikleri
            var th = GetComponent<TutorialHints>();
            if (th == null && demoHints) th = gameObject.AddComponent<TutorialHints>();
            if (th != null && th.controller == null) th.controller = controller;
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
            return abilityBarRect.Contains(gui) || portraitRect.Contains(gui) || topBarRect.Contains(gui) || partyRect.Contains(gui)
                   || (InfoCards.Current != null && cardRect.Contains(gui)) || (controller.ShowJournal && journalRect.Contains(gui));
        }

        void OnGUI()
        {
            var gm = GameManager.Instance;
            if (gm == null || controller == null || hidden) return;
            InitStyles();
            var u = controller.Selected;
            float W = Screen.width, H = Screen.height;

            // ---- üst sistem çubuğu ----
            string saveInfo = gm.LastSaveRealtime < 0f ? "Henüz kayıt yok" : "Son kayıt: " + FormatAgo(Time.realtimeSinceStartup - gm.LastSaveRealtime);
            topBarRect = new Rect(W * 0.5f - 280f, 8f, 560f, 30f);
            GUI.Box(topBarRect, GUIContent.none, box);
            GUI.Label(new Rect(topBarRect.x + 10f, topBarRect.y + 5f, 540f, 22f), "Kaydet: F5 / K   ·   Yükle: F9 / L   ·   " + saveInfo + "   ·   Yardım: F1   ·   Vurgula: H   ·   Göz: Q", small);

            // ---- durum rozeti ----
            string status; Color sc;
            if (gm.AlarmActive) { status = "ALARM " + Mathf.CeilToInt(gm.AlarmTimer) + " sn"; sc = new Color(0.95f, 0.3f, 0.25f); }
            else if (gm.Alerted) { status = "Muhafızlar tetikte"; sc = new Color(1f, 0.75f, 0.3f); }
            else { status = "Fark edilmedin"; sc = new Color(0.55f, 0.9f, 0.55f); }
            GUI.Box(new Rect(W - 230f, 8f, 220f, 30f), GUIContent.none, box);
            GUI.Label(new Rect(W - 230f, 8f, 220f, 30f), status, new GUIStyle(center) { normal = { textColor = sc } });

            // ---- yoklama ve çan ----
            string roll; Color rc;
            if (gm.Officer == null) { roll = "Yoklama yok (subay etkisiz)"; rc = new Color(0.55f, 0.9f, 0.55f); }
            else if (gm.AlarmActive) { roll = "Yoklama: alarmda bekliyor"; rc = Paper; }
            else { roll = "Yoklama: " + FormatTime(Mathf.Max(0f, gm.RollCallTimer)); rc = gm.RollCallTimer < 15f ? new Color(1f, 0.6f, 0.4f) : Paper; }
            string bell; Color bc;
            if (gm.Bell == null) { bell = ""; bc = Paper; }
            else if (gm.BellRung) { bell = "Çan: ÇALDI"; bc = new Color(1f, 0.4f, 0.35f); }
            else if (!gm.Bell.Usable) { bell = "Çan: ipi kesik"; bc = new Color(0.55f, 0.9f, 0.55f); }
            else { bell = "Çan: hazır"; bc = Paper; }
            GUI.Box(new Rect(W - 230f, 40f, 220f, bell == "" ? 24f : 44f), GUIContent.none, box);
            GUI.Label(new Rect(W - 222f, 42f, 210f, 20f), roll, new GUIStyle(small) { normal = { textColor = rc } });
            if (bell != "") GUI.Label(new Rect(W - 222f, 62f, 210f, 20f), bell, new GUIStyle(small) { normal = { textColor = bc } });

            DrawWorldMarkers(gm);

            // ---- koşucu uyarısı ----
            var runner = gm.Runner;
            if (runner != null && gm.Bell != null)
            {
                Vector3 d = gm.Bell.InteractPosition - runner.transform.position; d.y = 0f;
                bool blink = Mathf.Repeat(Time.unscaledTime, 0.6f) < 0.4f;
                GUI.Box(new Rect(W * 0.5f - 230f, 82f, 460f, 32f), GUIContent.none, box);
                GUI.Label(new Rect(W * 0.5f - 230f, 82f, 460f, 32f), "MUHAFIZ ÇANA KOŞUYOR · " + Mathf.CeilToInt(d.magnitude) + " m · DURDUR!",
                          new GUIStyle(center) { normal = { textColor = blink ? new Color(1f, 0.35f, 0.3f) : new Color(1f, 0.75f, 0.6f) } });
            }

            // ---- görev ----
            GUI.Box(new Rect(10f, 8f, 360f, 54f), GUIContent.none, box);
            GUI.Label(new Rect(20f, 12f, 340f, 20f), "GÖREV", new GUIStyle(small) { normal = { textColor = Gold }, fontStyle = FontStyle.Bold });
            GUI.Label(new Rect(20f, 30f, 340f, 30f), gm.HasDocument ? "✔ Defter alındı. Ekibi iskeledeki kayığa ulaştır." : gm.objectiveText, small);

            // ---- bildirimler ----
            float ty = 90f;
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
                string ps = p.IsDead ? "Düştü" : controller.Planned.ContainsKey(p) ? "PLAN hazır · Shift+" + (i + 1) : p.InAction ? "Eylemde" : p.Crouched ? "Çömelmiş" : "";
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
                string[] keys = { "A", "S", "D", "F" };
                int nAb = Mathf.Min(4, u.abilities.Count);
                float bw = 100f, bh = 54f, gap = 6f; int n = nAb + 4;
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
                if (AbilityButton(new Rect(x, y, bw, bh), "T", "Bağla", false, "Yakındaki (8 m) baygın muhafızı bağla: ayılsa da kımıldayamaz.")) controller.TieKey();
                x += bw + gap;
                bool planReady = controller.Planned.Count > 0;
                if (planReady && !gm.PlanMode)
                {
                    if (AbilityButton(new Rect(x, y, bw, bh), "Enter", "Uygula (" + controller.Planned.Count + ")", true, "Bekleyen planı şimdi uygula. Shift + 1/2/3: tek karakter. Backspace: sil.")) controller.ExecuteAll(gm);
                }
                else if (AbilityButton(new Rect(x, y, bw, bh), "Space", gm.PlanMode ? "Planı kapat" : "Plan", gm.PlanMode, "Zamanı durdur, her karaktere bir emir ver. Plan saklanır: doğru anda Enter ile hepsi aynı anda başlar.")) controller.TogglePlan(gm);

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

            DrawEnemyCard(gm);
            DrawInfoCard(W, H);
            if (controller.ShowJournal) DrawJournal(W, H);

            if (gm.PlanMode) Frame(planFrameTex);
            else if (gm.SlowMotion) Frame(slowFrameTex);

            if (controller.ShowHelp) DrawHelp(W, H);

            if (gm.GameOver && !gm.SuppressEndScreen) DrawEnd(W, H, "Görev Başarısız", "Ekipten biri düştü.\n\nF9 / L: son kayda dön   ·   R: baştan başla", new Color(1f, 0.55f, 0.5f), gm);
            else if (gm.Victory && !gm.SuppressEndScreen) DrawEnd(W, H, gm.victoryTitle, gm.victoryBody, new Color(0.65f, 0.95f, 0.6f), gm);
        }

        /// <summary>Baş üstü işaretleri: ? araştırıyor, ! alarmda, ÇAN koşucu, kör, uyuyan için ayılma sayacı.</summary>
        void DrawWorldMarkers(GameManager gm)
        {
            Camera cam = controller.cam;
            if (cam == null) return;
            foreach (var e in gm.Enemies)
            {
                if (e == null || e.Sunk || e.CarriedBy != null) continue;
                string mark = null; Color c = Paper;
                if (e.IsDown)
                {
                    if (!e.IsUnconscious) continue;
                    mark = "z " + Mathf.CeilToInt(e.WakeTimeLeft); c = new Color(0.7f, 0.8f, 1f);
                }
                else if (e.IsStaggered) { mark = "SERSEM " + Mathf.CeilToInt(e.VulnerableTimeLeft); c = new Color(1f, 0.35f, 0.3f); }
                else if (e.IsBlind) { mark = "kör " + Mathf.CeilToInt(e.VulnerableTimeLeft); c = new Color(0.9f, 0.85f, 1f); }
                else if (e.State == EnemyState.RunToBell) { mark = "ÇAN!"; c = new Color(1f, 0.3f, 0.25f); }
                else if (e.State == EnemyState.Alarm) { mark = "!"; c = new Color(1f, 0.35f, 0.3f); }
                else if (e.State == EnemyState.Investigate) { mark = e.IsRelighting ? "fener" : "?"; c = new Color(1f, 0.8f, 0.3f); }
                // Hedeflenen yeteneğin halkasındaki muhafızlar: "duyar"
                if (!e.IsDown && controller.PreviewRadius > 0.01f)
                {
                    Vector3 dd = e.transform.position - controller.PreviewCenter; dd.y = 0f;
                    if (dd.magnitude <= controller.PreviewRadius * Traits.HearingMul(e.trait)) { mark = (mark != null ? mark + " " : "") + "duyar"; c = new Color(0.55f, 0.8f, 1f); }
                }
                if (controller.HighlightHeld && mark == null && !e.IsDown) { mark = e.DisplayName + (e.elite ? "" : " · " + Traits.Name(e.trait)); c = new Color(0.9f, 0.9f, 0.9f); }
                if (mark == null) continue;
                Vector3 sp = cam.WorldToScreenPoint(e.transform.position + Vector3.up * (e.IsDown ? 0.9f : 2.4f));
                if (sp.z <= 0f) continue;
                var st = new GUIStyle(center) { fontSize = mark.Length > 2 ? 13 : 20, normal = { textColor = c } };
                var sh = new GUIStyle(st) { normal = { textColor = new Color(0f, 0f, 0f, 0.8f) } };
                Rect r = new Rect(sp.x - 80f, Screen.height - sp.y - 14f, 160f, 28f);
                GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), mark, sh);
                GUI.Label(r, mark, st);
            }
            if (gm.Reinforcements != null)
            {
                var rp = gm.Reinforcements;
                Label3D(cam, rp.transform.position + Vector3.up * 3.2f, rp.Spawned ? rp.label + " · takviye çıktı" : rp.label + " · çan çalarsa " + rp.count + " asker",
                        rp.Spawned ? new Color(1f, 0.5f, 0.45f) : new Color(0.85f, 0.75f, 0.6f), new GUIStyle(small) { fontSize = 12, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold });
            }
            if (controller.HighlightHeld) DrawHighlights(gm, cam);
            if (controller.EyeActive) DrawEyeSummary(cam);
        }

        /// <summary>H: etkileşimli nesneler ve saklanma yerleri etiketlenir (Desperados / Shadow Tactics vurgulama tuşu).</summary>
        void DrawHighlights(GameManager gm, Camera cam)
        {
            var st = new GUIStyle(small) { fontSize = 12, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            foreach (var it in gm.Interactables)
            {
                if (it == null || !it.isActiveAndEnabled) continue;
                bool usable = controller.Selected != null && it.CanUse(controller.Selected);
                Label3D(cam, it.InteractPosition + Vector3.up * 1.2f, it.label, usable ? new Color(0.5f, 0.95f, 0.55f) : new Color(0.75f, 0.72f, 0.66f), st);
            }
            foreach (var h in HidingSpot.All)
            {
                if (h == null) continue;
                Label3D(cam, h.transform.position + Vector3.up * 0.9f, h.kind == HidingKind.Water ? "Su (ceset batar)" : h.label + (h.kind == HidingKind.Concealment ? " · saklan" : " · ceset sakla"), new Color(0.55f, 0.8f, 1f), st);
            }
            foreach (var e in gm.Enemies)
            {
                if (e == null || !e.IsDown || e.Sunk || e.CarriedBy != null) continue;
                Label3D(cam, e.transform.position + Vector3.up * 0.6f, e.Hidden ? "(saklı)" : e.IsDead ? "Ceset" : e.Tied ? "Bağlı" : "Baygın", e.Hidden ? new Color(0.6f, 0.6f, 0.6f) : new Color(1f, 0.6f, 0.5f), st);
            }
        }

        void DrawEyeSummary(Camera cam)
        {
            Vector3 sp = cam.WorldToScreenPoint(controller.EyePoint + Vector3.up * 0.4f);
            if (sp.z <= 0f) return;
            int crouch = 0; foreach (var h in controller.EyeHits) if (h.crouched) crouch++;
            string t = controller.EyeHits.Count == 0 ? "Kimse görmüyor" : controller.EyeHits.Count + " muhafız görüyor" + (crouch > 0 ? " · " + crouch + " tanesi çömelmişi de" : " · çömelirsen görünmezsin");
            Color c = controller.EyeHits.Count == 0 ? new Color(0.6f, 1f, 0.6f) : crouch > 0 ? new Color(1f, 0.5f, 0.45f) : new Color(1f, 0.85f, 0.4f);
            var st = new GUIStyle(center) { fontSize = 14, normal = { textColor = c } };
            Rect r = new Rect(sp.x - 170f, Screen.height - sp.y + 16f, 340f, 24f);
            GUI.DrawTexture(r, Tex(new Color(0f, 0f, 0f, 0.6f)));
            GUI.Label(r, t, st);
        }

        void Label3D(Camera cam, Vector3 world, string text, Color c, GUIStyle st)
        {
            Vector3 sp = cam.WorldToScreenPoint(world);
            if (sp.z <= 0f) return;
            Vector2 size = st.CalcSize(new GUIContent(text));
            Rect r = new Rect(sp.x - size.x * 0.5f - 6f, Screen.height - sp.y - 10f, size.x + 12f, 20f);
            GUI.DrawTexture(r, Tex(new Color(0f, 0f, 0f, 0.55f)));
            var s2 = new GUIStyle(st) { normal = { textColor = c } };
            GUI.Label(r, text, s2);
        }

        /// <summary>
        /// Bilgi kartı: sol orta, orta boy (ekran genişliğinin ~%30'u, 400–540 px). Soldan kayarak girer, sonunda solar.
        /// </summary>
        void DrawInfoCard(float W, float H)
        {
            var c = InfoCards.Current;
            if (c == null) { cardRect = Rect.zero; return; }
            float w = Mathf.Clamp(W * 0.3f, 400f, 540f);
            float inner = w - 36f;
            var titleSt = new GUIStyle(label) { fontSize = 19, fontStyle = FontStyle.Bold, normal = { textColor = Gold } };
            var bodySt = new GUIStyle(label) { fontSize = 15 };
            var keySt = new GUIStyle(small) { fontSize = 13, normal = { textColor = new Color(Gold.r, Gold.g, Gold.b, 0.9f) } };
            float bodyH = bodySt.CalcHeight(new GUIContent(c.body), inner);
            float keyH = string.IsNullOrEmpty(c.keys) ? 0f : keySt.CalcHeight(new GUIContent(c.keys), inner) + 6f;
            float h = 18f + 18f + 30f + bodyH + 6f + keyH + 26f;
            float age = InfoCards.CurrentAge;
            float slide = Mathf.Clamp01(age / 0.25f);
            float fade = Mathf.Clamp01((InfoCards.Duration - age) / 0.6f);
            float x = 14f - (1f - slide) * (w + 20f);
            float y = Mathf.Max(partyRect.yMax + 14f, H * 0.36f);
            if (y + h > H - 150f) y = Mathf.Max(80f, H - 150f - h);
            cardRect = new Rect(x, y, w, h);

            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, fade);
            GUI.DrawTexture(cardRect, Tex(new Color(0.05f, 0.07f, 0.11f, 0.92f)));
            Color cat = InfoCards.CategoryColor(c.category);
            GUI.DrawTexture(new Rect(x, y, 5f, h), Tex(cat));
            float cx = x + 20f, cy = y + 12f;
            GUI.Label(new Rect(cx, cy, inner, 18f), InfoCards.CategoryLabel(c.category), new GUIStyle(small) { fontSize = 11, fontStyle = FontStyle.Bold, normal = { textColor = cat } });
            cy += 18f;
            GUI.Label(new Rect(cx, cy, inner, 28f), c.title, titleSt);
            cy += 30f;
            GUI.Label(new Rect(cx, cy, inner, bodyH), c.body, bodySt);
            cy += bodyH + 6f;
            if (keyH > 0f) GUI.Label(new Rect(cx, cy, inner, keyH), c.keys, keySt);
            // süre çubuğu ve kapatma satırı
            GUI.DrawTexture(new Rect(x + 5f, y + h - 3f, (w - 5f) * Mathf.Clamp01(1f - age / InfoCards.Duration), 3f), Tex(new Color(cat.r, cat.g, cat.b, 0.6f)));
            GUI.Label(new Rect(cx, y + h - 22f, inner, 18f), "Enter / tık: anladım   ·   J: bilgi defteri   ·   I: kartları kapat",
                      new GUIStyle(small) { fontSize = 11, alignment = TextAnchor.MiddleRight, normal = { textColor = new Color(0.7f, 0.68f, 0.62f) } });
            GUI.color = prev;
            if (Event.current.type == EventType.MouseDown && cardRect.Contains(Event.current.mousePosition)) { InfoCards.Dismiss(); Event.current.Use(); }
        }

        Vector2 journalScroll;
        void DrawJournal(float W, float H)
        {
            journalRect = new Rect(W * 0.5f - 360f, H * 0.5f - 300f, 720f, 600f);
            GUI.Box(journalRect, GUIContent.none, box);
            GUILayout.BeginArea(new Rect(journalRect.x + 20f, journalRect.y + 14f, journalRect.width - 40f, journalRect.height - 28f));
            GUILayout.Label("Bilgi Defteri", big);
            GUILayout.Label(InfoCards.Journal.Count == 0 ? "Henüz kart yok." : "Görülen kartlar (" + InfoCards.Journal.Count + ") · J / Esc: kapat · I: kartlar " + (InfoCards.Enabled ? "açık" : "kapalı"), small);
            journalScroll = GUILayout.BeginScrollView(journalScroll);
            for (int i = InfoCards.Journal.Count - 1; i >= 0; i--)
            {
                var c = InfoCards.Journal[i];
                GUILayout.Space(8f);
                GUILayout.Label(InfoCards.CategoryLabel(c.category) + " · " + c.title, new GUIStyle(label) { fontStyle = FontStyle.Bold, normal = { textColor = InfoCards.CategoryColor(c.category) } });
                GUILayout.Label(c.body, label);
                if (!string.IsNullOrEmpty(c.keys)) GUILayout.Label(c.keys, new GUIStyle(small) { normal = { textColor = Gold } });
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        /// <summary>İmleç bir muhafızın üstündeyken: tür, kişilik, ne yaptığı.</summary>
        void DrawEnemyCard(GameManager gm)
        {
            Enemy e = controller.HoverEnemy != null ? controller.HoverEnemy : controller.HoverBody;
            if (e == null) return;
            Vector2 m = GameInput.MousePosition;
            float x = Mathf.Min(m.x + 22f, Screen.width - 330f), y = Mathf.Clamp(Screen.height - m.y + 18f, 0f, Screen.height - 120f);
            string head = e.DisplayName + (e.elite ? "" : " · " + Traits.Name(e.trait));
            string body = e.elite ? "Naraya, saate ve taşa kanmaz, sadece başını çevirir. Kanca dışında yakın dövüş işlemez: önce tüfekle sersemlet ya da kolonyayla kör et. Yoklamayı o yapar."
                                  : (e.stationary ? "Sabit nöbetçi: yem seslerine gitmez, sadece başını çevirir. " : "") + Traits.Description(e.trait);
            float bh2 = small.CalcHeight(new GUIContent(body), 300f);
            var stSt = new GUIStyle(small) { normal = { textColor = Gold } };
            float sh2 = stSt.CalcHeight(new GUIContent("Durum: " + e.StateLabel), 300f);
            Rect r = new Rect(x, Mathf.Min(y, Screen.height - (40f + bh2 + sh2)), 320f, 36f + bh2 + sh2);
            GUI.Box(r, GUIContent.none, box);
            GUI.Label(new Rect(r.x + 10f, r.y + 6f, 300f, 20f), head, new GUIStyle(label) { fontStyle = FontStyle.Bold, normal = { textColor = e.elite ? Gold : Paper } });
            GUI.Label(new Rect(r.x + 10f, r.y + 26f, 300f, bh2), body, small);
            GUI.Label(new Rect(r.x + 10f, r.y + 28f + bh2, 300f, sh2), "Durum: " + e.StateLabel, stSt);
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
            float hh = Mathf.Min(760f, H - 30f); Rect r = new Rect(W * 0.5f - 380f, H * 0.5f - hh * 0.5f, 760f, hh);
            GUI.Box(r, GUIContent.none, box);
            GUILayout.BeginArea(new Rect(r.x + 20f, r.y + 14f, r.width - 40f, r.height - 28f));
            GUILayout.Label("Kontroller", big);
            string[] rows =
            {
                "1 / 2 / 3: Haldun / Leyla / Hilmi (iki kez bas: kamerayı odakla) · Tab: sıradaki",
                "Sol tık: yürü / etkileşim / ceset al · Shift + sol tık: koş (gürültülü)",
                "A / S / D / F: seçili karakterin yetenekleri · Sağ tık / Esc: iptal",
                "C: çömel · E: ceset taşı / bırak · T: baygını bağla · Space: Plan Modu",
                "J: bilgi defteri · I: bilgi kartlarını aç / kapat · Enter: kartı kapat",
                "F5 / K: kayıt · F9 / L: yükle · V: koniler · F1: yardım · H (basılı): vurgula · Q (basılı): göz işareti · F8: tekrar testi",
                "Kamera: ok tuşları / ekran kenarı / orta tuş · Z / X: döndür · tekerlek: yakınlaştır · G: odakla",
                "",
                "Haldun: A Kanca (subaylar dahil) · S Kapış (bayılt) · D Nara (sese çek) · F Taş (baktırır) · 2 ceset taşır",
                "Leyla: A Şapka iğnesi · S Kloroform · D Kolonya (kör eder) · F Sargı (iyileştirir) · en hızlısı",
                "Hilmi: A Mauser (subayı sersemletir) · S Çalar saat · D Maymuncuk · F Bozuk para (baktırır)",
                "",
                "Çizgili bölgede çömelen görünmez. Saldırmak ve ateş etmek ayağa kaldırır.",
                "Muhafızın yanında karakterler fısıldar, dibindeyken susar.",
                "Plan Modu: Space ile aç, her karaktere bir emir ver. Plan saklanır: Enter hepsini, Shift + 1/2/3 tek karakteri uygular, Backspace siler.",
                "Subay: kanca dışında yakın dövüş işlemez. Tüfekle sersemlet ya da kolonyayla kör et, süre bitmeden herkes indirebilir.",
                "Ayılan muhafız seni görmediyse sessizce yerine döner. Bayılan arkadaşını bulan muhafız onu uyandırır ve alarm verir.",
                "",
                "Fark edilirsen muhafız bağırır, yakındakiler gelir ve biri ÇANA koşar. Çan çalarsa bütün liman alarmda: koşucuyu durdur ya da ipi önceden kes.",
                "Subay ara ara yoklama yapar: etkisiz hâle getirdiklerin aranır. Subayı indirirsen yoklama olmaz.",
                "Fener ışığında çömelmek seni gizlemez. Feneri söndürebilirsin, gören muhafız yakmaya gelir.",
                "İmleci muhafızın üstüne getir: kişiliğini ve ne yaptığını gör (Tembel, Dikkatli, Korkak, Cesur, Meraklı).",
                "Bağlam hamleleri: arkadan hızlı, çömelerek sessiz, çuvaldan pusu, su kenarında suya çek, önden yavaş ve gürültülü.",
                "Kazalar: vinçteki sandık, varil yığını, gevşetilebilen iskele tahtası (tuzak).",
                "Merdivenleri herkes, kulübenin sarmaşığını sadece Leyla kullanır. Yüksekteyken çömelen görünmez, 4 m içindekine yukarıdan atlanır.",
                "Çan çalarsa kışladan 3 asker takviye gelir. Mermi sandığı (Hilmi), sıhhiye çantası (Leyla), çalar saat çaldıktan sonra geri alınır."
            };
            var helpSt = new GUIStyle(label) { fontSize = 13 };
            foreach (var s in rows) GUILayout.Label(s, helpSt);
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
