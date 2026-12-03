Shader "Hidden/Bodycam/Sikistirma"
{
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11 vulkan metal glcore playstation xboxseries switch
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/PostProcessing/Shaders/RTUpscale.hlsl"

    struct Attributes { uint vertexID : SV_VertexID; UNITY_VERTEX_INPUT_INSTANCE_ID };
    struct Varyings { float4 positionCS : SV_POSITION; float2 texcoord : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

    Varyings Vert(Attributes input)
    {
        Varyings o; UNITY_SETUP_INSTANCE_ID(input); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        o.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
        o.texcoord = GetFullScreenTriangleTexCoord(input.vertexID);
        return o;
    }

    TEXTURE2D_X(_MainTex);
    TEXTURE2D(_BodycamDamga);
    float4 _BodycamDamgaBoyut;   // genişlik, yükseklik (doku pikseli), kenar boşluğu (ekran pikseli), ölçek
    float _Yogunluk, _Blok, _Keskin, _Parazit, _Renk, _Kararma, _Gece, _GeceFosfor;

    // ---- gece görüşü (NVG) ----
    TEXTURE2D(_LumDoku);         // 64x36: r ortalama parlaklık, g kazançla aşırı parlak pay, b en parlak
    TEXTURE2D(_ParlakDoku);      // 96x54: kazançla doyan parlak noktalar (hale kaynağı)
    TEXTURE2D(_HaloDoku);        // 96x54: r parlak noktaların disk evrişimi (hale), g yatay anamorfik parlama çizgisi
    TEXTURE2D(_KazancDoku);      // 1x1: r kazanç, g beyazlama, b sahne ortalaması, a perdeleme parlaması
    TEXTURE2D(_OncekiKazanc);    // 1x1: önceki karenin kazancı (geri besleme)
    TEXTURE2D(_GecmisDoku);      // düşük çözünürlüklü önceki kare (çok hafif fosfor kalıcılığı)
    TEXTURE2D_X(_SonKare);       // bu karenin çıktısı (geçmişe yazılır)
    float _GeceGriBeyaz, _GeceSis;   // açılış gri-beyaz beyazlaması (#d5e0de); toz/duman/sis yoğunluğu
    float _GeceTup, _GeceIsinma, _GeceBeyazlat, _GeceKalicilik, _GeceHedef, _GeceKazancMin, _GeceKazancMax, _GeceSifirla, _GeceDt, _GeceGren;
    TEXTURE2D(_GeceArayuz);      // gece görüşü göstergesi (kazanç ölçeği + pil), GeceArayuz.cs çizer
    float4 _GeceArayuzBoyut;     // doku genişlik/yükseklik (doku pikseli), sol ve üst kenar (ekran payı)
    float4 _GeceKayma;           // xy: tüp maskesinin kayması (ekran yüksekliği biriminde; baş hareketi gecikmesi + yürüyüş)

    // OSD damgası: sağ üst köşe; beyaz yazı + koyu gölge (2 px). opak: gece görüşünde soluk
    float3 Damga(float3 c, float2 uv, float opak)
    {
        if (_BodycamDamgaBoyut.x <= 0) return c;
        float olc = _BodycamDamgaBoyut.w * (_ScreenSize.y / 1080.0);
        float2 boyut = _BodycamDamgaBoyut.xy * olc;
        float2 p = uv * _ScreenSize.xy;
        float2 sol_alt = float2(_ScreenSize.x - _BodycamDamgaBoyut.z - boyut.x, _ScreenSize.y - _BodycamDamgaBoyut.z - boyut.y);
        float2 t = (p - sol_alt) / boyut;
        float2 ts = (p + float2(-2, 2) * olc / 2 - sol_alt) / boyut;
        float a = 0, g = 0;
        if (all(t >= 0) && all(t <= 1)) a = SAMPLE_TEXTURE2D(_BodycamDamga, s_point_clamp_sampler, t).r;
        if (all(ts >= 0) && all(ts <= 1)) g = SAMPLE_TEXTURE2D(_BodycamDamga, s_point_clamp_sampler, ts).r;
        c = lerp(c, c * 0.25, g * 0.8 * opak);
        return lerp(c, float3(0.93, 0.93, 0.90), a * 0.88 * opak);
    }

    // ---- bodycam balıkgözü: merkez düz kalır, kenarlar sıkışır; köşe köşeye sabit (leke yok) ----
    float _BodycamLens;          // bükülme gücü (0 düz, ~0.8 bodycam)
    float2 Lens(float2 uv, float olcek)
    {
        float asp = _ScreenSize.x / _ScreenSize.y;
        float2 p = (uv - 0.5) * float2(asp, 1.0);
        float rmax2 = dot(float2(asp, 1.0) * 0.5, float2(asp, 1.0) * 0.5);
        float k = _BodycamLens;
        float r2 = dot(p, p);
        p *= (1.0 + k * r2 * olcek) / (1.0 + k * rmax2 * olcek);
        return p / float2(asp, 1.0) + 0.5;
    }
    float3 HamOrnek(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_MainTex, s_linear_clamp_sampler, ClampAndScaleUVForBilinearPostProcessTexture(saturate(uv)), 0).rgb; }
    float3 Ornek(float2 uv)
    {
        if (_BodycamLens <= 0.0001) return HamOrnek(uv);
        // kenarlarda hafif renk sapması: kırmızı ve mavi kanal biraz farklı bükülür
        return float3(HamOrnek(Lens(uv, 1.0)).r, HamOrnek(Lens(uv, 0.985)).g, HamOrnek(Lens(uv, 0.97)).b);
    }
    float Hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
    // sin'siz karma (büyük koordinatta desen vermez)
    float Karma(float2 p) { float3 p3 = frac(float3(p.xyx) * 0.1031); p3 += dot(p3, p3.yzx + 33.33); return frac((p3.x + p3.y) * p3.z); }

    // mikrokanal plakasının altıgen petek dokusu: hücre merkezinden kenara 0..0.5
    float Petek(float2 p)
    {
        const float2 r = float2(1.0, 1.7320508);
        float2 a = fmod(p, r) - r * 0.5;
        float2 b = fmod(p + r * 0.5, r) - r * 0.5;
        float2 g = dot(a, a) < dot(b, b) ? a : b;
        float2 q = abs(g);
        return max(dot(q, float2(0.5, 0.8660254)), q.x);
    }

    // tüp geometrisi (p: y -0.5..0.5, x en-boy oranlı). Dönüş: normalize yarıçap (1 = tüp kenarı); q: en yakın tüp merkezine göre konum
    // _GeceTup: 2 tam ekran (MW tarzı, varsayılan: yalnız hafif yuvarlak vinyet), 1 çift tüp (RoN tarzı, %75 örtüşme), 0 tek tüp (sağ göz)
    float TupYaricap(float2 p, out float2 q)
    {
        const float R = 0.46, AYRIK = 0.115;                               // dikey çap ekranın %92'si; merkezler arası çapın %25'i
        if (_GeceTup > 1.5) { q = p * 0.0; float2 n = p / float2(_ScreenSize.x / _ScreenSize.y, 1.0); return length(n) * 1.414; }   // köşe = 1
        if (_GeceTup < 0.5) { q = p - float2(0.16, 0); return length(q) / R; }
        float2 qa = p - float2(-AYRIK, 0), qb = p - float2(AYRIK, 0);
        float ra = length(qa), rb = length(qb);
        q = lerp(qa, qb, smoothstep(-0.05, 0.05, p.x));                      // ortada dikişsiz geçiş
        return min(ra, rb) / R;
    }

    // fosfor gradyanı (sRGB). Turkuaz (varsayılan, referans videodan): #000101 → #000e08 → #00291f → #00473d → #008b95 → #3cbcc0 (yeşile çalan, koyu)
    float3 Merdiven(float v, float3 a, float3 b, float3 c, float3 d, float3 e, float3 f)
    {
        if (v < 0.15) return lerp(a, b, v / 0.15);
        if (v < 0.38) return lerp(b, c, (v - 0.15) / 0.23);
        if (v < 0.62) return lerp(c, d, (v - 0.38) / 0.24);
        if (v < 0.88) return lerp(d, e, (v - 0.62) / 0.26);
        return lerp(e, f, (v - 0.88) / 0.12);
    }
    float3 Fosfor(float v)
    {
        float3 c;
        if (_GeceFosfor < 0.5) c = Merdiven(v, float3(0.0, 0.004, 0.004), float3(0.0, 0.055, 0.031), float3(0.0, 0.161, 0.122), float3(0.0, 0.278, 0.239), float3(0.0, 0.545, 0.584), float3(0.235, 0.737, 0.753));
        else
        {   // yeşil (P43 benzeri) / beyaz (P45 benzeri): 3 nokta
            float w = saturate(_GeceFosfor - 1.0);
            float3 golge = lerp(float3(0.008, 0.039, 0.012), float3(0.020, 0.031, 0.047), w);
            float3 orta  = lerp(float3(0.243, 0.604, 0.282), float3(0.486, 0.549, 0.596), w);
            float3 acik  = lerp(float3(0.824, 1.000, 0.769), float3(0.933, 0.961, 1.000), w);
            c = v < 0.45 ? lerp(golge, orta, v / 0.45) : lerp(orta, acik, (v - 0.45) / 0.55);
        }
        return SRGBToLinear(c);
    }

    // gece görüş gözlüğü: tüp içinde ışık yükseltme + fosfor; dışarısı siyah (tek tüpte sol göz çıplak, soluk)
    float3 GeceGorus(float2 uv, float3 cCiplak)
    {
        float asp = _ScreenSize.x / _ScreenSize.y;
        float2 p = (uv - 0.5) * float2(asp, 1.0);
        float inis = _Gece;
        // takma dizisi (inis 0..1 = 0..0,6 sn): 0,1–0,4 sn tüp gölgesi kadrajın üstünden iner; 0,4 sn gözlük tüplerinin kenarı iki halka
        // olarak belirir, görüntü sıcak ve bulanık; 0,6 sn gri-beyaz beyazlama (CPU), ardından kazanç yüksekten hedefe iner
        float yKenar = lerp(1.12, -0.12, smoothstep(0.17, 0.67, inis));
        float3 taban = cCiplak * (1.0 - smoothstep(yKenar - 0.07, yKenar + 0.07, uv.y));
        float gor = saturate((inis - 0.64) / 0.06);
        float3 disari = _GeceTup < 0.5 ? cCiplak * 0.15 : (_GeceTup > 1.5 ? float3(0, 0, 0) : float3(0, 0, 0));
        float3 dis = lerp(taban, disari, gor);
        if (gor <= 0.0) return dis;

        if (inis < 0.999)
        {   // tüpler gözün önüne inerken: görüntü sıcak, aşırı pozlanmış ve bulanık; tüp kenarları altta soluk yeşil yaylar
            float2 qa = p - float2(-0.3, 0.12), qb = p - float2(0.3, 0.12);
            float ra = length(qa) / 0.42, rb = length(qb) / 0.42;
            float2 bo = 9.0 * (_ScreenSize.y / 1080.0) / _ScreenSize.xy;
            float lb0 = Luminance(HamOrnek(uv + bo) + HamOrnek(uv - bo) + HamOrnek(uv + float2(bo.x, -bo.y)) + HamOrnek(uv - float2(bo.x, -bo.y))) * 0.25;
            float kz0 = max(SAMPLE_TEXTURE2D_LOD(_KazancDoku, s_point_clamp_sampler, float2(0.5, 0.5), 0).r, _GeceKazancMin);
            float3 sicak = SRGBToLinear(saturate(float3(1.0, 0.78, 0.52) * (0.32 + 0.68 * (1.0 - exp(-lb0 * kz0 * 3.0)))));
            float halka0 = (exp(-pow((ra - 1.0) / 0.03, 2.0)) + exp(-pow((rb - 1.0) / 0.03, 2.0))) * smoothstep(-0.05, -0.3, p.y);   // yalnız alt yaylar
            return lerp(dis, lerp(sicak, SRGBToLinear(float3(0.35, 0.75, 0.45)), saturate(halka0) * 0.6), gor);
        }
        float2 q; float rn = TupYaricap(p - _GeceKayma.xy, q);
        float kenar = _GeceTup > 1.5 ? 1.0 : smoothstep(1.0, 0.94, rn);       // kenarda %3 yumuşak geçiş
        if (kenar <= 0.0) return dis;

        float olc = _ScreenSize.y / 1080.0;
        float kb = smoothstep(0.85, 1.0, rn);                                   // tüpün son %15'i
        float2 uvT = uv - (q * 0.04 * kb * kb) / float2(asp, 1.0);              // kenarda hafif yastık bozulması
        // ~0.6 px yumuşaklık + hafif keskinleştirme; kenarda +1.5 px bulanıklık (bodycam balıkgözü tüp içinde yok: göz görüntüsü)
        float2 o = lerp(0.75, 2.25, kb) * olc / _ScreenSize.xy;
        float l0 = Luminance(HamOrnek(uvT));
        float lb = Luminance(HamOrnek(uvT + float2(o.x, o.y * 0.5)) + HamOrnek(uvT - float2(o.x, o.y * 0.5)) + HamOrnek(uvT + float2(-o.x * 0.5, o.y)) + HamOrnek(uvT + float2(o.x * 0.5, -o.y))) * 0.25;
        bool tam = _GeceTup > 1.5;                                              // tam ekran: daha keskin, okunaklı
        float ly = lerp(lerp(l0, lb, tam ? 0.4 : 0.55), lb, _GeceSis);              // duman: yumuşar
        float l = max(0.0, ly + (ly - lb) * (tam ? 0.22 : 0.2) * (1.0 - kb));

        // otomatik kazanç (GPU geri beslemesi): v = 1 - e^-(kazanç·L), ekran uzayında
        float4 kz = SAMPLE_TEXTURE2D_LOD(_KazancDoku, s_point_clamp_sampler, float2(0.5, 0.5), 0);
        float kazanc = max(kz.r, _GeceKazancMin) * (1.0 + _GeceIsinma * 3.0) * (1.0 - 0.45 * _GeceSis);   // açılışta yüksekten iner; dumanda düşer
        float kN = saturate((log2(max(kz.r, 1.0)) - log2(_GeceKazancMin)) / max(log2(_GeceKazancMax / _GeceKazancMin), 0.5));   // 0 aydınlık … 1 zifiri
        float v = 1.0 - exp(-pow(l * kazanc, 0.72) * 0.8);                     // yumuşak omuz: parlak leke patlamaz
        // hale: parlak noktaların çevresinde sabit yarıçaplı, belirgin kenarlı disk
        float h = SAMPLE_TEXTURE2D_LOD(_HaloDoku, s_linear_clamp_sampler, uvT, 0).r;
        v = 1.0 - (1.0 - v) * (1.0 - saturate(h));
        // anamorfik parlama: parlak noktalardan yatay camgöbeği çizgi
        float cizgi = SAMPLE_TEXTURE2D_LOD(_HaloDoku, s_linear_clamp_sampler, uvT, 0).g;
        v = 1.0 - (1.0 - v) * (1.0 - saturate(cizgi) * 0.7);
        v = v * (1.0 - 0.3 * _GeceSis) + 0.12 * _GeceSis;                       // duman perdesi
        // perdeleme parlaması (fener, güçlü ışık): kontrast düşer, görüntü yıkanır
        v = v * (1.0 - 0.3 * kz.a) + 0.15 * kz.a;
        // fosfor kalıcılığı: önceki karenin %8'i
        if (_GeceKalicilik > 0.001) v = lerp(v, SAMPLE_TEXTURE2D_LOD(_GecmisDoku, s_linear_clamp_sampler, uv, 0).r, _GeceKalicilik);

        // gren (60 Hz, ~1,15 px): karanlıkta çok, aydınlıkta az; sintilasyon: düşük ışıkta seyrek parlak benekler
        float2 hucre = floor(uv * _ScreenSize.xy / (1.15 * olc));
        float t = floor(_Time.y * 60.0);
        float n1 = Karma(hucre + frac(t * 0.6180339) * 917.0);
        float n2 = Karma(hucre.yx * 1.37 + frac(t * 0.4142135) * 613.0);
        float sigma = lerp(0.01, 0.035, kN) * _GeceGren;                        // düşük gren, temiz görüntü
        v = saturate(v + (n1 - 0.5) * sigma * 3.46 * (0.45 + 0.55 * sqrt(saturate(v))));
        if (n2 > 1.0 - lerp(0.00005, 0.0006, kN) * _GeceGren) v = max(v, 0.45 + 0.4 * n1);

        // petek dokusu (yalnız parlakta, %1.5), tüp içi kararma (%70'ten kenara ×0.55), iç yüzey yansıması
        v *= 1.0 - 0.015 * smoothstep(0.55, 0.8, v) * smoothstep(0.38, 0.5, Petek(uv * _ScreenSize.xy / (6.0 * olc)));
        v *= tam ? (1.0 - smoothstep(0.32, 0.98, rn)) : lerp(1.0, 0.55, smoothstep(0.7, 1.0, rn));   // tam ekran: köşeler siyah
        float halka = tam ? 0.0 : smoothstep(0.93, 0.975, rn) * smoothstep(1.0, 0.975, rn);
        v += halka * 0.06 * (1.0 - exp(-kz.b * kazanc)) * 4.0;
        // beyazlama (ani parlama, flaş, ısınma) ve 0.015 siyah seviyesi gradyanda
        v = lerp(v, 1.0, saturate(kz.g * 1.1 + _GeceBeyazlat) * 0.92);
        float3 nv = lerp(Fosfor(saturate(v)), SRGBToLinear(float3(0.835, 0.878, 0.871)), _GeceGriBeyaz);   // açılış beyazlaması #d5e0de
        return lerp(dis, nv, kenar);
    }

    // gösterge: ince camgöbeği çizgiler + hafif parıltı; yalnız tüp görüntüsü açıkken
    float3 Gosterge(float3 c, float2 uv)
    {
        float gor = saturate(_Gece / 0.1);                                      // ilk andan görünür
        if (_GeceArayuzBoyut.x <= 0 || gor <= 0) return c;
        float olc = 1.95 * _ScreenSize.y / 1080.0;
        float2 p = float2(uv.x * _ScreenSize.x, (1.0 - uv.y) * _ScreenSize.y);
        float2 t = (p - float2(_GeceArayuzBoyut.z * _ScreenSize.x, _GeceArayuzBoyut.w * _ScreenSize.y)) / (olc * _GeceArayuzBoyut.xy);
        if (any(t < -0.02) || any(t > 1.02)) return c;
        float2 tv = float2(t.x, 1.0 - t.y), d = 1.5 / _GeceArayuzBoyut.xy;
        float a = SAMPLE_TEXTURE2D_LOD(_GeceArayuz, s_linear_clamp_sampler, tv, 0).r;
        float pa = (SAMPLE_TEXTURE2D_LOD(_GeceArayuz, s_linear_clamp_sampler, tv + float2(d.x, 0), 0).r + SAMPLE_TEXTURE2D_LOD(_GeceArayuz, s_linear_clamp_sampler, tv - float2(d.x, 0), 0).r
                  + SAMPLE_TEXTURE2D_LOD(_GeceArayuz, s_linear_clamp_sampler, tv + float2(0, d.y), 0).r + SAMPLE_TEXTURE2D_LOD(_GeceArayuz, s_linear_clamp_sampler, tv - float2(0, d.y), 0).r) * 0.25;
        return c + float3(0.10, 0.75, 0.85) * (a * 0.8 + pa * 0.18) * gor;
    }

    float4 Frag(Varyings input) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
        float2 uv = input.texcoord;
        float2 px = 1.0 / _ScreenSize.xy;
        // vücut kamerası sensörü (hepsi ayarlardan; varsayılan kapalı):
        //  • balıkgözü lens + kenarlarda hafif renk sapması (Ornek)
        //  • kamera keskinleştirmesi: ince kenar halesi (bulanık örnekten fark)
        //  • sensör gürültüsü: karanlıkta belirgin, aydınlıkta neredeyse yok; her karede değişir, hafif renkli
        bool tamGece = _Gece > 0.999;           // tüp gözde: dış görüntü zaten çok karanlık, pahalı işler atlanır
        float3 c = tamGece ? HamOrnek(uv) : Ornek(uv);
        if (_Keskin > 0.001 && !tamGece)
        {
            float3 b = (Ornek(uv + float2(px.x, 0)) + Ornek(uv - float2(px.x, 0)) + Ornek(uv + float2(0, px.y)) + Ornek(uv - float2(0, px.y))) * 0.25;
            c = max(0, c + (c - b) * _Keskin * 1.6);
        }
        if (_Parazit > 0.001 && !tamGece)
        {
            float l = Luminance(c);
            float karanlik = 1.0 - smoothstep(0.02, 0.45, l);                 // gölgede gren, ışıkta temiz
            float2 tohum = floor(uv * _ScreenSize.xy) + frac(_Time.y * 7.31) * 911.0;
            float g = Hash(tohum) - 0.5, gr = Hash(tohum + 17.3) - 0.5, gb = Hash(tohum + 41.9) - 0.5;
            float guc = _Parazit * (0.015 + 0.10 * karanlik);
            c = max(0, c + (g + float3(gr, 0, gb) * 0.35) * guc);
        }
        if (_Gece > 0.001) c = GeceGorus(uv, c);
        // doğal lens kararması (çember yok): köşelere doğru yumuşak
        float2 pv = (uv - 0.5) * float2(_ScreenSize.x / _ScreenSize.y, 1.0);
        c *= 1.0 - _Kararma * smoothstep(0.45, 1.05, length(pv));
        if (_Gece > 0.001) c = Gosterge(c, uv);
        // kamera yazılımının damgası en üstte; gözlük takılıyken çok soluk (göz NVG'ye bakıyor, kayıt damgası arka planda)
        c = Damga(c, uv, lerp(1.0, 0.4, saturate(_Gece)));
        return float4(c, 1);
    }

    // NVG 1: kaynak görüntüyü 64x36'ya indir (parlaklık ortalaması, önceki kazançla aşırı parlak pay, en parlak)
    float4 FragLum(Varyings input) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
        float2 uv = input.texcoord;
        float2 d = float2(1.0 / 64.0, 1.0 / 36.0) * 0.25;
        float k = SAMPLE_TEXTURE2D_LOD(_OncekiKazanc, s_point_clamp_sampler, float2(0.5, 0.5), 0).r;
        k = (k >= _GeceKazancMin * 0.5 && k <= _GeceKazancMax * 2.0) ? k : 8.0;
        float top = 0, par = 0, enb = 0;
        [unroll] for (int y = 0; y < 4; y++)
        [unroll] for (int x = 0; x < 4; x++)
        {
            float l = Luminance(HamOrnek(uv + (float2(x, y) - 1.5) * d));
            top += min(l, 0.3); par += saturate((l * k - 3.0) / 3.0); enb = max(enb, l);   // küçük lamba kazancı çökertmesin
        }
        return float4(top / 16.0, par / 16.0, enb, 1);
    }

    // NVG 2: otomatik kazanç (1x1). Düşüş hızlı, toparlanma yavaş; ani parlamada beyazlama
    float4 FragKazanc(Varyings input) : SV_Target
    {
        float top = 0, agr = 0, par = 0;
        [loop] for (int y = 0; y < 9; y++)
        [loop] for (int x = 0; x < 16; x++)
        {
            float2 uv = (float2(x, y) + 0.5) / float2(16.0, 9.0);
            float4 s = SAMPLE_TEXTURE2D_LOD(_LumDoku, s_linear_clamp_sampler, uv, 0);
            float2 m = (uv - 0.5) * float2(1.78, 1.0); float w = 1.0 - saturate(dot(m, m) * 3.0);   // tüp içi (merkez) ağırlıklı
            top += (s.r + s.b * 0.15) * w; par += s.g * w; agr += w;
        }
        float ort = top / max(agr, 1e-4);
        float hedef = clamp(_GeceHedef / max(ort, 1e-5), _GeceKazancMin, _GeceKazancMax);
        float4 onc = SAMPLE_TEXTURE2D_LOD(_OncekiKazanc, s_point_clamp_sampler, float2(0.5, 0.5), 0);
        float k = onc.r;
        bool gecersiz = !(k >= _GeceKazancMin * 0.5 && k <= _GeceKazancMax * 2.0);
        if (gecersiz || _GeceSifirla > 0.5) k = hedef;                        // ilk kare / NaN / sıfırlama
        float tau = hedef < k ? 0.12 : 0.7;                                   // parlakta hızlı düşüş, karanlıkta yavaş artış
        float yeni = exp(lerp(log(k), log(hedef), 1.0 - exp(-_GeceDt / tau)));
        // önceki kazançla bu kare aşırı parlak (namlu alevi, fener, flaş) → kısa beyazlama
        float asim = saturate((ort * k / max(_GeceHedef, 1e-4) - 1.6) / 1.8);
        float yika = (gecersiz || _GeceSifirla > 0.5 || !(onc.g >= 0.0 && onc.g <= 1.0)) ? 0.0 : onc.g;
        yika = max(yika * exp(-_GeceDt / 0.22), asim);
        float perde = saturate(par / max(agr, 1e-4) * 5.0);                 // görüntünün büyük kısmı aşırı parlak: perdeleme
        return float4(yeni, yika, ort, perde);
    }

    // NVG 3: çıktıyı düşük çözünürlüklü geçmişe yaz (fosfor kalıcılığı için)
    float4 FragGecmis(Varyings input) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
        float3 c = SAMPLE_TEXTURE2D_X_LOD(_SonKare, s_linear_clamp_sampler, ClampAndScaleUVForBilinearPostProcessTexture(input.texcoord), 0).rgb;
        return float4(LinearToSRGB(Max3(c.r, c.g, c.b)), 0, 0, 1);
    }

    // NVG 4: parlak noktalar (96x54): kazançla aşırı doyan kaynaklar; küçük noktalar kaçmasın diye 4x4'ün en büyüğü
    float4 FragParlak(Varyings input) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
        float2 uv = input.texcoord;
        float k = SAMPLE_TEXTURE2D_LOD(_KazancDoku, s_point_clamp_sampler, float2(0.5, 0.5), 0).r;
        float2 d = float2(1.0 / 96.0, 1.0 / 54.0) / 4.0;
        float m = 0, top = 0;
        [unroll] for (int y = 0; y < 4; y++)
        [unroll] for (int x = 0; x < 4; x++)
        {
            float l = Luminance(HamOrnek(uv + (float2(x, y) - 1.5) * d)); m = max(m, l); top += l;
        }
        m = lerp(top / 16.0, m, 0.6);                                            // küçük nokta kaçmasın, ama tek piksel her şeyi yakmasın
        return float4(saturate((m * k - 4.0) / 5.0), 0, 0, 1);
    }

    // NVG 5: hale = parlak noktaların disk evrişimi (yarıçap tüp çapının ~%3.5'i, sert kenar) + yarı ağırlıkla iki kat yarıçap
    float4 FragHalo(Varyings input) : SV_Target
    {
        float2 uv = input.texcoord;
        float2 r = float2(0.02 * _ScreenSize.y / _ScreenSize.x, 0.02);                // dar hâle
        // doku hücresi (1/54) yarıçapla aynı ölçekte: örnekler çift doğrusal izlerle örtüşür, yaprak deseni çıkmaz
        float top = SAMPLE_TEXTURE2D_LOD(_ParlakDoku, s_linear_clamp_sampler, uv, 0).r * 2.0;
        [unroll] for (int i = 0; i < 8; i++)
        {
            float a = i * 0.785398 + 0.39;
            top += SAMPLE_TEXTURE2D_LOD(_ParlakDoku, s_linear_clamp_sampler, uv + float2(cos(a), sin(a)) * r * 0.5, 0).r * 1.5;
        }
        [unroll] for (int j = 0; j < 12; j++)
        {
            float a = j * 0.523599;
            top += SAMPLE_TEXTURE2D_LOD(_ParlakDoku, s_linear_clamp_sampler, uv + float2(cos(a), sin(a)) * r, 0).r;
        }
        float genis = 0;
        [unroll] for (int k = 0; k < 12; k++)
        {
            float a = k * 0.523599 + 0.26;
            genis += SAMPLE_TEXTURE2D_LOD(_ParlakDoku, s_linear_clamp_sampler, uv + float2(cos(a), sin(a)) * r * 2.0, 0).r;
        }
        // yatay anamorfik çizgi: ±%22 ekran genişliği, merkezden üstel sönüm
        float cz = 0, czA = 0;
        [unroll] for (int m = -12; m <= 12; m++)
        {
            float w = exp(-abs(m) / 4.5);
            cz += SAMPLE_TEXTURE2D_LOD(_ParlakDoku, s_linear_clamp_sampler, uv + float2(m / 12.0 * 0.22, 0), 0).r * w; czA += w;
        }
        return float4(saturate(top / 26.0 * 5.0) * 0.6 + saturate(genis / 12.0 * 2.5) * 0.12, saturate(cz / czA * 3.0), 0, 1);
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" }
        Pass
        {
            Name "BodycamSikistirma"
            ZWrite Off ZTest Always Blend Off Cull Off
            HLSLPROGRAM
                #pragma vertex Vert
                #pragma fragment Frag
            ENDHLSL
        }
        Pass
        {
            Name "GeceLum"
            ZWrite Off ZTest Always Blend Off Cull Off
            HLSLPROGRAM
                #pragma vertex Vert
                #pragma fragment FragLum
            ENDHLSL
        }
        Pass
        {
            Name "GeceKazanc"
            ZWrite Off ZTest Always Blend Off Cull Off
            HLSLPROGRAM
                #pragma vertex Vert
                #pragma fragment FragKazanc
            ENDHLSL
        }
        Pass
        {
            Name "GeceGecmis"
            ZWrite Off ZTest Always Blend Off Cull Off
            HLSLPROGRAM
                #pragma vertex Vert
                #pragma fragment FragGecmis
            ENDHLSL
        }
        Pass
        {
            Name "GeceParlak"
            ZWrite Off ZTest Always Blend Off Cull Off
            HLSLPROGRAM
                #pragma vertex Vert
                #pragma fragment FragParlak
            ENDHLSL
        }
        Pass
        {
            Name "GeceHalo"
            ZWrite Off ZTest Always Blend Off Cull Off
            HLSLPROGRAM
                #pragma vertex Vert
                #pragma fragment FragHalo
            ENDHLSL
        }
    }
    Fallback Off
}
