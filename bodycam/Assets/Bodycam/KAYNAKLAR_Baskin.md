# KAYNAKLAR — SWAT baskın oyunu 3D varlıkları

İndirme tarihi: 2026-12-03. Lisanslar indirme anında API'den yeniden doğrulandı (Sketchfab `/v3/models/<uid>`, Poly Haven `/info/<id>`).

- **Tri (API):** Sketchfab `faceCount` / Poly Haven `polycount`. **Tri (Blender):** Blender 5.3 ile headless içe aktarılıp sayılan gerçek üçgen sayısı (modifiyerler uygulanmış).
- **Ölçü (m):** Blender'da içe aktarıldıktan sonraki dünya koordinatı sınır kutusu, X×Y×Z metre (Blender Z-yukarı). Bazı Sketchfab modelleri yanlış ölçekle yüklenmiştir; Unity'de kontrol edin.
- **Yerel yol:** `varlik/` klasörüne göredir. Sketchfab dosyaları tek GLB; Poly Haven dosyaları 2k glTF + `textures/` klasörü.
- **CC-BY:** Oyun içi kredi ekranında yazar, model adı, bağlantı ve lisans yazılmalı. Ticari marka adlarını (HK, Glock, Benelli, EOTech, Magpul, Lenco, NSW Police vb.) oyunda jenerikleştirin.

## Ekipman (Sketchfab)

| Ad | Yazar | Lisans | URL | Yerel yol | Boyut | Tri (API) | Tri (Blender) | Ölçü (m) | Not |
|---|---|---|---|---|---|---|---|---|---|
| Баллистический Щит/Ballistic Shield (Blender) | TwilightFox (@twilightfox) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/e68fd1b8e83d440fbc95154f76e29d1d | `ekipman/balistik_kalkan/balistik_kalkan.glb` | 3.9 MB | 4464 | 4464 | 0.80×0.15×1.11 |  |
| M84 Stun Grenade "Flashbang" | Vanillatography (@vanillatography) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/3dbda8fe68ff4efdbf59f7d414c5619c | `ekipman/m84_flashbang/m84_flashbang.glb` | 4.1 MB | 11424 | 11424 | 728.45×779.37×581.16 | ⚠ ölçek çok büyük (mm, ×0.001... ×0.0002) |
| Taser X26 Low Poly | Mox (@MoxAlehin) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/4f3d6c6b94ae4d959bb00da11f5ef098 | `ekipman/taser_x26/taser_x26.glb` | 0.4 MB | 5176 | 5176 | 0.03×0.56×0.15 | ⚠ ölçek ~×0.3 |
| Portable Radio – Walkie Talkie (Dual Band) | KrylatovKim (@oblivionhero) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/0b44c0e7c01c4ba883d748640c022d8e | `ekipman/telsiz/telsiz.glb` | 3.9 MB | 4841 | 4841 | 0.07×0.20×0.04 |  |
| Plastic Evidence Bag | Sousinho (@sousinho) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/deee24b1f0cc43728dbde3e137e4bfba | `ekipman/delil_torbasi/delil_torbasi.glb` | 1.6 MB | 424 | 424 | 26.28×1.69×45.27 | ⚠ ölçek büyük (~×0.01) |
| Simple Handcuffs | Blender3D (@Blender3D) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/878b88610d10411bbb674358ecef5547 | `ekipman/kelepce/kelepce.glb` | 3.5 MB | 22260 | 22260 | 4.48×5.99×0.27 | ⚠ ölçek büyük (~×0.05) |
| C4 Explosive | _Vadim2020_ (@Maha_Knox) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/617d754683114b6a8244ececbd03365e | `ekipman/c4/c4.glb` | 2.1 MB | 4020 | 4013 | 7.16×10.81×3.52 | ⚠ ölçek büyük (~×0.02) |
| Police Sam Browne gun belt | Eric.S (@GordonQuick) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/1901c26d4c3e4bc7b063a6311ebf06e3 | `ekipman/silah_kemeri/silah_kemeri.glb` | 1.1 MB | 3928 | 3928 | 0.42×0.31×0.24 |  |

## Silah ve aksesuar (Sketchfab)

