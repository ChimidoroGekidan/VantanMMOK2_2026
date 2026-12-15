using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// ゲーム全体で使う Animator のパラメーターIDを一か所にまとめたもの。
    /// 実行時の処理を軽くするため、これらのIDは StringToHash であらかじめ計算しておく。
    /// </summary>
    public static class AnimatorId
    {
        // static readonly：プログラム全体で1つだけの、書き換えられない値
        public static readonly int Speed        = Animator.StringToHash("Speed"); // 移動の速さ
        public static readonly int Grounded     = Animator.StringToHash("Grounded"); // 地面にいるか
        public static readonly int MeleeAttack  = Animator.StringToHash("MeleeAttack"); // 近接攻撃
        public static readonly int RangedAttack = Animator.StringToHash("RangedAttack"); // 遠距離攻撃
        public static readonly int AttackId     = Animator.StringToHash("AttackId"); // 攻撃モーションの番号
        public static readonly int Dash         = Animator.StringToHash("Dash"); // ダッシュ
        public static readonly int Hit          = Animator.StringToHash("Hit"); // 被弾
        public static readonly int IsOpen       = Animator.StringToHash("IsOpen"); // 宝箱が開いているか
        public static readonly int Respawn      = Animator.StringToHash("Respawn"); // 出現・復活
    }
}
