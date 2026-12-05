# kullanım: nk <ad> <kafa_klasoru> <govde: swat|rb:X> <boy>   (env KAFA_CARP/KAFA_DZ/KAFA_DY)
cd /home/user/Hasan/bodycam
K=Assets/Fab/Vanta/karakter; O=$K/kadro; S=/tmp/claude-0/-home-user-Hasan/57397860-458e-5bcc-8acd-174b221836c9/scratchpad; N=$S/nakil; B=Araclar/vanta_karakter
gk=$(echo $3 | tr ':/.' '___')
nk() {
  [ -f $N/g_${gk}_$4.blend ] || { timeout 600 blender -b --factory-startup -P $B/hazirla.py -- govde $3 $4 $N/g_${gk}_$4.blend 2>&1 | grep -E "Traceback|Error:"; python3 $B/yuz_isaret.py $N/g_${gk}_$4_yuz.png $S/mp/face_landmarker.task 2>&1 | tail -1 | cut -c1-60; }
  timeout 600 blender -b --factory-startup -P $B/hazirla.py -- kafa $K/$2/scene.gltf $4 $N/k_$1.blend 2>&1 | grep -E "Traceback|Error:"
  python3 $B/yuz_isaret.py $N/k_$1_yuz.png $S/mp/face_landmarker.task 2>&1 | tail -1 | cut -c1-60
  timeout 600 blender -b --factory-startup -P $B/birlestir.py -- $N/g_${gk}_$4.blend $N/k_$1.blend $O/$1.blend 2>&1 | grep -E "@@|Traceback|Error" | sed "s|^|$1 |"
}
nk "$@"
