# Saha Kaydı — Baskın Görev Hikâyeleri

> Tasarım belgesi. Polis baskını (SWAT) görev modu için 8 özgün görev: hikâye, brifing, şüpheliler, siviller, deliller, oda oda çevresel anlatım, giriş noktaları, gece görüşü anları, giriş sinematiği ve karne metinleri.
> Mekanikler Ready or Not türünden alındı (bağırarak teslim alma, kelepçe, kurallara uygun güç, delil, rehine, S..F notu). **İsimler, karakterler, mekânlar ve hikâye tamamen özgündür.**
> Veri karşılığı: `Assets/Bodycam/Scripts/Baskin/GorevKatalogu.cs` · Ses satırları: `Araclar/baskin_replikler.tsv`

---

## 0. Dünya

### 0.1 Şehir: Derinkale

Derinkale, kurgusal bir Türk liman ve sanayi şehri. Körfezin dibine sıkışmış, yarısı yokuş, yarısı dolgu. Nüfusu 1,2 milyon civarında.

| Semt | Karakter | Geçen görev |
|---|---|---|
| **Akçalı** | Seksenlerde yapılmış bahçeli, garajlı iki katlı evlerin olduğu, artık yorulmuş bir banliyö | Sedir Sokak |
| **Yenidere** | Kalabalık, sekiz katlı eski apartmanlar, dar sokaklar, akan yağmur olukları | Lale Apartmanı |
| **Selvitepe** | Toptan ilaç ve gıda depolarının olduğu çevre yolu kenarı | Selvi Ecza Deposu |
| **Demirhan OSB** | Doksanlardan kalma, yarısı kapanmış organize sanayi; terk edilmiş tekstil fabrikaları | Demirhan Tekstil |
| **Eski Çarşı** | Taş hanlar, tarihi bir sarnıç, yarım bırakılmış metro hattı | Sarnıç Kulüp, Hat-2 Bakım Tüneli |
| **Çakırlı** | Şehrin 40 km kuzeyinde, rüzgârlı tepelerde tütün ve hayvancılık köyü | Çakırlı Çiftliği |
| **Kuşkonmaz** | Konteyner limanı, gümrük sahası, eski antrepolar | Depo 7 |

### 0.2 Birim: Taktik Müdahale Şubesi (TMŞ), "DEMİR" ekibi

Kurgusal birim: **Derinkale Emniyet Müdürlüğü Taktik Müdahale Şubesi (TMŞ)**. Oyuncunun ekibinin telsiz çağrı adı **DEMİR**.

| Çağrı adı | Kişi | Görev |
|---|---|---|
| **Demir-1** | Oyuncu (ekip lideri, komiser yardımcısı) | Bodycam'i taşıyan kişi |
| **Demir-2** | Kaan Tuna | Kırıcı: koçbaşı, kırma pompalısı, şarj |
| **Demir-3** | Ece Sarp | Kalkan taşıyıcı, öncü |
| **Demir-4** | Murat Başer | Flaş, gaz ve taser; kelepçeleme |
| **Demir-5** | Ozan Kır | Arka güvenlik, delil fotoğrafı ve torbalama |
| **Kule** | Başkomiser Nermin Akay | Komuta merkezi. Brifingleri okur, kararları verir |
| **Atmaca-1** | Hava birimi | Helikopter. IR projektör ve termal görüntüyle destek verir |
| **Çelik** | Zırhlı müdahale aracı | `arac/bearcat_g3`. Oyunda marka adı geçmez, araç adı "Çelik" |
| **Şahin** | Dış çember keskin nişancı ekibi | Gerekirse pencerelerden bilgi verir |

**Telsiz dili kuralları** (gerçekçi, kısa):
- Biçim "Kime, kimden": *"Kule, Demir-1. Konumdayız."*, *"Demir-1, Kule. Anlaşıldı, yeşil ışık."*
- Sabit kalıplar: "anlaşıldı", "tamam", "olumsuz", "tekrar et", "beklemede kal", "yeşil ışık", "temiz", "bir şüpheli kontrol altında", "kelepçeli", "yaralı var, sağlık ekibi".
- Oda adları **renk ve sayı** ile verilir ("üst kat, ikinci kapı, sol"). Bina yüzleri: **ön = beyaz, sağ = yeşil, arka = siyah, sol = kırmızı**.
- Merkez sesi sakin ve tekdüzedir. Polis bağırışı sert, kısa ve tekrar eden cümlelerden oluşur: *"Polis! Yere yat! Ellerini göster!"*

### 0.3 Suç örgütü: KUZGUN

**Kül:** Derinkale'yi son bir yılda saran yeni bir sentetik uyuşturucu. Gri, kül renginde bir toz. Bağımlılığı hızlı, kesilince saldırganlık yapıyor. Son dört ayda **31 ölüm**, bunların dokuzu 18 yaş altında. *(Oyunda üretim tarifi ya da kimyasal ayrıntı **asla** verilmez; sadece bidonlar, folyo, terazi ve poşetler görünür.)*

**Kuzgun:** Kül'ü üreten ve dağıtan ağ. Adını her poşetin köşesine basılan küçük **kuzgun damgasından** alıyor. Bu damga oyunun ortak motifi: her haritada bir yerde tebeşirle, sprey boyayla ya da etikette görünür. Oyuncu bir süre sonra onu arar hâle gelmeli.

**Kâhya:** Ağın tepesindeki kişi. Kimse yüzünü görmemiş. Gerçek adı 5. görevde ortaya çıkar: **Haldun Erkmen**, 58 yaşında. Kıyıboyu Lojistik'in sahibi, şehrin basketbol takımının sponsoru, Eski Çarşı'nın "hayırsever" işadamı. Babası Kuşkonmaz'da hamaldı. Kendisi "liman kimin elindeyse şehir onundur" diye büyüdü.

**Köstebek:** Kuzgun her baskından bir adım önde. Sebebi Narkotik Şube'deki **Komiser Tayfun Er**: baskın saatlerini sızdırıyor, Kâhya'dan haftalık para alıyor. Kimliği görev görev ipuçlarıyla açılır, kendisi son görevde tünelde yakalanır.

### 0.4 Ana hat: delil zinciri

Her görevin en az bir delili bir sonraki görevin adresini verir. Oyuncu karne ekranında "SONRAKİ İZ" satırını görür.

| # | Görev | Kod adı | Ana olay | Bir sonraki göreve götüren delil |
|---|---|---|---|---|
| 1 | Sedir Sokak | KÜL OCAĞI | Evin içinde Kül mutfağı | Usta'nın defteri: "Perşembe — L.A. 5. kat, Bulut" |
| 2 | Lale Apartmanı | ISLAK KAT | Dağıtım merkezi. Baskın sızdırılmış | Bulut'un defteri: "Ham madde yok. Kerpeten ekibi S.E.'yi alacak" + bilinmeyen numaradan gelen "Geliyorlar, 23.50" mesajı |
| 3 | Selvi Ecza Deposu | SOĞUK ZİNCİR | Öncü madde soygunu rehine krizine dönüşür | Minibüsün GPS kaydı: "Demirhan OSB, 3. Cadde, eski tekstil" |
| 4 | Demirhan Tekstil | SOLUK İPLİK | Kül'ün ana karışım ve paketleme tesisi | Kara defter sayfaları: "Sarnıç — D. — haftalık aklama", konteyner kodu ve "T." adına ödeme |
| 5 | Sarnıç Kulüp | SESSİZ PİST | Kara para toplantısı, karartma altında baskın | Defne'nin telefonu: Kâhya = Haldun Erkmen. Gümrük memurunun ailesinin fotoğrafları: "Çakırlı" |
| 6 | Çakırlı Çiftliği | KARA YEL | Fırtınada rehine kurtarma | Rehin tutucunun telefonu: "Meltem Yıldızı, perşembe 05.30, Depo 7" |
| 7 | Kuşkonmaz Depo 7 | SİSLİ RIHTIM | Silah ve ham madde sevkiyatı. Kâhya son anda uyarılır | Kâhya'nın kartlı anahtarı "D.K.Ş. Hat-2 / B kapısı" + Tayfun Er'in arama kaydı |
| 8 | Hat-2 Bakım Tüneli | SON DURAK | Kâhya'nın sığınağı. Final | (Doruk.) Kâhya ve köstebek canlı alınırsa en iyi son |

**Önceden kurulan ipuçları (öngönderme):**
- G1'de çocuk odasındaki çizimde "kuş başlı adam" var.
- G2'de koridor duvarında yağmurla akmış bir kuzgun grafitisi var.
- G5'te sarnıcın dibinde paslı bir demir kapı ve üzerinde "D.K.Ş. BAKIM — GİRİLMEZ" levhası var. Oyuncu G8'de bu kapının öbür tarafından geçer.

### 0.5 Ready or Not'tan bilinçli farklılıklar

- Her şey Türkiye'de geçen kurgusal bir şehirde: Türk polis dili, Türk sokak ve konut dokusu.
- Gece kulübü haritası bir **katliam sonrası** değil. Canlı bir kalabalığın içinde, **karartma** altında yapılan bir kara para baskını, mekân da tarihi bir sarnıç.
- Liman haritası insan kaçakçılığı üzerine değil. Silah ve ham madde sevkiyatı, ayrıca **şantajla susturulan bir gümrük memuru** üzerine kurulu.
- Çiftlik haritası tuzaklı bir sığınak değil. **Fırtınanın sesini örtü olarak kullanan** sessiz bir rehine kurtarma.
- Kampanyanın tek bir sürekli hikâyesi var: kuzgun damgası, köstebek ve Kâhya.

### 0.6 Gece görüşü (NVG) tasarım ilkeleri (bütün görevler için)

- **Işık hem dost hem düşmandır.** Aydınlık alanda NVG beyazlaşır (whiteout). Her haritada en az bir "parlak tuzak" bulunur: projektör, floresan, sahne ışığı, araç farı.
- **Flaş bombası + NVG:** NVG açıkken patlayan flaş, kör kalma süresini yaklaşık 1,5 katına çıkarır. Brifingler bunu düzenli olarak hatırlatır.
- **IR strobe:** Takım üyeleri kasklarında IR strobe taşır. Bunlar sadece NVG ile görünür, dost ateşini önlemek içindir. Helikopter (Atmaca) IR projektörüyle avluyu "boyayabilir".
- **IR kimyasal ışık:** Temizlenen odanın kapısına IR çubuk bırakılır ("oda temiz" işareti). Çıplak gözle görünmez.
- **Şüpheli fenerleri:** Bazı şüpheliler fener taşır (Profesyonel arketipi). Fener ışığı NVG'de parlar ama şüphelinin yerini de ele verir.
- **Ateş parlaması:** Karanlıkta her namlu ağzı alevi NVG'de kısa bir patlama gibi görünür.
- **Ses:** Elektriği kesik binalarda buzdolabı ve aspiratör sesi gibi ortam sesleri susar. Ayak sesi, damla sesi ve uzaktan gelen köpek sesi öne çıkar.

### 0.7 Ortak sinematik dili

- Her görev **bodycam'den önceki son 20–40 saniyeyi** gösteren kısa bir giriş sinematiğiyle açılır. Kamera bodycam değildir; araç içi, helikopter ya da dış çekimdir.
- Sinematik bittiğinde ekran bodycam'e geçer: "SAHA KAYDI — DEMİR-1 — tarih / saat" damgası ve 1–2 saniyelik dijital bozulma.
- Araçlar: `arac/bearcat_g3` (Çelik), `arac/swat_minibus` (ekip minibüsü), `arac/polis_arabasi` + `arac/tepe_lambasi` (dış çember), `arac/helikopter_animasyonlu` (Atmaca, animasyonlu rotor ve kapı), `arac/md500` (uzak plandaki helikopter).
- Polis işaretleri jenerik: lacivert zemin, gri "TMŞ" yazısı, kurgusal bir kalkan logosu.

### 0.8 Elimizdeki varlıklar ve görevlere dağılımı

| Varlık (`Assets/Fab/Baskin/...`) | Nerede kullanılır |
|---|---|
| `ortam/amerikan_ev` | G1 dış cephe ve mutfak tabanı. G6 çiftlik evi için yeniden dokulanmış iç mekân |
| `ortam/banyo` (modüler, harap) | G1 üst kat banyosu, G2 5C banyosu, G4 fabrika tuvaletleri, G8 tünel personel odası |
| `ortam/bina_koridoru` | G2 kat koridoru, G3 idari koridor, G5 personel koridoru |
| `ortam/uyusturucu_lab` | G1 üst kat lab, G4 karışım salonu, G8 sığınak lab |
| `ortam/kirli_yatak` | G1 salon şiltesi, G4 evsiz kanadı, G6 samanlık, G8 nöbetçi köşesi |
| `ortam/cop_torbalari_1/2`, `polyhaven/trashbag` | Her haritada dağınıklık |
| `ortam/depo` | G3 ecza deposu kabuğu, G7 Depo 7 |
| `ortam/motel` | Bu kampanyada kullanılmıyor. Yedek: ileride bir "yol kenarı otel" görevi için (bkz. §9) |
| `polyhaven/sofa_01/02`, `armchair_01` | G1 salon, G2 daireler, G5 VIP, G6 oturma odası |
| `polyhaven/old_bed_frame` | G1 yatak odaları, G2 5A, G6 üst kat |
| `polyhaven/drawer_cabinet`, `wooden_bookshelf_worn` | Yatak odaları, ofisler, G6 çiftlik evi |
| `polyhaven/electric_stove`, `vintage_microwave` | G1 mutfak, G2 daire mutfakları, G6 mutfak |
| `polyhaven/dining_table` | G1 paketleme masası, G6 rehine masası |
| `polyhaven/metal_office_desk` | G3 depo ofisi, G4 ustabaşı odası, G5 muhasebe, G7 vardiya ofisi, G8 Kâhya masası |
| `polyhaven/cardboard_box_01`, `plastic_crate_01` | Paketleme, depo rafları, kanıt istifleri |
| `polyhaven/metal_trash_can` | Sokaklar, arka avlular |
| `polyhaven/street_lamp_01/02` | G1 sokak (sodyum turuncusu), G2 cadde, G7 rıhtım |
| `polyhaven/fire_hydrant`, `utility_box_01` | Sokak dokusu. `utility_box_01` = **elektrik panosu** (G1 garaj, G3 şalter, G5 trafo, G6 jeneratör) |
| `polyhaven/modular_chainlink_fence` | G4 fabrika çevresi, G7 liman sahası, G3 depo otoparkı |
| `polyhaven/security_light` | Hareket sensörlü projektörler: NVG beyazlama tuzağı |
| `polyhaven/modular_urban_apartments_facade`, `modular_fire_escape` | G2 Lale Apartmanı dış cephesi ve **yangın merdiveni girişi** |
| `polyhaven/megaphone_01` | G3 müzakereci, G6 (kullanılmaz: sessiz baskın), G7 teslim çağrısı |
| `polyhaven/security_camera_01` | G1 veranda, G3 depo, G5 kulüp, G7 rıhtım (monitörler deliller arasında) |
| `ekipman/*` (kalkan, flashbang, taser, telsiz, delil torbası, kelepçe, c4, silah kemeri) | Oyuncu teçhizatı. `delil_torbasi` delil toplama animasyonunda |
| `silah/*` | Polis: MP5, Benelli, G17. Şüphelilere aynı modellerin yıpranmış dokulu türevleri |

**Eksik ve modellenmesi gereken parçalar:** çocuk odası mobilyası, terazi ve poşet, IR kimyasal ışık; tekstil dokuma makineleri ve iplik bobinleri; kulüp bar tezgâhı, DJ kabini ve sarnıç sütunları; konteyner ve forklift; ahır, samanlık ve traktör; metro rayı, tünel kesitleri ve havalandırma bacası. Basit geometri ve tekrar eden modüller olduğu için hızlı çıkar.

---
## 1. SEDİR SOKAK — kod adı "KÜL OCAĞI"

| Künye | |
|---|---|
| **Mekân** | Akçalı Mahallesi, Sedir Sokak No: 14. Bitişik garajlı, iki katlı müstakil ev, arka bahçe |
| **Saat / hava** | 02:40, açık, ayaz. Dolunaydan iki gün sonra (ay ışığı var). Sokakta sodyum lambası turuncusu |
| **Işık** | Ev elektriği açık ama loş. Salonda TV, mutfakta titreyen floresan, üst kat koridorunda ampul patlak, lab'da kırmızı ısıtıcı lambası. Garajda sigorta panosu var: kesilirse bütün ev karanlığa gömülür |
| **Zorluk** | 1/8 (eğitici görev) |
| **Şüpheli / sivil** | 3–5 / 2–3 |
| **Harita anahtarı** | `SedirSokak` |
| **Süre hedefi** | 10–15 dk |

### 1.1 Arka plan

Kasım ayında Akçalı Lisesi'nden 16 yaşındaki **Deniz Kaplan**, okulun arkasındaki parkta bir bankta ölü bulundu. Cebinden köşesine küçük bir kuzgun damgası basılmış gri bir poşet çıktı. Bu, Derinkale'de Kül'den ölen dokuzuncu çocuktu. Mahalle muhtarının ağzından, gazetelerde ilk kez o cümle çıktı: *"Bu zehir bizim sokaklarda pişiyor."*

Sedir Sokak 14, yirmi yıldır **Ercan Yalçınkaya**'nın evi. Ercan Demirhan'daki boya fabrikası kapanana kadar orada kimya teknisyeniydi. İş gitti, borç geldi, sonra bir gün kayınbiraderi Serkan bir teklif getirdi. Şimdi evin üst katındaki eski dikiş odası Kül mutfağı, yemek odası paketleme masası, garaj ise kuryelerin buluşma yeri. Ercan'ın eşi Gülay her şeyi biliyor ve susuyor. Sekiz yaşındaki oğulları Emir hiçbir şeyi bilmiyor, sadece babasının "işi"nden sonra evin neden hep çamaşır suyu koktuğunu soruyor.

Komşulardan biri iki haftadır geceleri garajın önüne yanaşan motosikletleri ve üst kat penceresinin hep folyoyla kapalı olmasını ihbar ediyor. Narkotik iki gece fiziki takip yaptı ve kuryelerden birinin poşetinde aynı kuzgun damgasını buldu. Mahkeme gece baskını için arama ve gözaltı kararı verdi. Kuzgun ağına ilk kez dokunulacak.

### 1.2 Brifing (Kule, telsiz)

> "Demir ekibi, Kule. Hedef Akçalı, Sedir Sokak on dört. İki katlı müstakil ev, bitişik garaj, arka bahçe. Evde Kül üretimi yapıldığı değerlendiriliyor. Üç ile beş arası şüpheli bekliyoruz. En az biri pompalı tüfekli. Evde bir kadın ve sekiz yaşında bir çocuk var; çocuk üst katta, sokak tarafındaki odada uyuyor olabilir. Üst katta kimyasal var, oraya kırma şarjı ve flaş yok. Hedef: herkesi canlı al, laboratuvarı ve defterleri güvenceye al. Ön kapıda kamera var, salondaki monitöre bağlı. Arka bahçede projektör var, gece görüşüyle ona bakmayın. Yeşil ışık sizde. Kule, tamam."

### 1.3 Hedefler

- **Zorunlu:** Bütün şüphelileri gözaltına al ya da etkisiz hâle getir.
- **Zorunlu:** Çocuğu (Emir) ve diğer sivilleri güvenli şekilde tahliye et.
- **Zorunlu:** Üst kattaki laboratuvarı güvenceye al.
- **Ek:** Ercan Yalçınkaya'yı ("Usta") canlı gözaltına al.
- **Ek:** Usta'nın teslimat defterini bul.
- **Ek:** Garajdaki silah çantasını güvenceye al.
- **Ek:** Bütün sivilleri ve şüphelileri Kule'ye rapor et.

### 1.4 Şüpheliler

