using Unity.Cinemachine;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// 入力した方向へプレイヤーを素早く移動させる、ダッシュのアビリティ。
    /// </summary>
    public class DashAbility : Ability
    {
        // 非公開メンバー

        [SerializeField, Tooltip("Total distance the player will dash in meters.")]
        private float _distance = 5f; // ダッシュで進む距離（m）
        [SerializeField, Tooltip("How long the dash movement takes in seconds.")]
        private float _duration = 0.3f; // ダッシュにかかる時間（秒）
        [SerializeField, Tooltip("Camera that provides visual feedback during the dash.")]
        private CinemachineCamera _dashCamera; // ダッシュ中に切り替えるカメラ（スピード感を出す）
        [SerializeField, Tooltip("Particle effect played during the dash movement.")]
        private ParticleSystem _dashEffect; // ダッシュのエフェクト
        [SerializeField, Tooltip("Sound effect played when the dash begins.")]
        private AudioSetup _dashSound; // ダッシュの音

        // Ability の処理

        /// <summary>
        /// ステート中、ティックごとに呼ばれる：一定時間、入力方向へ高速で移動させる。
        /// </summary>
        protected override void OnFixedUpdate()
        {
            base.OnFixedUpdate();

            // 継続時間を過ぎたらダッシュを終了する
            if (Machine.StateTime > _duration)
            {
                Machine.TryDeactivateState(StateId);
                return;
            }

            // 速さ ＝ 距離 ÷ 時間。入力された移動方向を取得する
            float speed = _distance / _duration;
            var direction = Owner.Input.CurrentInput.GetMoveDirection();

            // 入力された方向がなければ、プレイヤーの正面方向を使う
            if (direction == Vector3.zero)
            {
                direction = Owner.KCC.TransformDirection;
            }

            // 移動と回転を適用する
            // Desires（やりたいこと）：ここに書いた移動・回転を、Player が最後にまとめて KCC に反映する
            Owner.Desires.MoveVelocity = direction * speed;
            Owner.Desires.Rotation = Quaternion.LookRotation(direction);
        }

        /// <summary>
        /// 見た目の処理：ダッシュのアニメーション・カメラ・エフェクト・音を出す。
        /// </summary>
        protected override void OnEnterStateRender()
        {
            base.OnEnterStateRender();

            Owner.Animator.SetTrigger(AnimatorId.Dash);

            // ダッシュ用カメラは、自分が操作するプレイヤーのときだけ使う
            if (Owner.HasStateAuthority)
            {
                _dashCamera.enabled = true;
            }

            _dashEffect.Play();
            Owner.PlaySoundEffect(_dashSound);
        }

        /// <summary>
        /// 見た目の処理：ステートを出るとき、カメラとエフェクトを元に戻す。
        /// </summary>
        protected override void OnExitStateRender()
        {
            _dashCamera.enabled = false;
            _dashEffect.Stop();
        }

    }
}
