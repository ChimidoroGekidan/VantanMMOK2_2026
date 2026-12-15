using Fusion;

namespace FusionCasualMMO
{
    /// <summary>
    /// 対象プレイヤーが関心範囲の外にいても、全クライアントが知っておく必要がある
    /// 最低限のプレイヤー情報を保持する。
    /// </summary>
    // 補足：プレイヤー本体（Player）は関心範囲（AoI）の外だと同期されないので、
    // 「どのエリアにいるか」など全員が必要な情報だけを、この小さなオブジェクトで常に同期する。
    public sealed class PlayerInfo : ContextBehaviour<SceneContext>
    {
        // [Networked]：今いるエリアの番号（全員に同期される）。private set なので外からは書き換えられない。
        [Networked]
        public int AreaId { get; private set; } = -1;

        // 対応するプレイヤー本体
        private Player _player;

        /// <summary>
        /// 対応するプレイヤー本体を登録する。
        /// </summary>
        public void SetPlayer(Player player)
        {
            _player = player;
        }

        /// <summary>
        /// Spawned：ネットワーク上に生成されたときに呼ばれる（Start のネットワーク版）。
        /// </summary>
        public override void Spawned()
        {
#if UNITY_EDITOR
            // エディターで実行しているときだけ、ヒエラルキーで見分けやすい名前にする
            // （StateAuthority＝このオブジェクトの持ち主のプレイヤー）
            name = $"{Object.StateAuthority} Info";
#endif

            // ゲーム全体のプレイヤー情報一覧に自分を登録する（Object.Id はネットワーク上の固有ID）
            Context.GameManager.AllPlayerInfos.TryAdd(Object.Id, this);
        }

        /// <summary>
        /// Despawned：ネットワーク上から削除されるときに呼ばれる（OnDestroy のネットワーク版）。
        /// </summary>
        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            // 一覧から自分を取り除く
            Context.GameManager.AllPlayerInfos.Remove(Object.Id);
        }

        /// <summary>
        /// FixedUpdateNetwork：ティックごとに呼ばれる。
        /// プレイヤー本体のエリア番号を、この同期用オブジェクトに写す。
        /// </summary>
        public override void FixedUpdateNetwork()
        {
            AreaId = _player.AreaId;
        }
    }
}
