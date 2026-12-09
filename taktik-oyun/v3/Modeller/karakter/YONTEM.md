# Gerçekçi insan modelleme yöntemi

Kaynak: Kent Trammell (CG Cookie), "Making a Photorealistic 3D Portrait FROM SCRATCH". Video 97 kare (5 sn arayla) incelendi ve konuşma metni okundu. Ek kaynak: Anand PG, "Sculpting a portrait in Blender".
Her adımın yanında, bu adımın bizde (Blender'ı Python ile sürerek) nasıl yapılacağı yazılı.

| Zaman | Videoda | Bizde |
|---|---|---|
| 1:15–1:55 | **Loomis kafası:** küre ve iki yan kesik. Saç çizgisi, kaş, burun altı ve çene, yüzü üç eşit bantta böler. Yüz düzlemleri "Oscar heykeli" gibi köşeli bloklarla kurulur. | MPFB tabanı doğru orantıları verir. Bantları ölçerek doğrularım: saç–kaş = kaş–burun = burun–çene. |
| 2:00–2:40 | **Organlar tek tek, fotoğrafa bakarak:** dudak (üst dudak "M"si, alt dudağın iki yastığı), burun kanadı ve deliği, göz kapağı (içinde göz küresi olarak), kulak (helix, antihelix, tragus), ağız köşesindeki kıvrım (labiomarginal sulcus). | MPFB hedefleri, ardından bölgesel `push` (vertex group maskeli, normal yönünde itme, yumuşak düşüş). Her organın yakın çekimini ayrı ayrı alırım. |
| 2:45–3:25 | **Gözenek ve kırışık damgası:** model on milyonlarca poligona bölünür. Alfa fırçalarıyla gözenek dokusu (yanak, burun, alın), dudak çizgileri, boyun çizgileri, göz altı kırışıkları basılır. Hep gerçek fotoğrafla yan yana çalışılır. | Multires/Subdivision 4–5 (yaklaşık 3–13 milyon) ve Displace. Gözenek: Voronoi (F1, smooth) + Noise. Kırışık: bölge maskeli yönlü dalga (alın yatay, kaz ayağı yelpaze, dudak dikey, boyun yatay halka). Yoğunluk bölgeye göre değişir: burunda büyük ve sık, alında orta, göz kapağında ince. |
| 3:00 | **Temiz quad topoloji** (retopo): göz ve ağız çevresinde halka akışı. | MPFB tabanı zaten temiz quad ve halka akışlı. Oyun için alçak model ondan; yüksek detay normal map'e pişirilir. |
| 3:45–3:55 | **Aksesuar** (gözlük) alçak poligondan modellenip subdivision ile pürüzsüzleşir. | Aynı yöntem (`blender-hardsurface-modeling`). |
| 4:00–4:10 | **Kıyafet, dikiş kalıbıyla:** düz kumaş parçaları (ön, arka, kollar) gövdenin etrafına dizilir, dikilir, kumaş simülasyonu vücuda oturtur. Kapüşonlu üst böyle yapılmış. | Blender cloth sim + sewing springs (dikiş kenarları), gövde çarpıştırıcı. Mont, gömlek ve kot için kalıp parçalarını kodla çizerim. |
| 4:15–4:25 | Yüksek detaylı kil sonuç: kafa, gözlük, kapüşon. | Her aşama sonunda kil render. |
| 4:30 | **Renk tabanı elle boyanır:** cildin bölgesel renkleri. Alın sarımsı, yanak, burun ve kulak kırmızımsı, çene ve sakal bölgesi mavimsi-gri, göz çevresi mor-kahve. | UV üzerinde bölge maskeleri (MPFB vertex group'ları) ve yumuşak geçişli renk katmanları, 4K dokuya pişirilir. |
| 4:35–4:55 | **Yardımcı pişirmeler** (utility bake): AO (oyuklar), gözenek/eğrilik haritası. Renk tabanıyla çarpılır, oyuklar koyulaşır. | `bake_maps.py`: normal, AO, curvature. AO × renk (0,2), gözenek × renk (0,3). |
| 5:00–5:25 | **Cilt shader'ı:** malzeme özellikleri ve renk birlikte çalışmalı. Ton sürekli denenir, kırmızıya kaydırılır. Ten SSS ile ışığı yutar. | Principled BSDF: Subsurface Weight 1, Random Walk, yarıçap (1,0, 0,35, 0,15) × 1 cm, anizotropi 0,8. Pürüzlülük haritası (burun ve alın yağlı = parlak, yanak mat). Specular 0,5, Coat 0,1 (ıslaklık). |
| 5:30 | **Göz:** iris yordamsal dokusu (merkezden ışınsal lifler, koyu limbal halka), saydam kornea kabuğu, sklerada damar ve kırmızı köşeler. | Ayrı nesneler: sklera + iris (içbükey), kornea (cam, IOR 1,376, şişkin). |
| 5:35 | **Kumaş:** yordamsal örgü node grubu (Ölçek, Yatay sıkıştırma, İplik renk rastgeleliği, İplik kalınlığı). | Aynı node grubunu kurarım (dalga × dalga, iplik renk gürültüsü), normal + pürüzlülük. |
| 5:45–6:10 | **Saç** (particle/curves): az sayıda ebeveyn tel binlerce çocuk teli yönetir. Saç derisi, kaş, kirpik ve sakal ayrı sistemler. Principled Hair BSDF: melanin, kızıllık, pürüzlülük, kat. | Blender 5 Curves (hair) + Geometry Nodes "Interpolate Hair Curves". Kaş ve kirpik yönleri bölgeye göre. Sakal: kısa, kalın, dağınık. |
| 6:25 | Kumaşa saçla **tüy (fuzz)** eklenir. | Kıyafet yüzeyine çok kısa, seyrek saç eğrileri. |
| 6:45–6:55 | **Işık:** Loop, Butterfly, Rembrandt ve Split portre ışığı. Poly Haven stüdyo HDRI'ları. | Tek ana area light (Rembrandt: 45° yan, 45° yukarı) + zayıf dolgu + arka kenar ışığı, koyu fon. |
| 7:10–7:30 | **Son render:** koyu fon, kenar ışığı, makro alan derinliği (DOF). Her animasyonlu sekansın renderı 12 saatten fazla sürmüş. | Cycles CPU, gürültü giderici. Yakın çekimde DOF f/2,8. |

## Kurallar (iki videonun ortak dersi)
1. **Önce oran, sonra detay.** Oranı yanlış bir yüze gözenek eklemek boşa emek.
2. **Organları tek tek** bitir. Yüzün tamamına aynı anda bakmak bunaltır.
3. **Hep referansla** çalış. Anatomi kitabı ya da yaş grubuna uygun fotoğraf kullan.
4. **Doğru ışıkta sık sık bak.** Kusurlar ancak yan ışıkta görünür (gözün derinliği, yanağın dolgunluğu).
5. **Simetriyi boz.** Kusursuz simetrik yüz yapay durur.
6. **Malzeme ile renk birlikte çalışır.** SSS, pürüzlülük ve renk ayrı ayrı doğru olsa bile birlikte ayarlanmalı.
7. **Yan işler (göz, kıyafet, aksesuar) de yüz kadar özen ister.**
