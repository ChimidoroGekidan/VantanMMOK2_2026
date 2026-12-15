using System.Collections.Generic;
using UnityEngine;
using Fusion;

namespace FusionCasualMMO
{
    /// <summary>
    /// プレイヤーの接続を処理する（Player インスタンスのスポーン）。
    /// シーンに1つだけ置かれ、セッションに入った直後に「自分のキャラクター」を生成する役目を持つ。
    /// </summary>
    // DefaultExecutionOrder：数字が小さいほど先に実行される。-9000 なので、他のスクリプトより先に動く
    [DefaultExecutionOrder(-9000)]
    public sealed class GameManager : NetworkBehaviour
    {
        // 公開メンバー

        // この端末を操作している自分のプレイヤー（他のスクリプトから参照される）
        public Player     LocalPlayer     { get; private set; }
        // 自分のプレイヤー情報（名前やレベルなど、UI に表示するための情報）
        public PlayerInfo LocalPlayerInfo { get; private set; }

        // セッション内の全プレイヤーの情報を、NetworkId（全員共通の背番号）をキーにして保存する辞書
        public readonly Dictionary<NetworkId, PlayerInfo> AllPlayerInfos = new(512);

        // 非公開メンバー

        // 生成するプレイヤーのプレハブ（インスペクターで設定）
        [SerializeField]
        private Player _playerPrefab;
        // 生成するプレイヤー情報のプレハブ
        [SerializeField]
        private PlayerInfo _playerInfoPrefab;
        // 出現位置の範囲。x＝内側の半径、y＝外側の半径（このドーナツ状の範囲のどこかに出現する）
        [SerializeField]
        private Vector2 _spawnRadius = new(2f, 10f);

        // 公開メソッド

        /// <summary>
        /// プレイヤーを出現させる位置と向きをランダムに決めて返す。
        /// 復活（リスポーン）のときにも Player から呼ばれる。
        /// </summary>
        public (Vector3 Position, Quaternion Rotation) GetSpawnData()
        {
            // 半径1の円周上のランダムな方向に、内側〜外側の半径のランダムな距離を掛けて、中心からのずれを決める
            var randomPositionOffset = Random.insideUnitCircle.normalized * Random.Range(_spawnRadius.x, _spawnRadius.y);
            // 2D のずれ（x, y）を、地面の上の 3D のずれ（x, 0, z）に直して位置を求める
            var position = transform.position + new Vector3(randomPositionOffset.x, 0f, randomPositionOffset.y);
            // 出現したプレイヤーが中心（GameManager の位置）を向くようにする
            var rotation = Quaternion.LookRotation(transform.position - position);

            return (position, rotation);
        }

        // NetworkBehaviour の処理

        /// <summary>
        /// ネットワーク上にこのオブジェクトが用意できたときに呼ばれる（Start のネットワーク版）。
        /// ここで自分のプレイヤーをスポーンする。
        /// </summary>
        public override void Spawned()
        {
            // すでにセッションにいる他のプレイヤーの情報を集めて、辞書に登録しておく
            foreach (PlayerInfo playerInfo in Runner.GetAllBehaviours<PlayerInfo>())
            {
                AllPlayerInfos.TryAdd(playerInfo.Object.Id, playerInfo);
            }

            // ポータルで別のセッションから移ってきた場合は、転送データ（TransferData）が入っている
            var transferData = ConnectionManager.Instance.TransferData;
            if (transferData == null || transferData.TargetPortalId.HasValue() == false)
            {
                // 普通にゲームを始めた場合（または行き先のポータル指定がない場合）は、通常の位置に出現する
                RegularSpawn(transferData);
            }
            else
            {
                // プレイヤーは別のシーン/ルームから転送されてきた。
                // 対応するポータルを探して、そこにスポーンさせる。
                var allPortals = FindObjectsByType<RemotePortal>(FindObjectsSortMode.None);
                bool playerSpawned = false;

                for (int i = 0; i < allPortals.Length; i++)
                {
                    var portal = allPortals[i];

                    if (portal.TargetSceneName == transferData.OriginSceneName)
                    {
                        // 元のシーンへ戻るすべてのポータルに、元のセッション名を保存する。
                        // こうすることで、プレイヤーは同じセッションへ戻ることができる
                        portal.SetSessionName(transferData.OriginSessionName);
                    }

                    // まだ出現しておらず、このポータルが行き先に指定されたものなら、ここに出現する
                    if (playerSpawned == false && portal.PortalId == transferData.TargetPortalId)
                    {
                        PortalSpawn(transferData, portal);
                        playerSpawned = true;
                    }
                }

                // 行き先のポータルが見つからなかったときは、エラーを出したうえで通常の位置に出現する
                if (playerSpawned == false)
                {
                    Debug.LogError($"Target portal with Id {transferData.TargetPortalId} could not be found.");
                    RegularSpawn(transferData);
                }
            }
        }

