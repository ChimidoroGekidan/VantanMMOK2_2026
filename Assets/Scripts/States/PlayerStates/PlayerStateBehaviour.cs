namespace FusionCasualMMO
{
    /// <summary>
    /// プレイヤーのステートの基底クラス。持ち主の Player に型安全にアクセスできる。
    /// </summary>
    public class PlayerStateBehaviour : AgentStateBehaviour
    {
        // new：基底クラスの Owner（Agent 型）を隠して、Player 型の Owner を用意する。
        // これで Owner.Input のように、Player だけが持つメンバーをそのまま使える
        public new Player Owner => base.Owner as Player;
    }

    /// <summary>
    /// プレイヤーのステート（ただのクラス版）の基底クラス。持ち主の Player に型安全にアクセスできる。
    /// </summary>
    public class PlayerState : AgentState
    {
        public new Player Owner => base.Owner as Player;
    }
}