| Ad | Yazar | Lisans | URL | Yerel yol | Boyut | Tri (API) | Tri (Blender) | Ölçü (m) | Not |
|---|---|---|---|---|---|---|---|---|---|
| MP5 submachinegun | Michael Karel (@michaelkarel) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/2a9ce66fe96643fc8f20927401e5054c | `silah/mp5/mp5.glb` | 8.0 MB | 7746 | 7826 | 93.55×93.55×35.70 | iskelet:1 ⚠ ölçek büyük (~×0.007, rigli) |
| G17 Gen 5 Handgun + Olight - NSW Police Force | 8sianDude (@haoliu95) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/0200c248eba14385ad2bee8d4dc4e586 | `silah/g17_olight/g17_olight.glb` | 12.9 MB | 73200 | 73200 | 0.31×3.52×1.23 | ⚠ ölçek ~×0.06... ×0.1 |
| Low-Poly Benelli M4 Super 90 | TastyTony (@TastyTony) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/caea90a9470143b69e6042f75b9c59cc | `silah/benelli_m4_lowpoly/benelli_m4_lowpoly.glb` | 0.9 MB | 5526 | 5605 | 276.41×12.52×74.48 | iskelet:1 ⚠ ölçek büyük (~×0.0036, rigli) |
| EoTech EXPS3-0 Holographic Weapon Sight Lowpoly | valterjherson1 (@valterjherson1) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/45e4fcdfb1b34756ab9e866564a12f66 | `silah/eotech_exps3/eotech_exps3.glb` | 6.7 MB | 8507 | 8493 | 0.50×0.83×0.63 | ⚠ ölçek ~×0.15 |
| Generic Red Dot Scope / Rifle Attachment Lowpoly | valterjherson1 (@valterjherson1) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/8bf2794c30d04fa0aed1e3df92cd8a9e | `silah/red_dot/red_dot.glb` | 2.2 MB | 5182 | 5182 | 0.10×0.15×0.11 |  |
| Silencers Pack 1 | Pedro Belthori (@pedrobelthori) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/e96a019757a6440390edfef888f0867e | `silah/susturucu_paketi/susturucu_paketi.glb` | 19.6 MB | 3168 | 3168 | 661.97×4185.30×3917.86 | ⚠ ölçek çok büyük (birden çok parça, mm) |
| Low-Poly Magpul RVG | notcplkerry (@notcplkerry) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/86b3580a65c441db9d3401712c5c9b6d | `silah/dikey_tutamak/dikey_tutamak.glb` | 0.1 MB | 534 | 534 | 0.03×0.04×0.07 |  |

## Ortam (Sketchfab)

| Ad | Yazar | Lisans | URL | Yerel yol | Boyut | Tri (API) | Tri (Blender) | Ölçü (m) | Not |
|---|---|---|---|---|---|---|---|---|---|
| Abandoned Drugslab Indoor | crazyshroomz (@crazyshroomz) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/fd612e2ea8e94d80ac3b8097eb2e5bbe | `ortam/uyusturucu_lab/uyusturucu_lab.glb` | 18.4 MB | 50080 | 50080 | 4.33×7.99×2.55 |  |
| Old dirty mattress | KIFIR (@kifir) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/e914df64a021484a91613b38c28ee538 | `ortam/kirli_yatak/kirli_yatak.glb` | 3.5 MB | 656 | 656 | 75.53×35.78×2.99 | ⚠ ölçek büyük (cm, ×0.01... ×0.03) |
| Trash bags | Bohdan Lvov (@ostapblendercg) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/cd134204748b4e28a9e3494638cc595f | `ortam/cop_torbalari_1/cop_torbalari_1.glb` | 9.0 MB | 6048 | 6048 | 1585.51×1585.51×504.23 | ⚠ ölçek çok büyük (~×0.001) |
| Low Poly \| Plastic Garbage Bags | Anna Denisova (@Den1121) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/51cb07645ffa494e9bb67b292f4df86e | `ortam/cop_torbalari_2/cop_torbalari_2.glb` | 5.8 MB | 10800 | 10800 | 1.75×0.67×0.46 |  |
| The Bathroom (Free) | Evan (@Evanz) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/d5e5035dda434b8d9beaa7271f1c85fc | `ortam/banyo/banyo.glb` | 37.5 MB | 62140 | 62123 | 11.53×22.45×4.26 |  |
| Building Hallway | jimbogies (@jimbogies) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/ac43a501050149f396729bdaa4a308fb | `ortam/bina_koridoru/bina_koridoru.glb` | 20.0 MB | 31100 | 31048 | 916.75×233.88×118.56 | ⚠ ölçek büyük (muhtemelen cm, ×0.01) |
| American House | AleixoAlonso (@AleixoAlonso) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/798ffaeadacf4e08a2665785422fb45d | `ortam/amerikan_ev/amerikan_ev.glb` | 30.7 MB | 41991 | 41990 | 19.50×15.47×8.64 |  |
| Warehouse FBX Model Free | Nicholas-3D (@Nicholas01) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/daa7fd3ff88945298d00045ca40a4c03 | `ortam/depo/depo.glb` | 4.0 MB | 11106 | 11106 | 16.00×46.27×5.02 |  |
| Motel | YD92 (@YD92) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/ca86a44635054d9aa43f91b49694c3cc | `ortam/motel/motel.glb` | 10.7 MB | 55292 | 55289 | 20000.00×20000.01×6792.14 | ⚠ ölçek çok büyük (cm + zemin düzlemi) |

