using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// プレイヤーのアビリティ（スキル）の基底クラス。
    /// アビリティは通常の FSM のステートとして実装されていて、クールダウンが終わると発動できる。
    /// </summary>
    public class Ability : PlayerStateBehaviour
    {
        // 公開メソッド

        // クールダウンの残り秒数（RemainingTime は値がないこともあるので、GetValueOrDefault で 0 にする）
        public float Cooldown => _cooldownTimer.RemainingTime(Runner).GetValueOrDefault();

        // 非公開メンバー

        [SerializeField, Tooltip("Duration of the cooldown in seconds before the ability can be used again.")]
        private float _cooldownDuration = 3f; // クールダウンの長さ（秒）
        [SerializeField, Tooltip("If true, the ability starts in cooldown state when initialized.")]
        private bool _startDeactivated; // true なら最初からクールダウン中にする（必殺技など）

        // [Networked]：クールダウンのタイマー（全員に同期。UIのゲージ表示にも使う）
        [Networked]
        private TickTimer _cooldownTimer { get; set; }

        // 公開メソッド

        /// <summary>
        /// クールダウンの進み具合を 0〜1 の値で返す。1 のときはアビリティが使える状態。
        /// </summary>
        public float GetProgress()
        {
            if (Object == null)
                return 0f;

            // 1 −（残り時間 ÷ クールダウンの長さ）
            return Mathf.Clamp01(1f - _cooldownTimer.RemainingTime(Runner).GetValueOrDefault() / Mathf.Max(0.01f, _cooldownDuration));
        }

        /// <summary>
        /// アビリティのクールダウン時間を任意の値に設定する。
        /// </summary>
        public void SetCooldown(float cooldown)
        {
            _cooldownTimer = TickTimer.CreateFromSeconds(Runner, cooldown);
        }

        // StateBehaviour の処理

        /// <summary>
        /// OnInitialize：ステートマシンの準備ができたときに1回呼ばれる。必要なら最初からクールダウン中にする。
        /// </summary>
        protected override void OnInitialize()
        {
            if (_startDeactivated && HasStateAuthority)
            {
                SetCooldown(_cooldownDuration);
            }
        }

        /// <summary>
        /// ステートに入ってよいか（＝アビリティを使えるか）：クールダウンが終わっていれば使える。
        /// </summary>
        protected override bool CanEnterState()
        {
            return _cooldownTimer.ExpiredOrNotRunning(Runner);
        }

        /// <summary>
        /// ステートを出るとき（アビリティが終わったとき）：クールダウンを開始する。
        /// </summary>
        protected override void OnExitState()
        {
            SetCooldown(_cooldownDuration);
        }
    }
}
