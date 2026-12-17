Shader "Iris/NeonObstacle"
{
    Properties
    {
        _CoreColor ("Core Obsidian Color", Color) = (0.03, 0.02, 0.07, 1)
        [HDR] _EdgeColor ("HDR Edge Color", Color) = (2.8, 0.4, 2.2, 1)
        [HDR] _InnerGlowColor ("Inner Fresnel Color", Color) = (0.4, 1.6, 2.6, 1)
        _FogColor ("Fog Color", Color) = (0.039, 0.019, 0.078, 1)
        _EdgeThickness ("Edge Thickness", Range(0.5, 4.0)) = 1.75
        _SpawnProgress ("Spawn Progress", Range(0.0, 1.0)) = 1.0
        _FogStart ("Fog Start Z", Float) = 35.0
        _FogEnd ("Fog End Z", Float) = 115.0
        _CurveStrength ("Curve Influence", Float) = 0.0022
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
                half4 _CoreColor;
                half4 _EdgeColor;
                half4 _InnerGlowColor;
                half4 _FogColor;
                float _EdgeThickness;
                float _SpawnProgress;
                float _FogStart;
                float _FogEnd;
                float _CurveStrength;
            CBUFFER_END

            float _IrisCurveX;
            float _IrisCurveY;
            float _IrisPlayerZ;
            float _IrisBassEnergy;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float3 barycentric : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 bary : TEXCOORD1;
                float3 posWS : TEXCOORD2;
                float3 normalWS : TEXCOORD3;
                float localY : TEXCOORD4;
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
                OUT.bary = IN.barycentric;
                OUT.localY = IN.positionOS.y;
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
                float edge = BarycentricEdgeFactor(IN.bary, _EdgeThickness);

                float3 viewDir = normalize(GetCameraPositionWS() - IN.posWS);
                float fresnel = pow(1.0 - saturate(dot(normalize(IN.normalWS), viewDir)), 2.2);

                float sweep = smoothstep(_SpawnProgress * 2.2 - 1.2, _SpawnProgress * 2.2 - 0.8, IN.localY);
                float pulse = 1.0 + _IrisBassEnergy * 0.45;

                half3 col = _CoreColor.rgb;
                col += _InnerGlowColor.rgb * fresnel * 0.65;
                col = lerp(col, _EdgeColor.rgb * pulse, edge);
                col += _EdgeColor.rgb * (1.0 - sweep) * (1.0 - _SpawnProgress) * 1.5;

                float fogFactor = saturate((IN.posWS.z - _FogStart) / max(1.0, _FogEnd - _FogStart));
                col = lerp(col, _FogColor.rgb, fogFactor);

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
