using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// オブジェクトを回転させるシンプルなコンポーネント。コインに使われている。
    /// </summary>
    public class RotateObject : MonoBehaviour
    {
        public float Speed = 90f; // 1秒あたりの回転角度
        public bool RandomizeStart = true; // 最初の向きをランダムにするか（たくさん並んだときにそろわないように）

        /// <summary>
        /// Awake：設定に従って、最初の向きをランダムにする。
        /// </summary>
        private void Awake()
        {
            if (RandomizeStart)
            {
                transform.Rotate(0f, Random.Range(0f, 360f), 0f);
            }
        }

        /// <summary>
        /// 毎フレーム：Y軸（縦軸）まわりに回転させる。Time.deltaTime をかけて、フレームレートに関係なく同じ速さにする。
        /// </summary>
        private void Update()
        {
            transform.Rotate(0f, Speed * Time.deltaTime, 0f);
        }
    }
}