        /// <summary>
        /// このオブジェクトがネットワークから消えるときに呼ばれる（OnDestroy のネットワーク版）。
        /// </summary>
        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            // 他のプレイヤーの情報はもう使わないので空にする
            AllPlayerInfos.Clear();

            // UI がデスポーン後にも参照しようとすることがあるので、参照をクリアしておく
            LocalPlayer     = null;
            LocalPlayerInfo = null;
        }

        // デバッグ用

        /// <summary>
        /// シーンビューで GameManager を選んだときに、出現範囲を円で表示する（ゲーム中には表示されない）。
        /// </summary>
        private void OnDrawGizmosSelected()
        {
            // 内側の円と外側の円を描く。この2つの円の間がプレイヤーの出現範囲
            Gizmos.DrawWireSphere(transform.position, _spawnRadius.x);
            Gizmos.DrawWireSphere(transform.position, _spawnRadius.y);
        }

        /// <summary>
        /// 通常の出現。ランダムな位置に自分のプレイヤーをスポーンする。
        /// </summary>
        private void RegularSpawn(TransferData transferData = null)
        {
            var spawnData = GetSpawnData();

            // Runner.Spawn：全員の画面に現れるネットワークオブジェクトを生成する（Instantiate のネットワーク版）。
            // 最後の引数 Runner.LocalPlayer は「このオブジェクトを操作するのは自分」という指定（入力権限）
            LocalPlayer = Runner.Spawn(_playerPrefab, spawnData.Position, spawnData.Rotation, Runner.LocalPlayer);
            // 「このプレイヤー番号のキャラクターはこれ」と Runner に登録する。他のスクリプトがプレイヤー番号からキャラクターを探せるようになる
            Runner.SetPlayerObject(Runner.LocalPlayer, LocalPlayer.Object);

            // UI 用のプレイヤー情報も同じようにスポーンし、さっき生成したプレイヤーと結びつける
            LocalPlayerInfo = Runner.Spawn(_playerInfoPrefab, inputAuthority: Runner.LocalPlayer);
            LocalPlayerInfo.SetPlayer(LocalPlayer);

            if (transferData != null)
            {
                // 別のセッションから転送されてきたので、プレイヤーデータを同期する
                LocalPlayer.LoadPlayerData(transferData.PlayerData);

                Debug.Log($"Regular spawn after transfer, origin session: {transferData.OriginSessionName}");
            }
        }

        /// <summary>
        /// ポータルからの出現。転送元から持ってきたデータを読み込み、行き先のポータルの位置にスポーンする。
        /// </summary>
        private void PortalSpawn(TransferData transferData, RemotePortal portal)
        {
            // ポータルの位置と向きで自分のプレイヤーを生成し、転送前のレベルや HP などを読み込む
            LocalPlayer = Runner.Spawn(_playerPrefab, portal.transform.position, portal.transform.rotation, Runner.LocalPlayer);
            LocalPlayer.LoadPlayerData(transferData.PlayerData);
            Runner.SetPlayerObject(Runner.LocalPlayer, LocalPlayer.Object);

            // UI 用のプレイヤー情報を生成して結びつける（default, default は「位置と向きは指定しない」の意味）
            LocalPlayerInfo = Runner.Spawn(_playerInfoPrefab, default, default, Runner.LocalPlayer);
            LocalPlayerInfo.SetPlayer(LocalPlayer);

            // ポータルから出てくる演出を再生する
            portal.Use(LocalPlayer);

            Debug.Log($"Portal spawn after transfer, origin session: {transferData.OriginSessionName}");
        }
    }
}
