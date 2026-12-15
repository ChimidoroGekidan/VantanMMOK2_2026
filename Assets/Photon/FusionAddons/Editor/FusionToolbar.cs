namespace Fusion.Editor
{
	using UnityEngine;
	using UnityEditor;
	using UnityEditor.Overlays;
	using UnityEditor.Toolbars;

	[Overlay(typeof(SceneView), "Fusion")]
	public class FusionToolbar : ToolbarOverlay
	{
		FusionToolbar() : base(OpenNetworkProjectConfigButton.ID, PingPhotonAppSettingsButton.ID)
		{
		}
	}

	[EditorToolbarElement(ID, typeof(SceneView))]
	public class OpenNetworkProjectConfigButton : EditorToolbarButton
	{
		public const string ID = nameof(FusionToolbar) + "." + nameof(OpenNetworkProjectConfigButton);

		public OpenNetworkProjectConfigButton()
		{
			icon = EditorGUIUtility.IconContent("d_Settings@2x").image as Texture2D;

			clicked -= OnClick;
			clicked += OnClick;
		}

		private void OnClick()
		{
			NetworkProjectConfigUtilities.EnsureNetworkProjectConfigAssetExists();
			NetworkProjectConfigUtilities.PingGlobalConfigAsset(true);
		}
	}

	[EditorToolbarElement(ID, typeof(SceneView))]
	public class PingPhotonAppSettingsButton : EditorToolbarButton
	{
		public const string ID = nameof(FusionToolbar) + "." + nameof(PingPhotonAppSettingsButton);

		public PingPhotonAppSettingsButton()
		{
			icon = EditorGUIUtility.IconContent("d_CloudConnect@2x").image as Texture2D;
			tooltip = "Select Photon Realtime Settings.";

			clicked -= OnClick;
			clicked += OnClick;
		}

		private void OnClick()
		{
			PhotonAppSettingsEditor.EnsurePhotonAppSettingsAssetExists();
			PhotonAppSettingsEditor.PingPhotonAppSettingsAsset();
		}
	}
}
