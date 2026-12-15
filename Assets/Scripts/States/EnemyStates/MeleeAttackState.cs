using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// 敵の近接攻撃の行動を担当する。ダメージ計算、当たり判定、攻撃アニメーションを含む。
    /// 当たり判定にはボックスキャストを使う。
    /// </summary>
    public class MeleeAttackState : EnemyStateBehaviour
    {
        // 非公開メンバー

        [SerializeField, Tooltip("Base damage dealt to the target per hit")]
        private int _damage = 10; // 基本ダメージ
        [SerializeField, Tooltip("Additional damage per enemy level")]
        private int _damagePerLevel = 1; // レベル1つごとに増えるダメージ
        [SerializeField, Tooltip("Total duration of the attack state")]
        private float _attackDuration = 2f; // 攻撃ステート全体の長さ（秒）
        [SerializeField, Tooltip("Delay before the actual hit is registered")]
        private float _hitDelay = 0.5f; // 攻撃開始から当たり判定までの時間（腕を振り下ろすまで）
        [SerializeField, Tooltip("Delay before the attack animation starts")]
        private float _animationDelay = 0.2f; // 攻撃アニメーションを始めるまでの時間
        [SerializeField, Tooltip("Layer mask for hit detection")]
        private LayerMask _hitMask;
        [SerializeField, Tooltip("Size of the attack hitbox")]
        private Vector3 _attackBoxExtents = new (0.5f, 1f, 0.5f); // 当たり判定の箱の大きさ（半分の寸法）
        [SerializeField, Tooltip("Audio played when enemy starts attacking")]
        private AudioSetup _attackSpeech;
        [SerializeField, Tooltip("Sound effect played during attack")]
        private AudioSetup _attackSound;
        [SerializeField, Tooltip("Sound effect played when attack hits target")]
        private AudioSetup _bodyHitSound;

        // [Networked]：攻撃が当たった回数（全員に同期）。OnChangedRender：値が変わったら、各自の画面で指定のメソッドを呼ぶ
        [Networked, OnChangedRender(nameof(BodyHitCountChanged))]
        private int _bodyHitCount { get; set; }

        private Collider[] _hitColliders; // 当たり判定の結果を入れる配列（使い回す）

        private bool _attackPending; // まだ当たり判定をしていないか
        private bool _animationPending; // まだアニメーションを始めていないか

        // StateBehaviour の処理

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
        /// ステートに入ったとき：これから攻撃する印を付ける。
        /// </summary>
        protected override void OnEnterState()
        {
            _attackPending = true;
        }

        /// <summary>
        /// ステート中、ティックごとに呼ばれる：向きを合わせ、時間が来たら当たり判定、終わったらステートを抜ける。
        /// </summary>
        protected override void OnFixedUpdate()
        {
            if (_attackPending)
            {
                var target = Runner.FindObject(Owner.Blackboard.Target);
                if (target != null)
                {
                    // 攻撃を始める前にターゲットの方を向く
                    Owner.Blackboard.Rotation = Quaternion.LookRotation(target.transform.position - Owner.KCC.Position).eulerAngles.y;
                }
            }

            // 攻撃の時刻になったら、1回だけ当たり判定をする
            if (_attackPending && Machine.StateTime > _hitDelay)
            {
                Attack();
                _attackPending = false;
            }

            // 攻撃の時間が終わったら、このステートを抜ける
            if (Machine.StateTime > _attackDuration)
            {
                Machine.TryDeactivateState(StateId);
            }
        }

        /// <summary>
        /// 見た目の処理：ステートに入ったら声と効果音を出す。
        /// </summary>
        protected override void OnEnterStateRender()
        {
            _animationPending = true;

            Owner.PlaySpeech(_attackSpeech);
            Owner.PlaySoundEffect(_attackSound);
        }

        /// <summary>
        /// 見た目の処理：少し待ってから攻撃アニメーションを再生する。
        /// </summary>
        protected override void OnRender()
        {
            if (_animationPending && Machine.StateTime > _animationDelay)
            {
                Owner.Animator.SetTrigger(AnimatorId.MeleeAttack);
                _animationPending = false;
            }
        }

        // 非公開メソッド

        /// <summary>
        /// 当たり判定：敵の前方の箱の中にいる相手にダメージを与える。
        /// </summary>
        private void Attack()
        {
            // 初回だけ配列を作る（最大4つまで当たり判定する）
            _hitColliders ??= new Collider[4];

            // 当たり判定の箱を、敵の足元（ルート）より少し前方かつ上に置く
            var hitboxCenter = transform.position + transform.forward + Vector3.up;
            int hitCount = Runner.GetPhysicsScene().OverlapBox(hitboxCenter, _attackBoxExtents, _hitColliders, transform.rotation, _hitMask);

            // 当たったコライダーのうち、生きている相手（Health を持つ）にダメージを与える
            for (int i = 0; i < hitCount; i++)
            {
                var health = _hitColliders[i].GetComponentInParent<Health>();
                if (health != null && health.IsAlive)
                {
                    // レベルによる上乗せを含めた合計ダメージを計算する
                    health.TakeHit(_damage + Owner.Level * _damagePerLevel, Owner.Object.Id);
                    _bodyHitCount++;
                }
            }
        }

        /// <summary>
        /// _bodyHitCount が変わったとき（攻撃が当たったとき）に、全員の画面で呼ばれる：命中音を出す。
        /// </summary>
        private void BodyHitCountChanged()
        {
            Owner.PlaySoundEffect(_bodyHitSound);
        }
    }
}
