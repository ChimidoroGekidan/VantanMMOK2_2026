using TMPro;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// 「調べられるもの」の近くに、名前（例：宝箱を開ける）を表示する UI。
    /// </summary>
    public class UIInteraction : MonoBehaviour
    {
        // 非公開メンバー

        [SerializeField]
        private CanvasGroup _canvasGroup; // まとめて透明度を変えるためのコンポーネント
        [SerializeField]
        private Transform _interactionGroup; // 表示の位置
        [SerializeField]
        private TextMeshProUGUI _interactionText; // 名前の文字
        [SerializeField]
        private GameObject _interactionButton; // スマホ用の「調べる」ボタン

        private IInteractable _lastInteractable; // 前回表示した対象

        // 公開メソッド

        /// <summary>
        /// 対象の名前を、その位置に表示する。null なら非表示にする。
        /// </summary>
        public void ShowInteraction(IInteractable interactable)
        {
            if (interactable == null)
            {
                _lastInteractable = null;
                _canvasGroup.alpha = 0f;
                _interactionButton.SetActive(false);
                return;
            }

            // 対象が変わったときだけ文字を書き換える（毎フレーム書き換えると重いため）
            if (_lastInteractable != interactable)
            {
                _interactionText.text = interactable.Name;
            }

            _canvasGroup.alpha = 1f;
            _lastInteractable = interactable;

            // 3D空間の位置を、画面上の位置に変換して表示を動かす
            var screenPosition = Camera.main.WorldToScreenPoint(interactable.Position);
            _interactionGroup.position = screenPosition;

            // スマホで動かしているときだけボタンを出す
            if (Application.isMobilePlatform && Application.isEditor == false)
            {
                _interactionButton.SetActive(true);
            }
        }
    }
}
