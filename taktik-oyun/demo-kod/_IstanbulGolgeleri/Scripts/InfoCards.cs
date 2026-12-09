using System.Collections.Generic;
using UnityEngine;

namespace IstanbulGolgeleri
{
    public enum CardCategory { YeniSistem, Muhafiz, Cevre, Karakter, Ipucu }

    /// <summary>
    /// Bilgi kartları (13-ogretici-tasarimi.md): ekranın sol ortasında orta boy kart.
    /// Oyunu durdurmaz, Enter / tık ile ya da 14 sn sonra kapanır. Her kart bir kez çıkar, sonra bilgi defterinde (J) kalır.
    /// </summary>
    public static class InfoCards
    {
        public class Card
        {
            public string id, title, body, keys;
            public CardCategory category;
        }

        public const float Duration = 14f;
        public static bool Enabled = true;

        static readonly List<Card> catalog = new List<Card>();
        static readonly Dictionary<string, Card> byId = new Dictionary<string, Card>();
        static readonly HashSet<string> seen = new HashSet<string>();      // oturum boyunca (yeniden başlatmada tekrar çıkmaz)
        static readonly List<Card> queue = new List<Card>();
        public static readonly List<Card> Journal = new List<Card>();

        public static Card Current { get; private set; }
        public static float CurrentAge { get; private set; }
        public static bool HasNewInJournal { get; set; }

