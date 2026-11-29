// Converted from ripped GLES3 output back to URP HLSL (machine-translated; u_xlat* names are from the decompiler).
// Original shader name/GUID preserved. Built against Unity 6 URP (Core.hlsl + Lighting.hlsl).
Shader "Gilla/ApeFur"
{
    Properties
    {
        _BaseMap ("Fur Texture", 2D) = "white" { }
        [NoScaleOffset] _MainTex ("Main Tex (unused, holds generated fur map)", 2D) = "white" { }
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.08
        [Header(Outline)] _OutlineColor ("Outline Colour", Color) = (1,1,1,1)
        _EdgeWidth ("Outline Width", Range(0.02, 0.7)) = 0.25
        _RimSide ("Outline Side, as you see it (x right, y up)", Vector) = (1,0.3,0,0)
        _RimReach ("How Far Round It Reaches (higher = less of the outline)", Range(-0.9, 0.9)) = 0.15
        _StainMap ("What's Landed On It (GillaStains)", 2D) = "black" { }
    }

    SubShader
    {
        Tags { "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap);  SAMPLER(sampler_BaseMap);
            TEXTURE2D(_StainMap); SAMPLER(sampler_StainMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4  _BaseColor;
                half   _Smoothness;
                half4  _OutlineColor;
                half   _EdgeWidth;
                float4 _RimSide;
                half   _RimReach;
                float4 _StainMap_ST;
            CBUFFER_END
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;   
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                half3  ambient    : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS   = TransformObjectToWorldNormal(input.normalOS);
                output.uv         = TRANSFORM_TEX(input.uv, _BaseMap);
                output.ambient    = SampleSH(output.normalWS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 normalWS = normalize(input.normalWS);
                float3 viewWS   = normalize(GetCameraPositionWS() - input.positionWS);
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                float2 stainUV = input.uv / max(_BaseMap_ST.xy, 1e-4);      
                stainUV = stainUV * _StainMap_ST.xy + _StainMap_ST.zw;
                half3 stain = SAMPLE_TEXTURE2D(_StainMap, sampler_StainMap, stainUV).rgb;
                half stainMask = saturate(max(stain.r, max(stain.g, stain.b)));
                albedo = lerp(albedo, stain, stainMask);
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half ndl = saturate(dot(normalWS, mainLight.direction));
                half3 diffuse = albedo * (mainLight.color * (ndl * mainLight.shadowAttenuation * mainLight.distanceAttenuation)
                                          + input.ambient);
                float3 halfDir = normalize(mainLight.direction + viewWS);
                half specPower = exp2(10.0 * _Smoothness + 1.0);
                half spec = pow(saturate(dot(normalWS, halfDir)), specPower) * _Smoothness;
                half3 color = diffuse + mainLight.color * spec * mainLight.shadowAttenuation;
                half ndv = saturate(dot(normalWS, viewWS));
                half rim = 1.0 - smoothstep(_EdgeWidth * 0.8, _EdgeWidth, ndv);
                float3 normalVS = mul((float3x3)UNITY_MATRIX_V, normalWS);
                float2 side = normalize(_RimSide.xy + 1e-5);
                half sideDot = dot(normalize(normalVS.xy + 1e-5), side);
                half sideMask = smoothstep(_RimReach - 0.1, _RimReach + 0.1, sideDot);
                color = lerp(color, _OutlineColor.rgb, saturate(rim * sideMask) * _OutlineColor.a);
                return half4(color, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            struct AttributesS { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct VaryingsS   { float4 positionCS : SV_POSITION; };

            VaryingsS vertShadow(AttributesS input)
            {
                VaryingsS output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS   = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirWS = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirWS));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                output.positionCS = positionCS;
                return output;
            }
            half4 fragShadow(VaryingsS input) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
