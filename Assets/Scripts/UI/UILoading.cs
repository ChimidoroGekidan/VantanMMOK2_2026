using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// 読み込み中の画面。フェードイン・フェードアウトで表示/非表示する。
    /// </summary>
    public class UILoading : MonoBehaviour
    {
        // 非公開メンバー

        [SerializeField]
        private CanvasGroup _canvasGroup; // まとめて透明度を変えるためのコンポーネント
        [SerializeField]
        private float _fadeInDuration = 0.3f; // 表示にかける時間
        [SerializeField]
        private float _fadeOutDuration = 0.5f; // 非表示にかける時間

        // MonoBehaviour の処理

        /// <summary>
        /// Awake：最初は透明（非表示）にしておく。
        /// </summary>
        private void Awake()
        {
            _canvasGroup.alpha = 0f;
        }

        // 公開メソッド

        /// <summary>
        /// 読み込み画面を表示する。async / await：フェードが終わるまで待てる非同期メソッド。
        /// </summary>
        public async Awaitable ShowLoading()
        {
            await Fade(_canvasGroup.alpha, 1f, _fadeInDuration);
        }

        /// <summary>
        /// 読み込み画面を隠す。
        /// </summary>
        public async Awaitable HideLoading()
        {
            await Fade(_canvasGroup.alpha, 0f, _fadeOutDuration);
        }

        // 非公開メソッド

        /// <summary>
        /// 透明度を from から to へ、duration 秒かけて変える。
        /// </summary>
        private async Awaitable Fade(float from, float to, float duration)
        {
            if (_canvasGroup.alpha == to)
                return;

            float time = 0f;

            while (time < duration)
            {
                time += Time.deltaTime;
                _canvasGroup.alpha = Mathf.Lerp(from, to, time / duration);

                // 次のフレームまで待つ（コルーチンの yield return null と同じ役割）
                await Awaitable.NextFrameAsync();
            }

            _canvasGroup.alpha = to;
        }
    }
}