        static InfoCards()
        {
            Add("baslangic", CardCategory.YeniSistem, "Rıhtım Testi",
                "Depodaki sevk defterini al ve üç kişi birlikte iskeledeki yeşil alana ulaşın. Karakterleri 1, 2, 3 ile seç. Bütün kontroller F1 tuşunda.",
                "1 / 2 / 3: karakter · Sol tık: yürü · F1: yardım · H (basılı): vurgula");
            Add("koni", CardCategory.YeniSistem, "Görüş konisi",
                "Muhafız konisinin içindekileri görür. Düz bölgede herkes görünür. 6 m'den sonraki çizgili bölgede çömelen görünmez. Sandık ve duvar görüşü keser.",
                "V: bütün konileri göster · C: çömel");
            Add("fark", CardCategory.YeniSistem, "Fark edilmek",
                "Konide görünürsen sarı bir dolum sana doğru ilerler. Sana ulaşırsa muhafız bağırır. Zaman yavaşlar: hemen konidan çık ya da siper al.",
                "");
            Add("kayit", CardCategory.YeniSistem, "Hızlı kayıt",
                "Her riskli hamleden önce kaydet. Üst çubuk son kaydından bu yana geçen süreyi gösterir.",
                "F5 / K: kaydet · F9 / L: yükle");
            Add("plan", CardCategory.YeniSistem, "Plan Modu",
                "Space zamanı durdurur. Her karaktere bir emir ver. Space ile çıkınca plan saklanır: doğru anda Enter hepsini aynı anda başlatır. Birbirini gören muhafızları böyle indirirsin.",
                "Space: plan aç/kapat · Enter: uygula · Shift + 1/2/3: tek karakter · Backspace: sil");
            Add("gizliyol", CardCategory.Cevre, "Gizli yollar",
                "Lağım kapağını sadece Haldun kaldırabilir; açılınca herkes geçer ve diğer uçtan çıkar. Yorgo'nun kayığı iskeleden Liman İdaresi'nin arkasına götürür. Gizli yollar devriyelerin hiç bakmadığı yerlere açılır.",
                "Kapağa / kayığa tıkla");
            Add("ekip", CardCategory.Karakter, "Üç kişilik ekip",
                "Haldun güçlüdür (subayı indirir, yığın devirir, kapı omuzlar). Leyla hızlıdır, kılık giyer, sarmaşığa tırmanır, Fransızca okur. Hilmi uzaktan vurur, tel gerer, saat kurar, kilit açar. Her karşılaşmanın en temiz çözümü ikisini ya da üçünü birlikte kullanmaktır.",
                "1 / 2 / 3: karakter seç · Tab: sıradaki · Space: plan modu");
            Add("fener", CardCategory.Cevre, "Fener ışığı",
                "Sarı ışık halkasında çömelmek seni gizlemez ve daha hızlı fark edilirsin. Sandık arkasında çömelmek ışıkta da gizler. Feneri söndürebilirsin: gören muhafız yakmaya gelir.",
                "Fenere tıkla: söndür");
            Add("kisilik", CardCategory.Muhafiz, "Muhafız kişilikleri",
                "Her muhafızın bir kişiliği var: Tembel, Dikkatli, Meraklı, Korkak, Cesur. İmleci üstüne getirince kartında ne yapacağı yazar. Planını buna göre kur.",
                "İmleç muhafızın üstünde: bilgi kartı");
            Add("subay", CardCategory.Muhafiz, "Subay",
                "Siyah üniformalı, altın şeritli. Naraya ve çalar saate kanmaz, sadece başını çevirir. Kapış ve tüfek işlemez, Haldun'un kancası gerekir. Yoklamayı o yapar.",
                "");
            Add("baglam", CardCategory.YeniSistem, "Bağlam hamleleri",
                "Saldırının nereden yapıldığı önemli. Arkadan: hızlı. Arkadan çömelerek: sessiz. Çuvalın içinden: pusu, ceset çuvala çekilir. Su kenarında: suya çekilir. Önden: yavaş ve gürültülü.",
                "İpucunda bağlam yazar");
            Add("ceset", CardCategory.YeniSistem, "Cesetler",
                "Görünen bir ceset alarm sebebidir. Cesedi taşı ve çuvala, boş sandığa ya da suya bırak. Haldun iki ceset taşır.",
                "Cesede tıkla: al · E: bırak");
            Add("bagla", CardCategory.YeniSistem, "Bağlamak",
                "Bayılan muhafız 45 sn sonra ayılır. Bağlarsan ayılsa da kımıldayamaz. Ama bulunursa yine alarm verilir ve yoklamada eksik sayılır.",
                "T: yakındaki baygını bağla");
            Add("pusu", CardCategory.Cevre, "Pusu",
                "Çuval yığınının içinde çömelen görünmez. Yanından geçen muhafıza buradan saldırırsan pusu olur: hızlı, sessiz ve ceset çuvalın içine çekilir. Ama alarmda arayan muhafız dibine kadar gelirse seni bulur.",
                "");
            Add("kaza", CardCategory.Cevre, "Kazalar",
                "Bazı nesneler kaza için kullanılabilir: vinçteki sandık, varil yığını, gevşek iskele tahtası. Kazada ölen alarm vermez, bulanlar sadece araştırır. Doğru anı bekle.",
                "Nesneye tıkla: kullan");
            Add("tuzak", CardCategory.Cevre, "Tuzak kazası",
                "Gevşetilen iskele tahtası bir tuzaktır: üstünden geçen ilk muhafız suya düşer ve kaybolur. Ceset kalmaz, ama yoklamada eksik sayılır.",
                "");
            Add("kilit", CardCategory.Cevre, "Kilitli kapı",
                "Hilmi kilidi sessizce açar (2 sn). Haldun kapıyı omuzlar: hızlı ama gürültülü, yakındakiler gelir. Arka kapılar nöbetçilerin görmediği yollar açar.",
                "Kapıya tıkla");
            Add("can", CardCategory.Muhafiz, "Alarm çanı",
                "Fark edilirsen muhafız önce bağırır, sadece duyanlar gelir. Biri çana koşar: çan çalarsa bütün liman alarma geçer. Çanın ipini önceden kesebilirsin.",
                "Çana tıkla: ipi kes");
            Add("kosucu", CardCategory.Muhafiz, "Koşucu!",
                "Bir muhafız çana koşuyor. Çalmadan durdur: tüfek, pusu ya da önünü kes.",
                "");
            Add("yoklama", CardCategory.Muhafiz, "Yoklama",
                "Subay ara ara yoklama yapar. Etkisiz hâle getirdiğin ama bulunmamış muhafızlar eksik sayılır ve aranır. Subayı indirirsen yoklama olmaz. Sayaç sağ üstte.",
                "");
            Add("vurgu", CardCategory.YeniSistem, "Vurgulama",
                "H tuşunu basılı tut: kullanılabilir nesneler, saklanma yerleri, cesetler ve muhafızların kişilikleri etiketlenir. Haritayı okumanın en hızlı yolu.",
                "H (basılı): vurgula");
            Add("goz", CardCategory.YeniSistem, "Göz işareti",
                "Q tuşunu basılı tutup bir noktaya bak: o noktayı gören muhafızlara çizgi çekilir. Kırmızı çizgi çömelmişi de görür, sarı çizgi sadece ayaktakini.",
                "Q (basılı): göz işareti");
            Add("tas", CardCategory.YeniSistem, "Baktırmak",
                "Taş ve bozuk para muhafızı yerinden ayırmaz, sadece 3 sn o tarafa baktırır. Yanından geçmek ya da arkasına geçmek için birebir. Meraklı muhafız gidip bakar.",
                "Haldun F: Taş · Hilmi F: Bozuk para");
            Add("sersem", CardCategory.Muhafiz, "Subayı sersemletmek",
                "Subay zırhlıdır: tüfek onu öldürmez, 4 sn sersemletir. Kolonya da kör eder. Sersem ya da kör subayı herkes indirebilir. Haldun'un kancası her zaman işler.",
                "");
            Add("ayilma", CardCategory.Muhafiz, "Ayılma",
                "Bayılan muhafız seni görmediyse ayılınca sessizce yerine döner, kimseye söylemez. Önden bayıltırsan seni hatırlar. Bayılan arkadaşını bulan muhafız onu uyandırır ve alarm verir: arada durdur.",
                "T: bağla (hiç ayılmaz)");
            Add("nobetci", CardCategory.Muhafiz, "Sabit nöbetçi",
                "Bazı nöbetçiler yerinden ayrılmaz: nara, saat ve taş sadece başını çevirir. Onları yemle değil, arkadan ya da Plan Modu'yla al.",
                "");
            Add("tirmanma", CardCategory.Cevre, "Tırmanma",
                "Merdivenleri herkes kullanır. Sarmaşık ve cumbalara sadece Leyla tırmanır. Ceset taşırken tırmanılmaz.",
                "Merdivene tıkla: çık / in");
            Add("yukseklik", CardCategory.YeniSistem, "Yükseklik",
                "Muhafızdan yüksekteyken çömelirsen seni göremez, ayaktaysan görür. Çatılar hem gözetleme yeri hem saklanma yeridir.",
                "C: çömel");
            Add("yukaridan", CardCategory.YeniSistem, "Yukarıdan atlamak",
                "Çatıdayken 4 m içindeki bir muhafıza yakın dövüş yeteneğiyle saldırırsan üstüne atlarsın: hızlı ve sessiz. Haldun'un kancasıyla subaya da işler.",
                "");
            Add("takviye", CardCategory.Muhafiz, "Takviye",
                "Çan çalarsa kışla kapısından 3 asker çıkar, alarm yerine koşar ve alarm sönse de orada nöbete kalır. Harita bu sayıyı baştan gösterir.",
                "");
            Add("ikmal", CardCategory.Cevre, "İkmal",
                "Hilmi'nin mermisi ve sargısı sınırlıdır. Mermi sandığı (Hilmi +1 fazla alır) ve sıhhiye çantası bir kez doldurur. Tek bir çalar saat var: çaldıktan sonra gidip geri al.",
                "Sandığa tıkla: ikmal");
            Add("fenerli", CardCategory.Muhafiz, "Fenerli devriye",
                "Elinde fener taşıyan muhafız önündeki halkayı aydınlatır. O ışıkta çömelmek gizlemez, başka muhafızlar da seni uzaktan görebilir. Feneri, sahibini indirince söner.",
                "");
            Add("p_hareket", CardCategory.YeniSistem, "Hareket ve kamera",
                "Yürümek için yere tıkla. Kamerayı ok tuşları ya da ekran kenarıyla kaydır, Z / X ile döndür, tekerlekle yakınlaştır.",
                "Sol tık: yürü · Shift + sol tık: koş · C: çömel");
            Add("nara", CardCategory.Karakter, "Nara (Haldun)",
                "Halkanın içindeki muhafızlar sesi duyar ve kaynağına bakmaya gelir. Subaylar ve sabit nöbetçiler yerinden ayrılmaz, sadece başını çevirir.",
                "D: Nara · tuşa ikinci kez bas: kullan");
            Add("ses", CardCategory.YeniSistem, "Ses",
                "Her ses görünür bir halka çizer. Halkadaki muhafızlar duyar. Koşmak da ses çıkarır, çömelerek yürümek sessizdir.",
                "");
            Add("kanca", CardCategory.Karakter, "Kanca ve Kapış",
                "A: Kanca öldürür, hızlıdır. S: Kapış bayıltır, 45 sn sonra ayılır. Arkadan yaklaşırsan daha hızlı ve sessiz olur.",
                "A: Kanca · S: Kapış · T: bağla");
            Add("sapan", CardCategory.Karakter, "Sapan (Selim)",
                "Selim'in sapanı hedefi 5 sn sersemletir: görmez, kımıldamaz. O sürede Haldun ikisini de indirebilir. Selim'i 2 ile seç.",
                "2: Selim · A: Sapan · Space: plan · Enter: uygula");
            Add("liderlik", CardCategory.Karakter, "Liderlik (Haldun)",
                "Haldun sahadayken Plan Modu'nda her karaktere ikinci bir emir verebilirsin: aynı karaktere tekrar emir ver, ilk emir bitince başlar. Haldun düşerse bu biter.",
                "Space: plan · aynı karaktere 2. emir · Enter: uygula");
            Add("cifte", CardCategory.Karakter, "Çifte (Haldun)",
                "İki fişek. Önündeki 30°'lik koni içinde 6 m'ye kadar herkesi indirir, subayı sersemletir. Ama bütün liman duyar: alarm kesin. Son çare.",
                "F: Çifte · yöne tıkla");
            Add("devirme", CardCategory.Karakter, "Güç (Haldun)",
                "Haldun sandık yığınlarını devirir (altında kalan muhafız kaza ile ölür) ve kilitli kapıları omuzlar (gürültülü). Ağır işler onun.",
                "Yığına / kapıya tıkla");
            Add("kilik", CardCategory.Karakter, "Kılık (Leyla)",
                "Kıyafet sepetinden hizmetçi kıyafeti giyer. Koşmaz, çömelmez, ceset taşımaz ve saldırmazsa sıradan muhafızlar onu görmez. Subay 6 m'den tanır. Görülürse kılık açığa çıkar.",
                "Sepete tıkla: giy / çıkar");
            Add("sohbet", CardCategory.Karakter, "Sohbete tutmak (Leyla)",
                "Kılıktayken bir muhafızın yanına gidip sohbete tutar: bakışı Leyla'ya kilitlenir, yerinden ayrılmaz. Diğerleri arkasından geçer ya da onu indirir. Leyla 3 m'den uzaklaşınca biter.",
                "F: Sohbet · muhafıza tıkla (tekrar: bitir)");
            Add("not", CardCategory.Karakter, "Belge okumak (Leyla)",
                "Fransızca notları sadece Leyla okur. Gizli notlar isteğe bağlı hedeftir ve hikâyeye ipucu verir.",
                "Nota tıkla");
            Add("teltuzak", CardCategory.Karakter, "Tel tuzağı (Hilmi)",
                "Devriye yoluna tel ger. Üstünden geçen ilk muhafız takılıp düşer ve sessizce bayılır. 2 tel var. Kurarken çömelmiş kalır.",
                "D: Tel tuzağı · yere tıkla");
            Add("saat", CardCategory.Karakter, "Ayarlı saat (Hilmi)",
                "Çalar saati hedeflerken S'ye tekrar bas: 3, 5 ya da 8 sn. Senkron planlarda saat, Plan Modu'ndaki emirlerle aynı anda çalacak şekilde kurulur.",
                "S: hedefle · S: süreyi değiştir");
            Add("hat", CardCategory.Karakter, "Hat kesmek (Hilmi)",
                "Telgraf kutusundaki hattı keserse çan çalsa bile kışladan takviye gelmez. Sessiz ve kalıcı.",
                "Telgraf kutusuna tıkla");
            Add("ilkyardim", CardCategory.Karakter, "İlk yardım (Hilmi)",
                "Hilmi 2,5 m içindeki en yaralı arkadaşını 1 can iyileştirir. 3 sargı, sıhhiye çantasından dolar.",
                "F: İlk yardım · onaylamak için tekrar bas");
            Add("zorluk", CardCategory.YeniSistem, "Zorluk",
                "F2 zorluğu değiştirir: Kolay, Normal, Zor. Koniler ve kurallar hiç değişmez; değişen tespit hızı, muhafızların nişan süresi, can ve mermidir.",
                "F2: zorluk");
            Add("hizlandir", CardCategory.YeniSistem, "Zamanı hızlandır",
                "Devriyeyi beklerken N tuşunu basılı tut: zaman 3 kat hızlı akar. Ağır çekimde, alarmda ve Plan Modu'nda çalışmaz.",
                "N (basılı): 3×");
            Add("omuzla", CardCategory.YeniSistem, "İndir ve omuzla",
                "Yakın dövüş saldırısına Ctrl basılıyken tıklarsan karakter muhafızı indirir ve cesedi hemen omuzlar. Tek tıkla iki iş.",
                "Ctrl + saldırı");
            Add("zamanlama", CardCategory.YeniSistem, "Plan zamanlaması",
                "Plan Modu'nda her emrin hedefinde vuruşa kalan süre yazar, üstte de aradaki fark. Fark 0,6 sn'nin altındaysa (yeşil) iki muhafız birbirini görmeden düşer.",
                "Space: plan · Enter: uygula");
            Add("nisanci", CardCategory.Muhafiz, "Çatı nişancısı",
                "Hanın çatısındaki nişancının konisi dar ama çok uzun (18 m). Aşağıdaki geniş alanı görür. Merdivenden arkasına çıkılır.",
                "");
            Add("neden", CardCategory.Ipucu, "Neden yakalandım?",
                "Her alarmda sağ üstte nedeni yazar: kim, neyi gördü ya da duydu, sen ne yapıyordun (ayakta, ışıkta, çok yakın). Görev sonunda da son alarmın nedeni görünür.",
                "");
            Add("projektor", CardCategory.Cevre, "Projektör",
                "Savaş gemisinin projektörü meydanı tarar. Işık halkasına yakalanırsan anında görülürsün: çömelmek de kurtarmaz. Kemer altlarına ve çuvallara saklan, ritmini izle.",
                "");
            Add("yoldas", CardCategory.Muhafiz, "Eşli muhafızlar",
                "Bazı muhafızlar eşlidir: birbirlerini görürler, sese birlikte gelirler. Eşini en son gördüğü yere bakıp onu orada bulamayan muhafız şüphelenir ve aramaya gelir. Onu da pusuya düşürebilirsin. Muhafız kartında \"eşli\" yazar.",
                "İmleç muhafızın üstünde: eşi var mı?");
            Add("safak", CardCategory.YeniSistem, "Şafak",
                "Sabah ezanına kadar vaktin var (üst ortada sayaç). Ezan okununca sokağa çıkma yasağı devriyeleri ikiye katlanır ve herkes tetikte olur. Bölüm bitmez ama çok zorlaşır.",
                "");
            Add("arama", CardCategory.Muhafiz, "Alarm ve arama",
                "Alarmda muhafızlar son görüldüğün yerin çevresini paylaşarak arar: çuvallara ve sandıklara da bakarlar. Uzaklaş, siper al, alarm sönene kadar bekle.",
                "");
        }

