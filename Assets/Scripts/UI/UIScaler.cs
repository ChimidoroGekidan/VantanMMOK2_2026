using UnityEngine;
using UnityEngine.UI;

namespace FusionCasualMMO
{
    /// <summary>
    /// CanvasScaler コンポーネントを変更して、モバイル向けに UI の拡大率を自動調整する。
    /// </summary>
    // RequireComponent：このスクリプトを付けると、CanvasScaler も必ず付くようにする
    [RequireComponent(typeof(CanvasScaler))]
    public class UIScaler : MonoBehaviour
    {
        /// <summary>
        /// Awake：スマホのときだけ、UI の拡大率の設定を変える。
        /// </summary>
        private void Awake()
        {
            if (Application.isMobilePlatform == false)
                return;

            var scaler = GetComponent<CanvasScaler>();

            // モバイルでは全体が少し大きくなるように UI の拡大率を調整する
            // 0：画面の横幅を基準に拡大率を決める。基準の解像度を小さめにすると UI が大きく表示される
            scaler.matchWidthOrHeight = 0f;
            scaler.referenceResolution = new Vector2(1700f, 1080f);
        }
    }
}
