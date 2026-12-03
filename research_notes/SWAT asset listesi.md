Tüm kategorileri ve sonradan eklenen 7–9. kategorileri taradım. Toplam 120'den fazla adayın lisansını tek tek kontrol ettim: Sketchfab'ı `api.sketchfab.com/v3/models/{uid}` JSON'u üzerinden, Fab'ı `fab.com/i/listings/...` JSON'u üzerinden, Poly Haven'ı kendi API'si üzerinden, Quaternius, Kenney ve Rocketbox'ı da kendi sayfalarından doğruladım. Hiçbir şey indirmedim, hiçbir yere giriş yapmadım.

- **Sketchfab:** Aşağıdaki modellerin hepsinde `isDownloadable=true` ve lisans CC-BY ("CC Attribution"). Aksi yazan yerler ayrıca belirtildi.
- **Format:** Sketchfab GLB/glTF'i otomatik verir; yükleyenin orijinal dosyası (FBX/BLEND/OBJ) ayrıca "source" olarak iner.
- **Poligon sayısı:** "tri" değerleri API'deki `faceCount`, yani yaklaşık üçgen sayısı.
- **Rig bilgisi:** API rig bilgisi vermiyor. `animationCount` 1 veya daha fazlaysa iskelet var demektir; diğerlerinde rig durumu açıklamadan alındı.

---

## 1. SWAT/polis operatörleri ve teçhizat

