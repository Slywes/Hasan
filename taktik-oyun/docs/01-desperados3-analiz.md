# Desperados III — Detaylı Oyun Tasarımı Analizi

> Amaç: 3 karakterli, izometrik, gerçek zamanlı taktik/gizlilik oyunumuzu tasarlamadan önce türün en olgun örneğini parçalarına ayırmak.
> Not: Bu bir **referans analizidir**. Kendi oyunumuz bu mekanik ailesini kullanacak ama isimleri, karakterleri, hikâyesi, haritaları ve görsel dili **tamamen özgün** olacak.

---

## 1. Künye

| | |
|---|---|
| Geliştirici | Mimimi Games (Münih, Almanya) |
| Yayıncı | THQ Nordic |
| Çıkış | Haziran 2020 (PC, PS4, Xbox One) |
| Motor | Unity |
| Tür | Gerçek zamanlı taktik (RTT), gizlilik ağırlıklı |
| Bakış | İzometrik / serbest döndürülebilir 3D kamera |
| Konum | 2001 yapımı *Desperados: Wanted Dead or Alive*'ın öncesini anlatan hikâye |
| Puan | Metacritic (PC) **86** (61 eleştirmen) · OpenCritic **85**, %96 tavsiye · Kullanıcı 8.3 |
| Kampanya | 16 hikâye görevi + görev başına "rozet" (badge) meydan okumaları + DLC "Baron's Challenges" |
| Oynanabilir karakter | 5 (aynı anda en fazla 5) |

**Soy ağacı:** Commandos (1998) → Desperados (2001) → *Shadow Tactics: Blades of the Shogun* (Mimimi, 2016) → **Desperados III** (2020) → *Shadow Gambit* (2023). Mimimi'nin kendi ifadesiyle Shadow Tactics'in iki ilham kaynağı Commandos ve Desperados'tu. D3'ün çekirdek sistemi Shadow Tactics ile neredeyse aynı, üstüne geliştirmeler eklenmiş.

---

## 2. Tasarım Felsefesi (geliştiricinin kendi ağzından)

Yaratıcı yönetmen Dominik Abé'nin röportajından çıkan **5 temel ilke**:

1. **"Oyuncuya mümkün olan en fazla bilgiyi ver."**
   > "Oyuncular planlarının *neden* başarısız olduğunu her zaman bilsin istiyoruz."
   Görüş konileri, ses halkaları, nişan çizgileri, takviye kuvvetlerin nereden geleceği, ekran dışı düşman işaretleri... Hepsi gerçekçilikten feragat edip **okunabilirlik** için var. Bu sayede tasarımcılar "saat gibi işleyen", çok sıkı zamanlanmış düşman rutinleri kurabiliyor.

2. **Rastgelelik neredeyse sıfır, kurallar ikili (binary).**
   > "D3'te bir atış her zaman hedefi vurur. Neredeyse tüm kurallar ikilidir: bir şey ya tamamen çalışır ya hiç çalışmaz."
   Sebep: Hızlı kayıt/yükleme olduğu için rastgelelik anlamsızlaşır (oyuncu iyi zar gelene kadar yükler). **Tek rastgele kısım:** alarm/arama sırasında yapay zekânın seni arama biçimi.
   Bedeli: Denge sayılarla ayarlanamaz. Bir kuralı ya eklemen ya çıkarman gerekir.

3. **Hızlı kayıt bir özellik, hile değil.**
   Oyun, son kayıttan beri geçen süreyi gösteren bir sayaçla oyuncuyu **kayıt almaya teşvik eder**. Başarısızlığın cezası minimum olunca oyuncu deney yapar ve yaratıcılaşır. Tasarım tarafındaki sonuç şu: her an birebir yeniden üretilebilmeli, yani simülasyon **deterministik** olmalı. "Oyuncuyu kandıramazsın, her zaman ne yaptığını yeniden kurabilir."

