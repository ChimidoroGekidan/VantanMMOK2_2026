using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.PlayerLoop;
using Fusion;
using System;
using UnityEngine.LowLevel;

namespace FusionCasualMMO
{
    /// <summary>
    /// Fusion Casual MMO のバッチモードテストを管理する。複数のクライアントを同時に動かせる。
    /// バッチテストのために、クライアントの初期化、シーン管理、パフォーマンスの最適化を行う。
    /// </summary>
    // 補足：バッチモード＝画面を出さずにゲームを動かすモード。負荷テストで、1つのアプリの中に
    // 何人ものプレイヤー（NetworkRunner）を作り、PlayerAI に自動で遊ばせるために使う。
    // 通常のプレイでは何もしない（Start の最初で return する）。
    public sealed class BatchModeManager : MonoBehaviour
    {
        // インスペクターで設定する値（Tooltip はマウスを乗せたときの説明文）
        [Header("Setup")]
        [Tooltip("Enables batch mode simulation, overriding ApplicationSettings")]
        public bool SimulateBatchMode;     // エディターでもバッチモードのふりをする
        [Tooltip("Enables AI control for player characters in batch mode")]
        public bool RunPlayerAI;           // プレイヤーを AI に操作させる
        [Tooltip("Number of client instances to spawn in batch mode")]
        public int BatchModeClients;       // 同時に動かすクライアントの数
        [Tooltip("Custom session name for batch mode testing")]
        public string BatchModeSessionName; // 参加するセッション（部屋）の名前
        [Tooltip("Maximum number of clients allowed in the session")]
        public int MaxClients = 20;        // セッションの最大人数
        [Tooltip("Prefix used for generating unique player names")]
        public string PlayerNamePrefix;    // プレイヤー名の先頭に付ける文字

        [Header("References")]
        [Tooltip("Prefab containing the NetworkRunner component")]
        public NetworkRunner RunnerPrefab; // クライアント1人ぶんの NetworkRunner のプレハブ
        [Tooltip("EventSystem reference for UI handling")]
        public EventSystem EventSystem;
        [Tooltip("AudioListener reference for sound management")]
        public AudioListener AudioListener;
        [Tooltip("GameObjects to disable during batch mode")]
        public GameObject[] DisableObjects; // バッチモードでは不要なオブジェクト（UIなど）

        private bool _isBusy;               // クライアントを起動中なら true
        private string  _sessionName;
        private NetworkRunner[] _runners;   // 動かしているクライアントの一覧
        private SceneRef _sceneRef;         // 読み込むシーン（Fusion でのシーンの指定方法）

        // static：シーンを読み込み直しても残る、唯一のインスタンス
        private static BatchModeManager _instance;

        /// <summary>
        /// Awake：作られた直後の初期化。
        /// </summary>
        private void Awake()
        {
            // 有効になっていれば、バッチモード用にアプリケーション設定を構成する
            if (SimulateBatchMode == true)
            {
                ApplicationSettings.IsBatchMode = true;
                ApplicationSettings.RunPlayerAI = RunPlayerAI;

                // 名前の接頭辞が設定されていれば使う
                if (PlayerNamePrefix.HasValue())
                {
                    ApplicationSettings.HasPlayerNamePrefix = true;
                    ApplicationSettings.PlayerNamePrefix = PlayerNamePrefix;
                }
            }
        }

