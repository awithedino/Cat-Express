// Pass 2 of the tappable-shooter rim (Flow-Blast "Outline Fill", ported to URP): the mesh drawn again, pushed outwards along its normals in VIEW space by
// (view depth x width / 1000) so the rim keeps about the same thickness on screen at any distance, only where the mask pass did not stamp stencil 1.
// That leaves a ring around the silhouette. The body mesh already has smooth normals (no split hard edges), so no extra smooth-normal data is needed.
Shader "SandDrop/Outline Fill"
{
    Properties
    {
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
        _OutlineColor ("Outline Colour", Color) = (0, 0, 0, 1)
        _OutlineWidth ("Outline Width (thousandths of the view depth)", Range(0, 10)) = 3
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+460" }
        Pass
        {
            Name "Outline Fill"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZTest [_ZTest]
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB

            Stencil
            {
                Ref 1
                Comp NotEqual
            }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 positionVS = TransformWorldToView(TransformObjectToWorld(input.positionOS.xyz));
                float3 normalVS = normalize(TransformWorldToViewDir(TransformObjectToWorldNormal(input.normalOS), false));
                output.positionCS = TransformWViewToHClip(positionVS + normalVS * -positionVS.z * _OutlineWidth / 1000.0);
                return output;
            }

            half4 frag(Varyings input) : SV_Target { return _OutlineColor; }
            ENDHLSL
        }
    }
}
