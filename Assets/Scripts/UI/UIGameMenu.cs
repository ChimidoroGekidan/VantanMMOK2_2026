using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;
using System.Linq;

namespace FusionCasualMMO
{
    /// <summary>
    /// ゲーム内メニューを表示する。ネットワークゲームへの接続/切断と、カーソルのロックを担当する。
    /// </summary>
    public class UIGameMenu : MonoBehaviour
    {
        // 非公開メンバー

        [Header("Start Game Setup")]
        [SerializeField, Tooltip("Starts the game immediately without showing the menu")]
        private bool _startImmediately; // true ならメニューを出さずにすぐ開始する

        [Header("Debug")]
        [SerializeField, Tooltip("For debug purposes it is possible to force single-player game (starts faster)")]
        private bool _forceSinglePlayer; // true ならエディターで1人用モードにする（起動が速い）

        [Header("UI Setup")]
        [SerializeField]
        private CanvasGroup _panelGroup; // メニューのパネル全体
        [SerializeField]
        private GameObject _menuButton; // メニューを開くボタン
        [SerializeField]
        private TMP_InputField _roomText; // 部屋の名前の入力欄
        [SerializeField]
        private TMP_InputField _nicknameText; // ニックネームの入力欄
        [SerializeField]
        private TextMeshProUGUI _statusText; // 接続状況の文字
        [SerializeField]
        private GameObject _startGroup; // 未接続のときに出すもの（ゲームスタートボタンなど）
        [SerializeField]
        private GameObject _runningGroup; // 接続中に出すもの（切断ボタンなど）
        [SerializeField]
        private TextMeshProUGUI _stats; // 接続人数などの情報
        [SerializeField]
        private GameObject _soundOnGroup; // 音ありのアイコン
        [SerializeField]
        private GameObject _soundOffGroup; // 音なしのアイコン

        private ConnectionManager _connectionManager; // 接続を管理するクラス
        private float _statsUpdateCooldown; // 情報を次に更新するまでの時間

        // 公開メソッド

        /// <summary>
        /// 「ゲームスタート」ボタン：入力された部屋の名前でセッションに接続する。
        /// </summary>
        public async void StartGame()
        {
            // ニックネームを保存し（PlayerPrefs＝端末に小さなデータを保存する仕組み）、接続中はボタンを押せなくする
            PlayerPrefs.SetString("PlayerName", _nicknameText.text);
            _panelGroup.interactable = false;

            // 接続モード（Single：1人用 / Shared：みんなで遊ぶ）と、読み込むシーン（今のシーン）を決める
            var gameMode = Application.isEditor && _forceSinglePlayer ? GameMode.Single : GameMode.Shared;
            var sceneRef = SceneRef.FromIndex(SceneManager.GetActiveScene().buildIndex);

            // 接続して、結果が出るまで待つ（await）
            var connectionResult = await _connectionManager.Connect(_roomText.text, sceneRef, gameMode);

            if (_panelGroup != null)
            {
                _panelGroup.interactable = true;
            }

            if (connectionResult.Ok)
            {
                // 接続に成功したらパネルの UI を隠す
                ShowPanel(false);

                // Multiplayer Play Mode の仮想プレイヤー（Virtual Players）も同じセッションに参加させる
                if (gameMode == GameMode.Shared && GetActiveRunner(out NetworkRunner runner))
                {
                    FusionMppm.MainEditor?.Send(new MppmJoinCommand { SessionName = runner.SessionInfo.Name });
                }
            }
        }

        /// <summary>
        /// 指定したセッションに参加する。Multiplayer Play Mode の仮想プレイヤーが、メインのエディターについていくために使う。
        /// </summary>
        public void JoinSession(string sessionName)
        {
            if (_connectionManager == null || _connectionManager.IsRunning || _panelGroup.interactable == false)
                return; // 初期化されていない、またはすでに接続済み・接続中

            _roomText.text = sessionName;
            StartGame();
        }

        /// <summary>
        /// 「切断する」ボタン：セッションから切断する。
        /// </summary>
        public async void DisconnectClicked()
        {
            await _connectionManager.Disconnect(true);
        }

        /// <summary>
        /// メニューパネルの表示/非表示を切り替える。
        /// </summary>
        public void TogglePanelVisibility()
        {
            bool isVisible = _panelGroup.gameObject.activeSelf;

            if (isVisible && _connectionManager.IsRunning == false)
                return; // ゲームが動いていなければパネルは隠せない

            ShowPanel(!isVisible);
        }
        /// <summary>
        /// 音のオン/オフを切り替える。
        /// </summary>
        public void ToggleSounds()
        {
            bool soundEnabled = AudioListener.volume > 0f;
            EnableSound(!soundEnabled);
        }

        // MonoBehaviour の処理

