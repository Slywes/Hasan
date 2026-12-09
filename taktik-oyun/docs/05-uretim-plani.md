# Üretim Planı — İki Kişilik Ekip (Sen + Ben)

> Ekip: **Sen** (Mac + Unity, yönetmen ve test) · **Ben** (Claude: kod, senaryo, tasarım, araçlar).
> Dışarıdan kimse yok. Ortamlar, sahneler, karakterler, diyaloglar, senaryo, ses: hepsi bizden.
> Kural: **Önce oynanış, en son grafik.** Her adımın sonunda elle tutulur, test edilebilir bir çıktı olacak.

---

## 1. İş bölümü

| Alan | Ben yaparım | Sen yaparsın |
|---|---|---|
| **Kod** | Tüm C# sistemleri, yapay zekâ, arayüz, kayıt, editör araçları, testler | Unity'de açıp çalıştırma, hata ve konsol çıktısını bana iletme |
| **Senaryo / diyalog** | Hikâye, sahne dökümü, diyaloglar, seçim dalları (Ink formatında) | Okuma, onay, "bu karakter böyle konuşmaz" geri bildirimi |
| **Seviye tasarımı** | Kroki, rota, düşman yerleşimi, **otomatik gri kutu kurucu araç** | Sahnede gezip hissetme, ayarlama |
| **Ortam / sahne** | Modüler bina kitini üreten **Blender Python betikleri**, yerleşim verisi, ışık ayarları | Assetleri sahneye yerleştirme, kamera kadrajları |
| **Karakterler** | Görsel tarif, AI ile konsept ve 3D model üretimi, Mixamo iş akışı, animasyon kontrolcüsü kodu | Mixamo'ya yükleme ve rigleme, Unity'ye aktarma |
| **Sinematikler** | Çekim listesi (shot list), storyboard, Timeline kurulum talimatları, kamera betikleri | Timeline'da sahneyi kurgulama, son ayar |
| **Ses / müzik** | Ses efekti listesi, AI ile ses ve müzik üretimi, ses sistemi kodu | Seslendirme: **kendi sesin** ya da AI ses seçimi |
| **Kararlar** | Seçenekler ve öneriler | Son söz |

---

## 2. Araçlar

### Senin Mac'ine kurulacaklar (Faz 0)
| Araç | Neden | Ücret |
|---|---|---|
| **Unity Hub + Unity 6 LTS** (+ *Windows Build Support (Mono)* ve *Mac Build Support* modülleri) | Oyun motoru, Mac'ten Windows build da alınır | Ücretsiz (Unity Personal) |
| **GitHub Desktop** | Benim yazdığımı tek tıkla çekmek ve göndermek | Ücretsiz |
| **Git LFS** | Büyük asset dosyaları (model, ses, doku) | Ücretsiz (GitHub kotası var) |
| **Visual Studio Code** + *Unity* eklentisi | Kodu okumak ve küçük düzeltmeler | Ücretsiz |
| **Blender** | Modelleri düzenlemek, benim betiklerimi çalıştırmak | Ücretsiz |
| **Claude masaüstü uygulaması** (opsiyonel ama çok faydalı) | Mac'ini bu çalışmaya bağlarsan Unity'yi komut satırından ben derler, test eder ve hataları kendim görürüm. Senin aracılığın azalır | Mevcut hesabın |

### Unity paketleri (ücretsiz)
URP · Input System · AI Navigation (NavMesh) · Cinemachine · Timeline · ProBuilder (gri kutu modelleme) · **Ink** (diyalog ve seçim dili, `ink-unity-integration`) · Unity Recorder (fragman ve video) · Test Framework

