cd /home/user/Hasan/bodycam
S=/tmp/claude-0/-home-user-Hasan/57397860-458e-5bcc-8acd-174b221836c9/scratchpad; O=Assets/Fab/Vanta/karakter/kadro; B=Araclar/vanta_karakter
goz() {  # ad [ayri]
  if [ "$2" = ayri ]; then timeout 600 blender -b --factory-startup -P $B/goz_duzelt.py -- $O/$1.blend 2>&1 | grep -E "@@GOZ|Traceback" | cut -c1-120; return; fi
  timeout 600 blender -b --factory-startup -P $B/goz_bul.py -- render $O/$1.blend $S/gozler/$1.png >/dev/null 2>&1
  python3 $B/goz_isaret.py $S/gozler/$1.png $S/mp/face_landmarker.task 2>&1 | tail -1 | cut -c1-40
  timeout 600 blender -b --factory-startup -P $B/goz_bul.py -- uygula $O/$1.blend $S/gozler/$1.png.json 2>&1 | grep -E "@@GOZ|Traceback" | cut -c1-120
}
while read ad kafa govde boy ayri; do
  case $ad in \#*) continue;; esac
  [ -n "$KUR_SADECE" ] && ! echo ",$KUR_SADECE," | grep -q ",$ad," && continue
  unset KAFA_ALT KAFA_KOYU KAFA_DOYGUN KAFA_BOYUN_R KAFA_BOYUN_TAM KAFA_ENSE KAFA_BOYUN_DOLGU SWAT_KES KAFA_KOYU_ARKA KAFA_YESIL KAFA_ENSE_KES KAFA_DOLGU_UST
  case $ad in   # karaktere özel boyun/yaka temizliği (büstlerden kalan giysi)
    voss)   export KAFA_DOYGUN=0.72 KAFA_BOYUN_R=0.078 KAFA_BOYUN_TAM=1 KAFA_KOYU=0.12 KAFA_KOYU_ARKA=0.06 KAFA_ENSE=0.03 KAFA_BOYUN_DOLGU=0.05;;
    kenan)  export KAFA_BOYUN_R=0.07 KAFA_BOYUN_TAM=1 KAFA_ENSE=0.03;;
    tomasz) export KAFA_BOYUN_R=0.07 KAFA_BOYUN_TAM=1 KAFA_ENSE=0.11 SWAT_KES=0.9;;   # kapüşon taramaya kaynak: önden temiz, ensede kalıntı var (temiz kafa modeliyle değiştirilmeli)
    selin)  export KAFA_BOYUN_R=0.062 KAFA_BOYUN_TAM=1;;
    nadia)  export KAFA_BOYUN_R=0.068;;
    mara)   export KAFA_BOYUN_R=0.064 KAFA_KOYU=0.12;;
    dusty|marcus) export KAFA_BOYUN_R=0.07 KAFA_BOYUN_TAM=1;;
  esac
  bash /home/user/Hasan/bodycam/Araclar/vanta_karakter/nakil_kur.sh $ad $kafa $govde $boy 2>&1 | grep -v "^bulundu"; goz $ad $ayri
done <<LISTE
dusty joe swat 1.80 ayri
marcus karma swat 1.78 ayri
tomasz tomasz swat 1.85
leo leo swat 1.76
kenan kenan rb:Business_Male_02 1.80
selin nadia rb:Business_Female_02 1.70
nadia selin_B rb:Business_Female_02 1.68
mara mara rb:Female_Adult_04 1.70
voss voss_D rb:Business_Male_02 1.82
ozan voss_C Assets/Fab/Vanta/karakter/ozan/scene.gltf 1.74
LISTE
rm -f $O/*.blend1; echo HEPSI_BITTI
