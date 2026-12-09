# Fab Asset Listesi — Fotogerçekçi Bodycam FPS (Unity 6 HDRP, Mac Apple Silicon)

> Hazırlanma tarihi: 2 Aralık 2026. Fiyatlar USD, vergi hariç, ve araştırma anındaki değerlerdir. Unity Asset Store ve Fab indirimleri sık değiştiği için satın almadan önce sayfayı kontrol et.
> Hedef: yaklaşık 30×40 m'lik kapalı bir depo/endüstriyel deathmatch haritası, daha iyi FPS kollar ve silahlar, karakterler, animasyonlar ve ses.
> Kısaltmalar: **Fab Std** = Fab Standard License. **UAS EULA** = Unity Asset Store Standard EULA. **"UE formatı"** = listede yalnızca Unreal Engine (.uasset) projesi var; FBX almak için Unreal Editor'den dışa aktarman gerekir (bkz. §B).
> "(doğrulanmadı)" notu, bilginin listede açıkça yazmadığını veya kaynakların çeliştiğini gösterir.

---

## İLK İNDİRİLECEKLER (Top 10)

| # | Ne | Neden önce bu | Fiyat |
|---|---|---|---|
| 1 | **Warehouse** (Quixel Megascans), https://www.fab.com/listings/a3149fab-3906-4043-b6ee-3937b752a06c | 85 depo asset'i: hasarlı duvarlar, paslı ekipman, istif raflar, kasalar. FBX+JPG, 1K–8K. Haritanın omurgası. | Ücretsiz |
| 2 | **Unfinished Building** (Quixel Megascans), https://www.fab.com/listings/25f2e7e5-5cca-48a5-99a3-35c38b8240ac | 78 asset: iskelet yapı, yıpranmış duvarlar, kırık pencereler, moloz. FBX, 1K–8K. Depoya "terk edilmiş" katman ekler. | Ücretsiz |
| 3 | **Megascans yüzey seti** (§2'deki tablo): Dusty Concrete Floor, Smooth/Stained Concrete Wall, Corrugated Metal Sheet, Rusty Metal Sheet, Industrial Abandoned Factory Wall Brick | Zemin ve duvarların %80'ini bu 6–8 malzeme karşılar. | Ücretsiz |
| 4 | **Megascans decal seti** (§2): Oil Stain, Large Oil Stain, Concrete Crack, Leakage, Damp Concrete Patch, Graffiti, Tire Tracks On Concrete | HDRP Decal Projector ile fotogerçekçiliği en ucuza artıran adım. | Ücretsiz |
| 5 | **Megascans prop seti** (§3): Metal Pallet Racking, Wooden Pallet, Cardboard Box, Rusty Metal Barrel, Wooden Cable Reel, Electrical Box, Fluorescent Ceiling Lamp | Deathmatch siperleri ve görsel doku. | Ücretsiz |
| 6 | **FPS Animation Framework** (KINEMATION), https://assetstore.unity.com/packages/tools/animation/fps-animation-framework-238641 | Unity için prosedürel FPS animasyon sistemi: sway, recoil, IK, ADS. Built-in/URP/HDRP, Unity 6000.0 uyumlu. | Liste fiyatı $29.99 (araştırma anında %50 indirimle $14.99) |
| 7 | **Tactical FPS Shooter Pack** (KINEMATION, Fab), https://www.fab.com/listings/76c5f2b0-ea55-461c-8b3c-811a9deb3279 | Unity formatı dahil. 4 gerçekçi silah (tabanca, tüfek, pompalı, sniper), operatör modeli; draw/holster/inspect/mag check/taktik ve boş reload, idle/walk/sprint. | $99.99 |
| 8 | **Mixamo** (Adobe), https://www.mixamo.com | Ücretsiz, Unity Humanoid'e doğrudan uyan tüfek/tabanca lokomosyonu, ölüm ve hit animasyonları. NPC/bot ve 3. şahıs görünüm için hızlı başlangıç. | Ücretsiz |
| 9 | **Modular Soldiers (Photoscanned)** (The Tales Factory), https://assetstore.unity.com/packages/3d/characters/humanoids/humans/modular-soldiers-photoscanned-207377 | Fotogrametri asker; modüler, rig'li, HDRP malzemeleri var. Unity'ye en az zahmetle girecek gerçekçi karakter. | $49.99 |
| 10 | **Ses:** Sonniss #GameAudioGDC paketleri (https://sonniss.com/gameaudiogdc) + **AAA Realistic Gunshots – 660 Weapon Sounds** (https://www.fab.com/listings/231b1f41-67a7-46bb-82bb-cd32207e6b79) | Sonniss: on GB'larca ücretsiz, ticari kullanıma açık ses. Gunshots paketi: 22 silah, her atış için yakın/uzak × iç mekan/dış mekan perspektifi ve burst tail'ler, WAV + Unity. | Ücretsiz + $29.99 |

**Bütçe özeti:** Yalnızca ücretsizlerle (1–5, 8, Sonniss) harita ve temel ses tamamlanır. Önerilen asgari ücretli set (6, 7, 9 ve Gunshots) liste fiyatlarıyla yaklaşık **$210**, indirimlerle daha az tutar.

---

## A. Lisans özeti ve tuzaklar (Unity projesi için önemli)

1. **Fab Standard License motordan bağımsızdır.** Fab'ın lisans özeti kullanımın "Unreal Engine ile sınırlı olmadığını" yazar. Fab'dan alınan asset'i birlikte çalıştığın kişilerle proje içinde (özel repo dahil) paylaşabilirsin. Asset'i tek başına yeniden satamaz veya dağıtamazsın; yalnızca bitmiş ürünün içinde dağıtılabilir. Atıf gerekmez. Kaynak: https://www.fab.com/eula
2. **Personal ve Professional katmanı:** Son 12 ayda brüt geliri $100.000'ın altındaysa Personal, üstündeyse Professional katmanı. İki katman aynı hakları verir; satın aldıktan sonra eşiği aşarsan yükseltmen gerekmez. Kaynak: https://dev.epicgames.com/documentation/en-us/fab/licenses-and-pricing-in-fab
3. **Megascans'in fiyat geçmişi:**
   - 2019–2024: Unreal kullanıcılarına ücretsizdi, ama bu ücretsiz plan **yalnızca Unreal Engine'de** kullanıma izin veriyordu.
   - Ocak 2025: Fab'da kütüphanenin çoğu ücretli oldu.
   - 5 Kasım 2026: Quixel tüm kütüphanenin Fab'da yeniden ücretsiz olduğunu duyurdu; geçiş 12 Kasım 2026'da tamamlandı. 1 Ocak 2025 sonrası Megascans alımları 2026 sonuna kadar Epic hesap bakiyesine iade ediliyor.
   - Kaynaklar: https://quixel.com/news/update-megascans-are-going-free-again , https://digitalproduction.com/2026/11/13/quixel-megascans-free-again
4. **TUZAK — eski Bridge/Quixel.com indirmeleri:** Daha önce Bridge veya Quixel.com üzerinden "ücretsiz UE planı" ile indirilen dosyalar, edinildikleri günkü lisansa (UE-only) tabi kalır. Epic'in Mart 2025 duyurusuna göre 22 Ekim 2024'ten önce ücretsiz claim edilenler Fab'a taşınmadı. **Unity için her şeyi Fab'dan yeniden "Add to Library" ile al ve oradan indir.** Böylece Fab Standard License geçerli olur. Kaynak: https://forums.unrealengine.com/t/megascans-update-march-2025/2419561
5. **TUZAK — Epic Games'in kendi içerikleri:** Yayıncısı "Epic Games" olan listeler (Paragon, City Sample, Animation Starter Pack, Game Animation Sample, "Deserted: Domination Props" vb.) Epic Content License kapsamında olabilir. Bu lisans bazı içerikleri "UE-Only Content" olarak tanımlar, yani yalnız Unreal'da kullanılabilir. **Unity projesinde Epic Games yayınlı asset kullanma; her listede lisans alanını kontrol et.** Kaynak: https://www.unrealengine.com/eula/content
6. **"Unreal Engine" formatı lisans kısıtı değildir.** Birçok Fab listesinde "Included formats: Unreal Engine" yazar; bu, dosyanın .uasset olduğu anlamına gelir. Fab Std ile Unity'de kullanmak serbesttir ama FBX almak için Unreal Editor'de açıp dışa aktarman gerekir. Unreal Mac Apple Silicon'da çalışır. Malzemeler Unity'ye taşınmaz; HDRP'de yeniden kurulmalıdır.
7. **Eski "UE Marketplace License":** Unreal Marketplace'ten taşınan bazı ürünler geçici olarak eski lisansla görünebilir; Epic bu lisansı kaldırıyor. Bu tür bir listede lisans alanını kontrol et (doğrulanmadı: üçüncü parti içerikte genelde diğer motorlara izin verildiği biliniyor).
8. **Unity Asset Store:** UAS EULA geçerlidir. Çoğu paket "Extension Asset" türündedir ve koltuk (seat) başına lisanslanır; ekip büyürse koltuk sayısına dikkat et. Single Entity veya Multi Entity seçeneği vardır.
9. **Ses lisansları:**
   - Sonniss GDC: telifsiz ve ticari kullanıma açık, atıf gerekmez, sınırsız proje. Sesleri ses efekti olarak yeniden dağıtmak ve **AI/ML eğitiminde kullanmak yasak**. Lisans v2.0, 27 Ağustos 2026. Kaynak: https://sonniss.com/gdc-bundle-license/
   - Mixamo: Adobe ID ile ücretsiz; oyunlarda telifsiz, ticari kullanım serbest. Ham karakter veya animasyon dosyalarını dağıtamazsın; ML eğitimi yasak. 2026 tarihli resmi bir güncelleme bulamadım, bu yüzden kesin değil. SSS: https://helpx.adobe.com/creative-cloud/faq/mixamo-faq.html
10. **Gerçek marka ve logolar:** Silah modellerinde gerçek üretici logoları olabilir. Örneğin SpatialNeglect'in AR-15 modelinde logolar özellikle kurgusal markalarla değiştirilmiş. Orijinal oyun için logosuz veya kurgusal markalı modelleri tercih et.

---

## B. Fab'dan Unity 6 HDRP'ye aktarım (2026 itibarıyla)

**Resmi yol: Fab in Launcher (Epic Games Launcher, Eylül 2025'ten beri)**
- Windows ve Mac'te çalışır.
- Desteklenen dışa aktarma hedefleri arasında **Unity 6 ve sonrası, 2023, 2022** var.
- Dokümanda Unity için Built-in, URP ve HDRP listeleniyor.
- Kaynaklar: https://dev.epicgames.com/documentation/en-us/fab/exporting-assets-from-fab-in-launcher , https://dev.epicgames.com/documentation/en-us/fab/setting-up-assets-for-fab-in-launcher

**Adımlar:**
1. Unity 6 HDRP projesini bir kez açıp kapat. Plugin kurulurken Unity kapalı olmalıdır.
2. Epic Games Launcher → Fab sekmesinde asset'i bul. Ücretsiz olanlar için de "Add to My Library" yap.
3. Ayarlar: Fab ayarlarında varsayılan Export Target'ı (Unity) ve **Megascans kalite katmanını** seç. Haritanın büyük yüzeyleri için High, küçük proplar için Medium yeterli.
4. Listede **Export target → Unity** seç. İlk kullanımda "Install plugin"e bas, açılan pencerede tekrar onayla.
5. **Format → FBX** seç. Epic, Megascans için Unity'de FBX'i optimal format olarak öneriyor.
6. Unity'yi aç ve Launcher'da **Export**'a bas. Plugin dosyaları projeye aktarır.
7. **Alternatif (plugin sorun çıkarırsa):** fab.com'dan ZIP indir (FBX + JPG doku), Unity'de `Assets/ThirdParty/Megascans/...` altına sürükle. 2025–2026 forumlarında bazı DCC plugin'lerinin sessizce başarısız olduğu bildirildi. Unity plugin'i için ayrı bir sorun raporu görmedim, ama yine de bu yolu yedek olarak tut.

**HDRP malzeme dönüşümü.** Plugin'in HDRP Mask Map'i otomatik paketleyip paketlemediği resmi dokümanda yazmıyor (doğrulanmadı). Bir 2025 forum başlığında kullanıcılar elle dönüşümü "zahmetli" buluyor ve cevapsız kalmış. Kendin yapman gerekebilir:
- **HDRP/Lit Mask Map:** R = Metallic, G = AO, B = Detail Mask, A = Smoothness.
  - Megascans'te **Gloss** haritası varsa doğrudan Smoothness olarak kullan. Yoksa Roughness'ı ters çevir (1 − R).
  - Metalness haritası yoksa R kanalını 0 bırak. Metal yüzeylerde (ör. Corrugated Metal Sheet) Metalness haritası var.
- **Normal map:** Fab varsayılan olarak DirectX normal kabul eder; Unity OpenGL (Y+) bekler. Işık ters görünüyorsa Unity 6 Texture Import'ta **"Flip Green Channel"** seçeneğini aç (doğrulanmadı: Megascans paketinin hangi kuralla geldiği; görsel olarak kontrol et).
- **Displacement:** HDRP Lit'te Height Map + Pixel Displacement (POM) veya Tessellation shader olarak kullan. Zeminde POM yeterli.
- **Decal'lar:** HDRP **Decal Projector** + HDRP/Decal shader kullan. Base Color + Opacity (alfa), Normal ve Mask kanallarını bağla. HDRP Asset'te Decal Layers'ı aç.
- **Su birikintileri:** Megascans'te özel "puddle" decal'ı az. HDRP Decal'da yüksek smoothness'lı bir maske ile ıslak zemin efekti yapılabilir. Damp Concrete Patch ve Oil Stain decal'ları iyi bir başlangıç.
- **Otomasyon önerisi:** Bu paketlemeyi bir Unity Editor script'i yapabilir. Klasördeki `_Albedo/_Roughness/_Gloss/_AO/_Metalness/_Normal/_Displacement` sonekli dokuları okuyup Mask Map üretir ve HDRP/Lit malzemesi oluşturur. Asset'leri bana verdiğinde bunu yazabilirim.
- **Performans (Mac Apple Silicon):** Fab'da 8K değil 2K/4K seç. Unity'de Max Size'ı 2048 yap ve ASTC sıkıştırma kullan (macOS'ta BC7/ASTC desteği Unity sürümüne bağlı; Build Profile'da kontrol et).

**"Unreal Engine" formatlı listeler için (ör. Janxo3D karakterleri, Kubold Fab sürümü):**
1. Unreal Engine 5.x (Mac sürümü) ile boş bir proje oluştur.
2. Fab'dan "Add to project" ile asset'i ekle.
3. Content Browser'da sağ tık → Asset Actions → **Export** → FBX. İskelet ve animasyon için "Export Preview Mesh" seçeneğini kullan.
4. Unity'de rig'i **Humanoid** olarak ayarla. UE Mannequin/Manny iskeleti Unity Humanoid'e genelde otomatik eşlenir; parmak ve twist kemiklerini kontrol et.

---

## 1. Ortam kitleri (depo / fabrika / terk edilmiş iç mekan)

| Ad | URL | Fiyat | Lisans | Formatlar | Poly / Doku | Neden |
|---|---|---|---|---|---|---|
| **Warehouse** (Quixel Megascans) | https://www.fab.com/listings/a3149fab-3906-4043-b6ee-3937b752a06c | Ücretsiz | Fab Std | FBX + JPG (ayrıca UE 5.4–5.6 sahne dosyası) | 1K/2K/4K/8K JPG; poly belirtilmemiş | Bodycam tarzının birebir kaynağı (Megascans); 85 depo asset'i, Unity'yi açıkça destekliyor. |
| **Unfinished Building** (Quixel Megascans) | https://www.fab.com/listings/25f2e7e5-5cca-48a5-99a3-35c38b8240ac | Ücretsiz | Fab Std | FBX + JPG | 1K–8K; 78 asset | İnşaat iskeleti, kırık pencere, moloz; depo içine ara bölmeler ve siperler için. |
| **Megascans "Industrial Abandoned Factory" parçaları** (tek tek: Panel Console Modular, Railing Metal Modular, Staircase Concrete, Window Worn 01–03, Pipe Metal Rusted, Box Electrical) | Arama: https://www.fab.com/search?q=Abandoned%20Factory&seller=Quixel%20Megascans · örn. merdiven: https://www.fab.com/listings/fb788a88-be6d-4fbb-adb9-cf8e05418f04 · korkuluk: https://www.fab.com/listings/da59e897-b970-48c5-8293-b63109e495e8 | Ücretsiz | Fab Std | FBX / glTF (3D); yüzeyler doku seti | Tema texel yoğunluğu 4096 px/m | Kontrol odası ve köprü (catwalk) için modüler, aynı temaya ait tutarlı parçalar. Fab'da tek paket olarak bulamadım; parça parça al. |
| **Derelict Corridor Megascans Sample** (Quixel) | https://www.fab.com/listings/d825ff9c-77da-45a4-9619-c989e6dfdda6 | Ücretsiz | Fab Std | Yalnız UE projesi | Basın haberlerine göre 262 taranmış asset | UYARI: UE formatı. Mac'te Unreal ile açıp FBX dışa aktarılabilir; Unity'de referans ve parça kaynağı olarak değerli. |
| **Warehouse Essentials Pack – Free 3D** (ModelVault3D) | https://www.fab.com/listings/a54e6a71-41bf-4e43-a30e-b6d0abf3ff2e | Ücretsiz | Fab Std (doğrulanmadı) | Blender, FBX, GLB | Belirtilmemiş | Transpalet, palet ve kablo makarası; doğrudan FBX. |
| **Pallet+Boxes+Forklift .::RAWscan::.** (Spogna) | https://www.fab.com/listings/68c9148c-67b5-44a4-8e26-94db61ed94b3 | Ücretsiz | Fab Std (doğrulanmadı) | OBJ (+GLB/glTF/USDZ) | Belirtilmemiş; fotogrametri | Ücretsiz **forklift** taraması. Megascans'te forklift bulamadım. Ham tarama olabilir; retopo/decimate gerekebilir. |
| **Factory Pack Vol.1** (MeikWModels) | https://www.fab.com/listings/0c3f584b-98e6-416d-83bf-79a36de579db | Ücretsiz | Fab Std (doğrulanmadı) | Yalnız UE | 151 mesh | UYARI: UE formatı. Modüler hangar/hol duvarları; Megascans'le birleştirilecek iskelet yapı için. Satıcı yalnız Windows'ta test etmiş. |
| **Factory Environment Collection** (Denys Rutkovskyi) | https://www.fab.com/listings/2ee66462-8c2b-4303-892c-83f7fc0d9b3e | Ücretsiz | Fab Std (doğrulanmadı) | Yalnız UE | Belirtilmemiş | UYARI: UE formatı. Kamyon fabrikası (montaj hattı, depo, forklift); büyük ve stilize/gerçekçi karışık; parça madenciliği için. |
| **Construction Site VOL. 2 – Tools, Parts, and Machine Props** (Dekogon) | https://www.fab.com/listings/079a0cd7-72e5-40d3-bc91-2ffff6bf1782 | Ücretsiz | Fab Std (doğrulanmadı) | **Unreal + Unity** | 52 mesh; dokuların çoğu 2048 | AAA kalitesinde alet ve makine propları, Unity formatı dahil. |
| **old Abandoned Warehouse Interior And Exterior** (Eight Vertex) | Fab: https://www.fab.com/listings/e11abd8e-7295-481a-8eea-7fa76fc58866 · UAS: https://assetstore.unity.com/packages/3d/environments/industrial/old-abandoned-warehouse-interior-and-exterior-urp-hdrp-textures-337554 | Fab $59.99 / UAS $69.40 | Fab Std / UAS EULA | Unity, FBX, OBJ, GLB, Blender, Maya | Yaklaşık 198 bin üçgen; 4K/2K/1K; **HDRP paketli dokular hazır** (MaskMap) | Kutudan çıktığı gibi HDRP'ye uyumlu, iç ve dış mekanlı terk edilmiş depo kabuğu. |
| **Warehouse – Abandoned Factory District** (ScansFactory, UAS) | https://assetstore.unity.com/packages/slug/301016 | Liste $64.99 (araştırma anında $32.49) | UAS EULA | Unity paketi (Built-in/URP/HDRP; Unity 6000.0 testli) | 5.9 GB; fotogrametri | Unity'de HDRP'ye hazır, fotogrametrik depo. Bodycam görünümüne en yakın hazır Unity seçeneği. |
| **Modular Warehouse** (Hivemind, UAS) | https://assetstore.unity.com/packages/3d/environments/industrial/modular-warehouse-warehouse-industrial-warehouse-hangar-factory--341146 | $69.99 | UAS EULA | Unity paketi (URP/HDRP; Built-in yok) | 2.2 GB | Modüler depo/hangar kabuğu, HDRP uyumlu. |
| **Warehouse** (PTM-MODELS) | https://www.fab.com/listings/a28c9ccc-19f5-48c2-9e5a-449e97ad8877 | $10.99 | Fab Std | FBX, glTF, GLB, USDZ | 8K; 44 parça (yapı, oluklu sac duvar, kapılar, oluk, ışık) | En ucuz FBX modüler depo kabuğu; ıslak zemin varyasyonu var. |

---

## 2. Megascans yüzeyleri ve decal'lar (hepsi Quixel Megascans, Ücretsiz, Fab Std)

Ortak bilgi: Yüzeylerin formatı "Texture set + glTF". Haritalar Albedo/Basecolor, Normal, Roughness, Gloss, AO, Cavity, Displacement ve (metallerde) Metalness. Texel yoğunluğu çoğunlukla 4096–8192 px/m. Çözünürlük Fab'da kalite katmanıyla seçilir; listelerde piksel ölçüsü yazmıyor (doğrulanmadı: tipik 1K–8K).

### 2a. Yüzeyler

| Ad | URL | Not | Neden |
|---|---|---|---|
| Dusty Concrete Floor | https://www.fab.com/listings/52ca2331-ffac-4b12-bddc-a72dffcff548 | 2×2 m, 4096 px/m | Ana depo zemini. |
| Smooth Concrete Wall | https://www.fab.com/listings/dc8c0d63-596d-4058-8e43-766b2e9175d6 | — | İç duvar ve kolonlar. |
| Stained Concrete Wall | https://www.fab.com/listings/a7ca6d77-ca83-4cce-be86-6d3555e9f1a9 | — | Lekeli, yıpranmış duvar varyasyonu. |
| Precast Concrete Wall | https://www.fab.com/listings/55ea2ef8-604e-44e2-a0c8-a2a7533c2c18 | — | Prefabrik panel görünümü (depolarda yaygın). |
| Concrete Block Wall | https://www.fab.com/listings/16e14f07-cc0f-431d-bd6a-d5ad11257f11 | — | Briket ara duvarlar. |
| Industrial Abandoned Factory Wall Concrete Painted | https://www.fab.com/listings/4157d42d-20c5-4249-83c1-a43df350b98c | 2×2 m, 4096 px/m | Boyalı ve dökülmüş fabrika duvarı. |
| Industrial Abandoned Factory Wall Brick | https://www.fab.com/listings/16cb07bd-ef5a-43b9-8bee-b6b866192162 | — | Endüstriyel tuğla duvar. |
| Brick Wall Worn | https://www.fab.com/listings/499d9ba7-f361-491c-b66e-c16c89bac34a | — | Alternatif tuğla. |
| Cracked Wall Plaster | https://www.fab.com/listings/24afd982-72fd-4614-a49c-1c2a13399863 | — | Ofis ve soyunma odası sıvası. |
| Flaked Paint Wall | https://www.fab.com/listings/a833ff8e-1957-4e18-b5e5-3c609742e8b6 | — | Dökülen boya. |
| Corrugated Metal Sheet | https://www.fab.com/listings/b6afd7e6-b1e7-44fd-9f3a-6dbbadd4f266 | 2×1 m, Metalness var | Oluklu sac duvar ve tavan. |
| Rusty Metal Sheet | https://www.fab.com/listings/54c7decd-5aac-491c-ad3f-cdfde8d4b1c8 | — | Paslı sac, kapılar. |
| Scratched Painted Metal | https://www.fab.com/listings/ef4f6dd7-4d8d-4a59-b0cf-ac12edbdc2cf | — | Boyalı makine ve dolap yüzeyi. |
| Dirty Metal | https://www.fab.com/listings/17d58a5d-f1a8-4417-9e6f-f21ed6fc7031 | — | Kirli metal zemin plakası. |
| Metal Panels Facade | https://www.fab.com/listings/3f982370-680b-48a7-b242-f0449d160e7a | — | Panel cephe ve iç kaplama. |
| Asphalt / Striped Asphalt | https://www.fab.com/listings/eb97ec51-1041-46a4-831d-78178efd2651 · https://www.fab.com/listings/7573f762-6b97-405c-aa35-744411897a7b | — | Yükleme rampası ve dış avlu (çizgili). |
| Tileable Industrial Dirt | https://www.fab.com/listings/aca2cad9-b19f-4465-95af-4b406ff35d5c | 8192 px/m | Zemine karıştırılacak kir katmanı (detail/vertex blend). |

### 2b. Decal'lar

| Ad | URL | Neden |
|---|---|---|
| Oil Stain | https://www.fab.com/listings/8db4e28d-197e-4c65-8d18-03ca346920e3 | Forklift ve makine altı yağ lekesi. |
| Large Oil Stain | https://www.fab.com/listings/8845f17c-0a46-4d74-9474-099956172ebb | Büyük yağ gölü. |
| Concrete Crack | https://www.fab.com/listings/2766256e-9b07-45e7-b6f6-84e6b02c32b7 | Zemin çatlağı. |
| Industrial Decal Concrete Crack 13 | https://www.fab.com/listings/33b85665-d805-403f-bc77-2f517c4c0a89 | Endüstriyel çatlak varyasyonu. |
| Large Concrete Crack | https://www.fab.com/listings/cf013e62-aec5-47cd-a224-ce5fd7bd9dcc | Büyük çatlak. |
| Concrete Slab Expansion Joint | https://www.fab.com/listings/a371b811-5ca0-4770-82e9-fb6da9796810 | Beton derz çizgileri (depo zemininde çok gerçekçi durur). |
| Tire Tracks On Concrete | https://www.fab.com/listings/c86f63f4-a633-4ccc-b728-c090c4e36558 | Forklift izi. |
| Damp Concrete Patch | https://www.fab.com/listings/acb8f54e-5a6c-447b-9a19-89b264999960 | Islaklık ve birikinti hissi. |
| Leakage | https://www.fab.com/listings/6b189208-daff-426c-8f04-69327aaa657b | Duvardan sızıntı lekesi. |
| Graffiti | https://www.fab.com/listings/baa70e8b-b4a8-423b-b53e-63e9fe366ec9 | Terk edilmiş hissi. |
| Graffiti Tag | https://www.fab.com/listings/ce63d5a8-c405-4617-a406-73348408d049 | Küçük tag. |
| Chipped Paint Patch | https://www.fab.com/listings/05017faf-586a-47af-ab36-194e3e09921f | Boya kopması. |
| Damaged Concrete With Rebar | https://www.fab.com/listings/27f9ecb1-3865-4217-b84a-fe8195f782a0 | Kolon hasarı ve demir görünümü. |
| Dirt Patch | https://www.fab.com/listings/109b6a12-fcb4-406b-9ab4-a78cdd014c31 | Köşe kiri. |
| Mud Footprint | https://www.fab.com/listings/80f62861-e236-4b8b-99ad-5c813b432a21 | Ayak izi. |
| Hand Smear / Blood Stain | https://www.fab.com/listings/c7c2c077-6765-4e8a-97f5-fc7222bb5c75 · https://www.fab.com/listings/b28be71e-db27-4b90-b822-3586319d8455 | Opsiyonel: Bodycam benzeri sert atmosfer (yaş sınırı ve derecelendirmeyi etkiler). |

Kategori sayfaları (daha fazla varyasyon için): https://www.fab.com/category/decal/damage-grunge · https://www.fab.com/category/decal/building-human-made--concrete · https://www.fab.com/category/material/building-human-made--concrete · https://www.fab.com/category/material/building-human-made--metal

---

## 3. Megascans ve gerçekçi 3D proplar

Hepsi Quixel Megascans, Ücretsiz, Fab Std. 3D formatları FBX, glTF (+GLB/USDZ, ZBrush). Displacement yalnız High katmanda var.

| Ad | URL | Boyut / Not | Neden |
|---|---|---|---|
| Metal Pallet Racking | https://www.fab.com/listings/2507455e-409f-48eb-b21a-8653492d4185 | 1.04×1.58×2.59 m, 6099 px/m | Depo rafı. Haritanın koridorlarını oluşturur. |
| Wooden Pallet | https://www.fab.com/listings/a15dfb61-703b-47cf-b015-ef6e17bb8bce | (4 varyasyon var) | Zemin siperi ve dolgu. |
| Industrial Junkyard Storage Pallet Wood Tarp | https://www.fab.com/listings/90893ea5-4909-4694-9e1b-416162109836 | 1.01×1.5×1.04 m | Brandalı palet, bel hizası siper. |
| Industrial Junkyard Crate Metal | https://www.fab.com/listings/3e83258c-676f-48b0-860c-10f16e917684 | 0.89×1.23×0.76 m | Metal kasa siperi. |
| Tarped Crate | https://www.fab.com/listings/8aa1f000-e6b2-48dc-b33d-e233fdf59956 | — | Brandalı kasa. |
| Cardboard Box (çok varyasyon) | https://www.fab.com/listings/e98f96d2-7f27-4a30-a12e-42c349162b8f | Ayrıca "Slightly Used": https://www.fab.com/listings/1e194713-f93a-40e4-a20f-3be9c2aa7aba | Raf doldurma. |
| Rusty Metal Barrel | https://www.fab.com/listings/5f4c0800-6c8d-4945-8fdf-6855ab6a566d | + https://www.fab.com/listings/0659abbf-b82c-4d18-a403-7c7244bb9164 (Abandoned Mill) | Varil siperi. |
| Plastic Crate / Dirty Plastic Crate | https://www.fab.com/listings/a9bdc4ab-2ef2-4c65-84e9-552a4b56339e · https://www.fab.com/listings/dd59944b-cbde-4090-b677-5da6fcfb5d72 | — | Küçük dağınıklık. |
| Wooden Cable Reel | https://www.fab.com/listings/310043a5-3535-4679-90a4-f1a7628a3237 | — | Kablo makarası (klasik FPS siperi). |
| Damaged Wire Spool / Power Cable | https://www.fab.com/listings/9f6cc993-ff58-4897-85be-c8d72b936a19 · https://www.fab.com/listings/629d72bb-c265-44ee-be42-9b943465eaa7 | — | Zemindeki kablolar. |
| Industrial Abandoned Factory Cable Wall Modular 02 | https://www.fab.com/listings/ad99e75d-f7f3-449c-bd92-fdd96da2fd11 | — | Duvar kablo tavaları. |
| Painted Pipe Straight / T / Y Connector | https://www.fab.com/listings/40499ef5-f887-403c-8f45-b944199ab141 · https://www.fab.com/listings/fe9809f2-1039-44fd-be2b-1fb8b1ffde9e · https://www.fab.com/listings/4e8f2f18-a0ad-4490-9c9a-d8d3b3e2df50 | Modüler boru seti | Tavan ve duvar boru hatları. |
| Industrial Abandoned Factory Pipe Metal Rusted | https://www.fab.com/listings/ad6f9efe-bafc-44ab-aa90-a43bd162430e | — | Paslı boru. |
| Concrete Rubble Pile | https://www.fab.com/listings/aa404374-059d-4bab-9e0e-cc0ee6ff8c0f | + Urban Ruin Rubble Pile Concrete M: https://www.fab.com/listings/005b9161-894c-4046-b171-026592a70a5c | Moloz yığını (alçak siper). |
| Bricks Rubble / Construction Rubble | https://www.fab.com/listings/6d936f2a-761e-49b2-aa0e-820697572e50 · https://www.fab.com/listings/05c21e91-bdef-43da-98b4-25d9378741f2 | — | Zemin döküntüsü. |
| Trash Bag Pack / Urban Trash | https://www.fab.com/listings/e735f250-bc37-42bc-9828-0af395974b77 · https://www.fab.com/listings/4eb4b87c-92bf-495a-b68a-5877fc07094f | — | Çöp ve dağınıklık. |
| Worn / Rusty Metal Workbench | https://www.fab.com/listings/c88a5dba-05e4-411c-b302-19eb3d6258d9 · https://www.fab.com/listings/332869a5-a1a1-4f15-a96a-8fc383061b62 | — | Atölye köşesi. |
| Metal Toolbox, Rusty Wrench, Old Hand Drill | https://www.fab.com/listings/5b5be8ad-3f80-46c0-963d-1dac6d135cef · https://www.fab.com/listings/5272f6c2-99c2-4f7f-ba5e-f4b385bca747 · https://www.fab.com/listings/dcd00b8b-cb86-41f4-9f38-c7db45429274 | — | Tezgah üstü detay. |
| Rusty Metal Shelf | https://www.fab.com/listings/b8241ec4-ba32-42a9-b990-1667720ecfb9 | — | Küçük raf. |
| Electrical Box / Industrial Dock Electric Box Metal Painted 01 | https://www.fab.com/listings/ba988202-afd9-4a98-94d0-4c4b7644b51f · https://www.fab.com/listings/b4250af8-9903-4727-8b45-5eb6e1fd0758 | — | Elektrik panoları. |
| Industrial Abandoned Factory Box Electrical L | https://www.fab.com/listings/35b99370-7525-4f18-8c92-c073bcc60573 | — | Büyük pano. |
| Fluorescent Ceiling Lamp | https://www.fab.com/listings/43a84e48-6665-46bb-b980-7fc6124b5c6a | — | Floresan tavan lambası (HDRP area/tube light ile eşleştir). |
| Rusty Bulkhead Light / Hazard Light / Metal Pendant Light | https://www.fab.com/listings/ac3508b0-0a5d-43c2-b4ef-2ae102e08824 · https://www.fab.com/listings/54972cb3-e601-4c72-866b-37af71b904da · https://www.fab.com/listings/356c0926-9ab8-4b37-a862-de736d7dbb8c | — | Duvar armatürü, ikaz lambası, sarkıt lamba. |
| Industrial Purification Plant Lamp Metal Rusty | https://www.fab.com/listings/79af951f-d3a7-4d74-ac33-f85b7515556a | — | Endüstriyel sarkıt lamba. |
| Gas Cylinder / Jerrycan | https://www.fab.com/listings/2499eae3-459f-4f78-97e1-3d6222cf9660 · https://www.fab.com/listings/9f3a67a5-a115-4bd0-8e25-aefa8238c0bb | — | Tüp ve bidon (patlayıcı varil mekaniği için). |

**Megascans'te bulunmayanlar:**
- **Forklift:** Spogna RAWscan (ücretsiz, §1) veya Dekogon Construction Site paketleri.
- **Ucuz Unity alternatifi:** Warehouse Shelving Unit (Jimbogies, ücretsiz): https://www.fab.com/listings/d07fb3b8-6530-40f5-8f94-d33d2def2564 (format doğrulanmadı).

---

## 4. FPS silah, kol ve animasyon (Unity'de çalışanlar)

| Ad | URL | Fiyat | Lisans | Formatlar | İçerik / Animasyonlar | Neden |
|---|---|---|---|---|---|---|
| **FPS Animation Framework** (KINEMATION) | https://assetstore.unity.com/packages/tools/animation/fps-animation-framework-238641 | Liste $29.99 (araştırma anında $14.99); itch.io'da ücretsiz sürüm "şu an indirilemez" görünüyor | UAS EULA | Unity paketi, Built-in/URP/HDRP, Unity 6000.0.78 | Prosedürel ADS, sway, recoil, IK, tam vücut "True FPS" yapısı | Bodycam tarzı kamera ve silah hissinin temel aracı; aşağıdaki KINEMATION paketleriyle uyumlu. |
| **Tactical FPS Shooter Pack** (KINEMATION, Fab) | https://www.fab.com/listings/76c5f2b0-ea55-461c-8b3c-811a9deb3279 | $99.99 | Fab Std | **Unreal + Unity** | 4 silah: WK-11 tabanca, TR15 tüfek, 11-87 pompalı, SRM-12 sniper. Draw, holster, mag check, inspect, taktik ve boş reload; idle/walk/sprint/jump; prosedürel recoil/sway. Tam vücut operatör. | En kapsamlı ve gerçekçi seçenek. KINEMATION dokümanına göre UAS ve Fab sürümleri arasında karşılıklı 1 koltuk hakkı var (doğrulanmadı). |
| **FPS Animation Pack Lite / Pro / Ultimate** (KINEMATION, UAS) | Lite: (UAS'ta arama: "FPS Animation Lite") · Pro: https://assetstore.unity.com/packages/3d/animations/fps-animation-pro-308611 · Ultimate: https://assetstore.unity.com/packages/3d/animations/fps-animation-ultimate-240060 | Liste $29.99 / $59.99 / $109.99 (sık sık %50 indirim) | UAS EULA | Unity paketi, tüm pipeline'lar (URP varsayılan, HDRP'ye yükseltilebilir) | 4 / 10 / 20 silah + animasyonlar (Lite: M1911, MX16A4, Drake-12, Kar98k) | Daha fazla silah çeşidi gerekiyorsa. Framework ile uyumlu. |
| **Tactical FPS Animation Pack – Assault Rifle** (Infima Games) | https://www.fab.com/listings/1ae386ab-4a40-4a0f-ac17-621e2d9d1028 | $59.99 | Fab Std | Unreal, Blender, **FBX** | 100+ AR animasyonu: idle, walk/strafe, sprint, crouch, semi/full auto, 4 reload tipi, equip/holster, inspect, malfunction, melee, grenade. VFX ve SFX dahil. | FBX olduğu için Unity'ye taşınabilir; UE iskeletinden Generic/Humanoid ayarı gerekir. Animasyon kalitesi yüksek. |
| **FPS Weapon Pack – 25 Rigged and Animated Weapons** (Icepun) | https://www.fab.com/listings/2b929711-0dab-4be5-bde0-fa0e65e77b24 | $24.99 | Fab Std | **Unity (URP)**, UE 5.8, FBX, GLB, OBJ, Blender | 25 silah (AK47, AK12, AR15, MK18, MP5SD, UMP45, pompalı, M1911, MK23, bıçak…), 97 klip (fire/reload/reload-empty). **Kol yok.** | Ucuz silah kütüphanesi; kollar KINEMATION'dan, silahlar buradan. URP malzemeleri HDRP'ye çevrilmeli. |
| **Ak47 Assault Rifle (Fps – Tps)** (AB3DX) ve aynı serideki M4A1, Shotgun 87-S, Revolver vb. | https://www.fab.com/listings/c7984c16-55d5-4f13-bc74-df21e5dd44d5 | $49.99 / silah (bazıları $34.99) | Fab Std | FBX, OBJ, GLB, glTF, USDZ; "Unreal ve Unity'ye hazır" | ADS ve hip, fire/auto, reload, reload dry, chamber; kol animasyonları (kol mesh'i dahil mi belirsiz) | Tek tek alınabilen, FBX animasyonlu gerçekçi silahlar. |
| **M4 – FPS Weapon Animations Pack FREE (v.1)** (BarcodeGames) | https://www.fab.com/listings/38da8f1e-cb54-4cda-beb1-6e55642a55a9 | Ücretsiz | Fab Std | FBX (+GLB/glTF/USDZ) | Draw, Fire, Reload, Reload Empty, Holster | Ücretsiz prototip için M4 FPS animasyonları. |
| **FPS Guns 4K – Rifle 1** (Heart State Games) | https://www.fab.com/listings/a7e70f32-2091-416c-8da9-1546b4dff1bb | Ücretsiz | Fab Std ("paylaşım/dağıtım yasak" notu var) | **Unity FBX**, HDRP destekli | 4K PBR; parçalara ayrılmış (animasyona hazır), animasyon yok | HDRP için hazır ücretsiz yüksek kalite tüfek. |
| **Knife FPS Animations** (Artem Dubinin) | https://www.fab.com/listings/ccff0d84-8219-4daf-9859-348b393b3d83 | Ücretsiz | Fab Std | **Unreal + Unity** | Karambit FPS animasyonları (Epic iskeleti olabilir) | Ücretsiz bıçak animasyonu. Demo sesleri yer tutucu, ticari kullanımda değiştir. |
| **Tactical Knife \| First person melee weapon** (Synapse Studio) | https://www.fab.com/listings/13ca9f1f-dc58-4546-888c-649e8858ce30 | Ücretsiz | Fab Std | FBX, Blender | 2.272 üçgen; PBR metal-roughness | FPS'ye uygun, düşük poly bıçak modeli. |
| **Ücretsiz statik modeller** (animasyonsuz, kendi rig'inle): AR-15 style rifle (logolar kurgusal), Classic M4, AK-105 (SpatialNeglect); Semi Auto Pistol G-17 (DJHaski); Shotgun (pump-action) – High Poly (Stein Games) | https://www.fab.com/listings/9d67f325-8817-4385-9871-02ad21b73a8c · https://www.fab.com/listings/0fb6a75a-75aa-4ffd-b9e4-6f292f7a410a · https://www.fab.com/listings/9b9836c5-b73c-4216-a389-a61549eb3a74 · https://www.fab.com/listings/ea9c0258-2a32-4d82-bb51-8f18301798ec · https://www.fab.com/listings/58ac4278-c1e8-4b64-8889-eeea5e484fdf | Ücretsiz | Fab Std | FBX (+glTF) | Poly ve doku belirtilmemiş | KINEMATION Framework ile prosedürel animasyona bağlanabilecek ücretsiz gövdeler. |
| **HQ FPS Weapons 2.0** (UAS) | https://assetstore.unity.com/packages/templates/systems/hq-fps-weapons-2-0-305942 | $49.99 (zaman zaman $25) | UAS EULA | Unity şablonu | Kollu ve animasyonlu silah sistemi (detay doğrulanmadı) | Alternatif hazır FPS şablonu. |
| **Animated FPS Weapons Ultimate Pack** (BSP, UAS) | https://assetstore.unity.com/packages/3d/props/weapons/animated-fps-weapons-ultimate-pack-258408 | $49.95 | UAS EULA | Unity 6000.3'te Built-in/URP/HDRP | 20 animasyonlu silah + First Person Controller (içerik detayları doğrulanmadı) | Hepsi bir arada Unity alternatifi. |
| **MODULAR FPS ARMS PACK** (Zhukov's) | https://www.fab.com/listings/da81324b-3470-4937-a049-1b62376eea40 | $89.99 | Fab Std | **Unreal + Unity** | Modüler eldiven, kol, saat ve arma; 24 eldiven preset'i; 2K/4K; UE mannequin iskeleti | Bodycam'deki gibi farklı eldiven ve kol görünümü için premium seçenek. |

---

## 5. Gerçekçi karakterler (polis/SWAT/özel kuvvet ve isyancı/milis)

| Ad | URL | Fiyat | Lisans | Formatlar | Rig / Poly / Doku | Neden |
|---|---|---|---|---|---|---|
| **Modular Soldiers (Photoscanned)** (The Tales Factory, UAS) | https://assetstore.unity.com/packages/3d/characters/humanoids/humans/modular-soldiers-photoscanned-207377 | $49.99 | UAS EULA | Unity paketi; Built-in/URP/HDRP | Rig'li, blendshape'li yüz, 5 LOD (arama özetine göre); 4.3 GB; animasyon ve silah yok | En gerçekçi ve Unity'ye hazır modüler asker. Humanoid'e uyumlu (doğrulanmadı). |
| **SWAT Operator A** (Alpen Wolf, UAS) | https://assetstore.unity.com/packages/3d/characters/humanoids/humans/swat-operator-a-265393 | $14.99 | UAS EULA | Unity; Built-in/URP/HDRP | Rig tipi belirtilmemiş | Ucuz SWAT; ekip A için. |
| **Insurgent Soldier** (ArtStore3D, UAS) | https://assetstore.unity.com/packages/3d/characters/humanoids/humans/insurgent-soldier-271847 | $100 | UAS EULA | Unity; Built-in/URP/HDRP | Detay belirtilmemiş | Unity'ye hazır isyancı (ekip B). |
| **Realistic Tactical Police Officer – Black Uniform** (Vertex Craft) | https://www.fab.com/listings/ced39483-4778-482f-9e1c-1da527a614ad | $24.99 | Fab Std | **FBX**, OBJ, glTF, GLB, USDZ | "Rigged, Humanoid" etiketli; poly belirtilmemiş | FBX olarak gelen gerçekçi taktik polis. |
| **Middle Eastern Armed Fighter – Realistic Soldier** (PKO Studio) | https://www.fab.com/listings/4098d74b-0213-45a8-a2f1-03656694a544 | Ücretsiz | Fab Std | FBX (+Blender) | Humanoid; idle/walk/aim | Ücretsiz milis karakteri. Puanı düşük (2 oyla 1/5), kaliteyi kontrol et. |
| **Naval / Arctic Tactical Soldier** (PKO Studio) | https://www.fab.com/listings/f8703026-7e03-476b-a111-e746510487d6 · https://www.fab.com/listings/2c938445-441c-457a-80ed-ea4a409dc965 | "From Free" | Fab Std | Format doğrulanmadı | Rig'li ve animasyonlu (başlığa göre) | Ücretsiz taktik asker alternatifleri. |
| **SWAT Soldier (Female)** (Patromes) | https://www.fab.com/listings/cde31a26-ecb0-4b66-a1b6-61487553df72 | Ücretsiz | Fab Std | glTF, GLB, USDZ | Yaklaşık 344 bin üçgen (oyun için ağır, decimate gerekir); rig'li | Ücretsiz SWAT, sinematik kalitede; LOD üretmek gerekir. |
| **Modular Insurgent 2 FREE** / **Modern Insurgent 7 FREE** (Janxo3D) | https://www.fab.com/listings/e7bff302-19ce-4bdd-aa1c-2c43491ae9cf · https://www.fab.com/listings/453b2a2b-2dca-4edb-85a1-b698355ba059 | Ücretsiz | Fab Std | UYARI: yalnız UE (UE4 iskeleti, ek kemik yok) | Modüler (yelek, kafiye, balaklava, pakol, bot…) | Ücretsiz modüler isyancı. UE'den FBX dışa aktarıp Humanoid yap. |
| **Modular Insurgents Pack** (Janxo3D) | https://www.fab.com/listings/5ecc3867-7a6b-42e4-aa35-8a3ff74c9147 | $94.99 | Fab Std | Yalnız UE | 210+ kombinasyon, 60 malzeme | Tam isyancı ekibi (yukarıdaki ücretsizlerin büyük sürümü). |
| **Modular Soldier Character, Army, Tactical Spec-Ops 03** (Arberry) | https://www.fab.com/listings/1c924ea0-f415-4d8c-8338-b12a22ee96b2 | $59.99 | Fab Std | Unreal, Maya, **FBX** | UE5 Manny iskeleti; 4K PBR; modüler; yüz blendshape'leri | FBX modüler özel kuvvet operatörü. |
| **Realistic SWAT Character** (Yusuf Y.Y) | https://www.fab.com/listings/8fdc6fe3-3d3d-41d9-9306-d804b5b2ea32 | $26.99 (araştırma anında $18.89) | Fab Std | Yalnız UE | UE5 Manny; LOD0 yaklaşık 46.9 bin üçgen → LOD4 yaklaşık 11.7 bin; 4K, 149 doku | Oyun bütçesine uygun LOD'lu SWAT; UE'den dışa aktarım gerekir. |
| **S.W.A.T. – Modular Characters** (BigMediumSmall) | https://www.fab.com/listings/51e1b9b4-4e53-44eb-a365-152d6ba4b515 | $119.99 | Fab Std | Yalnız UE | 40 modüler bileşen, 60+ pozlu operatör | Sinematik kalite; oyun için optimizasyon gerekir. Premium seçenek. |

---

## 6. Animasyonlar (tüfek/tabanca lokomosyonu, savaş, ölüm)

| Ad | URL | Fiyat | Lisans | Format / İskelet | İçerik | Neden |
|---|---|---|---|---|---|---|
| **Mixamo** (Adobe) | https://www.mixamo.com | Ücretsiz | Mixamo şartları (telifsiz) | FBX "for Unity", Humanoid uyumlu | Rifle/pistol idle, walk, run, strafe, crouch, fire, reload, hit, death | En hızlı ücretsiz başlangıç; botlar ve 3. şahıs görünüm için. |
| **Rifle Animset Pro** (Kubold, UAS) | https://assetstore.unity.com/packages/3d/animations/rifle-animset-pro-15098 | $50 | UAS EULA | Mecanim **Humanoid** | 120+ mocap: walk/run/crouch/prone, fire, hit, ölüm, grenade, melee | Unity standardı tüfek animasyon paketi. ("Built-in only" etiketi demo sahnesi içindir; animasyonlar pipeline'dan bağımsızdır.) |
| **Pistol Animset Pro** (Kubold, UAS) | https://assetstore.unity.com/packages/3d/animations/pistol-animset-pro-15828 | $50 | UAS EULA | Humanoid | 150+: idle, turn, walk, run, aim, hit, melee, crouch, equip/holster | Tabanca botları ve oyuncu için. |
| **Rifle Animation \| Vicon Mocap** (Gamma Studio) | https://www.fab.com/listings/41f95e28-6892-4f6d-b9de-fa16becb3f15 | $39.99 | Fab Std | **Unreal + Unity**; Epic UE5 iskeleti | 203 sekans, 120 FPS: idle/turn, walk/jog/run/sprint (+box/turns), hit reactions (8), ADS walk, aim offset 5×5 | Unity formatı dahil, temiz mocap; Manny → Humanoid. |
| **Pistol and Rifle Locomotion Animations 1700** (Kingboars) | https://www.fab.com/listings/509f8c0a-3eb8-46cb-bda9-3cf1a48d6aa0 | Ücretsiz | Fab Std | **FBX**; "cbp uefn mannequin" iskeleti (dahil) | 1.688 animasyon: crouch, idle, jump, run, sprint, walk + başlama/durma/dönüş varyasyonları | Çok büyük ücretsiz lokomosyon kütüphanesi. UEFN mannequin → Unity Humanoid eşlemesi gerekir (kemik isimleri UE'ye benzer; doğrulanmadı). |
| **Rifle Pro and Rifle Hipfire Bundle** (MoCap Online, UAS) | https://assetstore.unity.com/packages/3d/animations/rifle-pro-and-rifle-hipfire-bundle-mocap-animation-pack-310148 | $174.99 | UAS EULA | Unity (Humanoid; doğrulanmadı) | Büyük tüfek ve hipfire mocap paketi | Profesyonel, ticari kalite mocap. |
| **Tactical Moves – Complete Firearm Combat Animation Bundle** (Wolff's Studio, UAS) | https://assetstore.unity.com/packages/3d/animations/tactical-moves-complete-firearm-combat-animation-bundle-385864 | $44.99 | UAS EULA | Unity 6000.1 | Tabanca, pompalı ve makineli için TPS ve FPS animasyonları (detay doğrulanmadı) | Unity 6'ya özel güncel paket. |
| **Rifle Animset Pro (Fab sürümü)** (Kubold) | https://fab.com/listings/e0eed5c5-54a6-41cc-bfa9-62b26c309bca | $59.99 | Fab Std | Yalnız UE | Aynı içerik | Unity'de UAS sürümünü al; Fab sürümü UE formatındadır. |

**Not (UE Mannequin-only animasyonlar):** UE iskeletine bağlı FBX animasyonlar Unity'de rig'i **Humanoid** yapıp Avatar'ı UE Mannequin'e göre eşleyerek retarget edilebilir. Kalça, omurga ve twist kemiklerinde ufak kaymalar olabilir. FPS kol animasyonları (yalnız kollar) genelde **Generic** olarak daha sorunsuz çalışır.

---

## 7. Ses (silah, ayak sesi, endüstriyel ambiyans)

| Ad | URL | Fiyat | Lisans | Format | İçerik | Neden |
|---|---|---|---|---|---|---|
| **Sonniss #GameAudioGDC paketleri** (2015–2024 ve GDC 2026) | https://sonniss.com/gameaudiogdc | Ücretsiz | Sonniss GDC License v2.0 (ticari, atıfsız, AI eğitimi yasak) | WAV (yüksek çözünürlük) | Yaklaşık 200+ GB; silah, mekanik, ambiyans, foley | En büyük ücretsiz profesyonel kaynak. GDC 2026 paketinin hâlâ indirilebilir olduğunu sitede kontrol et. |
| **AAA Realistic Gunshots – 660 Weapon Sounds & Automatic Fire System** (Mathew81) | https://www.fab.com/listings/231b1f41-67a7-46bb-82bb-cd32207e6b79 | $29.99 | Fab Std | **WAV** 48 kHz/24-bit + Unreal + Unity | 22 silah, 4 perspektif (yakın/uzak × iç/dış), 5 varyasyon, otomatik silahlar için burst tail | Kapalı depo haritası için tam aradığın şey: iç mekan tail'leri hazır. |
| **AAA Gunshot SFX Pack – 365 Weapon Sounds** (Mathew81) | https://www.fab.com/listings/ffb3c03d-9f47-43d6-90c6-daee689aa500 | $29.99 | Fab Std | (doğrulanmadı) | Küçük kardeş paket | Bütçe alternatifi. |
| **Gun Sound Pack** / **WARFARE SOUNDS** (Gamemaster Audio) | https://www.fab.com/listings/ba8d32be-52a4-4c35-bc78-907a847e0e19 · https://www.fab.com/listings/47b67580-0ef1-41a4-aa34-4a259b2a50a2 | $19.99 / $39.99 | Fab Std | Fab'da UE formatı (WAV için yayıncının sitesi veya UAS sürümü tercih edilebilir) | 266 silah sesi (+150 bonus); Warfare: darbe, patlama, susturucu, ayak sesi | Ucuz ve geniş kapsam, puanı iyi (15 oyla 4.5). |
| **BOOM Library – Guns / Assault Weapons** | https://www.boomlibrary.com | GUNS Construction Kit yaklaşık $139–269; bundle'lar daha pahalı | BOOM EULA | WAV 24-bit/96 kHz, multitrack | Mekanik, tail, sweetener'lar | Endüstri standardı. Bütçe olursa sonraya. |
| **Free Firearm Sound Library** (Still North Media) | https://opengameart.org/content/the-free-firearm-sound-library | Ücretsiz | **Lisans doğrulanmadı** (OGA sayfasında kontrol et) | WAV | Kickstarter ile kaydedilmiş gerçek silah sesleri (yaklaşık 194 MB) | Ücretsiz ham kayıtlar; lisansı kontrol etmeden kullanma. |
| **Soldier Footsteps Sound FX** (Medartimus) | https://www.fab.com/listings/e1012219-668f-478a-acf6-252ed29f0637 | $29.99 | Fab Std | **Unreal + Unity** | 195 dosya, 13 yüzey (beton, metal, ahşap, su…), crouch/walk/run | Asker botu ayak sesi, Unity formatı dahil. |
| **Footsteps Sound Effects – Essential Collection Bundle** (High Impact Media) | https://www.fab.com/listings/a96ccfcc-0e84-4ac7-a126-7a20cfa213c4 | $79.99 | Fab Std | Fab'da UE formatı (UAS sürümü: https://assetstore.unity.com/packages/audio/sound-fx/foley/footsteps-sound-fx-essential-collection-bundle-167326) | 1.300+ ses, 11 malzeme, sneak/walk/run/sprint/jump/land | Kapsamlı ayak sesi; Unity için UAS sürümünü al. |
| **Footsteps – Essentials** (Nox_Sound, UAS) | https://assetstore.unity.com/packages/audio/sound-fx/foley/footsteps-essentials-189879 | Ücretsiz | UAS EULA | Unity | Yüzey listesi doğrulanmadı | Ücretsiz başlangıç ayak sesi. |
| **Metal Footsteps** (344 SFX) | https://www.fab.com/listings/d2f677a1-5161-415f-b542-c6925c04a40b | $9.99 | Fab Std | (doğrulanmadı) | Metal yüzey | Catwalk ve metal merdiven için. |
| **Factory Ambience Sounds** (Mechanics Mechanics) | https://www.fab.com/listings/83b975cd-2f9c-44ca-8b0e-9766c495ae51 | $9.99 | Fab Std | (doğrulanmadı) | Fabrika ambiyansı | Ucuz endüstriyel arka plan. |
| **Industrial Steelwork Ambiences & Sound Effects** (Jake Fielding Sound) | https://www.fab.com/listings/365a5e95-b82a-43dc-874a-920ee153f65d | $9.99 | Fab Std | Yalnız UE | Yoğun depo ambiyansı, makine uğultusu, kaynak/taşlama | Depo atmosferi. UE'den WAV çıkarılması gerekir. |
| **Freesound** | https://freesound.org | Ücretsiz | Ses başına değişir (CC0 / CC-BY / CC-BY-NC) | WAV/FLAC | Topluluk kayıtları | Yalnız **CC0** veya **CC-BY** filtrele; NC (ticari olmayan) lisanslıları kullanma. |

**Ses notları:**
- Fab'daki birçok ses paketi yalnız "Unreal Engine" formatında listeleniyor. WAV'a erişim için UE'de import edip Export → .wav yapılabilir, ama bu zahmetli. Mümkünse "Unity" veya "WAV" formatı yazan listeleri seç ya da yayıncının UAS sürümünü al.
- İç mekan gerçekçiliği için silah sesini dry + iç mekan tail olarak katmanla. Unity'de Audio Mixer'da reverb zone veya convolution (ör. Steam Audio) kullan. Bunu `audio-design` yaklaşımıyla birlikte kurabiliriz.

---

## Belirsizlikler ve kontrol listesi

- Fab listelerinin lisans alanı otomatik sayfa okumada boş ("-") göründü. Yayıncısı Epic Games olmayan, normal Fab listeleri Fab Standard License ile gelir. Yine de satın alırken lisans seçicisinde **"Standard"** yazdığını gör.
- "From Free" görünen bazı listelerde (Dekogon, Naval/Arctic Soldier vb.) Personal katmanı ücretsiz, Professional katmanı ücretli olabilir. Gelirin $100k altındaysa Personal yeterli.
- Unity Asset Store sayfalarının açıklama ve içerik sekmeleri otomatik okumada gelmedi. Kol/silah sayısı ve Humanoid gibi bilgiler arama özetlerinden alındı; satın almadan önce "Package Content" sekmesine bak.
- Fiyatlar araştırma anına aittir (KINEMATION ürünlerinde %50 indirim vardı).
- Fab Unity plugin'inin HDRP Mask Map'i otomatik paketleyip paketlemediği belgelenmemiş. İlk denemede tek bir Megascans yüzeyiyle test et.

## Kaynaklar (seçme)

- Fab dışa aktarma: https://dev.epicgames.com/documentation/en-us/fab/exporting-assets-from-fab-in-launcher
- Fab asset kurulumu (Unity sürümleri ve pipeline'lar): https://dev.epicgames.com/documentation/en-us/fab/setting-up-assets-for-fab-in-launcher
- Fab lisans ve fiyatlandırma: https://dev.epicgames.com/documentation/en-us/fab/licenses-and-pricing-in-fab · https://www.fab.com/eula
- Megascans yeniden ücretsiz (Kasım 2026): https://quixel.com/news/update-megascans-are-going-free-again · https://digitalproduction.com/2026/11/13/quixel-megascans-free-again
- Megascans geçişi (Mart 2025): https://forums.unrealengine.com/t/megascans-update-march-2025/2419561
- Megascans → HDRP forum başlığı: https://forums.unrealengine.com/t/straightforward-way-to-get-megascans-into-hdrp-unity/2419430
- Epic Content License (UE-Only tanımı): https://www.unrealengine.com/eula/content
- Sonniss GDC lisansı: https://sonniss.com/gdc-bundle-license/
- KINEMATION FPS Animation Pack dokümanı: https://kinemation.gitbook.io/fps-animation-pack-unity
- KINEMATION Tactical Shooter Pack (forum): https://forums.unrealengine.com/t/kinemation-tactical-shooter-pack/2659486
- Mixamo SSS: https://helpx.adobe.com/creative-cloud/faq/mixamo-faq.html
