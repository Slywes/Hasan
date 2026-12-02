# Vaka İncelemeleri: Fotogerçekçi bodycam ve gerçekçi taktik FPS oyunları nasıl yapıldı

Not: Araştırma tarihi 2 Aralık 2026. Kaynak tarihleri her maddede verildi. Mümkün olduğunda geliştiricinin kendi sözleri (80.lv röportajları, resmi geliştirme bültenleri) kullanıldı. İkincil kaynaklar ve çıkarımlar ayrıca işaretlendi. Bazı birincil sayfalara erişilemedi (Unreal Engine spotlight sayfaları 403 verdi); bunlar Gaps bölümlerinde belirtildi.

## 1. Bodycam (Reissad Studio, UE5, Erken Erişim Haziran 2024): kamera, ışık, varlıklar, post-process, ekip

### Takeaway
Bodycam, iki Fransız kardeşin (Luca ve Leo) yan proje olarak başladığı bir UE5 oyunu. "Gerçek görüntü" hissini kendi geliştirdikleri kamera numaralarıyla elde ettiler: post-process ve materyalle yapılan balıkgözü, kameranın önüne konmuş ve sarsıntıya tepki veren siyah çerçeve görseli, kromatik sapma, gürültü ve kasıtlı görüntü bozulması. Işıkta Lumen ile HDRI, varlıklarda Megascans ile Marketplace kullandılar. Erken Erişim'deki başarıyla ekip 2 kişiden yaklaşık 30 kişiye büyüdü.

