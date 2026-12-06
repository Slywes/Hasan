# Ready or Not: Mekanik Analizi (Unity'de yeniden üretmek için)

**Kaynaklar hakkında:** Sayıların çoğu readyornot.wiki.gg'den geliyor. En zengin sayfalar Mission Editor, Traits ve SWAT health. Fandom wiki erişimi engelledi (HTTP 402). Steam tartışma sayfalarının içeriği okunamadı, Reddit aynası (red.bismuth.it) da bu oturumun ağından erişilemedi. Bu yüzden bazı değerler topluluk rehberlerinden ve **[Topluluk]** diye işaretli. **[Öneri]** etiketi oyunda belgelenmiş bir şeyi değil, benim tasarım önerimi gösteriyor.

---

## 1. Uyum (Compliance) ve bağırma sistemi

**Belgelenmiş çekirdek:**
- Tek tuşla bağırılıyor: F tuşu hem "Interact" hem "Yell for Compliance".
- Teslimiyeti asıl belirleyen şey **moral**. Moral düştükçe teslim olma ihtimali artıyor. Bağırma ve sersemletme sırasında teslimiyet kontrolü moral üzerinden yapılıyor.
- **Başlangıç morali** her şüpheli için rastgele bir aralıktan seçiliyor:

| Zorluk | Başlangıç morali |
|---|---|
| Casual | %55–90 |
| Standard | %65–90 |
| Hard | %75–90 |

  Siviller için ayarlanabilir aralık %10–100.
- **Morali düşürenler:** SWAT'ın bağırması, kapı kırma, silah sesi, el bombaları, sersemletilmek ve SWAT ile yüz yüze gelmek.
- **Morali yükseltenler:** şüphelinin ateş etmesi, SWAT'ın göremediği bir yerden bağırması.
  - Editörde "Morale Gain by Firing Weapon" ayarı Standard'ın %20'si ile %400'ü arasında, ayrıca "None" seçeneği var.
  - "Morale Damage by SWAT Activity" ayarı Standard'ın yaklaşık %25'i ile %280'i arasında, global çarpanı 0.5–1.5.
- **Kırma araçlarının temel moral hasarı** (Breacher trait sayfasından; ölçek 0–1 moral):

| Araç | Moral hasarı |
|---|---|
| C2 | 0.5 |
| Kırma pompalısı | 0.3 |
| Koçbaşı | 0.2 |
| Tekme | 0.05 |

- **Trait'ler (oyunun gizli zar mantığını gösteriyor):**
  - Negotiator: ilk bağırışta anında teslim olma şansı, stack başına %25/50/55/60. Her şüpheliye bir kez uygulanıyor.
  - Pacifier: her less-lethal sersemletmede teslim olma şansı, %25/50/55/60.
  - Intimidator: stres eşiğinin altındaki şüphelide tereddüt şansı, %50/100.
- **Stres** ayrı bir değişken. Şüphelinin silah kaldırma ve "gördüğü an ateş etme" eğilimini belirliyor. Agresif sesler ve şüpheli ölümleri stresi artırıyor.
- **Tereddüt (hesitation):** %10–50 olasılıkla 3–5 sn.
- **Mesafe ve görüş hattı:** 1.4.1 yaması "çok uzaktan, bağıranı görmeden yanıt veren şüpheliler" hatasını düzeltti. Yani bağırmanın etki etmesi için mesafe ve görüş hattı gerekiyor.