        /// <summary>
        /// Start：バッチモードなら、負荷を下げる設定をしてから複数のクライアントを起動する。
        /// async：途中で await（完了待ち）しながら進む非同期メソッド。
        /// </summary>
        private async void Start()
        {
            //DumpPlayerLoopSystems();

            // バッチモードでなければ何もしない
            if (ApplicationSettings.IsBatchMode == false)
                return;

            // アプリケーションのパフォーマンス設定を構成する
            // （フレームレートの上限を決め、垂直同期を切る）
            Application.targetFrameRate = ApplicationSettings.HasFrameRate ? ApplicationSettings.FrameRate : 60;
            QualitySettings.vSyncCount = 0;

            // パフォーマンス向上のため、不要なプレイヤーループのシステムを取り除く
            // （プレイヤーループ＝Unity が毎フレーム実行する処理の一覧。描画・音・パーティクルなどを止める）
            RemovePlayerLoopSystems(typeof(Initialization.DirectorSampleTime));
            RemovePlayerLoopSystems(typeof(EarlyUpdate.UpdateCanvasRectTransform));
            RemovePlayerLoopSystems(typeof(FixedUpdate.AudioFixedUpdate));
            RemovePlayerLoopSystems(typeof(PreLateUpdate.ParticleSystemBeginUpdateAll));
            RemovePlayerLoopSystems(typeof(PreLateUpdate.DirectorUpdateAnimationBegin));
            RemovePlayerLoopSystems(typeof(PreLateUpdate.DirectorUpdateAnimationEnd));
            RemovePlayerLoopSystems(typeof(PostLateUpdate.UpdateAudio));
            RemovePlayerLoopSystems(typeof(PostLateUpdate.PlayerUpdateCanvases));
            RemovePlayerLoopSystems(typeof(PostLateUpdate.ParticleSystemEndUpdateAll));
            RemovePlayerLoopSystems(typeof(PostLateUpdate.UpdateAllRenderers));
            RemovePlayerLoopSystems(typeof(PostLateUpdate.UpdateCustomRenderTextures));
            RemovePlayerLoopSystems(typeof(PostLateUpdate.PlayerEmitCanvasGeometry));

            // 快適さのため（大量のクライアントの音が鳴らないよう）オーディオを止める
            AudioListener.pause = true;
            AudioListener.volume = 0.0f;

            // 指定されたゲームオブジェクトを無効にする
            for (int i = 0; i < DisableObjects.Length; ++i)
            {
                DisableObjects[i].SetActive(false);
            }

            // インスタンスが1つだけになるようにする
            // （2つ目以降は、重複すると困る EventSystem と AudioListener を止めて終了）
            if (_instance != null)
            {
                EventSystem.enabled = false;
                AudioListener.enabled = false;
                return;
            }

            _instance = this;

            // コマンドライン引数で指定がなければ、インスペクターのセッション名を使う
            if (string.IsNullOrEmpty(BatchModeSessionName) == false && ApplicationSettings.HasSessionName == false)
            {
                ApplicationSettings.HasSessionName = true;
                ApplicationSettings.SessionName = BatchModeSessionName;
            }

            // コマンドライン引数で指定がなければ、インスペクターのクライアント数を使う
            if (BatchModeClients > 0 && ApplicationSettings.HasClients == false)
            {
                ApplicationSettings.HasClients = true;
                ApplicationSettings.Clients = BatchModeClients;
            }

            // 複数のピア（クライアント）を動かすためのネットワーク設定を行う
            // （PeerModes.Multiple：1つのアプリの中で複数の NetworkRunner を動かせるモード）
            NetworkProjectConfig.Global.PeerMode = NetworkProjectConfig.PeerModes.Multiple;
            NetworkProjectConfig.Global.Simulation.PlayerCount = MaxClients;

            // クライアントごとにネットワーク Runner を初期化する
            int clients = Mathf.Max(ApplicationSettings.Clients, 1);
            _runners = new NetworkRunner[clients];

            // 今開いているシーンを、全クライアントが読み込むシーンにする
            _sceneRef = SceneRef.FromIndex(SceneManager.GetActiveScene().buildIndex);

            // 1人ずつ順番に起動する（await で、前の人の起動が終わるのを待つ）
            for (int i = 0; i < clients; ++i)
            {
                await StartClient(i, true);
            }

            _isBusy = false;
        }

        /// <summary>
        /// 毎フレーム、切断されたクライアントがいないか確認し、いれば起動し直す。
        /// </summary>
        private void Update()
        {
            // 起動中、またはまだ準備ができていなければ何もしない
            if (_isBusy == true)
                return;
            if (_runners == null)
                return;

            // 切断されたクライアントがあれば再起動する
            for (int i = 0; i < _runners.Length; ++i)
            {
                if (_runners[i] == null)
                {
#pragma warning disable CS4014 // この呼び出しは await しないので、呼び出しの完了を待たずに現在のメソッドの処理が続く
                    StartClient(i, false);
#pragma warning restore CS4014 // この呼び出しは await しないので、呼び出しの完了を待たずに現在のメソッドの処理が続く
                }
            }
        }