        static void Add(string id, CardCategory cat, string title, string body, string keys)
        {
            var c = new Card { id = id, category = cat, title = title, body = body, keys = keys };
            catalog.Add(c); byId[id] = c;
        }

        public static string CategoryLabel(CardCategory c)
        {
            switch (c)
            {
                case CardCategory.Muhafiz: return "MUHAFIZ";
                case CardCategory.Cevre: return "ÇEVRE";
                case CardCategory.Karakter: return "KARAKTER";
                case CardCategory.Ipucu: return "İPUCU";
                default: return "YENİ SİSTEM";
            }
        }

        public static Color CategoryColor(CardCategory c)
        {
            switch (c)
            {
                case CardCategory.Muhafiz: return new Color(0.95f, 0.45f, 0.38f);
                case CardCategory.Cevre: return new Color(0.5f, 0.85f, 0.55f);
                case CardCategory.Karakter: return new Color(0.75f, 0.6f, 1f);
                case CardCategory.Ipucu: return new Color(0.55f, 0.75f, 1f);
                default: return new Color(0.95f, 0.72f, 0.29f);
            }
        }

        public static bool Seen(string id) => seen.Contains(id);

        /// <summary>Kartı göster (daha önce görülmediyse). Kapalıyken de deftere yazılır.</summary>
        public static void Show(string id)
        {
            Card c;
            if (!byId.TryGetValue(id, out c) || seen.Contains(id)) return;
            seen.Add(id);
            Journal.Add(c);
            HasNewInJournal = true;
            if (!Enabled) return;
            queue.Add(c);
            while (queue.Count > 3) queue.RemoveAt(0); // birikenler sadece defterde kalır
        }