### İçerik kaynakları
- **Mixamo** (ücretsiz): otomatik rig + yüzlerce animasyon (yürüme, çömelme, taşıma, saldırı)
- **AI üretim** (bu oturuma bağlı Higgsfield; kredi harcar): konsept çizimler, portreler, 3D model taslakları, ses efektleri, müzik, AI seslendirme
- **Prosedürel:** binaları, sokakları ve rıhtımı Blender ya da Unity betikleriyle üretiriz (modüler kit)
- **Gerçekçi stil için satın alma ve ücretsiz kaynaklar:** dönem mimarisine uygun gerçekçi asset paketleri (Unity Asset Store / Fab), ücretsiz Quixel Megascans dokuları ve taramaları (taş, ahşap, kumaş), Poly Haven (ücretsiz doku ve HDRI). Stil kararı gerçekçi olduğu için **asset bütçesi düşük-poly plana göre daha yüksek** olacak. Bütçe dikey kesitte ölçülüp kesinleşecek

---

## 3. Çalışma döngüsü

```
  Ben: kodu yazar, test eder, GitHub'a gönderir
     ↓
  Sen: GitHub Desktop → "Pull" → Unity'de aç → oyna
     ↓
  Sen: geri bildirim (ne hissettirdi, ekran görüntüsü, konsol hatası)
     ↓
  Ben: düzeltir ve geliştirir → tekrar
```
Mac'ini bağlarsan döngü kısalır: derleme hatalarını ve testleri ben doğrudan çalıştırırım, sen sadece oynayıp hissedersin.

---

## 4. Fazlar (sıra sıra)

> Süreler **haftada ~15–20 saat** ayırdığını varsayan kaba tahminlerdir.

### FAZ 0: Kurulum · ~1 hafta
- [ ] 0.1 Mac'e araçları kur (yukarıdaki tablo)
- [ ] 0.2 Oyun için yeni GitHub reposu aç (öneri: `istanbul-golgeleri`) ya da mevcut repoda devam et
- [ ] 0.3 Ben: Unity proje iskeleti, klasör yapısı, `.gitignore`, LFS ayarları, paket listesi
- [ ] 0.4 Sen: projeyi aç. Boş bir sahnede bir küp dönüyorsa Faz 0 tamam
- **Çıktı:** Bilgisayarında açılan, benim güncelleyebildiğim bir Unity projesi

### FAZ 1: Ön Üretim (kâğıt üzerinde oyun) · ~3–4 hafta
*Teknik hatla paralel yürür.*
- [ ] 1.1 **Seçim ve son haritası:** tüm karar noktaları, bayraklar, sonlar
- [ ] 1.2 **Hikâye özeti (treatment):** prolog + 8 chapter, 10–15 sayfa
- [ ] 1.3 **Karakter kutsal kitabı:** görünüm, kıyafet, ses tonu, jest, örnek replikler, ilişki haritası
- [ ] 1.4 **Prolog senaryosu:** sahne sahne, diyaloglar Ink'te
- [ ] 1.5 **Teknik tasarım dokümanı:** mimari, veri formatları, kayıt formatı
- [ ] 1.6 **Oynanış sayıları:** yetenekler, düşman profilleri, zorluk tabloları
- [ ] 1.7 **Prolog + Chapter 1 seviye tasarımı:** kroki, rota, yerleşim, zamanlamalar
- **Çıktı:** Oyunun tamamı kâğıtta; Prolog üretime hazır

