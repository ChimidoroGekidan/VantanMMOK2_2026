#define FUSION_PLUGIN
// ↑ #define：このファイルの中だけで使える記号を定義する。下の #if FUSION_PLUGIN の中身が有効になる。

namespace FusionCasualMMO
{
    using UnityEngine;
    using UnityEditor;
    using UnityEditor.Overlays;
    using UnityEditor.Toolbars;
    using Fusion.Editor;

    /// <summary>
    /// シーンビューに「MMO」というツールバー（オーバーレイ）を追加する（エディター専用）。
    /// サーバープラグイン関連の操作を、ボタン1つで実行できるようにする。
    /// </summary>
    // [Overlay(…)]：シーンビューに重ねて表示するパネルとして登録する属性
    [Overlay(typeof(SceneView), "MMO")]
    public class ProjectToolbarOverlay : ToolbarOverlay
    {
        // サーバープラグインの設定ファイルを読み込む（ボタンから使う）
        public static FusionPluginProjectSettings PluginSettings => AssetDatabase.LoadAssetAtPath<FusionPluginProjectSettings>("Assets/Settings/FusionPluginSettings.asset");

        // ツールバーに並べるボタンを、ID で指定する
        ProjectToolbarOverlay() : base(OpenProjectButton.ID, ExportCodeButton.ID, ExportPrefabsAndScenesButton.ID, BuildAndRunServerButton.ID)
        {
        }
    }

    /// <summary>
    /// ボタン：サーバープラグインのプロジェクトを開く。
    /// </summary>
    // [EditorToolbarElement(ID, …)]：この ID でツールバーのボタンとして登録する属性
    [EditorToolbarElement(ID, typeof(SceneView))]
    public class OpenProjectButton : EditorToolbarButton
    {
        public const string ID = nameof(ProjectToolbarOverlay) + "." + nameof(OpenProjectButton);

        public OpenProjectButton()
        {
            // アイコンとマウスを乗せたときの説明文を設定する
            icon = EditorGUIUtility.IconContent("d_Folder Icon").image as Texture2D;
            tooltip = "Open Fusion Server Plugin Project.";

            // クリック時の処理を登録する（二重登録を防ぐため、一度外してから付ける）
            clicked -= OnClick;
            clicked += OnClick;
        }

        private void OnClick()
        {
#if FUSION_PLUGIN
            ProjectToolbarOverlay.PluginSettings.OpenProject();
#endif
        }
    }

    /// <summary>
    /// ボタン：コード（PluginCodeExportSettings を付けた値など）をサーバープラグインへ書き出す。
    /// </summary>
    [EditorToolbarElement(ID, typeof(SceneView))]
    public class ExportCodeButton : EditorToolbarButton
    {
        public const string ID = nameof(ProjectToolbarOverlay) + "." + nameof(ExportCodeButton);

        public ExportCodeButton()
        {
            icon = EditorGUIUtility.IconContent("d_cs Script Icon").image as Texture2D;
            tooltip = "Export Code to Fusion Server Plugin.";

            clicked -= OnClick;
            clicked += OnClick;
        }

        private void OnClick()
        {
#if FUSION_PLUGIN
            ProjectToolbarOverlay.PluginSettings.ExportCode();
#endif
        }
    }

    /// <summary>
    /// ボタン：プレハブとシーンの情報をサーバープラグインへ書き出す。
    /// </summary>
    [EditorToolbarElement(ID, typeof(SceneView))]
    public class ExportPrefabsAndScenesButton : EditorToolbarButton
    {
        public const string ID = nameof(ProjectToolbarOverlay) + "." + nameof(ExportPrefabsAndScenesButton);

        public ExportPrefabsAndScenesButton()
        {
            icon = EditorGUIUtility.IconContent("d_Prefab On Icon").image as Texture2D;
            tooltip = "Export Prefabs & Scenes to Fusion Server Plugin.";

            clicked -= OnClick;
            clicked += OnClick;
        }

        private void OnClick()
        {
#if FUSION_PLUGIN
            ProjectToolbarOverlay.PluginSettings.ExportPrefabsAndScenes();
#endif
        }
    }

    /// <summary>
    /// ボタン：サーバー（プラグイン入り）をビルドして起動する。
    /// </summary>
    [EditorToolbarElement(ID, typeof(SceneView))]
    public class BuildAndRunServerButton : EditorToolbarButton
    {
        public const string ID = nameof(ProjectToolbarOverlay) + "." + nameof(BuildAndRunServerButton);

        public BuildAndRunServerButton()
        {
            icon = EditorGUIUtility.IconContent("ParticleSystemForceField Gizmo").image as Texture2D;
            tooltip = "Build & Run Fusion Server.";

            clicked -= OnClick;
            clicked += OnClick;
        }

        private void OnClick()
        {
#if FUSION_PLUGIN
            ProjectToolbarOverlay.PluginSettings.BuildAndRun();
#endif
        }
    }
}
