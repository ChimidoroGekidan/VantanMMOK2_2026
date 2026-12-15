using System.Collections.Generic;
using Fusion;
using Fusion.Addons.FSM;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// 近接攻撃タイプの敵。徘徊し、ターゲットを追いかけ、近距離で攻撃する。
    /// </summary>
    // IStateMachineOwner：FSM アドオンに「このオブジェクトはステートマシンを持っている」と伝えるインターフェース。
    public class MeleeEnemy : Enemy, IStateMachineOwner
    {
        // 非公開メンバー

        // この敵が使うステート（行動）
        [Header("States")]
        [SerializeField]
        private WanderState _wanderState;           // うろうろ歩く
        [SerializeField]
        private GoToTargetState _goToTargetState;   // ターゲットに近づく
        [SerializeField]
        private MeleeAttackState _attackState;      // 近接攻撃する
        [SerializeField]
        private HitRecoveryState _hitRecoveryState; // 攻撃を受けてひるむ

        private AgentBehaviourMachine _machine;     // この敵のステートマシン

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
            // ターゲットがいるなら：攻撃が届けば攻撃、届かなければ近づく
            if (Blackboard.Target.IsValid)
            {
                if (Blackboard.InAttackRange)
                {
                    _machine.TryActivateState(_attackState);
                }
                else
                {
                    _machine.TryActivateState(_goToTargetState);
                }
            }

            // どれにも当てはまらなければ徘徊を試みる（徘徊ステートは優先度が低いので、
            // 敵が重要でない行動をしているときにしか有効にならない）
            _machine.TryActivateState(_wanderState);
        }

        // IStateMachineOwner の実装

        /// <summary>
        /// FSM アドオンが、この敵のステートマシンを集めるときに呼ぶ。
        /// </summary>
        void IStateMachineOwner.CollectStateMachines(List<IStateMachine> stateMachines)
        {
            // 子オブジェクトにあるすべてのステートで、「AI」という名前のステートマシンを作って登録する
            var states = GetComponentsInChildren<AgentStateBehaviour>();
            _machine = new AgentBehaviourMachine("AI", this, states);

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
