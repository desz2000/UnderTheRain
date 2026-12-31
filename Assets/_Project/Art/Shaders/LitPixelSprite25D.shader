Shader "UnderTheRain/LitPixelSprite25D"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite Texture", 2D) = "white" {}
        [MainColor] _Color ("Tint", Color) = (1,1,1,1)
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Range(0.0, 2.5)) = 1.15
        _EmissionMap ("Emission Mask (RGB)", 2D) = "black" {}
        [HDR] _EmissionColor ("Emission HDR Color", Color) = (0,0,0,1)
        _SpecStrength ("Metallic Specular Glint", Range(0.0, 2.0)) = 0.45
        _SpecSharpness ("Specular Sharpness", Range(4.0, 64.0)) = 22.0
        _RimColor ("Rim Light Color", Color) = (0.35, 0.82, 0.88, 1)
        _RimPower ("Rim Power", Range(0.5, 8.0)) = 2.4
        _RimStrength ("Rim Strength", Range(0.0, 2.5)) = 0.58
        _Cutoff ("Shadow Alpha Cutoff", Range(0.01, 0.95)) = 0.35
        _AmbientMin ("Minimum Shadow Floor", Range(0.0, 0.5)) = 0.15
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "CanUseSpriteAtlas" = "True"
        }

        // ---------------------------------------------------------------------
        // Pass 1: Double-A 64-PPU Forward Lit 2.5D Sprite
        // (Main + Additional 3D Lights + Normal Bevel + quantized Specular Glint + 1-2px Rim + HDR Emission + Fog)
        // ---------------------------------------------------------------------
        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;

            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);

            TEXTURE2D(_EmissionMap);
            SAMPLER(sampler_EmissionMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _RendererColor;
                half4 _EmissionColor;
                half4 _RimColor;
                half  _BumpScale;
                half  _SpecStrength;
                half  _SpecSharpness;
                half  _RimPower;
                half  _RimStrength;
                half  _Cutoff;
                half  _AmbientMin;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.uv = input.uv;
                output.color = input.color * _Color * _RendererColor;
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            // 1px + 2px dual-ring pixel silhouette mask for refined 64-PPU rim highlights
            half SampleDualPixelRimMask(float2 uv, half centerAlpha)
            {
                float2 dx = float2(_MainTex_TexelSize.x, 0.0);
                float2 dy = float2(0.0, _MainTex_TexelSize.y);

                half aL1 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - dx).a;
                half aR1 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + dx).a;
                half aD1 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - dy).a;
                half aU1 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + dy).a;
                half ring1 = saturate((centerAlpha - min(min(aL1, aR1), min(aD1, aU1))) * 1.5h);

                half aL2 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - dx * 2.0).a;
                half aR2 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + dx * 2.0).a;
                half aU2 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + dy * 2.0).a;
                half ring2 = saturate((centerAlpha - min(min(aL2, aR2), aU2)) * 1.2h) * 0.45h;

                return saturate(max(ring1, ring2));
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half4 baseCol = tex * input.color;
                if (baseCol.a <= 0.004h) discard;

                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpScale);
                float3 normalWS = normalize(float3(normalTS.x, normalTS.y, -abs(normalTS.z)));
                float3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);

                half3 ambient = max(SampleSH(normalWS), half3(_AmbientMin * 0.92h, _AmbientMin, _AmbientMin * 1.24h));
                half3 totalLight = ambient;
                half3 specAccum = half3(0, 0, 0);
                half3 rimAccum = half3(0, 0, 0);
                half edgeMask = SampleDualPixelRimMask(input.uv, tex.a);
                half luma = dot(baseCol.rgb, half3(0.299h, 0.587h, 0.114h));

                // Main directional light
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half mainNdotL = saturate(dot(normalWS, mainLight.direction) * 0.65h + 0.35h);
                half3 mainRadiance = mainLight.color * (mainLight.distanceAttenuation * mainLight.shadowAttenuation);
                totalLight += mainRadiance * mainNdotL;

                // Additional point/spot lights with crisp pixel-quantized Blinn-Phong specular glint!
                #ifdef _ADDITIONAL_LIGHTS
                uint pixelLightCount = GetAdditionalLightsCount();
                for (uint lightIndex = 0u; lightIndex < pixelLightCount; ++lightIndex)
                {
                    Light light = GetAdditionalLight(lightIndex, input.positionWS, half4(1,1,1,1));
                    half atten = light.distanceAttenuation * light.shadowAttenuation;
                    half ndotl = saturate(dot(normalWS, light.direction) * 0.62h + 0.38h);
                    half3 radiance = light.color * atten;
                    totalLight += radiance * ndotl;

                    // Crisp 2-band quantized specular highlight on armor/leather/metal facets
                    float3 halfDir = normalize(light.direction + viewDirWS);
                    half ndoth = saturate(dot(normalWS, halfDir));
                    half specRaw = pow(ndoth, _SpecSharpness);
                    half specQuant = floor(specRaw * 3.0h) / 3.0h;
                    specAccum += radiance * (specQuant * _SpecStrength * (0.35h + luma));

                    // Directional rim light on 64-PPU pixel silhouette
                    half sideAlign = saturate(dot(float2(normalTS.x, normalTS.y), float2(light.direction.x, light.direction.y)) * 0.65h + 0.5h);
                    rimAccum += radiance * (edgeMask * sideAlign * _RimStrength);
                }
                #endif

                half fresnel = pow(1.0h - saturate(abs(dot(normalWS, viewDirWS))), _RimPower);
                rimAccum += _RimColor.rgb * (edgeMask * 0.24h + fresnel * 0.10h) * _RimStrength;

                half3 litRgb = baseCol.rgb * totalLight + specAccum + rimAccum;

                // HDR Emissive overlay
                half3 emisTex = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uv).rgb;
                litRgb += emisTex * _EmissionColor.rgb;

                litRgb = MixFog(litRgb, input.fogFactor);
                return half4(litRgb, baseCol.a);
            }
            ENDHLSL
        }

        // ---------------------------------------------------------------------
        // Pass 2: Alpha-Clipped ShadowCaster
        // ---------------------------------------------------------------------
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                half   alpha      : TEXCOORD1;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _RendererColor;
                half4 _EmissionColor;
                half4 _RimColor;
                half  _BumpScale;
                half  _SpecStrength;
                half  _SpecSharpness;
                half  _RimPower;
                half  _RimStrength;
                half  _Cutoff;
                half  _AmbientMin;
            CBUFFER_END

            float3 _LightDirection;
            float3 _LightPosition;

            Varyings ShadowPassVertex(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif

                output.positionCS = positionCS;
                output.uv = input.uv;
                output.alpha = input.color.a * _Color.a * _RendererColor.a;
                return output;
            }

            half4 ShadowPassFragment(Varyings input) : SV_Target
            {
                half texAlpha = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a * input.alpha;
                clip(texAlpha - _Cutoff);
                return 0;
            }
            ENDHLSL
        }

        // ---------------------------------------------------------------------
        // Pass 3: DepthOnly for Bokeh DoF & SSAO
        // ---------------------------------------------------------------------
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment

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
                half   alpha      : TEXCOORD1;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _RendererColor;
                half4 _EmissionColor;
                half4 _RimColor;
                half  _BumpScale;
                half  _SpecStrength;
                half  _SpecSharpness;
                half  _RimPower;
                half  _RimStrength;
                half  _Cutoff;
                half  _AmbientMin;
            CBUFFER_END

            Varyings DepthOnlyVertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.alpha = input.color.a * _Color.a * _RendererColor.a;
                return output;
            }

            half4 DepthOnlyFragment(Varyings input) : SV_Target
            {
                half texAlpha = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a * input.alpha;
                clip(texAlpha - _Cutoff);
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
    FallBack "Sprites/Default"
}
