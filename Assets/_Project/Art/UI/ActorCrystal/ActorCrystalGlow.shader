Shader "LifeSim/ActorCrystalGlow"
{
	Properties
	{
		_BaseColor ("Base Color", Color) = (0.13, 0.72, 0.65, 1)
		_Strength ("Strength", Range(0, 2)) = 0.9
		_Cover ("Cover", Range(0, 1)) = 0.55
	}
	SubShader
	{
		Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

		Pass
		{
			Name "Glow"
			Tags { "LightMode" = "UniversalForward" }
			Cull Off
			ZWrite Off
			ZTest LEqual
			Blend One OneMinusSrcAlpha

			HLSLPROGRAM
			#pragma vertex Vertex
			#pragma fragment Fragment
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			static const float OverlayDepthShare = 0.1;

			float4 InFrontOfScene(float4 position)
			{
				position.z = lerp(UNITY_NEAR_CLIP_VALUE * position.w, position.z, OverlayDepthShare);

				return position;
			}

			CBUFFER_START(UnityPerMaterial)
				float4 _BaseColor;
				float _Strength;
				float _Cover;
			CBUFFER_END

			struct Varyings
			{
				float4 position : SV_POSITION;
				float2 offset : TEXCOORD0;
			};

			Varyings Vertex(float3 position : POSITION)
			{
				Varyings output;
				output.position = InFrontOfScene(TransformObjectToHClip(position));
				output.offset = position.xy * 2.0;

				return output;
			}

			half4 Fragment(Varyings input) : SV_Target
			{
				float falloff = saturate(1.0 - length(input.offset));
				float glow = falloff * falloff * (0.45 + falloff * 0.9) * _Strength;
				float3 color = lerp(_BaseColor.rgb, 1.0, falloff * 0.45);

				return half4(color * glow, saturate(glow * _Cover));
			}
			ENDHLSL
		}
	}
}
