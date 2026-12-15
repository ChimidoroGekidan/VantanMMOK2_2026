using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// ゲーム内のすべてのセンサーの基底クラス。センサーは、持ち主（Agent）にとっての特定の状況を
    /// 設定した間隔で検出・処理するコンポーネント。
    /// </summary>
    // 補足：センサー自体は同期しない MonoBehaviour。Agent.ProcessSensors から（FixedUpdateNetwork の中で）呼ばれ、
    // 調べた結果を Agent の [Networked] な値（AreaId や Blackboard）に書き込むことで同期される。
    public abstract class Sensor : MonoBehaviour
    {
        // 公開メンバー

        public Agent Owner { get; set; } // このセンサーの持ち主（Agent.Spawned で設定される）

        // 非公開メンバー

        [SerializeField, Tooltip("How long it takes for this sensor to be processed again. 0 means sensor will be processed each tick.")]
        private float _updateTime = 0f;  // 処理する間隔（秒）。0 なら毎ティック

        private float _updateCooldown;   // 次に処理するまでの残り時間

        // 公開メソッド

        /// <summary>
        /// クールダウンが経過していればセンサーを処理する。ネットワーク更新中に Agent から呼ばれる。
        /// </summary>
        public void Process(NetworkRunner runner)
        {
            // 1ティック分の時間（DeltaTime）だけ残り時間を減らす
            _updateCooldown -= runner.DeltaTime;

            // 時間が来たら処理する
            if (_updateCooldown <= 0f)
            {
                // OnProcess の中で SetCooldown が手動で呼ばれる場合に備えて、呼び出し前にクールダウンを設定しておく。
                _updateCooldown = _updateTime;
                OnProcess(runner);
            }
        }

        /// <summary>
        /// センサーのクールダウンを手動で設定する。処理の頻度を一時的に変えたいときに便利。
        /// </summary>
        /// <param name="cooldown">次に処理するまでの秒数</param>
        public void SetCooldown(float cooldown)
        {
            _updateCooldown = cooldown;
        }

        // 派生クラス向けメソッド

        /// <summary>
        /// センサーのクールダウンが経過したときに呼ばれる。センサーごとの処理は派生クラスで実装する。
        /// </summary>
        protected abstract void OnProcess(NetworkRunner runner);
    }

    /// <summary>
    /// 敵（Enemy）エージェント専用のセンサーの基底クラス。
    /// </summary>
    public abstract class EnemySensor : Sensor
    {
        // new：基底クラスの Owner を隠して、Enemy 型として返す Owner を用意する。
        // as Enemy：Enemy に変換する（変換できなければ null）
        public new Enemy Owner => base.Owner as Enemy;
    }

    /// <summary>
    /// プレイヤー（Player）エージェント専用のセンサーの基底クラス。
    /// </summary>
    public abstract class PlayerSensor : Sensor
    {
        // 持ち主を Player 型として返す（EnemySensor と同じ考え方）
        public new Player Owner => base.Owner as Player;
    }
}