| Ad | Takma ad | Arketip | Silah | Nerede bulunur | Kısa geçmiş |
|---|---|---|---|---|---|
| Ercan Yalçınkaya | **Usta** | Korkak | Tabanca (çekmecede) | Üst kat lab, ya da yatak odası gömme dolabı | 51 yaşında, eski boya fabrikası teknisyeni. Borç yüzünden Kül pişirmeye başladı. Polisi görünce önce saklanır, köşeye sıkışırsa ateş eder |
| Serkan Dumlu | **Dumlu** | Saldirgan | Pompalı tüfek | Salon (TV karşısında) ya da garaj | Gülay'ın kardeşi, işi eve getiren kişi. Mala sahip çıkar, kapıya ateş açabilir |
| Cihan Avcı | **Motor** | Sinsi | Tabanca + bıçak | Garaj, bahçe kulübesi, ya da çamaşır odası kapı arkası | 23 yaşında motosikletli kurye. Kapı arkasında bekler, arkadan dolanır |
| Oğuz Teke | **Terazi** | Korkak | Tabanca (masada) | Paketleme odası, ya da merdiven altı tuvalet | Paketçi. İlk bağırışta çoğu zaman teslim olur, ama elleri titrer |
| Rıza Baş | **Kirpi** | Delirmis | Mutfak bıçağı | Üst kat depo odası, ya da bahçede | Kül bağımlısı gözcü. Üç gündür uyumamış. Silahsız da olsa üstüne koşar: taser'ın yeri burası |

*Rastgele dağılım:* Her oynayışta 3–5 şüpheli. Usta ve Dumlu her zaman var, diğer üçü havuzdan gelir.

### 1.5 Siviller

| Ad | Tip | Rol |
|---|---|---|
| Gülay Yalçınkaya | Uyumsuz | Ercan'ın eşi. Çocuğuna ulaşmak için polisin emirlerini dinlemez, bağırır, kollarını savurur. Taser yerine sabırla bağır |
| Emir Yalçınkaya (8) | Saklanir | Çocuk odasındaki dolapta ya da yatağın altında. Bulunursa elleri havada ağlar. Kelepçelenmez, refakatle çıkarılır |
| Volkan Er | Kacar | Müşteri ya da bağımlı. Merdiven altı tuvalette ya da salonda. Polisi görünce arka kapıya koşar |

### 1.6 Toplanabilir deliller

| Delil | Açıklama (oyunda görünen metin) | Yer |
|---|---|---|
| Kuzgun damgalı poşetler | "Gri toz, yirmi poşet. Her birinin köşesinde aynı damga: küçük bir kuzgun." | Paketleme odası, yemek masası |
| Usta'nın teslimat defteri | "Spiral defter. Son sayfa: 'Perşembe — L.A. 5. kat — Bulut. 2 koli.' Altı çizili." | Yatak odası kasası ya da lab tezgâhı |
| Kayıtlı olmayan telefon | "Ekranı çatlak. Son mesaj, bilinmeyen numara: 'Kâhya memnun değil. Rengi griye çek.'" | Mutfak tezgâhı ya da Dumlu'nun cebi |
| Silah çantası | "Üç tabanca, seri numaraları kazınmış. Çantanın içinde liman fişi: Kuşkonmaz Gümrük Sahası." | Garaj, tezgâh altı |
| Lab numunesi | "Kurumakta olan gri tabaka. Laboratuvar analizine gönderilecek." | Üst kat lab |
| Emir'in çizimi | "Boya kalemiyle çizilmiş: babası, maskeli iki adam ve kuş başlı, takım elbiseli bir adam. Altında 'BABAMIN PATRONU' yazıyor." | Çocuk odası duvarı ya da buzdolabı kapağı |

### 1.7 Çevresel anlatım (oda oda)

**Sokak (dış, kırmızı ve beyaz yüz)**
- Sodyum sokak lambası (`polyhaven/street_lamp_01`) bütün sokağı turuncuya boyar. Ev cephesi bu ışıkta kalır, ön giriş "aydınlık sahne" gibidir.
- Kaldırımda yangın musluğu (`polyhaven/fire_hydrant`), evin köşesinde elektrik dağıtım kutusu (`polyhaven/utility_box_01`).
- Karşı kaldırımda yan yatmış bir çocuk bisikleti. Evin önünde kapı kolu çiziklerle dolu eski bir sedan.
- Komşu evin penceresinde perdenin arkasından bakan yaşlı bir siluet var: ihbarcı. Sinematikte kısa bir an görünür.
- Duvarda tebeşirle çizilmiş küçük bir kuzgun var. Kuryeler için "burası mal yeri" işareti.

**Ön veranda**
- Veranda lambası sensörlü: yaklaşınca yanar ve NVG'yi beyazlatır.
- Kapının üstünde güvenlik kamerası (`polyhaven/security_camera_01`).
- Kapıya bantlanmış ödenmemiş elektrik faturası ihtarı. Paspasın altında anahtar yok, ama paspas "HOŞ GELDİNİZ" yazıyor.

**Giriş holü**
- Dar hol, karşıda merdiven, solda salon kemeri: ilk ölüm hunisi.
- Portmantoda bir çocuk montu ve bir deri ceket yan yana asılı. Yerde çocuk ayakkabıları, yanında çamurlu bir erkek botu.
- Duvarda çerçeveli aile fotoğrafı (düğün). Cam çatlak, biri yumrukla vurmuş.
- Kokuyu bastırmak için konmuş üç oda spreyi. Halıda çamaşır suyu lekeleri.

**Salon**
- Kanepe (`polyhaven/sofa_02`), yerde kirli bir şilte (`ortam/kirli_yatak`). Biri burada uyuyor.
- Sessize alınmış TV'de gece maç özeti oynuyor. Mavi titreyen ışık odadaki tek ışık kaynağı.
- Sehpada güvenlik kamerası monitörü: ön kapı görüntüsü. Oyuncu kendi ekibini monitörde görebilir.
- Kül tablası taşmış, pizza kutuları, iki enerji içeceği. Kanepenin yanında yere dayanmış pompalının kutusu.

**Paketleme odası (eski yemek odası)**
- Yemek masası (`polyhaven/dining_table`) üzerinde hassas terazi, yüzlerce boş poşet, damga mührü ve mürekkep ıstampası.
- Duvarda eski bir manzara tablosunun üstüne bantla tutturulmuş sipariş listesi: "Lale 2 koli, Demirhan ?".
- Pencereler bantla kapatılmış battaniyelerle örtülü. Masanın altında yarım dolu koli (`polyhaven/cardboard_box_01`).
- Tavanda sarı ışıklı tek bir ampul. Döngü: hol → paketleme odası → mutfak → salon → hol.

**Mutfak**
- Ocak (`polyhaven/electric_stove`) üzerinde soğumuş bir tencere mercimek çorbası, yanında üç tabak, biri çocuk tabağı. **Yarım kalmış bir aile yemeği.**
- Floresan titriyor (`FloresanTitreme`). NVG'de gözü yoran yanıp sönmeler.
- Buzdolabında Emir'in karnesi ve çizimi, hemen yanında mıknatısla tutturulmuş bir "ödemeler" listesi.
- Mikrodalga (`polyhaven/vintage_microwave`) kapağı açık, içinde para destesi saklanmış.
- Arka kapı camlı ve bahçeye açılıyor. Ada tezgâh giren için ilk siper.

**Çamaşır odası / tuvalet / arka antre**
- Dar geçit, mutfak ile garaj arasında. Dar boğaz.
- Çamaşır makinesinin üstünde kimyasal eldivenler ve gaz maskesi. Kova dolusu çamaşır suyu.
- Merdiven altı tuvalet: kapı içeriden kilitli. Volkan ya da Terazi burada saklanıyor olabilir. Kapının altından ışık sızar.

**Garaj**
- Krikoya alınmış bir motosiklet, tezgâh, duvarda çete grafitisi: "KZG" ve kuzgun.
- Sigorta panosu (`polyhaven/utility_box_01`). Oyuncu ya da Demir-2 şalteri indirebilir. O andan sonra bütün ev karanlığa gömülür, NVG zorunlu olur, şüpheliler de sese yönelir.
- Tezgâh altında silah çantası. Rulo kapı kapalı, açılırken gürültü yapar (bütün evin morali sarsılır ama şüpheliler de uyanır).
- Plastik kasalar (`polyhaven/plastic_crate_01`) içinde boş bidonlar.

**Üst kat koridoru**
- L şeklinde koridor, ampul patlak, tamamen karanlık. Merdiven başı ikinci ölüm hunisi.
- Halıda sürüklenmiş bir şeyin izi (bidon), duvarda çocuk boyu çizgileri ("Emir 6 yaş", "Emir 7 yaş").

