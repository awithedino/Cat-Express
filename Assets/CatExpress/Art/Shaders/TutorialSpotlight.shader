Shader "CatExpress/UI/TutorialSpotlight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
        _Feather ("Edge Feather", Float) = 4
        _Radius ("Corner Radius", Float) = 6
        _OutlineWidth ("Outline Width", Float) = 0
        _OutlineColor ("Outline Color", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 local : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            fixed4 _Color;
            float4 _ClipRect;
            float4 _Holes[8];
            int _HoleCount;
            float _Feather;
            float _Radius;
            float _OutlineWidth;
            fixed4 _OutlineColor;
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.local = v.vertex.xy;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _Color;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float minDist = 1e6;
                [unroll] for (int h = 0; h < 8; h++)
                {
                    if (h < _HoleCount)
                    {
                        float radius = min(_Radius, min(_Holes[h].z, _Holes[h].w));
                        float2 q = abs(i.local - _Holes[h].xy) - _Holes[h].zw + radius;
                        float distance = length(max(q, 0)) + min(max(q.x, q.y), 0) - radius;
                        minDist = min(minDist, distance);
                    }
                }
                fixed4 color;
                if (_OutlineWidth > 0.01)
                {
                    float feather = max(_Feather, 0.5);
                    float innerCover = smoothstep(-feather, feather, minDist);
                    float outerCover = smoothstep(_OutlineWidth - feather, _OutlineWidth + feather, minDist);
                    float ring = saturate(innerCover - outerCover);
                    fixed4 dimCol = i.color;
                    dimCol.a *= outerCover;
                    fixed4 outCol = _OutlineColor;
                    outCol.a *= ring * saturate(i.color.a * 2.0);
                    float outA = outCol.a + dimCol.a * (1.0 - outCol.a);
                    fixed3 outRgb = outA > 0.0001
                        ? (outCol.rgb * outCol.a + dimCol.rgb * dimCol.a * (1.0 - outCol.a)) / outA
                        : dimCol.rgb;
                    color = fixed4(outRgb, outA);
                }
                else
                {
                    float cover = _HoleCount > 0 ? smoothstep(-max(_Feather, .01), 0, minDist) : 1.0;
                    color = i.color;
                    color.a *= cover;
                }
                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(i.local, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - .001);
                #endif
                return color;
            }
            ENDCG
        }
    }
}