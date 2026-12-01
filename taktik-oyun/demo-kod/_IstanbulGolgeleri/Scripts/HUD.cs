using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// Gri kutu arayüzü (IMGUI), v0.8 sade sürüm. Yerleşim 10-arayuz-tasarimi.md ile aynı:
    /// sol üst görev, sol kadro sütunu, sol alt portre, alt orta yetenek çubuğu, sağ üst durum ve bildirimler,
    /// alt ortada altyazılar, sol ortada bilgi kartı.
    /// Her şey 1080 yükseklikli sanal ekrana çizilir ve pencereye ölçeklenir: küçük pencerede de oranlar korunur.
    /// Görsel dil dikey kesitte UI Toolkit ile yeniden yapılacak.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        public PlayerController controller;
        [Tooltip("Sinematik sırasında arayüzü gizler")]
        public bool hidden = false;
        [Tooltip("Demo haritasının bağlama duyarlı bilgi kartları (prologda öğretici yöneticisi kullanılır)")]
        public bool demoHints = true;
        [Tooltip("Arayüz ölçeği (1 = 1080p'de tasarlanan boyut)")]
        [Range(0.6f, 1.5f)] public float uiScale = 1f;
        [Tooltip("Bilgi kartlarında giriş kartlarını (başlangıç, koni, kayıt, plan) atla")]
        public bool skipIntroCards = false;

        GUIStyle txt, txtSmall, txtTiny, txtBold, title, centerSt;
        Texture2D panelTex, panelSoft, accentTex, dimTex, planFrameTex, slowFrameTex;
        Rect abilityBarRect, portraitRect, topBarRect, partyRect, cardRect, journalRect;
        float S; // ekran ölçeği
        static readonly Color Gold = new Color(0.95f, 0.72f, 0.29f);
        static readonly Color Paper = new Color(0.93f, 0.89f, 0.82f);
        static readonly Color Muted = new Color(0.7f, 0.68f, 0.63f);

        void Awake()
        {
            panelTex = Solid(new Color(0.05f, 0.06f, 0.1f, 0.78f));
            panelSoft = Solid(new Color(0.05f, 0.06f, 0.1f, 0.5f));
            accentTex = Solid(new Color(0.95f, 0.72f, 0.29f, 0.95f));
            dimTex = Solid(new Color(1f, 1f, 1f, 0.16f));
            planFrameTex = Solid(new Color(0.5f, 0.7f, 1f, 0.7f));
            slowFrameTex = Solid(new Color(1f, 0.85f, 0.2f, 0.45f));
        }

        void Start()
        {
            // Demo haritasının bağlama duyarlı bilgi kartı tetikleri
            var th = GetComponent<TutorialHints>();
            if (th == null && demoHints) th = gameObject.AddComponent<TutorialHints>();
            if (th != null && th.controller == null) th.controller = controller;
            if (th != null) th.skipIntro = skipIntroCards;
            if (GetComponent<Portraits>() == null) gameObject.AddComponent<Portraits>();
        }

        // ---------------- v1.5 panel dili: gradyan zemin, ince kenar, üst parıltı, köşe işaretleri ----------------
        static readonly Color PanelTop = new Color(0.12f, 0.12f, 0.16f, 0.9f), PanelBottom = new Color(0.035f, 0.04f, 0.065f, 0.92f);
        void Panel(Rect r, bool soft = false, bool corners = true)
        {
            Color prev = GUI.color;
            if (soft) GUI.color = new Color(1f, 1f, 1f, 0.62f);
            GUI.DrawTexture(r, HudArt.Gradient(PanelTop, PanelBottom));
            GUI.color = prev;
            Color edge = new Color(1f, 1f, 1f, soft ? 0.04f : 0.08f);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1f), Tex(new Color(1f, 0.9f, 0.7f, soft ? 0.06f : 0.12f)));
            GUI.DrawTexture(new Rect(r.x, r.yMax - 1f, r.width, 1f), Tex(edge));
            GUI.DrawTexture(new Rect(r.x, r.y, 1f, r.height), Tex(edge));
            GUI.DrawTexture(new Rect(r.xMax - 1f, r.y, 1f, r.height), Tex(edge));
            if (corners && !soft)
            {
                Color g = new Color(Gold.r, Gold.g, Gold.b, 0.55f); var gt = Tex(g); const float L = 6f;
                GUI.DrawTexture(new Rect(r.x, r.y, L, 1f), gt); GUI.DrawTexture(new Rect(r.x, r.y, 1f, L), gt);
                GUI.DrawTexture(new Rect(r.xMax - L, r.y, L, 1f), gt); GUI.DrawTexture(new Rect(r.xMax - 1f, r.y, 1f, L), gt);
                GUI.DrawTexture(new Rect(r.x, r.yMax - 1f, L, 1f), gt); GUI.DrawTexture(new Rect(r.x, r.yMax - L, 1f, L), gt);
                GUI.DrawTexture(new Rect(r.xMax - L, r.yMax - 1f, L, 1f), gt); GUI.DrawTexture(new Rect(r.xMax - 1f, r.yMax - L, 1f, L), gt);
            }
        }

        /// <summary>Canlı portre (yoksa renkli kare ve baş harf), yuvarlak köşeli çerçeveyle.</summary>
        void Face(Rect r, PlayerUnit p, int fontSize)
        {
            var rt = Portraits.Get(p);
            Color pc = p.IsDead ? Color.gray : (p.Disguised ? p.disguiseColor : p.color);
            if (rt != null && !p.IsDead)
            {
                GUI.DrawTexture(r, rt, ScaleMode.ScaleAndCrop, false);
                if (p.Health < p.maxHealth) { Color prev = GUI.color; GUI.color = new Color(0.8f, 0.1f, 0.05f, 0.18f * (p.maxHealth - p.Health)); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = prev; }
            }
            else
            {
                GUI.DrawTexture(r, Tex(pc));
                GUI.Label(r, p.displayName.Substring(0, 1), new GUIStyle(centerSt) { fontSize = fontSize, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.1f, 0.08f, 0.06f) } });
            }
            GUI.DrawTexture(r, HudArt.PortraitMask(new Color(pc.r, pc.g, pc.b, 0.95f)));
        }

        static Texture2D Solid(Color c) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t; }
        readonly System.Collections.Generic.Dictionary<Color, Texture2D> texCache = new System.Collections.Generic.Dictionary<Color, Texture2D>();
        Texture2D Tex(Color c) { Texture2D t; if (!texCache.TryGetValue(c, out t)) { t = Solid(c); texCache[c] = t; } return t; }

        void InitStyles()
        {
            if (txt != null) return;
            txt = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true, normal = { textColor = Paper }, padding = new RectOffset(0, 0, 0, 0) };
            txtSmall = new GUIStyle(txt) { fontSize = 11, normal = { textColor = Muted } };
            txtTiny = new GUIStyle(txt) { fontSize = 10, normal = { textColor = Muted } };
            txtBold = new GUIStyle(txt) { fontStyle = FontStyle.Bold };
            title = new GUIStyle(txt) { fontSize = 15, fontStyle = FontStyle.Bold, normal = { textColor = Gold } };
            centerSt = new GUIStyle(txt) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
        }

        float Scale => Mathf.Clamp(Screen.height / 1080f, 0.55f, 2.5f) * uiScale * GameSettings.UiScale;
        Vector2 ScreenToGui(Vector2 screen) => new Vector2(screen.x / S, (Screen.height - screen.y) / S);

        public bool IsMouseOverHud(Vector2 screenMouse)
        {
            S = Scale;
            Vector2 g = ScreenToGui(screenMouse);
            return abilityBarRect.Contains(g) || portraitRect.Contains(g) || topBarRect.Contains(g) || partyRect.Contains(g)
                   || (InfoCards.Current != null && cardRect.Contains(g)) || (controller.ShowJournal && journalRect.Contains(g));
        }

        void OnGUI()
        {
            var gm = GameManager.Instance;
            if (gm == null || controller == null || hidden) return;
            InitStyles();
            S = Scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(S, S, 1f));
            float W = Screen.width / S, H = Screen.height / S;
            var u = controller.Selected;

            DrawTopLeft(gm);
            DrawTopRight(gm, W);
            DrawTopCenter(gm, W);
            DrawWorldMarkers(gm);
            DrawPlanTimings(gm, W);
            DrawOffscreen(gm, W, H);
            DrawParty(gm, u);
            if (u != null) { DrawPortrait(u, H); DrawAbilityBar(gm, u, W, H); }
            DrawSubtitles(W, H);
            DrawEnemyCard();
            DrawInfoCard(W, H);
            if (controller.ShowJournal) DrawJournal(W, H);
            if (gm.PlanMode) Frame(planFrameTex, W, H);
            else if (gm.SlowMotion) Frame(slowFrameTex, W, H);
            if (controller.ShowHelp) DrawHelp(W, H);
            if (gm.GameOver && !gm.SuppressEndScreen) DrawEnd(W, H, "Görev Başarısız", "Ekipten biri düştü.\nF9 / L: son kayda dön  ·  R: baştan başla", new Color(1f, 0.55f, 0.5f), gm);
            else if (gm.Victory && !gm.SuppressEndScreen) DrawEnd(W, H, gm.victoryTitle, gm.victoryBody, new Color(0.65f, 0.95f, 0.6f), gm);
            GUI.matrix = Matrix4x4.identity;
        }

        // ---------------- Üst bölge ----------------
        float topLeftBottom = 60f;
        void DrawTopLeft(GameManager gm)
        {
            string obj = gm.objectiveText;
            float h = txt.CalcHeight(new GUIContent(obj), 300f);
            int secrets = gm.SecretsTotal;
            bool opt = !string.IsNullOrEmpty(gm.optionalText);
            bool sides = gm.Sides.Count > 0;
            float extra = sides ? 18f + gm.Sides.Count * 15f : (secrets > 0 ? 16f : 0f) + (opt ? 16f : 0f);
            Panel(new Rect(10f, 10f, 316f, 22f + h + extra), true);
            GUI.DrawTexture(new Rect(10f, 10f, 2f, 22f + h + extra), accentTex);
            GUI.Label(new Rect(18f, 13f, 300f, 14f), "GÖREV", new GUIStyle(txtTiny) { fontStyle = FontStyle.Bold, normal = { textColor = Gold } });
            GUI.Label(new Rect(18f, 27f, 300f, h), obj, txt);
            float oy = 29f + h;
            if (sides)
            {
                // v1.7: yan hedefler listesi
                GUI.Label(new Rect(18f, oy + 2f, 300f, 14f), "YAN HEDEFLER  " + gm.SidesDone + " / " + gm.Sides.Count, new GUIStyle(txtTiny) { fontSize = 9, fontStyle = FontStyle.Bold, normal = { textColor = new Color(Gold.r, Gold.g, Gold.b, 0.75f) } });
                oy += 18f;
                foreach (var sd in gm.Sides)
                {
                    bool d = sd.done();
                    string pr = sd.progress != null ? "  " + sd.progress() : "";
                    GUI.Label(new Rect(18f, oy, 304f, 14f), (d ? "✓ " : "· ") + sd.text + pr, new GUIStyle(txtTiny) { wordWrap = false, clipping = TextClipping.Clip, normal = { textColor = d ? new Color(0.6f, 0.92f, 0.6f) : Muted } });
                    oy += 15f;
                }
            }
            else
            {
                if (secrets > 0) { GUI.Label(new Rect(18f, oy, 300f, 14f), "İsteğe bağlı · gizli not (Leyla okur): " + gm.SecretsFound + " / " + secrets, txtTiny); oy += 16f; }
                if (opt) GUI.Label(new Rect(18f, oy, 300f, 14f), (gm.OptionalDone ? "✓ " : "İsteğe bağlı · ") + gm.optionalText, new GUIStyle(txtTiny) { normal = { textColor = gm.OptionalDone ? new Color(0.6f, 0.92f, 0.6f) : Muted } });
            }
            topLeftBottom = 10f + 22f + h + extra;
        }

        void DrawTopRight(GameManager gm, float W)
        {
            string status; Color sc;
            if (gm.AlarmActive) { status = "ALARM · " + Mathf.CeilToInt(gm.AlarmTimer) + " sn"; sc = new Color(1f, 0.38f, 0.32f); }
            else if (gm.Alerted) { status = "Tetikte"; sc = new Color(1f, 0.78f, 0.35f); }
            else { status = "Fark edilmedin"; sc = new Color(0.6f, 0.92f, 0.6f); }
            Rect pill = new Rect(W - 176f, 10f, 166f, 22f);
            Panel(pill);
            GUI.DrawTexture(new Rect(pill.x, pill.y, 3f, pill.height), Tex(sc));
            GUI.Label(pill, status, new GUIStyle(centerSt) { fontSize = 12, fontStyle = FontStyle.Bold, normal = { textColor = sc } });

            float y = 36f;
            var rs = new GUIStyle(txtSmall) { alignment = TextAnchor.UpperRight, wordWrap = false };
            Shadow(new Rect(W - 260f, y, 250f, 14f), "Zorluk " + Difficulty.Name + " · F2", rs); y += 15f;
            if (gm.Officer != null || gm.Bell != null)
            {
                string roll = gm.Officer == null ? "Yoklama yok (subay etkisiz)" : gm.AlarmActive ? "Yoklama bekliyor" : "Yoklama " + FormatTime(Mathf.Max(0f, gm.RollCallTimer));
                Color rc = gm.Officer == null ? new Color(0.6f, 0.92f, 0.6f) : gm.RollCallTimer < 15f && !gm.AlarmActive ? new Color(1f, 0.6f, 0.4f) : Muted;
                if (gm.rollCallInterval < 9000f) { Shadow(new Rect(W - 260f, y, 250f, 14f), roll, new GUIStyle(rs) { normal = { textColor = rc } }); y += 15f; }
                if (gm.Bell != null)
                {
                    string bell = gm.BellRung ? "Çan ÇALDI" : !gm.Bell.Usable ? "Çan · ipi kesik" : "Çan · hazır";
                    Color bc = gm.BellRung ? new Color(1f, 0.45f, 0.4f) : !gm.Bell.Usable ? new Color(0.6f, 0.92f, 0.6f) : Muted;
                    Shadow(new Rect(W - 260f, y, 250f, 14f), bell, new GUIStyle(rs) { normal = { textColor = bc } }); y += 15f;
                }
            }

            // bildirimler
            y += 6f;
            int shown = 0;
            for (int i = gm.Toasts.Count - 1; i >= 0 && shown < 5; i--, shown++)
            {
                var t = gm.Toasts[i];
                Color c = t.kind == ToastKind.Alarm ? new Color(1f, 0.6f, 0.55f) : t.kind == ToastKind.Good ? new Color(0.68f, 0.95f, 0.62f) : t.kind == ToastKind.Warn ? new Color(1f, 0.83f, 0.48f) : Paper;
                var st = new GUIStyle(txtSmall) { fontSize = 12, normal = { textColor = c } };
                float h = st.CalcHeight(new GUIContent(t.text), 262f) + 6f;
                Panel(new Rect(W - 282f, y, 272f, h), true);
                GUI.DrawTexture(new Rect(W - 282f, y, 2f, h), Tex(c));
                GUI.Label(new Rect(W - 276f, y + 3f, 262f, h), t.text, st);
                y += h + 3f;
            }
        }

        void DrawTopCenter(GameManager gm, float W)
        {
            string saveInfo = gm.LastSaveRealtime < 0f ? "Kayıt yok · F5" : "Son kayıt " + FormatAgo(Time.realtimeSinceStartup - gm.LastSaveRealtime);
            string line = saveInfo + "   ·   F1 yardım";
            if (gm.dawnSeconds > 0f) line = (gm.DawnArrived ? "ŞAFAK SÖKTÜ · devriyeler arttı" : "Şafağa " + FormatTime(Mathf.Max(0f, gm.DawnLeft < 0f ? gm.dawnSeconds : gm.DawnLeft))) + "   ·   " + line;
            Vector2 sz = txtSmall.CalcSize(new GUIContent(line));
            topBarRect = new Rect(W * 0.5f - sz.x * 0.5f - 10f, 8f, sz.x + 20f, 18f);
            Panel(topBarRect, true);
            var st = new GUIStyle(txtSmall) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            if (gm.LastSaveRealtime < 0f || Time.realtimeSinceStartup - gm.LastSaveRealtime > 120f) st.normal.textColor = new Color(1f, 0.75f, 0.45f);
            if (gm.dawnSeconds > 0f && (gm.DawnArrived || gm.DawnLeft < 120f && gm.DawnLeft >= 0f)) st.normal.textColor = new Color(1f, 0.5f, 0.42f);
            GUI.Label(topBarRect, line, st);

            float y = 30f;
            if (gm.FastForward && !gm.AlarmActive && !gm.SlowMotion)
            {
                Rect fr = new Rect(W * 0.5f - 40f, y, 80f, 20f);
                Panel(fr);
                GUI.Label(fr, ">> 3×", new GUIStyle(centerSt) { fontSize = 12, fontStyle = FontStyle.Bold, normal = { textColor = Gold } });
                y += 24f;
            }
            // koşucu uyarısı
            var runner = gm.Runner;
            if (runner != null && gm.Bell != null)
            {
                Vector3 d = gm.Bell.InteractPosition - runner.transform.position; d.y = 0f;
                bool blink = Mathf.Repeat(Time.unscaledTime, 0.6f) < 0.4f;
                string warn = "MUHAFIZ ÇANA KOŞUYOR · " + Mathf.CeilToInt(d.magnitude) + " m · DURDUR";
                var ws = new GUIStyle(centerSt) { fontSize = 13, fontStyle = FontStyle.Bold, normal = { textColor = blink ? new Color(1f, 0.38f, 0.32f) : new Color(1f, 0.75f, 0.62f) } };
                Vector2 wsz = ws.CalcSize(new GUIContent(warn));
                Rect r = new Rect(W * 0.5f - wsz.x * 0.5f - 12f, y, wsz.x + 24f, 22f);
                Panel(r);
                GUI.Label(r, warn, ws);
                y += 26f;
            }
            // ipucu
            if (!string.IsNullOrEmpty(controller.Hint))
            {
                var hs = new GUIStyle(centerSt) { fontSize = 12, wordWrap = true, normal = { textColor = controller.HintValid ? new Color(0.78f, 1f, 0.72f) : new Color(1f, 0.62f, 0.56f) } };
                float hw = Mathf.Min(620f, hs.CalcSize(new GUIContent(controller.Hint)).x + 24f);
                float hh = hs.CalcHeight(new GUIContent(controller.Hint), hw - 16f) + 6f;
                Rect r = new Rect(W * 0.5f - hw * 0.5f, y, hw, hh);
                Panel(r, true);
                GUI.Label(new Rect(r.x + 8f, r.y + 3f, r.width - 16f, r.height - 6f), controller.Hint, hs);
            }
        }

        // ---------------- Kadro ve portre ----------------
        void DrawParty(GameManager gm, PlayerUnit u)
        {
            float py = topLeftBottom + 10f;
            int n = 0;
            for (int i = 0; i < gm.Players.Count; i++)
            {
                var p = gm.Players[i];
                if (p == null) continue;
                Rect r = new Rect(10f, py + n * 42f, 138f, 38f);
                n++;
                bool sel = p == u;
                Panel(r, !sel);
                if (sel) GUI.DrawTexture(new Rect(r.x, r.y, 2f, r.height), accentTex);
                Face(new Rect(r.x + 4f, r.y + 3f, 32f, 32f), p, 15);
                GUI.Label(new Rect(r.x + 41f, r.y + 3f, 95f, 15f), (p.selectable ? (i + 1) + " " : "") + p.displayName, new GUIStyle(txtBold) { fontSize = 12 });
                for (int h = 0; h < p.maxHealth; h++) GUI.DrawTexture(new Rect(r.x + 41f + h * 11f, r.y + 19f, 9f, 3f), h < p.Health ? accentTex : dimTex);
                string ps = p.IsDead ? "Düştü" : !p.selectable ? "yanında" : controller.Planned.ContainsKey(p) ? (controller.PlannedSecond.ContainsKey(p) ? "plan ×2 · Shift+" : "plan · Shift+") + (i + 1) : p.Disguised ? "kılıkta" : p.InAction ? "eylemde" : p.Crouched ? "çömelmiş" : "";
                GUI.Label(new Rect(r.x + 41f, r.y + 23f, 95f, 13f), ps, txtTiny);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) controller.Select(p);
            }
            partyRect = new Rect(10f, py, 138f, n * 42f);
        }

        void DrawPortrait(PlayerUnit u, float H)
        {
            portraitRect = new Rect(10f, H - 74f, 210f, 64f);
            Panel(portraitRect);
            GUI.DrawTexture(new Rect(portraitRect.x, portraitRect.y, 2f, portraitRect.height), Tex(u.color));
            var pt = GetComponent<Portraits>(); if (pt != null) pt.Selected = u;
            Face(new Rect(16f, H - 69f, 52f, 52f), u, 22);
            GUI.Label(new Rect(72f, H - 69f, 140f, 18f), u.displayName, title);
            GUI.Label(new Rect(72f, H - 51f, 140f, 13f), u.role, txtTiny);
            for (int i = 0; i < u.maxHealth; i++) GUI.DrawTexture(new Rect(72f + i * 15f, H - 36f, 12f, 4f), i < u.Health ? accentTex : dimTex);
            string st = u.IsDead ? "Düştü" : u.InAction ? "Eylemde" : u.Carrying.Count > 0 ? "Taşıyor (" + u.Carrying.Count + ")" : u.Disguised ? "Kılıkta" : u.Crouched ? "Çömelmiş" : u.Running ? "Koşuyor" : "Ayakta";
            GUI.Label(new Rect(72f, H - 29f, 140f, 13f), st, txtTiny);
            if (u.InAction)
            {
                GUI.DrawTexture(new Rect(18f, H - 16f, 194f, 3f), dimTex);
                GUI.DrawTexture(new Rect(18f, H - 16f, 194f * u.ActionProgress, 3f), accentTex);
            }
        }

        // ---------------- Yetenek çubuğu ----------------
        void DrawAbilityBar(GameManager gm, PlayerUnit u, float W, float H)
        {
            string[] keys = { "A", "S", "D", "F", "B" };
            int nAb = Mathf.Min(5, u.abilities.Count);       // v2.0: beşinci yuva (B) şehir yeteneği için
            float bw = 62f, bh = 50f, gap = 4f; int n = nAb + 4;
            float totalW = n * bw + (n - 1) * gap + 12f + 8f;
            abilityBarRect = new Rect(W * 0.5f - totalW * 0.5f, H - bh - 22f, totalW, bh + 12f);
            Panel(abilityBarRect);
            float x = abilityBarRect.x + 6f, y = abilityBarRect.y + 6f;
            string tip = null;
            for (int i = 0; i < nAb; i++)
            {
                var a = u.abilities[i];
                bool active = controller.TargetingAbility == i;
                float cd = u.CooldownLeft(i);
                bool usable = cd <= 0f && (a.ammo < 0 || u.AmmoLeft(i) > 0);
                string label = a.name + (a.kind == AbilityKind.Clock ? " " + u.clockDelay + "s" : "");
                if (Slot(new Rect(x, y, bw, bh), keys[i], label, active, usable, a.cooldown > 0f ? cd / Mathf.Max(0.1f, u.CooldownFor(i)) : 0f, a.ammo >= 0 ? "×" + u.AmmoLeft(i) : null, a.description, ref tip, HudArt.Icon(a.kind))) controller.BeginAbility(i);
                x += bw + gap;
            }
            x += 8f; // ayırıcı
            GUI.DrawTexture(new Rect(x - 6f, y + 6f, 1f, bh - 12f), dimTex);
            if (Slot(new Rect(x, y, bw, bh), "C", u.Crouched ? "Kalk" : "Çömel", u.Crouched, true, 0f, null, "Çizgili bölgede ve sandık arkasında çömelen görünmez. Kılıktayken çömelmek şüphelidir.", ref tip, HudArt.Action(u.Crouched ? "kalk" : "comel"))) u.ToggleCrouch();
            x += bw + gap;
            if (Slot(new Rect(x, y, bw, bh), "E", u.Carrying.Count > 0 ? "Bırak" : "Taşı", u.Carrying.Count > 0, true, 0f, null, "Cesedi taşı / bırak. Çuvala, sandığa ya da suya bırakılırsa gizlenir.", ref tip, HudArt.Action("tasi"))) controller.CarryKey();
            x += bw + gap;
            if (Slot(new Rect(x, y, bw, bh), "T", "Bağla", false, true, 0f, null, "Yakındaki (8 m) baygın muhafızı bağla: ayılsa da kımıldayamaz.", ref tip, HudArt.Action("bagla"))) controller.TieKey();
            x += bw + gap;
            bool planReady = controller.Planned.Count > 0;
            if (planReady && !gm.PlanMode)
            {
                if (Slot(new Rect(x, y, bw, bh), "Enter", "Uygula " + controller.Planned.Count, true, true, 0f, null, "Bekleyen planı şimdi uygula. Shift + 1/2/3: tek karakter. Backspace: sil.", ref tip, HudArt.Action("uygula"))) controller.ExecuteAll(gm);
            }
            else if (Slot(new Rect(x, y, bw, bh), "Space", gm.PlanMode ? "Kapat" : "Plan", gm.PlanMode, true, 0f, null,
                          "Zamanı durdur, her karaktere bir emir ver. Plan saklanır: doğru anda Enter ile hepsi aynı anda başlar." + (controller.LeaderPresent ? " Haldun sahadayken her karaktere 2. emir verilebilir." : ""), ref tip, HudArt.Action("plan"))) controller.TogglePlan(gm);

            if (!string.IsNullOrEmpty(tip))
            {
                var ts = new GUIStyle(txtSmall) { fontSize = 12, normal = { textColor = Paper } };
                float tw = Mathf.Max(abilityBarRect.width, 360f);
                float th = ts.CalcHeight(new GUIContent(tip), tw - 16f) + 8f;
                Rect r = new Rect(W * 0.5f - tw * 0.5f, abilityBarRect.y - th - 4f, tw, th);
                Panel(r);
                GUI.Label(new Rect(r.x + 8f, r.y + 4f, r.width - 16f, r.height - 8f), tip, ts);
            }
        }

        /// <summary>Tek yetenek yuvası: ad, tuş, bekleme süresi örtüsü, mermi. Tıklanırsa true.</summary>
        bool Slot(Rect r, string key, string name, bool active, bool usable, float cooldown01, string ammo, string tip, ref string hoverTip, Texture2D icon = null)
        {
            Color prev = GUI.color;
            if (!usable && !active) GUI.color = new Color(1f, 1f, 1f, 0.45f);
            GUI.DrawTexture(r, Tex(active ? new Color(0.22f, 0.17f, 0.08f, 0.95f) : new Color(0.13f, 0.14f, 0.18f, 0.95f)));
            if (active) { GUI.DrawTexture(new Rect(r.x, r.y, r.width, 2f), accentTex); GUI.DrawTexture(new Rect(r.x, r.yMax - 2f, r.width, 2f), accentTex); }
            if (cooldown01 > 0f) GUI.DrawTexture(new Rect(r.x, r.y, r.width, r.height * Mathf.Clamp01(cooldown01)), Tex(new Color(0f, 0f, 0f, 0.55f)));
            GUI.Label(new Rect(r.x + 3f, r.y + 2f, 30f, 12f), key, new GUIStyle(txtTiny) { fontSize = 9, fontStyle = FontStyle.Bold, normal = { textColor = Gold }, wordWrap = false });
            if (ammo != null) GUI.Label(new Rect(r.x, r.y + 2f, r.width - 3f, 12f), ammo, new GUIStyle(txtTiny) { fontSize = 9, alignment = TextAnchor.UpperRight, wordWrap = false, normal = { textColor = Paper } });
            if (icon != null)
            {
                Color ic = GUI.color; GUI.color = new Color(active ? Gold.r : Paper.r, active ? Gold.g : Paper.g, active ? Gold.b : Paper.b, ic.a * 0.92f);
                GUI.DrawTexture(new Rect(r.center.x - 11f, r.y + 6f, 22f, 22f), icon);
                GUI.color = ic;
                GUI.Label(new Rect(r.x + 1f, r.yMax - 15f, r.width - 2f, 13f), name, new GUIStyle(txt) { fontSize = 10, alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Clip, normal = { textColor = active ? Gold : Muted } });
            }
            else GUI.Label(new Rect(r.x + 2f, r.y + 14f, r.width - 4f, r.height - 16f), name, new GUIStyle(txt) { fontSize = 11, alignment = TextAnchor.MiddleCenter, normal = { textColor = active ? Gold : Paper } });
            if (r.Contains(Event.current.mousePosition) && usable) GUI.DrawTexture(new Rect(r.x, r.yMax - 1f, r.width, 1f), Tex(new Color(1f, 1f, 1f, 0.35f)));
            GUI.color = prev;
            Vector2 mp = Event.current.mousePosition;
            if (r.Contains(mp)) hoverTip = tip;
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        // ---------------- Altyazılar ----------------
        void DrawSubtitles(float W, float H)
        {
            // v1.6: altyazı boyutu ve arka planı ayarlardan
            float k = GameSettings.SubtitleScale;
            int fs = Mathf.RoundToInt(13f * k);
            float lh = Mathf.Round(19f * k);
            float sy = H - 112f - (k - 1f) * 30f;
            for (int i = Barks.Recent.Count - 1; i >= 0; i--)
            {
                var l = Barks.Recent[i];
                float age = Time.unscaledTime - l.time;
                float alpha = Mathf.Clamp01(1.4f - age / 4f);
                if (alpha <= 0f) { sy -= lh; continue; }
                var ns = new GUIStyle(txtBold) { fontSize = fs, alignment = TextAnchor.MiddleRight, wordWrap = false, normal = { textColor = new Color(l.color.r, l.color.g, l.color.b, alpha) } };
                var ts = new GUIStyle(txt) { fontSize = fs, alignment = TextAnchor.MiddleLeft, wordWrap = false, fontStyle = l.whisper ? FontStyle.Italic : FontStyle.Normal,
                                             normal = { textColor = new Color(Paper.r, Paper.g, Paper.b, (l.whisper ? 0.72f : 1f) * alpha) } };
                string text = l.whisper ? "(fısıltı) " + l.text : l.text;
                float tw = Mathf.Min(620f * k, ts.CalcSize(new GUIContent(text)).x);
                if (GameSettings.SubtitleBack)
                    GUI.DrawTexture(new Rect(W * 0.5f - 160f * k - 154f * k, sy - 1f, 154f * k + 10f * k + tw + 18f, lh), Tex(new Color(0f, 0f, 0f, 0.42f * alpha)));
                Shadow(new Rect(W * 0.5f - 160f * k - 150f * k, sy, 150f * k, lh - 1f), l.speaker, ns);
                Shadow(new Rect(W * 0.5f - 150f * k, sy, 620f * k, lh - 1f), text, ts);
                sy -= lh;
            }
        }

        // ---------------- Dünya işaretleri ----------------
        /// <summary>Baş üstü işaretleri: ? araştırıyor, ! alarmda, ÇAN koşucu, kör / sersem, sohbette, ayılma sayacı.</summary>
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
                    if (!e.IsUnconscious || e.Tied) continue;
                    mark = "z " + Mathf.CeilToInt(e.WakeTimeLeft); c = new Color(0.7f, 0.8f, 1f);
                }
                else if (e.IsStaggered) { mark = "SERSEM " + Mathf.CeilToInt(e.VulnerableTimeLeft); c = new Color(1f, 0.38f, 0.32f); }
                else if (e.IsBlind) { mark = "kör " + Mathf.CeilToInt(e.VulnerableTimeLeft); c = new Color(0.9f, 0.85f, 1f); }
                else if (e.EngagedBy != null) { mark = "sohbette"; c = new Color(0.78f, 0.62f, 1f); }
                else if (e.State == EnemyState.RunToBell) { mark = "ÇAN!"; c = new Color(1f, 0.32f, 0.27f); }
                else if (e.State == EnemyState.Alarm) { mark = "!"; c = new Color(1f, 0.38f, 0.32f); }
                else if (e.State == EnemyState.Investigate) { mark = e.IsRelighting ? "fener" : "?"; c = new Color(1f, 0.82f, 0.32f); }
                if (!e.IsDown && controller.PreviewRadius > 0.01f)
                {
                    Vector3 dd = e.transform.position - controller.PreviewCenter; dd.y = 0f;
                    if (dd.magnitude <= controller.PreviewRadius * Traits.HearingMul(e.trait)) { mark = (mark != null ? mark + " " : "") + "duyar"; c = new Color(0.55f, 0.8f, 1f); }
                }
                if (controller.HighlightHeld && mark == null && !e.IsDown) { mark = e.DisplayName + (e.elite ? "" : " · " + Traits.Name(e.trait)); c = new Color(0.9f, 0.9f, 0.9f); }
                if (mark == null) continue;
                Vector3 sp = cam.WorldToScreenPoint(e.transform.position + Vector3.up * (e.IsDown ? 0.9f : 2.3f));
                if (sp.z <= 0f) continue;
                Vector2 g = ScreenToGui(sp);
                var st = new GUIStyle(centerSt) { fontSize = mark.Length > 2 ? 11 : 16, fontStyle = FontStyle.Bold, normal = { textColor = c } };
                Shadow(new Rect(g.x - 80f, g.y - 10f, 160f, 20f), mark, st);
            }
            if (gm.Reinforcements != null)
            {
                var rp = gm.Reinforcements;
                string t = rp.Spawned ? rp.label + " · takviye çıktı" : rp.lineCut ? rp.label + " · hat kesik, takviye gelmez" : rp.label + " · çan çalarsa " + rp.count + " asker";
                Label3D(cam, rp.transform.position + Vector3.up * 3.2f, t, rp.Spawned ? new Color(1f, 0.5f, 0.45f) : rp.lineCut ? new Color(0.6f, 0.92f, 0.6f) : new Color(0.85f, 0.75f, 0.6f));
            }
            if (controller.HighlightHeld) DrawHighlights(gm, cam);
            if (controller.EyeActive) DrawEyeSummary(cam);
        }

        /// <summary>Plan Modu: her planlı emrin hedefinde vuruşa kalan süre; üstte zamanlama farkı (eşzamanlama için).</summary>
        void DrawPlanTimings(GameManager gm, float W)
        {
            if (controller.Planned.Count == 0 || controller.cam == null) return;
            float min = float.MaxValue, max = 0f;
            string line = "";
            foreach (var kv in controller.Planned)
            {
                if (kv.Key == null) continue;
                float eta;
                if (!controller.PlanEta.TryGetValue(kv.Key, out eta)) continue;
                min = Mathf.Min(min, eta); max = Mathf.Max(max, eta);
                line += (line == "" ? "" : "   ") + kv.Key.displayName + " " + eta.ToString("0.0") + " sn";
                Vector3 sp = controller.cam.WorldToScreenPoint(PlayerController.PlannedPoint(kv.Value, kv.Key) + Vector3.up * 1.6f);
                if (sp.z <= 0f) continue;
                Vector2 g = ScreenToGui(sp);
                var st = new GUIStyle(centerSt) { fontSize = 11, fontStyle = FontStyle.Bold, normal = { textColor = kv.Key.color } };
                string t = kv.Key.displayName + " · " + eta.ToString("0.0") + " sn" + (controller.PlannedSecond.ContainsKey(kv.Key) ? " (+2. emir)" : "");
                Vector2 sz = st.CalcSize(new GUIContent(t));
                Rect r = new Rect(g.x - sz.x * 0.5f - 5f, g.y - 9f, sz.x + 10f, 18f);
                Panel(r);
                GUI.Label(r, t, st);
            }
            if (controller.Planned.Count < 2 || line == "") return;
            float diff = max - min;
            Color c = diff < 0.6f ? new Color(0.6f, 0.95f, 0.6f) : diff < 1.5f ? new Color(1f, 0.82f, 0.45f) : new Color(1f, 0.55f, 0.5f);
            string txtLine = "Zamanlama:  " + line + "   ·   fark " + diff.ToString("0.0") + " sn" + (diff >= 1.5f ? " (biri erken davranacak)" : "");
            var ls = new GUIStyle(centerSt) { fontSize = 12, normal = { textColor = c } };
            Vector2 lsz = ls.CalcSize(new GUIContent(txtLine));
            Rect lr = new Rect(W * 0.5f - lsz.x * 0.5f - 10f, 84f, lsz.x + 20f, 20f);
            Panel(lr);
            GUI.Label(lr, txtLine, ls);
        }

        /// <summary>Ekran dışında seni fark etmek üzere olan ya da çana koşan muhafızlar için kenar işareti.</summary>
        void DrawOffscreen(GameManager gm, float W, float H)
        {
            var cam = controller.cam;
            if (cam == null) return;
            foreach (var e in gm.Enemies)
            {
                if (e == null || e.IsDown) continue;
                bool runner = e.State == EnemyState.RunToBell;
                if (!runner && !e.IsDetectingPlayer && !(e.InCombat && e.SeesPlayerNow)) continue;
                Vector3 vp = cam.WorldToViewportPoint(e.transform.position + Vector3.up);
                bool behind = vp.z < 0f;
                if (!behind && vp.x > 0f && vp.x < 1f && vp.y > 0f && vp.y < 1f) continue;
                if (behind) { vp.x = 1f - vp.x; vp.y = 1f - vp.y; }
                Vector2 dir = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
                if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;
                float k = 0.46f / Mathf.Max(Mathf.Abs(dir.x), Mathf.Abs(dir.y));
                Vector2 edge = new Vector2(0.5f + dir.x * k, 0.5f + dir.y * k);
                Vector2 g = new Vector2(edge.x * W, (1f - edge.y) * H);
                string t = runner ? "ÇAN" : "!";
                Color c = runner || e.InCombat ? new Color(1f, 0.35f, 0.3f) : new Color(1f, 0.85f, 0.3f);
                Rect r = new Rect(g.x - 16f, g.y - 11f, 32f, 22f);
                Panel(r);
                GUI.DrawTexture(new Rect(r.x, r.yMax - 2f, r.width, 2f), Tex(c));
                GUI.Label(r, t, new GUIStyle(centerSt) { fontSize = 12, fontStyle = FontStyle.Bold, normal = { textColor = c } });
            }
        }

        /// <summary>H: etkileşimli nesneler ve saklanma yerleri etiketlenir.</summary>
        void DrawHighlights(GameManager gm, Camera cam)
        {
            foreach (var it in gm.Interactables)
            {
                if (it == null || !it.isActiveAndEnabled) continue;
                bool usable = controller.Selected != null && it.CanUse(controller.Selected);
                Label3D(cam, it.InteractPosition + Vector3.up * 1.2f, it.label, usable ? new Color(0.55f, 0.95f, 0.58f) : Muted);
            }
            foreach (var h in HidingSpot.All)
            {
                if (h == null) continue;
                if (h.yalnizKaranlik && !h.Etkin) { if (GunSaati.FenerVakti) Label3D(cam, h.transform.position + Vector3.up * 0.9f, h.label + " · fener ışığında", Muted); continue; }
                Label3D(cam, h.transform.position + Vector3.up * 0.9f, h.kind == HidingKind.Water ? "Su (ceset batar)" : h.label + (h.kind == HidingKind.Concealment ? " · saklan" : " · ceset sakla"), new Color(0.55f, 0.8f, 1f));
            }
            foreach (var e in gm.Enemies)
            {
                if (e == null || !e.IsDown || e.Sunk || e.CarriedBy != null) continue;
                Label3D(cam, e.transform.position + Vector3.up * 0.6f, e.Hidden ? "(saklı)" : e.IsDead ? "Ceset" : e.Tied ? "Bağlı" : "Baygın", e.Hidden ? new Color(0.6f, 0.6f, 0.6f) : new Color(1f, 0.6f, 0.5f));
            }
        }

        void DrawEyeSummary(Camera cam)
        {
            Vector3 sp = cam.WorldToScreenPoint(controller.EyePoint + Vector3.up * 0.4f);
            if (sp.z <= 0f) return;
            int crouch = 0; foreach (var h in controller.EyeHits) if (h.crouched) crouch++;
            string t = controller.EyeHits.Count == 0 ? "Kimse görmüyor" : controller.EyeHits.Count + " muhafız görüyor" + (crouch > 0 ? " · " + crouch + " tanesi çömelmişi de" : " · çömelirsen görünmezsin");
            Color c = controller.EyeHits.Count == 0 ? new Color(0.6f, 1f, 0.6f) : crouch > 0 ? new Color(1f, 0.5f, 0.45f) : new Color(1f, 0.85f, 0.4f);
            Vector2 g = ScreenToGui(sp);
            var st = new GUIStyle(centerSt) { fontSize = 12, normal = { textColor = c } };
            Vector2 sz = st.CalcSize(new GUIContent(t));
            Rect r = new Rect(g.x - sz.x * 0.5f - 8f, g.y + 12f, sz.x + 16f, 20f);
            Panel(r);
            GUI.Label(r, t, st);
        }

        void Label3D(Camera cam, Vector3 world, string text, Color c)
        {
            Vector3 sp = cam.WorldToScreenPoint(world);
            if (sp.z <= 0f) return;
            Vector2 g = ScreenToGui(sp);
            var st = new GUIStyle(centerSt) { fontSize = 10, fontStyle = FontStyle.Bold, normal = { textColor = c } };
            Vector2 size = st.CalcSize(new GUIContent(text));
            Rect r = new Rect(g.x - size.x * 0.5f - 5f, g.y - 8f, size.x + 10f, 16f);
            Panel(r, true);
            GUI.Label(r, text, st);
        }

        // ---------------- Kartlar ----------------
        /// <summary>Bilgi kartı: sol orta, orta boy (ekran genişliğinin ~%22'si, 320–420). Soldan kayarak girer, sonunda solar.</summary>
        void DrawInfoCard(float W, float H)
        {
            var c = InfoCards.Current;
            if (c == null) { cardRect = Rect.zero; return; }
            float w = Mathf.Clamp(W * 0.22f, 320f, 420f);
            float inner = w - 30f;
            var titleSt = new GUIStyle(title) { fontSize = 15 };
            var bodySt = new GUIStyle(txt) { fontSize = 13 };
            var keySt = new GUIStyle(txtSmall) { normal = { textColor = new Color(Gold.r, Gold.g, Gold.b, 0.9f) } };
            float bodyH = bodySt.CalcHeight(new GUIContent(c.body), inner);
            float keyH = string.IsNullOrEmpty(c.keys) ? 0f : keySt.CalcHeight(new GUIContent(c.keys), inner) + 4f;
            float h = 12f + 14f + 22f + bodyH + 6f + keyH + 20f;
            float age = InfoCards.CurrentAge;
            float slide = Mathf.Clamp01(age / 0.25f);
            float fade = Mathf.Clamp01((InfoCards.Duration - age) / 0.6f);
            float x = 10f - (1f - slide) * (w + 20f);
            float y = Mathf.Max(partyRect.yMax + 10f, H * 0.34f);
            if (y + h > H - 90f) y = Mathf.Max(70f, H - 90f - h);
            cardRect = new Rect(x, y, w, h);

            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, fade);
            GUI.DrawTexture(cardRect, Tex(new Color(0.04f, 0.05f, 0.09f, 0.88f)));
            Color cat = InfoCards.CategoryColor(c.category);
            GUI.DrawTexture(new Rect(x, y, 3f, h), Tex(cat));
            float cx = x + 16f, cy = y + 10f;
            GUI.Label(new Rect(cx, cy, inner, 14f), InfoCards.CategoryLabel(c.category), new GUIStyle(txtTiny) { fontStyle = FontStyle.Bold, normal = { textColor = cat } });
            cy += 14f;
            GUI.Label(new Rect(cx, cy, inner, 22f), c.title, titleSt);
            cy += 22f;
            GUI.Label(new Rect(cx, cy, inner, bodyH), c.body, bodySt);
            cy += bodyH + 6f;
            if (keyH > 0f) GUI.Label(new Rect(cx, cy, inner, keyH), c.keys, keySt);
            GUI.DrawTexture(new Rect(x + 3f, y + h - 2f, (w - 3f) * Mathf.Clamp01(1f - age / InfoCards.Duration), 2f), Tex(new Color(cat.r, cat.g, cat.b, 0.6f)));
            GUI.Label(new Rect(cx, y + h - 17f, inner, 13f), "Enter / tık: anladım · J: defter · I: kapat", new GUIStyle(txtTiny) { fontSize = 9, alignment = TextAnchor.MiddleRight });
            GUI.color = prev;
            if (Event.current.type == EventType.MouseDown && cardRect.Contains(Event.current.mousePosition)) { InfoCards.Dismiss(); Event.current.Use(); }
        }

        Vector2 journalScroll;
        void DrawJournal(float W, float H)
        {
            float jh = Mathf.Min(560f, H - 60f);
            journalRect = new Rect(W * 0.5f - 300f, H * 0.5f - jh * 0.5f, 600f, jh);
            Panel(journalRect);
            GUILayout.BeginArea(new Rect(journalRect.x + 18f, journalRect.y + 12f, journalRect.width - 36f, journalRect.height - 24f));
            GUILayout.Label("Bilgi Defteri", title);
            GUILayout.Label(InfoCards.Journal.Count == 0 ? "Henüz kart yok." : "Görülen kartlar (" + InfoCards.Journal.Count + ") · J / Esc: kapat · I: kartlar " + (InfoCards.Enabled ? "açık" : "kapalı"), txtSmall);
            journalScroll = GUILayout.BeginScrollView(journalScroll);
            for (int i = InfoCards.Journal.Count - 1; i >= 0; i--)
            {
                var c = InfoCards.Journal[i];
                GUILayout.Space(6f);
                GUILayout.Label(InfoCards.CategoryLabel(c.category) + " · " + c.title, new GUIStyle(txtBold) { fontSize = 12, normal = { textColor = InfoCards.CategoryColor(c.category) } });
                GUILayout.Label(c.body, new GUIStyle(txt) { fontSize = 12 });
                if (!string.IsNullOrEmpty(c.keys)) GUILayout.Label(c.keys, new GUIStyle(txtSmall) { normal = { textColor = Gold } });
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        /// <summary>İmleç bir muhafızın üstündeyken: tür, kişilik, ne yaptığı.</summary>
        void DrawEnemyCard()
        {
            Enemy e = controller.HoverEnemy != null ? controller.HoverEnemy : controller.HoverBody;
            if (e == null) return;
            Vector2 m = ScreenToGui(GameInput.MousePosition);
            float W = Screen.width / S, H = Screen.height / S;
            string head = e.DisplayName + (e.elite ? "" : " · " + Traits.Name(e.trait));
            string body = e.elite ? "Naraya, saate ve taşa kanmaz. Kanca dışında yakın dövüş işlemez: önce sersemlet ya da kör et. Kılığı 6 m'den tanır. Yoklamayı o yapar."
                                  : (e.stationary ? "Sabit nöbetçi: yem seslerine gitmez. " : "") + Traits.Description(e.trait);
            if (e.Buddy != null && !e.IsDown) body += " EŞLİ: eşi (" + e.Buddy.DisplayName + ") kaybolursa fark eder, sese birlikte gelirler.";
            var bs = new GUIStyle(txtSmall) { fontSize = 11 };
            var ss = new GUIStyle(txtSmall) { fontSize = 11, normal = { textColor = Gold } };
            float bh = bs.CalcHeight(new GUIContent(body), 236f), sh = ss.CalcHeight(new GUIContent(e.StateLabel), 236f);
            float h = 26f + bh + sh + 8f;
            float x = Mathf.Min(m.x + 18f, W - 262f), y = Mathf.Min(m.y + 16f, H - h - 10f);
            Rect r = new Rect(x, y, 252f, h);
            Panel(r);
            GUI.DrawTexture(new Rect(x, y, 2f, h), e.elite ? accentTex : Tex(new Color(0.95f, 0.45f, 0.38f)));
            GUI.Label(new Rect(x + 8f, y + 5f, 236f, 16f), head, new GUIStyle(txtBold) { fontSize = 12, normal = { textColor = e.elite ? Gold : Paper } });
            GUI.Label(new Rect(x + 8f, y + 22f, 236f, bh), body, bs);
            GUI.Label(new Rect(x + 8f, y + 24f + bh, 236f, sh), e.StateLabel, ss);
        }

        // ---------------- Pencereler ----------------
        void Frame(Texture2D t, float W, float H)
        {
            float th = 3f;
            GUI.DrawTexture(new Rect(0, 0, W, th), t);
            GUI.DrawTexture(new Rect(0, H - th, W, th), t);
            GUI.DrawTexture(new Rect(0, 0, th, H), t);
            GUI.DrawTexture(new Rect(W - th, 0, th, H), t);
        }

        void DrawHelp(float W, float H)
        {
            float hh = Mathf.Min(660f, H - 40f);
            Rect r = new Rect(W * 0.5f - 330f, H * 0.5f - hh * 0.5f, 660f, hh);
            Panel(r);
            GUILayout.BeginArea(new Rect(r.x + 18f, r.y + 12f, r.width - 36f, r.height - 24f));
            GUILayout.Label("Kontroller", title);
            string[] rows =
            {
                "1 / 2 / 3: karakter seç (iki kez: odakla) · Tab: sıradaki · Sol tık: yürü / etkileşim · Shift + tık: koş",
                "A / S / D / F: yetenekler · Sağ tık / Esc: iptal · C: çömel · E: taşı / bırak · T: baygını bağla",
                "Space: Plan Modu · Enter: planı uygula · Shift + 1/2/3: tek karakter · Backspace: planları sil",
                "N (basılı): zamanı 3× hızlandır · Ctrl + saldırı: indir ve omuzla · F2: zorluk (Kolay / Normal / Zor)",
                "F5 / K: kayıt · F9 / L: yükle · V: koniler · H (basılı): vurgula · Q (basılı): göz · J: defter · I: kartlar · F8: tekrar testi",
                "Kamera: ok tuşları / ekran kenarı / orta tuş · Z / X: döndür · tekerlek: yakınlaştır · G: odakla",
                "",
                "HALDUN · güç ve liderlik: A Kanca (subaylar dahil) · S Kapış · D Nara · F Çifte (2 fişek, önündeki koniyi temizler, çok gürültülü)",
                "   Yığın devirir, kilitli kapıyı omuzlar (gürültülü), 2 ceset taşır. Liderlik: sahadayken Plan Modu'nda her karaktere 2. emir.",
                "LEYLA · sosyal ve hız: A Şapka iğnesi · S Kloroform · D Kolonya · F Sohbete tut (kılıkta bir muhafızın bakışını kilitler)",
                "   Kıyafet sepetinden kılık giyer: koşmaz, çömelmez, ceset taşımazsa sıradan muhafız görmez. Subay 6 m'den tanır. Sarmaşığa tırmanır, Fransızca not okur.",
                "HİLMİ · mekanizma ve menzil: A Mauser (subayı sersemletir) · S Çalar saat (tuşa tekrar bas: 3/5/8 sn) · D Tel tuzağı · F İlk yardım",
                "   Kilitli kapıyı sessizce açar, telgraf hattını keser (çan çalsa da takviye gelmez), mermi sandığından +1 fazla alır.",
                "",
                "Çizgili bölgede çömelen görünmez. Fener ışığında çömelmek gizlemez. Yüksekteyken çömelen görünmez, 4 m içindekine atlanır.",
                "Fark edilirsen muhafız bağırır, biri ÇANA koşar. Çan çalarsa liman alarmda ve kışladan takviye gelir.",
                "Subay ara ara yoklama yapar. Ayılan muhafız seni görmediyse sessizce döner. Bayılan arkadaşını bulan onu uyandırır.",
                "Bağlam: arkadan hızlı, çömelerek sessiz, çuvaldan pusu, su kenarında suya çek, önden yavaş ve gürültülü.",
            };
            var hs = new GUIStyle(txt) { fontSize = 12 };
            foreach (var s in rows) GUILayout.Label(s, hs);
            GUILayout.EndArea();
        }

        void DrawEnd(float W, float H, string ttl, string body, Color c, GameManager gm)
        {
            GUI.DrawTexture(new Rect(0, 0, W, H), Tex(new Color(0f, 0f, 0f, 0.6f)));
            var badges = gm.Victory ? gm.BadgeResults : null;
            int cols = badges != null && badges.Count > 8 ? 2 : 1; // v1.7: çok rozet varsa iki sütun
            float bh = badges != null ? 30f + Mathf.CeilToInt(badges.Count / (float)cols) * 34f : 0f;
            float pw = cols == 2 ? 680f : 500f;
            Rect r = new Rect(W * 0.5f - pw * 0.5f, H * 0.5f - (250f + bh) * 0.5f, pw, 250f + bh);
            Panel(r);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 2f), Tex(c));
            GUI.Label(new Rect(r.x, r.y + 14f, r.width, 28f), ttl, new GUIStyle(centerSt) { fontSize = 20, fontStyle = FontStyle.Bold, normal = { textColor = c } });
            GUI.Label(new Rect(r.x + 24f, r.y + 46f, r.width - 48f, 36f), body, new GUIStyle(centerSt) { fontSize = 12, wordWrap = true });
            var ss = new GUIStyle(txtSmall) { fontSize = 12, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            GUI.Label(new Rect(r.x, r.y + 92f, r.width, 18f), "Süre " + FormatTime(gm.PlayTime) + "   ·   Zorluk " + Difficulty.Name + "   ·   Alarm " + gm.AlarmCount, ss);
            GUI.Label(new Rect(r.x, r.y + 112f, r.width, 18f), "Öldürme " + gm.Kills + "   ·   Bayıltma " + gm.Knockouts + "   ·   Kaza " + gm.Accidents, ss);
            GUI.Label(new Rect(r.x, r.y + 132f, r.width, 18f), "Kayıt " + gm.SaveCount + "   ·   Yükleme " + gm.LoadCount + (gm.SecretsTotal > 0 ? "   ·   Gizli not " + gm.SecretsFound + "/" + gm.SecretsTotal : ""), ss);
            if (!string.IsNullOrEmpty(gm.LastAlarmReason) && gm.GameOver)
                GUI.Label(new Rect(r.x + 20f, r.y + 152f, r.width - 40f, 18f), "Son alarm: " + gm.LastAlarmReason, new GUIStyle(ss) { wordWrap = true, normal = { textColor = new Color(1f, 0.7f, 0.6f) } });
            EndButtons(r, gm);
            if (badges == null) return;
            float y = r.y + 176f;
            GUI.Label(new Rect(r.x + 24f, y, r.width - 48f, 18f), "ROZETLER  " + badges.FindAll(b => b.earned).Count + " / " + badges.Count, new GUIStyle(txtTiny) { fontStyle = FontStyle.Bold, normal = { textColor = Gold } });
            y += 22f;
            int perCol = Mathf.CeilToInt(badges.Count / (float)cols);
            float colW = (r.width - 48f) / cols;
            for (int i = 0; i < badges.Count; i++)
            {
                var b = badges[i];
                float bx = r.x + 24f + (i / perCol) * colW, by = y + (i % perCol) * 34f;
                Color bc = b.earned ? Gold : b.everEarned ? new Color(0.75f, 0.7f, 0.55f) : new Color(0.5f, 0.5f, 0.52f);
                GUI.DrawTexture(new Rect(bx, by + 4f, 10f, 10f), Tex(b.earned ? Gold : new Color(0.3f, 0.3f, 0.32f)));
                GUI.Label(new Rect(bx + 18f, by, colW - 24f, 16f), b.name + (b.earned ? "" : b.everEarned ? " (önceden)" : ""), new GUIStyle(txtBold) { fontSize = 12, wordWrap = false, normal = { textColor = bc } });
                GUI.Label(new Rect(bx + 18f, by + 15f, colW - 24f, 16f), b.desc, new GUIStyle(txtTiny) { wordWrap = false, clipping = TextClipping.Clip, normal = { textColor = b.earned ? Paper : Muted } });
            }
        }

        /// <summary>Bölüm sonu / başarısızlık düğmeleri (v1.6).</summary>
        void EndButtons(Rect r, GameManager gm)
        {
            float bw = 146f, gap = 10f, y = r.yMax - 46f, x = r.x + (r.width - (bw * 3f + gap * 2f)) * 0.5f;
            if (gm.Victory)
            {
                var next = Flow.NextAfter(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
                bool canNext = next != null && Flow.InBuild(next.scene);
                if (UIKit.BoxButton(new Rect(x, y, bw, 32f), canNext ? "Devam: " + next.title : "Devam", true, true)) Flow.ContinueFromCurrent();
                if (UIKit.BoxButton(new Rect(x + bw + gap, y, bw, 32f), "Tekrar oyna")) gm.Restart();
                if (UIKit.BoxButton(new Rect(x + (bw + gap) * 2f, y, bw, 32f), "Ana menü")) Flow.ToMenu();
            }
            else
            {
                if (UIKit.BoxButton(new Rect(x, y, bw, 32f), "Son kayda dön", true, true)) gm.QuickLoad();
                if (UIKit.BoxButton(new Rect(x + bw + gap, y, bw, 32f), "Baştan başla")) gm.Restart();
                if (UIKit.BoxButton(new Rect(x + (bw + gap) * 2f, y, bw, 32f), "Ana menü")) Flow.ToMenu();
            }
        }

        void Shadow(Rect r, string text, GUIStyle st)
        {
            var sh = new GUIStyle(st) { normal = { textColor = new Color(0f, 0f, 0f, 0.75f * st.normal.textColor.a) } };
            GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), text, sh);
            GUI.Label(r, text, st);
        }

        static string FormatAgo(float s) => s < 60f ? Mathf.FloorToInt(s) + " sn önce" : Mathf.FloorToInt(s / 60f) + " dk önce";
        static string FormatTime(float s) { int m = Mathf.FloorToInt(s / 60f), sec = Mathf.FloorToInt(s % 60f); return m + ":" + sec.ToString("00"); }
    }
}
