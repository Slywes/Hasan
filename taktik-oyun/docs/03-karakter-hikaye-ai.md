# Tasarım Dokümanı v0.2 — Karakterler, Hikâye, Düşman Yapay Zekâsı, Sistemler

> Bu doküman `02-oyun-plani.md`'deki karakter, hikâye ve düşman bölümlerinin yerini alır.
> Öncelik sırası: **hikâye + karakter → yapay zekâ + sistemler → seviye tasarımı → grafik (en son)**.
> Tarih gerçek, **kişiler ve örgüt kurgusaldır.** Şebeke, dönemin gerçek yeraltı ağlarından (Karakol Cemiyeti, MM Grubu gibi) *esinlenir* ama onları birebir anlatmaz.

---

## 0. Tarihsel çerçeve (karakterlerin geçmişine zemin)

- **30 Ekim 1918, Mondros Mütarekesi:** Osmanlı ordusu terhis ediliyor, subaylar işsiz, silahlar depolara kilitleniyor.
- **16 Mart 1920:** İstanbul resmen işgal ediliyor. Baskınlar, tutuklamalar başlıyor, bazı aydınlar **Malta'ya sürgün ediliyor**.
- O dönemde İstanbul'daki gizli ağlar, depolardan silah ve cephane çalıp Anadolu'ya kaçırıyor. Askerî kaçak trafiği, liman, vapurlar ve trenler üzerinden yürüyor.
- **Ekim 1923:** İşgal kuvvetleri şehirden çekiliyor. Epilog için duygusal bir kapanış noktası.

Bu çerçeve sayesinde karakterlerin becerileri **mesleklerinden değil, savaştan ve gizli örgütteki görevlerinden** geliyor. Gündelik işleri sadece **paravan kimlik**.

---

## 1. Ana Kadro

### 🟧 Haldun — "Yüzbaşı" · *Lider / Öncü*

