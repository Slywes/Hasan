using System.Collections.Generic;
using UnityEngine;

namespace IstanbulGolgeleri
{
    // =====================================================================================
    //  CHAPTER 1 — "GALATA'NIN GECESİ" (gri kutu, v1.0)
    //  v1.5: üç kişilik ekip (Haldun, Leyla, Hilmi). Karaköy → Galata karakolu (Hasan'ın naaşı, isteğe bağlı) → Liman İdaresi (sevk sayfası,
    //  yoklama) → Yüksekkaldırım → Kuledibi (projektör) → sığınak. Tasarım: docs/07-hikaye-kitabi.md, Chapter 1.
    // =====================================================================================

    /// <summary>Bölüm yöneticisi: hedef metinleri, isteğe bağlı naaş, bildiriler (iç ses), sayfa sonrası artan devriyeler, kapanış.</summary>
    public class Chapter1Director : MonoBehaviour
    {
        public PlayerUnit haldun, leyla, hilmi;
        public Enemy hasanBody;
        public HidingSpot cart;
        public ClosingSequence closing;
        public Vector3[] posters = new Vector3[0];
        public string[] posterLines = new string[0];
        public Vector3 extraPatrolSpawn;
        public Vector3[] extraPatrolA = new Vector3[0];
        public Vector3[] extraPatrolB = new Vector3[0];
        public Vector3 karakolCenter, limanCenter, plateauCenter;
        [Header("Şafak devriyeleri (sabah ezanında çıkar)")]
        public Vector3[] dawnPatrolA = new Vector3[0], dawnPatrolB = new Vector3[0], dawnPatrolC = new Vector3[0], dawnPatrolD = new Vector3[0];

        public bool Begun { get; private set; }
        readonly HashSet<int> postersRead = new HashSet<int>();
        bool carriedOnce, pageReactionDone, closingStarted, karakolLine, limanLine, plateauLine, penLine, sewerLine;

        static readonly Color HaldunC = new Color(0.88f, 0.48f, 0.22f);
        static readonly Color NuriC = new Color(0.75f, 0.68f, 0.5f);
        static readonly Color LeylaC = new Color(0.7f, 0.42f, 0.85f);
        static readonly Color HilmiC = new Color(0.25f, 0.72f, 0.66f);
        static Color ColorOf(string who) => who == "Nuri Baba" ? NuriC : who == "Leyla" ? LeylaC : who == "Hilmi" ? HilmiC : who == "" ? Color.gray : HaldunC;

        /// <summary>Herhangi bir canlı ekip üyesi noktaya bu mesafeden yakın mı?</summary>
        bool TeamNear(Vector3 p, float r, bool requireHigh = false)
        {
            foreach (var u in new[] { haldun, leyla, hilmi })
                if (u != null && !u.IsDead && Flat(u.transform.position, p) < r && (!requireHigh || u.transform.position.y > 3f)) return true;
            return false;
        }
        PlayerUnit Nearest(Vector3 p)
        {
            PlayerUnit best = null; float bd = float.MaxValue;
            foreach (var u in new[] { haldun, leyla, hilmi })
                if (u != null && !u.IsDead) { float d = Flat(u.transform.position, p); if (d < bd) { bd = d; best = u; } }
            return best;
        }

        const string ObjBefore = "Galata'ya gir: Liman İdaresi'ndeki sevk defterinden tutuklananların sayfasını al.";
        const string ObjAfter = "Sayfa sende. Yüksekkaldırım'dan Kuledibi'ne çık ve sığınağa ulaş (kuzeybatı, kapının önü).";

        public void Begin()
        {
            if (Begun) return;
            Begun = true;
            var gm = GameManager.Instance;
            gm.objectiveText = ObjBefore;
            gm.optionalText = "";
            // v1.7: yan hedefler
            gm.Sides.Clear();
            gm.Sides.Add(new SideObjective("hasan", "Hasan'ın naaşını Nuri Baba'nın arabasına taşı", () => gm.OptionalDone));
            gm.Sides.Add(new SideObjective("kafes", "Karaköy'deki tutuklu kafesini aç", () => Ch1State.PrisonersFreed));
            gm.Sides.Add(new SideObjective("bildiri", "İşgal bildirilerini yırt", () => Ch1State.PostersTotal > 0 && Ch1State.PostersTorn >= Ch1State.PostersTotal, () => Ch1State.PostersTorn + "/" + Ch1State.PostersTotal));
            gm.Sides.Add(new SideObjective("not", "Fransızca notları oku (Leyla)", () => gm.SecretsTotal > 0 && gm.SecretsFound >= gm.SecretsTotal, () => gm.SecretsFound + "/" + gm.SecretsTotal));
            gm.Sides.Add(new SideObjective("yol", "Gizli bir yol kullan (lağım ya da Yorgo'nun kayığı)", () => Ch1State.SecretRouteUsed));
            Line("Haldun", "(Bu gece karanlık bizim. Ama sabah ezanına kadar.)", true, 0.6f);
            Line("Hilmi", "Ezana on üç dakika var. Saatim hiç yanılmaz.", true, 3.2f);
            Line("Leyla", "Liman İdaresi doğuda. Defter orada, ben okurum.", true, 6.2f);
            Line("Hilmi", "Yorgo kayığıyla iskelede bekliyor. Liman'ın arkasına su yolundan da gidilir.", true, 9.5f);
            InfoCards.Show("ekip");

        }

