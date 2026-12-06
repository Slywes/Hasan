# Çözüm Çeşitliliği (Sandbox) ve Demo Prototip v0.1

## A. Tasarım ilkesi: "Her karşılaşmanın en az üç çözümü var"
Oyunun kalbi, oyuncunun bir bölümü **kendi yoluyla** geçmesi. Her muhafız kümesi, her hedef ve her kapı birden fazla yöntemle aşılabilmeli. Tasarımcı bir "altın yol" ve birkaç yan yol planlar, ama mekanikler o kadar açıktır ki oyuncu bizim düşünmediğimiz çözümler de bulur. Rozetler de bu çözümleri ödüllendirir.

### 1. Yaklaşım ve rota
| Yol | Kim kullanır | Örnek |
|---|---|---|
| Ana sokak / avlu | Herkes | Devriyelerin zamanlamasını izleyip geçmek |
| Çatılar ve tırmanma | Leyla, Selim | Cumbalardan ve saçaklardan çatıya çıkmak |
| Su | Leyla, Selim | İskelenin altından yüzerek geçmek |
| Yeraltı | Herkes | Sarnıç, kanal, kömürlük, mahzen |
| Kilitli kapılar | Hilmi (maymuncuk) | Arka kapıdan kestirme |
| Sivil bölge ve kılık | Leyla | Muhafızların yanından görünmeden geçmek |
| Karanlık | Herkes | Fenerleri söndürüp gölgede ilerlemek |
| Ağır engeller | Haldun | Sandık yığınını devirmek, kapıyı omuzlamak |

### 2. Etkisiz hâle getirme
**Öldürücü:** Haldun'un kancası (elitler dahil) · Leyla'nın şapka iğnesi · Hilmi'nin Mauser'i · Haldun'un çiftesi · Leyla'nın cep tabancası
**Öldürmeden:** Haldun'un kapışı (boğarak bayıltma) · Leyla'nın kloroformu · Selim'in sapanı (sersemletir) · kolonya (kör eder) · bağlama (bayılanı kalıcı etkisiz kılar)

**Bağlama duyarlı (contextual) hamleler:** Aynı yetenek, duruma göre farklı bir hareketle yapılır:
| Bağlam | Hareket |
|---|---|
| Arkadan, ayakta | Standart arkadan yakalama |
| Arkadan, çömelmiş | Alçaktan, sessiz bir varyasyon |
| Köşe arkasından | Muhafızı köşeye çekip etkisiz hâle getirme |
| Yukarıdan | Balkondan ya da duvardan üstüne atlama |
| Su kenarından | İskelenin altından suya çekme (ceset kendiliğinden saklanır) |
| Pencereden / kapı arkasından | İçeri ya da dışarı çekme |
| Saklanma yerinden | Çalıdan, sandığın içinden ya da perde arkasından çıkış |
| Oturan / uyuyan muhafız | Sessiz, yavaş varyasyon |
| İkili (Plan Modu ortak hamlesi) | İki karakterin aynı anda iki muhafızı indirmesi |

### 3. Çevresel kazalar (alarm vermez, "kaza" sayılır)
- Vinçte asılı yükün halatını kesmek
- Rıhtım kenarındaki varilleri yuvarlamak
- Çürük bir balkonu ya da iskeleyi çökertmek (Haldun)
- At arabasının atını ürkütmek
- Tramvay hattına doğru zamanda itmek ya da çekmek
- Islak zeminde kaydırıp suya düşürmek
- Kömür kuyusunun kapağını açık bırakmak
- Her chapter'a özel en az 3 kaza fırsatı

### 4. Dikkat dağıtma
Nara (Haldun) · taş ve sapan (Selim) · **çalar saat** (Hilmi, zamanlı) · kolonya (Leyla) · sohbete tutma (Leyla, kılıkta) · fener söndürme · yem bırakma (sigara tabakası, para kesesi) · hayvanlar (martılar, köpekler, atlar) · çevre sesleri (çan, vapur düdüğü, tramvay)

