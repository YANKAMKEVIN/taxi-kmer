// Décalque à fondu (ombre de contact, bas de mur sali, taches de sol) : texture × teinte, éclairé par le ciel et le soleil
// sans ombre propre ; posé sur une surface, avec un léger décalage de profondeur contre le scintillement.
Shader "TaxiKmer/Decal"
{
    Properties
    {
        _BaseMap ("Texture (RGBA)", 2D) = "white" {}
        _BaseColor ("Teinte", Color) = (1,1,1,1)
        _Light ("Part de lumière du jour (0 = couleur fixe)", Range(0,1)) = 1
        _OffF ("Décalage de profondeur (facteur)", Float) = -2
        _OffU ("Décalage de profondeur (unités)", Float) = -2
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-1" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Offset [_OffF], [_OffU]
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _BaseColor; half _Light;
            CBUFFER_END
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; half4 col : COLOR; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half fade : TEXCOORD1; };
            // L'alpha de sommet (1 par défaut sur les maillages sans couleurs) sert de fondu aux bords des grands décalques.
            V Vert(A i) { V o; o.cs = TransformObjectToHClip(i.pos.xyz); o.uv = TRANSFORM_TEX(i.uv, _BaseMap); o.fade = i.col.a; return o; }
            half4 Frag(V i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                Light l = GetMainLight();
                half3 day = l.color * 0.55 + SampleSH(float3(0, 1, 0));
                half3 c = t.rgb * lerp(half3(1, 1, 1), day, _Light);
                return half4(c, t.a * i.fade);
            }
            ENDHLSL
        }
    }
}
