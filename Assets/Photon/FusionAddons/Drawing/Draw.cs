namespace Fusion.Addons.Drawing
{
	using UnityEngine;

	public static class Draw
	{
		public static readonly Drawing Scene = new Drawing(EDrawTarget.Scene);
		public static readonly Drawing Game  = new Drawing(EDrawTarget.Game);

		public static void Line(Vector3 start, Vector3 end, DrawStyle style)
		{
			Scene.Line(start, end, style);
			Game.Line(start, end, style);
		}

		public static void Plane(Vector3 position, Vector3 normal, Vector3 size, DrawStyle style)
		{
			Scene.Plane(position, normal, size, style);
			Game.Plane(position, normal, size, style);
		}

		public static void Plane(Vector3 position, Quaternion rotation, Vector3 size, DrawStyle style)
		{
			Scene.Plane(position, rotation, size, style);
			Game.Plane(position, rotation, size, style);
		}

		public static void Sphere(Vector3 position, Quaternion rotation, float radius, DrawStyle style)
		{
			Scene.Sphere(position, rotation, radius, style);
			Game.Sphere(position, rotation, radius, style);
		}

		public static void Sphere(Vector3 position, Quaternion rotation, Vector3 scale, DrawStyle style)
		{
			Scene.Sphere(position, rotation, scale, style);
			Game.Sphere(position, rotation, scale, style);
		}

		public static void Capsule(Vector3 position, Quaternion rotation, float radius, float height, DrawStyle style)
		{
			Scene.Capsule(position, rotation, radius, height, style);
			Game.Capsule(position, rotation, radius, height, style);
		}

		public static void Capsule(Vector3 position, Quaternion rotation, Vector3 size, DrawStyle style)
		{
			Scene.Capsule(position, rotation, size, style);
			Game.Capsule(position, rotation, size, style);
		}

		public static void Box(Vector3 position, Quaternion rotation, Vector3 size, DrawStyle style)
		{
			Scene.Box(position, rotation, size, style);
			Game.Box(position, rotation, size, style);
		}

		public static void Cylinder(Vector3 position, Quaternion rotation, float radius, float height, DrawStyle style)
		{
			Scene.Cylinder(position, rotation, radius, height, style);
			Game.Cylinder(position, rotation, radius, height, style);
		}

		public static void Cylinder(Vector3 position, Quaternion rotation, Vector3 scale, DrawStyle style)
		{
			Scene.Cylinder(position, rotation, scale, style);
			Game.Cylinder(position, rotation, scale, style);
		}

		public static void Hemisphere(Vector3 position, Quaternion rotation, float radius, DrawStyle style)
		{
			Scene.Hemisphere(position, rotation, radius, style);
			Game.Hemisphere(position, rotation, radius, style);
		}

		public static void Hemisphere(Vector3 position, Quaternion rotation, Vector3 scale, DrawStyle style)
		{
			Scene.Hemisphere(position, rotation, scale, style);
			Game.Hemisphere(position, rotation, scale, style);
		}

		public static void Mesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale, DrawStyle style)
		{
			Scene.Mesh(mesh, position, rotation, scale, style);
			Game.Mesh(mesh, position, rotation, scale, style);
		}

		public static void WirePlane(Vector3 position, Vector3 normal, Vector3 size, DrawStyle style)
		{
			Scene.WirePlane(position, normal, size, style);
			Game.WirePlane(position, normal, size, style);
		}

		public static void WirePlane(Vector3 position, Quaternion rotation, Vector3 size, DrawStyle style)
		{
			Scene.WirePlane(position, rotation, size, style);
			Game.WirePlane(position, rotation, size, style);
		}

		public static void WireSphere(Vector3 position, Quaternion rotation, float radius, DrawStyle style)
		{
			Scene.WireSphere(position, rotation, radius, style);
			Game.WireSphere(position, rotation, radius, style);
		}

		public static void WireSphere(Vector3 position, Quaternion rotation, Vector3 scale, DrawStyle style)
		{
			Scene.WireSphere(position, rotation, scale, style);
			Game.WireSphere(position, rotation, scale, style);
		}

		public static void WireCapsule(Vector3 position, Quaternion rotation, float radius, float height, DrawStyle style)
		{
			Scene.WireCapsule(position, rotation, radius, height, style);
			Game.WireCapsule(position, rotation, radius, height, style);
		}

		public static void WireCapsule(Vector3 position, Quaternion rotation, Vector3 size, DrawStyle style)
		{
			Scene.WireCapsule(position, rotation, size, style);
			Game.WireCapsule(position, rotation, size, style);
		}

		public static void WireBox(Vector3 position, Quaternion rotation, Vector3 size, DrawStyle style)
		{
			Scene.WireBox(position, rotation, size, style);
			Game.WireBox(position, rotation, size, style);
		}

		public static void WireCylinder(Vector3 position, Quaternion rotation, float radius, float height, DrawStyle style)
		{
			Scene.WireCylinder(position, rotation, radius, height, style);
			Game.WireCylinder(position, rotation, radius, height, style);
		}

		public static void WireCylinder(Vector3 position, Quaternion rotation, Vector3 scale, DrawStyle style)
		{
			Scene.WireCylinder(position, rotation, scale, style);
			Game.WireCylinder(position, rotation, scale, style);
		}

		public static void WireHemisphere(Vector3 position, Quaternion rotation, float radius, DrawStyle style)
		{
			Scene.WireHemisphere(position, rotation, radius, style);
			Game.WireHemisphere(position, rotation, radius, style);
		}

		public static void WireHemisphere(Vector3 position, Quaternion rotation, Vector3 scale, DrawStyle style)
		{
			Scene.WireHemisphere(position, rotation, scale, style);
			Game.WireHemisphere(position, rotation, scale, style);
		}

		public static void WireMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale, DrawStyle style)
		{
			Scene.WireMesh(mesh, position, rotation, scale, style);
			Game.WireMesh(mesh, position, rotation, scale, style);
		}

		public static void Bounds(Vector3 position, Quaternion rotation, Vector3 size, DrawStyle style)
		{
			Scene.Bounds(position, rotation, size, style);
			Game.Bounds(position, rotation, size, style);
		}

		public static void Collider(Collider collider, DrawStyle style)
		{
			Scene.Collider(collider, style);
			Game.Collider(collider, style);
		}

		public static void Collider(BoxCollider collider, DrawStyle style)
		{
			Scene.Collider(collider, style);
			Game.Collider(collider, style);
		}

		public static void Collider(SphereCollider collider, DrawStyle style)
		{
			Scene.Collider(collider, style);
			Game.Collider(collider, style);
		}

		public static void Collider(CapsuleCollider collider, DrawStyle style)
		{
			Scene.Collider(collider, style);
			Game.Collider(collider, style);
		}

		public static void Object(MeshFilter meshFilter, DrawStyle style)
		{
			Scene.Object(meshFilter, style);
			Game.Object(meshFilter, style);
		}

		public static void Object(Renderer renderer, DrawStyle style)
		{
			Scene.Object(renderer, style);
			Game.Object(renderer, style);
		}

		public static void Object(MeshRenderer renderer, DrawStyle style)
		{
			Scene.Object(renderer, style);
			Game.Object(renderer, style);
		}

		public static void Object(SkinnedMeshRenderer renderer, DrawStyle style)
		{
			Scene.Object(renderer, style);
			Game.Object(renderer, style);
		}

		public static void Text(string text, Vector3 position, Quaternion rotation, Vector3 scale, DrawStyle style)
		{
			Scene.Text(text, position, rotation, scale, style);
			Game.Text(text, position, rotation, scale, style);
		}

		public static void Text(string text, Vector3 position, Quaternion rotation, Vector3 scale, Vector3 anchor, DrawStyle style)
		{
			Scene.Text(text, position, rotation, scale, anchor, style);
			Game.Text(text, position, rotation, scale, anchor, style);
		}
	}
}
