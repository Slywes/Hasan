# Ready or Not: Gece Görüşü (NVG) Sistemi Analizi (Unity HDRP'de özgün bir NVG efekti için)

**Kaynaklar hakkında:** En sağlam kaynak, Steam News API'den çekilen resmî yama notları ve geliştirme günlükleri (244 duyuru, 2021-03 ile 2026-11 arası). readyornot.wiki.gg'nin NVG sayfası bir taslak (stub), birkaç cümleden ibaret. Nexus Mods doğrudan erişimi engelledi (403), mod açıklamaları Wayback Machine arşivinden okundu. Steam tartışmaları yaş doğrulaması çerezleriyle okundu. Reddit bu oturumdan erişilemedi. YouTube'dan yalnız resmî videonun başlığı alındı, video izlenmedi. Bu yüzden görüntünün sayısal değerleri (gren miktarı, halo yarıçapı vb.) oyundan ölçülmedi, tahmin.

**Etiketler:** **[Resmî]** = VOID yama notu veya geliştirme günlüğü · **[Wiki]** = readyornot.wiki.gg · **[Topluluk]** = Steam forumu, rehber siteleri · **[Mod]** = Nexus mod açıklaması · **[Belirsiz]** = doğrulanamadı · **[Öneri]** = belgelenmiş bir bilgi değil, bizim oyun için tasarım önerim.

---

## 0. Kısa özet

- NVG, yüklemede kask seçildikten sonra açılan bir **"Mount" (başlık montajı)** yuvası. Seçenekler: standart çift tüp NVG (PVS-31 görünümlü), **GPNVG** (dört tüp, "quad nods") ve topluluğa göre bir **PVS-7**. **[Wiki][Resmî][Topluluk]**
- Görüntü tam ekran değil, **tüp maskeli**. Aralık 2024'teki Dark Waters güncellemesiyle maske yenilendi: çerçeve kafa hareketiyle kayıyor, kamera biraz öne alınıp FOV daraltılıyor, GPNVG daha geniş ve "dikiş yerleri hafif bozuk" panoramik bir görüntü veriyor. **[Resmî]**
- Renk: **yeşil veya beyaz fosfor**. Bu seçenek önce Ayarlar'daydı (Mart 2022), sonra yüklemede NVG seçerken yapılır oldu. **[Resmî][Topluluk]**
- Teknik yaklaşım: pozlama/kazanç eğrisi ("auto-gating"), fosfor LUT'u, overlay malzemesi (tüp içi yansımalar) ve çok düşük yoğunluklu görünmez bir "NVG spotlight". Gerçek bir kızılötesi spektrum simülasyonu yok. **[Resmî][Mod]**
- NVG açıkken **yakındaki nesneler ve nişangâhlar/gez-arpa bulanık**. NVG uyumlu holografik nişangâh (EXPS3) bu bulanıklığı azaltıyor. **[Resmî]**
- IR: PEQ-15 / MAULT IR lazer yalnız NVG ile görünüyor. Kasklarda ve üniformalarda IR strobe var. Dost tanıma için takım renkli kimyasal ışık çubukları ve IR alarm tuzakları var. **[Resmî][Wiki]**

---

## 1. Görüntü

### 1.1 Maske / tüp şekli
- **Tam ekran değil.** 2022'den beri "overlay malzemesi" var. Ocak 2022 notu: *"Updated overlay material to show inner screen reflections/lighting"*. Yani maske, tüpün iç yüzeyindeki yansımaları da gösteriyor. **[Resmî]**
- **Çift tüp (binoküler):** koyu, vinyetli bir tüp çerçevesi var. Vol. 79 (Ekim 2024): *"The dark vignetted tube outline now shifts according to your movements, resembling the NVGs hanging out in front of your character's eyes. Simultaneously, your camera's view is slightly adjusted forward and FOV tightened."* **[Resmî]**
  - Anlamı: maske ekrana sabit değil. Kafa ve silah hareketinde hafif gecikmeyle (lag/sway) kayıyor. Ayrıca kamera FOV'u açıkça daralıyor.
- **GPNVG (dört tüp):** *"increased real-world FOV and a dynamic imitation of how the images between each peripheral tube would be digitally stitched together, with slight distortion."* **[Resmî]** Bir oyuncu bunu "quad nods now have a 'tritube' look" diye tarif ediyor. Yani orta bölge ve iki yan tüp ayrı ayrı seçiliyor. **[Topluluk]**
- **Ultrawide:** GPNVG overlay'inin geniş ekranda gerilmesi Temmuz 2025'te düzeltildi. **[Resmî]**
- **Tek tüp (PVS-14 tarzı monokül) yok.** Oyuncular istedi. Mod 1884 bu yüzden "Monocle overlay" seçeneği ekledi: *"Mono restricts your view to a claustrophobic 40° monocular tube"*. **[Topluluk][Mod]**
- **Kenar kararması:** sayısal bir değer yok. Görüntülerden ve tariflerden anlaşılan şu: tüp dışı tamamen siyah, kenar geçişi yumuşak bir vinyet. **[Belirsiz]**

