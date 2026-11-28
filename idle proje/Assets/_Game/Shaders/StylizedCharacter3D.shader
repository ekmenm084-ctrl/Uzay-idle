Shader "AstroCore/StylizedCharacter3D"
{
    Properties
    {
        _BaseColor ("Base Tint", Color) = (1, 1, 1, 1)
        _AmbientFloor ("Studio Ambient Floor", Range(0.0, 0.7)) = 0.36
        _RimStrength ("Subtle Rim Light", Range(0.0, 0.6)) = 0.16
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _AmbientFloor;
                half _RimStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  color      : COLOR;      // rgb = albedo, a = smoothness
                float2 uv2        : TEXCOORD1;  // x = emission, y = metallic
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                half4  color      : COLOR;
                float2 matProps   : TEXCOORD2;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS   = normInputs.normalWS;
                OUT.color      = IN.color;
                OUT.matProps   = IN.uv2;
                return OUT;
            }

            half3 EvalStylizedLight(half3 albedo, half smoothness, half metallic, float3 N, float3 V, float3 L, half3 lightColor, half atten)
            {
                half ndotl = saturate(dot(N, L));
                // Soft wrap diffuse for Pixar / vinyl-toy studio look
                half wrapDiff = saturate(( dot(N, L) + 0.22h ) / 1.22h);
                half3 diffColor = albedo * (1.0h - metallic * 0.65h);

                float3 H = SafeNormalize(L + V);
                half ndoth = saturate(dot(N, H));
                half specPow = exp2(3.0h + smoothness * 7.5h);
                half specNorm = (specPow + 2.0h) * 0.035h * smoothness;
                half3 specTint = lerp(half3(1.0h, 1.0h, 1.0h), albedo, metallic);
                half3 spec = specTint * (pow(ndoth, specPow) * specNorm * ndotl);

                return (diffColor * wrapDiff + spec) * lightColor * atten;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = SafeNormalize(IN.normalWS);
                float3 V = GetWorldSpaceNormalizeViewDir(IN.positionWS);

                half3 albedo = IN.color.rgb * _BaseColor.rgb;
                half smoothness = saturate(IN.color.a);
                half emission = max(0.0h, IN.matProps.x);
                half metallic = saturate(IN.matProps.y);

                // Warm top / cool bottom studio hemisphere ambient
                half skyT = N.y * 0.5h + 0.5h;
                half3 hemiAmbient = lerp(half3(0.68h, 0.74h, 0.88h), half3(1.02h, 1.00h, 0.98h), skyT) * _AmbientFloor;
                half3 totalLight = albedo * hemiAmbient;

                // Main directional light
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                totalLight += EvalStylizedLight(albedo, smoothness, metallic, N, V, mainLight.direction, mainLight.color, mainLight.distanceAttenuation * mainLight.shadowAttenuation);

                // Additional point/spot studio lights (used in 3D Character Select stage!)
                #ifdef _ADDITIONAL_LIGHTS
                uint lightCount = GetAdditionalLightsCount();
                for (uint li = 0u; li < lightCount; ++li)
                {
                    Light addLight = GetAdditionalLight(li, IN.positionWS);
                    totalLight += EvalStylizedLight(albedo, smoothness, metallic, N, V, addLight.direction, addLight.color, addLight.distanceAttenuation * addLight.shadowAttenuation);
                }
                #endif

                // Gentle studio rim highlight
                half fresnel = pow(1.0h - saturate(dot(N, V)), 3.2h);
                totalLight += albedo * (fresnel * _RimStrength * (0.4h + 0.6h * skyT));

                // Emissive glow (visors, headlamps, cyan holopad, golden crystal, lantern)
                totalLight += IN.color.rgb * emission;

                return half4(totalLight, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }
    }
}
