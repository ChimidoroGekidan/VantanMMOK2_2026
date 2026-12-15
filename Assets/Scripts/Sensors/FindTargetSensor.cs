using System.Collections.Generic;
using Fusion;
using UnityEngine;
using UnityEngine.AI;

namespace FusionCasualMMO
{
    /// <summary>
    /// 敵が狙うべき有効なターゲットを探して選ぶセンサー。
    /// 2段階のターゲット選択を行う：
    /// 1. 「第六感」の範囲内にいる近くのターゲットには、すぐに交戦する
    /// 2. すぐ狙えるターゲットがいなければ、スポーン地点を基準にした範囲内でターゲットを探す
    /// </summary>
    public class FindTargetSensor : EnemySensor
    {
        // 非公開メンバー

        [SerializeField, Tooltip("Enemy will always engage target that is closer than this distance, regardless of other conditions.")]
        private float _sixthSenseDistance = 6f;            // この距離内なら無条件で狙う
        [SerializeField, Tooltip("Maximum distance from spawn point to search for new targets.")]
        private float _searchDistanceFromSpawnPoint = 15f; // 新しい相手を探す範囲（生まれた場所から）
        [SerializeField, Tooltip("Maximum distance from spawn point to pursue current target.")]
        private float _pursueDistanceFromSpawnPoint = 30f; // 今の相手を追いかける範囲（生まれた場所から）
        [SerializeField, Tooltip("Distance bonus applied to current target to prevent target switching when similar targets are available.")]
        private float _currentTargetDistanceBonus = 3f;    // 今の相手を優先するためのおまけ距離

        private List<Player> _players = new(32); // プレイヤーを集める作業用リスト

        // Sensor の処理

        /// <summary>
        /// 狙う相手を決めて、敵のブラックボードの Target に書き込む。
        /// </summary>
        protected override void OnProcess(NetworkRunner runner)
        {
            // 同じエリアにプレイヤーがいなければ、処理をスキップする
            if (Owner.Area != null && Owner.Area.PlayerCount == 0)
                return;

            // 同期されている（関心範囲内の）プレイヤーをすべて集める
            runner.GetAllBehaviours(_players);

            // まずは「第六感」の範囲内で、すぐ狙えるターゲットを探す
            var bestTarget = GetCloseTarget(_players);
            if (bestTarget == null)
            {
                // すぐ狙えるターゲットがいなければ、スポーン地点を基準にした範囲内で探す
                bestTarget = SearchForTarget(_players);
            }

            // 見つかった相手の NetworkObject（ID として保存される）をターゲットにする。いなければ「なし」
            Owner.Blackboard.Target = bestTarget != null ? bestTarget.Object : default;

            // 作業用リストを空にしておく
            _players.Clear();
        }

        // 非公開メソッド

        /// <summary>
        /// 「第六感」の範囲内で、一番近い有効なターゲットを探す。
        /// 現在のターゲットには距離のボーナスを与えて優先する。
        /// </summary>
        private Player GetCloseTarget(List<Player> players)
        {
            float bestSqrDistance = float.MaxValue;
            Player bestTarget = null;

            for (int i = 0; i < players.Count; i++)
            {
                var player = players[i];

                if (IsTargetValid(player) == false)
                    continue;

                float sqrDistance = Vector3.SqrMagnitude(player.transform.position - Owner.KCC.Position);

                // ターゲットが頻繁に切り替わらないよう、現在のターゲットには距離のボーナスを与える
                if (player.Object == Owner.Blackboard.Target)
                {
                    sqrDistance -= _currentTargetDistanceBonus * _currentTargetDistanceBonus;
                }

                // 第六感の範囲外なら対象外
                if (sqrDistance > _sixthSenseDistance * _sixthSenseDistance)
                    continue;

                // これまでで一番近ければ記録する
                if (sqrDistance < bestSqrDistance)
                {
                    bestSqrDistance = sqrDistance;
                    bestTarget = player;
                }
            }

            return bestTarget;
        }

        /// <summary>
        /// スポーン地点を基準にした範囲内で、有効なターゲットを探す。
        /// </summary>
        private Player SearchForTarget(List<Player> players)
        {
            var spawnPosition = (Vector3)Owner.Blackboard.SpawnPosition;
            var currentTarget = Owner.Blackboard.Target;

            float bestSqrDistance = float.MaxValue;
            Player bestTarget = null;

            for (int i = 0; i < players.Count; i++)
            {
                var player = players[i];

                if (IsTargetValid(player) == false)
                    continue;

                bool isCurrentTarget = player.Object == currentTarget;

                // 現在のターゲットかどうかで、異なる距離の上限を使う
                float maxSqrDistance = isCurrentTarget ? _pursueDistanceFromSpawnPoint * _pursueDistanceFromSpawnPoint
                    : _searchDistanceFromSpawnPoint * _searchDistanceFromSpawnPoint;
                float sqrDistance = Vector3.SqrMagnitude(player.transform.position - spawnPosition);

                // 範囲外、またはこれまでの候補より遠ければ対象外
                if (sqrDistance > maxSqrDistance || sqrDistance >= bestSqrDistance)
                    continue;

                // 見えていない（後ろにいる、壁の向こう）なら対象外
                if (CanSeeTarget(player) == false)
                    continue;

                // ターゲットが頻繁に切り替わらないよう、現在のターゲットには距離のボーナスを与える
                if (isCurrentTarget)
                {
                    sqrDistance -= _currentTargetDistanceBonus * _currentTargetDistanceBonus;
                }

                bestSqrDistance = sqrDistance;
                bestTarget = player;
            }

            return bestTarget;
        }

        /// <summary>
        /// 狙ってよい相手か（関心範囲内にいて、同じエリアにいて、生きている）を判定する。
        /// </summary>
        private bool IsTargetValid(Player player)
        {
            // 関心範囲（AoI）の外にいるプレイヤーは対象にしない。
            // プレイヤーが復活してHPが回復していても、位置はまだ
            // 倒れた場所のままになっている可能性があるため。
            if (player.gameObject.activeSelf == false)
                return false;

            if (player.AreaId != Owner.AreaId && Owner.AreaId >= 0)
                return false; // プレイヤーは別のエリアにいる

            return player.Health.IsAlive;
        }

        /// <summary>
        /// 相手が見えているか（自分の前方にいて、間に障害物がない）を判定する。
        /// </summary>
        private bool CanSeeTarget(Player target)
        {
            // 補足：内積が0より大きいか小さいかだけを見るので、
            // 方向ベクトルを正規化する必要はない
            var dirToTarget = target.KCC.Position - Owner.KCC.Position;

            // ターゲットが自分の前方にいるか確認する
            if (Vector3.Dot(Owner.KCC.TransformDirection, dirToTarget) < 0f)
                return false;

            // 視線が通っているかを、NavMesh のレイキャストで効率よくチェックする
            return NavMesh.Raycast(Owner.KCC.Position, target.KCC.Position, out _, NavMesh.AllAreas) == false;
        }
    }
}
