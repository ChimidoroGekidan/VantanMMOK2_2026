using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace FusionCasualMMO
{
    /// <summary>
    /// 地面からの距離に応じて、デカールプロジェクターの大きさを制御する。
    /// 地面に近づくほどデカールが小さくなり、動きのある見た目になる。
    /// ローカルプレイヤーの足元の円に使われている
    /// </summary>
    public class GroundDistanceDecalControl : MonoBehaviour
    {
        [SerializeField]
        private LayerMask _groundCheckMask; // 地面のレイヤー
        [SerializeField]
        private Vector2 _distanceRange = new(1f, 2f); // 距離の範囲（近い, 遠い）
        [SerializeField]
        private Vector2 _sizeRangeMultiplier = new(1f, 0.5f); // それぞれの距離での大きさの倍率

        private DecalProjector _projector; // デカール（地面に貼り付けて表示する画像）
        private Vector3 _startSize; // 元の大きさ

        /// <summary>
        /// Awake：デカールと元の大きさを取得しておく。
        /// </summary>
        private void Awake()
        {
            _projector = GetComponent<DecalProjector>();
            _startSize = _projector.size;
        }

        /// <summary>
        /// 毎フレーム：地面までの距離を測って、デカールの大きさを変える。
        /// </summary>
        private void Update()
        {
            // 下向き（forward）にレイを飛ばして、地面までの距離を測る。当たらなければとても遠い扱い
            float distance = float.MaxValue;
            if (Physics.Raycast(transform.position, transform.forward, out var hitInfo, _distanceRange.y, _groundCheckMask))
            {
                distance = hitInfo.distance;
            }

            // 距離に応じて、線形にデカールの大きさを変える
            _projector.size = _startSize * MathUtility.Map(_distanceRange, _sizeRangeMultiplier, distance);
        }
    }
}
