namespace FusionCasualMMO
{
    /// <summary>
    /// 敵の待機ステート。その場にとどまり、何も行動しない。
    /// 主に、敵が戦闘などをしていないときに使う。
    /// </summary>
    public class IdleState : EnemyStateBehaviour
    {
        /// <summary>
        /// ステートに入ったとき：移動を止める。
        /// </summary>
        protected override void OnEnterState()
        {
            Owner.StopMovement();
        }
    }
}