## Araç (Sketchfab)

| Ad | Yazar | Lisans | URL | Yerel yol | Boyut | Tri (API) | Tri (Blender) | Ölçü (m) | Not |
|---|---|---|---|---|---|---|---|---|---|
| Lenco BearCat G3 | Stan (@Stas_SayHallo) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/fc9d85ead28d4756ae7bc2a44c63d731 | `arac/bearcat_g3/bearcat_g3.glb` | 6.4 MB | 31596 | 31596 | 3.46×6.47×2.70 |  |
| SWAT Police Van | Zack_Hawley (@Zack_Hawley) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/5b9076973cda47e98609640d745bb8ce | `arac/swat_minibus/swat_minibus.glb` | 13.9 MB | 23509 | 23449 | 2.83×6.48×2.92 |  |
| Fairheaven LT '80 Cop Cruiser - Low poly model | Daniel Zhabotinsky (@DanielZhabotinsky) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/61766c1e6e1e4b2b803c174f33433a74 | `arac/polis_arabasi/polis_arabasi.glb` | 7.7 MB | 19505 | 19499 | 5.08×1.83×1.57 |  |
| lightbar 1 | Lamar.Hegmann (@Lamar.Hegmann) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/cfde7dcc1d2c46d29bbdb72055f2d4ee | `arac/tepe_lambasi/tepe_lambasi.glb` | 0.1 MB | 2859 | 2845 | 65.75×16.04×5.40 | ⚠ ölçek ~×0.02 gerekli |
| Animated Helicopter | VertaScan (@VertaScan) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/cb8067bc7eeb45f1bc08bed0d64a5ae3 | `arac/helikopter_animasyonlu/helikopter_animasyonlu.glb` | 6.7 MB | 236046 | 235902 | 6.24×8.70×3.69 | anim:2 |
| MD-500 Defender Helicopter | Duane's Mind (@duanesmind) | [CC Attribution](http://creativecommons.org/licenses/by/4.0/) | https://sketchfab.com/3d-models/da5daae0fe354269895b58c2ed72e2b8 | `arac/md500/md500.glb` | 2.5 MB | 1865 | 1865 | 7.36×8.31×3.10 | anim:1 |

## Poly Haven (CC0, 2k glTF)

