using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;

namespace FusionCasualMMO
{
    /// <summary>
    /// スマホなどのタッチ操作用：画面をドラッグした量を、視点操作（マウスの移動と同じ入力）として送る。
    /// </summary>
    // OnScreenControl：画面上の UI を、Input System の仮想的なボタンやスティックとして扱うための基底クラス。
    // IPointerDownHandler / IDragHandler：UI が押された・ドラッグされたときに通知を受けるインターフェース。
    public class OnScreenLook : OnScreenControl, IPointerDownHandler, IDragHandler
    {
        // [InputControl]：インスペクターで「どの入力として送るか」（例：<Pointer>/delta）を選べるようにする
        [InputControl]
        [SerializeField]
        private string _controlPath;

        private RectTransform _rectTransform; // 座標の計算に使う UI の範囲
        private Vector2 _pointerPosition;     // 前回の指の位置

        // MonoBehaviour の処理

        /// <summary>
        /// Awake：自分（または親）の RectTransform を取得しておく。
        /// </summary>
        private void Awake()
        {
            _rectTransform = GetComponentInParent<RectTransform>();
        }

        // IPointerDownHandler の実装

        /// <summary>
        /// 指が触れたとき：その位置を記録する（画面座標 → UI 内の座標に変換）。
        /// </summary>
        void IPointerDownHandler.OnPointerDown(PointerEventData eventData)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_rectTransform, eventData.position, eventData.pressEventCamera, out _pointerPosition);
        }

        // IDragHandler の実装

        /// <summary>
        /// 指を動かしたとき：前回の位置からの移動量を計算して、入力として送る。
        /// </summary>
        void IDragHandler.OnDrag(PointerEventData eventData)
        {
            // 今の指の位置を UI 内の座標で取得する
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_rectTransform, eventData.position, eventData.pressEventCamera, out Vector2 pointerPosition);

            // 前回からの移動量
            Vector2 positionDelta = pointerPosition - _pointerPosition;

            _pointerPosition = pointerPosition;

            // 移動量を Input System に送る（PlayerInput の Look 入力として読まれる）
            SendValueToControl(positionDelta);
        }

        // 派生クラス向けメソッド

        /// <summary>
        /// 基底クラスに、送り先の入力パスを教えるためのプロパティ。
        /// </summary>
        protected override string controlPathInternal
        {
            get => _controlPath;
            set => _controlPath = value;
        }
    }
}