        /// <summary>Takılınca yardım: görülmüş kartı yeniden göster.</summary>
        public static void ForceShow(string id)
        {
            Card c;
            if (!byId.TryGetValue(id, out c) || !Enabled) return;
            if (!seen.Contains(id)) { Show(id); return; }
            if (Current == c || queue.Contains(c)) return;
            queue.Insert(0, c);
        }

        public static void Dismiss() { Current = null; CurrentAge = 0f; }

        /// <summary>Kare başına bir kez çağrılır (TutorialHints.Update).</summary>
        public static void Tick(bool paused)
        {
            if (Current == null)
            {
                if (queue.Count == 0) return;
                Current = queue[0]; queue.RemoveAt(0); CurrentAge = 0f;
                AudioManager.Instance?.Play2D("paper", 0.6f);
                return;
            }
            if (!paused) CurrentAge += Time.unscaledDeltaTime;
            if (CurrentAge >= Duration) Dismiss();
        }

        public static void ToggleEnabled()
        {
            Enabled = !Enabled;
            if (!Enabled) { queue.Clear(); Dismiss(); }
        }
    }

    /// <summary>
    /// Demo haritası için bağlama duyarlı kart tetikleri. Prologda bunun yerini öğretici yöneticisi alacak.
    /// </summary>
    public class TutorialHints : MonoBehaviour
    {
        public PlayerController controller;
        public bool skipIntro;
        float t, check;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || controller == null) return;
            InfoCards.Tick(gm.PlanMode || gm.GameOver || gm.Victory); // kare başına bir kez (OnGUI karede birkaç kez çağrılır)
            t += Time.unscaledDeltaTime;
            check -= Time.unscaledDeltaTime;
            if (check > 0f) return;
            check = 0.25f;