**Ebeveyn yatak odası**
- Yatak (`polyhaven/old_bed_frame`), şifonyer (`polyhaven/drawer_cabinet`). Gömme dolap: Usta'nın saklanma yeri.
- Komodinde bir dua kitabı ve sakinleştirici kutusu (Gülay'ın). Yatağın kenarında yarım kalmış bir valiz: Gülay kaçmayı düşünüyordu.
- Duvara gömülü küçük kasa: defter ve para.

**İkinci yatak odası (misafir)**
- Dumlu'nun odası. Yerde yatak, duvara dayalı fitness halteri, masada boş fişek kutusu.
- Pencere arka bahçeye bakar: buradan bahçeye ateş edilebilir.

**Çocuk odası**
- Yıldızlı gece lambası (mavi, yumuşak): NVG'de tatlı bir parıltı.
- Duvarda çocuk çizimleri, bunların arasında "kuş başlı adam". Yerde oyuncak araba ve Lego. Yatak dağınık, dolap kapağı aralık.
- **Devrilmiş sandalye ve yere düşmüş masal kitabı:** Emir sesleri duyup saklanmış.

**Lab (eski dikiş odası)**
- `ortam/uyusturucu_lab` tabanı. Pencereler alüminyum folyoyla kaplı. Kırmızı ısıtıcı lambası, aspiratör uğulduyor.
- Masada bidonlar, cam kaplar, kurutma tepsileri. Köşede eski dikiş makinesi: odanın eski hâli.
- Duvarda bir not: "SICAKLIK 60'I GEÇMESİN — USTA". Burada kırma şarjı ve flaş yasak; brifing uyarır, kural ihlali karnede not düşürür.

**Banyo**
- `ortam/banyo` tabanı, yarı harap. Küvette mavi bidonlar, aynada buğu izinde bir parmakla yazılmış "BIRAK" kelimesi (Gülay).
- Lavaboda kan izi: Kirpi kendini kesmiş.

**Depo odası**
- Merdiven başında küçük oda. Koli yığınları, eski bebek arabası, çatı arası kapağı.
- Kirpi burada, karanlıkta, dizlerini karnına çekmiş oturuyor olabilir. Kapı açılınca bağırarak üstüne gelir.

**Arka bahçe**
- Ahşap çit, arka sokağa kapı. Hareket sensörlü projektör (`polyhaven/security_light`): **NVG beyazlama tuzağı.**
- Köpek kulübesi boş, zincir yerde: köpeği geçen hafta zehirlenmiş. Bahçe kulübesinde kuryelerin motosiklet kaskları.
- Çöp konteyneri (`polyhaven/metal_trash_can`) taşmış, yanında çöp torbaları (`ortam/cop_torbalari_2`) içinde boş bidonlar.

### 1.8 Giriş noktaları

| Giriş | Yol | Risk / avantaj |
|---|---|---|
| **A — Ön kapı (beyaz)** | Sokak → veranda → hol | Kamera ve sensör lambası seni ele verir. Takviyeli kapı: koçbaşı ya da pompalı gerekir. Holde karşıdan merdiven, soldan salon: çapraz ateş |
| **B — Arka bahçe (siyah)** | Arka sokak → bahçe kapısı → mutfak camlı kapısı | Karanlık ve sessiz, ama projektör var. Dumlu'nun odasının penceresi bahçeye bakar |
| **C — Garaj yan kapısı (yeşil)** | Garaj yolu → yan kapı → garaj → çamaşır odası → mutfak | Sessiz. Sigorta panosuna doğrudan erişim var. Çamaşır odası dar boğazı tek kişilik |
| **D — Rulo kapı** | Garaj ön yüzü | Gürültülü: bütün evin morali düşer ama herkes uyanır. Dinamik giriş için |

### 1.9 Taktik notlar

- **Ölüm hunileri:** ön hol (merdiven ve salon kemeri), merdiven başı (karanlık L koridor), çamaşır odası (dar, iki kapılı).
- **Pusu noktaları:** çamaşır odası kapı arkası (Motor), yatak odası gömme dolabı (Usta), depo odası (Kirpi), misafir odası penceresi (Dumlu bahçeyi tutar).
- **Döngü:** zemin katta hol, salon, mutfak ve paketleme odası birbirine bağlı. Şüpheli bir kapıdan girip öbüründen arkana çıkabilir.
- **Kurallara uygun güç:** Kirpi silahsız koşabilir; bıçak yoksa ölümcül güç ceza. Gülay uyumsuz ama silahsız. Taser ya da biber gazı yerine sabırla bağırmak not artırır.
- **Lab kuralı:** Lab'a flaş ya da şarj kullanmak "tehlikeli madde ihlali" cezası.

### 1.10 Gece görüşü anları

- **Üst kat koridoru:** ampul patlak, tamamen karanlık. NVG ilk kez zorunlu.
- **Sigorta kesilirse:** bütün ev karanlık. TV ve floresan susar, sadece aspiratör ve çocuk odasındaki pilli gece lambası kalır. Bu, eğitici bir NVG anı.
- **Tuzaklar:** veranda sensör lambası, bahçe projektörü, mutfak floresanı. NVG açıkken bunlara bakmak beyazlama yapar.
- **IR strobe:** Demir-3'ün kalkanındaki strobe, karanlık koridorda dost kimliği gösterir.
- **Flaş:** Zemin katta flaş serbest; NVG açıkken atılan flaş seni de kör eder.

### 1.11 Giriş sinematiği: "Sessiz Yanaşma"

1. **Geniş plan, yukarıdan:** Akçalı'nın uykudaki sokakları, sodyum turuncusu, bir köpek havlaması. Uzak planda `md500` silueti geçer, ses yok.
2. **İç plan, ekip minibüsü (`swat_minibus`):** Kırmızı kabin ışığı. Demir-2 koçbaşını dizine dayamış, Demir-4 flaşların pimini kontrol ediyor. Telsizde Kule: "Son bir dakika."
3. **Yakın plan:** Bir eldiven NVG'yi kasktan indirip tekrar kaldırır. Yeşil bir parlama.
4. **Dış plan, sokak:** Minibüs farlarını söndürerek Sedir Sokak'a girer, iki ev öncesinde durur. Kapılar sessizce açılır.
5. **Komşu pencere:** Perdenin arkasında yaşlı ihbarcı, telefonunu göğsüne bastırıp perdeyi yavaşça kapatır.
6. **Ön kapı, alçak açı:** Ekip verandada kademelenir. Kameranın kırmızı LED'i yanıp söner.
7. **Kesme → bodycam:** "SAHA KAYDI — DEMİR-1 — 02:41". Demir-2 fısıldar: "Hazırız."

### 1.12 Görev sonu özetleri (karne)

**Başarı:**
> "Sedir Sokak 14'teki laboratuvar söküldü. Ercan Yalçınkaya ('Usta') ve ekibi gözaltında. Sekiz yaşındaki Emir, çocuk esirgeme ekibine sağ salim teslim edildi. Usta'nın defterindeki tek satır bir sonraki adresi veriyor: Yenidere, Lale Apartmanı, beşinci kat. Kuzgun ilk tüyünü kaybetti."

**Başarısızlık:**
> "Baskın kontrolden çıktı. Evde ateş açıldı, sivil kayıp ya da ağır kural ihlali yaşandı. Laboratuvar dağıldı, defter yanmış ya da kayıp. Mahalle muhtarı sabah kameralara konuşuyor: 'Zehri pişirenleri değil, sokağımızı yaktınız.' Kuzgun damgalı poşetler ertesi gece yine parkta."

---
## 2. LALE APARTMANI — kod adı "ISLAK KAT"

| Künye | |
|---|---|
| **Mekân** | Yenidere Mahallesi, Çınaraltı Caddesi, Lale Apartmanı, 5. kat (4 daire: 5A–5D, ortak koridor, yangın merdiveni, çatıya çıkış) |
| **Saat / hava** | 23:50, sağanak yağmur, rüzgârsız. Oluklardan şelale gibi su akıyor |
| **Işık** | Daireler aydınlık ama perdeli. Kat koridorunun otomatiği bozuk: koridor karanlık, sadece asansörün yeşil düğme ışığı ve EXIT tabelası var. Cadde sokak lambası ıslak asfaltta parlar |
| **Zorluk** | 2/8 |
| **Şüpheli / sivil** | 4–6 / 3–5 |
| **Harita anahtarı** | `LaleApartmani` |
| **Süre hedefi** | 12–18 dk |

### 2.1 Arka plan

Usta'nın defterindeki "L.A. 5. kat — Bulut" satırı Yenidere'deki Lale Apartmanı'na çıktı. Beşinci katın dört dairesinden ikisi (5B ve 5C) altı ay önce aynı kişiye kiralanmış ve aradaki duvar kırılarak birleştirilmiş. Kiracı **Bülent Arslan, takma adı "Bulut"**. Şehrin kuzeyinde Kül'ün perakende dağıtımını yöneten adam. Scooter'lı liseli kuryeleri, "teslimat uygulaması" diye kullandığı telefonları ve duvarda bir sınıf tahtası gibi asılı semt haritasıyla çalışıyor.

Aynı katta **5A**'da yalnız yaşayan 79 yaşındaki emekli öğretmen **Hayriye Tuncel**, **5D**'de ise iki üniversite öğrencisi oturuyor. Hayriye Hanım iki kez apartman yöneticisine "gece yarısı merdivenlerde çocuklar inip çıkıyor" diye dilekçe vermiş. Yönetici dilekçeyi Bulut'a göstermiş ve karşılığında kapısına bir zarf bırakılmış.

Baskın saati gizli tutuldu. Yine de baskından on dakika önce Bulut'un telefonuna bilinmeyen bir numaradan tek satırlık bir mesaj düşüyor: *"Geliyorlar. 23.50."* Ekip içeri girdiğinde şüpheliler hazır olacak: koridor kapısı takozlanmış, tuvalete mal dökülüyor, biri yangın merdiveninden kaçmaya çalışıyor. **Bu, kampanyanın ilk "biri bizi sattı" anı.**

### 2.2 Brifing (Kule, telsiz)

> "Demir ekibi, Kule. Hedef Yenidere, Lale Apartmanı, beşinci kat. Hedef daireler beş-be ve beş-ce, aradaki duvar kırılmış, tek daire gibi düşünün. Dört ile altı arası şüpheli. Aynı katta iki sivil daire var: beş-a'da yaşlı bir kadın, beş-de'de iki öğrenci. Kat koridoru karanlık, otomatik bozuk. Arka cephede yangın merdiveni var, beşinci kat penceresine çıkıyor. Elimizde Bulut'un telefonları ve defteri lazım, mal tuvalete gitmeden girin. Yağmur sesinizi örter ama şüphelilerin de hazırlıklı olduğunu varsayın. Yeşil ışık. Kule, tamam."

### 2.3 Hedefler

- **Zorunlu:** Bütün şüphelileri gözaltına al ya da etkisiz hâle getir.
- **Zorunlu:** Kat sakinlerini (5A ve 5D) güvenceye al.
- **Zorunlu:** Bülent Arslan'ı ("Bulut") gözaltına al.
- **Ek:** Mal tuvalete dökülmeden banyoya ulaş.
- **Ek:** Bulut'un dağıtım defterini ve telefonlarını güvenceye al.
- **Ek:** Yangın merdiveninden kaçan kuryeyi yakala.

### 2.4 Şüpheliler

| Ad | Takma ad | Arketip | Silah | Nerede bulunur | Kısa geçmiş |
|---|---|---|---|---|---|
| Bülent Arslan | **Bulut** | Profesyonel | Tabanca (susturuculu) | 5C ofis odası (harita ve telefonlar), ya da 5B mutfak | 38 yaşında, eski kurye şirketi müdürü. Soğukkanlı. Avantajlıysa çatışır, kaybedeceğini anlarsa teslim olur ve avukat ister |
| Kemal Sert | **Balyoz** | Saldirgan | Pompalı tüfek | Takozlu koridor kapısının arkası (5B holü) | Bulut'un koruması, eski boksör. Kapıya ateş açabilir |
| Yusuf Kaya (19) | **Scooter** | Korkak | Tabanca | 5B yatak odası penceresi ya da yangın merdiveni | Liseyi bırakmış kurye. Önce kaçmayı dener, yangın merdiveninde sıkışırsa teslim olur |
| Taner Öz | **Saat** | Sinsi | Tabanca | 5C banyosu (malı döküyor) ya da 5C giyinme dolabı | Bulut'un sağ kolu. Banyo kapısını kilitler, delilleri yok eder |
| Gökhan Ilgaz | **Kırık** | Delirmis | Satır | Çatı kapısı merdiveni ya da 5B balkonu | Kül bağımlısı, kendi malını içmiş. Bağırışlara tepki vermez, üstüne yürür |
| Serdar Tan | **Yönetici** | Korkak | Silahsız (telefon) | 5D'nin kapısında, öğrencileri susturmaya çalışırken | Apartman yöneticisi. Para alıp sustu. Silahsız: ölümcül güç ağır ceza |

### 2.5 Siviller

| Ad | Tip | Rol |
|---|---|---|
| Hayriye Tuncel (79) | Donar | 5A. Sabahlığıyla kapısını aralar ve olduğu yerde donar kalır. Dilekçelerin sahibi. Bulunursa "Ben söylemiştim" der |
| Ece Bayram | Saklanir | 5D. Öğrenci. Banyoya kilitlenir, telefonla 112'yi arıyor |
| Mert Yıldız | Kacar | 5D. Öğrenci. Koridora fırlar, polisi görünce merdivene koşar |
| Selin Arslan | Uyumsuz | 5B. Bulut'un kız kardeşi, kalıyor. Polise bağırır, kapıyı kapatmaya çalışır |
| Burak (16) | Donar | 5B salon. Para almaya gelmiş yeni kurye. Çocuk sayılır, gözaltında özen gerekir |

### 2.6 Toplanabilir deliller

| Delil | Açıklama | Yer |
|---|---|---|
| Dağıtım defteri | "Muhasebe defteri gibi tutulmuş: semt semt satış. Son sayfa: 'Ham madde yok. Kerpeten ekibi S.E.'yi alacak. 3 gün.'" | 5C ofis masası ya da Bulut'un çantası |
| Uyarı mesajı | "Bulut'un telefonu. Saat 23.40, bilinmeyen numara: 'Geliyorlar. 23.50.' Numara bir saat sonra kapatılmış." | Bulut'un cebi ya da ofis masası |
| Semt haritası | "Duvara asılı Derinkale haritası. Okulların yanına kırmızı raptiye. Akçalı'daki raptiye sökülmüş, yerine bir haç çizilmiş." | 5C ofis duvarı |
| Kurye telefonları | "On iki ucuz telefon, bir ayakkabı kutusunda. Hepsinde aynı 'teslimat' uygulaması." | 5B yatak odası |
| Yönetici zarfı | "Kahverengi zarf. İçinde para ve not: 'Dilekçeler artık gelmesin.'" | Yöneticinin cebi ya da 5A kapı paspası altında |
| Islak poşetler | "Klozetin dibinden kurtarılmış, yarısı erimiş kuzgun damgalı poşetler." | 5C banyosu (Saat dökemeden ulaşılırsa tam, sonra yarım) |

### 2.7 Çevresel anlatım (oda oda)

**Cadde ve dış cephe**
- `polyhaven/modular_urban_apartments_facade` ile sekiz katlı, yorgun bir apartman. Balkonlarda çamaşır, uydu çanakları, klima motorlarından damlayan su.
- Sokak lambası (`polyhaven/street_lamp_02`) ıslak asfaltta uzun yansımalar bırakır. Çöp konteynerleri (`polyhaven/metal_trash_can`) devrilmiş, yağmur suyu içlerinden taşıyor.
- Arka cephede **yangın merdiveni** (`polyhaven/modular_fire_escape`): metal basamaklar kaygan, her adımda tıngırdar.
- Duvarda yağmurla akmış bir sprey **kuzgun**, altında "KZG".

**Apartman girişi ve merdiven boşluğu**
- Kırık posta kutuları, birinin kapağında "5B — İSİM YOK".
- Merdiven boşluğunda otomatik çalışıyor ama beşinci kat sahanlığında sönüyor. Asansör beşinci katta bekletilmiş (kapısına sandalye sıkıştırılmış): şüpheliler asansörün gelmesini istemiyor.

**Beşinci kat koridoru**
- `ortam/bina_koridoru` tabanı. Uzun, dar, karanlık. Sadece EXIT tabelasının yeşil ışığı ve asansörün düğme LED'i var.
- Duvarda eski bir apartman ilanı: "Gece 23'ten sonra gürültü yapmayınız — Yönetim".
- Yerde ıslak ayak izleri 5B'ye gidiyor. Islak bir scooter kaskı 5B kapısının önünde.
- 5B kapısı **takozlu**: koçbaşı ya da pompalı gerekir. 5C kapısı kilitli. 5A'nın kapısı bir parmak aralık, zincirli.

**5A — Hayriye Tuncel'in dairesi**
- Dantel örtüler, duvarda öğrencilerinden kalma bir "Öğretmenler Günü" plaketi.
- Sehpada yarım bardak çay ve okuma gözlüğü. TV'de gece haberleri.
- Masada yöneticiye yazılmış üçüncü dilekçenin taslağı: "Polisi aramaktan korkuyorum."
- Yatak (`polyhaven/old_bed_frame`), kitaplık (`polyhaven/wooden_bookshelf_worn`).

**5B — "Kurye dairesi"**
- Hol: ayakkabılıkta onlarca spor ayakkabı, duvarda kask askısı. Balyoz takozlu kapının arkasında bekliyor.
- Salon: iki kanepe (`polyhaven/sofa_01`), oyun konsolu, enerji içeceği kutuları. Yerde para sayma makinesi. Duvarda yarım bırakılmış bir maç.
- Mutfak: ocakta yanmış makarna, lavabo bulaşıkla dolu. Buzdolabında sadece enerji içeceği.
- Yatak odası: ranzalar, kurye telefonlarıyla dolu ayakkabı kutusu. Pencere açık, perde yağmurla ıslanıp içeri savruluyor: Scooter yangın merdivenine çıkmış.
- Balkon: kırık saksılar, yağmurda bir sandalye. Kırık burada sigara içerken yakalanabilir.

**Kırık duvar (5B ↔ 5C geçişi)**
- Balyozla kırılmış, kenarları sıvası dökük bir geçit, üstüne naylon perde asılmış. Döngü: koridor → 5B → duvar → 5C → koridor.
- **Ölüm hunisi:** Naylonun arkası görünmez, geçitte iki yönden ateş yenebilir.

**5C — "Ofis"**
- Ofis odası: metal masa (`polyhaven/metal_office_desk`), üç monitör, duvarda semt haritası ve kırmızı raptiyeler. Bir beyaz tahtada kurye isimleri ve vardiya çizelgesi.
- Raptiyelerin yanında küçük kuzgun çıkartmaları.
- Banyo (`ortam/banyo`): Saat klozete poşet döküyor, sifon sesi duyulur. Ek hedef zamanlayıcısı burası.
- Giyinme dolabı: askılarda takım elbiseler (Bulut'un), arkada saklanmış bir spor çanta dolusu para.

**5D — Öğrencilerin dairesi**
- Duvarda konser afişleri, masada ders kitapları, yerde laptop. Pizza kutusu (`polyhaven/cardboard_box_01`).
- Banyo kapısı kilitli: Ece içeride 112 ile fısıldaşıyor.

**Çatı kapısı**
- Dar merdiven, kilidi kırık demir kapı. Çatıda su depoları ve yağmur. Kırık buraya kaçabilir.

### 2.8 Giriş noktaları

| Giriş | Yol | Risk / avantaj |
|---|---|---|
| **A — Ana merdiven** | Bina girişi → merdiven → karanlık koridor | En hızlı yol. Koridor uzun ve dar, 5B kapısı takozlu. Asansör sahanlığında pusu |
| **B — Yangın merdiveni (siyah)** | Arka avlu → metal merdiven → 5B yatak odası penceresi | Sessiz ve beklenmedik. Kaçmaya çalışan Scooter'la burada karşılaşırsın. Islak basamaklarda ses çıkar |
| **C — Çatı** | Bitişik binanın çatısı → çatı kapısı → merdivenle 5. kata iniş | Kırık'la karşılaşma riski. Koridora arkadan girer |

### 2.9 Taktik notlar

- **Hazırlıklı şüpheliler:** Baskın sızdırıldığı için şüpheliler alarmda başlar (moral yüksek, stres orta). İlk dakika en tehlikelisi.
- **Ölüm hunileri:** 5B holü (Balyoz takozlu kapının hemen arkasında), kırık duvar geçidi, koridorun dirseği.
- **Döngü:** 5B, duvar ve 5C arasında şüpheliler yer değiştirir. Ekibi bölmek (Kırmızı → 5B, Mavi → 5C) eşzamanlı giriş sağlar.
- **Kurallara uygun güç:** Yönetici ve Burak silahsız. Yağmur ve karanlıkta telefonu silaha benzetme riski var; ateşten önce bağır.
- **Delil yarışı:** Saat banyoda 90 saniye içinde malı bitirir. Ek hedefi tutturmak için 5C'ye öncelik ver.

### 2.10 Gece görüşü anları

- **Kat koridoru:** tamamen karanlık. Asansör LED'i ve EXIT tabelası NVG'de iki parlak nokta. Biri koridorun ucunda yürürse EXIT ışığının önünden geçerken siluet olur.
- **Yangın merdiveni:** Yağmur NVG'de "kar yağıyor" gibi görünür. Pencereden içeri bakınca aydınlık 5B yatak odası beyazlamaya yol açar; içeri girmeden NVG'yi kaldır.
- **Kesik kat sigortası (isteğe bağlı):** Demir-5 bodrumdaki pano ile beşinci katın elektriğini kesebilir. Bütün daireler kararır, şüpheliler fenerlerini yakar ve yerlerini ele verir.
- **Flaş:** Koridorda flaş atılırsa uzun düz koridor bütün ekibi etkiler. NVG'yi önceden kaldır.

### 2.11 Giriş sinematiği: "Yağmur Perdesi"

1. **Hava plan:** Yağmurun altında Yenidere'nin çatıları. Kamera Lale Apartmanı'nın beşinci katına yavaşça yaklaşır, perdeli pencerelerden mavi TV ışığı sızıyor.
2. **İç plan, 5C:** Bulut telefonu masaya bırakır. Ekranda: "Geliyorlar. 23.50." Saate bakar: 23.41. Ceketini alır.
3. **Dış plan, cadde:** Çelik (`bearcat_g3`) farları kapalı, köşede durur. Su birikintilerinde dalgalar.
4. **Arka avlu:** Demir-3 ve Demir-5 yangın merdiveninin ilk basamağında. Islak eldiven, metal tırabzan.
5. **Merdiven boşluğu:** Ekip ana merdivenden çıkar. Beşinci katta otomatik söner. Herkes aynı anda NVG indirir: yeşil.
6. **Kesme → bodycam:** "SAHA KAYDI — DEMİR-1 — 23:50". Koridorun ucunda 5B kapısının altından ışık söner. Demir-2: "Bizi bekliyorlar."

### 2.12 Görev sonu özetleri

**Başarı:**
> "Lale Apartmanı'ndaki dağıtım merkezi kapatıldı. Bülent Arslan ('Bulut') gözaltında, kuryeler ailelerine teslim edildi. Hayriye Hanım'ın dilekçeleri sonunda okundu. Ama bir soru masada duruyor: Baskın saatini Bulut'a kim yolladı? Defterdeki not ise bir sonraki hamleyi işaret ediyor: Kuzgun'un ham maddesi bitmiş ve birileri 'S.E.'ye gidiyor."

**Başarısızlık:**
> "Beşinci katta ateş açıldı. Sivil yaralandı ya da kural ihlalleri soruşturmalık oldu. Mal tuvalete gitti, Bulut'un telefonları kayıp. Yerel haber kanalı yağmur altındaki apartmanın önünden canlı yayında: 'Polis baskını faciaya döndü.' Kuzgun, kendisini uyaran kişiye bir kez daha teşekkür ediyor."

---
## 3. SELVİ ECZA DEPOSU — kod adı "SOĞUK ZİNCİR"

| Künye | |
|---|---|
| **Mekân** | Selvitepe, çevre yolu kenarı, Selvi Ecza Deposu: yükleme rampası, raf salonu, soğuk oda, idari kat (asma kat), kontrollü madde kafesi, otopark |
| **Saat / hava** | 21:20, açık ve soğuk. Çevre yolundan araç uğultusu geliyor |
| **Işık** | **Elektrik kesik:** şüpheliler ana şalteri indirdi. Sadece yeşil acil çıkış tabelaları ve kırmızı acil durum lambaları yanıyor. Soğuk odanın akülü mavi göstergesi. Dışarıda polis tepe lambaları cepheyi mavi-kırmızı boyuyor |
| **Zorluk** | 3/8 |
| **Şüpheli / sivil** | 4–5 / 4–6 (rehine) |
| **Harita anahtarı** | `SelviEcza` |
| **Süre hedefi** | 12–15 dk. **Rehine infaz zamanlayıcısı** var |

### 3.1 Arka plan

Lale Apartmanı'ndan çıkan defterde bir not vardı: *"Ham madde yok. Kerpeten ekibi S.E.'yi alacak. 3 gün."* Narkotik notu çözmeye çalışırken üçüncü günün akşamı Selvitepe'deki ecza deposunun sessiz alarmı çaldı. "S.E." Selvi Ecza'ymış.

Kuzgun'un Kül üretimi, ancak kontrollü bir ilaç hammaddesi kaçırılırsa devam edebiliyor. **Kenan Oral, takma adı "Kerpeten"**, dört kişilik ekibiyle gece vardiyası başlarken depoya girdi. Hedef, kontrollü madde kafesiydi. Ama vardiya amiri alarm düğmesine bastı ve ilk devriye otosu altı dakikada geldi. Kerpeten kaçamayacağını anlayınca şalteri indirdi, kepenkleri kapattı ve vardiyadaki beş çalışanı soğuk odanın önünde topladı.

Müzakereci Komiser Haluk Sezer iki saattir megafonla konuşuyor. Kerpeten bir araç ve serbest geçiş istiyor. Son telefon görüşmesinde şunu söyledi: *"Saat onda araç gelmezse birini kapıya çıkarırım."* Ekibin içinden biri, cezaevinden yeni çıkmış genç bir adam, çoktan paniklemiş durumda. Kule, müzakerenin tıkandığına karar verdi. Demir ekibi içeri giriyor.

### 3.2 Brifing (Kule, telsiz)

> "Demir ekibi, Kule. Selvi Ecza Deposu, rehine durumu. İçeride dört ya da beş silahlı şüpheli, beş depo çalışanı rehin. Elektrik içeriden kesildi, sadece acil durum lambaları var: gece görüşü takılı girin. Rehinelerin soğuk odanın önünde, raf salonunun arka tarafında tutulduğunu düşünüyoruz. Elebaşı Kenan Oral, lakabı Kerpeten. Saat onda bir rehineyi öldürmekle tehdit ediyor; on dakikanız var. Müzakereci telefonda oyalayacak. Kontrollü madde kafesinde yanıcı solvent var, orada ateşe dikkat. Önce rehineler. Yeşil ışık. Kule, tamam."

### 3.3 Hedefler

- **Zorunlu:** Bütün rehineleri canlı kurtar.
- **Zorunlu:** Bütün şüphelileri gözaltına al ya da etkisiz hâle getir.
- **Zorunlu:** Kenan Oral'ı ("Kerpeten") gözaltına al.
- **Ek:** Rehine infazından önce (10 dk) raf salonuna ulaş.
- **Ek:** Çalınan kontrollü maddeleri güvenceye al.
- **Ek:** Kaçış minibüsünün GPS cihazını bul.
- **Ek:** Elektriği yeniden aç (yükleme rampasındaki pano).

### 3.4 Şüpheliler

| Ad | Takma ad | Arketip | Silah | Nerede bulunur | Kısa geçmiş |
|---|---|---|---|---|---|
| Kenan Oral | **Kerpeten** | Profesyonel | Tüfek | Raf salonu, rehinelerin yanında. Ya da asma kat ofisi (müzakereci telefonunda) | 44 yaşında, kasa ve kilit ustası. İki soygundan hüküm giymiş. Kuzgun'a ilk kez çalışıyor. Rehineyi kalkan yapar |
| Hakan Tutkun | **Tutkun** | Saldirgan | Hafif makineli | Yükleme rampası, kepenk arkası | Eski güvenlikçi. Kapılara ateş açar |
| Efe Duman (20) | **Çaylak** | Delirmis | Tabanca | Soğuk odanın kapısı, rehinelerin başında | Cezaevinden iki ay önce çıktı. Panikte. İnfaz tehdidini gerçekleştirebilecek kişi o. Ya ağlar ya ateş eder |
| Nurettin Ak | **Forklift** | Korkak | Tabanca | Kontrollü madde kafesi (çantaları dolduruyor) | Deponun eski çalışanı, içeriden bilgi veren adam. Çalışanlar onu tanır. Kolay teslim olur |
| Levent Saray | **Gölge** | Sinsi | Tüfek | Asma kat korkuluğu ya da raf aralarında hareket ediyor | Gözcü. Yukarıdan, raf tepelerinden nişan alır |

### 3.5 Siviller (rehineler)

| Ad | Tip | Rol |
|---|---|---|
| Gönül Ersoy | Rehine | Vardiya amiri, sessiz alarma basan kişi. Kerpeten onu yanından ayırmıyor, ilk kalkan o |
| İsmail Bozkurt | Rehine | Forklift operatörü. Elleri bantlı. Kurtarılınca "Nurettin'di, içeriden o!" der |
| Pınar Çetin | Rehine | Stok sorumlusu, astımlı. Soğukta nefes darlığı çekiyor |
| Ali Rıza Demir | Uyumsuz | Gece bekçisi. Kaçmaya çalışırken dövülmüş, şokta. Polise de saldırabilir |
| Sevda Kılıç | Saklanir | Muhasebe. Baskında idari kattaki arşiv odasına saklanmış, rehine olarak sayılmamış |
| Murat Erol | Rehine | Kurye şoförü, teslimat için içerideydi |

### 3.6 Toplanabilir deliller

| Delil | Açıklama | Yer |
|---|---|---|
| Kaçış minibüsünün GPS cihazı | "Arka otoparktaki beyaz minibüs. Son kayıtlı rota: 'Demirhan OSB, 3. Cadde, eski tekstil.' Son 3 gecede 4 kez gidilmiş." | Arka otoparktaki minibüs |
| Çalınan madde çantaları | "Üç spor çanta, kontrollü ilaç hammaddesi. Etiketlerin üstüne kuzgun çıkartması yapıştırılmış." | Kontrollü madde kafesi ya da rampa |
| Kerpeten'in sipariş kâğıdı | "El yazısı liste: madde adları, miktarlar. Altında: 'Teslim: Kara. Ödeme: Kâhya'dan.'" | Kerpeten'in cebi ya da ofis masası |
| Depo vardiya listesi | "Bu haftanın vardiya listesi. Gece vardiyası satırı kırmızı kalemle işaretlenmiş." | Nurettin'in cebi |
| Kamera kayıt cihazı | "Akülü kayıt cihazı. Görüntülerde soygundan bir gece önce otoparkta durup depoyu izleyen siyah bir sedan." | Asma kat güvenlik odası |

### 3.7 Çevresel anlatım (oda oda)

**Otopark ve dış çember**
- Tel örgü (`polyhaven/modular_chainlink_fence`), polis arabaları (`arac/polis_arabasi`, `arac/tepe_lambasi`) çapraz park etmiş. Tepe lambaları deponun cephesini mavi-kırmızı boyuyor.
- Müzakereci Haluk Sezer bir aracın arkasında megafonla (`polyhaven/megaphone_01`) konuşuyor. Sesi depo içinde yankılanır.
- Arka otoparkta motoru soğumuş beyaz bir minibüs. Arka kapıları açık, içi boş çantalarla dolu.

**Yükleme rampası**
- `ortam/depo` tabanı. Üç kepenk, hepsi kapalı. Birinin altı yarım metre açık: sürünerek girilebilir ama ölüm hunisi.
- Elektrik panosu (`polyhaven/utility_box_01`), kapağı sökülmüş, şalter aşağıda. Panonun üstünde sprey boyayla küçük bir kuzgun.
- Paletler, streçlenmiş koliler (`polyhaven/cardboard_box_01`). Biri devrilmiş, yere serum şişeleri saçılmış: ayak sesi yapar.

**Raf salonu**
- 6 metre yüksek raf koridorları, uzun görüş hatları. Kırmızı acil lambaları rafların arasında uzun gölgeler bırakır.
- Rafların sonunda **soğuk oda** ve önünde rehineler: dizlerinin üstünde, elleri bantlı, battaniyesiz. Soğuk odanın kapısı aralık, beyaz bir buhar yere akıyor.
- Yerde parçalanmış bir aşı kolisi. Bir rehinenin düşürdüğü okuma gözlüğü. Duvarda "Soğuk zinciri kırmayın: +2 / +8 °C" afişi.

**Kontrollü madde kafesi**
- Tel kafes oda. Kilidi kesilmiş, yerde kerpeten ve kesik asma kilit.
- Raflar boşaltılmış, spor çantalar yarı dolu. Solvent bidonları: burada ateş açmak yangın riski. Brifing uyarıyor, karnede "tehlikeli alan" cezası.

**Asma kat (idari)**
- `ortam/bina_koridoru` tabanı. Metal merdiven, korkuluklu galeri raf salonuna bakar: Gölge'nin nişan yeri.
- Ofis: metal masa (`polyhaven/metal_office_desk`), sabit telefon ahizesi masada açık, müzakerecinin sesi cızırdıyor: "Kenan Bey, beni duyuyor musunuz?"
- Güvenlik odası: kararmış monitörler (`polyhaven/security_camera_01` kayıtları), akülü kayıt cihazı.
- Arşiv odası: dosya dolapları, Sevda burada masanın altında. Telefonunun ekran ışığı NVG'de parlıyor.

**Personel dinlenme odası**
- Yarım kalmış bir doğum günü pastası, "İyi ki doğdun Pınar" balonu yarı sönmüş. **Baskından yarım saat önce burada küçük bir kutlama varmış.**
- Masada beş çay bardağı, biri devrilmiş.

### 3.8 Giriş noktaları

| Giriş | Yol | Risk / avantaj |
|---|---|---|
| **A — Ön idari kapı (beyaz)** | Cam kapı → resepsiyon → asma kat merdiveni | Cam kapı: aydınlık tepe lambaları önünde siluet olursun. Asma kattan galeriye hâkimiyet sağlar |
| **B — Yükleme rampası kepenk aralığı (siyah)** | Sürünerek rampa → raf salonu | Tutkun burada. Sürünürken savunmasızsın, ama rehinelere en yakın yol |
| **C — Çatı aydınlatma kapağı** | Dış merdiven → çatı → asma kat tavan kapağı | Yavaş ama Gölge'nin arkasına çıkar. Atmaca termalle yönlendirir |
| **D — Personel kapısı (yeşil)** | Yan otopark → dinlenme odası → raf salonu yan koridoru | Kilitli, maymuncukla sessiz giriş yapılabilir. Dengeli seçenek |

### 3.9 Taktik notlar

- **İnfaz zamanlayıcısı:** Brifingle başlayan 10 dk. Çaylak'ın stresi gürültüyle (kırma, ateş) hızla yükselir. Gürültülü girerken önce Çaylak'a ulaş.
- **Rehine kalkanı:** Kerpeten Gönül Hanım'ı kalkan yapar. Bağırış ve flaş onu tereddüde düşürür. Kalkanlı şüpheliye ateş etmek yüksek risk: rehine vurulursa görev başarısız.
- **Uzun görüş hattı:** Raf koridorları ve galeri. Gölge yukarıdan nişan alır.
- **Elektriği açmak:** Rampa panosunda ışığı geri getirmek NVG'yi işe yaramaz hâle getirir ama rehinelerin ve şüphelilerin yerini netleştirir. Taktik bir seçim.
- **Kurallara uygun güç:** Ali Rıza (bekçi) uyumsuz ve şokta. Polise yumrukla gelebilir, ölümcül güç büyük ceza.

### 3.10 Gece görüşü anları

- **Bütün iç mekân:** Elektrik kesik. NVG'de kırmızı acil lambaları parlak lekeler hâlinde görünür, raflar uzun siyah tüneller gibidir.
- **Tepe lambaları:** Ön cam kapıdan içeri vuran mavi-kırmızı ışık NVG'de yanıp sönen beyazlamalar yapar. Ön giriş bu yüzden zor.
- **Soğuk oda buharı:** NVG'de yere akan beyaz bir sis. Rehinelerin ayaklarını gizler.
- **IR strobe:** Raf koridorlarında dost-düşman ayrımı için hayati. Atmaca çatı kapağından giren ekibi IR ile işaretler.
- **Flaş:** Rehine bölgesinde flaş en güvenli seçenek, ama NVG açıkken atılırsa takım da kör olur.

### 3.11 Giriş sinematiği: "On Dakika"

1. **Geniş plan, çevre yolu:** Selvi Ecza'nın cephesi polis lambalarıyla nabız gibi yanıp sönüyor. Arkada akan trafik.
2. **Yakın plan, müzakereci:** Haluk Sezer telefonu kulağına bastırır. "Kenan Bey, araç yolda." Karşı taraf kapatır. Sezer saate bakar: 21:50.
3. **İç plan, Çelik:** Kule'nin sesi: "Müzakere tıkandı. Demir, içeri." Demir-1 eldivenini sıkar.
4. **Hava plan, Atmaca (`helikopter_animasyonlu`):** Helikopterin kapısı açılır, termal ekran: raf salonunun arkasında altı sıcak siluet diz çökmüş, ayakta üç kişi.
5. **Rampa, alçak açı:** Demir-3 kalkanı yere koyar. Kepengin yarım metrelik aralığından içerisi zifiri karanlık, bir tek kırmızı ışık.
6. **İçeriden, Çaylak:** Elinde tabanca, titriyor. Saatine bakar. Fısıldar: "Gelmeyecekler."
7. **Kesme → bodycam:** "SAHA KAYDI — DEMİR-1 — 21:51". NVG iner. Kule: "On dakikanız var."

### 3.12 Görev sonu özetleri

**Başarı:**
> "Selvi Ecza Deposu'ndaki rehine krizi kan dökülmeden sona erdi. Beş çalışanın hepsi ailesine kavuştu; Pınar'ın doğum günü pastası hâlâ masada duruyor. Kenan Oral ('Kerpeten') gözaltında ve çalınan maddeler hiçbir yere gitmedi. Kaçış minibüsünün GPS kaydı ise Kuzgun'un kalbine işaret ediyor: Demirhan OSB, kapanmış bir tekstil fabrikası."

**Başarısızlık:**
> "Depo sessizliğe gömüldü ama bedeli ağır oldu. Rehinelerden biri kurtarılamadı ya da baskın kural dışı güçle sonuçlandı. Kerpeten'in çantalarından biri karanlıkta kayboldu. Kuzgun, ham maddesine kavuştu. Müzakereci Haluk Sezer, telefonu masaya bıraktıktan sonra uzun süre konuşmadı."

---
## 4. DEMİRHAN TEKSTİL — kod adı "SOLUK İPLİK"

| Künye | |
|---|---|
| **Mekân** | Demirhan OSB, 3. Cadde, kapanmış Demirhan Tekstil fabrikası: bekçi kulübesi, avlu, dokuma salonu (tek hacim, 60 m), boyahane, asma kat ustabaşı ofisleri, depo kanadı (evsizlerin kampı), gizli karışım salonu (eski kazan dairesi), su kulesi, çatı |
| **Saat / hava** | 03:15, **yoğun sis**, rüzgârsız, nem ağır. Görüş 15 metre |
| **Işık** | **Elektrik yok:** fabrika 2019'dan beri kapalı. Tek ışık kazan dairesindeki jeneratörle beslenen çıplak ampuller ve evsiz kampındaki varil ateşi. Gerisi tamamen karanlık: NVG ağırlıklı görev |
| **Zorluk** | 4/8 |
| **Şüpheli / sivil** | 6–9 / 2–4 |
| **Harita anahtarı** | `DemirhanTekstil` |
| **Süre hedefi** | 18–25 dk |

### 4.1 Arka plan

Demirhan Tekstil, doksanlarda 1.200 kişiye ekmek veren bir fabrikaydı. Ercan Yalçınkaya'nın çalıştığı boya fabrikası da onun hemen yanındaydı. 2019'da ikisi aynı ay kapandı. O günden beri dokuma tezgâhları tozlanıyor, çatı akıyor. Depo kanadında ise kışı başka yerde geçiremeyen bir avuç evsiz yaşıyor.

Kerpeten'in minibüsünün GPS kaydı bu fabrikaya çıktı. Atmaca'nın iki gecelik termal gözetimi bunu doğruladı: kazan dairesinde sürekli çalışan bir jeneratör, gece boyunca giren çıkan araçlar ve çatıda nöbet tutan iki sıcak siluet. **Kül'ün büyük karışım ve paketleme tesisi burada.** Sedir Sokak gibi ev mutfaklarından gelen ham ürün burada kesiliyor, Kuzgun damgasıyla paketleniyor ve şehre dağıtılıyor.

Tesisin başında Kuzgun'un "kas gücü" var: **Yıldıray Koç, takma adı "Kara"**. Selvi Ecza'daki sipariş kâğıdında "Teslim: Kara" diye geçen adam. Askerliğini dağda yapmış, karanlığı sever, adamlarına fener yasaklamış. Fabrikanın her girişine teneke kutulardan alarm ipleri gerilmiş. Evsizlerden bazılarına ise Kül karşılığında "gözcülük" yaptırıyor.

### 4.2 Brifing (Kule, telsiz)

> "Demir ekibi, Kule. Demirhan Tekstil, eski fabrika. Altı ile dokuz arası silahlı şüpheli, bazıları uzun namlulu. Elebaşı Yıldıray Koç, lakabı Kara. Elektrik yok, sis var, içerisi tamamen karanlık: baştan sona gece görüşüyle çalışacaksınız. Jeneratör kazan dairesinde, karışım salonu orada. Depo kanadında evsizler yaşıyor; aralarında Kül kullananlar var, gözcülük yapan da olabilir, sivil kabul edin. Kapılarda teneke alarm ipleri bekleyin. Dokuma salonu uzun ve açık, ortasından geçmeyin. Kara'yı ve defterlerini istiyoruz. Yeşil ışık. Kule, tamam."

### 4.3 Hedefler

- **Zorunlu:** Bütün şüphelileri gözaltına al ya da etkisiz hâle getir.
- **Zorunlu:** Evsiz kampındaki sivilleri güvenceye al.
- **Zorunlu:** Kazan dairesindeki karışım salonunu güvenceye al.
- **Ek:** Yıldıray Koç'u ("Kara") canlı gözaltına al.
- **Ek:** Kuzgun'un kara defterini bul.
- **Ek:** Jeneratörü durdur (alarm ve ışık kontrolü).
- **Ek:** Alarm iplerinden hiçbirini tetiklemeden kazan dairesine ulaş.

### 4.4 Şüpheliler

| Ad | Takma ad | Arketip | Silah | Nerede bulunur | Kısa geçmiş |
|---|---|---|---|---|---|
| Yıldıray Koç | **Kara** | Profesyonel | Tüfek + bıçak | Kazan dairesi ya da asma kat ustabaşı ofisi | 41 yaşında. Kuzgun'un tesis sorumlusu ve kas gücü. Karanlıkta çalışmayı sever. Avantajlıysa kuşatır, sıkışınca kazan dairesi tünelinden çekilir |
| Ferhat Yaman | **Baca** | Sinsi | Av tüfeği (dürbünlü) | Su kulesi ya da çatı | Kara'nın gözcüsü. Çatıdan avluyu tutar |
| Sami Durak | **Makara** | Saldirgan | Hafif makineli | Dokuma salonu, tezgâh aralarında | Kara'nın sağ kolu. Fabrikanın eski işçisi, tezgâhları ezbere bilir |
| İlyas Koru | **Boya** | Saldirgan | Pompalı tüfek | Boyahane, havuzların arasında | Eski boyahane işçisi, paketleme ustabaşı |
| Barış Ak | **Bobin** | Korkak | Tabanca | Paketleme masası (kazan dairesi girişi) | Paketçi. İlk bağırışta teslim olur, Kara'dan çok korkar |
| Cemal Taş | **Bekçi** | Korkak | Av tüfeği | Bekçi kulübesi | Fabrikanın gerçek eski bekçisi, Kara ona para ödüyor. Kendini hâlâ bekçi sanıyor |
| Orhan Er | **Kuru** | Delirmis | Demir boru | Evsiz kampının kenarında, varil ateşinin yanında | Evsiz. Kül karşılığında gözcülük yapıyor. Krizde, saldırgan. Silahı boru: ölümcül güç ancak gerçek tehditte |
| Tolga Sezen | **Naylon** | Sinsi | Tabanca | Depo kanadı rafları ya da asma kat koridoru | Kurye şoförü, araçlarla tesisi bağlıyor |

### 4.5 Siviller

| Ad | Tip | Rol |
|---|---|---|
| Nazmiye Yurt (62) | Donar | Evsiz kampının "annesi". Battaniyeler arasında oturur, kımıldamaz. Konuşursa Kara'nın ne zaman geldiğini bilir |
| Mahsun Ateş | Uyumsuz | Evsiz, Kül kullanıcısı. Polise küfreder, ellerini kaldırmayı reddeder. Taser ya da sabır |
| Duygu Er (24) | Kacar | Kampta kalan genç kadın, Kuru'nun kızı. Polisi görünce karanlığa koşar |
| İbrahim Usta (70) | Saklanir | Fabrikanın eski dokuma ustası. Burada uyuyor çünkü "başka bildiği yer yok". Tezgâhın altına saklanır |

### 4.6 Toplanabilir deliller

| Delil | Açıklama | Yer |
|---|---|---|
| Kuzgun'un kara defteri | "Siyah ciltli defter, iki kişilik el yazısı. Bir sayfa: 'Sarnıç — D. — haftalık aklama.' Başka bir sayfa: 'T. — 40 bin — perşembe.'" | Ustabaşı ofisi kasası ya da Kara'nın üstü |
| Konteyner kodları | "Duvara tutturulmuş liste: 'MLTM' ile başlayan dört konteyner numarası. Yanında: 'Kuşkonmaz — gümrük ayarlanacak.'" | Kazan dairesi panosu |
| Selvi Ecza kolileri | "Selvi Ecza etiketli boş koliler. Kerpeten'in çaldığı ilk parti buraya geçen hafta gelmiş." | Kazan dairesi girişi |
| Arkadan çekilmiş fotoğraf | "Bir telefonda tek fotoğraf: rıhtımda, sırtı dönük, deve tüyü paltolu bir adam. Yanında boynunda polis kimlik kartı askısı olan biri: yüzü bulanık." | Naylon'un telefonu |
| Damga kalıpları | "Pirinçten üç damga kalıbı: kuzgun silueti. Her paketin köşesine basılan işaret burada yapılıyor." | Paketleme masası |
| Bordro kâğıdı (2019) | "Demirhan Tekstil'in son bordrosu. Listede bir isim kırmızıyla daire içine alınmış: Sami Durak — dokuma. Fabrikanın işçileri şimdi fabrikanın zehrini paketliyor." | Ustabaşı ofisi |

### 4.7 Çevresel anlatım (oda oda)

**Fabrika çevresi ve avlu**
- Tel örgü (`polyhaven/modular_chainlink_fence`) bir yerinden kesilmiş, kenarı içeri kıvrılmış: kurye yolu.
- Sis içinde paslı forklift, yarı batmış bir kamyon kasası. Avlunun ortasında 30 m yüksekliğinde su kulesi, tepesinde Baca nöbette.
- Fabrika duvarında solmuş tabela: "DEMİRHAN TEKSTİL — 1987". Altına sprey boyayla eklenmiş: "İŞÇİNİN EMEĞİ NEREDE?" ve hemen yanında küçük bir **kuzgun**.
- Sokak lambası (`polyhaven/street_lamp_01`) sadece caddede, sönük. Avlu karanlık.

**Bekçi kulübesi**
- Tek kişilik kulübe, gaz sobası (tek sıcak nokta), küçük televizyon karlı yayın veriyor. Duvarda 1998 tarihli bir takvim kızı ve fabrikanın işçi bayramı fotoğrafı.
- Bekçi, av tüfeği dizinde uyukluyor olabilir.

**Dokuma salonu**
- 60 metrelik tek hacim. Sıra sıra dokuma tezgâhları, örümcek ağı gibi iplikler, yerde iplik bobinleri. Tavandaki kırık çatı aydınlatma pencerelerinden sis süzülüyor.
- **Uzun görüş hattı:** Salonun ortası öldürme bölgesi. Tezgâh aralarından ilerlemek zorunlu.
- Bir tezgâhın üstünde yarım dokunmuş, kalın bir kumaş, hâlâ gergin. Yanında bir çay bardağı ve tespih: 2019'daki son vardiyadan kalmış.
- Kapı girişlerinde **teneke alarm ipleri:** iplere bağlı boş konserve kutuları. NVG'de ince bir çizgi olarak görünür, dikkatli bakılırsa.

**Boyahane**
- Beton havuzlar, içlerinde yeşil-mavi kurumuş boya kabukları. Duvarlar renk renk lekeli.
- Havuzlar siper ama aralarında ses yankılanır. Boya bu odada pusu kurar.
- Paslı kimyasal varilleri. Biri devrik, yerde eski bir leke: ayak izleri bırakır (NVG'de görünür).

**Asma kat ustabaşı ofisleri**
- Metal merdiven, dokuma salonuna bakan camlı ofisler. Camlar kırık: yukarıdan aşağıya ateş edilebilir.
- Ofis: metal masa (`polyhaven/metal_office_desk`), duvarda üretim tablosu (2019), dosya dolabı (`polyhaven/drawer_cabinet`). Kara'nın kasası burada.
- Kara'nın masasında bir şey dikkat çekiyor: düzenli. Kalemler hizalı, yanında bir **askerî harita kalemi** seti ve fabrikanın elle çizilmiş planı. Kendi alarm iplerini işaretlemiş.

**Depo kanadı: evsiz kampı**
- Raflar arasında karton ve battaniyeden kulübeler. Yerde kirli yataklar (`ortam/kirli_yatak`), çöp torbaları (`ortam/cop_torbalari_1`, `polyhaven/trashbag`).
- Ortada varil ateşi: **NVG'de gözü kör eden tek parlak nokta.** Etrafında ellerini ısıtan siluetler.
- Bir kulübenin duvarında çocuk fotoğrafları, bir kartonda "DUYGU 24 YAŞINDA, İYİ Kİ DOĞDUN". Yerde boş, damgalı Kül poşetleri: Kara'nın "maaşı".
- Kampın kenarında bir köpek. Havlar ve konumunu ele verir, ama saldırmaz.

**Kazan dairesi: karışım salonu**
- Fabrikanın eski kömür kazanı, yanında homurdanan jeneratör (bütün haritanın ses kaynağı). Çıplak ampuller, kablolar yerde.
- `ortam/uyusturucu_lab` öğeleri ölçeklenmiş: uzun masalar, karışım tamburları, maske takmış paketçiler, terazi sıraları.
- Plastik kasalarda (`polyhaven/plastic_crate_01`) binlerce paketlenmiş Kül poşeti.
- Duvarda konteyner kodlarının olduğu liste. Bir köşede yere atılmış Selvi Ecza kolileri.
- Kazanın arkasında eski kömür tüneli, avluya çıkıyor: Kara'nın kaçış yolu.

**Çatı ve su kulesi**
- Kırık çatı aydınlatma pencereleri arasında yürüme yolu. Su kulesinin merdiveni paslı, gıcırdar. Baca dürbünlü tüfekle avluyu tutar.

**Fabrika tuvaletleri**
- `ortam/banyo` tabanı, tamamen harap. Aynalar kırık, bir lavaboda biri saçlarını kesmiş. Evsizlerin kullandığı tek su kaynağı.

### 4.8 Giriş noktaları

| Giriş | Yol | Risk / avantaj |
|---|---|---|
| **A — Ana kapı ve avlu (beyaz)** | Bekçi kulübesi → avlu → dokuma salonu ana kapısı | Avlu açık, Baca su kulesinden görür. Sis örtü sağlar ama |
| **B — Kesik tel örgü (yeşil)** | Kurye yolu → depo kanadı yükleme kapısı → evsiz kampı | Sivillerin arasından girersin. Kuru ve köpek alarm verebilir. Kazan dairesine en yakın yol |
| **C — Kömür tüneli (siyah)** | Arka avludaki kömür kapağı → tünel → kazan dairesi | Tamamen karanlık, dar, sessiz. Kara'nın kaçış yolunu baştan kapatır. Tünelin içinde alarm ipi var |
| **D — Çatı** | Bitişik binanın yangın merdiveni → çatı → asma kat | Önce Baca'yı etkisiz bırakman gerekir. Yukarıdan dokuma salonuna hâkimiyet sağlar |

### 4.9 Taktik notlar

- **Dokuma salonu:** Ortasından geçmek intihar. Tezgâh sıraları arasında ikili hücreler hâlinde ilerle. Makara tezgâh aralarında yer değiştirir.
- **Alarm ipleri:** Tetiklenirse bütün şüpheliler uyanır (moral yükselir), Kara karışım salonundaki delilleri yakmaya başlar (kara defter yanma zamanlayıcısı: 3 dk).
- **Sivil karmaşası:** Evsiz kampında siviller ve Kuru iç içe. Kül krizindeki biri ile şüpheliyi ayırmak zor. Önce bağır, sonra taser.
- **Kuşatma:** Kara "Profesyonel": iki adamıyla seni dokuma salonundan ve asma kattan aynı anda kıstırmaya çalışır. Arkanı Demir-5'e verdir.
- **Jeneratör:** Durdurursan bütün tesis kararır. Paketçiler panikler (moral düşer), ama Kara karanlıkta daha tehlikeli olur.

### 4.10 Gece görüşü anları

- **Bütün harita:** Kampanyanın ilk "baştan sona NVG" görevi. Sis NVG'de taneli, süt beyazı bir perde gibi. Görüş 10–15 metreye düşer.
- **Varil ateşi:** Evsiz kampında NVG'yi beyazlatan tek büyük ışık. Ona bakarak ateş etme.
- **Kazan dairesi ampulleri:** Girişte NVG'yi kaldırmak gerekir. Kara bunu bilir ve tam o eşikte pusu kurar.
- **Teneke ipleri:** NVG'de ince ve parlak çizgiler. Tek görme şansın ağır ve yavaş ilerlemek.
- **Baca'nın dürbünü:** Çatıda dürbün camı ay ışığını yansıtır, NVG'de parlak bir göz gibi görünür.
- **IR kimyasal ışık:** Dokuma salonunda temizlenen sıralara IR çubuk bırakmak, kaybolmamak için hayati.
- **Atmaca IR projektörü:** Avluyu "boyar": çıplak gözle karanlık, NVG'de gündüz gibi.

### 4.11 Giriş sinematiği: "Sisin İçinden"

1. **Hava plan, termal:** Atmaca'nın termal ekranı: fabrikanın çatısında iki beyaz siluet, kazan dairesinden yükselen ısı, depo kanadında küçük bir ateş.
2. **Dış plan, cadde:** Sisin içinden Çelik'in farları yavaşça belirir ve söner. Motor susar. Sadece jeneratörün uzak homurtusu duyulur.
3. **Yakın plan:** Fabrika tabelası: "DEMİRHAN TEKSTİL — 1987". Kamera aşağı iner, sprey boyalı kuzgun.
4. **İç plan, Çelik:** Demir-4 bir IR kimyasal ışık çubuğunu kırar: çıplak gözle hiçbir şey. NVG'den bakan Demir-1 parlak beyaz bir çubuk görür. Kafa sallar.
5. **Kesik tel örgü:** Ekip tek sıra hâlinde sisin içine girer. Kasklardaki IR strobe'lar yalnızca NVG'de yanıp söner.
6. **İçeriden, kazan dairesi:** Kara masasında, elle çizilmiş fabrika planının üstünde bir kalemi çevirir. Duyar. Ampulü söndürür.
7. **Kesme → bodycam:** "SAHA KAYDI — DEMİR-1 — 03:16". Yeşil, taneli dünya. Kule: "Sis sizin tarafınızda."

### 4.12 Görev sonu özetleri

**Başarı:**
> "Demirhan Tekstil'deki Kül tesisi kapatıldı. Binlerce poşet sokağa çıkmadan imha edilecek. Yıldıray Koç ('Kara') gözaltında. Evsiz kampındaki dört kişi barınma merkezine götürüldü; İbrahim Usta giderken tezgâhına son kez dokundu. Kara defterde iki yeni iz var: Eski Çarşı'da 'Sarnıç' adlı bir kulüp ve her perşembe 'T.' adına ödenen bir para. Kuzgun'un kanadı kırıldı ama kafası hâlâ görünmüyor."

**Başarısızlık:**
> "Fabrika karanlıkta kayıplar verdirdi. Siviller zarar gördü ya da Kara kömür tünelinden kayboldu. Kara defter karışım salonunda kül oldu. Sabah sisi dağıldığında OSB'nin bomboş caddelerinde yine kuryeler vardı. Kuzgun'un bir yuvası daha olduğu kesin."

---
## 5. SARNIÇ KULÜP — kod adı "SESSİZ PİST"

| Künye | |
|---|---|
| **Mekân** | Eski Çarşı, Bakırcılar Hanı'nın altındaki tarihi sarnıca kurulmuş gece kulübü "Sarnıç": han avlusu girişi, taş merdiven, dans pisti (sütunlu sarnıç salonu), bar, DJ kabini, VIP locaları, muhasebe ofisi, personel koridoru, mutfak, depo, sarnıcın dibindeki eski su kanalı |
| **Saat / hava** | 01:30, yağmur. Han avlusunda taş zemin ıslak, kulüp içinde nemli ve sıcak |
| **Işık** | Başta kulüp ışıkları açık: strobe, lazer, sahne ışıkları, bar neonları. **Baskın anında Kule bölge trafosunu keser:** 90 saniye tam karanlık, sonra jeneratör yalnızca acil lambaları ve barın neonunu geri getirir. Elektrik kesik görev |
| **Zorluk** | 5/8 |
| **Şüpheli / sivil** | 6–8 / 8–14 |
| **Harita anahtarı** | `SarnicKulup` |
| **Süre hedefi** | 18–25 dk |

### 5.1 Arka plan

Kara defterdeki satır şuydu: *"Sarnıç — D. — haftalık aklama."* Sarnıç, Eski Çarşı'nın en gözde gece kulübü. Bin beş yüz yıllık bir su sarnıcının sütunları arasında dans ediliyor. Kulübün işletmecisi resmî kayıtlarda bir yatırım şirketi, ama kasayı yöneten kişi **Nalan Ertürk, takma adı "Defne"**. Eski bir banka şube müdürü. Kuzgun'un bütün nakdi, her cuma gecesi kulübün kasa makinelerinden geçerek "bilet ve içki geliri" olarak temize çıkıyor.

Narkotik'in dinlemelerine göre bu cuma kulübün VIP locasında olağan dışı bir toplantı var. Kuzgun, Demirhan'daki kaybın ardından kalan nakdi toplayıp limana yatıracak. Defne ve Kuzgun'un iki mahalle sorumlusu masada olacak. Kâhya'nın kendisinin de gelebileceği söyleniyor.

Sorun şu: kulüpte dört yüz kişi var. Baskın planı riskli ve basit. Kule bölge trafosunu keserek kulübü karartacak. Panik içindeki kalabalık ana merdivenden boşalırken Demir ekibi personel girişinden VIP'e inecek. Jeneratör 90 saniyede devreye giriyor. Bu 90 saniye sadece gece görüşüne ait. Bir ayrıntı daha var: sarnıcın en dibinde paslı bir demir kapı ve üstünde bir levha: **"D.K.Ş. BAKIM — GİRİLMEZ."** Kimse ne işe yaradığını bilmiyor.

### 5.2 Brifing (Kule, telsiz)

> "Demir ekibi, Kule. Eski Çarşı, Sarnıç kulübü. İçeride kalabalık var, yaklaşık dört yüz kişi. Hedef VIP locasındaki toplantı: Nalan Ertürk, lakabı Defne, ve Kuzgun'un adamları. Altı ile sekiz arası silahlı şüpheli, korumalar kalabalığın arasına karışabilir. Girişte bölge trafosunu keseceğiz. Doksan saniye tam karanlık, sonra jeneratör acil lambaları açar. O doksan saniye sizin. Kalabalık ana merdivenden boşalacak, siz personel girişinden ineceksiniz. Kalabalığa ateş yok. Defne'yi ve telefonunu sağ istiyoruz. Yeşil ışık. Kule, tamam."

### 5.3 Hedefler

- **Zorunlu:** Bütün şüphelileri gözaltına al ya da etkisiz hâle getir.
- **Zorunlu:** Kulüpte kalan sivilleri güvenceye al ve tahliye et.
- **Zorunlu:** Nalan Ertürk'ü ("Defne") canlı gözaltına al.
- **Ek:** Defne'nin şifreli telefonunu kilidi açıkken ele geçir.
- **Ek:** Kasa ofisindeki nakit ve muhasebe kayıtlarını güvenceye al.
- **Ek:** Karanlık süresi (90 sn) içinde VIP'e ulaş.
- **Ek:** Sarnıç dibindeki demir kapıyı incele ve rapor et.

### 5.4 Şüpheliler

| Ad | Takma ad | Arketip | Silah | Nerede bulunur | Kısa geçmiş |
|---|---|---|---|---|---|
| Nalan Ertürk | **Defne** | Korkak | Küçük tabanca (çantada) | VIP locası ya da muhasebe ofisi (kasa açıkken) | 47 yaşında, eski banka şube müdürü. Kuzgun'un kasası. Karanlıkta telefonunu silmeye çalışır |
| Rüstem Kaya | **Kapıcı** | Saldirgan | Tabanca | VIP girişi | Kulübün güvenlik şefi, iki metre boyunda. VIP'e giden koridoru tutar |
| Engin Sarp | **Selam** | Profesyonel | Hafif makineli | VIP locası, Defne'nin arkasında | Kuzgun'un kuzey mahalleleri sorumlusu. Toplantının en tehlikeli adamı |
| Volkan Dere | **Kanat** | Sinsi | Tabanca | Kalabalığın arasında, dans pistinde | Kuzgun'un güney sorumlusu. Kalabalıkla birlikte kaçmaya çalışır, köşede ateş eder |
| Cenk Oral | **DJ** | Delirmis | Kırık şişe | DJ kabini | Kulübün DJ'i, Kül'ün kulüp içi satıcısı. Kendi malını kullanmış, ışıklar sönünce çıldırır |
| Kadir Ulu | **Barmen** | Korkak | Pompalı (bar altında) | Bar tezgâhı | Barmen. Bar altındaki pompalıya uzanır ama bağırışla bırakır |
| Selçuk Tan | **Kurye** | Saldirgan | Tabanca | Personel koridoru ya da mutfak | Nakit çantalarını taşıyan adam. Çantaları bırakmamak için ateş eder |
| Hasan Er | **Fener** | Sinsi | Tabanca + fener | Sarnıç dibi, su kanalı | Gözcü. Karanlıkta fener yakar, sarnıç dibinde bekler |

### 5.5 Siviller

| Ad | Tip | Rol |
|---|---|---|
| Kulüp müşterileri (6–10 kişi) | Kacar / Donar karışık | Karanlıkta panikleyen kalabalığın içeride kalanları. Bazıları koşar, bazıları donar |
| Buse Aydın | Saklanir | Garson. Mutfaktaki soğuk depoya kilitlenmiş |
| Can Yurt | Uyumsuz | Sarhoş bir müşteri. Telefonla video çeker, ellerini kaldırmaz, polise laf atar |
| Melis Karaca | Donar | VIP'teki bir hostes. Defne'nin yanında, ne olduğunu anlamadan kalakalmış |
| Sinan Bilgin | Kacar | Kulübün muhasebe stajyeri. Ofisten kayıt defteriyle kaçmaya çalışır (elinde delil) |

### 5.6 Toplanabilir deliller

| Delil | Açıklama | Yer |
|---|---|---|
| Defne'nin telefonu | "Şifreli telefon, kilidi açık. Rehberde tek bir kayıt 'Kâhya' diye kaydedilmiş: Haldun Erkmen, Kıyıboyu Lojistik. Son mesaj: 'Perşembe her şey limanda. Gümrükçü hazır.'" | Defne'nin elinde (silinmeden önce) |
| Aile fotoğrafları | "Zarfta üç fotoğraf: bir kadın ve küçük bir kız, bir okul kapısında. Arkasında: 'L. Aydın — gümrük. Aile Çakırlı'da.'" | VIP masası, Selam'ın ceketi |
| Kasa defteri | "Dört yıllık 'bilet geliri'. Her perşembe aynı tutarda bir çıkış: 'T. — danışmanlık.'" | Muhasebe ofisi kasası |
| Nakit çantaları | "Üç spor çanta, bantlanmış desteler. Bantların üstünde kuzgun damgası." | Personel koridoru, Kurye'nin yanında |
| Sarnıç kapısı levhası | "Paslı demir kapı, yeni değiştirilmiş kilit. Levha: 'D.K.Ş. BAKIM — GİRİLMEZ.' Kilidin etrafında taze yağ izi. Biri burayı yakın zamanda kullanmış." | Sarnıç dibi, su kanalı |
| Kulüp güvenlik kaydı | "Geçen cumanın kaydı: VIP'e bir adam giriyor, deve tüyü palto, yüzü kameraya dönük değil. Arkasındaki koruma ona 'Haldun Bey' diye sesleniyor." | Güvenlik odası |

### 5.7 Çevresel anlatım (oda oda)

**Han avlusu (giriş)**
- Bakırcılar Hanı'nın taş kemerleri, yağmurda ıslak arnavut kaldırımı. Kemerin altında kuyruk bekleyen gençler, şemsiyeler, sigara dumanı.
- Kapıda neon tabela: "SARNIÇ". Yanında kulübün logosu: bir sütun başlığı. Kemerin iç tarafında, tabelanın gölgesinde küçük bir sprey **kuzgun**.
- Avlu köşesinde elektrik trafosu (`polyhaven/utility_box_01`), polis tarafından kesilecek.

**Taş merdiven**
- Sarnıca inen dar ve dik taş merdiven, duvarlarda mum biçimli aplikler. Ana tahliye yolu: karartmadan sonra kalabalık buradan yukarı akar. **Buraya karşı akıntıya girmek imkânsız.**

**Dans pisti (sarnıç salonu)**
- 28 taş sütun, tavanda tuğla kubbeler. Sütunların aralarında sis makinesi dumanı. Lazerler sütunların arasında yeşil çizgiler çiziyor.
- Karartmadan sonra yerde kırık bardaklar, düşmüş telefonlar (ekranları hâlâ yanıyor), bir topuklu ayakkabı, ezilmiş bir şemsiye. Sisin içinde yerdeki telefon ekranları NVG'de küçük yıldızlar gibi.
- Sütunlar mükemmel siper ama aynı zamanda mükemmel pusu.

**Bar**
- Uzun bakır tezgâh, arkasında şişe rafları. Jeneratör devreye girince sadece barın mor neonu geri gelir: **NVG beyazlama tuzağı.**
- Tezgâhın altında Barmen'in pompalısı, kasada açık çekmece.

**DJ kabini**
- Sahnenin üstünde camlı kabin. Pikaplar, laptop. Karartmada müzik aniden kesilir; sadece kalabalığın çığlıkları kalır.
- Kabinin arkasında Kül poşetlerinin olduğu bir kutu: DJ'in tezgâhı.

**VIP locaları**
- Kadife perdeli üç loca. Deri koltuklar (`polyhaven/sofa_01`, `polyhaven/armchair_01`), masada şampanya kovası.
- Ana locada toplantı masası: nakit desteleri, bir hesap makinesi, kül tablası, bir zarf (aile fotoğrafları). Yarım kalmış bir kadeh, kenarında ruj izi.
- Perdelerin arkasında personel kapısı: Defne'nin kaçış yolu.

**Muhasebe ofisi**
- Personel koridorunun ucunda. Metal masa (`polyhaven/metal_office_desk`), iki para sayma makinesi, duvara gömülü kasa (kapağı açık).
- Duvarda kulübün ruhsatları çerçevelenmiş, yanında Defne'nin bankadan aldığı "Yılın Şube Müdürü 2014" plaketi.

**Personel koridoru ve mutfak**
- `ortam/bina_koridoru` tabanı, beyaz fayanslı, floresan (karartmada sönük). Çöp torbaları (`polyhaven/trashbag`), boş kasalar (`polyhaven/plastic_crate_01`).
- Mutfak: buzdolapları, sıcak ocak. Soğuk depoda Buse saklanıyor.

**Güvenlik odası**
- Monitör duvarı (`polyhaven/security_camera_01` kayıtları). Jeneratörden sonra sadece kayıt cihazı ayakta.

**Sarnıç dibi ve su kanalı**
- Dans pistinin arkasından, sütunların arasından inen dar bir taş basamak. Diz boyu siyah su, eski bir kanal, metal yürüme köprüsü.
- Kanalın ucunda paslı demir kapı: **"D.K.Ş. BAKIM — GİRİLMEZ"**. Kilidi yeni ve yağlı.
- Burada hiç ışık yok, sadece damla sesleri ve Fener'in el feneri.

### 5.8 Giriş noktaları

| Giriş | Yol | Risk / avantaj |
|---|---|---|
| **A — Personel girişi (siyah)** | Hanın arka sokağı → mutfak kapısı → personel koridoru → VIP | Planlanan yol. Koridor dar, Kurye burada. VIP'e en hızlı yol |
| **B — Ana merdiven (beyaz)** | Han avlusu → taş merdiven → dans pisti | Karartmadan önce sivil kılığında girmek gerekir (takım dağılır). Karartmadan sonra kalabalık akıntısı merdiveni tıkar |
| **C — Han bodrumu (kırmızı)** | Hanın yan dükkânının bodrumu → eski su kanalı → sarnıç dibi | Karanlık, ıslak, sessiz. Fener burada. Dans pistine arkadan çıkar |

### 5.9 Taktik notlar

- **90 saniyelik pencere:** Karartma başladığında bütün şüpheliler kör olur (moral düşer). Jeneratör devreye girince bar neonu ve acil lambaları gelir, şüpheliler toparlanır.
- **Kalabalık:** Kalabalığın arasındaki silahlı şüpheliyi seçmek zor. Kanat sivillerle birlikte kaçmaya çalışır. Kalabalığa yönelik ateş en ağır ceza.
- **Ölüm hunileri:** VIP girişi (Kapıcı), personel koridoru, sarnıç dibine inen dar basamak.
- **Kurallara uygun güç:** Can Yurt telefonla video çekiyor ve telefonu karanlıkta silaha benziyor. DJ'in elinde kırık şişe var: yakın mesafede gerçek tehdit, uzakta değil.
- **Defne'nin telefonu:** Karanlıkta telefonunu silmeye başlar (30 sn). Önce ona ulaş.

### 5.10 Gece görüşü anları

- **Karartma (90 sn):** Kampanyanın en dramatik NVG anı. Müzik kesilir, çığlıklar yükselir, NVG'de sütunlar arasında koşuşan beyaz yüzler ve yerde yanan telefon ekranları.
- **Strobe ve lazer (karartmadan önce):** Kulüp ışıkları NVG'yi işe yaramaz hâle getirir. Karartmadan önce NVG'yi kaldır.
- **Jeneratör sonrası:** Mor bar neonu ve kırmızı acil lambaları NVG'de patlama gibi. Bu andan sonra NVG kısmen kullanılabilir.
- **Sarnıç dibi:** Tamamen karanlık. Fener'in el feneri NVG'de yaklaşan bir güneş. Siyah su yansıması yanıltıcı.
- **Flaş:** Kalabalığın arasında flaş, sivillere zarar riski yüzünden puan cezası. VIP'e serbest.

### 5.11 Giriş sinematiği: "Karartma"

1. **Geniş plan, yağmurlu han avlusu:** Neon "SARNIÇ" tabelası yağmurda titriyor. Kapıda kuyruk, bas ritmi taşların içinden duyuluyor.
2. **İç plan, sarnıç:** Dans pisti, lazerler sütunların arasında. Kamera kalabalığın üstünden VIP'e kayar. Defne bir kadeh kaldırır, karşısında Selam nakit destelerini sayıyor.
3. **Arka sokak:** Ekip minibüsü (`swat_minibus`) yağmurda bekliyor. Demir-1 saatine bakar.
4. **Yakın plan, trafo:** Bir eldiven trafo panosunun kolunu kavrar. Kule: "Karartma, üç, iki, bir..."
5. **Siyah ekran:** Müzik bir anda kesilir. Bir saniye sessizlik, sonra yüzlerce çığlık.
6. **NVG görüntüsü (bodycam'e geçiş):** Yeşil dünya. Mutfak kapısı açılır. "SAHA KAYDI — DEMİR-1 — 01:31". Demir-2: "Saat başladı. Doksan."

### 5.12 Görev sonu özetleri

**Başarı:**
> "Sarnıç'taki toplantı dağıtıldı, Nalan Ertürk ('Defne') gözaltında. Telefonundaki tek bir kayıt, kampanyanın en büyük sırrını açtı: Kâhya, Kıyıboyu Lojistik'in sahibi Haldun Erkmen. Ama zarftaki fotoğraflar daha acil: bir gümrük memurunun karısı ve kızı Çakırlı'da rehin tutuluyor. Perşembeye üç gün var. Ve sarnıcın dibindeki o demir kapı... kilidi neden bu kadar yeni?"

**Başarısızlık:**
> "Karanlıkta işler kontrolden çıktı. Kalabalıktan yaralananlar var ya da kural dışı güç kullanıldı. Defne'nin telefonu silindi, toplantıdakilerin bir kısmı kalabalıkla birlikte yağmura karıştı. Sabah gazetelerinin manşeti: 'Polis tarihi sarnıçta panik yarattı.' Kâhya, adının hâlâ kimsenin dilinde olmadığından emin."

---
## 6. ÇAKIRLI ÇİFTLİĞİ — kod adı "KARA YEL"

| Künye | |
|---|---|
| **Mekân** | Çakırlı köyü dışında, tepede yalnız bir çiftlik: iki katlı taş ev (zemin: hol, oturma odası, mutfak, kiler, banyo; üst kat: 3 yatak odası, çatı arası), ahır, samanlık, tütün kurutma çardağı, jeneratör kulübesi, köpek kulübesi, toprak yol, dere ve ceviz bahçesi |
| **Saat / hava** | 00:40, **fırtına:** sağanak yağmur, şiddetli rüzgâr (lodos), aralıklı şimşek |
| **Işık** | **Elektrik kesik:** fırtına köy hattını koparmış. Jeneratör sadece mutfakta tek bir ampulü ve rehin tutucuların ısıtıcısını besliyor. Gerisi karanlık. Şimşek çaktıkça her şey bir saniye beyaza boğulur |
| **Zorluk** | 6/8 |
| **Şüpheli / sivil** | 5–7 / 3–4 (rehine) |
| **Harita anahtarı** | `CakirliCiftlik` |
| **Süre hedefi** | 18–25 dk. **Sessiz yaklaşma:** alarm verilirse rehine infaz riski |

### 6.1 Arka plan

Gümrük muayene memuru **Levent Aydın**, on dört yıldır Kuşkonmaz Limanı'nda konteyner açıyor. Hiç rüşvet almadı ve almayacağını herkes biliyor. Kuzgun da biliyordu. Bu yüzden ona para teklif etmediler. On gün önce karısı **Aslı** ve on iki yaşındaki kızı **Zeynep**, Çakırlı'daki aile çiftliğinde Aslı'nın babasıyla hafta sonu geçirirken ortadan kayboldu. Levent'e tek bir fotoğraf geldi: karısı ve kızı, bir mutfak masasında, elleri bağlı. Altında şu yazıyordu: *"Perşembe sabahı dört konteyneri açmayacaksın. Polise gidersen ikisini birden bir daha göremezsin."*

Levent polise gitmedi. Sarnıç'tan çıkan zarftaki fotoğraflar olmasa kimse bilmeyecekti. Narkotik'ten değil, doğrudan Kule'den gelen bir talimatla, sadece Demir ekibinin bildiği bir operasyon planlandı. (Kule artık Narkotik'e güvenmiyor. Lale'deki o mesaj kimseye unutturulmadı.)

Rehin tutucular Kuzgun'un adamı değil, kiralık bir ekip. Başlarında **Cengiz Uysal, takma adı "Tilki"** var: eski özel güvenlik şefi, sabırlı ve disiplinli. Talimatları açık: polis gelirse rehineler "ortadan kalkacak". Ekibin tek avantajı fırtına. Rüzgâr ve yağmur ayak seslerini, şimşek ise helikopterin sesini örtüyor. Atmaca bu gece 2 kilometreden fazla yaklaşamayacak. Yaklaşma toprak yoldan, yürüyerek yapılacak.

### 6.2 Brifing (Kule, telsiz)

> "Demir ekibi, Kule. Çakırlı, tepedeki çiftlik. Üç rehine: Aslı Aydın, kızı Zeynep, on iki yaşında, ve Aslı'nın babası Hüsnü Bey. Beş ile yedi arası silahlı rehin tutucu, kiralık ekip, disiplinli. Elebaşı Cengiz Uysal, lakabı Tilki. Talimatları polis görürlerse rehineleri öldürmek. Bu yüzden sessiz gireceksiniz. Fırtına sizin tarafınızda: rüzgâr sesinizi örter, Atmaca uzakta bekleyecek. Elektrik yok, sadece mutfakta jeneratör ampulü var. Rehinelerin üst katta ya da mutfakta olduğunu düşünüyoruz. Köpek var, bahçede. Önce rehineler. Yeşil ışık. Kule, tamam."

### 6.3 Hedefler

- **Zorunlu:** Üç rehineyi de canlı kurtar.
- **Zorunlu:** Bütün rehin tutucuları gözaltına al ya da etkisiz hâle getir.
- **Zorunlu:** Cengiz Uysal'ı ("Tilki") gözaltına al.
- **Ek:** Alarm verilmeden rehinelere ulaş.
- **Ek:** Rehin tutucuların uydu telefonunu güvenceye al.
- **Ek:** Köpeği yaralamadan etkisiz bırak (yem ya da yaklaşma yönü).
- **Ek:** Jeneratörü durdurmadan, ışığı rehin tutuculara karşı kullan.

### 6.4 Şüpheliler

| Ad | Takma ad | Arketip | Silah | Nerede bulunur | Kısa geçmiş |
|---|---|---|---|---|---|
| Cengiz Uysal | **Tilki** | Profesyonel | Tüfek (susturuculu) + tabanca | Mutfak (rehinelerin başında) ya da üst kat merdiven başı | 49 yaşında, eski özel güvenlik şefi, kiralık. Disiplinli, sabırlı. Alarmda rehineyi kalkan yapar |
| Serhat Bulut | **Nöbet** | Sinsi | Tüfek | Samanlık çatı penceresi | Yolu gözleyen nöbetçi. Fırtınada görüşü kötü ama yerinden çıkmaz |
| Uğur Kalkan | **Çoban** | Saldirgan | Pompalı tüfek | Ahır, ya da köpeğin yanında devriye | Köyden tanıdık. Çiftliği iyi bilir. Köpeği o besliyor |
| Recep Yıldız | **Isıtıcı** | Korkak | Tabanca | Oturma odası, sobanın başında | Ekibin en genci, ilk işi. Pişman. Bağırılırsa silahı bırakır |
| Zafer Tan | **Çatlak** | Delirmis | Av tüfeği | Çatı arası, ya da Zeynep'in kapısının önü | On gündür uyumamış, Kül kullanıyor. Alarmı tetikleyip rehinelere yönelebilecek tek kişi |
| Kemal Dede | **Jeneratör** | Korkak | Tabanca | Jeneratör kulübesi | Jeneratörü çalışır tutan adam. Kulübenin sesi yüzünden dışarıyı duymaz |
| Erdal Kara | **Yol** | Sinsi | Tüfek | Tütün kurutma çardağı ya da toprak yol üstündeki kamyonet | Kaçış aracının şoförü |

### 6.5 Siviller (rehineler)

| Ad | Tip | Rol |
|---|---|---|
| Aslı Aydın | Rehine | Levent'in eşi. Mutfak masasında, eli bileğinden sandalyeye bağlı. Sakin kalmaya çalışıyor, Zeynep için |
| Zeynep Aydın (12) | Rehine | Üst katta, eski çocuk odasında, kapı dışarıdan kilitli. Pencereden fırtınayı izliyor. Bulunursa "Annem nerede?" diye sorar |
| Hüsnü Ergin (74) | Uyumsuz | Aslı'nın babası, çiftliğin sahibi. Kilerde bağlı, dövülmüş. Kurtarılınca polise de bağırır, tüfeğini ister, kızına gitmek için emirleri dinlemez |
| Fadime Teyze (komşu) | Kacar | Fırtınada kaçan ineği aramaya gelmiş, çiftliğin yakınında yakalanmış. Ahırda bağlı. Serbest kalınca koşar |

### 6.6 Toplanabilir deliller

| Delil | Açıklama | Yer |
|---|---|---|
| Uydu telefonu | "Tilki'nin uydu telefonu. Son mesaj: 'Meltem Yıldızı perşembe 05.30. Depo 7. Konteynerler açılmadan çıkacak. Sonra aileyi bırakın ya da... sizin işiniz.'" | Tilki'nin üstü ya da mutfak masası |
| Levent'e gönderilen fotoğraf | "Fotoğrafın aslı, polaroid. Arkasında kurşun kalemle bir telefon numarası, Sarnıç'ın VIP hattı." | Mutfak, buzdolabı üstü |
| Kiralık ekip sözleşmesi | "Peçeteye yazılmış not: 'Yarısı şimdi, yarısı perşembeden sonra. K.L. hesabından.' Kıyıboyu Lojistik." | Oturma odası, Isıtıcı'nın cebi |
| Zeynep'in günlüğü | "Okul defteri. Son sayfa: 'Bugün onuncu gün. Uzun boylu olan bana çikolata getirdi. Babam gelecek. Babam gümrükçü, hiç korkmaz.'" | Zeynep'in odası |
| Silah çantası | "Uzun bir çanta. İçinde susturucu, gece görüşü monoküleri ve Kuşkonmaz Limanı'nın elle çizilmiş haritası: Depo 7 daire içinde." | Ahır, saman balyalarının arkası |

### 6.7 Çevresel anlatım (oda oda)

**Toprak yol ve dış alan**
- Arabaların giremediği çamurlu bir yokuş. Yağmur yatay yağıyor. Ceviz ağaçları rüzgârda inliyor, kopan dallar yolda.
- Yolun kenarında yan yatmış, motoru sökülmüş bir traktör. Toprak yolun üstünde, çardağın yanında farları kapalı bir kamyonet: kaçış aracı.
- Kopan elektrik direği telleri yerde, kıvılcımsız. Fırtınanın imzası.
- Taş duvarın köşesinde kazınmış küçük bir **kuzgun**. Rehin tutucular bile damgayı biliyor.

**Avlu ve köpek kulübesi**
- Avlunun ortasında bir köpek (Karabaş) zincirli, fırtınadan huzursuz. Havlaması rüzgâra karışıyor, ama yakına gelirsen fark eder.
- Avluda bir çamaşır ipi, üzerinde fırtınada ıslanmış bir çocuk eşofmanı. **Zeynep'in on gün önce astığı eşofman hâlâ orada.**
- Çeşme başında kırılmış bir kova.

**Ev: zemin kat holü**
- Taş zemin, duvarda nalçalar, rüzgârda tıklayan bir pencere kanadı. Ayakkabılıkta bir çocuk botu, iki çift lastik çizme, bir erkek ayakkabısı (yabancı).
- Duvarda düğün fotoğrafı: Aslı ve Levent. Biri fotoğrafın camını ters çevirmiş.

**Oturma odası**
- Odunlu soba (sıcak ve parlak: NVG'de turuncu-beyaz bir leke). Kanepe (`polyhaven/sofa_02`), koltuk (`polyhaven/armchair_01`).
- Masada kart oyunu yarım kalmış, para, kül tablası, bir termos çay. Isıtıcı sobanın başında uyukluyor.
- Kitaplıkta (`polyhaven/wooden_bookshelf_worn`) Hüsnü Bey'in tarım kitapları ve fırtına radyosu: cızırtılı hava raporu.

**Mutfak**
- Tek ışık kaynağı: jeneratöre bağlı çıplak bir ampul, rüzgârda sallanıyor, gölgeleri döndürüyor.
- Yemek masası (`polyhaven/dining_table`): Aslı burada, sandalyeye bağlı. Masada yarım tabak yemek, ekmek kırıntıları, bir çocuk bardağında soğumuş süt.
- Ocak (`polyhaven/electric_stove`, burada tüplü ocak olarak kullanılır) üstünde tencere. Buzdolabının üstünde polaroid fotoğraf.
- Mutfak kapısı avluya açılır, cam kırık, rüzgâr içeri yağmur taşıyor.

**Kiler**
- Merdiven altında dar, karanlık kiler. Turşu kavanozları, tütün balyaları. Hüsnü Bey bir sandalyede bağlı, dudağı patlak.

**Banyo**
- Dar köy banyosu, duvarda bakır sürahi. Lavaboda kan izi ve ilk yardım çantası: Tilki, Hüsnü Bey'in yarasını sarmış. Tilki "profesyonel"dir, gereksiz şiddet istemez.

**Üst kat: merdiven ve koridor**
- Gıcırdayan ahşap merdiven. **Her basamak ses yapar, rüzgâr sesi bunu kısmen örter.** Fırtına sesinin yükseldiği anlarda çıkmak bir taktik.
- Koridorda tek pencere, şimşekle aydınlanınca koridor bir anlığına beyaz.

**Zeynep'in odası (eski çocuk odası)**
- Aslı'nın çocukluk odası. Duvarda solmuş bir pop yıldızı posteri. Yatak (`polyhaven/old_bed_frame`), şifonyer (`polyhaven/drawer_cabinet`).
- Kapı dışarıdan sürgülü. Zeynep pencerenin önünde, battaniyeye sarılmış. Masada okul defteri ve yarım bir çikolata.
- Pencere camında buğuya parmakla çizilmiş bir kalp ve "BABA".

**Ana yatak odası ve misafir odası**
- Rehin tutucuların uyuduğu yer. Yerde uyku tulumları, silah temizleme bezleri, enerji içeceği. Misafir odasında gece görüşü monoküleri şarjda (Tilki'nin).

**Çatı arası**
- Açılır merdivenle çıkılan, alçak tavanlı çatı arası. Kiremit aralarından yağmur damlıyor. Çatlak burada, karanlıkta tüfeğiyle oturuyor.

**Ahır ve samanlık**
- İnekler fırtınada huzursuz. Saman kokusu, gaz lambası (sönük). Saman balyalarının arkasında silah çantası. Fadime Teyze bir direğe bağlı.
- Samanlığın çatı penceresinde Nöbet, yolu gözlüyor. Eski bir yatak (`ortam/kirli_yatak`), termos, dürbün.

**Jeneratör kulübesi**
- Homurdanan dizel jeneratör, yakıt bidonları. Elektrik panosu (`polyhaven/utility_box_01`). Kemal Dede burada, sesi yüzünden dışarıyı duymuyor.
- Jeneratör durdurulursa mutfak ampulü söner, Tilki alarma geçer. **Rehineye en yakın an bu.**

**Tütün kurutma çardağı**
- Uzun ahşap çardak, sıra sıra asılı kurumuş tütün yaprakları rüzgârda hışırdıyor. Görüşü kesen, sesi örten bir labirent.

### 6.8 Giriş noktaları

| Giriş | Yol | Risk / avantaj |
|---|---|---|
| **A — Toprak yol (beyaz)** | Yol → avlu → ön kapı | Nöbet samanlıktan görür. Köpek avluda. En açık yol |
| **B — Dere yatağı ve ceviz bahçesi (siyah)** | Dere boyunca → bahçe → mutfak kapısı | Ses suda kaybolur, ama mutfak ampulü giriş anını aydınlatır. Rehinelere en yakın yol |
| **C — Tütün çardağı (yeşil)** | Çardak → ahır → samanlık → avlunun arkası | Nöbet'i arkadan alırsın, Fadime Teyze'ye ulaşırsın. Yavaş ama sessiz |
| **D — Çatı arası penceresi (kırmızı)** | Ahırın çatısı → evin arka saçağı → çatı arası | Zor ve yavaş, ama Çatlak'ı etkisiz bırakıp üst kata yukarıdan girer. Zeynep'e en hızlı yol |

### 6.9 Taktik notlar

- **Alarm mekaniği:** Köpek havlaması, kırılan cam, ateş ya da flaş Tilki'nin alarmını tetikler. Alarmdan sonra Çatlak Zeynep'in odasına, Tilki Aslı'ya yönelir (infaz zamanlayıcısı: 25 sn).
- **Fırtına penceresi:** Gök gürültüsü ve rüzgâr dalgaları 4–6 saniyelik "ses örtüsü" anları yaratır. Kapıyı kırmak, cam kırmak için bu anı bekle.
- **Şimşek:** Her şimşek bir saniyeliğine bütün dış alanı aydınlatır. Nöbet seni bu anda görebilir. NVG açıkken şimşek kısa bir beyazlama yapar.
- **Ölüm hunileri:** Mutfak kapısı (aydınlık), ahşap merdiven (gıcırtılı), Zeynep'in kapısının önü (Çatlak).
- **Kurallara uygun güç:** Hüsnü Bey uyumsuz ve öfkeli, tüfeğini arar. Tüfeğine uzanırsa bağır, ateş etme. Isıtıcı pişman: ilk bağırışta teslim olmazsa ikinciyi bekle.

### 6.10 Gece görüşü anları

- **Bütün dış alan:** Yağmur NVG'de yatay yağan beyaz çizgiler. Rüzgârda sallanan ceviz dalları sürekli hareket illüzyonu yaratır.
- **Şimşek:** Her şimşek NVG'de kısa bir beyazlama. Ardından 1 saniye gözün alışması. Fırtına kendi başına bir düşman.
- **Mutfak ampulü:** Sallanan tek ampul NVG'de dönen bir gölge oyunu. Kapı eşiğinde NVG'yi kaldırmak ya da ampulü vurmak (sessiz bir taktik) gerekir.
- **Soba:** Oturma odasında turuncu-beyaz parlama. Isıtıcı'nın silueti onun önünde kalır.
- **Tilki'nin monoküleri:** Tilki de NVG kullanıyor. Senin IR strobe'unu görebilir. **Bu görevde IR strobe'lar kapalı.** Brifingde yer almayan, ama Demir-5'in sinematikte hatırlattığı kural.
- **IR kimyasal ışık yok:** Tilki görür. Odaları sesle işaretle.

### 6.11 Giriş sinematiği: "Lodos"

1. **Geniş plan, gece:** Şimşek çakar. Bir saniyeliğine tepedeki çiftlik evi beyaza boğulur, sonra yeniden karanlık. Rüzgârın uğultusu.
2. **İç plan, Çelik (toprak yolun dibinde):** Yağmur zırh camında akıyor. Kule: "Atmaca iki kilometrede bekliyor, yaklaşamaz." Demir-1 başını sallar.
3. **İç plan, mutfak:** Sallanan ampulün altında Aslı, bağlı. Tilki karşısında oturmuş, bir ekmek dilimini ona uzatıyor. Aslı başını çevirir.
4. **Yakın plan, Demir-5:** "IR'ları kapatın. Adamın gözü var." Kask strobe'ları birer birer söner.
5. **Dış plan:** Ekip dere yatağından yukarı yürür, su dizlerine kadar. Bir şimşek: bir saniyeliğine tepedeki samanlık penceresinde bir siluet. Herkes donar. Karanlık.
6. **Üst kat penceresi:** Zeynep cama yazdığı "BABA"nın arkasından karanlığa bakıyor, bir şey görmüyor.
7. **Kesme → bodycam:** "SAHA KAYDI — DEMİR-1 — 00:41". Gök gürler. Demir-2 fısıldar: "Gürültü bizim."

### 6.12 Görev sonu özetleri

**Başarı:**
> "Çakırlı'daki çiftlik evinden üç rehine sağ salim çıkarıldı. Zeynep, Atmaca'nın kabininde babasıyla telefonda konuştu. Levent Aydın on gündür ilk kez ağladı ve sonra her şeyi anlattı. Tilki'nin uydu telefonundaki mesaj net: 'Meltem Yıldızı', perşembe sabahı 05.30, Kuşkonmaz Limanı, Depo 7. Bu kez Kuzgun limanda yalnız olmayacak."

**Başarısızlık:**
> "Fırtınanın içinde baskın ters gitti. Rehinelerden biri kurtarılamadı ya da alarm erken verildi ve rehin tutucular kaçtı. Levent Aydın perşembe sabahı işe gitmedi. Dört konteyner açılmadan limandan çıktı. Kuzgun, şantajın işe yaradığını öğrendi."

---
## 7. KUŞKONMAZ DEPO 7 — kod adı "SİSLİ RIHTIM"

| Künye | |
|---|---|
| **Mekân** | Kuşkonmaz Limanı, eski antrepolar bölgesi, Depo 7: rıhtım, konteyner istif sahası, Depo 7 ana salonu (raflar, forkliftler), soğuk hava bölmesi, asma kat vardiya ofisi, rıhtım vinci, "Meltem Yıldızı" adlı küçük kargo gemisinin güvertesi, gümrük kulübesi |
| **Saat / hava** | 05:35, şafaktan önce, yoğun deniz sisi. Gökyüzü koyu mavi, gün henüz doğmadı |
| **Işık** | Liman projektörleri sisin içinde dev ışık topları gibi. Rıhtım sodyum lambaları. Depo içi karanlık, sadece forklift farları ve asma kat ofisinin floresanı. Elektrik var |
| **Zorluk** | 7/8 |
| **Şüpheli / sivil** | 8–11 / 2–3 |
| **Harita anahtarı** | `KuskonmazDepo7` |
| **Süre hedefi** | 20–30 dk |

### 7.1 Arka plan

Perşembe sabahı. Kıyıboyu Lojistik'in kiraladığı "Meltem Yıldızı" adlı küçük kargo gemisi, sisin içinden Kuşkonmaz Limanı'nın eski antrepo rıhtımına yanaştı. Gemide dört konteyner var: MLTM ile başlayan, Demirhan'daki listede ve Tilki'nin telefonunda geçen numaralar. İçlerinde Kül'ün bir yıllık ham maddesi ve Kuzgun'un kaybettiği adamların yerine gelecek yeni ekipler için silahlar bulunuyor.

Levent Aydın, Kule'nin talimatıyla her zamanki gibi vardiyasına geldi ve konteynerleri "açmadı". Kuzgun her şeyin plana göre gittiğine inanıyor. Depo 7'yi tutan kişi Kâhya'nın güvenlik şefi **Bora Kaplan, takma adı "Sessiz"**. Eski bir profesyonel, adamları da öyle. Disiplinli, zırhlı, telsizli. Depo içinde forkliftler konteynerleri boşaltmak için hazır bekliyor.

Ve en önemlisi: **Kâhya bizzat geliyor.** Kuzgun'un son aylardaki kayıplarından sonra Haldun Erkmen sevkiyatı kendi gözüyle görmek istiyor. Narkotik'in hiçbir şeyden haberi yok. Kule, operasyonu sadece Demir ekibi, Atmaca ve Şahin keskin nişancı ekibiyle planladı. Ama Kâhya'nın siyah sedanı limanın kapısına yaklaştığında bir telefon çalacak. Ve sedan geri dönecek. Birileri yine konuşmuş. Ekibe kalan, Kâhya'nın bıraktığı her şeyi yakalamak: adamlarını, silahları ve Kâhya'nın aceleyle unuttuğu bir anahtarı.

### 7.2 Brifing (Kule, telsiz)

> "Demir ekibi, Kule. Kuşkonmaz Limanı, Depo 7. Meltem Yıldızı yanaştı, dört konteyner indiriliyor. Sekiz ile on bir arası silahlı şüpheli: zırhlı, telsizli, profesyonel. Güvenlik şefi Bora Kaplan, lakabı Sessiz. Kâhya, Haldun Erkmen, yolda. Gelirse canlı istiyoruz. Rıhtımda sis var, projektörler sisin içinde göz kamaştırıyor: gece görüşünü dışarıda dikkatli kullanın, depo içi karanlık. Gemide mürettebat var, sivil kabul edin. Gümrük memuru Levent Aydın kulübesinde, bizimle. Şahin vinçte konumda. Yeşil ışık. Kule, tamam."

### 7.3 Hedefler

- **Zorunlu:** Bütün şüphelileri gözaltına al ya da etkisiz hâle getir.
- **Zorunlu:** Dört konteyneri ve içindekileri güvenceye al.
- **Zorunlu:** Gemi mürettebatını ve Levent Aydın'ı güvenceye al.
- **Ek:** Bora Kaplan'ı ("Sessiz") canlı gözaltına al.
- **Ek:** Vardiya ofisindeki sevkiyat kayıtlarını bul.
- **Ek:** Kâhya'nın sedanında unutulan kartlı anahtarı bul.
- **Ek:** Geminin kaçmasını engelle (köprü üstündeki kaptanı gözaltına al).

### 7.4 Şüpheliler

| Ad | Takma ad | Arketip | Silah | Nerede bulunur | Kısa geçmiş |
|---|---|---|---|---|---|
| Bora Kaplan | **Sessiz** | Profesyonel | Tüfek (zırhlı, kasklı) | Asma kat vardiya ofisi ya da depo ana kapısı | 46 yaşında, Kâhya'nın güvenlik şefi. Telsizle adamlarını yönetir, kuşatır, geri çekilip yeniden kurar. Telsizi dinlenebilir |
| Taylan Öz | **Vinç** | Sinsi | Dürbünlü tüfek | Konteyner istifinin üstü ya da rıhtım vinci kabini | Gözcü ve keskin nişancı. Şahin ekibiyle karşı karşıya |
| Emre Kuru | **Palet** | Profesyonel | Tüfek | Depo ana salonu, forklift arkası | Sessiz'in sağ kolu |
| Gökay Dal | **Halat** | Saldirgan | Pompalı | Geminin güvertesi | Geminin güvenliği |
| Kaptan Ruslan | **Kaptan** | Korkak | Tabanca | Gemi köprüsü | Yabancı bayraklı geminin kaptanı. Kaçmak için motoru çalıştırmaya çalışır. Bağırılırsa teslim olur |
| Adem Şen | **Forklift** | Korkak | Tabanca | Forklift kabini | Depo işçisi, Kuzgun'a çalışıyor. Forkliftle kaçmaya çalışabilir |
| Ozan Yel | **Konteyner** | Saldirgan | Hafif makineli | Konteyner istif sahasının arası | İstif sahası devriyesi |
| İlker Tunç | **Soğuk** | Sinsi | Tabanca | Soğuk hava bölmesi | Soğuk bölmede bekleyen pusu |
| Burhan Ay | **Kapı** | Profesyonel | Tüfek | Depo arka kapısı (rıhtım tarafı) | Eski asker, Sessiz'in adamı |
| Selim Gök | **Telefon** | Delirmis | Bıçak | Sedanın yanında (Kâhya'nın şoförü). Panikte depo içine koşar | Kâhya'nın şoförü. Patronu onu bırakıp kaçınca çıldırır |
| Murat Talay | **Kayıt** | Korkak | Tabanca | Vardiya ofisi, kayıtları yakarken | Kıyıboyu Lojistik'in sevkiyat sorumlusu |

### 7.5 Siviller

| Ad | Tip | Rol |
|---|---|---|
| Levent Aydın | Donar | Gümrük memuru. Kulübesinde, ateş başlayınca masanın altına girer ve donar. Gözaltına alınmaz, korunur |
| Mürettebattan Dimitri | Kacar | Geminin aşçısı, Kuzgun'dan habersiz. Ateş açılınca güvertede koşar |
| Mürettebattan Ahmet | Saklanir | Güverte tayfası, makine dairesine saklanır |

### 7.6 Toplanabilir deliller

| Delil | Açıklama | Yer |
|---|---|---|
| Kâhya'nın kartlı anahtarı | "Sedanın torpidosunda unutulmuş bir kartlı anahtar. Üzerinde: 'D.K.Ş. — Hat-2 — B kapısı.' Derinkale Kent Şirketi'nin yarım kalmış metro hattı. Sarnıç'taki demir kapıyla aynı harfler." | Kâhya'nın terk edilmiş sedanı (liman kapısı) |
| Arama kaydı | "Şoförün telefonu. 05.31'de gelen bir arama: arayan kayıtlı 'T. Er'. Konuşma 11 saniye sürmüş. Bir dakika sonra sedan geri dönmüş." | Telefon'un üstü |
| Sevkiyat kayıtları | "Kıyıboyu Lojistik antetli belgeler: son iki yılda 14 sevkiyat, hepsi 'tarım makinesi yedek parçası'." | Vardiya ofisi (Kayıt yakarken ulaşılırsa tam) |
| Konteyner içeriği | "Konteynerlerde yüzlerce bidon ham madde ve tahta sandıklarda tüfekler. Her sandığın üstünde kuzgun damgası." | Depo ana salonu |
| Sessiz'in telsizi | "Telsiz kanalı açık. Biri cızırtıyla konuşuyor: '...tünel hazır. Kâhya B kapısında. Kimse takip etmesin.'" | Sessiz'in üstü |
| Gemi seyir defteri | "Meltem Yıldızı'nın seyir defteri: son altı ayda üç kez aynı rotada ve her seferinde Kuşkonmaz'a gece varış." | Gemi köprüsü |

### 7.7 Çevresel anlatım (oda oda)

**Liman kapısı ve yol**
- Tel örgü (`polyhaven/modular_chainlink_fence`), dikenli tel, nöbetçi kulübesi. Kapının dışında siyah bir sedan, motoru çalışıyor, sürücü kapısı açık: **Kâhya'nın terk ettiği araç.**
- Yangın musluğu (`polyhaven/fire_hydrant`), çöp konteynerleri (`polyhaven/metal_trash_can`), martılar.

**Konteyner istif sahası**
- Dört kat yüksekliğinde, renk renk konteyner koridorları. Labirent gibi, dar ve uzun görüş hatları. Sis konteynerlerin arasında kalın.
- Konteynerlerin üstünde Vinç, aşağıyı tutuyor. Bir konteynerin kapısı aralık, içinde boş, eski bir yatak ve kibrit kutuları: kaçak bir yolcunun eski barınağı.
- Bir konteynerin üstüne sprey boyayla büyük bir **kuzgun** yapılmış. Kuzgun'un gemilere verdiği işaret.

**Rıhtım ve vinç**
- Islak beton, halatlar, bağlama babaları. Meltem Yıldızı paslı, küçük ve sessiz. Rıhtım vinci sisin içinde bir dev gibi yükseliyor.
- Projektörler (`polyhaven/security_light` ölçeklenmiş, `polyhaven/street_lamp_02`) sisi dev bir ışık kubbesine çeviriyor: **NVG kullanılamaz.**
- Vincin kabininde Şahin ekibinden biri konumda. Bazen Vinç'le düello yaşanıyor (sesi duyulur).

**Depo 7 ana salonu**
- `ortam/depo` tabanı, ölçeklenmiş. Yüksek raflar, dört konteyner açık kapılarıyla ortada. Forkliftler, paletler, streç film ruloları.
- Konteynerlerden çıkarılmış bidonlar dizili, tahta sandıklar levyeyle açılmış.
- Forkliftlerin farları açık: **depo içinde NVG'yi beyazlatan hareketli ışık kaynakları.**
- Yerde bir termos kahve ve bir sigara paketi: işçiler beklerken içmiş.

**Soğuk hava bölmesi**
- Eski balık deposu, kalın kapılı. İçerisi buzlu, yerde eski kasalar (`polyhaven/plastic_crate_01`). Soğuk burada pusuda.
- Buhar NVG'de beyaz bir perde.

**Asma kat vardiya ofisi**
- Metal merdiven, camlı ofis, depoya bakıyor. Floresan açık. Metal masa (`polyhaven/metal_office_desk`), dosya dolapları (`polyhaven/drawer_cabinet`).
- Yerde metal bir çöp kovasında kâğıt yakılıyor: Kayıt, sevkiyat belgelerini yok ediyor. Duman camlardan sızıyor.
- Duvarda bir Kıyıboyu Lojistik takvimi ve Haldun Erkmen'in basketbol takımıyla çekilmiş bir fotoğrafı.

**Gemi: güverte, köprü, makine dairesi**
- Paslı güverte, kaygan, halatlar ve kargo kapakları. Köprüde kaptan motoru çalıştırmaya çalışıyor, radar ekranının yeşil ışığı.
- Makine dairesi: dar, sıcak, gürültülü. Ahmet burada saklanıyor.

**Gümrük kulübesi**
- Küçük prefabrik kulübe. Levent Aydın masasında, önünde açılmamış konteyner listesi. Duvarda kızının bir resmi.

### 7.8 Giriş noktaları

| Giriş | Yol | Risk / avantaj |
|---|---|---|
| **A — Liman kapısı (beyaz)** | Kapı → konteyner sahası → depo ana kapısı | Kâhya'nın sedanı burada. Konteyner labirentinde Vinç ve devriye var |
| **B — Deniz tarafı (siyah)** | Polis botu → rıhtım merdiveni → gemi ve depo arka kapısı | Sisin içinden sessiz yaklaşma. Gemiyi baştan alırsın, ama rıhtım projektörlerin altında |
| **C — Depo çatısı (kırmızı)** | Komşu antreponun çatısı → Depo 7 çatı kapağı → asma kat | Atmaca bırakır. Sessiz'in ofisine doğrudan iner. Yukarıdan bütün depoya hâkimiyet |
| **D — Soğuk hava bölmesi (yeşil)** | Arka rampa → soğuk bölme → depo ana salonu | Dar ve buharlı. Soğuk'la karşılaşırsın. Depo içine yandan girer |

### 7.9 Taktik notlar

- **Profesyonel kuşatma:** Sessiz adamlarını telsizle yönetir. Bir kanadı bastırırken diğeri kuşatır. Sessiz'in telsizi ele geçirilirse taktik avantaj sağlar (konuşmaları duyarsın).
- **Konteyner labirenti:** Uzun ve dar görüş hatları, köşe başlarında pusular. Yukarıdan Vinç atış yapar.
- **Projektörler:** Dışarıda NVG kullanmak felaket. Depo içine girince NVG gerekir. Bu geçiş anı en tehlikeli an.
- **Kayıt ve yanan belgeler:** Ofise 2 dk içinde ulaşılmazsa sevkiyat kayıtları yanar (ek hedef kaybedilir).
- **Gemi:** Kaptan 3 dk içinde motoru çalıştırır. Gemi rıhtımdan ayrılırsa delil kaybı.
- **Kurallara uygun güç:** Telefon (şoför) bıçakla depo içine koşar. Panikte, silahsız gibi görünür ama bıçak elinde. Mürettebat ve Levent sivil.

### 7.10 Gece görüşü anları

- **Rıhtım ve istif sahası:** Sis ve projektörler NVG'yi kör eder. Burada çıplak gözle çalış. Kampanyada ilk kez **NVG kullanmamayı** öğreten bölüm.
- **Depo içi:** Karanlık. NVG şart, ama forklift farları NVG'yi beyazlatır.
- **Asma kat ofisi:** Floresan ve kâğıt yangını. NVG'yi kaldır.
- **Soğuk hava bölmesi:** Buhar perdesi NVG'de bembeyaz. Görüş 2 metre.
- **Atmaca IR projektörü:** Çatıdan giren ekip için depo çatısını "boyar".
- **Sessiz'in ekibi:** Bazıları silah feneri taşır. Feneri yakan şüpheli NVG'de parlak, ama seni de kör eder.

### 7.11 Giriş sinematiği: "Gelmeyen Adam"

1. **Geniş plan, liman:** Şafak öncesi mavi saat. Sisin içinden Meltem Yıldızı'nın silueti, düdüğü uzun ve kalın.
2. **İç plan, siyah sedan:** Arka koltukta deve tüyü paltolu bir adamın yalnızca elleri: tespih çeken, yüzük takan eller. Telefon titrer. Ekranda: "T. Er". Adam açar, dinler, tek kelime söylemez. Kapatır. "Dön." Sedan durur.
3. **Dış plan, liman kapısı:** Sedan kapının önünde durur. Şoför telaşla iner, arka kapıyı açar. Paltolu adam başka bir araca, karanlıkta bekleyen bir motosikletin arkasına binip kaybolur. Şoför kalakalır.
4. **Hava plan, Atmaca:** Kabinde Demir-1 ve ekip, kapılar açık, ayakları boşlukta. Telsizde Kule: "Kâhya döndü. Birisi onu aradı. Tekrar ediyorum, Kâhya döndü."
5. **Yakın plan, Demir-1:** Bir saniyelik sessizlik. Sonra: "Biz devam ediyoruz."
6. **Depo çatısı:** Helikopter alçalır, halatlar düşer. Ekip sisin içine iner.
7. **Kesme → bodycam:** "SAHA KAYDI — DEMİR-1 — 05:36". Çatı kapağının altından depo karanlık. Kule: "Ne bıraktıysa topla."

### 7.12 Görev sonu özetleri

**Başarı:**
> "Kuşkonmaz Limanı'ndaki sevkiyat ele geçirildi: dört konteyner, yüzlerce bidon ham madde, onlarca tüfek. Bora Kaplan ('Sessiz') ve ekibi gözaltında. Levent Aydın o sabah kızıyla kahvaltı yaptı. Ama Kâhya'yı biri uyardı ve şoförünün telefonundaki isim artık kimsenin görmezden gelemeyeceği bir isim: Komiser Tayfun Er, Narkotik. Sedanın torpidosundaki kartlı anahtarın gösterdiği yer ise tek: Eski Çarşı'nın altında, yarım kalmış metro hattı. Hat-2, B kapısı."

**Başarısızlık:**
> "Sis ve kurşunlar arasında liman kaybedildi. Gemi kaçtı, konteynerler açılamadı ya da kayıplar ağırdı. Sedanın içindeki anahtar sisin içinde kayboldu. Kâhya sessizliğe gömüldü. Narkotik'teki bir komiser o gün ilk kez rahat bir nefes aldı."

---
## 8. HAT-2 BAKIM TÜNELİ — kod adı "SON DURAK"

| Künye | |
|---|---|
| **Mekân** | Eski Çarşı'nın altı, Derinkale Kent Şirketi'nin (D.K.Ş.) 2016'da yarım bırakılmış Hat-2 metro hattı: B kapısı (yer üstü havalandırma binası), yangın merdiveni kuyusu, servis tüneli, yarım kalmış "Bakırcılar" istasyonu (peron, gişe holü, teknik odalar), ana ray tüneli, makas bölgesi, Kâhya'nın sığınağı (eski trafo merkezi), sarnıca açılan bağlantı kanalı |
| **Saat / hava** | 03:00. Dışarıda açık ve ayaz, yeraltında 12 °C, nemli. Hava fark etmez |
| **Işık** | **Elektrik tamamen kesik:** tünel enerjisi hiç bağlanmamış. Sadece Kâhya'nın sığınağındaki jeneratör, birkaç akülü inşaat lambası ve sarı uyarı flaşörleri. Geri kalan her şey zifiri karanlık. **Kampanyanın en karanlık haritası** |
| **Zorluk** | 8/8 (final) |
| **Şüpheli / sivil** | 7–10 / 3–5 |
| **Harita anahtarı** | `Hat2Tuneli` |
| **Süre hedefi** | 25–35 dk. Final: delil yakma zamanlayıcısı |

### 8.1 Arka plan

Derinkale'nin ikinci metro hattı 2016'da büyük bir törenle başladı ve on sekiz ay sonra bütçe skandalıyla durdu. Eski Çarşı'nın altında kazılmış iki kilometrelik tünel, yarım kalmış bir istasyon ve bir trafo merkezi o günden beri mühürlü. Hattın inşaat ihalesini lojistik tarafında Kıyıboyu Lojistik almıştı. Haldun Erkmen tünelin her köşesini ezbere biliyor. Projeyi durduran skandalın arkasında da onun olduğu fısıldanıyor.

Kâhya, liman sabahından beri burada. Eski trafo merkezini kendine bir sığınağa çevirmiş. İçinde jeneratörler, aylarca yetecek erzak, Kuzgun'un bütün dijital kayıtlarının tutulduğu bir sunucu dolabı ve son bir küçük Kül laboratuvarı var. Yanında son sadık adamları ve **Komiser Tayfun Er** bulunuyor. Tayfun Er liman sabahından sonra işe gelmedi, telefonu kapalı. Planları açık: kayıtları yakmak, Kül'ün formülünü bilen tek kişiyi yanlarına almak ve sarnıca açılan eski kanaldan Sarnıç kulübüne, oradan da Eski Çarşı'nın kalabalığına karışmak.

Formülü bilen kişi **Dr. Nesrin Kalaycı**. İki yıl önce kaybolan bir üniversite kimya hocası. Kül'ü icat eden o değil. Kâhya onu kaçırdı ve aylardır burada çalıştırıyor. Sabahleyin ise tünelde tadilat yapan iki D.K.Ş. gece bakım işçisi yanlış zamanda yanlış kapıyı açtı. Şimdi onlar da rehine. Kule, Demir ekibine son kez yeşil ışık veriyor. Bu sefer kimseye haber verilmedi. Telsiz kanalı bile yeni.

### 8.2 Brifing (Kule, telsiz)

> "Demir ekibi, Kule. Son durak. Eski Çarşı, Hat-2 bakım tüneli, B kapısı. Haldun Erkmen, yani Kâhya, eski trafo merkezinde. Yanında yedi ile on arası silahlı adam ve Komiser Tayfun Er. Tekrar ediyorum, Tayfun Er şüpheli, polis kimliği taşıyor, silahlı, eğitimli. İçeride rehine var: kaçırılmış bir kimyager, Dr. Nesrin Kalaycı, ve iki D.K.Ş. bakım işçisi. Tünelde hiç elektrik yok, baştan sona gece görüşü. Kâhya kayıtları yakmaya başlarsa elimizde hiçbir şey kalmaz. Sarnıca açılan kanalı Şahin tutuyor. Kâhya'yı canlı istiyoruz. Bu iş burada bitiyor. Yeşil ışık. Kule, tamam."

### 8.3 Hedefler

- **Zorunlu:** Haldun Erkmen'i ("Kâhya") canlı gözaltına al.
- **Zorunlu:** Bütün rehineleri canlı kurtar.
- **Zorunlu:** Bütün şüphelileri gözaltına al ya da etkisiz hâle getir.
- **Ek:** Tayfun Er'i canlı gözaltına al.
- **Ek:** Sunucu dolabını yanmadan güvenceye al (zamanlayıcı).
- **Ek:** Kâhya'nın kara kaplı ana defterini bul.
- **Ek:** Sarnıç kanalından kaçışı engelle.

### 8.4 Şüpheliler

| Ad | Takma ad | Arketip | Silah | Nerede bulunur | Kısa geçmiş |
|---|---|---|---|---|---|
| Haldun Erkmen | **Kâhya** | Korkak | Tabanca (gümüş kabzalı) | Trafo merkezi sığınağı (masasında) ya da sarnıç kanalına doğru kaçarken | 58 yaşında. Kıyıboyu Lojistik'in sahibi, Kuzgun'un tepesi. Kendi eliyle hiç iş yapmamış bir adam. Köşeye sıkışınca rehine ya da pazarlık ister. Yalnız kalırsa delilleri yakar |
| Tayfun Er | **Komiser** | Profesyonel | Tabanca + tüfek, yelek | Gişe holü (savunmayı yönetir) ya da Kâhya'nın yanında | 44 yaşında, Narkotik Şube komiseri. Polis taktiklerini bilir. Ekibin hareketlerini önceden kestirir. Teslim olursa kendini haklı çıkarmaya çalışır |
| Nihat Sezer | **Çapa** | Profesyonel | Tüfek | Peron (siper arkası) | Kâhya'nın en eski koruması |
| Fikret Ay | **Ray** | Saldirgan | Hafif makineli | Ana ray tüneli, makas bölgesi | Tünel devriyesi |
| Can Demir | **Flaşör** | Sinsi | Tabanca | Servis tüneli, havalandırma kanalı | Işığı söndürüp pusu kuran gözcü |
| Erkan Toprak | **Beton** | Saldirgan | Pompalı | Yangın merdiveni kuyusunun dibi | B kapısının nöbetçisi |
| Nevzat Kılıç | **Kazma** | Delirmis | Kazma sapı | Teknik odalar | Laboratuvarda çalışan, Kül'e batmış bir adam |
| Güven Ak | **Sandık** | Korkak | Tabanca | Erzak deposu | Kâhya'nın şoförü ve hizmetkârı |
| Doğan Uslu | **Kanal** | Sinsi | Tüfek | Sarnıç kanalı girişi | Kaçış yolunun bekçisi |
| İsa Yurt | **Sunucu** | Korkak | Silahsız | Sunucu dolabının başında, benzin bidonuyla | Kuzgun'un "bilgi işlemcisi". Kayıtları yakmakla görevli |

### 8.5 Siviller

| Ad | Tip | Rol |
|---|---|---|
| Dr. Nesrin Kalaycı | Rehine | Kaçırılmış kimyager. Laboratuvarda zincirli. İki yıldır gün ışığı görmemiş. Kurtarılınca konuşamaz, sadece başını sallar |
| Hamza Usta | Rehine | D.K.Ş. bakım işçisi. Peronda bağlı, yaralı (bacağından vurulmuş). Kendini zor tutuyor |
| Oktay | Kacar | Genç D.K.Ş. işçisi. Ellerini çözmüş, karanlıkta ray tüneline koşuyor. Ateş hattına girebilir |
| Kâhya'nın sekreteri Leyla Ünal | Uyumsuz | Kâhya'yla birlikte kaçmış. Hâlâ ona sadık. Polise bağırır, Kâhya'yı korumak için önüne geçer |
| Aşçı Bekir | Donar | Sığınağın aşçısı, Kâhya'nın eski çalışanı. Mutfakta donar kalır |

### 8.6 Toplanabilir deliller

| Delil | Açıklama | Yer |
|---|---|---|
| Kâhya'nın ana defteri | "Kara kaplı, deri ciltli defter. Kuzgun'un bütün yapısı: isimler, semtler, ödemeler, gümrük ve belediyedeki adamlar. İlk sayfada tek bir cümle: 'Liman kimin elindeyse şehir onundur.'" | Trafo merkezi masası ya da Kâhya'nın palto cebi |
| Sunucu dolabı | "Kuzgun'un bütün dijital kayıtları. Benzin dökülmüş, yanmak üzere." | Sığınak arka odası (zamanlayıcı) |
| Tayfun Er'in rozeti ve zarfı | "Polis kimlik kartı ve kahverengi bir zarf. Zarfın üstünde Kâhya'nın el yazısı: 'T. — son ödeme. Teşekkürler.'" | Tayfun Er'in üstü |
| Nesrin Kalaycı'nın not defteri | "Laboratuvar duvarına çizilmiş çentikler: 731. Her biri bir gün. Defterin son sayfası: 'Beni bulacaklar mı?'" | Laboratuvar |
| Hat-2 ihale dosyası | "D.K.Ş. Hat-2 ihale dosyası. Projenin durdurulmasına yol açan sahte faturalar ve Kıyıboyu Lojistik imzası." | Trafo merkezi dosya dolabı |
| Kuzgun damga mührü (altın) | "Kâhya'nın masasında, ağır, altından yapılmış bir mühür: bütün poşetlerdeki kuzgunun aslı." | Trafo merkezi masası |

### 8.7 Çevresel anlatım (oda oda)

**B kapısı (yer üstü havalandırma binası)**
- Eski Çarşı'nın arka sokaklarında, grafitili, beton bir küp. Kapıda paslı D.K.Ş. levhası: "HAT-2 — B GİRİŞİ — YETKİSİZ GİRİLMEZ". Kart okuyucu yeni.
- Levhanın altında yarısı silinmiş bir **kuzgun**. Bu sefer sprey boya değil, kazınmış: eski bir işaret.
- Etrafta inşaat bariyerleri, yırtık bir "Derinkale'nin geleceği yerin altında" afişi.

**Yangın merdiveni kuyusu**
- Altı kat aşağı inen beton merdiven, korkuluklar paslı. Duvarlarda kat numaraları (-1, -2, ... -6). Her sahanlıkta su birikintisi.
- Dipte Beton nöbette. Merdiven boşluğunda her ses yankılanır: aşağı inen ekibin ayak sesleri dibe kadar duyulur.

**Servis tüneli**
- Dar, beton, kabloların sarktığı bir tünel. Tavanda yanmayan floresan yuvaları. Yerde ince bir su akıntısı.
- Havalandırma kanalı girişi: Flaşör buradan çıkıp arkadan vurur. Duvarlarda inşaat işçilerinin isimleri ve tarihler: "Ahmet + Gül 2017".

**Bakırcılar istasyonu: gişe holü**
- Yarım kalmış bir istasyon: kaplanmamış beton, yürüyen merdivenlerin iskeleti, plastik örtülü turnikeler. Kâhya'nın adamları turnikeleri barikat yapmış.
- Duvarda tamamlanmamış bir mozaik: Eski Çarşı'nın tarihi. Yarım kalmış bir han, yarım kalmış bir gemi.
- Tayfun Er buradan savunmayı yönetiyor: polis gibi düşünüyor, ölüm hunilerini biliyor.

**Peron**
- Uzun, açık, beton peron. Raylar döşenmiş ama hiç tren gelmemiş. Peronun kenarında sarı uyarı şeridi.
- Akülü inşaat lambası (sarı flaşör) peronu aralıklı aydınlatıyor: **NVG'de yanıp sönen beyazlama.**
- Hamza Usta bir kolona bağlı, bacağı kanıyor. Yanında devrilmiş bir D.K.Ş. bakım arabası ve alet çantası.
- Peron sonunda istif paletleri ve beton torbaları: Çapa'nın siperi.

**Teknik odalar**
- Sinyal odası, havalandırma odası. Boş kablo rafları, sökülmüş paneller. Kazma burada.
- **Laboratuvar:** `ortam/uyusturucu_lab` tabanı. Tek bir ampul, havalandırma borusu, masada bidonlar. Duvarda 731 çentik. Nesrin Hoca bir zincirle masa ayağına bağlı.
- Personel tuvaleti (`ortam/banyo` tabanı): kullanılmamış, tozlu, tek musluk.

**Ana ray tüneli ve makas bölgesi**
- İki yönlü ray tüneli, kesitli beton kemerler. Makas bölgesinde ray ikiye ayrılıyor, ortasında bir bakım çukuru.
- Tünel tamamen karanlık, sadece ileride sığınağın jeneratör uğultusu ve ışık sızıntısı. Ray tünelinde Oktay koşuyor, Ray devriyede.
- Tavandan damlayan su NVG'de düşen beyaz noktalar.

**Kâhya'nın sığınağı (eski trafo merkezi)**
- Büyük, yüksek tavanlı bir beton salon, eski trafoların gövdeleri duvara dayalı. Jeneratör, kablolar, akülü lambalar.
- Ortada tuhaf bir salon: İran halısı, deri koltuklar (`polyhaven/sofa_01`, `polyhaven/armchair_01`), maun kitaplık (`polyhaven/wooden_bookshelf_worn`), masa (`polyhaven/metal_office_desk` ahşap kaplamalı). **Betonun ortasında bir patron odası.**
- Masada altın kuzgun mührü, gümüş çay takımı, bir satranç tahtası (yarım kalmış oyun). Duvarda çerçevelenmiş, babasıyla Kuşkonmaz rıhtımında çekilmiş siyah beyaz bir fotoğraf: küçük Haldun ve hamal babası.
- Arka oda: sunucu dolabı, benzin bidonları, Sunucu kibrit kutusuyla bekliyor.
- Erzak deposu: konserveler, su bidonları, paketlenmiş nakit. Sandık burada.
- Mutfak köşesi: tüplü ocak, Aşçı Bekir.

**Sarnıç bağlantı kanalı**
- Eski Bizans kanalına açılan, D.K.Ş.'nin kazarken bulduğu bir geçit. Taş ve betonun birleştiği yer. Diz boyu su.
- Kanalın ucunda, beşinci görevde dışından görülen **paslı demir kapı**: "D.K.Ş. BAKIM — GİRİLMEZ". Bu taraftan bakınca kilidi içeriden açılıyor. Kanal kapının hemen önünde.
- Şahin ekibi diğer tarafta, sarnıçta bekliyor.

### 8.8 Giriş noktaları

| Giriş | Yol | Risk / avantaj |
|---|---|---|
| **A — B kapısı ve yangın merdiveni (beyaz)** | Kart okuyucu (Kâhya'nın anahtarı) → 6 kat merdiven → servis tüneli → gişe holü | Ana yol. Merdiven boşluğu sesi taşır. Beton dipte bekliyor. Tayfun Er bu yolu bekliyor |
| **B — Havalandırma bacası (kırmızı)** | Yer üstü baca → halatla iniş → havalandırma odası → teknik odalar | Sessiz ve dikey. Laboratuvara (Nesrin Hoca) en yakın yol. Halatla inerken savunmasızsın |
| **C — Ray tüneli (siyah)** | Hat-2'nin bitmiş ucundaki rampa (Çarşı dışından) → 800 m ray tüneli → makas bölgesi → peron | Uzun, karanlık yürüyüş. Ray devriyede. Kâhya'nın sığınağına arkadan yaklaşır |
| **D — Sarnıç kanalı (yeşil, yalnızca G5'te kapı incelendiyse)** | Sarnıç kulübü → demir kapı → kanal → sığınağın arka odası | Kaçış yolunu baştan kapatır. Sunucu dolabına en yakın yol. G5'te ek hedefi tamamlayanlara açılan **ödül giriş** |

### 8.9 Taktik notlar

- **Tayfun Er:** Polis gibi düşünür. Ana girişi (A) bekler, ölüm hunilerinde pusu kurar, flaşa hazırlıklıdır. Alternatif girişler ona karşı avantaj sağlar.
- **Zamanlayıcı:** Ekip içeri girdiğinde (ilk ateş ya da ilk alarm) Sunucu benzini yakmak için 4 dk sayar. Kâhya alarmı duyarsa sarnıç kanalına doğru kaçmaya başlar.
- **Kâhya'yı canlı almak:** Kâhya "Korkak". Köşeye sıkışınca Leyla'yı ya da Nesrin Hoca'yı kalkan yapmaya çalışır, pazarlık ister. Sabırla bağır. Leyla ise önüne geçip "Uyumsuz" bir sivil olarak zorluk çıkarır.
- **Ölüm hunileri:** Yangın merdiveni dibi, gişe holündeki turnike barikatı, peron (uzun ve açık), sığınak girişi.
- **Kurallara uygun güç:** Sunucu silahsız (elinde kibrit). Ateş etmek ölümcül güç cezası, bağır ya da taser kullan. Oktay ray tünelinde koşuyor, ateş hattına girebilir.
- **Tayfun Er'in son sözleri:** Gözaltına alınırsa bir replik söyler (bkz. replikler). S notu için onu canlı almak gerekir.

### 8.10 Gece görüşü anları

- **Bütün harita:** Kampanyanın en karanlık yeri. NVG sürekli açık. Işık yok, ses var: damlalar, jeneratör, uzaktan bir metal gıcırtısı.
- **Sarı flaşörler:** Peronda ve makas bölgesinde aralıklı yanıp sönen uyarı ışıkları NVG'de nabız gibi beyazlama yapar. Ritmi öğren, karanlık anda hareket et.
- **Sığınak girişi:** Jeneratörün ışığı sızıyor. Eşikte NVG'yi kaldırma kararı final odasının ilk saniyesi.
- **Tayfun Er'in NVG'si:** Tayfun Er'in de NVG'si var. IR strobe ve IR çubuklar onu da sana yönlendirir. **İkilem:** strobe'ları açmak dost ateşini önler ama Tayfun Er'e yer gösterir.
- **Halatla iniş:** Havalandırma bacasından inerken dipteki ışık sızıntısı NVG'yi beyazlatır.
- **Flaş:** Kâhya ve rehineler aynı odada. Flaş en güvenli seçenek ama NVG'yi önceden kaldır.

### 8.11 Giriş sinematiği: "Son Durak"

1. **Geniş plan, Eski Çarşı (yukarıdan):** Gece, boş taş sokaklar, han kubbeleri. Sarnıç kulübünün tabelası sönük, kapısında polis şeridi.
2. **Dış plan, B kapısı:** Grafitili beton küp. Çelik sessizce yanaşır. Ekip iner. Demir-1 elinde Kâhya'nın kartlı anahtarı.
3. **Yakın plan, kart okuyucu:** Anahtar okutulur. Kırmızı ışık yeşile döner. Kilit açılır.
4. **İç plan, sığınak:** Kâhya masasında, satranç tahtasının başında. Bir taşı oynatır. Karşısında Tayfun Er ayakta, tabancasını kontrol ediyor. Kâhya, başını kaldırmadan: "Geldiler mi?" Tayfun Er: "Her zaman gelirler."
5. **Merdiven boşluğu, yukarıdan:** Altı kat aşağı inen spiral beton merdiven, dipte zifiri karanlık. Ekip birer birer NVG indirir. Yeşil.
6. **Yakın plan, Demir-2:** "Kule, Demir-1. Giriyoruz." Kule (bir saniye bekleyerek): "Demir-1, Kule. Hepinizi geri istiyorum."
7. **Kesme → bodycam:** "SAHA KAYDI — DEMİR-1 — 03:01". İlk basamak.

### 8.12 Görev sonu özetleri

**Başarı:**
> "Haldun Erkmen, yani Kâhya, Hat-2 tünelinde, sarnıca yüz metre kala gözaltına alındı. Kelepçeler takılırken tek kelime etmedi; sadece duvardaki fotoğrafa baktı. Komiser Tayfun Er'in rozeti delil torbasında. Dr. Nesrin Kalaycı 731 gün sonra gün ışığını gördü. Kara kaplı defter ve sunucu, Kuzgun'un belediyeden gümrüğe uzanan ağını açacak. Derinkale sokaklarında artık kuzgun damgası yok. Ama Kule, son raporun altına tek bir not düştü: 'Liman kimin elindeyse...' Cümlenin devamını bundan sonra biz yazacağız."

**Başarısızlık:**
> "Tünelin karanlığında Kuzgun son sözünü söyledi. Kâhya ya ölü ya da sarnıç kanalından kayıp. Sunucu kül oldu, rehineler zarar gördü. Komiser Tayfun Er'in ifadesi tek kaynak olarak kaldı ve o, her şeyi Kâhya'ya yıktı. Bir yıl sonra, Kuşkonmaz'a sisin içinden yeni bir gemi yanaştı. Konteynerlerden birinin köşesinde küçük bir damga vardı."

---

## 9. Ek: ileride eklenebilecek görev fikirleri

- **"Gece Yarısı Oteli"** (`ortam/motel` varlığıyla): Çevre yolunda bir motel. Kuzgun'un dağılan adamlarından biri motel odalarında saklanıyor ve ifade verecek bir tanığı arıyor. Kampanya sonrası bonus görev.
- **"Kuzgun'un Yuvası" (zorlaştırılmış tekrar):** Final görevin ışıklar tamamen sönük, Tayfun Er'in kaçmış olduğu alternatif bir versiyonu.

## 10. Ses satırları

Bütün replikler `Araclar/baskin_replikler.tsv` dosyasında. Biçim: `dosya_adi<TAB>metin`.

- **Önekler:** `merkez_` (telsiz süzgeci), `polis_`, `supheli_`, `sivil_`, `rehine_` (oda yankısı). İkinci parça görev öneki: `sedir`, `lale`, `selvi`, `demirhan`, `sarnic`, `cakirli`, `liman`, `hat2`. Görevden bağımsız bağırışlar `genel` önekini taşır.
- Mevcut `Telsiz` yükleyicisi dosya adındaki son `_<n>` parçasını değişken numarası sayar. Bu yüzden her dosya adı `_0` ile biter. Aynı satırın varyantı eklenirse `_1`, `_2` olarak adlandırılır.
- Sayılar ve saatler TTS'nin doğru okuması için yazıyla yazılmıştır.
