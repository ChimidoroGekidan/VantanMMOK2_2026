using Fusion;
using UnityEasing;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// ゲームワールドで拾えるアイテムの基底クラス。
    /// </summary>
    // abstract：このクラスは直接使わず、CoinPickup や HealthPickup が継承して「拾ったときの効果」を書く。
    // IInteractable：プレイヤーが「調べる」ボタンで操作できるオブジェクトの約束事。
    public abstract class Pickup : NetworkBehaviour, IInteractable
    {
        // 非公開メンバー

        [SerializeField, Tooltip("Display name shown to players when interacting")]
        private string _name;                         // 画面に出す名前
        [SerializeField, Tooltip("Duration of the fly-in animation when the pickup spawns")]
        private float _flyInDuration = 0.2f;          // 出現時に落ちてくるアニメーションの時間
        [SerializeField, Tooltip("Height above ground where the pickup starts its fly-in animation")]
        private float _flyInHeight = 1.5f;            // 落ちてくる開始の高さ
        [SerializeField, Tooltip("Easing function used for the fly-in animation")]
        private Ease _flyInEase = Ease.OutSine;       // 動きの緩急（イージング）の種類
        [SerializeField, Tooltip("Sound effect played when the pickup is collected")]
        private AudioSetup _pickupSound;              // 拾ったときの音
        [SerializeField, Tooltip("Visual representation of the pickup that will be animated")]
        private Transform _pickupVisual;              // アイテムの見た目
        [SerializeField, Tooltip("Time in seconds before the pickup despawns. Set to 0 for infinite lifetime")]
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        private float _lifetime = 45f;                // 消えるまでの時間（0 なら消えない）

        // [Networked]：全員に同期される値
        [Networked]
        private NetworkBool _isActive { get; set; }   // まだ拾える状態か（NetworkBool＝同期用の bool）
        [Networked]
        private TickTimer _despawnTimer { get; set; } // 消えるまでのタイマー

        private Vector3 _flyInPosition;               // 落ちてくるアニメーションの開始位置
        private float _flyInTime;                     // アニメーションの経過時間

        // 公開メソッド

        /// <summary>
        /// Spawned：ネットワーク上に生成されたときに呼ばれる。
        /// </summary>
        public override void Spawned()
        {
            // 権限を持つ人が、拾える状態にして消えるまでのタイマーを始める
            if (HasStateAuthority)
            {
                _isActive = true;

                if (_lifetime > 0f)
                {
                    _despawnTimer = TickTimer.CreateFromSeconds(Runner, _lifetime);
                }
            }

            // 飛び出してくるアニメーションを初期化する
            _flyInPosition = transform.position + Vector3.up * _flyInHeight;
            _flyInTime = 0f;
        }

        /// <summary>
        /// FixedUpdateNetwork：ティックごとに呼ばれる。時間切れなら消去する。
        /// </summary>
        public override void FixedUpdateNetwork()
        {
            if (_despawnTimer.Expired(Runner))
            {
                Runner.Despawn(Object);
            }
        }

        /// <summary>
        /// Render：毎フレームの見た目の更新。表示/非表示と、落ちてくるアニメーションを処理する。
        /// </summary>
        public override void Render()
        {
            // 見た目をネットワークの状態に合わせる。
            if (_isActive != _pickupVisual.gameObject.activeSelf)
            {
                _pickupVisual.gameObject.SetActive(_isActive);
            }

            // アニメーションが終わっていれば何もしない
            if (_flyInTime > _flyInDuration)
                return;

            _flyInTime += Time.deltaTime;

            // 飛び出しアニメーションの位置を更新する
            if (_flyInTime > _flyInDuration)
            {
                // 終わった：本来の位置に置く
                _pickupVisual.position = transform.position;
            }
            else
            {
                // 途中：開始位置から本来の位置へ、イージングをかけて動かす
                float progress = _flyInTime / _flyInDuration;
                _pickupVisual.position = Vector3.Lerp(_flyInPosition, transform.position, _flyInEase.Get(progress));
            }
        }

        // IInteractable の実装

        // 「インターフェース名.メンバー名」と書くと、そのインターフェースとして扱うときだけ使えるメンバーになる（明示的実装）
        string IInteractable.Name      => _name;
        Vector3 IInteractable.Position => transform.position;

        /// <summary>
        /// このプレイヤーが今拾えるかどうか。
        /// </summary>
        bool IInteractable.CanInteract(Player player)
        {
            // まだネットワーク上に存在しなければ拾えない
            if (Object == null)
                return false;

            // 拾える状態で、しかも種類ごとの条件（CanPickup）を満たすか
            return _isActive && CanPickup(player);
        }

        /// <summary>
        /// プレイヤーが拾おうとしたときに呼ばれる。
        /// </summary>
        void IInteractable.Interact(Player player)
        {
            if (CanPickup(player) == false)
                return;

            // 権限を持つ人に「拾いたい」と伝える
            RPC_RequestCollect();

            // 反応を良くするため、エフェクトはすぐに再生する
            player.PlaySoundEffect(_pickupSound);

            // プロキシ（他人の画面）でも isActive を変更して、すぐにアイテムを無効にする
            _isActive = false;
        }

        // 派生クラス向けメソッド

        // abstract：派生クラスで必ず中身を書く必要があるメソッド
        protected abstract bool CanPickup(Player player);   // 拾える条件
        protected abstract void ApplyPickup(Player player); // 拾ったときの効果

        // 非公開メソッド

        /// <summary>
        /// 拾う要求を受け付ける RPC。誰からでも送れて、アイテムの権限者だけが受け取る。
        /// 先に届いた1人だけが拾えるようにする（早い者勝ち）。
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_RequestCollect(RpcInfo info = default)
        {
            // すでに誰かが拾っていれば無視する
            if (_isActive == false)
                return;

            _isActive = false;

            // エフェクトと RPC が確実に完了するよう、オブジェクトを少しの間残しておく
            _despawnTimer = TickTimer.CreateFromSeconds(Runner, 1.5f);

            // 拾ったプレイヤーにだけ、取得の確認を送る
            RPC_PickupCollected(info.Source);
        }

        /// <summary>
        /// 拾ったプレイヤーに効果を与える RPC。[RpcTarget] の相手にだけ届く。
        /// </summary>
        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_PickupCollected([RpcTarget] PlayerRef playerRef)
        {
            // そのプレイヤーのオブジェクトから Player コンポーネントを取得する
            var playerObject = Runner.GetPlayerObject(playerRef);
            var player = playerObject != null ? playerObject.GetComponent<Player>() : null;

            // 効果を与える（コインを増やす、HPを回復する など）
            if (player != null)
            {
                ApplyPickup(player);
            }
        }
    }
}