4. **"Yarı bulmaca, yarı taktik sandbox."**
   Her seviyede bir "altın yol" ve birkaç yan yol tasarlanıyor, ama mekanikler o kadar açık ki tek çözümlü bulmaca kurmak imkânsız. Rozetler, oyuncuyu aynı haritayı farklı yaklaşımla tekrar oynamaya itmek için var. Çoğu rozet, ekip kendi testlerinde ilginç bir çözüm bulunca doğmuş.

5. **Gerçek zamanlı kal, ama durdurmaya izin ver (Showdown).**
   Bir karaktere birden fazla eylem zincirlenmesine bilerek **izin verilmemiş**:
   > "Uzun eylem zincirleri oyunu neredeyse türden çıkarıp Door Kickers gibi bir şeye çevirirdi."

---

## 3. Çekirdek Oyun Döngüsü

```
 GÖZLEM ──► PLAN ──► HIZLI KAYIT ──► UYGULAMA ──┬─► Başarı ──► temizlik (ceset sakla) ──► GÖZLEM
   ▲                                             │
   └──────────────── HIZLI YÜKLE ◄── Başarısız ──┘
```

- **Gözlem:** Düşmanın görüş konisini aç, devriye rotasını ve zamanlamasını izle, sesin nereye kadar gittiğini gör.
- **Plan:** "Kim, kimi, hangi sırayla, kim görmeden?" Birbirini izleyen düşman çiftleri en büyük engel.
- **Uygulama:** Gerçek zamanlı ya da Showdown ile senkronize.
- **Temizlik:** Cesedi taşı, çalılığa/kuyuya/dolaba sakla, bayılanı bağla. Bulunan ceset alarm demek.

Tek bir "karşılaşma" (encounter) genellikle 1–5 düşmandan oluşan bir küme. Harita onlarca kümeden oluşan bir "bulmaca kutusu". Mimimi'ye göre bu oyunların haritaları kabaca **200×200 metre**.

---

## 4. Sistemler — Teknik Ayrıntılar

### 4.1 Görüş Konisi (Viewcone): türün kalbi

