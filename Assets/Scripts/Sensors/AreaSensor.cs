using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// エージェントが現在いるエリアを検出・更新するセンサー。
    /// </summary>
    public class AreaSensor : Sensor
    {
        // 非公開メンバー

        private Vector3 _lastPosition; // 前回エリアを調べたときの位置

        // Sensor の処理

        /// <summary>
        /// 今いる位置からエリアを調べ、Agent の AreaId（[Networked]）を更新する。
        /// </summary>
        protected override void OnProcess(NetworkRunner runner)
        {
            // 前回のチェックから十分に移動していなければ、処理をスキップする
            // （距離の2乗が 16 未満 ＝ 4m 未満しか動いていない）
            if (_lastPosition != default && Vector3.SqrMagnitude(Owner.KCC.Position - _lastPosition) < 16f)
                return;

            // 今の位置を記録し、その位置を含むエリアを探す
            _lastPosition = Owner.KCC.Position;
            var area = Owner.Context.AreaManager.GetArea(_lastPosition);

            if (area != null)
            {
                // 古いエリアを置き換えられるのは、新しい有効なエリアだけ
                Owner.AreaId = area.AreaId;
            }
        }
    }
}