### 1.2 Renk
- **Yeşil fosfor ve beyaz fosfor** (beyaz-mavimsi). Ocak 2022: *"New LUTs for green and white phosphor options"*. Mart 2022: *"NVG Phosphor display option (Green or White)"*. **[Resmî]**
- Seçenek **Ayarlar'dan yüklemeye taşındı**. 2023 sonunda hâlâ "Graphics" altındaydı. Aralık 2024'te bir oyuncu şöyle diyor: *"it's when you select nightvision goggles themselves now. Not in the options."* **[Topluluk]**
- Varsayılan yeşil. Mod 1884, "default green phosphor setting"i değiştirdiğini söylüyor. Bir oyuncu da "Nuclear Nickolodeon Green"de kaldığından yakınıyor. **[Mod][Topluluk]**
- Bazı oyuncular amber (kehribar) renk istedi ("en az baş ağrısı yapan"). Oyuna eklenmedi, Jug's ReShade modu ekledi. **[Topluluk][Mod]**

### 1.3 Kazanç, pozlama, beyazlama
- **Auto-gating:** Ocak 2022: *"Tweaked exposure curve for better 'auto-gating' in extreme light conditions"* ve *"Several tweaks to reduce blinding the player"*. **[Resmî]**
- Wiki: *"vision washes out more as the object or area you're looking at gets brighter"*. Yani bakılan bölge parladıkça görüntü beyazlıyor. **[Wiki]**
- **Işık verisi yetersiz kaldığında**: *"Re-enabled NVG spotlight with extremely low intensity to take care of fringe cases where there's not enough light data"*. NVG açıkken kameradan görünmez, çok zayıf bir dolgu ışığı yakıyorlar. Böylece tam siyah alanlarda "yükseltilecek ışık yok" sorunu yaşanmıyor. **[Resmî]** (Bizim için önemli bir teknik ipucu.)
- **Açılışta parlaklık:** bir oyuncu, NVG ilk açıldığında parlak başlayıp "ısınma" gibi ayarlandığını söylüyor. **[Topluluk]**
- **Tarihî hata:** 2022'de otomatik kazanç zamanla karardı ve bir etkileşimle sıfırlandı (*"NVG's get darker and darker, until I interact with something"*). Bazı haritalarda da aşırı parlaktı (Gas Station, Crack House). **[Topluluk]**
- Dark Waters (Aralık 2024): *"Improved NVG effects and GPNVG overlay"* ve *"Fixed various DLSS related issues affecting NVGs and scopes"*. **[Resmî]** Bir mod yapımcısı bu güncelleme için şunu söylüyor: *"Void has done a great job in overlay, auto-gating SFX and camera offset details"*. Demek ki auto-gating'in **sesi** de var. **[Mod]**

### 1.4 Gren, keskinlik, bloom/halo
- **Gren:** oyuncular "grainy green night vision" diyor, yani gren var. Yoğunluğu belgelenmemiş. **[Topluluk][Belirsiz]**
- **Keskinlik/yakın bulanıklık:** Wiki: *"Objects too close to the user may appear blurred."* Vol. 79: *"added blurring to nearby obstacles and your weapon's optics/ironsights while NVGs are enabled."* **[Wiki][Resmî]**
- **Bloom/halo:** resmî notlarda halo için ayrı bir madde yok. Gunfighter NVG modunun "Better Bloom Suppression" eklemesi, vanilla oyunda ışık kaynaklarında belirgin bir bloom olduğunu gösteriyor. **[Mod][Belirsiz]**
- **Sintilasyon, petek deseni, fosfor iz kalıcılığı:** hiçbir kaynakta geçmiyor. Büyük olasılıkla yoklar. **[Belirsiz]**

---

## 2. Teçhizat

### 2.1 Nasıl takılıyor
- Yükleme > Başlık (Headwear) > **Mount**. Bu yuva yalnız kask seçilince açılıyor. **[Wiki]** Bir oyuncunun tarifi: *"Loadout > Helmet > Mount > GPNVGS"*. **[Topluluk]**
- 1.0 (Aralık 2023): karakter özelleştirmeye NVG ve gaz maskesi eklendi. **[Resmî]**
- Vol. 79/80 (2024): NVG artık gaz maskesi, flaş gözlüğü ve balistik maskeyle **birlikte** takılabiliyor (*"forcing players to pick between whether to take NVGs or a gas mask ultimately seemed unnecessarily limiting"*). **[Resmî]**