        struct Pending { public float at; public string who; public string text; public bool whisper; }
        readonly List<Pending> pending = new List<Pending>();
        void Line(string who, string text, bool whisper, float delay = 0f) => pending.Add(new Pending { at = Time.unscaledTime + delay, who = who, text = text, whisper = whisper });

        void Update()
        {
            if (!Begun || PauseMenu.Open) return;
            var gm = GameManager.Instance;
            if (gm == null || haldun == null) return;
            float now = Time.unscaledTime;
            for (int i = pending.Count - 1; i >= 0; i--)
                if (now >= pending[i].at) { var p = pending[i]; pending.RemoveAt(i); Barks.Script(p.who, ColorOf(p.who), p.text, p.whisper); }

            if (gm.Victory)
            {
                if (!closingStarted && closing != null) { closingStarted = true; gm.SuppressEndScreen = true; closing.Play(); }
                return;
            }
            Vector3 hp = haldun.transform.position;

            // Hedef metni duruma göre
            gm.objectiveText = gm.HasDocument ? ObjAfter : ObjBefore;

            // Bildiriler: önünde durunca Haldun'un iç sesi (bir kez)
            for (int i = 0; i < posters.Length; i++)
            {
                if (postersRead.Contains(i)) continue;
                if (Flat(hp, posters[i]) < 2.6f)
                {
                    postersRead.Add(i);
                    Line("Haldun", i < posterLines.Length ? posterLines[i] : "(Bir gecede şehrin sahibi değişti.)", true);
                }
            }

            // Bölgelere girişte kısa replikler ve kartlar
            if (!karakolLine && TeamNear(karakolCenter, 18f))
            {
                karakolLine = true; InfoCards.Show("subay");
                Line("Haldun", "(Karakol. Hasan orada bir yerde... Avluda bir subay var.)", true);
                Line("Hilmi", "Subayı ancak sen indirirsin, Haldun. Batı duvarında telgraf kutusu var: önce hattı keseyim, çan çalsa da takviye gelmez.", true, 3f);
                Line("Leyla", "Kapıdaki ikisi birbirini görüyor. Kılıkla birini oyalarım, öteki sizin.", true, 8f);
            }
            // v1.7: kafes, lağım
            if (!penLine && TeamNear(new Vector3(12f, 0f, -26f), 13f))
            {
                penLine = true;
                Line("Leyla", "Kafeste insanlar var! Hilmi, o kilidi sessizce açabilir misin?", true);
                Line("Hilmi", "Açarım. Ama önce şu dikkatli nöbetçi.", true, 3.5f);
            }
            if (!sewerLine && TeamNear(new Vector3(-30f, 0f, -1.4f), 6f))
            {
                sewerLine = true; InfoCards.Show("gizliyol");
                Line("Haldun", "(Lağım kapağı. Altından Liman'a kadar gider, çocukken burada saklanırdık.)", true);
            }
            if (!limanLine && TeamNear(limanCenter, 18f))
            {
                limanLine = true; InfoCards.Show("yoklama");
                Line("Leyla", "Çavuş adamlarını sayıyor. Biri eksilirse fark eder.", true);
                Line("Hilmi", "Sayımlar arasında çalışırız. Ya da önce çavuşu susturur, gerisini sayıma kalmadan hallederiz.", true, 3.5f);
            }
            if (!plateauLine && TeamNear(plateauCenter, 24f, true) && !gm.AlarmActive)
            {
                plateauLine = true;
                InfoCards.Show("projektor");
                ScenePlayer.Instance?.Play("ch1_kule", new List<StoryLine>
                {
                    new StoryLine("", "Galata Kulesi. Haliç'teki savaş gemisinin projektörü meydanı tarıyor.", 3.5f),
                    new StoryLine("Haldun", "Babam beni buraya getirirdi. \"Şehre tepeden bak,\" derdi, \"o zaman kimse seni şaşırtamaz.\"", 4.5f),
                    new StoryLine("Haldun", "Şimdi şehre tepeden yabancı gemiler bakıyor.", 3.5f),
                    new StoryLine("Leyla", "Işık her turda kemer altlarını boş bırakıyor. Ritmi sayın.", 3.5f),
                    new StoryLine("Hilmi", "On iki saniye. Bir saat gibi düzenli. Sığınak kuzeybatıda.", 3.5f),
                }, plateauCenter + new Vector3(0f, 0f, 2f), 18f, 32f);
            }

            // Hasan'ın naaşı
            if (hasanBody != null)
            {
                if (!carriedOnce && TeamNear(hasanBody.transform.position, 3.5f) && !hasanBody.Hidden && !gm.AlarmActive)
                {
                    carriedOnce = true;
                    ScenePlayer.Instance?.Play("ch1_hasan", new List<StoryLine>
                    {
                        new StoryLine("", "Haldun naaşın başında diz çöker. Uzaklarda bir köpek havlar.", 3.5f),
                        new StoryLine("Haldun", "Hasan...", 2.5f),
                        new StoryLine("", "Gazze, 1917. Aynı ses, aynı sabır:", 2.5f),
                        new StoryLine("Hasan", "Yüzbaşım, keşif kolu sol kanatta hareket görmüş...", 3.5f),
                        new StoryLine("Haldun", "\"Abartıyorlar,\" demiştim. Dinlemedim.", 3.5f),
                        new StoryLine("Hasan", "Git, Yüzbaşım... Bu sefer git.", 3.5f),
                        new StoryLine("Haldun", "Gitmedim, Hasan. Bu sefer kalıyorum.", 3.5f),
                        new StoryLine("", "Haldun, Hasan'ın gözlerini kapatır.", 3f),
                        new StoryLine("Hilmi", "Arka kapıda Nuri Baba'nın el arabası bekliyor. Onu burada bırakmayalım.", 3.5f),
                    }, hasanBody.transform.position, 7f, 40f);
                }
                if (!gm.OptionalDone && hasanBody.CarriedBy == null && cart != null && cart.Contains(hasanBody.transform.position))
                {
                    gm.OptionalDone = true;
                    gm.Push("Hasan'ın naaşı Nuri Baba'ya teslim edildi.", ToastKind.Good);
                    ScenePlayer.Instance?.Play("ch1_nuri", new List<StoryLine>
                    {
                        new StoryLine("Nuri Baba", "Ağır mıydı, evlat?", 2.5f),
                        new StoryLine("Haldun", "Değildi.", 2f),
                        new StoryLine("Nuri Baba", "Ben götürürüm onu. Eyüp'te bir yer biliyorum, köpekler gibi gömülmeyecek.", 4f),
                        new StoryLine("Nuri Baba", "Sen git, Haldun. Sabah olmadan o kâğıdı al.", 3.5f),
                    }, cart.transform.position, 7f, 38f);
                }
            }

            // Sayfa alındı: subay fark eder, devriyeler artar (kayıttan yüklenince de doğru kalsın diye varlığa bakılır)
            if (gm.HasDocument && !pageReactionDone)
            {
                pageReactionDone = true;
                var reader = Nearest(limanCenter) ?? haldun;
                ScenePlayer.Instance?.Play("ch1_sayfa", new List<StoryLine>
                {
                    new StoryLine("", "Sevk defterinden tutuklananların sayfası yırtılır. İsimler, tarihler, sevk yerleri. Hepsi Fransızca.", 4f),
                    new StoryLine("Haldun", "Oku, Leyla.", 2f),
                    new StoryLine("Leyla", "Galata'dan toplananlar. Yirmi üç isim, çoğu Bekirağa'ya. Ama biri ayrı yazılmış.", 4f),
                    new StoryLine("Leyla", "\"Selim, gazeteci, on dokuz yaşında. Sevk: Bureau de Liaison Civile, Péra.\"", 4f),
                    new StoryLine("Leyla", "Benim çalıştığım büro...", 2.6f),
                    new StoryLine("Hilmi", "Ayak sesleri! Subay sayfanın yokluğunu fark etti.", 3f),
                }, reader.transform.position, 8f, 42f);
                gm.MarkAlerted();
                gm.Push("Subay kayıp sayfayı fark etti! Devriyeler artıyor.", ToastKind.Warn);
                Flow.RequestAutosave(6f);
            }
            if (!gm.HasDocument) pageReactionDone = false;
            if (gm.HasDocument && gm.FindEnemy("e1") == null) SpawnExtraPatrols();
            // Şafak: ezan okununca sokağa çıkma yasağı devriyeleri ikiye katlanır
            if (gm.DawnArrived)
            {
                if (!dawnLineDone) { dawnLineDone = true; Line("Haldun", "(Ezan... Şafak söküyor. Sokaklar dolacak.)", true, 0.5f); Line("Hilmi", "Söylemiştim. Devriyeler ikiye katlanır, acele edelim.", true, 3f); }
                if (gm.FindEnemy("d1") == null) SpawnDawnPatrols();
            }
        }

