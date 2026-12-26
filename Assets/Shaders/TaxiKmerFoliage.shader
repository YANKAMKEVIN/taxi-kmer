// Feuillage en cartes à découpe alpha, qui ondule au vent (vertex shader), éclairé par le soleil et le ciel, ombre portée découpée.
// Le vent est coupé au niveau Bas par le mot-clé global _TAXI_NO_WIND (voir DayLightView). Aucune source externe.
Shader "TaxiKmer/Foliage"
{
    Properties
    {
        _BaseMap ("Texture (RGBA)", 2D) = "white" {}
        _BaseColor ("Teinte", Color) = (1,1,1,1)
        _Cutoff ("Seuil alpha", Range(0,1)) = 0.5
        _WindStrength ("Force du vent (m)", Float) = 0.12
        _WindSpeed ("Vitesse du vent", Float) = 1.6
        _Height ("Hauteur de la carte (m, pour le pied immobile)", Float) = 2.0
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor; half _Cutoff; float _WindStrength; float _WindSpeed; float _Height;
        CBUFFER_END
        float _TaxiWind; // 0 = pas de vent (niveau Bas) ; posé par DayLightView
        struct A { float4 pos : POSITION; float3 nrm : NORMAL; float2 uv : TEXCOORD0; };
        struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 nrm : TEXCOORD2; };
        float3 Wind(float3 ws, float2 uv)
        {
            // Plus on est haut dans la carte (v), plus le mouvement est large ; phase selon la position monde.
            float k = saturate(uv.y);
            float t = _Time.y * _WindSpeed;
            float ph = ws.x * 0.35 + ws.z * 0.27;
            float2 w = float2(sin(t + ph) + 0.5 * sin(2.3 * t + ph * 1.7), cos(0.8 * t + ph * 1.3)) * _WindStrength * _TaxiWind * k * k;
            return float3(w.x, 0, w.y);
        }
        V Vert(A i)
        {
            V o;
            float3 ws = TransformObjectToWorld(i.pos.xyz);
            ws += Wind(ws, i.uv);
            o.ws = ws;
            o.cs = TransformWorldToHClip(ws);
            o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
            o.nrm = TransformObjectToWorldNormal(i.nrm);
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
            half4 Frag(V i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                clip(t.a - _Cutoff);
                Light l = GetMainLight();
                // Normale ramenée vers le haut : volume doux, sans face éclairée/sombre selon le sens de la carte.
                float3 n = normalize(lerp(float3(0, 1, 0), normalize(i.nrm), 0.35));
                half dif = saturate(dot(n, l.direction) * 0.5 + 0.5);
                half ao = lerp(0.55, 1.0, saturate(i.uv.y * 1.15)); // bas du houppier plus sombre
                half3 amb = SampleSH(n);
                half3 c = t.rgb * (l.color * dif * 0.8 + amb * 0.9) * ao;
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
                ws += Wind(ws, i.uv);
                float3 nws = TransformObjectToWorldNormal(i.nrm);
                o.cs = TransformWorldToHClip(ApplyShadowBias(ws, nws, _LightDirection));
                #if UNITY_REVERSED_Z
                o.cs.z = min(o.cs.z, o.cs.w * UNITY_NEAR_CLIP_VALUE);
                #else
                o.cs.z = max(o.cs.z, o.cs.w * UNITY_NEAR_CLIP_VALUE);
                #endif
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap); o.ws = ws; o.nrm = nws;
                return o;
            }
            half4 FragS(V i) : SV_Target
            {
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragD
            half4 FragD(V i) : SV_Target
            {
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }
}
