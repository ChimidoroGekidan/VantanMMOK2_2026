using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// 拾うとプレイヤーの所持金（コイン）が増える、コインのアイテム。
    /// </summary>
    // Pickup を継承：出現アニメーション・拾う処理・同期は Pickup が担当し、ここでは「効果」だけを書く
    public class CoinPickup : Pickup
    {
        [SerializeField, Tooltip("Amount of currency to add to the player's inventory when this coin is collected")]
        private int _coins = 1; // 拾ったときに増えるコインの枚数

        /// <summary>
        /// 拾える条件：コインはいつでも拾える。
        /// </summary>
        protected override bool CanPickup(Player player)
        {
            return true;
        }

        /// <summary>
        /// 拾ったときの効果：コインを増やす。
        /// </summary>
        protected override void ApplyPickup(Player player)
        {
            player.AddCoins(_coins);
        }
    }
}
