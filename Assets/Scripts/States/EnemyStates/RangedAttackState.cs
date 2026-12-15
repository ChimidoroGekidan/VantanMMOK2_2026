using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// 敵の遠距離攻撃の行動を担当する。弾の発射、エフェクト、ダメージ計算を含む。
    /// </summary>
    public class RangedAttackState : EnemyStateBehaviour
    {
        // 非公開メンバー

        [Header("General")]
        [SerializeField, Tooltip("Component responsible for spawning and managing projectiles")]
        private ProjectileHandler _projectileHandler; // 弾を撃つ・管理するコンポーネント
        [SerializeField, Tooltip("Base damage dealt by the ranged attack")]
        private int _damage = 10; // 基本ダメージ
        [SerializeField, Tooltip("Additional damage per enemy level")]
        private int _damagePerLevel = 1; // レベル1つごとに増えるダメージ
        [SerializeField, Tooltip("Speed at which projectiles travel")]
        private float _projectileSpeed = 10f; // 弾の速さ
        [SerializeField, Tooltip("Total duration of the attack state")]
        private float _attackDuration = 2f; // 攻撃ステート全体の長さ（秒）
        [SerializeField, Tooltip("Delay before projectile is fired after attack starts")]
        private float _fireDelay = 0.8f; // 攻撃開始から弾を撃つまでの時間（ため）
        [SerializeField, Tooltip("Transform marking the position and direction from which projectiles are fired")]
        private Transform _fireTransform; // 弾を撃つ位置と向き

        [Header("Effects")]
        [SerializeField, Tooltip("Delay before attack animation starts playing")]
        private float _animationDelay = 0.2f; // 攻撃アニメーションを始めるまでの時間
        [SerializeField, Tooltip("Particle effect played at the start of the attack")]
        private ParticleSystem _startEffect;
        [SerializeField, Tooltip("Light effect played at the start of the attack")]
        private LightEffect _startLightEffect;
        [SerializeField, Tooltip("Audio played when the enemy speaks during attack")]
        private AudioSetup _attackSpeech;
        [SerializeField, Tooltip("Sound effect played during the attack")]
        private AudioSetup _attackSound;

        // [Networked]：まだ弾を撃っていないか（全員に同期。見た目のエフェクトを止めるのにも使う）
        [Networked]
        private NetworkBool _pendingFire { get; set; }

        private bool _animationPending; // まだアニメーションを始めていないか

        // StateBehaviour の処理

        /// <summary>
        /// Spawned：生成されたとき、弾が当たったら ProcessHit を呼んでもらうよう登録する。
        /// </summary>
        public override void Spawned()
        {
            base.Spawned();

            _projectileHandler.ProcessHit = ProcessHit;
        }

        /// <summary>
        /// 他のステートへ移ってよいか：攻撃が終わるまでは基本的に抜けない。
        /// </summary>
        protected override bool CanExitState(AgentStateBehaviour nextState)
        {
            // アニメーション開始前なら、より優先度の高いステートによる中断を許す
            if (nextState.Priority > Priority && Machine.StateTime < _animationDelay)
                return true;

            return Machine.StateTime >= _attackDuration;
        }

        /// <summary>
        /// ステートに入ったとき：これから撃つ印を付け、その場に止まる。
        /// </summary>
        protected override void OnEnterState()
        {
            _pendingFire = true;

            Owner.StopMovement();
        }

        /// <summary>
        /// ステート中、ティックごとに呼ばれる：向きを合わせ、時間が来たら弾を撃ち、終わったらステートを抜ける。
        /// </summary>
        protected override void OnFixedUpdate()
        {
            if (_pendingFire)
            {
                var target = Runner.FindObject(Owner.Blackboard.Target);
                if (target != null)
                {
                    // 発射する前にターゲットの方を向く
                    Owner.Blackboard.Rotation = Quaternion.LookRotation(target.transform.position - Owner.KCC.Position).eulerAngles.y;
                }

                if (Machine.StateTime > _fireDelay)
                {
                    // 撃つ位置から、前方へ弾を撃つ
                    _projectileHandler.Fire(_fireTransform.position, _fireTransform.forward * _projectileSpeed);
                    _pendingFire = false;
                }
            }

            // 攻撃の時間が終わったら、このステートを抜ける
            if (Machine.StateTime > _attackDuration)
            {
                Machine.TryDeactivateState(StateId);
            }
        }

        /// <summary>
        /// 見た目の処理：ステートに入ったら、ための演出を始める。
        /// </summary>
        protected override void OnEnterStateRender()
        {
            _animationPending = true;

            // 見た目と音のエフェクトを再生する
            Owner.PlaySpeech(_attackSpeech);
            Owner.PlaySoundEffect(_attackSound);

            _startEffect.Play();
            _startLightEffect.Play();
        }

        /// <summary>
        /// 見た目の処理：攻撃アニメーションの開始と、ため演出の終了。
        /// </summary>
        protected override void OnRender()
        {
            if (_animationPending && Machine.StateTime > _animationDelay)
            {
                Owner.Animator.SetTrigger(AnimatorId.RangedAttack);
                _animationPending = false;
            }

            // 弾を発射したら、予備動作のエフェクトを止める
            if (_pendingFire == false && _startEffect.isPlaying)
            {
                _startEffect.Stop();
            }
        }

        /// <summary>
        /// 見た目の処理：ステートを出るとき。
        /// </summary>
        protected override void OnExitStateRender()
        {
            // ステートが中断された場合はエフェクトを片付ける
            _startEffect.Stop();
        }

        // 非公開メソッド

        /// <summary>
        /// 弾が何かに当たったときに呼ばれる：相手が生きていればダメージを与える。
        /// </summary>
        private void ProcessHit(RaycastHit hit)
        {
            var health = hit.collider.GetComponentInParent<Health>();
            if (health != null && health.IsAlive)
            {
                // レベルによる上乗せを含めた合計ダメージを計算する
                health.TakeHit(_damage + Owner.Level * _damagePerLevel, Owner.Object.Id);
            }
        }
    }
}
