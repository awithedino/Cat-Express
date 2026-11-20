Shader "CatExpress/Painted Steel"
{
    Properties
    {
        _BaseColor("Paint", Color) = (0.27, 0.55, 0.78, 1)
        _ShadeColor("Shadow Tint", Color) = (0.55, 0.57, 0.68, 1)
        _EdgeColor("Edge Tint", Color) = (0.25, 0.22, 0.26, 1)
        _BeltColor("Belt Stripe", Color) = (0.81, 0.90, 0.93, 1)
        _ChassisColor("Underbody", Color) = (0.19, 0.17, 0.20, 1)
        _HeightZones("Mesh Z, Min / Max / Underbody / Belt Width", Vector) = (0, 1, 0, 0)
        _BeltPosition("Belt Height", Range(0, 1)) = 0.6
        _PaintSaturation("Paint Saturation", Range(0, 1.5)) = 1
        _Matte("Paint Brightness", Range(0, 1)) = 0.88
        _BadgeColor("Roof Badge", Color) = (0.27, 0.55, 0.78, 1)
        _BadgeBounds("Badge Center XY and Radius XY in Mesh Space", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadeColor;
                half4 _EdgeColor;
                half4 _BeltColor;
                half4 _ChassisColor;
                float4 _HeightZones;
                half4 _BadgeColor;
                float4 _BadgeBounds;
                half _BeltPosition;
                half _PaintSaturation;
                half _Matte;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float3 meshPosition : TEXCOORD2;
                half fog : TEXCOORD3;
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                float4 screenPosition : TEXCOORD4;
                #endif
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.meshPosition = input.positionOS.xyz;
                output.fog = ComputeFogFactor(position.positionCS.z);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                output.screenPosition = ComputeScreenPos(position.positionCS);
                #endif
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half3 normal = NormalizeNormalPerPixel(input.normalWS);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                Light light = GetMainLight(input.screenPosition);
                #else
                Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                #endif
                half diffuse = smoothstep(0.19, 0.24, dot(normal, light.direction));
                half3 shade = lerp(_ShadeColor.rgb, 1.0h, diffuse * light.shadowAttenuation);
                half luminance = Luminance(_BaseColor.rgb);
                half3 paint = saturate(lerp(luminance.xxx, _BaseColor.rgb, _PaintSaturation));
                float meshHeight = (input.meshPosition.z - _HeightZones.x) / max(_HeightZones.y - _HeightZones.x, 0.00001);
                float aa = max(fwidth(meshHeight), 0.001);
                half belt = 1.0h - smoothstep(_HeightZones.w, _HeightZones.w + aa, abs(meshHeight - _BeltPosition));
                paint = lerp(paint, _BeltColor.rgb, belt * step(0.001, _HeightZones.w));
                half chassis = (1.0h - smoothstep(_HeightZones.z - aa, _HeightZones.z + aa, meshHeight)) * step(0.001, _HeightZones.z);
                paint = lerp(paint, _ChassisColor.rgb, chassis);
                if (_BadgeBounds.z > 0)
                {
                    float2 badge = (input.meshPosition.xy - _BadgeBounds.xy) / _BadgeBounds.zw;
                    float radius = length(badge);
                    float feather = max(fwidth(radius), 0.01);
                    half onRoof = smoothstep(0.45, 0.65, dot(normal, TransformObjectToWorldDir(float3(0, 0, 1))));
                    half border = 1.0h - smoothstep(1.0 - feather, 1.0 + feather, radius);
                    half fill = 1.0h - smoothstep(0.73 - feather, 0.73 + feather, radius);
                    paint = lerp(paint, _BeltColor.rgb, border * onRoof);
                    paint = lerp(paint, _BadgeColor.rgb, fill * onRoof);
                }
                half facing = saturate(dot(normal, GetWorldSpaceNormalizeViewDir(input.positionWS)));
                half edge = smoothstep(0.02, 0.22, facing);
                half3 color = paint * shade * _Matte * lerp(_EdgeColor.rgb, 1.0h, edge);
                return half4(MixFog(color, input.fog), 1.0h);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
    FallBack Off
}
