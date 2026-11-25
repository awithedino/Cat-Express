// The sand inside the glass shooter (WP10c), and, with _Mode = 1, the legs.
//
// Mode 0 (sand): the shell mesh pushed inwards by _Inset and cut by a HEIGHT FIELD in world space (not a flat plane): a level plane at the box centre +
// scale x lerp(_FillMin, _FillMax, _Fill), tilted by the slosh slope (_TiltX/_TiltZ), plus a relief that makes it look like the top of a heap of sand:
//   * a heap when the box is full and a dish once it is draining (_Heap, _Dish: the sand is taken from the middle),
//   * a slow uneven swell fixed per shooter by _Seed (_Unevenness),
//   * a ripple that every shot kicks and that travels out from the middle (_Wobble, set per shooter by ShooterView and decaying there; _RippleFreq, _RippleSpeed).
// _Fill, _TiltX/_TiltZ, _Wobble and _Seed come from a MaterialPropertyBlock per shooter. Pass "Sand" draws the front faces below the surface; pass "Cap"
// draws the back faces below the surface, which is what you see through the cut: the top of the sand. Its position is found by intersecting the view ray with
// the level plane, so its grain, relief, normal and (inside the footprint, _BoxHalf/_BoxCorner) its depth belong to the surface, not to the far wall. The grain is Sand.png projected on the box (triplanar, in the
// shell's own space so it sticks to the box) at two scales, plus a sparkle on the brightest grains. A darker band under the surface marks the top.
//
// Mode 1 (legs): the character mesh with everything on the far side of _LegCut along mesh axis _LegAxis discarded (the numbers were found with a sweep
// render), so only the legs and feet remain under the glass box. The box part of that mesh would otherwise show through the glass.
Shader "SandDrop/Shooter Sand"
{
    Properties
    {
        _BaseColor ("Sand Colour", Color) = (0.75, 0.1, 0.1, 1)
        _GrainTex ("Grain (Sand.png)", 2D) = "white" {}
        _GrainScale ("Grain Repeats Across The Box", Float) = 10
        _GrainStrength ("Grain Strength", Range(0, 1)) = 0.6
        _GrainContrast ("Grain Contrast (stretches the texture's own contrast)", Range(0, 12)) = 3
        _FineGrain ("Fine Grain Share (second, 3x finer layer)", Range(0, 1)) = 0.5
        _Sparkle ("Sparkle On The Brightest Grains", Range(0, 1)) = 0.3
        _Ambient ("Ambient Light", Range(0, 1)) = 0.6
        _SurfaceColor ("Top Surface Tint (multiplies the colour)", Color) = (1.18, 1.18, 1.18, 1)
        _BandColor ("Band Under The Surface (multiplies the colour)", Color) = (0.78, 0.78, 0.78, 1)
        _BandWidth ("Band Width (box units)", Range(0, 0.4)) = 0.08
        [Header(Surface relief in box units)]
        _Heap ("Heap Height When Full", Range(0, 0.1)) = 0.035
        _Dish ("Dish Depth While Draining", Range(0, 0.1)) = 0.03
        _Unevenness ("Slow Unevenness", Range(0, 0.05)) = 0.012
        _RippleFreq ("Ripple Waves Across The Box", Float) = 28
        _RippleSpeed ("Ripple Speed", Float) = 16
        [Header(Box fit)]
        _Inset ("Inset From The Glass (mesh units)", Range(0, 0.15)) = 0.04
        _FillMin ("Floor Of The Sand (mesh units from the centre)", Float) = -0.41
        _FillMax ("Top Of The Box (mesh units from the centre)", Float) = 0.43
        _BoxHalf ("Shell Half Size (mesh units, for the top's depth)", Float) = 0.45
        _BoxCorner ("Shell Corner Radius (mesh units, for the top's depth)", Float) = 0.1
        [Header(Per shooter from code)]
        _Fill ("Fill", Range(0, 1)) = 1
        _TiltX ("Slosh Slope X", Float) = 0
        _TiltZ ("Slosh Slope Z", Float) = 0
        _Wobble ("Ripple Height (box units)", Float) = 0
        _Seed ("Seed", Float) = 0
        [Header(Legs)]
        [Toggle] _Mode ("Legs Mode", Float) = 0
        _LegAxis ("Legs: Mesh Axis That Points Up (0 x, 1 y, 2 z)", Float) = 1
        _LegKeep ("Legs: Keep 1 = Above The Cut, -1 = Below", Float) = -1
        _LegCut ("Legs: Cut Position On That Axis (mesh units)", Float) = -0.1
        _BoxBottomY ("Legs: World Height Of The Box Bottom (set from code)", Float) = 10000
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull of the main pass (legs use Off so the end cut at the box bottom looks closed)", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_GrainTex); SAMPLER(sampler_GrainTex);

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _SurfaceColor;
            half4 _BandColor;
            float4 _GrainTex_ST;
            float _GrainScale;
            float _GrainStrength;
            float _GrainContrast;
            float _FineGrain;
            float _Sparkle;
            float _Ambient;
            float _BandWidth;
            float _Heap;
            float _Dish;
            float _Unevenness;
            float _RippleFreq;
            float _RippleSpeed;
            float _Inset;
            float _FillMin;
            float _FillMax;
            float _BoxHalf;
            float _BoxCorner;
            float _Fill;
            float _TiltX;
            float _TiltZ;
            float _Wobble;
            float _Seed;
            float _Mode;
            float _LegCut;
            float _LegAxis;
            float _LegKeep;
            float _BoxBottomY;
        CBUFFER_END

        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
            float3 meshPos : TEXCOORD2;
            float3 meshNormal : TEXCOORD3;
        };

        Varyings vert(Attributes input)
        {
            Varyings output;
            float3 positionOS = input.positionOS.xyz;
            if (_Mode < 0.5) positionOS -= input.normalOS * _Inset;
            output.meshPos = input.positionOS.xyz;
            output.meshNormal = input.normalOS;
            output.positionWS = TransformObjectToWorld(positionOS);
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            return output;
        }

        float3 BoxCentre() { return float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23); }
        float BoxScale() { return length(float3(unity_ObjectToWorld._m00, unity_ObjectToWorld._m10, unity_ObjectToWorld._m20)); }

        // World height of the level plane at the box centre (before tilt and relief).
        float PlaneY()
        {
            return BoxCentre().y + BoxScale() * lerp(_FillMin, _FillMax, _Fill);
        }

        // World height of the sand surface above/below the plane point (x, z): tilt + heap or dish + slow swell + the ripple of the last shots.
        float SurfaceHeight(float2 xz)
        {
            float3 centre = BoxCentre();
            float s = BoxScale();
            float2 u = (xz - centre.xz) / s;                              // box units from the middle
            float r = length(u);
            float tilt = (xz.x - centre.x) * _TiltX + (xz.y - centre.z) * _TiltZ;
            float heap = lerp(-_Dish, _Heap, smoothstep(0.8, 1.0, _Fill)) * (1.0 - saturate(r / 0.5) * saturate(r / 0.5));
            float swell = _Unevenness * (sin(u.x * 7.0 + _Seed) * sin(u.y * 6.3 + _Seed * 1.7) + 0.5 * sin(u.x * 13.1 + u.y * 9.7 + _Seed * 2.3));
            float ripple = _Wobble * sin(r * _RippleFreq - _Time.y * _RippleSpeed) * saturate(1.2 - r * 2.0);
            // Tilt and relief may only move the surface by a share of the sand's own depth, so a low level stays a covered, slightly uneven layer instead of
            // digging through the floor of the box (that left a hole in the middle) or leaving a bare side when the box tilts.
            float depth = s * (_FillMax - _FillMin) * _Fill;
            float deviation = clamp(tilt + (heap + swell + ripple) * s, -0.4 * depth, 0.4 * depth);
            float y = PlaneY() + deviation;
            return y - (1.0 - step(0.0005, _Fill)) * 100.0;               // empty: everything is above the surface
        }

        float3 SurfaceNormal(float2 xz)
        {
            float e = 0.02 * BoxScale();
            float hx = SurfaceHeight(xz + float2(e, 0)) - SurfaceHeight(xz - float2(e, 0));
            float hz = SurfaceHeight(xz + float2(0, e)) - SurfaceHeight(xz - float2(0, e));
            return normalize(float3(-hx / (2.0 * e), 1.0, -hz / (2.0 * e)));
        }

        half3 Lit(float3 normalWS, half3 albedo)
        {
            Light light = GetMainLight();
            half halfLambert = saturate(dot(normalize(normalWS), light.direction) * 0.5h + 0.5h);
            return albedo * (_Ambient + (1.0h - _Ambient) * halfLambert * light.color);
        }

        half SampleGrain(float2 uv) { return SAMPLE_TEXTURE2D(_GrainTex, sampler_GrainTex, uv).r; }
        float2 Rotate(float2 p) { return float2(p.x * 0.8253 - p.y * 0.5646, p.x * 0.5646 + p.y * 0.8253); }       // 34 degrees

        // Triplanar grain in the shell's own space (sticks to the box), two scales; returns a brightness around 1.
        half GrainTriplanar(float3 p, float3 n)
        {
            float3 w = abs(n); w /= (w.x + w.y + w.z + 1e-4);
            float3 q = p * _GrainScale;
            half coarse = SampleGrain(q.zy) * w.x + SampleGrain(q.xz) * w.y + SampleGrain(q.xy) * w.z;
            float3 f = q * 3.1 + 0.37;
            f.xy = Rotate(f.xy); f.yz = Rotate(f.yz);      // a turned second layer breaks up the regular look of the texture
            half fine = SampleGrain(f.zy) * w.x + SampleGrain(f.xz) * w.y + SampleGrain(f.xy) * w.z;
            return lerp(coarse, fine, _FineGrain);
        }

        float Hash3(float3 c) { return frac(sin(dot(c, float3(12.9898, 78.233, 37.719))) * 43758.5453); }

        // Sand.png is a pale, low-contrast pixel noise (about 0.7 to 1.0), so its deviation from its average is stretched (_GrainContrast) before it
        // darkens or lightens the colour; rare single bright specks (hash on a fine grid) give the sparkle.
        half3 ApplyGrain(half3 albedo, half grain, float3 cell)
        {
            half3 grained = albedo * saturate(1.0h + (grain - 0.9h) * _GrainContrast * _GrainStrength);
            float randomGrain = Hash3(floor(cell));                 // every grain a slightly different brightness: salt and pepper
            grained *= lerp(1.0h, 0.78h + 0.44h * randomGrain, _GrainStrength);
            grained += step(0.97, Hash3(floor(cell * 0.5) + 7.0)) * _Sparkle * 0.5h;
            return grained;
        }
        ENDHLSL

        Pass
        {
            Name "Sand"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            half4 frag(Varyings input) : SV_Target
            {
                half3 albedo = _BaseColor.rgb;
                if (_Mode > 0.5)
                {
                    float up = _LegAxis < 0.5 ? input.meshPos.x : (_LegAxis < 1.5 ? input.meshPos.y : input.meshPos.z);
                    clip((up - _LegCut) * _LegKeep);
                    clip(_BoxBottomY - input.positionWS.y);          // nothing of the legs above the bottom of the glass box
                    return half4(Lit(input.normalWS, albedo), 1);
                }
                float surfaceY = SurfaceHeight(input.positionWS.xz);
                clip(surfaceY - input.positionWS.y);
                albedo = ApplyGrain(albedo, GrainTriplanar(input.meshPos, input.meshNormal), input.meshPos * _GrainScale * 6.0);
                float band = saturate((surfaceY - input.positionWS.y) / max(1e-4, BoxScale() * _BandWidth));
                // The shell's own top face (a full box) is the top of the sand: no darker band there, the same light tint as the cap.
                half topFace = smoothstep(0.6h, 0.9h, (half)input.meshNormal.y);
                albedo *= lerp(lerp(_BandColor.rgb, half3(1, 1, 1), band), _SurfaceColor.rgb, topFace);
                return half4(Lit(input.normalWS, albedo), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Cap"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            half4 frag(Varyings input, out float depth : SV_Depth) : SV_Target
            {
                depth = input.positionCS.z;                                   // the far wall's own depth, unless the surface point below replaces it
                if (_Mode > 0.5) { clip(-1); return 0; }
                clip(SurfaceHeight(input.positionWS.xz) - input.positionWS.y);
                // Where the view ray meets the level plane: that point is on the visible top of the sand.
                float3 rayDir = normalize(input.positionWS - _WorldSpaceCameraPos);
                float t = (PlaneY() - _WorldSpaceCameraPos.y) / min(rayDir.y, -1e-3);
                float2 top = _WorldSpaceCameraPos.xz + rayDir.xz * t;
                float s = BoxScale();
                float2 u = (top - BoxCentre().xz) / s;
                half grain = lerp(SampleGrain(u * _GrainScale), SampleGrain(Rotate(u * _GrainScale * 3.1 + 0.37)), _FineGrain);
                half3 albedo = ApplyGrain(_BaseColor.rgb * _SurfaceColor.rgb, grain, float3(u * _GrainScale * 6.0, 0.5));
                // Write the depth of the sand surface, not of the far wall, so anything inside the box below the surface (the Shadow2 blob in the Sit
                // pose, the legs, FX) is hidden by the top. Only where that point is inside the sand's footprint (rounded box minus the inset): elsewhere
                // the ray meets the surface height outside the box, in front of a side wall, and the top would cover that wall.
                float3 surfaceWS = _WorldSpaceCameraPos + rayDir * ((SurfaceHeight(top) - _WorldSpaceCameraPos.y) / min(rayDir.y, -1e-3));
                float2 q = abs(TransformWorldToObject(surfaceWS).xz) - (_BoxHalf - _BoxCorner);
                float outside = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - _BoxCorner;
                if (outside < -(_Inset + 0.005))
                {
                    float4 surfaceCS = TransformWorldToHClip(surfaceWS);
                    depth = surfaceCS.z / surfaceCS.w;
                    #if !UNITY_REVERSED_Z
                    depth = depth * 0.5 + 0.5;                                // OpenGL: clip z runs -1..1, the depth buffer 0..1
                    #endif
                }
                return half4(Lit(SurfaceNormal(top), albedo), 1);
            }
            ENDHLSL
        }
    }
}
