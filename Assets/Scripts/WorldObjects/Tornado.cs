using UnityEngine;
using Fusion;

namespace FusionCasualMMO
{
    /// <summary>
    /// プレイヤーの近くに出現して動き回り、有効な間は範囲内のすべてのオブジェクトにダメージを与える竜巻。
    /// 竜巻のメインの処理は Fusion のサーバープラグインのソリューション側に実装されている。詳しくは Fusion Casual MMO の公式ドキュメントの「Server Plugin」の項目を参照。
    /// 竜巻のプロパティはプレハブに設定し、プラグイン用にベイク（書き出し）される。
    /// このスクリプトは竜巻の見た目のエフェクトを更新するだけ。
    /// </summary>
    public class Tornado : NetworkBehaviour
    {
        // 公開メンバー

        // 以下の設定値は、サーバープラグインに書き出されて使われる
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        public float MoveSpeed = 5.0f; // 移動の速さ
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        public float ActivationTime = 20.0f; // 出現するまでの時間
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        public float Duration = 10.0f; // 暴れている時間
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        public float Cooldown = 30.0f; // 次に出現するまでの時間
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        public int DamageMin = 2; // 最小ダメージ
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        public int DamageMax = 20; // 最大ダメージ
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        public float RadiusMin = 1.0f; // 最小の範囲
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        public float RadiusMax = 5.0f; // 最大の範囲
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        public float TickPeriod = 1.0f; // ダメージを与える間隔（秒）

        public ParticleSystem Effect; // 竜巻のエフェクト

        // [Networked]：サーバープラグインが書き込み、全員に同期される値
        [Networked]
        public PlayerRef Target { get; private set; } // 追いかけるプレイヤー
        [Networked]
        public bool IsActive { get; private set; } // 暴れているか

        // 非公開メンバー

        private bool _isSpawned; // ネットワーク上に生成済みか
        private bool _localIsActive; // 自分の画面でエフェクトを出しているか

        // NetworkBehaviour の処理

        /// <summary>
        /// Spawned：生成されたとき、今の状態に合わせてエフェクトを出す/止める。
        /// </summary>
        public override void Spawned()
        {
            _isSpawned = true;

            RefreshLocalState(IsActive, true);
        }

        /// <summary>
        /// Despawned：削除されるとき。
        /// </summary>
        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            _isSpawned = false;
        }

        /// <summary>
        /// Render：毎フレーム、状態が変わっていればエフェクトを切り替える。
        /// </summary>
        public override void Render()
        {
            RefreshLocalState(IsActive, false);
        }

        // MonoBehaviour の処理

        /// <summary>
        /// 有効になったとき（関心範囲に入り直したときなど）：エフェクトの状態を合わせ直す。
        /// </summary>
        private void OnEnable()
        {
            RefreshLocalState(_isSpawned && IsActive, true);
        }

        // 非公開メソッド

        /// <summary>
        /// エフェクトを出す/止める。forceRefresh が true なら、状態が同じでも必ず反映する。
        /// </summary>
        private void RefreshLocalState(bool isActive, bool forceRefresh)
        {
            if (forceRefresh == false && _localIsActive == isActive)
                return;

            _localIsActive = isActive;

            if (_localIsActive == true)
            {
                Effect.Play(true);
            }
            else
            {
                Effect.Stop(true);
            }
        }
    }
}
