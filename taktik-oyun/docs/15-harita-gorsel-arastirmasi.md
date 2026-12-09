# 15 — Harita ve Görsel Dil Araştırması: Desperados III ve Shadow Tactics Gibi Hissettiren Haritalar

> **Amaç:** Haritamızın "Desperados III / Shadow Tactics gibi" görünmesi ve hissettirmesi için somut, uygulanabilir kurallar çıkarmak.
> **Ele alınan eleştiriler:** (1) binalar birbirine çok benziyor (aynı çatı ve aynı duvar paleti), (2) yollar gerçekçi değil, (3) bina yoğunluğu çok yüksek, harita boğucu, (4) gündüz ışığı ve gölgeler inandırıcı değil, (5) akşam çok karanlık, (6) sivil NPC hayatı yok.
> **Kaynak notu:** Mimimi harita ölçülerini (metre) hiçbir yerde yayımlamadı. Bu belgede üç tür bilgi var:
> - **[Kaynak]:** geliştirici röportajı, dev diary, wiki veya rehberden doğrudan gelen bilgi.
> - **[Gözlem]:** inceleme ve rehberlerdeki harita tarifleri üzerinden yapılan çıkarım.
> - **[Öneri]:** bizim projemize uyarlanmış sayısal hedefler (sanat ve level tasarımı pratiği).
>
> Her bölümün sonunda kaynak URL'leri var.

---

## 0. Mevcut haritamızın teşhisi (ch1_v2_plan.json üzerinden ölçüldü)

| Ölçüt | Bizde | D3/ST hissi için hedef [Öneri] |
|---|---|---|
| Oynanabilir alan | 76 × 70 m ≈ 5.300 m² | 130–160 × 110–130 m (≈ 15.000–20.000 m²) |
| Bina sayısı | 15 | Bu alana 18–26 bina, ama **kümeler hâlinde** |
| Bina taban alanı / toplam | **%41** (sudan arındırınca karada ≈ %50) | Karada **%25–32** |
| Meydan | 15 × 12 m (%3) | En az 1 meydan ≥ 30 × 22 m, toplam açık alan karada %35–45 |
| Sokak | %20, çoğu 4 m şerit | Ana aks 10–14 m, ara sokak 5–7 m, geçit 2–3 m |
| Bölge (enemy setup) sayısı | ≈ 2–3 iç içe | 4–6, araları "nefes alanı"yla ayrık |
| Muhafız | 20 + 5 devriye | 25–40 düşman + 10–20 sivil (gündüz) |

**Teşhis:** 76 × 70 m, D3 ölçeğinde **tek bir düşman kurulumuna (tek "zone") denk gelen** bir alan. Biz bu alana bir şehrin tüm programını (rıhtım, kahvehane, karakol, liman idaresi, merdiven, kule, hazire) sıkıştırdık. Boğucu hissin ana sebebi bu. Çözüm için iki yol var: alanı yaklaşık 2,5–3 katına çıkarmak, ya da aynı alanda bina sayısını %40 azaltıp programı bölmek. Bu belgedeki önerilerin çoğu ilk yolu varsayıyor.

---

## 1. Harita yerleşimi ve yoğunluk

### 1.1 Genel yapı: "Hub + çevre bölgeler + ara alanlar"
- **[Kaynak]** Mimimi her seviyeyi "bir altın yol + birkaç yan yol" ile tasarlar. Gerçek eğlence, oyuncunun kendi yolunu seçmesiyle başlar (Abé).
- **[Kaynak]** Shadow Gambit dev diary'sinde Mo Wagner, düşman kurulumları arasında "zor olmayan, geçilip birkaç kişinin temizlendiği **ara (in-between) alanlara**" ağırlık verdiklerini anlatır. Ona göre bu ara alanlar, asıl zor kurulumlar öncesinde tempo için gerekli.
- **[Kaynak]** Shadow Tactics'te düşman kurulumları 4 alan tipinden oluşur: (1) koni yok (öldürme alanları), (2) koyu yeşil (çömelerek geçilir), (3) açık yeşil (yasak), (4) çalı ve uzun ot (sert örtü, içeride görünmez). Wagner'e göre görüş konisi "düşman karşılaşmalarını tasarlarken tek en önemli faktör". Koni boyutu **harita boyutunu da belirler**: büyük koniler daha büyük harita ister.
- **[Gözlem]** D3 haritaları genelde 3 katmanlı bir yapıya sahip:
  1. **Merkezde serbest (civil) bölge.** Ana cadde veya kamusal avlu burada. Oyuncu gizlenmeden yürür.
  2. **Etrafında 3–5 yasak alt bölge.** Ahır, genelev, inşaat, kilise, banka arkası, iskele vb. Her birine **2–3 giriş** var ve girişler yerde **kırmızı çizgiyle** işaretli.
  3. **Kenarda doğal sınırlar.** Uçurum, nehir, deniz, demiryolu, barikat.

### 1.2 Somut haritalar

**Desperados III — Flagstone ("Troublemakers in Flagstone", görev 3; speedrun hedefi 7 dk)**
- Rocky Dağları'nın arasında küçük bir kasaba. Yükleme metninde "dükkâncılar, çiftçiler, demirciler, barmenler günlük işlerine bakıyor" denir. Demiryolu kasabanın içinden inşa ediliyor.
- **Merkez cadde civil zone.** Cooper ve Hector burada gizlenmeden dolaşabilir, kırmızı noktalı haydutun yanından bile geçebilir.
- **Yasak alt bölgeler:** (1) boğalı **ahır ve ağıl** (hedef Jarvis boğaya biniyor, çatıdan atılan bozuk parayla boğa kızdırılıp "kaza" yaptırılıyor), (2) **genelev ve arka bahçesi** (çalılar, kuyu), (3) **demiryolu kenarındaki inşaat alanı** (raylar boyunca çalılar, tahta taşıyan işçi), (4) **kilise** (sarmaşıklı duvardan erişiliyor).
- **Dikeylik:** iskele merdiveni → park hâlindeki arabanın üstü → üst kat balkonu → hedefin odası. Köşe binada alt kattan girilip üst kat kapısından çıkılıyor. Çatılar atış ve gözlem noktası.
- **Ders:** Kasaba küçük ama **4 hedef 4 ayrı mikro-bölgede** ve bunlar herhangi bir sırayla yapılabiliyor. Her mikro-bölgenin kendine ait bir "kaza" aracı var (boğa, zehirli fıçı...).

