using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FusionCasualMMO
{
    /// <summary>
    /// メインのゲームプレイ UI を管理する。HP、経験値、アビリティ、エリアの通知などを表示する。
    /// デスクトップとモバイルの両方に対応し、プラットフォームに応じて UI の要素を切り替える。
    /// </summary>
    public class UIGameplay : MonoBehaviour
    {
        // 非公開メンバー

        [Header("References")]
        [SerializeField]
        private GameManager _gameManager; // 自分のプレイヤーを取得するため
        [SerializeField]
        private CanvasGroup _canvasGroup; // UI 全体（まとめて表示/非表示）
        [SerializeField]
        private GameObject _aliveGroup; // 生きているときの表示
        [SerializeField]
        private GameObject _deathGroup; // やられたときの表示
        [SerializeField]
        private TextMeshProUGUI _playerName;
        [SerializeField]
        private TextMeshProUGUI _levelText;
        [SerializeField]
        private Image _healthProgress; // HPバー
        [SerializeField]
        private CanvasGroup _hitIndicator; // 被弾したときに画面のふちを赤くする表示
        [SerializeField]
        private UIAbility[] _abilities; // アビリティのアイコン
        [SerializeField]
        private Image _experienceProgress; // 経験値バー
        [SerializeField]
        private ProgressData _progressData; // レベルごとの必要経験値
        [SerializeField]
        private TextMeshProUGUI _areaText; // 今いるエリア名
        [SerializeField]
        private GameObject _areaNotification; // エリアに入ったときの通知
        [SerializeField]
        private TextMeshProUGUI _areaNotificationText;
        [SerializeField]
        private GameObject _levelUpNotification; // レベルアップの通知
        [SerializeField]
        private TextMeshProUGUI _levelUpNotificationText;
        [SerializeField]
        private UIInteraction _interaction; // 「調べる」表示
        [SerializeField]
        private TextMeshProUGUI _coinsText; // 所持コイン

        [Header("Health")]
        [SerializeField]
        private Gradient _healthGradient; // HP の割合に応じたバーの色

        [Header("UI Sound Setup")]
        [SerializeField]
        private AudioEffect _audioEffect;
        [SerializeField]
        private AudioSetup _hitReceivedSound;
        [SerializeField]
        private AudioSetup _deathSound;
        [SerializeField]
        private AudioSetup _notificationSound;

        // 前回表示した値（変わったときだけ UI を書き換えるため。-1 は「まだ表示していない」）
        private Player _player;
        private int _lastHealth = -1;
        private int _lastMaxHealth = -1;
        private int _lastXP = -1;
        private int _lastLevel = -1;
        private int _lastCoins = -1;
        private Area _lastArea;

        private void Awake()
        {
            var skillTree = GetComponent<UISkillTree>();
            if (skillTree == null)
                skillTree = gameObject.AddComponent<UISkillTree>();

            skillTree.Initialize(_gameManager, _playerName != null ? _playerName.font : TMP_Settings.defaultFontAsset);
        }

        // 公開メソッド

        /// <summary>
        /// スマホ用のアビリティボタンから呼ばれる：アビリティの入力を発生させる。
        /// </summary>
        public void TriggerAbility(int ability)
        {
            if (_player != null && _player.Input != null)
            {
                _player.Input.TriggerAbility(ability);
            }
        }

        /// <summary>
        /// スマホ用の「調べる」ボタンから呼ばれる。
        /// </summary>
        public void TriggerInteraction()
        {
            if (_player != null && _player.Input != null)
            {
                _player.Input.TriggerInteraction();
            }
        }

        // MonoBehaviour の処理

        /// <summary>
        /// 有効になったとき：UI を初期状態にする。スマホならアビリティボタンを出す。
        /// </summary>
        private void OnEnable()
        {
            _canvasGroup.alpha = 0f;
            _areaText.text = string.Empty;

            _areaNotification.SetActive(false);
            // 一度オフにしてからオンにすると、通知のアニメーションが最初から再生される
            _levelUpNotification.SetActive(false);

            if (Application.isMobilePlatform && Application.isEditor == false)
            {
                for (int i = 0; i < _abilities.Length; i++)
                {
                    _abilities[i].gameObject.SetActive(true);
                }
            }
        }

        /// <summary>
        /// 毎フレーム：自分のプレイヤーの状態を UI に反映する。
        /// </summary>
        private void Update()
        {
            if (ApplicationSettings.IsBatchMode)
            {
                gameObject.SetActive(false);
                return;
            }

            // 被弾表示をフェードアウトさせる
            _hitIndicator.alpha = Mathf.Lerp(_hitIndicator.alpha, 0f, Time.deltaTime * 2f);

            // 自分のプレイヤーがまだいなければ UI を隠す
            Player localPlayer = _gameManager.LocalPlayer;
            if (localPlayer == null)
            {
                _canvasGroup.alpha = 0f;
                _player = null;
                return;
            }

            // プレイヤーのデータ（名前など）がまだ届いていなければ待つ
            if (localPlayer.HasPlayerData == false)
                return;

            // プレイヤーが変わった（初めて表示する）ときは、名前を設定して UI を表示する
            bool isFirstSetup = localPlayer != _player;
            _player = localPlayer;

            if (isFirstSetup)
            {
                _playerName.text = _player.Nickname;
                _canvasGroup.alpha = 1f;
            }

            UpdateUIValues(_player, isFirstSetup);
        }

        /// <summary>
        /// HP・経験値・レベル・エリア・コイン・アビリティ・調べる表示を更新する。それぞれ値が変わったときだけ書き換える。
        /// </summary>
        private void UpdateUIValues(Player player, bool isFirstSetup)
        {
            // HP が変わったとき
            if (_lastHealth != player.Health.CurrentHealth || _lastMaxHealth != player.Health.MaxHealth)
            {
                bool isAlive = player.Health.IsAlive;

                if (_lastHealth > player.Health.CurrentHealth)
                {
                    // 被弾したことを表示する
                    _hitIndicator.alpha = 1f;

                    PlaySound(isAlive ? _hitReceivedSound : _deathSound);
                }

                // 生死の表示を切り替え、HPバーの長さ（横の拡大率）と色を変える
                _lastHealth = player.Health.CurrentHealth;
                _lastMaxHealth = player.Health.MaxHealth;

                _aliveGroup.SetActive(isAlive);
                _deathGroup.SetActive(isAlive == false);

                float healthProgress = _lastHealth / (float)_lastMaxHealth;
                _healthProgress.transform.localScale = new Vector3(healthProgress, 1f, 1f);
                _healthProgress.color = _healthGradient.Evaluate(healthProgress);
            }

            // 経験値が変わったとき：経験値バーの長さを変える
            if (_lastXP != player.XP)
            {
                _lastXP = player.XP;

                float xpProgress = _lastXP / (float)_progressData.GetLevelData(player.Level).XP;
                _experienceProgress.transform.localScale = new Vector3(xpProgress, 1f, 1f);
            }

            // レベルが変わったとき（内部のレベルは0始まりなので、表示は +1 する）
            if (_lastLevel != player.Level)
            {
                _levelText.text = $"Lv.{player.Level + 1}";

                if (player.Level > 0 && isFirstSetup == false)
                {
                    _levelUpNotification.SetActive(false);
                    _levelUpNotification.SetActive(true);
                    _levelUpNotificationText.text = $"レベル {player.Level + 1}";

                    PlaySound(_notificationSound);
                }

                _lastLevel = player.Level;
            }

            if (_lastArea != player.Area)
            {
                // 「エリアに入った」ことの通知を表示する
                if (_lastArea != null && player.Area != null && player.Area.ShowEntryNotification)
                {
                    _areaNotification.SetActive(false);
                    _areaNotification.SetActive(true);
                    _areaNotificationText.text = player.Area.Name;

                    PlaySound(_notificationSound);
                }

                _lastArea = player.Area;
                _areaText.text = _lastArea != null ? _lastArea.Name : string.Empty;
            }

            // コインが変わったとき
            if (_lastCoins != player.Coins)
            {
                _coinsText.text = player.Coins.ToString();
                _lastCoins = player.Coins;
            }

            // アビリティのクールダウン表示と、「調べる」表示を毎フレーム更新する
            for (int i = 0; i < player.Abilities.Length; i++)
            {
                _abilities[i].SetProgress(player.Abilities[i].GetProgress());
            }

            _interaction.ShowInteraction(player.Desires.Interactable);
        }

        /// <summary>
        /// UI の効果音を鳴らす。
        /// </summary>
        private void PlaySound(AudioSetup setup, EForceBehaviour forceBehaviour = EForceBehaviour.ForceAny)
        {
            _audioEffect.Play(setup, forceBehaviour);
        }
    }
}
