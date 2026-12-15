namespace FusionCasualMMO
{
    using UnityEngine;
    using Fusion;

    /// <summary>
    /// 動かないオブジェクト向けに最適化した NetworkTransform。
    /// - ワールド座標をネットワークバッファ（NetworkTRSPData）に保存する。これにより、階層の中に入れ子になっていても関心範囲（Area of Interest）と正しく連動する。
    /// - 読み書きや補間の処理を省くので CPU 負荷が小さく、何百個ものオブジェクトに付けても影響が少ない。
    /// - 同期はスポーン時の1回だけで、セッション中にオブジェクトを動かすことはできない。
    /// </summary>
    // DisallowMultipleComponent：同じオブジェクトに2つ付けられないようにする
    // NetworkTRSP：位置・回転・スケール（TRS）を同期するための Fusion の基底クラス。State に同期データが入っている。
    [DisallowMultipleComponent]
    public sealed class StaticNetworkTransform : NetworkTRSP
    {
        /// <summary>
        /// Spawned：ネットワーク上に生成されたときに1回だけ呼ばれる。
        /// </summary>
        public override void Spawned()
        {
            if (HasStateAuthority == true)
            {
                // 権限を持つ側：今の位置と回転をネットワークの State に書き込む（全員に送られる）
                transform.GetPositionAndRotation(out Vector3 position, out Quaternion rotation);
                State.Position = position;
                State.Rotation = rotation;
            }
            else
            {
                // それ以外の人：受け取った State の位置と回転を、自分の Transform に反映する
                transform.SetPositionAndRotation(State.Position, State.Rotation);
            }
        }
    }
}
