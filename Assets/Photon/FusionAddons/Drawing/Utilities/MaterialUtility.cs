namespace Fusion.Addons.Drawing
{
	using UnityEngine;

	public static class MaterialUtility
	{
		public static readonly Material Solid   = CreateMaterial("Hidden/Photon/Drawing/Solid",   true);
		public static readonly Material LineIn  = CreateMaterial("Hidden/Photon/Drawing/LineIn",  true);
		public static readonly Material LineOut = CreateMaterial("Hidden/Photon/Drawing/LineOut", true);
		public static readonly Material MeshIn  = CreateMaterial("Hidden/Photon/Drawing/MeshIn",  true);
		public static readonly Material MeshOut = CreateMaterial("Hidden/Photon/Drawing/MeshOut", true);

		private static Material CreateMaterial(string shaderPath, bool enableInstancing)
		{
			Material material = new Material(Shader.Find(shaderPath));
			material.hideFlags = HideFlags.HideAndDontSave;
			material.enableInstancing = enableInstancing;
			return material;
		}
	}
}