            if (t > 1.5f && !skipIntro) InfoCards.Show("baslangic");
            if (t > 8f) InfoCards.Show("koni");
            if (t > 25f) InfoCards.Show("vurgu");
            if (t > 50f) InfoCards.Show("goz");
            if (t > 70f) InfoCards.Show("kayit");
            if (t > 120f) InfoCards.Show("plan");
            if (t > 12f) InfoCards.Show("zorluk");
            if (t > 4f && gm.dawnSeconds > 0f) InfoCards.Show("safak");
            if (t > 90f) InfoCards.Show("hizlandir");
            if (t > 150f) InfoCards.Show("omuzla");
            if (controller.Planned.Count >= 2) InfoCards.Show("zamanlama");
            if (gm.AlarmCount > 0) InfoCards.Show("neden");

            foreach (var e in gm.Enemies)
                if (e != null && e.IsDetectingPlayer) { InfoCards.Show("fark"); break; }

            foreach (var p in gm.Players)
            {
                if (p == null || p.IsDead) continue;
                Vector3 pp = p.transform.position;
                if (Lamp.IsLitAt(pp)) InfoCards.Show("fener");
                if (gm.Bell != null && Flat(pp, gm.Bell.transform.position) < 9f) InfoCards.Show("can");
                foreach (var it in gm.Interactables)
                {
                    if (it == null || !it.CanUse(p)) continue;
                    float d = Flat(pp, it.InteractPosition);
                    if (d > 7f) continue;
                    if (it is HangingCrate || it is RollingBarrels) InfoCards.Show("kaza");
                    else if (it is TrapPlank) { InfoCards.Show("kaza"); InfoCards.Show("tuzak"); }
                }
                if (p.IsElevated) InfoCards.Show("yukseklik");
                if (gm.Reinforcements != null && Flat(pp, gm.Reinforcements.transform.position) < 12f) InfoCards.Show("takviye");
                foreach (var e in gm.Enemies)
                    if (e != null && e.LanternLit && Flat(pp, e.transform.position) < 12f) { InfoCards.Show("fenerli"); break; }
                foreach (var it in gm.Interactables)
                {
                    if (it == null) continue;
                    float d2 = Flat(pp, it.InteractPosition);
                    if (d2 > 6f) continue;
                    if (it is Climbable) InfoCards.Show("tirmanma");
                    else if (it is SupplyCrate || it is AlarmClock) InfoCards.Show("ikmal");
                }
                if (HidingSpot.IsInsideConcealment(pp) && p.Crouched)
                {
                    foreach (var e in gm.Enemies)
                        if (e != null && !e.IsDown && Flat(pp, e.transform.position) < 7f) { InfoCards.Show("pusu"); break; }
                }
            }

