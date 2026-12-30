Shader "UnderTheRain/VolumetricBeam25D"
{
    Properties
    {
        [HDR] _BeamColor ("Beam HDR Color", Color) = (0.94, 0.72, 0.38, 0.16)
        _ConeSharpness ("Horizontal Edge Softness", Range(0.5, 4.0)) = 1.8
        _VerticalFalloff ("Top-to-Bottom Falloff", Range(0.3, 3.0)) = 1.35
        _DustDensity ("Animated Dust Shimmer", Range(0.0, 1.0)) = 0.28
        _DriftSpeed ("Dust Drift Speed", Range(0.0, 3.0)) = 0.55
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+20"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "VolumetricBeam"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha One
            Cull Off
            ZWrite Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half4  color      : COLOR;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BeamColor;
                half  _ConeSharpness;
                half  _VerticalFalloff;
                half  _DustDensity;
                half  _DriftSpeed;
            CBUFFER_END

            // Simple hash noise for subtle floating dust motes inside volumetric light shafts
            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.uv = input.uv;
                o.color = input.color;
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // uv.y: 1 at light source (top), 0 at beam end (bottom)
                // Width expands gently toward the bottom; fade edges smoothly
                float centeredX = abs(input.uv.x - 0.5) * 2.0;
                half horizMask = pow(saturate(1.0 - centeredX), _ConeSharpness);
                half vertMask = pow(saturate(input.uv.y), _VerticalFalloff) * smoothstep(0.0, 0.14, input.uv.y) * smoothstep(1.0, 0.88, input.uv.y);

                // Subtle slow dust shimmer inside the light shaft
                float2 dustUv = floor(input.positionWS.xy * 16.0 + float2(_Time.y * _DriftSpeed * 2.2, _Time.y * _DriftSpeed * 3.5));
                half mote = step(0.985, Hash21(dustUv)) * _DustDensity;

                half alpha = saturate(horizMask * vertMask * (1.0 + mote)) * _BeamColor.a * input.color.a;
                return half4(_BeamColor.rgb * input.color.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
