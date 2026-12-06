# Öğretici Tasarımı: Prolog, Bilgi Kartları ve Bölümlere Dağılım

Bu belge oyunun mekaniklerini oyuncuya **nerede, ne sırayla ve nasıl** öğrettiğimizi tanımlar. Prologdaki 9 öğretici bölüm adım adım yazılıdır: her bölümün tetiği, başarı koşulu, fısıltıları, bilgi kartı, kapısı ve takılınca yardımı. Hikâye tarafı `07-hikaye-kitabi.md` → Prolog bölümündedir. Bu belge onun oynanış ve arayüz karşılığıdır.

---

## 1. Temel ilkeler

1. **Öğretici oyunun içinde.** Ayrı bir eğitim sahası yok. Prologdaki görev (son sandıkları kayığa yüklemek) öğreticinin kendisidir.
2. **Her bölüm tek bir yeni şey öğretir.** Yeni sistem önce **güvenli bir ortamda** gösterilir, sonra **hafif bir baskıyla** denenir, sonra **başka sistemlerle birlikte** kullanılır (göster → dene → birleştir).
3. **İki kanal birlikte çalışır:**
   - **Fısıltılar:** Çavuş Hasan ve Selim durumu karakter sesiyle söyler (oyun içi konuşma sistemi). Hikâyeyi bozmaz, karakterleri tanıtır.
   - **Bilgi kartları:** ekranda **orta boy** bir kart; kuralı, rakamı ve tuşu net yazar. Fısıltı "ne yapmalı" der, kart "nasıl çalışır" der.
4. **Yumuşak kapılar.** Oyuncu öğrenmeden ilerleyemez ama duvara toslamaz. Yol gerçekten oyun kuralıyla kapalıdır (örneğin bir bekçinin konisi), kuralı uygulayınca açılır.
5. **Takılınca kademeli yardım.** Oyuncu zorlanırsa önce ima eden bir fısıltı, sonra açık bir fısıltı, sonra kart yeniden gösterilir. Asla oyuncunun yerine oynamayız.
6. **Ceza yok, tekrar ucuz.** Öğretici bölümlerinde her adımın başında otomatik kayıt alınır. Fark edilmek oyunu bitirmez, son otomatik kayda döner.
7. **Deneyimli oyuncuya saygı.** Ayarlardan bilgi kartları kapatılabilir. Kartlar kapalıyken fısıltılar devam eder (hikâyenin parçası oldukları için). Prolog yeniden oynanırken kartlar bir kez görüldüyse tekrar çıkmaz.
8. **Tutarlılık.** Öğretilen her kural oyun boyunca aynı kalır. Bir istisna varsa (örneğin subayın naraya kanmaması) o istisna kendi kartıyla öğretilir.

---

## 2. Bilgi kartı (arayüz bileşeni)

### 2.1 Boyut ve konum
| Özellik | Değer |
|---|---|
| **Boyut** | Orta: ekran genişliğinin yaklaşık **%30'u** (en az 400 px, en fazla 540 px). Yükseklik içeriğe göre, genelde 150–220 px |
| **Konum** | Ekranın **sol orta** bölgesi, kadro sütununun altında. Oyun alanının ortasını ve sağ üstteki bildirimleri kapatmaz |
| **Görünüm** | Koyu yarı saydam panel, sol kenarında altın renkli ince şerit, üstte küçük kategori etiketi ("YENİ SİSTEM", "MUHAFIZ", "KAZA"...), altın renkte başlık, okunaklı gövde metni, en altta tuş satırı |
| **Giriş / çıkış** | Soldan kayarak girer (0,25 sn), solarak çıkar. Gelişte kısa bir "kâğıt" sesi |
| **Görsel alanı** | Dikey kesitte kartın sağında küçük bir resim ya da 2–3 sn'lik döngülü klip (örneğin koninin çizgili bölgesi). Gri kutuda boş |

### 2.2 Davranış
- **Oyun durmaz.** Kart çıkarken zaman akmaya devam eder. Tehlikeli anlarda çıkan kartlar (örneğin koşucu uyarısı) kısa ve tek cümlelik olur.
- **Kapatma:** Enter, kartın üstüne tıklama ya da **14 saniye** sonra kendiliğinden kapanır. Plan Modu açıkken süre işlemez.
- **Sıra:** Aynı anda tek kart görünür. Yeni kartlar sıraya girer. Sırada 3'ten fazla kart birikirse en eskiler bilgi defterine düşer, ekrana çıkmaz.
- **Bir kez:** Her kart oyunda bir kez çıkar. Görülen kartlar **bilgi defterine** (J) yazılır, oradan her zaman okunabilir.
- **Ayar:** I tuşu (ve ayarlar menüsü) kartları açar ya da kapatır.

