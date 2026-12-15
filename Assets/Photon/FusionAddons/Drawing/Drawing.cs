namespace Fusion.Addons.Drawing
{
	using System;
	using System.Collections.Generic;
	using Unity.Profiling;
	using UnityEngine;

	public enum EDrawTarget
	{
		None  = 0,
		Scene = 1,
		Game  = 2,
		All   = 4,
	}

	public sealed partial class Drawing
	{
		public EDrawTarget DrawTarget;
		public bool        IsVisible;

		private MeshDrawer                   _lineDrawer;
		private MeshDrawer                   _planeDrawer;
		private MeshDrawer                   _sphereDrawer;
		private MeshDrawer                   _boxDrawer;
		private MeshDrawer                   _domeDrawer;
		private MeshDrawer                   _tubeDrawer;
		private MeshDrawer                   _cylinderDrawer;
		private MeshDrawer                   _hemisphereDrawer;
		private MeshDrawer                   _wirePlaneDrawer;
		private MeshDrawer                   _wireSphereDrawer;
		private MeshDrawer                   _wireBoxDrawer;
		private MeshDrawer                   _wireCylinderDrawer;
		private MeshDrawer                   _wireHemisphereDrawer;
		private ObjectDrawer                 _objectDrawer;
		private TextDrawer                   _textDrawer;
		private List<IShapeDrawer>           _allDrawers = new List<IShapeDrawer>();
		private Dictionary<Mesh, MeshDrawer> _meshDrawers = new Dictionary<Mesh, MeshDrawer>();
		private Dictionary<Mesh, MeshDrawer> _wireMeshDrawers = new Dictionary<Mesh, MeshDrawer>();

		private static readonly Quaternion     _upsideDownRotation = Quaternion.FromToRotation(Vector3.up, Vector3.down);
		private static readonly Quaternion     _rightwardRotation  = Quaternion.FromToRotation(Vector3.forward, Vector3.right);
		private static readonly Quaternion     _leftwardRotation   = Quaternion.FromToRotation(Vector3.forward, Vector3.left);
		private static readonly Quaternion     _upwardRotation     = Quaternion.FromToRotation(Vector3.forward, Vector3.up);
		private static readonly Quaternion     _downwardRotation   = Quaternion.FromToRotation(Vector3.forward, Vector3.down);
		private static readonly Quaternion     _backwardRotation   = Quaternion.FromToRotation(Vector3.forward, Vector3.back);
		private static readonly ProfilerMarker _updateProfiler     = new ProfilerMarker($"{nameof(Drawing)}.{nameof(Update)}");
		private static readonly ProfilerMarker _drawProfiler       = new ProfilerMarker($"{nameof(Drawing)}.{nameof(Draw)}");

		public Drawing(EDrawTarget drawTarget = EDrawTarget.All, bool isVisible = true)
		{
			DrawTarget = drawTarget;
			IsVisible  = isVisible;

			DrawingUpdater.Subscribe(Update, Draw);
		}

		public void Line(Vector3 start, Vector3 end, DrawStyle style)
		{
			Quaternion rotation = Quaternion.identity;
			Vector3    offset   = end - start;
			Vector3    scale    = new Vector3(1.0f, 1.0f, Vector3.Magnitude(offset));

			if (scale.z > 0.000001f)
			{
				rotation = Quaternion.LookRotation(offset);
			}

			MeshDrawer lineDrawer = GetOrCreateMeshDrawer(MeshUtility.Line, ref _lineDrawer);
			lineDrawer.AddInstance(start, rotation, scale, style);
		}

		public void Plane(Vector3 position, Vector3 normal, Vector3 size, DrawStyle style)
		{
			MeshDrawer planeDrawer = GetOrCreateMeshDrawer(MeshUtility.Plane, ref _planeDrawer);
			planeDrawer.AddInstance(position, Quaternion.FromToRotation(Vector3.up, normal), new Vector3(size.x, 1.0f, size.z), style);
		}

		public void Plane(Vector3 position, Quaternion rotation, Vector3 size, DrawStyle style)
		{
			MeshDrawer planeDrawer = GetOrCreateMeshDrawer(MeshUtility.Plane, ref _planeDrawer);
			planeDrawer.AddInstance(position, rotation, new Vector3(size.x, 1.0f, size.z), style);
		}

		public void Sphere(Vector3 position, Quaternion rotation, float radius, DrawStyle style)
		{
			float scale = radius * 2;
			MeshDrawer sphereDrawer = GetOrCreateMeshDrawer(MeshUtility.Sphere, ref _sphereDrawer);
			sphereDrawer.AddInstance(position, rotation, new Vector3(scale, scale, scale), style);
		}

		public void Sphere(Vector3 position, Quaternion rotation, Vector3 scale, DrawStyle style)
		{
			MeshDrawer sphereDrawer = GetOrCreateMeshDrawer(MeshUtility.Sphere, ref _sphereDrawer);
			sphereDrawer.AddInstance(position, rotation, scale, style);
		}

		public void Capsule(Vector3 position, Quaternion rotation, float radius, float height, DrawStyle style)
		{
			float xzScale = Mathf.Abs(radius * 2);

			height = Mathf.Max(0.0f, Mathf.Abs(height) - xzScale);

			Vector3    hemisphereOffset = rotation * new Vector3(0.0f, height * 0.5f, 0.0f);
			MeshDrawer domeDrawer       = GetOrCreateMeshDrawer(MeshUtility.Dome, ref _domeDrawer);
			MeshDrawer tubeDrawer       = GetOrCreateMeshDrawer(MeshUtility.Tube, ref _tubeDrawer);

			domeDrawer.AddInstance(position + hemisphereOffset, rotation, new Vector3(xzScale, xzScale, xzScale), style);
			tubeDrawer.AddInstance(position, rotation, new Vector3(xzScale, height, xzScale), style);
			domeDrawer.AddInstance(position - hemisphereOffset, rotation * _upsideDownRotation, new Vector3(xzScale, xzScale, xzScale), style);
		}

		public void Capsule(Vector3 position, Quaternion rotation, Vector3 size, DrawStyle style)
		{
			float xzSize = Mathf.Max(Mathf.Abs(size.x), Mathf.Abs(size.z));

			size.y = Mathf.Max(0.0f, Mathf.Abs(size.y) - xzSize);

			Vector3    hemisphereScale  = new Vector3(size.x, xzSize, size.z);
			Vector3    hemisphereOffset = rotation * new Vector3(0.0f, size.y * 0.5f, 0.0f);
			MeshDrawer domeDrawer       = GetOrCreateMeshDrawer(MeshUtility.Dome, ref _domeDrawer);
			MeshDrawer tubeDrawer       = GetOrCreateMeshDrawer(MeshUtility.Tube, ref _tubeDrawer);

			domeDrawer.AddInstance(position + hemisphereOffset, rotation, hemisphereScale, style);
			tubeDrawer.AddInstance(position, rotation, size, style);
			domeDrawer.AddInstance(position - hemisphereOffset, rotation * _upsideDownRotation, hemisphereScale, style);
		}

		public void Box(Vector3 position, Quaternion rotation, Vector3 size, DrawStyle style)
		{
			MeshDrawer boxDrawer = GetOrCreateMeshDrawer(MeshUtility.Box, ref _boxDrawer);
			boxDrawer.AddInstance(position, rotation, size, style);
		}

		public void Cylinder(Vector3 position, Quaternion rotation, float radius, float height, DrawStyle style)
		{
			float xzScale = radius * 2;
			MeshDrawer cylinderDrawer = GetOrCreateMeshDrawer(MeshUtility.Cylinder, ref _cylinderDrawer);
			cylinderDrawer.AddInstance(position, rotation, new Vector3(xzScale, height, xzScale), style);
		}

		public void Cylinder(Vector3 position, Quaternion rotation, Vector3 scale, DrawStyle style)
		{
			MeshDrawer cylinderDrawer = GetOrCreateMeshDrawer(MeshUtility.Cylinder, ref _cylinderDrawer);
			cylinderDrawer.AddInstance(position, rotation, scale, style);
		}

		public void Hemisphere(Vector3 position, Quaternion rotation, float radius, DrawStyle style)
		{
			float scale = radius * 2;
			MeshDrawer hemisphereDrawer = GetOrCreateMeshDrawer(MeshUtility.Hemisphere, ref _hemisphereDrawer);
			hemisphereDrawer.AddInstance(position, rotation, new Vector3(scale, scale, scale), style);
		}

		public void Hemisphere(Vector3 position, Quaternion rotation, Vector3 scale, DrawStyle style)
		{
			MeshDrawer hemisphereDrawer = GetOrCreateMeshDrawer(MeshUtility.Hemisphere, ref _hemisphereDrawer);
			hemisphereDrawer.AddInstance(position, rotation, scale, style);
		}

		public void Mesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale, DrawStyle style)
		{
			if (mesh == null)
				return;

			MeshDrawer meshDrawer = GetOrCreateMeshDrawer(mesh);
			meshDrawer.AddInstance(position, rotation, scale, style);
		}

		public void WirePlane(Vector3 position, Vector3 normal, Vector3 size, DrawStyle style)
		{
			MeshDrawer wirePlaneDrawer = GetOrCreateMeshDrawer(MeshUtility.WirePlane, ref _wirePlaneDrawer);
			wirePlaneDrawer.AddInstance(position, Quaternion.FromToRotation(Vector3.up, normal), new Vector3(size.x, 1.0f, size.z), style);
		}

		public void WirePlane(Vector3 position, Quaternion rotation, Vector3 size, DrawStyle style)
		{
			MeshDrawer wirePlaneDrawer = GetOrCreateMeshDrawer(MeshUtility.WirePlane, ref _wirePlaneDrawer);
			wirePlaneDrawer.AddInstance(position, rotation, new Vector3(size.x, 1.0f, size.z), style);
		}

		public void WireSphere(Vector3 position, Quaternion rotation, float radius, DrawStyle style)
		{
			float scale = radius * 2;
			MeshDrawer wireSphereDrawer = GetOrCreateMeshDrawer(MeshUtility.WireSphere, ref _wireSphereDrawer);
			wireSphereDrawer.AddInstance(position, rotation, new Vector3(scale, scale, scale), style);
		}

		public void WireSphere(Vector3 position, Quaternion rotation, Vector3 scale, DrawStyle style)
		{
			MeshDrawer wireSphereDrawer = GetOrCreateMeshDrawer(MeshUtility.WireSphere, ref _wireSphereDrawer);
			wireSphereDrawer.AddInstance(position, rotation, scale, style);
		}

		public void WireCapsule(Vector3 position, Quaternion rotation, float radius, float height, DrawStyle style)
		{
			float xzScale = Mathf.Abs(radius * 2);

			height = Mathf.Max(0.0f, Mathf.Abs(height) - xzScale);

			Vector3    hemisphereOffset     = rotation * new Vector3(0.0f, height * 0.5f, 0.0f);
			MeshDrawer wireHemisphereDrawer = GetOrCreateMeshDrawer(MeshUtility.WireHemisphere, ref _wireHemisphereDrawer);
			MeshDrawer wireCylinderDrawer   = GetOrCreateMeshDrawer(MeshUtility.WireCylinder, ref _wireCylinderDrawer);

			wireHemisphereDrawer.AddInstance(position + hemisphereOffset, rotation, new Vector3(xzScale, xzScale, xzScale), style);
			wireCylinderDrawer.AddInstance(position, rotation, new Vector3(xzScale, height, xzScale), style);
			wireHemisphereDrawer.AddInstance(position - hemisphereOffset, rotation * _upsideDownRotation, new Vector3(xzScale, xzScale, xzScale), style);
		}

		public void WireCapsule(Vector3 position, Quaternion rotation, Vector3 size, DrawStyle style)
		{
			float xzSize = Mathf.Max(Mathf.Abs(size.x), Mathf.Abs(size.z));

			size.y = Mathf.Max(0.0f, Mathf.Abs(size.y) - xzSize);

			Vector3    hemisphereScale      = new Vector3(size.x, xzSize, size.z);
			Vector3    hemisphereOffset     = rotation * new Vector3(0.0f, size.y * 0.5f, 0.0f);
			MeshDrawer wireHemisphereDrawer = GetOrCreateMeshDrawer(MeshUtility.WireHemisphere, ref _wireHemisphereDrawer);
			MeshDrawer wireCylinderDrawer   = GetOrCreateMeshDrawer(MeshUtility.WireCylinder, ref _wireCylinderDrawer);

			wireHemisphereDrawer.AddInstance(position + hemisphereOffset, rotation, hemisphereScale, style);
			wireCylinderDrawer.AddInstance(position, rotation, size, style);
			wireHemisphereDrawer.AddInstance(position - hemisphereOffset, rotation * _upsideDownRotation, hemisphereScale, style);
		}

		public void WireBox(Vector3 position, Quaternion rotation, Vector3 size, DrawStyle style)
		{
			MeshDrawer wireBoxDrawer = GetOrCreateMeshDrawer(MeshUtility.WireBox, ref _wireBoxDrawer);
			wireBoxDrawer.AddInstance(position, rotation, size, style);
		}

		public void WireCylinder(Vector3 position, Quaternion rotation, float radius, float height, DrawStyle style)
		{
			float xzScale = radius * 2;
			MeshDrawer wireCylinderDrawer = GetOrCreateMeshDrawer(MeshUtility.WireCylinder, ref _wireCylinderDrawer);
			wireCylinderDrawer.AddInstance(position, rotation, new Vector3(xzScale, height, xzScale), style);
		}

		public void WireCylinder(Vector3 position, Quaternion rotation, Vector3 scale, DrawStyle style)
		{
			MeshDrawer wireCylinderDrawer = GetOrCreateMeshDrawer(MeshUtility.WireCylinder, ref _wireCylinderDrawer);
			wireCylinderDrawer.AddInstance(position, rotation, scale, style);
		}

		public void WireHemisphere(Vector3 position, Quaternion rotation, float radius, DrawStyle style)
		{
			float scale = radius * 2;
			MeshDrawer wireHemisphereDrawer = GetOrCreateMeshDrawer(MeshUtility.WireHemisphere, ref _wireHemisphereDrawer);
			wireHemisphereDrawer.AddInstance(position, rotation, new Vector3(scale, scale, scale), style);
		}

		public void WireHemisphere(Vector3 position, Quaternion rotation, Vector3 scale, DrawStyle style)
		{
			MeshDrawer wireHemisphereDrawer = GetOrCreateMeshDrawer(MeshUtility.WireHemisphere, ref _wireHemisphereDrawer);
			wireHemisphereDrawer.AddInstance(position, rotation, scale, style);
		}

		public void WireMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale, DrawStyle style)
		{
			if (mesh == null)
				return;

			MeshDrawer meshDrawer = GetOrCreateWireMeshDrawer(mesh);
			meshDrawer.AddInstance(position, rotation, scale, style);
		}

		public void Bounds(Vector3 position, Quaternion rotation, Vector3 size, DrawStyle style)
		{
			float minSize = float.MaxValue;

			if (size.x > 0.0f)
			{
				minSize = Mathf.Min(minSize, size.x);
			}

			if (size.y > 0.0f)
			{
				minSize = Mathf.Min(minSize, size.y);
			}

			if (size.z > 0.0f)
			{
				minSize = Mathf.Min(minSize, size.z);
			}

			if (minSize == float.MaxValue)
				return;

			MeshDrawer lineDrawer = GetOrCreateMeshDrawer(MeshUtility.Line, ref _lineDrawer);

			Vector3 halfForward = rotation * new Vector3(0.0f, 0.0f, size.z) * 0.5f;
			Vector3 halfRight   = rotation * new Vector3(size.x, 0.0f, 0.0f) * 0.5f;
			Vector3 halfUp      = rotation * new Vector3(0.0f, size.y, 0.0f) * 0.5f;
			Vector3 scale       = Vector3.one * minSize * 0.2f;

			if (size.x > 0.0f)
			{
				Quaternion rightRotation = rotation * _rightwardRotation;
				lineDrawer.AddInstance(position - halfForward - halfRight - halfUp, rightRotation, scale, style);
				lineDrawer.AddInstance(position + halfForward - halfRight - halfUp, rightRotation, scale, style);
				lineDrawer.AddInstance(position + halfForward - halfRight + halfUp, rightRotation, scale, style);
				lineDrawer.AddInstance(position - halfForward - halfRight + halfUp, rightRotation, scale, style);

				Quaternion leftRotation = rotation * _leftwardRotation;
				lineDrawer.AddInstance(position - halfForward + halfRight - halfUp, leftRotation, scale, style);
				lineDrawer.AddInstance(position + halfForward + halfRight - halfUp, leftRotation, scale, style);
				lineDrawer.AddInstance(position + halfForward + halfRight + halfUp, leftRotation, scale, style);
				lineDrawer.AddInstance(position - halfForward + halfRight + halfUp, leftRotation, scale, style);
			}

			if (size.y > 0.0f)
			{
				Quaternion upRotation = rotation * _upwardRotation;
				lineDrawer.AddInstance(position + -halfForward - halfRight - halfUp, upRotation, scale, style);
				lineDrawer.AddInstance(position +  halfForward - halfRight - halfUp, upRotation, scale, style);
				lineDrawer.AddInstance(position +  halfForward + halfRight - halfUp, upRotation, scale, style);
				lineDrawer.AddInstance(position + -halfForward + halfRight - halfUp, upRotation, scale, style);

				Quaternion downRotation = rotation * _downwardRotation;
				lineDrawer.AddInstance(position - halfForward - halfRight + halfUp, downRotation, scale, style);
				lineDrawer.AddInstance(position + halfForward - halfRight + halfUp, downRotation, scale, style);
				lineDrawer.AddInstance(position + halfForward + halfRight + halfUp, downRotation, scale, style);
				lineDrawer.AddInstance(position - halfForward + halfRight + halfUp, downRotation, scale, style);
			}

			if (size.z > 0.0f)
			{
				lineDrawer.AddInstance(position - halfForward - halfRight - halfUp, rotation, scale, style);
				lineDrawer.AddInstance(position - halfForward - halfRight + halfUp, rotation, scale, style);
				lineDrawer.AddInstance(position - halfForward + halfRight + halfUp, rotation, scale, style);
				lineDrawer.AddInstance(position - halfForward + halfRight - halfUp, rotation, scale, style);

				Quaternion backRotation = rotation * _backwardRotation;
				lineDrawer.AddInstance(position + halfForward - halfRight - halfUp, backRotation, scale, style);
				lineDrawer.AddInstance(position + halfForward - halfRight + halfUp, backRotation, scale, style);
				lineDrawer.AddInstance(position + halfForward + halfRight + halfUp, backRotation, scale, style);
				lineDrawer.AddInstance(position + halfForward + halfRight - halfUp, backRotation, scale, style);
			}
		}


		public void Collider(Collider collider, DrawStyle style)
		{
			if (collider == null)
				return;

			switch (collider)
			{
				case BoxCollider     boxCollider:     { Collider(boxCollider,     style); return; }
				case SphereCollider  sphereCollider:  { Collider(sphereCollider,  style); return; }
				case CapsuleCollider capsuleCollider: { Collider(capsuleCollider, style); return; }
			}

			throw new NotImplementedException($"{collider.GetType().Name} is currently not supported by {nameof(Drawing)}.");
		}

		public void Collider(BoxCollider collider, DrawStyle style)
		{
			if (collider == null)
				return;

			Transform transform = collider.transform;
			transform.GetPositionAndRotation(out Vector3 position, out Quaternion rotation);
			Vector3 lossyScale = transform.lossyScale;

			Vector3 scaledCenter = Vector3.Scale(collider.center, lossyScale);
			Vector3 scaledSize   = Vector3.Scale(collider.size, lossyScale);

			WireBox(position + rotation * scaledCenter, rotation, scaledSize, style);
		}

		public void Collider(SphereCollider collider, DrawStyle style)
		{
			if (collider == null)
				return;

			Transform transform = collider.transform;
			transform.GetPositionAndRotation(out Vector3 position, out Quaternion rotation);
			Vector3 lossyScale = transform.lossyScale;

			Vector3 scaledCenter = Vector3.Scale(collider.center, lossyScale);
			float   scaledRadius = collider.radius * Mathf.Max(Mathf.Max(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y)), Mathf.Abs(lossyScale.z));

			WireSphere(position + rotation * scaledCenter, rotation, scaledRadius, style);
		}

		public void Collider(CapsuleCollider collider, DrawStyle style)
		{
			if (collider == null)
				return;

			Transform transform = collider.transform;
			transform.GetPositionAndRotation(out Vector3 position, out Quaternion rotation);
			Vector3 lossyScale = transform.lossyScale;

			Vector3 scaledCenter = Vector3.Scale(collider.center, lossyScale);
			float   scaledRadius = collider.radius * Mathf.Max(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.z));
			float   scaledHeight = collider.height * lossyScale.y;

			WireCapsule(position + rotation * scaledCenter, rotation, scaledRadius, scaledHeight, style);
		}

		public void Object(MeshFilter meshFilter, DrawStyle style)
		{
			if (meshFilter == null)
				return;

			ObjectDrawer objectDrawer = GetOrCreateObjectDrawer();
			objectDrawer.AddInstance(meshFilter, style);
		}

		public void Object(Renderer renderer, DrawStyle style)
		{
			if (renderer == null)
				return;

			switch (renderer)
			{
				case MeshRenderer        meshRenderer:        { Object(meshRenderer,        style); return; }
				case SkinnedMeshRenderer skinnedMeshRenderer: { Object(skinnedMeshRenderer, style); return; }
			}

			throw new NotImplementedException($"{renderer.GetType().Name} is currently not supported by {nameof(Drawing)}.");
		}

		public void Object(MeshRenderer renderer, DrawStyle style)
		{
			if (renderer == null)
				return;

			ObjectDrawer objectDrawer = GetOrCreateObjectDrawer();
			objectDrawer.AddInstance(renderer, style);
		}

		public void Object(SkinnedMeshRenderer renderer, DrawStyle style)
		{
			if (renderer == null)
				return;

			ObjectDrawer objectDrawer = GetOrCreateObjectDrawer();
			objectDrawer.AddInstance(renderer, style);
		}

		public void Text(string text, Vector3 position, Quaternion rotation, Vector3 scale, DrawStyle style)
		{
			Text(text, position, rotation, scale, Vector3.one * 0.5f, style);
		}

		public void Text(string text, Vector3 position, Quaternion rotation, Vector3 scale, Vector3 anchor, DrawStyle style)
		{
			if (string.IsNullOrWhiteSpace(text) == true)
				return;

			TextDrawer textDrawer = GetOrCreateTextDrawer();
			textDrawer.AddInstance(text, position, rotation, scale, anchor, style);
		}

		private void Update(int frame, float deltaTime)
		{
			_updateProfiler.Begin();
			for (int i = 0, count = _allDrawers.Count; i < count; ++i)
			{
				_allDrawers[i].Update(deltaTime);
			}
			_updateProfiler.End();

			if (IsVisible == true && DrawTarget == EDrawTarget.All)
			{
				Draw(null);
			}
		}

		private void Draw(int frame, Camera camera)
		{
			if (IsVisible == false)
				return;
			if (DrawTarget == EDrawTarget.All)
				return;
			if (DrawTarget == EDrawTarget.None)
				return;

			if (camera == null)
				return;
			if (DrawTarget == EDrawTarget.Game && camera.cameraType != CameraType.Game)
				return;
			if (DrawTarget == EDrawTarget.Scene && camera.cameraType != CameraType.SceneView)
				return;

			Draw(camera);
		}

		private void Draw(Camera camera)
		{
			_drawProfiler.Begin();
			for (int i = 0, count = _allDrawers.Count; i < count; ++i)
			{
				_allDrawers[i].Draw(camera);
			}
			_drawProfiler.End();
		}

		private ObjectDrawer GetOrCreateObjectDrawer()
		{
			if (_objectDrawer == null)
			{
				_objectDrawer = new ObjectDrawer(MaterialUtility.MeshIn, MaterialUtility.MeshOut);
				_allDrawers.Add(_objectDrawer);
			}

			return _objectDrawer;
		}

		private TextDrawer GetOrCreateTextDrawer()
		{
			if (_textDrawer == null)
			{
				_textDrawer = new TextDrawer(MaterialUtility.LineIn, MaterialUtility.LineOut);
				_allDrawers.Add(_textDrawer);
			}

			return _textDrawer;
		}

		private MeshDrawer GetOrCreateMeshDrawer(Mesh mesh)
		{
			if (_meshDrawers.TryGetValue(mesh, out MeshDrawer cachedDrawer) == false)
			{
				MeshTopology topology = mesh.GetTopology(0);

				if (topology >= MeshTopology.Lines)
				{
					cachedDrawer = new MeshDrawer(mesh, MaterialUtility.LineIn, MaterialUtility.LineOut);
					_allDrawers.Add(cachedDrawer);
				}
				else
				{
					cachedDrawer = new MeshDrawer(mesh, null, MaterialUtility.Solid);
					_allDrawers.Add(cachedDrawer);
				}

				_meshDrawers[mesh] = cachedDrawer;
			}

			return cachedDrawer;
		}

		private MeshDrawer GetOrCreateMeshDrawer(Mesh mesh, ref MeshDrawer cachedDrawer)
		{
			if (cachedDrawer == null)
			{
				MeshTopology topology = mesh.GetTopology(0);

				if (topology >= MeshTopology.Lines)
				{
					cachedDrawer = new MeshDrawer(mesh, MaterialUtility.LineIn, MaterialUtility.LineOut);
					_allDrawers.Add(cachedDrawer);
				}
				else
				{
					cachedDrawer = new MeshDrawer(mesh, null, MaterialUtility.Solid);
					_allDrawers.Add(cachedDrawer);
				}

				_meshDrawers[mesh] = cachedDrawer;
			}

			return cachedDrawer;
		}

		private MeshDrawer GetOrCreateWireMeshDrawer(Mesh mesh)
		{
			if (_wireMeshDrawers.TryGetValue(mesh, out MeshDrawer cachedDrawer) == false)
			{
				MeshTopology topology = mesh.GetTopology(0);

				if (topology >= MeshTopology.Lines)
				{
					cachedDrawer = GetOrCreateMeshDrawer(mesh);
				}
				else
				{
					cachedDrawer = new MeshDrawer(mesh, MaterialUtility.MeshIn, MaterialUtility.MeshOut);
					_allDrawers.Add(cachedDrawer);
				}

				_wireMeshDrawers[mesh] = cachedDrawer;
			}

			return cachedDrawer;
		}
	}
}
