using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// プレイヤーがポータルで移動するときのステート。回転エフェクトやテレポートの処理を含む。
    /// </summary>
    public class PortalState : PlayerStateBehaviour
    {
        // 公開メンバー

        public Portal       EnterPortal   { get; set; } // 入ったポータル
        public LocalPortal  ExitPortal    { get; set; } // 出るポータル（同じシーン内の移動のときだけ）
        public float        TransferDelay => _minSpinDuration + _teleportEffectDuration; // 別セッションへ移るまでの待ち時間（演出の長さ）

        // 非公開メンバー

        [SerializeField, Tooltip("Minimum time the player must spin before entering the portal")]
        private float _minSpinDuration = 0.4f; // ポータルに入る前に回転する時間
        [SerializeField, Tooltip("Duration of the teleport effect after entering the portal")]
        private float _teleportEffectDuration = 0.4f; // テレポートの演出の時間
        [SerializeField, Tooltip("Initial rotation speed when entering the portal")]
        private float _minSpinSpeed = 500f; // 回転の最初の速さ（度/秒）
        [SerializeField, Tooltip("Maximum rotation speed reached during the portal effect")]
        private float _maxSpinSpeed = 2000f; // 回転の最高の速さ（度/秒）

        private float _currentSpinSpeed; // 今の回転の速さ
        private bool _enterPortalUsed; // 入口のポータルをもう使ったか

        // PlayerState の処理

        /// <summary>
        /// 他のステートへ移ってよいか：常に false（テレポートは中断できない）。
        /// </summary>
        protected override bool CanExitState(AgentStateBehaviour nextState)
        {
            return false;
        }

        /// <summary>
        /// ステートに入ったとき：回転の速さと状態をリセットする。
        /// </summary>
        protected override void OnEnterState()
        {
            _currentSpinSpeed = _minSpinSpeed;
            _enterPortalUsed = false;
        }

        /// <summary>
        /// ステート中、ティックごとに呼ばれる：くるくる回る → ポータルに入って消える → 出口から出る、の順に進める。
        /// </summary>
        protected override void OnFixedUpdate()
        {
            // 回転速度を最大値まで少しずつ上げる
            _currentSpinSpeed = Mathf.Min(_currentSpinSpeed + _maxSpinSpeed * Runner.DeltaTime, _maxSpinSpeed);
            Owner.Desires.Rotation *= Quaternion.Euler(0f, _currentSpinSpeed * Runner.DeltaTime, 0f);

            // 最低限の回転時間が過ぎたらポータルに入る
            if (_enterPortalUsed == false && Machine.StateTime > _minSpinDuration)
            {
                // 入口のポータルを使い（エフェクトが出る）、プレイヤーの見た目を消す
                EnterPortal.Use();
                Owner.VisualRoot.SetActive(false);

                _enterPortalUsed = true;
            }

            // テレポートを完了し、行き先のポータルから出る
            if (ExitPortal != null && Machine.StateTime > _minSpinDuration + _teleportEffectDuration)
            {
                // 見た目を戻し、出口のポータルの位置へテレポートさせ、ステートを終える
                Owner.VisualRoot.SetActive(true);

                ExitPortal.Use(Owner);

                Machine.ForceDeactivateState(StateId);
            }
        }
    }
}
