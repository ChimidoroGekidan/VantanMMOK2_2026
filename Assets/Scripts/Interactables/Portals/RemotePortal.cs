using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FusionCasualMMO
{
    /// <summary>
    /// Fusion Casual MMO で、別のシーンやセッションの間でプレイヤーをテレポートさせる。
    /// </summary>
    // 補足：別のシーン＝別のセッション（部屋）なので、今の部屋から切断して、行き先の部屋に接続し直す。
    // そのとき、レベルや所持金などのデータ（TransferData）を持っていく。
    public class RemotePortal : Portal
    {
        // 公開メンバー

        public string PortalId => _portalId;               // このポータルの識別名
        public string TargetSceneName => _targetSceneName; // 行き先のシーン名

        // 非公開メンバー

        [SerializeField, Tooltip("Unique identifier for this portal instance")]
        private string _portalId;
        [SerializeField, Tooltip("The name of the scene to teleport to")]
        private string _targetSceneName;
        [SerializeField, Tooltip("Id of the destination portal in the target scene")]
        private string _targetPortalId;   // 行き先のシーンで、どのポータルから出てくるか

        // [Networked]：行き先のセッション名（全員が同じダンジョンに行けるように共有する）
        // NetworkString<_16>：最大16文字の、ネットワーク同期できる文字列
        [Networked]
        private NetworkString<_16> _recentSessionName { get; set; }

        // 転送処理の完了待ち用（Awaitable：Unity の非同期処理の結果）
        private Awaitable _transferAwaitable;

        // 公開メソッド

        /// <summary>
        /// このポータルのセッション名を設定する。テレポートするときに全プレイヤーが同じセッションを使うようにするため。
        /// </summary>
        /// <param name="newSessionName">設定するセッション名</param>
        public void SetSessionName(string newSessionName)
        {
            if (_recentSessionName.Length == 0)
            {
                // まだ決まっていなければ、自分の画面で設定して、権限者にも伝える
                _recentSessionName = newSessionName;
                RPC_SetSessionName(_recentSessionName);
            }
            else if (_recentSessionName != newSessionName)
            {
                // すでに別の名前が決まっていたら、エラーとして知らせる
                Debug.LogError($"Portal session name mismatch - saved ({_recentSessionName}, coming from last player {newSessionName}).");
            }
        }

        // Portal の処理

        /// <summary>
        /// 使えるかどうかの判定。
        /// </summary>
        protected override bool CanInteract()
        {
            // 行き先のシーンが設定されていて、転送中でない場合にだけインタラクトを許可する
            return string.IsNullOrEmpty(_targetSceneName) == false && (_transferAwaitable == null || _transferAwaitable.IsCompleted);
        }

        /// <summary>
        /// プレイヤーがポータルを使ったとき：転送データを作り、別セッションへの移動を始める。
        /// </summary>
        protected override void Interact(Player player)
        {
            if (_recentSessionName.Length == 0)
            {
                // このポータルはまだ使われていない。全員が同じセッションを使うよう、
                // 新しいセッション名を決める。
                SetSessionName(ConnectionManager.GetSessionName());
            }

            // 行き先のシーンを検証する
            // （ビルド設定に登録されたシーンの番号を、パスから探す。見つからなければ -1）
            var scenePath = $"Assets/Scenes/{_targetSceneName}/{_targetSceneName}.unity";
            int sceneIndex = SceneUtility.GetBuildIndexByScenePath(scenePath);
            if (sceneIndex < 0)
            {
                Debug.LogError($"Scene with path {scenePath} not found");
                return;
            }

            var portalState = player.StateMachine.GetState<PortalState>();

            // 別のセッションへ移るための転送データを用意する
            var transferData = new TransferData
            {
                // 移動元：今のセッション名、プレイヤーのデータ、今のシーン名
                OriginSessionName = Runner.SessionInfo.Name,
                PlayerData        = player.GetPlayerData(),
                OriginSceneName   = Runner.SceneManager.MainRunnerScene.name,

                // 移動先：セッション名、シーン、出てくるポータル
                TargetSessionName = _recentSessionName.ToString(),
                TargetScene       = SceneRef.FromIndex(sceneIndex),
                TargetPortalId    = _targetPortalId,
            };

            // ポータルのエフェクトを見せるため、少し遅らせて転送を開始する
            _transferAwaitable = ConnectionManager.Instance.Transfer(transferData, portalState.TransferDelay - 0.2f);

            // プレイヤーをテレポート用のステートにする（吸い込まれる演出など）
            portalState.EnterPortal = this;
            player.StateMachine.ForceActivateState(portalState.StateId);
        }

        // 非公開メソッド

        /// <summary>
        /// セッション名を権限者に設定してもらう RPC。誰からでも送れて、ポータルの権限者だけが受け取る。
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_SetSessionName(NetworkString<_16> sessionName)
        {
            _recentSessionName = sessionName;
        }
    }
}