Shadow Tactics'in tasarım lideri Moritz Wagner'in anlatımına göre (D3'te de aynı sistem):

| Bölge | Görünüm | Kural |
|---|---|---|
| **Koni yok** | — | Serbest alan. Düşmanlar genelde burada ölür. Oyuncu dikkat dağıtarak bu alanı yaratır. |
| **Koyu / çizgili bölge** | Taranmış desen | Sadece **çömelirken** görünmezsin. Ayağa kalkmanı gerektiren her eylem (öldürme dahil) seni ele verir. |
| **Parlak bölge** | Düz renk | Yasak bölge. Kolay zorlukta koşarak geçmek belki mümkün, eylem yapmak imkânsız. |
| **Noktalı (çalı/uzun ot)** | Noktalı | Çalının içinde emeklerken **her zaman** görünmezsin. Düşman ancak çalıya girerse bulur (bunu önce sesli duyurur). |

**Kritik tasarım kararları:**
- **Keskin kenarlar, gradyan yok.** Oyuncu piksel hassasiyetinde koninin kenarında oynayabilmeli.
- **Tüm normal muhafızların konisi aynı boyutta**, aynı açıda ve hızda döner. Zorluk seviyesi değişince de değişmez. Oyuncu kuralı bir kez öğrenir ve hep güvenir.
- **Çizgili desenin sebebi:** Yüksek zeminde ya da koninin bir kısmı engelle kesildiğinde, parlak alanla kontrast kalmayınca koyu ve açık bölgeyi ayırt etmek zorlaşıyor. Desen bunu çözüyor.
- **Aynı anda tek koni gösterilir.** Okunabilirlik için. D3 buna ek olarak bir **alan görüş modu** ekledi: bir bölgeye hangi düşmanların baktığını gösteriyor.
- **Gece seviyeleri:** Koniler daha kısa, koyu bölge çok daha geniş. Ama **ışık kaynağının aydınlattığı alan her zaman parlak bölge** sayılır. Fenerler ayrı bir taktik katmanı oluyor.
- **Koni boyutu bir denge ayarı:** Küçük koni, düşmanın dibinde görünmeden durma gibi "salakça" anlar yaratır. Büyük koni ise zorluğu, harita boyutunu ve seviye tasarımını kökten değiştirir.

**Teknik uygulama (onların yolu):** *Shadow mapping.* Düşmanın göz noktasından bir derinlik dokusu render edilir. Ana kamerada bu dokuyla "tam görüş / tamamen kapalı / çömelme mesafesi / menzil dışı" maskesi oluşturulur ve tam ekran bir geçişte boyanır. Stencil buffer ile bazı nesneler hariç tutulur, ışık bilgisi eklenir.
➡️ **Bizim için (2D izometrik web):** Grid üzerinde **raycast ile görüş poligonu** hesaplamak yeterli (2D visibility polygon / shadowcasting). Engellere bir "yükseklik" değeri verip alçak engellerin sadece çömelen karakteri gizlemesini sağlayarak koyu/parlak ayrımını kurabiliriz.

### 4.2 Tespit Anı: en çok iterasyon yapılan nokta

Bir karakter koniye girdiğinde sırayla şunlar olur:
1. **Benzersiz bir ses** çalar ("görüldün").
2. Seni gören düşmanın **konisi otomatik açılır** ve sana odaklanır. Kimin gördüğü anında belli olur.
3. **Ağır çekim** başlar.
4. Koni, düşmanın gözünden başlayarak **sarıya dolmaya** başlar. Sarı sana ulaştığında tespit gerçekleşir: ateş açar ve alarm verir. Doğrudan sarı alana girersen anında görülürsün. **Yakınsan dolum daha çabuk biter**, çünkü sarının kat edeceği mesafe kısa.

**Çöpe atılan fikirler (değerli ders):**
- *Freeze Mode:* tespit anında oyunu durdurup tek eylem izni. Bazı karakterlerde çok güçlüydü, bazılarında işe yaramıyordu. Ayrıca panikle tıklayan oyuncular istemeden eylem tetikliyordu.
- *Daire içinde ışınlanma*, *düşmandan uzağa koni içinde ışınlanma*, *geçmiş yola geri sarma:* hepsi istismara açıktı (karda ayak izi takip eden düşmanın arkasına ışınlanmak gibi) ya da kafa karıştırıcıydı.
- **Çıkarılan ders:** "Bir güvenlik ağı mekaniği tetikleniyorsa insanlar onun *her zaman* işe yaramasını bekler." Sonunda en basit çözümde karar kıldılar: ağır çekim + sarı dolum hızı ayarı.
- Geliştiricinin gelecek için önerisi: tespit ile sonuç (alarm) arasındaki süreyi uzat, oyuncu felaketi **aktif olarak durdurabilsin**. Örneğin alarma koşan muhafızı yolda indirmek.

### 4.3 Ses Sistemi
- Her eylemin bir **ses yarıçapı** var ve planlarken zeminde **mavi daire** olarak gösteriliyor. O daire içindeki düşmanlar mavi vurgulanıyor.
- Bıçakla öldürme sessize yakın, bıçak fırlatma yakın dövüşün **iki katı** ses çıkarıyor, tabanca uzaktan duyuluyor, av tüfeği tüm mahalleyi uyandırıyor.
- Ses aynı zamanda bir **araç**: yazı tura parası, ıslık gibi yetenekler bilinçli ses üretip düşmanı yönlendiriyor.

### 4.4 Düşman Durum Makinesi

```
 SAKİN ──(şüpheli ses / göz ucuyla görme / kayıp arkadaş)──► ŞÜPHELİ (sarı) ──► ARAŞTIRMA
   ▲                                                                              │
   └────────────── (zaman aşımı, bir şey bulamadı) ◄───────────────────────────────┘
                                                                                  │
 ceset bulundu / doğrudan tespit ─────────────────────────────────────────► ALARM (kırmızı)
                                                                                  │
                                                          takviye kuvvet (binalardan çıkar)
```
- **Alarm:** Bölgedeki düşmanlar tetikte, binalardan takviye çıkar. D3, **takviyelerin nereden doğacağını haritada gösteriyor**.
- **Arama fazı oyunun tek rastgele kısmı.** Oyuncu burada dinamik tepki verir, bazen şanslı bir "bedava öldürme" fırsatı bile yakalar.
- **Göreve bağlı/sabit düşmanlar:** Bazıları asla görev yerinden ayrılmaz, sadece bakış yönünü değiştirir.

### 4.5 Düşman Tipleri (karşı-oyun / counter tasarımı)

| Tip | Özellik | Kim çözer |
|---|---|---|
| **Normal muhafız** | Her yeteneğe açık | Herkes |
| **Kadın silahşör** | Flört etkilemez | Diğer yöntemler |
| **Poncho** (orta seviye) | Yerinden **ayrılmaz**. Islık, doktor çantası, flört işe yaramaz. Sadece bakışını çevirir. Kılık değiştirmeyi görmez, zihin kontrolüne açık. | Bakışını çevirtip arkadan yaklaşmak |
| **Long Coat** (elit) | Tabancalara dayanır (sadece sendeler), tuzağı fark eder, kılık değiştirmeyi görür, zihin kontrolüne bağışık, para atınca sadece kısa süre bakar | **Sadece kaslı karakter** tek vuruşta öldürür. Diğerleri önce "dizüstü çöktürüp" kırmızı süre bitmeden **yandan/arkadan** bitirmeli. |
| **Bekçi köpeği** | Kılık değiştirmeyi görür, ıslıkla çekilmez | Tuzak işe yarar |
| **Keskin nişancı / yüksekte bekleyen** | Geniş görüş alanı | Uzun menzilli silah. Öldürülen nişancı çoğu zaman fark edilmez. |
| **Siviller** (Sivil Bölgeler) | Şüpheli davranışı ihbar eder | Sivil bölge kurallarına uymak |

> 🎯 **Ana fikir:** Her düşman tipi bir ya da birkaç yeteneği **etkisiz** bırakır. Böylece oyuncu her kümede "bu sefer kimi kullanmalıyım?" diye düşünür ve takımın tamamını kullanmak zorunda kalır.

### 4.6 Showdown Modu (durdur-planla-uygula)
- Oyunu durdurur (en zor "Desperado" zorluğunda zaman yavaşlar ama akar).
- **Her karaktere tek bir eylem** atanır. Moddan çıkınca hepsi **aynı anda** gerçekleşir.
- Kullanım: birbirini izleyen 2–4 düşmanı aynı anda indirmek, beklenmedik durumda nefes almak.
- Sık kalıp: bir karakteri Showdown'da kuyruğa al, diğerini gerçek zamanlı oyna, sonra tetikle.
- Bilinen sorun: Kuyruktaki eylemler bitmeden modu yeniden açarsan iptal oluyor (eleştirmenler şikâyet etti).

### 4.7 Sivil Bölgeler (D3'ün yeniliği)
- Haritanın belirli alanlarında karakterler **serbestçe dolaşabilir**, yeter ki şüpheli davranmasınlar.
- Eylemler üçe ayrılır: **Düşmanca / Şüpheli / Nötr**.
  - Bıçakla nişan almak düşmanca sayılır, kısa sürede alarm.
  - Görülürken birini bir yere çekmeye çalışmak şüpheli sayılır ve çalışmaz.
- Siviller ve NPC'lerin konuşmalarına kulak misafiri olup yeni çözüm ipuçları alabilirsin.
- Düşmanca bölgelerde oyuncu **her zaman** düşmandır. İstisnalar: kılık değiştirmiş karakter ve zihin kontrolündeki düşman.

### 4.8 Çevresel Öldürme ("kaza")
- Asılı yükün ipini kes, balkonu yık, ata para fırlatıp tekmelettir, boğanın önüne çek...
- **Kaza görünümlü** ölümler genelde alarm yaratmaz. Hem güçlü hem tatmin edici, aynı zamanda rozetlerin önemli bir kısmı.

### 4.9 Ceset ve Esir Yönetimi
- Öldürülen ya da bayıltılıp **bağlanan** düşman bir "kanıt"tır. Görülürse şüphe ya da alarm başlar.
- Taşıma hızı karaktere göre değişir: güçlü karakter **iki ceset** taşır ve koşabilir, zayıf olanlar çömelip yavaşça sürükler.
- Saklama noktaları: çalı, kuyu, dolap, uçurum, nehir.
- Bayıltılan düşman bağlanmazsa **uyanır**. Ama saldırgan görülmediyse alarm vermeden yerine döner.

### 4.10 Kayıt Sistemi ve Görev Sonu Tekrarı
- Hızlı kayıt/yükleme her an mümkün. Ekranda **"son kayıttan beri X sn"** sayacı çıkar.
- **Görev sonu tekrarı:** Haritada tüm karakterlerin yolları ve eylemleri zaman çizelgesiyle oynatılır. Yükleme yapılmadan oynanmış "mükemmel" bir koşu gibi görünür. İlham kaynağı Age of Empires'ın maç sonu zaman çizelgesi. Uzun bir görevin ödülü ve paylaşılabilir bir hikâye.

### 4.11 Rozetler ve Tekrar Oynanabilirlik
- Her görevde ~6–8 rozet: belli sürenin altında bitir, kimseyi öldürme, kayıt almadan bitir, belirli bir karakterle bitir, belirli bir kaza öldürmesi yap...
- Görevler bitince **Baron'un Meydan Okumaları**: aynı haritalar, kısıtlı kadro ya da özel kurallarla.

### 4.12 Zorluk Seviyeleri
- Kolay / Normal / Zor / Desperado.
- Değişenler: **karakter HP'si** (ör. 4/3/2/2, güçlü karakterde 6/5/4/4), tespit dolum hızı, Desperado'da Showdown sırasında zamanın akması.
- **Değişmeyenler:** Koni boyutu ve davranışı. Kolayda öğrenilen kurallar zorda da geçerli.

---

## 5. Karakterler ve Sinerji Analizi

> İsimler sadece referans için. Bizim oyunda bu karakterler **yok**. Asıl önemli olan **rol arketipleri** ve birbirini tamamlama biçimleri.

| Rol arketipi | D3 karşılığı | Öldürücü | Bayıltıcı | Dikkat dağıtma | Özel | Kaynak sınırı |
|---|---|---|---|---|---|---|
| **Çok yönlü lider** | Cooper | Bıçak (2 sn) · **fırlatılan bıçak** (tek bıçak, geri alınmalı, 2× ses) | Yumruk | **Para**: düşman sadece *bakar*, gelmez (9 sn bekleme) | İki ayrı tabanca, iki hedef. Tırmanır, yüzer. | Mermi |
| **Nişancı / teknik** | Doc McCoy | Şırınga | Kloroform | **Doktor çantası**: düşmanı **postundan ayırır**, açınca kör eder (tek çanta) | Uzun menzil dürbünlü tabanca, **kilit açma**, iyileştirme (+2 HP, 20 sn) | Az mermi, 1–birkaç **gaz şişesi** (alan bayıltma) |
| **Kas / tank** | Hector | Balta | Yumruk | **Islık**: düşmanı **o noktaya çeker** (6 sn) | **Elitleri tek başına öldürür**, 2 ceset taşır, koşar, ağır nesneleri devirir, en yüksek HP | Tuzak (tek, geri alınır), av tüfeği (alan hasarı, çok gürültülü) |
| **Sızmacı / sosyal** | Kate | **Yok** | Tekme (3 sn, bağlayamaz) | **Parfüm**: alan körlüğü (10 sn) · **Flört**: bakışı kilitler | **Kılık değiştirme**: normal düşmanların içinde dolaşır | Sessize yakın küçük tabanca (5 mermi) |
| **Mistik / kontrol** | Isabelle | Orak (3.5 sn) | Yumruk | **Kedi**: uzaktan dikkat dağıtma | **Ruh bağı**: iki düşmanı bağlar, birine olan diğerine de olur · **Zihin kontrolü**: düşmanı yönet (her kullanımda −1 HP) | Zihin kontrolü sınırlı, kutulardan yenilenir |

### Sinerji kalıpları (en değerli kısım)
1. **Çek + Öldür:** Biri düşmanı bir noktaya çeker (ıslık), diğeri orada bekler. Ya da tuzak + ıslık tek karakterle kombo olur.
2. **Kilitle + Geç:** Biri bakışı sabitler (flört, kedi), diğeri arkadan geçer ya da öldürür.
3. **Eşzamanlı infaz (Showdown):** Birbirini izleyen 2–3 düşman aynı karede düşer.
4. **Zayıflat + Bitir:** Elit düşmanı uzaktan sendelet, yakın dövüşçü kırmızı süre bitmeden bitirsin.
5. **Bayılt + Bağla:** Bağlayamayan karakter bayıltır, bağlayabilen tamamlar.
6. **Taşıma uzmanlaşması:** Temizlik işi güçlü karaktere düşer.

### Dikkat dağıtma yeteneklerinin kademeli gücü (çok iyi bir tasarım)
```
Bakış çevirme (para) < Bakış kilitleme (flört/kedi) < Noktaya çekme (ıslık) < Postundan ayırma (çanta)
         ↑ elitler bile kısa süre bakar          ↑ poncho/elit etkilenmez
```
Her kademe daha güçlü ama daha çok düşman tipine karşı **etkisiz**.

### Hareket kısıtları da tasarım aracı
Yüzme ve tırmanma her karakterde yok. Böylece aynı harita her karakter için **farklı rotalar** sunuyor ve "kimi nereye göndereceğim" sorusu doğuyor.

---

## 6. Seviye Tasarımı

- **Büyük, açık sandbox haritalar**, birden fazla giriş noktası ve birden fazla hedef.
- **Altın yol + yan yollar** tasarlanır, ama çözüm oyuncuya bırakılır.
- **Karşılaşma kümeleri:** Düşmanlar birbirini **kapsayacak** şekilde dizilir (A, B'yi görür; B, C'yi görür). Oyuncunun ilk işi zinciri kırmak.
- **Tempo:** Güvenli alan → gergin geçiş → güvenli alan. Çalılar "nefes alma" noktaları.
- **Dikey katman:** Çatılar, balkonlar, yüksekteki nişancılar. Yükseklik görüşü genişletir.
- **Gündüz/gece varyantları:** Aynı mekanikler, farklı kurallar (ışık, kısa koni).
- **Karakter kısıtlı görevler:** Bazı görevlerde sadece 1–2 karakter var. Oyuncu her karakteri ayrı ayrı ustalıkla kullanmayı öğrenir.
- **Yerleşik tekrar oynanabilirlik:** Rozetler oyuncuyu ekibin kendi test sırasında keşfettiği çözümlere yönlendirir.

---

## 7. Güçlü ve Zayıf Yanlar

### ✅ Güçlü yanlar
- Kristal netliğinde geri bildirim (koni, ses dairesi, nişan çizgisi). Başarısızlık her zaman anlaşılır.
- Deterministik dünya + hızlı kayıt sayesinde deney yapmak ödüllendiriliyor.
- Birbirini tamamlayan karakterler. Hiçbiri tek başına yetmiyor.
- Showdown: gerçek zamanlı akışı bozmadan derin koordinasyon.
- Çevresel öldürmeler ve rozetlerle yüksek tekrar oynanabilirlik.
- Görev sonu tekrar videosu: duygusal kapanış.

### ❌ Eleştirilenler
- **Kontroller zaman zaman hantal**, yanlış tıklama ya da bir karakterin istemeden düşmanın kucağına yürümesi.
- Yol bulma (pathfinding) bazen karakteri düşman konisinden geçiriyor.
- Başarısızlık çok sık. Sabırsız oyuncuyu yorabiliyor.
- Görevler uzun (1–3 saat). Kısa oturumlar için uygun değil.
- Showdown'daki kuyruk iptali gibi küçük UX pürüzleri.
- Hikâye ve karakterler bazı eleştirmenlere "tanıdık" geldi.

---

## 8. Bizim Oyun İçin Çıkarımlar (3 karakter)

### 8.1 Korunacak ilkeler
1. **Maksimum bilgi:** koni (çizgili çömelme bölgesi), ses dairesi, nişan çizgisi, takviye noktaları.
2. **İkili kurallar + determinizm:** isabet %100, sabit zaman adımlı simülasyon (kayıt/yükleme birebir aynı sonucu versin).
3. **Hızlı kayıt + kayıt sayacı.**
4. **Showdown benzeri durdurma modu**, karakter başına **tek eylem**.
5. **Düşman tipleri = yetenek sayaçları.**
6. **Sarı dolum + ağır çekim** ile tespit anı.

### 8.2 5 → 3 karakter: ne değişir?
5 karakterlik rolleri 3 karaktere **sıkıştırmak** gerekiyor. Önerilen üçgen (isim ve tema henüz yok, sadece arketip):

| | **A — Kas / Öncü** | **B — Göz / Nişancı-Teknisyen** | **C — Gölge / Manipülatör** |
|---|---|---|---|
| Öldürme | Yakın dövüş (elitleri tek vuruşta öldürebilen **tek** kişi) | Uzun menzilli sessiz atış (çok az mermi) | Sessiz yakın dövüş (hızlı) + fırlatılan, geri alınması gereken bıçak |
| Bayıltma | Yumruk | Uzaktan bayıltıcı (dart/gaz, sınırlı) | Tekme ya da boğma |
| Dikkat dağıtma | **Çekme**: ses çıkarıp noktaya çağırma | **Postundan ayırma**: yem/nesne bırakma | **Bakış kilitleme / çevirme** + kılık değiştirme |
| Özel | 2 ceset taşır, ağır nesne, tuzak | Kilit açma, iyileştirme, yüksekten görüş | Tırmanma/yüzme, kılık değiştirme, kaza tetikleme |
| Zayıflık | Yavaş, gürültülü, tırmanamaz | Yakın dövüşte zayıf, ceset taşıması yavaş | Düşük HP, elitlere karşı çaresiz, kılık elit/köpekte işe yaramaz |

**Kontrol listesi:** Her düşman tipi en az bir karakteri etkisiz bıraksın, ama hiçbir küme **çözümsüz** olmasın. Her ikili (A+B, A+C, B+C) kendi başına güçlü bir kombo üretebilsin.

### 8.3 Önerilen düşman seti (başlangıç)
1. Normal muhafız (devriye / sabit)
2. Orta seviye (yerinden ayrılmaz, sadece bakış çevirir)
3. Elit (sadece A öldürür, diğerleri zayıflatıp bitirebilir)
4. Köpek (kılığı görür, kokuyla iz sürer)
5. Siviller (sivil bölgelerde ihbar eder)

### 8.4 Teknik öneri (bu repo web projeleri içerdiği için)
- **Platform:** Tarayıcı (HTML5 Canvas / WebGL). Önerilen: **TypeScript + Phaser 3** ya da saf Canvas + kendi motorumuz.
- **İzometrik grid:** 2:1 dimetrik karolar, karo başına yükseklik ve engel tipi (alçak → sadece çömelen gizlenir, yüksek → tamamen kapatır, çalı → içindeyken görünmezlik).
- **Simülasyon:** Sabit tick'li (ör. 20–30 Hz), deterministik, **render'dan bağımsız**. Kayıt = tüm dünya durumunun JSON serileştirmesi. Bu aynı zamanda görev sonu tekrarını da bedavaya getirir (eylem kaydı).
- **Görüş:** Koni açısı ve menzili ile grid üzerinde raycast/shadowcasting, çömelme mesafesi ayrı bir yarıçap.
- **Yol bulma:** A* (izometrik grid üzerinde), koniden kaçınan "güvenli yol" önizlemesi (D3'ün eleştirilen yanını düzeltmek için).
- **Yapay zekâ:** Durum makinesi (Sakin → Şüpheli → Araştırma → Alarm) + devriye yolları (waypoint, bekleme süresi, bakış yönü).

### 8.5 MVP (ilk oynanabilir sürüm) kapsamı
- [ ] İzometrik harita render + kamera kaydırma/zoom
- [ ] 3 karakter seçimi, tıkla-yürü, çömelme
- [ ] 1 düşman tipi: devriye + görüş konisi (çizgili bölge) + sarı dolum
- [ ] Yakın dövüş öldürme + ceset taşıma/saklama
- [ ] Ses dairesi + 1 dikkat dağıtma yeteneği
- [ ] Alarm durumu
- [ ] Hızlı kayıt/yükleme (F5/F9)
- [ ] Showdown modu (tek eylem/karakter)
- [ ] 1 küçük test haritası, 1 hedef (ör. bir kişiye ulaş, bir eşyayı çal)

---

## 9. Karar Verilmesi Gerekenler (senin cevabın lazım)

1. **Tema/dönem:** Vahşi Batı'dan farklı, özgün bir dünya. Örnek fikirler: Osmanlı dönemi kaçakçı çetesi, 1920'ler İstanbul'unda casuslar, fantastik bir çöl krallığı, yakın gelecek / siberpunk...
2. **Platform:** Tarayıcı (web) mı, ileride Steam/masaüstü mü? (Web ile başlayıp Electron ile masaüstüne taşınabilir.)
3. **Görsel stil:** Piksel art mı, 2D çizim (vektör) mi, 3D render edilmiş sprite mı?
4. **Karakterlerin kimliği:** İsimler, hikâyeler, 3 arketipin tema içindeki karşılığı.
5. **Gizlilik ağırlığı:** Ölümcül olmayan yolla da tamamen bitirilebilsin mi?

---

## Kaynaklar

- Dominik Abé röportajı — *Designing the real-time stealth and combat of Desperados III*, Game Developer: https://www.gamedeveloper.com/design/designing-the-real-time-stealth-and-combat-of-i-desperados-iii-i-
- Moritz Wagner — *Game Design Deep Dive: Dynamic detection in Shadow Tactics*, Game Developer: https://www.gamedeveloper.com/design/game-design-deep-dive-dynamic-detection-in-i-shadow-tactics-i-
- Gamepressure Desperados 3 rehberi (karakter sayfaları, Long Coat, SSS): https://www.gamepressure.com/desperados-iii/
- GamesRadar — Showdown Mode: https://gamesradar.com/desperados-3s-showdown-mode-takes-tactics-to-the-next-level
- PC Gamer incelemesi: https://www.pcgamer.com/desperados-3-review
- GameSpot incelemesi: https://www.gamespot.com/reviews/desperados-3-review-revolvers-and-redos/1900-6417500/
- Shacknews incelemesi: https://shacknews.com/article/118611/desperados-3-review-quickest-save-in-the-west
- Metacritic: https://legacy.prod.metacritic.com/game/pc/desperados-iii · OpenCritic: https://opencritic.com/game/9421/desperados-iii
- GDC Vault — *Shadow Tactics Postmortem: Commandos with Ninja*: https://www.gdcvault.com/play/1025239/

> Rakamsal değerler (bekleme süreleri, HP, mermi) topluluk rehberlerinden alınmıştır, yamalarla değişmiş olabilir.
