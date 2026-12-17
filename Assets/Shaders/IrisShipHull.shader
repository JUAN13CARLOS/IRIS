Shader "Iris/ShipHull"
{
    Properties
    {
        _BaseColor ("Hull Metallic Color", Color) = (0.04, 0.05, 0.10, 1)
        [HDR] _AccentColor ("Neon Accent Color", Color) = (0, 2.0, 2.6, 1)
        [HDR] _FlashColor ("Damage Flash Color", Color) = (3.0, 0.4, 0.2, 1)
        _DamageFlash ("Damage Flash", Range(0.0, 1.0)) = 0.0
        _SeamDensity ("Energy Seam Scale", Float) = 6.0
        _EdgeThickness ("Edge Thickness", Range(0.5, 4.0)) = 1.65
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull Back
        ZWrite On

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _AccentColor;
                half4 _FlashColor;
                float _DamageFlash;
                float _SeamDensity;
                float _EdgeThickness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float3 barycentric : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 posWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float3 posOS : TEXCOORD3;
                float3 bary : TEXCOORD4;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.posOS = IN.positionOS.xyz;
                OUT.posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionCS = TransformWorldToHClip(OUT.posWS);
                OUT.uv = IN.uv;
                OUT.bary = IN.barycentric;
                return OUT;
            }

            float BarycentricEdgeFactor(float3 bary, float thickness)
            {
                float3 d = fwidth(bary);
                float3 a3 = smoothstep(float3(0, 0, 0), d * thickness, bary);
                return 1.0 - min(min(a3.x, a3.y), a3.z);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 n = normalize(IN.normalWS);
                float3 v = normalize(GetCameraPositionWS() - IN.posWS);
                float fresnel = pow(1.0 - saturate(dot(n, v)), 2.2);
                float edge = BarycentricEdgeFactor(IN.bary, _EdgeThickness);

                float3 lightDir = normalize(float3(0.3, 0.8, -0.5));
                float ndotl = saturate(dot(n, lightDir)) * 0.5 + 0.5;

                float seamX = abs(frac(abs(IN.posOS.x) * _SeamDensity) - 0.5);
                float seamZ = abs(frac(IN.posOS.z * _SeamDensity * 0.5) - 0.5);
                float fw = max(fwidth(IN.posOS.x * _SeamDensity), 0.01);
                float seamMask = (1.0 - smoothstep(0.02, 0.02 + fw, seamX)) * step(0.15, abs(IN.posOS.x));
                seamMask = max(seamMask, (1.0 - smoothstep(0.02, 0.04, seamZ)) * 0.35);

                half3 col = _BaseColor.rgb * ndotl;
                col += _AccentColor.rgb * (fresnel * 0.85 + seamMask * 0.75 + edge * 1.15);
                col = lerp(col, _FlashColor.rgb, _DamageFlash);

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
