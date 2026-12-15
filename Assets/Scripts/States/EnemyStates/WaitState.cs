using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// 敵をランダムな時間だけ待たせてから、次のステートへ移らせるステート。
    /// 待機時間、クールダウン、敵の行動に自然な間を作る、といった用途に使える。
    /// </summary>
    public class WaitState : EnemyStateBehaviour
    {
        // 非公開メンバー

        [SerializeField, Tooltip("Minimum time in seconds the enemy will wait before transitioning")]
        private float _minWaitTime = 1f;   // 最短の待ち時間（秒）
        [SerializeField, Tooltip("Maximum time in seconds the enemy will wait before transitioning. Set to 0 for indefinite wait.")]
        private float _maxWaitTime = 3f;   // 最長の待ち時間（0 なら無限に待つ）
        [SerializeField, Tooltip("Name of the animator boolean parameter to toggle during wait state")]
        private string _waitAnimatorBool; // 待機中にオンにする Animator のパラメーター名

        private float _waitTime; // 今回の待ち時間

        // StateBehaviour の処理

        /// <summary>
        /// ステートに入ったとき：待ち時間を決めて、その場に止まる。
        /// </summary>
        protected override void OnEnterState()
        {
            // 最大待ち時間が設定されていれば、ランダムな待ち時間を計算する
            if (_maxWaitTime > 0f)
            {
                _waitTime = Random.Range(_minWaitTime, _maxWaitTime);
            }

            // 移動を止める（true：今の向きも保つ）
            Owner.StopMovement(true);
        }

        /// <summary>
        /// ステート中、ティックごとに呼ばれる：待ち時間が過ぎたらステートを終える。
        /// </summary>
        protected override void OnFixedUpdate()
        {
            // 最大待ち時間が設定されていれば、待ち時間が過ぎたらこのステートから抜ける
            if (_maxWaitTime > 0f && Machine.StateTime >= _waitTime)
            {
                Machine.TryDeactivateState(StateId);
            }
        }

        /// <summary>
        /// 見た目の処理：待機用のアニメーション（Animator の bool）をオンにする。
        /// </summary>
        protected override void OnEnterStateRender()
        {
            if (_waitAnimatorBool.HasValue())
            {
                Owner.Animator.SetBool(_waitAnimatorBool, true);
            }
        }

        /// <summary>
        /// 見た目の処理：ステートを出るとき、待機用のアニメーションをオフに戻す。
        /// </summary>
        protected override void OnExitStateRender()
        {
            if (_waitAnimatorBool.HasValue())
            {
                Owner.Animator.SetBool(_waitAnimatorBool, false);
            }
        }
    }
}
