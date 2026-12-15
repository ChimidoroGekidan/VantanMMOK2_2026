using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Shared モードのマスタークライアントの役割を、フォーカスされている（操作中の）クライアントに保つ。マスタークライアントは宝箱、敵のスポナー、
    /// ポータルの状態権限を持っているが、バックグラウンド（非表示のブラウザタブ、一時停止中のアプリ）では更新が非常に遅くなるか、止まってしまう。
    /// フォーカスされていないマスタークライアントは次のプレイヤーIDに役割を譲るので、最終的にはフォーカスされているクライアントに役割が落ち着く。
    /// NetworkRunner のゲームオブジェクトに付けて使う。
    /// </summary>
    // SimulationBehaviour：NetworkObject を持たず、Runner に付けて使う軽いネットワーク用スクリプト
    public sealed class MasterClientHandover : SimulationBehaviour
    {
        // 非公開メンバー

        // 役割を受け取った直後や、前回譲ろうとした後に、次に譲るまで待つ秒数
        [SerializeField, Tooltip("Time (in seconds) an unfocused master client waits before handing the role over, after receiving the role or after the previous handover attempt. Limits how fast the role circulates when no player is focused.")]
        private float _handoverDelay = 1f;

        // 前回調べたときに自分がマスタークライアントだったか
        private bool _isMasterClient;
        // アプリが一時停止中か
        private bool _isPaused;
        // 次に役割を譲ろうとするまでの残り秒数
        private float _handoverCooldown;

        // SimulationBehaviour の処理

        /// <summary>
        /// 毎フレーム呼ばれる。マスタークライアントかどうかを確認し、必要なら役割を譲る。
        /// </summary>
        public override void Render()
        {
            // 共有モード以外（シングルプレイなど）ではマスタークライアントがないので何もしない
            if (Runner.GameMode != GameMode.Shared)
                return;

            // 自分がマスタークライアントになった／やめたかを確認する
            UpdateMasterClientState();

            // 待ち時間を減らし、0 になったら役割を譲れるか試す
            // （unscaledDeltaTime：Time.timeScale の影響を受けない経過時間）
            _handoverCooldown -= Time.unscaledDeltaTime;
            if (_handoverCooldown <= 0f)
            {
                TryHandOverMasterClient();
            }
        }

        // MonoBehaviour の処理

        /// <summary>
        /// ゲームのウィンドウがフォーカスを得た／失ったときに Unity から呼ばれる。
        /// </summary>
        private void OnApplicationFocus(bool hasFocus)
        {
            // フォーカスを失ったら、すぐに役割を譲ることを検討する
            if (hasFocus == false)
            {
                OnFocusLost();
            }
        }

        /// <summary>
        /// アプリが一時停止した／再開したときに Unity から呼ばれる（主にスマホ）。
        /// </summary>
        private void OnApplicationPause(bool isPaused)
        {
            _isPaused = isPaused;

            // 一時停止したら、すぐに役割を譲ることを検討する
            if (isPaused)
            {
                OnFocusLost();
            }
        }

        // 非公開メソッド

        /// <summary>
        /// フォーカスを失ったときの処理。
        /// </summary>
        private void OnFocusLost()
        {
            // Unity のコールバックは Runner が動いていないときにも呼ばれる
            if (Runner == null || Runner.IsRunning == false || Runner.GameMode != GameMode.Shared)
                return;

            // すぐに対応する。アプリはしばらく更新されない可能性があるため（非表示のブラウザタブ、一時停止中のモバイルアプリ）
            TryHandOverMasterClient();
        }

        /// <summary>
        /// この端末が今プレイヤーに操作されているか（フォーカスがあり、一時停止していないか）を返す。
        /// </summary>
        private bool IsLocalClientFocused()
        {
            // バッチモードのクライアントはウィンドウなしで動き、更新され続ける
            if (ApplicationSettings.IsBatchMode)
                return true;

            return Application.isFocused && _isPaused == false;
        }

        /// <summary>
        /// 自分がマスタークライアントかどうかの変化を調べ、変わっていたらログを出す。
        /// </summary>
        private void UpdateMasterClientState()
        {
            // IsSharedModeMasterClient：共有モードで自分がマスタークライアントなら true
            bool isMasterClient = Runner.IsSharedModeMasterClient;
            // 前回から変わっていなければ何もしない
            if (isMasterClient == _isMasterClient)
                return;

            _isMasterClient = isMasterClient;
            Debug.Log($"Player {Runner.LocalPlayer} - Master client role {(isMasterClient ? "acquired" : "lost")}");

            // 役割を受け取った直後は、すぐに譲らずに少し待つ
            if (isMasterClient)
            {
                _handoverCooldown = _handoverDelay;
            }
        }

        /// <summary>
        /// 自分がマスタークライアントで、かつ操作されていない場合に、次のプレイヤーへ役割を譲る。
        /// </summary>
        private void TryHandOverMasterClient()
        {
            // マスターでない、または操作中なら譲る必要はない
            if (Runner.IsSharedModeMasterClient == false || IsLocalClientFocused())
                return;

            // 切り替えには通信の往復が必要なので、すぐにはもう一度要求しない
            _handoverCooldown = _handoverDelay;

            // 次のプレイヤーIDを持つプレイヤーを探す。最後まで行ったら一番小さいIDに戻る
            int localPlayerId = Runner.LocalPlayer.PlayerId;
            PlayerRef nextPlayer = PlayerRef.None;
            PlayerRef firstPlayer = PlayerRef.None;

            // ActivePlayers：セッションにいる全プレイヤーの一覧
            foreach (PlayerRef player in Runner.ActivePlayers)
            {
                // 自分は候補から外す
                if (player == Runner.LocalPlayer)
                    continue;

                // 一番小さい ID のプレイヤーを覚えておく（最後まで行ったときの戻り先）
                if (firstPlayer.IsRealPlayer == false || player.PlayerId < firstPlayer.PlayerId)
                {
                    firstPlayer = player;
                }

                // 自分より大きい ID のうち、一番小さい ID のプレイヤー（＝次の番号の人）を覚えておく
                if (player.PlayerId > localPlayerId && (nextPlayer.IsRealPlayer == false || player.PlayerId < nextPlayer.PlayerId))
                {
                    nextPlayer = player;
                }
            }

            // 次の番号の人がいればその人、いなければ一番小さい番号の人に譲る
            PlayerRef newMasterClient = nextPlayer.IsRealPlayer ? nextPlayer : firstPlayer;
            if (newMasterClient.IsRealPlayer == false)
                return; // 役割を譲れる他のプレイヤーがいない

            Debug.Log($"Player {Runner.LocalPlayer} - Application is not focused, handing master client role over to {newMasterClient}");
            // SetMasterClient：指定したプレイヤーをマスタークライアントにする
            Runner.SetMasterClient(newMasterClient);
        }
    }
}
