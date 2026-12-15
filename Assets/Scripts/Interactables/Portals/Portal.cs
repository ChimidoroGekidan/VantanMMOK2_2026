using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// ゲーム内のすべてのポータル（インタラクト可能なオブジェクト）の抽象基底クラス。
    /// 見た目と音のエフェクトを伴う、ネットワーク同期されたテレポートを処理する。
    /// </summary>
    // abstract：LocalPortal（同じシーン内）と RemotePortal（別シーン・別セッション）が継承して使う。
    public abstract class Portal : NetworkBehaviour, IInteractable
    {
        // 非公開メンバー

        [SerializeField, Tooltip("The transform representing the exit point of the portal")]
        private Transform _exitTransform;          // 出口の位置と向き
        [SerializeField, Tooltip("Radius around the exit point where players can be randomly teleported")]
        private float _exitRadius = 0.5f;          // 出口のまわりにばらけさせる半径（重なり防止）
        [SerializeField, Tooltip("Transform defining the interaction point for player interaction")]
        private Transform _interactionTransform;   // 「ポータルを使う」と表示する位置
        [SerializeField, Tooltip("Display name shown to players when interacting with the portal")]
        private string _interactionName = "ポータルを使う";
        [SerializeField, Tooltip("Particle system for the portal's ambient visual effect")]
        private ParticleSystem _portalParticles;   // ポータルのふだんのエフェクト
        [SerializeField, Tooltip("Audio effect played when teleporting through the portal")]
        private AudioEffect _teleportAudioEffect;  // テレポートの音
        [SerializeField, Tooltip("Particle effect played during the teleportation")]
        private ParticleSystem _teleportParticleEffect; // テレポートのエフェクト

        // [Networked]：これまでに使われた回数（増えたら全員の画面でエフェクトを出す）
        [Networked]
        private int _teleportCount { get; set; }

        private int _visibleTeleportCount; // 自分の画面でエフェクトを出し終えた回数
        private int _localUseCount;        // 自分がこのポータルを使った回数

        // 公開メソッド

        /// <summary>
        /// ポータルを使う。playerToTeleport を渡すと、そのプレイヤーを出口へ移動させる。
        /// </summary>
        public void Use(Player playerToTeleport = null)
        {
            // 状態権限がなくても、テレポート回数を増やしておく。
            // これは状態の予測（プレディクション）として働く。このオブジェクトは
            // 頻繁に状態が更新されることはないので、この場合は安全。
            _teleportCount++;

            if (playerToTeleport != null)
            {
                // 出口のまわりのランダムな位置にテレポートさせる
                var randomPositionOffset = Random.insideUnitCircle * _exitRadius;
                var position = _exitTransform.position + new Vector3(randomPositionOffset.x, 0f, randomPositionOffset.y);

                playerToTeleport.Teleport(position, _exitTransform.rotation);
            }

            // 権限を持っていなければ、権限者に「使った」と伝えて回数を正式に増やしてもらう
            if (HasStateAuthority == false)
            {
                RPC_Use();
            }

            // Spawned のコールバックより前に使われた場合に対応できるよう、ローカルでの使用回数を保存しておく。
            _localUseCount++;
        }

        // IInteractable の実装

        string IInteractable.Name      => _interactionName;
        Vector3 IInteractable.Position => _interactionTransform.position;

        // 判定と処理は派生クラスの CanInteract / Interact に任せる
        bool IInteractable.CanInteract(Player player)
        {
            return CanInteract();
        }

        void IInteractable.Interact(Player player)
        {
            Interact(player);
        }

        // NetworkBehaviour の処理

        /// <summary>
        /// Spawned：ネットワーク上に生成されたときに呼ばれる。
        /// </summary>
        public override void Spawned()
        {
            if (_localUseCount <= 0)
            {
                // ポータルは Spawned が呼ばれる前でも使えることがある。
                // ローカルでまだ使っていない場合にだけ表示用の回数を同期する。
                // そうしないと、スポーン時のエフェクトが表示されなくなってしまう。
                _visibleTeleportCount = _teleportCount;
            }
        }

        /// <summary>
        /// Render：毎フレームの見た目の更新。使用回数が増えていたらエフェクトと音を出す。
        /// </summary>
        public override void Render()
        {
            if (_visibleTeleportCount < _teleportCount)
            {
                _portalParticles.Clear();
                _teleportAudioEffect.Play(EForceBehaviour.ForceAny);
                _teleportParticleEffect.Play();
            }

            // 表示済みの回数を最新に合わせる
            _visibleTeleportCount = _teleportCount;
        }

        // 派生クラス向けメソッド

        // abstract：派生クラスで必ず中身を書く
        protected abstract bool CanInteract();             // 今使えるか

        protected abstract void Interact(Player player);   // 使ったときの処理

        // 非公開メソッド

        /// <summary>
        /// 使用回数を増やす RPC。誰からでも送れて、ポータルの権限者だけが受け取る。
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_Use()
        {
            _teleportCount++;
        }

        // デバッグ用

        /// <summary>
        /// 選択したときに、シーンビューに出口の範囲を描く。
        /// </summary>
        private void OnDrawGizmosSelected()
        {
            if (_exitTransform != null)
            {
                Gizmos.DrawWireSphere(_exitTransform.position, _exitRadius);
            }
        }
    }
}
