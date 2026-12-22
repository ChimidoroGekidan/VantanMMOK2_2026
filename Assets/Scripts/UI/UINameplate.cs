using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FusionCasualMMO
{
    /// <summary>
    /// エージェント（プレイヤーと敵）の頭上にニックネームを表示するコンポーネント
    /// </summary>
    public class UINameplate : MonoBehaviour
    {
        // 非公開メンバー

        [Header("Setup")]
        [SerializeField]
        private float _maxDistance = 40f; // カメラからこの距離より遠ければ表示しない
        [SerializeField]
        private Gradient _healthGradient; // HP の割合に応じたバーの色
        [SerializeField]
        private float _fadeDuration = 0.3f; // 表示/非表示のフェード時間

        [Header("References")]
        [SerializeField]
        private Agent _owner; // このネームプレートの持ち主
        [SerializeField]
        private CanvasGroup _canvasGroup; // まとめて透明度を変える
        [SerializeField]
        private TextMeshProUGUI _nameText;
        [SerializeField]
        private TextMeshProUGUI _levelText;
        [SerializeField]
        private Image _healthProgress; // HPバー
        [SerializeField]
        private CanvasGroup _warningGroup; // 敵がプレイヤーを狙っているときに出す警告マーク
        [SerializeField]
        private TextMeshProUGUI _priorityText; // 送信優先度（エディターでだけ表示するデバッグ用）

        private Transform _cameraTransform; // メインカメラ

        private bool _isVisible; // 今表示しているか
        private float _visibilityCheckCooldown; // 次に表示判定をするまでの時間
        private int _lastHealth = -1;
        private int _lastLevel = -1;
        private int _lastPriority = -1;

        private Coroutine _fadeCoroutine; // 実行中のフェード処理

        // 公開メソッド

        /// <summary>
        /// 表示する名前を設定する。
        /// </summary>
        public void SetName(string name)
        {
            _nameText.text = name;
        }

        // MonoBehaviour の処理

        /// <summary>
        /// Awake：カメラを取得し、ビルドした版では優先度の表示を消す。
        /// </summary>
        private void Awake()
        {
            if (Camera.main != null)
            {
                _cameraTransform = Camera.main.transform;
            }

            if (Application.isEditor == false && _priorityText != null)
            {
                _priorityText.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// 有効になったとき：いったん非表示にする。
        /// </summary>
        private void OnEnable()
        {
            SetVisible(false, true);

            // 敵がターゲットを持っている（誰かを狙っている）ときは警告マークを出す
            if (_warningGroup != null)
            {
                _warningGroup.alpha = 0f;
            }
        }

        /// <summary>
        /// LateUpdate：すべての Update の後に毎フレーム呼ばれる。カメラの移動が終わってから表示を更新するため。
        /// </summary>
        private void LateUpdate()
        {
            if (_owner == null || !_owner.IsNetworkSpawned || _owner.Object == null || !_owner.Object.IsValid
                || _owner.Health == null || !_owner.Health.IsNetworkSpawned
                || _owner.Health.Object == null || !_owner.Health.Object.IsValid || _cameraTransform == null)
            {
                if (_isVisible)
                    SetVisible(false, true);
                return;
            }

            // 表示中なら、中身（HP・レベルなど）を更新する
            if (_isVisible == true)
            {
                if (_owner.Object == null)
                {
                    // 持ち主がもう有効ではない
                    SetVisible(false, true);
                    return;
                }

                UpdateUI();
            }

            // 1秒ごとに、表示すべきか（近いか・カメラの前にあるか）を判定する
            _visibilityCheckCooldown -= Time.deltaTime;

            if (_visibilityCheckCooldown < 0f)
            {
                _visibilityCheckCooldown = 1f;

                if (_owner.Object == null)
                    return;

                var directionFromCamera = transform.position - _cameraTransform.position;

                float sqrDistance = Vector3.SqrMagnitude(directionFromCamera);
                sqrDistance += _isVisible ? -1f : 0f; // 最大距離ぎりぎりで表示がちらつくのを防ぐ

                if (sqrDistance > _maxDistance * _maxDistance)
                {
                    SetVisible(false);
                    return;
                }

                if (Vector3.Dot(directionFromCamera, _cameraTransform.forward) < 0f)
                {
                    // ネームプレートがカメラの後ろにある
                    SetVisible(false);
                    return;
                }

                SetVisible(true);
            }
        }

        // 非公開メソッド

        /// <summary>
        /// 表示/非表示を切り替える。immediate が true ならフェードせずにすぐ切り替える。
        /// </summary>
        private void SetVisible(bool visible, bool immediate = false)
        {
            if (_isVisible == visible && immediate == false)
                return;

            _isVisible = visible;

            // 実行中のフェードがあれば止める
            if (_fadeCoroutine != null)
            {
                StopCoroutine(_fadeCoroutine);
                _fadeCoroutine = null;
            }

            float targetAlpha = visible ? 1f : 0f;

            if (immediate)
            {
                _canvasGroup.alpha = targetAlpha;
            }
            else
            {
                _fadeCoroutine = StartCoroutine(Fade_Coroutine(targetAlpha, _fadeDuration));
            }
        }

        /// <summary>
        /// ネームプレートの向きと、HP・優先度・レベル・警告マークの表示を更新する。
        /// </summary>
        private void UpdateUI()
        {
            // ネームプレートをカメラの方へ向ける
            if (_cameraTransform != null)
            {
                transform.rotation = _cameraTransform.rotation;
            }

            // HP が変わったときだけ、バーの長さと色を変える
            if (_lastHealth != _owner.Health.CurrentHealth)
            {
                _lastHealth = _owner.Health.CurrentHealth;

                float healthProgress = _lastHealth / (float)_owner.Health.MaxHealth;
                _healthProgress.transform.localScale = new Vector3(healthProgress, 1f, 1f);
                _healthProgress.color = _healthGradient.Evaluate(healthProgress);
            }

            // エディターでは、送信優先度（SendPriorityByDistance）を表示する
            if (Application.isEditor && _lastPriority != _owner.SendPriorityByDistance.CurrentPriority)
            {
                _lastPriority = _owner.SendPriorityByDistance.CurrentPriority;

                if (_priorityText != null)
                {
                    _priorityText.text = $"優先度 {_lastPriority}";
                }
            }

            // 敵については基本レベルだけを表示する。実際のレベルはエリア内の
            // プレイヤー数に応じて調整されていて、プレイヤーには見せない。
            var enemy = _owner as Enemy;
            int level = enemy != null ? enemy.BaseLevel : _owner.Level;
            if (_lastLevel != level)
            {
                _lastLevel = level;
                _levelText.text = $"Lv.{level + 1}";
            }

            if (_warningGroup != null)
            {
                float targetAlpha = enemy != null && enemy.Blackboard.Target.IsValid ? 1f : 0f;
                _warningGroup.alpha = Mathf.Lerp(_warningGroup.alpha, targetAlpha, Time.deltaTime * 2f);
            }
        }

        /// <summary>
        /// 透明度を targetAlpha まで、duration 秒かけて変えるコルーチン。
        /// </summary>
        private IEnumerator Fade_Coroutine(float targetAlpha, float duration)
        {
            float startAlpha = _canvasGroup.alpha;
            float time = 0f;

            while (time < duration)
            {
                _canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, time / duration);
                time += Time.deltaTime;
                yield return null;
            }

            _canvasGroup.alpha = targetAlpha;
        }
    }
}
