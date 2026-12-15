namespace Fusion.Addons.Drawing
{
	using System.Collections.Generic;
	using Unity.Profiling;
	using UnityEngine;
	using UnityEngine.Rendering;

	public sealed class ObjectDrawer : IShapeDrawer
	{
		private readonly List<DrawInstance>    _instances;
		private readonly Material              _inMaterial;
		private readonly Material              _outMaterial;
		private readonly ProfilerMarker        _drawProfiler;
		private readonly ProfilerMarker        _updateProfiler;
		private readonly MaterialPropertyBlock _materialProperties;

		private static readonly Vector4[]          _tempColorsInOut   = new Vector4[1];
		private static readonly List<DrawInstance> _tempDrawInstances = new List<DrawInstance>();

		public ObjectDrawer(Material inMaterial, Material outMaterial)
		{
			_instances          = new List<DrawInstance>();
			_inMaterial         = inMaterial;
			_outMaterial        = outMaterial;
			_drawProfiler       = new ProfilerMarker($"{GetType().Name}.{nameof(IShapeDrawer.Draw)}");
			_updateProfiler     = new ProfilerMarker($"{GetType().Name}.{nameof(IShapeDrawer.Update)}");
			_materialProperties = new MaterialPropertyBlock();
		}

		public void AddInstance(MeshFilter meshFilter, DrawStyle style)
		{
			Mesh sharedMesh = meshFilter.sharedMesh;
			if (sharedMesh == null)
				return;

			Transform transform = meshFilter.transform;

			transform.GetPositionAndRotation(out Vector3 position, out Quaternion rotation);

			_instances.Add(new DrawInstance(sharedMesh, position, rotation, transform.lossyScale, style, false));
		}

		public void AddInstance(MeshRenderer renderer, DrawStyle style)
		{
			AddInstance(renderer.GetComponent<MeshFilter>(), style);
		}

		public void AddInstance(SkinnedMeshRenderer renderer, DrawStyle style)
		{
			renderer.transform.GetPositionAndRotation(out Vector3 position, out Quaternion rotation);

			Mesh bakedMesh = new Mesh();
			renderer.BakeMesh(bakedMesh);

			_instances.Add(new DrawInstance(bakedMesh, position, rotation, Vector3.one, style, true));
		}

		void IShapeDrawer.Update(float deltaTime)
		{
			if (_instances.Count <= 0)
				return;

			_updateProfiler.Begin();

			_tempDrawInstances.Clear();

			for (int i = 0, count = _instances.Count; i < count; ++i)
			{
				DrawInstance instance = _instances[i];
				if (instance.Duration >= 0.0f)
				{
					if (instance.Duration > 0.0f)
					{
						DrawStyle style = instance.Style;

						float alpha = 1.0f - instance.Duration / style._duration;

						Color baseColor = style._color;
						Color fadeColor = style._fadeColor;

						Vector4 outColor;
						outColor.x = baseColor.r + (fadeColor.r - baseColor.r) * alpha;
						outColor.y = baseColor.g + (fadeColor.g - baseColor.g) * alpha;
						outColor.z = baseColor.b + (fadeColor.b - baseColor.b) * alpha;
						outColor.w = baseColor.a + (fadeColor.a - baseColor.a) * alpha;

						instance.ColorIn  = new Vector4(outColor.x, outColor.y, outColor.z, outColor.w * style._cullPower);
						instance.ColorOut = outColor;
					}

					instance.Duration -= deltaTime;
					_tempDrawInstances.Add(instance);
				}
				else
				{
					if (instance.Destroy == true)
					{
						Object.Destroy(instance.Mesh);
					}
				}
			}

			_instances.Clear();
			_instances.AddRange(_tempDrawInstances);

			_updateProfiler.End();
		}

		void IShapeDrawer.Draw(Camera camera)
		{
			if (_instances.Count <= 0)
				return;

			_drawProfiler.Begin();

			for (int i = 0, count = _instances.Count; i < count; ++i)
			{
				DrawInstance instance = _instances[i];
				if (instance.Mesh == null)
					continue;

				_tempColorsInOut[0] = instance.ColorIn;
				_materialProperties.SetVectorArray(ShaderUtility.ColorInstPropertyID, _tempColorsInOut);
				Graphics.DrawMesh(instance.Mesh, instance.TRS, _inMaterial, 0, camera, 0, _materialProperties, ShadowCastingMode.Off, false, null, LightProbeUsage.Off, null);

				_tempColorsInOut[0] = instance.ColorOut;
				_materialProperties.SetVectorArray(ShaderUtility.ColorInstPropertyID, _tempColorsInOut);
				Graphics.DrawMesh(instance.Mesh, instance.TRS, _outMaterial, 0, camera, 0, _materialProperties, ShadowCastingMode.Off, false, null, LightProbeUsage.Off, null);
			}

			_drawProfiler.End();
		}

		private struct DrawInstance
		{
			public readonly Matrix4x4 TRS;
			public readonly Mesh      Mesh;
			public readonly DrawStyle Style;
			public readonly bool      Destroy;

			public Vector4 ColorIn;
			public Vector4 ColorOut;
			public float   Duration;

			public DrawInstance(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale, DrawStyle style, bool destroy)
			{
				style._cullPower = 1.0f - style._cullPower;

				TRS      = Matrix4x4.TRS(position, rotation, scale);
				Mesh     = mesh;
				Style    = style;
				Destroy  = destroy;
				ColorIn  = new Vector4(style._color.r, style._color.g, style._color.b, style._color.a * style._cullPower);
				ColorOut = style._color;
				Duration = style._duration;
			}
		}
	}
}
