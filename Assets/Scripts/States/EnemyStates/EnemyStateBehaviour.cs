namespace FusionCasualMMO
{
    /// <summary>
    /// 敵のステートの基底クラス。持ち主の Enemy に型安全にアクセスできる。
    /// </summary>
    public class EnemyStateBehaviour : AgentStateBehaviour
    {
        // new：基底クラスの Owner（Agent 型）を隠して、Enemy 型の Owner を用意する。
        // これで Owner.Blackboard のように、Enemy だけが持つメンバーをそのまま使える
        public new Enemy Owner => base.Owner as Enemy;
    }

    /// <summary>
    /// 敵のステート（ただのクラス版）の基底クラス。持ち主の Enemy に型安全にアクセスできる。
    /// </summary>
    public class EnemyState : AgentState
    {
        public new Enemy Owner => base.Owner as Enemy;
    }
}
