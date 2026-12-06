# VANTA — Unity'de grafik kalitesinin tavanı: neye bakıyorlar, biz neredeyiz, nasıl kapatırız

## 1) Unity'nin kendi tavanı: Enemies, The Heretic, Book of the Dead, Time Ghost
- **Enemies (2022):** HDRP'nin tamamı + **SSGI + Adaptive Probe Volumes (pişirilmiş dolaylı ışık) + ışın izleme + DLSS**. Dijital insan: kostikli göz, yeni deri gölgelendiricisi, kan akışı/kırışıklık haritaları, tel tel saç.
- **The Heretic:** oyuncunun 4D taranmış performansı + 3D taramadan gözenek/kırışıklık ayrıntısı; tamamen gerçek zamanlı ışık.
- **Book of the Dead:** **fotogrametri (taranmış gerçek nesneler)** ile orman; görüntünün inandırıcılığı neredeyse tamamen taranmış varlıklardan geliyor.
- **Ortak nokta:** gerçekçilik "ayardan" değil **varlık kalitesinden** (taranmış/ustaca modellenmiş model ve doku) + **doğru dolaylı ışıktan** geliyor. Son işlem bunun üstüne cila.

## 2) Dürüst durum tespiti: bizim görüntüler neden kötü
| Sebep | Etki | Ağırlık |
|---|---|---|
| **Mimari kutulardan yapılıyor** (eğimsiz kenar, pervazsız pencere, süpürgeliksiz duvar, düz tavan) | "Gri kutu" hissi; göz bunu anında yakalıyor | **En büyük** |
| **Dolaylı ışık yok** (APV pişirme lavapipe'ta çöküyor) | Odalar düz, köşeler simsiyah, ışık sekmiyor | Çok büyük |
| **Ayrıntı yoğunluğu düşük** (kir decal'i, kablo, priz, tabela, eşya kalabalığı yok) | Mekân "yaşanmamış" | Büyük |
| **Varlık karışık kalitede** (bazı glTF'lerin camı/malzemesi bozuk) | Kopukluk, bozuk piksel | Orta |
| **Önizleme yazılımla çiziliyor** (bulut makinesinde ekran kartı yok: ışın izleme, DLSS yok, yavaş) | Bizim gördüğümüz, oyuncunun ekran kartıyla göreceğinden düşük | Orta; oyunun kendisini değil önizlemeyi etkiler |

## 3) Kaliteyi tavana çıkarma planı (öncelik sırasıyla)
1. **Mimariyi modüler kitle yeniden kurmak** (Blender): eğimli kenarlar, pencere doğramaları ve kayıtları, kapı kasaları, süpürgelik, asma tavan ızgarası, kolon kaplamaları, trim sheet doku (tek doku atlasında çok parça). Kutular yalnız çarpışma için kalır.
2. **Taranmış (fotogrametri) varlıklar:**
   - **Poly Haven** (CC0, taranmış model + doku).
   - **Fab / Megascans:** Epic'e göre Fab Standart Lisansı her motorda kullanılabilir. İndirmek için senin Fab hesabınla giriş gerekiyor (ben senin hesabına giremem). İstediğimiz paketleri liste hâlinde verebilirim, sen indirip yüklersin.
   - **Sketchfab** (CC-BY, yüksek kaliteli taramalar).
3. **Gerçek dolaylı ışık:** APV pişirme çökmesini çözmek. Gerekirse pişirmeyi senin bilgisayarında (ekran kartıyla) bir tıkla yapacak bir menü komutu hazırlamak. O zamana kadar SSGI.
4. **Yüzey hikâyesi:** kir, aşınma, su birikintisi, lastik izi decal'leri; detay haritaları (yakından bakınca mikro doku); kenar aşınması.
5. **Işık tasarımı:** her ışığın görünür kaynağı, sıcak/soğuk kontrastı, iç/dış ayrı pozlama, ışık hüzmeleri.
6. **Karakter ve animasyon:**
   - **Motion matching:** JLPM22 paketi MIT lisanslı, Unity 6 destekli; yürüme/koşu geçişlerini doğal yapar.
   - **Mocap kütüphanesi:** ücretsiz paketler mevcut.
   - **Deri/göz/saç:** HDRP'nin kendi gölgelendiricileri. Heretic dijital insan paketi yalnız ticari olmayan kullanım için; karakterin kendisi kullanılamaz ama tekniklerinden öğreniriz.
7. **Oyuncunun ekran kartında yüksek kalite ön ayarı:** ışın izlemeli yansıma/GI ve DLSS/FSR seçenekleri. Bulut önizlemesinde görünmez, oyunda çalışır.

## 4) Hemen başlanan
- Fiziksel akşam gökyüzü + bulut, 3D şehir silueti (fotoğraf arka plan yok).
- SSGI, SSR, temas gölgesi, ACES.
- Gerçek cam, açık prekast cephe, dış çevre ayrıntısı.
- Bozuk araç camlarının değiştirilmesi.

Kaynaklar: unity.com/demos/enemies, unity.com/the-heretic, Unity Enemies duyuru yazısı, Unity 6 HDRP aydınlatma e-kitabı, Epic Fab lansman yazısı ve Megascans Mart 2025 güncellemesi, JLPM22 Motion Matching belgeleri.
