Shader "Unlit/RiverShader" {
	Properties {
		_PerlinNoise ("Octave Perlin", 2D) = "white" {}
		_SmoothPerlin ("Smooth Perlin", 2D) = "white" {}
		_FlowMap ("Flow Map", 2D) = "white" {}
		_WaterST ("Water Tiling&Offset", Vector) = (1,1,0,0)
		_SandST ("Sand Tiling&Offset", Vector) = (1,1,0,0)
		_WaterColor ("Water Color", Vector) = (1,1,1,1)
		_FoamColor1 ("Foam Color 1", Vector) = (1,1,1,1)
		_SandColor ("Sand Color", Vector) = (1,1,1,1)
		_NoiseCutoff1 ("Noise 1 Cutoff", Float) = 0.7
		_ScrollSpeed1 ("Scroll Speed 1", Float) = 0.5
		_FlowMapStrength ("Flow Map Strength", Range(0, 1)) = 0
		_GradientCutOff ("Gradient CutOff", Range(0, 1)) = 0
		_GradientOffset ("Gradient Offset", Range(0, 1)) = 0
		_SandGradientCutOff ("Sand Gradient CutOff", Range(0, 1)) = 0
		_SandGradientOffset ("Sand Gradient Offset", Range(0, 1)) = 0
		_Strength ("Strength", Range(0, 2)) = 1
		_ShadeScale ("Shade Scale", Range(1, 3)) = 1.2
	}
	//DummyShaderTextExporter
	SubShader{
		Tags { "RenderType" = "Opaque" }
		LOD 200

		Pass
		{
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag

			float4x4 unity_ObjectToWorld;
			float4x4 unity_MatrixVP;

			struct Vertex_Stage_Input
			{
				float4 pos : POSITION;
			};

			struct Vertex_Stage_Output
			{
				float4 pos : SV_POSITION;
			};

			Vertex_Stage_Output vert(Vertex_Stage_Input input)
			{
				Vertex_Stage_Output output;
				output.pos = mul(unity_MatrixVP, mul(unity_ObjectToWorld, input.pos));
				return output;
			}

			float4 frag(Vertex_Stage_Output input) : SV_TARGET
			{
				return float4(1.0, 1.0, 1.0, 1.0); // RGBA
			}

			ENDHLSL
		}
	}
}