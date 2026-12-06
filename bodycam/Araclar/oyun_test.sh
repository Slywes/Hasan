#!/usr/bin/env bash
# Linux derlemesini ekran kartısız makinede (lavapipe + xvfb) otomatik test modunda çalıştırır.
# Kullanım: Araclar/oyun_test.sh [taraf] [sure_sn] [klasor]
set -uo pipefail
KOK="$(cd "$(dirname "$0")/.." && pwd)"; KATMAN="${TMPDIR:-/tmp}/vk_igpu_katman"
export VK_ICD_FILENAMES=/opt/lavapipe/lvp_icd.json GALLIVM_PERF=no_aos_sampling LP_PERF=no_rast_linear
export VK_LAYER_PATH="$KATMAN" VK_INSTANCE_LAYERS=VK_LAYER_CLAUDE_igpu VK_LOADER_LAYERS_ENABLE=VK_LAYER_CLAUDE_igpu
[ "$(cat /proc/sys/vm/max_map_count)" -lt 1000000 ] && sysctl -qw vm.max_map_count=1048576 2>/dev/null
TARAF=${1:-0}; SURE=${2:-90}; KL=${3:-$KOK/Logs/ototest}
rm -rf "$KL"; mkdir -p "$KL"
xvfb-run -a -s "-screen 0 960x540x24" "$KOK/Build/Linux/SahaKaydi.x86_64" -force-vulkan -screen-width 960 -screen-height 540 -screen-fullscreen 0 \
  -logFile "$KL/oyuncu.log" -ototest "$TARAF" "$SURE" "$KL"
grep -E "OTOTEST|Exception|HATA" "$KL/oyuncu.log" | head -60
