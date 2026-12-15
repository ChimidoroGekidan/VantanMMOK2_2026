using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// プレイヤーの周囲にあるインタラクト可能なオブジェクトを検出し、優先度を付ける。
    /// 距離とプレイヤーの視線の向きに重みを付けたスコアで、
    /// 一番ふさわしいインタラクト対象を決める。
    /// </summary>
    public class InteractionSensor : PlayerSensor
    {
        // 非公開メンバー

        [SerializeField, Tooltip("Maximum distance to check for interactable objects")]
        private float _maxRadius = 3f;           // 調べる範囲の半径
        [SerializeField, Tooltip("Weight multiplier for the player's look direction when scoring interactables")]
        private float _directionWeight = 3f;     // 「向いている方向」をどれだけ重視するか
        [SerializeField, Tooltip("Layer mask to filter which objects can be interacted with")]
        private LayerMask _interactionLayer;     // 調べる対象のレイヤー

        // 見つかったコライダーを入れる配列（毎回 new しないように使い回す。最大8個）
        private Collider[] _colliders = new Collider[8];

        // Sensor の処理

        /// <summary>
        /// 近くの「調べられるもの」の中から一番ふさわしいものを選び、プレイヤーの Desires.Interactable に入れる。
        /// </summary>
        protected override void OnProcess(NetworkRunner runner)
        {
            // ワールド空間でのプレイヤーの視線の向きを取得する
            var lookDirection = Quaternion.Euler(0f, Owner.Input.CurrentInput.LookRotation.y, 0f) * Vector3.forward;

            // インタラクト半径の中にあるコライダーをすべて探す
            int hitCount = runner.GetPhysicsScene().OverlapSphere(Owner.KCC.Position, _maxRadius, _colliders, _interactionLayer, QueryTriggerInteraction.UseGlobal);

            IInteractable bestInteractable = null;
            float bestValue = float.MinValue;

            // 各インタラクト対象を、距離と視線の向きでスコア付けする
            for (int i = 0; i < hitCount; i++)
            {
                // 調べられるもの（IInteractable）でない、または今は使えないものは飛ばす
                var interactable = _colliders[i].GetComponent<IInteractable>();
                if (interactable == null || interactable.CanInteract(Owner) == false)
                    continue;

                // 対象への方向と距離
                var dirToInteractable = _colliders[i].transform.position - Owner.KCC.Position;
                float distance = dirToInteractable.magnitude;

                dirToInteractable /= distance; // 正規化する

                // 距離と、視線の向きとの一致度からスコアを計算する
                // 近いほど高得点、さらに向いている方向にあるほど高得点
                // （Dot＝内積。同じ向きなら 1、真横なら 0、反対なら -1）
                float value = _maxRadius - distance;
                value += Vector3.Dot(dirToInteractable, lookDirection) * _directionWeight;

                // 表示がちらつかないよう、現在のインタラクト対象には少しボーナスを与える
                if (interactable == Owner.Desires.Interactable)
                {
                    value += 0.1f;
                }

                // これまでで一番高得点なら記録する
                if (value > bestValue)
                {
                    bestInteractable = interactable;
                    bestValue = value;
                }
            }

            // プレイヤーがインタラクトしたい対象を更新する
            Owner.Desires.Interactable = bestInteractable;
        }
    }
}
