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

    // OSD damgası: sağ üst köşe; beyaz yazı + koyu gölge (2 px)
    float3 Damga(float3 c, float2 uv)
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
        c = lerp(c, c * 0.25, g * 0.8);
        return lerp(c, float3(0.93, 0.93, 0.90), a * 0.88);
    }

    // balıkgözü lensin görüntü çemberi: köşeler kararır, kenarda turuncu-kahve yansıma halkası (Bodycam'deki gibi)
    float3 Halka(float3 c, float2 uv)
    {
        float2 p = (uv - 0.5) * float2(_ScreenSize.x / _ScreenSize.y, 1.0);
        float r = length(p);
        const float R = 0.985;                                   // köşe uzaklığı ~1,02: sadece köşeler kesilir
        float icerde = smoothstep(R + 0.004, R - 0.05, r);
        float halka = exp(-pow((r - (R - 0.045)) / 0.05, 2.0));
        float l = Luminance(c);
        float3 renk = float3(1.0, 0.48, 0.16);
        return c * icerde + renk * halka * (0.03 + 0.28 * saturate(l * 1.5)) * icerde;
    }

    // ---- bodycam balıkgözü: merkez düz kalır, kenarlar sıkışır; köşe köşeye sabit (leke yok) ----
    float _BodycamLens;          // bükülme gücü (0 düz, ~0.8 bodycam)
    float _BodycamDonusHiz;      // gövde dönüş hızı (derece/sn) → dinamik bükülme + satır kayması
    float2 Lens(float2 uv, float olcek)
    {
        float asp = _ScreenSize.x / _ScreenSize.y;
        float2 p = (uv - 0.5) * float2(asp, 1.0);
        float rmax2 = dot(float2(asp, 1.0) * 0.5, float2(asp, 1.0) * 0.5);
        float k = _BodycamLens;   // sabit balıkgözü (dönüşte bükülme/satır kayması yok: glitch gibi duruyordu)
        float r2 = dot(p, p);
        p *= (1.0 + k * r2 * olcek) / (1.0 + k * rmax2 * olcek);
        float2 sonuc = p / float2(asp, 1.0) + 0.5;
        return sonuc;
    }
    float3 HamOrnek(float2 uv) { return SAMPLE_TEXTURE2D_X(_MainTex, s_linear_clamp_sampler, ClampAndScaleUVForBilinearPostProcessTexture(saturate(uv))).rgb; }
    float3 Ornek(float2 uv)
    {
        if (_BodycamLens <= 0.0001) return HamOrnek(uv);
        // kenarlarda hafif renk sapması: kırmızı ve mavi kanal biraz farklı bükülür
        return float3(HamOrnek(Lens(uv, 1.0)).r, HamOrnek(Lens(uv, 0.985)).g, HamOrnek(Lens(uv, 0.97)).b);
    }
    float Hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
    float3 ToYCoCg(float3 c) { return float3(dot(c, float3(0.25, 0.5, 0.25)), dot(c, float3(0.5, 0, -0.5)), dot(c, float3(-0.25, 0.5, -0.25))); }
    float3 FromYCoCg(float3 y) { return float3(y.x + y.y - y.z, y.x + y.z, y.x - y.y - y.z); }

    float4 Frag(Varyings input) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
        float2 uv = input.texcoord;
        float2 px = 1.0 / _ScreenSize.xy;
        // vücut kamerası sensörü (hepsi ayarlardan; varsayılan kapalı):
        //  • balıkgözü lens + kenarlarda hafif renk sapması (Ornek)
        //  • kamera keskinleştirmesi: ince kenar halesi (bulanık örnekten fark)
        //  • sensör gürültüsü: karanlıkta belirgin, aydınlıkta neredeyse yok; her karede değişir, hafif renkli
        float3 c = Ornek(uv);
        if (_Keskin > 0.001)
        {
            float3 b = (Ornek(uv + float2(px.x, 0)) + Ornek(uv - float2(px.x, 0)) + Ornek(uv + float2(0, px.y)) + Ornek(uv - float2(0, px.y))) * 0.25;
            c = max(0, c + (c - b) * _Keskin * 1.6);
        }
        if (_Parazit > 0.001)
        {
            float l = Luminance(c);
            float karanlik = 1.0 - smoothstep(0.02, 0.45, l);                 // gölgede gren, ışıkta temiz
            float2 tohum = floor(uv * _ScreenSize.xy) + frac(_Time.y * 7.31) * 911.0;
            float g = Hash(tohum) - 0.5, gr = Hash(tohum + 17.3) - 0.5, gb = Hash(tohum + 41.9) - 0.5;
            float guc = _Parazit * (0.015 + 0.10 * karanlik);
            c = max(0, c + (g + float3(gr, 0, gb) * 0.35) * guc);
        }
        // gece görüş gözlüğü: ışık yükseltme (yumuşak eğri), fosfor rengi, karanlıkta yoğun gren, yuvarlak tüp, parlakta beyazlama
        if (_Gece > 0.001)
        {
            float l = Luminance(c);
            float kaz = saturate(pow(saturate(l * 3.5), 0.5));
            float2 t2 = floor(uv * _ScreenSize.xy * 0.5) + frac(_Time.y * 13.7) * 733.0;
            float g = (Hash(t2) - 0.5) * (0.28 * (1.0 - kaz) + 0.07);
            float v = saturate(kaz + g);
            float3 fosfor = lerp(float3(0.30, 1.0, 0.42), float3(0.86, 0.95, 1.0), _GeceBeyaz);
            float3 nv = v * fosfor;
            float2 pt = (uv - 0.5) * float2(_ScreenSize.x / _ScreenSize.y, 1.0);
            nv *= smoothstep(0.66, 0.52, length(pt));
            nv = lerp(nv, fosfor * 1.15, saturate((l - 0.8) * 3.0));
            c = lerp(c, nv, _Gece);
        }
        // doğal lens kararması (çember yok): köşelere doğru yumuşak
        float2 pv = (uv - 0.5) * float2(_ScreenSize.x / _ScreenSize.y, 1.0);
        c *= 1.0 - _Kararma * smoothstep(0.45, 1.05, length(pv));
        c = Damga(c, uv);                       // kamera yazılımının damgası en üstte, sıkıştırmadan etkilenmez
        return float4(c, 1);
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
    }
    Fallback Off
}