### FAZ 2: Çekirdek Sistemler (gri kutu) · ~6–8 hafta
Her madde ayrı ayrı test edilebilir küçük bir teslim:
- [ ] 2.1 İzometrik kamera (kaydır, döndür, yakınlaştır) + tıkla-yürü (NavMesh)
- [ ] 2.2 Çoklu karakter seçimi, çömelme, yürüme/koşma, yol önizlemesi
- [ ] 2.3 **Simülasyon saati** (sabit adım, duraklatma, ağır çekim)
- [ ] 2.4 **Algı:** görüş konisi hesaplama + çizimi (düz/çizgili bölge, engeller, yükseklik)
- [ ] 2.5 Tespit (sarı dolum) → alarm
- [ ] 2.6 **Ses sistemi** (görünür ses halkaları)
- [ ] 2.7 **Yapay zekâ v1:** devriye, nöbet, şüphe, araştırma, alarm, arama
- [ ] 2.8 **Yetenek çatısı** (veri odaklı) + her karakterin 2 temel yeteneği
- [ ] 2.9 Etkileşim: ceset taşıma ve saklama, kapı/kilit, saklanma yerleri
- [ ] 2.10 **Plan Modu**
- [ ] 2.11 **Hızlı kayıt/yükleme**
- [ ] 2.12 HUD: portreler, yetenek çubuğu, bildirimler
- [ ] 2.13 **Gri kutu kurucu:** seviye verisinden sahneyi otomatik kuran editör aracı
- **Çıktı:** Gri kutularla dolu bir test sahnesinde tüm temel mekanikler çalışıyor

### FAZ 3: Anlatı Altyapısı · ~3 hafta
- [ ] 3.1 Ink entegrasyonu: diyalog kutusu, portreler, seçim ekranı
- [ ] 3.2 Hikâye bayrakları: seçimlerin kaydı ve chapter'lar arası taşınması
- [ ] 3.3 Bölüm içi diyalog tetikleyicileri ve "fısıltı" replikleri
- [ ] 3.4 Sinematik altyapısı: Timeline + Cinemachine şablonları, altyazı, sahne geçişleri
- [ ] 3.5 **Sığınak sahnesi:** chapter arası merkez (diyalog, teçhizat seçimi, Crane raporu)
- **Çıktı:** Diyalog, seçim ve sinematik oynatabilen bir sistem

