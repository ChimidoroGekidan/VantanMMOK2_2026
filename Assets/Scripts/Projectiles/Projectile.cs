using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// 弾（発射物）の見た目部分。ネットワークのデータは ProjectileHandler が持っていて、弾はそちらから制御される。
    /// </summary>
    // 補足：弾を1発ずつネットワークオブジェクトにすると通信が重くなるので、
    // 弾は普通の GameObject にして、「いつ・どこから・どの向きに撃ったか」だけを同期している。
    public class Projectile : MonoBehaviour
    {
        // 公開メンバー

        public float Radius = 0.2f;          // 当たり判定の半径
        public float Gravity = 14f;          // 重力（弾が放物線を描く）
        public LayerMask HitMask;            // 当たる対象のレイヤー
        public float Lifetime = 4f;          // 何にも当たらなかったときに消えるまでの時間
        public float LifetimeAfterHit = 2f;  // 当たってから消えるまでの時間（エフェクトを見せるため）

        // 非公開メンバー

        [SerializeField]
        private GameObject _hitEffect;       // 当たったときのエフェクト
        [SerializeField]
        private GameObject _visualsRoot;     // 弾本体の見た目

        private bool _hitEffectVisible;      // すでにエフェクトを出したか

        // 公開メソッド

        /// <summary>
        /// 当たったときの見た目に切り替える：弾本体を消して、エフェクトを出す。
        /// </summary>
        public void ShowHitEffect()
        {
            // 二重に出さない
            if (_hitEffectVisible == true)
                return;

            if (_hitEffect != null)
            {
                _hitEffect.SetActive(true);
            }

            if (_visualsRoot != null)
            {
                _visualsRoot.SetActive(false);
            }

            _hitEffectVisible = true;
        }

        // MonoBehaviour の処理

        /// <summary>
        /// Awake：最初はエフェクトを隠しておく。
        /// </summary>
        protected void Awake()
        {
            if (_hitEffect != null)
            {
                _hitEffect.SetActive(false);
            }
        }
    }
}
