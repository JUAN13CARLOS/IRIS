Shader "Iris/HexShield"
{
    Properties
    {
        [HDR] _ShieldColor ("Shield HDR Color", Color) = (2.6, 2.0, 0.25, 1)
        _HexScale ("Hex Scale", Float) = 7.0
        _Opacity ("Opacity", Range(0.0, 1.0)) = 0.65
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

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
                half4 _ShieldColor;
                float _HexScale;
                float _Opacity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 posWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionCS = TransformWorldToHClip(OUT.posWS);
                OUT.uv = IN.uv;
                return OUT;
            }

            float HexDist(float2 p)
            {
                p = abs(p);
                float c = dot(p, normalize(float2(1.0, 1.7320508)));
                return max(c, p.x);
            }

            float HexGrid(float2 uv)
            {
                float2 r = float2(1.0, 1.7320508);
                float2 h = r * 0.5;
                float2 a = fmod(abs(uv), r) - h;
                float2 b = fmod(abs(uv - h), r) - h;
                float2 gv = dot(a, a) < dot(b, b) ? a : b;
                float edge = 0.5 - HexDist(gv);
                return smoothstep(0.08, 0.01, edge);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 n = normalize(IN.normalWS);
                float3 v = normalize(GetCameraPositionWS() - IN.posWS);
                float fresnel = pow(1.0 - saturate(abs(dot(n, v))), 1.8);

                float2 hexUV = IN.uv * _HexScale + float2(0.0, _Time.y * 0.6);
                float hex = HexGrid(hexUV);
                float wave = 0.65 + 0.35 * sin(IN.uv.y * 12.0 - _Time.y * 8.0);

                float alpha = saturate((hex * 0.7 + fresnel * 0.85) * wave * _Opacity);
                return half4(_ShieldColor.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
