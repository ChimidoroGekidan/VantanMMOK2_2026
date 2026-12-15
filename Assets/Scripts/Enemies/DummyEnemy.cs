using System.Collections.Generic;
using Fusion;
using UnityEngine;
using Fusion.Addons.FSM;

namespace FusionCasualMMO
{
    /// <summary>
    /// プレイヤーを攻撃せず、うろうろ歩き回り、怖がると逃げ出すだけのシンプルな敵。
    /// </summary>
    // IStateMachineOwner：FSM アドオンに「このオブジェクトはステートマシンを持っている」と伝えるインターフェース。
    public class DummyEnemy : Enemy, IStateMachineOwner
    {
        // 非公開メンバー

        // この敵が使うステート（行動）。インスペクターで子オブジェクトのステートを設定する
        [Header("States")]
        [SerializeField]
        private WanderState _wanderState;           // うろうろ歩く
        [SerializeField]
        private HitRecoveryState _hitRecoveryState; // 攻撃を受けてひるむ
        [SerializeField]
        private FleeState _fleeState;               // 逃げる

        [Header("AI Setup")]
        private float _fearAmountToFlee = 0.2f;     // 恐怖度がこの値以上なら逃げる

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

            // 親クラス（Enemy）の Spawned を実行する
            base.Spawned();

            // 被弾したときに OnHitReceived を呼んでもらう
            Health.HitReceived += OnHitReceived;
        }

        /// <summary>
        /// 毎ティック、どのステートにするかを判断する（Enemy.FixedUpdateNetwork から呼ばれる）。
        /// </summary>
        protected override void OnEnemyUpdate()
        {
            // 恐怖度を見て、逃げるべきかどうかを判断する
            if (Blackboard.Fear >= _fearAmountToFlee)
            {
                _machine.TryActivateState(_fleeState);
            }
            else
            {
                _machine.TryDeactivateState(_fleeState);
            }

            // どれにも当てはまらなければ徘徊を試みる（徘徊は優先度が低いので、
            // 敵が重要でない行動をしているときにしか有効にならない）
            _machine.TryActivateState(_wanderState);
        }

        // IStateMachineOwner の実装

        /// <summary>
        /// FSM アドオンが、この敵のステートマシンを集めるときに呼ぶ。
        /// </summary>
        void IStateMachineOwner.CollectStateMachines(List<IStateMachine> stateMachines)
        {
            // 子オブジェクトにあるすべてのステートを集めて、「AI」という名前のステートマシンを作る
            var states = GetComponentsInChildren<AgentStateBehaviour>();
            _machine = new AgentBehaviourMachine("AI", this, states);

            // 作ったステートマシンを登録する
            stateMachines.Add(_machine);
        }

        // 非公開メソッド

        /// <summary>
        /// 攻撃を受けたときに呼ばれる（Health.HitReceived イベント）。
        /// </summary>
        private void OnHitReceived(NetworkId instigator)
        {
            // ダメージを受けたら被弾硬直ステートに入る
            _machine.TryActivateState(_hitRecoveryState);

            // 誰に攻撃されたか分かる場合は、その相手をターゲットにして恐怖度を上げる
            if (instigator.IsValid)
            {
                Blackboard.Target = instigator;
                Blackboard.Fear = 1f;
            }
        }
    }
}
