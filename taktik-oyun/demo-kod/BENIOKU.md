# Demo Prototip v0.1: "Rıhtım Testi"

Gri kutu test haritası. Amaç: *"Haldun ile bir muhafız grubunu geçmek eğlenceli mi?"*

**Derleme durumu:** Unity 6.3 LTS (6000.3.29f1) kütüphaneleriyle derlendi: eski Input Manager, yeni Input System ve editör aracı için **0 hata, 0 uyarı**. Ek paket gerekmez: NavMesh oyun başında kodla pişirilir, arayüz Unity'nin yerleşik IMGUI'si ile çizilir.

## Kurulum
1. Unity Hub ile `taktik-oyun/IstanbulGolgeleri` konumunda **Universal 3D** şablonuyla proje oluştur ve GitHub'a gönder. Bundan sonra kodu projenin içine ben yerleştiririm, sen sadece GitHub Desktop'tan **Pull** yaparsın.
   *Beklemeden denemek istersen:* Finder'da bu klasördeki `_IstanbulGolgeleri` klasörünü projenin `Assets` klasörünün içine kopyala.
2. Unity'yi aç. Derleme bitince üst menüde **İstanbul Gölgeleri → Rıhtım Testi Haritasını Kur**'a tıkla.
3. Harita `Assets/_IstanbulGolgeleri/Scenes/RihtimTesti.unity` olarak kurulur ve açılır. **Play**'e bas.

## Görev
Depodaki **sevk defterini** al ve iskelenin ucundaki **yeşil çıkış alanına** ulaş.

## Kontroller
| Tuş | İşlev |
|---|---|
| Sol tık | Yürü / etkileşim / ceset al |
| Shift + sol tık | Koş (ayak sesi çıkarır!) |
| 1 | **Kanca**: öldürücü, subay dahil |
| 2 | **Kapış**: bayıltma (45 sn sonra ayılır, subaylara işlemez) |
| 3 | **Nara**: halkadaki muhafızlar sesi araştırmaya gelir |
| C | Çömel / kalk |
| E | Ceset taşı / bırak (en fazla 2) |
| Space | **Plan Modu**: zaman durur, emir ver, Space ile uygula |
| F5 / K · F9 / L | Hızlı kayıt / hızlı yükle |
| WASD · Z / X · tekerlek · orta tuş | Kamera: kaydır · döndür · yakınlaştır · sürükle |
| F | Kamerayı Haldun'a odakla |
| V | Tüm koniler / sadece fare altındaki |
| H | Yardım |
| Sağ tık / Esc | İptal |

## Haritada denenecek çözümler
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
