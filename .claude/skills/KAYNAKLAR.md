# Proje Skill'leri — Kaynaklar

Bu klasördeki skill'ler bu repoda açılan her Claude Code oturumunda otomatik yüklenir.
Hepsi kopyalanmadan önce incelendi: zararlı komut, dış sunucuya veri gönderen kod ya da talimat yok. Betikler yalnızca yereldeki Unity veya Blender üzerinde çalışır.

| Kaynak | Sürüm (commit) | Lisans | Alınan skill'ler |
|---|---|---|---|
| [gamedev-skills/awesome-gamedev-agent-skills](https://github.com/gamedev-skills/awesome-gamedev-agent-skills) | `c6ca6c4` | Apache-2.0 | **Unity:** unity-animation, unity-build-pipeline, unity-build-size, unity-csharp-scripting, unity-input-system, unity-navmesh, unity-physics, unity-scriptableobjects · **Disiplinler:** ai-behavior-trees-utility-ai, game-ai, camera-systems, dialogue-systems, game-feel, game-ui-ux, level-design, save-systems, performance-optimization, shader-programming, audio-design, create-game-assets · **İş akışı:** game-docs, prototype-fast, steam-publish |
| [EL4CTEO/blender-skills](https://github.com/EL4CTEO/blender-skills) | `ab601e2` | MIT | blender-core, blender-environment-kits, blender-export-pipelines, blender-character-rigging, blender-animation, blender-retopology-uv, blender-stylized-npr, blender-game-optimization, blender-asset-qa, blender-texture-baking, blender-hardsurface-modeling, blender-texturing |
| [majidmanzarpour/blender-game-skills](https://github.com/majidmanzarpour/blender-game-skills) | `f0ef293` | MIT | blender-image-to-3d |

Lisans metinleri `_lisanslar/` klasöründe.

**Alınmayanlar ve nedeni:** Godot, Unreal, web motorları, 2D/tilemap ve tür paketleri (oyunumuza uymuyor) · yönlendirici (router), çünkü alt küme ile yol tanımları çalışmıyor · Blender'ın saç, kumaş, simülasyon ve render skill'leri (şimdilik gerekmiyor).

**Güncelleme:** Kaynak repo yeni sürüm çıkardığında, ilgili klasör yeniden incelenip değiştirilir ve bu tablodaki commit güncellenir.

**Kendi skill'lerimiz** (karakter sesleri, diyalog kuralları, kod standartları, seviye tasarım şablonu) ayrıca bu klasöre eklenecek.

**Eklenenler (oyun testi sonrası, `npx skills`):** find-skills (vercel-labs/skills) · fps-shooter, physics-tuning (gamedev-skills/awesome-gamedev-agent-skills; klasik FPS'e dönüldüğü için tür paketi artık uygun) · scenario-unity-performance, scenario-unity-rendering-lighting (scenario-labs/skills). Konum: `.agents/skills/` (Claude Code için `.claude/skills/` altına bağlantı). İncelendi: betikler yalnız yerel Unity/oyun derlemesini çalıştırır, dış sunucuya veri göndermez.
