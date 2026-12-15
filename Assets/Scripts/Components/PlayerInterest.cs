using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// ネットワーク通信を最適化するため、プレイヤーの関心範囲（Area of Interest）を管理する。プレイヤーの移動や向きに合わせて範囲を更新し、
    /// 近くにあるものだけが効率よく同期されるようにする。
    /// </summary>
    // DefaultExecutionOrder(1000)：他のスクリプトより後に実行させる（プレイヤーの移動が終わってから範囲を更新するため）
    [DefaultExecutionOrder(1000)]
    public class PlayerInterest : NetworkBehaviour
    {
        // 非公開メンバー

        // インスペクターで調整できる設定値（Tooltip はマウスを乗せたときの説明文）
        [SerializeField, Tooltip("Radius of the area of interest around the player")]
        private float _interestRadius = 60f;        // 関心範囲の半径
        [SerializeField, Tooltip("Distance forward from player position where the interest area is centered")]
        private float _interestCenterOffset = 20f;  // 範囲の中心をプレイヤーの前方にずらす距離
        [SerializeField, Tooltip("Minimum distance the player must move to trigger an area update")]
        private float _minMoveDelta = 2f;           // この距離以上動いたら範囲を更新する
        [SerializeField, Tooltip("Minimum angle the player must rotate to trigger an area update")]
        private float _minRotationDelta = 10f;      // この角度以上向きを変えたら範囲を更新する

        private Player _player;

        // 最後に範囲を更新したときの情報
        private Vector3 _lastInterestPosition;    // 範囲の中心
        private Vector3 _lastInterestKCCPosition; // そのときのプレイヤーの位置
        private float _lastInterestAngle;         // そのときの視点の左右角度

        // NetworkBehaviour の処理

        /// <summary>
        /// Spawned：ネットワーク上に生成されたときに呼ばれる。最初の関心範囲を設定する。
        /// </summary>
        public override void Spawned()
        {
            _player = GetComponent<Player>();
            UpdateAreaOfInterest();
        }

        /// <summary>
        /// FixedUpdateNetwork：ティックごとに呼ばれる。必要なときだけ関心範囲を更新する。
        /// </summary>
        public override void FixedUpdateNetwork()
        {
            // 一定以上移動したか回転したときだけ、関心範囲を更新する
            // （SqrMagnitude は距離の2乗。平方根の計算を省くため、比べる側も2乗にしている）
            if (Vector3.SqrMagnitude(_player.KCC.Position - _lastInterestKCCPosition) > _minMoveDelta * _minMoveDelta
                || Mathf.Abs(Mathf.DeltaAngle(_player.Input.CurrentInput.LookRotation.y, _lastInterestAngle)) > _minRotationDelta)
            {
                UpdateAreaOfInterest();
            }
        }

        // 非公開メソッド

        /// <summary>
        /// 現在の位置と向きを元に、プレイヤーの関心範囲を更新する。
        /// 視線の方向を考慮して、範囲の中心はプレイヤーの少し前方に置く。
        /// </summary>
        private void UpdateAreaOfInterest()
        {
            // 今の向き・位置を記録し、そこから前方に _interestCenterOffset だけ進んだ点を中心にする
            _lastInterestAngle = _player.Input.CurrentInput.LookRotation.y;
            _lastInterestKCCPosition = _player.KCC.Position;
            _lastInterestPosition = _lastInterestKCCPosition + Quaternion.Euler(0f, _lastInterestAngle, 0f) * Vector3.forward * _interestCenterOffset;

            // Fusion に関心範囲を登録し直す：前の範囲を消してから、新しい球の範囲を追加する。
            // この範囲内にあるネットワークオブジェクトだけが、このプレイヤーに同期される。
            Runner.ClearPlayerAreaOfInterest(Object.StateAuthority);
            Runner.AddPlayerAreaOfInterest(Object.StateAuthority, _lastInterestPosition, _interestRadius);
        }

        // デバッグ用

        /// <summary>
        /// シーンビューでこのオブジェクトを選択したときに、関心範囲を表示する。
        /// </summary>
        private void OnDrawGizmosSelected()
        {
            // 自分が操作しているプレイヤーでなければ表示しない
            if (HasStateAuthority == false)
                return;

            // エディター上で関心範囲を可視化する
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(_lastInterestPosition, _interestRadius);
            Gizmos.color = Color.white;
        }
    }
}
