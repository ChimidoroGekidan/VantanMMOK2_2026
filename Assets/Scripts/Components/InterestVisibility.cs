using Fusion;

namespace FusionCasualMMO
{
    /// <summary>
    /// ローカルプレイヤーの「関心範囲（Area of Interest）」に入っているかどうかで、GameObject の表示/非表示を切り替える。
    /// <see cref="IInterestEnter"/> と <see cref="IInterestExit"/> を実装し、関心範囲への出入りイベントに反応する。
    /// </summary>
    // IStateAuthorityChanged：このオブジェクトの権限（StateAuthority）の持ち主が変わったときに通知を受ける。
    public class InterestVisibility : NetworkBehaviour, IInterestEnter, IInterestExit, IStateAuthorityChanged
    {
        /// <summary>
        /// 関心範囲に入ったとき：表示する。
        /// </summary>
        void IInterestEnter.InterestEnter(PlayerRef player)
        {
            gameObject.SetActive(true);
        }

        /// <summary>
        /// 関心範囲から出たとき：非表示にする（同期が止まり、古い状態のまま残るのを防ぐ）。
        /// </summary>
        void IInterestExit.InterestExit(PlayerRef player)
        {
            gameObject.SetActive(false);
        }

        /// <summary>
        /// 権限の持ち主が変わったときに呼ばれる。
        /// </summary>
        void IStateAuthorityChanged.StateAuthorityChanged()
        {
            // Fusion は、自分が状態権限（State Authority）を持つオブジェクト（例：マスタークライアント交代後のマスター所有オブジェクト）には
            // 関心範囲のコールバックを呼ばない。そのため、ここで表示し直さないと以前の InterestExit で非表示のまま残ってしまう。
            if (HasStateAuthority == true)
            {
                gameObject.SetActive(true);
            }
        }
    }
}
