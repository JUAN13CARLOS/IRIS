Shader "Iris/TunnelGrid"
{
    Properties
    {
        _BaseColor ("Base Dark Color", Color) = (0.02, 0.015, 0.06, 1)
        [HDR] _NeonColor ("Primary Neon Color", Color) = (0, 2.2, 2.8, 1)
        [HDR] _AccentColor ("Secondary Neon Color", Color) = (2.4, 0.2, 1.8, 1)
        _FogColor ("Fog Color", Color) = (0.039, 0.019, 0.078, 1)
        _GridTiling ("Grid Tiling (Radial, Z)", Vector) = (16, 4, 0, 0)
        _LineWidth ("Line Width", Range(0.005, 0.25)) = 0.014
        _FogStart ("Fog Start Z", Float) = 28.0
        _FogEnd ("Fog End Z", Float) = 115.0
        _CurveStrength ("Curve Influence", Float) = 0.0022
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull Off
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
                half4 _NeonColor;
                half4 _AccentColor;
                half4 _FogColor;
                float4 _GridTiling;
                float _LineWidth;
                float _FogStart;
                float _FogEnd;
                float _CurveStrength;
            CBUFFER_END

            float _IrisCurveX;
            float _IrisCurveY;
            float _IrisPlayerZ;
            float _IrisBassEnergy;
            float _IrisVocalEnergy;
            float _IrisHighEnergy;
            float _IrisTunnelScroll;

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
                float viewZ : TEXCOORD3;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);

                float dz = max(0.0, posWS.z - _IrisPlayerZ);
                float bend = dz * dz * _CurveStrength;
                posWS.x += _IrisCurveX * bend;
                posWS.y += _IrisCurveY * bend;

                OUT.posWS = posWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.uv = IN.uv;
                OUT.viewZ = posWS.z;
                return OUT;
            }

            float GridLineAA(float coord, float width)
            {
                float fw = max(fwidth(coord), 0.0005);
                float dist = abs(frac(coord - 0.5) - 0.5);
                return 1.0 - smoothstep(width - fw, width + fw, dist);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float radialCoord = IN.uv.x * _GridTiling.x;
                float zCoord = IN.uv.y * _GridTiling.y + _IrisTunnelScroll;

                float railLine = GridLineAA(radialCoord, _LineWidth);
                float ringLine = GridLineAA(zCoord, _LineWidth * (0.9 + _IrisBassEnergy * 0.25));

                float pulseWave = 0.5 + 0.5 * sin(IN.posWS.z * 0.25 - _Time.y * 6.0);
                float bassBoost = 0.90 + _IrisBassEnergy * 0.55;
                float vocalBoost = 0.85 + _IrisVocalEnergy * 0.45;

                float3 viewDir = normalize(GetCameraPositionWS() - IN.posWS);
                float fresnel = pow(1.0 - saturate(abs(dot(normalize(IN.normalWS), viewDir))), 2.5);

                half3 col = _BaseColor.rgb;
                col += _NeonColor.rgb * railLine * (0.75 + _IrisHighEnergy * 0.35);
                col += lerp(_NeonColor.rgb, _AccentColor.rgb, pulseWave) * ringLine * bassBoost;
                col += _AccentColor.rgb * fresnel * 0.16 * vocalBoost;

                float fogFactor = saturate((IN.viewZ - _FogStart) / max(1.0, _FogEnd - _FogStart));
                fogFactor = pow(fogFactor, 1.35);
                col = lerp(col, _FogColor.rgb, fogFactor);

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
