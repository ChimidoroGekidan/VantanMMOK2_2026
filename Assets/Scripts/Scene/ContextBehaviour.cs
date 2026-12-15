using UnityEngine;
using Fusion;

namespace FusionCasualMMO
{
    /// <summary>
    /// シーン共通の参照（Context）を簡単に取り出せるようにした NetworkBehaviour。
    /// Agent や PlayerInfo などがこれを継承し、Context.GameManager のように書いて使う。
    /// </summary>
    // ジェネリック <T>：使うときに型を決められる仕組み。where T : MonoBehaviour は「T は MonoBehaviour の仲間に限る」という制約。
    // このゲームでは ContextBehaviour<SceneContext> として使う。
    public abstract class ContextBehaviour<T> : NetworkBehaviour where T : MonoBehaviour
    {
        private T _context; // 一度見つけたら覚えておく（毎回探すと遅いため）

        /// <summary>
        /// シーンにある T 型のコンポーネント（SceneContext）。
        /// </summary>
        public T Context
        {
            get
            {
                // まだ見つけていなければ、この Runner が使っているシーンの中から探す
                // （1つのアプリで複数の Runner を動かす場合でも、自分のシーンのものが見つかる）
                if (_context == null)
                {
                    _context = Runner.SimulationUnityScene.FindComponent<T>();
                }

                return _context;
            }
        }
    }
}