| | |
|---|---|
| **Gerçek kimliği** | Terhis edilmiş **piyade yüzbaşısı**. Filistin cephesinde düşman hatlarının arkasına baskın yapan bir **gönüllü baskın müfrezesine** komuta etti. |
| **Paravanı** | Galata rıhtımında **hamallar kâhyası**. Liman işçileri ona bağlı, böylece rıhtımdaki her sandık onun gözünden geçiyor. Şebeke'nin **kaçakçılık ayağının** başı. |
| **Yeteneklerinin kaynağı** | Yakın dövüş, baskın ve komuta tecrübesi. Gençliğinde yağlı güreş, bu yüzden kaba kuvvet. Hamal kancası paravan işinin aleti, ama onun elinde silaha dönüşüyor. |
| **Kişiliği** | Az ve net konuşur. Plan yapar, sorumluluk alır, emir vermekten çekinmez. Altında sıcak bir yürek ama kontrol takıntısı var. |
| **Yarası** | Son baskınında bir emri yüzünden **müfrezesinin yarısını kaybetti**. O günden beri "kimseyi geride bırakmam" diye yaşıyor. |
| **Kişisel bağı** | Küçük kardeşi **Selim**'i Şebeke'ye kendisi soktu. Prologda Selim yakalanıyor, Haldun yetişemiyor. |
| **İç çatışması** | Koruyuculuk mu, görev mi? Her şeyi tek başına taşımaya çalışıyor, ekibine güvenmeyi öğrenmesi gerekiyor. |
| **Yolculuğu** | Suçluluk ve kontrol → güven ve **bağışlama** (önce Selim'i, sonra kendini). |
| **Konuşma tonu** | Kısa cümleler, asker disiplini. *"Plan basit. Kimse kahramanlık yapmayacak."* |

**Oyunda:** hamal kancası (elitleri de öldüren tek kişi) · güreş kapışı (bayıltma) · **Nara** (muhafızları çeker) · kısa namlulu çifte (2 fişek, alan hasarı, çok gürültülü) · 2 ceset taşır · ağır nesneleri devirir · en yüksek can · **liderlik pasifi:** Plan Modu'nda ekibe **+1 emir** verebilir (kendisi sahadaysa).

---

### 🟪 Leyla — *Gölge / İstihbarat*

| | |
|---|---|
| **Gerçek kimliği** | Savaş yıllarında **Hilal-i Ahmer gönüllü hemşiresi**, cephe hastanelerinde çalıştı. Fransızca, İngilizce ve Rumca biliyor. Şimdi Şebeke'nin **Pera istihbarat şefi**. |
| **Paravanı** | İşgal karargâhının yakınındaki bir büroda **tercüman ve daktilo**. Evrak, dedikodu ve davet listeleri elinden geçiyor. |
| **Yeteneklerinin kaynağı** | Cerrahi bilgi: insanı nereden durduracağını bilir (stiletto, kloroform). Hemşire ve hizmetli üniformalarını taşımayı bilir (kılık). Diller ve sosyal zekâ sayesinde muhafızları sohbete tutar, belge okur. |
| **Kişiliği** | Esprili, hazırcevap, hırçın, sabırsız. **Attığı adımı bilir**, kimsenin onun adına karar vermesine izin vermez. Korkusunu alayla örter. |
| **Yarası** | Gazeteci babası, birinin ihbarı yüzünden **Malta'ya sürgün edildi**. Cephede ölenleri tek tek gördü. Bir daha kimsenin elinin kolunun bağlı kalmasını istemiyor. |
| **Kişisel bağı** | Babasını ihbar edenin **Sadık Bey** olduğundan şüpheleniyor. Bunu kimseye söylemedi. |
| **İç çatışması** | İntikam mı, görev mi? Haldun'un korumacılığı onu deli ediyor. İkisi sürekli sürtüşüyor ama birbirlerine derin bir saygı duyuyorlar. |
| **Yolculuğu** | Tek başına savaşan → ekibe güvenen biri. Finalde intikamı ile görev arasında **seçim** yapıyor (bkz. Hikâye, Bölüm 6). |
| **Konuşma tonu** | Keskin ve alaycı. *"Yüzbaşım, ben sizin askeriniz değilim. Ama planınız iyi, kabul ediyorum."* |

**Oyunda:** stiletto (hızlı, sessiz öldürme, elitlere işlemez) · **kloroform** (bayıltma) · **kılık değiştirme** (hemşire, hizmetli, daktilo kıyafeti) · **sohbete tutma** (kılıktayken bakışı kilitler) · kolonya şişesi (fırlatılır, küçük alanda kısa körlük) · küçük cep tabancası (4 mermi, az ses) · en hızlı, tırmanır, yüzer · **pasif:** belge ve not okur. Gizli hedefleri ve diyalog ipuçlarını sadece o çözer.

---

### 🟦 Hilmi Usta — *Nişancı / Teknisyen*

| | |
|---|---|
| **Gerçek kimliği** | 50'li yaşlarında **Tophane-i Âmire'nin (askerî fabrika) baş silah ustası**. Çanakkale'de bir dönem **keskin nişancı** olarak cepheye gitti. Mütarekeden sonra fabrika kapandı. |
| **Paravanı** | Kapalıçarşı'da **saatçi**. Dükkânın arka odası Şebeke'nin **silah tamirhanesi**. |
| **Yeteneklerinin kaynağı** | Silahı, kilidi, mekanizmayı içinden bilir (maymuncuk, çalar saat düzeneği, tuzak). Nişancılık cephe tecrübesinden. Telefon hatlarını ve telgraf düzeneğini tanır (hat kesme). |
| **Kişiliği** | Sessiz, sakin, oturaklı. Az konuşur ama konuştuğunda herkes susar. Her şeyi bilir gibidir, çünkü gerçekten çoğunu bilir. Ekibin **vicdanı ve aklı**. |
| **Yarası** | Oğlu **Çanakkale'de şehit** düştü. Oğlunun omzundaki tüfeği kendi elleriyle yapmıştı. |
| **Kişisel bağı** | Selim ve Leyla'ya baba gibi bakıyor. Tophane'yi avucunun içi gibi biliyor; o bölümde geçmişiyle yüzleşiyor. |
| **İç çatışması** | Yaşlanıyor ve yoruldu. "Bu son işim" diyor. Gençleri savaşın içine çekmekten suçluluk duyuyor. |
| **Yolculuğu** | Kabuğuna çekilmiş adam → kendini gelecek kuşağa adayan biri. Finalde **fedakârlık** anı (bkz. Bölüm 8). |
| **Konuşma tonu** | Sakin, atasözlü, kısa. *"Acele işe şeytan karışır, evlat. Saatin tiki gibi: bir, iki... şimdi."* |

**Oyunda:** Mauser keskin nişancı tüfeği (uzun menzil, görev başına 3–4 mermi, gürültülü, elitleri sadece sendeletir) · **çalar saat** (kurulur, ayarlanan saniyede çalar, senkron planlar için) · maymuncuk (kapı, sandık) · **hat kesme** (o bölgede alarm çalarsa takviye gelmez) · tuzak kurma (tel, mekanizma) · ilk yardım · **pasif:** mühimmat sandıklarından fazladan mermi çıkarır. Yakın dövüşte öldüremez, yavaştır, tırmanamaz.

---

### ⬜ 4. Karakter (yer yer devreye girer) — öneri: **Selim**

| | |
|---|---|
| **Kimdir** | Haldun'un 19 yaşındaki kardeşi. Galata'nın sokaklarında büyümüş, **çatı çatı koşan** bir Şebeke **kuryesi**. Gazete dağıtıcısı kılığında haber taşıyor. |
| **Kişiliği** | Neşeli, cesur, düşüncesiz. Abisine tapıyor, onun gözünde büyümek istiyor. |
| **Hikâyedeki rolü** | **Büyük dram:** Prologda yakalanıyor. Sorguda **dayanamıyor ve birkaç isim veriyor**. Şebeke'deki "sızıntı" o. Sadık Bey listeyi bu itiraflarla tamamladı. Bölüm 7'de kurtarılıyor, gerçek ortaya çıkıyor. |
| **Oynanış** | Sadece belirli bölümlerde: çatılarda hızlı hareket, **yankesicilik** (anahtar ya da kıyafet çalar, Leyla'nın kılığını hazırlar), sapan (dikkat dağıtma, öldürmez), öldürücü yeteneği yok. |
| **Duygusal ağırlık** | Haldun'un "kimseyi geride bırakmam"ı, kardeşinin ihanetiyle sınanıyor. Oyunun en güçlü sahnesi burada. |

> **Alternatif 4. karakter:** *Kayıkçı Yorgo*. İstanbul Rumu bir kaçakçı, Boğaz'ın her koyunu bilir. Su yolları, kayık ve gece kaçışları sunar, şehrin çok kültürlü yüzünü gösterir. Selim'in yerine ya da **5. misafir karakter** olarak (Bölüm 6) düşünülebilir.

---

### 🎯 Kötüler

**Sadık Bey: hain.** Saray çevresinden zengin bir tüccar. Karikatür bir kötü değil: *"İmparatorluk bitti, gemiden ilk inen yaşar."* Ailesini ve servetini korumak için Şebeke'yi satıyor. Leyla'nın babasını ihbar eden de o. Kibar, kültürlü, korkak.

**Yüzbaşı Edmund Crane: av köpeği.** İşgal istihbaratının karşı-casusluk subayı. Zeki, metodik, dürüst ve saygı duyulacak bir rakip. Şebeke'yi **satranç oynar gibi** avlıyor. Sadık Bey'i kullanıyor ama ona güvenmiyor.
**Oynanışa bağlantısı:** Crane, oyuncunun taktiklerini **not ediyor** ve bölümler arasında birliklerini buna göre ayarlıyor (bkz. §4.6, "Crane'in Defteri").

---

## 2. Hikâye ve Sinematikler

**Ana soru:** *"Bir insan, sevdiklerini korumak için neyi feda eder?"*
Her karakter bu soruya farklı cevap veriyor. Haldun kontrolünü, Leyla intikamını, Hilmi kendini feda ediyor. Sadık Bey ise başkalarını feda ediyor.

| # | Bölüm | Hikâye vuruşu | Ana sinematik / ara sahne |
|---|---|---|---|
| — | **Prolog sinematiği** | 16 Mart 1920 sabahı. Şehir işgal edilirken Galata'da bir kaçak sevkiyat yapılıyor. Selim yakalanıyor. Haldun'un gözü önünde götürülüyor. | Yağmur, sirenler, vapur düdüğü. Haldun'un çaresiz yumrukları. |
| 1 | **Galata Rıhtımı** | Haldun tek başına sevkiyattan kalan cephaneyi kurtarıyor. | Sonunda kâhya odasında Selim'in boş yatağı. |
| 2 | **Pera'da Bir Gece** | Haldun, Selim'in nerede tutulduğunu öğrenmek için Leyla'ya gidiyor. İlk sürtüşme. Leyla bir **listenin** varlığını açıklıyor. | Pera Palas'ta balo. Leyla'nın girişi, dans eden bir subaydan bilgi alması. |
| 3 | **Bekirağa Bölüğü** | Selim'in yerine hapiste **Hilmi Usta** bulunuyor. Selim başka yere nakledilmiş. Hilmi "Biri konuştu" diyor. | Hücrede Hilmi'nin sakin karşılaması: *"Geç kaldın, Yüzbaşı."* |
| 4 | **Kapalıçarşı** | Hilmi'nin dükkânına dönülüyor, aletler alınıyor. Bir buluşmada pusuya düşülüyor. **Sızıntı kesinleşiyor**, ekip birbirinden şüpheleniyor. | Hilmi'nin oğlunun fotoğrafı. Leyla ile Haldun'un güven tartışması. |
| 5 | **Tophane Cephaneliği** | Anadolu'ya gidecek büyük silah sevkiyatı çalınıyor. Hilmi kendi yaptığı tüfekleri buluyor. | Hilmi oğluna yaptığı tüfeğin eşini eline alıyor. Sessiz bir sahne. |
| 6 | **Boğaz Yalısı** | Sadık Bey'in yalısına sızılıyor. Leyla babasının ihbar mektubunu buluyor. **Seçim:** Sadık Bey'i öldürmek mi, listenin yerini öğrenmek için yaşatmak mı? | Leyla silahı Sadık Bey'e doğrultuyor. Oyuncu karar veriyor, sonuç finale yansıyor. |
| 7 | **Sirkeci'den Kalkan Tren** | Selim, Malta'ya gidecek gemiye götürülmek üzere trende. Kurtarılıyor. **Gerçek ortaya çıkıyor:** sızıntı Selim. | Vagonda iki kardeş. Haldun'un öfkesi, Selim'in gözyaşları, sonra Haldun'un sarılması: *"Ben de olsam konuşurdum."* |
| 8 | **Haydarpaşa (final)** | Liste ve silahlar Anadolu treniyle gönderilmeli. Crane gar'ı kuşatıyor. Hilmi treni çıkarmak için geride kalıyor. | Hilmi son mermisini sayıyor: *"Bir, iki... şimdi."* Tren uzaklaşıyor. |
| — | **Epilog (Ekim 1923)** | İşgal sona eriyor. Haldun, Leyla ve Selim rıhtımda. Hilmi'nin dükkânının vitrininde saat yeniden çalışıyor. *(Hilmi hayatta mı? Açık uç ya da Bölüm 6–8 seçimlerine bağlı.)* | Sessiz, umutlu kapanış. |

**Ara sahne türleri:**
1. **Tam sinematik** (kamera, müzik, seslendirme): prolog, bölüm sonları, final.
2. **Oyun içi diyalog** (izometrik kamerada konuşma balonları + portreler): görev arası.
3. **Bölüm içi "telsiz/fısıltı" diyalogları:** karakterler birbirine laf atar, karakter derinliği burada kurulur.
4. **Kamp / sığınak sahneleri:** bölümler arasında gizli bir kahvehanenin arka odası. Karakterlerle konuşulur, ilişkiler gelişir, hazırlık yapılır.

---

## 3. Karakter Gelişimi — Önerim

**Öneri: Seviye/XP sistemi YOK. Yerine "hikâyeye bağlı gelişim + bölüm öncesi teçhizat seçimi".**

**Neden XP olmasın?** Bu türde her bölüm bir bulmaca kutusu. Tasarımcının oyuncunun **tam olarak** neler yapabildiğini bilmesi gerekir. XP ile güçlenen karakter dengeyi bozar ve tekrar oynanabilirliği düşürür. Desperados III ve Shadow Tactics de bilinçli olarak gelişim koymadı.

**Ne olsun?**
1. **Hikâyeyle açılan yetenekler:** Leyla'nın kılık değiştirmesi Bölüm 2'de, Hilmi'nin çalar saati Bölüm 4'te dükkânına dönünce açılır. Haldun'un liderlik pasifi Bölüm 3'te ekip toplanınca, Selim'in yankesiciliği Bölüm 7'de gelir. Gelişim **anlatının parçası** olur.
2. **Sığınakta teçhizat seçimi:** Her karakter bölüm öncesi **iki yuvadan birini** seçer. Örnek: Hilmi için dürbün (koni bilgisi uzakta da görünür) ya da +1 mermi. Leyla için ikinci kılık ya da 2 kolonya. Haldun için çifte tüfek ya da ip (bağlama hızı ×2). Böylece aynı bölüm farklı yaklaşımlarla oynanır.
3. **Şebeke kaynakları:** Bölümlerdeki **gizli belgeler / rozetler** yeni teçhizat seçeneklerini açar. Keşif ve tekrar oynamanın ödülü olur, ama güç enflasyonu yaratmaz.
4. **İlişki gelişimi:** Sığınak diyaloglarında seçilen cevaplar karakterler arası bağı etkiler. Bu küçük oynanış bonusları açar. Örnek: Haldun ile Leyla bağı yüksekse Plan Modu'nda ikisinin **ortak hamlesi** açılır.

---

## 4. Düşman Yapay Zekâsı

### 4.1 İlkeler
1. **Okunabilir:** Oyuncu yapay zekânın ne düşündüğünü her an görür: koni, durum simgeleri, konuşma balonları (*"Hasan nerede kaldı?"*).
2. **Adil ve deterministik:** Aynı durum aynı sonucu verir (kayıt/yükleme dostu). Tek "rastgelelik" arama fazında ve tohumlu (seeded).
3. **İnandırıcı:** Muhafızlar bir **iş** yapar: sigara molası, nöbet değişimi, sohbet, yoklama. Robot gibi dolaşmazlar.
4. **Ekip hâlinde:** Birbirleriyle konuşur, haber yayar, aramayı bölüşür.
5. **Akıllı ama yenilebilir:** Her davranışın oyuncu tarafından görülebilen bir zaafı vardır.

### 4.2 Katmanlar (sade mimari)

```
 ┌───────────────┐   ┌──────────────┐   ┌─────────────────┐   ┌──────────────┐
 │  ALGI         │──►│  HAFIZA      │──►│  FARKINDALIK    │──►│  KARAR       │──► DAVRANIŞ
 │ görüş, ses,   │   │ uyaran listesi│  │ 0 Sakin         │   │ Utility AI:  │    (HFSM)
 │ "tuhaflık"    │   │ son görülen   │   │ 1 Şüpheli       │   │ en yüksek    │
 │ uyaranları    │   │ konum, zaman  │   │ 2 Arıyor        │   │ puanlı       │
 └───────────────┘   └──────────────┘   │ 3 Çatışma       │   │ davranış     │
                            ▲            └─────────────────┘   └──────────────┘
                            │                       ▲
                     ┌──────┴───────────────────────┴──┐
                     │  BİRLİK (Squad) / İLETİŞİM       │
                     │  bağırma, düdük, haberci, telefon│
                     └──────────────────────────────────┘
```

- **Algı:** görüş konisi (düz/çizgili bölge, ışık, yükseklik), ses (yarıçap + duvar sönümü), **tuhaflık uyaranları:** açık bırakılmış kapı, sönmüş fener, kaybolan arkadaş, kan izi, ayak izi (çamur, kar), yerinden oynamış eşya.
- **Hafıza:** Her uyaranın türü, konumu, zamanı ve güvenilirliği. Zamanla söner. Muhafız "bir şey gördüğünü" unutmaz, sadece önemini azaltır.
- **Farkındalık:** 4 kademe. Her kademe algıyı değiştirir: şüphelide koni daha hızlı dolar, aramada çalılara bakar.
- **Karar (Utility AI):** Rutin / Araştır / Ara / Arkadaşını kontrol et / Haber ver / Çatış / Kaç ve yardım çağır davranışlarının her biri puanlanır, en yükseği seçilir. Yeni davranış eklemek kolay, sistem kompakt kalır.
- **Davranış (HFSM):** Seçilen davranışın adımlarını yürütür (git, bak, konuş, bekle).

### 4.3 Muhafızların gündelik hayatı (Rutin sistemi)
- **Program:** nöbet değişimleri, sigara molası, yemek, iki muhafızın sohbeti (sohbet edenlerin konisi kısalır, ama ikisini aynı anda indirmek gerekir).
- **Yoklama:** Çavuş belli aralıklarla adları sayar. Cevap vermeyen için biri gönderilir. Ölüleri saklamak yetmez, **zamanlama** da önemli.
- **Arkadaş kontrolü:** Devriye çiftleri birbirini görmezse bekler ve bakmaya gider.

### 4.4 Arama ve çatışma
- **Bölgesel arama:** Alarmda son bilinen konum etrafındaki alan dilimlere bölünür ve her muhafız bir dilimi alır. Herkes aynı yere koşmaz.
- **Saklanma noktası kontrolü:** Aramada çalı, dolap ve kuyu gibi yerlere bakarlar. Hangisine bakılacağı **tohumlu ve kişiliğe bağlı**.
- **Haber yayma:** Görülen muhafız bağırır, yakındakiler duyar. Uzaktakilere ya **düdük**, ya **haberci** koşar, ya da **telefonla** karakola haber verilir → takviye. Hilmi hattı kestiyse takviye gelmez. Haberciyi yolda durdurmak alarmı engeller (*"felaketi aktif olarak durdurmak"*).
- **Çatışma:** Siper alma, kuşatma ve geri çekilme. Kalabalık hâlinde cesur, yalnızken temkinli davranırlar.

### 4.5 Kişilik özellikleri (her muhafız 1–2 tane)
| Özellik | Etki |
|---|---|
| Dikkatli | Koni daha hızlı dolar, saklanma yerlerine daha sık bakar |
| Tembel | Sigara molalarını uzatır, yoklamayı geciktirir |
| Korkak | Yalnızken saldırmaz, kaçıp haber verir |
| Cesur | Tek başına araştırmaya gider |
| Meraklı | Dikkat dağıtmaya daha uzun süre kanar |
| Sadık | Arkadaşı kaybolunca hemen arar |

Bunlar **görünür** (muhafızı inceleyince simgesi çıkar). Oyuncu planını buna göre yapar.

### 4.6 "Crane'in Defteri": bölümler arası adaptasyon
Crane, oyuncunun önceki bölümlerdeki alışkanlıklarına göre birliklerini ayarlar:
- Çok ceset çalıya saklandıysa, sonraki bölümde muhafızlar çalılara bakar.
- Tüfek çok kullanıldıysa, çatılara gözcü konur.
- Leyla'nın kılığı çok kullanıldıysa, kılık görebilen ajan sayısı artar.
- Alarmlar sık çaldıysa, telefon hattı sayısı artar.

Bölüm öncesi sığınakta Leyla'nın ele geçirdiği **"Crane raporu"** bu değişiklikleri oyuncuya açıkça gösterir. Hem hikâye hem oynanış: düşman yaşıyor ve öğreniyor.

---

## 5. Bölüm Bölüm Düşmanlar

**Her bölümde tekrar eden temel üçlü:** Devriye askeri · Nöbetçi · Subay (elit).

| # | Bölüm | Bu bölüme özel düşman(lar) | Yeni zorluk |
|---|---|---|---|
| 1 | Galata Rıhtımı | **Fenerli liman bekçisi** (taşıdığı ışık çevresini aydınlatır, fener söndürülebilir) · **Liman köpeği** | Işık ve karanlık |
| 2 | Pera | **Zaptiye** (sivil bölgede şüpheli davranışı yakalar) · **Sivil ajan** (kılığı görür) · **Otel kapıcısı** (muhbir, koşup haber verir) | Sivil bölge kuralları |
| 3 | Bekirağa Bölüğü | **Anahtarcı gardiyan** (anahtar onda, öldürülürse kapılar kilitli kalır) · **Kule ışıldakçısı** (dönen projektör) · **Yoklama çavuşu** | Yoklama zamanlaması |
| 4 | Kapalıçarşı | **Tellal** (alarmı bağırarak çok uzağa yayar) · **Gözcü + Takipçi ajan çifti** (şüpheli kişiyi izlerler) · Kalabalık | Kalabalıkta saklanma ve takip |
| 5 | Tophane | **Cephane muhafızı** (cephane yakınında ateş edilmez, ateş edilirse patlama riski var, yakın dövüşe girer) · **Köpek eğitmeni + köpekler** · **Makineli tüfek yuvası** | Nöbet değişimi programı |
| 6 | Boğaz Yalısı | **Kabadayılar** (Sadık Bey'in adamları, hizmetlileri tanır, Leyla'nın kılığı işlemez) · **Motorbot devriyesi** (suda projektör) · Yalı hizmetlileri | Su yolları, kılıksız sızma |
| 7 | Tren | **Kondüktör** (bilet sorar, sivilleri denetler) · **Vagon muhafızları** (dar koridor, geçit vermez) · **Çatı gözcüsü** | Dar alan, hareketli ortam, zaman baskısı |
| 8 | Haydarpaşa | **Crane'in Av Birliği** (işaret fişeği atar, saklanma yerlerine bakar, köpekli, Defter'e göre adapte olur) + tüm tipler | Her şeyin karışımı |

---

## 6. Zorluk Ayarı — Önerim

**Öneri: 3 hazır seviye + "Usta" + erişilebilirlik ayarları.** Her seviyede **kurallar aynı kalır**: koni boyu ve davranış hep aynı. Oyuncu bir seviyede öğrendiğini diğerinde de kullanır.

| | Hikâye | Normal | Zor | Usta |
|---|---|---|---|---|
| Karakter canı | Yüksek | Orta | Düşük | Düşük |
| Tespit dolum hızı | Yavaş | Normal | Hızlı | Hızlı |
| Arama süresi | Kısa | Normal | Uzun | Uzun |
| Plan Modu | Zaman durur | Zaman durur | Zaman durur | **Zaman yavaşlar ama akar** |
| Crane'in Defteri | Kapalı | Açık | Açık | Güçlü |

**Erişilebilirlik:** tespit dolumunu ayrıca yavaşlatma, oyun hızı ayarı, renk körlüğü paletleri, altyazı boyutu.

---

## 7. Sistem Mimarisi (sade ve veri odaklı)

Amaç: **az sayıda güçlü sistem**. Yeni düşman, yetenek ya da bölüm eklemek kod yazmadan, **veri** ile mümkün olsun.

| # | Sistem | Görev |
|---|---|---|
| 1 | **Simülasyon Saati** | Sabit adımlı, deterministik tick. Plan Modu, ağır çekim ve kayıt buradan yönetilir |
| 2 | **Algı** | Görüş, ses ve tuhaflık uyaranları. Hem düşman hem sivil kullanır |
| 3 | **Ses** | Tek bir `Noise(konum, yarıçap, tür)` olayı. Her şey bunu kullanır |
| 4 | **Yapay Zekâ** | Hafıza, farkındalık, Utility karar ve HFSM davranışlar + Birlik/İletişim |
| 5 | **Yetenek** | Her yetenek bir veri dosyası (`ScriptableObject`): **Hedefleme + Uygulama + Etkiler** (ses, hasar, bayıltma, körlük, dikkat dağıtma). Kodlanmış tek tek yetenek yok, parçalar birleştiriliyor |
| 6 | **Etkileşim** | Kapı, kilit, ceset, saklanma yeri, çevresel kaza: hepsi aynı `Interactable` arayüzü |
| 7 | **Kayıt** | Tüm dünyanın tek bir JSON olarak anlık görüntüsü + görev sonu tekrarı için olay kaydı |
| 8 | **Anlatı** | Diyalog, ara sahne tetikleri, bayraklar (seçimler), Crane'in Defteri |

**Düşman = veri:** `EnemyProfile` (algı değerleri + kişilikler + davranış modülleri + bağışıklıklar). Örnek: "Kabadayı" = normal profil + "kılığı görür" + "yakın dövüşçü" + "saklanma yerine bakar". Yeni bölüm düşmanı çoğunlukla **yeni bir veri dosyası** demek.

---

## 8. Senin kararını bekleyenler
1. **4. karakter:** Selim mi (önerim, en güçlü dram), Kayıkçı Yorgo mu, ikisi de mi?
2. **Hilmi'nin sonu:** Kesin fedakârlık mı, seçimlere bağlı mı, açık uç mu?
3. **Leyla'nın seçimi (Bölüm 6):** Oyuncu seçsin mi, yoksa hikâye sabit mi?
4. **Gelişim modeli** (§3) ve **zorluk modeli** (§6) uygun mu?
