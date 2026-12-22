Shader "Hidden/LifeSim/PortraitOutline"
{
	Properties
	{
		_MainTex ("Portrait", 2D) = "black" {}
		_OutlineColor ("Outline Color", Color) = (1, 1, 1, 1)
		_OutlinePixels ("Outline Pixels", Float) = 7
	}
	SubShader
	{
		Cull Off
		ZWrite Off
		ZTest Always
		Blend Off

		Pass
		{
			HLSLPROGRAM
			#pragma vertex Vertex
			#pragma fragment Fragment
			#include "UnityCG.cginc"

			#define DIRECTION_COUNT 24

			sampler2D _MainTex;
			float4 _MainTex_TexelSize;
			float4 _OutlineColor;
			float _OutlinePixels;

			struct Varyings
			{
				float4 position : SV_POSITION;
				float2 uv : TEXCOORD0;
			};

			Varyings Vertex(appdata_img input)
			{
				Varyings output;
				output.position = UnityObjectToClipPos(input.vertex);
				output.uv = input.texcoord;

				return output;
			}

			float4 Fragment(Varyings input) : SV_Target
			{
				float4 portrait = tex2D(_MainTex, input.uv);
				float outline = portrait.a;

				for (int index = 0; index < DIRECTION_COUNT; index++)
				{
					float angle = 6.2831853 * index / DIRECTION_COUNT;
					float2 offset = float2(cos(angle), sin(angle)) * _OutlinePixels * _MainTex_TexelSize.xy;
					outline = max(outline, max(tex2D(_MainTex, input.uv + offset).a, tex2D(_MainTex, input.uv + offset * 0.5).a));
				}

				float3 color = portrait.rgb + _OutlineColor.rgb * (1.0 - portrait.a);

				return float4(color, outline);
			}
			ENDHLSL
		}
	}
}
