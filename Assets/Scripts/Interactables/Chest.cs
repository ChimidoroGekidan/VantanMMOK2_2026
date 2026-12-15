using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// ネットワーク同期される宝箱。開けると抽選テーブルからアイテムを生成する。
    /// アイテムは宝箱の周りに並べて生成され、一定時間が経つと消える。
    /// </summary>
    // IInteractable：プレイヤーが「調べる」ボタンで操作できる。
    // IPluginBakedDataProvider：サーバープラグインに、宝箱の位置などのデータを事前に書き出す（ベイクする）ためのインターフェース。
    public class Chest : NetworkBehaviour, IInteractable, IPluginBakedDataProvider<Chest.PluginData>
    {
        // 公開メンバー

        // 開いている間はタイマーが動いているので、それで「開いているか」を判断する
        public bool IsOpen => _openCooldown.IsRunning;

        // 非公開メンバー

        [SerializeField, Tooltip("Display name shown to players when interacting")]
        private string _name = "宝箱";
        [SerializeField, PluginCodeExportSettings(PluginExportOptions.Export), Tooltip("Tables that determine which items spawn when the chest is opened")]
        private RollTable[] _rollTables;      // 中身の抽選テーブル（1つにつき1個アイテムが出る）
        [SerializeField, PluginCodeExportSettings(PluginExportOptions.Export), Tooltip("Time in seconds before the chest automatically closes")]
        private float _closeAfterTime = 40f;  // 自動で閉じるまでの時間（秒）
        [SerializeField]
        private Animator _animator;
        [SerializeField, Tooltip("Audio component for playing chest sounds")]
        private AudioEffect _audioEffect;
        [SerializeField]
        private AudioSetup _openSound;
        [SerializeField]
        private AudioSetup _closeSound;
        [SerializeField]
        private ParticleSystem _openParticle; // 開いたときのキラキラ

        // [Networked]：開いてから閉じるまでのタイマー（全員に同期される）
        [Networked]
        private TickTimer _openCooldown { get; set;}

        // 自分の画面で「開いている」と表示しているか（変化を検出するため）
        private bool _isOpenLocal;

        // NetworkBehaviour の処理

        /// <summary>
        /// Spawned：ネットワーク上に生成されたときに呼ばれる。今の開閉状態を見た目に反映する。
        /// </summary>
        public override void Spawned()
        {
            // InterestVisibility は、宝箱がプレイヤーの関心範囲から出ると非アクティブにする。Animator は標準では
            // 非アクティブになると初期状態（閉じた状態）に戻るため、見た目が _isOpenLocal とずれてしまう。それを防ぐ。
            _animator.keepAnimatorStateOnDisable = true;

            // 開いている状態を見た目に反映する
            _animator.SetBool(AnimatorId.IsOpen, IsOpen);
            _isOpenLocal = IsOpen;
        }

        /// <summary>
        /// FixedUpdateNetwork：ティックごとに呼ばれる。時間が来たら宝箱を閉じる。
        /// </summary>
        public override void FixedUpdateNetwork()
        {
            // タイマーが時間切れになったら、タイマーを止めて「閉じた」状態にする
            if (_openCooldown.IsRunning && _openCooldown.Expired(Runner))
            {
                _openCooldown = default;
            }
        }

        /// <summary>
        /// Render：毎フレームの見た目の更新。開閉が変わったときだけアニメーション・音・エフェクトを出す。
        /// </summary>
        public override void Render()
        {
            // 変化がなければ何もしない
            if (_isOpenLocal == IsOpen)
                return;

            _isOpenLocal = IsOpen;

            // 開く/閉じるアニメーションを再生する
            _animator.SetBool(AnimatorId.IsOpen, IsOpen);

            // 開くなら開く音、閉じるなら閉じる音
            var sound = IsOpen ? _openSound : _closeSound;
            _audioEffect.Play(sound, EForceBehaviour.ForceAny);

            // 開いたときだけエフェクトを出す
            if (IsOpen && _openParticle != null)
            {
                _openParticle.Play();
            }
        }

        // IInteractable の実装

        string IInteractable.Name      => _name;
        Vector3 IInteractable.Position => transform.position + Vector3.up; // 名前の表示位置（宝箱の少し上）

        /// <summary>
        /// 閉じているときだけ開けられる。
        /// </summary>
        bool IInteractable.CanInteract(Player player)
        {
            return IsOpen == false;
        }

        /// <summary>
        /// プレイヤーが宝箱を開けようとしたときに呼ばれる。権限者に「開けて」と頼む。
        /// </summary>
        void IInteractable.Interact(Player player)
        {
            RPC_Open();
        }

        // IPluginBakedDataProvider<PluginData> の実装

        /// <summary>
        /// サーバープラグイン用に、宝箱の位置と回転を書き出す。
        /// </summary>
        PluginData IPluginBakedDataProvider<PluginData>.Bake(in PluginBakedDataContext context)
        {
            PluginData pluginData = new PluginData();
            transform.GetPositionAndRotation(out pluginData.Position, out pluginData.Rotation);
            return pluginData;
        }

        // 非公開メソッド

        /// <summary>
        /// 宝箱を開ける RPC。誰からでも送れて、宝箱の権限者だけが受け取る。
        /// ForwardToPlugin：サーバープラグインがある場合はそちらにも転送する。
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority, InvokeLocalMode = RpcInvokeLocalMode.ForwardToPlugin)]
        private void RPC_Open(RpcInfo info = default)
        {
            // すでに開いていれば何もしない（同時に開けようとした人がいても1回だけ）
            if (IsOpen)
                return;

            // 閉じるまでのタイマーを開始する（これで IsOpen が true になる）
            _openCooldown = TickTimer.CreateFromSeconds(Runner, _closeAfterTime);

            // 宝箱の前方にアイテムを生成する
            var forwardPosition = transform.position + transform.forward * 1.5f;

            for (int i = 0; i < _rollTables.Length; i++)
            {
                // 抽選して、出すアイテムを決める（はずれなら飛ばす）
                var rollItem = _rollTables[i].Roll();
                if (rollItem == null)
                    continue;

                // アイテムの位置を、宝箱の左右に交互に振り分ける
                float sideMultiplier = i % 2 == 0 ? i * 0.5f : -i * 0.5f;
                var randomOffset = Random.insideUnitCircle.X0Y() * 0.25f + transform.right * sideMultiplier;

                // アイテムをネットワーク上に生成する（全員の画面に出る）
                Runner.Spawn(rollItem, forwardPosition + randomOffset, transform.rotation);
            }
        }

        // データ構造

        /// <summary>
        /// サーバープラグインに渡す宝箱のデータ（位置と回転）。
        /// </summary>
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        public sealed class PluginData
        {
            [PluginCodeExportSettings(PluginExportOptions.Export)]
            public Vector3 Position;
            [PluginCodeExportSettings(PluginExportOptions.Export)]
            public Quaternion Rotation;
        }
    }
}
