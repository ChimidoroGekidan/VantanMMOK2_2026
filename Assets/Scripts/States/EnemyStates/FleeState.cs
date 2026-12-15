using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// ターゲットから逃げるときの敵の行動を制御する。敵はターゲットから離れるように移動し、
    /// 時間とともに恐怖度が少しずつ下がっていく。
    /// </summary>
    public class FleeState : EnemyStateBehaviour
    {
        // 非公開メンバー

        [SerializeField, Tooltip("Rate at which fear decreases per second")]
        private float _fearDecreaseRate = 0.2f;  // 1秒あたりに恐怖度が下がる量

        [SerializeField, Tooltip("Minimum distance to maintain from target while fleeing")]
        private float _minFleeDistance = 4f;     // 1回に逃げる距離

        // StateBehaviour の処理

        /// <summary>
        /// ステート中、ティックごとに呼ばれる。
        /// </summary>
        protected override void OnFixedUpdate()
        {
            // ref var：Blackboard（構造体）をコピーせず、本物を直接書き換えるために参照で受け取る
            ref var blackboard = ref Owner.Blackboard;

            // 時間とともに恐怖度を下げる（0未満にはならない）
            blackboard.Fear = Mathf.Max(0f, blackboard.Fear - _fearDecreaseRate * Runner.DeltaTime);

            // 今の逃走先に着いたら、新しい逃走先を決める
            if (blackboard.AtDestination)
            {
                blackboard.Destination = GetFleeDestination();
            }
        }

        // 非公開メソッド

        /// <summary>
        /// ターゲットと反対の方向にある逃走先を計算する。
        /// </summary>
        private Vector3 GetFleeDestination()
        {
            ref var blackboard = ref Owner.Blackboard;
            var target = Runner.FindObject(blackboard.Target);

            // ターゲットが見つからなければ、目的地は変えない
            if (target == null)
                return blackboard.Destination;

            // ターゲットから離れる方向のベクトルを計算する
            var directionFromTarget = (Owner.KCC.Position - target.transform.position).normalized;
            // 反対方向へ、最低限の逃走距離だけ離れた位置を目的地にする
            return Owner.KCC.Position + directionFromTarget * _minFleeDistance;
        }
    }
}
