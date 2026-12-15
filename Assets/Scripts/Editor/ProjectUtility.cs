using UnityEngine;
using UnityEditor;

namespace FusionCasualMMO
{
    using System.Collections.Generic;

    /// <summary>
    /// Unity エディターのメニューに、このプロジェクト用の便利機能を追加する（エディター専用）。
    /// </summary>
    // 補足：Editor フォルダの中のスクリプトはエディターでだけ使われ、ゲームのビルドには含まれない。
    public static class ProjectUtility
    {
        /// <summary>
        /// メニュー「Assets/Open Server Plugin」：サーバープラグインのソリューション（.sln）を開く。
        /// [MenuItem("…")]：Unity のメニューに項目を追加する属性。
        /// </summary>
        [MenuItem("Assets/Open Server Plugin")]
        public static void OpenServerPlugin()
        {
            // Application.dataPath は Assets フォルダの場所。その1つ上にある Fusion.Plugin フォルダを開く
            Application.OpenURL($"{Application.dataPath}/../Fusion.Plugin/Fusion.Plugin.Custom.sln");
        }

        /// <summary>
        /// メニュー「Tools/Fusion Casual MMO/Reserialize All Prefabs」：
        /// すべてのプレハブを保存し直す（Unity や Fusion を更新した後に、ファイルの形式をそろえるため）。
        /// </summary>
        [MenuItem("Tools/Fusion Casual MMO/Reserialize All Prefabs")]
        public static void ReserializeAllPrefabs()
        {
            int count = 0;

            // プロジェクト内のすべての .prefab ファイルについて
            foreach (string prefabPath in GetAllAssets(".prefab"))
            {
                // プレハブを読み込み、書き換え可能なもの（パッケージ内などでないもの）だけ保存し直す
                GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (PrefabUtility.IsPartOfImmutablePrefab(prefabAsset) == false)
                {
                    Debug.Log($"Reserializing {prefabPath}", prefabAsset);
                    PrefabUtility.SavePrefabAsset(prefabAsset);
                    ++count;
                }
            }

            Debug.LogWarning($"Reserialized {count} prefabs");
        }

        /// <summary>
        /// 指定した文字列（拡張子など）で終わるアセットのパスを、すべて集めて返す。
        /// </summary>
        private static string[] GetAllAssets(string suffix)
        {
            List<string> assetPaths = new List<string>();
            // プロジェクト内のすべてのアセットのパスを調べ、末尾が一致するものを集める
            foreach (string assetPath in AssetDatabase.GetAllAssetPaths())
            {
                if (assetPath.EndsWith(suffix) == true)
                {
                    assetPaths.Add(assetPath);
                }
            }

            return assetPaths.ToArray();
        }
    }
}
