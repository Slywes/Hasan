using System;
using System.Collections.Generic;
using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// Sığınak (v1.6): Nuri Baba'nın kahvehanesinin arka odası, bölümler arası. Ekiple konuş (seçimler ilişkiyi değiştirir),
    /// Nuri Baba'nın gazetesini oku, teçhizat masasından sıradaki işe bir alet seç, haritadan sıradaki bölüme geç.
    /// Konuşmalar sinema diliyle oynar: konuşana kesme, seslendirme, jestler.
    /// </summary>
    public class Siginak : MonoBehaviour
    {
        [Header("Kamera")]
        public Transform cameraRig;
        public Vector3 basePos, baseLook;
        public float baseFov = 34f;

        class Talk
        {
            public string id, title, sub;
            public Func<bool> visible = () => true;
            public List<StoryLine> lines = new List<StoryLine>();
            public string[] choices;
            public List<StoryLine>[] replies;
            public Action<int> onChoice;
        }

        readonly List<Talk> talks = new List<Talk>();
        enum Page { Main, Talking, Paper, Loadout, Map }
        Page page;
        Talk cur; List<StoryLine> playing; int idx; float t, dur; bool choosing;
        bool cutValid; CineCam.Kind cutKind; float cutSide; Mannequin cutSp, cutLs;
        Camera cam; float t0;

        void Awake()
        {
            if (GetComponent<AudioManager>() == null) gameObject.AddComponent<AudioManager>();
            GameSettings.ApplyOnce();
            Time.timeScale = 1f;
            Build();
        }

        void Start()
        {
            t0 = Time.unscaledTime;
            if (cameraRig != null) cam = cameraRig.GetComponentInChildren<Camera>();
            Flow.Unlock("siginak1");
        }

        public static string LoadoutName(string id) => id == "fisek" ? "Yorgo'nun fişekleri (Haldun: çifte +1)" : id == "kolonya" ? "İki şişe kolonya (Leyla: kolonya bekleme −4 sn)" : id == "tel" ? "Yedek tel makarası (Hilmi: tel tuzağı +1)" : "Seçilmedi";

        // ---------------- Konuşmalar ----------------
        void Build()
        {
            talks.Add(new Talk
            {
                id = "SIGINAK_LEYLA", title = "Leyla ile konuş", sub = "Masada, soğumuş bir kahvenin başında",
                lines = new List<StoryLine>
                {
                    new StoryLine("Haldun", "Bir tercüman neden canını tehlikeye atar?", 3f),
                    new StoryLine("Leyla", "Babam gazeteciydi. Geçen yıl bir ihbar mektubu yüzünden Malta'ya sürüldü.", 4f),
                    new StoryLine("Leyla", "O büroda her gün kimin tutuklanacağını, kimin sürüleceğini ilk ben okuyorum. Selim'in adını da ben okudum.", 5f),
                    new StoryLine("Leyla", "O mektubu yazarken ellerim titriyordu, Haldun Bey. Yine de yazdım.", 4f),
                },
                choices = new[] { "\"Sana güveniyorum.\"", "\"Crane'e ne kadar yakınsın?\"" },
                replies = new[]
                {
                    new List<StoryLine> { new StoryLine("Leyla", "Acele etmeyin, Yüzbaşım. Güven pahalı bir şeydir. Ama planınız iyiydi, kabul ediyorum.", 4.5f) },
                    new List<StoryLine> { new StoryLine("Leyla", "Kahvesini getirecek kadar. Mektuplarını okuyacak kadar. Siz de bu sayede Selim'in nerede olduğunu biliyorsunuz.", 5f),
                                          new StoryLine("Haldun", "Unutmayacağım.", 2.2f) },
                },
                onChoice = c => { if (c == 0) Flow.AddRelation("Leyla", 1); else Flow.SetFlag("LEYLA_SUPHE", true); },
            });
            talks.Add(new Talk
            {
                id = "SIGINAK_HILMI", title = "Hilmi ile konuş", sub = "Tezgâhta, bir saatin içini açmış",
                lines = new List<StoryLine>
                {
                    new StoryLine("Hilmi", "Bu saat kırk yıldır çalışır, evlat. Bir kez bile geri kalmadı.", 3.5f),
                    new StoryLine("Haldun", "Dükkânı kaybettin, Usta.", 2.5f),
                    new StoryLine("Hilmi", "Dükkân dört duvardır. Ustalık parmaklarda. Onlar daha duruyor.", 4f),
                    new StoryLine("Hilmi", "Mehmet'in saatini de kurdum bu akşam. Her akşam kurarım.", 3.5f),
                    new StoryLine("Haldun", "Oğlun mu?", 2f),
                    new StoryLine("Hilmi", "Conkbayırı. Tüfeğini ben yapmıştım. Cesedi hiç bulunamadı.", 4f),
                },
                choices = new[] { "\"Selim'i geri getireceğiz, Usta. Söz.\"", "\"Bu iş sana göre değil, Usta. Yaşın geçti.\"" },
                replies = new[]
                {
                    new List<StoryLine> { new StoryLine("Hilmi", "Söz verme, evlat. Söz ağırdır. Sadece... dikkat et.", 3.5f) },
                    new List<StoryLine> { new StoryLine("Hilmi", "Acele işe şeytan karışır, Yüzbaşım. Senin acelen, benim yaşım. Bakalım hangisi önce yorulur.", 5f) },
                },
                onChoice = c => Flow.AddRelation("Hilmi", c == 0 ? 1 : -1),
            });
            talks.Add(new Talk
            {
                id = "SIGINAK_NURI", title = "Nuri Baba ile konuş", sub = "Mangalın başında tespih çekiyor",
                lines = Flow.Flag("HASAN_GOMULDU")
                    ? new List<StoryLine>
                    {
                        new StoryLine("Nuri Baba", "Hasan'ı Eyüp'e götürdüm. Bir servinin dibine. Taşına adını kendi elimle kazıdım.", 4.5f),
                        new StoryLine("Haldun", "Sağ ol, Nuri Baba.", 2.2f),
                        new StoryLine("Nuri Baba", "Bana değil. Ağır yükü sen taşıdın, evlat.", 3f),
                    }
                    : new List<StoryLine>
                    {
                        new StoryLine("Nuri Baba", "Hasan'ı alamadınız, biliyorum. Sabah toplu mezara götürdüler.", 4f),
                        new StoryLine("Haldun", "Biliyorum.", 2f),
                        new StoryLine("Nuri Baba", "Yerini öğrendim. Bir gün taş dikeriz. Bugün değil.", 3.5f),
                    },
            });
            var nuri = talks[talks.Count - 1];
            if (Flow.Flag("MAHPUS_KURTARILDI"))
            {
                nuri.lines.Add(new StoryLine("Nuri Baba", "Sabah Karaköy'de bir kafes boş bulunmuş. Bütün çarşı onu konuşuyor. Sizin işiniz, değil mi?", 4.5f));
                nuri.lines.Add(new StoryLine("Haldun", "Bilmem.", 1.8f));
                nuri.lines.Add(new StoryLine("Nuri Baba", "Bilmezsin tabii. Ama iyi ettin, evlat.", 3f));
            }
            if (Flow.Flag("BILDIRI_YIRTILDI"))
                nuri.lines.Add(new StoryLine("Nuri Baba", "Bildirileri de yırtmışsınız. Mahallenin çocukları kömürle duvarlara yazmaya başlamış bile: \"Bu şehir uyumaz.\"", 5f));
            nuri.lines.Add(new StoryLine("Nuri Baba", "Bu kahvehane yüz yıldır sır saklar. Sizinkini de saklar. Hem ben kör değilim, millet öyle sanıyor.", 5f));
            nuri.lines.Add(new StoryLine("Nuri Baba", "Leyla Hanım'ın babası Nurettin Bey bu masada otururdu. Kızı ona çok benzer: dili keskin, yüreği yumuşak.", 5f));
            talks.Add(new Talk
            {
                id = "SIGINAK_HALDUN", title = "Pencereden bak", sub = "Haldun, yalnız",
                lines = new List<StoryLine>
                {
                    new StoryLine("Haldun", "(Gazze'de on bir adam. Bu gece iki kişiyi daha yanıma aldım.)", 4f),
                    new StoryLine("Haldun", "(Hasan derdi ki: Yüzbaşım, yük paylaşılınca hafifler.)", 3.5f),
                    new StoryLine("Haldun", "(Bakalım, Hasan. Bakalım.)", 3f),
                },
            });
        }

        // ---------------- Akış ----------------
        void Update()
        {
            if (page == Page.Talking) UpdateTalk();
            else if (GameInput.Down(GKey.Escape) && page != Page.Main) page = Page.Main;
            UpdateCamera();
        }

        void StartTalk(Talk tk)
        {
            cur = tk; playing = tk.lines; idx = 0; choosing = false; page = Page.Talking;
            BeginLine();
        }

        void BeginLine()
        {
            t = 0f;
            if (playing == null || idx >= playing.Count) { EndPart(); return; }
            var l = playing[idx];
            dur = l.duration;
            float vo = VoiceOver.Play(l.speaker, l.text, l.duration, l.text.StartsWith("("));
            if (vo > 0f) dur = Mathf.Max(l.duration, vo + 0.45f);
            else AudioManager.Instance?.Babble(l.speaker, l.text.Length, l.text.StartsWith("("));
            // konuşana kes
            cutValid = false;
            var sp = Mannequin.FindActor(l.speaker);
            if (sp != null)
            {
                var ls = Mannequin.NearestOther(sp, 7f);
                float side = CineCam.SideOf(sp, ls, basePos);
                if (CineCam.Pick(sp, ls, idx, side, out cutKind, out cutSide)) { cutValid = true; cutSp = sp; cutLs = ls; }
            }
        }

        void EndPart()
        {
            VoiceOver.Stop();
            if (cur.choices != null && playing == cur.lines) { choosing = true; cutValid = false; return; }
            Flow.SetFlag(cur.id, true);
            page = Page.Main; cur = null; playing = null; cutValid = false;
        }

        void UpdateTalk()
        {
            if (choosing) return;
            t += Time.unscaledDeltaTime;
            bool next = GameInput.Down(GKey.Space) || GameInput.Down(GKey.Enter) || (GameInput.LeftDown && !choosing);
            if (GameInput.Down(GKey.Escape)) { idx = playing.Count; BeginLine(); return; }
            if (next || t >= dur) { idx++; BeginLine(); }
        }

        void Choose(int c)
        {
            choosing = false;
            cur.onChoice?.Invoke(c);
            playing = cur.replies[c]; idx = 0;
            BeginLine();
        }

        void UpdateCamera()
        {
            if (cameraRig == null) return;
            float time = Time.unscaledTime - t0;
            Vector3 pos = basePos + new Vector3(Mathf.Sin(time * 0.07f) * 0.6f, 0f, Mathf.Sin(time * 0.05f) * 0.3f);
            Vector3 look = baseLook;
            float fov = baseFov;
            if (page == Page.Talking && cutValid && cutSp != null)
            {
                CineCam.Frame(cutSp, cutLs, cutKind, cutSide, out pos, out look, out fov);
                float lp = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.5f, dur)));
                pos = Vector3.Lerp(pos, pos + (look - pos).normalized * 0.3f, lp);
                cameraRig.position = pos;
            }
            else cameraRig.position = Vector3.Lerp(cameraRig.position, pos, 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime));
            cameraRig.rotation = Quaternion.LookRotation(look - cameraRig.position) * CineCam.Handheld(0.3f, 4f);
            if (cam != null) cam.fieldOfView = page == Page.Talking && cutValid ? fov : Mathf.Lerp(cam.fieldOfView, baseFov, 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime));
        }

        // ---------------- Arayüz ----------------
        void OnGUI()
        {
            Vector2 sz = UIKit.Begin();
            float W = sz.x, H = sz.y;
            if (page == Page.Talking) DrawTalk(W, H);
            else
            {
                GUI.DrawTexture(new Rect(0, 0, 520f, H), HudArt.Gradient(new Color(0f, 0f, 0f, 0.5f), new Color(0f, 0f, 0f, 0.65f)));
                GUI.Label(new Rect(50f, 50f, 600f, 40f), "Sığınak", UIKit.Label(40, UIKit.Paper, TextAnchor.UpperLeft, true));
                UIKit.Rect(new Rect(52f, 98f, 90f, 2f), UIKit.Gold);
                GUI.Label(new Rect(52f, 106f, 600f, 22f), "Nuri Baba'nın kahvehanesi, arka oda · 18 Mart 1920, gece", UIKit.Label(15, UIKit.Muted));
                switch (page)
                {
                    case Page.Paper: DrawPaper(W, H); break;
                    case Page.Loadout: DrawLoadout(W, H); break;
                    case Page.Map: DrawMap(W, H); break;
                    default: DrawMain(W, H); break;
                }
                DrawTeam(W, H);
            }
            UIKit.End();
        }

        void DrawMain(float W, float H)
        {
            float x = 40f, y = 160f, w = 440f, bh = 56f;
            foreach (var tk in talks)
            {
                if (!tk.visible()) continue;
                bool done = Flow.Flag(tk.id);
                if (UIKit.Button(new Rect(x, y, w, bh), tk.title + (done ? "  ✓" : ""), true, tk.sub)) StartTalk(tk);
                y += bh + 2f;
            }
            y += 10f; UIKit.Divider(x + 14f, y, w - 28f); y += 12f;
            if (UIKit.Button(new Rect(x, y, w, bh), "Nuri Baba'nın gazetesi", true, "İkdam · 18 Mart 1920")) { page = Page.Paper; Flow.SetFlag("SIGINAK_GAZETE", true); } y += bh + 2f;
            if (UIKit.Button(new Rect(x, y, w, bh), "Teçhizat masası", true, "Seçili: " + LoadoutName(Flow.Loadout))) page = Page.Loadout; y += bh + 2f;
            if (UIKit.Button(new Rect(x, y, w, bh), "Haritaya bak", true, "Sıradaki iş: Pera Palas balosu")) page = Page.Map; y += bh + 2f;
            if (UIKit.Button(new Rect(x, y, w, bh), "Ana menü")) Flow.ToMenu();
        }

        void DrawTeam(float W, float H)
        {
            Rect r = new Rect(W - 300f, 40f, 260f, 124f);
            UIKit.Panel(r, 0.85f);
            GUI.Label(new Rect(r.x + 16f, r.y + 10f, 220f, 20f), "EKİP", UIKit.Label(12, UIKit.Gold, TextAnchor.UpperLeft, true));
            void Row(float y, string who, string what, int v, Color c)
            {
                GUI.Label(new Rect(r.x + 16f, y, 90f, 20f), who, UIKit.Label(14, c, TextAnchor.MiddleLeft, true));
                GUI.Label(new Rect(r.x + 90f, y, 90f, 20f), what, UIKit.Label(12, UIKit.Muted, TextAnchor.MiddleLeft));
                for (int i = 0; i < 3; i++) UIKit.Rect(new Rect(r.x + 182f + i * 22f, y + 7f, 18f, 6f), i < v + 1 ? c : new Color(1f, 1f, 1f, 0.12f));
            }
            Row(r.y + 36f, "Leyla", "güven", Mathf.Clamp(Flow.Relation("Leyla"), -1, 2), new Color(0.7f, 0.42f, 0.85f));
            Row(r.y + 62f, "Hilmi", "saygı", Mathf.Clamp(Flow.Relation("Hilmi"), -1, 2), new Color(0.25f, 0.72f, 0.66f));
            GUI.Label(new Rect(r.x + 16f, r.y + 90f, 230f, 28f), Flow.Flag("HASAN_GOMULDU") ? "Hasan Eyüp'te, bir servinin dibinde." : "Hasan'ın naaşı alınamadı.", UIKit.Label(11, UIKit.Muted));
        }

        void DrawTalk(float W, float H)
        {
            float bar = H * 0.11f;
            UIKit.Rect(new Rect(0, 0, W, bar), Color.black);
            UIKit.Rect(new Rect(0, H - bar, W, bar), Color.black);
            if (choosing)
            {
                float cw = 620f, x = W * 0.5f - cw * 0.5f, y = H - bar - 40f - cur.choices.Length * 52f;
                UIKit.Panel(new Rect(x - 16f, y - 46f, cw + 32f, cur.choices.Length * 52f + 60f), 0.9f);
                GUI.Label(new Rect(x, y - 36f, cw, 24f), "Haldun ne der?", UIKit.Label(14, UIKit.Gold, TextAnchor.UpperLeft, true));
                for (int i = 0; i < cur.choices.Length; i++)
                    if (UIKit.Button(new Rect(x, y + i * 52f, cw, 48f), (i + 1) + ".  " + cur.choices[i], true, null, 18)) Choose(i);
                if (GameInput.Down(GKey.Alpha1)) Choose(0);
                else if (GameInput.Down(GKey.Alpha2) && cur.choices.Length > 1) Choose(1);
                return;
            }
            if (playing == null || idx >= playing.Count) return;
            var l = playing[idx];
            float a = Mathf.Clamp01(t / 0.25f);
            Color prev = GUI.color; GUI.color = new Color(1f, 1f, 1f, a);
            float ss = GameSettings.SubtitleScale;
            Color nc = l.speaker == "Leyla" ? new Color(0.7f, 0.42f, 0.85f) : l.speaker == "Hilmi" ? new Color(0.25f, 0.72f, 0.66f) : l.speaker == "Nuri Baba" ? new Color(0.75f, 0.68f, 0.5f) : new Color(0.88f, 0.48f, 0.22f);
            GUI.Label(new Rect(W * 0.15f, H - bar - 74f * ss, W * 0.7f, 24f * ss), l.speaker, UIKit.Label(Mathf.RoundToInt(16 * ss), nc, TextAnchor.MiddleCenter, true));
            bool inner = l.text.StartsWith("(");
            GUI.Label(new Rect(W * 0.12f, H - bar - 48f * ss, W * 0.76f, 70f * ss), inner ? "<i>" + l.text + "</i>" : l.text, UIKit.Label(Mathf.RoundToInt(18 * ss), UIKit.Paper, TextAnchor.UpperCenter));
            GUI.color = prev;
            GUI.Label(new Rect(W - 340f, H - 24f, 320f, 18f), "Space: devam · Esc: geç", UIKit.Label(11, new Color(1f, 1f, 1f, 0.45f), TextAnchor.MiddleRight));
        }

        void DrawPaper(float W, float H)
        {
            Rect r = new Rect(W * 0.5f - 330f, 70f, 660f, H - 150f);
            UIKit.Rect(new Rect(r.x + 6f, r.y + 8f, r.width, r.height), new Color(0f, 0f, 0f, 0.4f));
            UIKit.Rect(r, new Color(0.88f, 0.84f, 0.74f));
            Color ink = new Color(0.15f, 0.12f, 0.1f);
            GUI.Label(new Rect(r.x, r.y + 18f, r.width, 50f), "İKDAM", UIKit.Label(44, ink, TextAnchor.UpperCenter, true));
            GUI.Label(new Rect(r.x, r.y + 70f, r.width, 20f), "18 Mart 1920 · Çarşamba · Sansür heyetinin izniyle", UIKit.Label(12, ink, TextAnchor.UpperCenter));
            UIKit.Rect(new Rect(r.x + 30f, r.y + 94f, r.width - 60f, 2f), ink);
            GUI.Label(new Rect(r.x + 34f, r.y + 106f, r.width - 68f, 34f), "ŞEHİRDE SIKIYÖNETİM: SOKAĞA ÇIKMA YASAĞI UZATILDI", UIKit.Label(19, ink, TextAnchor.UpperLeft, true));
            GUI.Label(new Rect(r.x + 34f, r.y + 140f, r.width - 68f, 120f),
                "Dersaadet'te ikinci gün. Galata ve Pera'da devriyeler artırıldı, gece yarısından sonra sokağa çıkanların tutuklanacağı ilan edildi. " +
                "Dün gece Galata karakolunda bir kargaşa yaşandığı, Liman İdaresi'nden bazı evrakın kaybolduğu rivayet ediliyor." +
                (Flow.Flag("MAHPUS_KURTARILDI") ? " Karaköy'de sabaha karşı bir tutuklu kafesinin boş bulunduğu da konuşuluyor." : "") +
                (Flow.Flag("BILDIRI_YIRTILDI") ? " Galata'da işgal bildirilerinin yırtıldığı görüldü." : "") + " Resmî bir açıklama yapılmadı.", UIKit.Label(14, ink));
            UIKit.Rect(new Rect(r.x + 30f, r.y + 268f, r.width - 60f, 1f), ink);
            GUI.Label(new Rect(r.x + 34f, r.y + 278f, (r.width - 80f) * 0.5f, 30f), "TUTUKLANANLAR NEREDE?", UIKit.Label(15, ink, TextAnchor.UpperLeft, true));
            GUI.Label(new Rect(r.x + 34f, r.y + 304f, (r.width - 80f) * 0.5f, 170f),
                "Aileler Bekirağa Bölüğü'nün kapısında bekliyor. Bazı mahpusların Malta'ya gönderileceği söyleniyor. Kimin nereye götürüldüğüne dair liste yayımlanmadı.", UIKit.Label(13, ink));
            float rx = r.x + 46f + (r.width - 80f) * 0.5f;
            GUI.Label(new Rect(rx, r.y + 278f, (r.width - 80f) * 0.5f, 30f), "PERA PALAS'TA BALO", UIKit.Label(15, ink, TextAnchor.UpperLeft, true));
            GUI.Label(new Rect(rx, r.y + 304f, (r.width - 80f) * 0.5f, 170f),
                "Sivil İrtibat Bürosu, \"şehrin ileri gelenleriyle dostluk\" amacıyla yarın akşam Pera Palas'ta bir balo veriyor. Davetliler arasında bürodan Yüzbaşı Crane'in de bulunacağı bildiriliyor.", UIKit.Label(13, ink));
            GUI.Label(new Rect(r.x + 34f, r.yMax - 60f, r.width - 68f, 40f), "Kenarda Nuri Baba'nın kurşun kalemle notu: \"Balo. Yarın. Ben size bir hanımefendi elbisesi bulurum.\"", UIKit.Label(13, new Color(0.35f, 0.2f, 0.12f)));
            if (UIKit.BoxButton(new Rect(r.x, r.yMax + 12f, 160f, 32f), "‹ Geri")) page = Page.Main;
        }

        void DrawLoadout(float W, float H)
        {
            float cw = 300f, gap = 20f, x = W * 0.5f - (cw * 3f + gap * 2f) * 0.5f + 140f, y = 190f;
            GUI.Label(new Rect(x, y - 44f, 900f, 30f), "Teçhizat masası: sıradaki işe tek bir alet götürebilirsin", UIKit.Label(18, UIKit.Paper, TextAnchor.UpperLeft, true));
            string[] ids = { "fisek", "kolonya", "tel" };
            string[] heads = { "Yorgo'nun fişekleri", "İki şişe kolonya", "Yedek tel makarası" };
            string[] whos = { "Haldun", "Leyla", "Hilmi" };
            string[] desc = { "Çifteye +1 fişek. Son çare biraz daha uzun sürer, ama Galata yine duyar.", "Kolonya şişesinin bekleme süresi 4 sn kısalır. Kör bir subay herkesin hedefidir.", "Tel tuzağına +1 makara. Devriye yollarını daha cömert döşe." };
            Color[] cs = { new Color(0.88f, 0.48f, 0.22f), new Color(0.7f, 0.42f, 0.85f), new Color(0.25f, 0.72f, 0.66f) };
            AbilityKind[] icons = { AbilityKind.Shotgun, AbilityKind.ThrowBlind, AbilityKind.Trap };
            for (int i = 0; i < 3; i++)
            {
                Rect r = new Rect(x + i * (cw + gap), y, cw, 300f);
                bool sel = Flow.Loadout == ids[i];
                UIKit.Panel(r, sel ? 1f : 0.8f);
                if (sel) UIKit.Rect(new Rect(r.x, r.y, r.width, 3f), UIKit.Gold);
                Color p = GUI.color; GUI.color = cs[i];
                GUI.DrawTexture(new Rect(r.center.x - 32f, r.y + 26f, 64f, 64f), HudArt.Icon(icons[i]));
                GUI.color = p;
                GUI.Label(new Rect(r.x + 16f, r.y + 106f, r.width - 32f, 24f), heads[i], UIKit.Label(18, sel ? UIKit.Gold : UIKit.Paper, TextAnchor.UpperCenter, true));
                GUI.Label(new Rect(r.x + 16f, r.y + 132f, r.width - 32f, 20f), whos[i], UIKit.Label(13, cs[i], TextAnchor.UpperCenter, true));
                GUI.Label(new Rect(r.x + 20f, r.y + 160f, r.width - 40f, 80f), desc[i], UIKit.Label(13, UIKit.Muted, TextAnchor.UpperCenter));
                if (UIKit.BoxButton(new Rect(r.x + 50f, r.yMax - 48f, r.width - 100f, 32f), sel ? "Seçildi" : "Bunu al", sel)) Flow.Loadout = ids[i];
            }
            GUI.Label(new Rect(x, y + 316f, 900f, 40f), "Seçim kaydedilir ve sıradaki bölümün başında uygulanır (Chapter 1'i yeniden oynarsan orada da geçerlidir).", UIKit.Small);
            if (UIKit.BoxButton(new Rect(x, y + 356f, 160f, 32f), "‹ Geri")) page = Page.Main;
        }

        void DrawMap(float W, float H)
        {
            Rect r = new Rect(W * 0.5f - 200f, 170f, 640f, 360f);
            UIKit.Panel(r);
            GUI.Label(new Rect(r.x + 24f, r.y + 18f, r.width - 48f, 30f), "Sıradaki iş", UIKit.Title);
            var next = Flow.ById("ch2");
            GUI.Label(new Rect(r.x + 24f, r.y + 62f, r.width - 48f, 30f), next.title + " · " + next.subtitle, UIKit.Label(22, UIKit.Paper, TextAnchor.UpperLeft, true));
            GUI.Label(new Rect(r.x + 24f, r.y + 98f, r.width - 48f, 90f),
                "Pera Palas'ta Yüzbaşı Crane'in balosu. Leyla davetli bir hanımefendi, Haldun ve Hilmi uşakları. Selim'in dosyası büronun kasasında.\n\n" +
                "<color=#F2B84A>Yapım aşamasında.</color> Önce Chapter 1 bütün sistemleriyle bitiyor, sonra Pera gelecek.", UIKit.Label(14, UIKit.Muted));
            float y = r.y + 220f;
            if (UIKit.Button(new Rect(r.x + 10f, y, r.width - 20f, 46f), "Chapter 1'i yeniden oyna", Flow.InBuild("Ch1_Galata"), "Seçtiğin teçhizatla")) Flow.LoadScene("Ch1_Galata"); y += 50f;
            if (UIKit.Button(new Rect(r.x + 10f, y, r.width - 20f, 46f), "‹ Geri")) page = Page.Main;
        }
    }
}
