using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FusionCasualMMO
{
    /// <summary>
    /// ゲームのネットワーク接続と、セッション間の転送（移動）を管理する。
    /// シングルトン（ゲーム中に1つだけ存在するオブジェクト）なので、どこからでも ConnectionManager.Instance で呼び出せる。
    /// </summary>
    // DefaultExecutionOrder(-10000)：他のどのスクリプトよりも先に初期化されるようにする
    [DefaultExecutionOrder(-10000)]
    public class ConnectionManager : Singleton<ConnectionManager>
    {
        // 定数

        /// <summary>
        /// この接頭辞で始まる名前のセッションはマッチメイキングに表示されず、セッション名を正確に入力した場合にだけ参加できる。
        /// </summary>
        public const string PrivateSessionPrefix = "private";

        // 公開メンバー

        // いまセッションに接続中かどうか（Runner が存在し、動いていれば true）
        public bool         IsRunning    => _runnerInstance != null && _runnerInstance.IsRunning;
        // 画面に表示する接続状態のメッセージ（「接続しています...」など）
        public string       StatusText   { get; private set; }
        // ポータルで別のセッションへ移るときに持っていくデータ。普通に接続したときは null
        public TransferData TransferData { get; private set; }

        // StatusText が変わったときに UI へ知らせるためのイベント
        public event Action StatusUpdated;

        // 非公開メンバー

        // 接続のたびに生成する NetworkRunner（通信と同期をまとめて受け持つ司令塔）のプレハブ
        [SerializeField]
        private NetworkRunner _runnerPrefab;
        // セッションを移動するときに表示するロード画面
        [SerializeField]
        private UILoading _loadingUI;
        // 切断したときに読み込み直すメインのゲームシーンのパス
        [SerializeField]
        private string _gameScenePath = "Assets/Scenes/Game/Game.unity";

        // true にすると、接続状態が変わるたびにコンソールへログを出す（デバッグ用）
        [SerializeField]
        private bool _logAllStatusChanges;

        // いま使っている NetworkRunner。接続していないときは null
        private NetworkRunner _runnerInstance;

        // 公開メソッド

        /// <summary>
        /// 新しいネットワークセッションを開始し、ゲームに接続する。
        /// </summary>
        /// <param name="sessionName">参加または作成するセッションの名前。</param>
        /// <param name="sceneRef">読み込むシーンの参照。</param>
        /// <param name="mode">使用するゲームモード（例：SinglePlayer、Shared、Host）。</param>
        /// <returns>ゲーム開始を試みた結果。</returns>
        // async / await：通信のように時間がかかる処理を、ゲームを止めずに待つための書き方
        public async Awaitable<StartGameResult> Connect(string sessionName, SceneRef sceneRef, GameMode mode)
        {
            // 切断して、メインのゲームシーンを読み込み直す
            await Disconnect(true);

            // 新しい Runner のインスタンスを用意する
            _runnerInstance = Instantiate(_runnerPrefab);

            // 予期しない終了（シャットダウン）に対処できるよう、終了イベントのリスナーを登録する
            var events = _runnerInstance.GetComponent<NetworkEvents>();
            events.OnShutdown.AddListener(OnShutdown);

            // SendPriority（送信優先度）を高い値にしていても補間が滑らかなままになるよう、
            // オブジェクトの非アクティブ判定のしきい値を大きくしておく（SendPriorityByDistance コンポーネントを参照）。
            NetworkProjectConfig.Global.Simulation.ObjectInactivityThreshold = 0.61f;

            // セッションで使うシーンの情報を作る（どのシーンでゲームをするか）
            var sceneInfo = new NetworkSceneInfo();
            sceneInfo.AddSceneRef(sceneRef);

            // StartGame に渡す設定をまとめる
            var startArguments = new StartGameArgs()
            {
                // ゲームモード。この教材では通常 GameMode.Shared（共有モード）
                GameMode = mode,
                // 参加するセッションの名前。同じ名前の人は同じ世界に入る
                SessionName = sessionName,
                // セッション名が空のときに、新しい名前を作るためのメソッド
                SessionNameGenerator = GetSessionName,
                // マッチメイキングでプレイヤーがどこに参加したいかを判断できるよう、セッションプロパティを指定する必要がある。
                // そうしないと、メインのゲームシーンのプレイヤーが既存のダンジョンのゲームに接続してしまう、といったことが起こる。
                SessionProperties = new Dictionary<string, SessionProperty> { ["Scene"] = sceneRef.AsIndex },
                // 非表示のセッションはランダムマッチングの対象外になり、参加するにはセッション名を知っている必要がある。
                IsVisible = IsPrivateSession(sessionName) == false,
                // 使うシーン
                Scene = sceneInfo,
            };

            // 画面に「接続しています...」などを表示する
            SetStatus(startArguments.GameMode == GameMode.Single ? "シングルプレイを開始しています..." : "接続しています...");

            // ここで実際に Photon のサーバーへ接続し、セッションに入る（終わるまで待つ）
            var startGameResult = await _runnerInstance.StartGame(startArguments);

            if (startGameResult.Ok)
            {
                // 成功したらメッセージを消す
                SetStatus(string.Empty);
            }
            else
            {
                // 失敗したら理由（ShutdownReason）を表示する
                SetStatus($"接続に失敗しました：{startGameResult.ShutdownReason}");
            }

            return startGameResult;
        }

        /// <summary>
        /// 現在のセッションから切断し、必要に応じてゲームシーンを読み込み直す。
        /// </summary>
        /// <param name="reloadGameScene">切断後にゲームシーンを読み込み直すかどうか。</param>
        /// <param name="status">切断後に表示するステータスメッセージ（省略可）。</param>
        public async Awaitable Disconnect(bool reloadGameScene, string status = null)
        {
            // 接続していなければ何もしない
            if (_runnerInstance == null)
                return;

            SetStatus("切断しています...");

            // 意図的に切断するので、終了イベントのリスナーを解除する
            var events = _runnerInstance.GetComponent<NetworkEvents>();
            events.OnShutdown.RemoveListener(OnShutdown);

            // 切断処理の間も参照できるよう、Runner をローカル変数に控えておく
            var runner = _runnerInstance;

            // Runner のインスタンスをすぐに無効化する
            _runnerInstance = null;

            // Runner を停止して、セッションから抜ける（終わるまで待つ）
            await runner.Shutdown();

            // 切断の理由が渡されていれば警告として表示し、なければメッセージを消す
            if (status != null)
            {
                SetStatus($"切断されました：{status}", true);
            }
            else
            {
                SetStatus(string.Empty);
            }

            if (reloadGameScene)
            {
                // 完全に切断する場合は、過去の転送データを消去する
                TransferData = null;

                // シーン上のネットワークオブジェクトをリセットする必要があるので、シーン全体を読み込み直す
                await SceneManager.LoadSceneAsync(SceneUtility.GetBuildIndexByScenePath(_gameScenePath));
            }
        }

        /// <summary>
        /// 渡された転送データを使って、プレイヤーを新しいセッションへ転送する。
        /// </summary>
        /// <param name="transferData">転送の詳細とプレイヤーの状態を表すデータ</param>
        /// <param name="delay">転送を開始するまでの待ち時間（省略可）。</param>
        public async Awaitable Transfer(TransferData transferData, float delay = 0f)
        {
            // 転送では、ConnectionManager が管理している唯一の Runner を再接続する。バッチモードでは
            // Runner は BatchModeManager が管理しているので、転送する対象の Runner がない。
            // その場合は、この先で null の Runner を参照してしまわないように処理を抜ける。
            if (_runnerInstance == null)
            {
                Debug.LogWarning("ConnectionManager.Transfer skipped: no runner is managed by ConnectionManager (expected in batch mode).");
                return;
            }

            // 転送データを保存する。新しいセッションで GameManager がこれを読んでプレイヤーを復元する
            TransferData = transferData;

            // try / catch：途中で失敗（例外）が起きたら catch の処理に飛ぶ
            try
            {
                SetStatus($"移動を開始しました（移動元セッション：{TransferData.OriginSessionName}、移動先セッション：{TransferData.TargetSessionName}）");

                // ポータルの演出を見せるため、指定された秒数だけ待つ
                if (delay > 0f)
                {
                    await Awaitable.WaitForSecondsAsync(delay);
                }

                // ロード画面を表示する
                await _loadingUI.ShowLoading();

                // 新しいセッションでも同じゲームモードを使う
                var gameMode = _runnerInstance.GameMode;

                // 今のセッションから抜ける（シーンは読み込み直さない）
                await Disconnect(false);

                // 行き先のセッションとシーンで接続し直す。失敗したら例外を投げて catch へ
                var connectionResult = await Connect(TransferData.TargetSessionName, TransferData.TargetScene, gameMode);
                if (connectionResult.Ok == false)
                {
                    throw new Exception($"Transfer runner start failed: {connectionResult.ShutdownReason}");
                }

                // シーンの読み込みが終わるまで、1フレームずつ待つ
                while (_runnerInstance.IsSceneManagerBusy)
                    await Awaitable.NextFrameAsync();

                // ロード画面を消して、メッセージも消す
                await _loadingUI.HideLoading();

                SetStatus(string.Empty);
            }
            catch (Exception e)
            {
                // 失敗したらエラーをログに出し、転送データを捨てる
                Debug.LogException(e);

                TransferData = null;

                // ロード画面を消して、完全に切断してメニューに戻る
                await _loadingUI.HideLoading();
                await Disconnect(true, "移動に失敗しました");
            }
        }

        /// <summary>
        /// 新しいセッション名を作って返す。
        /// </summary>
        public static string GetSessionName()
        {
            // ToString("N") でハイフンなしの GUID を生成し、先頭の16文字だけを使う。
            // こうすることで RemotePortal の NetworkBehaviour に安全に保存できる。
            return Guid.NewGuid().ToString("N").Substring(0, 16);
        }

        /// <summary>
        /// セッション名が "private" で始まるか（非公開セッションか）を調べる。大文字小文字は区別しない。
        /// </summary>
        public static bool IsPrivateSession(string sessionName)
        {
            return sessionName != null && sessionName.StartsWith(PrivateSessionPrefix, StringComparison.OrdinalIgnoreCase);
        }

        // 非公開メソッド

        /// <summary>
        /// Runner が自分で止まったとき（通信が切れたときなど）に呼ばれる。
        /// </summary>
        private void OnShutdown(NetworkRunner runner, ShutdownReason reason)
        {
            // 予期しない終了が起きた（例：接続が切れた）

            SetStatus($"接続が終了しました：{reason}", true);

            // シーン上のネットワークオブジェクトをリセットする必要があるので、シーン全体を読み込み直す
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>
        /// 接続状態のメッセージを更新し、UI に知らせる。
        /// </summary>
        private void SetStatus(string status, bool isWarning = false)
        {
            // メッセージを保存して、イベントで UI に知らせる（?. は「登録者がいれば呼ぶ」の意味）
            StatusText = status;
            StatusUpdated?.Invoke();

            if (isWarning)
            {
                // 警告のときは必ずコンソールに出す
                Debug.LogWarning($"<color=cyan>Connection Manager: </color>{status}");
            }
            else if (_logAllStatusChanges)
            {
                // ログ出力が有効なら、空のメッセージは "Done" としてコンソールに出す
                var statusLog = status.HasValue() == false ? "Done" : status;
                Debug.Log($"<color=cyan>Connection Manager: </color>{statusLog}");
            }
        }
    }
}