### FAZ 4: Gri Kutu Prolog · ~3–4 hafta → 🏁 **KİLOMETRE TAŞI 1**
- [ ] 4.1 Leyla bölümü: Pera bürosu (sosyal gizlilik)
- [ ] 4.2 Hilmi bölümü: atölye + çatı (nişancılık)
- [ ] 4.3 Haldun + Selim bölümü: Galata baskını (temel gizlilik, Selim'in yakalanması)
- [ ] 4.4 Sinematikler, kaba hâlleriyle (kutu karakterler + altyazı + geçici ses)
- [ ] 4.5 Test → ayar → test
- **Çıktı:** Baştan sona oynanan, grafiksiz ama **hissi doğru** bir Prolog

### FAZ 5: Görsel Yön · ~4–6 hafta
- [ ] 5.1 **Art bible:** renk paleti, ışık, malzeme, dönem referansları
- [ ] 5.2 AI konsept çizimleri: karakterler, Galata, Pera, Kapalıçarşı
- [ ] 5.3 Asset stratejisi kararı (AI + prosedürel + varsa paket)
- [ ] 5.4 **Modüler İstanbul kiti:** cumba evler, kargir binalar, rıhtım, taş sokak, sokak eşyası
- [ ] 5.5 Karakter modelleri: 4 ana karakter + 3 düşman tipi → Mixamo rig → animasyonlar
- [ ] 5.6 Stil test sahnesi: Galata'dan tek bir sokak tamamen giydirilmiş olarak
- **Çıktı:** "Oyun böyle görünecek" sahnesi

### FAZ 6: Dikey Kesit (Prolog + Chapter 1, tam kalite) · ~8–10 hafta → 🏁 **KİLOMETRE TAŞI 2**
- [ ] 6.1 Prolog ve Ch1'in görsel geçişi
- [ ] 6.2 Gerçek sinematikler: animasyon, kamera, ışık
- [ ] 6.3 Ses efektleri + müzik + seslendirme (karar: senin sesin / AI / karışık)
- [ ] 6.4 Menüler, ayarlar, zorluk seçimi
- [ ] 6.5 Çevrene oynatma testi → geri bildirim → düzeltme
- **Çıktı:** Bir yayıncıya ya da Steam demosuna gösterilebilecek ilk 60–90 dakika

### FAZ 7: Üretim (Chapter 2–8) · chapter başına ~5–7 hafta
Her chapter için aynı döngü:
1. Seviye tasarım dokümanı + senaryo (Ben)
2. Gri kutu + düşman yerleşimi (Ben: veri ve araç, Sen: hissetme)
3. O chapter'a özel düşman ve mekanikler (Ben)
4. Görsel giydirme (Birlikte)
5. Sinematik ve diyaloglar (Birlikte)
6. Test ve cila

| Sıra | Chapter | Özel iş |
|---|---|---|
| 7.1 | Ch2 Pera | Sivil bölge + kılık sistemi |
| 7.2 | Ch3 Bekirağa | Işıldak, yoklama, anahtar |
| 7.3 | Ch4 Kapalıçarşı | Kalabalık, takip eden ajanlar |
| 7.4 | Ch5 Tophane | Nöbet programı, patlama riski |
| 7.5 | Ch6 Boğaz Yalısı | Su, kayık, Leyla'nın seçimi |
| 7.6 | Ch7 Tren | Hareketli ortam, Selim |
| 7.7 | Ch8 Haydarpaşa | Final, Hilmi'nin seçimi, sonlar |

### FAZ 8: Ses, Seslendirme, Dil · Faz 7 ile paralel
- [ ] Tüm repliklerin seslendirilmesi
- [ ] Müzik temaları (karakter temaları + chapter temaları)
- [ ] İngilizce çeviri ve altyazı

### FAZ 9: Cila ve Optimizasyon · ~6–8 hafta
- [ ] Performans (Mac + Windows), hata ayıklama, kayıt uyumluluğu
- [ ] Rozetler, başarımlar, görev sonu tekrarı
- [ ] Erişilebilirlik ayarları

### FAZ 10: Yayın
- [ ] Steam sayfası (Steamworks kayıt ücreti 100 $), ekran görüntüleri, fragman
- [ ] **Demo** (Prolog + Ch1) → Steam Next Fest
- [ ] Çıkış: Windows + Mac

---

## 5. Kaba takvim

| Kilometre taşı | Tahmini |
|---|---|
| Faz 0 | 1. hafta |
| 🏁 Gri kutu Prolog (KT1) | ~3. ay |
| 🏁 Dikey kesit (KT2) | ~6–7. ay |
| Tüm chapter'lar gri kutuda | ~12. ay |
| İçerik tamam | ~18. ay |
| Çıkış | ~20–24. ay |

---

## 6. Kapsamı korumak için kurallar
1. **Her şey önce gri kutuda eğlenceli olmalı.** Eğlenceli değilse grafiğe geçilmez.
2. **Sinematikler hibrit:** büyük anlar oyun motorunda ve animasyonlu. Ara anlar **resimli panel + ses** (çizgi roman tarzı). Bu, maliyeti üçte bire indirir.
3. **Yüksek izometrik kamera** yüz detayı yükünü hafifletir: oynanışta yüzler küçük görünür. Yakın plan yüzler sadece sinematiklerde ve portrelerde gerekir, dudak senkronu sinematiklerle sınırlı tutulur.
4. **Modüler kit:** bir kez yapılan cumba ve duvar parçalarıyla bütün İstanbul kurulur.
5. Bir chapter gecikirse **kesilecekler listesi** önceden belli: opsiyonel yan hedefler, ekstra rozetler.

---

## 7. Hemen şimdi
**Sen:**
1. Mac'e Unity Hub, Unity 6 LTS, GitHub Desktop, VS Code ve Blender'ı kur
2. Oyun için ayrı bir repo mu açalım, `Hasan` reposunda mı devam edelim? Karar ver
3. (Opsiyonel) Claude masaüstü uygulamasıyla Mac'ini bağla

**Ben (aynı anda):**
1. Faz 1.1: Seçim ve son haritası
2. Faz 0.3: Unity proje iskeleti
