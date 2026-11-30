# Oynanış Sistemleri Araştırması: Gerçek Zamanlı Taktik ve Gizlilik Türü

> **Amaç:** Türün olgun örneklerinin **nasıl oynandığını ve nasıl çalıştığını** sistem sistem çıkarmak. Kurallar, sayılar, düşman davranışları, yetenekler, arayüz, kayıt, zorluk, seviye şemaları. Sonra bunları bizim prototiple karşılaştırıp **eksik listesi** çıkarmak.
> **Kapsam dışı:** Hikâye, tema, ara sahne, karakter geçmişi. Karakter adları sadece "hangi yetenek kimde" demek için geçiyor.
> **Önceki doküman:** `01-desperados3-analiz.md` genel bir çerçeveydi. Bu doküman onun yerine geçmez, onu derinleştirir. Orada yazılanlar burada tekrar edilmez, üstüne ayrıntı eklenir.
> **Tarih:** Kasım 2026. Prototip durumu: v0.3 (yapım aşamasında).

---

## 0. Nasıl okunur

**Kaynak işaretleri:** Metindeki `[K12]` gibi işaretler, en sondaki kaynak listesine bakar.

**Güven etiketleri:**

| Etiket | Anlamı |
|---|---|
| (yok) | Kaynakta açıkça yazıyor. Geliştirici röportajı, resmî SSS ya da oyunun dosyalarından çıkarılmış wiki tablosu |
| **[Topluluk]** | Rehber yazarı ya da oyuncu gözlemi. Büyük ihtimalle doğru ama resmî değil |
| **[Belirsiz]** | Kaynakta bulamadım ya da kaynaklar çelişiyor. Kendi oyun bilgimden ya da tahminden geliyor. **Kesin bilgi gibi kullanma**, oyunda kontrol et |