            var he = controller.HoverEnemy;
            if (he != null)
            {
                InfoCards.Show("kisilik");
                if (he.elite) InfoCards.Show("subay");
                if (he.stationary && he.fovOverride <= 0f) InfoCards.Show("nobetci");
                if (he.fovOverride > 0f) InfoCards.Show("nisanci");
                if (he.Buddy != null) InfoCards.Show("yoldas");
                var def = controller.Selected != null && controller.TargetingAbility >= 0 && controller.TargetingAbility < controller.Selected.abilities.Count
                    ? controller.Selected.abilities[controller.TargetingAbility] : null;
                if (def != null && (def.kind == AbilityKind.MeleeLethal || def.kind == AbilityKind.MeleeKnockout)) InfoCards.Show("baglam");
                if (def != null && he.elite && def.kind != AbilityKind.Rifle && !def.worksOnElite) InfoCards.Show("sersem");
                if (def != null && controller.Selected.IsElevated && (def.kind == AbilityKind.MeleeLethal || def.kind == AbilityKind.MeleeKnockout)) InfoCards.Show("yukaridan");
            }
            if (controller.HoverInteractable is LockedDoor ld && ld.IsLocked) InfoCards.Show("kilit");

            foreach (var e in gm.Enemies)
            {
                if (e == null || !e.IsDown || e.Sunk) continue;
                InfoCards.Show("ceset");
                if (e.IsUnconscious && !e.Tied) { InfoCards.Show("bagla"); InfoCards.Show("ayilma"); }
            }

