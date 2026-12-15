namespace Fusion.Addons.Drawing
{
	using UnityEngine;

	public interface IShapeDrawer
	{
		void Update(float deltaTime);
		void Draw(Camera camera);
	}
}
