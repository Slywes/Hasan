#!/usr/bin/env bash
# Ekran kartı olmayan Linux bulut makinesinde Unity'yi HDRP + Vulkan (lavapipe) ile çalıştırır.
# Kullanım: Araclar/unity_calistir.sh Sinif.Metot [ek Unity argümanları]
# Gerekenler: Unity 6000.3.29f1, /opt/lavapipe (Mesa yazılımsal Vulkan), xvfb-run, gcc, Vulkan başlıkları (ilk çalıştırmada indirilir).
set -euo pipefail
KOK="$(cd "$(dirname "$0")/.." && pwd)"
UNITY=${UNITY:-/root/Unity/Hub/Editor/6000.3.29f1/Editor/Unity}
KATMAN="${TMPDIR:-/tmp}/vk_igpu_katman"
mkdir -p "$KATMAN/inc/vulkan" "$KATMAN/inc/vk_video"
if [ ! -f "$KATMAN/libVkLayer_igpu.so" ]; then
  B=https://raw.githubusercontent.com/KhronosGroup/Vulkan-Headers/v1.3.275/include
  for f in vulkan/vulkan.h vulkan/vulkan_core.h vulkan/vk_platform.h vulkan/vk_layer.h; do
    [ -f "$KATMAN/inc/$f" ] || curl -sSf -o "$KATMAN/inc/$f" "$B/$f"; done
  for f in vulkan_video_codec_h264std.h vulkan_video_codec_h264std_decode.h vulkan_video_codec_h264std_encode.h \
           vulkan_video_codec_h265std.h vulkan_video_codec_h265std_decode.h vulkan_video_codec_h265std_encode.h vulkan_video_codecs_common.h; do
    [ -f "$KATMAN/inc/vk_video/$f" ] || curl -sSf -o "$KATMAN/inc/vk_video/$f" "$B/vk_video/$f"; done
  gcc -shared -fPIC -O2 -fvisibility=hidden -I "$KATMAN/inc" -o "$KATMAN/libVkLayer_igpu.so" "$KOK/Araclar/vk_igpu/igpu_layer.c"
fi
cat > "$KATMAN/VkLayer_igpu.json" <<J
{ "file_format_version": "1.1.2", "layer": { "name": "VK_LAYER_CLAUDE_igpu", "type": "GLOBAL",
  "library_path": "$KATMAN/libVkLayer_igpu.so", "api_version": "1.3.275", "implementation_version": "1",
  "description": "lavapipe'i tumlesik GPU olarak bildirir",
  "functions": { "vkNegotiateLoaderLayerInterfaceVersion": "vkNegotiateLoaderLayerInterfaceVersion" } } }
J
export VK_ICD_FILENAMES=/opt/lavapipe/lvp_icd.json GALLIVM_PERF=no_aos_sampling LP_PERF=no_rast_linear
export VK_LAYER_PATH="$KATMAN" VK_INSTANCE_LAYERS=VK_LAYER_CLAUDE_igpu VK_LOADER_LAYERS_ENABLE=VK_LAYER_CLAUDE_igpu
# lavapipe her doku/arabellek için ayrı mmap açıyor; 65530 sınırı büyük sahnelerde aşılıyor
[ "$(cat /proc/sys/vm/max_map_count)" -lt 1000000 ] && sysctl -qw vm.max_map_count=1048576 2>/dev/null
METOT="$1"; shift
# aynı projede tek Unity: alt ajanlar ve testler sırayla çalışır
exec 9>"${TMPDIR:-/tmp}/unity_proje.kilit"; flock 9
LOG="${UNITY_LOG:-$KOK/Logs/son_calisma.log}"
CIK="-quit"; [ -n "${KALSIN:-}" ] && CIK=""
xvfb-run -a -s "-screen 0 1920x1080x24" "$UNITY" -batchmode $CIK -projectPath "$KOK" -executeMethod "$METOT" -force-vulkan -logFile "$LOG" "$@" 9>&-   # kilit dosyası Unity/Xvfb'ye geçmesin (yetim Xvfb kilidi tutup herkesi bekletiyordu)
grep -E "error CS|Exception|HATA|TAMAM|GORUNTU" "$LOG" | grep -v "Start importing" | tail -20 || true
