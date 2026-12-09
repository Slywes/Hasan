# Silah çizimleri (HUD silah kartı)

Oyundaki gerçek silah modellerinden üretilen tatlı, cel-boyalı çizimler → `Assets/Vanta/Arayuz/Silahlar/*.png`.

Her silah 3 Blender geçişiyle çizilir, `son4.py` birleştirir:
1. çizgi  : `blender -b -P ciz.py -- <model> c_ad.png 2.0 <yon> <donus>`  (Freestyle, temiz çizgi)
2. ton    : `... t_ad.png 2.0 <yon> <donus> ton 0.006`  (bevel + AO ile 4 kademeli ışık)
3. renk   : `... r_ad.png 2.0 <yon> <donus> renk <doku_klasoru> "<kurallar>" [varsayilan_doku]`
   Model gevşek parçalara bölünür, her parça tek palet rengi alır (palet: `palet.py`).
   Kural: `Malzeme=sabit` | `Malzeme=lum:polimer,metal,celik` (parlaklık kümesi) | `Malzeme=renk:kirmizi,pirinc`
4. `python3 son4.py c_ad.png t_ad.png r_ad.png ad.png` → serin gölge / sıcak ışık, yerel renkli çizgi, koyu dış hat, arkada yumuşak parlama.

| silah | yön | dönüş | kurallar |
|---|---|---|---|
| tufek (ACR) | 1,1 | 0 | `Rifle=lum:polimer,metal,celik\|Pmag=kum\|Scope=lum:polimer,celik\|Silencer=metal\|Foregrip=polimer` |
| ak | 1,1 | 0 | `*=lum:polimer,metal,celik` |
| pompali | -1,-1 | -4 | `TTI_Benelli_M4=lum:polimer,metal,celik\|12gauge=renk:kirmizi,pirinc\|matchsaverz=metal` |
| tabanca | -1,-1 | -18 | `*=lum:polimer,metal,celik` (+ silah_renk.jpg) |
| bicak | 1,1 | 0 | `*=lum:polimer,celik` (+ T_ViperFANG_2k_BaseColor.png) |
