Shader "Hidden/Photon/Drawing/MeshIn"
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
			"PreviewType"          = "Sphere"
			"IgnoreProjector"      = "True"
			"ForceNoShadowCasting" = "True"
		}

		Cull Off
		ZWrite Off
		ZTest Greater
		Blend SrcAlpha OneMinusSrcAlpha

		Pass
		{
			CGPROGRAM

			#pragma vertex   Vertex
			#pragma geometry Geometry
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

			struct v2g
			{
				float4 vertex : SV_POSITION;
				UNITY_VERTEX_INPUT_INSTANCE_ID
				UNITY_VERTEX_OUTPUT_STEREO
				UNITY_FOG_COORDS(1)
			};

			struct g2f
			{
				float4 vertex : SV_POSITION;
				float4 distance : TEXCOORD0;
				UNITY_VERTEX_INPUT_INSTANCE_ID
				UNITY_VERTEX_OUTPUT_STEREO
				UNITY_FOG_COORDS(1)
			};

			v2g Vertex(appdata v)
			{
				v2g o;
				UNITY_SETUP_INSTANCE_ID(v);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				o.vertex = UnityObjectToClipPos(v.vertex);
				UNITY_TRANSFER_INSTANCE_ID(v, o);
				UNITY_TRANSFER_FOG(o, o.vertex);
				return o;
			}

			[maxvertexcount(3)]
			void Geometry(triangle v2g i[3], inout TriangleStream<g2f> triangleStream)
			{
				g2f o;

				float4 vertex0 = i[0].vertex;
				float4 vertex1 = i[1].vertex;
				float4 vertex2 = i[2].vertex;

				float2 p0 = vertex0.xy / vertex0.w;
				float2 p1 = vertex1.xy / vertex1.w;
				float2 p2 = vertex2.xy / vertex2.w;

				float2 e0 = p2 - p1;
				float2 e1 = p2 - p0;
				float2 e2 = p1 - p0;

				float area  = abs(e1.x * e2.y - e1.y * e2.x);
				float power = 750.0;

				o.vertex = vertex0;
				o.distance = float4(area / length(e0) * vertex0.w * power, 0.0, 0.0, 1.0 / vertex0.w);
				UNITY_TRANSFER_VERTEX_OUTPUT_STEREO(i[0], o);
				UNITY_TRANSFER_INSTANCE_ID(i[0], o);
				UNITY_TRANSFER_FOG(o, o.vertex);
				triangleStream.Append(o);

				o.vertex = vertex1;
				o.distance = float4(0.0, area / length(e1) * vertex1.w * power, 0.0, 1.0 / vertex1.w);
				UNITY_TRANSFER_VERTEX_OUTPUT_STEREO(i[1], o);
				UNITY_TRANSFER_INSTANCE_ID(i[1], o);
				UNITY_TRANSFER_FOG(o, o.vertex);
				triangleStream.Append(o);

				o.vertex = vertex2;
				o.distance= float4(0.0, 0.0, area / length(e2) * vertex2.w * power, 1.0 / vertex2.w);
				UNITY_TRANSFER_VERTEX_OUTPUT_STEREO(i[2], o);
				UNITY_TRANSFER_INSTANCE_ID(i[2], o);
				UNITY_TRANSFER_FOG(o, o.vertex);
				triangleStream.Append(o);
			}

			float4 Fragment(g2f i) : SV_Target
			{
				UNITY_SETUP_INSTANCE_ID(i);
				float distance = min(i.distance.x, min(i.distance.y, i.distance.z)) * i.distance.w;
				float alpha = exp2(-3.0 * distance * distance);
				float4 color = UNITY_ACCESS_INSTANCED_PROP(Props, _ColorInst);
				color = lerp(float4(color.rgb, 0.0), color, alpha);
				UNITY_APPLY_FOG(i.fogCoord, color);
				return color;
			}

			ENDCG
		}
	}
}
