using Fusion.Addons.FSM;
using UnityEngine;
using UnityEngine.AI;

namespace FusionCasualMMO
{
    /// <summary>
    /// ターゲットとの間を、攻撃に最適な距離に保つように敵を移動させるステート。
    /// NavMesh のレイキャストを使って、最小/最大距離の範囲内で視線が通る位置を探す。
    /// </summary>
    public class GoToAttackRangeState : EnemyStateBehaviour
    {
        // 非公開メンバー

        [SerializeField, Tooltip("Minimum distance to maintain from target to avoid being too close")]
        private float _minDistance = 3f;           // ターゲットに近づきすぎない距離
        [SerializeField, Tooltip("Maximum distance to maintain from target to stay within attack range")]
        private float _maxDistance = 12f;          // 攻撃が届く最大の距離
        [SerializeField, Tooltip("Angles to check for line of sight (in degrees) relative to target direction")]
        private float[] _anglesFromTarget = { 0f, -30f, 30f, 60f, -60f, 90f, -90f };
        [SerializeField, Tooltip("Time between position updates to avoid excessive recalculations")]
        private float _positionUpdateInterval = 2f; // 位置を計算し直す間隔（秒）

        private float _updateCooldown; // 次に計算するまでの残り時間

        // StateBehaviour の処理

        /// <summary>
        /// ステートに入ってよいか：ターゲットがネットワーク上に存在するときだけ。
        /// </summary>
        protected override bool CanEnterState()
        {
            return Runner.Exists(Owner.Blackboard.Target);
        }

        /// <summary>
        /// ステートに入ったとき：すぐに位置を計算するよう、待ち時間を 0 にする。
        /// </summary>
        protected override void OnEnterState()
        {
            _updateCooldown = 0f;
        }

        /// <summary>
        /// ステート中、ティックごとに呼ばれる：一定間隔で、攻撃しやすい位置を目的地にする。
        /// </summary>
        protected override void OnFixedUpdate()
        {
            // 待ち時間を減らし、まだ残っていれば何もしない
            _updateCooldown -= Runner.DeltaTime;

            if (_updateCooldown > 0f)
                return;

            var target = Runner.FindObject(Owner.Blackboard.Target);
            if (target == null)
            {
                // ターゲットを見失ったので、少し待ってから戻る
                Machine.ForceActivateState<WaitState>();
                return;
            }

            Owner.Blackboard.Destination = GetRangedPosition(target.transform.position);
            _updateCooldown = _positionUpdateInterval;
        }

        // 非公開メンバー

        /// <summary>
        /// 視線を確保しつつ、攻撃に最適な距離を保てる位置を探す。
        /// NavMesh のレイキャストで、ターゲットの周りのいくつかの角度をチェックする。
        /// </summary>
        private Vector3 GetRangedPosition(Vector3 targetPosition)
        {
            // ターゲットから自分へ向かう方向を基準にする
            var currentPosition = Owner.KCC.Position;
            var dirFromTarget = (currentPosition - targetPosition).normalized;

            Vector3 bestPosition = targetPosition;
            float bestSqrDistance = float.MaxValue;

            // ターゲットの周りのいくつかの角度をチェックして、視線が通る位置を探す
            for (int i = 0; i < _anglesFromTarget.Length; i++)
            {
                // 基準の方向を、指定の角度だけ回して、最大距離の位置を候補にする
                var checkDirection = Quaternion.Euler(0f, _anglesFromTarget[i], 0f) * dirFromTarget;
                var checkPosition = targetPosition + checkDirection * _maxDistance;

                // NavMesh のレイキャストで有効な位置を探し、障害物にも対応する
                if (NavMesh.Raycast(targetPosition, checkPosition, out var hit, NavMesh.AllAreas))
                {
                    if (Vector3.SqrMagnitude(hit.position - targetPosition) < _minDistance * _minDistance)
                        continue; // ターゲットに近すぎる位置はスキップする

                    // 引っかからないよう、NavMesh の端から少し離す
                    checkPosition = hit.position - checkDirection * 0.5f;
                }

                // ほとんど移動しないことになる位置はスキップする
                float sqrDistance = Vector3.SqrMagnitude(checkPosition - currentPosition);
                if (sqrDistance < 1f)
                    continue;

                // 今いる場所から一番近い候補を選ぶ（移動が少なくて済む）
                if (sqrDistance < bestSqrDistance)
                {
                    bestPosition = checkPosition;
                    bestSqrDistance = sqrDistance;
                }
            }

            return bestPosition;
        }
    }
}
