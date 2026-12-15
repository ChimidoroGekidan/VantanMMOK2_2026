using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// 基本の移動ステート。プレイヤーの移動と回転を担当する。
    /// </summary>
    public class LocomotionState : PlayerStateBehaviour
    {
        // 非公開メンバー

        [SerializeField, Tooltip("Base movement speed when walking")]
        private float _walkSpeed = 2f; // 歩く速さ
        [SerializeField, Tooltip("Movement speed when sprinting")]
        private float _sprintSpeed = 5f; // 走る速さ
        [SerializeField, Tooltip("How quickly the character rotates to face movement direction")]
        private float _rotationSpeed = 8f; // 向きを変える速さ
        [SerializeField, Tooltip("Audio source for footstep sounds")]
        private AudioSource _footstepSound; // 足音
        [SerializeField, Tooltip("Particle system for dust effects during movement")]
        public ParticleSystem _dustParticles; // 移動中の砂ぼこり

        // 非公開メソッド

        /// <summary>
        /// OnInitialize：最初に1回呼ばれる。砂ぼこりを止めておく。
        /// </summary>
        protected override void OnInitialize()
        {
            _dustParticles.Stop();
        }

        /// <summary>
        /// ステート中、ティックごとに呼ばれる：入力から移動・回転・ジャンプ・調べる、の「やりたいこと」を決める。
        /// </summary>
        protected override void OnFixedUpdate()
        {
            // 今の入力と、プレイヤーの「やりたいこと」（Desires）を取得し、カメラ基準の移動方向を求める
            var input = Owner.Input.CurrentInput;
            var desires = Owner.Desires;

            var moveDirection = input.GetMoveDirection();

            // 移動方向を向くように、キャラクターを滑らかに回転させる
            if (moveDirection != Vector3.zero)
            {
                var currentRotation = Owner.KCC.TransformRotation;
                var targetRotation = Quaternion.LookRotation(moveDirection);
                desires.Rotation = Quaternion.Lerp(currentRotation, targetRotation, _rotationSpeed * Runner.DeltaTime);
            }

            // ダッシュ（スプリント）状態とエリアの制限から、移動速度を決める
            float speed = input.Walk || (Owner.Area != null && Owner.Area.AllowSprint == false) ? _walkSpeed : _sprintSpeed;

            // 移動の速度、ジャンプ（地面にいるときだけ）、調べる（対象があるときだけ）を決める
            desires.MoveVelocity = moveDirection * speed;
            desires.Jump = Owner.KCC.IsGrounded && input.Jump;
            desires.Interact = Owner.Desires.Interactable != null && input.Interact;
        }

        /// <summary>
        /// 見た目の処理：ステートに入ったら砂ぼこりを出し始める。
        /// </summary>
        protected override void OnEnterStateRender()
        {
            _dustParticles.Play();
        }

        /// <summary>
        /// 見た目の処理：毎フレーム、移動に合わせて足音と砂ぼこりを切り替える。
        /// </summary>
        protected override void OnRender()
        {
            var kcc = Owner.KCC;

            // 移動状態に応じて足音を切り替える
            _footstepSound.enabled = kcc.IsGrounded && kcc.RealSpeed > 1f;
            _footstepSound.pitch = kcc.RealSpeed > _sprintSpeed - 1 ? 1.5f : 1f;

            // 移動に応じて砂ぼこりのパーティクルを切り替える
            var emission = _dustParticles.emission;
            emission.enabled = kcc.IsGrounded && kcc.RealSpeed > 1f;
        }

        /// <summary>
        /// 見た目の処理：ステートを出るとき、砂ぼこりを止める。
        /// </summary>
        protected override void OnExitStateRender()
        {
            _dustParticles.Stop();
        }
    }
}