### Cited Findings
- **Köken:** Bodycam, sandbox oyunları *Worst World*'e paralel "ikincil proje" olarak başladı. Röportajdan (Eylül 2023) yaklaşık bir yıl önce, UE5'in gerçekçilik sınırlarını test etmek için yola çıktılar. Hedefleri "2023'ün en gerçekçi çok oyunculu FPS'i" yapmaktı. — [80.lv, 28 Eylül 2023](https://80.lv/articles/developing-a-game-with-realistic-graphics-in-unreal-engine); [80.lv arama özeti](https://80.lv/articles/an-update-on-bodycam-a-hyperrealistic-ue5-powered-shooter-game)
- **Rol dağılımı:** Leo programlama ve özellikleri (çok oyunculu, ragdoll fiziği) üstlendi; 7 yıllık Unreal deneyimi var. Luca 3D sanatı ve görsel efektleri, bodycam efekti dahil, yaptı. Stüdyo 2017'de kuruldu. — [80.lv, 2023](https://80.lv/articles/developing-a-game-with-realistic-graphics-in-unreal-engine)
- **Yaş çelişkisi:** 80.lv'ye göre Luca 20, Leo 17 yaşında. Wikipedia ise stüdyoyu kurduklarında Luca'nın 17, Leo'nun 20 yaşında olduğunu yazıyor. Kaynaklar birbiriyle çelişiyor. — [80.lv](https://80.lv/articles/developing-a-game-with-realistic-graphics-in-unreal-engine); [Wikipedia](https://en.wikipedia.org/wiki/Bodycam_(video_game))
- **Görsel referans ve "gerçek görüntü" numarası:** Hiper-gerçekçi görünüm için kasıtlı görüntü bozulması ve "aşırı yüklenmiş" doku haritaları kullandılar. Referansları polis yaka kameraları ve VHS kameralar. — [80.lv, 2023](https://80.lv/articles/developing-a-game-with-realistic-graphics-in-unreal-engine)
- **Balıkgözü (lens distorsiyonu):** Görüntünün kenarlarını büken bir post-process volume ve materyallerle yapıldı. — [80.lv, 2023](https://80.lv/articles/developing-a-game-with-realistic-graphics-in-unreal-engine)
- **Siyah kenarlar (vinyet/çerçeve):** Bunlar kameranın hemen önüne yerleştirilmiş bir görsel. Bu yüzden kamera sarsıntısına ve karakter hareketine tepki veriyor, çevredeki ışığa da tepki veriyor. Üstüne kromatik sapma ve gürültü eklendi. — [80.lv, 2023](https://80.lv/articles/developing-a-game-with-realistic-graphics-in-unreal-engine)
- **Kameranın göğse takılı olduğu (chest mount)** 2023 röportajında ayrıca anlatılmıyor. — [80.lv, 2023](https://80.lv/articles/developing-a-game-with-realistic-graphics-in-unreal-engine)
- **Işık:** Ana aydınlatma sistemi Lumen; gerekçe gerçekçilik ile performans dengesi. Aydınlatma HDRI'lerden (gerçek ışığın 360 derecelik çekimleri) üretiliyor. Ekip "bazı ışık türlerinin" gerçekçiliği çok artırdığını söylüyor ama ayrıntı vermiyor. — [80.lv, 2023](https://80.lv/articles/developing-a-game-with-realistic-graphics-in-unreal-engine)
- **Varlıklar:** Ekip küçük olduğu için Quixel Megascans ve Unreal Engine Marketplace varlıkları kullanıldı. Uzun vadeli hedef, varlıkları şirket içinde üretecek kadar personele ulaşmaktı. — [80.lv, 2023](https://80.lv/articles/developing-a-game-with-realistic-graphics-in-unreal-engine)
- **3D tarama:** 2026 röportajı, oyunun ultra-gerçekçiliği için gerçek mekânların 3D taramalarının kullanıldığını söylüyor. Kendi taramaları mı yoksa hazır tarama kütüphanesi mi olduğu belirtilmemiş. — [80.lv, 16 Ocak 2026](https://80.lv/articles/bodycam-developer-talks-the-studio-s-growth-bodycam-development-future-plans)
- **Atış mekaniği:**
  - Gerçekçilik için nişangâh ve sürekli arayüz yok.
  - Mermi namludan çıkıyor; isabet gerçek nişana bağlı.
  - Merminin hedefe ulaşması kısa ama görünür bir süre alıyor.
  - Vuruş izleri ve sesler yüzeye göre değişiyor.
  - Uzuv vuruşları kanamaya yol açıyor ve takip edilebilir kan izi bırakıyor.
  - "Her kafa vuruşu öldürücü."
  — [80.lv, 2023](https://80.lv/articles/developing-a-game-with-realistic-graphics-in-unreal-engine)
- **Motor ve çok oyunculu:** UE5 gerçekçiliği için seçildi. En büyük zorluk geniş bir PC yelpazesi için optimizasyondu. Ekibin sözleriyle: "Çok oyunculu kısım işin ¾'üydü"; ağ üzerinden çoğaltılan (replicated) gerçekçi animasyonlar zor bir konuydu. — [80.lv, 2023](https://80.lv/articles/developing-a-game-with-realistic-graphics-in-unreal-engine)
- **Çıkış:** Erken Erişim 7 Haziran 2024'te Windows için başladı. — [Wikipedia](https://en.wikipedia.org/wiki/Bodycam_(video_game))
- **Ekip büyümesi (2026):** Stüdyo başkanı Luca Dassier'e göre ekip 2 geliştiriciden yaklaşık 30 tam zamanlı çekirdek üyeye çıktı; ara sıra dış katkıcılar da var. Ekip birkaç ülkeye dağılmış ve çoğunlukla uzaktan çalışıyor. Viral patlama yaşandığında ekip hâlâ iki kişiydi. — [80.lv, 16 Ocak 2026](https://80.lv/articles/bodycam-developer-talks-the-studio-s-growth-bodycam-development-future-plans)
- **İşe alım ve araçlar:** Kurucuların koordinasyon ve tasarıma odaklanabilmesi için geliştirici ve sanatçı alındı. Yapı kurmak için deneyimli kişiler, yanlarına genç yetenekler getirildi. İletişim, pazarlama ve dağıtım için ayrı bir yayıncılık ekibi kuruldu. Jira ve Perforce'a geçildi. 2025 "stüdyo yapısını, araçları ve yayıncılık kolunu kurma" yılı oldu. — [80.lv, 2026](https://80.lv/articles/bodycam-developer-talks-the-studio-s-growth-bodycam-development-future-plans)
- **Finansman:** Yatırım ve yayıncı teklifleri reddedildi; stüdyo bağımsız kalıp oyunu kendisi yayımladı. Büyüme Erken Erişim gelirleriyle finanse edildi. Satış veya bütçe rakamı açıklanmadı. — [80.lv, 2026](https://80.lv/articles/bodycam-developer-talks-the-studio-s-growth-bodycam-development-future-plans)
- **2026 planı:**
  - Animasyonlar daha yüksek kaliteyle yeniden yapılıyor.
  - Daha büyük ve çeşitli haritalar geliyor.
  - Ekip iki gruba ayrıldı: biri büyük özellikler ve uzun vadeli güncellemeler, diğeri çok oyunculu, eşleştirme, sıralama ve ilerleme üzerinde çalışıyor.
  - Dassier'in sözü: "Bu tür bir büyüme yaşarken çok uzun süre yalnız kalmayın."
  — [80.lv, 2026](https://80.lv/articles/bodycam-developer-talks-the-studio-s-growth-bodycam-development-future-plans)

### Inferences
- Bodycam'in "gerçek görüntü" etkisi büyük ölçüde iki katmandan geliyor: ucuz ama etkili kamera ve lens hileleri (ekran-uzayı balıkgözü, kameraya bağlı ve sarsıntıyla hareket eden çerçeve, gürültü, kromatik sapma) ile hazır fotogrametrik varlıkların (Megascans) Lumen ve HDRI altında gösterilmesi. Bunların hepsi küçük bir ekibin yapabileceği şeyler. Unity HDRP'de de karşılığı var: Lens Distortion ve Panini override'ları, Film Grain, Chromatic Aberration, Physical Sky veya HDRI Sky, kameraya bağlı bir overlay quad.
- Çerçevenin ışığa ve harekete tepki vermesi, onu sabit bir UI vinyeti yerine dünya-uzayında bir obje gibi davranan katman olarak düşünmeyi öneriyor.

### Gaps
- Kamera hareketinin sayısal ayarları (göğse takılı ofset, gecikme/yay sabiti, FOV) için birincil kaynak bulunamadı. YouTube geliştirici röportajı ([Dev interview - Bodycam](https://www.youtube.com/watch?v=ncHaaj_GT5g)) incelenemedi.
- Toplam geliştirme süresi kesin olarak verilmiyor. Eylül 2023'te projenin yaklaşık bir yıllık olduğu söylenmiş; buradan Erken Erişim'e kadar yaklaşık 2 yıl çıkıyor, ama bu bir çıkarım.
- Animasyonların motion capture mı yoksa hazır paket mi olduğuna dair birincil bilgi yok. 2026'da animasyonların yeniden yapıldığı biliniyor.
- Satış, bütçe ve Reddit AMA içeriği bulunamadı.

## 2. Unrecord (DRAMA, UE5): kamera, animasyon, "gerçek mi?" tartışması, motor, Megascans

### Takeaway
DRAMA, Nisan 2023'teki tanıtım videosunun "gerçek görüntü olmadığını" UE5 editöründe çekilmiş bir noclip videosuyla kanıtladı. Realizmi büyük ölçüde kamera konumu ve hareketi (ellere gecikmeli tepki veren göğüs kamerası hissi), otomatik pozlama geçişleri ve el yapımı sahneler (Megascans, kendi içerikleri ve mağaza varlıkları) sağlıyor. Stüdyo Aralık 2025'te Tencent'ten azınlık yatırımı aldı. Ekip 2 programcıdan 10 geliştiriciye büyüdü. Bulunan en yeni kaynağa (Ağustos 2026) göre çıkış tarihi yok.

### Cited Findings
- **Motor ve görüntünün gerçekliği:** DRAMA'nın SSS'sine göre oyun UE5'te yapılıyor, gerçek video veya harici render kullanılmıyor. Demo "bir executable'dan klavye ve fareyle oynanarak kaydedildi." Oyun VR değil ve büyük olasılıkla olmayacak. Konsollara taşımada bir sorun görmüyorlar. — [80.lv, 21 Nisan 2023](https://80.lv/articles/the-drama-team-answers-players-questions-about-unrecord-a-ue5-powered-fps-with-photorealistic-graphics)
- **Noclip kanıtı:** Alexandre "esankiy" Spindler, UE5 viewport'unda kamerayı serbest bırakıp seviyenin içinden geçtiği bir kamera arkası video paylaştı. — [PC Gamer, Nisan 2023](https://pcgamer.com/unrecord-dev-posts-noclip-video-to-prove-the-realistic-bodycam-fps-isnt-fake); [80.lv](https://80.lv/articles/the-drama-team-answers-players-questions-about-unrecord-a-ue5-powered-fps-with-photorealistic-graphics)
- **Sahneler taranmadı, el yapımı:** Level tasarımcısı Michele Evangelista'nın Motherboard röportajına göre sahneler Megascans, stüdyonun kendi içerikleri ve mağaza varlıklarıyla "elle" kuruldu. Bu bilgi ikincil haber özetinden alındı. — [PCGamesN](https://www.pcgamesn.com/unrecord/bodycam-fps-game-steam); [Creative Bloq](https://www.creativebloq.com/news/unrecord-is-an-optical-illusion)
- **Kamera:** İkincil analizlere göre kamera ellerin hareketini gecikmeli izliyor, sanki göğsün hareketine tepki veriyormuş gibi. Pozlama efekti gökyüzünü patlamış beyazdan bulutluya geçiriyor. Spindler'in önceki yorumları "doğru konumlandırmayı ve kameranın tam olarak nasıl hareket etmesi gerektiğini" bulmaya odaklanıyor. — [Creative Bloq](https://www.creativebloq.com/news/unrecord-is-an-optical-illusion); [Digital Trends](https://www.digitaltrends.com/computing/unrecord-took-internet-by-storm/)
- **Hareket tutması (motion sickness):** Stüdyo, kamera hareketini ve efektleri hareket tutmasına duyarlı oyuncular için ayarlanabilir kılmak üzerinde çalıştığını söyledi. — [Digital Trends (arama özeti)](https://www.digitaltrends.com/computing/unrecord-took-internet-by-storm/)
- **Sıkıştırmanın katkısı:** Video Twitter'da viral oldu. Platformun ağır video sıkıştırması yapay görünen ayrıntıları bulanıklaştırmış olabilir; bu bir gazeteci yorumu. — [Creative Bloq](https://www.creativebloq.com/news/unrecord-is-an-optical-illusion)
- **Gizlilik politikası (Ocak 2024):**
  - Taklitçilerden korunmak için yeni çalışmaları gizli tutuyorlar. "Vizyonumuzun öğelerinin sektörde görünmesinden gurur duyuyoruz" ama "pek çok yeni, yenilikçi öğe ekliyoruz."
  - "Kamuya gösterdiğimiz, yaptığımız işin küçük bir parçası."
  - "Amacımız oyunu hızlı kâr için aceleye getirmek değil."
  — [80.lv, 26 Ocak 2024](https://80.lv/articles/the-drama-team-shares-some-updates-on-their-hyper-realistic-unrecord-shooter)
- **Finansman ve ekip (Aralık 2025):** Tencent DRAMA'da azınlık hissesi aldı. CEO ve kurucu Theo Hiribarne: "İki yıl sonra 10 geliştiriciyiz ve hâlâ işe alıyoruz." Stüdyo iki programcıyla başlamıştı. Oyun şu an tamamen üretimde, çıkış tarihi yok. 2026 boyunca güncelleme sözü verildi. — [GamingBolt, 17 Aralık 2025](https://gamingbolt.com/unrecord-has-been-fully-funded-by-tencent-buying-minority-stake-in-developer-drama/amp); [Automaton (Japonca)](https://automaton-media.com/articles/newsjp/unrecord-20251217-374120/)
- **2026 durumu:** Ağustos 2026 tarihli bir Alman rehberi, DRAMA'nın Temmuz sonunda X'te "grinding hard" yazdığını aktarıyor ve 2027'den önce çıkışı olası görmüyor. Bu ikincil bir kaynak. — [GamePro.de](https://www.gamepro.de/artikel/unrecord-alle-infos,3445216.html)

### Inferences
- Unrecord ile Bodycam aynı reçeteyi paylaşıyor: UE5, Lumen, Megascans, geniş açılı ve bozulmuş lens, el ve silah hareketine gecikmeli bağlanmış kamera, otomatik pozlama. Unrecord tek oyunculu ve sinematik yönelimli olduğu için daha kontrollü sahne aydınlatması kullanıyor olabilir (spekülasyon).
- Unrecord'un açıkladığı ekip büyüklüğü (10 kişi, uzun ve gizli geliştirme) ile Bodycam'inki (yaklaşık 30 kişi, Erken Erişim yoluyla canlı geliştirme) iki farklı iş modelini temsil ediyor.

### Gaps
- Unrecord'un animasyonlarının motion capture mı yoksa prosedürel mi olduğu, lens parametreleri ve kamera montajı hakkında geliştiricinin kendi teknik açıklaması bulunamadı. Steam SSS'si tam olarak incelenemedi.
- IGN'in aynı UE5 varlıklarını indirerek videoyu doğruladığı iddiası yalnızca arama özetinde görüldü, doğrulanamadı.

## 3. Ready or Not / Ground Branch / Zero Hour: CQB haritaları, yapay zekâ, silah kullanımı, animasyon, ses

### Takeaway
Ready or Not'ın en iyi belgelenmiş yanı yapay zekâsı: utility-based AI, arketip veri tabloları ve navmesh'ten üretilen "World Data" (stack-up noktaları, clear noktaları, tehdit seviyeleri). Ekip yaklaşık 40 kişi ve tamamen uzaktan çalışıyor; 2024'te UE4.27'den UE5.3'e geçtiler. Ground Branch, eski Red Storm geliştiricisi John Sonedecker'ın 4 çekirdek kişilik ekibiyle UE4'te yapıldı ve 2025'te MicroProse'a geçti. Zero Hour (görevde "M3 Studios" denmiş, doğrusu M7 Productions ve Attrito) 33 kişilik Bangladeşli bir ekibin SWAT 4'ten ilham alan, büyük olasılıkla Unity ile yapılmış CQB oyunu.

### Cited Findings
**Ready or Not (VOID Interactive)**
- **Ekip:** 4 kişiyle başladı; birkaç ay sonra bir animatör ve bir ses tasarımcısı katıldı. Mayıs 2023'te yaklaşık 40 kişi çalışıyordu, hepsi uzaktan, fiziksel stüdyo yok. Kurucular Stirling (COO, Avustralya) ve Ryan (CTO, Yeni Zelanda). CEO Julio maaşları finanse etti. İlk proje adı CODE 10 idi; yaklaşık bir yıl sonra hurdaya çıkarılıp yeniden başlandı. — [80.lv, 26 Mayıs 2023](https://80.lv/articles/ready-or-not-devs-on-the-game-s-mechanics-npc-ai-early-access-experience)
- **Yapay zekâ mimarisi:**
  - Şüpheliler ve siviller için utility-based AI kullanılıyor: her eylem, response curve'lerle şekillenen ve toplama, çıkarma, çarpma veya bölmeyle birleşen ağırlıklı "considerations" ile puanlanıyor.
  - En yüksek puanlı eylem bir Activity System üzerinden çalışıyor. Kararsızlığı önlemek için commitment süreleri, devam eden eylemi bozmak için Commit Interrupt'lar var.
  - "Gates" eylemleri tamamen engelleyen true/false kontrolleri (ör. cooldown).
  - Kapı kırma gibi somut eylemler hâlâ state machine kullanıyor.
  — [80.lv, 2023](https://80.lv/articles/ready-or-not-devs-on-the-game-s-mechanics-npc-ai-early-access-experience)
- **Arketipler ve SWAT ekip yapay zekâsı:**
  - Tasarımcılar yaklaşık 50 arketip (yapay zekâ kişiliği) tanımlayıp veri tablolarıyla atıyor.
  - SWAT yapay zekâsı TeamBreachAndClearActivity ve FallInActivity (lideri yılan gibi izleme) gibi aktiviteler kullanıyor.
  - Emirleri bir "SWAT Manager" world subsystem yönetiyor.
  — [80.lv, 2023](https://80.lv/articles/ready-or-not-devs-on-the-game-s-mechanics-npc-ai-early-access-experience)
- **CQB ve level tasarımı:**
  - "World Data" navigation mesh'ten üretiliyor ve stack-up noktaları, clear noktaları ve Low'dan Extreme'e tehdit seviyeleri içeriyor.
  - Seviyeler, karmaşık geometri ve oyuncuyu tedirgin eden görüş hatlarıyla yakın mesafe çatışmanın tehlikesini hissettirmek üzere tasarlanıyor.
  - Her seviyenin kendi şüpheli ve sivil davranış profilleri var: askeri eğitimli şüpheliler siper alıp baskı ateşi açıp kuşatıyor, siviller kaçıyor ya da üstüne koşuyor.
  — [80.lv, 2023](https://80.lv/articles/ready-or-not-devs-on-the-game-s-mechanics-npc-ai-early-access-experience)
- **Okunabilirlik:** Yeni şüpheli hareket sistemi şüphelileri okunabilirlik için yavaşlatıyor. "Şaşırma" animasyonları oyuncuya durumu kavraması için kısa bir süre tanıyor. — [80.lv, 2023](https://80.lv/articles/ready-or-not-devs-on-the-game-s-mechanics-npc-ai-early-access-experience)
- **Silahlar:** Silahlar bilinçli olarak birbirine benzer tutuldu ki odak taktik ve takım çalışmasında kalsın. Farklar ses, animasyon ve atış hissinden geliyor. — [80.lv, 2023](https://80.lv/articles/ready-or-not-devs-on-the-game-s-mechanics-npc-ai-early-access-experience)
- **Danışmanlık:** Özel bir Discord kanalında bir SWAT komutanı geri bildirim veriyor. Polis ve askerî personele danışıldı, birkaç çalışanın silah ve taktik ekipman deneyimi var. Baş oyun tasarımcısına göre taktik "bir bilim değil, bir sanat." — [80.lv, 2023](https://80.lv/articles/ready-or-not-devs-on-the-game-s-mechanics-npc-ai-early-access-experience)
- **İş modeli ve rakamlar:**
  - Önce kendi kaynaklarıyla finanse edildi; 2019 ortasında Supporter paketi ön satışı yapıldı.
  - 2021'de kısa bir yayıncı anlaşması karşılıklı kararla sona erdi.
  - Erken Erişim 17 Aralık 2021'de başladı.
  - Yaklaşık 3,2 milyon tekil kullanıcı ve %92 olumlu puan.
  - Erken Erişim geri bildirimiyle aşırı agresif ve sersemletmeye rağmen teslim olmayan yapay zekâ düzeltildi.
  — [80.lv, 2023](https://80.lv/articles/ready-or-not-devs-on-the-game-s-mechanics-npc-ai-early-access-experience)
- **UE5'e geçiş:** UE4.27'den UE5.3'e geçiş Haziran 2024 geliştirme bülteninde tamamlanmış olarak duyuruldu. Yeni içerikten önce yapıldı. Bazı açık kaynak modlama araçları UE5.3 ile uyumsuz kaldı ve VOID bunlar için ödül (bounty) koydu. — [VOID Dev Briefing Vol. 74](https://voidinteractive.net/ready-or-not-vol-74-development-briefing/)
- **2025 röportajı:** Yapay zekâ üzerinde altı ay çalışıldı; baş tasarımcı Sean Gorman'a göre "özellikle şüpheli ve sivil yapay zekâsı." "Çekirdek yapay zekâ sistemlerini değiştirirsek oyunu bozabilir." Sanat yönetmeni Mark'a göre "Her seviyeyi yeniden ele aldık." Konsol sürümü 15 Temmuz 2025'te çıktı. Bu bilgi arama özetinden alındı; makalenin tamamı açılamadı. — [Creative Bloq, Haziran 2025](https://www.creativebloq.com/3d/video-game-design/why-ready-or-not-feels-so-real-how-unreal-engine-5-is-delivering-next-level-immersion); [Wikipedia](https://en.wikipedia.org/wiki/Ready_or_Not_(video_game))

**Ground Branch (BlackFoot Studios)**
- **Stüdyo:** 2004'te eski Red Storm Entertainment geliştiricisi John Sonedecker tarafından kuruldu. Taktik shooter'ların "altın çağından" kalan boşluğu doldurmayı hedefleyen küçük bir stüdyo. — [GhostRecon.net röportajı](https://www.ghostrecon.net/html/interview-john-sonedecker.html); [Resmi ekip sayfası](https://www.groundbranch.com/about/dev-team/)
- **Çekirdek ekip:** John Sonedecker (Yaratıcı Yönetmen / Baş Sanatçı), Kris Rigby (Baş Programcı), Mikolaj "Mikson" Lawinski (Ses Tasarımcısı), Phil Carlisle (Yapay Zekâ Programcısı). — [groundbranch.com](https://www.groundbranch.com/about/dev-team/)
- **Yapay zekâ:** 2015'te Carlisle dost ve düşman yapay zekâ çözümü için UE4 üzerinde işbirliğine katıldı. — [groundbranch.com, Haziran 2015](https://www.groundbranch.com/2015/06/02/)
- **Geliştirme süreci:** Geliştirme defalarca başlayıp durdu; Kris Rigby katılınca hedefler örtüştü. — [GhostRecon.net, 2015](https://www.ghostrecon.net/html/interview-john-sonedecker.html)
- **Mülkiyet değişikliği:** Kasım 2025 geliştirici güncellemesine göre GROUND BRANCH BlackFoot'tan MicroProse'a geçti. Sonedecker danışman rolüne geçti ve V1035'in bitirilmesine yardım etti. — [Intel Report #028](https://www.groundbranch.com/2025/11/19/)
- **Tasarım felsefesi:** "Piyade otantikliği esastır"; Call of Duty tarzı blockbuster değil. — [Shacknews](https://shacknews.com/article/74571/in-ground-branch-infantry-authenticity-is-key)

**Zero Hour (M7 Productions ve Attrito, Bangladeş)**
- **İsim düzeltmesi:** Geliştirici "M3 Studios" değil, M7 Productions ve Attrito. Attrito'nun yönetmeni Nayeem Bin Haasan. 2020'de "33 kişilik küçük bir ekip"ti. Tüm varlıklar şirket içinde yapıldı. — [The Daily Star, 23 Temmuz 2020](https://www.thedailystar.net/toggle/news/everything-you-need-know-about-the-bangladeshi-multiplayer-fps-zero-hour-1935125)
- **Tasarım:**
  - SWAT 4 çok oyunculusu ve banka soygunu seviyesinden ilham alındı; 5v5 maçlar oynanıyor.
  - Savunanlar rehineyi seçtikleri bir odada tutuyor.
  - Çok katlı binalara iple inilebiliyor (rappel).
  - Savunanlar gözetim kamerası ve patlayıcı tuzak kurabiliyor.
  - İki taraf da elektriği kesip görüşü neredeyse sıfıra indirebiliyor.
  — [The Daily Star, 2020](https://www.thedailystar.net/toggle/news/everything-you-need-know-about-the-bangladeshi-multiplayer-fps-zero-hour-1935125)
- **Motor çelişkisi:** Wikipedia infobox'ı Unity diyor, bir mirror UE4 diyor. Daily Star ekibin Unity Asset Store'a erişimini anıyor; bu da Unity'yi destekliyor ama kesin değil. — [Wikipedia](https://en.wikipedia.org/wiki/Zero_Hour_(video_game)); [The Daily Star](https://www.thedailystar.net/toggle/news/everything-you-need-know-about-the-bangladeshi-multiplayer-fps-zero-hour-1935125)

### Inferences
- Ready or Not'ın yaklaşımı (navmesh'ten taktik noktalar, utility scoring ve arketip tabloları) Unity'de NavMesh ile özel bir utility AI katmanıyla birebir uygulanabilir. CQB yapay zekâsının "gerçek" hissettirmesinin anahtarı, karar katmanının yanında okunabilirlik ve tepki animasyonları (şaşırma, teslim olma).
- Zero Hour Unity ile yapıldıysa, Unity tabanlı küçük-orta ekiplerin gerçekçi CQB FPS üretebildiğine örnek oluyor. Ancak motor doğrulanmadı.

### Gaps
- Ready or Not'ın silah animasyon pipeline'ı (motion capture, prosedürel recoil, IK) ve ses teknolojisi (Wwise/FMOD) için birincil kaynak bulunamadı.
- Ground Branch'in prosedürel silah sistemi ve ses tasarımı hakkında ayrıntılı teknik kaynak bulunamadı.
- Zero Hour'un motoru kesinleşmedi.

## 4. Escape from Tarkov (Battlestate Games, Unity): silah hissi, prosedürel animasyon, ses, ışık, performans

### Takeaway
BSG Unity'yi derinden özelleştirdi: özel shader'lar, post efektleri ve ışık araçları, spherical harmonics ile gökyüzü ambient'i, iç mekânlarda stencil tabanlı ambient bölgeleri ve portallar, kendi culling scriptleri ve Mecanim'e özel bir Events sistemi. Silah kullanımı, geri tepme ve aşınma tamamen prosedürel bir fizik sistemiyle yönetilip silaha özel el yapımı animasyonlarla birleştiriliyor. Ses tarafında Steam Audio ile Oculus Spatializer arasında gidip gelindi. 2026 yol haritasında Unity 6 ve FSR 4 var.

### Cited Findings
- **Ekip (2018):** Yaklaşık 70 kişi şirket içinde, 30'dan fazla dış kaynak çalışıyordu. Lokasyonlarda 10'a kadar level tasarımcısı ve çevre sanatçısı vardı. — [80.lv, 31 Ocak 2018](https://80.lv/articles/escape-from-tarkov-game-tech-overview)
- **Unity özelleştirmeleri:**
  - Özel shader'lar, post efektleri ve ışık araçları.
  - Dış mekânda gökyüzü ambient'i için spherical harmonics.
  - İç mekânda ambient'i kısan stencil tabanlı bölgeler ve dış ambient'i içeri alan portallar.
  - Standart Unity dinamik ışık ve gölgeleri, kısaltılmış gölge mesafesi ve basitleştirilmiş gölge proxy'leriyle.
  - Unity occlusion culling yerine kullanılmayan objeleri render dışı bırakan özel scriptler.
  - Planlanan özel texture streaming.
  - Üretimde ciddi zaman kazandıran level tasarım araçları.
  — [80.lv, 2018](https://80.lv/articles/escape-from-tarkov-game-tech-overview)
- **Silah fiziği ve animasyonu:** Silah kullanımı, geri tepme ve aşınma tamamen prosedürel bir fizik sistemiyle yönetiliyor ve uzun bir ayarlanabilir parametre listesi sunuyor. Silaha özel el yapımı animasyonlar var: inceleme, dipçik katlama, atış modu değiştirme, şarjör kontrolü, tutukluk, stovepipe. Animasyon ekibinde ateşli silah deneyimi olan ve düzenli olarak atış poligonuna giden kişiler var. Animasyon sistemleri CPU'ya yük bindiriyor: "Oyunumuz CPU odaklı." — [80.lv, 2018](https://80.lv/articles/escape-from-tarkov-game-tech-overview)
- **Mecanim:** Unity vaka çalışmasına göre karakter animasyonunun silahlar kadar hassas olması gerekiyordu. Ekip, tüm etkileşimleri karşılamak için Mecanim'i özel bir Events sistemiyle genişletti. — [Unity Made With Unity](https://unity.com/made-with-unity/escape-from-tarkov)
- **CPU yükünün kaynağı:** Nikita Buyanov oyunun prosedürel animasyonlar ve ağ oyunu nedeniyle CPU odaklı olduğunu söyledi; "Unity kullanıyoruz ama birçok parçayı ve modülü kendimiz yazdık." — [GamingBolt röportajı](https://gamingbolt.com/escape-from-tarkov-interview-promising-an-immersive-combat-experience)
- **Varlıklar ve arazi:** Quixel Megascans şirketin izniyle kullanıldı; bazı benzersiz objeler şirket içinde tarandı. Genel arazi World Machine ile üretildi. — [80.lv, 2018](https://80.lv/articles/escape-from-tarkov-game-tech-overview)
- **Üretim akışı:** Konsept → kaba eskiz → mimari yerleşim → fizik ve görsel testli blockout → dış kaynaklı prop'lar → level tasarımcısı yerleşimi → son cila. — [80.lv, 2018](https://80.lv/articles/escape-from-tarkov-game-tech-overview)
- **Optimizasyon:** LOD'lar, imposter'lar, draw call sınırları, texture atlas'lar, obje birleştirme ve yeniden kullanım. Profiling için Unity ve üçüncü parti araçlar kullanılıyor. Ana RAM/VRAM sorunu dokular. — [80.lv, 2018](https://80.lv/articles/escape-from-tarkov-game-tech-overview)
- **Ses geçmişi:**
  - Steam Audio önce eklendi, hatalar yüzünden (çok katlı binalar, merdiven boşlukları) geçici olarak kaldırıldı, 12.10'da geri geldi.
  - 0.13 civarında Oculus Audio'ya geçildi ve ayak sesi yönü şikâyetleri başladı.
  - 0.13.0.2 ve 0.13.1.0 binaural ve Oculus Spatializer düzeltmeleri getirdi.
  - 0.16.7'de büyük bir ses revizyonu yapıldı.
  — [GameSpot 12.10](https://www.gamespot.com/articles/escape-from-tarkov-12-10-patch-notes-are-here/1100-6489402/); [Insider Gaming](https://insider-gaming.com/tarkov-patch-overhauls-immersive-audio/); [Wccftech 0.16.7](https://wccftech.com/escape-from-tarkov-patch-0-16-7-adds-fixes-for-audio-ai-and-several-highly-requested-quality-of-life-updates/)
- **2026 yol haritası:** Animatör Mihail Ivanov'a göre diğer silah modelleri de tam animasyon revizyonu alıyor; sıradaki Mosin. Unity 6'ya geçiş ve FSR 4.0 planlanıyor. Ready stance'ler (high/low ready) ekleniyor. — [PCGamesN](https://www.pcgamesn.com/escape-from-tarkov/high-low-ready-stances-ak-modding-rework)

### Inferences
- Unity'de bu tarz bir silah hissi için Tarkov modeli şöyle özetlenebilir: parametrik prosedürel katman (recoil, sway, inertia, aşınma) ile el yapımı animasyon klipleri birleştiriliyor, bunlar özel animasyon olaylarıyla bağlanıyor. Bunun bedeli CPU yükü.
- Tarkov'un ses deneyimi, Unity'de üçüncü parti spatializer (Steam Audio veya Oculus) seçiminin oyun hissini doğrudan etkilediğini ve bu kararı erken test etmek gerektiğini gösteriyor.

### Gaps
- 2018 sonrası BSG'nin render pipeline seçimi (Built-in, URP veya HDRP) için birincil kaynak bulunamadı. Bilinen tek şey Unity 6'ya geçiş planı.
- Steam Audio ile Oculus'un son durumu net değil. Kaynakların çoğu 2021–2023 tarihli.
- GDC konuşması veya Unity Unite sunumu bulunamadı.

## 5. Insurgency: Sandstorm ve diğer örnekler

### Takeaway
New World Interactive, katmanlı ses oynatma sistemi ve parça parça silah referans araştırmasıyla gerçekçiliği öne çıkarıyor. Unreal Fest Europe 2019'da balistik sistemi üzerine bir sunum yaptılar.

### Cited Findings
- **Ses:** Katmanlı oynatma sistemi, her silah katmanını oyun içi faktörlere göre gerçek zamanlı değiştirebiliyor. Bu bilgi arama özetinden alındı; spotlight sayfası 403 verdi. — [Unreal Engine Spotlight, 24 Aralık 2018](https://www.unrealengine.com/spotlights/how-insurgency-sandstorm-raises-the-bar-for-realistic-first-person-shooters)
- **Silah referansı:** Ekip her parçanın, bazen yaylara kadar, fotoğrafını ve videosunu topluyor. — [Unreal Engine Spotlight](https://www.unrealengine.com/spotlights/how-insurgency-sandstorm-raises-the-bar-for-realistic-first-person-shooters)
- **Sesle bilgi verme:** Geliştiriciler, oyuncunun yalnızca dinleyerek birkaç sonuç çıkarabileceği bir ses tasarımı yaptıklarını söylüyor. — [Xbox Wire, 13 Eylül 2021](https://news.xbox.com/en-us/2021/09/13/creating-immersion-and-intensity-in-insurgency-sandstorm/)
- **Unreal Fest Europe 2019:** Tasarım, prodüksiyon, kozmetikler ve balistik üzerine bir sunum yapıldı. — [Unreal Fest Europe 2019](https://www.unrealengine.com/events/unreal-fest-europe-2019/design-production-cosmetics-and-ballistics-for-insurgency-sandstorm)
- **Otantiklik:** Yapım başkanı Derek Czerkaski'ye göre ses dünyada otantiklik hissini sağlıyor. — [Shacknews](https://shacknews.com/article/115765/new-world-interactive-head-of-production-on-tech-in-gaming)

### Gaps
- Notice: The Bodycam, diğer bodycam klonları ve Arma Reforger'ın kamera hissi için araştırma yapılamadı (araç çağrısı limiti).

## 6. Ortak örüntüler: gerçekçi FPS'i "gerçek" hissettiren ne

### Takeaway
Belgelenmiş ortak noktalar: minimal arayüz ve nişangâh yokluğu, namludan çıkan ve uçuş süresi olan mermiler, yüzeye göre değişen vuruş ve ses, fotogrametrik varlıklar ile gerçekçi ışık, lens ve kamera kusurları, gecikmeli kamera hareketi, prosedürel silah fiziğiyle birleşen el yapımı animasyon, katmanlı ve uzamsal ses, uzman danışmanlığı.

### Cited Findings
- **Nişangâh ve arayüz:** Nişangâh yok, sürekli arayüz yok, mermi namludan çıkıyor (Bodycam). — [80.lv](https://80.lv/articles/developing-a-game-with-realistic-graphics-in-unreal-engine)
- **Kamera ve lens kusurları:** Balıkgözü, gürültü, kromatik sapma, harekete tepki veren çerçeve (Bodycam); gecikmeli kamera ve pozlama geçişi (Unrecord). — [80.lv](https://80.lv/articles/developing-a-game-with-realistic-graphics-in-unreal-engine); [Creative Bloq](https://www.creativebloq.com/news/unrecord-is-an-optical-illusion)
- **Fotogrametri:** Bodycam, Unrecord ve Tarkov üçü de Megascans kullanıyor. — [80.lv Bodycam](https://80.lv/articles/developing-a-game-with-realistic-graphics-in-unreal-engine); [PCGamesN Unrecord](https://www.pcgamesn.com/unrecord/bodycam-fps-game-steam); [80.lv Tarkov](https://80.lv/articles/escape-from-tarkov-game-tech-overview)
- **Prosedürel silah fiziği ve el yapımı animasyon:** Tarkov. — [80.lv](https://80.lv/articles/escape-from-tarkov-game-tech-overview)
- **Ses:** Katmanlı silah sesi (Insurgency); uzamsal ses (Tarkov). — [Unreal Engine](https://www.unrealengine.com/spotlights/how-insurgency-sandstorm-raises-the-bar-for-realistic-first-person-shooters); [Insider Gaming](https://insider-gaming.com/tarkov-patch-overhauls-immersive-audio/)
- **Uzman danışmanlığı:** SWAT komutanı (Ready or Not); silah kullanan animatörler (Tarkov). — [80.lv RoN](https://80.lv/articles/ready-or-not-devs-on-the-game-s-mechanics-npc-ai-early-access-experience); [80.lv Tarkov](https://80.lv/articles/escape-from-tarkov-game-tech-overview)

### Inferences
- Görsel gerçekçilik tek başına yetmiyor. Kamera "kusurları" ve oyuncunun bunlara tepki veren bedeni, gerçek görüntü hissini veren asıl katman. Head bob, ağırlık ve sound occlusion hakkında birincil sayısal kaynak bulunamadı; bunlar sektörde yaygın uygulamalar ama burada kaynakla desteklenmedi.

### Gaps
- Bu oyunların head bob, kamera ataleti veya occlusion için kullandığı sayısal değerler bulunamadı.

## 7. Ekip büyüklükleri, bütçeler, takvimler ve işe alınan disiplinler

### Takeaway
Bodycam 2 kişiden yaklaşık 30 kişiye, Unrecord 2 programcıdan 10 kişiye, Ready or Not 4'ten yaklaşık 40 kişiye büyüdü. Tarkov 2018'de yaklaşık 70 iç ve 30'dan fazla dış kaynaklı çalışana sahipti. Zero Hour 2020'de 33 kişiydi, Ground Branch 4 kişilik çekirdek ekiple çalıştı. Bütçe rakamları hiçbir oyun için açıklanmadı.

### Cited Findings
- **Bodycam:** 2 → yaklaşık 30 kişi; Jira, Perforce ve ayrı yayıncılık ekibi; Erken Erişim'le kendi kendini finanse etti. — [80.lv, 2026](https://80.lv/articles/bodycam-developer-talks-the-studio-s-growth-bodycam-development-future-plans)
- **Unrecord:** 2 programcı → 10 geliştirici; Tencent azınlık yatırımı. — [GamingBolt, 2025](https://gamingbolt.com/unrecord-has-been-fully-funded-by-tencent-buying-minority-stake-in-developer-drama/amp)
- **Ready or Not:** 4 → yaklaşık 40 kişi; erken eklenen ilk disiplinler animatör ve ses tasarımcısı. — [80.lv, 2023](https://80.lv/articles/ready-or-not-devs-on-the-game-s-mechanics-npc-ai-early-access-experience)
- **Escape from Tarkov:** yaklaşık 70 iç + 30'dan fazla dış kaynak; 10'a kadar level ve çevre sanatçısı. — [80.lv, 2018](https://80.lv/articles/escape-from-tarkov-game-tech-overview)
- **Zero Hour:** 33 kişi. — [The Daily Star, 2020](https://www.thedailystar.net/toggle/news/everything-you-need-know-about-the-bangladeshi-multiplayer-fps-zero-hour-1935125)
- **Ground Branch:** creative/art, programlama, ses ve yapay zekâ olmak üzere 4 çekirdek kişi. — [groundbranch.com](https://www.groundbranch.com/about/dev-team/)

### Inferences
- İlk eklenen disiplinler tutarlı bir tablo çiziyor: programlama ve 3D/VFX'ten sonra animasyon ve ses geliyor (RoN). Büyüme aşamasında prodüksiyon, araçlar ve yayıncılık ekleniyor (Bodycam).

### Gaps
- Bütçe rakamları hiçbir oyun için açıklanmadı.
