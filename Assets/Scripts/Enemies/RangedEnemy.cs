using System.Collections.Generic;
using Fusion;
using Fusion.Addons.FSM;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// 遠距離攻撃タイプの敵。徘徊し、攻撃できる距離まで位置を取ってから遠距離攻撃する。
    /// </summary>
    // IStateMachineOwner：FSM アドオンに「このオブジェクトはステートマシンを持っている」と伝えるインターフェース。
    public class RangedEnemy : Enemy, IStateMachineOwner
    {
        // 非公開メンバー

        // この敵が使うステート（行動）
        [Header("States")]
        [SerializeField]
        private WanderState _wanderState;                     // うろうろ歩く
        [SerializeField]
        private GoToAttackRangeState _goToAttackRangeState;   // 攻撃できる距離まで移動する
        [SerializeField]
        private RangedAttackState _attackState;               // 遠距離攻撃する
        [SerializeField]
        private HitRecoveryState _hitRecoveryState;           // 攻撃を受けてひるむ

        private AgentBehaviourMachine _machine;               // この敵のステートマシン

        // Enemy の処理

        /// <summary>
        /// Spawned：ネットワーク上に生成されたときに呼ばれる。
        /// </summary>
        public override void Spawned()
        {
            // 権限を持つ人は、まず「出現（Spawn）」ステートから始める
            if (HasStateAuthority)
            {
                _machine.ForceActivateState<SpawnState>();
            }

            base.Spawned();

            // 被弾したときに OnHitReceived を呼んでもらう
            Health.HitReceived += OnHitReceived;
        }

        /// <summary>
        /// 毎ティック、どのステートにするかを判断する（Enemy.FixedUpdateNetwork から呼ばれる）。
        /// </summary>
        protected override void OnEnemyUpdate()
        {
            if (Blackboard.Target.IsValid)
            {
                // ターゲットが有効なら、戦闘系のステートを優先する
                // 射程内で、しかも間に壁がなく見えているときだけ攻撃。そうでなければ位置を取りに行く
                if (Blackboard.InAttackRange && Blackboard.HasLineOfSight)
                {
                    _machine.TryActivateState(_attackState);
                }
                else
                {
                    _machine.TryActivateState(_goToAttackRangeState);
                }
            }

            // 徘徊ステートは優先度が最も低く、他のステートがどれも動いていないときだけ有効になる
            _machine.TryActivateState(_wanderState);
        }

        // IStateMachineOwner の実装

        /// <summary>
        /// FSM アドオンが、この敵のステートマシンを集めるときに呼ぶ。
        /// </summary>
        void IStateMachineOwner.CollectStateMachines(List<IStateMachine> stateMachines)
        {
            // 使えるすべてのステートで行動用ステートマシンを初期化する
            var states = GetComponentsInChildren<AgentStateBehaviour>();
            _machine = new AgentBehaviourMachine("AI", this, states);

            // 作ったステートマシンを登録する
            stateMachines.Add(_machine);
        }

        // 非公開メソッド

        /// <summary>
        /// 攻撃を受けたときに呼ばれる：ひるみステートに切り替える。
        /// </summary>
        private void OnHitReceived(NetworkId instigator)
        {
            _machine.TryActivateState(_hitRecoveryState);
        }
    }
}
