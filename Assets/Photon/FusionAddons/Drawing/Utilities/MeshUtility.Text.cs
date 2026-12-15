namespace Fusion.Addons.Drawing
{
	using System.Collections.Generic;
	using UnityEngine;

	public static partial class MeshUtility
	{
		private static readonly List<Vector3> _textVertices = new List<Vector3>();
		private static readonly List<int>     _textIndices  = new List<int>();

		public static void SetText(Mesh mesh, string text, out Vector3 size)
		{
			_textVertices.Clear();
			_textIndices.Clear();

			size = new Vector3(0.0f, _invalidCharMesh.Size.y * 0.6f);

			foreach (char character in text)
			{
				int      baseCount = _textVertices.Count;
				CharMesh charMesh  = character < _charMeshes.Length ? _charMeshes[character] : _invalidCharMesh;

				foreach (Vector3 vertex in charMesh.Vertices)
				{
					_textVertices.Add(vertex + new Vector3(size.x, 0.0f));
				}

				foreach (int index in charMesh.Indices)
				{
					_textIndices.Add(baseCount + index);
				}

				size.x += charMesh.Size.x;
			}

			mesh.SetVertices(_textVertices);
			mesh.SetIndices(_textIndices, MeshTopology.Lines, 0, true);
		}

		private sealed class CharMesh
		{
			public readonly Vector3   Size;
			public readonly Vector3[] Vertices;
			public readonly int[]     Indices;

			public CharMesh(Vector3 size, Vector3[] vertices, int[] indices)
			{
				Size     = size;
				Vertices = vertices;
				Indices  = indices;
			}
		}
	}
}
