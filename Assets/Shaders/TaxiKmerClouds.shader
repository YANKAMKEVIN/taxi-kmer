// Couche de nuages qui dérivent : bruit fractal en coordonnées monde (aucune texture), dôme centré sur la caméra,
// teinté par le soleil et le ciel, qui s'efface vers l'horizon dans la brume. Au niveau Bas (_TaxiLowFx = 1) : version légère (3 octaves, un seul échantillon), pour ne pas laisser un ciel vide.
Shader "TaxiKmer/Clouds"
{
    Properties
    {
        _Cover ("Couverture (0 = ciel dégagé, 1 = couvert)", Range(0,1)) = 0.5
        _Drift ("Dérive (m/s)", Vector) = (6, 2, 0, 0)
        _Scale ("Échelle (1/m)", Float) = 0.009
        _Haze ("Brume d'horizon", Color) = (0.86, 0.84, 0.8, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-50" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Clouds"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off ZTest LEqual Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Cover; float4 _Drift; float _Scale; half4 _Haze;
            CBUFFER_END
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float edge : TEXCOORD1; };
            V Vert(A i) { V o; o.ws = TransformObjectToWorld(i.pos.xyz); o.cs = TransformWorldToHClip(o.ws); o.edge = i.uv.x;
                // Collé au plan lointain comme le ciel : les bâtiments et les arbres passent devant.
                #if UNITY_REVERSED_Z
                o.cs.z = 1e-5 * o.cs.w;
                #else
                o.cs.z = 0.99999 * o.cs.w;
                #endif
                return o; }
            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }
            float _TaxiLowFx;
            float Fbm(float2 p) { float a = 0.5, s = 0; for (int k = 0; k < (_TaxiLowFx > 0.5 ? 3 : 5); k++) { s += a * Noise(p); p = p * 2.03 + 17.1; a *= 0.5; } return s; }
            half4 Frag(V i) : SV_Target
            {
                float2 p = (i.ws.xz + _Drift.xy * _Time.y) * _Scale;
                float f = Fbm(p);
                if (_TaxiLowFx > 0.5) f = saturate(0.63 + (f - 0.4375) * 2.4); // 3 octaves : moyenne et écart recentrés sur ceux de 5 octaves, sinon aucun nuage
                float lit = _TaxiLowFx > 0.5 ? f - 0.02 : Fbm(p + float2(0.06, 0.04));          // second échantillon décalé vers le soleil : dessous plus sombres
                half cov = smoothstep(1.0 - _Cover - 0.04, 1.0 - _Cover + 0.1, f);
                half shade = saturate(0.55 + (f - lit) * 6.0);
                Light l = GetMainLight();
                half3 sunTint = l.color * 0.75 + SampleSH(float3(0, 1, 0)) * 0.9;
                half3 c = lerp(half3(0.62, 0.66, 0.74), half3(1, 1, 1), shade) * sunTint;
                half horizon = saturate(1.0 - i.edge);             // 0 au zénith, 1 au bord du dôme
                c = lerp(c, _Haze.rgb * sunTint, saturate(horizon * 1.2));
                half a = cov * (1 - smoothstep(0.82, 1.0, i.edge)) * 0.92;
                return half4(c, a);
            }
            ENDHLSL
        }
    }
}
