# Demo Prototip v0.3: "Rıhtım Testi · Yaşayan Muhafızlar"

Gri kutu test haritası. v0.2'deki üç karakterli oynanışın üstüne muhafız yapay zekâsı genişletildi. Muhafızlar artık birbirleriyle haberleşiyor, alarm çanına koşuyor, yoklama yapıyor, her birinin bir kişiliği var. Haritadaki fenerler oyunu değiştiriyor.

**Derleme durumu:** Unity 6.3 LTS (6000.3.29f1) kütüphaneleriyle derlendi: eski Input Manager, yeni Input System ve editör aracı için **0 hata, 0 uyarı**. Ek paket gerekmez.

**v0.3'te yeni ("Yaşayan Muhafızlar"):**
- **Ekip iletişimi:** seni fark eden muhafız önce **bağırır** (kırmızı halka, 15 m). Sadece bağırışı duyanlar gelir, haritanın geri kalanı habersiz kalır.
- **Alarm çanı ve koşucu:** gümrük binasının batısında bir çan var. Fark edildiğinde bir muhafız **çana koşar**. Ekranda "MUHAFIZ ÇANA KOŞUYOR · 18 m · DURDUR!" uyarısı çıkar, başının üstünde **ÇAN!** yazar. Çana varıp ipi çekerse (1,6 sn) **genel alarm** başlar ve bütün liman 40 sn boyunca seni arar. Koşucuyu yolda indirirsen çan çalmaz.
- **Çanın ipini kesmek (sabotaj):** herhangi bir karakter çana gidip ipi kesebilir (1,5 sn). Sonra çana koşan muhafız ipi kesik bulur ve genel alarm veremez.
- **Yoklama:** subay her 100 saniyede bir yoklama yapar (sağ üstte sayaç; alarm sırasında durur). Etkisiz hâle getirdiğin ama bulunmamış muhafızlar "cevap vermedi" sayılır. Muhafızlar tetikte olur ve her kayıp için biri onun nöbet yerine bakmaya gider. **Subayı indirirsen yoklama yapılmaz.**
- **Kişilikler:** imleci bir muhafızın üstüne getir. Bilgi kartında türü, kişiliği ve ne yaptığı görünür.
  - **Tembel** (m1, rıhtım devriyesi): geç fark eder, ayak sesine aldırmaz, araştırmayı 2 sn'de bırakır, sönen feneri ancak 6 m'den görür
  - **Dikkatli** (m2, depo kapısı): %25 daha hızlı fark eder, sesi daha uzaktan duyar, araştırırken 6,5 sn bakınır
  - **Meraklı** (m3, depo içi): her sese gider (ayak sesine bile), sesi en uzaktan duyan. Yemlemesi en kolay muhafız
  - **Korkak** (m5, orta devriye): dövüşmez, seni görünce **ilk o çana koşar**, geç nişan alır
  - **Cesur** (m6, iskele): asla çana koşmaz, çabuk nişan alır, sesleri koşarak araştırır
  - **Subay** (m4): naraya ve çalar saate kanmaz, yoklamayı yapar, çana gitmez
- **Fenerler:** fenerin yere düşen sarı ışık halkasında **çömelmek seni gizlemez** (çizgili bölgede de görünürsün) ve %40 daha hızlı fark edilirsin. Sandık arkasında çömelmek ışıkta da gizler. Fenere tıklayıp söndürebilirsin. Söndürülen feneri gören muhafız gelip yeniden yakar: bu da bir yem olarak kullanılabilir.
- **Paylaştırılmış arama:** alarmda muhafızlar aynı noktaya koşmaz. Son görüldüğün yerin çevresindeki çuval ve sandıklar ile iki halka arama noktası aralarında paylaştırılır. Arayan muhafız dibine kadar gelirse (1,8 m) çuvalın içinde olsan da seni bulur.
- **Muhafız replikleri:** muhafızlar da konuşur ("Kim var orada?", "Kedi olsun lütfen. Kedi olsun.", "Çana koşuyorum!"). Kişiliğe göre değişir. Sadece karakterlerinden biri 22 m içindeyse altyazıda görünür.
- **Baş üstü işaretleri:** **?** araştırıyor, **!** alarmda, **ÇAN!** koşucu, **kör** kolonya etkisinde, **fener** feneri yakmaya gidiyor, baygınların üstünde ayılma sayacı (**z 32**).

**v0.2'de gelenler:**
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
| V · H | Koniler · yardım (yeni muhafız kuralları yardımda) |
| İmleç muhafızın üstünde | Bilgi kartı: tür, kişilik, durum |
| Sağ tık / Esc | İptal |

| Karakter | A | S | D | Not |
|---|---|---|---|---|
| **Haldun** | Kanca (subaylar dahil) | Kapış (bayılt) | Nara (sese çek) | 2 ceset taşır, en dayanıklı |
| **Leyla** | Şapka iğnesi | Kloroform | Kolonya (kör eder) | En hızlı, en kırılgan |
| **Hilmi** | Mauser (3 mermi) | Çalar saat | Maymuncuk | Yavaş, yakın dövüş yok |

## v0.3'te denenecekler
- **Koşucu avı:** bilerek fark edil, çana koşan muhafızı Hilmi'nin tüfeğiyle ya da Leyla'nın pususuyla durdur.
- **Önce ip:** çanın ipini en başta kes. Sonra fark edilmek o kadar pahalı olmaz.
- **Subay önce:** subayı Haldun'un kancasıyla indir ve sakla. Yoklama hiç yapılmaz.
- **Yoklama sayacıyla yarış:** muhafızları indir, cesetleri saklayıp yoklamadan önce bölgeden çık.
- **Fener yemi:** depo kapısındaki feneri söndür. Dikkatli nöbetçi (m2) yakmaya gelirken arkasından yaklaş.
- **Meraklı'yı yemle:** depo içindeki Meraklı muhafız (m3) koşu adımına bile gelir.
- **Korkak'ı ilk indir:** orta devriyedeki Korkak, fark edildiğin anda çana gidecek ilk kişi.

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
1. Koşucu ve çan sistemi heyecanlı mı, yoksa cezalandırıcı mı hissettiriyor? Koşucuyu durdurmak için yeterli zaman var mı?
2. Yoklama sayacı baskı yaratıyor mu? 100 saniye az mı, çok mu?
3. Kişilikler bilgi kartından anlaşılıyor mu? Oyun içinde farklı davrandıklarını fark ettin mi?
4. Fener ışığı kuralı (ışıkta çömelmek gizlemez) anlaşılır mı?
5. Koniler ve çizgili bölge anlaşılır mı?
6. Sarı dolum ve ağır çekim adil hissettiriyor mu?
7. Hangi çözüm en eğlenceliydi, hangisi sıkıcıydı?
8. Takıldığın ya da hata gördüğün bir yer oldu mu? (Konsol hatalarını kopyala)
