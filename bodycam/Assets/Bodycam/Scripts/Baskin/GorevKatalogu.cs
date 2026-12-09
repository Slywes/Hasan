using System;
using UnityEngine;

// Baskın (SWAT) görev modu: 8 görevlik kampanyanın statik verisi.
// Tasarım belgesi: research_notes/Baskın görev hikâyeleri.md (oda oda çevresel anlatım, giriş noktaları, NVG anları orada).
// Ses satırları: Araclar/baskin_replikler.tsv (dosya önekleri merkez_/polis_/supheli_/sivil_/rehine_ + görev id'si).
// arketip alanı: Saldirgan, Korkak, Sinsi, Profesyonel, Delirmis. Sivil tip alanı: Donar, Kacar, Saklanir, Uyumsuz, Rehine.
// Bu dosya belgeden üretildi; metni değiştirirken belgeyi de güncelleyin.

[Serializable]
public class SupheliBilgi
{
    public string ad, takma, arketip, silah, odaIpucu, gecmis;

    public SupheliBilgi(string ad, string takma, string arketip, string silah, string odaIpucu, string gecmis)
    {
        this.ad = ad; this.takma = takma; this.arketip = arketip; this.silah = silah; this.odaIpucu = odaIpucu; this.gecmis = gecmis;
    }
}

[Serializable]
public class SivilBilgi
{
    public string ad, tip, rol;

    public SivilBilgi(string ad, string tip, string rol) { this.ad = ad; this.tip = tip; this.rol = rol; }
}

[Serializable]
public class DelilBilgi
{
    public string ad, aciklama, odaIpucu;

    public DelilBilgi(string ad, string aciklama, string odaIpucu) { this.ad = ad; this.aciklama = aciklama; this.odaIpucu = odaIpucu; }
}

[Serializable]
public class Gorev
{
    public enum Hava { Acik, Yagmur, Sis }

    public string id;
    public int sira, zorluk;
    public string kodAdi, baslik, yer;
    // "02:40" biçiminde; saatHava tam metin (hava ve ay ışığı notlarıyla)
    public string saat, saatHava;
    public Hava hava;
    public bool gece, elektrikKesik;
    public string isik;
    public Vector2Int supheliAralik, sivilAralik;
    // Sahne / harita adı. Henüz yapılmamış haritalar kendi anahtarını taşır.
    public string haritaAnahtari;
    // Telsizden okunan brifing (merkez_<id>_brifing_0 ses dosyası)
    public string istihbarat;
    public string arkaPlan;
    // "Zorunlu: ..." ve "Ek: ..." önekli hedefler
    public string[] hedefler;
    public SupheliBilgi[] supheliler;
    public SivilBilgi[] siviller;
    public DelilBilgi[] deliller;
    public string sinematik;
    public string basariOzeti, basarisizlikOzeti;
    // Karne ekranındaki "SONRAKİ İZ" satırı
    public string sonrakiIz;

    public bool ZorunluMu(int hedefIndeksi) => hedefler[hedefIndeksi].StartsWith("Zorunlu");
}

