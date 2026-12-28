Shader "LifeSim/ActorCrystal"
{
	Properties
	{
		_BaseColor ("Base Color", Color) = (0.13, 0.72, 0.65, 1)
		_Sparkle ("Sparkle", Range(0, 2)) = 0.7
		_Core ("Core Light", Range(0, 2)) = 0.35
		_Emission ("Emission", Range(0.5, 4)) = 1.25
		_Iridescence ("Iridescence", Range(0, 1)) = 0.3
	}
	SubShader
	{
		Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+50" }

		Pass
		{
			Name "Crystal"
			Tags { "LightMode" = "UniversalForward" }
			Cull Back
			ZWrite On
			ZTest LEqual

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
				float _Sparkle;
				float _Core;
				float _Emission;
				float _Iridescence;
			CBUFFER_END

			struct Attributes
			{
				float3 position : POSITION;
				float3 normal : NORMAL;
			};

			struct Varyings
			{
				float4 position : SV_POSITION;
				float3 world : TEXCOORD0;
				float3 local : TEXCOORD1;
				nointerpolation float3 normal : TEXCOORD2;
			};

			Varyings Vertex(Attributes input)
			{
				Varyings output;
				output.world = TransformObjectToWorld(input.position);
				output.position = InFrontOfScene(TransformWorldToHClip(output.world));
				output.local = input.position;
				output.normal = TransformObjectToWorldNormal(input.normal);

				return output;
			}

			float Glint(float3 reflected, float3 light, float power)
			{
				return pow(saturate(dot(reflected, normalize(light))), power);
			}

			half4 Fragment(Varyings input) : SV_Target
			{
				float3 view = normalize(GetWorldSpaceViewDir(input.world));
				float3 normal = normalize(input.normal);
				float facing = saturate(dot(normal, view));
				float3 right = normalize(cross(float3(0, 1, 0), view));
				float3 up = cross(view, right);
				float3 key = view * 0.55 + up * 0.75 - right * 0.45;
				float3 fill = view * 0.4 - up * 0.2 + right * 0.9;
				float shade = saturate(dot(normal, normalize(key)) * 0.5 + 0.5);
				float3 deep = _BaseColor.rgb * _BaseColor.rgb * 0.7;
				float3 light = lerp(_BaseColor.rgb, 1.0, 0.16);
				float3 color = lerp(deep, _BaseColor.rgb, smoothstep(0.15, 0.55, shade));
				color = lerp(color, light, smoothstep(0.62, 0.95, shade));

				float core = pow(facing, 2.0) * (1.0 - saturate(length(input.local) * 0.75));
				color += light * core * _Core;

				float3 rainbow = 0.5 + 0.5 * cos(6.2832 * (facing * 0.9 + input.local.y * 0.35 + float3(0.0, 0.33, 0.67)));
				color *= lerp(1.0, 0.7 + rainbow * 0.6, _Iridescence);

				float3 reflected = reflect(-view, normal);
				float glint = Glint(reflected, key, 18.0) + Glint(reflected, fill, 26.0) * 0.6;
				color += glint * _Sparkle * lerp(_BaseColor.rgb, 1.0, 0.45);
				color += light * pow(1.0 - facing, 2.5) * 0.5;
				color *= _Emission;

				return half4(color, 1.0);
			}
			ENDHLSL
		}
	}
}
