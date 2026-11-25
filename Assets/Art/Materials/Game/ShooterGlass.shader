// The glass of the glass-box shooter (WP10c): a faint clear body, a bright fresnel rim and one diagonal highlight streak. No refraction and no grab pass
// (mobile); the sand and legs inside show through the low alpha. Drawn at queue 2900: after the opaque sand and the tappable rim (2450/2460), before the
// transparent shot-count text so the number stays readable on the front face.
// The streak is laid out in VIEW space relative to the box centre, so it stays diagonal on screen whatever way the shooter is turned.
Shader "SandDrop/Shooter Glass"
{
    Properties
    {
        _Tint ("Glass Tint", Color) = (0.88, 0.96, 1, 1)
        _Alpha ("Body Alpha", Range(0, 1)) = 0.1
        _RimColor ("Rim Colour", Color) = (1, 1, 1, 1)
        _RimPower ("Rim Power (higher = thinner rim)", Range(0.5, 8)) = 2.5
        _RimAlpha ("Rim Alpha", Range(0, 1)) = 0.6
        _HighlightColor ("Highlight Colour", Color) = (1, 1, 1, 1)
        _HighlightPos ("Highlight Position (box units, view x + 0.6 y)", Float) = -0.18
        _HighlightWidth ("Highlight Width", Range(0.01, 0.4)) = 0.07
        _HighlightStrength ("Highlight Strength", Range(0, 1)) = 0.55
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-100" }
        Pass
        {
            Name "Glass"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half4 _RimColor;
                half4 _HighlightColor;
                float _Alpha;
                float _RimPower;
                float _RimAlpha;
                float _HighlightPos;
                float _HighlightWidth;
                float _HighlightStrength;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));
                float facing = saturate(dot(normalWS, viewDirWS));
                float fresnel = pow(1.0 - facing, _RimPower);

                float3 centreWS = float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23);
                float boxScale = max(1e-4, length(float3(unity_ObjectToWorld._m00, unity_ObjectToWorld._m10, unity_ObjectToWorld._m20)));
                float3 offsetVS = (TransformWorldToView(input.positionWS) - TransformWorldToView(centreWS)) / boxScale;
                float streak = 1.0 - smoothstep(_HighlightWidth * 0.5, _HighlightWidth, abs(offsetVS.x + offsetVS.y * 0.6 - _HighlightPos));
                streak *= facing;

                half3 colour = lerp(_Tint.rgb, _RimColor.rgb, saturate(fresnel));
                colour = lerp(colour, _HighlightColor.rgb, streak);
                float alpha = saturate(_Alpha + fresnel * _RimAlpha + streak * _HighlightStrength);
                return half4(colour, alpha);
            }
            ENDHLSL
        }
    }
}
