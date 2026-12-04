# VANTA — Unity'de gece ve akşam sahneleri: başkaları ne yapıyor, biz neyi yapmıyorduk

Kaynaklar: Unity "HDRP aydınlatma rehberi" e-kitabı, Unity 6 HDRP e-kitabı, Kodeco HDRP gece kurulumu, HDRP Fiziksel Işık Birimleri belgesi, Unity forumları (pozlama, iç/dış geçiş).

| # | Profesyonellerin yaptığı | Bizde durum | Yapılan / yapılacak |
|---|---|---|---|
| 1 | **Dolaylı ışık (GI):** pişirilmiş lightmap/APV ya da gerçek zamanlı SSGI. İç mekânın "dolu" görünmesinin asıl sebebi ışığın sekmesi. | APV pişirme lavapipe'ta çöküyor, SSGI kapalıydı; odalar düz ve karanlık. | SSGI açıldı (kalite seviyesi destekliyor). Pişirme çökmesi ayrıca çözülecek. |
| 2 | **Her ışığın görünür bir kaynağı var** (lamba, ekran, pencere). Gece sahnesi tek ana ışıkla değil, çok sayıda küçük pratik ışıkla kurulur. | Bazı spotların armatürü yoktu (havada ışık). | Sokak lambaları (gerçek model), mast ışıkları, kulübe ışığı, tabela haleleri eklendi. |
| 3 | **Camdan görünen iç mekân ışığı:** bina "yaşıyor" hissi. | Cam opak koyu malzemeydi, pencereler siyahtı. | Saydam, yansıtan gerçek cam. |
| 4 | **Islak yüzeyler + yansıma** (SSR, düzlemsel yansıma probu). | Yoktu. | Islak asfalt (yüksek pürüzsüzlük) + SSR açık. Sonra yansıma probları. |
| 5 | **Pozlama bilinçli seçilir;** kötü aydınlatmayı pozlamayla düzeltmeye çalışılmaz. Gece dış ≈ EV −2…4, gece iç ≈ EV 4…8. İç/dış geçişi zor kısım. | Otomatik histogram her şeyi ortalıyordu. | Histogram korunuyor, sınırlar sahneye göre; iç/dış için ayrı hacimler sonraki adım. |
| 6 | **Hacimsel sis ölçülü:** dışarıda derinlik, ışık hüzmeleri; içeride neredeyse yok. | Sis yoğundu (70 m), lobiyi kahverengi pusa boğuyordu. | 180 m'ye açıldı, renk soğuk griye çekildi. |
| 7 | **Sıcak–soğuk kontrastı:** içerisi sıcak (3000–3500 K), dışarısı soğuk mavi gök. | Her şey aynı tonda. | Akşam fiziksel gökyüzü (soğuk) + sıcak iç ve sokak ışıkları. |
| 8 | **Gökyüzü ve arka plan gerçek:** fiziksel gökyüzü + bulut, derinlik 3D nesnelerle. | Fotoğraf HDRI (çöl yıldızları). | Physically Based Sky + hacimsel bulut, karşı kıyıda 3D şehir silueti ve vinçler. |
| 9 | **Temas gölgesi, mikro gölge, SSAO:** nesneler zemine "oturur". | SSAO vardı, temas gölgesi kapalıydı. | Temas gölgesi açıldı, SSAO güçlendirildi. |
| 10 | **Ayrıntı yoğunluğu:** çöp kutusu, tabela, kirlilik, su birikintisi, kablo, araç. | Dış mekân boştu. | Çit, bariyer, kulübe, konteyner, baba, lamba eklendi; decal (kir/birikinti) sonraki adım. |
| 11 | **Son işlem kontrollü:** ACES ton eşleme, hafif bloom, hafif kontrast. | Varsayılan. | ACES, bloom 0,18, kontrast +8. |

## Sıradaki teknik adımlar
1. APV pişirme çökmesini çözmek (en büyük kalite kazancı: gerçek dolaylı ışık).
2. İç ve dış için ayrı pozlama hacimleri (lobiye girerken göz uyumu).
3. Yansıma probları (oda başına) + ıslak zemin decal'leri (birikinti, kir).
4. Işık hüzmeleri: güneşe ve sokak lambalarına hacimsel çarpan.
