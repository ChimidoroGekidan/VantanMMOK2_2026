using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// ゲームワールド内の、敵の出現地点を表す。
    /// </summary>
    // 補足：位置と半径を持つだけの目印。実際の出現処理は EnemySpawner が行う。
    public class SpawnPoint : MonoBehaviour
    {
        [Tooltip("The radius within which enemies can spawn around this point")]
        public float SpawnRadius; // この地点のまわり、どの半径内に出現させるか

        // デバッグ用

        /// <summary>
        /// シーンビューに、出現範囲の円（球）と向きを示す線を描く。
        /// </summary>
        private void OnDrawGizmos()
        {
            Gizmos.color = Color.magenta;
            // 出現範囲
            Gizmos.DrawWireSphere(transform.position, SpawnRadius);
            // 出現した敵が向く方向（前方）
            Gizmos.DrawLine(transform.position, transform.position + transform.forward * (SpawnRadius + 1f));
        }
    }
}
