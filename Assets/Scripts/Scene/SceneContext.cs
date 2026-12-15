using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// シーンごとの参照（マネージャーなど）をまとめて持つ。
    /// </summary>
    // 補足：シーンに1つ置き、インスペクターで各マネージャーを設定しておく。
    // ContextBehaviour を継承したスクリプトは、Context.GameManager などでここから取り出せる。
    public class SceneContext : MonoBehaviour
    {
        public GameManager GameManager; // ゲーム全体の管理（プレイヤー情報の一覧など）
        public AreaManager AreaManager; // エリアの管理
    }
}
