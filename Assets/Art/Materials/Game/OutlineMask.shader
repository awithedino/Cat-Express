// Pass 1 of the tappable-shooter rim (Flow-Blast "Outline Mask", ported to URP; queue 2450, before the transparent number text so the text stays on top): writes stencil 1 where the shooter is and draws no colour.
// ZTest is Always, so the whole silhouette is stamped even where another object is in front of it; the fill pass is the one that is depth tested.
Shader "SandDrop/Outline Mask"
{
    Properties
    {
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 8
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+450" }
        Pass
        {
            Name "Outline Mask"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZTest [_ZTest]
            ZWrite Off
            ColorMask 0

            Stencil
            {
                Ref 1
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 frag(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