        /// <summary>
        /// Start：初期化。接続状況の通知に登録し、保存してある設定を読み込む。
        /// </summary>
        private void Start()
        {
            if (ApplicationSettings.IsBatchMode)
                return;

            // 接続管理クラスを取得し、状況が変わったら OnStatusUpdated を呼んでもらう
            _connectionManager = ConnectionManager.Instance;
            _connectionManager.StatusUpdated += OnStatusUpdated;

            // 前回保存したサウンド設定を読み込む
            EnableSound(PlayerPrefs.GetInt("SoundEnabled", 1) > 0);

            // 接続していなければメニューを出す
            ShowPanel(_connectionManager.IsRunning == false);

            // 保存してあるニックネームを読み込む。なければランダムな名前にする
            var nickname = PlayerPrefs.GetString("PlayerName");
            if (string.IsNullOrEmpty(nickname))
            {
                nickname = "プレイヤー" + Random.Range(10000, 100000);
            }

            _nicknameText.text = nickname;

            // 前回の（終了時の）ステータスを読み込んでみる
            // （切断後は必ずシーンが読み込み直されるため）
            _statusText.text = _connectionManager.StatusText;

            // すぐ開始する設定なら、自動でスタートする
            if (_startImmediately && _connectionManager.StatusText.HasValue() == false)
            {
                Debug.LogWarning("Start");
                StartGame();
            }
        }

        /// <summary>
        /// 毎フレーム：キー入力でメニューを開閉し、メニューの中身とカーソルの状態を更新する。
        /// </summary>
        private void Update()
        {
            if (ApplicationSettings.IsBatchMode)
            {
                gameObject.SetActive(false);
                return;
            }

            // ゲーム画面では、Enter/Esc キーでカーソルのロック/解除を行う。
            UnityEngine.InputSystem.Keyboard keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
            {
                TogglePanelVisibility();
            }

            _statsUpdateCooldown -= Time.deltaTime;

            // メニューが開いているとき：接続状況に応じてボタンを切り替え、情報を 0.5 秒ごとに更新し、カーソルを出す
            if (_panelGroup.gameObject.activeSelf)
            {
                bool isRunning = _connectionManager.IsRunning;

                _startGroup.SetActive(isRunning == false);
                _runningGroup.SetActive(isRunning);
                _roomText.interactable = isRunning == false;
                _nicknameText.interactable = isRunning == false;

                if (_statsUpdateCooldown <= 0f)
                {
                    UpdateStats();
                    _statsUpdateCooldown = 0.5f;
                }

                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                // メニューが閉じているとき：カーソルを画面中央に固定して隠す（マウスで視点を動かすため）
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            // スキルツリーを操作中は、ゲームメニューがカーソルを再ロックしない。
            if (UISkillTree.IsOpen)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        /// <summary>
        /// 破棄されるとき：通知の登録を解除する。
        /// </summary>
        private void OnDestroy()
        {
            if (_connectionManager != null)
            {
                _connectionManager.StatusUpdated -= OnStatusUpdated;
            }
        }

        /// <summary>
        /// メニューパネルを出す/隠す。パネルを隠したときは、開くボタンを出す。
        /// </summary>
        private void ShowPanel(bool show)
        {
            _panelGroup.gameObject.SetActive(show);
            _menuButton.gameObject.SetActive(show == false);
        }

        /// <summary>
        /// 接続人数・マスタークライアントかどうか・通信の往復時間を表示する。
        /// </summary>
        private void UpdateStats()
        {
            if (GetActiveRunner(out NetworkRunner runner) == false)
            {
                _stats.text = string.Empty;
                return;
            }

            // ActivePlayers：参加中のプレイヤー / IsSharedModeMasterClient：自分がマスタークライアントか / GetPlayerRtt：通信の往復時間（秒）
            _stats.text = $"接続人数：{runner.ActivePlayers.Count()}人\n "
                          + $"マスタークライアント：{(runner.IsSharedModeMasterClient ? "はい" : "いいえ")}\n"
                          + $"通信の往復時間（RTT）：{runner.GetPlayerRtt(runner.LocalPlayer) * 1000f:N0} ms";
        }

        /// <summary>
        /// 接続状況が変わったときに呼ばれる：文字を更新する。
        /// </summary>
        private void OnStatusUpdated()
        {
            _statusText.text = _connectionManager.StatusText;
        }

        /// <summary>
        /// 音のオン/オフを設定し、アイコンを切り替えて、設定を保存する。
        /// </summary>
        private void EnableSound(bool value)
        {
            AudioListener.volume = value ? 1f : 0f;
            _soundOnGroup.SetActive(value);
            _soundOffGroup.SetActive(value == false);

            PlayerPrefs.SetInt("SoundEnabled", value ? 1 : 0);
        }

        /// <summary>
        /// 動いている NetworkRunner を探す。見つかれば true を返し、out runner に入れる。
        /// </summary>
        private static bool GetActiveRunner(out NetworkRunner runner)
        {
            foreach (NetworkRunner instance in NetworkRunner.Instances)
            {
                if (instance != null && instance.IsRunning == true)
                {
                    runner = instance;
                    return true;
                }
            }

            runner = default;
            return false;
        }
    }
}
