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
    float _Yogunluk, _Blok, _Keskin, _Parazit, _Renk, _Kararma, _Gece, _GeceBeyaz;

    // ---- gece görüşü (NVG) ----
    TEXTURE2D(_LumDoku);         // 64x36: r ortalama parlaklık, g parlak kısım (hale), b en parlak
    TEXTURE2D(_KazancDoku);      // 1x1: r kazanç, g beyazlama, b sahne ortalaması
    TEXTURE2D(_OncekiKazanc);    // 1x1: önceki karenin kazancı (geri besleme)
    TEXTURE2D(_GecmisDoku);      // düşük çözünürlüklü önceki kare (fosfor kalıcılığı)
    TEXTURE2D_X(_SonKare);       // bu karenin çıktısı (geçmişe yazılır)
    float _GeceTup, _GeceIsinma, _GeceBeyazlat, _GeceKalicilik, _GeceHedef, _GeceKazancMin, _GeceKazancMax, _GeceSifirla, _GeceDt;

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

    // tüp geometrisi (p: y -0.5..0.5, x en-boy oranlı). Dönüş: normalize yarıçap (1 = tüp kenarı); kayma: mercek bükülmesi
    float TupYaricap(float2 p, float yKay, out float2 kayma)
    {
        const float R1 = 0.475, R2 = 0.45, AYRIK = 0.235;
        float rn;
        if (_GeceTup < 0.5)
        {
            float2 q = p - float2(0, yKay); rn = length(q) / R1;
            kayma = q * 0.07 * rn * rn;
        }
        else
        {   // çift tüp: iki daire üst üste biner (binoküler), ortada üstte ve altta çentik
            float2 qa = p - float2(-AYRIK, yKay), qb = p - float2(AYRIK, yKay);
            float ra = length(qa) / R2, rb = length(qb) / R2;
            rn = min(ra, rb);
            kayma = lerp(qa * 0.07 * ra * ra, qb * 0.07 * rb * rb, smoothstep(-0.07, 0.07, p.x));   // ortada dikişsiz geçiş
        }
        return rn;
    }

    // gece görüş gözlüğü: tüp içinde ışık yükseltme + fosfor, dışında gövde gölgesi / çıplak göz
    float3 GeceGorus(float2 uv, float3 cNormal)
    {
        float asp = _ScreenSize.x / _ScreenSize.y;
        float2 p = (uv - 0.5) * float2(asp, 1.0);
        float inis = _Gece;
        float yKay = (1.0 - inis) * (1.0 - inis) * 1.3;                        // tüp yukarıdan iner
        float2 kayma; float rn = TupYaricap(p, yKay, kayma);
        float kenar = smoothstep(1.0, 0.95, rn);
        // dış: tüp gövdesi (siyah halka) ve montaj kolu; tüp inikken çevre neredeyse karanlık (çıplak göz)
        float kopru = (p.y > yKay && p.y < yKay + 0.62) ? smoothstep(0.2, 0.17, abs(p.x)) : 0.0;   // tüpler arası köprü / montaj
        float govde = max(smoothstep(1.24, 1.17, rn), kopru);
        float3 disari = cNormal * lerp(1.0, 0.07, saturate(inis * 1.3 - 0.15)) * (1.0 - govde * 0.97);
        if (kenar <= 0.0) return disari;

        float olc = _ScreenSize.y / 1080.0;
        float2 uvT = (p + kayma) / float2(asp, 1.0) + 0.5;
        if (_BodycamLens > 0.0001) uvT = Lens(uvT, 1.0);
        // merkez keskin, kenara doğru bulanık; hafif düşük çözünürlük hissi
        float bul = lerp(0.75, 3.4, smoothstep(0.45, 1.0, rn)) * olc;
        float2 o = bul / _ScreenSize.xy;
        float3 s0 = HamOrnek(uvT);
        float3 s1 = HamOrnek(uvT + float2(o.x, o.y * 0.5)) + HamOrnek(uvT - float2(o.x, o.y * 0.5)) + HamOrnek(uvT + float2(-o.x * 0.5, o.y)) + HamOrnek(uvT + float2(o.x * 0.5, -o.y));
        float l = Luminance(s0 * 0.36 + s1 * 0.16);

        // otomatik kazanç (GPU geri beslemesi): karanlıkta yükselir, parlak ışıkta düşer
        float4 kz = SAMPLE_TEXTURE2D_LOD(_KazancDoku, s_point_clamp_sampler, float2(0.5, 0.5), 0);
        float kazanc = max(kz.r, _GeceKazancMin) * (1.0 + _GeceIsinma * 1.5);
        float kN = saturate(log2(max(kz.r, 1.0)) / log2(max(_GeceKazancMax, 2.0)));   // 0 aydınlık … 1 zifiri
        float v = 1.0 - exp(-pow(l * kazanc, 0.85));                          // gölgeler biraz kalkar, parlaklar yumuşak doyar

        // hale (blooming): parlak kaynakların çevresine taşan ışık
        float2 lt = float2(1.0 / 64.0, 1.0 / 36.0);
        float hl = SAMPLE_TEXTURE2D_LOD(_LumDoku, s_linear_clamp_sampler, uvT, 0).g * 0.36;
        hl += (SAMPLE_TEXTURE2D_LOD(_LumDoku, s_linear_clamp_sampler, uvT + lt * float2(1.2, 0.8), 0).g + SAMPLE_TEXTURE2D_LOD(_LumDoku, s_linear_clamp_sampler, uvT - lt * float2(1.2, 0.8), 0).g
             + SAMPLE_TEXTURE2D_LOD(_LumDoku, s_linear_clamp_sampler, uvT + lt * float2(-1.2, 0.8), 0).g + SAMPLE_TEXTURE2D_LOD(_LumDoku, s_linear_clamp_sampler, uvT + lt * float2(1.2, -0.8), 0).g) * 0.16;
        v = saturate(v + hl * (0.9 + 1.6 * kN) * (1.0 - v * 0.6));

        // fosfor kalıcılığı: önceki karenin parlak izleri hızla söner
        if (_GeceKalicilik > 0.001) v = max(v, SAMPLE_TEXTURE2D_LOD(_GecmisDoku, s_linear_clamp_sampler, uv, 0).r * _GeceKalicilik);

        // sintilasyon: her karede değişen fosfor gürültüsü + seyrek parıltılar (düşük ışıkta yoğun)
        float2 hucre = floor(uv * _ScreenSize.xy / (1.5 * olc));
        float t = floor(_Time.y * 60.0);
        float n1 = Karma(hucre + frac(t * 0.6180339) * 917.0);
        float n2 = Karma(hucre.yx * 1.37 + frac(t * 0.4142135) * 613.0);
        float gr = (n1 - 0.5) * ((0.03 + 0.08 * kN) * (0.35 + 0.65 * sqrt(v)) + 0.05 * kN * v + _GeceIsinma * 0.2);
        float parilti = step(1.0 - (0.0004 + 0.0030 * kN), n2) * (0.35 + 0.65 * n1);
        v = saturate(v + gr + parilti * 0.6);

        // petek dokusu (çok hafif), tüp içi kararma, beyazlama, ısınma parlaması
        v *= 1.0 - 0.07 * smoothstep(0.38, 0.5, Petek(uv * _ScreenSize.xy / (4.5 * olc)));
        v *= 1.0 - 0.45 * pow(saturate(rn), 3.0);
        v = lerp(v, 1.0, saturate(kz.g * 1.1 + _GeceBeyazlat) * 0.9);
        v = lerp(v, 1.0, _GeceIsinma * 0.55);

        // fosfor rengi: P43 yeşil / P45 beyaz (koyular tam siyah değil, parlaklar beyaza kaçar)
        float3 koyu = lerp(float3(0.0, 0.016, 0.005), float3(0.006, 0.008, 0.012), _GeceBeyaz);
        float3 orta = lerp(float3(0.20, 0.92, 0.30), float3(0.70, 0.80, 0.88), _GeceBeyaz);
        float3 acik = lerp(float3(0.80, 1.0, 0.70), float3(0.98, 0.99, 1.0), _GeceBeyaz);
        float3 nv = koyu + orta * v + (acik - orta) * (v * v * v);
        return lerp(disari, nv, kenar);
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
        // kamera yazılımının damgası en üstte; gözlük takılıyken soluk (göz NVG'ye bakıyor, kayıt damgası arka planda)
        c = Damga(c, uv, lerp(1.0, 0.5, saturate(_Gece)));
        return float4(c, 1);
    }

    // NVG 1: kaynak görüntüyü 64x36'ya indir (parlaklık ortalaması, parlak kısım, en parlak)
    float4 FragLum(Varyings input) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
        float2 uv = input.texcoord;
        float2 d = float2(1.0 / 64.0, 1.0 / 36.0) * 0.25;
        float top = 0, par = 0, enb = 0;
        [unroll] for (int y = 0; y < 4; y++)
        [unroll] for (int x = 0; x < 4; x++)
        {
            float l = Luminance(HamOrnek(uv + (float2(x, y) - 1.5) * d));
            top += l; float pp = saturate((l - 0.45) * 1.8); par += pp * pp; enb = max(enb, l);
        }
        return float4(top / 16.0, par / 16.0, enb, 1);
    }

    // NVG 2: otomatik kazanç (1x1). Düşüş hızlı, toparlanma yavaş; ani parlamada beyazlama
    float4 FragKazanc(Varyings input) : SV_Target
    {
        float top = 0, agr = 0;
        [loop] for (int y = 0; y < 9; y++)
        [loop] for (int x = 0; x < 16; x++)
        {
            float2 uv = (float2(x, y) + 0.5) / float2(16.0, 9.0);
            float4 s = SAMPLE_TEXTURE2D_LOD(_LumDoku, s_linear_clamp_sampler, uv, 0);
            float2 m = uv - 0.5; float w = 1.0 - saturate(dot(m, m) * 2.4);   // merkez ağırlıklı
            top += (s.r + s.b * 0.15) * w; agr += w;
        }
        float ort = top / max(agr, 1e-4);
        float hedef = clamp(_GeceHedef / max(ort, 1e-5), _GeceKazancMin, _GeceKazancMax);
        float4 onc = SAMPLE_TEXTURE2D_LOD(_OncekiKazanc, s_point_clamp_sampler, float2(0.5, 0.5), 0);
        float k = onc.r;
        bool gecersiz = !(k >= _GeceKazancMin * 0.5 && k <= _GeceKazancMax * 2.0);
        if (gecersiz || _GeceSifirla > 0.5) k = hedef;                        // ilk kare / NaN / sıfırlama
        float tau = hedef < k ? 0.08 : 0.85;
        float yeni = exp(lerp(log(k), log(hedef), 1.0 - exp(-_GeceDt / tau)));
        // önceki kazançla bu kare aşırı parlak (namlu alevi, fener, flaş) → kısa beyazlama
        float asim = saturate((ort * k / max(_GeceHedef, 1e-4) - 1.6) / 1.8);
        float yika = (gecersiz || _GeceSifirla > 0.5 || !(onc.g >= 0.0 && onc.g <= 1.0)) ? 0.0 : onc.g;
        yika = max(yika * exp(-_GeceDt / 0.22), asim);
        return float4(yeni, yika, ort, 1);
    }

    // NVG 3: çıktıyı düşük çözünürlüklü geçmişe yaz (fosfor kalıcılığı için)
    float4 FragGecmis(Varyings input) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
        float3 c = SAMPLE_TEXTURE2D_X_LOD(_SonKare, s_linear_clamp_sampler, ClampAndScaleUVForBilinearPostProcessTexture(input.texcoord), 0).rgb;
        return float4(Max3(c.r, c.g, c.b), 0, 0, 1);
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
    }
    Fallback Off
}