### 2.2 Açma/kapama ve animasyon
- Klavyede varsayılan tuş **N** (topluluk tuş listesi). 1.0 dönemi bir Xbox rehberinde **D-pad yukarı basılı tut**. **[Topluluk]** ReShade mod talimatı da "press N to enable/disable" diyor. **[Mod]**
- Animasyon: NVG kasktan indiriliyor ("pulling their NVG down", 1.0 Hotfix #3). Kalkanla indirme animasyonu düzeltildi (Ağu 2024). Kimyasal ışık bırakma ve NVG için yeni FP animasyonlar geldi (Temmuz 2025). **[Resmî]**
- Ses: Şubat 2022'de *"New NVG toggle sound (Tacticool)"*. Ayrıca auto-gating sesi var. **[Resmî][Mod]**
- Yapay zekâ SWAT üyeleri de NVG indirebiliyor. **[Resmî]**

### 2.3 NVG türleri
| Tür | Görünüm | Oyun içi fark | Kaynak |
|---|---|---|---|
| Standart NVG | Çift tüp. Haziran 2022'den beri PVS-31 NT modeli | Dar, binoküler maske | [Resmî] |
| GPNVG (siyah, Wilcox montaj) | Dört tüp | Aralık 2024'ten beri daha geniş FOV ve "dikiş" bozulması | [Resmî][Topluluk] |
| GPNVG Tan | Supporter Edition'a özel. MATBOCK Tarsier Eclipse odak kapağı seçilebiliyor | GPNVG ile aynı | [Topluluk][Mod] |
| PVS-7 | Tek objektif, iki göz merceği (pseudo-binoküler) | Topluluk sitesine göre 18 ana görev bitince açılıyor. Overlay farkı belgelenmemiş | [Topluluk][Belirsiz] |

- **Önemli tarihçe:** 1.0 ile Aralık 2024 arasında GPNVG'nin **yalnız kozmetik** olması eleştirildi (*"It's purely cosmetic"*, *"Maybe in the future gpnvgs... will give different fields of view"*). Rusça bir yoruma göre Erken Erişim'de GPNVG daha geniş bir görüş veriyormuş, 1.0'da sıradanlaşmış. Dark Waters güncellemesi farkı geri getirdi. **[Topluluk][Resmî]**

---

## 3. Kızılötesi (IR)

- **IR lazer:** PEQ-15 ve MAULT. Wiki: *"An infrared targeting laser visible only under night vision goggles."* Görünür lazer için: *"visible to the naked eye. Ineffective at longer ranges due to projecting only a small dot."* **[Wiki]**
  - Mart 2026 (v1.4): aynı anda birden çok ray eki takılabiliyor (fener ve lazer). PEQ-15 görünür ve IR lazer arasında geçiş yapabiliyor. *"Fixed being unable to turn off IR lasers without active NVGs"* düzeltmesi de var. **[Resmî]**
  - Aralık 2024: IR ışını gökyüzüne nişan alınca geride kalıyordu, düzeltildi. **[Resmî]**
- **IR fener/aydınlatıcı:** oyuncunun kullanabildiği ayrı bir IR fener bulunamadı. Tek örnek, NVG'nin görünmez "spotlight"ı. **[Belirsiz]**
- **IR strobe:** Haziran 2022: *"IR strobes and reflective patches added to SWAT uniforms and helmets"*. Nisan 2022'de "functioning IR strobes" olan kask varyantları gösterildi. Yalnız NVG ile mi göründüğü belgelenmemiş. Gerçekte öyle. **[Resmî][Belirsiz]**
- **Kimyasal ışık çubuğu:** yere bırakılabiliyor ve atılabiliyor. Aralık 2024'te *"Added team-colored chemlights to improve friendly SWAT identification."* Ağustos 2024'te *"Fixed chemlights being too dim on some levels due to eye adaptation"* düzeltildi. Yani göz uyumu (pozlama) kimyasal ışığı da etkiliyor. **[Resmî]** Bir oyuncu, yerdeki kimyasal ışığın tavandaki floresandan daha güçlü göründüğünden yakınmış (2022). **[Topluluk]**
- **IR tuzakları:** IR alarm tuzağı (v1.4 Boiling Point ve sonrası, Mission Editor'de seçilebiliyor). Wiki: *"not lethal, but they alert suspects… Can only be seen with Night Vision Goggles on."* **[Wiki][Resmî]** NVG'ye sırf görsel değil, oynanışsal bir gerekçe veren güzel bir tasarım.
- **Dost tanıma:** takım renkli kimyasal ışık, sırt plakasında isim etiketi ve IR strobe/yansıtıcı yamalar. **[Resmî]**

---

## 4. Oynanış etkileri

- **Nişangâh/dürbün:** NVG açıkken optikler ve gez-arpa bulanık. Holografik nişangâhlar (EXPS3) daha net. Geliştirici bunu açıkça bir denge unsuru yaptı: *"Can't aim as well without canting your weapon anymore"*. Yani namluyu yatırıp IR lazerle nişan almak teşvik ediliyor. **[Resmî]**
  - 2022'de büyütmeli dürbünler de bulanıktı ve "bug mı?" diye soruldu. Gerçek NVG kullanıcıları bunun gerçekçi olduğunu söyledi: NVG sonsuza odaklıdır, yakın nesneler bulanık görünür, en iyi seçenek red dot veya holografik nişangâhtır. **[Topluluk]**
- **Fener:** ayrı bir "NVG ile fener beyazlatır" mekaniği belgelenmemiş. Auto-gating eğrisi ve "reduce blinding" ayarları genel olarak parlak ışığa karşı. Oyuncular feneri gene de yararlı buluyor. Bazıları fenerin NVG açıkken de yararlı olmasını istiyor. **[Resmî][Topluluk][Belirsiz]**
- **Flaş bombası:** NVG açıkken daha kötü kör ettiğine dair resmî ya da topluluk kaynağı **bulunamadı**. **[Belirsiz]**
- **Yapay zekâ ve görünürlük:** oyuncular, şüphelilerin görünür lazeri ve feneri pek fark etmediğini, bu yüzden IR'nin taktik avantajı az olduğunu söylüyor. Mart 2026'da da bir oyuncu "düşmanlar ışıktan bağımsız görüyor, NVG'nin anlamı ne?" diye sormuş. Temmuz 2025'te "AI flashlight detection" düzeltildi. **[Topluluk][Resmî]** *Ders: NVG ve IR'nin değeri, yapay zekânın görünür ışığa tepki vermesine bağlı.*
- **Performans:** 2022'de bir oyuncu NVG açınca FPS'in arttığını, fener açınca düştüğünü bildirmiş. **[Topluluk]**
- **Ses:** "tacticool" açma/kapama sesi ve auto-gating sesi var. **[Resmî][Mod]**

---

## 5. Topluluk görüşü ve modlar

### 5.1 Beğenilenler
- Karanlık haritalarda NVG "harika" bulunuyor (*"Night Vision Goggles. Use them. They're great."*). **[Topluluk]**
- Beyaz fosfor çok tutuluyor (*"White phos is based"*, *"I greatly prefer the white one"*, *"easier on my eyes vs the default green"*). **[Topluluk]**
- Dark Waters sonrası overlay, auto-gating sesi ve kamera ofseti bir mod yapımcısından övgü aldı. Yapımcı eski "Improvement" modunu gereksiz bulup "Adjustment" modu yaptı. **[Mod]**
- Ultrawide GPNVG desteği sevinçle karşılandı. **[Topluluk]**

### 5.2 Eleştirilenler
- Oyunda parlaklık/gama ayarı yok, haritalar "çok karanlık" (2022–2023). Çözüm olarak NVG öneriliyor. **[Topluluk]**
- Otomatik kazancın kararıp kalması, harita başına tutarsız parlaklık (2022). **[Topluluk]**
- GPNVG'nin kozmetik olması (2023–2024). **[Topluluk]**
- Erken dönemde çevresel görüşün fazla açık olması: *"the peripheral should be reduced if not greatly reduced, no need to dumb down!"* Monokül, binoküler ve panoramik seçenek istendi (Ocak 2022). **[Topluluk]**
- 2026: *"All it does is change the color of my screen, it barely does anything to intensify the light."* Başka biri "Works fine for me" diyor. Ayara veya hataya bağlı olabilir. **[Topluluk][Belirsiz]**
- Nişangâh bulanıklığı bazılarına göre fazla: *"the Lines of the Scope are also super blurry"*. Büyütmeli görüntü bulanık olabilir ama retikül net kalmalı deniyor. **[Topluluk]**

### 5.3 Modlar ne değiştiriyor (= oyuncular neyi daha iyi buluyor)
| Mod | Değişiklik | Çıkarım |
|---|---|---|
| **Night Vision Improvements** (1884, Dumbledore) | Varsayılan yeşili CoD MW2019 tarzı daha soğuk/beyaz bir tona çeviriyor. Göz uyumu (eye adaptation) değerlerini "daha tutarlı karanlık ortam" için değiştiriyor. GPNVG-18 (~90°) ve Monokül (~40°) overlay'leri. **PIP** sürümü: NVG yalnız tüp içinde, **çevre görüşü renkli ve çıplak gözle** | Tutarlı kazanç, gerçekçi FOV seçenekleri, tüp dışında çıplak göz isteniyor |
| **Gunfighter NVG Adjustment v2.1** (5118) | *"faster Automatic Brightness Control / better Auto-Gating"*, gündüz kapağıyla parlak ortamda normal görüntü, *"Better Bloom Suppression"*, *"More close up blur"*, P45 beyaz fosfor renk alternatifleri (*"P45 rengi üretici ve partiye göre farklılık gösterir"*) | Gerçek tüpler milisaniyede tepki verir, oyuncu daha hızlı kazanç ve daha az bloom istiyor |
| **Simulated Night Vision ReShade** (2319) | Gerçek tüplere göre renk derecelendirmesi, **40° FOV** (*"expect to bump into things and feel a bit claustrophobic"*), gövde yansımaları ve lens parlamaları, parlak kaynaklarda bloom, isteğe bağlı termal (ECOTI) overlay | Simülasyon seven kitle dar FOV'u ve klostrofobiyi kabul ediyor |
| **Jug's Fast NVG ReShade** (1890) | Amber, yeşil, kırmızı ve beyaz renkler. Binoküler (dar) ve dört tüp (panoramik) overlay. **"Static and Noise overlays"** (ekran grenini ve paraziti taklit ediyor). Renk dengesi | Vanilla'da gren/parazit az bulunmuş olabilir. Amber talep görüyor |
| PostFX (1014) | Insurgency Sandstorm'un NVG post-process malzemeleri | Sandstorm'un NVG görünümü referans alınıyor |
| "Fullscreen NVG Rework" | Overlay'i tamamen kaldırıyor | Bir kesim maskeyi sevmiyor. **Maske kapatma seçeneği erişilebilirlik için değerli** |

---

## 6. Gerçek dünya karşılaştırması (kısa)

- **FOV:** PVS-14 ve PVS-31 ~**40°**, iki tüp büyük ölçüde örtüşür. Bu yüzden binoküler görüş, monoküle göre pek genişlemez. GPNVG-18 ~**97°** (iki orta tüp ileri bakar, iki dış tüp yanlara açılır). Dörtlü gövde de geniş olduğu için çevre görüşünü kapatır.
- **Sintilasyon:** düşük ışıkta rastgele, kıvılcım gibi parlayan beneklerden oluşan "kar". Işık azaldıkça artar. Oyunların neredeyse hepsi bunun yerine düz film grenini kullanır.
- **Halo:** parlak nokta kaynakların etrafında belirgin kenarlı bir disk/halka (Gen3'te iyon bariyeri yüzünden daha büyük). Yumuşak bir "bloom" değildir, kaynağın boyutundan bağımsız ve nispeten sabit yarıçaplıdır.
- **Petek deseni (honeycomb, fixed-pattern noise):** mikrokanal plakasının altıgen yapısı. Ancak yüksek ışıkta, hafifçe görülür.
- **Kenar bozulması:** tüp kenarına doğru hafif bükülme ve keskinlik kaybı. Kenarda vinyet olur, bazen hafif yastık (pincushion) bozulması.
- **Otomatik kazanç ve gating:** ABC (otomatik parlaklık kontrolü) ve autogating, parlak ışıkta milisaniyeler içinde tüm görüntünün kazancını düşürür. Sonuç: aydınlık bir kapıya dönünce görüntü bir anda "düzleşir", gölgeler kaybolur.
- **Düşük ışıkta gren artışı:** ışık azaldıkça sinyal-gürültü oranı düşer, görüntü grenlenir ve kontrastı kaybolur.
- **Fosfor iz kalıcılığı:** P43 ve P45'in sönme süresi ~1–1,5 ms, hareket izi neredeyse yok. Hareket izi (streak) eski P20/P22 ve Gen1'e özgü. Bu yüzden **iz efekti abartılmamalı**.
- **Odak:** NVG sonsuza odaklanır, yakın nesneler (silah, eller, haritalar) bulanık görünür.
- **Renk:** P43 yeşil (~545 nm tepe). P45 beyaz (hafif mavi-gri, "soğuk"). Laboratuvar performansı aynı, seçim operatöre kalmış. ABD'nin yeni askerî alımları P45 istiyor.
- **Gündüz kapağı ve hasar:** tüp gündüz ışığından zarar görebilir. Gerçekte gündüz kapağı veya odak kapağı kullanılır.

---

## 7. Bizim NVG efektimiz için somut ayar önerileri **[Öneri]**

> Hedef: Ready or Not'un "maskeli, hareketle kayan tüp, auto-gating sesi, yakın bulanıklık" hissini almak, oyunların genelde atladığı gerçek kusurları (sintilasyon, sert halo, petek deseni) **ölçülü** eklemek. İsim, varlık ve LUT kopyalanmayacak.

### 7.0 Bodycam çerçevesiyle ilgili tasarım kararı
- Bizim oyun bodycam bakış açısında. Gerçek bir göğüs kamerası NVG tüpünden görmez. Önerim şu:
  - **Varsayılan:** NVG indirildiğinde görüntü "göz/tüp" görüntüsüne geçsin (oyun hissi için). Bodycam'in balık gözü bozulması ve zaman damgası tüp maskesinin **dışında**, ekran katmanında kalsın.
  - **Alternatif stil seçeneği:** "Bodycam IR modu". Tüp maskesi olmasın, tam ekran tek renkli (siyah-beyaz, hafif mavi) görüntü, kameranın kendi IR LED halkasının menzili ~8–10 m, kenar parlaması ve ağır sıkıştırma ile JPEG/H.264 bloklanması olsun. Bu daha "found footage" bir his verir. Prototipte ikisini de deneyin.

### 7.1 Maske tipi
| Mod | Varsayılan mı | Maske | Görünen alan | Kamera FOV etkisi |
|---|---|---|---|---|
| **Çift tüp (binoküler)** | **Evet** | İki daire, %75 örtüşme (yatay "fıstık"/8 şekli). Dikey çap ekran yüksekliğinin **%92'si** | ~40–45° algılanan | Oyun FOV'unu **%12** daralt (örn. 90° → 79°). Kamerayı 2–3 cm öne al |
| Tek tüp (monokül) | Hayır | Tek daire, sağ göz. Sol tarafta karanlık ve bulanık çıplak göz görüntüsü (sahne parlaklığı ×0.15, 8 px blur, renkli) | ~40° | FOV %15 daralt |
| Dört tüp (panoramik) | Hayır (açılabilir) | Ortada iki örtüşen daire ve iki yan tüp. Birleşimde yatay ~%95 genişlik. Dikiş çizgilerinde 1–2 px koyu şerit ve **%2–3 yerel varil bozulması** | ~90° algılanan | FOV daraltma yok (en fazla %3) |
| Erişilebilirlik: maskesiz | Ayar | Yalnız kenar vinyeti (yoğunluk 0.45) | Tam ekran | Yok |

- **Kenar:** daire kenarında **%3 yumuşak geçiş** (feather, çapa göre), dışarısı **#000000**. Tüp içinde kenara doğru ek bir radyal vinyet: merkezden %70 yarıçapta başlasın, kenarda parlaklık **×0.55**.
- **Kenar bozulması:** iç yarıçapın son %15'inde **yastık bozulması k = 0.04** ve 1.5 px ek blur.
- **Tüp içi yansıma:** kenarda ince bir halka (yarıçapın %96–100'ü), sahnedeki ortalama parlaklığın **%6'sı** kadar parlak. Ready or Not'taki "inner screen reflections" fikrinin özgün bir karşılığı.
- **Sway/lag:** maske, kamera dönüşüne **0.08 s gecikmeli**, en fazla ekran yüksekliğinin **%1.5'i** kadar kaysın. Yürürken 1.8 Hz, ±%0.4 dikey sallanma.

### 7.2 Renk (fosfor eşleme)
Önce sahne ışıklığı (luminance) hesaplanır, sonra 3 noktalı bir gradyan haritasıyla renklenir (gölge, orta ton, parlak).

| Fosfor | Gölge (L≈0) | Orta ton (L≈0.45) | Parlak (L≈1) | Not |
|---|---|---|---|---|
| **Beyaz (P45-benzeri)**, **varsayılan** | `#05080C` | `#7C8C98` | `#EEF5FF` | Hafif soğuk mavi-gri. Gölge saf siyah değil |
| Yeşil (P43-benzeri) | `#020A03` | `#3E9A48` | `#D2FFC4` | Parlaklar sarımsı-açık yeşile kaysın, saf `#00FF00` kullanılmasın |
| Amber (erişilebilirlik) | `#0A0601` | `#A06A22` | `#FFE2B0` | Ready or Not'ta istenip verilmemiş |

- **Siyah seviyesi:** çıkışta en düşük değer **0.015** olsun (EBI, yani tüpün karanlıkta bile hafif parlaması).
- **Kontrast:** orta ton gamma'sı **0.85**. Doygunluk 0. Renk tamamen gradyandan gelir.
- Renk seçimi Ready or Not'taki gibi **yüklemede NVG'ye bağlı** olsun. Ayrıca Ayarlar'da "kişisel tercih her zaman öncelikli" seçeneği olsun.

### 7.3 Kazanç ve auto-gating davranışı
- **Model:** `L_out = 1 - exp(-gain * L_scene)`. Yumuşak doygunluk sayesinde parlak alanlar beyazlar ama kesik kesik patlamaz.
- **Hedef:** tüp içindeki ortalama log-ışıklığın **0.35** civarında tutulması (HDRP'de Exposure = Automatic Histogram, %40–%90 aralığında ölçüm, ağırlıklandırma tüp maskesiyle yapılsın).
- **Gain sınırları:** EV olarak **+2 … +9** (çıplak göz pozuna göre). Alt sınır, NVG'nin her zaman çıplak gözden belirgin biçimde iyi olmasını garanti eder. Bu, 2026'daki "renk değiştirmekten öte bir şey yapmıyor" şikâyetine çare.
- **Tepki hızları:** parlaklığa karşı (kazanç düşürme) **hızlı, ~0.12 s**. Karanlığa dönüşte (kazanç artırma) **0.6–0.8 s**. Kazanç hiçbir zaman sürüklenmesin. Sabit sahnede 2 sn içinde kesin olarak otursun (2022'deki "giderek kararma" hatasından ders).
- **Gating anı:** kazanç **0.3 sn'de 2 EV'den fazla** düşerse:
  - kısa ve kısık bir "tık/vızıltı" sesi çalınsın (Ready or Not'taki auto-gating SFX karşılığı),
  - 1–2 karelik hafif bir parlaklık titremesi olsun (yoğunluk %8).
- **Açılış ısınması:** NVG açılınca 0.35 sn boyunca kazanç %140'tan %100'e insin. Bunun üstüne 0.15 sn yeşil/beyaz bir "parlama" binsin.
- **Görünmez dolgu ışığı:** NVG açıkken, yalnız sahibine görünen bir **Spot Light** yansın. Açı 70°, menzil 12 m. Yoğunluk, karanlık bir odada ortalama L'yi ~0.05'e çıkaracak kadar düşük olsun. HDRP'de Light Layer "NVGOnly" kullanılsın ve yalnız yerel oyuncuda etkin olsun. (Ready or Not'un "NVG spotlight" çözümü. İsteğe bağlı bir IR aydınlatıcı eklentisiyle 25 m'ye çıkabilir.)
- **Harita kalibrasyonu:** her seviyede bir "NVG gain çarpanı" (0.7–1.3) Volume override'ı olsun. Ready or Not'taki "bazı haritalarda aşırı parlak" sorununu önler.

### 7.4 Gren, sintilasyon, petek deseni
- **Gren (temporal, ışığa bağlı):** genlik `σ = lerp(0.18, 0.035, saturate(L_avg / 0.4))`. Karanlıkta çok, aydınlıkta az. Gren boyutu 1.0–1.3 px. Her karede yenilensin ama 60 Hz'e kilitlensin (yüksek FPS'te titreme yapmasın).
- **Sintilasyon:** ortalama ışık 0.1'in altına indikçe yoğunluğu **piksel başına %0.02'den %0.15'e** çıkan rastgele parlak benekler. 1–2 px, ömür 1 kare, parlaklık 0.6–1.0.
- **Petek deseni:** altıgen hücre ~6 px. **Yalnız ortalama ışık > 0.6 olduğunda** ve **%1.5 opaklıkla** görünsün.
- **Keskinlik:** çözünürlük hissi için 0.6 px Gauss bulanıklığı ve ardından hafif bir unsharp mask (0.25). Gerçek NVG "yumuşak ama detaylı" görünür.
- **İz kalıcılığı:** ya hiç olmasın ya da çok hafif olsun: önceki karenin **%8'i** karışsın (ghosting yerine "sıcaklık" katar). Kullanıcı ayarıyla kapatılabilsin.

### 7.5 Halo / bloom
- Genel bloom **kapalı ya da çok düşük** olsun (HDRP Bloom intensity 0.05, eşik yüksek).
- **Halo:** eşik L > 0.85 olan parlak noktalardan, **tüp çapının %3.5'i** yarıçapında (1080p binoküler tüpte ≈ 35 px), kenarı **belirgin** (son %25'te düşüş) bir disk çıksın. Disk içi parlaklık kaynağın ×0.5'i, sertlik 0.7 olsun. Halo yarıçapı kaynağın boyutundan bağımsız, sabit kalsın (gerçek tüplerdeki gibi).
- **Doğrudan fener veya güçlü ışık:** halo yarıçapı ×2. Ek olarak tüm tüpte "veiling glare" (perdeleme parlaması) olsun: ortalamaya +0.15 eklensin, kontrast %30 düşsün. Sonra auto-gating devreye girip kazancı indirsin.

### 7.6 Yakın bulanıklık ve nişan alma
- NVG açıkken DOF **near blur** etkin olsun: 0–0.8 m tam bulanık, 0.8–2.0 m geçiş, max radius 6 px. Silah ve eller (FP katmanı) her zaman bu bulanıklığı alsın.
- **Optik sınıfları:** holografik ve red dot retikülü **net** kalsın (retikül ayrı bir emissive katman olarak blur'dan muaf tutulsun, parlaklığı NVG uyumlu kademeye otomatik geçsin). Büyütmeli dürbün: görüntü bulanık ve karanlık (×0.5), retikül orta derecede net. Gez-arpa bulanık.
- Böylece Ready or Not'taki "namluyu yatırıp IR lazerle nişan al" oynanışı doğal olarak ortaya çıkar. Kanted aim ve IR lazer kısayolu olsun.

### 7.7 Teçhizat ve kontroller
- Yükleme: **Kask > Montaj yuvası**: Çift tüp (varsayılan), Tek tüp (hafif/ucuz, dar), Dört tüp (geniş, ağır, açılabilir). Gaz maskesiyle birlikte takılabilsin (Ready or Not da bu kısıtı kaldırdı).
- **Türler arasında mutlaka oynanış farkı olsun** (FOV, ağırlık/yorgunluk, maske). "Yalnız kozmetik" Ready or Not'ta en çok eleştirilen noktalardan biriydi.
- Tuş: **N** basma ile aç/kapat. Gamepad'de D-pad yukarı basılı tut.
- Animasyon: **0.45 s** el kaldırma ve kasktan indirme. Ekran, son 0.1 s'de kararıp tüp görüntüsüyle açılsın. Kaldırma 0.35 s sürsün.
- Ses: mekanik "klik" (montaj kilidi) + 0.2 sn sonra çok kısık, yüksek frekanslı (~9–12 kHz, −30 dB) güç vızıltısı + gating tıkları. NVG kapalıyken vızıltı kesilsin.

### 7.8 IR ekosistemi
- **IR lazer:** yalnız NVG açıkken görünsün. Işın: ince, havadaki tozla saçılan (volumetric yerine ucuz bir billboard silindir yeterli), 30 m'de solsun. Nokta: parlak ve halo üretecek kadar güçlü. Görünür lazer de NVG'de görünür olsun (gerçekte görünür). PEQ benzeri tek ekte görünür ve IR modu arasında geçiş olsun.
- **IR strobe:** takım arkadaşlarının kaskında **1 Hz, 40 ms** yanıp sönen, yalnız NVG'de görünen bir nokta. Dost tanıma için.
- **Kimyasal ışık:** görünür renkli (takım rengi). NVG'de gain yüzünden çok parlak görünür ve halo üretir. Ready or Not'ta göz uyumu yüzünden "çok sönük" hatası olmuştu, bu yüzden kimyasal ışığın emissive değeri pozlama telafisinden muaf olsun.
- **IR tuzakları:** yalnız NVG'de görünen IR alarm ışınları. NVG'ye oynanışsal bir gerekçe verir.

### 7.9 Flaş bombası ve yapay zekâ
- (Ready or Not'ta belgelenmemiş, bizim tercihimiz.) NVG açıkken flaş: beyazlama süresi **×1.4**, ilk 0.25 sn tam beyaz. Ardından auto-gating "toparlanma" animasyonu: kazanç 1.2 sn'de geri gelsin, bu sürede sintilasyon artsın. Ses tıkları hızlansın.
- Yapay zekâ **görünür** ışığa (fener, görünür lazer) tepki versin, IR'yi görmesin (NVG'li düşman tipi hariç). Yoksa IR'nin anlamı kalmaz. Ready or Not oyuncuları tam bu nedenle "IR'nin taktik değeri yok" diyor.

### 7.10 Varsayılan ayarlar özeti
| Ayar | Varsayılan |
|---|---|
| Maske | Çift tüp, %75 örtüşme, kenar feather %3 |
| Fosfor | Beyaz `#05080C` → `#7C8C98` → `#EEF5FF` |
| Gain | +2…+9 EV, hızlı düşüş 0.12 s, yavaş artış 0.7 s |
| Gren | σ 0.035 (aydınlık) … 0.18 (karanlık), 60 Hz |
| Sintilasyon | %0.02–0.15 piksel, yalnız L < 0.1 |
| Halo | Tüp çapının %3.5'i, sert kenar |
| Bloom | Kapalı ya da 0.05 |
| Near blur | 0–0.8 m tam, 2 m'ye kadar geçiş |
| FOV | −%12 (çift tüp) |
| Erişilebilirlik | Maskesiz mod, gren yoğunluğu çarpanı (0–1.5), amber renk |

---

## Kaynaklar
- Steam News API, Ready or Not (appid 1144200) duyuruları: özellikle January Content Update (29.01.2022), February Content Update (01.03.2022), March Content Update (31.03.2022), Largest Supporter Edition Update (12.06.2022), 1.0 Launch (13.12.2023), 1.0 Hotfix #3 (06.02.2024), Home Invasion Patch 2/3 (2024), Vol. 79 ve Vol. 80 Dev Briefing (Ekim/Kasım 2024), Dark Waters Release ve Patch 1 (Aralık 2024), Los Sueños Stories (15.07.2025), Vol. 88 (31.10.2025), v1.4 Boiling Point (12.03.2026), v1.5.2 Mission Editor (03.09.2026). https://api.steampowered.com/ISteamNews/GetNewsForApp/v2/?appid=1144200
- VOID Interactive YouTube: "New GPNVG/NVG Overlay Clearing" — https://www.youtube.com/watch?v=FMeuqY_nc8I (yalnız başlık doğrulandı)
- readyornot.wiki.gg: Night Vision Goggles (https://readyornot.wiki.gg/wiki/Night_Vision_Goggles), MK18 (https://readyornot.wiki.gg/wiki/MK18), Tripwire bombs (https://readyornot.wiki.gg/wiki/Tripwire_bombs). *Loadout/Sandbox sayfası "might" gibi tahmin dili kullanıyor, güvenilmedi.*
- Steam tartışmaları (app 1144200): "Night Vision" (599646660884181174), "How to get white nvg?" (3187988018489493631), "The gunsight is blurred when using NVG." (3187988018491990305), "New scopes + NVG" (4287992149098676214), "Please fix Night vision" (3274687834592063913), "NVG Bug" (3200369647699863346), "About NVG" (4287991687309266583), "NVG vs GPNVG" (4036978698789447743), "What exactly is the point in picking between GPNVG over NVG" (4411921803479487180), "Is there any difference between nvg's and gpnvg's" (560232227703621141), "New update has Ultrawide GPNVG's" (560232227703648251), "white phosphor NVG's" (596262086078652495), "How to get QNVG?" (596282228182390157), "Third night vision color" (6077070109432053224), "Is night vision even working properly?" (798966028860215117), "NvG issues" (806845754928893854), "This Game Is Really Dark" (3193620054613852220), "Any way to set brightness?" (3200369112083964958), "Give us the basic settings!" (4036978698786967518). URL kalıbı: https://steamcommunity.com/app/1144200/discussions/0/<id>/
- Nexus Mods (Wayback arşivi üzerinden): Night Vision Improvements 1884 (https://www.nexusmods.com/readyornot/mods/1884), Gunfighter NVG Adjustment 5118 (https://www.nexusmods.com/readyornot/mods/5118), Simulated Night Vision ReShade 2319 (https://www.nexusmods.com/readyornot/mods/2319), Jug's Fast NVG preset 1890 (https://www.nexusmods.com/readyornot/mods/1890), PostFX 1014 (https://www.nexusmods.com/readyornot/mods/1014)
- Topluluk rehberleri (düşük güvenilirlik): Fresherslive "NVGs vs GPNVGs" (artık 410), Deltias Gaming başlık tablosu (arama özeti), keyboardista tuş listesi, gameplay.tips Xbox rehberi.
- Gerçek dünya: Exosens/Photonis "P43 or P45" (https://www.exosens.com/products/p43-green-phosphor-or-p45-white-phosphor), TNVC glossary: blooming / fixed pattern noise (https://tnvc.com/ufaqs/blooming, https://tnvc.com/ufaqs/fixed-pattern-noise-fpn), NV-INTL glossary/phosphor (https://nv-intl.com/index.php/Glossary), L3Harris GPNVG (https://www.l3harris.com/all-capabilities/ground-panoramic-night-vision-goggle-gpnvg), TFB ANVIS-10 PNVG incelemesi.
