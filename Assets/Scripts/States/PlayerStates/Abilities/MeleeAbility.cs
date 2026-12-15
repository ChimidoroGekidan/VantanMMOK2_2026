using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// プレイヤーの近接攻撃のアビリティ。当たり判定、ダメージ計算、見た目と音のエフェクトを含む。
    /// 当たり判定にはボックスキャストを使い、プレイヤーの正面にいる一番近い敵へ自動的に向く。
    /// </summary>
    public class MeleeAbility : Ability
    {
        // 非公開メンバー

        [SerializeField, Tooltip("Base damage dealt by the melee attack")]
        private int _damage = 10; // 基本ダメージ
        [SerializeField, Tooltip("Additional damage per level")]
        private int _damagePerLevel = 1; // レベル1つごとに増えるダメージ
        [SerializeField, Tooltip("Total duration of the attack animation")]
        private float _attackDuration = 2f; // 攻撃全体の長さ（秒）
        [SerializeField, Tooltip("Delay before the hit detection occurs")]
        private float _hitDelay = 0.5f; // 攻撃開始から当たり判定までの時間
        [SerializeField, Tooltip("Speed at which the player rotates to face the target")]
        private float _rotateToTargetSpeed = 15f; // 敵の方へ向く速さ
        [SerializeField, Tooltip("Layer mask for enemy detection")]
        private LayerMask _enemyMask; // 自動で向く対象（敵）のレイヤー
        [SerializeField, Tooltip("Half-size of the attack hitbox")]
        private Vector3 _attackBoxExtents = new (1f, 0.5f, 0.8f); // 当たり判定の箱の大きさ（半分の寸法）
        [SerializeField, Tooltip("Layer mask for hit detection")]
        private LayerMask _hitMask; // 当たり判定の対象のレイヤー
        [SerializeField, Tooltip("Visual effect for the sword swoosh")]
        private ParticleSystem _swordEffect; // 剣の軌跡のエフェクト
        [SerializeField, Tooltip("Time range during which the sword effect is visible")]
        private Vector2 _swordEffectTimeRange; // 軌跡を出す時間の範囲（開始秒, 終了秒）

        [Header("Audio")]
        [SerializeField, Tooltip("Voice line played during attack")]
        private AudioSetup _attackSpeech;
        [SerializeField, Tooltip("Sound effect for the attack swing")]
        private AudioSetup _attackSound;
        [SerializeField, Tooltip("Sound effect for hitting an enemy")]
        private AudioSetup _bodyHitSound;
        [SerializeField, Tooltip("Sound effect for hitting foliage")]
        private AudioSetup _foliageHitSound;

        // [Networked]：何に当たったか（全員に同期）。OnChangedRender：値が変わったら各自の画面で HitTypeChanged を呼ぶ
        [Networked, OnChangedRender(nameof(HitTypeChanged))]
        private EHitType _hitType { get; set; }

        private Collider[] _hitColliders; // 当たり判定の結果を入れる配列（使い回す）
        private bool _attackPending; // まだ当たり判定をしていないか
        private Quaternion _attackRotation; // 攻撃する向き

        // Ability の処理

        /// <summary>
        /// 他のステートへ移ってよいか：攻撃が終わるまでは抜けない。
        /// </summary>
        protected override bool CanExitState(AgentStateBehaviour nextState)
        {
            base.CanExitState(nextState);

            return Machine.StateTime >= _attackDuration;
        }

        /// <summary>
        /// ステートに入ったとき（攻撃開始）：攻撃する向きを決め、状態をリセットする。base.～ は親クラス（Ability）の同じメソッドも実行する。
        /// </summary>
        protected override void OnEnterState()
        {
            base.OnEnterState();

            _attackPending = true;
            _attackRotation = Quaternion.LookRotation(GetAttackDirection());
            _hitType = EHitType.None;
        }

        /// <summary>
        /// ステート中、ティックごとに呼ばれる：時間が来たら当たり判定、向きを合わせ、終わったらステートを抜ける。
        /// </summary>
        protected override void OnFixedUpdate()
        {
            base.OnFixedUpdate();

            // 攻撃の発生までの遅延が過ぎたら、攻撃を実行する
            if (_attackPending && Machine.StateTime > _hitDelay)
            {
                Attack();
                _attackPending = false;
            }

            // ターゲットの方へ滑らかに回転する
            Owner.Desires.Rotation = Quaternion.Lerp(Owner.KCC.TransformRotation, _attackRotation, _rotateToTargetSpeed * Runner.DeltaTime);

            // 攻撃の継続時間が過ぎたらアビリティを終了する
            if (Machine.StateTime > _attackDuration)
            {
                Machine.TryDeactivateState(StateId);
            }
        }

        /// <summary>
        /// 見た目の処理：剣のエフェクト、攻撃アニメーション（2種類からランダム）、声と音を出す。
        /// </summary>
        protected override void OnEnterStateRender()
        {
            base.OnEnterStateRender();

            _swordEffect.Play();

            // 攻撃アニメーションをランダムに再生する
            Owner.Animator.SetInteger(AnimatorId.AttackId, Random.Range(0, 2));
            Owner.Animator.SetTrigger(AnimatorId.MeleeAttack);

            Owner.PlaySpeech(_attackSpeech);
            Owner.PlaySoundEffect(_attackSound);
        }

        /// <summary>
        /// 見た目の処理：決めた時間の範囲だけ、剣の軌跡を出す。
        /// </summary>
        protected override void OnRender()
        {
            base.OnRender();

            var emission = _swordEffect.emission;
            emission.enabled = Machine.StateTime > _swordEffectTimeRange.x && Machine.StateTime < _swordEffectTimeRange.y;
        }

        /// <summary>
        /// 見た目の処理：ステートを出るとき、剣のエフェクトを止める。
        /// </summary>
        protected override void OnExitStateRender()
        {
            _swordEffect.Stop();

            base.OnExitStateRender();
        }

        // 非公開メソッド

        /// <summary>
        /// 当たり判定：前方の箱の中にいる相手にダメージを与え、何に当たったかを記録する。
        /// </summary>
        private void Attack()
        {
            // 初回だけ配列を作る（最大4つまで当たり判定する）
            _hitColliders ??= new Collider[4];

            // 当たり判定の箱を、プレイヤーの足元（ルート）より少し前方かつ上に置く
            var hitboxCenter = transform.position + transform.forward + Vector3.up;
            int hitCount = Runner.GetPhysicsScene().OverlapBox(hitboxCenter, _attackBoxExtents, _hitColliders, transform.rotation, _hitMask);

            // Health を持つもの（敵など）にはダメージ、持たないもの（草木など）は「草に当たった」とする
            for (int i = 0; i < hitCount; i++)
            {
                var health = _hitColliders[i].GetComponentInParent<Health>();
                if (health != null)
                {
                    int damage = _damage + _damagePerLevel * Owner.Level;
                    long bloodlustBonus = SkillTreeRules.GetWeightedRanks(Owner.GetSkillRank(SkillNodeId.Bloodlust));
                    long shatterBonus = health.IsEnemy && health.IsFrozen
                        ? SkillTreeRules.GetWeightedRanks(Owner.GetSkillRank(SkillNodeId.ShatterDamage))
                        : 0L;
                    float damageMultiplier = 1f + bloodlustBonus * 0.01f + shatterBonus * 0.01f;
                    damage = Mathf.CeilToInt(damage * damageMultiplier);

                    bool hasLifesteal = health.IsEnemy && Owner.GetSkillRank(SkillNodeId.Lifesteal) > 0;
                    long lifestealBonus = SkillTreeRules.GetWeightedRanks(Owner.GetSkillRank(SkillNodeId.LifestealPower));
                    float lifestealRate = 0.1f + lifestealBonus * 0.01f;
                    int availableHealth = health.CurrentHealth;
                    health.TakeHit(damage, Owner.Object.Id);

                    if (hasLifesteal && Owner.Health.HasStateAuthority)
                    {
                        int damageDealt = Mathf.Min(damage, availableHealth);
                        int healAmount = Mathf.RoundToInt(damageDealt * lifestealRate);
                        if (healAmount > 0)
                            Owner.Health.Heal(healAmount);
                    }

                    _hitType = EHitType.Body;
                }
                else if (_hitType == EHitType.None)
                {
                    _hitType = EHitType.Foliage;
                }
            }
        }

        /// <summary>
        /// 攻撃する向きを決める：前方の一番近い敵 → 移動方向 → 後方の一番近い敵 → 正面、の優先順。
        /// </summary>
        private Vector3 GetAttackDirection()
        {
            var moveDirection = Owner.Input.CurrentInput.GetMoveDirection();

            // 範囲内の敵を探す
            int enemyCount = Runner.GetPhysicsScene().OverlapSphere(Owner.KCC.Position, 6f, _hitColliders, _enemyMask, QueryTriggerInteraction.Collide);

            var playerPosition = Owner.KCC.Position;
            var playerForward = Owner.KCC.TransformDirection;

            // プレイヤーの前方と後方で、それぞれ一番よいターゲットを記録する
            Vector3? bestDirection = null;
            float bestTargetSqrDistance = float.MaxValue;
            Vector3? fallbackDirection = null;
            float fallbackTargetSqrDistance = float.MaxValue;

            // プレイヤーの前方と後方で、それぞれ一番近い敵を探す
            for (int i = 0; i < enemyCount; i++)
            {
                var enemyPosition = _hitColliders[i].transform.position;
                var directionToEnemy = enemyPosition - playerPosition;
                directionToEnemy.y = 0f;

                bool isBehindPlayer = Vector3.Dot(playerForward, directionToEnemy) < 0f;
                float sqrDistance = directionToEnemy.sqrMagnitude;

                if (isBehindPlayer)
                {
                    if (sqrDistance > fallbackTargetSqrDistance)
                        continue;

                    fallbackDirection = directionToEnemy;
                    fallbackTargetSqrDistance = sqrDistance;
                }
                else
                {
                    if (sqrDistance > bestTargetSqrDistance)
                        continue;

                    bestDirection = directionToEnemy;
                    bestTargetSqrDistance = sqrDistance;
                }
            }

            // 前方に敵がいれば、その方向
            if (bestDirection.HasValue)
                return bestDirection.Value;

            // 前方にターゲットがいなくて、プレイヤーが移動中なら移動方向を使う
            if (moveDirection != Vector3.zero)
                return moveDirection;

            // それ以外は、後方のターゲットか、プレイヤーの正面方向を使う
            return fallbackDirection.HasValue ? fallbackDirection.Value : Owner.KCC.TransformDirection;
        }

        /// <summary>
        /// _hitType が変わったとき、全員の画面で呼ばれる：当たった物に合わせた音を出す。
        /// </summary>
        private void HitTypeChanged()
        {
            if (_hitType == EHitType.None)
                return;

            var sound = _hitType == EHitType.Body ? _bodyHitSound : _foliageHitSound;
            Owner.PlaySoundEffect(sound);
        }

        // データ構造

        // 当たった物の種類。サーバープラグインにも書き出す
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        public enum EHitType
        {
            None, // 何にも当たっていない
            Body, // 敵の体に当たった
            Foliage, // 草木などに当たった
        }
    }
}
