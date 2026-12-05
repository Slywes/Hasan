# VANTA — Açılış Sinematiği "SORGU" (prologdan önce) — yapım planı

**Fikir:** Şimdiki zaman. Dusty kelepçeli, yaralı, karanlık bir sorgu odasında. Yüzü görünmeyen sorgucu soruyor; araya geçmişten
sessiz kareler giriyor; GTA IV açılışındaki gibi jenerik yazıları sahnelerin içine yerleşik. Tema müziği: *Manhattan Shadows*.
Son: Dusty'nin duran saati → kanlı VANTA logosu → "6 YIL ÖNCE" → kum fırtınası → Prolog (Stopped Clock).
Oyunda: Yeni Oyun → bu sinematik (atlanabilir) → prolog.

## 1. Çekim listesi (müziğe göre, ~2:00 kurgu)
| Süre | Çekim | Görüntü | Ses / replik |
|---|---|---|---|
| 0:00–0:10 | 1 | Siyah → tavandaki tek lamba sallanır; odanın ilk görüntüsü, masa, kelepçe | çello girişi, lamba vızıltısı. "TERION INTERACTIVE SUNAR" (masanın yüzeyine yatık) |
| 0:10 | 2 | Davul girer: Dusty'nin yüzü ışığa girer (yara, kan) | SORGUCU: "Adınız." DUSTY: "Deniz Aksoy." |
| 0:14–0:30 | 3–5 | Omuz üstü sorgucu (yüzü karanlık), tek yönlü ayna, kayıt kamerasının kırmızı ışığı | "Çağrı adınız." "…Dusty." — jenerik isimleri duvarda / aynada |
| 0:30–0:55 | 6–9 | **Geçmişten flaşlar (sessiz):** Pier 9 gece, brifing odası, ekip fotoğrafı (pano), yağmurda konvoy | müzik öne çıkar; jenerik isimleri bu karelerde |
| 0:55–1:10 | 10–11 | Sorgucu masaya bir dosya bırakır; ekip fotoğrafları, üzerlerinde kırmızı "VEFAT" damgası | "Ekibinizden kimse hayatta değil… hepsinin dosyasında sizin imzanız var." |
| 1:10–1:25 | 12 | Dusty yakın plan, öfke/yorgunluk | "O imzaları ben atmadım." |
| 1:25–1:40 | 13–14 | Sorgucu öne eğilir; Dusty kelepçeli bileğindeki duran saate bakar (makro) | "O halde anlatın. Her şey nerede başladı?" … "Bir kum fırtınasında. Bana bu adı veren adam… beni orada kurtardı." |
| 1:40–1:50 | 15 | Saatin camında yansıma; saniye ibresi takılır | müzik sakin bölüm |
| 1:50–2:00 | 16 | Kanlı **VANTA** logosu → "6 YIL ÖNCE" → kum fırtınası sesi, beyaz kum | müzik finali / kum rüzgârı |

## 2. Mekânlar (Blender)
- **Sorgu odası (yeni):** beton duvarlar, metal masa, iki sandalye, tavanda tek sallanan lamba, tek yönlü ayna, tripodda kayıt
  kamerası (kırmızı ışık), duvarda saat. Poly Haven / ambientCG dokuları (CC0). Hacimsel duman/ışık huzmesi.
- **Flaş kareleri:** mevcut Pier 9 dış sahnesi, brifing odası, menü panosu (ekip fotoğrafı), konvoy için liman yolu.

## 3. Karakterler
- **Dusty:** mevcut model; yüzde yara/kan dekali, kelepçe (CC-BY/CC0 model), oturur poz.
- **Sorgucu:** Rocketbox gövdesi (takım elbise), yüz hep gölgede / arkadan → dudak senkronu gerekmez.
- **Konuşma:** Dusty'nin kafasına "ağız aç" şekil anahtarı (shape key) eklenir, seslendirme ses dalgasından otomatik sürülür
  (genlik → çene). Yakın planlarda kamera açısıyla desteklenir (profil, ışık-gölge).
- Animasyon: oturma idle, baş çevirme, el hareketleri — mevcut retarget hattı (Araclar/vanta_karakter/animasyon.py).

## 4. Jenerik yazıları (GTA usulü)
Sahnelerin içine 3D yazı nesneleri: masaya, duvara, aynaya yatık; kamera hareketiyle kayar. Yazı tipi: Cinzel / Inter.
İçerik: Terion Interactive sunar · VANTA · yapım ekibi rolleri · karakter adları (Deniz "Dusty" Aksoy …).

## 5. Seslendirme
- Kalıcı: Türkçe ses oyuncuları (2 kişi: Dusty, Sorgucu). Kayıt: sessiz oda, USB mikrofon, 48 kHz WAV, her replik ayrı dosya.
- Geçici: yapay zekâ ses (ElevenLabs vb.) ile kurguyu oturtmak; sonra gerçek kayıtla değişir.
- Ortam sesleri: lamba vızıltısı, sandalye gıcırtısı, kelepçe, dosya kâğıdı, kayıt cihazı bip, kum fırtınası (Pixabay).

## 6. Render ve kurgu
- Her çekim ayrı .blend (hazır kamera, ışık, yazı) → kullanıcının Mac'inde (M4) Cycles 1080p render.
- Kurgu, altyazı (TR/EN), müzik ve ses miksi: ffmpeg betiği (Araclar/vanta_menu benzeri).
- Oyuna: StreamingAssets/Sinematik/acilis_sorgu.mp4, VantaVideoSinematik ile oynatılır, Esc ile atlanır.

## 7. Aşamalar
1. Senaryo son hali (TR + EN) ve storyboard kareleri (onay)
2. Sorgu odası seti + ışık (onay görseli)
3. Dusty sorgu kostümü/yara/kelepçe + sorgucu + oturma animasyonları
4. Geçici seslendirme → animatik (kaba kurgu) — süre ve tempo onayı
5. Çekim .blend'leri → Mac render
6. Jenerik, altyazı, ses miksi → son video → oyuna bağlama
7. Gerçek seslendirme gelince ses değişimi

## 8. Jenerik metinleri (kesin — İngilizce, karakter adları görünür)
| Çekim | Küçük satır | Büyük satır |
|---|---|---|
| 1 | — | TERION INTERACTIVE *presents* |
| 2 | — | DENIZ "DUSTY" AKSOY |
| 3 | — | MARCUS REYES *"Anchor"* |
| 4 | Directed by | TERION INTERACTIVE |
| 5 | — | SELIN ARIKAN *"Hex"* |
| 6 | — | TOMASZ NOWAK *"Pilgrim"* |
| 7 | — | LEO CASTILLO *"Rook"* |
| 8 | Story & Game Design | TERION INTERACTIVE |
| 9 | — | KENAN ATEŞ *Director, VANTA* |
| 10 | Art, Animation & Programming | TERION INTERACTIVE |
| 11 | Original Music & Sound | TERION INTERACTIVE |
| 12 | — | VANTA (kanlı logo) |
| 13 | — | 6 YEARS EARLIER |
Voss ve Nadia bilerek yok (sürpriz).
