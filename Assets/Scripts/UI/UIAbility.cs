using UnityEngine;
using UnityEngine.UI;

namespace FusionCasualMMO
{
    /// <summary>
    /// アビリティのクールダウン状態を、マスクと色の変化で表示する。
    /// </summary>
    public class UIAbility : MonoBehaviour
    {
        // 非公開メンバー

        [SerializeField]
        private Image _icon; // アビリティのアイコン
        [SerializeField]
        private Image _frame; // アイコンの枠
        [SerializeField]
        private RectMask2D _mask; // アイコンを隠すマスク（クールダウン中は上から隠れる）
        [SerializeField]
        private float _maskHeight = 70f; // マスクの高さ

        // 公開メソッド

        /// <summary>
        /// クールダウンの進み具合（0〜1）を表示に反映する。1 なら使える状態。
        /// </summary>
        public void SetProgress(float progress)
        {
            bool isActive = progress >= 1f;

            // マスクの上側の余白（w）を変えて、進み具合に応じてアイコンが見える範囲を変える
            var maskPadding = _mask.padding;
            maskPadding.w = isActive ? _maskHeight : (1f - progress) * _maskHeight;
            _mask.padding = maskPadding;

            // 使えないときは、アイコンと枠を半透明にする
            var color = _icon.color;
            color.a = isActive ? 1f : 0.7f;
            _icon.color = color;

            color = _frame.color;
            color.a = isActive ? 1f : 0.3f;
            _frame.color = color;
        }
    }
}
