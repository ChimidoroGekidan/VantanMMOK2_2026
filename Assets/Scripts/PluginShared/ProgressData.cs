using System;
using UnityEngine;
using Fusion;

namespace FusionCasualMMO
{
    /// <summary>
    /// プレイヤーの成長（レベル）に関するデータを入れておくコンテナ。
    /// 各レベルに必要な経験値（XP）などを定義するのに使う。
    /// </summary>
    // ScriptableObject：シーンに置かず、プロジェクト内のファイル（アセット）としてデータを保存できるクラス。
    // CreateAssetMenu：Project ウィンドウの右クリック「Create」メニューから作れるようにする。
    // PluginAssetExportSettings：このアセットの中身をサーバープラグインにも書き出す。
    [CreateAssetMenu(fileName = "ProgressData", menuName = "Fusion Casual MMO/Progress Data", order = 0)]
    [PluginAssetExportSettings(PluginExportOptions.Export)]
    public class ProgressData : ScriptableObject
    {
        [SerializeField]
        private LevelData[] _levels; // レベルごとのデータ（配列の位置 ＝ レベル）

        /// <summary>
        /// 指定したレベルのデータを返す。範囲外なら最初または最後のデータを返す。
        /// </summary>
        public LevelData GetLevelData(int levelIndex)
        {
            // 0 以下なら最初のデータ
            if (levelIndex <= 0)
                return _levels[0];

            // 用意したレベルより上なら、最後のデータ（^1 は「後ろから1番目」という書き方）
            if (levelIndex >= _levels.Length)
                return _levels[^1];

            return _levels[levelIndex];
        }
    }

    /// <summary>
    /// 特定のレベルのデータ（必要な経験値など）。
    /// </summary>
    // [Serializable]：インスペクターで編集・保存できるようにする
    [Serializable]
    public class LevelData
    {
        public int XP = 100; // 次のレベルに必要な経験値
    }
}