            if (gm.Runner != null) InfoCards.Show("kosucu");
            foreach (var e in gm.Enemies) if (e != null && e.IsStaggered) { InfoCards.Show("sersem"); break; }
            var tdef = controller.Selected != null && controller.TargetingAbility >= 0 && controller.TargetingAbility < controller.Selected.abilities.Count ? controller.Selected.abilities[controller.TargetingAbility] : null;
            if (tdef != null && tdef.kind == AbilityKind.Glance) InfoCards.Show("tas");
            if (tdef != null && tdef.kind == AbilityKind.Shotgun) InfoCards.Show("cifte");
            if (tdef != null && tdef.kind == AbilityKind.Trap) InfoCards.Show("teltuzak");
            if (tdef != null && tdef.kind == AbilityKind.Clock) InfoCards.Show("saat");
            if (tdef != null && tdef.kind == AbilityKind.Charm) InfoCards.Show("sohbet");
            if (gm.PlanMode && controller.LeaderPresent) InfoCards.Show("liderlik");
            foreach (var p in gm.Players)
            {
                if (p == null || p.IsDead) continue;
                if (p.Health < p.maxHealth) InfoCards.Show("ilkyardim");
                if (p.Disguised) InfoCards.Show("sohbet");
                foreach (var it in gm.Interactables)
                {
                    if (it == null) continue;
                    float dd = Flat(p.transform.position, it.InteractPosition);
                    if (dd > 7f) continue;
                    if (it is TopplingStack || it is LockedDoor) InfoCards.Show("devirme");
                    else if (it is DisguiseCrate) InfoCards.Show("kilik");
                    else if (it is SecretNote) InfoCards.Show("not");
                    else if (it is TelegraphBox) InfoCards.Show("hat");
                }
            }
            if (gm.AlarmActive) InfoCards.Show("arama");
            if (gm.BellRung) InfoCards.Show("takviye");
            if (gm.Officer != null && !gm.AlarmActive && gm.RollCallTimer < 25f) InfoCards.Show("yoklama");
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }
    }
}
