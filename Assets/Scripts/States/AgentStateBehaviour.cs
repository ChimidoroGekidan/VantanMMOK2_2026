using System;
using Fusion.Addons.FSM;
using UnityEngine;

namespace FusionCasualMMO
{
    // ===== ステートマシン（FSM）の基本 =====
    // ステート（状態）＝「今やっていること」（歩く、攻撃する、逃げる…）。
    // ステートマシン＝今どのステートにいるかを管理し、条件に応じて切り替える仕組み。
    // Fusion の FSM アドオンを使うと、今のステートがネットワークで同期される。
    // 各ステートは次のメソッドを上書きして作る：
    //   OnEnterState / OnExitState      … ステートに入った・出たとき（ゲームの状態を変える処理）
    //   OnFixedUpdate                   … ステート中、ティックごと（FixedUpdateNetwork のステート版）
    //   OnEnterStateRender / OnRender   … 見た目の処理（Render のステート版）
    //   CanEnterState / CanExitState    … 入ってよいか・出てよいかの判定

    /// <summary>
    /// エージェントの階層内の GameObject に付けるステート（行動）。
    /// - 通常の NetworkBehaviour を継承しているので、通常のネットワークプロパティ（[Networked]）が使える
    /// </summary>
    // StateBehaviour<T>：FSM アドオンのステートの基底クラス（NetworkBehaviour の一種）
    public class AgentStateBehaviour  : StateBehaviour<AgentStateBehaviour>
    {
        // このステートの持ち主（ステートマシンを作るときに設定される）。[HideInInspector] でインスペクターには出さない
        [HideInInspector]
        public Agent Owner;

        // ステートの名前（デバッグ表示用）＝ クラス名
        public override string Name => GetType().Name;
    }

    /// <summary>
    /// サブステートとして使える、ただのクラス。
    /// - NetworkBehaviour を継承していないので、親の AgentStateBehaviour への参照を作り、ネットワークプロパティはそちらに保存すること
    /// </summary>
    [Serializable]
    public class AgentState : State<AgentState>
    {
        [HideInInspector]
        public Agent Owner;                      // 持ち主
        [HideInInspector]
        public AgentStateBehaviour ParentState;  // 親のステート
    }

    /// <summary>
    /// AgentStateBehaviour を扱う有限ステートマシン（FSM）
    /// </summary>
    public class AgentBehaviourMachine : StateMachine<AgentStateBehaviour>
    {
        /// <summary>
        /// コンストラクター：ステートマシンを作るときに、すべてのステートに持ち主を教える。
        /// params：引数をいくつでも（配列として）渡せる。
        /// </summary>
        public AgentBehaviourMachine(string name, Agent owner, params AgentStateBehaviour[] states) : base(name, states)
        {
            for (int i = 0; i < states.Length; i++)
            {
                var state = states[i];
                state.Owner = owner;
            }
        }
    }

    /// <summary>
    /// AgentState（ただのクラス）を扱う有限ステートマシン（FSM）。子ステートマシンとしても使える
    /// </summary>
    public class AgentStateMachine : StateMachine<AgentState>
    {
        /// <summary>
        /// コンストラクター：すべてのステートに、持ち主と親ステートを教える。
        /// </summary>
        public AgentStateMachine(string name, Agent owner, AgentStateBehaviour parentState, params AgentState[] states) : base(name, states)
        {
            for (int i = 0; i < states.Length; i++)
            {
                var state = states[i];

                state.Owner = owner;
                state.ParentState = parentState;
            }
        }
    }
}
