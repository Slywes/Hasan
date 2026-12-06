# Saha Kaydı v0.9.1 — Test raporu

Tarih: 3 Aralık 2026

## Özet

| Test | Metro İnşaatı | Metro İstasyonu |
|---|---|---|
| Statik test (18 madde / harita) | **18/18 geçti** | **18/18 geçti** |
| Oyun içi test: hata | **0** | **0** |
| Oyun içi test: takılan bot | **0** (önce 8) | **0** |
| 45 sn bot maçında öldürme | **15** (önce 1) | **10** |
| Beş silah (ateş + şarjör) | hepsi çalışıyor | hepsi çalışıyor |

## Bu sürümde bulunan ve düzeltilen hata

**Metro botları takılıyordu.** İki harita yol ağını (NavMesh) aynı dosyaya yazıyordu. İstasyon ikinci kurulduğu için Metro sahnesi İstasyon'un yol ağını yüklüyordu. Botlar bu yüzden −1 m kotuna (İstasyon'un ray çukuru) ışınlanıyor, doğma noktaları "yol ağı dışında" görünüyordu.

- Önce: 8 bot takıldı, maçta 1 öldürme, statik testte 2 hata.
- Düzeltme: her haritanın kendi dosyası var (`Metro_NavMesh`, `Istasyon_NavMesh`).
- Sonra: 0 takılan, 15 öldürme, statik test 36/36.

v0.9 derlemesinde Metro botları büyük olasılıkla bu hatadan etkileniyordu; v0.9.1 bunu düzeltiyor.

## İstek üzerine yapılanlar

### Yumuşak yürüyüş, koşu, nefes

- Yürüme sallantısı artık sert sinüs değil, sin² eğrisiyle her adımda yumuşakça iner ve kalkar. Silah 8 çizer gibi salınır.
- Koşuya geçiş yaylı ve 0,12 sn sürer. Adım boyu koşuda %45 uzar. Kamera hafif öne eğilir, silah koşu pozuna yan yatar.
- Yana yürürken kamera yürüme yönüne doğru en çok 1,8° yatar.
- Nefes bekleme sırasında yavaş ve derindir. Koşudan sonra yorgunlukla hızlanır, sonra yavaşça sakinleşir. Nefes sesinin şiddeti ve perdesi de yorgunluğa bağlı.
- Bot animasyon hızı gerçek yürüme hızına bağlandı: ayak kayması yok.

### Hareket bulanıklığı ayarı

- Menü → Ayarlar → **HAREKET BULANIKLIĞI** kaydırıcısı (0 = kapalı, varsayılan).
- Ayar kaydedilir ve oyun içinde anında uygulanır.

## Statik testin denetledikleri (her iki harita)

1. Pişmiş dolaylı ışık (APV) verisi var.
2. 10 bot rotası uçtan uca yürünebilir (yol ağı üzerinde tam yol).
3. 10 doğma noktası boş (eşyanın içinde doğma yok) ve yol ağında.
4. Beş silah kurulu: tüfek (30 / 0,09 sn), tabanca (15 / 0,16), pompalı (7 / 0,30), AK74 (30 / 0,10), karambit.
5. Her silahın bekleme ve ateş klibi, atış sesleri, şarjör çıkarma/takma sesleri var. Karambitin 4 savurma klibi var. Tüfeğin holografik nişangâhı var.
6. Ses yöneticisi: beton adım, ortam, nefes, kovan ve atış yankısı sesleri atanmış.
7. Pembe (HDRP'de çalışmayan) malzeme yok.
8. Eksik betik yok.
9. Işık bütçesi: gölgeli nokta ışığı 0. Gölgeli spot sayısı Metro'da 14, İstasyon'da 13 (sınır 22). Yansıma probu sayısı 3.
10. Menü ve otomatik test bileşeni var. Üçgen sayısı 1,36 M ve 1,22 M (sınır 6 M).

## Oyun içi test (45 sn, botlar kendi aralarında oynuyor)

- Oyun sırayla tüfek, tabanca, pompalı, AK74 ve bıçağı alıyor. Her biriyle ateş ediyor ve şarjör değiştiriyor; bıçakta savurma ve inceleme animasyonunu oynatıyor. Hepsi **OK**.
- 20 sn içinde 1,5 m'den az ilerleyen bot "takılan" sayılır: iki haritada da 0.
- Skor tablosu doğru tutuluyor. Metro'daki örnek: Doğan 3/1/0, Sırtlan 3/1/0, Engerek 2/1/**1 asist**…
- Konsola düşen oyun hatası 0. Loglarda görünen tek istisna Unity editörünün arama dizinleme modülünden geliyor (editöre ait, Mac derlemesinde yok).

## Bilinen sınırlar

- Testler ekran kartı olmayan bulut makinesinde yazılımsal çizimle yapıldı. Loglardaki FPS değerleri gerçek Mac performansını göstermez.
- Müzik dosyası verilmediği için menüde müzik yok; yalnız ortam sesleri çalıyor.
- Kamera efektleri (sensör geçişi, isteğe bağlı lens) isteğin üzerine **en sona** bırakıldı.

## Mac'te açma

Zip'i açtıktan sonra Terminal'de uygulamanın bulunduğu klasörde:

```bash
xattr -cr SahaKaydi.app && codesign --force --deep -s - SahaKaydi.app
```
