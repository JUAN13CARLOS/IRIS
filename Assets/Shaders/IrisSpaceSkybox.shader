Shader "Iris/SpaceSkybox"
{
    Properties
    {
        _TopColor ("Zenith Color", Color) = (0.02, 0.01, 0.06, 1)
        _HorizonColor ("Horizon Nebula Color", Color) = (0.08, 0.02, 0.16, 1)
        _StarColor ("Star Color", Color) = (0.8, 0.95, 1.0, 1)
        _StarDensity ("Star Density", Float) = 140.0
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _HorizonColor;
                half4 _StarColor;
                float _StarDensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.dir = IN.positionOS.xyz;
                OUT.positionCS = TransformObjectToHClip(TransformObjectToWorld(IN.positionOS.xyz));
                return OUT;
            }

            float Hash31(float3 p)
            {
                p = frac(p * float3(443.897, 441.423, 437.195));
                p += dot(p, p.yzx + 19.19);
                return frac((p.x + p.y) * p.z);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 d = normalize(IN.dir);
                float h = saturate(1.0 - abs(d.y));
                half3 col = lerp(_TopColor.rgb, _HorizonColor.rgb, pow(h, 2.2));

                float3 grid = floor(d * _StarDensity);
                float rnd = Hash31(grid);
                if (rnd > 0.992)
                {
                    float twinkle = 0.65 + 0.35 * sin(_Time.y * 3.0 + rnd * 100.0);
                    col += _StarColor.rgb * twinkle * 1.4;
                }

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
