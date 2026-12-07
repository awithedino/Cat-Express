Shader "CatExpress/Toon/Cliff Triplanar"
{
    Properties
    {
        _BaseMap ("Rock Texture", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _HColor ("Highlight Color", Color) = (1, 0.99, 0.96, 1)
        _SColor ("Shadow Color", Color) = (0.44, 0.37, 0.44, 1)
        _RampThreshold ("Ramp Threshold", Range(0, 1)) = 0.60
        _RampSmoothing ("Ramp Smoothing", Range(0.001, 1)) = 0.14
        _IndirectIntensity ("Indirect Intensity", Range(0, 1)) = 0.22
        _TriplanarScale ("Triplanar Scale", Float) = 0.75
        _TriplanarSharpness ("Triplanar Sharpness", Range(1, 12)) = 4.0
        _TextureStrength ("Texture Strength", Range(0, 1)) = 0.55
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _HColor;
                half4 _SColor;
                half _RampThreshold;
                half _RampSmoothing;
                half _IndirectIntensity;
                float _TriplanarScale;
                half _TriplanarSharpness;
                half _TextureStrength;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half3 SampleTriplanar(float3 posWS, float3 normalWS)
            {
                float3 blend = pow(abs(normalWS), _TriplanarSharpness);
                blend /= max(dot(blend, 1.0), 1e-4);

                float2 uvX = posWS.zy * _TriplanarScale;
                float2 uvY = posWS.xz * _TriplanarScale;
                float2 uvZ = posWS.xy * _TriplanarScale;

                half3 texX = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvX).rgb;
                half3 texY = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvY).rgb;
                half3 texZ = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvZ).rgb;

                return texX * blend.x + texY * blend.y + texZ * blend.z;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 normalWS = normalize(input.normalWS);
                half3 texSample = SampleTriplanar(input.positionWS, normalWS);
                half3 detail = lerp(half3(1.0, 1.0, 1.0), texSample, _TextureStrength);
                half3 albedo = _BaseColor.rgb * detail;

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half ndotl = saturate(dot(normalWS, mainLight.direction)) * mainLight.shadowAttenuation;
                half halfSmooth = _RampSmoothing * 0.5h;
                half ramp = smoothstep(_RampThreshold - halfSmooth, _RampThreshold + halfSmooth, ndotl);

                half3 toonLight = mainLight.color * lerp(_SColor.rgb, _HColor.rgb, ramp);
                half3 indirect = SampleSH(normalWS) * _IndirectIntensity;
                return half4(albedo * (toonLight + indirect), 1.0h);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
