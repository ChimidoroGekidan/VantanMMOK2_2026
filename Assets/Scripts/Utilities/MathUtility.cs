using System.Runtime.CompilerServices;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// 計算の便利メソッド集。
    /// </summary>
    public static class MathUtility
    {
        /// <summary>
        /// value を、範囲 inMin〜inMax から範囲 outMin〜outMax に置き換える（範囲外は端の値）。例：Map(0,10, 0,100, 5) → 50
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Map(float inMin, float inMax, float outMin, float outMax, float value)
        {
            if (value <= inMin)
                return outMin;

            if (value >= inMax)
                return outMax;

            // （入力の範囲での割合 0〜1）×（出力の範囲の幅）＋ 出力の最小値
            return (outMax - outMin) * ((value - inMin) / (inMax - inMin)) + outMin;
        }

        /// <summary>
        /// Vector2 で範囲を渡せる版。
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Map(Vector2 inRange, Vector2 outRange, float value)
        {
            return Map(inRange.x, inRange.y, outRange.x, outRange.y, value);
        }
    }
}
