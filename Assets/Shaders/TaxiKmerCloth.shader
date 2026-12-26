// Tissu des bâches d'étals, auvents et linge : texture × teinte, éclairé des deux côtés, qui ondule au vent (vertex shader)
// le long de sa normale. Même vent global que le feuillage (_TaxiWind : 0 au niveau Bas). Reçoit et projette les ombres.
Shader "TaxiKmer/Cloth"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Teinte", Color) = (1,1,1,1)
        _Flutter ("Amplitude de l'ondulation (m)", Float) = 0.09
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor; float _Flutter;
        CBUFFER_END
        float _TaxiWind;
        struct A { float4 pos : POSITION; float3 nrm : NORMAL; float2 uv : TEXCOORD0; };
        struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 nrm : TEXCOORD2; };
        float3 Flutter(float3 ws, float3 n)
        {
            float t = _Time.y;
            float ph = ws.x * 1.9 + ws.z * 1.4;
            float w = sin(t * 2.6 + ph) + 0.5 * sin(t * 4.1 + ph * 1.7);
            return n * w * _Flutter * _TaxiWind;
        }
        V Vert(A i)
        {
            V o;
            float3 ws = TransformObjectToWorld(i.pos.xyz);
            float3 n = TransformObjectToWorldNormal(i.nrm);
            ws += Flutter(ws, n);
            o.ws = ws; o.nrm = n;
            o.cs = TransformWorldToHClip(ws);
            o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
            return o;
        }
        ENDHLSL
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            half4 Frag(V i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                Light l = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float3 n = normalize(i.nrm);
                half dif = saturate(abs(dot(n, l.direction)) * 0.7 + 0.3);
                half3 c = t.rgb * (l.color * dif * l.shadowAttenuation * 0.85 + SampleSH(n) * 0.9);
                return half4(c, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma vertex VertS
            #pragma fragment FragS
            float3 _LightDirection;
            V VertS(A i)
            {
                V o;
                float3 ws = TransformObjectToWorld(i.pos.xyz);
                float3 n = TransformObjectToWorldNormal(i.nrm);
                ws += Flutter(ws, n);
                o.cs = TransformWorldToHClip(ApplyShadowBias(ws, n, _LightDirection));
                #if UNITY_REVERSED_Z
                o.cs.z = min(o.cs.z, o.cs.w * UNITY_NEAR_CLIP_VALUE);
                #else
                o.cs.z = max(o.cs.z, o.cs.w * UNITY_NEAR_CLIP_VALUE);
                #endif
                o.uv = i.uv; o.ws = ws; o.nrm = n;
                return o;
            }
            half4 FragS(V i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
