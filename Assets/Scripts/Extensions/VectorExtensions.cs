using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// ベクトル用の拡張メソッド集。
    /// </summary>
    public static class VectorExtensions
    {
        /// <summary>
        /// Vector2 (x, y) を、地面の上の Vector3 (x, 0, y) に変換する。
        /// （入力の上下は、3D空間では前後＝Z軸になるため）
        /// </summary>
        public static Vector3 X0Y(this Vector2 v)
        {
            return new Vector3(v.x, 0f, v.y);
        }

        /// <summary>
        /// Vector3 の高さ（Y）を 0 にして、水平成分だけにする。
        /// </summary>
        public static Vector3 OnlyXZ(this Vector3 v)
        {
            return new Vector3(v.x, 0f, v.z);
        }
    }
}
