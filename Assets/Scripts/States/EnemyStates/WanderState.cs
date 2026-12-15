using UnityEngine;
using Fusion.Addons.FSM;

namespace FusionCasualMMO
{
    /// <summary>
    /// 敵の徘徊の行動を制御する。決められた範囲内をランダムに移動させつつ、
    /// スポーン地点から一定の距離以上は離れないようにする。
    /// </summary>
    public class WanderState : EnemyStateBehaviour
    {
        // 非公開メンバー

        [SerializeField, Tooltip("Minimum distance the enemy will wander from its spawn point")]
        private float _minWanderDistance = 3f;          // 1回に歩く最短距離
        [SerializeField, Tooltip("Maximum distance the enemy will wander from its current position")]
        private float _maxWanderDistance = 8f;          // 1回に歩く最長距離
        [SerializeField, Tooltip("Maximum allowed distance from spawn point before forcing return")]
        private float _maxDistanceFromSpawnPoint = 25f; // 生まれた場所からこれ以上離れたら戻る
        [SerializeField, Tooltip("Maximum time to stay in wander state before transitioning")]
        private float _maxWanderTime = 8f;              // 徘徊を続ける最長時間（秒）

        // StateBehaviour の処理

        /// <summary>
        /// ステートに入ったとき：歩いていく先をランダムに決める。
        /// </summary>
        protected override void OnEnterState()
        {
            // 「まだ着いていない」状態にする
            Owner.Blackboard.AtDestination = false;

            // スポーン地点から離れすぎていないか確認する
            if (Vector3.Distance(Owner.KCC.Position, Owner.Blackboard.SpawnPosition) > _maxDistanceFromSpawnPoint)
            {
                // スポーン地点の近くへ強制的に戻らせる
                Owner.Blackboard.Destination = AIUtility.RandomLineOfSightPosition(Owner.Blackboard.SpawnPosition, _minWanderDistance, _maxWanderDistance);
            }
            else
            {
                // 現在の位置から徘徊する
                Owner.Blackboard.Destination = AIUtility.RandomLineOfSightPosition(Owner.KCC.Position, _minWanderDistance, _maxWanderDistance);
            }

            if (Owner.DebugLog)
            {
                Debug.Log($"NEW wander destination: {(Vector3)Owner.Blackboard.Destination}");
            }
        }

        /// <summary>
        /// ステート中、ティックごとに呼ばれる：着いたら、または時間切れなら次へ。
        /// </summary>
        protected override void OnFixedUpdate()
        {
            // 目的地に着いたか制限時間を超えたら、待機ステートへ移るか、このステートを終了する
            if (Owner.Blackboard.AtDestination || Machine.StateTime > _maxWanderTime)
            {
                // 待機ステートに移れなければ（待機ステートがない敵など）、徘徊ステートを終える
                if (Machine.TryActivateState<WaitState>() == false)
                {
                    Machine.TryDeactivateState(StateId);
                }
            }
        }
    }
}
