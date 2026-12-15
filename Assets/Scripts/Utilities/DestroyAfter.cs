using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// 指定した時間が経つと GameObject を破棄する、シンプルなコンポーネント。
    /// </summary>
    public class DestroyAfter : MonoBehaviour
    {
        public float DestroyTime = 2f; // 破棄するまでの秒数

        /// <summary>
        /// 毎フレーム残り時間を減らし、0 になったら自分を破棄する（エフェクトの後片付けなどに使う）。
        /// </summary>
        private void Update()
        {
            DestroyTime -= Time.deltaTime;

            if (DestroyTime <= 0f)
            {
                Destroy(gameObject);
            }
        }
    }
}
