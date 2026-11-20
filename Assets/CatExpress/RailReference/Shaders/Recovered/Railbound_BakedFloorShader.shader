Shader "Railbound/BakedFloorShader" {
	Properties {
		_MainTex ("Texture", 2D) = "white" {}
		_NoiseTex ("Noise Texture", 2D) = "white" {}
		_OuterWaterColor ("Outer Water Color", Vector) = (1,1,1,1)
		_WaveColor ("Wave Color", Vector) = (1,1,1,1)
		_WaveValue ("Wave Value", Float) = 0.5
		_WaveWidthMax ("Wave Width Max", Float) = 0.06
		_WaveWidthMin ("Wave Width Min", Float) = 0.5
		_WaveOffset ("Wave Offset", Range(0, 0.1)) = 0
		_NoiseScale ("Noise Scale", Float) = 1
		_PerlinTexStrength ("PerlinTex Strength", Range(0, 1)) = 0.25
		_WaveMaxSize ("Wave Max Size", Range(0, 0.4)) = 0.2
		_WaveSpeed ("Wave Speed", Range(0, 10)) = 1
		[PerRendererData] _Water ("Is Water Level?", Range(0, 1)) = 1
	}
	//DummyShaderTextExporter
	SubShader{
		Tags { "RenderType"="Opaque" }
		LOD 200

		Pass
		{
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag

			float4x4 unity_ObjectToWorld;
			float4x4 unity_MatrixVP;
			float4 _MainTex_ST;

			struct Vertex_Stage_Input
			{
				float4 pos : POSITION;
				float2 uv : TEXCOORD0;
			};

			struct Vertex_Stage_Output
			{
				float2 uv : TEXCOORD0;
				float4 pos : SV_POSITION;
			};

			Vertex_Stage_Output vert(Vertex_Stage_Input input)
			{
				Vertex_Stage_Output output;
				output.uv = (input.uv.xy * _MainTex_ST.xy) + _MainTex_ST.zw;
				output.pos = mul(unity_MatrixVP, mul(unity_ObjectToWorld, input.pos));
				return output;
			}

			Texture2D<float4> _MainTex;
			SamplerState sampler_MainTex;

			struct Fragment_Stage_Input
			{
				float2 uv : TEXCOORD0;
			};

			float4 frag(Fragment_Stage_Input input) : SV_TARGET
			{
				return _MainTex.Sample(sampler_MainTex, input.uv.xy);
			}

			ENDHLSL
		}
	}
}