Tümü [CC0](https://polyhaven.com/license) — kredi zorunlu değil, yine de önerilir.

| Ad | Yazar | Lisans | URL | Yerel yol | Boyut | Tri (API) | Tri (Blender) | Ölçü (m) | Not |
|---|---|---|---|---|---|---|---|---|---|
| Sofa 01 (`Sofa_01`) | Kirill Sannikov | CC0 | https://polyhaven.com/a/Sofa_01 | `polyhaven/sofa_01/Sofa_01_2k.gltf` | 2.1 MB | 4101 | 4101 | 1.57×0.66×0.80 |  |
| Sofa 02 (`sofa_02`) | Kirill Sannikov | CC0 | https://polyhaven.com/a/sofa_02 | `polyhaven/sofa_02/sofa_02_2k.gltf` | 1.2 MB | 2728 | 2728 | 1.81×0.82×0.71 |  |
| Arm Chair 01 (`ArmChair_01`) | Kirill Sannikov | CC0 | https://polyhaven.com/a/ArmChair_01 | `polyhaven/armchair_01/ArmChair_01_2k.gltf` | 2.7 MB | 5626 | 5626 | 0.85×0.77×1.06 |  |
| Old Bed Frame (`old_bed_frame`) | Luca B | CC0 | https://polyhaven.com/a/old_bed_frame | `polyhaven/old_bed_frame/old_bed_frame_2k.gltf` | 9.7 MB | 49990 | 49990 | 0.91×2.00×1.20 |  |
| Drawer Cabinet (`drawer_cabinet`) | Ulan Cabanilla | CC0 | https://polyhaven.com/a/drawer_cabinet | `polyhaven/drawer_cabinet/drawer_cabinet_2k.gltf` | 2.0 MB | 26406 | 26406 | 1.14×0.49×1.88 |  |
| Electric Stove (`electric_stove`) | Kuutti Siitonen | CC0 | https://polyhaven.com/a/electric_stove | `polyhaven/electric_stove/electric_stove_2k.gltf` | 5.9 MB | 13914 | 13914 | 0.50×0.65×0.86 |  |
| Vintage Microwave (`vintage_microwave`) | Adam Nekola | CC0 | https://polyhaven.com/a/vintage_microwave | `polyhaven/vintage_microwave/vintage_microwave_2k.gltf` | 4.9 MB | 8120 | 8120 | 1.07×0.75×0.53 |  |
| Dining Table (`dining_table`) | Aron Łyczek | CC0 | https://polyhaven.com/a/dining_table | `polyhaven/dining_table/dining_table_2k.gltf` | 8.6 MB | 1048 | 1048 | 2.26×1.39×0.88 |  |
| Wooden Bookshelf Worn (`wooden_bookshelf_worn`) | Ulan Cabanilla | CC0 | https://polyhaven.com/a/wooden_bookshelf_worn | `polyhaven/wooden_bookshelf_worn/wooden_bookshelf_worn_2k.gltf` | 9.8 MB | 10106 | 10106 | 1.37×0.58×2.06 |  |
| Metal Office Desk (`metal_office_desk`) | Ulan Cabanilla | CC0 | https://polyhaven.com/a/metal_office_desk | `polyhaven/metal_office_desk/metal_office_desk_2k.gltf` | 5.0 MB | 6898 | 6898 | 2.00×0.95×0.79 |  |
| Trashbag (`trashbag`) | Benny Weimer | CC0 | https://polyhaven.com/a/trashbag | `polyhaven/trashbag/trashbag_2k.gltf` | 5.0 MB | 4482 | 4482 | 0.53×0.46×0.57 |  |
| Cardboard Box 01 (`cardboard_box_01`) | Rahul Chaudhary | CC0 | https://polyhaven.com/a/cardboard_box_01 | `polyhaven/cardboard_box_01/cardboard_box_01_2k.gltf` | 6.4 MB | 16952 | 16952 | 0.39×0.52×0.34 |  |
| Plastic Crate 01 (`plastic_crate_01`) | PierreB3D | CC0 | https://polyhaven.com/a/plastic_crate_01 | `polyhaven/plastic_crate_01/plastic_crate_01_2k.gltf` | 8.6 MB | 18320 | 18320 | 0.30×0.41×0.26 |  |
| Metal Trash Can (`metal_trash_can`) | GurJas Studios | CC0 | https://polyhaven.com/a/metal_trash_can | `polyhaven/metal_trash_can/metal_trash_can_2k.gltf` | 16.7 MB | 13960 | 13960 | 1.78×0.56×0.91 |  |
| Street Lamp 01 (`street_lamp_01`) | Josh Dean | CC0 | https://polyhaven.com/a/street_lamp_01 | `polyhaven/street_lamp_01/street_lamp_01_2k.gltf` | 5.6 MB | 30610 | 30610 | 0.70×0.39×3.87 |  |
| Street Lamp 02 (`street_lamp_02`) | Josh Dean | CC0 | https://polyhaven.com/a/street_lamp_02 | `polyhaven/street_lamp_02/street_lamp_02_2k.gltf` | 4.9 MB | 20338 | 20338 | 0.39×0.81×1.68 |  |
| Fire Hydrant (`fire_hydrant`) | Gonçalo Felício | CC0 | https://polyhaven.com/a/fire_hydrant | `polyhaven/fire_hydrant/fire_hydrant_2k.gltf` | 14.0 MB | 86316 | 86316 | 0.88×0.32×0.80 |  |
| Utility Box 01 (`utility_box_01`) | James Ray Cock | CC0 | https://polyhaven.com/a/utility_box_01 | `polyhaven/utility_box_01/utility_box_01_2k.gltf` | 6.7 MB | 4404 | 4404 | 0.52×0.43×1.12 |  |
| Modular Chainlink Fence (`modular_chainlink_fence`) | James Ray Cock, Amal Kumar | CC0 | https://polyhaven.com/a/modular_chainlink_fence | `polyhaven/modular_chainlink_fence/modular_chainlink_fence_2k.gltf` | 15.5 MB | 89232 | 89232 | 8.12×2.15×2.52 |  |
| Security Light (`security_light`) | Maximilian Schuster | CC0 | https://polyhaven.com/a/security_light | `polyhaven/security_light/security_light_2k.gltf` | 8.1 MB | 4668 | 4668 | 0.32×0.42×0.53 |  |
| Modular Urban Apartments Facade (`modular_urban_apartments_facade`) | James Ray Cock | CC0 | https://polyhaven.com/a/modular_urban_apartments_facade | `polyhaven/modular_urban_apartments_facade/modular_urban_apartments_facade_2k.gltf` | 39.5 MB | 118215 | 270045 | 51.53×6.67×17.00 |  |
| Modular Fire Escape (`modular_fire_escape`) | Juniix | CC0 | https://polyhaven.com/a/modular_fire_escape | `polyhaven/modular_fire_escape/modular_fire_escape_2k.gltf` | 16.0 MB | 11322 | 11322 | 6.66×1.42×9.76 |  |
| Megaphone 01 (`Megaphone_01`) | Ethan Simon-Law | CC0 | https://polyhaven.com/a/Megaphone_01 | `polyhaven/megaphone_01/Megaphone_01_2k.gltf` | 1.5 MB | 15814 | 15814 | 0.37×0.23×0.30 |  |
| Security Camera 01 (`security_camera_01`) | Alexander Otterbeck, Yann Kervran | CC0 | https://polyhaven.com/a/security_camera_01 | `polyhaven/security_camera_01/security_camera_01_2k.gltf` | 4.8 MB | 13571 | 13571 | 0.17×0.55×0.29 |  |

## Özet

- İndirilen varlık: **54**, toplam **453 MB**.
- İndirilemeyen yok; 250 MB'ı aşan dosya çıkmadı (en büyük GLB: banyo, 37 MB).
- Ölçeği hatalı görünen 15 Sketchfab modeli ⚠ ile işaretlendi; Unity'de içe aktarırken Scale Factor ayarlayın veya Blender'da düzeltin. Poly Haven modelleri gerçek ölçüde (metre).
- Animasyonlu: Animated Helicopter (2 aksiyon: rotor/kapı), MD-500 (1 aksiyon: rotor). İskeletli: MP5, Benelli (FPS rig).
- Poly Haven'da `utility_box` yerine `utility_box_01`, `megaphone` yerine `Megaphone_01` kullanıldı (tam id bunlar).

## NPC avatarları ve animasyonları — Microsoft Rocketbox (MIT)

- Kaynak: https://github.com/microsoft/Microsoft-Rocketbox — `Assets/Fab/Rocketbox/` (depoya girmez; Assets/Fab gitignore'da).
- 16 avatar, yüz blendshape'li `_facial.fbx` sürümleri (52 ARKit + 15 viseme + FACS): Female_Adult_01/03/04/11/12/17, Business_Female_02,
  Male_Adult_01/02/04/06/09/12/17/18, Business_Male_02. Dokular TGA'dan kayıpsız PNG'ye çevrildi.
- 81 animasyon klibi (korku/gerginlik, çömelme, öfke, üzüntü/reddetme, etrafa bakma, yaralı yürüme, koşu, oturma, konuşma, bekleme).
- Kurulum: `Assets/Editor/NpcKurucu.cs` (HDRP malzemeleri, humanoid, prefablar `Assets/Fab/Prefab/Npc/`).
- Atıf (önerilen): Gonzalez-Franco ve ark., "The Rocketbox library and the utility of freely available rigged avatars", Frontiers in Virtual Reality, 2020, DOI 10.3389/frvir.2020.561558.

```
MIT License

Copyright (c) Microsoft Corporation.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```