public static class GorevKatalogu
{
    public static readonly Gorev[] Hepsi =
    {
        new Gorev
        {
            id = "sedir", sira = 1, zorluk = 1,
            kodAdi = "KÜL OCAĞI", baslik = "Sedir Sokak",
            yer = "Akçalı Mahallesi, Sedir Sokak No: 14. Bitişik garajlı, iki katlı müstakil ev, arka bahçe",
            saat = "02:40", saatHava = "02:40, açık, ayaz. Dolunaydan iki gün sonra (ay ışığı var). Sokakta sodyum lambası turuncusu",
            hava = Gorev.Hava.Acik, gece = true, elektrikKesik = false,
            isik = "Ev elektriği açık ama loş. Salonda TV, mutfakta titreyen floresan, üst kat koridorunda ampul patlak, lab'da kırmızı ısıtıcı lambası. Garajda sigorta panosu var: kesilirse bütün ev karanlığa gömülür",
            supheliAralik = new Vector2Int(3, 5), sivilAralik = new Vector2Int(2, 3),
            haritaAnahtari = "SedirSokak",
            istihbarat = "Demir ekibi, Kule. Hedef Akçalı, Sedir Sokak on dört. İki katlı müstakil ev, bitişik garaj, arka bahçe. Evde Kül üretimi yapıldığı değerlendiriliyor. Üç ile beş arası şüpheli bekliyoruz. En az biri pompalı tüfekli. Evde bir kadın ve sekiz yaşında bir çocuk var; çocuk üst katta, sokak tarafındaki odada uyuyor olabilir. Üst katta kimyasal var, oraya kırma şarjı ve flaş yok. Hedef: herkesi canlı al, laboratuvarı ve defterleri güvenceye al. Ön kapıda kamera var, salondaki monitöre bağlı. Arka bahçede projektör var, gece görüşüyle ona bakmayın. Yeşil ışık sizde. Kule, tamam.",
            arkaPlan = "Kasım ayında Akçalı Lisesi'nden 16 yaşındaki Deniz Kaplan, okulun arkasındaki parkta bir bankta ölü bulundu. Cebinden köşesine küçük bir kuzgun damgası basılmış gri bir poşet çıktı. Bu, Derinkale'de Kül'den ölen dokuzuncu çocuktu. Mahalle muhtarının ağzından, gazetelerde ilk kez o cümle çıktı: \"Bu zehir bizim sokaklarda pişiyor.\"\n\nSedir Sokak 14, yirmi yıldır Ercan Yalçınkaya'nın evi. Ercan Demirhan'daki boya fabrikası kapanana kadar orada kimya teknisyeniydi. İş gitti, borç geldi, sonra bir gün kayınbiraderi Serkan bir teklif getirdi. Şimdi evin üst katındaki eski dikiş odası Kül mutfağı, yemek odası paketleme masası, garaj ise kuryelerin buluşma yeri. Ercan'ın eşi Gülay her şeyi biliyor ve susuyor. Sekiz yaşındaki oğulları Emir hiçbir şeyi bilmiyor, sadece babasının \"işi\"nden sonra evin neden hep çamaşır suyu koktuğunu soruyor.\n\nKomşulardan biri iki haftadır geceleri garajın önüne yanaşan motosikletleri ve üst kat penceresinin hep folyoyla kapalı olmasını ihbar ediyor. Narkotik iki gece fiziki takip yaptı ve kuryelerden birinin poşetinde aynı kuzgun damgasını buldu. Mahkeme gece baskını için arama ve gözaltı kararı verdi. Kuzgun ağına ilk kez dokunulacak.",
            hedefler = new[]
            {
                "Zorunlu: Bütün şüphelileri gözaltına al ya da etkisiz hâle getir.",
                "Zorunlu: Çocuğu (Emir) ve diğer sivilleri güvenli şekilde tahliye et.",
                "Zorunlu: Üst kattaki laboratuvarı güvenceye al.",
                "Ek: Ercan Yalçınkaya'yı (\"Usta\") canlı gözaltına al.",
                "Ek: Usta'nın teslimat defterini bul.",
                "Ek: Garajdaki silah çantasını güvenceye al.",
                "Ek: Bütün sivilleri ve şüphelileri Kule'ye rapor et.",
            },
            supheliler = new[]
            {
                new SupheliBilgi("Ercan Yalçınkaya", "Usta", "Korkak", "Tabanca (çekmecede)", "Üst kat lab, ya da yatak odası gömme dolabı", "51 yaşında, eski boya fabrikası teknisyeni. Borç yüzünden Kül pişirmeye başladı. Polisi görünce önce saklanır, köşeye sıkışırsa ateş eder"),
                new SupheliBilgi("Serkan Dumlu", "Dumlu", "Saldirgan", "Pompalı tüfek", "Salon (TV karşısında) ya da garaj", "Gülay'ın kardeşi, işi eve getiren kişi. Mala sahip çıkar, kapıya ateş açabilir"),
                new SupheliBilgi("Cihan Avcı", "Motor", "Sinsi", "Tabanca + bıçak", "Garaj, bahçe kulübesi, ya da çamaşır odası kapı arkası", "23 yaşında motosikletli kurye. Kapı arkasında bekler, arkadan dolanır"),
                new SupheliBilgi("Oğuz Teke", "Terazi", "Korkak", "Tabanca (masada)", "Paketleme odası, ya da merdiven altı tuvalet", "Paketçi. İlk bağırışta çoğu zaman teslim olur, ama elleri titrer"),
                new SupheliBilgi("Rıza Baş", "Kirpi", "Delirmis", "Mutfak bıçağı", "Üst kat depo odası, ya da bahçede", "Kül bağımlısı gözcü. Üç gündür uyumamış. Silahsız da olsa üstüne koşar: taser'ın yeri burası"),
            },
            siviller = new[]
            {
                new SivilBilgi("Gülay Yalçınkaya", "Uyumsuz", "Ercan'ın eşi. Çocuğuna ulaşmak için polisin emirlerini dinlemez, bağırır, kollarını savurur. Taser yerine sabırla bağır"),
                new SivilBilgi("Emir Yalçınkaya (8)", "Saklanir", "Çocuk odasındaki dolapta ya da yatağın altında. Bulunursa elleri havada ağlar. Kelepçelenmez, refakatle çıkarılır"),
                new SivilBilgi("Volkan Er", "Kacar", "Müşteri ya da bağımlı. Merdiven altı tuvalette ya da salonda. Polisi görünce arka kapıya koşar"),
            },
            deliller = new[]
            {
                new DelilBilgi("Kuzgun damgalı poşetler", "Gri toz, yirmi poşet. Her birinin köşesinde aynı damga: küçük bir kuzgun.", "Paketleme odası, yemek masası"),
                new DelilBilgi("Usta'nın teslimat defteri", "Spiral defter. Son sayfa: 'Perşembe — L.A. 5. kat — Bulut. 2 koli.' Altı çizili.", "Yatak odası kasası ya da lab tezgâhı"),
                new DelilBilgi("Kayıtlı olmayan telefon", "Ekranı çatlak. Son mesaj, bilinmeyen numara: 'Kâhya memnun değil. Rengi griye çek.'", "Mutfak tezgâhı ya da Dumlu'nun cebi"),
                new DelilBilgi("Silah çantası", "Üç tabanca, seri numaraları kazınmış. Çantanın içinde liman fişi: Kuşkonmaz Gümrük Sahası.", "Garaj, tezgâh altı"),
                new DelilBilgi("Lab numunesi", "Kurumakta olan gri tabaka. Laboratuvar analizine gönderilecek.", "Üst kat lab"),
                new DelilBilgi("Emir'in çizimi", "Boya kalemiyle çizilmiş: babası, maskeli iki adam ve kuş başlı, takım elbiseli bir adam. Altında 'BABAMIN PATRONU' yazıyor.", "Çocuk odası duvarı ya da buzdolabı kapağı"),
            },
            sinematik = "Sessiz Yanaşma\n1. Geniş plan, yukarıdan: Akçalı'nın uykudaki sokakları, sodyum turuncusu, bir köpek havlaması. Uzak planda md500 silueti geçer, ses yok.\n2. İç plan, ekip minibüsü (swat_minibus): Kırmızı kabin ışığı. Demir-2 koçbaşını dizine dayamış, Demir-4 flaşların pimini kontrol ediyor. Telsizde Kule: \"Son bir dakika.\"\n3. Yakın plan: Bir eldiven NVG'yi kasktan indirip tekrar kaldırır. Yeşil bir parlama.\n4. Dış plan, sokak: Minibüs farlarını söndürerek Sedir Sokak'a girer, iki ev öncesinde durur. Kapılar sessizce açılır.\n5. Komşu pencere: Perdenin arkasında yaşlı ihbarcı, telefonunu göğsüne bastırıp perdeyi yavaşça kapatır.\n6. Ön kapı, alçak açı: Ekip verandada kademelenir. Kameranın kırmızı LED'i yanıp söner.\n7. Kesme → bodycam: \"SAHA KAYDI — DEMİR-1 — 02:41\". Demir-2 fısıldar: \"Hazırız.\"",
            basariOzeti = "Sedir Sokak 14'teki laboratuvar söküldü. Ercan Yalçınkaya ('Usta') ve ekibi gözaltında. Sekiz yaşındaki Emir, çocuk esirgeme ekibine sağ salim teslim edildi. Usta'nın defterindeki tek satır bir sonraki adresi veriyor: Yenidere, Lale Apartmanı, beşinci kat. Kuzgun ilk tüyünü kaybetti.",
            basarisizlikOzeti = "Baskın kontrolden çıktı. Evde ateş açıldı, sivil kayıp ya da ağır kural ihlali yaşandı. Laboratuvar dağıldı, defter yanmış ya da kayıp. Mahalle muhtarı sabah kameralara konuşuyor: 'Zehri pişirenleri değil, sokağımızı yaktınız.' Kuzgun damgalı poşetler ertesi gece yine parkta.",
            sonrakiIz = "Yenidere, Lale Apartmanı, 5. kat: dağıtımcı 'Bulut'.",
        },
        new Gorev
        {
            id = "lale", sira = 2, zorluk = 2,
            kodAdi = "ISLAK KAT", baslik = "Lale Apartmanı",
            yer = "Yenidere Mahallesi, Çınaraltı Caddesi, Lale Apartmanı, 5. kat (4 daire: 5A–5D, ortak koridor, yangın merdiveni, çatıya çıkış)",
            saat = "23:50", saatHava = "23:50, sağanak yağmur, rüzgârsız. Oluklardan şelale gibi su akıyor",
            hava = Gorev.Hava.Yagmur, gece = true, elektrikKesik = false,
            isik = "Daireler aydınlık ama perdeli. Kat koridorunun otomatiği bozuk: koridor karanlık, sadece asansörün yeşil düğme ışığı ve EXIT tabelası var. Cadde sokak lambası ıslak asfaltta parlar",
            supheliAralik = new Vector2Int(4, 6), sivilAralik = new Vector2Int(3, 5),
            haritaAnahtari = "LaleApartmani",
            istihbarat = "Demir ekibi, Kule. Hedef Yenidere, Lale Apartmanı, beşinci kat. Hedef daireler beş-be ve beş-ce, aradaki duvar kırılmış, tek daire gibi düşünün. Dört ile altı arası şüpheli. Aynı katta iki sivil daire var: beş-a'da yaşlı bir kadın, beş-de'de iki öğrenci. Kat koridoru karanlık, otomatik bozuk. Arka cephede yangın merdiveni var, beşinci kat penceresine çıkıyor. Elimizde Bulut'un telefonları ve defteri lazım, mal tuvalete gitmeden girin. Yağmur sesinizi örter ama şüphelilerin de hazırlıklı olduğunu varsayın. Yeşil ışık. Kule, tamam.",
            arkaPlan = "Usta'nın defterindeki \"L.A. 5. kat — Bulut\" satırı Yenidere'deki Lale Apartmanı'na çıktı. Beşinci katın dört dairesinden ikisi (5B ve 5C) altı ay önce aynı kişiye kiralanmış ve aradaki duvar kırılarak birleştirilmiş. Kiracı Bülent Arslan, takma adı \"Bulut\". Şehrin kuzeyinde Kül'ün perakende dağıtımını yöneten adam. Scooter'lı liseli kuryeleri, \"teslimat uygulaması\" diye kullandığı telefonları ve duvarda bir sınıf tahtası gibi asılı semt haritasıyla çalışıyor.\n\nAynı katta 5A'da yalnız yaşayan 79 yaşındaki emekli öğretmen Hayriye Tuncel, 5D'de ise iki üniversite öğrencisi oturuyor. Hayriye Hanım iki kez apartman yöneticisine \"gece yarısı merdivenlerde çocuklar inip çıkıyor\" diye dilekçe vermiş. Yönetici dilekçeyi Bulut'a göstermiş ve karşılığında kapısına bir zarf bırakılmış.\n\nBaskın saati gizli tutuldu. Yine de baskından on dakika önce Bulut'un telefonuna bilinmeyen bir numaradan tek satırlık bir mesaj düşüyor: \"Geliyorlar. 23.50.\" Ekip içeri girdiğinde şüpheliler hazır olacak: koridor kapısı takozlanmış, tuvalete mal dökülüyor, biri yangın merdiveninden kaçmaya çalışıyor. Bu, kampanyanın ilk \"biri bizi sattı\" anı.",
            hedefler = new[]
            {
                "Zorunlu: Bütün şüphelileri gözaltına al ya da etkisiz hâle getir.",
                "Zorunlu: Kat sakinlerini (5A ve 5D) güvenceye al.",
                "Zorunlu: Bülent Arslan'ı (\"Bulut\") gözaltına al.",
                "Ek: Mal tuvalete dökülmeden banyoya ulaş.",
                "Ek: Bulut'un dağıtım defterini ve telefonlarını güvenceye al.",
                "Ek: Yangın merdiveninden kaçan kuryeyi yakala.",
            },
            supheliler = new[]
            {
                new SupheliBilgi("Bülent Arslan", "Bulut", "Profesyonel", "Tabanca (susturuculu)", "5C ofis odası (harita ve telefonlar), ya da 5B mutfak", "38 yaşında, eski kurye şirketi müdürü. Soğukkanlı. Avantajlıysa çatışır, kaybedeceğini anlarsa teslim olur ve avukat ister"),
                new SupheliBilgi("Kemal Sert", "Balyoz", "Saldirgan", "Pompalı tüfek", "Takozlu koridor kapısının arkası (5B holü)", "Bulut'un koruması, eski boksör. Kapıya ateş açabilir"),
                new SupheliBilgi("Yusuf Kaya (19)", "Scooter", "Korkak", "Tabanca", "5B yatak odası penceresi ya da yangın merdiveni", "Liseyi bırakmış kurye. Önce kaçmayı dener, yangın merdiveninde sıkışırsa teslim olur"),
                new SupheliBilgi("Taner Öz", "Saat", "Sinsi", "Tabanca", "5C banyosu (malı döküyor) ya da 5C giyinme dolabı", "Bulut'un sağ kolu. Banyo kapısını kilitler, delilleri yok eder"),
                new SupheliBilgi("Gökhan Ilgaz", "Kırık", "Delirmis", "Satır", "Çatı kapısı merdiveni ya da 5B balkonu", "Kül bağımlısı, kendi malını içmiş. Bağırışlara tepki vermez, üstüne yürür"),
                new SupheliBilgi("Serdar Tan", "Yönetici", "Korkak", "Silahsız (telefon)", "5D'nin kapısında, öğrencileri susturmaya çalışırken", "Apartman yöneticisi. Para alıp sustu. Silahsız: ölümcül güç ağır ceza"),
            },
            siviller = new[]
            {
                new SivilBilgi("Hayriye Tuncel (79)", "Donar", "5A. Sabahlığıyla kapısını aralar ve olduğu yerde donar kalır. Dilekçelerin sahibi. Bulunursa \"Ben söylemiştim\" der"),
                new SivilBilgi("Ece Bayram", "Saklanir", "5D. Öğrenci. Banyoya kilitlenir, telefonla 112'yi arıyor"),
                new SivilBilgi("Mert Yıldız", "Kacar", "5D. Öğrenci. Koridora fırlar, polisi görünce merdivene koşar"),
                new SivilBilgi("Selin Arslan", "Uyumsuz", "5B. Bulut'un kız kardeşi, kalıyor. Polise bağırır, kapıyı kapatmaya çalışır"),
                new SivilBilgi("Burak (16)", "Donar", "5B salon. Para almaya gelmiş yeni kurye. Çocuk sayılır, gözaltında özen gerekir"),
            },
            deliller = new[]
            {
                new DelilBilgi("Dağıtım defteri", "Muhasebe defteri gibi tutulmuş: semt semt satış. Son sayfa: 'Ham madde yok. Kerpeten ekibi S.E.'yi alacak. 3 gün.'", "5C ofis masası ya da Bulut'un çantası"),
                new DelilBilgi("Uyarı mesajı", "Bulut'un telefonu. Saat 23.40, bilinmeyen numara: 'Geliyorlar. 23.50.' Numara bir saat sonra kapatılmış.", "Bulut'un cebi ya da ofis masası"),
                new DelilBilgi("Semt haritası", "Duvara asılı Derinkale haritası. Okulların yanına kırmızı raptiye. Akçalı'daki raptiye sökülmüş, yerine bir haç çizilmiş.", "5C ofis duvarı"),
                new DelilBilgi("Kurye telefonları", "On iki ucuz telefon, bir ayakkabı kutusunda. Hepsinde aynı 'teslimat' uygulaması.", "5B yatak odası"),
                new DelilBilgi("Yönetici zarfı", "Kahverengi zarf. İçinde para ve not: 'Dilekçeler artık gelmesin.'", "Yöneticinin cebi ya da 5A kapı paspası altında"),
                new DelilBilgi("Islak poşetler", "Klozetin dibinden kurtarılmış, yarısı erimiş kuzgun damgalı poşetler.", "5C banyosu (Saat dökemeden ulaşılırsa tam, sonra yarım)"),
            },
            sinematik = "Yağmur Perdesi\n1. Hava plan: Yağmurun altında Yenidere'nin çatıları. Kamera Lale Apartmanı'nın beşinci katına yavaşça yaklaşır, perdeli pencerelerden mavi TV ışığı sızıyor.\n2. İç plan, 5C: Bulut telefonu masaya bırakır. Ekranda: \"Geliyorlar. 23.50.\" Saate bakar: 23.41. Ceketini alır.\n3. Dış plan, cadde: Çelik (bearcat_g3) farları kapalı, köşede durur. Su birikintilerinde dalgalar.\n4. Arka avlu: Demir-3 ve Demir-5 yangın merdiveninin ilk basamağında. Islak eldiven, metal tırabzan.\n5. Merdiven boşluğu: Ekip ana merdivenden çıkar. Beşinci katta otomatik söner. Herkes aynı anda NVG indirir: yeşil.\n6. Kesme → bodycam: \"SAHA KAYDI — DEMİR-1 — 23:50\". Koridorun ucunda 5B kapısının altından ışık söner. Demir-2: \"Bizi bekliyorlar.\"",
            basariOzeti = "Lale Apartmanı'ndaki dağıtım merkezi kapatıldı. Bülent Arslan ('Bulut') gözaltında, kuryeler ailelerine teslim edildi. Hayriye Hanım'ın dilekçeleri sonunda okundu. Ama bir soru masada duruyor: Baskın saatini Bulut'a kim yolladı? Defterdeki not ise bir sonraki hamleyi işaret ediyor: Kuzgun'un ham maddesi bitmiş ve birileri 'S.E.'ye gidiyor.",
            basarisizlikOzeti = "Beşinci katta ateş açıldı. Sivil yaralandı ya da kural ihlalleri soruşturmalık oldu. Mal tuvalete gitti, Bulut'un telefonları kayıp. Yerel haber kanalı yağmur altındaki apartmanın önünden canlı yayında: 'Polis baskını faciaya döndü.' Kuzgun, kendisini uyaran kişiye bir kez daha teşekkür ediyor.",
            sonrakiIz = "'S.E.' = Selvi Ecza Deposu: Kerpeten ekibi ham madde peşinde. Baskın saatini biri sızdırdı.",
        },
        new Gorev
        {
            id = "selvi", sira = 3, zorluk = 3,
            kodAdi = "SOĞUK ZİNCİR", baslik = "Selvi Ecza Deposu",
            yer = "Selvitepe, çevre yolu kenarı, Selvi Ecza Deposu: yükleme rampası, raf salonu, soğuk oda, idari kat (asma kat), kontrollü madde kafesi, otopark",
            saat = "21:20", saatHava = "21:20, açık ve soğuk. Çevre yolundan araç uğultusu geliyor",
            hava = Gorev.Hava.Acik, gece = true, elektrikKesik = true,
            isik = "Elektrik kesik: şüpheliler ana şalteri indirdi. Sadece yeşil acil çıkış tabelaları ve kırmızı acil durum lambaları yanıyor. Soğuk odanın akülü mavi göstergesi. Dışarıda polis tepe lambaları cepheyi mavi-kırmızı boyuyor",
            supheliAralik = new Vector2Int(4, 5), sivilAralik = new Vector2Int(4, 6),
            haritaAnahtari = "SelviEcza",
            istihbarat = "Demir ekibi, Kule. Selvi Ecza Deposu, rehine durumu. İçeride dört ya da beş silahlı şüpheli, beş depo çalışanı rehin. Elektrik içeriden kesildi, sadece acil durum lambaları var: gece görüşü takılı girin. Rehinelerin soğuk odanın önünde, raf salonunun arka tarafında tutulduğunu düşünüyoruz. Elebaşı Kenan Oral, lakabı Kerpeten. Saat onda bir rehineyi öldürmekle tehdit ediyor; on dakikanız var. Müzakereci telefonda oyalayacak. Kontrollü madde kafesinde yanıcı solvent var, orada ateşe dikkat. Önce rehineler. Yeşil ışık. Kule, tamam.",
            arkaPlan = "Lale Apartmanı'ndan çıkan defterde bir not vardı: \"Ham madde yok. Kerpeten ekibi S.E.'yi alacak. 3 gün.\" Narkotik notu çözmeye çalışırken üçüncü günün akşamı Selvitepe'deki ecza deposunun sessiz alarmı çaldı. \"S.E.\" Selvi Ecza'ymış.\n\nKuzgun'un Kül üretimi, ancak kontrollü bir ilaç hammaddesi kaçırılırsa devam edebiliyor. Kenan Oral, takma adı \"Kerpeten\", dört kişilik ekibiyle gece vardiyası başlarken depoya girdi. Hedef, kontrollü madde kafesiydi. Ama vardiya amiri alarm düğmesine bastı ve ilk devriye otosu altı dakikada geldi. Kerpeten kaçamayacağını anlayınca şalteri indirdi, kepenkleri kapattı ve vardiyadaki beş çalışanı soğuk odanın önünde topladı.\n\nMüzakereci Komiser Haluk Sezer iki saattir megafonla konuşuyor. Kerpeten bir araç ve serbest geçiş istiyor. Son telefon görüşmesinde şunu söyledi: \"Saat onda araç gelmezse birini kapıya çıkarırım.\" Ekibin içinden biri, cezaevinden yeni çıkmış genç bir adam, çoktan paniklemiş durumda. Kule, müzakerenin tıkandığına karar verdi. Demir ekibi içeri giriyor.",
            hedefler = new[]
            {
                "Zorunlu: Bütün rehineleri canlı kurtar.",
                "Zorunlu: Bütün şüphelileri gözaltına al ya da etkisiz hâle getir.",
                "Zorunlu: Kenan Oral'ı (\"Kerpeten\") gözaltına al.",
                "Ek: Rehine infazından önce (10 dk) raf salonuna ulaş.",
                "Ek: Çalınan kontrollü maddeleri güvenceye al.",
                "Ek: Kaçış minibüsünün GPS cihazını bul.",
                "Ek: Elektriği yeniden aç (yükleme rampasındaki pano).",
            },
            supheliler = new[]
            {
                new SupheliBilgi("Kenan Oral", "Kerpeten", "Profesyonel", "Tüfek", "Raf salonu, rehinelerin yanında. Ya da asma kat ofisi (müzakereci telefonunda)", "44 yaşında, kasa ve kilit ustası. İki soygundan hüküm giymiş. Kuzgun'a ilk kez çalışıyor. Rehineyi kalkan yapar"),
                new SupheliBilgi("Hakan Tutkun", "Tutkun", "Saldirgan", "Hafif makineli", "Yükleme rampası, kepenk arkası", "Eski güvenlikçi. Kapılara ateş açar"),
                new SupheliBilgi("Efe Duman (20)", "Çaylak", "Delirmis", "Tabanca", "Soğuk odanın kapısı, rehinelerin başında", "Cezaevinden iki ay önce çıktı. Panikte. İnfaz tehdidini gerçekleştirebilecek kişi o. Ya ağlar ya ateş eder"),
                new SupheliBilgi("Nurettin Ak", "Forklift", "Korkak", "Tabanca", "Kontrollü madde kafesi (çantaları dolduruyor)", "Deponun eski çalışanı, içeriden bilgi veren adam. Çalışanlar onu tanır. Kolay teslim olur"),
                new SupheliBilgi("Levent Saray", "Gölge", "Sinsi", "Tüfek", "Asma kat korkuluğu ya da raf aralarında hareket ediyor", "Gözcü. Yukarıdan, raf tepelerinden nişan alır"),
            },
            siviller = new[]
            {
                new SivilBilgi("Gönül Ersoy", "Rehine", "Vardiya amiri, sessiz alarma basan kişi. Kerpeten onu yanından ayırmıyor, ilk kalkan o"),
                new SivilBilgi("İsmail Bozkurt", "Rehine", "Forklift operatörü. Elleri bantlı. Kurtarılınca \"Nurettin'di, içeriden o!\" der"),
                new SivilBilgi("Pınar Çetin", "Rehine", "Stok sorumlusu, astımlı. Soğukta nefes darlığı çekiyor"),
                new SivilBilgi("Ali Rıza Demir", "Uyumsuz", "Gece bekçisi. Kaçmaya çalışırken dövülmüş, şokta. Polise de saldırabilir"),
                new SivilBilgi("Sevda Kılıç", "Saklanir", "Muhasebe. Baskında idari kattaki arşiv odasına saklanmış, rehine olarak sayılmamış"),
                new SivilBilgi("Murat Erol", "Rehine", "Kurye şoförü, teslimat için içerideydi"),
            },
            deliller = new[]
            {
                new DelilBilgi("Kaçış minibüsünün GPS cihazı", "Arka otoparktaki beyaz minibüs. Son kayıtlı rota: 'Demirhan OSB, 3. Cadde, eski tekstil.' Son 3 gecede 4 kez gidilmiş.", "Arka otoparktaki minibüs"),
                new DelilBilgi("Çalınan madde çantaları", "Üç spor çanta, kontrollü ilaç hammaddesi. Etiketlerin üstüne kuzgun çıkartması yapıştırılmış.", "Kontrollü madde kafesi ya da rampa"),
                new DelilBilgi("Kerpeten'in sipariş kâğıdı", "El yazısı liste: madde adları, miktarlar. Altında: 'Teslim: Kara. Ödeme: Kâhya'dan.'", "Kerpeten'in cebi ya da ofis masası"),
                new DelilBilgi("Depo vardiya listesi", "Bu haftanın vardiya listesi. Gece vardiyası satırı kırmızı kalemle işaretlenmiş.", "Nurettin'in cebi"),
                new DelilBilgi("Kamera kayıt cihazı", "Akülü kayıt cihazı. Görüntülerde soygundan bir gece önce otoparkta durup depoyu izleyen siyah bir sedan.", "Asma kat güvenlik odası"),
            },
            sinematik = "On Dakika\n1. Geniş plan, çevre yolu: Selvi Ecza'nın cephesi polis lambalarıyla nabız gibi yanıp sönüyor. Arkada akan trafik.\n2. Yakın plan, müzakereci: Haluk Sezer telefonu kulağına bastırır. \"Kenan Bey, araç yolda.\" Karşı taraf kapatır. Sezer saate bakar: 21:50.\n3. İç plan, Çelik: Kule'nin sesi: \"Müzakere tıkandı. Demir, içeri.\" Demir-1 eldivenini sıkar.\n4. Hava plan, Atmaca (helikopter_animasyonlu): Helikopterin kapısı açılır, termal ekran: raf salonunun arkasında altı sıcak siluet diz çökmüş, ayakta üç kişi.\n5. Rampa, alçak açı: Demir-3 kalkanı yere koyar. Kepengin yarım metrelik aralığından içerisi zifiri karanlık, bir tek kırmızı ışık.\n6. İçeriden, Çaylak: Elinde tabanca, titriyor. Saatine bakar. Fısıldar: \"Gelmeyecekler.\"\n7. Kesme → bodycam: \"SAHA KAYDI — DEMİR-1 — 21:51\". NVG iner. Kule: \"On dakikanız var.\"",
            basariOzeti = "Selvi Ecza Deposu'ndaki rehine krizi kan dökülmeden sona erdi. Beş çalışanın hepsi ailesine kavuştu; Pınar'ın doğum günü pastası hâlâ masada duruyor. Kenan Oral ('Kerpeten') gözaltında ve çalınan maddeler hiçbir yere gitmedi. Kaçış minibüsünün GPS kaydı ise Kuzgun'un kalbine işaret ediyor: Demirhan OSB, kapanmış bir tekstil fabrikası.",
            basarisizlikOzeti = "Depo sessizliğe gömüldü ama bedeli ağır oldu. Rehinelerden biri kurtarılamadı ya da baskın kural dışı güçle sonuçlandı. Kerpeten'in çantalarından biri karanlıkta kayboldu. Kuzgun, ham maddesine kavuştu. Müzakereci Haluk Sezer, telefonu masaya bıraktıktan sonra uzun süre konuşmadı.",
            sonrakiIz = "Minibüs GPS kaydı: Demirhan OSB, 3. Cadde, eski tekstil fabrikası.",
        },
        new Gorev
        {
            id = "demirhan", sira = 4, zorluk = 4,
            kodAdi = "SOLUK İPLİK", baslik = "Demirhan Tekstil",
            yer = "Demirhan OSB, 3. Cadde, kapanmış Demirhan Tekstil fabrikası: bekçi kulübesi, avlu, dokuma salonu (tek hacim, 60 m), boyahane, asma kat ustabaşı ofisleri, depo kanadı (evsizlerin kampı), gizli karışım salonu (eski kazan dairesi), su kulesi, çatı",
            saat = "03:15", saatHava = "03:15, yoğun sis, rüzgârsız, nem ağır. Görüş 15 metre",
            hava = Gorev.Hava.Sis, gece = true, elektrikKesik = true,
            isik = "Elektrik yok: fabrika 2019'dan beri kapalı. Tek ışık kazan dairesindeki jeneratörle beslenen çıplak ampuller ve evsiz kampındaki varil ateşi. Gerisi tamamen karanlık: NVG ağırlıklı görev",
            supheliAralik = new Vector2Int(6, 9), sivilAralik = new Vector2Int(2, 4),
            haritaAnahtari = "DemirhanTekstil",
            istihbarat = "Demir ekibi, Kule. Demirhan Tekstil, eski fabrika. Altı ile dokuz arası silahlı şüpheli, bazıları uzun namlulu. Elebaşı Yıldıray Koç, lakabı Kara. Elektrik yok, sis var, içerisi tamamen karanlık: baştan sona gece görüşüyle çalışacaksınız. Jeneratör kazan dairesinde, karışım salonu orada. Depo kanadında evsizler yaşıyor; aralarında Kül kullananlar var, gözcülük yapan da olabilir, sivil kabul edin. Kapılarda teneke alarm ipleri bekleyin. Dokuma salonu uzun ve açık, ortasından geçmeyin. Kara'yı ve defterlerini istiyoruz. Yeşil ışık. Kule, tamam.",
            arkaPlan = "Demirhan Tekstil, doksanlarda 1.200 kişiye ekmek veren bir fabrikaydı. Ercan Yalçınkaya'nın çalıştığı boya fabrikası da onun hemen yanındaydı. 2019'da ikisi aynı ay kapandı. O günden beri dokuma tezgâhları tozlanıyor, çatı akıyor. Depo kanadında ise kışı başka yerde geçiremeyen bir avuç evsiz yaşıyor.\n\nKerpeten'in minibüsünün GPS kaydı bu fabrikaya çıktı. Atmaca'nın iki gecelik termal gözetimi bunu doğruladı: kazan dairesinde sürekli çalışan bir jeneratör, gece boyunca giren çıkan araçlar ve çatıda nöbet tutan iki sıcak siluet. Kül'ün büyük karışım ve paketleme tesisi burada. Sedir Sokak gibi ev mutfaklarından gelen ham ürün burada kesiliyor, Kuzgun damgasıyla paketleniyor ve şehre dağıtılıyor.\n\nTesisin başında Kuzgun'un \"kas gücü\" var: Yıldıray Koç, takma adı \"Kara\". Selvi Ecza'daki sipariş kâğıdında \"Teslim: Kara\" diye geçen adam. Askerliğini dağda yapmış, karanlığı sever, adamlarına fener yasaklamış. Fabrikanın her girişine teneke kutulardan alarm ipleri gerilmiş. Evsizlerden bazılarına ise Kül karşılığında \"gözcülük\" yaptırıyor.",
            hedefler = new[]
            {
                "Zorunlu: Bütün şüphelileri gözaltına al ya da etkisiz hâle getir.",
                "Zorunlu: Evsiz kampındaki sivilleri güvenceye al.",
                "Zorunlu: Kazan dairesindeki karışım salonunu güvenceye al.",
                "Ek: Yıldıray Koç'u (\"Kara\") canlı gözaltına al.",
                "Ek: Kuzgun'un kara defterini bul.",
                "Ek: Jeneratörü durdur (alarm ve ışık kontrolü).",
                "Ek: Alarm iplerinden hiçbirini tetiklemeden kazan dairesine ulaş.",
            },
            supheliler = new[]
            {
                new SupheliBilgi("Yıldıray Koç", "Kara", "Profesyonel", "Tüfek + bıçak", "Kazan dairesi ya da asma kat ustabaşı ofisi", "41 yaşında. Kuzgun'un tesis sorumlusu ve kas gücü. Karanlıkta çalışmayı sever. Avantajlıysa kuşatır, sıkışınca kazan dairesi tünelinden çekilir"),
                new SupheliBilgi("Ferhat Yaman", "Baca", "Sinsi", "Av tüfeği (dürbünlü)", "Su kulesi ya da çatı", "Kara'nın gözcüsü. Çatıdan avluyu tutar"),
                new SupheliBilgi("Sami Durak", "Makara", "Saldirgan", "Hafif makineli", "Dokuma salonu, tezgâh aralarında", "Kara'nın sağ kolu. Fabrikanın eski işçisi, tezgâhları ezbere bilir"),
                new SupheliBilgi("İlyas Koru", "Boya", "Saldirgan", "Pompalı tüfek", "Boyahane, havuzların arasında", "Eski boyahane işçisi, paketleme ustabaşı"),
                new SupheliBilgi("Barış Ak", "Bobin", "Korkak", "Tabanca", "Paketleme masası (kazan dairesi girişi)", "Paketçi. İlk bağırışta teslim olur, Kara'dan çok korkar"),
                new SupheliBilgi("Cemal Taş", "Bekçi", "Korkak", "Av tüfeği", "Bekçi kulübesi", "Fabrikanın gerçek eski bekçisi, Kara ona para ödüyor. Kendini hâlâ bekçi sanıyor"),
                new SupheliBilgi("Orhan Er", "Kuru", "Delirmis", "Demir boru", "Evsiz kampının kenarında, varil ateşinin yanında", "Evsiz. Kül karşılığında gözcülük yapıyor. Krizde, saldırgan. Silahı boru: ölümcül güç ancak gerçek tehditte"),
                new SupheliBilgi("Tolga Sezen", "Naylon", "Sinsi", "Tabanca", "Depo kanadı rafları ya da asma kat koridoru", "Kurye şoförü, araçlarla tesisi bağlıyor"),
            },
            siviller = new[]
            {
                new SivilBilgi("Nazmiye Yurt (62)", "Donar", "Evsiz kampının \"annesi\". Battaniyeler arasında oturur, kımıldamaz. Konuşursa Kara'nın ne zaman geldiğini bilir"),
                new SivilBilgi("Mahsun Ateş", "Uyumsuz", "Evsiz, Kül kullanıcısı. Polise küfreder, ellerini kaldırmayı reddeder. Taser ya da sabır"),
                new SivilBilgi("Duygu Er (24)", "Kacar", "Kampta kalan genç kadın, Kuru'nun kızı. Polisi görünce karanlığa koşar"),
                new SivilBilgi("İbrahim Usta (70)", "Saklanir", "Fabrikanın eski dokuma ustası. Burada uyuyor çünkü \"başka bildiği yer yok\". Tezgâhın altına saklanır"),
            },
            deliller = new[]
            {
                new DelilBilgi("Kuzgun'un kara defteri", "Siyah ciltli defter, iki kişilik el yazısı. Bir sayfa: 'Sarnıç — D. — haftalık aklama.' Başka bir sayfa: 'T. — 40 bin — perşembe.'", "Ustabaşı ofisi kasası ya da Kara'nın üstü"),
                new DelilBilgi("Konteyner kodları", "Duvara tutturulmuş liste: 'MLTM' ile başlayan dört konteyner numarası. Yanında: 'Kuşkonmaz — gümrük ayarlanacak.'", "Kazan dairesi panosu"),
                new DelilBilgi("Selvi Ecza kolileri", "Selvi Ecza etiketli boş koliler. Kerpeten'in çaldığı ilk parti buraya geçen hafta gelmiş.", "Kazan dairesi girişi"),
                new DelilBilgi("Arkadan çekilmiş fotoğraf", "Bir telefonda tek fotoğraf: rıhtımda, sırtı dönük, deve tüyü paltolu bir adam. Yanında boynunda polis kimlik kartı askısı olan biri: yüzü bulanık.", "Naylon'un telefonu"),
                new DelilBilgi("Damga kalıpları", "Pirinçten üç damga kalıbı: kuzgun silueti. Her paketin köşesine basılan işaret burada yapılıyor.", "Paketleme masası"),
                new DelilBilgi("Bordro kâğıdı (2019)", "Demirhan Tekstil'in son bordrosu. Listede bir isim kırmızıyla daire içine alınmış: Sami Durak — dokuma. Fabrikanın işçileri şimdi fabrikanın zehrini paketliyor.", "Ustabaşı ofisi"),
            },
            sinematik = "Sisin İçinden\n1. Hava plan, termal: Atmaca'nın termal ekranı: fabrikanın çatısında iki beyaz siluet, kazan dairesinden yükselen ısı, depo kanadında küçük bir ateş.\n2. Dış plan, cadde: Sisin içinden Çelik'in farları yavaşça belirir ve söner. Motor susar. Sadece jeneratörün uzak homurtusu duyulur.\n3. Yakın plan: Fabrika tabelası: \"DEMİRHAN TEKSTİL — 1987\". Kamera aşağı iner, sprey boyalı kuzgun.\n4. İç plan, Çelik: Demir-4 bir IR kimyasal ışık çubuğunu kırar: çıplak gözle hiçbir şey. NVG'den bakan Demir-1 parlak beyaz bir çubuk görür. Kafa sallar.\n5. Kesik tel örgü: Ekip tek sıra hâlinde sisin içine girer. Kasklardaki IR strobe'lar yalnızca NVG'de yanıp söner.\n6. İçeriden, kazan dairesi: Kara masasında, elle çizilmiş fabrika planının üstünde bir kalemi çevirir. Duyar. Ampulü söndürür.\n7. Kesme → bodycam: \"SAHA KAYDI — DEMİR-1 — 03:16\". Yeşil, taneli dünya. Kule: \"Sis sizin tarafınızda.\"",
            basariOzeti = "Demirhan Tekstil'deki Kül tesisi kapatıldı. Binlerce poşet sokağa çıkmadan imha edilecek. Yıldıray Koç ('Kara') gözaltında. Evsiz kampındaki dört kişi barınma merkezine götürüldü; İbrahim Usta giderken tezgâhına son kez dokundu. Kara defterde iki yeni iz var: Eski Çarşı'da 'Sarnıç' adlı bir kulüp ve her perşembe 'T.' adına ödenen bir para. Kuzgun'un kanadı kırıldı ama kafası hâlâ görünmüyor.",
            basarisizlikOzeti = "Fabrika karanlıkta kayıplar verdirdi. Siviller zarar gördü ya da Kara kömür tünelinden kayboldu. Kara defter karışım salonunda kül oldu. Sabah sisi dağıldığında OSB'nin bomboş caddelerinde yine kuryeler vardı. Kuzgun'un bir yuvası daha olduğu kesin.",
            sonrakiIz = "Kara defter: 'Sarnıç — D. — haftalık aklama' ve her perşembe 'T.' adına ödeme.",
        },
        new Gorev
        {
            id = "sarnic", sira = 5, zorluk = 5,
            kodAdi = "SESSİZ PİST", baslik = "Sarnıç Kulüp",
            yer = "Eski Çarşı, Bakırcılar Hanı'nın altındaki tarihi sarnıca kurulmuş gece kulübü \"Sarnıç\": han avlusu girişi, taş merdiven, dans pisti (sütunlu sarnıç salonu), bar, DJ kabini, VIP locaları, muhasebe ofisi, personel koridoru, mutfak, depo, sarnıcın dibindeki eski su kanalı",
            saat = "01:30", saatHava = "01:30, yağmur. Han avlusunda taş zemin ıslak, kulüp içinde nemli ve sıcak",
            hava = Gorev.Hava.Yagmur, gece = true, elektrikKesik = true,
            isik = "Başta kulüp ışıkları açık: strobe, lazer, sahne ışıkları, bar neonları. Baskın anında Kule bölge trafosunu keser: 90 saniye tam karanlık, sonra jeneratör yalnızca acil lambaları ve barın neonunu geri getirir. Elektrik kesik görev",
            supheliAralik = new Vector2Int(6, 8), sivilAralik = new Vector2Int(8, 14),
            haritaAnahtari = "SarnicKulup",
            istihbarat = "Demir ekibi, Kule. Eski Çarşı, Sarnıç kulübü. İçeride kalabalık var, yaklaşık dört yüz kişi. Hedef VIP locasındaki toplantı: Nalan Ertürk, lakabı Defne, ve Kuzgun'un adamları. Altı ile sekiz arası silahlı şüpheli, korumalar kalabalığın arasına karışabilir. Girişte bölge trafosunu keseceğiz. Doksan saniye tam karanlık, sonra jeneratör acil lambaları açar. O doksan saniye sizin. Kalabalık ana merdivenden boşalacak, siz personel girişinden ineceksiniz. Kalabalığa ateş yok. Defne'yi ve telefonunu sağ istiyoruz. Yeşil ışık. Kule, tamam.",
            arkaPlan = "Kara defterdeki satır şuydu: \"Sarnıç — D. — haftalık aklama.\" Sarnıç, Eski Çarşı'nın en gözde gece kulübü. Bin beş yüz yıllık bir su sarnıcının sütunları arasında dans ediliyor. Kulübün işletmecisi resmî kayıtlarda bir yatırım şirketi, ama kasayı yöneten kişi Nalan Ertürk, takma adı \"Defne\". Eski bir banka şube müdürü. Kuzgun'un bütün nakdi, her cuma gecesi kulübün kasa makinelerinden geçerek \"bilet ve içki geliri\" olarak temize çıkıyor.\n\nNarkotik'in dinlemelerine göre bu cuma kulübün VIP locasında olağan dışı bir toplantı var. Kuzgun, Demirhan'daki kaybın ardından kalan nakdi toplayıp limana yatıracak. Defne ve Kuzgun'un iki mahalle sorumlusu masada olacak. Kâhya'nın kendisinin de gelebileceği söyleniyor.\n\nSorun şu: kulüpte dört yüz kişi var. Baskın planı riskli ve basit. Kule bölge trafosunu keserek kulübü karartacak. Panik içindeki kalabalık ana merdivenden boşalırken Demir ekibi personel girişinden VIP'e inecek. Jeneratör 90 saniyede devreye giriyor. Bu 90 saniye sadece gece görüşüne ait. Bir ayrıntı daha var: sarnıcın en dibinde paslı bir demir kapı ve üstünde bir levha: \"D.K.Ş. BAKIM — GİRİLMEZ.\" Kimse ne işe yaradığını bilmiyor.",
            hedefler = new[]
            {
                "Zorunlu: Bütün şüphelileri gözaltına al ya da etkisiz hâle getir.",
                "Zorunlu: Kulüpte kalan sivilleri güvenceye al ve tahliye et.",
                "Zorunlu: Nalan Ertürk'ü (\"Defne\") canlı gözaltına al.",
                "Ek: Defne'nin şifreli telefonunu kilidi açıkken ele geçir.",
                "Ek: Kasa ofisindeki nakit ve muhasebe kayıtlarını güvenceye al.",
                "Ek: Karanlık süresi (90 sn) içinde VIP'e ulaş.",
                "Ek: Sarnıç dibindeki demir kapıyı incele ve rapor et.",
            },
            supheliler = new[]
            {
                new SupheliBilgi("Nalan Ertürk", "Defne", "Korkak", "Küçük tabanca (çantada)", "VIP locası ya da muhasebe ofisi (kasa açıkken)", "47 yaşında, eski banka şube müdürü. Kuzgun'un kasası. Karanlıkta telefonunu silmeye çalışır"),
                new SupheliBilgi("Rüstem Kaya", "Kapıcı", "Saldirgan", "Tabanca", "VIP girişi", "Kulübün güvenlik şefi, iki metre boyunda. VIP'e giden koridoru tutar"),
                new SupheliBilgi("Engin Sarp", "Selam", "Profesyonel", "Hafif makineli", "VIP locası, Defne'nin arkasında", "Kuzgun'un kuzey mahalleleri sorumlusu. Toplantının en tehlikeli adamı"),
                new SupheliBilgi("Volkan Dere", "Kanat", "Sinsi", "Tabanca", "Kalabalığın arasında, dans pistinde", "Kuzgun'un güney sorumlusu. Kalabalıkla birlikte kaçmaya çalışır, köşede ateş eder"),
                new SupheliBilgi("Cenk Oral", "DJ", "Delirmis", "Kırık şişe", "DJ kabini", "Kulübün DJ'i, Kül'ün kulüp içi satıcısı. Kendi malını kullanmış, ışıklar sönünce çıldırır"),
                new SupheliBilgi("Kadir Ulu", "Barmen", "Korkak", "Pompalı (bar altında)", "Bar tezgâhı", "Barmen. Bar altındaki pompalıya uzanır ama bağırışla bırakır"),
                new SupheliBilgi("Selçuk Tan", "Kurye", "Saldirgan", "Tabanca", "Personel koridoru ya da mutfak", "Nakit çantalarını taşıyan adam. Çantaları bırakmamak için ateş eder"),
                new SupheliBilgi("Hasan Er", "Fener", "Sinsi", "Tabanca + fener", "Sarnıç dibi, su kanalı", "Gözcü. Karanlıkta fener yakar, sarnıç dibinde bekler"),
            },
            siviller = new[]
            {
                new SivilBilgi("Kulüp müşterileri (6–10 kişi)", "Donar", "Karanlıkta panikleyen kalabalığın içeride kalanları. Bazıları koşar, bazıları donar"),
                new SivilBilgi("Buse Aydın", "Saklanir", "Garson. Mutfaktaki soğuk depoya kilitlenmiş"),
                new SivilBilgi("Can Yurt", "Uyumsuz", "Sarhoş bir müşteri. Telefonla video çeker, ellerini kaldırmaz, polise laf atar"),
                new SivilBilgi("Melis Karaca", "Donar", "VIP'teki bir hostes. Defne'nin yanında, ne olduğunu anlamadan kalakalmış"),
                new SivilBilgi("Sinan Bilgin", "Kacar", "Kulübün muhasebe stajyeri. Ofisten kayıt defteriyle kaçmaya çalışır (elinde delil)"),
            },
            deliller = new[]
            {
                new DelilBilgi("Defne'nin telefonu", "Şifreli telefon, kilidi açık. Rehberde tek bir kayıt 'Kâhya' diye kaydedilmiş: Haldun Erkmen, Kıyıboyu Lojistik. Son mesaj: 'Perşembe her şey limanda. Gümrükçü hazır.'", "Defne'nin elinde (silinmeden önce)"),
                new DelilBilgi("Aile fotoğrafları", "Zarfta üç fotoğraf: bir kadın ve küçük bir kız, bir okul kapısında. Arkasında: 'L. Aydın — gümrük. Aile Çakırlı'da.'", "VIP masası, Selam'ın ceketi"),
                new DelilBilgi("Kasa defteri", "Dört yıllık 'bilet geliri'. Her perşembe aynı tutarda bir çıkış: 'T. — danışmanlık.'", "Muhasebe ofisi kasası"),
                new DelilBilgi("Nakit çantaları", "Üç spor çanta, bantlanmış desteler. Bantların üstünde kuzgun damgası.", "Personel koridoru, Kurye'nin yanında"),
                new DelilBilgi("Sarnıç kapısı levhası", "Paslı demir kapı, yeni değiştirilmiş kilit. Levha: 'D.K.Ş. BAKIM — GİRİLMEZ.' Kilidin etrafında taze yağ izi. Biri burayı yakın zamanda kullanmış.", "Sarnıç dibi, su kanalı"),
                new DelilBilgi("Kulüp güvenlik kaydı", "Geçen cumanın kaydı: VIP'e bir adam giriyor, deve tüyü palto, yüzü kameraya dönük değil. Arkasındaki koruma ona 'Haldun Bey' diye sesleniyor.", "Güvenlik odası"),
            },
            sinematik = "Karartma\n1. Geniş plan, yağmurlu han avlusu: Neon \"SARNIÇ\" tabelası yağmurda titriyor. Kapıda kuyruk, bas ritmi taşların içinden duyuluyor.\n2. İç plan, sarnıç: Dans pisti, lazerler sütunların arasında. Kamera kalabalığın üstünden VIP'e kayar. Defne bir kadeh kaldırır, karşısında Selam nakit destelerini sayıyor.\n3. Arka sokak: Ekip minibüsü (swat_minibus) yağmurda bekliyor. Demir-1 saatine bakar.\n4. Yakın plan, trafo: Bir eldiven trafo panosunun kolunu kavrar. Kule: \"Karartma, üç, iki, bir...\"\n5. Siyah ekran: Müzik bir anda kesilir. Bir saniye sessizlik, sonra yüzlerce çığlık.\n6. NVG görüntüsü (bodycam'e geçiş): Yeşil dünya. Mutfak kapısı açılır. \"SAHA KAYDI — DEMİR-1 — 01:31\". Demir-2: \"Saat başladı. Doksan.\"",
            basariOzeti = "Sarnıç'taki toplantı dağıtıldı, Nalan Ertürk ('Defne') gözaltında. Telefonundaki tek bir kayıt, kampanyanın en büyük sırrını açtı: Kâhya, Kıyıboyu Lojistik'in sahibi Haldun Erkmen. Ama zarftaki fotoğraflar daha acil: bir gümrük memurunun karısı ve kızı Çakırlı'da rehin tutuluyor. Perşembeye üç gün var. Ve sarnıcın dibindeki o demir kapı... kilidi neden bu kadar yeni?",
            basarisizlikOzeti = "Karanlıkta işler kontrolden çıktı. Kalabalıktan yaralananlar var ya da kural dışı güç kullanıldı. Defne'nin telefonu silindi, toplantıdakilerin bir kısmı kalabalıkla birlikte yağmura karıştı. Sabah gazetelerinin manşeti: 'Polis tarihi sarnıçta panik yarattı.' Kâhya, adının hâlâ kimsenin dilinde olmadığından emin.",
            sonrakiIz = "Kâhya = Haldun Erkmen. Gümrük memurunun ailesi Çakırlı'da rehin.",
        },
        new Gorev
        {
            id = "cakirli", sira = 6, zorluk = 6,
            kodAdi = "KARA YEL", baslik = "Çakırlı Çiftliği",
            yer = "Çakırlı köyü dışında, tepede yalnız bir çiftlik: iki katlı taş ev (zemin: hol, oturma odası, mutfak, kiler, banyo; üst kat: 3 yatak odası, çatı arası), ahır, samanlık, tütün kurutma çardağı, jeneratör kulübesi, köpek kulübesi, toprak yol, dere ve ceviz bahçesi",
            saat = "00:40", saatHava = "00:40, fırtına: sağanak yağmur, şiddetli rüzgâr (lodos), aralıklı şimşek",
            hava = Gorev.Hava.Yagmur, gece = true, elektrikKesik = true,
            isik = "Elektrik kesik: fırtına köy hattını koparmış. Jeneratör sadece mutfakta tek bir ampulü ve rehin tutucuların ısıtıcısını besliyor. Gerisi karanlık. Şimşek çaktıkça her şey bir saniye beyaza boğulur",
            supheliAralik = new Vector2Int(5, 7), sivilAralik = new Vector2Int(3, 4),
            haritaAnahtari = "CakirliCiftlik",
            istihbarat = "Demir ekibi, Kule. Çakırlı, tepedeki çiftlik. Üç rehine: Aslı Aydın, kızı Zeynep, on iki yaşında, ve Aslı'nın babası Hüsnü Bey. Beş ile yedi arası silahlı rehin tutucu, kiralık ekip, disiplinli. Elebaşı Cengiz Uysal, lakabı Tilki. Talimatları polis görürlerse rehineleri öldürmek. Bu yüzden sessiz gireceksiniz. Fırtına sizin tarafınızda: rüzgâr sesinizi örter, Atmaca uzakta bekleyecek. Elektrik yok, sadece mutfakta jeneratör ampulü var. Rehinelerin üst katta ya da mutfakta olduğunu düşünüyoruz. Köpek var, bahçede. Önce rehineler. Yeşil ışık. Kule, tamam.",
            arkaPlan = "Gümrük muayene memuru Levent Aydın, on dört yıldır Kuşkonmaz Limanı'nda konteyner açıyor. Hiç rüşvet almadı ve almayacağını herkes biliyor. Kuzgun da biliyordu. Bu yüzden ona para teklif etmediler. On gün önce karısı Aslı ve on iki yaşındaki kızı Zeynep, Çakırlı'daki aile çiftliğinde Aslı'nın babasıyla hafta sonu geçirirken ortadan kayboldu. Levent'e tek bir fotoğraf geldi: karısı ve kızı, bir mutfak masasında, elleri bağlı. Altında şu yazıyordu: \"Perşembe sabahı dört konteyneri açmayacaksın. Polise gidersen ikisini birden bir daha göremezsin.\"\n\nLevent polise gitmedi. Sarnıç'tan çıkan zarftaki fotoğraflar olmasa kimse bilmeyecekti. Narkotik'ten değil, doğrudan Kule'den gelen bir talimatla, sadece Demir ekibinin bildiği bir operasyon planlandı. (Kule artık Narkotik'e güvenmiyor. Lale'deki o mesaj kimseye unutturulmadı.)\n\nRehin tutucular Kuzgun'un adamı değil, kiralık bir ekip. Başlarında Cengiz Uysal, takma adı \"Tilki\" var: eski özel güvenlik şefi, sabırlı ve disiplinli. Talimatları açık: polis gelirse rehineler \"ortadan kalkacak\". Ekibin tek avantajı fırtına. Rüzgâr ve yağmur ayak seslerini, şimşek ise helikopterin sesini örtüyor. Atmaca bu gece 2 kilometreden fazla yaklaşamayacak. Yaklaşma toprak yoldan, yürüyerek yapılacak.",
            hedefler = new[]
            {
                "Zorunlu: Üç rehineyi de canlı kurtar.",
                "Zorunlu: Bütün rehin tutucuları gözaltına al ya da etkisiz hâle getir.",
                "Zorunlu: Cengiz Uysal'ı (\"Tilki\") gözaltına al.",
                "Ek: Alarm verilmeden rehinelere ulaş.",
                "Ek: Rehin tutucuların uydu telefonunu güvenceye al.",
                "Ek: Köpeği yaralamadan etkisiz bırak (yem ya da yaklaşma yönü).",
                "Ek: Jeneratörü durdurmadan, ışığı rehin tutuculara karşı kullan.",
            },
            supheliler = new[]
            {
                new SupheliBilgi("Cengiz Uysal", "Tilki", "Profesyonel", "Tüfek (susturuculu) + tabanca", "Mutfak (rehinelerin başında) ya da üst kat merdiven başı", "49 yaşında, eski özel güvenlik şefi, kiralık. Disiplinli, sabırlı. Alarmda rehineyi kalkan yapar"),
                new SupheliBilgi("Serhat Bulut", "Nöbet", "Sinsi", "Tüfek", "Samanlık çatı penceresi", "Yolu gözleyen nöbetçi. Fırtınada görüşü kötü ama yerinden çıkmaz"),
                new SupheliBilgi("Uğur Kalkan", "Çoban", "Saldirgan", "Pompalı tüfek", "Ahır, ya da köpeğin yanında devriye", "Köyden tanıdık. Çiftliği iyi bilir. Köpeği o besliyor"),
                new SupheliBilgi("Recep Yıldız", "Isıtıcı", "Korkak", "Tabanca", "Oturma odası, sobanın başında", "Ekibin en genci, ilk işi. Pişman. Bağırılırsa silahı bırakır"),
                new SupheliBilgi("Zafer Tan", "Çatlak", "Delirmis", "Av tüfeği", "Çatı arası, ya da Zeynep'in kapısının önü", "On gündür uyumamış, Kül kullanıyor. Alarmı tetikleyip rehinelere yönelebilecek tek kişi"),
                new SupheliBilgi("Kemal Dede", "Jeneratör", "Korkak", "Tabanca", "Jeneratör kulübesi", "Jeneratörü çalışır tutan adam. Kulübenin sesi yüzünden dışarıyı duymaz"),
                new SupheliBilgi("Erdal Kara", "Yol", "Sinsi", "Tüfek", "Tütün kurutma çardağı ya da toprak yol üstündeki kamyonet", "Kaçış aracının şoförü"),
            },
            siviller = new[]
            {
                new SivilBilgi("Aslı Aydın", "Rehine", "Levent'in eşi. Mutfak masasında, eli bileğinden sandalyeye bağlı. Sakin kalmaya çalışıyor, Zeynep için"),
                new SivilBilgi("Zeynep Aydın (12)", "Rehine", "Üst katta, eski çocuk odasında, kapı dışarıdan kilitli. Pencereden fırtınayı izliyor. Bulunursa \"Annem nerede?\" diye sorar"),
                new SivilBilgi("Hüsnü Ergin (74)", "Uyumsuz", "Aslı'nın babası, çiftliğin sahibi. Kilerde bağlı, dövülmüş. Kurtarılınca polise de bağırır, tüfeğini ister, kızına gitmek için emirleri dinlemez"),
                new SivilBilgi("Fadime Teyze (komşu)", "Kacar", "Fırtınada kaçan ineği aramaya gelmiş, çiftliğin yakınında yakalanmış. Ahırda bağlı. Serbest kalınca koşar"),
            },
            deliller = new[]
            {
                new DelilBilgi("Uydu telefonu", "Tilki'nin uydu telefonu. Son mesaj: 'Meltem Yıldızı perşembe 05.30. Depo 7. Konteynerler açılmadan çıkacak. Sonra aileyi bırakın ya da... sizin işiniz.'", "Tilki'nin üstü ya da mutfak masası"),
                new DelilBilgi("Levent'e gönderilen fotoğraf", "Fotoğrafın aslı, polaroid. Arkasında kurşun kalemle bir telefon numarası, Sarnıç'ın VIP hattı.", "Mutfak, buzdolabı üstü"),
                new DelilBilgi("Kiralık ekip sözleşmesi", "Peçeteye yazılmış not: 'Yarısı şimdi, yarısı perşembeden sonra. K.L. hesabından.' Kıyıboyu Lojistik.", "Oturma odası, Isıtıcı'nın cebi"),
                new DelilBilgi("Zeynep'in günlüğü", "Okul defteri. Son sayfa: 'Bugün onuncu gün. Uzun boylu olan bana çikolata getirdi. Babam gelecek. Babam gümrükçü, hiç korkmaz.'", "Zeynep'in odası"),
                new DelilBilgi("Silah çantası", "Uzun bir çanta. İçinde susturucu, gece görüşü monoküleri ve Kuşkonmaz Limanı'nın elle çizilmiş haritası: Depo 7 daire içinde.", "Ahır, saman balyalarının arkası"),
            },
            sinematik = "Lodos\n1. Geniş plan, gece: Şimşek çakar. Bir saniyeliğine tepedeki çiftlik evi beyaza boğulur, sonra yeniden karanlık. Rüzgârın uğultusu.\n2. İç plan, Çelik (toprak yolun dibinde): Yağmur zırh camında akıyor. Kule: \"Atmaca iki kilometrede bekliyor, yaklaşamaz.\" Demir-1 başını sallar.\n3. İç plan, mutfak: Sallanan ampulün altında Aslı, bağlı. Tilki karşısında oturmuş, bir ekmek dilimini ona uzatıyor. Aslı başını çevirir.\n4. Yakın plan, Demir-5: \"IR'ları kapatın. Adamın gözü var.\" Kask strobe'ları birer birer söner.\n5. Dış plan: Ekip dere yatağından yukarı yürür, su dizlerine kadar. Bir şimşek: bir saniyeliğine tepedeki samanlık penceresinde bir siluet. Herkes donar. Karanlık.\n6. Üst kat penceresi: Zeynep cama yazdığı \"BABA\"nın arkasından karanlığa bakıyor, bir şey görmüyor.\n7. Kesme → bodycam: \"SAHA KAYDI — DEMİR-1 — 00:41\". Gök gürler. Demir-2 fısıldar: \"Gürültü bizim.\"",
            basariOzeti = "Çakırlı'daki çiftlik evinden üç rehine sağ salim çıkarıldı. Zeynep, Atmaca'nın kabininde babasıyla telefonda konuştu. Levent Aydın on gündür ilk kez ağladı ve sonra her şeyi anlattı. Tilki'nin uydu telefonundaki mesaj net: 'Meltem Yıldızı', perşembe sabahı 05.30, Kuşkonmaz Limanı, Depo 7. Bu kez Kuzgun limanda yalnız olmayacak.",
            basarisizlikOzeti = "Fırtınanın içinde baskın ters gitti. Rehinelerden biri kurtarılamadı ya da alarm erken verildi ve rehin tutucular kaçtı. Levent Aydın perşembe sabahı işe gitmedi. Dört konteyner açılmadan limandan çıktı. Kuzgun, şantajın işe yaradığını öğrendi.",
            sonrakiIz = "'Meltem Yıldızı', perşembe 05.30, Kuşkonmaz Limanı, Depo 7.",
        },
        new Gorev
        {
            id = "liman", sira = 7, zorluk = 7,
            kodAdi = "SİSLİ RIHTIM", baslik = "Kuşkonmaz Depo 7",
            yer = "Kuşkonmaz Limanı, eski antrepolar bölgesi, Depo 7: rıhtım, konteyner istif sahası, Depo 7 ana salonu (raflar, forkliftler), soğuk hava bölmesi, asma kat vardiya ofisi, rıhtım vinci, \"Meltem Yıldızı\" adlı küçük kargo gemisinin güvertesi, gümrük kulübesi",
            saat = "05:35", saatHava = "05:35, şafaktan önce, yoğun deniz sisi. Gökyüzü koyu mavi, gün henüz doğmadı",
            hava = Gorev.Hava.Sis, gece = false, elektrikKesik = false,
            isik = "Liman projektörleri sisin içinde dev ışık topları gibi. Rıhtım sodyum lambaları. Depo içi karanlık, sadece forklift farları ve asma kat ofisinin floresanı. Elektrik var",
            supheliAralik = new Vector2Int(8, 11), sivilAralik = new Vector2Int(2, 3),
            haritaAnahtari = "KuskonmazDepo7",
            istihbarat = "Demir ekibi, Kule. Kuşkonmaz Limanı, Depo 7. Meltem Yıldızı yanaştı, dört konteyner indiriliyor. Sekiz ile on bir arası silahlı şüpheli: zırhlı, telsizli, profesyonel. Güvenlik şefi Bora Kaplan, lakabı Sessiz. Kâhya, Haldun Erkmen, yolda. Gelirse canlı istiyoruz. Rıhtımda sis var, projektörler sisin içinde göz kamaştırıyor: gece görüşünü dışarıda dikkatli kullanın, depo içi karanlık. Gemide mürettebat var, sivil kabul edin. Gümrük memuru Levent Aydın kulübesinde, bizimle. Şahin vinçte konumda. Yeşil ışık. Kule, tamam.",
            arkaPlan = "Perşembe sabahı. Kıyıboyu Lojistik'in kiraladığı \"Meltem Yıldızı\" adlı küçük kargo gemisi, sisin içinden Kuşkonmaz Limanı'nın eski antrepo rıhtımına yanaştı. Gemide dört konteyner var: MLTM ile başlayan, Demirhan'daki listede ve Tilki'nin telefonunda geçen numaralar. İçlerinde Kül'ün bir yıllık ham maddesi ve Kuzgun'un kaybettiği adamların yerine gelecek yeni ekipler için silahlar bulunuyor.\n\nLevent Aydın, Kule'nin talimatıyla her zamanki gibi vardiyasına geldi ve konteynerleri \"açmadı\". Kuzgun her şeyin plana göre gittiğine inanıyor. Depo 7'yi tutan kişi Kâhya'nın güvenlik şefi Bora Kaplan, takma adı \"Sessiz\". Eski bir profesyonel, adamları da öyle. Disiplinli, zırhlı, telsizli. Depo içinde forkliftler konteynerleri boşaltmak için hazır bekliyor.\n\nVe en önemlisi: Kâhya bizzat geliyor. Kuzgun'un son aylardaki kayıplarından sonra Haldun Erkmen sevkiyatı kendi gözüyle görmek istiyor. Narkotik'in hiçbir şeyden haberi yok. Kule, operasyonu sadece Demir ekibi, Atmaca ve Şahin keskin nişancı ekibiyle planladı. Ama Kâhya'nın siyah sedanı limanın kapısına yaklaştığında bir telefon çalacak. Ve sedan geri dönecek. Birileri yine konuşmuş. Ekibe kalan, Kâhya'nın bıraktığı her şeyi yakalamak: adamlarını, silahları ve Kâhya'nın aceleyle unuttuğu bir anahtarı.",
            hedefler = new[]
            {
                "Zorunlu: Bütün şüphelileri gözaltına al ya da etkisiz hâle getir.",
                "Zorunlu: Dört konteyneri ve içindekileri güvenceye al.",
                "Zorunlu: Gemi mürettebatını ve Levent Aydın'ı güvenceye al.",
                "Ek: Bora Kaplan'ı (\"Sessiz\") canlı gözaltına al.",
                "Ek: Vardiya ofisindeki sevkiyat kayıtlarını bul.",
                "Ek: Kâhya'nın sedanında unutulan kartlı anahtarı bul.",
                "Ek: Geminin kaçmasını engelle (köprü üstündeki kaptanı gözaltına al).",
            },
            supheliler = new[]
            {
                new SupheliBilgi("Bora Kaplan", "Sessiz", "Profesyonel", "Tüfek (zırhlı, kasklı)", "Asma kat vardiya ofisi ya da depo ana kapısı", "46 yaşında, Kâhya'nın güvenlik şefi. Telsizle adamlarını yönetir, kuşatır, geri çekilip yeniden kurar. Telsizi dinlenebilir"),
                new SupheliBilgi("Taylan Öz", "Vinç", "Sinsi", "Dürbünlü tüfek", "Konteyner istifinin üstü ya da rıhtım vinci kabini", "Gözcü ve keskin nişancı. Şahin ekibiyle karşı karşıya"),
                new SupheliBilgi("Emre Kuru", "Palet", "Profesyonel", "Tüfek", "Depo ana salonu, forklift arkası", "Sessiz'in sağ kolu"),
                new SupheliBilgi("Gökay Dal", "Halat", "Saldirgan", "Pompalı", "Geminin güvertesi", "Geminin güvenliği"),
                new SupheliBilgi("Kaptan Ruslan", "Kaptan", "Korkak", "Tabanca", "Gemi köprüsü", "Yabancı bayraklı geminin kaptanı. Kaçmak için motoru çalıştırmaya çalışır. Bağırılırsa teslim olur"),
                new SupheliBilgi("Adem Şen", "Forklift", "Korkak", "Tabanca", "Forklift kabini", "Depo işçisi, Kuzgun'a çalışıyor. Forkliftle kaçmaya çalışabilir"),
                new SupheliBilgi("Ozan Yel", "Konteyner", "Saldirgan", "Hafif makineli", "Konteyner istif sahasının arası", "İstif sahası devriyesi"),
                new SupheliBilgi("İlker Tunç", "Soğuk", "Sinsi", "Tabanca", "Soğuk hava bölmesi", "Soğuk bölmede bekleyen pusu"),
                new SupheliBilgi("Burhan Ay", "Kapı", "Profesyonel", "Tüfek", "Depo arka kapısı (rıhtım tarafı)", "Eski asker, Sessiz'in adamı"),
                new SupheliBilgi("Selim Gök", "Telefon", "Delirmis", "Bıçak", "Sedanın yanında (Kâhya'nın şoförü). Panikte depo içine koşar", "Kâhya'nın şoförü. Patronu onu bırakıp kaçınca çıldırır"),
                new SupheliBilgi("Murat Talay", "Kayıt", "Korkak", "Tabanca", "Vardiya ofisi, kayıtları yakarken", "Kıyıboyu Lojistik'in sevkiyat sorumlusu"),
            },
            siviller = new[]
            {
                new SivilBilgi("Levent Aydın", "Donar", "Gümrük memuru. Kulübesinde, ateş başlayınca masanın altına girer ve donar. Gözaltına alınmaz, korunur"),
                new SivilBilgi("Mürettebattan Dimitri", "Kacar", "Geminin aşçısı, Kuzgun'dan habersiz. Ateş açılınca güvertede koşar"),
                new SivilBilgi("Mürettebattan Ahmet", "Saklanir", "Güverte tayfası, makine dairesine saklanır"),
            },
            deliller = new[]
            {
                new DelilBilgi("Kâhya'nın kartlı anahtarı", "Sedanın torpidosunda unutulmuş bir kartlı anahtar. Üzerinde: 'D.K.Ş. — Hat-2 — B kapısı.' Derinkale Kent Şirketi'nin yarım kalmış metro hattı. Sarnıç'taki demir kapıyla aynı harfler.", "Kâhya'nın terk edilmiş sedanı (liman kapısı)"),
                new DelilBilgi("Arama kaydı", "Şoförün telefonu. 05.31'de gelen bir arama: arayan kayıtlı 'T. Er'. Konuşma 11 saniye sürmüş. Bir dakika sonra sedan geri dönmüş.", "Telefon'un üstü"),
                new DelilBilgi("Sevkiyat kayıtları", "Kıyıboyu Lojistik antetli belgeler: son iki yılda 14 sevkiyat, hepsi 'tarım makinesi yedek parçası'.", "Vardiya ofisi (Kayıt yakarken ulaşılırsa tam)"),
                new DelilBilgi("Konteyner içeriği", "Konteynerlerde yüzlerce bidon ham madde ve tahta sandıklarda tüfekler. Her sandığın üstünde kuzgun damgası.", "Depo ana salonu"),
                new DelilBilgi("Sessiz'in telsizi", "Telsiz kanalı açık. Biri cızırtıyla konuşuyor: '...tünel hazır. Kâhya B kapısında. Kimse takip etmesin.'", "Sessiz'in üstü"),
                new DelilBilgi("Gemi seyir defteri", "Meltem Yıldızı'nın seyir defteri: son altı ayda üç kez aynı rotada ve her seferinde Kuşkonmaz'a gece varış.", "Gemi köprüsü"),
            },
            sinematik = "Gelmeyen Adam\n1. Geniş plan, liman: Şafak öncesi mavi saat. Sisin içinden Meltem Yıldızı'nın silueti, düdüğü uzun ve kalın.\n2. İç plan, siyah sedan: Arka koltukta deve tüyü paltolu bir adamın yalnızca elleri: tespih çeken, yüzük takan eller. Telefon titrer. Ekranda: \"T. Er\". Adam açar, dinler, tek kelime söylemez. Kapatır. \"Dön.\" Sedan durur.\n3. Dış plan, liman kapısı: Sedan kapının önünde durur. Şoför telaşla iner, arka kapıyı açar. Paltolu adam başka bir araca, karanlıkta bekleyen bir motosikletin arkasına binip kaybolur. Şoför kalakalır.\n4. Hava plan, Atmaca: Kabinde Demir-1 ve ekip, kapılar açık, ayakları boşlukta. Telsizde Kule: \"Kâhya döndü. Birisi onu aradı. Tekrar ediyorum, Kâhya döndü.\"\n5. Yakın plan, Demir-1: Bir saniyelik sessizlik. Sonra: \"Biz devam ediyoruz.\"\n6. Depo çatısı: Helikopter alçalır, halatlar düşer. Ekip sisin içine iner.\n7. Kesme → bodycam: \"SAHA KAYDI — DEMİR-1 — 05:36\". Çatı kapağının altından depo karanlık. Kule: \"Ne bıraktıysa topla.\"",
            basariOzeti = "Kuşkonmaz Limanı'ndaki sevkiyat ele geçirildi: dört konteyner, yüzlerce bidon ham madde, onlarca tüfek. Bora Kaplan ('Sessiz') ve ekibi gözaltında. Levent Aydın o sabah kızıyla kahvaltı yaptı. Ama Kâhya'yı biri uyardı ve şoförünün telefonundaki isim artık kimsenin görmezden gelemeyeceği bir isim: Komiser Tayfun Er, Narkotik. Sedanın torpidosundaki kartlı anahtarın gösterdiği yer ise tek: Eski Çarşı'nın altında, yarım kalmış metro hattı. Hat-2, B kapısı.",
            basarisizlikOzeti = "Sis ve kurşunlar arasında liman kaybedildi. Gemi kaçtı, konteynerler açılamadı ya da kayıplar ağırdı. Sedanın içindeki anahtar sisin içinde kayboldu. Kâhya sessizliğe gömüldü. Narkotik'teki bir komiser o gün ilk kez rahat bir nefes aldı.",
            sonrakiIz = "Kartlı anahtar: D.K.Ş. Hat-2, B kapısı. Arama kaydı: Komiser Tayfun Er.",
        },
        new Gorev
        {
            id = "hat2", sira = 8, zorluk = 8,
            kodAdi = "SON DURAK", baslik = "Hat-2 Bakım Tüneli",
            yer = "Eski Çarşı'nın altı, Derinkale Kent Şirketi'nin (D.K.Ş.) 2016'da yarım bırakılmış Hat-2 metro hattı: B kapısı (yer üstü havalandırma binası), yangın merdiveni kuyusu, servis tüneli, yarım kalmış \"Bakırcılar\" istasyonu (peron, gişe holü, teknik odalar), ana ray tüneli, makas bölgesi, Kâhya'nın sığınağı (eski trafo merkezi), sarnıca açılan bağlantı kanalı",
            saat = "03:00", saatHava = "03:00. Dışarıda açık ve ayaz, yeraltında 12 °C, nemli. Hava fark etmez",
            hava = Gorev.Hava.Acik, gece = true, elektrikKesik = true,
            isik = "Elektrik tamamen kesik: tünel enerjisi hiç bağlanmamış. Sadece Kâhya'nın sığınağındaki jeneratör, birkaç akülü inşaat lambası ve sarı uyarı flaşörleri. Geri kalan her şey zifiri karanlık. Kampanyanın en karanlık haritası",
            supheliAralik = new Vector2Int(7, 10), sivilAralik = new Vector2Int(3, 5),
            haritaAnahtari = "Hat2Tuneli",
            istihbarat = "Demir ekibi, Kule. Son durak. Eski Çarşı, Hat-2 bakım tüneli, B kapısı. Haldun Erkmen, yani Kâhya, eski trafo merkezinde. Yanında yedi ile on arası silahlı adam ve Komiser Tayfun Er. Tekrar ediyorum, Tayfun Er şüpheli, polis kimliği taşıyor, silahlı, eğitimli. İçeride rehine var: kaçırılmış bir kimyager, Dr. Nesrin Kalaycı, ve iki D.K.Ş. bakım işçisi. Tünelde hiç elektrik yok, baştan sona gece görüşü. Kâhya kayıtları yakmaya başlarsa elimizde hiçbir şey kalmaz. Sarnıca açılan kanalı Şahin tutuyor. Kâhya'yı canlı istiyoruz. Bu iş burada bitiyor. Yeşil ışık. Kule, tamam.",
            arkaPlan = "Derinkale'nin ikinci metro hattı 2016'da büyük bir törenle başladı ve on sekiz ay sonra bütçe skandalıyla durdu. Eski Çarşı'nın altında kazılmış iki kilometrelik tünel, yarım kalmış bir istasyon ve bir trafo merkezi o günden beri mühürlü. Hattın inşaat ihalesini lojistik tarafında Kıyıboyu Lojistik almıştı. Haldun Erkmen tünelin her köşesini ezbere biliyor. Projeyi durduran skandalın arkasında da onun olduğu fısıldanıyor.\n\nKâhya, liman sabahından beri burada. Eski trafo merkezini kendine bir sığınağa çevirmiş. İçinde jeneratörler, aylarca yetecek erzak, Kuzgun'un bütün dijital kayıtlarının tutulduğu bir sunucu dolabı ve son bir küçük Kül laboratuvarı var. Yanında son sadık adamları ve Komiser Tayfun Er bulunuyor. Tayfun Er liman sabahından sonra işe gelmedi, telefonu kapalı. Planları açık: kayıtları yakmak, Kül'ün formülünü bilen tek kişiyi yanlarına almak ve sarnıca açılan eski kanaldan Sarnıç kulübüne, oradan da Eski Çarşı'nın kalabalığına karışmak.\n\nFormülü bilen kişi Dr. Nesrin Kalaycı. İki yıl önce kaybolan bir üniversite kimya hocası. Kül'ü icat eden o değil. Kâhya onu kaçırdı ve aylardır burada çalıştırıyor. Sabahleyin ise tünelde tadilat yapan iki D.K.Ş. gece bakım işçisi yanlış zamanda yanlış kapıyı açtı. Şimdi onlar da rehine. Kule, Demir ekibine son kez yeşil ışık veriyor. Bu sefer kimseye haber verilmedi. Telsiz kanalı bile yeni.",
            hedefler = new[]
            {
                "Zorunlu: Haldun Erkmen'i (\"Kâhya\") canlı gözaltına al.",
                "Zorunlu: Bütün rehineleri canlı kurtar.",
                "Zorunlu: Bütün şüphelileri gözaltına al ya da etkisiz hâle getir.",
                "Ek: Tayfun Er'i canlı gözaltına al.",
                "Ek: Sunucu dolabını yanmadan güvenceye al (zamanlayıcı).",
                "Ek: Kâhya'nın kara kaplı ana defterini bul.",
                "Ek: Sarnıç kanalından kaçışı engelle.",
            },
            supheliler = new[]
            {
                new SupheliBilgi("Haldun Erkmen", "Kâhya", "Korkak", "Tabanca (gümüş kabzalı)", "Trafo merkezi sığınağı (masasında) ya da sarnıç kanalına doğru kaçarken", "58 yaşında. Kıyıboyu Lojistik'in sahibi, Kuzgun'un tepesi. Kendi eliyle hiç iş yapmamış bir adam. Köşeye sıkışınca rehine ya da pazarlık ister. Yalnız kalırsa delilleri yakar"),
                new SupheliBilgi("Tayfun Er", "Komiser", "Profesyonel", "Tabanca + tüfek, yelek", "Gişe holü (savunmayı yönetir) ya da Kâhya'nın yanında", "44 yaşında, Narkotik Şube komiseri. Polis taktiklerini bilir. Ekibin hareketlerini önceden kestirir. Teslim olursa kendini haklı çıkarmaya çalışır"),
                new SupheliBilgi("Nihat Sezer", "Çapa", "Profesyonel", "Tüfek", "Peron (siper arkası)", "Kâhya'nın en eski koruması"),
                new SupheliBilgi("Fikret Ay", "Ray", "Saldirgan", "Hafif makineli", "Ana ray tüneli, makas bölgesi", "Tünel devriyesi"),
                new SupheliBilgi("Can Demir", "Flaşör", "Sinsi", "Tabanca", "Servis tüneli, havalandırma kanalı", "Işığı söndürüp pusu kuran gözcü"),
                new SupheliBilgi("Erkan Toprak", "Beton", "Saldirgan", "Pompalı", "Yangın merdiveni kuyusunun dibi", "B kapısının nöbetçisi"),
                new SupheliBilgi("Nevzat Kılıç", "Kazma", "Delirmis", "Kazma sapı", "Teknik odalar", "Laboratuvarda çalışan, Kül'e batmış bir adam"),
                new SupheliBilgi("Güven Ak", "Sandık", "Korkak", "Tabanca", "Erzak deposu", "Kâhya'nın şoförü ve hizmetkârı"),
                new SupheliBilgi("Doğan Uslu", "Kanal", "Sinsi", "Tüfek", "Sarnıç kanalı girişi", "Kaçış yolunun bekçisi"),
                new SupheliBilgi("İsa Yurt", "Sunucu", "Korkak", "Silahsız", "Sunucu dolabının başında, benzin bidonuyla", "Kuzgun'un \"bilgi işlemcisi\". Kayıtları yakmakla görevli"),
            },
            siviller = new[]
            {
                new SivilBilgi("Dr. Nesrin Kalaycı", "Rehine", "Kaçırılmış kimyager. Laboratuvarda zincirli. İki yıldır gün ışığı görmemiş. Kurtarılınca konuşamaz, sadece başını sallar"),
                new SivilBilgi("Hamza Usta", "Rehine", "D.K.Ş. bakım işçisi. Peronda bağlı, yaralı (bacağından vurulmuş). Kendini zor tutuyor"),
                new SivilBilgi("Oktay", "Kacar", "Genç D.K.Ş. işçisi. Ellerini çözmüş, karanlıkta ray tüneline koşuyor. Ateş hattına girebilir"),
                new SivilBilgi("Kâhya'nın sekreteri Leyla Ünal", "Uyumsuz", "Kâhya'yla birlikte kaçmış. Hâlâ ona sadık. Polise bağırır, Kâhya'yı korumak için önüne geçer"),
                new SivilBilgi("Aşçı Bekir", "Donar", "Sığınağın aşçısı, Kâhya'nın eski çalışanı. Mutfakta donar kalır"),
            },
            deliller = new[]
            {
                new DelilBilgi("Kâhya'nın ana defteri", "Kara kaplı, deri ciltli defter. Kuzgun'un bütün yapısı: isimler, semtler, ödemeler, gümrük ve belediyedeki adamlar. İlk sayfada tek bir cümle: 'Liman kimin elindeyse şehir onundur.'", "Trafo merkezi masası ya da Kâhya'nın palto cebi"),
                new DelilBilgi("Sunucu dolabı", "Kuzgun'un bütün dijital kayıtları. Benzin dökülmüş, yanmak üzere.", "Sığınak arka odası (zamanlayıcı)"),
                new DelilBilgi("Tayfun Er'in rozeti ve zarfı", "Polis kimlik kartı ve kahverengi bir zarf. Zarfın üstünde Kâhya'nın el yazısı: 'T. — son ödeme. Teşekkürler.'", "Tayfun Er'in üstü"),
                new DelilBilgi("Nesrin Kalaycı'nın not defteri", "Laboratuvar duvarına çizilmiş çentikler: 731. Her biri bir gün. Defterin son sayfası: 'Beni bulacaklar mı?'", "Laboratuvar"),
                new DelilBilgi("Hat-2 ihale dosyası", "D.K.Ş. Hat-2 ihale dosyası. Projenin durdurulmasına yol açan sahte faturalar ve Kıyıboyu Lojistik imzası.", "Trafo merkezi dosya dolabı"),
                new DelilBilgi("Kuzgun damga mührü (altın)", "Kâhya'nın masasında, ağır, altından yapılmış bir mühür: bütün poşetlerdeki kuzgunun aslı.", "Trafo merkezi masası"),
            },
            sinematik = "Son Durak\n1. Geniş plan, Eski Çarşı (yukarıdan): Gece, boş taş sokaklar, han kubbeleri. Sarnıç kulübünün tabelası sönük, kapısında polis şeridi.\n2. Dış plan, B kapısı: Grafitili beton küp. Çelik sessizce yanaşır. Ekip iner. Demir-1 elinde Kâhya'nın kartlı anahtarı.\n3. Yakın plan, kart okuyucu: Anahtar okutulur. Kırmızı ışık yeşile döner. Kilit açılır.\n4. İç plan, sığınak: Kâhya masasında, satranç tahtasının başında. Bir taşı oynatır. Karşısında Tayfun Er ayakta, tabancasını kontrol ediyor. Kâhya, başını kaldırmadan: \"Geldiler mi?\" Tayfun Er: \"Her zaman gelirler.\"\n5. Merdiven boşluğu, yukarıdan: Altı kat aşağı inen spiral beton merdiven, dipte zifiri karanlık. Ekip birer birer NVG indirir. Yeşil.\n6. Yakın plan, Demir-2: \"Kule, Demir-1. Giriyoruz.\" Kule (bir saniye bekleyerek): \"Demir-1, Kule. Hepinizi geri istiyorum.\"\n7. Kesme → bodycam: \"SAHA KAYDI — DEMİR-1 — 03:01\". İlk basamak.",
            basariOzeti = "Haldun Erkmen, yani Kâhya, Hat-2 tünelinde, sarnıca yüz metre kala gözaltına alındı. Kelepçeler takılırken tek kelime etmedi; sadece duvardaki fotoğrafa baktı. Komiser Tayfun Er'in rozeti delil torbasında. Dr. Nesrin Kalaycı 731 gün sonra gün ışığını gördü. Kara kaplı defter ve sunucu, Kuzgun'un belediyeden gümrüğe uzanan ağını açacak. Derinkale sokaklarında artık kuzgun damgası yok. Ama Kule, son raporun altına tek bir not düştü: 'Liman kimin elindeyse...' Cümlenin devamını bundan sonra biz yazacağız.",
            basarisizlikOzeti = "Tünelin karanlığında Kuzgun son sözünü söyledi. Kâhya ya ölü ya da sarnıç kanalından kayıp. Sunucu kül oldu, rehineler zarar gördü. Komiser Tayfun Er'in ifadesi tek kaynak olarak kaldı ve o, her şeyi Kâhya'ya yıktı. Bir yıl sonra, Kuşkonmaz'a sisin içinden yeni bir gemi yanaştı. Konteynerlerden birinin köşesinde küçük bir damga vardı.",
            sonrakiIz = "Son durak. Kuzgun'un defteri ve sunucusu, şehrin içindeki ağı açacak.",
        },
    };

    /// <summary>id ("sedir"), harita anahtarı ("SedirSokak") ya da kod adıyla görev bulur; yoksa null.</summary>
    public static Gorev Bul(string anahtar)
    {
        if (string.IsNullOrEmpty(anahtar)) return null;
        foreach (var g in Hepsi)
            if (string.Equals(g.id, anahtar, StringComparison.OrdinalIgnoreCase) || string.Equals(g.haritaAnahtari, anahtar, StringComparison.OrdinalIgnoreCase) || string.Equals(g.kodAdi, anahtar, StringComparison.OrdinalIgnoreCase))
                return g;
        return null;
    }

    /// <summary>Sıradaki görev (kampanya akışı); son görevden sonra null.</summary>
    public static Gorev Sonraki(Gorev g)
    {
        if (g == null) return null;
        int i = Array.IndexOf(Hepsi, g);
        return i >= 0 && i + 1 < Hepsi.Length ? Hepsi[i + 1] : null;
    }
}
