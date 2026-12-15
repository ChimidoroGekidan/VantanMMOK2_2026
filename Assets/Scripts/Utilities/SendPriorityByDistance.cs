using System;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// 自分のプレイヤーとの距離に応じて、このオブジェクトの「受信の頻度（送信優先度）」を変える。
    /// </summary>
    // 遠くの敵の情報は、たまに受け取るだけで十分。近いものほど頻繁に、遠いものほどまれに受け取ることで通信量を減らす。
    public class SendPriorityByDistance : ContextBehaviour<SceneContext>
    {
        public int CurrentPriority => _currentTier >= 0 ? _priorityTiers[_currentTier].Priority : -1; // 今の優先度（未設定なら -1）

        [SerializeField]
        private float _updateInterval = 2f; // 距離を測り直す間隔（秒）
        // 距離の段階（Tier）ごとの優先度。優先度 X ＝「X 回に1回だけ受け取る」。[Tiers] でインスペクターの表示を専用のもの（SendPriorityTiersDrawer）にする
        [SerializeField, Tiers]
        private Tier[] _priorityTiers =
        {
            new Tier { MaxDistance = 20.0f,                  Priority = 1 },
            new Tier { MaxDistance = 50.0f,                  Priority = 2 },
            new Tier { MaxDistance = 100.0f,                 Priority = 3 },
            new Tier { MaxDistance = float.PositiveInfinity, Priority = 4 },
        };

        private float _updateCooldown; // 次に測るまでの時間
        private int _currentTier = -1; // 今の段階（-1 は未設定）

        /// <summary>
        /// Render：毎フレーム呼ばれる。一定間隔で自分のプレイヤーとの距離を測り、段階が変わったら優先度を設定する。
        /// </summary>
        public override void Render()
        {
            if (HasStateAuthority)
            {
                // 送信優先度はプロキシのオブジェクトでだけ有効。オブジェクトがプロキシになったとき（例：敵の権限が移った後）に
                // すぐ優先度を設定し直せるよう、段階（Tier）をリセットしておく。
                _currentTier = -1;
                _updateCooldown = 0f;
                return;
            }

            // 測る間隔を待つ
            _updateCooldown -= Time.deltaTime;
            if (_updateCooldown > 0f)
                return;

            _updateCooldown = _updateInterval;

            if (Context.GameManager == null || Context.GameManager.LocalPlayer == null)
                return;

            // 自分のプレイヤーとの距離（2乗）から段階を決める
            var playerTransform =  Context.GameManager.LocalPlayer.transform;
            int targetTier = GetTier(Vector3.SqrMagnitude(playerTransform.position - transform.position));

            if (targetTier >= 0 && targetTier != _currentTier)
            {
                _currentTier = targetTier;
                // SetPriority：自分（LocalPlayer）がこのオブジェクトの変化を受け取る頻度を設定する Fusion の機能
                Object.SetPriority(Runner.LocalPlayer, _priorityTiers[targetTier].Priority);
            }
        }

        /// <summary>
        /// 有効になったとき：すぐに測るようにする。
        /// </summary>
        private void OnEnable()
        {
            _updateCooldown = 0f;
        }

        /// <summary>
        /// 距離（2乗）から、どの段階に入るかを返す。最後の段階は「それより遠いすべて」。
        /// </summary>
        private int GetTier(float playerSqrDistance)
        {
            int lastTier = _priorityTiers.Length - 1;

            for (int i = 0; i < lastTier; i++)
            {
                float maxSqrDistance = _priorityTiers[i].MaxDistance * _priorityTiers[i].MaxDistance;
                if (playerSqrDistance < maxSqrDistance)
                    return i;
            }

            return lastTier;
        }

        /// <summary>
        /// 1つの段階：この距離まで（MaxDistance）は、この優先度（Priority）。
        /// </summary>
        [Serializable]
        public sealed class Tier
        {
            public float MaxDistance;
            public int   Priority = 1;
        }

        /// <summary>
        /// [Tiers] 属性。この属性が付いた配列を、SendPriorityTiersDrawer が専用の見た目で表示する。
        /// </summary>
        public sealed class TiersAttribute : PropertyAttribute
        {
            public TiersAttribute() : base(true)
            {
            }
        }
    }
}