### 5. Ceset ve iz yönetimi
Taşıma (Haldun iki ceset taşır, koşabilir) · saklama yerleri (çalı, sandık, kuyu, deniz, kömürlük, araba) · bağlama · **yoklama** (kaybolan muhafız fark edilir) · açık bırakılan kapı ve sönmüş fener de iz bırakır

### 6. Plan Modu kombinasyonları
Oyunun en tatmin edici anları buradan doğar: aynı anda indirme, birinin dikkati dağıtırken ötekinin geçmesi, zamanlanmış çalar saat + nara + atış gibi zincirler.

### 7. Bunun maliyeti: animasyon ve sahne bütçesi
Çeşitlilik demek **animasyon** demek. Her bağlam hamlesi, saldıran ve kurban için birbirine eşleşmiş iki animasyon ister. Bütçeyi şöyle yöneteceğiz:
1. **Çekirdek set (demo ve dikey kesit):** her karakter için 3 bağlam (arkadan, çömelmiş, köşeden) + 2 kaza türü.
2. **Genişletme (üretim):** her chapter kendi özel bağlamlarını ve kazalarını ekler (Ch1 suya çekme, Ch3 sarnıç, Ch7 tren vagonu...).
3. **Kaynaklar:** Mixamo (temel hareketler) + Asset Store'daki eşli takedown paketleri + Blender'da benim düzenleyeceğim özel animasyonlar.
4. **Kural:** Her yeni hamle önce gri kutuda yer tutucu animasyonla test edilir. Oyunda gerçekten kullanılıyorsa son kaliteye getirilir.

---

## B. Demo Prototip v0.1: "Rıhtım Testi"
**Amaç:** Tek bir soruyu cevaplamak: *"Haldun ile bir muhafız kümesini geçmek eğlenceli mi?"*
**Görünüm:** Tamamen gri kutu (renkli küpler). Grafik yok.
**Oynanabilir:** Haldun. Selim yapay zekâ kontrollü yoldaş olarak sonraki sürümde.

### Kapsam
| Sistem | v0.1'de |
|---|---|
| **Kamera** | Yüksek izometrik açı, döndürme, yakınlaştırma, kaydırma. Bina içine girince çatı kaybolur |
| **Hareket** | Tıkla-yürü (NavMesh), koşma, çömelme |
| **Düşman görüşü** | Görüş konisi (düz ve çizgili bölge), engellerin kesmesi, sarı dolumla fark edilme |
| **Düşman yapay zekâsı** | Devriye, nöbet, şüphe, sesi araştırma, alarm ve arama |
| **Ses** | Görünür ses halkaları |
| **Haldun'un yetenekleri** | Kanca (öldürücü), kapış (bayıltma), nara (dikkat dağıtma) |
| **Bağlam hamleleri** | Arkadan ve köşeden (yer tutucu animasyonla) |
| **Cesetler** | Taşıma (iki ceset), saklama (çalı, sandık, su), bulunursa alarm |
| **Çevresel kaza** | Vinçte asılı sandık |
| **Plan Modu** | Duraklat, emir ver, uygula |
| **Kayıt** | Hızlı kayıt / yükleme (F5 / F9) ve son kayıt sayacı |
| **HUD** | İşlevsel temel arayüz (yerleşim `10-arayuz-tasarimi.md`'deki gibi) |
| **Harita** | Editör menüsünden **tek tıkla otomatik kurulan** gri kutu rıhtım: binalar, sandıklar, çalılar, fenerler, 5–6 muhafız |

### Başarı ölçütü
Test haritasında oyuncu en az **üç farklı yolla** (gizlice geçmek, etkisiz hâle getirip saklamak, kaza) muhafız kümesini aşabiliyor ve bunu eğlenceli buluyor.

### İş bölümü
- **Ben:** Bütün C# kodu, otomatik harita kurucu, kurulum talimatı.
- **Sen:** Unity'yi kurup projeyi açmak, menüden haritayı kurmak, oynamak ve hissini anlatmak.
