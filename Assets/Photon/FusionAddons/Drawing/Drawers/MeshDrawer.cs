namespace Fusion.Addons.Drawing
{
	using System;
	using Unity.Profiling;
	using UnityEngine;
	using UnityEngine.Rendering;

	public sealed class MeshDrawer : IShapeDrawer
	{
		private const int DRAW_INSTANCES = 1000;

		private readonly Mesh           _mesh;
		private readonly Material       _inMaterial;
		private readonly Material       _outMaterial;
		private readonly ProfilerMarker _drawProfiler;
		private readonly ProfilerMarker _updateProfiler;

		private int                   _capacity;
		private int                   _count;
		private int[]                 _counts;
		private DrawStyle[][]         _styles;
		private Matrix4x4[][]         _matrices;
		private Vector4[][]           _colorsIn;
		private Vector4[][]           _colorsOut;
		private float[][]             _durations;
		private MaterialPropertyBlock _materialProperties;

		public MeshDrawer(Mesh mesh, Material inMaterial, Material outMaterial)
		{
			_mesh           = mesh;
			_inMaterial     = inMaterial;
			_outMaterial    = outMaterial;
			_drawProfiler   = new ProfilerMarker($"{GetType().Name}.{nameof(IShapeDrawer.Draw)} ({mesh.name})");
			_updateProfiler = new ProfilerMarker($"{GetType().Name}.{nameof(IShapeDrawer.Update)} ({mesh.name})");
		}

		public void AddInstance(Vector3 position, Quaternion rotation, Vector3 scale, DrawStyle style)
		{
			if (_capacity <= 0)
			{
				_capacity           = DRAW_INSTANCES;
				_count              = default;
				_counts             = new int[]         { default };
				_styles             = new DrawStyle[][] { new DrawStyle[DRAW_INSTANCES] };
				_matrices           = new Matrix4x4[][] { new Matrix4x4[DRAW_INSTANCES] };
				_colorsIn           = new Vector4[][]   { new Vector4[DRAW_INSTANCES] };
				_colorsOut          = new Vector4[][]   { new Vector4[DRAW_INSTANCES] };
				_durations          = new float[][]     { new float[DRAW_INSTANCES] };
				_materialProperties = new MaterialPropertyBlock();
			}

			if (_count == _capacity)
			{
				_capacity += DRAW_INSTANCES;

				int buckets = _counts.Length;
				Array.Resize(ref _counts,    buckets + 1); _counts[buckets]    = default;
				Array.Resize(ref _styles,    buckets + 1); _styles[buckets]    = new DrawStyle[DRAW_INSTANCES];
				Array.Resize(ref _matrices,  buckets + 1); _matrices[buckets]  = new Matrix4x4[DRAW_INSTANCES];
				Array.Resize(ref _colorsIn,  buckets + 1); _colorsIn[buckets]  = new Vector4[DRAW_INSTANCES];
				Array.Resize(ref _colorsOut, buckets + 1); _colorsOut[buckets] = new Vector4[DRAW_INSTANCES];
				Array.Resize(ref _durations, buckets + 1); _durations[buckets] = new float[DRAW_INSTANCES];
			}

			style._cullPower = 1.0f - style._cullPower;

			int bucket = _count / DRAW_INSTANCES;
			int index  = _count % DRAW_INSTANCES;

			_styles[bucket][index]    = style;
			_matrices[bucket][index]  = Matrix4x4.TRS(position, rotation, scale);
			_colorsIn[bucket][index]  = new Vector4(style._color.r, style._color.g, style._color.b, style._color.a * style._cullPower);
			_colorsOut[bucket][index] = style._color;
			_durations[bucket][index] = style._duration;
			++_counts[bucket];
			++_count;
		}

		void IShapeDrawer.Update(float deltaTime)
		{
			if (_count <= 0)
				return;

			_updateProfiler.Begin();

			int lastIndex = _count - 1;

			for (int bucket = lastIndex / DRAW_INSTANCES; bucket >= 0; --bucket)
			{
				DrawStyle[] styles    = _styles[bucket];
				Vector4[]   colorsIn  = _colorsIn[bucket];
				Vector4[]   colorsOut = _colorsOut[bucket];
				float[]     durations = _durations[bucket];

				for (int index = _counts[bucket] - 1; index >= 0; --index)
				{
					float duration = durations[index];
					if (duration >= 0.0f)
					{
						if (duration > 0.0f)
						{
							DrawStyle style = styles[index];

							float alpha = 1.0f - duration / style._duration;

							Color baseColor = style._color;
							Color fadeColor = style._fadeColor;

							Vector4 outColor;
							outColor.x = baseColor.r + (fadeColor.r - baseColor.r) * alpha;
							outColor.y = baseColor.g + (fadeColor.g - baseColor.g) * alpha;
							outColor.z = baseColor.b + (fadeColor.b - baseColor.b) * alpha;
							outColor.w = baseColor.a + (fadeColor.a - baseColor.a) * alpha;

							colorsIn[index]  = new Vector4(outColor.x, outColor.y, outColor.z, outColor.w * style._cullPower);
							colorsOut[index] = outColor;
						}

						durations[index] -= deltaTime;
					}
					else
					{
						int moveIndex  = lastIndex % DRAW_INSTANCES;
						int moveBucket = lastIndex / DRAW_INSTANCES;

						if (moveIndex != index || moveBucket != bucket)
						{
							_styles[bucket][index]    = _styles[moveBucket][moveIndex];
							_matrices[bucket][index]  = _matrices[moveBucket][moveIndex];
							_colorsIn[bucket][index]  = _colorsIn[moveBucket][moveIndex];
							_colorsOut[bucket][index] = _colorsOut[moveBucket][moveIndex];
							_durations[bucket][index] = _durations[moveBucket][moveIndex];
						}

						--_counts[moveBucket];
						--_count;

						--lastIndex;
					}
				}
			}

			_updateProfiler.End();
		}

		void IShapeDrawer.Draw(Camera camera)
		{
			if (_count <= 0)
				return;
			if (_mesh == null)
				return;

			_drawProfiler.Begin();

			int lastIndex  = _count - 1;
			int lastBucket = lastIndex / DRAW_INSTANCES;

			for (int bucket = 0; bucket <= lastBucket; ++bucket)
			{
				if (object.ReferenceEquals(_inMaterial, null) == false)
				{
					_materialProperties.SetVectorArray(ShaderUtility.ColorInstPropertyID, _colorsIn[bucket]);
					Graphics.DrawMeshInstanced(_mesh, 0, _inMaterial, _matrices[bucket], _counts[bucket], _materialProperties, ShadowCastingMode.Off, false, 0, camera, LightProbeUsage.Off, null);
				}

				if (object.ReferenceEquals(_outMaterial, null) == false)
				{
					_materialProperties.SetVectorArray(ShaderUtility.ColorInstPropertyID, _colorsOut[bucket]);
					Graphics.DrawMeshInstanced(_mesh, 0, _outMaterial, _matrices[bucket], _counts[bucket], _materialProperties, ShadowCastingMode.Off, false, 0, camera, LightProbeUsage.Off, null);
				}
			}

			_drawProfiler.End();
		}
	}
}
