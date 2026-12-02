Shader "Hidden/Bodycam/Sansur"
{
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11 vulkan metal glcore playstation xboxseries switch
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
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
    float4 _BodycamSansur0, _BodycamSansur1, _BodycamSansur2, _BodycamSansur3, _BodycamSansur4, _BodycamSansur5, _BodycamSansur6, _BodycamSansur7;

    float3 Ornek(float2 uv) { return SAMPLE_TEXTURE2D_X(_MainTex, s_linear_clamp_sampler, ClampAndScaleUVForBilinearPostProcessTexture(saturate(uv))).rgb; }

    float3 Mozaik(float3 c, float2 uv, float4 s)
    {
        if (s.z <= 0) return c;
        float2 d = (uv - s.xy) / (s.zw * float2(0.85, 1.05));          // yalnız yüz: dar dikine elips
        float r = length(d);
        if (r > 1.0) return c;
        float blok = max(6.0, s.w * _ScreenSize.y / 3.0);                  // yüz boyunun ~1/7'si kadar kare
        float2 hucre = (floor(uv * _ScreenSize.xy / blok) + 0.5) * blok / _ScreenSize.xy;
        float3 m = 0; float2 px = blok / _ScreenSize.xy * 0.3;
        m += Ornek(hucre + float2(-px.x, -px.y)); m += Ornek(hucre + float2(px.x, -px.y));
        m += Ornek(hucre + float2(-px.x, px.y));  m += Ornek(hucre + float2(px.x, px.y));
        return lerp(c, m * 0.25, smoothstep(1.0, 0.85, r));
    }

    float4 Frag(Varyings input) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
        float2 uv = input.texcoord;
        float3 c = Ornek(uv);
        c = Mozaik(c, uv, _BodycamSansur0); c = Mozaik(c, uv, _BodycamSansur1); c = Mozaik(c, uv, _BodycamSansur2); c = Mozaik(c, uv, _BodycamSansur3);
        c = Mozaik(c, uv, _BodycamSansur4); c = Mozaik(c, uv, _BodycamSansur5); c = Mozaik(c, uv, _BodycamSansur6); c = Mozaik(c, uv, _BodycamSansur7);
        return float4(c, 1);
    }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" }
        Pass { Name "Sansur" ZWrite Off ZTest Always Blend Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL }
    }
    Fallback Off
}