**Teslimiyet sonrası davranışlar:**
- **Sahte teslim:** editörde ayarlanabiliyor (Standard'ın %50'si ile %180'i arası). Şüpheli teslim olmuş gibi davranıp sonra saldırıyor. Bir yamada "sahte teslimler olması gerekenden nadirdi" diye düzeltildi.
- **Mod notlarına göre [Topluluk]:** Şüpheliye bakan memur sayısı azaldıkça ya da oyuncu onu gözden kaybettikçe sahte teslim ve kaçma ihtimali artıyor.
- **Teslimden çıkma:** Dark Waters Patch 1 notlarına göre şüpheli, SWAT'ın görüş hattı yokken teslim durumundan çıkıp silahını yerden alıyor ya da yeni silah çekiyor. Siviller SWAT'ın görüşündeyken teslimden çıkmıyor.
- **Kelepçelenmemiş şüpheli** silahını geri alıp ateş edebiliyor.
- **Ölü taklidi:** C2 gibi patlayıcıyla yaralanınca, yeterince yakınsa %0–100 olasılıkla.
- **"Silahı bıraktı ama diz çökmüyor":** topluluk önerisi yaklaşmak, taser, gaz ya da flash kullanmak.
- **Taser [Topluluk]:** Steam rehberine göre hedefin moralini %100 siliyor.
- **Flashbang [Topluluk/datamine]:** maksimum morali düşürüyor. Aynı datamine'a göre minimum moral 0.6 ile sınırlanmış olabilir. Doğrulanmadı.

**[Öneri] Unity modeli:**
- Her ajanda `morale`, `stress` ve `maxMorale` (0–1 arası float).
- Bağırınca görüş hattı ve yaklaşık 10–15 m mesafe kontrol edilir. Moral `yellDamage × (1 + 0.25 × bakan_memur_sayısı)` kadar düşer.
- Sonra `P(teslim) = 1 − morale` zarı atılır.
- Teslim olan ajanda `fakeSurrenderChance` bir kez daha zar atılır. Görüş hattı birkaç saniye kesilirse "teslimden çık" kontrolü yapılır.

Kaynaklar: [Mission Editor](https://readyornot.wiki.gg/wiki/Mission_Editor), [Traits](https://readyornot.wiki.gg/wiki/Traits), [Options](https://readyornot.wiki.gg/wiki/Options), [Dark Waters Patch 1 – SteamDB](https://steamdb.info/patchnotes/16767862/), [1.4.1 notları – PSU](https://www.psu.com/news/ready-or-not-update-1-4-1-brings-boiling-point-content-including-3-new-maps/), [GamingBolt](https://gamingbolt.com/ready-or-not-guide-15-essential-tips-and-tricks), [Switchblade](https://www.switchbladegaming.com/ready-or-not/beginners-guide-33/), [Nexus mod 797](https://www.nexusmods.com/readyornot/mods/797)

---

## 2. Kelepçeleme, TOC'a rapor, kanıt

- **Kelepçeleme:** Teslim olmuş kişiye (şüpheli veya sivil) bakıp etkileşim tuşu basılı tutuluyor. Nişan alırken (ADS) kelepçelenemiyor. Bilinen hatalar şöyle:
  - Kolu kopmuş şüpheli kelepçelenemiyor.
  - Yerde acı çeken (agony) şüphelinin o animasyonu bitirmesi beklenmek zorunda.
- **Kelepçelenen kişi** oyun dışı kalıyor ve tutuklama puanına sayılıyor.
- **Rapor:** Kelepçeli şüpheliler, siviller, cesetler ve yaralı ya da ölü memurlar ayrı ayrı "report" ediliyor. Puan kategorileri arasında "Reporting suspects / civilians / downed officers" var.
  - Kimyasal silah raporu için gazın dağılması bekleniyor (No Good Deed haritası).
  - **[Öneri]:** "Report" bir etkileşim olsun. Oyuncu bakıp F'ye basar, telsiz cümlesi çalar, varlık `reported=true` olur.
- **Kanıt:** Şüphelilerin düşürdüğü silahlar kanıt sayılıyor. Toplanıp HQ'ya raporlanıyor.
  - Eski sürümlerde silahın üzerinden yürümek yetiyordu.
  - Erişilebilirlik ayarı düşen silahları sarıyla vurgulayabiliyor.
  - Herkes kelepçelendikten sonra verilen **Search** komutu, AI'ın toplanmamış kanıtları aramasını sağlıyor. AI soft hedefleri tamamlamıyor.

Kaynaklar: [S-rank rehberi (Steam)](https://steamcommunity.com/sharedfiles/filedetails/?id=3519262741), [Gamertweak](https://gamertweak.com/get-s-rank-ready-or-not), [GamesNest](https://gamesnest.org/guides/ready-or-not-beginner-guide/), [Missions wiki](https://readyornot.wiki.gg/wiki/Missions), [Steam rehberi](https://steamcommunity.com/sharedfiles/filedetails/?id=3196298129)

---

## 3. Siviller ve rehineler

- **Sivil arketipleri (editör):**

| Arketip | Davranış |
|---|---|
| Common | Standart sivil |
| Noncompliant | Teslim olmaya ve itaate daha az yatkın. Oyuncuya ara sıra saldırabilen tek sivil türü (yumruk) |
| Unaware | Seslere rastgele tepki veriyor, kaçmaya daha yatkın |
| Threatened | Panikliyor ya da SWAT'a doğru koşuyor |
| Hostage | Teslim olmaya ve rehin alınmaya daha yatkın |
| Prisoner | Kurtarılmayı bekliyor; şüpheliler varken nadiren kaçıyor. Önceden bağlı da gelebiliyor |

- **Sivil değerleri:**
  - Sağlık: Casual 125, Standard 100, Hard 75.
  - Uyaran tepki süresi: yaklaşık 0–0.4 sn.
  - "Roaming" sivil sayısı ayarlanabiliyor.
  - Bombalı yelekli sivil, vurulunca patlıyor.
- **Davranış [Topluluk]:** saklanma, telefon çıkarıp fotoğraf çekme, panikle kaçma. Uyumsuz sivillere taser veya biber gazı öneriliyor.
- **Rehineler:**
  - Şüpheliler sivilleri rehin alıyor, onları kalkan gibi kullanıyor ve tek odada topluyor.
  - Rehine tutan şüphelinin isabet cezası yaklaşık %15–85 arasında ayarlanabiliyor.
  - Bazı haritalarda infaz tetikleyicileri var:
    - Mirage at Sea: lider hızlı tutuklanmazsa sivilleri öldürtüyor.
    - Elephant: teröristler sivilleri her an öldürebiliyor.
  - Active Shooter arketipi sivilleri hedefliyor, SWAT'tan kaçınıyor. İlk saldırı gecikmesi yaklaşık 1.5–3.5 dk, saldırılar arası 5–20 sn.
- **Yaralı siviller:** bazı haritalarda soft hedef (örneğin "incapacitated minor"). Bazılarının raporlanması gerekmiyor.

Kaynaklar: [Mission Editor](https://readyornot.wiki.gg/wiki/Mission_Editor), [VOID Dev Briefing 82](https://voidinteractive.net/?p=2429), [S-rank rehberi](https://steamcommunity.com/sharedfiles/filedetails/?id=3519262741), [Wikipedia](https://en.wikipedia.org/wiki/Ready_or_Not_(video_game))

---

## 4. Angajman kuralları (ROE) ve puanlama

**ROE:**
- Bağırmadan ateş etmek "Unauthorized Use of Force" sayılıyor.
- Silahsız kişiyi öldürmek "Unauthorized Use of Deadly Force".
- İstisna: şüpheli size, bir memura ya da bir sivile silah doğrultursa bağırmadan ateş serbest [Topluluk].
- Elleri havadaki şüpheliye less-lethal ile tekrar ateş etmek de ceza. Gaz bulutu sayılmıyor [Topluluk].
- Teslim animasyonu sırasında ateş etmek ceza.
- Friendly fire açık olabiliyor, 1–20 olay toleransı var. Tekli oyunda aşırı friendly fire oyuncuyu etkisiz hale getiriyor.

**Puan değerleri** (sürüme göre değişmiş, kesin değil):

| Olay | Puan | Kaynak / not |
|---|---|---|
| Tutuklama | +35 | 1.x topluluk ölçümleri |
| Öldürülmüş ya da etkisiz şüpheli | +5 | Aynı |
| Başarısız tutuklama | −30 (görünmez) | Tek kaynak |
| Unauthorized Use of Force | −50 | Eski sürüm |
| Ceza aralığı | 50–200 | Ağırlığa göre |
| Tutuklama (eski sürüm) | +50 | Eski Steam tartışması |

**Kategoriler:** hedefler, rapor edilen şüpheliler/siviller/memurlar, güvenceye alınan kanıt, ölü memur olmaması. Cezalar: yetkisiz güç, yetkisiz ölümcül güç, friendly fire, öldürülen sivil.

**Notlar:**
- Harfler S, A+, A, B, C, D, F. Not, alınan puanın mümkün olan toplam puana oranından hesaplanıyor; eşikler yayımlanmamış.
- Bir şüpheli ölürse en iyi not A+. S için herkesin canlı ve bilinçli gözaltına alınması, ölü memur olmaması ve tüm kanıtın toplanması gerekiyor.
- Görevi "geçmek" için C+ gerekiyor.
- Bir anekdot S sınırının çok dar olduğunu gösteriyor: eski ölçekte 2910 puan A+, 2915 puan S.

**Hedefler ve bitiş:**
- Her görevde en az iki ana hedef var: "Bring Order to Chaos" (her teması tutukla ya da etkisiz bırak) ve "Rescue All Civilians".
- Tutuklama hedefleri biri ölse bile "tamamlandı" sayılıyor.
- **Soft hedefler** gizli, sadece puan veriyor.
- **Soft complete:** ana hedefler bitince çıkış seçilebiliyor (çok oyunculuda oylama).
- **Hard complete:** tüm soft hedefler de bitince oyun otomatik bitiyor.

**[Öneri]:** Not = puan / maksimum puan. S için ek koşul: ölüm sıfır ve ceza sıfır.

Kaynaklar: [Missions wiki](https://readyornot.wiki.gg/wiki/Missions), [Gamertweak](https://gamertweak.com/get-s-rank-ready-or-not), [KosGames](https://kosgames.com/ready-or-not-how-to-decrease-the-difficulty-of-s-rank-48165/), [Switchblade](https://www.switchbladegaming.com/ready-or-not/beginners-guide-33/), [Attack of the Fanboy](https://attackofthefanboy.com/guides/how-to-get-an-s-rank-on-missions-in-ready-or-not/), [Nexus 8086](https://www.nexusmods.com/readyornot/mods/8086), [Mission Editor](https://readyornot.wiki.gg/wiki/Mission_Editor)

---

## 5. Kapı mekanikleri

**Durumlar:**
- Açık / kapalı, kilitli / kilitsiz, takozlı (wedged), tuzaklı, kırılmış.
- Editörde ayarlar: "Max Locked Doors %" (0–100; sadece kapalı kapılar kilitlenebiliyor) ve "Max Open Doors %" (bina girişleri ve tuzaklı kapılar hariç).

**Bilgi toplama:**
- Kapıyı azıcık aralayıp bakmak (peek) ya da Mirrorgun/Optiwand'ı kapı altından sokmak. Mirrorgun düşmanları ve tel tuzaklarını tuzağı tetiklemeden gösteriyor.

**Kilit açma yolları:**

| Yöntem | Özellik |
|---|---|
| Maymuncuk tabancası | Sessiz, hızlı, tekrar kullanılabilir |
| Tekme | Gürültülü, moral hasarı 0.05. Sağ bacağa 4 isabet bacağı kırar ve tekmeyi engeller. AI memurlar "Kicker" trait'i olmadan tekme atamıyor |
| Koçbaşı | Moral 0.2 |
| Kırma pompalısı | Moral 0.3 |
| C2 | En yüksek gürültü ve yıldırma, moral 0.5. Kapının arkasındaki şüphelileri etkisiz bırakabiliyor, sivilleri öldürebiliyor; çok yakındaki herkesi öldürebiliyor |

**Kapı takozu (wedge):**
- Kapıyı iki yönden de kilitliyor, tekmeyle de açılmıyor.
- Süresiz kalıyor. Multitool ile sökülüyor ve herkes tekrar kullanabiliyor.
- Koçbaşı, pompalı ya da C2 ile açılırsa takoz yok oluyor.

**Tuzaklar:**

| Tür | Etki |
|---|---|
| Tripwire alarmı | Düşmanları çekiyor |
| IR alarmı | Düşmanları alarma geçirmeden çekiyor |
| Flashbang | Yarıçap içinde kör ediyor |
| Patlayıcı | Ağır hasar |
| Zehirli gaz | Gaz maskesi yoksa |

- Tuzak, kapı daha fazla açılınca ya da tel/lazer geçilince tetikleniyor.
- Peek veya ayna ile tespit ediliyor, tele etkileşimle sökülüyor. Zorluk seviyesine göre sayı ve türler değişiyor.

**[Öneri]:** `Door { openAmount 0..1, locked, wedged, trap?, broken }`. Peek, openAmount'u yaklaşık 0.1 yapar. Tuzak, openAmount eşiği aşınca tetiklenir.

Kaynaklar: [Mission Editor](https://readyornot.wiki.gg/wiki/Mission_Editor), [C2](https://readyornot.wiki.gg/wiki/C2), [Door Wedge](https://readyornot.wiki.gg/wiki/Door_Wedge), [Lockpick Gun](https://readyornot.wiki.gg/wiki/Lockpick_Gun), [Optical Wand](https://readyornot.wiki.gg/wiki/Optical_Wand), [Traits](https://readyornot.wiki.gg/wiki/Traits), [SWAT health](https://readyornot.wiki.gg/wiki/SWAT_health,_armor,_debuffs)

---

## 6. Takım AI komutları

- **Elementler:** Gold (4 AI'ın hepsi), Blue (2 AI), Red (diğer 2 AI). F5/F6/F7 ya da tekerlekle seçiliyor.
- **Komut menüsü:** orta fare tuşu. Z tuşu bağlama duyarlı varsayılan komutu veriyor.
- **Sıraya alma:** Shift basılıyken verilen komut sıraya giriyor, sonra "Execute" ile tetikleniyor. Bu, iki kapıyı eşzamanlı kırmayı sağlıyor.
- **Bakılan yüzeye göre varsayılan komutlar:**
  - **Zemin:** Fall In, Move To, Cover, Hold/Resume, Deploy Chemlight/Flash/Stinger/CS, Search Room.
  - **Kapalı kapı:** Stack Up, Check Door, Cover, Mirror Under Door, Mirror for Traps.
  - **Açık kapı:** Move & Clear, Close, Cover, Move/Flash/Gas/Sting & Clear.
  - **Kilitsiz kapı:** Open & Clear (+ Flash/Gas/Sting varyantları).
  - **Kilitli kapı:** Pick Lock, Kick & Clear, C2 & Clear, Shotgun & Clear.
- **Diğer komutlar:**
  - Kişiler: Restrain, Move, Turn Around, Move To Exit.
  - Memura bakınca: Move, Focus, Swap With, Search Room.
  - Stack Up ve Breach alt menülerinde dizilim yönü seçilebiliyor (split/left/right).
- **AI davranış notları:**
  - Görünür tehditle uğraşırken komutları yok sayıyor.
  - Yakındaki şüphelileri kendiliğinden kelepçeliyor.
  - Kilitli kapıya "Clear" verilirse kırma emri gelene kadar bir şey yapmıyor.
  - Takozlu kapıya verilen komut, takoz sökülünce çalışıyor.
- **Editör ayarları:** SWAT tepki süresi 0–0.5 sn, isabet konisi 3.2°.

Kaynaklar: [Options](https://readyornot.wiki.gg/wiki/Options), [Steam rehberi](https://steamcommunity.com/sharedfiles/filedetails/?id=3196298129), [Steam FAQ](https://steamcommunity.com/app/1144200/discussions/0/3417685271688463408/), [Traits](https://readyornot.wiki.gg/wiki/Traits), [S-rank rehberi](https://steamcommunity.com/sharedfiles/filedetails/?id=3519262741)

---

## 7. Ekipman ve teçhizat

**Slotlar:**
- **Long Tactical** (tek seçim): kalkan, Mirrorgun/Optiwand, koçbaşı, kırma pompalısı, M320 (pepperball).
- **Short Tactical:** C2, takoz, maymuncuk, biber gazı, taser.
- **El bombaları:** Flash, Stinger, CS. 9-Banger, Boiling Point DLC ile geldi.
- Mühimmat ve munition aynı envanteri paylaşıyor.

**Etkiler:**

| Ekipman | Etki |
|---|---|
| Flash | Görüş hattındakileri yaklaşık 8 sn sersemletiyor. Yakındaysa sarsıntı da veriyor |
| Stinger | Şüphelide yaklaşık 8 sn, memurda yaklaşık 6 sn sersemletme. Tutarsız, bayıltabiliyor |
| CS | 22 sn kalıyor. Öksürük ve sersemletme. Oyuncuda kırmızı ekran ve yaklaşık %10–20 yavaşlama; gaz maskesi koruyor |
| Taser | Slot başına 3 kartuş, kartuş başına 2 kullanım. Menzil yaklaşık 5 m |
| Biber gazı | Ateş etmeyi engellemiyor |
| Pepperball | Maskeli şüpheliye etkisiz |
| Beanbag | Kafaya isabet öldürücü |

- **Temel sersemletme süreleri:** Flash/Pepperball/Taser 8 sn, Beanbag 3 sn. Editörde 1–3 sn ile 10–15 sn arası ayarlanabiliyor.

**Zırh:**

| Plaka | Hasar azaltma | Dayanıklılık | Hızlanma cezası (plaka başına) |
|---|---|---|---|
| Kevlar | %50 | Kırılmaz | — |
| Seramik | %100 | 4 isabet, sonra %40 | −%5 |
| Çelik | %86.5 | Kırılmaz | −%18 |

- Kaplama: önden / ön-arka / tam.
- Yelek slotları: zırhsız 9, stab vest 15, light 13, heavy 11.
- **Kask:** dayanıklılık 1 (sekme %25). Balistik maske ile 2 (sekme %33).

**Sağlık:**
- Oyuncu: 160 HP. Tek isabette hasar tavanı 70 (Standard) / 80 (Hard).
- Kanama 3 HP/sn, hız 4.5 sn içinde %25'e düşüyor. Kanama durdurulunca HP %50'ye çıkıyor.
- Bacak isabeti hızı %2.5 düşürüyor (en fazla %10). Kol isabeti geri tepmeyi artırıyor. Kafa isabeti kalıcı bulanıklık bırakıyor.
- SWAT AI 250 HP, şüpheli 160 HP (Standard).

**Hareket:** yürüme 240 u/s (low-ready'de +%20), çömelme 120 u/s. Sprint yok.

Kaynaklar: [Loadout](https://readyornot.wiki.gg/wiki/Loadout), [SWAT health/armor](https://readyornot.wiki.gg/wiki/SWAT_health,_armor,_debuffs), [Flashbang](https://readyornot.wiki.gg/wiki/Flashbang), [Stinger](https://readyornot.wiki.gg/wiki/Stinger), [CS Gas](https://readyornot.wiki.gg/wiki/CS_Gas), [Taser](https://readyornot.wiki.gg/wiki/Taser), [Traits](https://readyornot.wiki.gg/wiki/Traits)

---

## 8. Gece görüşü ve aydınlatma

- **NVG:** kask gerektiren bir "Mount". Yeşil ve beyaz fosfor seçenekleri var. Parlak alanlarda görüntü giderek beyazlaşıyor, çok yakın nesneler bulanık.
- **Fener:** silah eki. İç mekanlar çok karanlık; fener kanıt bulmada özellikle faydalı. Topluluk bir oranın ışıkla şüphelinin gözünü almanın teslimiyeti artırdığını söylüyor [Topluluk].
- **Işık anahtarları:** haritalarda ışıklar sabit (baked) görünüyor; anahtarla açıp kapama doğrulanmadı.
- **[Öneri]:** NVG'yi URP post-process ile yapın: yeşil LUT, gürültü, parlaklık eşiğinde bloom ve "whiteout". Flash patlamasında NVG açıksa kör kalma süresini artırın.

Kaynaklar: [NVG wiki](https://readyornot.wiki.gg/wiki/Night_Vision_Goggles), [Prima Games](https://primagames.com/gaming/how-to-use-flashlight-in-ready-or-not), [GamesNest](https://gamesnest.org/guides/ready-or-not-beginner-guide/)

---

## 9. Görev yapısı

- **Akış:** brifing (tablette giriş noktaları, şüpheli bilgisi, ikincil hedefler; TAB) → giriş noktası seçimi (birçok haritada birden fazla) → konuşlanma → temizleme → rapor → soft ya da hard complete.
- **Eski (1.0 öncesi) mod tipleri:**
  - Barricaded Suspects
  - Raid (rehinesiz)
  - Active Shooter (zamana karşı)
  - Bomb Threat (zamanlayıcıyla bomba imha)
  - Hostage Rescue (polisi fark eden şüpheli rehineyi infaz ediyor)
- **1.0 sonrası:** senaryolar haritaya gömülü. Örnekler: Elephant'ta dinamik bombalar, A New America'da jammer'a basınca 3 dk.
- **Rastgelelik:**
  - Şüpheli ve sivil sayısı min–max aralığından seçiliyor.
  - Spawn noktası havuzu kullanılıyor; "cooperative spawn" müttefikleri yakın tutuyor.
  - "Roaming" ajanlar var.
  - Kilitli ve açık kapı yüzdeleri ile tuzak sayısı ayarlanabiliyor.
  - Arketipler rastgele atanıyor.
  - Önemli NPC birden fazla konumdan birinde başlıyor (Lawmaker: 5 konum, panik odası 2 konumdan biri).
- **Commander modu:**
  - 12 memurluk kadro, görev başına 4.
  - Stres; aşırı stresli memur istifa ediyor.
  - Terapi.
  - Görev sayısıyla açılan trait'ler.
  - Ironman'de ölüm kalıcı.

Kaynaklar: [Missions wiki](https://readyornot.wiki.gg/wiki/Missions), [Gfinity game modes](https://www.gfinityesports.com/guides/ready-or-not-game-modes), [VOID Briefing 62](https://voidinteractive.net/?p=1179), [VOID Briefing 82](https://voidinteractive.net/?p=2429), [Commander](https://readyornot.wiki.gg/wiki/Commander), [Mission Editor](https://readyornot.wiki.gg/wiki/Mission_Editor)

---

## 10. Şüpheli AI

**Arketipler:**

| Arketip | Davranış |
|---|---|
| Common | Standart |
| Sneaky | Saklanıyor, hiç ilerlemiyor |
| Cowardly | Sadece provoke edilince saldırıyor |
| Irrational | SWAT'a koşuyor |
| Professional | Avantajlıyken ilerliyor, tehlikede çekiliyor |
| Terrorist | Avantajlıyken agresif, tehlikede geri çekiliyor, rehine alabiliyor |
| Twitchy | Tereddütsüz ateş ediyor, sürekli yer değiştiriyor |
| Tactical | Takım arkadaşı düşmanı görünce angaje oluyor, oda kırıp temizleyebiliyor |
| Active Shooter | Sivilleri hedefliyor, SWAT'tan kaçınıyor |

**Algı:**
- Görüş menzili şüpheli SWAT'ı görene kadar sınırlı, sonra belirgin şekilde artıyor.
- Tepki mesafesi yaklaşık 10–25 m, tepki süresi yaklaşık 0.1–0.6 sn.
- Fener, silah sesi ve bombaya tepki veriyor.

**Nişan:**
- Uzuvdan gövdeye, sonra kafaya ilerliyor (0.8–5 sn).
- Mesafeyle isabet konisi açılıyor.
- Hareket cezası taban değeri 0.035–0.045 / m/s.
- Belirli bir mesafeden sonra yarı otomatiğe geçiyor (yaklaşık 15–35 m).

**Taktik:**
- Kuşatma, başka bölgeye çekilip yeniden pusu kurma, üst kata çekilme.
- Squad davranışları: Rally, Support, Attack, Retreat (Standard ve Hard'da).
- Silah deposuna çekilme, bıçakla hücum.

**Diğer:**
- Zırh: çoğu tabanca mermisini durduruyor.
- Bombalı yelek; elle patlatabiliyor.
- İntihar: %10–75. Sadece özel karakterlerde, ağır stres altında ve yalnızken.
- İsabet alınca kısa sendeleme (ateş edemiyor).

Kaynaklar: [Mission Editor](https://readyornot.wiki.gg/wiki/Mission_Editor), [VOID Briefing 82](https://voidinteractive.net/?p=2429), [Switchblade](https://www.switchbladegaming.com/ready-or-not/beginners-guide-33/), [Wikipedia](https://en.wikipedia.org/wiki/Ready_or_Not_(video_game))

---

## Önce ne yapılmalı: minimal ama otantik sürüm (etki/efor sıralı)

1. **Ajan durum makinesi + moral/stres değişkenleri.** Durumlar: Idle → Alerted → Combat / Surrendered / Restrained / Incapacitated / Dead. Her şeyin temeli. *Etki çok yüksek, efor orta.*
2. **Bağırma + teslim zarı.** Görüş hattı, mesafe, `P = 1 − morale`, bakan memur bonusu. *Çok yüksek / düşük.*
3. **Kelepçeleme etkileşimi** (basılı tutma, ADS'de kapalı) ve "kelepçesiz kalırsa silahı geri al". *Çok yüksek / düşük.*
4. **ROE tespiti.** Her hasar olayına bağlam ekleyin: hedef silahlı mı, teslim olmuş mu, bağırıldı mı, tehdit ediyor muydu. Bundan "Unauthorized force / deadly force" çıkar. *Çok yüksek / orta.*
5. **Puan ve not ekranı.** Tutuklama ≫ öldürme, rapor, kanıt, cezalar, puan/maksimum oranından harf notu, S için sıfır ölüm şartı. *Yüksek / düşük.*
6. **Kapı sistemi.** `openAmount` değeri, kilit, peek, tekme, maymuncuk. *Yüksek / orta.*
7. **Sivil AI.** Panik, saklanma veya kaçma, bağırınca teslim, Noncompliant varyantı. *Yüksek / orta.*
8. **Report ve kanıt toplama** (telsiz cümlesi + `reported` bayrağı, düşen silahı toplama). *Orta-yüksek / düşük.*
9. **Flashbang + sersemletme** (görüş hattı, yaklaşık 8 sn, sersemleyende teslim zarı ve moral hasarı). *Yüksek / düşük-orta.*
10. **Şüpheli muharebe AI'ı.** Uzuvdan kafaya nişan ilerlemesi, tepki gecikmesi, siper, geri çekilme; 3–4 arketip parametre seti. *Yüksek / yüksek.*
11. **Takım AI: Fall In, Move To, Stack Up, Open/Kick & Clear** (Gold elementi tek başına yeterli). *Yüksek / yüksek.*
12. **Sahte teslim + teslimden çıkma** (görüş hattı kesilince zar). *Orta / düşük.*
13. **Kırma araçlarının moral etkisi** (C2 0.5 / pompalı 0.3 / koçbaşı 0.2 / tekme 0.05) ve takoz. *Orta / düşük-orta.*
14. **Spawn rastgeleliği.** Min–max sayı, spawn havuzu, kilitli kapı yüzdesi, rastgele arketip; tekrar oynanabilirliği büyük ölçüde artırır. *Orta-yüksek / düşük.*
15. **Tuzaklı kapılar + ayna (Mirrorgun).** Tuzak türleri: alarm, flash, patlayıcı. *Orta / orta.*

Sonra eklenebilecekler: taser, pepperball, CS gaz; NVG post-process; zırh plakaları ve kanama; Red/Blue bölünmesi ve sıraya alınmış eşzamanlı kırma; rehine kalkanı ve infaz; Commander stres ve kadro sistemi.

**Uyarı:** Yalnızca mekanikleri kopyalayın. İsimler (TOC, LSPD, harita ve karakter adları), seslendirme ve görseller VOID Interactive'e ait; kendi adlandırmanızı kullanın.