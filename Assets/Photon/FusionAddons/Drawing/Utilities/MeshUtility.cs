namespace Fusion.Addons.Drawing
{
	using System.Collections.Generic;
	using UnityEngine;

	public static partial class MeshUtility
	{
		public static Mesh Line           = CreateLine(Vector3.forward);
		public static Mesh Plane          = CreatePlane(Vector3.up);
		public static Mesh Sphere         = CreateSphere(3, 0.5f);
		public static Mesh Box            = CreateBox(1.0f, 1.0f, 1.0f);
		public static Mesh Tube           = CreateCylinder(0.5f, 1.0f, 16, false);
		public static Mesh Dome           = CreateHemisphere(0.5f, 16, 8, false);
		public static Mesh Cylinder       = CreateCylinder(0.5f, 1.0f, 16, true);
		public static Mesh Hemisphere     = CreateHemisphere(0.5f, 16, 8, true);
		public static Mesh WirePlane      = CreateWirePlane(Vector3.up);
		public static Mesh WireSphere     = CreateWireSphere();
		public static Mesh WireBox        = CreateWireBox();
		public static Mesh WireCylinder   = CreateWireCylinder();
		public static Mesh WireHemisphere = CreateWireHemisphere();

		public static Mesh CreateLine(Vector3 direction)
		{
			Mesh          mesh     = new Mesh();
			List<Vector3> vertices = new List<Vector3>();
			List<int>     indices  = new List<int>();

			AddLine(vertices, indices, Vector3.zero, Vector3.Normalize(direction));

			mesh.name = "Line";
			mesh.SetVertices(vertices);
			mesh.SetIndices(indices, MeshTopology.Lines, 0, true);

			return mesh;
		}

		public static Mesh CreatePlane(Vector3 normal)
		{
			Quaternion rotation = Quaternion.FromToRotation(Vector3.up, normal);

			Vector3[] vertices =
			{
				new Vector3(-0.5f, 0, -0.5f),
				new Vector3( 0.5f, 0, -0.5f),
				new Vector3(-0.5f, 0,  0.5f),
				new Vector3( 0.5f, 0,  0.5f)
			};

			int[] indices =
			{
				0, 2, 1,
				2, 3, 1
			};

			Vector3[] normals =
			{
				Vector3.up,
				Vector3.up,
				Vector3.up,
				Vector3.up
			};

			Vector2[] uvs =
			{
				new Vector2(0.0f, 0.0f),
				new Vector2(1.0f, 0.0f),
				new Vector2(0.0f, 1.0f),
				new Vector2(1.0f, 1.0f)
			};

			Mesh mesh = new Mesh();
			mesh.name = "Plane";
			mesh.SetVertices(vertices);
			mesh.SetIndices(indices, MeshTopology.Triangles, 0, true);
			mesh.SetNormals(normals);
			mesh.SetUVs(0, uvs);

			return mesh;
		}

		public static Mesh CreateSphere(int subdivisions = 3, float radius = 0.5f)
		{
			float t = (1.0f + Mathf.Sqrt(5.0f)) * 0.5f;

			List<Vector3> vertices = new List<Vector3>
			{
				new Vector3(-1.0f,  t, 0.0f),
				new Vector3( 1.0f,  t, 0.0f),
				new Vector3(-1.0f, -t, 0.0f),
				new Vector3( 1.0f, -t, 0.0f),

				new Vector3( 0.0f, -1.0f,  t),
				new Vector3( 0.0f,  1.0f,  t),
				new Vector3( 0.0f, -1.0f, -t),
				new Vector3( 0.0f,  1.0f, -t),

				new Vector3( t, 0.0f, -1.0f),
				new Vector3( t, 0.0f,  1.0f),
				new Vector3(-t, 0.0f, -1.0f),
				new Vector3(-t, 0.0f,  1.0f)
			};

			for (int i = 0; i < vertices.Count; ++i)
			{
				vertices[i] = vertices[i].normalized * radius;
			}

			List<int[]> faces = new List<int[]>
			{
				new[] { 0, 11, 5 }, new[] { 0,  5,  1 }, new[] {  0,  1,  7 }, new[] {  0, 7, 10 }, new[] { 0, 10, 11 },
				new[] { 1,  5, 9 }, new[] { 5, 11,  4 }, new[] { 11, 10,  2 }, new[] { 10, 7,  6 }, new[] { 7,  1,  8 },
				new[] { 3,  9, 4 }, new[] { 3,  4,  2 }, new[] {  3,  2,  6 }, new[] {  3, 6,  8 }, new[] { 3,  8,  9 },
				new[] { 4,  9, 5 }, new[] { 2,  4, 11 }, new[] {  6,  2, 10 }, new[] {  8, 6,  7 }, new[] { 9,  8,  1 }
			};

			Dictionary<long, int> middlePoints = new Dictionary<long, int>();

			for (int i = 0; i < subdivisions; ++i)
			{
				List<int[]> newFaces = new List<int[]>();

				foreach (int[] face in faces)
				{
					int a = GetMiddlePoint(face[0], face[1], radius, vertices, middlePoints);
					int b = GetMiddlePoint(face[1], face[2], radius, vertices, middlePoints);
					int c = GetMiddlePoint(face[2], face[0], radius, vertices, middlePoints);

					newFaces.Add(new[] { face[0], a, c });
					newFaces.Add(new[] { face[1], b, a });
					newFaces.Add(new[] { face[2], c, b });
					newFaces.Add(new[] {       a, b, c });
				}

				faces = newFaces;
			}

			List<int> triangles = new List<int>();

			foreach (int[] face in faces)
			{
				triangles.Add(face[0]);
				triangles.Add(face[1]);
				triangles.Add(face[2]);
			}

			Mesh mesh = new Mesh();
			mesh.name = "Sphere";
			mesh.SetVertices(vertices);
			mesh.SetTriangles(triangles, 0, true);
			mesh.RecalculateNormals();

			return mesh;

			static int GetMiddlePoint(int i1, int i2, float radius, List<Vector3> vertices, Dictionary<long, int> middlePoints)
			{
				long key = i1 < i2 ? ((long)i1 << 32) + i2 : ((long)i2 << 32) + i1;

				if (middlePoints.TryGetValue(key, out int ret))
					return ret;

				Vector3 v1 = vertices[i1];
				Vector3 v2 = vertices[i2];
				Vector3 middle = ((v1 + v2) * 0.5f).normalized * radius;

				ret = vertices.Count;
				vertices.Add(middle);

				middlePoints.Add(key, ret);
				return ret;
			}
		}

		public static Mesh CreateBox(float width = 1.0f, float height = 1.0f, float depth = 1.0f)
		{
			float halfWidth  = width  * 0.5f;
			float halfHeight = height * 0.5f;
			float halfDepth  = depth  * 0.5f;

			Vector3[] vertices =
			{
				new Vector3(-halfWidth, -halfHeight,  halfDepth),
				new Vector3( halfWidth, -halfHeight,  halfDepth),
				new Vector3( halfWidth,  halfHeight,  halfDepth),
				new Vector3(-halfWidth,  halfHeight,  halfDepth),

				new Vector3( halfWidth, -halfHeight, -halfDepth),
				new Vector3(-halfWidth, -halfHeight, -halfDepth),
				new Vector3(-halfWidth,  halfHeight, -halfDepth),
				new Vector3( halfWidth,  halfHeight, -halfDepth),

				new Vector3(-halfWidth, -halfHeight, -halfDepth),
				new Vector3(-halfWidth, -halfHeight,  halfDepth),
				new Vector3(-halfWidth,  halfHeight,  halfDepth),
				new Vector3(-halfWidth,  halfHeight, -halfDepth),

				new Vector3( halfWidth, -halfHeight,  halfDepth),
				new Vector3( halfWidth, -halfHeight, -halfDepth),
				new Vector3( halfWidth,  halfHeight, -halfDepth),
				new Vector3( halfWidth,  halfHeight,  halfDepth),

				new Vector3(-halfWidth,  halfHeight,  halfDepth),
				new Vector3( halfWidth,  halfHeight,  halfDepth),
				new Vector3( halfWidth,  halfHeight, -halfDepth),
				new Vector3(-halfWidth,  halfHeight, -halfDepth),

				new Vector3(-halfWidth, -halfHeight, -halfDepth),
				new Vector3( halfWidth, -halfHeight, -halfDepth),
				new Vector3( halfWidth, -halfHeight,  halfDepth),
				new Vector3(-halfWidth, -halfHeight,  halfDepth)
			};

			int[] indices =
			{
				 0,  2,  1,    0,  3,  2,
				 4,  6,  5,    4,  7,  6,
				 8, 10,  9,    8, 11, 10,
				12, 14, 13,   12, 15, 14,
				16, 18, 17,   16, 19, 18,
				20, 22, 21,   20, 23, 22
			};

			Vector3 forward = Vector3.forward;
			Vector3 back    = Vector3.back;
			Vector3 left    = Vector3.left;
			Vector3 right   = Vector3.right;
			Vector3 up      = Vector3.up;
			Vector3 down    = Vector3.down;

			Vector3[] normals =
			{
				forward, forward, forward, forward,
				back, back, back, back,
				left, left, left, left,
				right, right, right, right,
				up, up, up, up,
				down, down, down, down
			};

			Vector2 bottomLeft  = new Vector2(0.0f, 0.0f);
			Vector2 bottomRight = new Vector2(1.0f, 0.0f);
			Vector2 topRight    = new Vector2(1.0f, 1.0f);
			Vector2 topLeft     = new Vector2(0.0f, 1.0f);

			Vector2[] uvs =
			{
				bottomLeft, bottomRight, topRight, topLeft,
				bottomLeft, bottomRight, topRight, topLeft,
				bottomLeft, bottomRight, topRight, topLeft,
				bottomLeft, bottomRight, topRight, topLeft,
				bottomLeft, bottomRight, topRight, topLeft,
				bottomLeft, bottomRight, topRight, topLeft,
			};

			Mesh mesh = new Mesh();
			mesh.name = "Box";
			mesh.SetVertices(vertices);
			mesh.SetIndices(indices, MeshTopology.Triangles, 0, true);
			mesh.SetNormals(normals);
			mesh.SetUVs(0, uvs);

			return mesh;
		}

		public static Mesh CreateCylinder(float radius = 0.5f, float height = 1.0f, int segments = 16, bool caps = true)
		{
			List<Vector3> vertices = new List<Vector3>();
			List<int>     indices  = new List<int>();
			List<Vector2> uvs      = new List<Vector2>();
			List<Vector3> normals  = new List<Vector3>();

			float halfHeight = height * 0.5f;

			for (int i = 0; i <= segments; ++i)
			{
				float angle = (i / (float)segments) * Mathf.PI * 2.0f;
				float x     = Mathf.Cos(angle) * radius;
				float z     = Mathf.Sin(angle) * radius;

				vertices.Add(new Vector3(x, -halfHeight, z));
				normals.Add(new Vector3(x, 0.0f, z).normalized);
				uvs.Add(new Vector2(i / (float)segments, 0.0f));

				vertices.Add(new Vector3(x, halfHeight, z));
				normals.Add(new Vector3(x, 0.0f, z).normalized);
				uvs.Add(new Vector2(i / (float)segments, 1.0f));
			}

			for (int i = 0; i < segments; ++i)
			{
				int bottom0 = i * 2;
				int top0    = bottom0 + 1;
				int bottom1 = bottom0 + 2;
				int top1    = bottom1 + 1;

				indices.Add(bottom0);
				indices.Add(top0);
				indices.Add(bottom1);

				indices.Add(top0);
				indices.Add(top1);
				indices.Add(bottom1);
			}

			if (caps == true)
			{
				int bottomCenterIndex = vertices.Count;
				vertices.Add(new Vector3(0.0f, -halfHeight, 0.0f));
				normals.Add(Vector3.down);
				uvs.Add(new Vector2(0.5f, 0.5f));

				for (int i = 0; i < segments; ++i)
				{
					int v0 = i * 2;
					int v1 = ((i + 1) * 2) % (segments * 2);

					indices.Add(bottomCenterIndex);
					indices.Add(v0);
					indices.Add(v1);
				}

				int topCenterIndex = vertices.Count;
				vertices.Add(new Vector3(0.0f, halfHeight, 0.0f));
				normals.Add(Vector3.up);
				uvs.Add(new Vector2(0.5f, 0.5f));

				for (int i = 0; i < segments; ++i)
				{
					int v0 = i * 2 + 1;
					int v1 = ((i + 1) * 2 + 1) % (segments * 2);

					indices.Add(topCenterIndex);
					indices.Add(v1);
					indices.Add(v0);
				}
			}

			Mesh mesh = new Mesh();
			mesh.name = "Cylinder";
			mesh.SetVertices(vertices);
			mesh.SetIndices(indices, MeshTopology.Triangles, 0, true);
			mesh.SetNormals(normals);
			mesh.SetUVs(0, uvs);

			return mesh;
		}

		public static Mesh CreateHemisphere(float radius = 0.5f, int longitudeSegments = 16, int latitudeSegments = 8, bool cap = false)
		{
			List<Vector3> vertices = new List<Vector3>();
			List<int>     indices  = new List<int>();
			List<Vector2> uvs      = new List<Vector2>();
			List<Vector3> normals  = new List<Vector3>();

			for (int latitudeSegment = 0; latitudeSegment <= latitudeSegments; ++latitudeSegment)
			{
				float a1 = Mathf.PI * 0.5f * (latitudeSegment / (float)latitudeSegments);
				float y  = Mathf.Cos(a1);
				float r  = Mathf.Sin(a1);

				for (int longitudeSegment = 0; longitudeSegment <= longitudeSegments; ++longitudeSegment)
				{
					float a2 = (longitudeSegment / (float)longitudeSegments) * Mathf.PI * 2.0f;
					float x  = Mathf.Cos(a2) * r;
					float z  = Mathf.Sin(a2) * r;

					Vector3 pos = new Vector3(x, y, z) * radius;
					vertices.Add(pos);
					normals.Add(pos.normalized);
					uvs.Add(new Vector2(longitudeSegment / (float)longitudeSegments, latitudeSegment / (float)latitudeSegments));
				}
			}

			int stride = longitudeSegments + 1;
			for (int latitudeSegment = 0; latitudeSegment < latitudeSegments; ++latitudeSegment)
			{
				for (int longitudeSegment = 0; longitudeSegment < longitudeSegments; ++longitudeSegment)
				{
					int current = latitudeSegment * stride + longitudeSegment;
					int next = current + stride;

					indices.Add(current);
					indices.Add(current + 1);
					indices.Add(next);

					indices.Add(current + 1);
					indices.Add(next + 1);
					indices.Add(next);
				}
			}

			if (cap == true)
			{
				int centerIndex = vertices.Count;
				vertices.Add(new Vector3(0.0f, 0.0f, 0.0f));
				normals.Add(Vector3.down);
				uvs.Add(new Vector2(0.5f, 0.5f));

				int baseRow = latitudeSegments * stride;
				for (int longitudeSegment = 0; longitudeSegment < longitudeSegments; ++longitudeSegment)
				{
					int v0 = baseRow + longitudeSegment;
					int v1 = baseRow + longitudeSegment + 1;

					indices.Add(centerIndex);
					indices.Add(v0);
					indices.Add(v1);
				}
			}

			Mesh mesh = new Mesh();
			mesh.name = "Hemisphere";
			mesh.SetVertices(vertices);
			mesh.SetIndices(indices, MeshTopology.Triangles, 0, true);
			mesh.SetNormals(normals);
			mesh.SetUVs(0, uvs);

			return mesh;
		}

		public static Mesh CreateWirePlane(Vector3 normal)
		{
			Quaternion rotation = Quaternion.FromToRotation(Vector3.up, normal);

			Vector3[] vertices =
			{
				rotation * new Vector3(-0.5f,  0.0f, -0.5f),
				rotation * new Vector3( 0.5f,  0.0f, -0.5f),
				rotation * new Vector3( 0.5f,  0.0f,  0.5f),
				rotation * new Vector3(-0.5f,  0.0f,  0.5f),
			};

			int[] indices =
			{
				0, 1, 1, 2, 2, 3, 3, 0
			};

			Mesh mesh = new Mesh();
			mesh.name = "WirePlane";
			mesh.SetVertices(vertices);
			mesh.SetIndices(indices, MeshTopology.Lines, 0, true);

			return mesh;
		}

		public static Mesh CreateWireSphere(int segments = 32)
		{
			List<Vector3> vertices = new List<Vector3>();
			List<int>     indices  = new List<int>();

			float   scale  = 0.5f;
			Vector3 offset = Vector3.zero;

			MeshUtility.AddCircle(vertices, indices, Vector3.right, Vector3.forward, scale, offset, segments);
			MeshUtility.AddCircle(vertices, indices, Vector3.up,    Vector3.forward, scale, offset, segments);
			MeshUtility.AddCircle(vertices, indices, Vector3.right, Vector3.up,      scale, offset, segments);

			Mesh mesh = new Mesh();
			mesh.name = "WireSphere";
			mesh.SetVertices(vertices);
			mesh.SetIndices(indices, MeshTopology.Lines, 0, true);

			return mesh;
		}

		public static Mesh CreateWireBox()
		{
			Vector3[] vertices =
			{
				new Vector3(-0.5f, -0.5f, -0.5f),
				new Vector3( 0.5f, -0.5f, -0.5f),
				new Vector3( 0.5f, -0.5f,  0.5f),
				new Vector3(-0.5f, -0.5f,  0.5f),
				new Vector3(-0.5f,  0.5f, -0.5f),
				new Vector3( 0.5f,  0.5f, -0.5f),
				new Vector3( 0.5f,  0.5f,  0.5f),
				new Vector3(-0.5f,  0.5f,  0.5f),
			};

			int[] indices =
			{
				0, 1, 1, 2, 2, 3, 3, 0,
				4, 5, 5, 6, 6, 7, 7, 4,
				0, 4, 1, 5, 2, 6, 3, 7
			};

			Mesh mesh = new Mesh();
			mesh.name = "WireBox";
			mesh.SetVertices(vertices);
			mesh.SetIndices(indices, MeshTopology.Lines, 0, true);

			return mesh;
		}

		public static Mesh CreateWireCylinder(int segments = 32)
		{
			List<Vector3> vertices = new List<Vector3>();
			List<int>     indices  = new List<int>();

			AddCircle(vertices, indices, Vector3.right, Vector3.forward, 0.5f, Vector3.down * 0.5f, segments);
			AddLine(vertices, indices, (Vector3.down + Vector3.forward) * 0.5f, (Vector3.up + Vector3.forward) * 0.5f);
			AddLine(vertices, indices, (Vector3.down + Vector3.left)    * 0.5f, (Vector3.up + Vector3.left)    * 0.5f);
			AddLine(vertices, indices, (Vector3.down + Vector3.right)   * 0.5f, (Vector3.up + Vector3.right)   * 0.5f);
			AddLine(vertices, indices, (Vector3.down + Vector3.back)    * 0.5f, (Vector3.up + Vector3.back)    * 0.5f);
			AddCircle(vertices, indices, Vector3.right, Vector3.forward, 0.5f, Vector3.up * 0.5f, segments);

			Mesh mesh = new Mesh();
			mesh.name = "WireCylinder";
			mesh.SetVertices(vertices);
			mesh.SetIndices(indices, MeshTopology.Lines, 0, true);

			return mesh;
		}

		public static Mesh CreateWireHemisphere(int segments = 32)
		{
			List<Vector3> vertices = new List<Vector3>();
			List<int>     indices  = new List<int>();

			float   scale  = 0.5f;
			Vector3 offset = Vector3.zero;

			AddCircle(vertices, indices, Vector3.right, Vector3.forward, scale, offset, segments);
			AddArc(vertices, indices, Vector3.forward, Vector3.up, scale, offset, 0.0f, 180.0f, segments / 2);
			AddArc(vertices, indices, Vector3.right,   Vector3.up, scale, offset, 0.0f, 180.0f, segments / 2);

			Mesh mesh = new Mesh();
			mesh.name = "WireHemisphere";
			mesh.SetVertices(vertices);
			mesh.SetIndices(indices, MeshTopology.Lines, 0, true);

			return mesh;
		}

		public static void AddLine(List<Vector3> vertices, List<int> indices, Vector3 start, Vector3 end)
		{
			int baseIndex = vertices.Count;

			vertices.Add(start);
			vertices.Add(end);

			indices.Add(baseIndex + 0);
			indices.Add(baseIndex + 1);
		}

		public static void AddCircle(List<Vector3> vertices, List<int> indices, Vector3 axis1, Vector3 axis2, int segments)
		{
			AddCircle(vertices, indices, axis1, axis2, 1.0f, Vector3.zero, segments);
		}

		public static void AddCircle(List<Vector3> vertices, List<int> indices, Vector3 axis1, Vector3 axis2, float radius, Vector3 offset, int segments)
		{
			int baseIndex = vertices.Count;

			for (int i = 0; i < segments; i++)
			{
				float angle0 = 2.0f * Mathf.PI * i / segments;
				float angle1 = 2.0f * Mathf.PI * (i + 1) / segments;

				Vector3 p0 = Mathf.Cos(angle0) * axis1 + Mathf.Sin(angle0) * axis2;
				Vector3 p1 = Mathf.Cos(angle1) * axis1 + Mathf.Sin(angle1) * axis2;

				vertices.Add(p0 * radius + offset);
				vertices.Add(p1 * radius + offset);

				indices.Add(baseIndex + i * 2);
				indices.Add(baseIndex + i * 2 + 1);
			}
		}

		public static void AddArc(List<Vector3> vertices, List<int> indices, Vector3 axis1, Vector3 axis2, float fromAngle, float toAngle, int segments)
		{
			AddArc(vertices, indices, axis1, axis2, 1.0f, Vector3.zero, fromAngle, toAngle, segments);
		}

		public static void AddArc(List<Vector3> vertices, List<int> indices, Vector3 axis1, Vector3 axis2, float radius, Vector3 offset, float fromAngle, float toAngle, int segments)
		{
			int   baseIndex = vertices.Count;
			float baseAngle = 2.0f * Mathf.PI * fromAngle / 360.0f;
			float fullAngle = 2.0f * Mathf.PI * (toAngle - fromAngle) / 360.0f;

			for (int i = 0; i < segments; i++)
			{
				float angle0 = baseAngle + fullAngle * i / segments;
				float angle1 = baseAngle + fullAngle * (i + 1) / segments;

				Vector3 p0 = Mathf.Cos(angle0) * axis1 + Mathf.Sin(angle0) * axis2;
				Vector3 p1 = Mathf.Cos(angle1) * axis1 + Mathf.Sin(angle1) * axis2;

				vertices.Add(p0 * radius + offset);
				vertices.Add(p1 * radius + offset);

				indices.Add(baseIndex + i * 2);
				indices.Add(baseIndex + i * 2 + 1);
			}
		}
	}
}
