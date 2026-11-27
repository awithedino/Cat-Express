Shader "CatExpress/MochiLit"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [Toggle(_FACE_ON)] _FaceOn("Face On", Float) = 0
        [NoScaleOffset] _FaceAtlas("Face Atlas", 2D) = "white" {}
        _FaceCells("Face Cells", Float) = 12
        _Expression("Expression", Range(0, 11)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _FACE_ON
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _FaceOn;
                float _FaceCells;
                float _Expression;
            CBUFFER_END

            TEXTURE2D(_FaceAtlas);
            SAMPLER(sampler_FaceAtlas);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 paintUV : TEXCOORD0;
                float2 maskUV : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 paintUV : TEXCOORD2;
                half mask : TEXCOORD3;
                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                    half3 vertexLight : TEXCOORD4;
                #endif
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.paintUV = input.paintUV;
                output.mask = input.maskUV.x;
                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                    output.vertexLight = VertexLighting(output.positionWS, output.normalWS);
                #endif
                return output;
            }

            half3 Diffuse(Light light, half3 normalWS)
            {
                return LightingLambert(light.color * light.distanceAttenuation, light.direction, normalWS);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 albedo = _BaseColor.rgb;
                #if defined(_FACE_ON)
                    float cell = floor(_Expression + 0.5);
                    float2 atlasUV = float2((input.paintUV.x + cell) / _FaceCells, input.paintUV.y);
                    half3 face = SAMPLE_TEXTURE2D(_FaceAtlas, sampler_FaceAtlas, atlasUV).rgb;
                    albedo = lerp(albedo, face, saturate(input.mask));
                #endif

                half3 normalWS = NormalizeNormalPerPixel(input.normalWS);
                half3 light = SampleSH(normalWS) + Diffuse(GetMainLight(), normalWS);
                #if defined(_ADDITIONAL_LIGHTS)
                    uint lightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(lightCount)
                        light += Diffuse(GetAdditionalLight(lightIndex, input.positionWS), normalWS);
                    LIGHT_LOOP_END
                #elif defined(_ADDITIONAL_LIGHTS_VERTEX)
                    light += input.vertexLight;
                #endif

                return half4(albedo * light, 1);
            }
            ENDHLSL
        }
    }
}
