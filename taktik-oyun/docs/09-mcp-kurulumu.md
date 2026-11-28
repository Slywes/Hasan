# Mac Kurulum Rehberi — Unity, Claude Code, Unity MCP, Blender MCP

> Bu adımları **sen Mac'inde** yapacaksın. Her adım bitince bana yaz, bir sonrakine geçelim.
> Bir hata çıkarsa ekran görüntüsünü ya da hata metnini gönder.
> Komutlar **Terminal** uygulamasına yapıştırılır (Spotlight → "Terminal").

---

## ADIM 1: Temel araçlar (≈10 dk)
Homebrew yüklü değilse önce onu kur (resmî kurulum komutu):
```bash
/bin/bash -c "$(curl -fsSL https://raw.githubusercontent.com/Homebrew/install/HEAD/install.sh)"
```
Sonra gerekli araçları kur:
```bash
brew install git git-lfs node uv
```
```bash
git lfs install
```
✅ Kontrol: `node -v` ve `uv --version` bir sürüm numarası göstermeli.

---

## ADIM 2: Projeyi Mac'e indir (≈5 dk)
1. **GitHub Desktop**'u indir ve kur: https://desktop.github.com
2. GitHub hesabınla giriş yap.
3. *File → Clone Repository* → `Slywes/Hasan` → konum: **`~/Projeler`** (Belgeler ya da Masaüstü de olur, ama gizli bir klasör ya da `~/Library` olmasın).
4. Üstteki **Current Branch** menüsünden şu dalı seç: **`claude/great-rubin-fjwo1u`**. Benim yaptığım her şey bu dalda.

✅ Kontrol: `~/Projeler/Hasan/taktik-oyun/docs` klasöründe dokümanları görmelisin.

---

## ADIM 3: Unity (≈30–60 dk, indirme hızına bağlı)
1. **Unity Hub**'ı indir: https://unity.com/download, giriş yap, ücretsiz **Personal** lisansı al.
2. *Installs → Install Editor* → **Unity 6.3 LTS** (6000.3.x) sürümünü seç.
3. Modüller ekranında şunları işaretle:
   - **Mac Build Support** (genelde varsayılan olarak seçilidir)
   - **Windows Build Support (Mono)**
   - Visual Studio for Mac önerilirse atla. **VS Code** kullanacağız: https://code.visualstudio.com

---

## ADIM 4: Unity projesini oluştur (≈5 dk)
1. Unity Hub → **New project** → şablon: **Universal 3D (URP)**
2. **Project name:** `IstanbulGolgeleri` (Türkçe karakter olmadan)
3. **Location:** `~/Projeler/Hasan/taktik-oyun`
4. *Create project*. Unity ilk açılışta birkaç dakika derleme yapar.
5. Unity açılınca kapat. GitHub Desktop'ta değişiklikleri göreceksin. Özet kısmına "Unity projesi oluşturuldu" yaz → **Commit** → **Push origin**.

✅ Bu adımdan sonra projeyi ben de görebilirim ve buradan üzerinde çalışmaya başlarım.

---

## ADIM 5: Claude Code'u Mac'te çalıştır (≈5 dk)
İki yol var, birini seç:
- **A) Claude masaüstü uygulaması (önerim):** Uygulamada **Claude Code** bölümünü aç, yerel klasör olarak `~/Projeler/Hasan`'ı seç.
- **B) Terminal:**
```bash
npm install -g @anthropic-ai/claude-code
```
```bash
cd ~/Projeler/Hasan && claude
```
Repodaki 36 skill bu oturumda otomatik yüklenir.

---

## ADIM 6: Unity MCP (≈5 dk)
1. Unity'de `IstanbulGolgeleri` projesini aç.
2. *Window → Package Manager → **+** → Add package from git URL* → şunu yapıştır:
```
https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#v10.3.0
```
3. Kurulunca menüden: ***Window → MCP for Unity → Configure All Detected Clients***
4. Claude Code'u kapatıp yeniden aç.

✅ Test: Claude Code'a yaz → *"Unity'de orijine bir küp ekle ve Rigidbody ver."* Küp Unity sahnesinde görünmeli.

---

## ADIM 7: Blender + Blender MCP (≈10 dk)
1. **Blender**'ı indir ve kur: https://www.blender.org/download (5.x)
2. Kurulum betiğini incelendi: `uv` yoksa resmî kaynağından kurar, sonra `mcp-for-blender setup` çalıştırır, Blender eklentisini ve Claude bağlantısını ayarlar. Önce **deneme modunda** çalıştır. Bu mod hiçbir şeyi değiştirmez, sadece ne yapacağını gösterir:
```bash
curl -LsSf https://www.mcp-for-blender.com/install.sh | sh -s -- --dry-run
```
3. Çıktı uygunsa gerçek kurulumu yap:
```bash
curl -LsSf https://www.mcp-for-blender.com/install.sh | sh
```
4. Blender'ı aç, eklentinin etkin olduğunu kontrol et (*Edit → Preferences → Add-ons → "MCP"*). Claude Code'u yeniden başlat.

✅ Test: *"Blender'da 2 metre yüksekliğinde bir duvar parçası oluştur."*

---

## ADIM 8: Son kontrol
Claude Code içinde şunu yaz:
```
/mcp
```
**Unity** ve **Blender** sunucularının ikisi de "connected" görünmeli. Ekran görüntüsünü bana gönder.

---

## (Opsiyonel) Bu bulut oturumunun Mac'ine erişmesi
Şu an Remote Control listende Mac'inde **"porje 1"** adlı bir klasör var, ama Mac bu klasörü bulut oturumlarına açmıyor. Olası nedenleri:
- Klasör gizli bir dizinde ya da `~/Library` içinde
- Claude uygulaması güncel değil

Denemek istersen:
1. Claude masaüstü uygulamasını güncelle.
2. *Settings → Claude Code → Remote Control* bölümüne `~/Projeler/Hasan` klasörünü ekle.

Bu her zaman işe yaramayabilir. Asıl yolumuz Adım 5'teki Mac üzerinde çalışan oturum.

---

## Güvenlik notları
- Paketlerin sürümleri sabitlendi (Unity MCP v10.3.0)
- MCP'ler sadece bu projede kullanılacak. Satın alma, yayınlama ve hesap işlemleri MCP üzerinden yapılmaz.
- Blender MCP, Blender Vakfı'nın değil, üçüncü parti bir proje. Sadece resmî sitesinden kurulur.
