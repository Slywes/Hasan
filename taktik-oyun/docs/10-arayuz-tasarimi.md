# Arayüz (HUD) Tasarımı v0.1

**Karar:** HUD'un **yerleşimi ve işlevi**, türün oturmuş düzenini izler (referans: Desperados III). **Görsel dili** ise modern ve bize özgü olur.
**Sınır:** Yerleşim düzeni ve işlevler türün ortak dilidir, serbestçe kullanılır. Simgeleri, çerçeveleri, dokuları ve çizimleri ise **kendimiz tasarlarız**, referans oyundan hiçbir görsel parça kopyalanmaz.

---

## 1. Yerleşim (ekran bölgeleri)
```
┌──────────────────────────────────────────────────────────────────────┐
│                [ Menü · Kayıt F5 · Yükle F9 · son kayıt 01:42 ]      │  ← üst orta: sistem çubuğu
│                                                         ┌─────────┐  │
│ ┌──┐                                                    │ ⚠ Alarm │  │  ← sağ üst: durum
│ │H │  ← sol: kadro                                      │ ✎ İpucu │  │    ve bildirimler
│ ├──┤    (küçük portreler,                               └─────────┘  │
│ │L │     can, seçim)                                                 │
│ ├──┤                                                                 │
│ │Hİ│                    [ OYUN DÜNYASI ]                             │
│ └──┘                                                                 │
│                                                                      │
│ ┌──────┐ ┌────────────────────────────────────────┐        ┌──────┐ │
│ │ BÜYÜK │ │ Çömel Taşı │ Q  W  E  R  T │ ⏸ Plan  │        │ HARİTA│ │  ← alt: seçili karakter,
│ │PORTRE │ │            │ yetenek çubuğu│          │        │ +kamera│ │    yetenekler, mini harita
│ └──────┘ └────────────────────────────────────────┘        └──────┘ │
└──────────────────────────────────────────────────────────────────────┘
```

| Bölge | İçerik |
|---|---|
| **Sol** | Kadro: oynanabilir karakterlerin küçük portreleri, can göstergesi, seçim vurgusu, Plan Modu'nda emir bekleyen karakterin işareti. Tıklanınca seçer, çift tıklanınca kamerayı ona odaklar |
| **Sol alt** | Seçili karakterin büyük portresi ve adı. Yanında **Plan Modu** düğmeleri (duraklat / uygula) |
| **Alt orta** | **Yetenek çubuğu:** her yetenek için simge, kısayol tuşu, bekleme süresi ve mermi sayısı. Önünde duruş düğmeleri: çömel / kalk, taşı / bırak |
| **Sağ alt** | **Mini harita:** düşmanlar, hedefler, alarm bölgeleri. Kenarında kamera döndürme ve yakınlaştırma düğmeleri |
| **Üst orta** | Sistem çubuğu: menü, hızlı kayıt, hızlı yükleme ve **son kayıttan beri geçen süre** |
| **Sağ üst** | Durum ve bildirimler: alarm, takviye kuvvet uyarısı, yeni ipucu, hedef güncellemesi |
| **Dünyada** | Görüş konileri (düz ve çizgili bölge, sarı dolum), ses halkaları, düşman üstü simgeler (?, !), konuşma balonları, duvar arkası silüetler, yol önizlemesi |

---

## 2. Modern görsel dil
| İlke | Uygulama |
|---|---|
| **Sade ve hafif** | Ağır taş ya da metal çerçeveler yok. Yarı saydam koyu paneller, ince çizgiler, bol boşluk |
| **Dönem dokunuşu, abartısız** | 1920'lerin Art Deco geometrisi ile Osmanlı geometrik motiflerinin çok ince, sadeleştirilmiş birleşimi. Sadece köşelerde ve ayraçlarda |
| **Renk paleti** | Gece laciverti panel, sepya metin, **fener sarısı** vurgu ve seçim, fes bordosu uyarı. Can ve durum renkleri semantik: yeşil, sarı, kırmızı |
| **Tipografi** | Başlıklar için Art Deco karakterli bir yazı tipi, metin ve rakamlar için temiz bir sans-serif. Rakamlar sabit genişlikte |
| **Simgeler** | Tek renkli, çizgisel, kendi tasarımımız. Dönem nesnelerinden türetilir: kanca, şapka iğnesi, cep saati, mektup, fener |
| **Bağlama duyarlı** | Kullanılmayan öğeler soluklaşır ya da gizlenir. Sakin anlarda ekran temiz kalır, gerilim anında bilgi öne çıkar |
| **Hareket** | Kısa ve yumuşak geçişler. Alarmda kırmızı nabız, Plan Modu'nda ekran kenarında ince mavi çerçeve |

---

## 3. Bize özgü öğeler (referans oyunda olmayanlar)
1. **Fısıltı altyazıları:** Oyun içi konuşmalar ekranın alt kısmında küçük portreyle gösterilir. Fısıltılar italik ve soluk, telsiz benzeri uzaktan konuşmalar farklı bir çerçeveyle.
2. **Crane'in Defteri göstergesi:** Sığınakta ve bölüm başında, düşmanın taktiklerimize nasıl adapte olduğunu gösteren not sayfası.
3. **Sivil bölge göstergesi:** Karakter sivil bölgedeyken portrenin kenarında bir işaret ve şüpheli hareket yapınca uyarı.
4. **Yoklama sayacı:** Yoklama yapılan bölgelerde, bir sonraki yoklamaya kalan süreyi gösteren küçük bir saat.
5. **Ses seviyesi göstergesi:** Seçili yeteneğin ne kadar ses çıkaracağı, hedefleme sırasında dünyada halka olarak ve çubukta küçük bir simgeyle.
6. **Bilgi kartları:** Öğretici ve yeni sistem anlarında ekranın **sol ortasında**, orta boyda (ekran genişliğinin ~%30'u, 400–540 px) bir kart: kategori etiketi, altın başlık, en fazla üç cümle, tuş satırı. Oyunu durdurmaz, Enter ile ya da 14 sn sonra kapanır, görülen kartlar bilgi defterinde (J) kalır. Ayrıntı: `13-ogretici-tasarimi.md`.
7. **Muhafız bilgi kartı:** İmleç bir muhafızın üstüne gelince türü, kişiliği ve şu an ne yaptığı küçük bir kartta görünür. Baş üstünde durum işaretleri (?, !, ÇAN!, ayılma sayacı).
8. **Bağlam etiketi:** Bir muhafızı hedeflerken saldırının bağlamı ipucunda yazar: Arkadan · Alçaktan · Pusu · Suya çek · Önden (yavaş ve gürültülü).

---

## 4. Erişilebilirlik
- Arayüz ölçeği ayarı (%80–%150)
- Renk körlüğü paletleri (koni ve uyarı renkleri için)
- Altyazı boyutu ve arka plan opaklığı
- Bütün kısayolların yeniden atanabilmesi
- Ekran sarsıntısı ve yanıp sönme efektlerini kapatma

---

## 5. Üretim sırası
1. **Gri kutu aşaması:** Unity'nin varsayılan arayüz elemanlarıyla işlevsel HUD (yerleşim bu dokümandaki gibi)
2. **Dikey kesit:** Görsel dilin ilk hâli: renkler, yazı tipleri, ilk simge seti
3. **Üretim:** Tam simge seti, animasyonlar, erişilebilirlik ayarları
