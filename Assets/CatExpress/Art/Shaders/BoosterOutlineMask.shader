Shader "CatExpress/UI/BoosterOutlineMask"
{
    Properties
    {
        _Width ("Width in World Units", Range(0, 0.08)) = 0.028
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-50" }

        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ColorMask 0
            ZWrite Off
            ZTest LEqual
            Offset -1, -1

            Stencil
            {
                Ref 64
                Comp Always
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Width;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            float4 Vertex(Attributes input) : SV_POSITION
            {
                float3 position = TransformObjectToWorld(input.positionOS);
                float3 normal = TransformObjectToWorldNormal(input.normalOS);
                return TransformWorldToHClip(position + normal * _Width);
            }

            half4 Fragment() : SV_Target
            {
                return half4(0, 0, 0, 0);
            }
            ENDHLSL
        }
    }
}
