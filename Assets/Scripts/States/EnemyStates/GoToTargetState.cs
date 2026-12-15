using Fusion.Addons.FSM;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// 指定した距離を保ちながら、敵をターゲットに向かって移動させるステート。
    /// パフォーマンス最適化のため、ターゲットとの距離に応じて経路探索の更新間隔を変える。
    /// </summary>
    public class GoToTargetState : EnemyStateBehaviour
    {
        // 非公開メンバー

        [SerializeField, Tooltip("Minimum distance to maintain from target when approaching")]
        private float _distanceFromTarget = 0.5f; // ターゲットの手前で止まる距離

        private float _lastPositionUpdate; // 最後に目的地を更新したときの StateTime

        // StateBehaviour の処理

        /// <summary>
        /// ステートに入ってよいか：ターゲットがネットワーク上に存在するときだけ。
        /// </summary>
        protected override bool CanEnterState()
        {
            return Runner.Exists(Owner.Blackboard.Target);
        }

        /// <summary>
        /// ステートに入ったとき：すぐに目的地を計算するよう、前回の更新時刻を大昔にしておく。
        /// </summary>
        protected override void OnEnterState()
        {
            _lastPositionUpdate = float.MinValue;
        }

        /// <summary>
        /// ステート中、ティックごとに呼ばれる：ターゲットの位置へ目的地を更新する。
        /// </summary>
        protected override void OnFixedUpdate()
        {
            var target = Runner.FindObject(Owner.Blackboard.Target);
            if (target == null)
            {
                // ターゲットを見失ったので、少し待ってから戻る
                Machine.ForceActivateState<WaitState>();
                return;
            }

            if (Owner.Blackboard.AtDestination == false)
            {
                // 更新間隔を動的に変える：ターゲットに近いほど頻繁に更新する
                float sqrDistance = Vector3.SqrMagnitude(target.transform.position - Owner.KCC.Position);
                float updateInterval = sqrDistance < 100f ? 0.5f : 1.5f;

                if (Machine.StateTime - _lastPositionUpdate < updateInterval)
                    return;
            }

            // 目的地を更新し、時刻を記録する
            SetTargetDestination(target.transform);
            _lastPositionUpdate = Machine.StateTime;
        }

        // 非公開メンバー

        /// <summary>
        /// ターゲットの手前（自分側に _distanceFromTarget だけずらした位置）を目的地にする。
        /// </summary>
        private void SetTargetDestination(Transform target)
        {
            var directionToOwner = (Owner.KCC.Position - target.position).normalized;
            Owner.Blackboard.Destination = target.position + directionToOwner * _distanceFromTarget;
        }
    }
}
