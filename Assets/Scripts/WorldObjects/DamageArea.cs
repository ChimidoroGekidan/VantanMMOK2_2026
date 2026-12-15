using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// 範囲内にいる対象に定期的にダメージを与える、範囲攻撃のダメージエリア。
    /// ネットワーク同期されていて、プレイヤーが持ち主になれる。ダメージはレベルに応じて増える。
    /// </summary>
    public class DamageArea : NetworkBehaviour
    {
        // 非公開メンバー

        [SerializeField, Tooltip("Radius of the damage area in meters")]
        private float _radius = 3f; // ダメージを与える範囲の半径
        [SerializeField, Tooltip("Base damage dealt per hit")]
        private int _damagePerHit = 5; // 1回のダメージ
        [SerializeField, Tooltip("Additional damage per level of the owner")]
        private int _damageIncreasePerLevel = 1; // 持ち主のレベル1つごとに増えるダメージ
        [SerializeField, Tooltip("Time between damage ticks in seconds")]
        private float _hitTime = 0.2f; // ダメージを与える間隔（秒）
        [SerializeField, Tooltip("Initial delay before first damage tick")]
        private float _activationTime = 0.2f; // 最初のダメージまでの時間
        [SerializeField, Tooltip("Total duration the damage area remains active")]
        private float _activeTime = 3f; // ダメージエリアが続く時間
        [SerializeField, Tooltip("Layers that can be damaged by this area")]
        private LayerMask _hitLayerMask;
        [SerializeField, Tooltip("Visual effect played while the area is active")]
        private ParticleSystem _activeEffect;
        [SerializeField, Tooltip("Sound effect played while the area is active")]
        private AudioEffect _activeSound;

        // [Networked]：有効か（全員に同期）。OnChangedRender：変わったら各自の画面で IsActiveChanged を呼ぶ
        [Networked, OnChangedRender(nameof(IsActiveChanged))]
        private NetworkBool _isActive { get; set; }

        private float _hitCooldown; // 次のダメージまでの時間（0 ならダメージを与えない）
        private float _runningTime; // 出現してからの時間
        private Player _owner; // このエリアを出したプレイヤー

        private static Collider[] _colliders = new Collider[16]; // 範囲内のコライダーを入れる配列（全エリアで使い回す）

        // NetworkBehaviour の処理

        /// <summary>
        /// Spawned：生成されたとき。最初のダメージまでの時間を設定し、出した人（権限を持つプレイヤー）を覚える。
        /// </summary>
        public override void Spawned()
        {
            base.Spawned();

            if (HasStateAuthority)
            {
                // 最初の1発までは少し待つ
                _hitCooldown = _activationTime;

                var playerObject = Runner.GetPlayerObject(Object.StateAuthority);
                _owner = playerObject != null ? playerObject.GetComponent<Player>() : null;
            }

            _runningTime = 0f;
            _isActive = true;
        }

        /// <summary>
        /// FixedUpdateNetwork：ティックごとに、一定間隔でダメージを与え、時間が来たら止めて、最後に消去する。
        /// </summary>
        public override void FixedUpdateNetwork()
        {
            if (_hitCooldown > 0f)
            {
                _hitCooldown -= Runner.DeltaTime;

                if (_hitCooldown < 0f)
                {
                    PerformHit();
                    _hitCooldown += _hitTime;
                }
            }

            // 効果時間が終わったら、ダメージをやめて「無効」にする
            _runningTime += Runner.DeltaTime;

            if (_runningTime >= _activeTime)
            {
                _hitCooldown = 0f;
                _isActive = false;
            }

            // エフェクトの再生が終わったら、オブジェクトを片付ける
            if (_runningTime > _activeTime + 2f)
            {
                Runner.Despawn(Object);
            }
        }

        // 非公開メソッド

        /// <summary>
        /// 範囲内にいる相手すべてにダメージを与える。
        /// </summary>
        private void PerformHit()
        {
            int hits = Runner.GetPhysicsScene().OverlapSphere(transform.position, _radius, _colliders, _hitLayerMask, QueryTriggerInteraction.UseGlobal);
            if (hits > 0)
            {
                // 攻撃した人（持ち主のプレイヤー、いなければこのエリア自身）
                NetworkId instigator = _owner != null ? _owner.Object.Id : Object.Id;

                for (int i = 0; i < hits; i++)
                {
                    var health = _colliders[i].GetComponentInParent<Health>();
                    health.TakeHit(_damagePerHit + _damageIncreasePerLevel * _owner.Level, instigator);
                }
            }
        }

        /// <summary>
        /// _isActive が変わったとき、全員の画面で呼ばれる：無効になったらエフェクトと音を止める。
        /// </summary>
        private void IsActiveChanged()
        {
            if (_isActive)
                return;

            if (_activeEffect != null && _activeEffect.isPlaying)
            {
                _activeEffect.Stop();
            }

            if (_activeSound != null && _activeSound.IsPlaying)
            {
                _activeSound.Stop();
            }
        }
    }
}