        /// <summary>
        /// クライアントを1人起動して、セッションに接続する。
        /// keepBusy：起動が終わった後も「起動中」扱いを続けるか（まとめて起動するときに使う）。
        /// </summary>
        private async Task StartClient(int index, bool keepBusy)
        {
            _isBusy = true;

            Debug.LogWarning($"Starting Runner[{index}]");

            // NetworkRunner を生成して、一覧に入れる
            NetworkRunner runnerInstance = Instantiate(RunnerPrefab);
            _runners[index] = runnerInstance;

            // 終了したときに OnShutdown が呼ばれるよう登録する（ラムダ式で番号 index も一緒に渡す）
            var events = runnerInstance.GetComponent<NetworkEvents>();
            events.OnShutdown.AddListener((runner, reason) => OnShutdown(runner, reason, index));

            // 読み込むシーンの情報を作る
            var sceneInfo = new NetworkSceneInfo();
            sceneInfo.AddSceneRef(_sceneRef);

            // ネットワーク Runner の開始引数を設定する
            var startArguments = new StartGameArgs()
            {
                GameMode = GameMode.Shared, // Shared モード：各プレイヤーが自分のオブジェクトの権限を持つ方式
                SessionNameGenerator = ConnectionManager.GetSessionName,
                SessionName = ApplicationSettings.SessionName,
                Scene = sceneInfo,
                // 正しいシーン同士でマッチングされるよう、マッチメイキング用のセッションプロパティを設定する
                SessionProperties = new Dictionary<string, SessionProperty> { ["Scene"] = _sceneRef.AsIndex },
                // バッチモードのセッションは常に非公開にし、通常のプレイヤーがランダムマッチングで参加しないようにする
                IsVisible = false,
            };

            // 接続を開始し、完了まで待つ。さらに 0.5 秒待ってから次へ（サーバーに一気に負荷をかけないため）
            var startTask = runnerInstance.StartGame(startArguments);
            await startTask;
            await Task.Delay(500);

            _isBusy = keepBusy;
        }

        /// <summary>
        /// クライアントのインスタンスが終了したときの後片付けを行う
        /// </summary>
        private void OnShutdown(NetworkRunner runner, ShutdownReason reason, int index)
        {
            Debug.LogWarning($"Runner[{index}] shutdown: {reason}");
            // 一覧から外す（Update が null を見つけて再起動する）
            _runners[index] = default;
        }

        /// <summary>
        /// パフォーマンス最適化のため、Unity のプレイヤーループから指定したシステムを取り除く。
        /// </summary>
        /// <param name="playerLoopSystemType">取り除くプレイヤーループシステムの型。</param>
        /// <returns>1つでも取り除いた場合は true、それ以外は false。</returns>
        private static bool RemovePlayerLoopSystems(Type playerLoopSystemType)
        {
            if (playerLoopSystemType == null)
                return false;

            bool setPlayerLoop = false;

            // 今のプレイヤーループを取得する。
            // 構造は「大分類（Initialization, Update など）」の中に「個別の処理」が並んだ2段構造。
            PlayerLoopSystem loopSystem = PlayerLoop.GetCurrentPlayerLoop();
            for (int i = 0, subSystemCount = loopSystem.subSystemList.Length; i < subSystemCount; ++i)
            {
                PlayerLoopSystem subSystem = loopSystem.subSystemList[i];
                if (subSystem.subSystemList == null)
                    continue;

                bool removedFromSubSystem = false;

                // 個別の処理の一覧をリストにコピーし、指定の型のものを後ろから削除する
                // （後ろから回すと、削除しても番号がずれない）
                List<PlayerLoopSystem> subSubSystems = new List<PlayerLoopSystem>(subSystem.subSystemList);
                for (int j = subSubSystems.Count - 1; j >= 0; --j)
                {
                    if (subSubSystems[j].type == playerLoopSystemType)
                    {
                        subSubSystems.RemoveAt(j);
                        removedFromSubSystem = true;
                        Debug.LogWarningFormat("Removed Loop System: {0} from: {1}", playerLoopSystemType.FullName, subSystem.type.FullName);
                    }
                }

                // 削除があれば、書き換えた一覧を戻す
                if (removedFromSubSystem == true)
                {
                    setPlayerLoop = true;

                    subSystem.subSystemList = subSubSystems.ToArray();
                    loopSystem.subSystemList[i] = subSystem;
                }
            }

            // 変更があれば、新しいプレイヤーループを Unity に設定する
            if (setPlayerLoop == true)
            {
                PlayerLoop.SetPlayerLoop(loopSystem);
            }

            return setPlayerLoop;
        }

        /// <summary>
        /// デバッグ用に、現在のプレイヤーループシステムの階層をコンソールに出力する。
        /// Unity のプレイヤーループの構造を確認するために使う。
        /// </summary>
        private static void DumpPlayerLoopSystems()
        {
            Debug.LogWarning("====================================================================================================");

            // 大分類の名前と、その中の個別の処理の名前を順に出力する
            PlayerLoopSystem loopSystem = PlayerLoop.GetCurrentPlayerLoop();
            for (int i = 0, subSystemCount = loopSystem.subSystemList.Length; i < subSystemCount; ++i)
            {
                PlayerLoopSystem subSystem = loopSystem.subSystemList[i];

                Debug.LogWarning(subSystem.type.FullName);

                List<PlayerLoopSystem> subSubSystems = new List<PlayerLoopSystem>(subSystem.subSystemList);
                for (int j = 0; j < subSubSystems.Count; ++j)
                {
                    Debug.Log("    " + subSubSystems[j].type.FullName);
                }
            }

            Debug.LogWarning("====================================================================================================");
        }
    }
}
