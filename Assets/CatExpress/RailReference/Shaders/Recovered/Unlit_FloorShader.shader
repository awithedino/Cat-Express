Shader "Unlit/FloorShader" {
	Properties {
		_GlobalTilingOffset ("Global Tiling and Offset", Vector) = (1,1,0,0)
		_PerlinTilingOffset ("Perlin Tiling and Offset", Vector) = (1,1,0,0)
		[Header(Noise Steps Settings)] _Scale ("Color Noise Scale", Float) = 1
		_Scale3 ("Color Distortion Scale", Float) = 1
		_DistortionStrength ("Distortion Strength", Range(0, 10)) = 1
		[Header(Edges)] _EdgeWidth ("Edge Width", Range(0, 1)) = 0.2
		[Header(White Noise)] _WhiteNoiseOffset ("White Noise Offset", Vector) = (0,0,0,0)
		[Header(Black Noise)] _BlackNoiseOffset ("Black Noise Offset", Vector) = (0,0,0,0)
		_WaveWidth ("Wave Width", Float) = 0.05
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