        bool dawnLineDone;
        void SpawnDawnPatrols()
        {
            Spawn("d1", dawnPatrolA, Trait.Normal, dawnPatrolA.Length > 0 ? dawnPatrolA[0] : extraPatrolSpawn);
            Spawn("d2", dawnPatrolB, Trait.Dikkatli, dawnPatrolB.Length > 0 ? dawnPatrolB[0] : extraPatrolSpawn);
            Spawn("d3", dawnPatrolC, Trait.Normal, dawnPatrolC.Length > 0 ? dawnPatrolC[0] : extraPatrolSpawn);
            Spawn("d4", dawnPatrolD, Trait.Cesur, dawnPatrolD.Length > 0 ? dawnPatrolD[0] : extraPatrolSpawn);
        }

        void SpawnExtraPatrols()
        {
            Spawn("e1", extraPatrolA, Trait.Dikkatli, extraPatrolSpawn);
            Spawn("e2", extraPatrolB, Trait.Normal, extraPatrolSpawn);
        }

        void Spawn(string id, Vector3[] pts, Trait tr, Vector3 at)
        {
            if (pts == null || pts.Length == 0 || GameManager.Instance.FindEnemy(id) != null) return;
            var route = new List<RoutePoint>();
            foreach (var p in pts) route.Add(new RoutePoint { position = p, wait = 2f, lookYaw = 0f });
            EnemyFactory.Create(id, at, tr, route);
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }
    }