### 2.3 Yazım kuralları
- Başlık 2–4 kelime. Gövde en fazla 3 kısa cümle. Rakam varsa yazılır ("6 m'den sonrası çizgili bölge").
- Önce **kural**, sonra **sonucu**, sonra **ipucu**: "Fener ışığında çömelmek seni gizlemez. Daha hızlı fark edilirsin. Feneri söndürebilirsin."
- Tuşlar ayrı satırda: `C: çömel · Sol tık: yürü`.

### 2.4 Kategoriler
| Etiket | Renk | Kullanım |
|---|---|---|
| YENİ SİSTEM | Altın | Temel mekanikler (koni, kayıt, Plan Modu) |
| MUHAFIZ | Kırmızımsı | Düşman türleri, kişilikler, yoklama, çan |
| ÇEVRE | Yeşil | Kazalar, fenerler, saklanma yerleri, kapılar |
| KARAKTER | Karakterin rengi | Yeni yetenek açıldığında |
| İPUCU | Soluk mavi | Takılınca yardım kartları |

---

## 3. Prolog öğreticisi: "Rıhtım" (adım adım)

**Oynanabilir:** Haldun. **Yoldaş:** Selim (yapay zekâ, 8. bölümden itibaren Plan Modu'nda tek emir alır).
**Geçiş:** Açılış sinematiğinin son çekimi oyun kamerasının konumunda biter. Arayüz 2 saniyede belirir. İlk kart arayüz yerleşince çıkar.
**Otomatik kayıt:** Her bölümün başında.

### Bölüm 1: Kâhya kulübesinden çıkış
| | |
|---|---|
| **Öğretilen** | Kamera, tıkla-yürü, çömelme |
| **Ortam** | Kulübenin önü, yakında düşman yok. Yağmur başlıyor |
| **Tetik** | Oyun kamerası oturduğu an |
| **Fısıltı** | Hasan: *"Yüzbaşım, sandıklar hazır. Ama yolda iki asker var."* |
| **Bilgi kartı** | YENİ SİSTEM · **Hareket ve kamera** · "Yürümek için yere tıkla. Kamerayı ok tuşları ya da ekran kenarıyla kaydır, Z/X ile döndür, tekerlekle yakınlaştır." · `Sol tık: yürü · Shift + sol tık: koş · C: çömel` |
| **Başarı koşulu** | Haldun kulübenin önündeki sandık sırasına kadar yürür ve bir kez çömelir |
| **Kapı** | Sandık sırasının ötesindeki yol, ilk bekçinin konisine açılıyor (bölüm 2) |
| **Takılınca** | 40 sn hareket yoksa Hasan: *"Yüzbaşım, sandıklar beklemez."* 80 sn: kart yeniden |

### Bölüm 2: Fenerli bekçi
| | |
|---|---|
| **Öğretilen** | Görüş konisi, düz ve çizgili bölge, sarı dolum, fener ışığı |
| **Ortam** | Tek bir nöbetçi, iki yöne bakarak bekliyor. Yanında bir fener. Önünde alçak sandıklar |
| **Tetik** | Haldun bekçinin 14 m yakınına gelir. Bekçinin konisi otomatik görünür olur |
| **Fısıltı** | Selim: *"Abi, çizgili yerde eğilirsen görmez."* Hasan: *"Fenerin ışığına girmeyin. Işıkta eğilmek kurtarmaz."* |
| **Bilgi kartı 1** | YENİ SİSTEM · **Görüş konisi** · "Muhafız konisinin içindekileri görür. Düz bölgede herkes görünür. 6 m'den sonraki çizgili bölgede çömelen görünmez. Sandık ve duvar görüşü keser." · `V: bütün konileri göster · Muhafıza tıkla: konisini göster` |
| **Bilgi kartı 2** (ilk kez sarı dolum başlayınca) | YENİ SİSTEM · **Fark edilmek** · "Konide görünürsen sarı bir dolum sana doğru ilerler. Sana ulaşırsa alarm verilir. Zaman yavaşlar: hemen konidan çık." |
| **Bilgi kartı 3** (ilk kez fener halkasına girince) | ÇEVRE · **Fener ışığı** · "Işık halkasında çömelmek seni gizlemez ve daha hızlı fark edilirsin. Sandık arkasında çömelmek ışıkta da gizler." |
| **Başarı koşulu** | Bekçinin yanından fark edilmeden geçmek |
| **Kapı** | Bekçinin baktığı yol tek geçit. Çizgili bölgeden çömelerek geçmek zorunlu |
| **Takılınca** | 2 kez fark edilirse Selim: *"Ona fazla yaklaştın. Uzaktan, eğilerek."* 3. kez: kart 1 yeniden, bekçinin konisi kalıcı açık |

### Bölüm 3: İlk kayıt
| | |
|---|---|
| **Öğretilen** | Hızlı kayıt / yükleme, kayıt sayacı |
| **Tetik** | Bekçi geçildikten hemen sonra, güvenli bir köşede |
| **Fısıltı** | Hasan: *"Her işe başlamadan derin bir nefes, Yüzbaşım."* |
| **Bilgi kartı** | YENİ SİSTEM · **Hızlı kayıt** · "Her riskli hamleden önce kaydet. Üst çubuktaki sayaç son kaydından bu yana geçen süreyi gösterir. Uzun süre kaydetmezsen sayaç seni uyarır." · `F5 / K: kaydet · F9 / L: yükle` |
| **Başarı koşulu** | Bir kez F5 |
| **Kapı** | Yok (zorlamayız, ama 60 sn içinde kaydetmezse Hasan bir kez hatırlatır) |

### Bölüm 4: Nara
| | |
|---|---|
| **Öğretilen** | Ses halkası, dikkat dağıtma, muhafızın araştırmaya gelmesi |
| **Ortam** | Bir geçidi tutan muhafız. Geçidin yanında saklanacak bir çuval yığını |
| **Fısıltı** | Selim: *"Abi, bir bağır da şu tarafa baksın."* |
| **Bilgi kartı 1** | KARAKTER · **Nara (Haldun)** · "Halkanın içindeki muhafızlar sesi duyar ve kaynağına bakmaya gelir. Subaylar yerinden ayrılmaz, sadece başını çevirir." · `D: Nara · tuşa ikinci kez bas: kullan` |
| **Bilgi kartı 2** (ilk ses olayında) | YENİ SİSTEM · **Ses** · "Her ses görünür bir halka çizer. Halkadaki muhafızlar duyar. Koşmak da ses çıkarır, çömelerek yürümek sessizdir." |
| **Başarı koşulu** | Muhafız sese gelir, Haldun geçitten geçer |
| **Takılınca** | Selim: *"Önce saklan, sonra bağır."* |

### Bölüm 5: Etkisiz hâle getirme
| | |
|---|---|
| **Öğretilen** | Arkadan yaklaşma, kanca (öldürücü) ve kapış (bayıltma), bağlama, bağlam hamleleri |
| **Ortam** | Sırtı dönük, sigara içen tek bir asker |
| **Fısıltı** | Hasan: *"Öldürmek zorunda değilsiniz, Yüzbaşım. Uyutmak da bir yoldur."* |
| **Bilgi kartı 1** | KARAKTER · **Kanca ve Kapış** · "A: Kanca öldürür, hızlıdır. S: Kapış bayıltır, 45 sn sonra ayılır. Arkadan yaklaşırsan daha hızlı ve sessiz olur." |
| **Bilgi kartı 2** (ilk bayıltmada) | YENİ SİSTEM · **Bağlamak** · "Bayılan muhafızı bağlarsan ayılsa da kımıldayamaz. Ama yine de bulunabilir ve yoklamada eksik sayılır." · `T: bağla` |
| **Bilgi kartı 3** (ilk kez bir muhafız hedeflenince) | YENİ SİSTEM · **Bağlam hamleleri** · "Saldırının nereden yapıldığı önemlidir: arkadan daha hızlı, çömelerek daha sessiz, saklanma yerinden pusu, su kenarında suya çekme. Önden saldırmak yavaş ve gürültülüdür." |
| **Seçim** | Öldürmek ya da bayıltmak hikâyeyi değiştirmez, sadece rozetleri etkiler |
| **Başarı koşulu** | Asker etkisiz |

### Bölüm 6: Cesedi saklamak
| | |
|---|---|
| **Öğretilen** | Ceset taşıma, saklama yerleri, suya bırakma, ceset bulunursa alarm |
| **Ortam** | Asker yolun ortasında yatıyor. Bir devriye 30 sn içinde buradan geçecek (saat kulesinin çanı bunu haber verir) |
| **Fısıltı** | Selim: *"Abi, onu orada bırakırsan görürler!"* |
| **Bilgi kartı** | YENİ SİSTEM · **Cesetler** · "Görünen bir ceset alarm sebebidir. Cesedi taşı ve çuvala, sandığa ya da suya bırak. Haldun iki ceset taşıyabilir." · `Cesede tıkla: al · E: bırak` |
| **Başarı koşulu** | Ceset gizlendi ve devriye geçti |
| **Takılınca** | Devriye cesedi bulursa yumuşak başarısızlık: Hasan *"Gördüler! Geri çekilin!"*, otomatik kayda dönüş ve kart yeniden |

### Bölüm 7: Sandık ve vinç
| | |
|---|---|
| **Öğretilen** | Çevresel etkileşim, kaza |
| **Ortam** | Vinçte asılı bir yük. Altından bir devriye geçiyor |
| **Fısıltı** | Selim: *"Abi... o halat biraz çürük duruyor, değil mi?"* |
| **Bilgi kartı** | ÇEVRE · **Kazalar** · "Bazı nesneler kaza için kullanılabilir. Kazada ölen muhafız alarm vermez: bulanlar sadece araştırır. Doğru anı bekle." · `Nesneye tıkla: kullan` |
| **Başarı koşulu** | Devriyeyi kazayla ya da başka bir yolla aşmak (kaza zorunlu değil) |

### Bölüm 8: İki kişilik plan
| | |
|---|---|
| **Öğretilen** | Plan Modu (basit hâli): Selim'e tek emir |
| **Ortam** | Birbirini gören iki asker. Birini indirirsen öteki görür |
| **Fısıltı** | Selim: *"Abi, ben şunu sapanla oyalarım, sen ötekini al. Aynı anda!"* |
| **Bilgi kartı** | YENİ SİSTEM · **Plan Modu** · "Space zamanı durdurur. Her karaktere bir emir ver. Space'e tekrar basınca hepsi aynı anda başlar. Birbirini gören muhafızları böyle indirirsin." · `Space: plan / uygula · 1-2: karakter seç` |
| **Başarı koşulu** | İki asker aynı anda etkisiz |
| **Takılınca** | Biri alarm verirse Selim: *"Aynı anda dedim abi!"*, otomatik kayda dönüş |

### Bölüm 9: Son sandık
| | |
|---|---|
| **Öğretilen** | Her şeyin birlikte kullanılması |
| **Ortam** | 3–4 muhafızlı küçük bir küme, fenerler, bir kaza fırsatı. Yeni kart çıkmaz |
| **Fısıltı** | 04.55. Haldun: *"Kayığa bin, Selim. Yorgo'yla git."* |
| **Başarı koşulu** | Son sandık kayıkta → kapanış sinematiği |

---

## 4. Prolog dışında öğretilenler

| Bölüm | Yeni sistem | Nasıl öğretilir | Kart(lar) |
|---|---|---|---|
| **Ch1 Galata** (Haldun tek) | Işık ve karanlık, fener söndürme | Sokak lambaları yolu ışık adalarına böler. İlk fener güvenli bir yerde söndürülür, bekçi yakmaya gelir | ÇEVRE · Fener söndürme |
| | Subay (elit) | Karakol avlusunda iki askerle duran subay | MUHAFIZ · Subay |
| | Muhafız kişilikleri | İlk kez imleç bir muhafızın üstüne gelince | MUHAFIZ · Kişilikler |
| | Alarm çanı ve koşucu | Karakolun çanı. İlk fark edilmede koşucu çıkar, kart tek cümle | MUHAFIZ · Alarm çanı, MUHAFIZ · Koşucu |
| | Yoklama | Liman İdaresi binası. Sayaç ilk kez 25 sn'nin altına inince | MUHAFIZ · Yoklama |
| **Ch2 Pera** (Leyla + Haldun) | Leyla'nın yetenekleri | Leyla oynanabilir olunca | KARAKTER · Leyla |
| | Sivil bölge, kılık | Pera Caddesi'nde | YENİ SİSTEM · Sivil bölge, YENİ SİSTEM · Kılık |
| | Tam Plan Modu (iki karakter) | Asansör ve muhafız eşzamanlılığı | YENİ SİSTEM · Plan zincirleri |
| **Ch3 Bekirağa** (+ Hilmi) | Hilmi'nin yetenekleri | Hilmi katılınca | KARAKTER · Hilmi |
| | Dönen ışıldak, anahtar | Dış avlu ve anahtarcı gardiyan | ÇEVRE · Işıldak, ÇEVRE · Anahtar |
| | Kilitli kapılar | İlk kilitli kapıda | ÇEVRE · Kilitli kapı |
| **Ch4 ve sonrası** | Bölüme özel mekanikler | Her bölüm en fazla bir yeni sistem ekler, kendi kartıyla | — |

---

## 5. Bilgi defteri (J)
- Görülen bütün kartlar kategoriye göre listelenir. Oyuncu istediği kartı yeniden açıp okur.
- Ana menüden de erişilir. Yeni kart geldiğinde defter simgesinde küçük bir işaret çıkar.

---

## 6. Ayarlar ve erişilebilirlik
| Ayar | Seçenekler |
|---|---|
| Bilgi kartları | Açık (varsayılan) / Kapalı |
| Kart süresi | 10 / 14 / 20 sn / elle kapat |
| Fısıltı altyazıları | Açık / Kapalı / Sadece öğretici |
| Metin boyutu | Küçük / Orta / Büyük (kart boyutu da ölçeklenir) |
| Koniler | Seçince / Her zaman |

---

## 7. Teknik yapı

### 7.1 Bileşenler
- **InfoCards (kart kataloğu ve kuyruk):** her kartın kimliği, kategorisi, başlığı, metni, tuş satırı. `Show(id)` çağrılır, kart görülmediyse kuyruğa girer. Görülenler kayıtta tutulur.
- **Kart çizimi:** gri kutuda IMGUI. Dikey kesitte UI Toolkit ile yeniden çizilir.
- **Tetikleyiciler:** demoda koşul kontrolü yapan küçük bir bileşen (örneğin "ilk kez fener ışığına girdi", "yoklamaya 25 sn kaldı"). Gerçek bölümlerde öğretici yöneticisi.
- **Öğretici yöneticisi (prolog için):** bölümler sırayla ilerler. Her bölüm şunlardan oluşur:

| Alan | Örnek |
|---|---|
| Tetik | Oyuncu bir alana girer / bir olay olur |
| Fısıltı listesi | Konuşan, metin, gecikme |
| Kart listesi | Kart kimlikleri, gösterme koşulu |
| Başarı koşulu | "çömeldi", "ceset gizli", "iki muhafız aynı anda düştü" |
| Kapı | Açılacak nesne / devriyesi değişecek muhafız |
| Takılınca yardım | Süre ve hata sayısına bağlı 3 kademe |
| Otomatik kayıt | Bölüm başında |

- Bölüm verileri dikey kesitte **ScriptableObject** olarak tutulur. Böylece metinler ve süreler koda dokunmadan ayarlanır ve ileride çeviriye hazır olur.

### 7.2 Sürüm planı
| Sürüm | Öğreticiyle ilgili iş |
|---|---|
| **v0.4** | Bilgi kartı sistemi, kuyruk, bilgi defteri (J), aç/kapa (I). Demo haritasında bağlama duyarlı tetiklerle 19 kart |
| **v0.5** | Prolog gri kutusu: açılış kamerası, rıhtım haritası, Selim'in yapay zekâsı, öğretici yöneticisi ve bu belgedeki 9 bölüm |
| **Dikey kesit** | Kartların son görsel tasarımı, kart klipleri, seslendirilmiş fısıltılar |

### 7.3 Test ölçütleri
- İlk kez oynayan biri prologu **hiç dışarıdan yardım almadan** bitirebiliyor mu?
- Hangi bölümde en çok takılıyor? (Takılma yardımının kaç kez tetiklendiği kaydedilir.)
- Kartlar okunuyor mu, yoksa hemen kapatılıyor mu? (Kartın ekranda kalma süresi kaydedilir.)
- Prolog sonunda oyuncu şu 6 şeyi yapabiliyor mu: çizgili bölgede çömelmek, kaydetmek, nara ile çekmek, etkisiz hâle getirip saklamak, kaza kullanmak, Plan Modu ile eşzamanlı indirmek.