**Sayılar:** Menzil ve ses yarıçapı birimleri oyunun kendi birimidir (Unity'de yaklaşık metre). Sayılar yamalarla değişmiş olabilir. Desperados III sayıları wiki'deki "Skill Parameters" tablolarından alındı. Bu tablolar oyunun verisinden çıkarılmış görünüyor ama resmî değil [K6–K10].

**Kısaltmalar:**

| Kısaltma | Oyun |
|---|---|
| **D3** | Desperados III (Mimimi, 2020) + DLC'ler |
| **ST** | Shadow Tactics: Blades of the Shogun (Mimimi, 2016) + Aiko's Choice (2021) |
| **SG** | Shadow Gambit: The Cursed Crew (Mimimi, 2023) |
| **C1 / C2 / C3** | Commandos: Behind Enemy Lines (1998) / Commandos 2: Men of Courage (2001) / Commandos 3: Destination Berlin (2003) |
| **CO** | Commandos: Origins (Claymore, 2025) |
| **DWDA / D2** | Desperados: Wanted Dead or Alive (2001) / Desperados 2: Cooper's Revenge (2006) |
| **P41** | Partisans 1941 (2020) |
| **Biz** | İstanbul Gölgeleri prototipi |

---

## 1. Kısa künye ve karşılaştırma

| | D3 | ST | SG | C2 | CO | P41 |
|---|---|---|---|---|---|---|
| Oynanabilir karakter | 5 | 5 | 8 (+1 gizli) | 9 (köpek dahil) | 6 | 4 sahada, kadro büyür |
| Görevde aynı anda | 1–5 | 1–5 | Çoğunlukla 3 (oyuncu seçer) | Göreve göre | Göreve göre | 4'e kadar |
| Plan modu | **Showdown**: zaman durur, karakter başına 1 eylem | **Shadow Mode**: aynı mantık | Shadow Mode + **seçerek tetikleme** | Yok (eski sürümde kısayol yoğun kontrol) | **Command Mode**: birden çok birime sıra | **Taktik duraklama**: zaman sadece **yavaşlar** |
| Görev sayısı | 16 + 14 Baron + 3 DLC | 13 + 3 görev ve 3 ara bölüm (Aiko's Choice) | Ada başına çok görev | 2 eğitim + 10 + 10 bonus | 14 | 30–60 dk'lık görevler |
| Özgün katkı | Sivil Bölge, ruh bağı, zihin kontrolü, görev sonu tekrarı | Görüş konisi bölgeleri, sarı dolum, ağır çekim, çalı | Kayıt sistemi oyunun içinde (ölü korsanların "anıları"), seçilebilir kadro, açık adalar | Rütbeli kılık, iç mekânlar, envanter | Çok katlı binalar haritaya gömülü, araçlar, ortak oyun | Üs yönetimi, beceri ağacı, siper |
| Motor | Unity | Unity | Unity | Kendi motoru | Unreal Engine 5 | (Belirsiz) |

Kaynaklar: [K15][K33][K34][K39][K41][K43][K44].

---

## 2. Geliştiricilerin kendi ağzından: tasarım dersleri

Bu bölüm türün **neden böyle çalıştığını** anlatıyor. En değerli bölüm burası. Her maddeye `D-n` numarası verdim. Son bölümdeki eksik tablosu bu numaralara gönderme yapar.

### 2.1 Shadow Tactics: görüş konisi ve tespit anı (Moritz Wagner, baş tasarımcı) [K1]

| # | Ders | Ayrıntı |
|---|---|---|
| D-1 | **Dört tür alan var** | Koni yok (serbest), koyu yeşil (çömelirsen görünmezsin), açık yeşil (yasak bölge), noktalı (çalı, uzun ot: içinde emeklerken **her zaman** görünmezsin). Düşman çalıya ancak oyuncuyu ararken ya da yemle çekilince girer ve girmeden önce **sesli duyurur**. |
| D-2 | **Çalı, tempo aracıdır** | Eski oyunlarda "kesin örtü" az kullanılmıştı. Çalı eklenince oyuncu "güvendeyim" ile "risk altındayım" arasında gidip gelir. Bu ritim oyunu tatmin edici yapıyor. Wagner başka bir röportajda çalıyı "oyuncunun güvende hissedip olanları izleyebileceği yer" diye tarif ediyor [K48, Topluluk özeti]. |
| D-3 | **Keskin kenar, gradyan yok** | Oyuncu koninin kenarında piksel hassasiyetinde oynayabilmeli. |
| D-4 | **Koni boyutu bir denge ayarıdır** | Küçük koni, düşmanın burnunun dibinde görünmeden durma gibi "aptal" anlar doğurur. Büyük koni zorluğu, harita boyutunu ve seviye tasarımını kökten değiştirir. Doğru noktayı bulmak zaman aldı. |
| D-5 | **Bütün muhafızlarda koni aynı** | Aynı boy, aynı dönüş açısı, aynı dönüş hızı. Zorluk seviyesi değişince de değişmez. Koni sadece özel durumlarda sabit durur (iki muhafız sohbet ederken gibi). Oyuncu kuralı bir kez öğrenir ve ona güvenir. |
| D-6 | **Çizgili desenin sebebi** | Yüksek zeminde ya da koninin bir kısmı engelle kesildiğinde parlak alanla yan yana gelmeyince koyunun koyu mu açık mı olduğu anlaşılmaz. Desen bunu çözer. |
| D-7 | **Aynı anda tek koni** | Oyun neredeyse tam bilgi oyunu (sis yok, rastgele düşman doğmaz, davranış tahmin edilebilir). Tek koni kuralı, oyuncunun aklında tutması gereken **tek yarım-gizli bilgi**. Bu hem gerilim yaratır hem ekranı sade tutar. |
| D-8 | **Gece** | Koniler kısalır, koyu bölge çok genişler, ama **ışığın aydınlattığı alan her zaman parlak bölgedir**. |
| D-9 | **Tespit anında 4 şey olur** | (1) Benzersiz bir ses, (2) seni gören düşmanın konisi başka koni seçili olsa bile **kendiliğinden açılır**, (3) ağır çekim başlar, (4) sarı renk **düşmanın gözünden** sana doğru ilerler. Sarı sana değince tespit olur, ateş eder ve alarm verir. Doğrudan sarıya girersen anında görülürsün. Desperados 1'de koni bütünüyle sararıyordu. Sarının **hareket etmesi** "tam ne zaman görüleceğim" bilgisini netleştirdi. |
| D-10 | **Kesilen güvenlik ağları** | "Dondurma modu" (tespit anında duraklat, tek eylem yap): bazı karakterlerde çok güçlü, bazılarında işe yaramaz. Paniğe kapılıp tıklayan oyuncu istemeden eylem tetikler. Daire içinde ışınlanma: oyuncular bunu düşmanın dibine ışınlanıp bıçaklamak için kullandı. Koni içinde sadece uzağa ışınlanma: çoğu durumda işe yaramadı. Geçmiş yola geri sarma: karda ayak izini takip eden düşmanın arkasına ışınlanma istismarı. **Ders: Bir güvenlik ağı tetikleniyorsa oyuncu onun her zaman işe yaramasını bekler.** |
| D-11 | **Ağır çekim sorunu** | İlk denemede bütün oyun yavaşlayınca oyuncular "kaçmaya çalışırken beni yavaşlatıyor" diye cezalandırılmış hissetti. Çözüm: yavaşlama oranı ile sarının dolma hızı yeniden dengelendi. Karakterleri ayrıca hızlandırmaya gerek kalmadı. Bazı oyuncular yine de dezavantaj hissediyor. |
| D-12 | **Geleceğe öneri** | "Tespit ile sonucu (alarm) arasındaki süreyi uzatın. Oyuncu felaketi **aktif olarak durdurabilsin**. Bunun yolu muhafız davranışından geçer." Bizim v0.3'teki "çana koşan muhafızı yolda durdur" fikri tam olarak budur. |
| D-13 | **Teknik** | Koni çizimi gölge haritalamasıyla yapılıyor: seçili düşmanın gözünden derinlik dokusu, ana kamerada "tam görüş / kapalı / çömelme mesafesi / menzil dışı" maskesi, tam ekran boyama, stencil ile bazı nesneleri hariç tutma ve ışık bilgisi ekleme (teknik lider Frieder Mielke). |

### 2.2 Shadow Tactics yapım sonrası değerlendirme (Dominik Abé, Johannes Roth) [K3]

| # | Ders | Ayrıntı |
|---|---|---|
| D-14 | **"Karmaşıklık eklemeden derinlik yarat"** | Ekip Commandos 2'yi değil ilk Commandos'u model aldı. C2 daha gerçekçi ve daha çok eylem sunuyordu ama "satranç gibi" sınırlı ve kesin kurallı yapıyı sulandırdı. |
| D-15 | **Envanter aktarımı yok** | C2'de Yeşil Bere'nin bıçağını Dalgıç'a verip "çift bıçak fırlatan" bir canavar yapılabiliyordu, Yeşil Bere seyirci kalıyordu. ST'de her karakterin sabit, kendine özgü bir seti var ve aktarım yok. Her yetenek tek başına da işe yarar ama başka karakterle birleşince güçlenir. |
| D-16 | **Gamepad, kontrolü sadeleştirdi** | Öldür ve cesedi al önce iki ayrı girdiydi. Gamepad için tek girdiye indirildi (uzun bas: öldür ve hemen yüklen). Sonra fare-klavyeye de eklendi: **Ctrl basılıyken saldırı = öldür + taşı**. |
| D-17 | **Kayıt/yükleme hızı** | Konsolda kayıt 10 sn, yükleme 50–60 sn sürüyordu. Serileştirme kodunu önceden üreterek, çalışma anında önbelleğe alarak ve bileşenleri hazır "şablon" nesnelerden kopyalayarak kayıt 1–2 sn, yükleme en kötü 3 sn oldu. Unity'de bizim için de geçerli bir ders. |
| D-18 | **Dikey kesit kalite referansı** | Bir görev (5. görev) baştan sona cilalı tutuldu ve diğer görevler ona göre ölçüldü. |

### 2.3 Desperados III (Dominik Abé, yaratıcı yönetmen) [K2]

| # | Ders | Ayrıntı |
|---|---|---|
| D-19 | **Mümkün olan en fazla bilgi** | "Oyuncu planının **neden** başarısız olduğunu her zaman bilmeli." Bilgi gerçekçi değil ama hızlı işlenir. Bu sayede tasarımcı çok sıkı zamanlanmış, saat gibi düşman rutinleri kurabiliyor. |
| D-20 | **D3'teki bilgi iyileştirmeleri** | Takviye kuvvetin nereden doğacağını haritada gösterme, **ekran dışı muhafız işaretleri**, daha çok bilgi veren **nişan çizgileri**. "Küçük iyileştirmeler ama oyunu daha erişilebilir ve daha az sinir bozucu yapıyor." |
| D-21 | **Rastgelelik neredeyse yok, kurallar ikili** | Atış her zaman isabet eder. Hızlı kayıt olduğu için rastgelelik anlamsız (oyuncu iyi zar gelene kadar yükler). Bedeli: dengeyi sayıyla ayarlayamazsın, kural ekleyip çıkarman gerekir. **Tek rastgele kısım:** alarm ya da araştırma sırasında yapay zekânın seni arama biçimi. Oyuncu bazen şans eseri "bedava indirme" yakalar. |
| D-22 | **Hızlı kayıt bir özellik** | Oyun, belli bir süre sonra son kayıttan beri geçen süreyi gösteren bir sayaç açarak oyuncuyu kayıt almaya teşvik eder. Tasarım tarafında her an birebir yeniden üretilebilmeli. "Oyuncuyu kandıramazsın, ne yaptığını her zaman yeniden kurabilir." Kurallar daha sert olabilir çünkü oyuncu aynı durumu birkaç kez dener. |
| D-23 | **Yarı bulmaca, yarı sandbox** | Her seviye bir **altın yol** ve birkaç **yan yol** ile tasarlanır. Mekanikler tek çözümlü bulmaca kurmaya izin vermeyecek kadar açık. **Rozetlerin çoğu, ekip kendi testinde ilginç bir çözüm bulunca doğdu.** |
| D-24 | **Showdown'da tek eylem** | Bir karaktere birden fazla ana eylem zincirlemek bilerek yasak. "Uzun zincirler oyunu neredeyse türden çıkarıp Door Kickers'a çevirirdi." Sık kalıp: bir karakterin eylemini planla, diğerini gerçek zamanlı oyna, sonra tetikle. |
| D-25 | **Sivil Bölge** | Eylemler **düşmanca / şüpheli / nötr** diye sınıflanır. Sivil bölgede görülürken birini bir noktaya çekmek "şüpheli" sayılır ve çalışmaz. Bıçakla nişan almak "düşmanca" sayılır ve kısa süre sonra alarm verir. Düşmanca bölgede oyuncu her zaman düşmandır. İstisna: kılık giymiş karakter ve zihin kontrolündeki düşman. |
| D-26 | **Silahlarda isabet şansı yok** | İlk Desperados'ta isabet mesafeye ve silaha bağlıydı. D3'te atış kesin. Oyun durdurulabildiği için "aksiyon" yani yanlış tıklama da meydan okumanın parçası değil. Çatışmanın zorluğu konum, görünürlük ve bekleme süresi yönetiminde. |
| D-27 | **Görev sonu özeti** | Uzun görevin ödülü. İlham: Age of Empires maç sonu zaman çizelgesi. Yüklemeler çıkarılmış "kusursuz" zaman çizelgesini gösterir, bu yüzden gösterilen süre gerçek süreden kısadır. Paylaşmak ve karşılaştırmak için de iyi. |

### 2.4 Shadow Gambit (Moritz Wagner, tasarım başkanı) [K4]

| # | Ders | Ayrıntı |
|---|---|---|
| D-28 | **Kayıt-yükleme "hile" gibi hissettiriyordu** | ST'de oyuncuyu öğreticilerle kayıt almaya yönlendirdiler ama tutmadı. Oyuncular yükleme yapmayı "oyunun istemediği bir şey" gibi gördü. Kurgu içinde zamanı geri sarmanın bir sebebi olmadığı için "dördüncü duvarı" kırıyordu. |
| D-29 | **SG'de kayıt bir yetenek** | Oyuncu erken bir öğretici bölümde, kendisine söylenmemiş bir algı yeteneği olan üst seviye bir düşman tarafından **bilerek** öldürtülür. Gemi onu bir "anıya" geri döndürür ve bu güç arayüze **yetenek düğmesi kadar büyük** iki parlak düğme olarak eklenir. Kayıtta zil sesi, yüklemede çatlayan bir inci animasyonu çıkar. İnci aslında kurgu içi bir yükleme çubuğu. |
| D-30 | **Her şeyi kaydet** | Haritadaki her NPC'nin tam durumu ve konumu. Bu birkaç saniye sürebildiği için bekleme animasyonla gizlendi. |
| D-31 | **Açık kadro, açık sandbox** | SG'de tasarımcı oyuncunun nereden başlayacağını ve hangi yeteneklere sahip olacağını bilmiyor. Bu yüzden karakter yetenekleri ve düşman tipleri "seviye tasarımcısının adil bir şey kurabileceği şekilde **sistemik**" kuruldu. **Oyuncu güçlerine karşı koyan düşman yetenekleri** temel tasarım kararıydı. Süreçte "sihir yok, sadece bol iterasyon". |
| D-32 | **"Peynirlemeye" izin ver** | Oyuncu bir karşılaşmayı alışılmadık bir açıkla geçerse sorun değil. Karşılaşma çeşitliliği yeterince genişse oyuncu yine asıl oyuna çekilir. |

### 2.5 Bu derslerden bize çıkan kurallar (özet)
1. Koni geometrisi bütün sıradan muhafızlarda **aynı** olmalı. Kişilik özellikleri (v0.3) koni boyunu değiştirmemeli. Bkz. bölüm 25.4.
2. Rastgelelik sadece **arama** davranışında. Geri kalan her şey deterministik ve tohumlanmış.
3. Tespit ile alarm arasına **müdahale penceresi** koy (koşucu, çan ipi). Bu bizde var ve türün geliştiricilerinin önerdiği yön.
4. Güvenlik ağı eklenecekse **her durumda** işe yaramalı. Yoksa hiç eklenmemeli.
5. Envanter aktarımı ve çok adımlı plan zinciri **eklenmemeli**.
6. Kaydı oyunun bir parçası gibi sun: sayaç, hatırlatma ve görünür düğme.

---

## 3. Çekirdek döngü ve bir karşılaşmanın anatomisi

```
GÖZLEM ──► PLAN ──► KAYIT ──► UYGULAMA ──┬─► Başarı ──► TEMİZLİK (ceset, bağlama) ──► GÖZLEM
   ▲                                     └─► Hata ──► (yükle) ya da (kaçış, saklanma, alarmı söndürme)
   └─────────────────────────────────────────────────────────────────────────────────────┘
```

**Gözlem araçları (D3):** koniyi açma (düşmana sağ tık), **göz işareti** (yere sağ tıkı basılı tut: o noktaya bakan bütün düşmanlar kesikli çizgiyle bağlanır), vurgulama tuşu (H), büyük harita (duraklatma ekranında), **zamanı hızlandırma** (X tuşu, devriye rotasını hızlı izlemek için) [K17][K18].

**Bir karşılaşmanın tipik yapısı [Topluluk]:** 1–5 düşmanlık küme. Düşmanlar birbirini görecek şekilde dizilir (A, B'yi görür; B, C'yi görür). Oyuncunun ilk işi bu zinciri kırmaktır: dikkat dağıtarak, eşzamanlı indirerek ya da kör ederek. Gamepressure'ın D3 2. görev çözümü bu kalıbın ders kitabı örneği: önce panço giymiş devriyeyi kum torbası yanında arkadan indir, sonra çanta ve para ile bir düşmanı 180 derece çevir, sonra ötekini çek, en son yerinden ayrılmayan pançoyu arkadan al [K26].

**Döngünün ritmi (D-2):** güvenli nokta (çalı, bina içi, çatı) → gergin geçiş → güvenli nokta. Seviye tasarımcısı güvenli noktaları "nefes alma" yeri olarak yerleştirir.

---

## 4. Kamera ve kontroller

### 4.1 Kamera

| Özellik | D3 | ST | SG | C2 | CO | Biz |
|---|---|---|---|---|---|---|
| Döndürme | Serbest (Alt + fare) [K17] | Serbest (Alt + fare, Q/E adımlı) [K31] | Serbest | **Yok** (sabit 4 açılı görünüm, [Belirsiz]) | Serbest [K41] | Var (Z/X) |
| Yakınlaştırma | Tekerlek | Tekerlek | Tekerlek | Sınırlı | Var | Var |
| Seçiliye ortala | Var | W: ortala ve varsayılan açıya dön | Var | Var | Var | Var (G, çift basış) |
| Bina içi | Çatı kesilir, bazı binalara girilir | Binaya girilir ama içerisi görünmez, sadece saklanma yeri [K30] | Binalar saklanma yeri | **Ayrı iç mekân pencereleri** [K39] | **Çok katlı binalar haritanın içinde, ayrı pencere yok** [K41] | Depo çatısı kesiliyor |
| Zaman hızlandırma | **X tuşu** [K17] | (Belirsiz) | (Belirsiz) | Yok | (Belirsiz) | **Yok** |

**Ders:** Yüksek ve dönebilen kamera, büyük objelerin arkasındaki düşmanı görmek için zorunlu. D3 rehberleri "sık sık döndür ve yakınlaştır" diye ilk tavsiyelerden birini veriyor [K17].

### 4.2 Varsayılan tuş düzenleri

**Shadow Tactics (PC)** [K31]:

| Tuş | İşlev |
|---|---|
| Sol tık | Yürü. **Çift tık = koş.** Eylem noktası seç, etkileşim |
| Sağ tık | Başlamamış eylemi iptal et, hareket emrini iptal et, karakter seç. **Basılı tut: kutu seçimi.** Düşmana tıkla: koniyi göster. **Yere basılı tut: göz işareti** (sınırsız sayıda düşman işaretlenebilir) |
| 1–5 | Karakter seç |
| A S D F G | Yetenekler (bütün karakterlerde aynı sıra) |
| Y | Bayılt |
| T | Takuma'nın hayvanı (çağır) |
| Sol Ctrl | Etkileşim modu: ceset al, kol çek, kapı, ip kancası. **Ctrl basılı + saldırı = öldür ve taşı** |
| Space | Çömel / kalk. Birden çok karakter seçiliyse hepsi; biri ayaktaysa önce hepsi çömelir |
| **Tab** | **Hareket emirlerini sıraya koy** (tıkladığın noktaları sırayla izler) |
| Alt + fare | Serbest döndürme. Q/E döndür. W ortala |
| M | Mini harita. H: bütün etkileşimli öğeleri vurgula |
| **Shift** | Gölge (plan) modu. **Enter: planı uygula.** 7–0: karakter başına planı uygula. V: planı sıfırla |

**Desperados III (PC)** [K16][K17][K18][K27]:

| Tuş | İşlev |
|---|---|
| 1–5 | Karakter seç (karakter o görevde yoksa yuva boş kalır) |
| Yetenek tuşları | 5 yetenek + "ikincil" yakın dövüş (bıçak yerine bayıltma gibi). Tuş harfleri rehberde görsel olarak verildiği için metinden çıkaramadım [Belirsiz]. Bizim v0.2'deki A/S/D düzeni ST ile aynı mantıkta |
| Shift | Showdown aç/kapat (zaman durur, Desperado zorluğu hariç) |
| Enter | Planlanmış eylemleri uygula |
| Q W E R T | Sırasıyla Cooper, McCoy, Hector, Kate, Isabelle'in **planını tek başına** uygula |
| J K L ; ' | Aynı sırayla o karakterin planını sil. **Backspace: hepsini sil** |
| H | Vurgulama modu |
| M | Büyük mini harita |
| X | Zamanı hızlandır |
| Alt + fare | Kamerayı döndür |
| Sağ tık basılı | Göz işareti |
| Kontrol şemaları | Varsayılan + **3 özel profil** + ayrı bir **"Klasik RTS" şeması** [K27] |
| Gamepad | Ayrı bir düzen ve karakter tekerleği. Showdown D-pad yukarı [Topluluk] |

**Shadow Gambit:** Shift ile gölge modu. **Gölge modundaki belirli eylemlere tıklayıp işaretlersen, Shift ile çıkınca sadece onlar çalışır** [K34]. Bir cesedi taşırken **çömel tuşuna (Space) basmak cesedi anında bırakır**, Ctrl+tık'tan hızlı [K34]. Merdivende ya da sarmaşıkta karaktere tıklamak tırmanmayı durdurur, tekrar tıklayınca devam eder [K34].

**Commandos 3:** Kısayol sayısı azaltılıp ekranın altındaki düğmelere yüklendi. Eleştirmenler bunu "oynaması zor" diye eleştirdi [K39]. **Commandos: Origins:** Gamepad kontrolleri çok kötü bulundu: "seçmek, yetenek seçmek, indirme yapmak sezgisel değil ve gecikmeli" [K42]. Aynı inceleme ST'yi gamepad'in doğru yapılabileceğinin kanıtı olarak gösteriyor.

### 4.3 Kontrol dersleri
1. **Yetenekler bütün karakterlerde aynı tuş sırasında** (ST'de ASDFG). Bizde A/S/D var, iyi.
2. **Kutu seçimi ve çoklu seçim** ile birden çok karakteri birlikte yürütme ve çömeltme (ST Space: hepsi çömelir).
3. **Hareket emri kuyruğu** (ST Tab): çok noktalı güzergâh. Showdown'dan ayrı bir şey, sadece yürüyüş için.
4. **Öldür + yüklen tek girdi** (D-16).
5. **Karakter yapamadığı bir şeye yönlendirilirse** (yüzme, sarmaşık) imleç "yasak" simgesine döner ve karakter sesli itiraz eder. Portrenin üstüne gelince pasif yetenekleri gösterilir (yüzer mi, tırmanır mı, ceset taşır mı) [K24][K31].
6. **Klasik RTS şeması** ve tam tuş değiştirme.

---

## 5. Plan modu: Showdown, Shadow Mode, Quick Action, Command Mode

### 5.1 Karşılaştırma

| Oyun | Adı | Zaman | Karakter başına eylem | Çıkınca ne olur | Tek tek tetikleme | Silme |
|---|---|---|---|---|---|---|
| DWDA (2001) | Quick Action | Akar | Önceden programlanmış bir eylem (ör. Cooper'ın 3 kurşununu 1–3 hedefe dağıtmak) | Tuşla anında çağrılır | Var | (Belirsiz) |
| D2 (2006) | Quick Action | Akar | **Karakter başına 5 komut** kaydedilir | Hemen uygulanmaz, çağrılınca | (Belirsiz) | (Belirsiz) |
| Helldorado | Kombo eylem | Akar | **İki karakterin ortak özel hareketi**, her ikili için kombinasyonlar (toplam 15) | | | [K46] |
| ST | Gölge Modu | **Durur** | 1 eylem | **Plan saklanır.** Enter ile hepsi, 7–0 ile tek tek | Var | V: sıfırla |
| D3 | Showdown | **Durur** (Desperado'da akar) | 1 eylem (hareket emri de olabilir, hedef noktada siluet görünür) | **Plan saklanır.** Shift ile çık, doğru anı bekle, Enter ile uygula | **Q–T** | **J–'** tek, **Backspace** hepsi |
| SG | Gölge Modu | Durur | 1 eylem | Plan saklanır | **Gölge modunda eylemleri seçip sadece onları uygulama** | Var |
| CO | Command Mode | Durur | **"Bir dizi emir"** [K42] (resmî SSS: farklı birimlerin eylemlerini sıraya koyup aynı anda yaptırma [K41]) | | (Belirsiz) | (Belirsiz) |
| P41 | Taktik duraklama | **Sadece yavaşlar** [K45] | 1 eylem. İnceleme "birden çok eylem sıralayamamak" eksikliğinden yakınıyor [K44] | | | |
| **Biz** | Plan Modu | Durur | 1 emir | **Space'e basınca hepsi hemen uygulanır, plan saklanmaz** | **Yok** | Sağ tık (seçili karakterin emri) |

Kaynaklar: [K16][K31][K34][K41][K42][K44][K45][K46].

### 5.2 D3 Showdown'un ayrıntılı kuralları [K16]
- Shift ile açılır, zaman **hemen** durur. Desperado zorluğunda durmaz, zaman akmaya devam eder. Özel zorlukta "Showdown'da duraklama" ayrı bir anahtar. Ancak hesaplanan zorluk Desperado çıkarsa bu anahtar açılamaz [K11].
- Planlanabilenler: **yetenekler** (para atışı yere, yakın dövüş düşmana hedeflenir) ve **hareket** (yere tıkla, karakterin silueti görünür).
- **Hareket eden hedef sorunu:** Planlarken yanında olan devriye, plan tetiklenince uzaklaşmış olabilir. Karakter ona ulaşmak için yürür ve çoğu zaman yakalanır. Rehberin tavsiyesi: düşman tekrar menzile girene kadar tetiklemeyi bekle. Yani **plan, hedefe kilitlidir, konuma değil**.
- Showdown'dan çıkmak planı silmez. Plan **bekletilir** ve oyuncu doğru anı gözleyip Enter'a basar.
- Kullanım sınırı yok, her zorlukta sınırsız. Alarm sırasında da kullanılır: zamanı durdurup hedef seçmek ya da saklanacak yer bulmak için.
- Bilinen pürüz: Kuyruk bitmeden modu yeniden açınca eylemlerin iptal olması (`01` dokümanında eleştirmenlerden aktarılmıştı).
- ST notu: Eşzamanlı saldırıda karakterleri hedeflerine **eşit uzaklığa** yerleştir, yoksa biri önce vurur ve diğer düşman görür. Eylemden sonra karakterler boşta kalır, cesetleri taşımayı unutma [K29].
- P41 notu: Yetenek animasyonlarının süreleri farklı olunca eşzamanlama bozuluyor [K44]. **Ders: eşzamanlı planlarda "vuruş anı" hizalanmalı ya da arayüz her eylemin süresini göstermeli.**

### 5.3 Plan modunda ölüm süreleri: neden önemli
D3 ve SG'de her öldürme yönteminin bir **"ölme süresi"** var. Bu sürede kurban ayakta can çekişir ve onu gören biri alarm verebilir. Bu süre plan modunda hangi düşmanı kimin vuracağını belirler:

| Eylem | Süre | Kaynak |
|---|---|---|
| D3 Cooper bıçak / yumruk | 2 sn | [K6] |
| D3 Cooper fırlatılan bıçak | Kurban 4,4 sn can çekişir | [K6] |
| D3 Cooper tabanca | 5,1 sn | [K6] |
| D3 McCoy şırınga / kloroform | **4,1 sn** (yavaş) | [K7] |
| D3 McCoy Buntline (dürbünlü tabanca) | 3,9 sn | [K7] |
| D3 Hector balta / yumruk | 2,1 sn | [K8] |
| D3 Hector ayı kapanı | 5,4 sn | [K8] |
| D3 Kate tekme | 3 sn | [K9] |
| D3 Isabelle yumruk / orak | 3 / 3,6 sn | [K10] |
| ST Yuki hançer | 3 sn | [K32] |
| ST Aiko saç tokası | 2 sn | [K32] |
| ST Hayato shuriken | Kurban 4 sn can çekişir. Cesedi düşmeden kucaklamak süreyi kısaltır | [K32] |
| SG çoğu karakter yakın dövüş | **5 sn** | [K34] |
| SG Toya, Suleidy | **2,5 sn** | [K34] |
| SG Gaëlle (geliştirilmiş "Load Kanol") | **2,2 sn** (en hızlı) | [K34] |
| SG Teresa uzak atış | Kurban 5,8 sn | [K34] |

**Ders:** "Hızlı öldürür" ile "yavaş öldürür" arasındaki fark, karakterleri birbirinden ayıran en ucuz ama en etkili ayardır. Bizde Leyla'nın şapka iğnesi "hızlı" diye tarif ediliyor. Bunu sayıyla ve HUD'da görünür yapmak gerekiyor.

---

## 6. Düşman görüşü

### 6.1 Koni bölgeleri: oyunlar arası

| Oyun | Bölgeler | Kural |
|---|---|---|
| C2/C3 | 1) En koyu yeşil (yakın): **her zaman** görür, kılıklıyı da tanır (Casus hariç). 2) Orta yeşil: emekleyen ya da kılıklı komandoyu **görmez**. Gündüz görevlerinde son bölge budur. 3) En açık yeşil: **sadece gece**, ışık yoksa göremez. Keskin nişancıların tek bölgesi var, konisi daha dar ve daha uzun. Rütbesi senin kılığından yüksek olan düşman seni ikinci bölgede de tanır [K36] |
| ST | Koni yok / koyu yeşil (çömel) / açık yeşil (yasak) / noktalı (çalı). Gece koyu bölge genişler, ışık parlak bölge yaratır [K1] |
| D3 | Düz renk: tam görüş. **Çizgili açık renk:** "tam göremediği" alan. Ya uzak mesafe ya da duvarlar ve engeller yüzünden kısmen kapalı alan. Çömelince görünmezsin [K18] |
| SG | Aynı mantık. Ek: **çalının sadece içinde değil, arkasında çömelen karakter de çoğunlukla görünmez** [K34]. Suleidy'nin oluşturduğu çalı, düşman konisinin çizgili alanını genişletir [K34] |
| CO | **Yüzüstü** sürünen karakter koninin çizgili alanında görünmez [K41]. Gece görüş alanı küçülür [K41] |
| Biz | FOV 80°, menzil 12 m (elit 14), 6 m'den sonrası çizgili, çömelen görünmez. Alçak engel çömeleni gizler |

### 6.2 Koni rengi = düşmanın durumu

| Renk | DWDA [K46] | ST [K29][K30] | D3 [K18] | C2 [K36] |
|---|---|---|---|---|
| Yeşil | Sakin | Sakin | Sakin | Sakin |
| Pembe | **Kate'e çekilmiş** | **İlgilenmiş** (yem ya da hayvan sesi, daha az şüpheyle yaklaşır) | (Belirsiz) | Sigaraya giden düşmanda **altın sarısı çizgi** |
| Sarı | Şüpheli | Arama modu | Tetikte (sarı): görüş alanındaysan hemen çık ya da çömel | Mavi çizgi kırmızıya döner = tespit dolumu |
| Turuncu | | | **Alarm verildi.** Çana ya da arkadaşa koşmasına gerek yok, alarm hemen düşer. Görüyorsa ateş eder. Sivil turuncuda kaçar | |
| Kırmızı | Seni gördü | Alarm | | Alarmda kalıcı kırmızı: anında görür |
| Siyah | **Mia'nın üfleme okuyla çıldırmış** | | | |

**Ders:** Koni rengi, düşmanın **ne yapacağını** tek bakışta söyler. Biz de en az şu renkleri ayırmalıyız: sakin, ilgilenmiş (yeme gidiyor), şüpheli ya da arıyor, alarm. "Feneri yakmaya gidiyor" ve "koşucu" durumları da renk ya da simge alabilir.

### 6.3 Yükseklik
- **D3:** Düşmandan **yüksekteysen**, sadece ayakta durursan görülürsün. Çömelmek yeter. Yani yükseklik, yakın mesafede bile çizgili bölge etkisi yaratır. Merdiven, sarmaşık, iç merdiven ve balkonlarla yükseğe çıkılır. Yüksekteki karakter **aşağıdaki düşmanın üstüne atlayarak** onu indirir [K17].
- **ST:** Hayato, Yuki, Aiko aşağı atlar. Altında düşman varsa doğrudan saldırır. **Atlayarak saldırı normal yakın dövüşten hızlıdır** [K32].
- **SG:** Bütün karakterler, doğrudan altlarındaki düşmana atlayarak indirme yapabilir. Fare düşmanın üstüne gelince kırmızı kafatası simgesi çıkar. Kurban başka birinin görüşündeyse yakalanırsın. Ama **diğer düşmanın konisi oraya dönmeden cesedi kaparsan** yakalanmazsın [K34].
- **Yüksekteki nöbetçi:** C2'de keskin nişancının konisi dar ve uzun [K36]. SG'de **Iudex** sabit durur ve en uzun koniye sahiptir [K34]. D3'te yüksekte duran pançoyu Buntline ile vurmak çoğu zaman fark edilmez, cesedi de bulunmaz [K26].
- **Atış ve yükseklik:** ST'de Takuma'nın tüfeği en iyi kulelerden kullanılır, mermi sandıkları çoğunlukla kulelerin yanındadır [K32][K33].

### 6.4 Işık ve gece
| Oyun | Kural |
|---|---|
| ST | Gece koniler kısa. Küçük ışık kaynakları ve düşmanların taşıdığı **meşaleler söndürülebilir**. Sönen ışık **uzaktan fark edilir** ve ilk gören düşman gidip yeniden yakar. Bu hem riskli (istenmeyen misafir) hem fırsat (devriyeyi pusuya çekme) [K30]. Aiko kılıktayken meşale söndürebilir ve bu kılığını bozmaz [K32][K33] |
| D3 | Fener taşıyan devriye çeşitleri var: basit muhafız, panço ve Uzun Palto'nun "fenerli" sürümleri (oyunun yaratma kodlarında ayrı birimler) [K13]. Bataklık meşalesi gibi etkileşimli ışıklar var [K13]. Işığın söndürülmesi D3'te ST kadar merkezi değil [Belirsiz] |
| SG | Bir rozet: "gece görevinde en az 20 farklı ışığı söndür" [K35]. Quentin'in oltası meşale söndürür. Quentin'in **Altın Kafa** yemi gece **parlayıp küçük bir ışık kaynağı** olur [K34]. Pinkus, meşale taşıyan bir düşmanı ele geçirirse meşale ışık olarak kalır. Ele geçirilmiş bedenle meşale söndürmek diğer düşmanları **şüphelendirir** [K34] |
| C2 | Üçüncü (gece) bölgesinde ışık yoksa göremez [K36] |
| CO | Gece görüş alanı küçük [K41] |
| Biz (v0.3) | Fenerler söndürülür, muhafızlar fark edip yeniden yakar (kişiliğe göre fark etme mesafesi). Işıklı noktada görünürlük hesaba katılıyor |

**Eksik olan:** taşınan, hareket eden ışık (fenerli devriye). Işığın konide görsel olarak her zaman parlak bölge çizilmesi. Gece/gündüz aynı haritanın iki sürümü.

### 6.5 Hava, zemin ve ayak izi
| Oyun | Kural |
|---|---|
| ST | **Karda ayak izi.** Düşman izi bulursa arama moduna geçer ve izi takip eder. **Kılıktaki Aiko'nun izi şüphe uyandırmaz.** İzler bilerek düşmanı uzak bir yere çekmek için kullanılır. Bazı haritalarda karakteri binanın etrafından dolaştırmak gerekir, yoksa kara basar. Sandıklar gibi "kar dışı" zeminler güvenli [K30][Topluluk]. İz takip eden düşman, "geri sarma" fikrini istismara açtığı için o fikir kesildi [K1] |
| SG | **Kumda ayak izi.** Düşman koşarak takip eder ve araştırır ama **alarm vermez**. Sadece yeme gelen tipler (Acolyte, Kindred) takip eder, diğerleri kısa süre bakar ama yerinden kımıldamaz [K34] |
| C2 | Özellikle yumuşak zeminde ayak izi bırakılır ve düşman takip eder [K36] |
| CO | "Bazı zeminlerde komandolar düşmanın fark edebileceği ayak izi bırakır" [K41] |
| D3 | Ayak izi sistemi D3'te öne çıkmıyor [Belirsiz] |
| Yağmur, çamur | Bu oyunlarda yağmurun sesi bastırması ya da görüşü düşürmesi gibi bir kurala **kaynaklarda rastlamadım**. Yağmur görsel kalıyor gibi [Belirsiz] |

**Bizim için:** 1920'ler İstanbul'unda kar (kış görevi), ıslak rıhtım tahtası, kömür tozu, un çuvalı tozu, çamurlu arka sokak "iz bırakan zemin" olarak doğal duruyor. İz bir **yem** olarak da kullanılabilir (ST ve SG'deki gibi).

### 6.6 Çalı ve kesin örtü
- ST: Çalıda çömelen karakter, düşman yanında dursa bile görünmez. Düşman **sadece arama ya da alarm modunda** çalıları arar [K30].
- ST: Bina içi en güvenli yer, ama girip çıkma animasyonu zaman alır. Takviye kuvvet çıkan binaya saklanma [K30].
- ST: Düşman karakterin suya atladığını görmediyse sudaki karakter görünmez [K30].
- SG: Yem sesi bir çalının içinden çıkarsa düşman çalıya yavaşça yaklaşır, birkaç saniye kontrol eder. Kontrol ederken bakışı çalıya odaklanır ve **konisi çok küçülür**. Ama çalıya girdiği an içindekini görür [K34].
- SG: Çalıda karakterlerin birbirini itmesi kaldırıldı (çarpışma kutusu yok) [K34].

### 6.7 Alan ve görüş kontrol araçları
- **Göz işareti** (ST, D3): Yere sağ tık basılı tutulur. O noktaya bakan bütün düşmanlar kesikli sarı çizgiyle işaretlenir. Bakmayı bırakınca çizgi kaybolur. Sınırsız düşman işaretlenebilir. "Yasak bir eylemi yapacağın noktanın gerçekten güvenli olup olmadığını anlamanın en iyi yolu" [K18][K31].
- **Tek koni kuralı** (D-7): Aynı anda tek bir düşmanın konisi görünür. Göz işareti bu kuralı bozmadan "bir noktayı kim görüyor" sorusunu cevaplar.
- Bizde V tuşu bütün konileri açıp kapatıyor. Bu, tasarım dersi D-7'ye ters. Hata ayıklama için iyi ama oyunda tek koni + göz işareti daha doğru.

### 6.8 Görüş hattı ve kör etme
| Etki | Oyun | Kural |
|---|---|---|
| Parfüm | D3 Kate | Yarıçap 2 içindekileri hapşırtır, 4 sn kör eder, görüşü önündeki küçük alanla sınırlar. Bekleme 10 sn, sınırsız. **Kör edilen düşmana yakın dövüşle saldırmak başarısız olabilir, bütün duyularını kaybetmez.** Etki bitince bir süre sarı (tetikte) kalır ama alarm vermez. At ya da öküze atılırsa kaza başlatır [K9][K22] |
| Doktor çantası | D3 McCoy | Yere bırakılır. Onu ilk gören düşman gelir, açar, mekanizma onu kısa süre kör eder (sadece önü görür) [K7] |
| Hapşırtma tozu | ST Aiko | Küçük yarıçap. Görüşü birkaç saniye çok küçültür, sonra yavaşça normale döner. **Samuraylarda da işe yarar.** Defalarca kullanılsa da alarm verdirmez. Sınırsız [K32][K33] |
| Kül oku | SG Teresa | Menzil 35, süre 5 sn, bekleme 10 sn. Konisi çok kısalır ve biraz daralır, **konisini oynatmayı da bırakır**. Önceki oyunların aksine üst düzey düşmanlarda süre kısa [K34][K35] |
| Zaman dondurma | SG Afia | Menzil 12, görüş hattı gerekmez. Basit düşmanda 5,5 sn, diğerlerinde 2,75 sn. Bekleme 10 sn. Donmuş düşman hiçbir şeye tepki vermez ve **sağırdır** (oyundaki tek sağırlaştıran yetenek). Donmuş muhafızı görmek alarm vermez. **Tespit edildikten hemen sonra dondurulursa alarm engellenebilir** [K34][K35] |
| Duman | C2 | Doğru kullanılan sis bombası en yakın bölgede bile görüşü keser [K36] |
| Biz | Leyla kolonya | 3 m içindekileri 4,5 sn kör eder |

---

## 7. Tespit, alarm ve takviye

### 7.1 Tespit dolumu ve zorluk çarpanları (D3) [K11][K21]

| Zorluk | Normal tespit hızı | "Şiddet" tespit hızı | Not |
|---|---|---|---|
| Acemi | 0,7 | 0,9 | |
| Orta | 1,0 | 1,4 | Temel değer |
| Zor | 2,8 | 3,5 | |
| Desperado | 10 | 10 | Neredeyse anında görülürsün |

- "Şiddet" tespiti: Düşman **bir saldırıyı ya da şiddet eylemini** görürken dolum daha hızlı [Topluluk yorumu, tablo başlığından]. Biz de "saldırı görülürken dolum çarpanı" eklemeliyiz.
- Koni boyu zorlukla değişmez, sadece dolum hızı değişir (D-5).
- ST'de ayaktaysan ve düşman sana kilitleniyorsa, görüş alanından çıkana kadar karakterin yavaşlamış gibi hissedilir. Bu ağır çekimin etkisi [K30].

### 7.2 Alarm katmanları

| Oyun | Katmanlar | Ayrıntı |
|---|---|---|
| D3 | Sakin → Tetikte (sarı) → Alarm (turuncu) | Alarm **sadece karakterlerin bulunduğu bölgede** tetiklenir, bütün harita değil. En yakın düşmanlar saldırır, uzaktakiler alarm yerine yürür. **Takviye** haritada kırmızı çan simgesiyle işaretli binalardan, tren vagonlarından çıkar. **Simgenin üstüne gelince kaç kişi çıkacağı yazar** (ör. 4). Takipten kurtulup saklanırsan bir süre sonra sarıya, sonra yeşile dönerler. Çalılar ve diğer saklanma yerleri **aranabilir** [K18] |
| ST | Sakin → ilgilenmiş (pembe) → arama (sarı) → alarm (kırmızı) | Alarmda geniş bir alandaki düşmanlar cesedin ya da son görülen konumun yanına koşar. Yakındaki evlerden takviye çıkar. **Kapının üstüne gelince kırmızı ünlem çıkıyorsa o ev takviye barındırıyor.** Takip modundaki düşmanlar çalıları arar ve binalara girer. Binadaki karakter savunmasızdır. Haritada ceset bırakmadıysan takviye aramayı daha çabuk bırakır [K30] |
| SG | Benzer | Alarm önceki oyunlardan **çok daha az cezalandırıcı.** Kaçıp saklanacak çok araç var. **Takviye, alarm bitince üslerine geri döner**, kalıcı devriye olmaz [K34]. **Çanlı Muhafız (Bellguard):** Sırtında dev çan taşır. Seni görünce saldırmak yerine çanı yere çakıp çalar. Bu, normalden daha çok muhafıza ulaşır ve binalardaki takviyeyi de uyandırır [K34] |
| C2 | Sakin → alarm | Cesedi bulan önce inceler, ceset kaybolur, "ALARM!" diye bağırır. Bağırışı duyanlar gelir, sarı soru işaretiyle etrafa bakar, bir şey bulamazsa yerine döner [K36] |
| CO | Yerel alarm | Daha az öldürücü tipler (tamirci, katip) de **yerel alarm** verebilir [Topluluk özeti, K42 civarı arama sonucu] |
| P41 | | Alarmdaki düşman "röntgen gibi" görüyor eleştirisi. Bir an önce çalıda gizlenen partizanları vuruyor [K44] |
| Biz (v0.3) | Bağırış (yerel) → koşucu çana gider → çan çalarsa genel alarm. Çan ipi kesilebilir | Türün önerdiği "müdahale penceresi" bizde var |

### 7.3 Arama davranışı
- D3: Arama oyunun **tek rastgele** kısmı. Oyuncu dinamik tepki verir, bazen bedava indirme yakalar [K2].
- ST: Takip modundaki düşman çalı arar, binaya girer [K30].
- SG: Çalı kontrol eden düşmanın konisi küçülür (yukarıda).
- Arama bitince dönüş: D3'te yeşile, ST'de bir süre aradıktan sonra yerine [K18][K30].
- Biz (v0.3): Dağıtılmış arama, saklanma yerleri dahil. Burada **tohumlanmış rastgelelik** kullanılmalı ki aynı kayıttan yüklenince aynı arama tekrarlansın ya da bilerek farklı olsun. Bu bir tasarım kararı: D3 aramanın rastgele olmasına izin veriyor (D-21).

### 7.4 Tespitten sonra kurtarma yolları
| Araç | Oyun |
|---|---|
| Ağır çekim + kaçış | ST, D3, SG |
| Tespit eden düşmanı dondur, görüşünden çık | SG Afia [K34] |
| Çana koşanı yolda indir | Biz (v0.3), SG'de çanlı muhafız benzeri |
| Alarmı başlatmadan öldür (ilk saniyede) | D3: Düşman, Isabelle'in kendisine bağladığı karakteri fark ettiği an vurursa **kendisi ölür, alarm vermez ve cesedi şüphe uyandırmaz** (ruh bağı yan etkisi) [K10] |
| Alarm bölgesini terk edip saklan | D3, ST, SG |

---

## 8. Ses

### 8.1 Ses yarıçapları (D3) [K6–K10]

| Eylem | Ses yarıçapı | Menzil |
|---|---|---|
| Hector ayı kapanı | 2 | — |
| Cooper bıçak / yumruk, McCoy şırınga / kloroform, Hector balta / yumruk, Kate tekme, Isabelle yumruk / orak | **3** | 0,5–1,2 |
| Kate Derringer (neredeyse sessiz tabanca) | 3 | 9 |
| Cooper sahte para (bakış çevirme) | 4 | 12 |
| McCoy Buntline (uzun namlulu dürbünlü tabanca) | 4,5 | **55** |
| Cooper fırlatılan bıçak | 6 (yakın dövüşün iki katı) | 12 |
| Hector ıslık (çekme) | 10 | — |
| Cooper tabanca | **18** | 17 |
| Hector kısa namlulu av tüfeği | **18** | 12 (koni şeklinde hasar) |

### 8.2 Ses yarıçapları (SG) [K34]

| Eylem | Ses | Menzil | Bekleme |
|---|---|---|---|
| Mr. Mercury "Çapa yukarı" (yüzeye çıkma) | 2 (saldırırken 5,5) | 12 | 5 sn |
| Pinkus ele geçirme | 3 | (kontrol menzili 24) | — |
| Pinkus para | 3,5 | — | 9 sn |
| Gaëlle top atışı | 4 | 17 | — |
| Afia ışınlanma | 5,5 (sadece düşmana saldırırsa, kurbanın etrafında) | 8 | 5 sn |
| Gaëlle havai fişek (çekme) | 6 (geliştirilince 8) | 12 | 12,5 sn |
| Teresa uzak atış | 7 (**kurbanın etrafında**) | 35 | Mermi geri alınmalı |
| Toya kuş sesi (çekme) | 10 | — | 10 sn |

### 8.3 Ses kuralları
- **Önizleme:** D3'te yetenek hedeflenirken zeminde ses dairesi çizilir. **Dairenin içindeki düşmanlar vurgulanır** (mavi) [K18][K22]. Bu, "kim duyacak" sorusunu atıştan önce cevaplar. CO'da da ses dalgası görselleştirmesi övülüyor [K42].
- **Sesin merkezi:** ST'de Takuma'nın tüfeğinin sesi **sadece atış noktasında** duyulur [K32]. ST'de Hayato'nun shuriken sesi **hedefin etrafında** [K33]. SG'de Teresa'nın atış sesi hedefin etrafında, bu da keskin nişancıyı daha kolay fark edilir yapıyor [K34]. **Bu bir tasarım kolu:** ses atıcıda mı, hedefte mi? İkisi farklı oyun yaratır.
- **Dikkat dağıtmada "gerçek konum":** Düşmanlar her zaman sesin **gerçek** çıktığı yere bakar. Hector'un ıslık çaldığı yer, paranın düştüğü yer [K10].
- **Koşmak ses çıkarır** (bütün oyunlar). D3 rehberi: "düşmana yakınken koşma, çömel" [K18]. Biz: koşarken 0,5 sn'de bir 3,5 m ayak sesi. İyi.
- **Ceset sürükleme sesi:** SG'de ceset taşımak hızlandı ama **sürüklemek ses çıkarır** [K34]. ST'de de Yuki ve Aiko sürüklerken biraz ses çıkarır [K32].
- **Partisans 1941 dersi:** Sesin ne kadar uzağa gittiği gösterilmeyince oyuncu kafası karışıyor. Bir taraftaki çatışma diğer uçtaki Almanlar tarafından duyulmuyor ama oyuncu bunu önceden bilemiyor [K43]. Sesin yarıçapını **her zaman** göster (D-19).

### 8.4 Dikkat dağıtmanın güç basamakları (bütün oyunlar)

| Basamak | Ne yapar | D3 | ST | SG | C2 | Biz |
|---|---|---|---|---|---|---|
| 1. Bakış çevirme | Düşman sadece **bakar**, gelmez | Sahte para (5 sn, bekleme 9) | Taş (5 sn, bütün düşmanlar) | Pinkus parası | Duvara yumruk | **Yok** |
| 2. Bakış kilitleme | Bakış bir noktaya **uzun süre** sabitlenir | Flört (Kate, kılıkta) · Stella kedisi (6 sn) | Aiko sohbet (**süresiz**, iptal edene kadar) · Kuma (çok uzun) | Pinkus sohbet (süreli, bekleme var) | Baştan çıkarıcı · Casus konuşur | **Yok** (Leyla'nın planında var) |
| 3. Noktaya çekme | Düşman **sesin geldiği noktaya yürür** | Hector ıslık (ses 10, bekleme 6) | Yuki flüt · Kuma | Toya kuş sesi, Gaëlle havai fişek | Yem radyosu (Decoy) | Haldun nara, Hilmi çalar saat |
| 4. Nesneye çekme | Düşman bir **nesneyi görür**, yanına gider, alır | McCoy çantası (gelir, açar, kör olur) | Mugen sake şişesi (alır, **yerine döner**, şişeyi geri almak için onu indirmen gerekir) | Quentin Altın Kafa (alırken **hiçbir şeye tepki vermez**) | **Sigara paketi** (alır ve yerine döner, zaten sigarası olan gelmez) | **Yok** |
| 5. Uzaklaştırma | Düşman **ters yöne** yürür | — | — | Suleidy "Gezinme tozu" (grubu bölebilen tek yetenek) | Casus emri | Yok |
| 6. Kör / dondur | Görüşü kapatır | Parfüm, çanta | Hapşırtma tozu | Kül oku, zaman dondurma | Duman | Kolonya |
| 7. Doğrudan kontrol | Düşmanı oyuncu yönetir | Isabelle zihin kontrolü | — | Pinkus ele geçirme | Casus subay kılığında **emir verir** (yürü, şuraya bak) | Yok |

Kaynaklar: [K6–K10][K32][K33][K34][K36][K40].

**Kural:** Basamak yükseldikçe güç artar ama **etkilenmeyen düşman tipi** de artar. Bakış çevirme (1) üst seviye düşmanlarda bile kısa süre çalışır. Noktaya çekme (3) ve nesneye çekme (4) sadece en basit tiplerde çalışır. Bu, bölüm 10'daki düşman tipi matrisinin temelidir.

**Ek kurallar:**
- ST flüt ve D3 ıslık: Düşman hedefe çok uzaksa ya da yol çok dolambaçlıysa **gelmez** [K32][K34]. SG'de kuş sesini ikinci kez çalmak, zaten gelen düşmanları **koşturur** [K34].
- Sake şişesi ve sigara: Birden çok düşman görse bile **sadece ilk fark eden** gelir [K33][K40].
- C2: Sigara düşmanın **çok yakınına** atılırsa geri alamazsın (o düşmanı indirmen ya da baştan çıkarıcı/casus ile almak gerekir) [K40].
- C2: Düşman bir engel yüzünden hedefe gidemiyorsa "boş ver" hareketi yapar. Yem çizgisi çıkmıyorsa ya gitmeyecek tiptir ya da yol kapalıdır [K36][K40].
- ST Kuma + tuzak: Kuma'ya gelen düşman **pembe** (ilgilenmiş) olur, flüte gelen ise **sarı** (arama). Pembe düşman daha az şüpheyle yaklaşır [K29].

---

## 9. Düşman davranışı ve iletişim

### 9.1 Davranış tipleri (rutinler)

| Tip | Tanım | Kaynak |
|---|---|---|
| **Sabit nöbetçi** | Yerinden hiç ayrılmaz, konisi sağa sola döner ya da sırayla iki yöne bakar | D3 [K18], ST [K29] |
| **Devriye** | Hep aynı rota, hep aynı işler (ör. bir arkadaşının yanında durup sohbet). Yürür, nadiren koşar | D3 [K18] |
| **İş yapan** | Çuvalı A'dan B'ye taşıyan gibi bir iş döngüsü | D3 [K17] |
| **Grup devriye** | 2–3 asker birlikte yürür. **Biri düşerse diğerleri anında alarma geçer.** Alan etkili yetenek ya da çok karakterli plan gerekir | ST [K29] |
| **Müfettiş** | Geniş alanda çok noktalı rota. **Yol boyunca bazı nöbetçileri kontrol eder, onlarla konuşur. Nöbetçi yerinde değilse arama başlatır, hatta alarm verir.** Sonraki görevlerde bu işi samuray da yapar | ST [K29] |
| **Muhafız eşliği** | Önemli bir hedefi takip eden, durduklarında hedefi görecek şekilde dizilen (genelde samuray) grup | ST [K29] |
| **Olaya tepki veren** | Önceden buluştuğu arkadaşının kaybolması ya da bir mahkûmun kaçması gibi olaylarla rotasını değiştirip aramaya başlar | D3 [K18] |
| **Sohbet eden çift** | İki muhafız konuşurken koniler sabit durur (D-5). SG: Biri ele geçirilirse diğeri bir süre sonra şüphelenir. Ele geçirilen beden geri gelirse "konuştuğum adam bu" diye aramayı bırakır | ST [K1], SG [K34] |

**Rota tipleri (D3 düzenleyicisi)** [K14]:
- **Döngü noktaları** (sınırsız): Düşman sırayla her noktaya gider, sonra başa döner. Noktada sadece bir sonraki noktaya döner ve hemen yürür.
- **Gidip gelme** (en fazla 2 nokta): Her iki uçta **kısa, sabit bir süre bekler** ve bu sürede **yaratıldığı andaki yöne** bakar.
- Her nokta **yürü** ya da **koş** olabilir. Hız, gidilen hedef noktanın tipine göre belirlenir.
- Bizim `RoutePoint` (bekleme süresi + bakış açısı) bunun genel hâli. Eksik olan: noktaya özel koşma, gidip gelme kısayolu, noktada "eylem" (sohbet, iş, sigara içme).

### 9.2 Tepki tablosu: neyi fark eder, ne yapar

| Uyaran | D3 | ST | SG | C2 | Biz (v0.3) |
|---|---|---|---|---|---|
| Ses | Döner, sonra gider [K18] | Gider (yem tipine göre pembe/sarı) | Gider | Döner, uygunsa gider | Var (kişiliğe göre) |
| Ceset (öldürülmüş) | Alarm | Alarm | Alarm. **Iudex görünce anında alarm** | İnceler, ceset kaybolur, "ALARM!" bağırır | Var |
| Bağlanmış arkadaş | Gelir, çözer. **Alarm çözdükten sonra** | (Belirsiz) | Gelir. **Yaklaşınca alarm** (çözmeden). Çözen düşman o sırada **hiçbir sese tepki vermez** | Gelir, çözer, yerine döner | Bağlama yok |
| Kaza cesedi | **Gidip bakar ama alarm vermez** [K10][K18] | Bir süre arar, sonra "kötü karması varmış" deyip bırakır [K30] | Alarm vermez. Kaza cesedini başka bir düşmanın önüne **atmak bile** alarm verdirmez (çoğunlukla) [K34] | — | Var (araştırır, alarm vermez) |
| Bayılan arkadaş ayılır | Saldıranı görmediyse alarm vermeden yerine döner [K22] | Ayılır, şaşkın dolaşır, sonunda yerine döner [K32] | (Belirsiz) | — | **Her durumda tetikte** olur, olduğu yeri araştırır |
| Kaybolan arkadaş | Arama başlatır [K18] | Müfettiş arar ya da alarm verir [K29] | Sohbet ortağı şüphelenir [K34] | — | Yoklama (v0.3) |
| Sönmüş ışık | (Belirsiz) | Uzaktan görür, gidip yakar [K30] | Ele geçirilmiş beden söndürürse şüphelenir [K34] | — | Var (v0.3) |
| Ayak izi | (Belirsiz) | Arama moduna geçer, izi takip eder [K30] | Koşarak takip, alarm yok [K34] | Takip eder [K36] | Yok |
| Tuzak | Uzun Palto fark eder ve söker [K8][K20] | — | — | Araçlar mayınları görmez [K36] | Yok |
| Kör edilme | Etki bitince bir süre sarı, alarm yok [K22] | Alarm yok [K32] | — | — | Var |
| Yerdeki eşya | — | Sake şişesini alır [K33] | Altın Kafa'yı alır [K34] | Sigara ve şarabı alır. **Düşman yerdeki mayını ve eşyayı göremez** (yem hariç) [K36] | — |

### 9.3 İletişim
- **ST asker:** Seni görünce hemen saldırır ve **yakındaki muhafızları yardıma çağırır** [K29].
- **ST sivil:** Dövüşmez. Bağırıp yakındaki muhafızları çağırır. Yakında muhafız yoksa **en yakın devriyeye koşup haber verir**. Bu doğrudan alarm değil, muhafızları **arama moduna** sokar. Her türlü yem ve şaşırtma sivilde işe yarar [K29].
- **D3 sivil:** "Dost olmayan" siviller şüpheli bir eylem görürse alarm verir ve öldürülebilir. "Dost" siviller hiçbir şeye tepki vermez, **gri koniyle** görünür ve saldırılamaz [K13]. Siviller de bir saldırı anını görürse alarm verebilir. Onların konisini de kontrol et [K17].
- **SG grup:** Başta aynı grupta olan düşmanlar, oyuncu onları ayırsa bile yem ve dikkat dağıtmaya **birlikte** tepki verir. (Gruptan uzaklaştırılmış bir düşman bile, diğerlerine atılan havai fişekle birlikte döner) [K34].
- **C2 köpek:** Görsel temas olmadan **yakındaki komandoyu sezer**, havlar ve ona koşar. Yakındaki askerler hemen alarma geçer. **Devriye, köpeğini takip eder** [K36].
- **C2 bağırış:** Cesedi inceleyen asker bağırır, bağırışı duyanlar da gelir [K36].
- **C2 alarm veremeyen asker:** İşçi kıyafetli, silahsız bazı askerler cesedi inceleyip yerine döner, alarm veremez [K36]. CO'da tamirci ve katip gibi az tehlikeli tipler **yerel** alarm verebilir.

### 9.4 Bayılma ve ayılma
- **D3:** Bayılan düşmanın başında yıldızlar ve **azalan sarı bir halka** çıkar. Halka bitince ayılır. Kalıcı çözüm **bağlamak**. Bayılanı öldürmek ya da uçuruma atmak da olur [K17]. Kate bayıltır ama **bağlayamaz** [K9]. Hector ve Kate, bağlamadan bayılan birini taşıyabilir. Hector bir ceset taşırken ikinci bayılanı bağlamadan alabilir [K8][K9].
- **ST:** Bayılan bir süre sonra ayılır, şaşkın dolaşır, sonra yerine döner [K32]. Bir oyuncu gözlemine göre **taşınırken süre işlemez**, sadece yerde yatarken azalır [Topluluk].
- **SG:** Pinkus bedeni terk edince düşman **bayılmış ve otomatik bağlanmış** olarak kalır [K35]. Gaëlle bayıltınca bağlama adımını atlar ve düşmanı topuna yükler [K34].
- **ST oyun içi bilgi:** Takuma hariç herkes bayıltabilir. "Bazen öldürmek yerine bayıltmak daha iyidir" [K32].
- **Biz:** Bayılma 45 sn, taşınırken süre durur (iyi, ST ile aynı). Ayılınca **her zaman** "muhafızlar tetikte" uyarısı çıkıyor. **Bağlama yok.** Bu en büyük eksiklerden biri (bölüm 25).

---

## 10. Düşman tipleri ve karşı-oyun matrisleri

### 10.1 Desperados III

| Tip | Davranış | Neye kanmaz / neyi görür | Nasıl indirilir | Kaynak |
|---|---|---|---|---|
| **Basit muhafız** (erkek/kadın, fenerli sürümleri var) | Devriye ya da nöbet | Her yeme kanar. **Kadın muhafız flörtten etkilenmez** | Herkes | [K13][K22] |
| **Haydut** (kürek, çekiç, kazma, balta taşıyan) | Silahı yok, yakın dövüş | — | Herkes. Zihin kontrolündeyken ateş etmek yerine **küreğiyle vurur** (etkisi silahla aynı, Uzun Palto'yu sendeletir) | [K10][K13] |
| **Panço** (2. görevden itibaren) | **Görev yerinden ayrılmaz.** Islık, doktor çantası ve diğer çekme yemlerine kanmaz. Sadece bakışını çevirir. **Kılığı görmez.** Erkek panço flörte kanar, kadın panço kanmaz. Zihin kontrolüne açık | Bakışını çevirip yandan/arkadan yaklaş. Önce yanındaki basit muhafızları çekip temizle | [K19][K22] |
| **Uzun Palto** (elit, 3. görevden itibaren) | **Kılığı görür, tuzağı fark edip söker.** Zihin kontrolüne ancak **sendelemişken** (vurulmuşken) açık. Gaz şişesinde bandanası onu korur, sadece kısa süre sendeler. Ruh bağıyla ölmez, sadece sendeler ve 1 can kaybeder | **Sadece Hector** baltayla öldürür (normalden uzun sürer) ya da yumrukla bayıltır. Diğerleri tabancayla vurunca **dizüstü çöker**, kırmızı bir çubuk azalır. **Çubuk bitmeden yandan ya da arkadan** bitir. Önden yaklaşma, kendini savunur | [K8][K10][K20] |
| **Bekçi köpeği** | **Kılığı görür** (Kate'in fazla yaklaşması kılığı bozar) | Islıkla çekilmez [Belirsiz]. Zihin kontrolünde **ısırır** (öldürür, Uzun Palto'yu sendeletir) ve **havlar** (ıslık gibi çeker) | [K9][K10] |
| **Dost olmayan sivil** | Şüpheli eylem görünce alarm, öldürülebilir. Zihin kontrolünde **çığlık atar**, bu çığlık **panço ve Uzun Palto dahil** herkesi çeker | | [K10][K13] |
| **Dost sivil** | Tepki vermez, gri koni, saldırılamaz | | [K13] |
| **Hayvanlar** | At: kızdırılınca **arkasındakine tekme atar**, bayıltır. Öküz/boğa: **önündekini boynuzlar**, öldürür. Tavuk. At ve öküz ölmez | Para (Cooper) ya da parfüm (Kate) ile kızdır, zihin kontrolüyle yaptır | [K6][K9][K10] |
| **Adlı düşmanlar** | Pançoya dayalı boss sürümleri | | [K13] |

### 10.2 Shadow Tactics

| Tip | Neye kanmaz | Nasıl indirilir | Kaynak |
|---|---|---|---|
| **Sivil** | Her yem işler | Bağırır, devriyeye koşar | [K29] |
| **Asker** (tüfekli, mızraklı, subay) | Her yem işler. Yalnız ya da 2–3 kişilik devriye | Herkes | [K29] |
| **Hasır Şapka** | Neredeyse bütün yemlere dirençli. Taş atınca bir an döner, hemen yerine bakar. **Sadece kılıktaki Aiko ve hapşırtma tozu** tam işler. Nadiren devriye gezer, çoğunlukla gözcü | Bakışını kısa süre çevirip geç ya da kör et | [K29][K33] |
| **Samuray** | **Bütün dikkat dağıtmalara kapalı** ama flüt ya da gürültüye bir an başını çevirir. **Aiko'nun kılığını tanıyan tek tip.** Shuriken, tuzak, kılıç kasırgası işlemez | **Sadece Mugen** yakın dövüşte ya da el topuyla öldürür. Başkası tabancayla vurur, samuray **dizüstü çöker** ve herhangi biri bitirir. Takuma'nın tüfeği ve patlayıcı bombası öldürür, uyku gazı bayıltır | [K29][K32][K33] |

### 10.3 Shadow Gambit [K34]

| Tip | Davranış | Kural |
|---|---|---|
| **Acolyte** | Temel muhafız | Dikkati dağıtılır, yemle çekilir |
| **Commissarius / Magistratus** | Acolyte gibi | **Çekilemez**, sadece kısa süre dikkati dağılır. Dondurma ve sohbet süresi kısa |
| **Iudex** | Hep **sabit**, **en uzun koni** | Çekilemez. Dikkat dağıtma süresi Commissarius'tan da kısa. **Ceset görünce anında alarm** |
| **Prognosticar** | Eski oyunlardaki samuray ve Uzun Palto'nun mirasçısı | **Doğrudan saldırı ya da üstüne dikkat dağıtma kullanmak**, onun karakteri "bağlamasına" yol açar. Bir gösterge dolar, dolarsa karakter ölür. Bu saldırının menzili **bütün harita**. Ama bağlarken **savunmasızdır** ve başka biri her saldırıyla onu öldürebilir. Çevresel kazalara (kaya, top) açıktır |
| **Kindred** | Hep **çift** ve birbirine bağlı | **İkisini yaklaşık 7 sn içinde** öldürmen gerekir. Yoksa ölen dirilir ve alarm verir. Biri ölünce diğeri soru işaretiyle şüpheli bekler (soru işareti diriliş sayacıdır). İkisi de ölmeden cesetler taşınamaz, gizlenemez |
| **Custodes** | Saldırmaz, etkileşime girmez | Öldürünce görevden çıkış kapısı açılır. Ölünce etrafındaki **bütün düşmanları etkisiz bırakan** bir enerji yayar |
| **Çanlı Muhafız** | Sırtında çan | Görünce saldırmak yerine çanı çalar. Normalden geniş alarm + bina takviyeleri |

### 10.4 Commandos (rütbe sistemi) [K36][K40]

| Rütbe | Kılık kuralı | Casus etkileşimi |
|---|---|---|
| **Asker** (keskin nişancılar dahil) | Kılıklı Casus'u **hiç** tanımaz (C3'teki SS seçkinleri hariç). Diğer kılıklı komandoları sadece **en yakın bölgede** tanır | Subay kılığındaki Casus ona **yürü** ve **şuraya bak** emri verebilir |
| **Teğmen** | Asker kılığındaki komandoyu tanır | Casus onu yürütemez, sadece baktırabilir. Bazen görev eşyası taşır |
| **Subay** | **Bütün komandoları istisnasız tanır** | Dikkati dağıtılamaz. Casus için en tehlikeli tip |
| **Gestapo Çavuşu / Ajanı** | En üst rütbe. Casus'u da tanır | Uzaktan vurmak ya da korumalarını temizlemek gerekir |
| **Araçlar** | Asker gibi görür. Kamyon saldırmaz, sadece görür. Zırhlı araç ateş eder ama rotasını değiştirmez. Alarm veremez ama patlamalarla askerleri çeker | |
| **Hayvanlar** | Köpek koku alır. Timsah ve köpekbalığı suda öldürücü. Fil, penguen, fok saldırmaz | |

**CO** [K41]: **Nöbetçi** (MP40, görev yerinden ayrılmaz), **Subay** (devriyelere komuta eder, Luger), az tehlikeli **tamirci, katip** (yerel alarm). Bazı düşmanlar ölünce cephane ve ilk yardım kiti düşürür.

### 10.5 Ortak örüntü: karşı-oyun matrisi (D3 örneği)

| Yetenek türü | Basit | Kadın basit | Haydut | Panço | Uzun Palto | Köpek | Sivil |
|---|---|---|---|---|---|---|---|
| Bakış çevirme (para) | Bakar | Bakar | Bakar | Bakar | **Kısa süre** bakar | (Belirsiz) | Bakar |
| Noktaya çekme (ıslık) | Gelir | Gelir | Gelir | **Gelmez**, bakar | Gelmez | **Gelmez** (Belirsiz) | Gelir |
| Nesneye çekme (çanta) | Gelir, kör olur | Gelir | Gelir | Gelmez | Gelmez | | |
| Flört | Kilitlenir | **Etkilenmez** | (Belirsiz) | Erkekse kilitlenir | Etkilenmez | — | Sivil bölgede kılıksız da olur |
| Kılık (Kate) | Görmez | Görmez | Görmez | Görmez | **Görür** | **Görür** | Şüpheli eylemi görür |
| Tuzak | Ölür | Ölür | Ölür | Ölür | **Fark eder, söker** | | |
| Gaz şişesi | Bayılır | Bayılır | Bayılır | Bayılır | **Kısa sendeleme** | | |
| Tabanca | Ölür | Ölür | Ölür | Ölür | **Dizüstü** (bitirilmeli) | | |
| Yakın dövüş (Hector) | Ölür | Ölür | Ölür | Ölür | **Ölür** (uzun sürer) | | |
| Yakın dövüş (diğerleri) | Ölür | Ölür | Ölür | Ölür | **Önden imkânsız** | | |
| Zihin kontrolü | Açık | Açık | Açık | Açık | **Sadece sendelemişken** | Açık | Açık |

Kaynaklar: [K6–K10][K19][K20][K22].

**Ana fikir (D-31 ile birlikte):** Her düşman tipi en az bir yetenek ailesini boşa çıkarır, ama her tipin **en az bir** çözümü vardır. SG bunu açık kadroya uyarlamak için "her karakter kombinasyonuyla çözülebilir" kuralına çevirdi.

---

## 11. Karakter yetenekleri

### 11.1 Yetenek kategorileri (bütün oyunlar)

| Kategori | Örnekler |
|---|---|
| Ölümcül yakın | Bıçak, balta, şırınga, orak, ninjato, katana, hançer, saç tokası, yay ipi (C3 Hırsız) |
| Ölümcül olmayan yakın | Yumruk, kloroform, tekme, bayıltma (ST'de Y tuşu) |
| Ölümcül uzak | Tabanca, tüfek, fırlatılan bıçak, shuriken, Teresa'nın ruh oku, zıpkın |
| Ölümcül olmayan uzak | Teresa ruh okunun bayıltan sürümü, Afia ışınlanmasının bayıltan sürümü, sapan (P41) |
| Alan öldürme | Av tüfeği (koni), kılıç kasırgası (en fazla 4 düşman), patlayıcı bomba |
| Alan bayıltma | Bataklık gazı (yarıçap 3,5), Takuma'nın uyku gazı (samurayları da bayıltır, ses yok, gecikmeli) |
| Tuzak | Ayı kapanı, tırmık (bayıltan), Yuki'nin tuzağı, Sapper mayını ve ayı kapanı (CO) |
| Dikkat dağıtma | Bölüm 8.4'teki 7 basamak |
| Görüş bozma | Parfüm, hapşırtma tozu, kül oku, duman |
| Kontrol | Zihin kontrolü, ele geçirme, casus emirleri |
| Bağlantı | Ruh bağı (Isabelle) |
| Hareket | Tırmanma, yüzme, kanca, ip, ışınlanma, top ile fırlatılma, oltayla çekilme |
| Ceset gizleme | Çalı tohumu (Suleidy), sandık (Quentin), "Aşağısı" (Mercury), top (Gaëlle) |
| Destek | İyileştirme, kilit açma, yankesicilik, mayın tespiti, araç kullanma, sabit silah |

### 11.2 Desperados III: tam liste

**Cooper** (lider, çok yönlü) [K6]

| Yetenek | Menzil | Ses | Süre | Bekleme | Mermi | Not |
|---|---|---|---|---|---|---|
| Bıçak (öldür) | 0,5 | 3 | 2 sn | — | — | |
| Yumruk (bayılt) | 1 | 3 | 2 sn | — | — | |
| Bıçak fırlat | 12 | 6 | kurban 4,4 sn | * | — | **Tek bıçak.** Geri alınana kadar yakın dövüşte sadece yumruk |
| Sahte para | 12 | 4 | 5 sn | 9 sn | — | Bakış çevirir. At ve boğaya atılırsa kaza |
| İki tabanca | 17 | 18 | kurban 5,1 sn | 12 sn* | 8 | **Aynı anda iki hedef.** Mermi ortak |

\* Tabanca kullanmak bıçak fırlatmayı 2 sn bekletir, bıçak fırlatmak da tabancaları 2 sn bekletir. Pasif: merdiven, sarmaşık ve ipe tırmanır, yüzer, bayılanı bağlar, bir cesedi ayakta taşır.

**Doc McCoy** (nişancı, teknik) [K7]

| Yetenek | Menzil | Ses | Süre | Bekleme | Mermi | Not |
|---|---|---|---|---|---|---|
| Şırınga (öldür) | 1 | 3 | 4,1 sn | — | — | Yavaş |
| Kloroform (bayılt) | 1 | 3 | 4,1 sn | — | — | |
| Colt Buntline | **55** | 4,5 | kurban 3,9 sn | 6 sn | 5 | Uzun menzil, oldukça sessiz |
| Doktor çantası | 5 | — | — | — | Tek çanta | İlk gören basit muhafız gelir, açar, kısa süre kör olur |
| Bataklık gazı şişesi | 8 | — | — | 6 sn | 2 | Yarıçap 3,5 içindekiler bayılır. Uzun Palto sadece kısa sendeler |
| Sargı bezi | 1 | — | — | 20 sn | Sınırsız | Kendine ya da dosta **+2 can** |

Pasif: sadece merdivene tırmanır, **kilit açar**, cesedi çömelerek taşır.

**Hector** (kas, tank) [K8]

| Yetenek | Menzil | Ses | Süre | Kurulum | Bekleme | Mermi | Not |
|---|---|---|---|---|---|---|---|
| Balta (öldür) | 1 | 3 | 2,1 sn | — | — | — | **Uzun Palto'yu öldürür** (daha uzun sürer) |
| Çekiç yumruk (bayılt) | 1 | 3 | 2,1 sn | — | — | — | Uzun Palto'yu bayıltır |
| Bianca (ayı kapanı) | — | 2 | kurban 5,4 sn | 1,1 sn | — | Tek | Düşmanlar göremez. İlk basanı öldürür. Geri alınmalı. **Uzun Palto fark edip söker** |
| Not-Bianca (tırmık) | — | 2 | 5,4 sn | 0,9 sn | — | Tek | Bazı görevlerde: bayıltan sürüm |
| Islık | — | **10** | — | — | 6 sn | — | Duyanlar Hector'un yerine gelir |
| Kısa namlulu av tüfeği | 12 | 18 | 5,1 sn | — | 18 sn | 4 | Hasar konisindeki herkesi vurur. 5. görevden itibaren |
| "İyi şey" (içki) | — | — | — | — | 20 sn | Sınırsız | **Sadece kendini** tam iyileştirir |

Pasif: merdiven, bayılanı bağlar, **iki cesedi taşır ve koşar**, cesedi kısa mesafe **fırlatır ve çarptığı düşmanı bayıltır**.

**Kate** (sızmacı, sosyal) [K9][K22]

| Yetenek | Menzil | Ses | Etki yarıçapı | Süre | Kurulum | Bekleme | Mermi | Not |
|---|---|---|---|---|---|---|---|---|
| Tekme (bayılt) | 1,2 | 3 | — | 3 sn | — | — | — | **Ölümcül yakın dövüşü yok, bağlayamaz** |
| Parfüm şişesi | 12 | — | 2 | 4 sn | — | 10 sn | Sınırsız | Hapşırtır, kör eder. At ve öküze atılırsa kaza |
| Flört | — | — | — | — | — | — | — | Kılıktayken erkek muhafızın (pançolar dahil) bakışını kendine kilitler. Sivil bölgede kılıksız da yapılır |
| Kılık | — | — | — | — | 3,6 sn | — | — | Görevde kılık bulunmalı. **Kalıcı**, eskimez. Uzun Palto'ya görünmek, köpeğe fazla yaklaşmak ya da **görülürken şüpheli bir şey yapmak** kılığı anında düşürür |
| Yemle çekme | — | — | — | 9 sn | — | 10 sn | — | Basit erkek muhafızı yerinden alıp kısa süre peşinden yürütür, pusuya götürür |
| Derringer | 9 | 3 | — | kurban 5,1 sn | — | 6 sn | 5 | Orta menzil, neredeyse sessiz |

Pasif: merdiven (sarmaşık ve ip yok), **yüzemez**, cesedi çömelerek taşır, **yankesicilik**.

**Isabelle** (mistik, kontrol) [K10]

| Yetenek | Menzil | Ses | Süre | Bekleme | Mermi | Not |
|---|---|---|---|---|---|---|
| Yumruk / Orak | 1 | 3 | 3 / 3,6 sn | — | — | |
| Ruh bağı | 10 | — | — | — | — | İki canlıyı bağlar: birine olan diğerine de olur. Uzaklık sınırsız, sadece işaretlerken menzilde olmalılar |
| Stella (kedi) | 14 | — | 6 sn | — | — | Kısa süreli dikkat dağıtma |
| Zihin kontrolü | 10 | — | — | — | 5 | **1 can kurban eder.** Kontrol yarıçapı 35. Yetenek kullanınca ya da menzilden çıkınca biter, hedef bayılır |
| Tatula otu | — | — | — | 10 sn | — | **+1 can** iyileştirir, zihin kontrolünü tekrar kullanmayı sağlar |

Pasif: merdiven, sarmaşık, ip, yüzme, bağlama, cesedi ayakta taşır.

**Ruh bağının kuralları (D3'ün en karmaşık sistemi)** [K10]:
- Etki aktarılınca bağ **kopar**. Cooper bağlı iki düşmana iki tabanca sıkarsa sadece ilk atışın etkisi aktarılır.
- Aynı anda ikisine olan etkiler (av tüfeği) iki yönde aktarılır, sonra bağ kopar.
- Kazayla ölen düşmana bağlı olanın cesedi de **şüpheli değildir**, ama yine araştırılır.
- Bayılanı boğmak ya da uçurumdan atmak onu öldürür, bağlı olanı da.
- Uzun Palto bağ yüzünden hiç ölmez, sadece sendeler ve 1 can kaybeder. İki Uzun Palto birbirine bağlanırsa birine 1 hasar diğerine 2 verir.
- Oyuncu karakteri bağlıysa, bağlı canlı ölünce karakter her zaman ölür.
- Atlar ve öküzler ölmez. Bağlı olan ölünce kızdırılmış gibi davranırlar (tekme, boynuz).

**Zihin kontrolünün kuralları** [K10]: İnsan ve köpek serbestçe yürütülür. **Şüpheli eylem** (saldırmak) birkaç saniye sürer, gören düşmanlar kontrol edileni öldürmeye çalışır. Başarılı olursa alarm olmaz, gözlemciler **"hain"** sanıp onu öldürür. Muhafız ateş eder, haydut kürekle vurur, Uzun Palto ancak sendelemişken kontrol edilir, sivil çığlık atar, köpek ısırır ya da havlar, at ve öküz tekme atar ya da boynuzlar.

### 11.3 Shadow Tactics [K32][K33]

| Karakter | Can | Ölümcül | Uzak | Dikkat dağıtma | Özel | Hareket | Ceset |
|---|---|---|---|---|---|---|---|
| **Hayato** (ninja) | 4 | Ninjato (hızlı, biraz ses) | **Shuriken**: tek, geri alınır, sadece doğrudan düşmana atılır, samuraya işlemez, ses hedefte, kurban 4 sn | **Taş**: düşmanlar 5 sn bakar, hasar vermez, çekmez. Hasır Şapka ve samurayda çok kısa | — | Kanca ve ip, sarmaşık, ip üstünde yürüme, yüzme, atlama | Ayakta taşır |
| **Mugen** (samuray) | **8** (diğerlerinin iki katı) | Katana (Hayato hızında, daha az ses). **Samurayı yenen tek kişi** | El topu (samurayı tek atışta öldürür) | **Sake şişesi**: tek, sadece ilk gören basit muhafız ya da sivil gelir, alır, yerine döner. Geri almak için onu indir | **Kılıç kasırgası**: alandaki herkesi öldürür (en fazla 4), ~3 sn, en uzun bekleme, samuraya işlemez | **Yüzemez, tırmanamaz** | **İki ceset taşır ve koşar.** Cesedi ve kayayı **yukarıya** (çatıya) atabilir. Kaya atarak kaza yaratır |
| **Yuki** (hırsız) | 4 | Hançer (3 sn, yavaş) | — | **Flüt / kuş sesi**: geniş yarıçap, birden çok düşmanı tam o noktaya çeker. Hasır Şapka ve samuray sadece bakar | **Tuzak**: değmesi yeter, ilk gireni öldürür, samuray hariç. Kurma emri iptal edilemez. Geri alınır | Tırmanma, ip, yüzme | Çömelerek sürükler, biraz ses |
| **Aiko** (kunoichi) | 4 | Saç tokası (2 sn), kılıktayken de kullanılır | — | **Kılıkta sohbet**: bakışı **süresiz** kilitler | **Hapşırtma tozu** (samurayda da işler, sınırsız). **Kılık**: hizmetçiden alınır ya da çamaşırdan çalınır. Kılıkta **koşabilir**. **Çömelmek ve tırmanmak kılığı bozar.** Meşale söndürmek, gong çalmak, eşya kullanmak, çaya zehir koymak kılığı bozmaz. Yakın dövüş, toz ve tabanca kılığı bozmaz **ama başka biri görürse bozar.** Samuray görürse kılık düşer ve alarm | Tırmanma, yüzme | Sürükler |
| **Takuma** (nişancı) | 4 | **Yakın dövüşü ve bayıltması yok** | **Tüfek**: oyunun en uzun menzili, **samurayı da** tek atışta öldürür, ses sadece atış noktasında. Sınırlı mermi, bazı haritalarda kule yanında sandık. Görev hedefi için yedek bir mermi | **Kuma (rakun köpeği)**: bir noktaya gönderilir, Takuma menzildeyken yeri değiştirilir. Etkinleşince bağırır, geniş alandaki basit muhafızları **çok uzun süre** kendine çeker | **Bomba**: uyku gazı ya da patlayıcı, ikisinden biri seçilir, sınırlı | **Atlayamaz, tırmanamaz, yüzemez** | **Taşıyamaz, sürükleyemez, atamaz** |

**Ortak:** Herkes merdivene çıkar, binaya ve çalıya saklanır. Mugen ve Takuma hariç herkes yüzer. Bir kaç görev sonra herkese **tabanca** verilir: sınırlı, görev içinde yenilenmez, sıradan düşmanı öldürür, samurayı dizüstü çöktürür (Mugen'inki öldürür). Herkesin bir **ilk yardım kiti** var (3 can, bir kez tam iyileşme. Mugen 3'ten fazla can kaybettiyse tam iyileşmez). Bazı eşyalar sadece bir karaktere özel: mermi sandığı Takuma'ya, kılık Aiko'ya, **zırh Mugen'e**.

### 11.4 Shadow Gambit [K34][K35]

**Genel farklar:** Görevler çoğunlukla 3 kişilik. **Bütün karakterlerin canı ve hızı aynı.** Ceset taşımak çok hızlandı ama sürüklemek ses çıkarır. İki ceset taşıyan karakter yok. Herkes yüksekten ceset atarak düşmanı bayıltabilir. Herkesin **tek mermili** çakmaklı tabancası var (en zor zorlukta boş başlar, haritada birkaç sandık). **Savaşta iyileşme yok.** Ölen karakter **belli bir süre içinde** dirilebilir, yoksa görev başarısız. Her dirilişte bu süre kısalır. Görevlerden kazanılan "Vigor" ile her karakterin bir yeteneği geliştirilir.

| Karakter | Hareket | Ceset | Yetenek 1 | Yetenek 2 | Geliştirme | Yakın dövüş süresi |
|---|---|---|---|---|---|---|
| **Afia** | Sarmaşık, merdiven. Yüzemez | Çömelerek | **Işınlanma**: menzil 8, ses 5,5 (sadece saldırırken), bekleme 5 sn. Işınlanırken dokunulmaz ve görünmez. Düşmana yönelirse bıçaklar. Yükseğe ancak düşmana yönelirken çıkar. Bayıltan sürümü var | **Zaman dondurma** (bölüm 6.8) | Büyük ışınlanma: menzil 17, duvarlardan geçer, görev başına 1 kez | 5 sn |
| **Toya** | Sarmaşık, merdiven, yüzme | Ayakta | **Katashiro**: çok kısa menzille yere ya da canlı bir hedefe iliştirilir, ses yok, tepki yok | **Gölge adımı**: Katashiro'ya **sınırsız menzilli** ışınlanma (merdivenden, sudan, binadan bile). Işınlanırken dokunulmaz. Saldırı kısmı 5 sn sürer. Bekleme 10 sn. + **Kuş sesi** (ses 10) | Işınlanınca Katashiro eski yerinde kalır | **2,5 sn** |
| **Suleidy** | Sarmaşık, merdiven, yüzme | Ayakta | **Örtü tohumu**: menzil 10, bekleme 5 sn. **İstediği yere çalı** yaratır, aynı anda tek çalı. Süresiz. İçine konan cesetler kaybolur. Canlı düşmanın dibine atılamaz. Görüş alanında yaratılırsa ~2 sn dikkat dağıtır. Konilerin çizgili alanını büyütür | **Gezinme tozu**: menzil 10, bekleme 5 sn. Düşman baktığı yönün **tersine düz bir çizgide** yürür. Grubu bölebilen tek yetenek | "Ters" sürüm: düşmanı **kendine çeker** | **2,5 sn** |
| **Quentin** | Sarmaşık, merdiven, yüzme | Çömelerek | **Hazine oltası**: menzil 12, çekme 2 sn, bekleme 5 sn. Cesedi (bağlamadan bile) sandığına çeker, **dostu kendine çeker**, kaza tetikler (kaya, sandık, top), **meşale söndürür**, mermi sandığı açar, Katashiro'yu ve Teresa'nın okunu geri getirir. Yükseğe uzanamaz | **Altın Kafa**: çanta/sake gibi nesne yemi. Gece **parlar**. Alan düşman alırken hiçbir şeye tepki vermez | Gıcırdayan midye: **sürekli** ses çıkarır, önünden geçen devriyeleri çeker | 5 sn |
| **Mr. Mercury** | Sarmaşık, merdiven, yüzme | Çömelerek | **Aşağı in**: istediği an "Aşağı"ya dalar, süresiz görünmez. Bir cesedin üstünde yapılırsa cesedi de yok eder | **Çapa yukarı**: menzil 12. Sadece **aynı yükseklik düzleminde** çıkar. Düşmana yönelirse öldürür ve cesedi gizler (bayıltan sürümü var). Çizgili alanda ya da saklanma yerinde çıkarsa görülmez. + Sir Reginald (balık) dikkat dağıtma | Dostlarını da "Aşağı"ya alır, sayı sınırsız | 5 sn |
| **Gaëlle** | **Tırmanamaz, yüzemez** | Cesedi **topuna yükler**, taşırken serbestçe hareket eder ve yetenek kullanır, ses yok | **Top atışı**: menzil 17, ses 4. Yüklü cesedi ya da **dostu** büyük bir yay çizerek fırlatır. Fırlatılan düşman ölmez. Kaza cesedi atılırsa gören alarm vermez | **Havai fişek**: menzil 12, ses 6 (8), bekleme 12,5 sn. Çok iyi bir çekme yemi. + Topa geri çek: görüş hattındaki dostu topa çeker | Load Kanol: düşmanı **bayıltmadan doğrudan topa yükler**, 2,2 sn | 5 sn |
| **Pinkus** | **Tırmanamaz, yüzemez** | Çömelerek | **Zihni okuma**: düşmanı ele geçirir. Başladığı noktadan **24 birimlik** bir alanda gezer. Bayıltır, bağlar, ceset taşır, başka bedene geçer, kilitli kapılardan anahtarsız geçer. Çömelemez, zıplayamaz. Saldırmak, meşale söndürmek, kaza tetiklemek, görev eşyasıyla etkileşmek **şüphe** uyandırır. Alarm çalarsa bedenin kontrolünü kaybeder. Bedenden çıkınca düşman bayılmış ve bağlı kalır | **Para** (ses 3,5, bekleme 9) · **Sohbet** (sadece bedendeyken, süreli, üst tiplerde kısa) | Bütün tipleri ele geçirebilir (Prognosticar önce ürkütülmeli) | 5 sn |
| **Teresa** | **Tırmanamaz, yüzemez** | Çömelerek | **Demir yargı**: menzil 35, ses 7 (kurbanın yanında), kurban 5,8 sn. Mermi sınırsız ama **oku gidip almak** gerekir. Bayıltan sürümü var | **Kül oku** (bölüm 6.8) | Oku herhangi bir karakter alabilir, kendiliğinden Teresa'ya döner | 5 sn |
| **Virgilio** (gizli) | | | Bütün karakterlerin setleri arasında geçiş yapar. Oyun bitip ilerleme %85'i geçince açılır | | | |

**Arketip etiketleri (SG):** Sızmacı, Öldürücü, Konum değiştirici, Ceset gizleyici, Casus, Keskin nişancı [K34][K35]. Oyun karakterleri bu etiketlerle tanıtıyor. **Bizim için:** Kadro seçimli görevler olursa (bizde Selim belli görevlerde var) bu etiketler oyuncuya hızlı bir "rol" fikri verir.

### 11.5 Commandos 2 [K38][K39]

| Karakter | Rol | Öne çıkan |
|---|---|---|
| **Yeşil Bere** | Kas | Bıçak, yumruk, çok hızlı bayıltma ve bağlama, neredeyse her kapıyı kırar, çok yüksekten atlar, direklere tırmanır, tellerde kayar. **Kumda ve karda kendini kürekle gömer, görünmez olur.** Varil, sandık gibi ağır yükleri kaldıran tek kişi. **Yem radyosu** (uzaktan açılıp kapanır) |
| **Keskin Nişancı** | Uzak | Görev başına sınırlı mermi. Direklere tırmanır. Sürücü yoksa sıhhiyeci |
| **İstihkâmcı** | Patlayıcı | Saatli ve uzaktan kumandalı bomba, el bombası, bazuka, alev silahı, mayın dedektörü. Mayınları bulur, söker, sonra kendisi kullanır. Ağır çantası yüzünden yavaş. Tank taretini ateşleyen tek kişi |
| **Sürücü** | Araç | Bütün kara araçlarını sürer ve tamir eder, sabit silahları kullanır, gaz bombası ve molotof atar, İstihkâmcıyla bubi tuzağı kurar. Asıl sıhhiyeci |
| **Dalgıç** | Su | Suyun altında sınırsız kalır, zıpkın tüfeği, şişme bot (takımı taşır), **fırlatma bıçakları** (topladıkça artar), kanca |
| **Casus** | Sosyal | Düşman üniforması (sınırsız süre), rütbeye göre emir verir, zehirli şırınga (sersemlet, bayılt ya da öldür), ceset taşır. Yumruk atamaz |
| **Hırsız** | Çevik | En küçük ve en hızlı. Duvara tırmanır, pencereden girer, kilit ve kasa açar, tekmeyle bayıltır ama **bağlayamaz**. C3'te yay ipiyle sessiz öldürür |
| **Baştan Çıkarıcı** | Sosyal + uzak | Ruj ve kıyafetle dikkat dağıtır, kılıkta serbest dolaşır ama general ve SS görünce saldırılır. Keskin nişancı tüfeği kullanır |
| **Viski** (köpek) | Destek | Düşmanlar ona saldırmaz. Komandolar arasında **eşya taşır**, düdükle çağrılır. Askerin yanına koşup havlar, kısa dikkat dağıtır. Mayın koklar |

**C2'ye özgü sistemler:** Envanter ve sırt çantası, düşman eşyasını yağmalama, eşyayı karakterden karaktere aktarma (D-15'te Mimimi'nin eleştirdiği şey), binaların içine ayrı pencereler, dürbünle düşmanın "yerinden ayrılmaz" olup olmadığını kontrol etme [K40]. **C3:** Herkes el bombası ve çoğu hafif silahı kullanır (rollerin bulanıklaştığı eleştirildi), ızgara biçimli envanter, **siper modu**: komandoyu bir kapıda ya da siperde bekletirsin, menzile giren düşmana elle kontrolden daha isabetli **otomatik ateş açar** (pusu ve savunma için) [K39].

### 11.6 Commandos: Origins [K41][K42]
Altı karakter (Yeşil Bere, Mühendis/İstihkâmcı, Keskin Nişancı, Sürücü, Denizci, Casus). Yeni ya da öne çıkan: İstihkâmcı **ayı kapanı** kurar. Yeşil Bere radyoyu yem olarak gizler [K42]. **Yağma basitleşti:** Düşmandan ya da ortamdan alınan eşya (cephane, ilk yardım kiti, üniforma) **envantere girmeden** doğrudan seçili karakterin yeteneğine eklenir. Araçlar (Opel Blitz, Kübelwagen, Jeep, Panzer III, bot) ve sabit silahlar (PAK 38, Flak, MG34). Çevresel öldürmeler ve toplanabilir ipuçları. 2 kişilik ortak oyun.

### 11.7 Partisans 1941 [K43][K44]
Kadro büyür, sahada 4 kişi, herkes **benzersiz ve ölürse görev biter**. Her karakterin **beceri ağacı** (ör. "bıçakla daha hızlı öldür", "bu silahla daha iyi isabet"). Zorin bıçak fırlatır, genç bir partizan sersemleten sapan, bir başkası kloroform, Fetisov makineli tabancayla koni şeklinde tarar, Vavara keskin atış yapar, Sanek kılık giyer. Şişe yemi ve kloroformlu şişe yemi. **Tel tuzaklı mayın** ile devriye yoluna pusu. **Siper bonusu**. Eşyalar karakterler arasında taşınır. **Üs:** yiyecek, malzeme, söylentiler, görev dışı operasyonlar ve silah özelleştirme. En zor zorlukta görev içi kayıt yok.

---

## 12. Can, hasar, iyileşme ve kaynaklar

### 12.1 Can (D3) [K11]

| Zorluk | Hector | Diğerleri | Hasar sonrası dokunulmazlık |
|---|---|---|---|
| Acemi | 6 | 4 | Var |
| Orta | 5 | 3 | Var |
| Zor | 4 | 2 | **Daha kısa** |
| Desperado | 4 | 2 | **Yok** |

ST: Herkes 4, Mugen 8 [K32]. SG: Herkes aynı, iyileşme yok, ölünce süreli diriliş [K34]. C2 Normal zorlukta canı biten komando sadece **baygın** kalır ve ilk yardım kitiyle kaldırılabilir. Daha zor seviyelerde ölür ve görev biter [K37]. TV Tropes özeti: D3'te bayılan oyuncu karakterleri muhafızlardan çok daha hızlı kendine gelir [Topluluk].

### 12.2 Mermi: başlangıç / haritadaki sandıklar (D3) [K11][K21]

| Zorluk | Cooper | McCoy | Hector | Kate | Isabelle |
|---|---|---|---|---|---|
| Acemi | 8 / 6 | 5 / 4 | 4 / 4 | 5 / 4 | 4 / 2 |
| Orta | 8 / 6 | 4 / 3 | 3 / 2 | 4 / 3 | 3 / 2 |
| Zor | 6 / 4 | 3 / 3 | 2 / 2 | 3 / 2 | 3 / 2 |
| Desperado | 4 / 2 | 2 / 2 | 2 / 1 | 2 / 2 | 3 / 2 |

- Sandıklar karakteri **ayırt eder**: Doğru karakterle açılmalı. Her karakterin taşıyabileceği bir üst sınır var. Açılıp boşaltılmamış sandığa geri dönülebilir. Sandıklar haritada baştan görünür [K18].
- Isabelle'in zihin kontrolü yükleri de sandıktan dolar [K18].
- ST: Tabancalar görev içinde **yenilenmez**, sadece Takuma'nın tüfeği bazı haritalarda dolar [K30][K32].
- SG: Tek mermili tabanca, haritada birkaç sandık [K34].

### 12.3 Kaynak türleri (D3 rehberinin sınıflandırması) [K17]
1. **Sınırlı:** ateşli silahlar, gaz, zihin kontrolü. Sandıktan dolar.
2. **Sınırsız ama bekleme süreli:** ıslık, parfüm, para, iyileştirme.
3. **Sınırsız ama geri alınması gereken:** fırlatılan bıçak, doktor çantası, ayı kapanı (ST'de shuriken, sake, tuzak. SG'de Teresa'nın oku, Katashiro).

**Ders:** Üçüncü tür, oyuncuyu **haritada hareket etmeye** zorlar ve çok güçlü bir yeteneği dengeler. Bizde bu tür yok. Hilmi'nin çalar saati ve ileride gelebilecek bir "fırlatılan" yetenek bu türe çok uygun.

---

## 13. Ceset ve esir yönetimi

### 13.1 Taşıma biçimleri

| Biçim | Kimde | Etkisi |
|---|---|---|
| İki ceset, koşarak | D3 Hector, ST Mugen | Temizlikçi rol |
| Bir ceset, ayakta | D3 Cooper, Isabelle; ST Hayato; SG Toya, Suleidy | Hızlı ama görünür |
| Bir ceset, çömelerek sürükleme | D3 McCoy, Kate; ST Yuki, Aiko; SG çoğu karakter | Yavaş ama **koninin çizgili alanında** taşınabilir. SG'de sürüklemek ses çıkarır |
| Taşıyamaz | ST Takuma | Destek karakteri kısıtı |
| Topta | SG Gaëlle | Taşırken her şeyi yapar, sessiz |
| Bağlamadan taşıma | D3 Hector, Kate | Bayılanı bağlama adımı olmadan alma |

### 13.2 Ceset eylemleri
- **Öldür + yüklen** tek girdi (ST Ctrl, D-16).
- **Hızlı bırakma**: SG'de çömel tuşu [K34].
- **Yükseklikten aşağı atma**: herkes (ST). **Yukarıya atma**: sadece Mugen [K32].
- **Fırlatıp düşmanı bayıltma**: D3 Hector kısa mesafe. ST Mugen. SG herkes yüksekten [K8][K29][K34].
- **Saklama yerleri**: çalı, saman, **kuyu**, dolap, uzun ot, nehir, uçurum, bina, sepet [K17][K30].
  - D3: Çalıya ve samana bırakılan ceset **bir süre sonra kaybolur** ve düşman çalıya girse bile bulunamaz [K18].
  - D3 rozeti: Bir cesedi **açık mezara at** (bölüme özel saklama noktası) [K23].
- **Bağlama**: D3'te Kate hariç herkes. Bağlı düşman da bulunursa alarm verir. Gizlenmeli [K17]. C2: Askerler bağlı arkadaşını çözer, sonra yerine döner [K36]. SG: Bağlı düşmanı **yem** olarak kullanmak (yaklaşan alarm verir) [K34].
- **Kaza cesedini yem olarak kullanmak** (SG): Kaza cesedini başka bir düşmanın görüşüne atarsan araştırır, alarm vermez [K34].
- **Uzun ölüm animasyonunu kesmek**: Ölmekte olan düşmanı başka bir karakterle kucaklayıp yere düşmeden kaldırmak (ST shuriken, SG Teresa) [K32][K34].
- **ST ipucu**: Haritada ceset bırakmazsan alarmdaki takviye aramayı daha erken bırakır [K30].

### 13.3 Yoklama ve kayıp arkadaş
Türde "her X saniyede bir yoklama" diye saat gibi işleyen bir sistem **görmedim**. En yakın karşılıklar:
- ST **müfettiş** devriyesi: rotasındaki nöbetçileri tek tek kontrol eder, yerinde olmayanı fark eder [K29].
- D3 **olaya tepki**: buluştuğu arkadaşı kaybolunca arama [K18].
- SG **sohbet çifti**: ele geçirilen arkadaşının gittiğini fark eder [K34].
- Bizim v0.3 **subay yoklaması** bunların sistemleştirilmiş hâli. HUD dokümanındaki "yoklama sayacı" fikri türde yok, bizim özgün katkımız olabilir.

---

## 14. Hareket ve gezinme

| Hareket | D3 | ST | SG | C2/CO | Biz |
|---|---|---|---|---|---|
| Merdiven | Herkes | Herkes | Herkes (Gaëlle, Pinkus, Teresa hariç) | Var | **Yok** |
| Sarmaşık, ip | Cooper, Isabelle | Hayato, Yuki, Aiko | Çoğu | Direk, tel (Yeşil Bere, Hırsız, Nişancı) | **Yok** |
| Yüzme | Cooper, Isabelle | Takuma, Mugen hariç | Çoğu | Dalgıç (sınırsız su altı) | **Yok** |
| Kanca ve halka | — | Çatılardaki halkalara ip | — | Dalgıç kancası | Yok |
| İp üstünde yürüme | — | Var | — | Tel kayma | Yok |
| Atlama (aşağı) | Var, uçuş yolu **yeşil** çizilir | Var, atlayarak saldırı | Var | Yeşil Bere çok yüksekten | Yok |
| Işınlanma | — | — | Afia, Toya, Mercury | — | — |
| Fırlatılma / çekilme | — | — | Gaëlle topu, Quentin oltası | — | — |
| Araç | (Görev özel: maden arabası üstünde makineli tüfek, Baron görevi) [K12] | — | — | Kamyon, tank, bot | Yok |
| Binaya girme | Bazı binalar | Saklanma | Saklanma | C2 ayrı pencere, CO çok katlı | Depo |
| Kilitli kapı | McCoy kilit açar | — | Pinkus bedenle | Hırsız, Yeşil Bere kırar | Hilmi maymuncuk |

**Hareket kısıtı = seviye kapısı:** D3'te bir karakter tırmanabildiği yerden **ip merdiveni indirerek** tırmanamayan arkadaşına yol açar. Oyun bunu 2. görevde öğretir [K24]. Her görevde her hedefe en az iki yol vardır. Rehber şunları aramayı öneriyor: sarmaşık ve ipler, merdivenler ve çatılar, çit ve duvar delikleri, yan ve arka kapılar, nehirler, atlama noktaları [K18].

---

## 15. Saklanma noktaları ve etkileşim nesneleri kataloğu

### 15.1 Saklanma
| Nesne | Karakter saklanır | Ceset saklanır | Not |
|---|---|---|---|
| Çalı, uzun ot | Çömelince (D3, ST, SG) | Evet, kaybolur (D3) | Arama modunda aranır |
| Saman yığını | Evet | Evet (D3) | |
| Dolap | Evet [K18] | Evet | |
| Kuyu | — | Evet (öldürülmüşse) | |
| Su | ST: görülmeden girersen görünmez [K30] | Evet (boğulur) | |
| Bina | ST, D3, SG | ST: Evet | Takviye binasına girme |
| Sepet | — | ST: Evet [K30] | |
| Kayık, araba | (Belirsiz) | | |
| Suleidy'nin çalısı | Evet | Evet | Taşınabilir çalı |
| "Aşağısı" (Mercury) | Evet | Evet | Saklanma yeri sayılmaz (rozet açısından) |

### 15.2 Etkileşim nesneleri (D3 düzenleyici listesi ve görevler)
D3'ün yaratma kodlarında ayrı birimler olarak geçen nesneler: bataklık meşalesi (2 tür), **gatling tüfeği**, **dinamit varili**, **yağ birikintisi** (tutuşturulur, 5. görevde bir hedef "yağ birikintisini tutuştur"), **yanabilir saman yığını**, büyük ve küçük yanan yığınlar, kamp ateşi, karaktere özel mermi sandıkları, Kate'in 4 kılık türü, görev bitiş tetikleyicisi, **toplanma alanı** (bütün karakterler orada ve alarm yokken görevi bitirir) [K13][K14].

ST: gong (Aiko kılıkta çalar), çay (zehir konur), meşale, **sarkıt** (kaza), kaya (Mugen atar), mermi sandığı, kılık, zırh [K30][K32][K33].

SG: top (ateşlenir), kaya, sandık yığını, meşale, mermi sandığı, kilitli kapı [K34].

Rehber tavsiyesi (D3): H ile vurgulayınca şunlar ayrı renklerde yanar: düşman (kırmızı), sivil (sarı), büyük hayvan (yeşil), takım, toplanabilir eşya (atılan bıçak, görev eşyası), saklanma yerleri, tırmanma yerleri, **bina girişleri** (yoksa çoğu bina girilemez olduğu için kaçar), sandıklar, kaza nesneleri, **öğretici kartlar** [K18].

---

## 16. Çevresel öldürmeler ve kazalar

### 16.1 Kural
- **Kaza ile ölüm alarm vermez.** Gelen düşmanlar olay yerini araştırır, bir süre arar, sonra bırakır (D3, ST, SG) [K10][K18][K30][K34].
- Kaza nesnesi **tek kullanımlıktır**. Rehberin tavsiyesi: tetiklemeden önce mümkün olduğunca çok düşmanı o noktaya topla [K18].
- ST: Mugen kaya atarak kaza yaratır, **ama sadece görülmezse** kaza sayılır [K30].
- D3: Isabelle'in bağladığı iki düşmandan biri kazada ölürse diğerinin cesedi de şüphe uyandırmaz [K10].
- SG: Çok sayıda rozet kazalar üstüne (bir görevde 10 çevresel öldürme, düşen kayayla aynı anda 3 öldürme, bağlı muhafız sayılmaz) [K35]. Prognosticar kazalara açık [K34].
- Uzun Palto normalde düşen kaya ya da top gibi kazalarla **anında** ölür. Sadece ruh bağı istisna [K10].

### 16.2 D3 kaza örnekleri
| Kaza | Tetikleme |
|---|---|
| Boğa boynuzlar | Para ya da parfüm atarak boğayı kızdır, önündeki ölür [K6][K23] |
| At tekmesi | Aynı şekilde, arkasındaki bayılır |
| Zehirli fıçı | İçki fıçısına laudanum koy, garson içkiyi hedefe götürür [K23] |
| Duvar yıkma | Yapım halindeki binanın duvarını it [K23] |
| Çan düşürme | Kilise çanını düşür [K23] |
| Kaya yuvarlama | Büyük kayayı it [K18] |
| Sandık kulesi | Üst üste sandıkları devir [K18] |
| Yağ birikintisi | Tutuştur [K13] |
| Dinamit varili | Patlat [K13] |

3. görevde (Flagstone) **dört hedefin dördü de kaza ile öldürülebilir** ve bunun rozeti var. Bir başka rozet: üç hedefi **aynı anda** öldürmek (Showdown ile zamanlanmış iki kaza + zehirli içkinin zamanlaması) [K23].

**Bizim için:** v0.2'de vinçte asılı sandık var. `11-cozum-cesitliligi` dokümanında listelenen kazalar (varil yuvarlama, çürük balkon, at arabası, tramvay, ıslak zemin, kömür kuyusu kapağı) iyi bir başlangıç. Eksik olan: **hayvan** (hamal beygiri, sokak köpeği), **zehirli içecek** (kahvehane, meyhane: sosyal gizlilikle birleşir), **zamanlanmış kaza** (tramvay saati) ve kazayı **görülmeden** yapma kuralı.

---

## 17. Sosyal gizlilik: sivil bölge, kılık, ele geçirme

### 17.1 D3 Sivil Bölge [K2][K23][K28]
- Haritanın belirli alanları. Karakterler **gizlenmeden** dolaşabilir. 3. görevde (Flagstone) kasabanın merkezi baştan sona sivil bölge. Mini haritada kırmızı görünen haydutların yanından bile geçilir [K23].
- **Yasak bölge girişleri** dünyada **kırmızı çizgilerle** işaretli [K23].
- Eylem sınıfları: **Düşmanca** (bıçakla nişan almak: kısa süre sonra alarm), **Şüpheli** (görülürken birini bir noktaya çekmek: çalışmaz), **Nötr** [K2].
- **Kulak misafiri:** Konuşan NPC'lerin üstünde çizgi roman balonu simgesi çıkar. Yanlarında durunca konuşma dinlenir ve görevi zarif çözmenin ipuçları çıkar. 3. görevde "10 özel konuşmayı dinle" rozeti var [K23][K28].
- Kate'in flörtü sivil bölgede kılıksız da çalışır [K9].

### 17.2 Kılık kuralları (karşılaştırma)

| | D3 Kate | ST Aiko | C2 Casus | C2 Baştan Çıkarıcı | SG Pinkus |
|---|---|---|---|---|---|
| Nasıl elde edilir | Görevde bulunan kılık (gelin, hizmetçi, elbise...). Giymek 3,6 sn | Hizmetçiden alınır ya da çamaşırdan çalınır | Öldürülen ya da bayıltılan düşmanın üniforması. **Hedefin rütbesi kılığın rütbesi olur** | Kıyafet | Düşmanın bedeni |
| Süre | Kalıcı | Kalıcı | Sınırsız (diğer komandolar giyerse daha kısıtlı) | | Bedenin alanı içinde (24) |
| Kimler görür | Uzun Palto, köpek | Samuray | Daha yüksek rütbe, subay, Gestapo | General, SS | Alarm çalınca kontrol kaybolur. Prognosticar ele geçirilmiş bedeni görse bile bozmaz |
| Bozan eylemler | Görülürken şüpheli eylem (saldırı) | **Çömelmek, tırmanmak** kılığı bozar. Yakın dövüş, toz, tabanca bozmaz **ama biri görürse bozar** | Yüksek rütbeye görünmek | | Saldırı, meşale söndürme, kaza tetikleme, görev eşyası. **Su üstünde yürümek** dikkat çeker ama tespit ettirmez |
| Kılıkta yapılabilenler | Flört, yemle çekme | Koşmak, sohbet (süresiz), meşale söndürmek, gong çalmak, eşya kullanmak, **çaya zehir** koymak | Düşük rütbeye **yürü ve bak** emri, ceset taşıma | Dikkat dağıtma | Bayıltma, bağlama, ceset taşıma, kilitli kapı, sohbet, para |
| Özel | **Yankesicilik** | Kılıktaki Aiko'nun karda bıraktığı iz şüphe uyandırmaz | | | Bedenden çıkınca düşman bağlı kalır |

Kaynaklar: [K9][K22][K32][K33][K34][K36][K38][K40].

**Bizim için (Ch2 Pera, Leyla):** D3'ün "düşmanca/şüpheli/nötr" üçlüsü + ST'nin "kılıkta yapılabilen eylemler listesi" en net kural seti. Ajan (sivil kıyafetli) düşmanımızın "kılığı görür" rolü D3'teki Uzun Palto'nun bu yönüne denk geliyor. Zaptiye "sivil bölgede şüpheli eylemi yakalar" rolü D3 sivillerine denk.

---

## 18. Kayıt, yükleme ve görev sonu

### 18.1 Kayıt
| Özellik | D3 | ST | SG | P41 | Biz |
|---|---|---|---|---|---|
| Hızlı kayıt / yükleme | Var, sınırsız | F5 / F8 | Oyunun içinde "anı" olarak, yetenek düğmesi kadar büyük iki düğme | Var (en zorda yok) | F5/K, F9/L |
| Elle kayıt | Var | Var | Var | | Yok |
| Son kayıttan beri sayacı | Var | Var, kapatılabilir [K31] | (Belirsiz) | | Var |
| Hatırlatma penceresi | **Varsayılan açık, sıklığı ayarlanır**. Rehbere göre varsayılan 1 dk [K17] | | | | Yok (sadece sayaç) |
| Kayıt sayısı sınırı | Özel zorlukta: sınırsız, hiç, 1, 2, 3, 5, 10, 20 [K11] | | Rozet: "anı serbest bırakmadan bitir" (yani hiç yüklemeden) [K35] | En zorda görev içi kayıt yok [K44] | Yok |
| Kayıt/yükleme hissi | | Kayıt 1–2 sn, yükleme ≤3 sn (konsolda optimizasyon sonrası) [K3] | **Zil sesi** (kayıt), **çatlayan inci** (yükleme) animasyonları bekleme süresini gizler [K4] | | |

**Determinizm:** D3'te her an birebir yeniden üretilebilmeli (D-22). SG'de "her şey" kaydediliyor (D-30). Bizim kayıt sistemi düşman zamanlayıcılarını, tespit dolumunu, fener ve çan durumunu kaydediyor. Bu doğru yolda. Rastgele sayı üretecinin tohumu ve durumu da kayda girmeli (bkz. bölüm 25).

### 18.2 Görev sonu
- **D3 tekrar özeti:** Haritada bütün karakterlerin yolları ve eylemleri zaman çizelgesiyle oynatılır. Yüklemeler çıkarılmış "kusursuz" bir koşu gibi görünür, gösterilen süre gerçek süreden kısadır [K2].
- **Hile kullanılırsa** son istatistik ekranında büyük kırmızı harflerle "CHEATER" yazar ve rozetler kapanır [K13].
- **C1 rütbe sistemi:** Görev sonunda iki ölçüt değerlendirilir: **görev süresi** ve **alınan hasar**. Her biri 3 puan. Görev puanı = (süre puanı + hasar puanı) / 2, aşağı yuvarlanır. Puanlar birikir, 6 puanda bir rütbe atlanır (Onbaşı'dan Mareşal'e 11 rütbe) [K40].
- **Rozet listesi** görev sonunda gösterilir. Rozetler ilk bitirişe kadar gizlidir [K23].

---

## 19. Zorluk

### 19.1 D3 [K11][K21]
| Parametre | Acemi | Orta | Zor | Desperado |
|---|---|---|---|---|
| Düşman yerleşimi | Daha az düşman, **daha az panço ve Uzun Palto** | Standart | **Ek düşmanlar, daha çok panço ve Uzun Palto** | Zor ile aynı |
| Can | Tablo 12.1 | | | |
| Mermi | Tablo 12.2 | | | |
| Tespit hızı | 0,7 / 0,9 | 1,0 / 1,4 | 2,8 / 3,5 | 10 / 10 |
| Kayıt sayısı | Sınırsız | Sınırsız | Sınırsız | Sınırsız |
| Showdown'da duraklama | Açık | Açık | Açık | **Kapalı** |

- **Özel zorluk:** Her parametre ayrı seçilir. Oyun sonucu yine dört seviyeden birine yerleştirir. Puanlar: düşman yerleşimi 0/1/2, can 0/1/2/3, mermi 0/1/2/3, tespit hızı **0/2/4/6** (en ağır parametre). Toplam 0–2 Acemi, 3–6 Orta, 7–10 Zor, 11–14 Desperado. Kayıt sayısı ve duraklama puana girmez. "Zorda bitir" rozeti bu hesaba göre verilir [K11].
- Zorluk **her görev başında** değiştirilebilir. Bütün seviyeler baştan açık [K21].
- **Acemi'de rozet kazanılamaz.** Rozet için en az Orta gerekir. Her görevde tam bir "Zorda bitir" rozeti var [K21].
- **Değişmeyen:** koni boyutu ve davranışı (D-5).

### 19.2 Diğerleri
| Oyun | Seviyeler | Değişen |
|---|---|---|
| C2 | Normal, Zor, Çok Zor | Normal'de canı biten baygın kalır, kitle kaldırılır. Zorda ölür. Zorluk artınca daha çok hasar alırsın, ilk yardım ve yiyecek daha az iyileştirir, **komandoların atış hızı yavaşlar** [K37] |
| C3 Remaster | Orijinal, Çaylak | Çaylak: daha az hasar, ilk yardım tam doldurur, çoğu tüfeğin menzili artar [K37] |
| CO | Acemi, Asker, Kıdemli | Düşmanların tepki hızı (yavaş / hızlı / anında) ve komandoların canı [K37][K41] |
| SG | 4 seviye, özelleştirilebilir | En zorda ("Cursed") tabanca boş başlar [K34]. Oyuncu tartışmalarına göre Cursed bile D3'ten biraz kolay [Topluluk] |
| P41 | (Belirsiz) | En zorda görev içi kayıt yok [K44] |
| BTCOD (C1 ek paketi) | Kolay, Zor | Zorda ek asker ve daha çok makineli tüfekli muhafız [K37] |

**Bizim kararımız (04 dokümanı):** Hikâye / Normal / Zor / Usta + erişilebilirlik, koni kuralları her seviyede aynı. D3'ün **özel zorluk + puanlama** modeli bunun üstüne doğrudan oturuyor.

---

## 20. Rozetler, meydan okumalar, DLC ve topluluk içeriği

### 20.1 Rozet türleri (D3, ST, SG ortak kalıpları)
D3'te görev başına yaklaşık 6–8 rozet [`01` dokümanı]. 3. görevin 8 rozeti örnek olarak [K23]:
1. Dört hedefin ölümünü kaza gibi göster.
2. Tren yolu bölgesinde kimseyi öldürme ya da bayıltma.
3. Hiçbir çalıya ya da samana dokunma.
4. Josh'u göm (bir cesedi açık mezara at).
5. 10 özel konuşmayı dinle.
6. 3 hedefi aynı anda öldür.
7. Hız koşusu: 07:00'nin altında bitir.
8. Zor zorlukta bitir.

**Rozet kalıpları kataloğu (D3 + SG):**

| Kalıp | Örnek |
|---|---|
| Bitirme | "İlk adım: görevi bitir" (SG) |
| Zorluk | Zorda bitir (D3, her görevde 1) |
| Hız | X dakikanın altında (D3), "bütün muhafızları 3 dakikada öldür" (SG) |
| Barışçıl | Kimseyi öldürme, belirli bölgede kimseye dokunma, en fazla 4 muhafıza saldır ve alarm verdirme |
| Hayalet | Alarm verdirmeden bitir ("Gerçek hayaletler", SG) |
| Kayıtsız | Hiç yükleme yapmadan bitir ("anı serbest bırakma", SG) |
| Araç kısıtı | Dikkat dağıtma kullanma, silah kullanma, saklanma yerlerine dokunma, ceset alma, yüzme, belirli bir merdiveni kullanma |
| Tek karakter | Sadece X ile bitir ("Solo Navigator", SG). D3'te Baron meydan okumaları bunu ayrı göreve çevirir |
| Eşzamanlı | 3 Prognosticar'ı aynı anda öldür, 5 farklı tipi aynı anda öldür, iki Custodes'i aynı anda (SG), 3 hedefi aynı anda (D3) |
| Kaza | Dört hedefi kazayla (D3), bir görevde 10 çevresel öldürme, düşen kayayla 3 kişi (SG) |
| Keşif | Bütün iniş noktalarını kullan, gizli tapınakta dua et, kuyuya para at, bütün anı parçalarını topla (SG). Altın tavuk avı (D3 başarımı) [K23-civarı Gamepressure] |
| Sahneye özel | Cesedi mezara göm, 30 metreden fazla düşür, bağlı muhafızı boş bir minderin üstüne koy, bayrağı değiştir (SG) |
| Gece | Gece görevinde en az 20 ışık söndür (SG) |
| Kurtarma | Bütün sivil gruplarını kurtar (D3 2. görev, 5 grup) [K26] |

Kaynaklar: [K23][K26][K35].

**Kurallar:** Rozetler ilk bitirişe kadar gizli (D3). Hileler açıkken kapalı. Acemi'de kazanılmaz. Çoğu, ekibin kendi testinde bulduğu ilginç çözümlerden doğar (D-23). ST'de günlüğün "rozetler" sekmesinde, görev herhangi bir zorlukta bitince görünür [K31].

### 20.2 Baron Meydan Okumaları (D3 ücretsiz güncelleme) [K12]
- Ana görevlerin **14 alternatif sürümü** (iki geçmiş görevi hariç). Farklı oynanabilir karakterler, farklı düşman yerleşimi, değişmiş ya da ek hedefler.
- **Kural değiştiriciler:** yakın dövüş kapalı, **sadece çatıdan ateş edebilme**, birden çok bıçak fırlatma ya da birden çok tuzak, maden arabasına takılı gatling tüfeği, **hayvanları oynama** (kedi Stella, tavuk, köpek).
- Ana hikâyede ilerledikçe açılır. Karakter başına dağılım: Cooper 12, Hector 11, Kate 10, McCoy 9, Isabelle 7.
- Çıkışta sadece 5'i vardı. Kalanları üç ayda dört pakette ücretsiz geldi. Yani **aynı haritaları yeni kurallarla yeniden kullanmak**, içerik üretmenin ucuz yolu.

### 20.3 DLC ve ek görevler
- **D3 "Money for the Vultures":** 3 yeni görev [K15]. Bir sonraki güncellemede "ödül modu" ile görevi istenen karakterlerle başlatma imkânı var [K14][Belirsiz: tam kapsamı].
- **Aiko's Choice (ST):** Bağımsız genişleme. **3 görev + 3 kısa ara bölüm** [K33]. Ara bölümler kısa, odaklı oynanış parçaları.
- **SG:** Adalara yayılmış görevler, ek karakter paketleri (Yuki, Zagan) [K33][K35].

### 20.4 Seviye düzenleme ve paylaşım (D3)
Son güncelleme ile hile kodları **seviye düzenleyicisine** dönüştü: düşman, sivil, hayvan, nesne yaratma, devriye noktaları, görev hedefi (bitiş tetikleyicisi ya da toplanma alanı). Hazırlanan seviye bir **kayıt dosyası** olarak paylaşılır (aslında adı değiştirilmiş bir zip, içindeki ekran görüntüsü yükleme ekranında görünür) ve mod.io'ya yüklenir. Mimimi resmî bir video eğitim yayımladı [K13][K14][K49].

**Bizim için çıkarım:** Kayıt dosyası "dünyanın bütün durumu" olunca, seviye paylaşımı neredeyse bedavaya gelir. JSON kayıt formatımız bunu destekleyecek şekilde tasarlanmalı (sürüm alanı, nesne kimlikleri).

---

## 21. Seviye tasarımı şemaları

### 21.1 Ölçek ve yapı
| Oyun | Ölçek |
|---|---|
| D3 | 16 görev, 1–3 saat. İlk görev ve ikincinin yarısı çok doğrusal, sonra açılır. Her hedefe en az iki yol [K18] |
| ST | 13 görev, 5. görev dikey kesit olarak cilalandı [K3] |
| SG | Adalar. Her adada birden çok görev, birden çok **iniş noktası** ve birden çok çıkış ("gözyaşı" denen çıkış kapıları) [K35][Topluluk]. Görevler sırasız seçilir |
| CO | 14 görev, her biri birkaç saat. Komandolar çoğunlukla **farklı noktalardan** başlar ve birbirine yardım ederek buluşur [K42] |
| P41 | Görev başına 30–60 dk, her hedefe en az 2 yol [K43][K44] |

### 21.2 Tasarım kalıpları
1. **Altın yol + yan yollar** (D-23).
2. **Katmanlı güvenlik:** Dış çevre (az düşman, çalı bol) → kontrol noktası → iç avlu (birbirini gören kümeler) → hedef (elitler). D3 Flagstone'da sivil merkez ile yasak bölgeler kırmızı çizgiyle ayrılır [K23]. [Topluluk gözlemi, genel kalıp]
3. **Birbirini gören kümeler:** Oyuncunun ilk işi zinciri kırmak (bölüm 3).
4. **Güvenli noktalar ritmi:** Çalılar ve binalar nefes alma yerleri (D-2).
5. **Dikey katman:** Çatılar, balkonlar, kuleler. Yüksekteki nişancılar. Yüksekte çömelince görünmezlik (6.3).
6. **Karakter kapıları:** Yüzme, tırmanma, kilit açma, ağır nesne. Bir karakter diğerine yol açar (ip merdiveni) [K24].
7. **Karakter kısıtlı görevler:** D3'te Kate 4. görevde gelir, sonraki her görevde yoktur [K22]. Bazı görevlerde oyuncu belirli karakterleri kullanmak zorunda. Bazı yetenekler görev ilerledikçe açılır (Hector'un tüfeği 5. görevden itibaren) [K8].
8. **Yeni düşman tipini yavaş tanıtma:** Panço 2. görevde, Uzun Palto 3. görevden sonra görünür ve giderek sıklaşır [K19][K20].
9. **Gündüz/gece varyantı:** Aynı mekanik, farklı kural (koni kısalır, ışık katmanı) [K1].
10. **Çoklu hedef, sırasız:** Flagstone'da 4 hedef herhangi bir sırayla öldürülür [K23].
11. **Toplanma çıkışı:** Bütün karakterler bir alanda ve **alarm yokken** görev biter [K14]. Bizim v0.2'de üç kişi birlikte iskeleye ulaşmalı. Alarm şartı eklenebilir.
12. **Sivil kurtarma yan hedefi:** Görevi zorunlu kılmadan, rozetle ödüllendirilen kurtarma grupları (D3 2. görev) [K26].
13. **Zamanlı sahneler:** Sorgulanan rehine belli bir anda vurulur. Oyuncu önceden hazırlanmalı, kayıt almalı [K26].
14. **Senaryolu cepheler:** ST'de bazı görevlerde müttefik askerler ve savaş var. Görev ilerledikçe cephe hattı ilerler [K30].
15. **Takviye binası yerleşimi:** "Gürültülü bir plan yapacaksan takviye binasından uzakta yap" [K30]. Tasarımcı bu binaları bilinçli yerleştirir.

### 21.3 Öğretme (tutorial) yöntemleri
| Yöntem | Oyun |
|---|---|
| **Dünyaya yerleştirilmiş öğretici kartlar / parşömenler.** Vurgulama modunda görünür, günlükte "öğretici" sekmesinde birikir | D3 [K18], ST [K31] |
| Günlükte **ipucu** sekmesi (zor hedefler için oyunun kendi ipuçları) ve **konuşma geçmişi** | ST [K31] |
| Yeni karakter yeni görevde gelir ve o görev onun yeteneklerini öğretir | D3, ST |
| İlk görevler doğrusal | D3 [K18] |
| Zorunlu "işbirliği anı": bir karakter diğerine ip merdiveni indirir | D3 2. görev [K24] |
| **Bilerek öldürtme:** Oyuncuya söylenmemiş bir algı yeteneği olan düşman onu öldürür, kayıt sistemi böyle öğretilir | SG [K4] |
| Hapishaneden kaçış açılışı = bütün mekaniklerin öğreticisi | CO [K42] |
| Ayrı eğitim kampı görevleri, konsolda kısa öğretici setleri | C2 [K39] |

---

## 22. Arayüz (HUD) ve bilgi sunumu

### 22.1 Ekranda gösterilenler (D3 ve ST)
| Öğe | Ayrıntı | Kaynak |
|---|---|---|
| Sistem çubuğu | Menü, hızlı kayıt, hızlı yükleme, **son kayıttan beri süre** | [K31] |
| Kadro | Portreler, can çubukları. **Portrenin üstüne gelince yetenek özeti ve pasifler** (yüzer mi, ceset taşır mı) | [K24][K31] |
| Eylem paneli | Her eylemin kısayolu, **bekleme süresi dolgu animasyonu**, mermi sayısı. Solda duruş değiştirme ve etkileşim düğmesi. Arayüz hangi tuşa basılacağını sürekli hatırlatır | [K17][K27][K31] |
| Gölge/Showdown paneli | Her karakterin planlanmış eylemi, karakter başına tetikleme ve silme | [K16][K31] |
| Mini harita | 3 seviye: köşede küçük, M ile büyük, duraklatma ekranında tam harita. Kırmızı nokta düşman (sivil bölgedeki zararsızlar dahil), beyaz sivil ve hayvan, renkli noktalar takım, nişangâh simgesi hedef | [K17][K18] |
| Vurgulama (H) | Bölüm 15.2'deki her şey | [K18] |
| Koni | Seçili düşmanın konisi. **Tespit edildiğinde gören düşmanın konisi kendiliğinden açılır** | [K1] |
| Göz işareti | Bölüm 6.7 | [K18][K31] |
| Ses dairesi önizlemesi | Hedeflerken. Dairedeki düşmanlar vurgulu | [K18][K22] |
| Alan etkisi önizlemesi | Parfüm ve gazda kırmızı daire, içindekiler gösterilir | [K22] |
| Nişan çizgisi | Daha çok bilgi: menzil, engel | [K2] |
| **Ekran dışı düşman işaretleri** | D3 ile gelen yenilik | [K2] |
| Takviye işareti | Haritada kırmızı çan, üstüne gelince sayı (D3). Kapı üstünde kırmızı ünlem (ST) | [K18][K30] |
| Bayılma sayacı | Yıldızlar + azalan sarı halka | [K17] |
| Uzun Palto sendeleme sayacı | Kırmızı çubuk | [K20] |
| Düşman simgeleri | Sarı soru işareti (araştırıyor), ünlem (alarm). SG'de Kindred'in soru işareti diriliş sayacıdır. Yeme giden düşmanın başında kafatası simgesi (SG Altın Kafa: savunmasız) | [K34][K36] |
| Atlama yolu | Yeşil çizgi | [K18] |
| Yasak eylem | İmleç simgesi değişir, karakter sesli itiraz eder | [K24] |
| Zaman hızlandırma | X | [K17] |
| Günlük | Hedefler, ipuçları, konuşma geçmişi, öğretici kartlar, rozetler | [K31] |
| Kulak misafiri | Konuşan NPC üstünde balon simgesi | [K23] |

### 22.2 Arayüz dersleri
1. **Tek koni** göster, ama tespit anında seni göreni otomatik aç (D-7, D-9).
2. Her eylemin **ses ve alan önizlemesi** ve etkilenecek düşmanların vurgusu (D-19).
3. **Neden başarısız oldum?** Her alarm ve tespitte nedenini gösteren kısa bir bildirim. Bizde "toast" bildirimleri bu işi görüyor.
4. SG dersi (D-29): Önemli bir sistemi (kayıt) **yetenek düğmesi kadar görünür** yapmak, onun kullanılmasını sağlar.
5. Bilgi bolluğunu vurgulama tuşuyla **isteğe bağlı** yapmak. Rehber "hep açık tut" diyor ama varsayılan kapalı [K17][K18].

---

## 23. Kombolar ve sinerji kataloğu

### 23.1 İki karakterli kalıplar
| Kalıp | Örnek | Oyun |
|---|---|---|
| Çek + öldür | Islık + öbürü pusuda. Tek karakterle: tuzak kur + ıslık çal | D3 Hector [K8] |
| Çalıdan çek + çalıya gizle | Çalının içinden ıslık çal, gelen düşmanı indirip cesedi aynı çalıya at | D3 [K18] |
| Kilitle + geç | Flört ya da sohbet + arkadan geçiş ya da öldürme | D3, ST |
| Çevir + vur | Para atıp bakışı çevir, o sırada indir | D3 [K26] |
| Kör et + öldür | Hapşırtma tozuyla çiftin birini kör et, diğerini indir, sonra körü | ST [K29] |
| Eşzamanlı infaz | Plan modunda iki karakter iki düşmanı | Bütün oyunlar |
| Zayıflat + bitir | Elit düşmanı tabancayla dizüstü çöktür, diğeri kırmızı süre bitmeden yandan bitirsin | D3 [K20], ST [K32] |
| Bayılt + bağla | Kate bayıltır, başkası bağlar ya da öldürür | D3 [K22] |
| Uzak öldür + ölüm animasyonunu kes | Nişancı vurur, diğeri can çekişen düşmanı düşmeden kucaklar | ST, SG [K32][K34] |
| Tuzak + hayvan yemi | Kuma'ya giden yolun üstüne (ör. merdiven altına) tuzak. Kuma'ya gelen düşman pembe olur, daha az şüphelenir | ST [K29] |
| Tuzak + shuriken | İkili devriyenin birini tuzak, diğerini uzaktan | ST [K29] |
| Shuriken + kılıç | İkili devriye: önce shuriken, sonra yakındakine kılıç | ST [K29] |
| Kılıç kasırgası + yem | Yemle grubu topla, kasırga | ST [K29] |
| Ceset fırlat + bayılt | Mugen ya da Hector cesedi düşmana atar | ST, D3 |
| Bağ + tek atış | Isabelle iki düşmanı bağlar, birini öldürmek ikisini öldürür | D3 [K10] |
| Bağ + kaza | Bağlı birini kazayla öldür, ikisinin de cesedi şüphesiz | D3 [K10] |
| Zihin kontrolü + "hain" | Kontrol edilen düşman diğerini vurur, gözlemciler onu hain sanar, alarm yok | D3 [K10] |
| Sivil çığlığı | Kontrol edilen sivil çığlık atar, panço ve Uzun Palto dahil herkesi çeker | D3 [K10] |
| Top + olta | Gaëlle Quentin'i yükseğe atar, Quentin oltayla Gaëlle'i çeker | SG [K34] |
| Olta + ok | Quentin, Teresa'nın okunu geri getirir, Teresa yerinden kalkmadan atış yapar | SG [K34] |
| Tohum + toz | Gezinme tozuyla düşmanı yerinden ayır, eski yerine çalı tohumu at: düşman geri dönünce **çalının içinde** durur, güvenli pusu | SG [K34] |
| Altın Kafa + para | Kafayı bırak, parayla düşmanı o yöne baktır | SG [K34] |
| Katashiro + olta + top | Katashiro'yu bayılmış birine iliştir, Gaëlle onu topa yükleyip atar, Toya oraya ışınlanır | SG [K34] |
| Zamanlı kaza üçlüsü | Zehirli içki yolda, iki karakter Showdown'da duvar ve çan kazasını bekler, içki teslim edilince tetikle | D3 [K23] |
| Ayak izi yemi | Karda bilerek iz bırak, takip edeni pusuya çek | ST [K30][Topluluk] |
| Bağlı düşman yemi | Bağlı düşman arkadaşını çeker. Çözen düşman o sırada sağırdır | SG [K34] |
| Kaza cesedi yemi | Kaza cesedini başka düşmanın önüne at, araştırır ama alarm vermez | SG [K34] |
| Helldorado kombo | Sam dinamiti oka bağlar, Hawkeye dinamitli ok atar. Her ikili için özel kombo | Helldorado [K46] |
| İstihkâmcı + Sürücü | Bubi tuzağı | C2 [K38] |
| Viski köpek | Komandolar arası eşya taşıma, mayın koklama | C2 [K38] |

### 23.2 Bizim üçlü için doğal kombolar (mevcut + önerilen)
| Kombo | Durum |
|---|---|
| Leyla kolonya ile iki muhafızı kör eder, Haldun ikisini indirir | Var (v0.2) |
| Hilmi çalar saatle çeker, Leyla arkadan yaklaşır | Var |
| Plan Modu: Hilmi tüfekle biri, Haldun kancayla diğeri | Var |
| Haldun nara + kaza noktası (vinç sandığı altına çekme) | Var (çuval yığını pusu noktası) |
| Leyla bayıltır, Haldun **bağlar** ve iki cesedi taşır | **Bağlama yok** |
| Hilmi elit subayı tüfekle **sendeletir**, Leyla kırmızı süre içinde bitirir | **Sendeleme yok** (subay şu an zırhlı) |
| Leyla kılıkta muhafızı sohbete tutar, Haldun arkadan geçer | Kılık yok |
| Hilmi telgraf hattını keser, sonra gürültülü plan | Hat kesme yok (çan ipi kesme benzeri var) |
| Leyla **çatıdan** iner, aşağıdaki muhafıza atlar | Tırmanma ve atlama yok |
| Haldun **cesedi aşağı atar** ya da üstüne fırlatıp ikinci muhafızı bayıltır | Yok |
| Hilmi çalar saati bir çalıya kurar, Haldun çalıdan çıkıp vurur, cesedi aynı çalıya | Kısmen mümkün |

---

## 24. Diğer oyunlar: kısa notlar

| Oyun | Tür içindeki yeri ve öne çıkan sistem |
|---|---|
| **Desperados: WDOA (2001)** | Mimimi'nin iki ilham kaynağından biri. 6 karakter, her biri 5 özel yetenek. **Durum renkli koni** (yeşil, sarı, kırmızı, pembe: Kate'e çekilmiş, siyah: üfleme okuyla çıldırmış). Mini harita renk kodları. **Quick Action**: eylem önceden programlanır, tuşla çağrılır, Cooper'ın üç kurşunu bir ya da üç hedefe dağıtılabilir. At binme, düşmanın üstüne nesne düşürme, TNT varili. Kate'in iskambil kartlarından yem izi, aynayla göz kamaştırma (görüş menzilini düşürür), gürültülü zeminde sessiz yürüme. Ateşli silahlarda isabet şansı vardı (D3 bunu kaldırdı) [K2][K46] |
| **Desperados 2 (2006)** | İzometrik görünümün yanında **omuz üstü aksiyon modu**. Sınırlı mermi, düşenden toplanır. Karakter başına **5 komut** Quick Action. **Ses aracı**: seçili karakterin ses alanını gösterir (D3'teki ses dairesinin atası) [K46] |
| **Helldorado (2007)** | **Kombo eylemler**: iki karakterin birleşik özel hareketi [K46] |
| **Commandos 1 / BTCOD (1998–99)** | Satranç gibi kesin roller. Tek dikkat dağıtma aracı yem radyosu. **Rütbe ve puan sistemi** (süre + hasar). Mimimi'nin asıl referansı [K3][K40] |
| **Commandos 3 (2003)** | Siper modu (otomatik pusu ateşi), herkes el bombası kullanır, ızgara envanter, 3 ayrı kampanya. Kısayolların azalması eleştirildi [K39] |
| **Commandos: Strike Force (2006)** | Birinci şahıs nişancıya dönüş, en çok zorluk seçeneği (4. seviye tüm görevlerde maksimum yıldızla açılır) [K37] |
| **Commandos: Origins (2025)** | Bölüm 11.6. Çizgili bölge yüzüstü sürünmeye bağlı. Zemine göre ayak izi. Çok katlı binalar. Envantersiz yağma. Ortak oyun. Gamepad kontrolleri ağır eleştirildi [K41][K42] |
| **Partisans 1941 (2020)** | Bölüm 11.7. **Pusu planlama** ana eğlence. Taktik duraklama sadece yavaşlatır. Siper bonusu. Görünmeyen ses yarıçapı ve "ikili ve anlaşılmaz" gizlilik sistemi eleştirildi (uyuyan askerlerin çok uzaktan görmesi) [K43][K44][K45] |
| **Robin Hood: The Legend of Sherwood (2002)** | DWDA'nın motorunu kullanan Spellbound oyunu. Ormandaki kamp (üretim ve adam toplama), atılan para kesesiyle yem, kılıç düellosu ağırlıklı çatışma, bayıltmanın öne çıkması [Belirsiz: kaynaklarda doğrulamadım, kendi bilgimden] |
| **Sumerian Six (2024)** | İkinci Dünya Savaşı'nda doğaüstü güçlü bir ekiple Commandos ve Mimimi çizgisinde bir oyun [Belirsiz: ayrıntılarını kaynakta doğrulamadım] |
