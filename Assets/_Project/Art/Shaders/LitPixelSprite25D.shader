Shader "UnderTheRain/LitPixelSprite25D"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite Texture", 2D) = "white" {}
        [MainColor] _Color ("Tint", Color) = (1,1,1,1)
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Range(0.0, 2.0)) = 0.85
        _EmissionMap ("Emission Mask (RGB)", 2D) = "black" {}
        [HDR] _EmissionColor ("Emission HDR Color", Color) = (0,0,0,1)
        _RimColor ("Rim Light Color", Color) = (0.306, 0.804, 0.769, 1)
        _RimPower ("Rim Power", Range(0.5, 8.0)) = 2.6
        _RimStrength ("Rim Strength", Range(0.0, 2.0)) = 0.42
        _Cutoff ("Shadow Alpha Cutoff", Range(0.01, 0.95)) = 0.35
        _AmbientMin ("Minimum Shadow Floor", Range(0.0, 0.5)) = 0.14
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
        // Pass 1: Forward Lit 2.5D Sprite (Main + Additional Lights + Rim + Fog + HDR Emission)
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

            // Computes silhouette edge factor from 4-neighbor alpha for crisp pixel-art rim lighting
            half SamplePixelEdgeMask(float2 uv, half centerAlpha)
            {
                float2 dx = float2(_MainTex_TexelSize.x, 0.0);
                float2 dy = float2(0.0, _MainTex_TexelSize.y);
                half aL = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - dx).a;
                half aR = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + dx).a;
                half aD = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - dy).a;
                half aU = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + dy).a;
                half minNeighbor = min(min(aL, aR), min(aD, aU));
                return saturate((centerAlpha - minNeighbor) * 1.5);
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half4 baseCol = tex * input.color;
                if (baseCol.a <= 0.004h) discard;

                // Sample normal map or synthesize subtle volumetric pillow normal facing -Z (camera)
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpScale);
                // Sprite quad faces -Z in world space (camera at negative Z looking toward +Z)
                float3 normalWS = normalize(float3(normalTS.x, normalTS.y, -abs(normalTS.z)));
                float3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);

                // Ambient SH + floor so pixel art never crushes to unreadable pure black on gameplay plane
                half3 ambient = max(SampleSH(normalWS), half3(_AmbientMin, _AmbientMin * 1.05h, _AmbientMin * 1.18h));
                half3 totalLight = ambient;
                half3 rimAccum = half3(0, 0, 0);
                half edgeMask = SamplePixelEdgeMask(input.uv, tex.a);

                // Main directional light
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half mainNdotL = saturate(dot(normalWS, mainLight.direction) * 0.65h + 0.35h);
                half3 mainRadiance = mainLight.color * (mainLight.distanceAttenuation * mainLight.shadowAttenuation);
                totalLight += mainRadiance * mainNdotL;

                // Additional point/spot lights (the primary practical lights of our 2.5D rooms!)
                #ifdef _ADDITIONAL_LIGHTS
                uint pixelLightCount = GetAdditionalLightsCount();
                for (uint lightIndex = 0u; lightIndex < pixelLightCount; ++lightIndex)
                {
                    Light light = GetAdditionalLight(lightIndex, input.positionWS, half4(1,1,1,1));
                    half atten = light.distanceAttenuation * light.shadowAttenuation;
                    // Wrapped diffuse so 2D sprites receive warm wrap-around volume from nearby 3D point/spot lights
                    half ndotl = saturate(dot(normalWS, light.direction) * 0.6h + 0.4h);
                    half3 radiance = light.color * atten;
                    totalLight += radiance * ndotl;

                    // Rim light contribution when backlit or side-lit on pixel silhouette edges
                    half sideBack = saturate(1.0h - saturate(dot(viewDirWS, -light.direction)) * 0.5h);
                    rimAccum += radiance * (edgeMask * sideBack * _RimStrength);
                }
                #endif

                // Subtle constant silhouette rim for readability against dark backgrounds (art-bible §9)
                half fresnel = pow(1.0h - saturate(abs(dot(normalWS, viewDirWS))), _RimPower);
                rimAccum += _RimColor.rgb * (edgeMask * 0.22h + fresnel * 0.12h) * _RimStrength;

                half3 litRgb = baseCol.rgb * totalLight + rimAccum;

                // Emissive mask (Kitty's #4ECDC4 eyes/collar, Robot sensors, terminal glows, electric baton)
                half3 emisTex = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uv).rgb;
                litRgb += emisTex * _EmissionColor.rgb;

                // Atmospheric depth fog
                litRgb = MixFog(litRgb, input.fogFactor);

                return half4(litRgb, baseCol.a);
            }
            ENDHLSL
        }

        // ---------------------------------------------------------------------
        // Pass 2: Alpha-Clipped ShadowCaster so Dante, Kitty, Robots & Props cast real 3D shadows!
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
        // Pass 3: DepthOnly for Depth of Field (Bokeh focus on Z = 0) & SSAO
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
