# İstanbul Gölgeleri · Tahmini Yol Haritası

*Hazırlanma: 30 Kasım 2026. Ekip: iki kişi (sen: test, karar, Unity'de deneme, görsel araçlar · Claude: tasarım, bütün kod, harita kurucuları, belge, ses sentezi).*

## Varsayımlar
- Sen haftada **10–15 saat** Unity'de deniyor, geri bildirim veriyor ve gerektiğinde görsel araçları (Mixamo, Asset Store, yapay zekâ 3D araçları) kullanıyorsun.
- Ben kodu hızlı yazıyorum ama **Unity'yi çalıştıramıyorum**. Her hata senin deneyip bana iletmenle düzeliyor. Bu tur sayısı süreyi en çok belirleyen şey.
- Süreler "takvim süresi"dir (beklemeler dahil). Senin daha çok vakit ayırman süreyi kısaltır.

---

## Genel bakış

| Faz | Ne | Süre | Tahmini tarih | Durum |
|---|---|---|---|---|
| **0** | Tasarım belgeleri + bütün oynanış sistemleri + gri kutu sahneler (v0.1 → v1.2) | — | Kasım 2026 | **Bitti** |
| **1** | **Eğlenceli Chapter 1:** ses ve his, bölüm içi hikâye, denge testleri | 2–3 hafta | Aralık 2026 | Başladı (ses %30) |
| **2** | **Ekip oyunu:** Chapter 2 (Leyla, Pera) ve Chapter 3 (Hilmi, Bekirağa) gri kutu | 4–6 hafta | Ocak – Şubat 2027 | Sırada |
| **3** | **Görsel dikey kesit:** Prolog + Chapter 1 gerçek görsellerle (modeller, animasyon, ortam, ışık, arayüz, sinematik) | 8–10 hafta | Mart – Mayıs 2027 | |
| **4** | **Üretim:** Chapter 4–8, seçimler, sonlar, sığınak, teçhizat | 16–22 hafta | Haziran – Ekim 2027 | |
| **5** | **Cila ve yayın:** menüler, ayarlar, performans, çeviri, Steam sayfası, demo | 6–8 hafta | Kasım – Aralık 2027 | |
| | **Toplam (tam oyun)** | **~12–13 ay** | **Aralık 2027 civarı** | |

**Ara hedef önerisi:** Faz 3 bitince (Mayıs 2027) **oynanabilir bir Steam demosu** (Prolog + Chapter 1) çıkarabiliriz. Haziran 2027'deki Steam Next Fest'e yetişir. Oyuncu ilgisini ve istek listesi sayısını erkenden görürüz.

---

## Faz 1 · Eğlenceli Chapter 1 (Aralık 2026, 2–3 hafta)
Amaç: tek bir bölümü baştan sona **gerilimli, zorlayıcı ve hikâyeli** hâle getirmek. "Eğlenceli mi?" sorusunun cevabı burada çıkar.

| İş | Süre | Kim | Ne gerekli |
|---|---|---|---|
| v1.3 **Ses ve gerilim:** sentez efektler, karakter mırıltıları, gerilim tonu, uyarlanır müzik (Hicaz dem + ud tınıları, nabız, darbuka), indirmede donma ve kamera sarsıntısı | 2–3 gün | Claude | — |
| v1.4 **Bölüm içinde hikâye:** oyun motorunda ara sahneler (kamera yaklaşır, karakterler konuşur), Hasan'ın naaşı sahnesi, Nuri Baba ile karşılaşma, kulak misafiri olunan subay sohbeti, sayfadaki sürpriz | 3–4 gün | Claude | — |
| **Oyun testi ve denge:** zorluk, karşılaşma süreleri, muhafız hızları, fark edilme süreleri | 1–2 hafta | **Sen oynarsın**, Claude ayarlar | Her oynayıştan sonra kısa not ya da ekran görüntüsü |
| **Unity projesini GitHub'a göndermek** (kopyalama derdi biter) | 15 dk | Sen | GitHub Desktop: Commit + Push |

**Bitiş ölçütü:** Chapter 1'i ilk kez oynayan biri 15–25 dakikada bitiriyor, en az bir kez fark ediliyor, en az iki farklı çözüm deniyor ve "bir daha oynayayım" diyor.

---

## Faz 2 · Ekip oyunu (Ocak – Şubat 2027, 4–6 hafta)
Amaç: türün asıl zevki olan **karakter kombinasyonları**. Çeşitlilik ve "aynı şeyi yapıyorum" hissinin çözümü burada.

| İş | Süre | Ne getirir |
|---|---|---|
| **Chapter 2 "Pera'da Bir Gece"** gri kutu: Pera Caddesi + Pera Palas oteli, balo salonu, mutfak, servis asansörü | 2–3 hafta | **Leyla katılır** (Haldun + Leyla). Yeni sistemler: **sivil bölge** (koşmak / çömelmek şüpheli), **sivil ihbarı** (gören sivil muhafıza koşar), **ajanlar** (kılığı görür), Crane ile konuşma seçimi (nazik / alaycı), asansör eşzamanlaması |
| **Chapter 3 "Bekirağa Bölüğü"** gri kutu: hapishane, avlu, sarnıç | 2–3 hafta | **Hilmi katılır** (3 karakter). Yeni sistemler: **dönen ışıldak**, **anahtar ve anahtarcı gardiyan**, yoklama saatleri, Hilmi'yi hücresinden kurtarma |
| Bölümler arası **sığınak** (Nuri Baba'nın kahvehanesi): teçhizat seçimi, ilişki sahneleri | 3–5 gün | Gelişim sistemi (XP yok, hikâye ve teçhizat) |

**Bitiş ölçütü:** Prolog + Chapter 1–3 baştan sona gri kutu olarak oynanıyor. Hikâye ilk perdesini tamamlıyor (ekip toplanıyor).

---

## Faz 3 · Görsel dikey kesit (Mart – Mayıs 2027, 8–10 hafta)
Amaç: Prolog ve Chapter 1'in **son kaliteye** yakın hâli. Desperados III gibi yüksek açılı, stilize-gerçekçi görünüm. **En zor ve en riskli faz.** Büyük stüdyolarda bunu 20–40 kişilik sanat ekipleri yapar. Biz araçlarla telafi edeceğiz.

| İş | Süre | Nasıl | Ne gerekli |
|---|---|---|---|
| **Karakter modelleri** (Haldun, Leyla, Hilmi, Selim, Hasan, Nuri Baba, Crane, 3–4 asker tipi, subay) | 3–4 hafta | Konsept görselleri → yapay zekâ 3D araçları (Tripo, Meshy ya da Higgsfield 3D) → Blender'da temizleme ve iskelet | **3D araç kredisi** (yaklaşık 20–60 $). Blender (ücretsiz). Blender'ı senin Mac'ine kurup MCP ile bağlarsak modelleme hızlanır |
| **Animasyonlar** (yürüme, koşma, çömelme, eşli indirme hareketleri, taşıma, nişan, tırmanma, ölüm) | 2–3 hafta (modellerle paralel) | **Mixamo** (ücretsiz, Adobe hesabı) + eşli indirmeler için Asset Store paketi + Blender'da düzenleme. Bugünkü manken altyapısı Unity Animator'a geçer, oyun kodu değişmez | Adobe hesabı. İsteğe bağlı takedown paketi (yaklaşık 30–60 $) |
| **Ortam** (Galata sokakları, karakol, Liman İdaresi, Kuledibi, rıhtım: ahşap ve taş evler, cumbalar, kaldırım, liman eşyaları) | 4–5 hafta | Bugünkü kaplamasız kit iskelet olur, üzerine **Asset Store modüler şehir paketleri** (19. yüzyıl / Avrupa eski kent) + Osmanlı detayları için yapay zekâ 3D ile cumba, minare, kubbe | Asset Store bütçesi (yaklaşık 50–200 $) |
| **Işık ve atmosfer** (URP gece ışığı, fener halkaları, sis, yağmur, projektör) | 1–2 hafta | URP ayarları, post-processing, parçacıklar | — |
| **Gerçek arayüz** (UI Toolkit, dönemin dokusu, ikonlar) | 1–2 hafta | Bugünkü sade düzen + ikon setleri | İkon için yapay zekâ görseli |
| **Sinematikler** (Üç Yüz, 16 Mart, Kâhya Odası, Fransızca) | 2–3 hafta | Unity Timeline + Cinemachine, oyun içi modellerle | — |
| **Ses** (gerçek kayıtlar, seslendirme) | 2 hafta | Ücretsiz / lisanslı ses kütüphaneleri + yapay zekâ seslendirme (Türkçe) | Seslendirme aracı (yaklaşık 10–30 $/ay) |

**Bitiş ölçütü:** Bir videoda "bu bir oyun" denecek görüntü. Steam demosu ve fragmanı çıkarılabilecek kalite.

---

## Faz 4 · Üretim (Haziran – Ekim 2027, 16–22 hafta)
Her bölüm için: **gri kutu ve oynanış** (1,5–2 hafta) → **görsel geçiş** (2 hafta) → **test ve denge** (0,5–1 hafta) = **bölüm başına 4–5 hafta**.

| Bölüm | Mekân | Bölüme özel | Tahmini |
|---|---|---|---|
| Ch4 | Kapalıçarşı / Hilmi'nin dükkânı | Kalabalık, çatılar, Hilmi'nin geçmişi | Haziran |
| Ch5 | Tophane Cephaneliği | Büyük açık harita, birden çok giriş, hat kesme | Temmuz |
| Ch6 | Boğaz yalısı (Sadık Bey) | Su yolları, kabadayılar, **Leyla seçimi** | Ağustos |
| Ch7 | Tren / Sirkeci | Hareketli harita, Selim'in dönüşü | Eylül |
| Ch8 | Final (Crane ve liste) | **Hilmi seçimi**, 3 son | Ekim |

İkinci önemli karar noktası: Faz 3 sonunda tempo görülünce bölüm sayısı ya da büyüklüğü gerekirse küçültülür. Örneğin 8 yerine 6 büyük bölüm. **Kapsamı küçültmek, oyunu bitirmekten iyidir.**

---

## Faz 5 · Cila ve yayın (Kasım – Aralık 2027, 6–8 hafta)
- Ana menü, kayıt yuvaları, ayarlar (grafik, ses, tuşlar, erişilebilirlik), zorluk menüsü
- Performans (Mac ve Windows), hata ayıklama, uzun test turları (birkaç tanıdığa oynatmak)
- **Çeviri:** Türkçe ve İngilizce (yabancı pazar için şart)
- **Steam:** sayfa, fragman, ekran görüntüleri, başarımlar (rozetlerden), Steamworks kurulumu (100 $ Steam Direct ücreti)

---

## Para ve araç özeti (tahmini)
| Kalem | Tutar | Zorunlu mu |
|---|---|---|
| Unity Personal, Blender, Mixamo, GitHub | 0 $ | — |
| Yapay zekâ 3D model araçları | 20–80 $ | Pratikte evet |
| Asset Store (şehir, eşya, animasyon paketleri) | 100–400 $ | Önerilir |
| Seslendirme / ses kütüphanesi | 30–100 $ | İsteğe bağlı |
| Steam Direct | 100 $ | Yayın için |
| **Toplam** | **~250–700 $** | |

## En büyük riskler ve önlemler
| Risk | Önlem |
|---|---|
| **Görsel kalite** (Desperados seviyesi çok emek ister) | Stilize-gerçekçi ve "yüksek kameradan iyi görünen" bir hedef. Asset Store + yapay zekâ 3D ile hızlanma. Önce dikey kesitte deneyip kararı orada vermek |
| **Test turu yavaşlığı** (ben Unity'yi çalıştıramıyorum) | Projeyi GitHub'a gönderip kopyalamayı bitirmek. Ekrandaki kırmızı hata kutusu. Mümkünse Mac'te Remote Control ya da yerel Claude Code ile doğrudan bağlantı |
| **Kapsam** (8 bölüm, seçimler, 3 son) | Faz 3 sonunda tempo ölçümü. Gerekirse bölüm birleştirme. Erken demo ile ilgi ölçme |
| **Eğlence** (sistemler var ama zevk yok riski) | Her fazın sonunda oyun testi. "Bir daha oynar mısın?" sorusu. Karşılaşma tasarımı kuralları (her kümenin en az 3 çözümü) |
| **Motivasyon / süreklilik** | Her 2–3 haftada oynanabilir bir sürüm. Somut ara hedef (Haziran 2027 Steam demosu) |

## Plan değişikliği (30 Kasım 2026): önce Chapter 1'i tamamen bitir

Karar: Chapter 2 ve 3 bekler. Oyunun **bütün sistemleri Chapter 1 üzerinde bitirilir** (dikey kesit), sonra diğer bölümler sadece harita ve hikâye işi olur.

| Sürüm | Chapter 1'de bitecek olan |
|---|---|
| **v1.5** | Açılış sineması gerçek setlerle, sinema dili (çekim / karşı çekim), üç karakter, imza kombinasyonları, oyun içi animasyon katmanı, arayüz cilası (simgeler, canlı portreler), geçici seslendirme |
| **v1.6** | Ana menü, ayarlar (ses, seslendirme, zorluk, arayüz boyutu, tuşlar), kayıt yuvaları, duraklatma menüsü, bölüm sonu → Sığınak |
| **v1.7** | İçerik derinliği: yan hedefler, gizli yollar, alternatif çözümler, sivil/olay sahneleri, rozetler |
| **v1.8** | His ve cila: animasyon geçişleri, vuruş hissi, ses miksajı, kamera, öğretici kartlarının Chapter 1'e uyarlanması |
| **v1.9** | Denge ve hata turu: zorluk seviyeleri, performans, kayıt/yükleme testleri |
| **v2.0** | Görsel kesit: gerçek karakter modeli + animasyon, URP atmosfer (sis, yağmur, gece ışığı) |

## Şu anki sıradaki adımlar (bu hafta)
1. **Claude:** v1.6 bitti (menü, ayarlar, kayıt yuvaları, duraklatma, Sığınak); sırada v1.7 (Chapter 1 içerik derinliği).
2. **Sen:** Unity projesini GitHub'a gönder (Commit + Push). Bundan sonra güncellemeler tek **Pull** ile gelir.
3. **Sen:** Chapter 1'i oyna ve şu üç soruya cevap ver: nerede sıkıldın, nerede zorlandın, hangi çözüm hoşuna gitti?
