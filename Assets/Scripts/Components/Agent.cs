using Fusion;
using Fusion.Addons.FSM;
using Fusion.Addons.SimpleKCC;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// ゲーム内のすべてのエージェント（プレイヤーと敵）の基底クラス。
    /// HP、移動、ステート管理、センサー、効果音など、共通の機能をまとめて提供する。
    /// </summary>
    // abstract：このクラス自体は直接使わず、Player や Enemy が継承して使う。
    // ContextBehaviour<SceneContext>：NetworkBehaviour に「Context（シーン共通の管理クラスへの参照）」を足した基底クラス。
    public abstract class Agent : ContextBehaviour<SceneContext>
    {
        public bool IsNetworkSpawned { get; private set; }
        // 公開メンバー
        // 他のスクリプトから各コンポーネントを読み取れるようにするためのプロパティ
        public SimpleKCC               KCC                     => _kcc;                    // 移動・当たり判定（キャラクターコントローラー）
        public Health                  Health                  => _health;                 // 体力
        public Animator                Animator                => _animator;               // アニメーション
        public StateMachineController  StateMachineController  => _stateMachineController; // ステートマシン（FSMアドオン）の管理役
        public SendPriorityByDistance  SendPriorityByDistance  => _sendPriorityByDistance; // 距離による送信優先度の調整

        // レベル。プレイヤーと敵で決め方が違うので、派生クラスで中身を書く（abstract）
        public abstract int            Level                   { get; }

        // [Networked]：今いるエリアの番号を全員に同期する。-1 は「どのエリアにもいない」
        [Networked]
        public int                     AreaId                  { get; set;} = -1;
        // エリア番号から、エリア管理クラスを通じて Area 本体を取り出す
        public Area                    Area                    => Context.AreaManager.GetArea(AreaId);

        // 非公開メンバー

        // インスペクターで設定するコンポーネント
        [Header("Components")]
        [SerializeField]
        private SimpleKCC _kcc;
        [SerializeField]
        private Health _health;
        [SerializeField]
        private Animator _animator;
        [SerializeField]
        private StateMachineController _stateMachineController;
        [SerializeField]
        private SendPriorityByDistance _sendPriorityByDistance;

        // 周囲の敵やプレイヤーを感知するセンサーの一覧
        [Header("Sensors")]
        [SerializeField]
        private Sensor[] _sensors;

        // 声（セリフ）用と効果音用の音声再生コンポーネント
        [Header("Audio")]
        [SerializeField]
        private AudioEffect[] _speechAudioEffects;
        [SerializeField]
        private AudioEffect[] _sfxAudioEffects;

        // 公開メソッド

        /// <summary>
        /// 声（セリフ）を再生する。
        /// forceBehaviour：すでに再生中のときに上書きするかどうかのルール。
        /// </summary>
        public void PlaySpeech(AudioSetup speechSetup, EForceBehaviour forceBehaviour = EForceBehaviour.ForceAny)
        {
            _speechAudioEffects.PlaySound(speechSetup, forceBehaviour);
        }

        /// <summary>
        /// 効果音を再生する。
        /// </summary>
        public void PlaySoundEffect(AudioSetup effectSetup, EForceBehaviour forceBehaviour = EForceBehaviour.ForceSameSetup)
        {
            _sfxAudioEffects.PlaySound(effectSetup, forceBehaviour);
        }

        // NetworkBehaviour の処理

        /// <summary>
        /// Spawned：ネットワーク上に生成されたときに呼ばれる（Start のネットワーク版）。
        /// </summary>
        public override void Spawned()
        {
            IsNetworkSpawned = true;
            // すべてのセンサーに「持ち主は自分」と教えておく
            for (int i = 0; i < _sensors.Length; i++)
            {
                _sensors[i].Owner = this;
            }
        }

        /// <summary>
        /// FixedUpdateNetwork：ネットワークの1ティック（一定間隔）ごとに呼ばれる処理（FixedUpdate のネットワーク版）。
        /// ゲームの状態を変える処理はここに書く。
        /// </summary>
        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            IsNetworkSpawned = false;
        }

        public override void FixedUpdateNetwork()
        {
            // 地形の下に落ちてしまった（Y座標が -20 より下）なら、大ダメージを与えて倒す
            if (KCC.Position.y < -20 && Health.IsAlive)
            {
                Debug.LogWarning($"{gameObject.name}'s Y position is below -20 threshold, let's kill it", gameObject);
                Health.TakeHit(2000, default);
            }
        }

        // 派生クラス向けメソッド

        /// <summary>
        /// すべてのセンサーを処理して、周囲の情報を更新する。
        /// protected：このクラスを継承したクラス（Player や Enemy）からだけ呼べる。
        /// </summary>
        protected void ProcessSensors()
        {
            for (int i = 0; i < _sensors.Length; i++)
            {
                var sensor = _sensors[i];

                // 無効になっているセンサーは飛ばす
                if (sensor.enabled == false)
                    continue;

                // センサーに周囲を調べさせる
                sensor.Process(Runner);
            }
        }
    }
}
