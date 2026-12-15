using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// ゲームワールド内のインタラクト可能なオブジェクト用のインターフェース。NPC、アイテム、環境のオブジェクトなど、
    /// プレイヤーが操作（インタラクト）できるオブジェクトが満たすべき約束事を定義する。
    /// </summary>
    // interface：「このメソッドやプロパティを必ず持つ」という約束だけを書いたもの。
    // 宝箱・アイテム・ポータルなど、種類の違うオブジェクトを「調べられるもの」として同じように扱える。
    public interface IInteractable
    {
        /// <summary>
        /// インタラクト対象の表示名。
        /// </summary>
        public string    Name      { get; }

        /// <summary>
        /// インタラクト対象のワールド座標。
        /// </summary>
        public Vector3   Position  { get; }

        /// <summary>
        /// プレイヤーがこのオブジェクトとインタラクトできるかどうかを判定する。
        /// </summary>
        /// <param name="player">インタラクトしようとしているプレイヤー</param>
        /// <returns>インタラクトできるなら true、できなければ false</returns>
        // => true：書かなかったときの標準の動き（いつでも操作できる）。必要なクラスだけ上書きする
        public bool CanInteract(Player player) => true;

        /// <summary>
        /// プレイヤーとこのオブジェクトとのインタラクトを処理する。
        /// </summary>
        /// <param name="player">オブジェクトとインタラクトしているプレイヤー</param>
        public void Interact(Player player);
    }
}