| Ad | URL | Lisans | Format / Tri | Rig | Not |
|---|---|---|---|---|---|
| S.W.A.T. Operator (jeandiz) | sketchfab.com/3d-models/9e82fabf26194896b5ad4a364d864eab | CC-BY | GLB+source / 107k | Evet (1 anim) | Sketchfab'daki en iyi SWAT modeli. Parçaları başka yazarlardan alınmış; hepsine ayrı kredi gerekir. |
| S.W.A.T. Operator – Remaster (jeandiz) | sketchfab.com/3d-models/f6923917c8014578b1c1cb2b4c249268 | CC-BY | GLB+source / 72k | Muhtemelen (CGTrader kopyası "rigged" diyor) | Kredi listesi: bobeer (eldiven), VassKacsoHunor (NVG), Simon Coenen (kask), Bzovius (üniforma), Albin (bot), Shedmon (balaclava), h1ggs (Vector). Fab'da da CC-BY: fab.com/listings/09e47572-09f0-4ab7-855d-e3703b436bbe |
| Microsoft Rocketbox: Police_Male_01–07, Police_Female_01, Military_*, Security_* | github.com/microsoft/Microsoft-Rocketbox (Assets/Avatars/Professions) | **MIT** | FBX (3ds Max); hipoly/mid/low/ultralow LOD | Evet (Unity Humanoid için import script'i var) | Ticari kullanıma uygun, 115 avatar, 417 animasyon. Modeller biraz eski ama sağlam. SWAT değil, devriye polisi. |
| Soldier Full Tactical Gear (1799danly) | sketchfab.com/3d-models/850593a8c7114c188395ba1849a66eb9 | CC-BY | GLB+source / 84k | Evet (1 anim) | Oyuna hazır, kask ve yelekli. Polis işaretleri eklenerek SWAT'a çevrilebilir. |
| FSB Operator (jeandiz) | sketchfab.com/3d-models/43a561e941704eefb1ab0614be4f0049 | CC-BY | GLB+source / 114k | Evet (1 anim) | Yüksek kalite; Rus özel kuvvet görünümünde. |
| Rocketbox – German Swat (Sketchfab kopyası) | sketchfab.com/3d-models/8787fba0fd2e4b4e9e3eadb33a606548 | CC-BY | GLB / 13k | Belirsiz | Rocketbox türevi; orijinali GitHub'da MIT. |
| FREE [Military Soldier] RIGGED (bamenwo05) | sketchfab.com/3d-models/e9c56308a67d4a3db62e914fafa4d198 | CC-BY | GLB+source / 11k | Evet (açıklamaya göre) | Düşük poli, FPS için. |
| Military Character Kit 1.1 (britdawgmasterfunk) | sketchfab.com/3d-models/bf37b98b99534ed2b5eb4507f0564e1d | Sketchfab'da CC-BY, yazar CC0 diyor (Blendswap) | source / 1.4M | Hayır | Kitbash seti: NVG, kılıf, bot vb. Teçhizat parçası kaynağı olarak kullanılabilir. |

**Teçhizat (hepsi CC-BY):**
- **Kask:**
  - PBR Tactical Helmet: `ad5de2de22af429cbcaf2a96e3520b80`, 8k tri, jeandiz'in de kullandığı kask.
  - Tactical Helmet with Headset: `82adf376164f4d99a4e0b2949930e2ad`, 19k tri, oyuna hazır, NVG montajlı.
  - Tactical Helmet (erhanmatur): `d8a31c16ee4847d9ac3719ec8a8767e4`, 16k tri.
- **Plate carrier:**
  - Tactical Plate Carrier Vest: `3b51e6329dbb4b0aa14e43f12eb6c42a`, 3k tri, çok hafif. Üzerindeki ABD bayrağı yaması kaldırılabilir.
  - Modern Tactical Vest: `abe8e567ae72431384ee7535845b6f45`, 29k tri, Multicam desenli.
  - Police Tactical Plate Carrier: `9f3fb2ea2d814e219920ee625014c634`, 30k tri.
- **NVG:**
  - Quad Night Vision Goggle (VassKacsoHunor): `632dac677c02447abf205f503c50613e`, 19k tri, kaska takılan dörtlü tüp.
  - Night Vision Goggles Navy Seals: `6cf9c96971fb4dc19a225d68a14d1458`, 50k tri.
- **Gaz maskesi:**
  - Russian GP-5 Gas Mask: `a4cea22eddbf4e3fa7dd8d622642e635`, 4.7k tri.
  - Gas Mask (Lookass, Fab CC-BY): fab.com/listings/6b3a2ce7-405d-415d-b846-3cea9ba26336.
  - Gas Mask/respirator: `1d94357061ed4279a71291c665be0765`, 203k tri, ağır.
- **Balistik kalkan:**
  - ballistic shield (sanyaork): `142c4ec45e3b403d8d0104e3150efb14`, 2.6k tri.
  - Ballistic Shield (twilightfox): `e68fd1b8e83d440fbc95154f76e29d1d`, 4.5k tri, 4K doku.
  - Riot Shield (FoxxAssets): `6e3d3ea43e6b4f4fbf959607e10f05ca`, 6.4k tri, 3 varyant.
- **Balaclava:** `81d98feb6e36492a89dd839c80229c50`, 6k tri.

(Bu bölümde ve sonrasında yalnızca 32 haneli kod verilen yerlerin adresi `https://sketchfab.com/3d-models/<kod>` şeklindedir.)

## 2. Şüpheliler ve siviller (rigli)

| Ad | URL | Lisans | Tri | Rig | Not |
|---|---|---|---|---|---|
| Rocketbox Adults + Business_* (7 erkek, 4 kadın) | github.com/microsoft/Microsoft-Rocketbox | **MIT** | LOD'lu | Evet | En geniş ve en güvenli sivil havuzu: kadın, ofis çalışanı, gündelik giyim. |
| Eric Rigged 001 (renderpeople, resmî hesap) | `a46bc9f67aaa415bb4f3241eef900e7f` | CC-BY | 21k | Evet | Fotogerçekçi tarama, iş adamı. |
| Carla Rigged 001 (renderpeople) | `acf520f450d14dd799f98a6fede3edf5` | CC-BY | 20k | Evet | İş kadını. |
| Claudia Rigged 002 (renderpeople) | `c659bd0accab47c6bbe390cf822a2b92` | CC-BY | 21k | Evet | İş kadını. |
| Rigged T-Pose Human Male w/ 50 Blendshapes (mikealger) | `cc7e4596bcd145208a6992c757854c07` | CC-BY | 55k | Evet | Gerçek tarama, yüz blendshape'li. |
| Office worker (asset_for_games) | `64c97dedb5134dfeafcadd91dc317215` | CC-BY | 17k | Evet | Orta yaş erkek. |
| Armoured Gangster – Rigged (sihagames) | `22c61c3cf6ad494cb5b14a54e99cfa5d` | CC-BY | 79k | Evet | Zırhlı şüpheli. MakeHuman ve Mixamo ile yapılmış (MakeHuman çıktısı CC0). |
| Maxine – Woman (trevBeat) | `fbcb44dd96b9431a9debb5ac2dfb13b9` | CC-BY | 38k | Evet | Gündelik giyimli kadın. |
| Gopnik – Rigged (VertexVendingMachine) | `3ce345aeb369419c9f8da17ee78e4287` | CC-BY | 8.6k | Evet | Stilize sokak tipi. |
| City People Free Samples (Denys Almaral, Fab) | fab.com/listings/8fece26a-d452-4b1d-8042-baf95c527154 | Fab Standard | ~2k | Evet, Unity Humanoid | 11 karakter. Düşük detaylı; arka plan kalabalığı için uygun. |
| NoEdge Free Rigged Male / Female (Fab) | fab.com/listings/4f540229-7bdf-44d0-b486-8af9fbb3d82d, …/4f84cde6-f6b7-4bae-963b-50b417e77ebb | Fab Standard | ? | Evet (yüz rigi dahil) | Gerçekçi PBR/SSS. |

## 3. Polis ekipmanı (props)

- **Kelepçe:**
  - Simple Handcuffs: `878b88610d10411bbb674358ecef5547`, 22k tri.
  - Hand-Cuffs: `896c8ac4c8304e2b9de8716400463d39`, 10k tri.
  - Police Sam Browne gun belt: `1901c26d4c3e4bc7b063a6311ebf06e3`, 4k tri. Kemerde kelepçe, telsiz ve biber gazı var.
- **Plastik kelepçe (zip-tie), kapı takozu, mirror gun/optiwand, pepperball:** Lisansı uygun, kullanılabilir aday **bulunamadı**. Bunlar basit geometri, kendiniz modellemeniz önerilir. Pepperball için Paintball Gun (`c9f3b8079102454fb9d3fc628ff0ad8b`, 7k tri, CC-BY) baz alınabilir.
- **Koçbaşı:** Modern polis koçbaşı yok; Sketchfab'dakiler hep ortaçağ koçbaşı. Basit bir silindir, kendiniz modelleyin.
- **Kırma şarjı (C2/C4):**
  - Simple Old C4: `43d3b6a933b04aea8006d790627f9555`, 4.6k tri.
  - C4 Explosive (Maha_Knox): `617d754683114b6a8244ececbd03365e`, 4k tri.
  - Not: kapı şarjı için şeritli bir form gerekir; bu modellerden uyarlanabilir.
- **Taser:**
  - Taser: `5c233a5e79034dce8b500d1caadfdd93`, 2k tri.
  - Taser X26 Low Poly: `4f3d6c6b94ae4d959bb00da11f5ef098`, 5k tri, palet dokulu.
  - Lowpoly Taser Dart: `4ad2c77528d04556a7323c72cad57f9b`.
- **Flashbang:**
  - Flashbang grenade (knik211): `2799b0b859c74db6ae8752fdc6bb4c04`, 8k tri.
  - M84 Stun Grenade: `3dbda8fe68ff4efdbf59f7d414c5619c`, 11k tri, 4K doku.
- **Telsiz:**
  - Walkie Talkie Dual Band: `0b44c0e7c01c4ba883d748640c022d8e`, 4.8k tri.
  - Motorola DP4601e: `978afc922f974987bda03bed9e24cdc6`, 18k tri.
  - PRC 152: `00e19a0326c84dabb2a995d92985470b`, 2.7k tri.
- **Delil torbası:**
  - Plastic Evidence Bag: `deee24b1f0cc43728dbde3e137e4bfba`, 424 tri.
  - Crime Scene Accessories: `032cc5ff2eac42ef888c032e081618e1`, torba, parmak izi kiti ve işaretçiler.
- **Poly Haven (CC0):** megaphone, binoculars, security_camera_01/02, portable_searchlight.

## 4. Silahlar ve aksesuarlar (hepsi CC-BY, Sketchfab)

- **MP5:**
  - MP5 submachinegun (michaelkarel): `2a9ce66fe96643fc8f20927401e5054c`, 7.7k tri, FPS için.
  - HK MP5 SMG: `fad0226e1dcf4af180f707a5509d3a4e`, 32k tri, 4K doku.
  - Low-Poly HK MP5SD (TastyTony): `a79689d37bb547c4a1ab6628f60dd05f`, 5.5k tri.
- **M4/AR-15:**
  - Classic M4 (jeandiz): `a747ebdbb3d941ecb09b459c62865a75`, 28k tri.
  - Assault rifle M4A1 (bobeer): `1b858701dd7142d9b82bbe3fd121a97b`, 59k tri, EOTech takılı.
  - Low-Poly M4A1 / HK416 (TastyTony): `8cab1cbeb82c4396a154f9fc8771417b` / `059e968f6f764357880807c62c117ab7`, yaklaşık 10k tri.
  - Firearms_Kit 1.0 (yazar CC0 diyor): `386f0582c28d4dff96da967f42ba20f7`.
- **Glock:**
  - G17 Gen 5 + Olight (haoliu95): `0200c248eba14385ad2bee8d4dc4e586`, 73k tri, fenerli polis konfigürasyonu.
  - Poly Haven **Service Pistol (CC0)**: polyhaven.com/a/service_pistol, 27.5k tri, şarjörü ayrı, Glock benzeri jenerik bir tabanca.
- **Benelli M4:**
  - Low-Poly Benelli M4 Super 90: `caea90a9470143b69e6042f75b9c59cc`, 5.5k tri.
  - Shotgun Benelli M4 (drollShark): `e0d23db5a8b64ff2980875834b425c4b`, 28k tri, PBR.
  - FPS Benelli M4 Animations: `225a62190f6043ca975eaa2798ab7e2c`, 8 animasyon.
- **Keskin nişancı tüfeği:**
  - Low-Poly M24A2: `92a68245d813405f849fd0f023c09bfe`, 4.7k tri.
  - Modern Sniper Rifle: `45c99509f1ee4c2a8c9c3336d3e2ff5a`, 20k tri.
  - Remington 700 BDL (haoliu95): `09c6c23bde8547b1880d76d6b95cd481`.
  - Poly Haven bolt_action_rifle_7_62 (CC0).
- **Aksesuarlar:**
  - EoTech EXPS3 Holo: `45e4fcdfb1b34756ab9e866564a12f66`, 8.5k tri.
  - Generic Red Dot: `8bf2794c30d04fa0aed1e3df92cd8a9e`, 5k tri.
  - Eotech 553: `8d1191779e1c4a66a98e122f7551c305`.
  - Silencers Pack 1: `e96a019757a6440390edfef888f0867e`, 3k tri.
  - Low-Poly Magpul RVG (dikey tutamak): `86b3580a65c441db9d3401712c5c9b6d`, 534 tri.
  - Silah feneri için G17+Olight setindeki fener ayrılabilir.
- **Quaternius Ultimate Guns Pack (CC0, 40 silah, FBX/OBJ/Blend):** Stilize ve dokusuz; yalnızca prototip (blockout) için.

## 5. Baskın ortamları

- **Daire / ev:**
  - FREE Low-Med Poly Apartment Kit, 100+ obje (sixonetwo, Fab CC-BY): fab.com/listings/e57b6345-8894-4cad-81b5-497b45a6c0bd. Prosedürel materyalli; Megascans materyali giydirilmesi öneriliyor.
  - The Bathroom (Free) (Evanz): `d5e5035dda434b8d9beaa7271f1c85fc`, 62k tri, terk edilmiş ev için modüler, 39 obje.
  - Building Hallway (jimbogies): `ac43a501050149f396729bdaa4a308fb`, 31k tri, apartman koridoru.
  - American House: `798ffaeadacf4e08a2665785422fb45d`, 42k tri, dış cephe ve mutfak.
  - Duplex: `70ab4f4164b54afbad87f174f8b285c1`, 8k tri.
  - Quaternius Ultimate House Interior (CC0, 123 model, stilize).
- **Mobilya:** Poly Haven CC0 seti (gerçekçi, HDRP'ye çok uygun): Sofa 01/02/03, ArmChair_01, old_bed_frame, vintage_day_bed, drawer_cabinet, electric_stove, vintage_microwave, dining_table, coffee table'lar, wooden_bookshelf_worn, metal_office_desk.
- **Dağınıklık / uyuşturucu:**
  - Abandoned Drugslab Indoor: `fd612e2ea8e94d80ac3b8097eb2e5bbe`, 50k tri.
  - Old dirty mattress: `e914df64a021484a91613b38c28ee538`, 656 tri.
  - Trash bags: `cd134204748b4e28a9e3494638cc595f` ve `51cb07645ffa494e9bb67b292f4df86e`.
  - Poly Haven CC0: trashbag, cardboard_box_01, plastic_crate_01-03, metal_trash_can.
- **Motel:**
  - Lone Pine Motel (Fab CC-BY): fab.com/listings/491bc7d9-22a3-4d65-8560-e364a386dfcf.
  - Motel (YD92): `ca86a44635054d9aa43f91b49694c3cc`, 55k tri. Bir film mekânının (Joy Ride) yeniden yapımı.
  - PSX Motel Kit Free (Fab CC-BY): fab.com/listings/c9f2d463-da7c-4ac6-9045-75a725cc8a20, PS1 tarzı.
- **Benzin istasyonu:**
  - Quixel Megascans "Urban Gas Station" serisi (Fab, ücretsiz, Standard): pompa, tank, tabela. Örnek: fab.com/listings/1c4c71b3-bcd5-4a3f-88a6-a5b285dc6aeb.
  - Gas station (Elbolilloduro): `eeb913b90b4344ddbd7852f82a7ef160`, PSX tarzı.
- **Depo:**
  - Warehouse FBX Model Free: `daa7fd3ff88945298d00045ca40a4c03`, 11k tri, iç ve dış.
  - Industrial Warehouse – Animated Sectional Doors (Fab CC-BY): fab.com/listings/e27b7526-a1a1-470a-b807-fe01871deae2.
  - Abandoned Warehouse Interior: `1d5285f2e0fd4211a27c8042496d5959`, 618k tri, yalnızca sahne görseli olarak.
- **Polis araçları:** 8. bölümde.

## 6. Animasyonlar

- **Mixamo:** Adobe girişi gerektiği için kontrol edemedim. Ücretsiz ve oyunda ticari kullanıma uygun, ancak ham dosyalar yeniden dağıtılamaz. Kataloğunda teslim olma, diz çökme, korkma, sinmeye benzeyen animasyonlar olması muhtemel ama adlarını kontrol edemedim; giriş yapıp kendiniz bakmanız gerekiyor. Kelepçeli poz için muhtemelen özel animasyon gerekecek.
- **Quaternius Universal Animation Library 1 ve 2 (CC0):** quaternius.com/packs/universalanimationlibrary.html ve …/universalanimationlibrary2.html. 120+ ve 130+ klip; FBX/GLB/Blend. Sayfada açıkça sayılanlar: koşu ve sprint, ölüm, oturma, sürünme. Kendi kontrolüme göre teslim olma, diz çökme ve sinme **sayfada geçmiyor**; klipler quaternius.com/animviewer.html adresinden tek tek kontrol edilmeli.
- **Rocketbox Animations (MIT, 417 klip):** Görünen kliplerde crouch_in/idle/out ve nervous idle'lar var; teslim olma klibi görünmedi.
- **Fab "Animation Shopee" ücretsiz FBX'ler (Standard):** "Run like hell" (panik koşusu), "hit by a bullet", "Lying on the floor". Örnek: fab.com/listings/61b8be16-5374-493c-a0b6-d94e23d0134d.

## 7. Helikopter (sinematik)

- **Animated Helicopter (VertaScan):** `cb8067bc7eeb45f1bc08bed0d64a5ae3`, CC-BY, 236k tri. Rotor ve kapı animasyonlu, yani rotor ayrı parça. Kurgusal bir tasarım, en kullanışlı aday.
- **MD-500 Defender (duanesmind):** `da5daae0fe354269895b58c2ed72e2b8`, CC-BY, 1.9k tri. Rotoru dönüyor, kokpit içi var. Askeri boyalı; polis boyasına çevrilebilir.
- **Eurocopter EC135 Politia:** `02373bff3f7f48bf8649805455fe4260`, CC-BY, 200k tri. Gerçek bir polis helikopteri (Romen polisi işaretli). Rotor ayrı mı bilinmiyor.
- **AS350 B2:** `76cf31c232bf4514ab1794d28a2b0ee1`, CC-BY, 5.7k tri, kurtarma helikopteri.
- **MH-6 Little Bird Animated (Fab Standard):** fab.com/listings/7a886b27-287f-44be-9e77-1450cae1a445.
- **Bell UH-1H Huey (CC0):** `9cd1ffd586f248839bce6b11345bdec3`, 137k tri, kızak tipi iniş takımlı.

## 8. Zırhlı araç, polis minibüsü, polis arabası, tepe lambası

- **Lenco BearCat G3 (Stas_SayHallo):** `fc9d85ead28d4756ae7bc2a44c63d731`, CC-BY, 32k tri, mid-poly. Kapılar ayrı mı bilinmiyor.
- **MD '84 Armored (DanielZhabotinsky):** `26e809cce40e4359a3199649f12ef295`, CC-BY, 20k tri. Yazar açıkça "dijital ürüne koyabilirsiniz" diyor.
- **SWAT Police Van (Zack_Hawley):** `5b9076973cda47e98609640d745bb8ce`, CC-BY, 24k tri, PBR.
- **SWAT Truck / FADE SWAT SUV (David_Holiday):** `c34e9fdc36c1410895e784eecaed9487` / `7e874c1e6d474777bd4562d187d93aa9`. Gerçek bir teşkilatın (Dallas) işaretlerini taşıyor.
- **Tactical 4x4 APC (Jermesa, Fab Standard):** fab.com/listings/141f148d-085b-4547-8582-55e76a4800e3. Çatı kapağı (hatch) var.
- **Polis arabaları:**
  - Fairheaven LT '80 Cop Cruiser ve Negotiator '80 (DanielZhabotinsky): `61766c1e6e1e4b2b803c174f33433a74`, `892b2684fb37442299bfad9222cf331c`. Yaklaşık 20k tri, kurgusal markalar, yazar serbest kullanıma izin veriyor.
  - Police car (jeandiz): `9166b13b6ae341f4bfc093edb71d74f4`, 256k tri, çok detaylı.
  - 2001 CVPI Game Prop (haoliu95): `9f30d360cee343efb5a441978ddb57bd`, 42k tri.
  - Lowpoly Generic SUV Police: `259fc16c23d548ba8d5802c563d8ebdc`, 9k tri, serbest.
  - Generic civil service vehicles pack: `8ff2a13f30914932a70c7950cfa58465`. Yazar "marka benzerliği yok" diyor.
  - Free American Sedans: Taxi, Police, Classic (Fab Standard): fab.com/listings/b34c4162-44f4-4902-bd6f-489943afa4bd. 11k tri, Unity paketi (Standard RP/URP; HDRP'ye dönüştürülmesi gerekir).
- **Tepe lambası:**
  - Highway Patrol Cruiser: `3d85e608d2c847c58577074faa134cbc`, eski tip lamba barlı.
  - lightbar 1: `cfde7dcc1d2c46d29bbdb72055f2d4ee`, 2.9k tri, tek başına lamba barı.

## 9. Gece sokağı ve apartman dış cephesi

- **Poly Haven (CC0, gerçekçi):** modular_urban_apartments_facade, modular_fire_escape, modular_factory_facade, street_lamp_01/02, fire_hydrant, utility_box, modular_chainlink_fence, security_light, water_manhole_cover. Hepsi "Hidden Alley" koleksiyonundan; en iyi seçenek.
- **Brownstone Building Set (DanielZhabotinsky):** `b15e6344acd844eabc823e1cc8332574`, CC-BY, 68k tri. ABD tarzı sıra evler.
- **Rainy night on the streets of 1930s New York:** `c680e2ed95a04ec092d00fa30b96dc1b`, CC-BY. Lamba, çöp kutusu ve kaldırım parçaları.
- **Urban Street Props Pack, 66 obje (Fab CC-BY):** fab.com/listings/74a240fd-8c9b-4555-93f3-1440dc087385.
- **City (jeandiz):** `1f50f0d6ec5a493d8e91d7db1106b324`, CC-BY. Uzak arka plan için.
- **Quaternius Downtown City MegaKit / Modular Streets (CC0):** Stilize.

## CGTrader "SWAT Operator" sayfası

Sayfa bot engeli yüzünden açılmadı (curl ile de HTTP 202, boş yanıt döndü). Arama motoru özetlerinden şunları çıkarabildim:
- Başlık "SWAT Operator free VR / AR / low-poly 3D model rigged". Formatlar FBX, BLEND ve PNG. Lisans **"Custom License (no AI)"**.
- Açıklama, modelin internette paylaşılmış ücretsiz modellerden derlendiğini söylüyor ve eldiven, NVG, kask, üniforma ve bot için yazar kredisi veriyor.
- Bu kredi listesi, Sketchfab'daki **jeandiz "S.W.A.T. Operator – 4k Followers Special Remaster"** modelinin listesiyle birebir aynı. Yani büyük ihtimalle aynı model.
- **Öneri:** CGTrader'daki özel ve belirsiz lisans yerine aynı modelin Sketchfab'daki CC-BY kopyasını kullanın (`f6923917c8014578b1c1cb2b4c249268`, Fab'da 09e47572… numaralı ilan). Kreditlere jeandiz ile 7 alt yazarı ekleyin.
- Rig: CGTrader başlığı "rigged" diyor, ama Sketchfab kopyasında animasyon sayısı 0. Model indirildiğinde rig'in olup olmadığı kontrol edilmeli.

---

## İlk 15 öneri
1. Microsoft Rocketbox, MIT: polis, asker, güvenlik, sivil ve iş insanı avatarları ile 417 animasyon.
2. jeandiz S.W.A.T. Operator, orijinal ve remaster, CC-BY.
3. Poly Haven mobilyaları ve "Hidden Alley" dış cephe kiti, CC0.
4. Quaternius Universal Animation Library 1 ve 2, CC0.
5. Mixamo: teslim olma ve korku animasyonları için (giriş gerekiyor).
6. Renderpeople'ın rigli sivilleri (Eric, Carla, Claudia), CC-BY.
7. Tactical Helmet with Headset ve Quad NVG, CC-BY.
8. Tactical Plate Carrier Vest (3k tri), CC-BY.
9. MP5 (michaelkarel) ve Classic M4 (jeandiz), CC-BY.
10. Benelli M4 (TastyTony veya drollShark) ile Poly Haven Service Pistol (CC0).
11. EoTech EXPS3, Generic Red Dot ve Silencers Pack, CC-BY.
12. M84 Flashbang, Taser, Walkie Talkie ve Evidence Bag, CC-BY.
13. Low-Med Poly Apartment Kit ve The Bathroom (Free), CC-BY.
14. Lenco BearCat G3, SWAT Police Van ve DanielZhabotinsky'nin polis arabaları, CC-BY.
15. Animated Helicopter (VertaScan, rotor ayrı), CC-BY.

## Uyarılar
- **CC-BY:** Her model için oyun içi kredi listesine yazar adı, model adı, bağlantı ve lisans yazılmalı. Birden çok yazarın parçalarından oluşan modellerde (jeandiz) her alt yazara ayrıca kredi verilmeli.
- **Ticari markalar:** CC-BY marka hakkı vermez. Model adlarını jenerikleştirin (HK, Glock, Benelli, EOTech, Magpul, Lenco/BearCat, Ford/Dodge). Gerçek teşkilat işaretlerini (NYPD, NSW Police, Politia Romana, Dallas SWAT) kaldırıp kurgusal işaretlerle değiştirin.
- **Hukuken riskli yeniden yüklemeler, önerilmez:**
  - Adobe Fuse karakterleri ("T-Pose Green Swat", ".Fuse Civilian").
  - Ready Player Me avatarı ("Casual Man -RIGGED-").
  - DAZ / Character Creator tabanlı modeller ("Alina Ip").
  - Başkasına ait olup yeniden yüklenen "SWAT with M4" (saitoyang).
  - CS2, Payday ve Call of Duty adını taşıyan modeller: ripped (oyundan sökülmüş) olma ihtimali var, listeye almadım.
- **Hariç tutuldu:** Fab'daki "Urban Warrior" ilanı, açıklamasında "noncommercial" (ticari olmayan kullanım) yazdığı için çıkarıldı.
- **Fab Standard lisansı:** Unity dahil her motorda ticari kullanıma izin veriyor; ücretsiz ve ücretli ilanlarda koşullar aynı. Yıllık geliriniz 100 bin doları aşarsa "Professional" katmanı gerekebilir.
- **Stil uyumu:** Quaternius ve Kenney (CC0) stilize; HDRP'deki gerçekçi bodycam görünümüne uymaz, yalnızca prototip için uygun.
- **İçe aktarma:** Sketchfab GLB dosyaları Unity'de glTFast ile açılır. Materyaller HDRP Lit'e çevrilmeli. 200k üçgenin üzerindeki modeller için LOD veya decimate gerekir.
- **Doğrulayamadıklarım:**
  - OpenGameArt ve Poly Pizza HTTP 403 döndürdü; bu iki site doğrulanmadı.
  - itch.io'da ücretsiz ve CC0 lisanslı, SWAT'a uygun gerçekçi bir paket bulamadım; olanlar düşük poli veya PSX tarzı.
- **İndirme için hesap:** Sketchfab ve Fab'dan indirmek ücretsiz bir hesap ister (Epic hesabı), Mixamo da Adobe hesabı ister.

**Kaynaklar:**
- Sketchfab API: api.sketchfab.com/v3/search ve /v3/models/{uid}
- Fab: fab.com/i/listings/search
- Poly Haven: api.polyhaven.com/assets ve polyhaven.com/license
- [Quaternius](https://quaternius.com/) ve [UAL2](https://quaternius.com/packs/universalanimationlibrary2.html)
- [Microsoft Rocketbox](https://github.com/microsoft/Microsoft-Rocketbox)
- [Kenney Car Kit](https://kenney.nl/assets/car-kit)
- [Fab lisans belgesi](https://dev.epicgames.com/documentation/en-us/fab/licenses-and-pricing-in-fab)
- [Fab lansman duyurusu](https://www.unrealengine.com/blog/fab-epics-new-unified-content-marketplace-launches-today)
- [CGTrader SWAT Operator](https://www.cgtrader.com/free-3d-models/character/man/swat-operator) (yalnızca arama motoru özetinden)
- [itch.io police etiketi](https://itch.io/game-assets/tag-police)

Ham arama çıktıları şu klasörde: `/tmp/claude-0/-home-user-Hasan/57397860-458e-5bcc-8acd-174b221836c9/scratchpad/sf/` (c1.txt–c8.txt).