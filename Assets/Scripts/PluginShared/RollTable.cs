using UnityEngine;
using Fusion;

namespace FusionCasualMMO
{
    /// <summary>
    /// 重み付きの確率で、プレハブをランダムに選ぶための抽選テーブル（ScriptableObject）。
    /// ドロップアイテム、出現する敵の選択など、ランダム要素のある仕組みに使える。
    /// </summary>
    // CreateAssetMenu：右クリック「Create」メニューから作れるようにする。
    // PluginAssetExportSettings：サーバープラグインにも書き出す。
    [CreateAssetMenu(fileName = "RollTable", menuName = "Fusion Casual MMO/Roll Table", order = 0)]
    [PluginAssetExportSettings(PluginExportOptions.Export)]
    public class RollTable : ScriptableObject
    {
        public RollData[] Entries; // 抽選の候補（プレハブと重み）

        /// <summary>
        /// 重みに従って1つ抽選し、そのプレハブを返す。
        /// 例：重み A=3, B=1 なら、A が 3/4、B が 1/4 の確率で選ばれる。
        /// </summary>
        public NetworkObject Roll()
        {
            int totalProbability = 0;

            // すべての項目の重みの合計を計算する
            for (int i = 0; i < Entries.Length; i++)
            {
                totalProbability += Entries[i].Probability;
            }

            // 確率の合計が0以下なら抽選できない
            if (totalProbability <= 0)
                return null;

            // 0 〜 合計-1 の中からランダムな数を1つ選ぶ
            int targetProbability = UnityEngine.Random.Range(0, totalProbability);
            int currentProbability = 0;

            // 項目を順に見ていき、抽選結果に当たる項目を探す
            // （重みを足していき、選んだ数を超えたところの項目が当たり）
            for (int i = 0; i < Entries.Length; i++)
            {
                currentProbability += Entries[i].Probability;

                if (targetProbability < currentProbability)
                {
                    return Entries[i].Prefab;
                }
            }

            return null;
        }
    }

    /// <summary>
    /// 抽選の候補1つぶん。
    /// </summary>
    [System.Serializable]
    public class RollData
    {
        public NetworkObject Prefab;  // 当たったときに出すプレハブ（空なら「はずれ」）
        public int Probability = 1;   // 重み（大きいほど当たりやすい）
    }
}
