# Demo Prototip v0.2: "Rıhtım Testi · Üçlü"

Gri kutu test haritası. v0.1'deki tek karakterli temel oynanışın üstüne **Leyla ve Hilmi** eklendi: üç karakterin yeteneklerini birleştirmek ve çok karakterli Plan Modu.

**Derleme durumu:** Unity 6.3 LTS (6000.3.29f1) kütüphaneleriyle derlendi: eski Input Manager, yeni Input System ve editör aracı için **0 hata, 0 uyarı**. Ek paket gerekmez.

**v0.2'de yeni:**
- **Leyla:** şapka iğnesi (hızlı öldürme), kloroform (bayıltma), kolonya (3 m içindekileri 4,5 sn kör eder)
- **Hilmi:** Mauser (18 m, 3 mermi, sesi duyanları atış yerine çeker), çalar saat (5 sn sonra çalar, duyanlar gelir), maymuncuk
- **Depoda kilitli arka kapı:** sadece Hilmi açabilir, alternatif giriş
- **Çok karakterli Plan Modu:** zamanı durdur, her karaktere bir emir ver, Space ile hepsi aynı anda
- **Oyun içi konuşmalar:** karakterler olaylara kendi sesleriyle tepki verir. Muhafıza 8 m'den yakınken fısıldarlar, 3 m'den yakınken susarlar. Boşta arada bir sohbet ederler
- **Kontroller Desperados düzenine geçti:** karakterler 1/2/3, yetenekler A/S/D, kamera ok tuşları ve ekran kenarı
- **Bitiş:** belgeyi alıp **üç kişinin birlikte** kayığa ulaşması gerekir

## Kurulum
1. Unity Hub ile `taktik-oyun/IstanbulGolgeleri` konumunda **Universal 3D** şablonuyla proje oluştur ve GitHub'a gönder. Bundan sonra kodu projenin içine ben yerleştiririm, sen sadece GitHub Desktop'tan **Pull** yaparsın.
   *Beklemeden denemek istersen:* Finder'da bu klasördeki `_IstanbulGolgeleri` klasörünü projenin `Assets` klasörünün içine kopyala.
2. Unity'yi aç. Derleme bitince üst menüde **İstanbul Gölgeleri → Rıhtım Testi Haritasını Kur**'a tıkla.
3. Harita `Assets/_IstanbulGolgeleri/Scenes/RihtimTesti.unity` olarak kurulur ve açılır. **Play**'e bas.

## Görev
Depodaki **sevk defterini** al ve **üç kişi birlikte** iskelenin ucundaki **yeşil çıkış alanına** ulaşın.

## Kontroller
| Tuş | İşlev |
|---|---|
| 1 / 2 / 3 | Haldun / Leyla / Hilmi seç (iki kez bas: kamerayı odakla) · Tab: sıradaki |
| Sol tık | Yürü / etkileşim / ceset al |
| Shift + sol tık | Koş (ayak sesi çıkarır!) |
| A / S / D | Seçili karakterin yetenekleri (hedefe tıkla; Nara için tuşa ikinci kez bas) |
| C | Çömel / kalk |
| E | Ceset taşı / bırak (Haldun 2, diğerleri 1) |
| Space | **Plan Modu**: zaman durur, her karaktere bir emir, Space ile hepsi aynı anda |
| F5 / K · F9 / L | Hızlı kayıt / hızlı yükle |
| Ok tuşları · ekran kenarı · orta tuş | Kamerayı kaydır |
| Z / X · tekerlek · G | Döndür · yakınlaştır · seçiliye odakla |
| V · H | Koniler · yardım |
| Sağ tık / Esc | İptal |

| Karakter | A | S | D | Not |
|---|---|---|---|---|
| **Haldun** | Kanca (subaylar dahil) | Kapış (bayılt) | Nara (sese çek) | 2 ceset taşır, en dayanıklı |
| **Leyla** | Şapka iğnesi | Kloroform | Kolonya (kör eder) | En hızlı, en kırılgan |
| **Hilmi** | Mauser (3 mermi) | Çalar saat | Maymuncuk | Yavaş, yakın dövüş yok |

## Haritada denenecek çözümler
- **Arka kapı:** Hilmi depo güney duvarındaki kilitli kapıyı açar, ekip nöbetçinin hiç görmediği yerden girer.
- **Kombinasyon:** Leyla kolonyayla iki muhafızı kör eder, Haldun ikisini de indirir. Ya da Hilmi'nin çalar saati muhafızı çekerken Leyla arkadan yaklaşır.
- **Plan Modu:** birbirini gören iki muhafızı aynı anda indir. Örneğin Hilmi biri tüfekle, Haldun diğerini kancayla.
- **Gizlice geçmek:** çizgili bölgede çömel, sandık arkasından ilerle, çuval yığınına saklan.
- **Etkisiz hâle getirip saklamak:** arkadan yaklaş, kanca ya da kapış kullan, cesedi çuvala, boş sandığa ya da **suya** bırak.
- **Dikkat dağıtmak:** nara at, muhafız sese gelirken pusu kur.
- **Kaza:** vinç kolunu çek. Asılı sandık rıhtım devriyesinin üstüne düşer. Kazayı bulanlar alarm vermez, sadece araştırır.
- **Subay** (siyah, altın şeritli): naraya kanmaz, sadece başını çevirir. Kapış işlemez, kanca gerekir.
- **Depo:** içeri girince çatı kaybolur. İçeride bir muhafız ve görev eşyası var.

## Geri bildirim için sorular
1. Koniler ve çizgili bölge anlaşılır mı?
2. Sarı dolum ve ağır çekim adil hissettiriyor mu?
3. Kamera açısı ve hızı nasıl?
4. Hangi çözüm en eğlenceliydi, hangisi sıkıcıydı?
5. Takıldığın ya da hata gördüğün bir yer oldu mu? (Konsol hatalarını kopyala)
