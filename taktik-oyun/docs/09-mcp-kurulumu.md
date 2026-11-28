# MCP Sunucuları — Mac Kurulum Planı

MCP sunucuları Claude'a Unity ve Blender'ı doğrudan kullanma yetkisi verir. **Senin Mac'inde çalışırlar.** Bu bulut oturumu Mac'ine erişemez. Kurulumu Mac kurulum gününde birlikte yapacağız.

## Ön koşullar
- Unity Hub + Unity 6 LTS
- Blender 5.x
- Node.js 18+ (`brew install node`) ve `uv` (Python paket aracı)
- Claude Code (Mac'te terminal veya Claude masaüstü uygulaması)

## 1. Unity MCP
**Seçenek A (varsayılan): CoplayDev/unity-mcp.** En yaygın kullanılan Unity köprüsü.
1. Unity'de projeyi aç → *Window → Package Manager → + → Add package from git URL*
2. Şunu yapıştır: `https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#main`
3. Unity'de MCP penceresinden Claude Code'u bağla (kurulum günü adım adım birlikte bakacağız)

**Seçenek B: IvanMurzak/Unity-MCP.** Testleri çalıştırma ve ekran görüntüsü alma desteği var. A yetersiz kalırsa geçeriz.

## 2. Blender MCP: mcp-for-blender
- Resmî kurulum `curl … | sh` ile yapılıyor. **Betiği önce birlikte okuyacağız, sonra çalıştıracağız.**
- Bu, Blender'ın kendi projesi değil, üçüncü parti bir proje. Sadece resmî sitesinden kurulacak.

## 3. Doğrulama
- Claude Code içinde `/mcp` komutuyla iki sunucunun da bağlı olduğunu kontrol et
- Test: "Unity'de boş bir sahneye bir küp ekle", "Blender'da bir duvar parçası oluştur"

## Güvenlik kuralları
- Her paketi kurmadan önce kaynağını ve sürümünü kontrol ederiz
- MCP'ler sadece bu oyun projesinin klasöründe çalışır
- Satın alma, yayınlama ve hesap işlemleri MCP üzerinden yapılmaz
