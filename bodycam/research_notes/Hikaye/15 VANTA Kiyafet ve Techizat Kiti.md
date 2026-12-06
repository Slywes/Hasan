# VANTA — Kıyafet ve Teçhizat Kiti (tasarım + üretim planı)

Kural: her parça **VANTA'ya özel** (kendi kesimimiz, renk paletimiz, kol arması işleme, VANTA yazıları); gerçek kurum logoları ve marka adları kullanılmaz. Blender'da sıfırdan modellenir → FBX → Unity (Humanoid). Bölüm koşuluna göre varyant.

## 1) Renk ve işaret sistemi
- **Ana renk:** VANTA lacivert-siyahı (#0E1220), gece operasyonu tam siyah, çöl için kum/kahve (prolog), liman sisi için koyu gri.
- **Vurgu:** altın (#C8A55A) yalnız arma/yazı; kırmızı ince çizgi (#C8102E) rütbe/tim işareti.
- **İşaretler:** sol kol mühür arması (işleme, hazır), sağ kol tim arması (ECHO / BRAVO / CHARLIE), göğüs ve sırtta **VANTA** yazısı (geceleri kapatılabilir, Velcro panel), kask arkasında IR tanıma şeridi.

## 2) Taktik operasyon kiti (ECHO timi, Deniz "DUSTY", Marcus, Leo, Tomasz)
Kaynak: FBI SWAT tanıtımı (kask + darbe dayanımlı gözlük + MOLLE yelek + kol/göğüs armaları), ekip teçhizatı politika yazısı (zırh, kask, iletişim, göz koruma, aydınlatma, ilk yardım çekirdeği).
| Katman | Parça | Not |
|---|---|---|
| Baş | Yüksek kesim balistik kask, NVG yuvası, ray, kulaklıklı telsiz (aktif kulaklık), IR strobe | Kask kılıfı VANTA desenli |
| Yüz | Balistik gözlük / maske (balaclava, gece) | Bölüme göre |
| Gövde | **Plaka taşıyıcı (çelik yelek)**: ön/arka sert plaka, yan kumarbent, MOLLE; şarjör cepleri (tüfek ×3, tabanca ×2), telsiz cebi, IFAK (ilk yardım), turnike, kelepçe cebi, flaş/el bombası cebi, isim/tim yaması | VANTA göğüs paneli |
| Üst | Taktik muharebe gömleği (combat shirt): nefes alan gövde, yastıklı kollar, dirseklik | Kol armaları |
| Alt | Taktik pantolon, dizlik (iç + dış), kemer (silah kemeri: kılıf, şarjör, fener) | |
| El/ayak | Taktik eldiven (parmak koruma), kısa taktik bot | |
| Ek | Bacak tabanca kılıfı (drop leg) ya da kemer kılıfı, sırt hidrasyon, kimyasal ışık, çok amaçlı alet | Oyunda görünür detay |

## 3) Saha / kamuflaj olmayan kıyafetler (merkez içi, brifing, sivil görevler)
- **VANTA saha ceketi (raid jacket):** su geçirmez, sırtta büyük **VANTA**, göğüste mühür; çekilip çıkarılabilir kimlik paneli.
- **Polo tişört ve tişört:** göğüste küçük mühür nakışı, kolda isim.
- **Sweatshirt / kapüşonlu:** eğitim kıyafeti (spor salonu, atış poligonu).
- **Kaban / softshell mont:** Bölüm 3 yağmur, liman gecesi.
- **Şapka:** beyzbol şapkası (VANTA), bere (gece/soğuk), örgü kep.
- **Merkez personeli:** analist/operatör: koyu gömlek + kimlik kartı + kulaklık; direktör (Kenan): koyu takım, VANTA rozeti; teknisyen: iş tulumu; güvenlik: üniforma + plaka taşıyıcı (hafif).

## 4) Bölüm koşullarına göre varyantlar
| Bölüm | Koşul | Kıyafet |
|---|---|---|
| Prolog (Kal'at Sefid) | çöl, kum fırtınası | kum rengi muharebe gömleği, şemag, toz gözlüğü, açık renk plaka taşıyıcı |
| 1 (Sedir Sokak) | soğuk gece baskın | siyah tam kit, NVG, balaclava |
| 2 (Liman) | sis, metal, su | koyu gri softshell + kit, eldiven, su geçirmez |
| 3 (Mavi Han) | sağanak yağmur | yağmur kabanı üstü kit, ıslak malzeme (Unity'de ıslaklık katsayısı) |
| 4A (Pier 9 baskını) | karanlık, kendi birliğimize karşı | sivil + sonradan toplanmış teçhizat (eksik, karışık) |
| 4B (Villa Serrat) | şafak, deniz | hafif kit, su geçirmez, siyah |

## 5) Üretim yolu (Blender)
1. **Temel beden:** Rocketbox/Mixamo iskeletine uyumlu nötr erkek/kadın gövde (mevcut Rocketbox bedeni referans).
2. **Giysi modelleme:** her parça ayrı nesne, gövdeye oturan katmanlar (iç → dış), kalınlık (Solidify), dikiş hatları, gerçek cep/fermuar geometrisi.
3. **Dokular:** kumaş tipleri (Cordura, rip-stop, softshell, pamuk), işleme arma (hazır), yazılar, kir/aşınma (blender-texturing katmanları), pişirme (normal/AO/renk/pürüz).
4. **Bağlama (skinning):** gövdenin ağırlıklarını giysiye aktar (data transfer), sert parçalar (plaka, kask) tek kemiğe.
5. **LOD + FBX → Unity:** Humanoid, karakter başına parça değiştirilebilir (SkinnedMeshRenderer, aynı iskelet).

Kaynaklar: fbi.gov SWAT tanıtımı (2008), Police & Security News "The Modern Tactical Team" (2026), LASD raid jacket kuralı (işlemeli rozet), ticari raid jacket/vest örnekleri.

## Karar (4 Aralık): VANTA yazısı = **A — Cinzel** (klasik devlet çizgisi), geniş harf aralığı; açılım da Cinzel. Kaplama, yama, cephe harfleri, menü, başlıklarda standart.
