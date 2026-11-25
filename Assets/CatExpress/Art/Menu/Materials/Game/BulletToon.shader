// The bullet's toon look (WP10c-bullet): a small rounded cube in the shooter's colour with two flat bands (lit side, shadow side tinted towards violet), a
// small hard highlight and a thin lighter rim, so it reads as a little solid piece and not as a dot of flat colour. Lit by the scene's main light, the same one
// the toon shooters use. Like "SandDrop/Bullet On Top" it ignores depth and writes none: the shots cross the frame's base plate on their way to the picture
// and a normal depth test would hide the middle of the line. Back faces are culled, so the faces of the (convex) cube never draw over each other.
// Queue Geometry+500 is after the board, the frame and the tappable rim, and just after the bullet trail (Geometry+499), so the cube covers its trail's head.
Shader "SandDrop/Bullet Toon"
{
    Properties
    {
        _BaseColor ("Colour (lit side)", Color) = (1, 1, 1, 1)
        _ShadowColor ("Shadow side: tint, times the colour", Color) = (0.6, 0.52, 0.8, 1)
        _ShadeEdge ("Where the shadow band starts (N.L)", Range(-0.5, 0.8)) = 0.1
        _ShadeSoftness ("Softness of that edge", Range(0.001, 0.3)) = 0.04
        _SpecSize ("Highlight size (1 = none)", Range(0.8, 1)) = 0.93
        _SpecStrength ("Highlight strength", Range(0, 1)) = 0.7
        _RimStrength ("Rim lightening", Range(0, 1)) = 0.2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+500" }
        Pass
        {
            Name "Bullet Toon"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZTest Always
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadowColor;
                half _ShadeEdge;
                half _ShadeSoftness;
                half _SpecSize;
                half _SpecStrength;
                half _RimStrength;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 viewWS : TEXCOORD1; };

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = p.positionCS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewWS = GetWorldSpaceViewDir(p.positionWS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                Light light = GetMainLight();
                float3 n = normalize(input.normalWS);
                float3 v = normalize(input.viewWS);
                float ndl = dot(n, light.direction);
                half lit = smoothstep(_ShadeEdge - _ShadeSoftness, _ShadeEdge + _ShadeSoftness, ndl);
                half3 lightColor = _BaseColor.rgb;
                half3 shadeColor = _BaseColor.rgb * _ShadowColor.rgb;
                half3 col = lerp(shadeColor, lightColor, lit);

                float spec = dot(n, normalize(light.direction + v));
                col = lerp(col, half3(1, 1, 1), step(_SpecSize, spec) * _SpecStrength * lit);

                float rim = 1.0 - saturate(dot(n, v));
                col = lerp(col, half3(1, 1, 1), step(0.65, rim) * _RimStrength);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
