# Kararlar ve Yol Haritası

## ✅ Alınan kararlar
| Konu | Karar |
|---|---|
| Platform / Motor | PC · Unity 6 LTS · URP |
| Görsel | **Stilize gerçekçi 3D** (Desperados III seviyesinde yarı-gerçekçi görünüm, kendi kimliğimizle). **Yüksek açılı, döndürülebilir izometrik kamera**, bina içine girildiğinde çatıların kesilmesi. **Grafik en son**, önce gri kutu (graybox) |
| Temsil | İşgal kuvvetleri genel: ülke bayrağı ya da ulusal arma yok |
| Dönem | 1920–1923 işgal altındaki İstanbul (kişiler ve örgüt kurgusal) |
| Yapı | **Prolog + 8 Chapter** |
| Prolog | Karakterleri tanıtır: sinematikler + hafif oynanış (her karakter için kısa bir bölüm) |
| Oynanabilir kadro | Haldun, Leyla, Hilmi + **Selim** (4. karakter, belirli chapter'larda) |
| Destek NPC | Kayıkçı Yorgo (Chapter 6, oynanamaz) |
| Seçimler | Var. Hikâye seçimlere göre dallanır. **Leyla'nın** (Ch6) ve **Hilmi'nin** (Ch8) kaderini oyuncu belirler |
| Gelişim | XP yok. Hikâyeyle açılan yetenekler + sığınakta teçhizat seçimi + ilişki bonusları |
| Zorluk | Hikâye / Normal / Zor / Usta + erişilebilirlik ayarları. Koni kuralları her seviyede aynı |

## Chapter listesi
| # | Ad | Oynanabilir |
|---|---|---|
| P | **Prolog: "16 Mart"**. Açılış sinematiği "Üç Yüz" üç kahramanı tek bir gecede tanıtır (Leyla, Selim, Hilmi, Haldun). Oynanış **sadece Haldun** ile (yanında yapay zekâ kontrollü Selim): Galata rıhtımında son sevkiyat, temel sistemlerin öğretimi. Kapanış: baskın, Hasan ölür, **Selim yakalanır**, Hilmi tutuklanır | Haldun (+ yapay zekâ Selim) |
| 1 | Galata'nın Gecesi (Karaköy ve Galata sokakları) | Haldun |
| 2 | Pera'da Bir Gece | Leyla (+Haldun) |
| 3 | Bekirağa Bölüğü | Haldun + Leyla → Hilmi'yi kurtar |
| 4 | Kapalıçarşı | 3'lü |
| 5 | Tophane Cephaneliği | 3'lü |
| 6 | Boğaz Yalısı | 3'lü (+Yorgo'nun kayığı) · **Leyla'nın seçimi** |
| 7 | Sirkeci'den Kalkan Tren | 3'lü → Selim'i kurtar · **Haldun'un seçimi** |
| 8 | Haydarpaşa | 3'lü + Selim (seçime bağlı) · **Hilmi'nin seçimi** |

---

## 🔍 Eksikler

### A. Tasarım / Hikâye (ben yazarım, sen onaylarsın)
| # | Eksik | Neden önemli |
|---|---|---|
| A1 | **Seçim ve son haritası** (karar ağacı, kaç son olacak) | Senaryo ve bölümler buna göre yazılır, en başta netleşmeli |
| A2 | **Senaryo**: Prolog + 8 chapter sahne listesi ve diyalog taslakları | Sinematikler ve ara sahneler buna dayanır |
| A3 | **Karakter kutsal kitabı** (karakter bible): görünüm, ses tonu, jest, kıyafet, ilişki haritası | Seslendirme, modelleme ve yazım tutarlılığı |
| A4 | **Seviye tasarım dokümanları**: kroki, hedefler, rotalar, düşman yerleşimi (önce Prolog + Ch1) | Gri kutu üretiminin girdisi |
| A5 | **Sayısal değerler**: yetenek süreleri, menziller, düşman profilleri | Kodun ve dengenin temeli |
| A6 | **Arayüz akışı**: ana menü, HUD, sığınak ekranı, Plan Modu, kayıt | Kodlanacak ekranlar |
| A7 | **Ses ve müzik listesi** | Üretim planı |

### B. Teknik (ben kodlarım)
| # | Eksik |
|---|---|
| B1 | Teknik tasarım dokümanı: mimari, veri formatları, kayıt formatı |
| B2 | Unity proje iskeleti (klasörler, paketler, Git LFS ayarı) |
| B3 | 8 çekirdek sistem: simülasyon saati, algı, ses, yapay zekâ, yetenek, etkileşim, kayıt, anlatı |
| B4 | Diyalog ve sinematik altyapısı (Unity Timeline + bir diyalog aracı: Ink ya da Yarn Spinner) |
| B5 | Gri kutu Prolog: ilk oynanabilir test |

### C. Senden / dışarıdan gerekenler
| # | Gerekli | Kimden |
|---|---|---|
| C1 | **Unity 6.3 LTS kurulu Mac** | **Sen**: ben kod yazarım, Unity'de açıp test eden sen olursun |
| C2 | Git ile repoyu bilgisayarına çekme (GitHub Desktop yeterli) | Sen (kurulumunu adım adım anlatırım) |
| C3 | Asset satın alma kararları (Synty paketleri vb.) | Sen, **sonra** (grafik aşamasında) |
| C4 | Seslendirme sanatçıları (Türkçe, 4 ana karakter + kötüler) | Dışarıdan, ileride |
| C5 | Besteci / müzik (dönem esintili) | Dışarıdan, ileride |
| C6 | 3D sanatçı ve animatör (özel modeller, sinematik animasyonları) | Dışarıdan, ileride |
| C7 | Tarih danışmanı (dönem doğruluğu: üniformalar, mekânlar, dil) | Opsiyonel, ileride |
| C8 | Test oyuncuları | Sen + çevren, gri kutu aşamasından itibaren |

---

## 🧭 Nereden başlıyoruz? (önerilen sıra)
İki paralel hat. Hikâye hattı teknik hattı beklemez.

**Hikâye hattı**
1. A1: Seçim ve son haritası
2. A3: Karakter kutsal kitabı
3. A2: Prolog senaryosu (sahne sahne)
4. A4: Prolog + Ch1 seviye tasarımı

**Teknik hattı**
1. C1–C2: Senin bilgisayarında Unity ve Git kurulumu
2. B1–B2: Teknik tasarım + Unity iskeleti
3. B3: Çekirdek sistemler (önce kamera, hareket, koni, temel yapay zekâ)
4. B5: Gri kutu Prolog. İlk kez "oynayıp hissettiğimiz" an

**İlk kilometre taşı:** Prolog'un gri kutu hâlinde oynanabilir olması + senaryosunun bitmiş olması.
