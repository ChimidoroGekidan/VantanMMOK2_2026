using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// 同じシーン内の2地点の間でプレイヤーをテレポートさせるポータル。
    /// </summary>
    // Portal を継承：エフェクトや同期は Portal が担当し、ここでは「どこへ飛ばすか」だけを書く
    public class LocalPortal : Portal
    {
        // 非公開メンバー

        [SerializeField, Tooltip("The destination portal that players will be teleported to when interacting with this portal.")]
        private LocalPortal _targetPortal; // 行き先のポータル

        // Portal の処理

        /// <summary>
        /// 行き先が設定されているときだけ使える。
        /// </summary>
        protected override bool CanInteract()
        {
            return _targetPortal != null;
        }

        /// <summary>
        /// プレイヤーがポータルを使ったとき：プレイヤーをテレポート用のステートにする。
        /// 実際の移動は、そのステート（PortalState）の中で行われる。
        /// </summary>
        protected override void Interact(Player player)
        {
            // プレイヤーのステートマシンからテレポート用ステートを取り出し、入口と出口を教える
            var portalState = player.StateMachine.GetState<PortalState>();
            portalState.EnterPortal = this;
            portalState.ExitPortal = _targetPortal;

            // 今のステートに関係なく、テレポート用ステートに強制的に切り替える
            player.StateMachine.ForceActivateState(portalState.StateId);
        }
    }
}
