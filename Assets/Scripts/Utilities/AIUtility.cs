using UnityEngine;
using UnityEngine.AI;

namespace FusionCasualMMO
{
    /// <summary>
    /// NavMesh を使った移動のための、AI の移動・位置決めでよく使う機能をまとめたユーティリティクラス。
    /// </summary>
    public static class AIUtility
    {
        /// <summary>
        /// 指定した位置を、一番近い有効な NavMesh 上の点に合わせる。パフォーマンスのため2段階で試す。
        /// </summary>
        /// <param name="position">合わせる位置（成功した場合はこの変数自体が書き換わる）</param>
        /// <param name="maxDistance">有効な NavMesh 上の点を探す最大距離</param>
        /// <returns>NavMesh 上に合わせられた場合は true、それ以外は false</returns>
        public static bool SnapToNavMesh(ref Vector3 position, float maxDistance)
        {
            float minSnapDistance = 0.5f;

            // まずはごく短い距離で試す。こちらのほうがずっと処理が軽い
            if (NavMesh.SamplePosition(position, out var hit, minSnapDistance, NavMesh.AllAreas))
            {
                position = hit.position;
                return true;
            }

            // 最大距離が短ければ、これ以上探さない
            if (minSnapDistance >= maxDistance)
                return false;

            // 次に maxDistance までの距離で試す
            if (NavMesh.SamplePosition(position, out hit, maxDistance, NavMesh.AllAreas))
            {
                position = hit.position;
                return true;
            }

            return false;
        }

        /// <summary>
        /// 始点から終点への視線上で、NavMesh の端から最低限の距離を保った位置を計算する。
        /// </summary>
        /// <param name="origin">始点</param>
        /// <param name="destination">目標の位置</param>
        /// <param name="minDistanceFromEdge">NavMesh の端から保つ最低限の距離</param>
        /// <returns>NavMesh の端から最低限の距離を保つよう調整した位置</returns>
        public static Vector3 GetLineOfSightPosition(Vector3 origin, Vector3 destination, float minDistanceFromEdge = 1f)
        {
            // NavMesh.Raycast：NavMesh の上をまっすぐ進み、途中で端（歩けない所）に当たるか調べる。当たらなければ目標の位置をそのまま使う
            if (NavMesh.Raycast(origin, destination, out var hit, NavMesh.AllAreas) == false)
                return destination;

            // 端がすぐ近くなら、始点のまま
            if (hit.distance < minDistanceFromEdge)
                return origin;

            // 端の手前、minDistanceFromEdge だけ戻った位置にする
            var direction = hit.position - origin;
            return hit.position - direction.normalized * minDistanceFromEdge;
        }

        /// <summary>
        /// 指定した半径の範囲内で、視線が通り、NavMesh の端から最低限の距離を保ったランダムな位置を作る。
        /// </summary>
        /// <param name="origin">ランダムな位置を作るときの中心点</param>
        /// <param name="minRadius">中心からの最小距離</param>
        /// <param name="maxRadius">中心からの最大距離</param>
        /// <param name="minDistanceFromEdge">NavMesh の端から保つ最低限の距離</param>
        /// <returns>NavMesh の端から最低限の距離を保った、有効なランダムな位置</returns>
        public static Vector3 RandomLineOfSightPosition(Vector3 origin, float minRadius, float maxRadius, float minDistanceFromEdge = 1f)
        {
            // ランダムな方向と距離を決め（X0Y で地面の上の向きにする）、その先の視線が通る位置を求める
            var randomDirection = Random.insideUnitCircle.normalized.X0Y() * Random.Range(minRadius, maxRadius);
            var destination = GetLineOfSightPosition(origin, origin + randomDirection, minDistanceFromEdge);

            // 最小距離より遠ければ、その位置を使う
            if (Vector3.SqrMagnitude(destination - origin) > minRadius * minRadius)
                return destination;

            // NavMesh の端に近すぎる。反対方向で試す。
            return GetLineOfSightPosition(origin, origin - randomDirection, minDistanceFromEdge);
        }
    }
}