**Desperados III — Baton Rouge ("One Hell of a Night", görev 8; speedrun 22 dk)**
- "Mississippi'ye bakan bir yarın (bluff) üstünde" bir kasaba. Aşağıda buharlı gemilerin yanaştığı liman var.
- **Yapı:** karakterlerin dağınık uyandığı başlangıç noktaları (kule tepesi, bank) → ana caddeye çıkan patika → **ana kavşak** (çok sayıda düşman, örtüşen koniler, kaza olarak ateşlenebilen top) → **darağacı meydanı** (Kate'in kılığı burada) → **banka** (ön girişi ağır korunuyor, arka avlusu alternatif) → **hayvan ağılı** (tavuklar düşmanı uyarır) → **rıhtım** (iki kişilik Long Coat devriyesi) → kaçış teknesi.
- **Kasıtlı kapatılmış geçitler** ("blocked passages") oyuncuyu ağıla yönlendiriyor.
- **Dikeylik:** darağacındaki halat ile çatılara çıkılıyor. **İnşaat hâlindeki bina** banka arkasına ikinci bir yol veriyor ve itilip düşmanın üstüne devrilebilen bir duvar içeriyor.
- **Zemin oynanışı:** çamurda ayak izi kalıyor (düşmanı çekmek için kullanılabilir). Rehber "iz bırakmak istemiyorsan çimen veya tahta üzerinde yürü" diyor. Yani **zemin malzemesi oynanış bilgisi taşıyor**.

**Desperados III — New Orleans ("Back Alley Jazz", görev 10; "Dirt and Blood", görev 12 aynı haritanın tekrar kullanımı)**
- **Başlangıç kamusal alan.** Kalabalık sokaklar, pazar tezgâhları, afyon kahvesi var. Üç şüpheli **üç ayrı korunaklı alt bölgede** duruyor: Cafe Chez Manu (3 girişli yasak alan), Red Lantern genelevi (balkonla çevrili iç avlu, avluyu gözleyen Long Coat) ve Pier 9 (2 girişli iskele).
- **Kulak misafiri noktaları:** bir kısmı serbest alanda, bir kısmı kılık gerektiren alanda.
- **İkinci yarı:** arka sokaklar açılıyor (dar sokaklar, çatılarda keskin nişancılar, köpekler, merdivenle çıkılan çatı rotası, sönebilir **yağ lambalarıyla** dolu depo avlusu).
- **"Dirt and Blood"** aynı haritaya **barikatlar** koyuyor, pazar yerini ve genelev çatısını yeni rota olarak kullanıyor. Ders: **bir harita barikat, saat ve ışık değişikliğiyle ikinci kez kullanılabilir.**

**Desperados III — Higgins' Estate ("Until Death Do Us Part", görev 4; düğün)**
- Kate malikâne bahçesinde serbest dolaşır, **yalnızca malikâne içi yasak**.
- **Alanlar:** sandalye sıralı **düğün alanı** (sıralar arasında devriye), sunak, ahır, köpekli devriyenin dolaştığı **merkez meydan**, balkonlar, üst üste yığılı **sandık kulesi** (itilince kaza oluyor), iki yanda sarmaşıklı duvarlar.
- **Siviller** saldırıyı görürse alarm veriyor.

**Desperados III — Eagle Falls ("The Bridge at Eagle Falls", görev 6)**
- **Haritanın omurgası bir kanyon ve demiryolu köprüsü.** Köprünün üst kısmı geçiş, alt kısmındaki iskele ise sabotaj noktası.
- **Çevre alanlar:** taş ocağı, atış poligonu (dinamit iki farklı yerden alınabiliyor), çadırlı kamp, tren istasyonu, kereste fabrikası, odun deposu, kesim alanı, keskin nişancı kuleleri, itilebilir maden vagonu.
- **Ders:** Her alt bölgenin **işlevsel bir kimliği** var (iş yeri gibi okunuyor) ve aynı hedefe birden fazla bölgeden gidilebiliyor.

**Desperados III — Casa DeVitt ("A Captain of Industry", görev 15)**
- **Deniz kenarında uçurum üstünde** bir hacienda.
- **İki ekip ayrı başlıyor:** kılıklı Cooper ve Kate ön kapıdan kamusal alana giriyor. Hector ve Isabelle ise **uçurum patikası ve mağaralar** üzerinden bahçenin altından geçiyor.
- **Alanlar:** labirent bahçe, ön bahçe (havai fişek), parti yapılan iç avlu, avluyu çevreleyen üst balkonlar, merdiven ve sarmaşıkla çıkılan çatı, gözcü kuleleri, itilebilir heykel.
- **Yasak alanlar** kırmızı çizgi ve kırmızı çemberle işaretli.

**Shadow Tactics — Osaka Kalesi (görev 1)**
- Başlangıç: risk içermeyen **kayalık tırmanış** → kancayla dala çıkış → evlerin çatısından atlama → bir köprü → top başındaki üç kişi.
- Takuma bir kulede sabit keskin nişancı. **Ders:** Haritanın ilk %10'u dikey hareketi öğreten "güvenli" bir koridor.

**Shadow Tactics — Nakasendo Yolu (görev 2)**
- Ana yol boyunca **çalılar**, kızdırılınca tekme atan **öküz**, itilebilen **kayalar**, kaza yaptırılabilen **arabalar**, **su** ("suya girme" rozeti var) ve bambu demeti sürükleyen siviller.
- **Ders:** Doğal yol ve kırsal arazi de bir "bölge" olabilir. Her şey bina olmak zorunda değil.

**Shadow Tactics — Imai Kasabası (görev 3)**
- **Karlı kasaba.** Ayak izi bırakılıyor ve muhafızlar izi takip ediyor.
- **Yapı:** avlular, **çatılar arası gerili halatlar** (Yuki halattan geçiyor), döngüde dolaşan kırmızı bir yük arabası (araba içinde gizlenme), **kuzey kapısı (kolay) ve güney kapısı (zor)** olmak üzere iki ana rota.
- Wiki, bu haritada kameranın bazı yönlere çevrilemediğini not eder. Yani **kamera açısı level tasarımının parçası**.

**Shadow Tactics — Hida Köyü (görev 6, gece)**
- Mangallar (söndürülemez), elde taşınan meşaleler ve ayaklı meşaleler (söndürülebilir, muhafız gelip tekrar yakar) ile dolu bir gece kampı.
- **Halk düşmanca değil** (bir istisna hariç). Ayrıca **tavuklar** var.

**Shadow Tactics — Matsuyama (görev 11, gece şehri)**
- **Başlangıç çatıda.** İki rota var: biri kılığa, diğeri sürekli izlenen 5 kişilik devriyeli bir caddeye çıkıyor.
- **Alanlar:** sivillerle tıklım tıklım küçük avlu, hamam (ısıtılmış su ile kaza yaptırılabiliyor), masör, kanallar ve su, sarmaşıklar, söndürülebilir ışıklar.

**Shadow Tactics — Kanazawa (görev 8)**
- Kuşatma altında bir kale.
- **İki ordunun cephe hattı** karşılıklı ateş eden "öldürme koridorları" oluşturuyor. Ekip haritanın **iki ayrı ucunda** başlıyor.

### 1.3 Ölçüler ve oranlar
- **[Kaynak]** Harita ölçüsü yayımlanmadı. İncelemeler D3'te "her şeyin büyüdüğünü (haritalar, düşman sayıları, menziller)" söyler. GamesRadar New Orleans'ı "yayılmış (sprawling)" bir harita olarak anlatır.
- **[Gözlem / kaba tahmin]** Rehber haritalarında bina ve karakter oranlarından bakınca, küçük D3 haritaları (Flagstone) ≈ 150–200 m kenarlı, büyükleri (Baton Rouge, New Orleans, Casa DeVitt) ≈ 250–400 m kenarlı görünüyor. Speedrun hedefleri (7 dk ve 22 dk) bu farkı doğrular.
- **[Öneri]** Galata demo bölümü için:
  - **Oynanabilir alan:** 140 × 120 m.
  - **Çerçeve halkası:** oynanamaz, en az 40–80 m. Arkasında 2D/3D uzak plan.
  - **Arazi kullanımı (kara kısmı):** bina tabanı %25–32 · sokak ve merdiven %15–20 · açık alan (rıhtım önü, meydan, avlu, hazire, kule düzlüğü) %35–45 · bitki, moloz ve sınır %5–10.
  - **Bölge sayısı:** 5 ana bölge + 3–4 ara alan.
  - **Bölge girişleri:** her yasak bölgeye 2–3 giriş (biri ana kapı, biri arka veya yan, biri dikey: çatı, merdiven, sarmaşık veya lağım).
  - **Rota sayısı:** her ana hedefe en az 3 farklı yaklaşım (zemin, çatı, su veya lağım).

### 1.4 Küme ayrımı, sokak genişliği, darboğazlar
- **[Gözlem]** D3'te kümeler arasında genelde şunlar var: bir avlu, çit veya alçak duvar, ağaçlık veya çalı şeridi, ray hattı ya da su. **Bina-bina bitişik sıra yalnızca ana cadde cephesinde.**
- **[Öneri]**
  - Kümeler 3–6 binadan oluşsun. Kümeler arası boşluk **8–15 m** olsun (avlu, bahçe, arsa, ara sokak). Ana caddede binaları **en fazla 4–5 bina** bitişik sırala, sonra mutlaka bir kopukluk bırak (arsa, yıkık bina, ağaç, çeşme).
  - **Sokak hiyerarşisi:**

    | Tip | Genişlik | Kullanım |
    |---|---|---|
    | Rıhtım önü | 18–25 m | Yükleme alanı, tramvay ve araba yolu |
    | Ana cadde | 10–14 m | Tramvay rayı ve kaldırım dahil |
    | Mahalle sokağı | 5–7 m | |
    | Çıkmaz ve geçit | 2–3 m | |
    | Merdivenli sokak | 3–6 m | Sahanlık her 8–12 basamakta |
  - **Darboğaz:** her bölge geçişinde 1 darboğaz (kapı, dar geçit, köprü, merdiven başı), genişliği 2–4 m. Darboğazın iki yanında **gizlenme yeri** bulunsun (çalı, fıçı, araba).
  - **Görüş hattı kırıcıları:** her 15–20 m'de bir dik görüş kesici (duvar, sandık yığını, ağaç, araba). Aksi hâlde uzun cadde tek bir koniyle "ölü" kalır.

### 1.5 Dikeylik
- **[Kaynak/Gözlem]** D3 ve ST'de dikeylik araçları şunlar: çatılar, balkonlar, iskeleler (scaffolding), merdivenler, sarmaşıklı duvarlar, sarkan halatlar, çatı-çatı halatları (ST Imai), kanca halkaları ve dallar (ST), gözcü kuleleri, uçurum patikaları, mağaralar.
- **[Gözlem]** Dikey katman haritanın %20–30'unu bir "üst ağ" olarak kaplıyor. Çatılar birbirine **en fazla 2–4 m** aralıkla atlanabiliyor. Her 1–2 kümede bir çıkış noktası (merdiven veya sarmaşık) var.
- **[Öneri]** Kot farkları:
  - Rıhtım ±0 m.
  - Meydan ve karakol +1,5–3 m (istinat duvarı ve rampa).
  - Yamaç evleri +4–12 m (teraslar).
  - Kule düzlüğü +15–20 m.
  - Her terası **2–4 m istinat duvarı** ile ayır. Duvarlarda sarmaşık veya merdiven (her 25–35 m'de bir) bulunsun.

### 1.6 Yüksek izometrik kameradan okunabilirlik
- **[Kaynak]** ST: "Seviyeler, görsellik ile okunabilirliği dengelemek için birçok kez yinelendi. Her şeyin görüş hattına dayandığı bir oyunda **örtü gibi görünen şeyin gerçekten örtü olduğundan** emin olmalısın."
- **[Kaynak]** Shadow Gambit sanat ekibi, D3'ün "fazla gürültülü" olduğunu kabul ediyor: "Çok sayıda küçük, granüler detay ekranları kalabalıklaştırdı. Oyuncular birkaç bakışta ne olduğunu göremez oldu." Çözümleri: "büyük şekillerin ve renklerin konuşmasına izin vermek". Ayrıca ışığı bilerek düşürülmüş duvarlar ("targeted destruction") ile kameraya açı açmak.
- **[Kaynak]** ST görüş konisi kuralları: keskin kenar, gradyan yok. Koni zeminde kontrastı kaybetmesin diye taranmış (desenli) bölge kullanılıyor.
- **[Öneri]**
  - Zemin değer (value) aralığı orta tonlarda kalsın (%35–65). Karakterler ve etkileşimli nesneler zeminden **en az %20 değer farkıyla** ayrışsın.
  - Kamera tarafındaki (ön) bina sırası **arka sıradan 1 kat daha alçak** olsun. Ön sırada 3 kattan yüksek bina koyma.
  - Yüksek nesneler (servi, kule, direk) kameranın 'arka' yarısında dursun. Önde kalanlar ince olsun ki gizlediği alan küçük kalsın.

### 1.7 Haritayı çerçeveleme: "Havada yüzen ada" olmasın
- **[Gözlem]**
  - Eagle Falls bir **kanyon ve şelale** içinde.
  - Baton Rouge **nehre bakan bir yarın** üstünde, arkada Mississippi.
  - Casa DeVitt **deniz kenarındaki uçurumda**.
  - New Orleans'ın kenarı **iskeleler ve gemiler**.
  - ST Osaka **kayalıkla** başlıyor.
  - Sınırlar her zaman diegetik: uçurum, su, barikat, kilitli kapı, ray, çit. "Blocked passages" bile görsel olarak barikat.
- **[Öneri – Galata için]**
  - **Güney:** Haliç ve Boğaz suyu, ufka kadar uzanan su düzlemi. Demirli gemiler, mavnalar ve kayıklar.
  - **Karşı kıyı (400–1.500 m):** Eminönü siluetinde Yeni Cami ve Süleymaniye. Düşük poligonlu, sise boğulmuş, sabit ışıklı mesh veya kart.
  - **Kuzey:** kule düzlüğünün ötesine **Pera yamacı**. 30–60 m'lik oynanamaz çatı denizi (düşük detay, aynı çatı palet ailesi) ve sisle yükselen tepe.
  - **Doğu ve batı:** rıhtımın devamı (Tophane ve Azapkapı yönü), barikat, gümrük çiti, demirli işgal savaş gemileri.
  - **Kamera:** sınır dışını görmeyecek şekilde **kamera sınır kutusu** + yükseklik sisi (height fog). Ufuk çizgisi asla boş gökyüzü veya boşluk olmasın.

**Kaynaklar (Bölüm 1):**
- https://www.gamedeveloper.com/design/designing-the-real-time-stealth-and-combat-of-i-desperados-iii-i-
- https://www.gamedeveloper.com/design/game-design-deep-dive-dynamic-detection-in-i-shadow-tactics-i-
- https://www.shadowgambit.com/how-shadow-gambit-will-make-you-feel-smart-dev-diary-4/
- https://www.shadowgambit.com/why-shadow-gambit-the-cursed-crew-looks-so-different-from-desperados-iii-dev-diary-3/
- https://www.siliconera.com/shadow-tactics-developers-talk-bringing-isometric-stealth-ancient-japan/
- https://desperados.fandom.com/wiki/Desperados_III (görev listesi) · https://desperados.fandom.com/wiki/Troublemakers_in_Flagstone · https://desperados.fandom.com/wiki/One_Hell_of_a_Night · https://desperados.fandom.com/wiki/Back_Alley_Jazz · https://desperados.fandom.com/wiki/A_Captain_of_Industry
- https://www.gamepressure.com/desperados-iii/mission-3-map-badges/z1d067 · https://www.gamepressure.com/desperados-iii/kill-wild-marge/z3d069
- https://www.gamepressure.com/desperados-iii/mission-4-map-badges/zfe316 · https://www.gamepressure.com/desperados-iii/mission-6-map-badges/z2e328
- https://www.gamepressure.com/desperados-iii/mission-8-map-badges/zbe330 · https://www.gamepressure.com/desperados-iii/get-a-disguise-and-find-mccoy/zde332
- https://www.gamepressure.com/desperados-iii/mission-10-map-badges/zfe334 · https://www.gamepressure.com/desperados-iii/check-3-suspects/z1e336
- https://www.gamepressure.com/desperados-iii/mission-12-map-badges/z3e338 · https://www.gamepressure.com/desperados-iii/mission-15-map-badges/z0e344
- https://shadow-tactics.fandom.com/wiki/Missions (Osaka, Nakasendo, Imai, Hida, Kanazawa, Matsuyama sayfaları)
- https://www.gamesradar.com/new-orleans-is-the-perfect-stealth-playground-in-desperados-3
- https://www.pcgamer.com/desperados-3-review

---

## 2. Bina çeşitliliği

### 2.1 Ne yapıyorlar?
- **[Kaynak]** PC Gamer'ın D3 eleştirisi: "Haritaların hiçbiri göz alıcı değil. Çok fazla çamur, kum ve derme çatma bina var. **Birçok haritanın kendine özgü görsel kimliği yok**, özellikle her şeyin ifadeli ve atmosferik olduğu Shadow Tactics'e kıyasla." Bu, bizim aldığımız eleştirinin aynısı. D3 bile burada eleştiri aldı.
- **[Kaynak]** Shadow Gambit (Mimimi'nin son oyunu): asset bütçesi yüzünden çok sayıda asset tekrar kullanıldı, ama her adaya **tek bir çekirdek konsept** verildi (dev bir sarmaşık, dev bir Engizisyon kalesi). Engizisyon mimarisi her adada **aynı renk kodunu (kırmızı-beyaz) ve aynı sembolü** taşıyor. Yani **renk, fraksiyon ve işlev bilgisi taşıyor**.
- **[Kaynak]** ST incelemesi (GameGeeker): görev 3 ve 9'daki köyler **aynı asset setini** kullanıyor, ama **farklı mevsim ve ışıkla** tamamen başka yer gibi görünüyor.
- **[Kaynak]** ST postmortem: oyunun kalite referansı olan dikey kesit (Lord Yabu'nun sarayı) "her zaman olabildiğince cilalı" tutuldu. Ek 3–4 ay, görselleri ve "**her seviyenin canlılığını**" artırmaya harcandı.
- **[Gözlem]** D3'te her haritada 2–4 "kahraman bina" var (Flagstone: saloon, genelev, kilise, inşaat hâlindeki bina; Baton Rouge: banka, darağacı, kule; New Orleans: Cafe Chez Manu, Red Lantern, Pier 9). Geri kalan kasaba dokusu 4–6 modüler arketipten üretilmiş. Kahraman binalar **hem silüet hem renk** olarak ayrışıyor ve oynanış hedefi taşıyor.

### 2.2 Galata 1920 için bina arketipleri [Öneri]

| # | Arketip | Taban | Kat | Duvar paleti (en az 3 varyant) | Çatı | Ayırt edici parça |
|---|---|---|---|---|---|---|
| A | Ahşap Osmanlı evi | 6×8 – 8×10 m | 2–3 | Soluk aşı boyası (oksit kırmızısı), pas sarısı, soluk yeşil, boyasız gri ahşap | Kırmızı alaturka veya Marsilya kiremidi, kırma çatı, 0,6–1 m saçak | **Cumba**, kafes, sundurma |
| B | Kâgir sıra ev / Levanten apartman | 7×12 – 10×14 m | 3–4 | Krem, açık oker, gül kurusu, gri sıva; kırmızı tuğla | Daha basık kiremit veya çinko; korniş | Dökme demir balkon, yeşil veya kahve panjur |
| C | Han (avlulu) | 20×20 – 30×25 m, **O veya U plan** | 2 | Kesme taş + tuğla hatıl | Kurşun kubbecikler veya kiremit | İç avlu, revak, çeşme |
| D | Depo / ambar | 12×20 – 15×30 m | 1–2 | Taş, tuğla, kurum lekesi | Oluklu çinko, gri-mavi, paslı | Büyük kapı, vinç makarası, çok dilli tabela |
| E | Dükkân sırası | 4×6 modül × 3–6 | 1 (+ asma kat) | Ahşap kepenk, boyalı tabela | Tek eğim, kısa | **Tente**, tezgâh, sergi |
| F | Kahvehane (kahraman) | 8×12 m + 6×8 m çardak | 1–2 | Ahşap, beyaz badana | Geniş saçaklı kiremit | Asma çardak, iskemleler, nargile |
| G | Karakol (kahraman) | 18×22 m, avlulu | 2 | Simetrik kâgir, sarı-oker sıva, beyaz söve | Kırma kiremit | Bayrak, nöbet kulübesi, avlu duvarı 2,5 m |
| H | Liman İdaresi (kahraman) | 20×25 m | 2–3 | Neoklasik/Levanten taş, krem ve gri | Gri çinko veya kiremit, saat veya bayrak direği | Rıhtıma bakan saçaklı giriş |
| I | Galata Kulesi (anıt) | Ø ≈ 9 m | — | Taş | **1920'de külah yok:** 1875 fırtınasında yıkıldı. Üstte iki küçük çokgen ahşap katçık ve **uzun bayrak direği** var (yangın gözetleme). Külah 1965–67'de yeniden yapıldı. | Yangın işaret sepetleri ve fenerleri |

**Kurallar:**
- **Bölge başına arketip sayısı:** 4–6 arketip + 1–2 kahraman bina. Tüm haritada **en az 7 farklı silüet** olsun.
- **Renk dağılımı:** Bir kümede aynı duvar renginden **en fazla 2 bina yan yana** dursun. Aynı arketipte 3+ duvar rengi ve 2+ çatı rengi varyantı bulunsun.
- **Ayak izi (footprint):** dikdörtgenlerin en az %40'ı L, T, U veya avlulu olsun. Birbirine bitişik binalarda **cephe derinliği ±0,5–1,5 m** kayık olsun, saçak kotları farklı olsun.
- **Yükseklik ritmi:** komşu binalar arasında 0,5–1 katlık fark. Arka arkaya 3 bina aynı yükseklikte olmasın.
- **Cephe "aksesuar" bütçesi (bina başına 2–4 parça):** cumba, balkon, tente, sundurma, tabela, çiçek saksısı, çamaşır ipi, baca, merdiven, kepenk. Aynı kombinasyonu iki komşu binada kullanma.
- **Fraksiyon renk kodu:** İşgal kuvvetleriyle ilgili binalara (karakol, liman idaresi, gümrük) ortak bir aksan ver: belirli bir panjur rengi, bayrak, beyaz söve. Oyuncu "düşman alanı"nı renkle okusun (Shadow Gambit'teki kırmızı-beyaz Engizisyon dili gibi).

### 2.3 Çatılar: yukarıdan okunuş
İzometrik kamerada **ekranın %30–45'i çatı**. Eleştirilen "aynı çatı" sorunu buradan geliyor.
- **[Öneri]** Çatı palet aileleri (Galata 1920):
  1. Yeni kiremit: turuncu-kırmızı.
  2. Eski kiremit: kahverengimsi kırmızı, yosun ve kurum lekeli.
  3. Çok eski, solmuş kiremit: pembemsi-gri.
  4. Çinko veya kurşun: mavi-gri.
  5. Katranlı tahta veya muşamba (depo ekleri, barakalar): koyu.

  Bir kümede en az 3 aile kullan, tek bir aile toplam çatı alanının **%40'ını geçmesin**.
- **Çatı biçimi:** kırma (hip), beşik, tek eğim, düz teras (kâgir binalarda), kubbecik (han). En az 3 tür kullan.
- **Kir ve yaşanmışlık maskeleri:** saçak diplerinde koyulaşma, kuzey yüzlerde yosun, baca çevresinde kurum, kırık veya eksik kiremit yamaları, üstüne konmuş tahta yamalar, çatıda kurutulan çamaşır ve halı, güvercinlik. Her çatıda en az 1 "hikâye parçası" olsun.
- **Çatı detayları:** baca (her binada 1–3), kiremit mahya çizgisi, dere (vadi) çizgileri, çatı penceresi. Bunlar çatıyı yukarıdan "çizgi film düz yüzey" olmaktan kurtarır.

### 2.4 Modüler kit ve kahraman bina dengesi [Öneri]
- **Kit:** duvar modülü 2 m veya 3 m grid (kat yüksekliği 3–3,5 m); köşe, saçak, korniş, pencere ve kapı tipleri (her biri 3–4 varyant); 3 cumba tipi; 2 balkon tipi.
- **Renk varyasyonunu malzeme kopyasıyla değil**, shader parametresiyle (MaterialPropertyBlock veya vertex color) yap: duvar tonu, çatı tonu, kir miktarı. Böylece draw call artmaz.
- **[Kaynak]** ST, konsol performansı için modelleri "**kabaca bir ekran büyüklüğündeki parçalara**" batch'ledi ve sahne hiyerarşisini düzleştirdi. Bizim için anlamı: kümeleri statik batch ve combine et.

### 2.5 Çatı kesme ve içeriyi görme
- **[Kaynak]** Shadow Gambit: "Kameranın görmesini istediğimiz şeyi kapatan sağlam bir duvarı kırarak kameraya engelsiz açı veriyoruz." Kamera tarafındaki duvarlar **bilerek yıkık veya alçak** tasarlanıyor.
- **[Gözlem]** D3 ve ST'de binaların çoğu girilemez. Girilebilir binaların kapıları vurgulama tuşuyla (H) gösteriliyor. Girilen iç mekânlarda (Flagstone genelev üst katı, Baton Rouge bankası) üst kat ve çatı kaldırılarak oda gösteriliyor. Örtülen karakterler siluet ve ana hat olarak çiziliyor.
- **[Öneri]**
  1. Binaları üç sınıfa ayır: **kapalı blok** (çoğunluk, %70–80), **geçiş binası** (bir kapıdan girip diğerinden çıkılan, %10–20), **açık iç mekân** (kahraman binalar, %5–10).
  2. Açık iç mekânda oyuncu karakteri girince: çatı ve üst kat **0,25 s dither-fade ile** kaybolsun, kesit kenarına koyu bir "kesik" şeridi çizilsin.
  3. Karakter veya düşman bir binanın arkasında kalırsa: stencil tabanlı **renkli siluet** göster (oyuncu: kendi rengi, düşman: kırmızı).
  4. Kamera ile karakter arasındaki ağaç tepeleri ve tenteler %30 opaklığa düşsün.

**Kaynaklar (Bölüm 2):**
- https://www.pcgamer.com/desperados-3-review
- https://www.shadowgambit.com/why-shadow-gambit-the-cursed-crew-looks-so-different-from-desperados-iii-dev-diary-3/
- https://www.shadowgambit.com/how-shadow-gambit-will-make-you-feel-smart-dev-diary-4/
- https://gamegeeker.com/games/shadow-tactics-blades-of-the-shogun/review?market=US
- https://www.gamedeveloper.com/business/postmortem-mimimi-s-i-shadow-tactics-blades-of-the-shogun-i-
- https://www.gamepressure.com/desperados-iii/exploration-and-sneaking/zdd045 (vurgulama: girişler, saklanma yerleri)
- https://en.wikipedia.org/wiki/Galata_Tower · https://www.haberturk.com/galata-kulesi-buyuk-askiyla-sonsuza-kadar-2771297 (1875–1967 külahsız dönem)

---

## 3. Zemin ve yol gerçekçiliği

### 3.1 Referans oyunlardaki işlevsel zemin
- **[Kaynak]** D3 Baton Rouge'da **çamur ayak izi** bırakıyor, **çimen ve tahta** bırakmıyor. Görev 11'de de çamur izleri Long Coat'u çekiyor. ST'de **kar** izleri muhafızları takip ettiriyor (Imai, gece ve kar birlikte olan görev 12 Myogi). Yani zemin malzemesi **oyuncuya kural bildiriyor**.
- **[Kaynak]** ST'de "noktalı" koni bölgesi = çalı ve uzun ot. Bitki örtüsü sert örtü sayılıyor ve bu yüzden **net sınırlı yamalar** hâlinde yerleştiriliyor.
- **[Gözlem]** D3'te kasabalar çamur, toprak ve tahta kaldırımdan oluşuyor. Varlıklı alanlar (Casa DeVitt) taş döşeme ve budanmış bahçeyle ayrışıyor. **Zemin, mahallenin zenginliğini ve işlevini** anlatıyor.

### 3.2 Galata 1920 için malzeme haritası [Öneri]

| Bölge | Ana malzeme | İkincil | Geçiş ve aşınma |
|---|---|---|---|
| Rıhtım apronu | Büyük kesme taş plaka veya granit parke (1890'larda inşa edilmiş modern rıhtım) | Rıhtım kenarında 30–40 cm granit bordür, demir babalar | Yük taşıma izleri, ıslak koyulaşma (kenardan 2–3 m), kömür tozu, saman, halat |
| İskele / ahşap iskele | Kalas (0,25–0,3 m genişlik), aralıklı | Paslı çivi, katran | Aşınmış orta şerit, kuş pisliği |
| Ana cadde | Granit parke taşı (küçük düzgün küp) | Tramvay rayları (Karaköy'de elektrikli tramvay 1914'ten beri), 15–20 cm bordürlü kaldırım | Tekerlek izi, at gübresi, rayların dibinde toz birikintisi |
| Mahalle sokağı ve yokuş | **Arnavut kaldırımı** (iri, yuvarlak, düzensiz) | **Ortadan su oluğu** (Osmanlı sokağında yaygın), kenarlarda toprak | Ortası parlak ve aşınmış, kenarları yosunlu ve otlu |
| Merdivenli sokak | Taş basamak (yükseklik 15–18 cm, derinlik 30–40 cm), sahanlık | Yanlarda istinat duvarı | Basamak burunlarında aşınma, köşelerde ot ve çöp |
| Meydan / pazar | Karışık: parke + sıkıştırılmış toprak + çeşme çevresi taş | Tezgâh altlarında saman | Çeşme önünde ıslaklık ve su birikintisi |
| Avlular | Sıkıştırılmış toprak, bazı yerlerde çakıl | Ağaç dibinde yaprak | |
| Hazire (mezarlık) | Ot, toprak, iğne yaprak (servi) | Taş patika (0,8–1,2 m) | Mezar taşlarının dibinde koyu nem halkası |
| Kule düzlüğü | Parke + toprak karışık | | |

### 3.3 Gerçekçilik araçları [Öneri]
- **Aşınma yolları:** kapılar arasındaki, kapıdan çeşmeye ve iskeleden ambara uzanan **gerçek yürüyüş hatlarında** daha açık ve parlak (pürüzsüz) şeritler olsun. Kenarlarda koyu ve kirli bant bulunsun. Vertex-paint veya splat-mask ile 1–2 m genişlikte uygula.
- **Islaklık ve su birikintisi:** çukur noktalarda, oluklarda, çeşme önünde ve rıhtım kenarında. Gündüz haritasında en az **5–10 birikinti** olsun (yağmurda 3 katı). Birikintiler pürüzsüz ve yansıtıcı olsun.
- **Decal yoğunluğu:** her 10 × 10 m'lik zeminde **3–6 decal** (leke, yağ, saman, kâğıt, gübre, kırık kiremit, kömür tozu). İş yerlerinin önünde 2 katı, meydan ortasında yarısı.
- **Bordür ve oluk:** her sokak kenarında **en az bir kot kırılması** olsun (bordür, oluk veya duvar dibi bandı). "Bina duvarı direkt yola gömülü" görüntüsü gerçekçiliği öldürür. Duvar dibinde 20–40 cm koyu kir ve ot şeridi bırak.
- **Bitki geçişi:** taş ile toprak arası sert çizgi olmasın. Derzlerde ot, duvar diplerinde ot kümeleri, istinat duvarında sarmaşık ve incir (Galata'nın klasik yabani incirleri) kullan.
- **Döşenme tekrarını kırma:**
  - Taban dokusunun üstüne 20–40 m ölçekli **makro varyasyon** (renk ve parlaklık gürültüsü) ekle.
  - Aynı malzemenin 2–3 varyantını maskeyle karıştır.
  - Taşlı zeminde UV'yi her parselde rastgele 90° döndür veya stochastic sampling kullan.
  - Tekrar periyodu kameranın tek kadrajında **en fazla 2–3 kez** görünsün.
- **Yol geometrisi:** yol kenarları cetvel gibi düz olmasın. Binaların cephe girinti-çıkıntıları yol kenarını kırsın. Yokuşlarda yol hafif kavisli aksın (eş yükselti çizgisini izler).

**Kaynaklar (Bölüm 3):**
- https://www.gamepressure.com/desperados-iii/get-a-disguise-and-find-mccoy/zde332 (çamur ve çimen/tahta)
- https://www.gamepressure.com/desperados-iii/mission-8-map-badges/zbe330 · https://www.gamepressure.com/desperados-iii/mission-11-map-badges/zfd074
- https://shadow-tactics.fandom.com/wiki/Mission_3_%E2%80%93_Imai_Town (kar izi)
- https://www.pcgamer.com/shadow-tactics-review (karda iz)
- https://www.gamedeveloper.com/design/game-design-deep-dive-dynamic-detection-in-i-shadow-tactics-i- (çalı ve ot = noktalı koni)
- https://en.wikipedia.org/wiki/Karak%C3%B6y · https://levantineheritage.com/frank-han.html · https://openaccess.marmara.edu.tr/entities/publication/37fd31d8-8cbe-48d9-80dd-5d984e7e9fab (Galata rıhtımı, 1890'lar)
- https://en.wikipedia.org/wiki/Camondo_Stairs

---

## 4. Işık ve renk

### 4.1 Referans oyunlarda ne var?
- **[Kaynak]** ST incelemesi (PC Gamer): "Değişen sanat ve temalar görev çeşitliliğini destekliyor." Lord Yabu'nun sarayı **koyu kırmızı ve turuncu** gün batımında, intikam temasını vurguluyor. Suganuma Köyü'nde ise **"yağmur hiç dinmiyor"**, gri ve kasvetli. → **Her haritanın bir ışık temasının olması, kimliğin yarısı.**
- **[Kaynak]** PC Gamer, D3 eleştirisinde ST'nin "ışığı ve sanatı çok ifadeli ve atmosfer yaratıcıydı" der. D3'ün haritalarında ise bu kimlik zayıf. **Gerçekçi (realistic-leaning) stil, monoton palete düşmeye eğilimli.**
- **[Kaynak]** ST'de gece: "Gece seviyeleri farklı koni ayarları kullanır. **Koniler daha küçük, koyu yeşil alan çok büyük, ama ışık her zaman açık yeşil alan yaratır.**" Hida'da düşmanlar karanlıkta zar zor görüyor ama **koninin ucunda bile ışıktaysan** görüyor. Mangallar söndürülemez, ayaklı meşaleler söndürülebilir (muhafız gelip tekrar yakar), elde taşınan meşaleler var.
- **[Kaynak]** D3 gece görevleri: gaz ve yağ lambaları söndürülebilir. Düşmanlar lambanın söndüğünü **her zaman fark eder** (yem olarak kullanılır). **Elinde lamba taşıyan devriyeler** var. Eleştirmen: "fenerler ve ateşler farklı derecelerde örtü sağlıyor". New Orleans "parlak ışıklar şehri, ama bu onu karanlık sokaklar ve gizli köşeler şehri de yapıyor."
- **[Kaynak]** Shadow Gambit: ekip farklı ışık senaryolarıyla atmosferi deneyerek kuruyor. Mimimi'nin ilkesi şu: "Grafik eskir, stil eskimez." Bu yüzden **realizmden bir adım stilize** tarafta duruyorlar.

### 4.2 Gündüz [Öneri – URP]
- **Güneş:** yükseklik 35–50°. Azimut, gölgeler kameraya göre **çapraz** düşecek şekilde olsun (kameradan sola-aşağı veya sağa-aşağı). Gölge doğrudan kameraya ya da kameradan uzağa düşerse binaların hacmi okunmaz.
- **Renk:** güneş hafif sıcak (≈ 5.200–5.600 K), gökyüzü ambiyansı soğuk mavi. Gölgeler **mavi-mor** tonda dolsun, siyah olmasın. Ambient modu "Gradient" (Sky: soğuk mavi, Equator: nötr, Ground: sıcak kahve sekme ışığı) veya baked GI + Light Probes.
- **Gölge değeri:** gölgedeki zemin, güneşli zeminin **parlaklığının %35–50'si** kadar olsun. Daha koyusu "öğlen çölü", daha açığı "bulutlu ve düz" görünür.
- **Gölge kalitesi:** Soft Shadows açık (High), shadow resolution 4096. Shadow distance kamera kadrajına göre dar tutulsun (≈ 60–120 m) ki texel yoğunluğu yüksek kalsın. 2–4 cascade, bias ile "peter-panning" olmayacak ayar. Çatı saçaklarının duvarda **net, keskin** gölge bandı bırakması gerçekçiliğin ana işareti.
- **Ortam örtmesi:** SSAO intensity 0,6–1,0, radius 0,3–0,5 m, direct lighting strength 0,2–0,3. Duvar dibi, saçak altı, sandık yığını aralarında temas gölgesi olsun. Ayrıca **asset'lere AO bake** et (SSAO tek başına yukarıdan zayıf kalır).
- **Atmosfer:** 150 m sonrası hafif mavi-gri sis ve yükseklik sisi. Uzak plan (karşı kıyı) kontrastı düşük olsun.
- **Post:** ACES veya Neutral tonemapping, hafif bloom (threshold yüksek), vignette %15–20, color grading'de gölgeleri mavi, ışıkları krem yap. Doygunluk nesnelerde orta, **karakterlerde ve etkileşimlilerde daha yüksek**.

### 4.3 Akşam (gün batımı / alacakaranlık)
Eleştiri: "akşam çok karanlık". Kuralımız şu: **akşam karanlık değil, renklidir.**
- Güneş 6–15° yükseklikte, 2.800–3.500 K turuncu. Uzun gölgeler olsun ama gölgeler **mor ve mavi gökyüzü ışığıyla dolsun**. Ambient yoğunluğu gündüzden **düşürülmesin**, sadece renk tonu değişsin.
- **Ortalama sahne parlaklığı gündüzün %60–75'i** kadar kalsın. Bunu exposure veya post-exposure ile telafi et.
- Pencerelerde emissive ışıklar (rastgele %30–50'si yanık), kahvehanede asılı lambalar, gemilerde fenerler bulunsun. Akşam sahnesi **ilk sıcak ışık havuzlarının** göründüğü andır.
- Lord Yabu örneğindeki gibi akşamı **bir duygu rengiyle** kodla (örneğin Galata'da işgalin ağırlığı için kızıl-bakır gökyüzü, sisli Haliç).

### 4.4 Gece
- **Ay ışığı:** soğuk mavi (≈ 7.000–9.000 K). Yoğunluk gündüz güneşinin %15–25'i, gölgeleri yumuşak ama mevcut olsun. **Ambiyans hiçbir zaman sıfır değil:** gölgedeki zemin değeri **%15–20**. Silüetler ve yol çizgileri seçilebilmeli.
- **Işık havuzları:** sokak gaz lambası 4–6 m yarıçap, kahvehane ve han kapısı 3–5 m, mangal ve ateş 5–8 m, elde fener 3–4 m. Sıcak ton (2.200–2.900 K). Havuzlar arasında **8–15 m karanlık aralık** bıraktığında gizlilik rotası oluşur.
- **Oynanış bağlantısı (ST/D3'ten):**
  - Gece koniler küçülür ve **ışıklı zeminde koni her zaman "tam görüş"** olur.
  - Bazı ışıklar söndürülebilir. Söndürme fark edilir ve muhafızı yaklaştırır (yem).
  - Bazı ışıklar söndürülemez (mangal).
  - Fener taşıyan devriye hareketli bir ışık havuzu yaratır.
  - Oyuncu ışık havuzlarını **haritada okuyabilmeli**: zeminde net, sıcak daire ve ışık sınırı belirgin olsun.
- **Okunabilirlik:** karakterlerin üzerinde hafif rim ışık olsun (kamera yönünden zayıf directional "fill"). Düşmanların fenerleri uzaktan görünür ışık noktası olsun. Pencereler ve gemi fenerleri şehri "yaşıyor" gösterir ve yön referansı verir.
- **Color grading:** gölgeler mavi-camgöbeği, orta tonlar hafif doygunluğu düşük, ışık havuzları turuncu. İki renk kontrastı (mavi ve turuncu) geceyi okunur kılar.

### 4.5 Yağmur, sis, kar
- **[Kaynak]** ST'de yağmur (Suganuma) gri ve kasvetli bir duygu tonu yaratır. Kar (Imai, Myogi) iz mekaniği getirir. D3'te çamur izi var.
- **[Öneri – Galata]**
  - **Sis (Haliç sabah sisi):** uzak planı gizler, düşman koni uzunluğunu %20–30 kısaltan bir mekanik olabilir.
  - **Yağmur:** zemin parlaklığı artar, birikintiler 3 katına çıkar, şemsiyeli ve tenteye sığınan siviller, çatı oluklarından su şeritleri. Ses koniye eşlik eden "duyma halkası" küçülebilir.
  - **Kar:** Ocak-Şubat 1920'de İstanbul karı makul. Arnavut kaldırımında iz mekaniği için kullanılabilir.

**Kaynaklar (Bölüm 4):**
- https://www.pcgamer.com/shadow-tactics-review
- https://www.pcgamer.com/desperados-3-review
- https://www.gamedeveloper.com/design/game-design-deep-dive-dynamic-detection-in-i-shadow-tactics-i-
- https://shadow-tactics.fandom.com/wiki/Mission_6_%E2%80%93_Hida_Village · https://shadow-tactics.fandom.com/wiki/Mission_11_%E2%80%93_Matsuyama_City
- https://geardiary.com/2023/01/16/desperados-iii-review/
- https://godisageek.com/reviews/desperados-iii-review/
- https://www.gamesradar.com/new-orleans-is-the-perfect-stealth-playground-in-desperados-3
- https://www.gamepressure.com/desperados-iii/mission-10-map-badges/zfe334 (sönebilir yağ lambaları)
- https://www.shadowgambit.com/why-shadow-gambit-the-cursed-crew-looks-so-different-from-desperados-iii-dev-diary-3/
- https://gameranx.com/features/id/115022/article/shadow-tactics-walkthrough-mission-12-myogi-pass/ (gece + kar)

---

## 5. Ortam hayatı ve siviller

### 5.1 Referans oyunlarda siviller
- **[Kaynak] Civil Zone (D3):** "Seviyenin belirli alanlarında, şüpheli davranmadığın sürece serbestçe dolaşabilirsin. Bu alanlarda NPC'lerin konuşmalarına **kulak misafiri olup** yeni oynanış seçenekleri öğrenebilirsin." (Abé)
  - Eylemler **düşmanca / şüpheli / nötr** olarak sınıflanır. Örnek: görülürken muhafızı çekmek şüphelidir, bıçakla nişan almak düşmancadır (kısa süre sonra alarm).
  - Yasak bölge girişleri yerde kırmızı çizgiyle işaretlidir.
  - Kılık (Kate) ve zihin kontrolü (Isabelle) hariç, düşman bölgesinde oyuncu hep "düşman" sayılır.
- **[Kaynak]** D3 sivilleri: haritada **beyaz nokta** (hayvanlar da). Vurgulamada siviller sarı, büyük hayvanlar yeşil görünür. Sadece etrafında çevre (perimeter) görünen siviller alarm verebilir. Alarmlı sivil kaçar. Saldırı görürlerse alarm verirler (Higgins, Baton Rouge, New Orleans).
- **[Kaynak]** ST sivilleri: işine odaklanmış ya da bir yere gidiyor. Kahramanı görünce muhafızları çağırır. Yakında muhafız yoksa **en yakın devriyeye koşup haber verir**. Tüm yem ve şaşırtmalar sivillere de işler. Hida'da halk düşmanca değil (görse de umursamaz).
- **[Gözlem] Sivil rutinleri (D3/ST):** bambu demeti veya sandık sürükleyen işçiler (ST Nakasendo, Imai, Kanazawa), tahta taşıyan inşaat işçisi (Flagstone), içki servisi yapan garson (Flagstone, zehirli fıçı kazası buna dayanıyor), bankta oturan (New Orleans'ta hedef Irving bankta oturuyor), masada sabit oturan (McGain), avluda gezinip duran, konuşan ikililer (kulak misafiri), afyon kahvesinde uyuşmuş müşteriler, pazar satıcıları, düğün misafirleri ve hizmetçiler, kılığı alınabilen saray kadını ve fahişe, hamamda masör (ST Matsuyama), köşesinde dinlenen sarhoş.
- **[Gözlem] Hayvanlar oynanışa bağlı:** boğa (Flagstone, kaza), at (tekme), **tavuk** (ürküp düşmanı uyarır: Baton Rouge ağılı, ST Hida), **bekçi köpeği** (kılıklı Kate'i koklayıp ele verir: Higgins, New Orleans), kedi (görüp peşinden giden muhafız), öküz (ST, taşla kızdırılıp tekme), tanuki (ST, Takuma'nın yem hayvanı), Isabelle'in kontrol ettiği hayvanlar. D3'te gizli koleksiyon olarak "altın tavuk" bile var.
- **[Kaynak]** ST postmortem: ek üretim süresi, görsellerin yanında "**her seviyenin canlılığını**" artırmaya harcandı. Yani canlılık bir öncelik olarak bütçelendi.

### 5.2 Galata 1920 sivil kadrosu [Öneri]

| Sivil | Rutin (döngü 30–120 s) | Yer | Gizlilik bağlantısı |
|---|---|---|---|
| Hamal (2–4) | Gemiden ambara çuval ve sandık taşır, mola verir, sırtındaki semerle oturur | Rıhtım–ambar hattı | Hareketli görüş engeli. Yük yığınının arkası saklanma yeri. Ceset görürse bağırır. |
| Mavnacı / kayıkçı (1–2) | İskelede halat sarar, kayığı yanaştırır | İskele | Kayık = kaçış ve taşıma etkileşimi |
| Simitçi / sakız satıcısı (1–2) | Tablasıyla yürür, durup "bağırır" | Meydan, rıhtım | Ses perdesi (bağırırken yakın sesleri maskeler) |
| Kahvehane müşterileri (4–6) | Tavla, iskambil, gazete, nargile. Oturanlar sabit, biri ara ara kalkar | Kahvehane çardağı | **Kulak misafiri noktası**, sabit gözler (civil zone) |
| Kahveci / çırak (1) | Tepsiyle masalar arası servis | Kahvehane | Flagstone'daki garson gibi zehir ve uyku ilacı "kaza" zinciri |
| Pazar esnafı (3–4) | Tezgâhta durur, müşteriyle pazarlık eder | Meydan | Tente ve tezgâh altı saklanma. Esnaf yasak eylem görürse alarm. |
| Saka (1) | Çeşmeden su doldurup yokuşa taşır | Çeşme–merdiven | Yavaş hareketli görüş, kılık alınabilir |
| Çamaşır asan kadın, balkonda oturan yaşlı (2–3) | Pencerede ve balkonda oturur | Yamaç evleri | **Yukarıdan bakan sivil göz** (çatı rotasını zorlar) |
| Mezarlık bekçisi / imam (1) | Hazire ile cami arası yürür | Hazire | Gece hazirede tek göz |
| Çocuklar (2) | Merdivende top ve çember oynar, koşar | Merdiven | Öngörülemez gibi görünen ama döngüsel rota |
| Levanten tüccar ve kâtipler (2) | Liman idaresine evrak taşır | Liman idaresi | Kılık hedefi |

**Sayılar (140 × 120 m harita):**
- Gündüz 12–20 sivil. Civil zone'da 25–40 m²'ye 1 sivil (pazar ve kahvehane), yasak bölgede 0–2.
- Akşam 8–12 sivil. Gece 2–5 sivil (sarhoş, bekçi, gece balıkçısı, tek tük yolcu).
- Sivil:düşman oranı gündüz yaklaşık 1:2, civil zone ağırlıklı görevde 1:1 veya daha yüksek.
- **Davranış çeşitliliği:** en az 6 farklı animasyon ailesi (yürü-taşı, otur-iç, konuş-el kol, sat-bağır, çalış-eğil, oyna-koş). Aynı rutini yan yana 2'den fazla sivil yapmasın.
- **Çiftler ve gruplar:** sivillerin %30–40'ı 2–3 kişilik gruplarda olsun (konuşan, pazarlık eden, tavla oynayan).

### 5.3 Hayvanlar [Öneri]
- **Martı:** rıhtım ve gemi direklerinde 6–12 adet. Yaklaşınca havalanır, D3 tavuğu gibi düşmanın dikkatini çekebilir.
- **Güvercin:** kule düzlüğü ve cami avlusunda 10–20 adet. Koşan karakterle havalanır.
- **Kedi:** 3–5 adet. Pencere önü, balık tezgâhı, merdiven. D3'teki gibi muhafızın dikkatini çeken bir yem olabilir.
- **Sokak köpeği:** 1–3 adet. 1910'daki Hayırsızada sürgününden sonra azalmışlardı, ama tek tük köpek tarihsel olarak savunulabilir. D3 bekçi köpeği gibi kılığı koklayıp havlayabilir.
- **At ve yük arabası:** rıhtımda 1–2. Arabanın içi saklanma yeri (Baton Rouge Doc Hook arabası gibi).
- **Eşek veya katır:** yokuş ve merdivenlerde yük taşır.

### 5.4 Ortam hareketi [Öneri]
- **Duman:** kahvehane ocağı, gemi bacaları (sürekli, rüzgâr yönünde eğik), ev bacaları (%20–30'u tütsün), kebapçı veya mangal.
- **Kumaş:** tenteler, çamaşır ipleri, bayraklar (İngiliz, Fransız, İtalyan işgal bayrakları ve Osmanlı bayrağı), kepenk perdeleri. Hepsi **aynı rüzgâr yönünde** hareket etsin (global wind vektörü).
- **Su:** rıhtımda dalga, iskele kazıklarına çarpan köpük, demirli gemilerin 0,1–0,3 m sallanması, kayıkların bobbing'i, çeşmeden akan su.
- **Bitki:** servi ve çınar tepeleri hafif salınım (vertex shader), otlar.
- **Işık:** fenerlerde titreşim (flicker yoğunluğu ±%5–10, abartısız), pencere ışıklarının akşam teker teker yanması.

### 5.5 Ses [Öneri]
- **Katmanlı yapı:**
  - **Taban:** liman uğultusu, dalga, rüzgâr.
  - **Bölge katmanı:** pazar uğultusu, kahvehane fincan ve zar sesi, ambar vinci ve zincir.
  - **Nokta kaynaklar:** satıcı bağırışı, hamalın "Destur!" uyarısı, vapur düdüğü, tramvay zili, martı, köpek, çocuk sesi.
  - **Zaman işaretleri:** akşam **ezan** (gündüzden akşama geçişin en güçlü işareti), gece bekçi sopası ve düdüğü, uzak gemi çanları.
- **Civil zone ve yasak bölge sınırında** müzik veya ambiyans hafif değişsin. D3 New Orleans'ta da şehirde müzik caz tonuna dönüyor.

**Kaynaklar (Bölüm 5):**
- https://www.gamedeveloper.com/design/designing-the-real-time-stealth-and-combat-of-i-desperados-iii-i-
- https://www.gamepressure.com/desperados-iii/exploration-and-sneaking/zdd045
- https://www.gamepressure.com/desperados-iii/mission-3-map-badges/z1d067 · https://www.gamepressure.com/desperados-iii/mission-4-map-badges/zfe316
- https://www.gamepressure.com/desperados-iii/mission-8-map-badges/zbe330 · https://www.gamepressure.com/desperados-iii/mission-10-map-badges/zfe334 · https://www.gamepressure.com/desperados-iii/mission-12-map-badges/z3e338
- https://shadow-tactics.fandom.com/wiki/Civilian · https://shadow-tactics.fandom.com/wiki/Mission_6_%E2%80%93_Hida_Village · https://shadow-tactics.fandom.com/wiki/Mission_2_%E2%80%93_Nakasendo_Road
- https://www.pcgamer.com/desperados-3-review (civil zone ve kulak misafiri)
- https://www.gamesradar.com/new-orleans-is-the-perfect-stealth-playground-in-desperados-3
- https://www.gamedeveloper.com/business/postmortem-mimimi-s-i-shadow-tactics-blades-of-the-shogun-i-
- https://www.gamepressure.com/e.asp?ID=916 (D3 incelemesi, müzik ve atmosfer)

---

## 6. Prop yoğunluğu ve çevresel anlatım

### 6.1 Referans oyunlar
- **[Kaynak]** ST: "İyi bir gizlilik seviyesi gerçek bir yer gibi hissettirmeli. Her engel ve fırsat senin için tasarlanmış gibi değil, **oyun dünyasında mantıklı olduğu için** orada olmalı." Ayrıca: "Örtü gibi görünen şey gerçekten örtü olmalı."
- **[Gözlem] D3'te her önemli prop bir oynanış işi görüyor:**
  - **Saklanma:** çalı, saman yığını, dolap, uzun ot, kuyu, araba içi.
  - **Kaza aracı:** sallanan tabela, sandık kulesi, itilebilir kaya, heykel ve duvar, top, maden vagonu, testere, buharlı gemi çarkı, boğa.
  - **Zehirlenebilir:** fıçı.
  - **Erişim:** iskele, merdiven, sarmaşık, halat.
  - **Mühimmat sandığı.**
  - **Söndürülebilir:** lamba.

  Vurgulama tuşu bunları "toplanabilir / saklanma / giriş / etkileşim" diye ayırır. PC Gamer'ın örneği: "O adamın kafasının üstünde gevşek bir tabela var." İpuçları çevre propuna bağlı.
- **[Gözlem]** Proplar **iş yerinin etrafında** kümeleniyor. Kereste fabrikasında kütük, kesim alanında odun, taş ocağında vagon ve dinamit kulübesi, düğünde sandalye sıraları, sunak ve hediye sandıkları, pazarda tezgâhlar var.

### 6.2 Kümelenme kuralları [Öneri]
- **%70 / %30 kuralı:** propların %70'i "faaliyet düğümlerinde" (kapı önü, dükkân cephesi, iskele başı, çeşme, tezgâh, ambar kapısı) toplansın. %30'u dağınık "yaşanmışlık" propu olsun (kırık sandık, kova, süpürge, çuval).
- **Boş zemin:** her açık alanın (meydan, rıhtım apronu, kule düzlüğü) **%40–60'ı boş** kalsın. Boşluk: (a) koni ve devriyelerin okunduğu sahne, (b) "nefes alma", (c) tehlikeli geçiş alanı demek. **Boşluk tasarım aracıdır, eksiklik değil.**
- **Küme bileşimi (her küme 5–12 parça):** 1 büyük ana nesne (araba, tezgâh, yük yığını) + 2–4 orta (fıçı, sandık, çuval) + 3–6 küçük (kova, halat, sepet, şişe). Ana nesnenin gizlilik işlevi olsun.
- **Örtü yükseklik dili (tutarlı olmalı):**

  | Örtü | Yükseklik | İşlev |
  |---|---|---|
  | Alçak | 0,8–1,1 m | Çömelince görünmez |
  | Tam | ≥ 1,8 m | Görüşü tamamen keser |
  | Arada (1,2–1,6 m) | | **Kullanma**, oyuncuyu kandırır |
- **Saklanma yerlerinin görsel dili:** saman, çuval yığını ve servi altı gibi saklanma yerleri tutarlı bir renk ve doku ailesinde olsun. Oyuncu bir kez öğrendiği "saklanılabilir" görünümü her yerde tanısın. Bunlar vurgulama tuşuyla kesinleşsin.
- **Kaza ve etkileşim propları:** bölge başına 1–3 tane olsun (vinç yükü, istif çuvallar, gevşek tente, fıçı rampası, top, kayık). Hepsi **dünyada mantıklı** konumlansın (vinç rıhtımda, fıçı kahvehane deposunda).

### 6.3 Galata için çevresel anlatım fikirleri [Öneri]
- **İşgal:** karakol önünde kum torbaları ve dikenli tel, çok dilli (Osmanlıca, Fransızca, İngilizce, Rumca, Ermenice) duyurular, duvara yapıştırılmış ve yırtılmış bildiriler, işgal kuvvetleri devriyesinin bıraktığı sigara izmaritleri ve konserve kutuları.
- **Liman ekonomisi:** ambar önünde markalı sandıklar (Marsilya, Trieste, Odessa), kömür yığını ve kömür tozu izi, tartı kantarı, hamal semerleri.
- **Gündelik hayat:** kahvehane önünde ters çevrilmiş iskemleler (sabah), tavla tahtası, kuş kafesi, pencereden sarkan halı, çeşme başında sıradaki testiler.
- **Hazire:** eğik ve kırık mezar taşları (fesli ve sarıklı başlıklar), servilerin dibinde iğne yaprak halkası, mezar taşı arasında kalmış bir mum veya çiçek (birinin yakın zamanda geldiğini anlatır).
- **Kule:** yangın gözcüsünün asılı işaret sepetleri, kule dibinde itfaiye tulumbası (tulumbacılar).

**Kaynaklar (Bölüm 6):**
- https://www.siliconera.com/shadow-tactics-developers-talk-bringing-isometric-stealth-ancient-japan/
- https://www.pcgamer.com/desperados-3-review
- https://www.gamepressure.com/desperados-iii/exploration-and-sneaking/zdd045
- https://www.gamepressure.com/desperados-iii/mission-6-map-badges/z2e328 · https://www.gamepressure.com/desperados-iii/mission-12-map-badges/z3e338 · https://www.gamepressure.com/desperados-iii/mission-15-map-badges/z0e344
- https://www.shadowgambit.com/why-shadow-gambit-the-cursed-crew-looks-so-different-from-desperados-iii-dev-diary-3/

---

## 7. Galata rıhtım haritası için Yap / Yapma kontrol listesi

### 7.1 Önerilen yerleşim (140 × 120 m, kamera kuzeye bakıyor; deniz altta, tepe üstte)

```
  KUZEY (kot +15..+20)   [ Pera yamacı çatı denizi – oynanamaz, sisli ]
  ┌──────────────────────────────────────────────────────────────────┐
  │  E: KULE DÜZLÜĞÜ  (Galata Kulesi – külahsız, bayrak direkli)     │
  │     açık meydan ~35×25 m · HAZİRE 25×18 m, 10–14 servi           │
  ├──────── istinat duvarı 3–4 m · sarmaşık · 2 merdiven ───────────┤
  │  D: YAMAÇ  (kot +4..+12)  ahşap cumbalı evler, teraslar,         │
  │     YÜKSEK KALDIRIM tipi geniş merdivenli sokak (5–6 m)          │
  │     + dar Kamondo tipi çift kollu merdiven (3 m)                 │
  ├──────────────────────────────────────────────────────────────────┤
  │  B: PAZAR MEYDANI 30×22 m      │  C: KARAKOL (avlulu, kot +1.5)  │
  │  çınar + çeşme + tezgâhlar     │  duvar 2,5 m, 2 kapı + lağım    │
  │  F: KAHVEHANE çardağı          │  yasak bölge                    │
  ├──── ana cadde 12 m (tramvay rayı) ─────────────────────────────┤
  │  A: RIHTIM apronu 20 m · LİMAN İDARESİ (kahraman) · ambarlar     │
  │     ahşap iskeleler · vinç · yük yığınları · yanaşmış vapur      │
  └──────────────────────────────────────────────────────────────────┘
  GÜNEY   [ Haliç/Boğaz suyu → demirli işgal gemileri → karşıda Eminönü
            silueti: Yeni Cami, Süleymaniye (sisli uzak plan) ]
```

**Bölge tipleri:**
- Gündüz **civil zone:** A'nın kamusal kısmı, B ve F.
- **Yasak:** C (karakol), H (liman idaresinin iç avlusu ve arka iskele), E'nin kule çevresi (yangın gözcüsü ve askerler).
- **Ara alanlar:** D'nin yamaç teraslarındaki küçük, kolay kurulumlar.

### 7.2 YAP ✔
1. **Alanı büyüt veya programı böl.** 76 × 70 m'ye 15 bina yerine 140 × 120 m'ye 18–26 bina koy. Bina tabanını karada **%25–32**'ye indir.
2. **Her bölgeye 1 kimlik ver:** iş (rıhtım: yük), toplum (meydan: pazar), otorite (karakol), konut (yamaç), hafıza (hazire ve kule). Kimlik zemine, proplara, renge ve sese yansısın.
3. **Kümeleri 8–15 m boşluklarla ayır.** Ana caddede en fazla 4–5 bitişik bina, sonra kopukluk.
4. **Meydanı en az 30 × 22 m yap** ve ortasına bir odak koy (çınar ve çeşme). Meydan alanının %50'si boş kalsın.
5. **Sokak hiyerarşisi kur:** rıhtım apronu 18–25 m → ana cadde 10–14 m → mahalle sokağı 5–7 m → geçit 2–3 m → merdiven 3–6 m.
6. **Her yasak bölgeye 2–3 giriş koy** (kapı + arka + dikey veya lağım). Girişleri yerde net bir işaretle (çizgi, eşik, renk) göster.
7. **Kotları kademelendir:** rıhtım 0 → meydan ve karakol +1,5–3 → yamaç +4–12 → kule düzlüğü +15–20 m. İstinat duvarlarında sarmaşık ve merdiven her 25–35 m'de bir olsun.
8. **Çatı ağı kur:** atlanabilir çatı aralıkları 2–4 m. Birkaç çatı arası halat veya kalas, çamaşır ipi direği (ST Imai halatları gibi).
9. **Binaları 6–8 arketipten üret, 3 kahraman bina ekle** (Liman İdaresi, Karakol, Kahvehane) + **külahsız Galata Kulesi** (1920 doğruluğu).
10. **Çatı paletini en az 3–5 aileye böl.** Tek renk toplam çatı alanının %40'ını geçmesin. Her çatıya kir, yosun, kurum ve yama ekle.
11. **Duvar renklerini dağıt:** aynı renkten en fazla 2 komşu bina. Fraksiyon binalarına ortak aksan (panjur rengi, bayrak, beyaz söve) ver.
12. **Zemini işlevle zonla:** rıhtımda taş plaka, ana caddede granit parke + tramvay rayı, yokuşta Arnavut kaldırımı + orta oluk, avluda toprak, iskelede kalas, hazirede ot ve toprak. Malzeme oyuncuya kural söylesin (örneğin çamur ve ıslak toprak iz bırakır, taş ve tahta bırakmaz).
13. **Aşınma yollarını gerçek yürüyüş hatlarına göre boya.** 10 × 10 m başına 3–6 decal koy, duvar diplerine 20–40 cm kir ve ot bandı ekle, en az 5–10 su birikintisi olsun.
14. **Gündüz ışığı:** güneş 35–50°, gölgeler çapraz, gölge değeri güneşli zeminin %35–50'si, mavi gölge dolgusu, SSAO + asset AO bake, saçak gölgeleri keskin.
15. **Akşam:** güneş 6–15°, turuncu. Sahne ortalaması gündüzün **%60–75'i**. İlk sıcak pencere ve fener ışıkları yansın. Ezan sesi geçişi işaretlesin.
16. **Gece:** mavi ay ışığı, gölgede en az %15–20 değer. Işık havuzları 3–8 m, aralarında 8–15 m karanlık. Bazı lambalar sönebilir (sönünce muhafız gelir), mangallar sönmez, fenerli devriye olsun.
17. **Haritayı çerçevele:** güneyde ufka kadar su + demirli gemiler + karşı kıyı silueti, kuzeyde Pera çatı denizi, yanlarda barikat, gümrük çiti, rıhtım devamı. Kamera sınır kutusu ve yükseklik sisi ekle.
18. **Sivil hayatı bütçele:** gündüz 12–20 sivil, en az 6 animasyon ailesi, %30–40'ı grup hâlinde. Kahvehanede kulak misafiri noktaları olsun. Hamal, kahveci ve saka rutinleri "kaza" zincirlerine bağlansın (Flagstone garsonu gibi).
19. **Hayvanları oynanışa bağla:** martı ve güvercin havalanır (uyarı), kedi yem olur, köpek kılığı koklar, at arabası saklanma yeri olur.
20. **Rüzgârı global yap:** duman, bayrak, tente, çamaşır ve servi aynı yönde hareket etsin.
21. **"Örtü gibi görünen örtüdür"** kuralını uygula: alçak örtü 0,8–1,1 m, tam örtü ≥ 1,8 m. Arada yükseklik kullanma.
22. **Ön sıra binalar alçak, arka sıra yüksek olsun.** Kamera tarafındaki duvarlar gerektiğinde yıkık veya alçak olsun. Örtülen karakterlere siluet çiz, açık iç mekânda çatıyı dither ile sök.
23. **Aynı haritayı ikinci kez kullan:** saat, hava ve barikat değiştirerek (D3 New Orleans → Dirt and Blood, ST köyleri farklı mevsim ve ışıkla).

### 7.3 YAPMA ✘
1. **Haritayı binayla doldurma.** Karada %35'in üstünde bina tabanı varsa boğucu olur. Her "boş" alanı doldurma isteğine direnç göster.
2. **Tek renk çatı, tek renk duvar kullanma.** Tek bir kiremit dokusu bütün haritaya yayılmasın.
3. **Sadece dikdörtgen kutu bina yapma.** Footprint'lerin en az %40'ı L, T, U veya avlulu olsun. Cephe hizası ve saçak kotu kaysın.
4. **Uzun, düz, kesintisiz cadde yapma.** 15–20 m'yi aşan açık görüş hattını kır.
5. **Yolları tek dokulu, kenarsız şerit yapma.** Bordür, oluk, duvar dibi bandı, aşınma ve decal olmadan yol "oyuncak halısı" görünür.
6. **Görünür tekrar bırakma.** Tek kadrajda aynı doku 3 kereden fazla tekrarlanmasın. Makro varyasyon şart.
7. **Akşamı karartarak "akşam" yapma.** Exposure'ı düşürme, rengi değiştir. Gece de saf siyah alan bırakma.
8. **Gölgeyi siyah yapma, doğrudan kameraya düşürme, aşırı yumuşatma.** Gölge rengini ambiyansla doldur.
9. **Işığı sadece dekor yapma.** Her ışık havuzu bir oynanış bilgisi olsun (görünürlük, söndürme, yem).
10. **Haritayı boşlukta yüzdürme.** Kenarda siyah boşluk, kesik zemin veya boş gökyüzü kesinlikle olmasın. Görünmez duvar değil, diegetik sınır kullan.
11. **Sivilleri dekor olarak koyma.** Her sivilin rutini, bir alanı (göz, ses, yem, kaza) ve tepkisi (alarm, koşup haber verme, umursamama) olsun.
12. **Yüksek frekanslı detayla ekranı gürültülendirme.** Mimimi bile D3 için "fazla gürültülü" dedi. Küçük propları kümelere topla, büyük şekil ve renk okunsun.
13. **Ön sırada yüksek bina ve geniş ağaç tepesi koyma.** Kameradan oyunu saklar.
14. **Belirsiz örtü kullanma.** 1,2–1,6 m arası "belki saklar" yükseklikler ve saklanma yeri olup olmadığı anlaşılmayan yığınlar oyuncuyu yanıltır.
15. **Tarihi yanlış ikon kullanma.** 1920'de Galata Kulesi'nde **külah yoktu**. Kule silüetini külahlı yapma.

### 7.4 Hızlı uygulama sırası (mevcut prosedürel üretici için) [Öneri]
1. Harita sınırını 140 × 120 m'ye genişlet, kot katmanlarını (0 / +2 / +4..12 / +18) ekle.
2. Bölge planını (A–F) ve sokak hiyerarşisini yerleştir. Bina parsellerini kümeler + 8–15 m boşluk kuralıyla üret.
3. Arketip tablosunu (2.2) üreticiye taşı. Duvar ve çatı rengini **komşu kısıtlı** rastgele seçimle ata (aynı renk 2 komşudan fazla olmasın).
4. Zemin malzeme haritasını (3.2) bölgelere bağla. Aşınma maskesini kapı-kapı yol ağından otomatik üret.
5. Gündüz, akşam ve gece için 3 hazır ışık profili (Volume + Light preset) kur. Değerleri 4.2–4.4'e göre ayarla.
6. Sivil rutin noktalarını (tezgâh, masa, çeşme, iskele) prop kümeleriyle birlikte üret. Her kümeye en az 1 sivil "slot"u bağla.
7. Uzak plan: su düzlemi + gemi kartları + karşı kıyı silueti + Pera çatı denizi + sis.

**Kaynaklar (Bölüm 7):** yukarıdaki bölümlerin tüm kaynakları, ek olarak:
- https://en.wikipedia.org/wiki/Galata_Tower · https://www.haberturk.com/galata-kulesi-buyuk-askiyla-sonsuza-kadar-2771297
- https://en.wikipedia.org/wiki/Camondo_Stairs · https://kureansiklopedi.com/tr/detay/kamondo-merdivenleri-a5799
- https://en.wikipedia.org/wiki/Karak%C3%B6y · https://levantineheritage.com/frank-han.html

---

### Ek: Araştırma sınırları
- Mimimi'nin GDC 2018 konuşması ("Shadow Tactics Postmortem: Commandos with Ninja", Moritz Wagner) ve Desperados III dijital artbook'u bu oturumda içerik olarak okunamadı (video ve kapalı belge). Level blockout ve sanat süreci ayrıntıları orada olabilir.
- Mimimi hiçbir harita için metre cinsinden ölçü yayımlamadı. Bölüm 1.3'teki boyutlar rehber haritası oranlarından yapılmış **kaba tahminlerdir**.
- URP ışık değerleri (4.2–4.4) Mimimi'nin değerleri değil. Gerçekçi eğilimli izometrik görünüm için **başlangıç önerileridir** ve kendi sahnemizde göz ve histogramla ayarlanmalıdır.