    /// <summary>
    /// Savaş gemisinin projektörü (Ch1 sonu, Ch3'ün dönen ışıldağının habercisi): elips çizerek meydanı tarar.
    /// Halkaya yakalanan karakter saklanma yerinde değilse 0,35 sn sonra görülür (alarm). Halka ışıktır: çömelmek gizlemez.
    /// </summary>
    public class Searchlight : MonoBehaviour
    {
        public Vector3 center;
        public float radiusX = 12f, radiusZ = 6f, period = 20f, beamRadius = 3.2f;
        public Light spot;
        public Transform disc;
        float t, caught;

        public Vector3 BeamPosition { get; private set; }
        public static readonly List<Searchlight> All = new List<Searchlight>();
        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public static bool IsLitAt(Vector3 p)
        {
            for (int i = 0; i < All.Count; i++)
            {
                var s = All[i]; if (s == null) continue;
                Vector3 d = p - s.BeamPosition; d.y = 0f;
                if (d.sqrMagnitude <= s.beamRadius * s.beamRadius) return true;
            }
            return false;
        }

        void Update()
        {
            t += Time.deltaTime;
            float a = t / Mathf.Max(1f, period) * Mathf.PI * 2f;
            // sekiz çizen tarama: geri dönüşlerde yavaşlar, oyuncuya ritim verir
            BeamPosition = center + new Vector3(Mathf.Sin(a) * radiusX, 0.02f, Mathf.Sin(a * 2f) * radiusZ);
            if (disc != null) disc.position = BeamPosition;
            if (spot != null) spot.transform.LookAt(BeamPosition);

            var gm = GameManager.Instance;
            if (gm == null || gm.AlarmActive || gm.Victory || gm.GameOver) { caught = 0f; return; }
            bool inBeam = false; PlayerUnit who = null;
            foreach (var p in gm.Players)
            {
                if (p == null || p.IsDead || p.IgnoredByGuards) continue;
                Vector3 d = p.transform.position - BeamPosition; d.y = 0f;
                if (d.magnitude > beamRadius) continue;
                if (HidingSpot.IsInsideConcealment(p.transform.position) && p.Crouched) continue;
                inBeam = true; who = p; break;
            }
            caught = inBeam ? caught + Time.deltaTime : 0f;
            if (caught > 0.35f && who != null)
            {
                caught = 0f;
                gm.RaiseAlarm(who.transform.position, null, "Projektör ışığı " + who.displayName + "'u yakaladı");
            }
        }
    }
}

namespace IstanbulGolgeleri
{
    /// <summary>Açılış sinematiği bitince bölüm yöneticisini başlatır.</summary>
    public class Chapter1Starter : MonoBehaviour
    {
        public IntroSequence intro;
        public Chapter1Director director;

        void Update()
        {
            if (director == null || director.Begun) { enabled = false; return; }
            if (intro == null || !intro.enabled) director.Begin();
        }
    }
}
