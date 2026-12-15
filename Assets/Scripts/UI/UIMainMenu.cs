using UnityEngine;
using UnityEngine.SceneManagement;

namespace FusionCasualMMO
{
    /// <summary>
    /// メインメニュー画面のボタン処理。
    /// </summary>
    public class UIMainMenu : MonoBehaviour
    {
        /// <summary>
        /// 「スタート」ボタン：ゲームのシーンを読み込む。
        /// </summary>
        public void LoadGame()
        {
            SceneManager.LoadScene("Game");
        }

        /// <summary>
        /// 「終了」ボタン：アプリを終了する（エディターではプレイモードを止める）。
        /// </summary>
        public void QuitGame()
        {
            Application.Quit();

#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#endif
        }

        /// <summary>
        /// 有効になったとき：カーソルを表示する。バッチモードなら自動でゲームを始める。
        /// </summary>
        private void OnEnable()
        {
            // ゲームから戻ってきたときに、カーソルが必ず表示されるようにする
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (ApplicationSettings.IsBatchMode)
            {
                LoadGame();
            }
        }
    }
}
