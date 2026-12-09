using System.Collections.Generic;
using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// Oyun içi konuşmalar (bark). Karakterler olaylara kendi seslerine uygun kısa repliklerle tepki verir.
    /// Gerçekçilik kuralları:
    ///  - Konuşanın 3 m yakınında uyanık bir muhafız varsa SUSAR.
    ///  - 8 m yakınında muhafız varsa FISILDAR (altyazı italik ve soluk).
    ///  - Her olay türünün ve konuşmanın genel bir bekleme süresi var; arka arkaya konuşmazlar.
    /// Yazım: dialogue-systems skill'indeki bark ilkeleri; ileride Ink'e taşınacak.
    /// </summary>
    public static class Barks
    {
        public struct Line { public string speaker; public Color color; public string text; public bool whisper; public float time; }
        public static readonly List<Line> Recent = new List<Line>();

        static readonly Dictionary<string, Dictionary<string, string[]>> lines = new Dictionary<string, Dictionary<string, string[]>>
        {
            ["Haldun"] = new Dictionary<string, string[]>
            {
                ["select"] = new[] { "Emret.", "Hazırım.", "Buradayım.", "Söyle." },
                ["takedown"] = new[] { "Biri eksildi.", "Sessiz kalsın.", "Yolumuz açıldı." },
                ["knockout"] = new[] { "Uyusun biraz.", "Bir süre kalkmaz." },
                ["hidden"] = new[] { "Görmezler artık.", "İz kalmadı." },
                ["alarm"] = new[] { "Dağılın! Gölgeye!", "Saklanın, hemen!" },
                ["spotted"] = new[] { "Dikkat, bakıyor!", "Kıpırdama!" },
                ["respond"] = new[] { "Temiz iş.", "Güzel.", "Aferin." },
                ["idle"] = new[] { "Acele etmek yok. Her adım hesaplı.", "Gözünüz devriyelerde olsun.", "Bu gece kimseyi geride bırakmıyoruz." },
                ["doc"] = new[] { "Defter bizde. Çekiliyoruz." },
                ["accident"] = new[] { "Kader de bizden yana." },
                ["runner"] = new[] { "Çana koşuyor! Durdurun onu!", "Koşanı indirin, çabuk!" },
                ["bell"] = new[] { "Çan çaldı. Bütün liman ayakta artık.", "Geç kaldık... Gölgeye!" },
                ["rollcall"] = new[] { "Yoklama... Eksikleri fark ettiler.", "Subay saydı. Birini arayacaklar." },
                ["ropecut"] = new[] { "Çan sustu. Bağıran bağırsın artık.", "İp kesildi. Kimse kimseyi çağıramaz." },
                ["lamp"] = new[] { "Karanlık dostumuzdur.", "Işık söndü." },
                ["tie"] = new[] { "Hamal düğümü. Çözemez.", "Yat bakalım. Sabaha kadar." },
                ["heal"] = new[] { "Bir şey yok. Yürü." },
                ["shotgun"] = new[] { "Sessizlik bitti!", "İkisi de gitti." },
                ["bash"] = new[] { "Kapı mı? Hangi kapı?", "Güreşte de böyle açardım." },
            },
            ["Leyla"] = new Dictionary<string, string[]>
            {
                ["select"] = new[] { "Dinliyorum, Yüzbaşım.", "Söyle bakalım.", "Yine ben mi?", "Hazırım, tabii ki." },
                ["takedown"] = new[] { "Hiç acımadı, değil mi?", "Şapka iğnesi, en sadık dostum.", "Bir beyefendi daha eksik." },
                ["knockout"] = new[] { "Tatlı rüyalar, efendim.", "Hemşirelik bazen işe yarıyor." },
                ["blind"] = new[] { "Biraz kolonya, ferahlatır.", "Gözleriniz yanıyor mu? Ne yazık." },
                ["hidden"] = new[] { "Çuvallar sır tutar.", "Kimse aramaz oraya." },
                ["alarm"] = new[] { "Harika... Şimdi koşuyor muyuz?", "Bu plana dahil değildi!" },
                ["spotted"] = new[] { "Bana bakıyor, kımıldama!", "Gözü bizde..." },
                ["respond"] = new[] { "Temiz iş, Yüzbaşım.", "Fena değil.", "Etkileyici, itiraf ediyorum." },
                ["idle"] = new[] { "Bu iş bitince bana bir kahve borçlusun.", "Pera'da olsam şimdi baloda olurdum.", "Bu rıhtımın kokusu üstüme sindi." },
                ["accident"] = new[] { "Ne talihsiz bir kaza." },
                ["runner"] = new[] { "Biri çana koşuyor! Yetişin!", "Koşan muhafız! Durdurun!" },
                ["bell"] = new[] { "Ve işte konser başladı.", "Çan çaldı, beyler. Dans vakti." },
                ["rollcall"] = new[] { "Saydılar bizi... yani onları. Eksik çıktı.", "Yoklama! Birini özlediler." },
                ["ropecut"] = new[] { "Çan artık sadece süs.", "Bir ip, bir makas. Ne kadar basit." },
                ["lamp"] = new[] { "Mum ışığını hep sevmişimdir. Hiç ışığı daha çok.", "Karanlıkta herkes daha güzel." },
                ["tie"] = new[] { "Kurdele gibi oldu. Biraz sıkı ama.", "Hemşirelikte sargı yapmayı da öğrendik." },
                ["disguise"] = new[] { "Hizmetçi Ayşe, emrinizde efendim.", "Önlük biraz bol, ama idare eder." },
                ["charm"] = new[] { "Efendim, yolumu kaybettim de...", "Ne yakışıklı bir üniforma bu öyle!", "Bir sigaranız var mı?" },
                ["note"] = new[] { "Fransızca... S.B. diye imzalamış. Tanıdık bir el yazısı.", "İlginç. Çok ilginç." },
            },
            ["Selim"] = new Dictionary<string, string[]>
            {
                ["select"] = new[] { "Buradayım abi!", "Söyle abi.", "Sapan hazır." },
                ["sling"] = new[] { "Tam alnının ortası!", "Galata'nın en iyi sapancısı, abi." },
                ["takedown"] = new[] { "Abi... Sen bunu nerede öğrendin?" },
                ["respond"] = new[] { "Vay be abi!", "Temiz iş abi.", "Bunu Hasan Ağabey'e anlatacağım!" },
                ["alarm"] = new[] { "Abi gördüler!", "Kaçalım abi!" },
                ["spotted"] = new[] { "Abi bakıyor!", "Dur abi, kıpırdama!" },
                ["idle"] = new[] { "Abi, gazetede bugün ne yazıyor biliyor musun? Hiçbir şey. Sansür.", "Abi bu iş bitince bana da bir kanca alalım mı?", "Yağmur da tam şimdi yağacaktı." },
            },
            ["Hilmi"] = new Dictionary<string, string[]>
            {
                ["select"] = new[] { "Buyur, evlat.", "Saat işliyor.", "Hazırım." },
                ["shot"] = new[] { "Bir... iki... şimdi.", "Tam isabet.", "Allah rahmet eylesin." },
                ["clock"] = new[] { "Beş saniye. Sonra herkes oraya bakacak.", "Saat kuruldu." },
                ["lockpick"] = new[] { "Kilit dediğin, sabırsız bir saattir.", "Açıldı. Buyurun." },
                ["hidden"] = new[] { "İz bırakmadık." },
                ["alarm"] = new[] { "Acele işe şeytan karışır!", "Sakin olun, evlatlar." },
                ["spotted"] = new[] { "Gözünü dört aç, evlat.", "Bakıyor, dur." },
                ["respond"] = new[] { "Aferin, evlat.", "Eline sağlık." },
                ["idle"] = new[] { "Sabreden derviş muradına ermiş.", "Saatin tik takı gibi, evlat. Ritmi tut.", "Mehmet de böyle gecelerde sabırsızlanırdı." },
                ["accident"] = new[] { "Vinç de bizdenmiş." },
                ["runner"] = new[] { "Çana koşuyor, evlat! Nişan alın!", "Koşanı durdurun!" },
                ["bell"] = new[] { "Çan çaldı. Sabır vakti geçti.", "Şimdi saat bizim aleyhimize işliyor." },
                ["rollcall"] = new[] { "Yoklama yaptılar. Eksiği arayacaklar.", "Saat başı yoklama. Tam bir saat gibi." },
                ["ropecut"] = new[] { "Çanın dili koptu.", "Sesini kestik." },
                ["lamp"] = new[] { "Karanlıkta göz değil kulak çalışır.", "Fener söndü, evlat." },
                ["tie"] = new[] { "Saat kayışı gibi sıkı.", "Sabırlı ol, evlat. Kimse seni unutmadı." },
                ["heal"] = new[] { "Yaşlı ellerim hâlâ işe yarıyor. Kımıldama, evlat.", "Cephede bundan beterini sardım." },
                ["trap"] = new[] { "Tel gerildi. Biri ayağını dikkatli atsın.", "Saat gibi: kurulur, bekler." },
                ["wirecut"] = new[] { "Hat kesildi. Kimse kimseye haber veremez.", "Telgrafın sesi kesildi, evlat." },
            },
        };

        // ---------------- Muhafız replikleri ----------------
        // Anahtar "olay" ya da kişiliğe özel "olay:Kişilik". Kişiliğe özel varsa o kullanılır.
        static readonly Dictionary<string, string[]> guardLines = new Dictionary<string, string[]>
        {
            ["investigate"] = new[] { "Kim var orada?", "Bir ses duydum...", "Ne oluyor orada?", "Hey! Biri mi var?" },
            ["investigate:Tembel"] = new[] { "Of... Şimdi bakmam mı lazım?", "Kedi olsun lütfen. Kedi olsun." },
            ["investigate:Merakli"] = new[] { "Bu da ne? Bakmam lazım.", "Aaa, ilginç bir ses!" },
            ["investigate:Korkak"] = new[] { "K-kim var orada? Silahım var, haberin olsun!", "Lütfen hayalet olmasın..." },
            ["investigate:Cesur"] = new[] { "Çık ortaya!", "Saklanma, korkak!" },
            ["investigate:Dikkatli"] = new[] { "Bir şey var... eminim.", "Yavaş... Gözüm üstünde." },
            ["giveup"] = new[] { "Rüzgârdır herhalde.", "Bir şey yok.", "Kediydi galiba." },
            ["giveup:Tembel"] = new[] { "Uğraşamam şimdi.", "Neyse, kimse görmedi beni bakarken." },
            ["giveup:Dikkatli"] = new[] { "Şimdilik bir şey yok. Şimdilik.", "Gözümü dört açacağım." },
            ["giveup:Korkak"] = new[] { "Oh... Hiçbir şey. İyi ki hiçbir şey.", "Kalbim hâlâ küt küt atıyor." },
            ["giveup:Merakli"] = new[] { "Hmm, tuhaf. Çok tuhaf.", "Bir dahaki sefere bulacağım." },
            ["spot"] = new[] { "Hey! Sen!", "Dur! Kımıldama!", "Davetsiz misafir!" },
            ["spot:Korkak"] = new[] { "Ay! Biri var! Biri var!", "İmdat!" },
            ["shout"] = new[] { "Herkes buraya!", "Yardım edin! Burada biri var!" },
            ["runner"] = new[] { "Çana koşuyorum!", "Alarm vereceğim!" },
            ["runner:Korkak"] = new[] { "Ben haber vereyim! Ben gidiyorum!", "Çana! Çana!" },
            ["bell"] = new[] { "Silah başına! Herkes silah başına!" },
            ["ropecut"] = new[] { "İp kesilmiş! Sabotaj!", "Çan çalmıyor! Kim yaptı bunu?" },
            ["body"] = new[] { "Ölü asker! Alarm!", "Biri öldürülmüş!" },
            ["accident"] = new[] { "Zavallı... Halat kopmuş.", "Ne biçim kaza bu?" },
            ["lamp"] = new[] { "Fener sönmüş... Rüzgâr mı?", "Kim söndürdü bunu?" },
            ["lamp:Tembel"] = new[] { "Yine mi sönmüş bu fener? Of." },
            ["relight"] = new[] { "Böylesi daha iyi.", "Tamam, yandı." },
            ["blind"] = new[] { "Gözlerim! Göremiyorum!", "Ah! Bu ne koku!" },
            ["wake"] = new[] { "Başım... Biri vurdu bana!", "Ne oldu? Neredeyim?" },
            ["rollcall_ok"] = new[] { "Yoklama! ... Tamam, herkes burada.", "Sayım tamam. Nöbete devam!" },
            ["rollcall_missing"] = new[] { "Yoklama! ... Cevap yok mu? Bulun onu!", "Biri eksik! Nöbet yerine bakın!" },
            ["search_missing"] = new[] { "Neredesin? Cevap ver!", "Yine uyuyakaldı herhalde..." },
            ["body_ko"] = new[] { "Hey! Kalk! Kim yaptı bunu?", "Arkadaş! Uyan!" },
            ["revived"] = new[] { "Uyan! ... Tamam. ALARM!", "Kalk, biri buraya girmiş!" },
            ["stagger"] = new[] { "Ah! Göğsüm!", "Vuruldum... ama zırh tuttu!" },
            ["wake_quiet"] = new[] { "Uyuyakalmışım... Kimse görmesin.", "Başım... Neyse, nöbete devam.", "Rüyamda biri beni boğuyordu. Garip." },
            ["charm"] = new[] { "Hanımefendi... Şey... Ben nöbetteyim aslında.", "Kayboldunuz mu? Ben yardım ederim!" },
            ["buddy_missing"] = new[] { "Ahmet? Neredesin? ...Ahmet!", "Az önce buradaydı. Nereye gitti bu?", "Hey! Cevap ver!" },
            ["buddy_missing:Tembel"] = new[] { "Yine sigara içmeye gitti herhalde. Bakayım bari." },
            ["assist"] = new[] { "Bekle, ben de geliyorum.", "Tek gitme, arkandayım." },
            ["dawn"] = new[] { "Sabah oluyor. Sokaklar dolacak.", "Ezan okunuyor... Devriye değişimi!" },
            ["wake_quiet:Tembel"] = new[] { "Ooh, ne güzel uyumuşum. Kimse fark etmedi herhalde." },
        };

        static readonly Dictionary<Enemy, float> guardLast = new Dictionary<Enemy, float>();
        static float guardAnyLast = -10f;

        /// <summary>Muhafız repliği. Sadece bir oyuncu karakterin duyabileceği mesafedeyse (22 m) altyazıya düşer.</summary>
        public static void Guard(Enemy e, string evt, bool force = false)
        {
            if (e == null) return;
            var gm = GameManager.Instance;
            if (gm == null) return;
            float hear = float.MaxValue;
            foreach (var p in gm.Players)
            {
                if (p == null || p.IsDead) continue;
                Vector3 d = p.transform.position - e.transform.position; d.y = 0f;
                hear = Mathf.Min(hear, d.magnitude);
            }
            if (hear > 22f) return;
            float now = Time.unscaledTime;
            float last;
            if (!force && guardLast.TryGetValue(e, out last) && now - last < 4f) return;
            if (!force && now - guardAnyLast < 1f) return;
            string[] pool;
            if (!guardLines.TryGetValue(evt + ":" + e.trait, out pool) && !guardLines.TryGetValue(evt, out pool)) return;
            guardLast[e] = now; guardAnyLast = now;
            Color c = e.elite ? new Color(0.85f, 0.7f, 0.35f) : new Color(0.72f, 0.78f, 0.62f);
            Recent.Add(new Line { speaker = e.DisplayName, color = c, text = pool[rng.Next(pool.Length)], whisper = false, time = now });
            AudioManager.Instance?.Babble(e.DisplayName, (pool[rng.Next(pool.Length)]).Length, false);
            if (Recent.Count > 4) Recent.RemoveAt(0);
        }

        static readonly Dictionary<string, float> lastEventTime = new Dictionary<string, float>();
        static float lastAnyTime = -10f;
        static readonly System.Random rng = new System.Random(1920);

        /// <summary>Senaryo repliği (öğretici fısıltıları, sinematik dışı konuşmalar). Konuşanın oyunda olması gerekmez.</summary>
        public static void Script(string speaker, Color color, string text, bool whisper, string voiceSpeaker = null)
        {
            float now = Time.unscaledTime;
            float vo = VoiceOver.Play(voiceSpeaker ?? speaker, text, 1.5f + text.Length * 0.05f, whisper);
            Recent.Add(new Line { speaker = speaker, color = color, text = text, whisper = whisper, time = now + Mathf.Max(text.Length * 0.03f, vo - 2f) });
            if (vo <= 0f) AudioManager.Instance?.Babble(speaker, (text).Length, whisper);
            if (Recent.Count > 4) Recent.RemoveAt(0);
            lastAnyTime = now;
        }

        public static void Reset() { guardLast.Clear(); guardAnyLast = -10f; Recent.Clear(); lastEventTime.Clear(); lastAnyTime = -10f; convIndex = -1; convUsed.Clear(); Pending = null; }

        /// <summary>Bir karakterin bir olaya tepki vermesi. force=true olursa genel bekleme süresine bakılmaz.</summary>
        public static bool Say(PlayerUnit speaker, string evt, bool force = false, bool allowResponse = true)
        {
            if (speaker == null || speaker.IsDead) return false;
            Dictionary<string, string[]> book;
            string[] pool;
            if (!lines.TryGetValue(speaker.displayName, out book) || !book.TryGetValue(evt, out pool) || pool.Length == 0) return false;

            float now = Time.unscaledTime;
            string key = speaker.displayName + ":" + evt;
            float last;
            if (lastEventTime.TryGetValue(key, out last) && now - last < 8f) return false;
            if (!force && now - lastAnyTime < 2.5f) return false;

            float nearest = NearestAwakeEnemy(speaker.transform.position);
            if (nearest < 3f) return false; // dibinde muhafız varken konuşulmaz
            bool whisper = nearest < 8f;

            string text = pool[rng.Next(pool.Length)];
            Recent.Add(new Line { speaker = speaker.displayName, color = speaker.color, text = text, whisper = whisper, time = now });
            AudioManager.Instance?.Babble(speaker.displayName, (text).Length, whisper);
            if (Recent.Count > 4) Recent.RemoveAt(0);
            lastEventTime[key] = now;
            lastAnyTime = now;

            // ara sıra bir ekip arkadaşı karşılık verir
            if (allowResponse && (evt == "takedown" || evt == "knockout" || evt == "shot") && rng.NextDouble() < 0.45)
            {
                var gm = GameManager.Instance;
                if (gm != null)
                    foreach (var p in gm.Players)
                        if (p != null && p != speaker && !p.IsDead && Vector3.Distance(p.transform.position, speaker.transform.position) < 25f)
                        {
                            Pending = p; PendingAt = now + 1.4f;
                            break;
                        }
            }
            return true;
        }

        static PlayerUnit Pending;
        static float PendingAt;

        // ================= Sohbetler =================
        // Sakin anlarda karakterler kendi aralarında konuşur: fıkralar, laf atmalar, bazen de içten anlar.
        // Tehlike anında sohbet kesilir; ortalık sakinleşince konuşan "Ne diyordum..." diye kaldığı yerden devam eder.
        struct ConvLine { public string who; public string text; public ConvLine(string w, string t) { who = w; text = t; } }
        static ConvLine L(string w, string t) => new ConvLine(w, t);

        static readonly ConvLine[][] conversations =
        {
            new[] { L("Leyla", "Yüzbaşım, sizce bu semer bana yakışır mı?"), L("Haldun", "Sana değil, bana bile yakışmıyor."), L("Leyla", "En azından dürüstsünüz.") },
            new[] { L("Hilmi", "Bir gün Hoca'ya sormuşlar: 'Dünyanın merkezi neresi?'"), L("Leyla", "Bildim! Eşeğinin bastığı yer."), L("Hilmi", "...Fıkrayı ben anlatıyordum, kızım."), L("Haldun", "İkiniz de sessiz olun.") },
            new[] { L("Leyla", "Hamallar arasında da fıkra anlatılır mı, Yüzbaşım?"), L("Haldun", "Anlatılır. Biri sırtında sandıkla merdivenden yuvarlanmış."), L("Haldun", "'Ne oldu?' demişler. 'Sandık sağlam' demiş."), L("Leyla", "...Bu fıkra mıydı şimdi?"), L("Haldun", "Hamal fıkrası. Gülmek zorunda değilsin.") },
            new[] { L("Leyla", "Crane bana yine şiir okudu. Homeros."), L("Hilmi", "Sen ne cevap verdin?"), L("Leyla", "Fuzuli okudum. Hâlâ çeviriyordur.") },
            new[] { L("Hilmi", "Dükkânımda hiç geri kalmayan bir saat var."), L("Leyla", "Nasıl olur öyle şey?"), L("Hilmi", "Durmuş. Günde iki kere dakikası dakikasına doğruyu gösterir."), L("Haldun", "Bizim planlar gibi.") },
            new[] { L("Haldun", "Bu iş bitince Nuri Baba'da bir çay."), L("Leyla", "Çay mı? Ben kuzu tandır istiyorum. Yanında da künefe."), L("Hilmi", "Kızım, bu saatte kim künefe yapar?"), L("Leyla", "Koca Hilal Şebekesi'nin bir künefecisi yok mu? Ayıp.") },
            new[] { L("Hilmi", "Hoca komşusundan kazan almış, içine küçük bir tencere koyup geri vermiş: 'Kazanınız doğurdu.'"), L("Leyla", "Sonra kazanı hiç vermemiş, 'Kazanınız öldü' demiş. Biliyoruz, Usta."), L("Hilmi", "Bu zamanın gençleri... Fıkranın tadını kaçırırlar.") },
            new[] { L("Leyla", "Duydum ki gençken yağlı güreşe çıkarmışsınız."), L("Haldun", "Çıkardım."), L("Leyla", "Kazandınız mı bari?"), L("Haldun", "Bir kere. Rakibim kaydı."), L("Hilmi", "Yağlı güreşte herkes kayar, evlat.") },
            new[] { L("Leyla", "Bu yağmur saçlarımı mahvetti."), L("Haldun", "Saçın değil, başın sağlam olsun."), L("Leyla", "Bunu bir askerden duymak... Ne kadar romantik.") },
            new[] { L("Hilmi", "Bu Mauser'in namlusunu kendi ellerimle düzelttim."), L("Haldun", "Kaç atış daha dayanır?"), L("Hilmi", "Benden fazla.") },
            new[] { L("Leyla", "Yüzbaşım, o semeri hiç çıkarmıyor musunuz?"), L("Haldun", "Çıkarırsam kim taşıyacak?"), L("Leyla", "Neyi?"), L("Haldun", "Herkesi."), L("Leyla", "...Bazen tatlı olabiliyorsunuz, biliyor musunuz?") },
            new[] { L("Hilmi", "Gençken ben de böyle gece işlerine çıkardım."), L("Leyla", "Ne işi, Usta?"), L("Hilmi", "Gece bekçiliği. Uyuyakaldım, saatimi çaldılar."), L("Hilmi", "O gün saatçi olmaya karar verdim. Bir daha kimse saatimi çalamasın diye.") },
            new[] { L("Leyla", "Hiç korkmaz mısınız, Yüzbaşım?"), L("Haldun", "Korkarım."), L("Leyla", "Belli etmiyorsunuz."), L("Haldun", "Etmem. Siz korkmayasınız diye.") },
            new[] { L("Leyla", "Nuri Baba fincanıma baktı, 'Yolun açık' dedi."), L("Hilmi", "Benimkine 'Yolun uzun' dedi."), L("Haldun", "Benimkine bakmadı."), L("Leyla", "Neden?"), L("Haldun", "Fincanı kırdım.") },
            new[] { L("Hilmi", "Şu martıya bakın. İşgalden haberi yok."), L("Leyla", "Ya da umurunda değil. Akıllı hayvan."), L("Haldun", "Martı da olsa vapuru kaçırmaz.") },
            new[] { L("Haldun", "Kaç dil biliyorsun sen?"), L("Leyla", "Dört. Bir de sizinkini."), L("Haldun", "Benimki ne?"), L("Leyla", "Sessizlik. En zoru o.") },
            new[] { L("Leyla", "Selim'i bulacağız, Yüzbaşım."), L("Haldun", "Biliyorum."), L("Leyla", "Bulunca da kulağını çekeceğim. Mektubumu öyle kapıp kaçar mı insan?"), L("Haldun", "Önce ben çekerim. Sonra sarılırım.") },
            new[] { L("Leyla", "Usta, Mehmet nasıl biriydi?"), L("Hilmi", "Senin gibi. Çok konuşurdu."), L("Hilmi", "...Bir de her sabah saatimi bir dakika ileri alırdı. Geç kalmayayım diye."), L("Leyla", "Hâlâ ileri mi?"), L("Hilmi", "Hâlâ.") },
            new[] { L("Leyla", "Hoca bir gün göle maya çalıyormuş. 'Ya tutarsa!' demiş."), L("Haldun", "Bizim iş de öyle."), L("Hilmi", "Tutacak, evlatlar. Tutacak.") },
            new[] { L("Haldun", "Sessiz ol, Leyla."), L("Leyla", "Bir şey demedim ki!"), L("Haldun", "Diyecektin."), L("Leyla", "...Haklısınız, diyecektim.") },
        };

        static int convIndex = -1;     // oynanan sohbet
        static int convLine;           // sıradaki satır
        static float convNextAt;       // sıradaki satırın zamanı
        static bool convInterrupted;   // tehlike yüzünden kesildi mi
        static readonly List<int> convUsed = new List<int>();

        /// <summary>Her kare çağrılır: bekleyen cevaplar, sohbetler ve boşta replikler.</summary>
        public static void Tick(GameManager gm)
        {
            float now = Time.unscaledTime;
            if (Pending != null && now >= PendingAt) { Say(Pending, "respond", true, false); Pending = null; }
            for (int i = Recent.Count - 1; i >= 0; i--) if (now - Recent[i].time > 5f) Recent.RemoveAt(i);

            bool danger = gm.AlarmActive || gm.PlanMode || gm.GameOver || gm.Victory;
            if (!danger) foreach (var e in gm.Enemies) if (e != null && e.IsDetectingPlayer) { danger = true; break; }

            // devam eden sohbet
            if (convIndex >= 0)
            {
                if (danger)
                {
                    if (!convInterrupted) { convInterrupted = true; lastAnyTime = now; }
                    return;
                }
                if (convInterrupted)
                {
                    if (now - lastAnyTime < 10f) return; // ortalık sakinleşsin
                    var c0 = conversations[convIndex][convLine];
                    var sp0 = gm.FindPlayer(c0.who);
                    if (sp0 == null || sp0.IsDead) { convIndex = -1; return; }
                    if (Speak(sp0, "Ne diyordum... Ha, evet."))
                    {
                        convInterrupted = false;
                        convNextAt = now + 1.8f;
                    }
                    return;
                }
                if (now < convNextAt) return;
                var line = conversations[convIndex][convLine];
                var sp = gm.FindPlayer(line.who);
                if (sp == null || sp.IsDead) { convIndex = -1; return; }
                if (!Speak(sp, line.text)) { convInterrupted = true; lastAnyTime = now; return; }
                convLine++;
                convNextAt = now + 1.4f + line.text.Length * 0.045f;
                if (convLine >= conversations[convIndex].Length) { convIndex = -1; lastAnyTime = now; }
                return;
            }

            if (danger) return;
            if (now - lastAnyTime < 26f) return;

            // yeni sohbet: katılanların hepsi hayatta, birbirine yakın ve muhafızların dibinde değil
            for (int tries = 0; tries < conversations.Length; tries++)
            {
                int k = rng.Next(conversations.Length);
                if (convUsed.Contains(k)) continue;
                if (!CanHold(gm, conversations[k])) continue;
                convUsed.Add(k);
                if (convUsed.Count >= conversations.Length) convUsed.Clear();
                convIndex = k; convLine = 0; convNextAt = now; convInterrupted = false;
                return;
            }

            // uygun sohbet yoksa tek replik
            var speakers = new List<PlayerUnit>();
            foreach (var p in gm.Players) if (p != null && !p.IsDead && NearestAwakeEnemy(p.transform.position) > 10f) speakers.Add(p);
            if (speakers.Count == 0) return;
            Say(speakers[rng.Next(speakers.Count)], "idle", true, false);
            lastAnyTime = now;
        }

        static bool CanHold(GameManager gm, ConvLine[] conv)
        {
            var who = new List<PlayerUnit>();
            foreach (var l in conv)
            {
                var p = gm.FindPlayer(l.who);
                if (p == null || p.IsDead) return false;
                if (NearestAwakeEnemy(p.transform.position) < 5f) return false;
                if (!who.Contains(p)) who.Add(p);
            }
            for (int i = 0; i < who.Count; i++)
                for (int j = i + 1; j < who.Count; j++)
                    if (Vector3.Distance(who[i].transform.position, who[j].transform.position) > 18f) return false;
            return true;
        }

        /// <summary>Sohbet satırı: fısıltı ve susma kuralları burada da geçerli.</summary>
        static bool Speak(PlayerUnit speaker, string text)
        {
            float nearest = NearestAwakeEnemy(speaker.transform.position);
            if (nearest < 3f) return false;
            float now = Time.unscaledTime;
            Recent.Add(new Line { speaker = speaker.displayName, color = speaker.color, text = text, whisper = nearest < 8f, time = now });
            AudioManager.Instance?.Babble(speaker.displayName, (text).Length, nearest < 8f);
            if (Recent.Count > 4) Recent.RemoveAt(0);
            lastAnyTime = now;
            return true;
        }

        static float NearestAwakeEnemy(Vector3 p)
        {
            var gm = GameManager.Instance;
            float best = float.MaxValue;
            if (gm == null) return best;
            foreach (var e in gm.Enemies)
            {
                if (e == null || e.IsDown) continue;
                Vector3 d = e.transform.position - p; d.y = 0f;
                best = Mathf.Min(best, d.magnitude);
            }
            return best;
        }
    }
}
