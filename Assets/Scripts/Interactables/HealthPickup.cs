using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// 拾うとプレイヤーのHPが回復する、回復アイテム。
    /// </summary>
    // Pickup を継承：出現アニメーション・拾う処理・同期は Pickup が担当し、ここでは「効果」だけを書く
    public class HealthPickup : Pickup
    {
        [SerializeField, Tooltip("Amount of health to restore when collected")]
        private int _heal = 20; // 回復する量

        /// <summary>
        /// 拾える条件：いつでも拾える。
        /// </summary>
        protected override bool CanPickup(Player player)
        {
            return true;
        }

        /// <summary>
        /// 拾ったときの効果：HPを回復する。
        /// （この RPC は拾ったプレイヤー本人にだけ届くので、本人が自分の [Networked] な HP を書き換えられる）
        /// </summary>
        protected override void ApplyPickup(Player player)
        {
            player.Health.Heal(_heal);
        }
    }
}
