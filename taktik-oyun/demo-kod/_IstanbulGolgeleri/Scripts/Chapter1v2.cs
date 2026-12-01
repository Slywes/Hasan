using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// v2.0 · Chapter 1 "Güneş Batmadan" (17 Mart 1920, işgalin ertesi günü). Yeni Galata haritasında gün boyu süren görev:
    ///   Sabah   · Karaköy iskelesi. Leyla bekliyor. Pazar kalabalığına karışıp kahvehaneye: Nuri Baba'nın kahvecisi haber verir.
    ///   Öğle    · Karakolun avlusunda Hasan'ın naaşı (isteğe bağlı: batı kapısındaki Nuri Baba'nın arabasına taşı).
    ///   İkindi  · Liman İdaresi: sevk defterinden tutuklananların sayfası. Leyla okur: Selim, Pera'daki büroya gönderilmiş.
    ///   Gün batımı · Akşam ezanı: sokağa çıkma yasağı. Siviller evlerine çekilir, siper olan kalabalık dağılır, yasak devriyeleri çıkar.
    ///   Kaçış   · Yüksek Kaldırım'dan Kuledibi'ne, Sığınak evinin kapısına.
    /// Gündüz kuralı (SivilKural): sivil bölgede şüpheli bir şey yapmayan ekip görülmez; yasak bölgelerde ve yasaktan sonra her yerde görülür.
    /// </summary>
    public class GunesBatmadan : MonoBehaviour
    {
        [System.Serializable] public class Rota { public List<Vector3> noktalar = new List<Vector3>(); }

        public PlayerUnit haldun, leyla, hilmi;
        public Enemy hasanBody;
        public HidingSpot cart;
        public ClosingSequence closing;
        public Vector3 baslangic, kahvehane, karakolCenter, limanCenter, kule;
        public List<Rota> yasakDevriyeleri = new List<Rota>();

        int phase;
        bool begun, carriedOnce, pageDone, karakolLine, limanLine, kuleLine, curfewDone, closingStarted, crowdOnce;
        GunSaati saat;

        static readonly Color HaldunC = new Color(0.88f, 0.48f, 0.22f), NuriC = new Color(0.75f, 0.68f, 0.5f), LeylaC = new Color(0.7f, 0.42f, 0.85f), HilmiC = new Color(0.25f, 0.72f, 0.66f);
        static Color ColorOf(string who) => who == "Nuri Baba" ? NuriC : who == "Leyla" ? LeylaC : who == "Hilmi" ? HilmiC : who == "" ? Color.gray : HaldunC;

        const string Obj0 = "Pazar kalabalığına karış, meydandaki kahvehaneye git. Nuri Baba'nın kahvecisi haber bekliyor.";
        const string Obj1 = "Liman İdaresi'ndeki sevk defterinden tutuklananların sayfasını al. (İsteğe bağlı: karakoldaki Hasan'ın naaşını kurtar.)";
        const string Obj2 = "Güneş batıyor. Akşam ezanından önce Kuledibi'ne yaklaş: yasak başlayınca kalabalık dağılır.";
        const string Obj3 = "Sokağa çıkma yasağı başladı! Yüksek Kaldırım'dan Kuledibi'ndeki Sığınak evinin kapısına ulaş.";

        IEnumerator Start()
        {
            yield return new WaitForSeconds(1.2f);
            Begin();
        }

        bool TeamNear(Vector3 p, float r)
        {
            foreach (var u in new[] { haldun, leyla, hilmi })
                if (u != null && !u.IsDead && Flat(u.transform.position, p) < r) return true;
            return false;
        }

        struct Pending { public float at; public string who, text; public bool whisper; }
        readonly List<Pending> pending = new List<Pending>();
        void Line(string who, string text, bool whisper = true, float delay = 0f) => pending.Add(new Pending { at = Time.unscaledTime + delay, who = who, text = text, whisper = whisper });

        public void Begin()
        {
            if (begun) return;
            begun = true;
            saat = GunSaati.Instance;
            var gm = GameManager.Instance;
            gm.objectiveText = Obj0; gm.optionalText = "";
            gm.Sides.Clear();
            gm.Sides.Add(new SideObjective("kalabalik", "Pazarda kalabalığa karış (koşma, çömelme)", () => crowdOnce));
            gm.Sides.Add(new SideObjective("hasan", "Hasan'ın naaşını Nuri Baba'nın arabasına taşı", () => gm.OptionalDone));
            gm.Sides.Add(new SideObjective("sessiz", "Alarm vermeden sığınağa ulaş", () => gm.Victory && !gm.Alerted));
            if (saat != null) saat.YasakBasladi += OnCurfew;
            ScenePlayer.Instance?.Play("ch1v2_iskele", new List<StoryLine>
            {
                new StoryLine("", "17 Mart 1920, sabah. İşgalin ertesi günü. Karaköy her zamanki gibi kalabalık, ama her köşede bir asker.", 4.5f),
                new StoryLine("Leyla", "Haldun Bey. Baskını haber veren mektubu ben yazdım.", 3.5f),
                new StoryLine("Haldun", "Geç kaldı. Hasan öldü, kardeşim götürüldü.", 3.2f),
                new StoryLine("Leyla", "Biliyorum. Sevk defterleri Fransızca tutuluyor, okuyabilen biri lazım size.", 4f),
                new StoryLine("Hilmi", "Gündüz gözüyle mi? Askerin burnunun dibinden?", 3f),
                new StoryLine("Leyla", "Gündüz bu şehir bizim. Kalabalık en iyi kılıktır. Koşmayın, çömelmeyin, kimse dönüp bakmaz.", 4.5f),
                new StoryLine("Haldun", "Rıhtımda küfeler duruyor. Sırtıma bir tane alırsam kontrol noktasındaki asker hamala bakmaz.", 4.5f),
                new StoryLine("Hilmi", "Cebimde üç mecidiye var. Bir sokak çocuğu, bir hamal... Para verdin mi, askeri yarım saat lafa tutarlar.", 4.5f),
                new StoryLine("Haldun", "Akşam ezanıyla yasak başlıyor. O zamana kadar işimiz bitmiş olmalı. Önce kahvehane.", 4f),
            }, baslangic, 11f, 36f);
        }

        void OnCurfew()
        {
            if (curfewDone) return;
            curfewDone = true;
            var gm = GameManager.Instance;
            phase = 3;
            gm.objectiveText = Obj3;
            gm.Push("Akşam ezanı: sokağa çıkma yasağı başladı! Siviller evlerine çekiliyor, devriyeler artıyor.", ToastKind.Warn);
            Line("Haldun", "(Ezan... Sokaklar boşalıyor. Artık kalabalık yok, karanlık var.)", true, 0.5f);
            Line("Hilmi", "Yasak devriyeleri çıktı. Fenerlerden uzak durun... ya da söndürün: ama gören muhafız yakmaya gelir.", true, 3.5f);
            Line("Leyla", "Lağım kapakları da var. Haldun kaldırırsa yerin altından geçeriz.", true, 7.5f);
            Line("Haldun", "(Kapı oyukları karardı. Fener vurmuyorsa orada çömelen gölgeden ayırt edilmez.)", true, 11.5f);
            for (int i = 0; i < yasakDevriyeleri.Count; i++)
            {
                var r = yasakDevriyeleri[i];
                if (r == null || r.noktalar.Count == 0 || gm.FindEnemy("y" + i) != null) continue;
                var route = new List<RoutePoint>();
                foreach (var p in r.noktalar) route.Add(new RoutePoint { position = p, wait = 2.5f, lookYaw = 0f });
                EnemyFactory.Create("y" + i, r.noktalar[0], i % 2 == 0 ? Trait.Dikkatli : Trait.Normal, route);
            }
            if (saat != null) saat.Ilerle(19.4f, 150f);       // mavi saatten geceye yavaşça
            Flow.RequestAutosave(5f);
        }

        void Update()
        {
            if (!begun || PauseMenu.Open) return;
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
            string clock = saat != null ? "  ·  Saat " + saat.SaatYazi + (saat.Yasak ? " (yasak)" : saat.saat > 17f ? " (ezana az kaldı)" : "") : "";
            if (!crowdOnce) foreach (var u in new[] { haldun, leyla, hilmi }) if (u != null && SivilKural.Kalabalikta(u)) { crowdOnce = true; break; }

            // ---- aşama 0: kahvehane
            if (phase == 0)
            {
                gm.objectiveText = Obj0 + clock;
                if (TeamNear(kahvehane, 4.5f) && !gm.AlarmActive)
                {
                    phase = 1;
                    ScenePlayer.Instance?.Play("ch1v2_kahve", new List<StoryLine>
                    {
                        new StoryLine("", "Kahvehanenin çardağı. Kahveci İsmail fincanları dizerken başını kaldırmadan konuşur.", 4f),
                        new StoryLine("İsmail", "Nuri Baba söyledi geleceğinizi. Hasan Çavuş'un naaşı karakolun avlusunda. Sabah toplu mezara götürecekler.", 5f),
                        new StoryLine("Haldun", "Götüremeyecekler.", 2.2f),
                        new StoryLine("İsmail", "Nuri Baba el arabasıyla karakolun batı kapısında bekleyecek. Çöpçü diye bırakıyorlar onu.", 4.5f),
                        new StoryLine("İsmail", "Tutuklananların defteri Liman İdaresi'nde. Çavuş masadan ayrılmaz, adamlarını da sayar durur.", 4.5f),
                        new StoryLine("Leyla", "Karakol ve Liman yasak bölge. Orada kalabalık da kurtarmaz, gözünüz açık olsun.", 4f),
                    }, kahvehane, 8f, 40f);
                    gm.objectiveText = Obj1;
                    saat?.Ilerle(12.5f, 25f);                  // öğleye
                }
                return;
            }

            // ---- aşama 1-2: karakol, Liman, defter
            gm.objectiveText = (phase == 3 ? Obj3 : gm.HasDocument ? Obj2 : Obj1) + clock;
            if (!karakolLine && TeamNear(karakolCenter, 16f))
            {
                karakolLine = true;
                Line("Haldun", "(Karakol. Kırmızı çizginin ötesi yasak: orada görülen yakalanır.)", true);
                Line("Hilmi", "Avluda bir subay var. Onu ancak sen indirirsin, Haldun.", true, 3f);
                Line("Leyla", "Kapıdakileri oyalarım. Kılığım hâlâ işe yarar.", true, 6f);
            }
            if (!limanLine && TeamNear(limanCenter, 20f))
            {
                limanLine = true;
                Line("Leyla", "Liman İdaresi. Çavuş adamlarını sayıyor. Biri eksilirse fark eder.", true);
                Line("Leyla", "Doğu cephesinde sarmaşık var, dama ben çıkarım. Avlunun içinde damdan inen bir merdiven gördüm.", true, 4.5f);
                Line("Hilmi", "Yukarıda çömelirsen aşağıdakiler seni görmez kızım. Ayakta durma yeter.", true, 9f);
                Line("Leyla", "Ön damda bir nöbetçi var. Sokağa bakıyor, arada dönüp avluyu kolluyor.", true, 13f);
                if (saat != null && saat.saat < 15f) saat.Ilerle(15.5f, 30f);   // ikindi
            }
            if (hasanBody != null)
            {
                if (!carriedOnce && TeamNear(hasanBody.transform.position, 3.5f) && !hasanBody.Hidden && !gm.AlarmActive)
                {
                    carriedOnce = true;
                    ScenePlayer.Instance?.Play("ch1v2_hasan", new List<StoryLine>
                    {
                        new StoryLine("", "Haldun naaşın başında diz çöker. Avlunun öbür ucunda askerler sigara içiyor.", 3.8f),
                        new StoryLine("Haldun", "Hasan...", 2.5f),
                        new StoryLine("Hasan", "Yüzbaşım, keşif kolu sol kanatta hareket görmüş... (Gazze, 1917)", 3.8f),
                        new StoryLine("Haldun", "\"Abartıyorlar,\" demiştim. Dinlemedim.", 3.5f),
                        new StoryLine("", "Haldun, Hasan'ın gözlerini kapatır.", 3f),
                        new StoryLine("Hilmi", "Nuri Baba batı kapısında. Omuzla, ama gündüz gözüyle ceset taşımak herkesin gözüne batar.", 4.5f),
                    }, hasanBody.transform.position, 7f, 40f);
                }
                if (!gm.OptionalDone && hasanBody.CarriedBy == null && cart != null && cart.Contains(hasanBody.transform.position))
                {
                    gm.OptionalDone = true;
                    gm.Push("Hasan'ın naaşı Nuri Baba'ya teslim edildi.", ToastKind.Good);
                    ScenePlayer.Instance?.Play("ch1v2_nuri", new List<StoryLine>
                    {
                        new StoryLine("Nuri Baba", "Ağır mıydı, evlat?", 2.5f),
                        new StoryLine("Haldun", "Değildi.", 2f),
                        new StoryLine("Nuri Baba", "Eyüp'te bir yer biliyorum, köpekler gibi gömülmeyecek. Sen git. Güneş batmadan o kâğıdı al.", 4.5f),
                    }, cart.transform.position, 7f, 38f);
                }
            }
            if (gm.HasDocument && !pageDone)
            {
                pageDone = true; phase = Mathf.Max(phase, 2);
                ScenePlayer.Instance?.Play("ch1v2_sayfa", new List<StoryLine>
                {
                    new StoryLine("", "Sevk defterinden tutuklananların sayfası yırtılır. İsimler, tarihler, sevk yerleri. Hepsi Fransızca.", 4f),
                    new StoryLine("Haldun", "Oku, Leyla.", 2f),
                    new StoryLine("Leyla", "Galata'dan toplananlar. Yirmi üç isim, çoğu Bekirağa'ya. Ama biri ayrı yazılmış.", 4f),
                    new StoryLine("Leyla", "\"Selim, gazeteci, on dokuz yaşında. Sevk: Bureau de Liaison Civile, Péra.\"", 4f),
                    new StoryLine("Leyla", "Benim çalıştığım büro...", 2.6f),
                    new StoryLine("Hilmi", "Güneş batıyor. Ezana az kaldı, yasaktan önce yukarı çıkalım.", 3.4f),
                }, limanCenter, 8f, 42f);
                saat?.Ilerle(18.45f, 50f);                     // gün batımı ve akşam ezanı
                Flow.RequestAutosave(6f);
            }
            if (!kuleLine && TeamNear(kule, 18f))
            {
                kuleLine = true;
                Line("Haldun", "(Kule. Babam beni buraya getirirdi: \"Şehre tepeden bak, kimse seni şaşırtamaz.\")", true);
                Line("Hilmi", "Sığınak evi şurada, kapısı yeşil işaretli.", true, 3.5f);
            }
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }
    }
}
