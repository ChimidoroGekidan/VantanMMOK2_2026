using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// ダメージを受けたときの、敵の被弾硬直ステート。このステートの間、敵は一時的に怯んで
    /// 何も行動できない。一定時間が経つと自動的にこのステートから抜ける。
    /// </summary>
    public class HitRecoveryState : AgentStateBehaviour
    {
        // 非公開メンバー

        [SerializeField, Tooltip("How long the enemy remains stunned after taking damage")]
        private float _duration = 0.2f; // ひるむ時間（秒）

        // StateBehaviour の処理

        /// <summary>
        /// 他のステートへ移ってよいか：常に false（時間が来るまで抜けられない）。
        /// </summary>
        protected override bool CanExitState(AgentStateBehaviour nextState)
        {
            // 被弾硬直は中断できない
            return false;
        }

        /// <summary>
        /// ステートに入ったとき。
        /// </summary>
        protected override void OnEnterState()
        {
            // 持ち主が敵なら（is Enemy enemy：Enemy 型のときだけ enemy として使える）
            if (Owner is Enemy enemy)
            {
                // 被弾硬直に入ったら、すぐにすべての移動を止める
                enemy.StopMovement(true);
            }
        }

        /// <summary>
        /// ステート中、ティックごとに呼ばれる。時間が来たらステートを終える。
        /// </summary>
        protected override void OnFixedUpdate()
        {
            // StateTime：このステートに入ってからの経過秒数。
            // ForceDeactivateState：CanExitState を無視して強制的にステートを終える
            if (Machine.StateTime > _duration)
            {
                Machine.ForceDeactivateState(StateId);
            }
        }
    }
}
