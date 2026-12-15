Shader "Hidden/Photon/Drawing/LineOut"
{
	Properties
	{
		[MainColor]
		_ColorInst("Color", Color) = (1.0, 1.0, 1.0, 1.0)
	}

	SubShader
	{
		Tags
		{
			"Queue"                = "Overlay"
			"RenderType"           = "Transparent"
			"PreviewType"          = "Plane"
			"IgnoreProjector"      = "True"
			"ForceNoShadowCasting" = "True"
		}

		Cull Off
		ZWrite Off
		ZTest LEqual
		Blend SrcAlpha OneMinusSrcAlpha

		Pass
		{
			CGPROGRAM

			#pragma vertex   Vertex
			#pragma fragment Fragment

			#pragma multi_compile_fog
			#pragma multi_compile_instancing
			#pragma instancing_options renderinglayer

			#include "UnityCG.cginc"

UNITY_INSTANCING_BUFFER_START(Props)
	UNITY_DEFINE_INSTANCED_PROP(float4, _ColorInst)
UNITY_INSTANCING_BUFFER_END(Props)

			struct appdata
			{
				float4 vertex : POSITION;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct v2f
			{
				float4 vertex : SV_POSITION;
				UNITY_VERTEX_INPUT_INSTANCE_ID
				UNITY_VERTEX_OUTPUT_STEREO
				UNITY_FOG_COORDS(0)
			};

			v2f Vertex(appdata v)
			{
				v2f o;
				UNITY_SETUP_INSTANCE_ID(v);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				o.vertex = UnityObjectToClipPos(v.vertex);
				UNITY_TRANSFER_INSTANCE_ID(v, o);
				UNITY_TRANSFER_FOG(o, o.vertex);
				return o;
			}

			float4 Fragment(v2f i) : SV_TARGET
			{
				UNITY_SETUP_INSTANCE_ID(i);
				float4 color = UNITY_ACCESS_INSTANCED_PROP(Props, _ColorInst);
				UNITY_APPLY_FOG(i.fogCoord, color);
				return color;
			}

			ENDCG
		}
	}
}
