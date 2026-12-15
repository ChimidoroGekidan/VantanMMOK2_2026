using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Unity の MonoBehaviour 用の、汎用的なシングルトンの実装。
    /// ゲームの実行中、その MonoBehaviour のインスタンスが1つだけになるようにする。
    /// シングルトンのインスタンスは自動的に作られ、シーンを読み込み直しても残り続ける。
    /// </summary>
    // 使い方：class ConnectionManager : Singleton<ConnectionManager> のように継承すると、ConnectionManager.Instance でどこからでも使える
    public class Singleton<T> : MonoBehaviour where T : MonoBehaviour
    {
        public static T Instance { get; private set; } // 唯一のインスタンス（static なのでクラス名から直接使える）

        /// <summary>
        /// Awake：すでに別のインスタンスがあれば自分を消す。なければ自分を唯一のインスタンスにして、シーンが変わっても残す。
        /// </summary>
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this as T;
            DontDestroyOnLoad(gameObject);
        }
    }
}
