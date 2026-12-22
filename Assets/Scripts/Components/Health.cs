using System;
using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// エージェント（プレイヤーと敵）共通の体力（HP）コンポーネント。
    /// HPの管理、ダメージ、回復、死亡、復活の処理を担当する。
    /// </summary>
    // NetworkBehaviour：ネットワーク同期できる MonoBehaviour。[Networked] の値が全員に共有される。
    // IInterestEnter：このオブジェクトが自分の「関心範囲（AoI）」に入ったときに通知を受けるインターフェース。
    public class Health : NetworkBehaviour, IInterestEnter
    {
        public bool IsNetworkSpawned { get; private set; }
        // 公開メンバー

        // HPが0より大きければ生きている
        public bool  IsAlive       => _currentHealth > 0;
        // 死亡していて、さらに死亡後の待ち時間（_deathCooldown）が終わったら true。
        // Expired(Runner) は「TickTimer の時間切れ」を判定するFusionのメソッド。
        public bool  IsFinished    => _currentHealth <= 0 && _deathCooldown.Expired(Runner);
        public int   CurrentHealth => _currentHealth;
        public bool  IsEnemy       => _owner is Enemy;
        // 最大HP ＝ 基本HP ＋ レベルごとの上昇量 × レベル（持ち主がいなければレベル0扱い）
        public int   MaxHealth     => _baseHealth + _healthPerLevel * (_owner != null ? _owner.Level : 0);
        public bool  IsFrozen     => _owner is Enemy && !_freezeTimer.ExpiredOrNotRunning(Runner);

        // 被弾したときの「見た目用」イベント（引数：被弾後も生きているか）
        public Action<bool> HitReceivedRender;
        // 被弾したときの「処理用」イベント（引数：攻撃してきた相手の NetworkId）
        public Action<NetworkId> HitReceived;

        // 非公開メンバー

        // PluginCodeExportSettings：サーバープラグイン（カスタムプラグイン）側にもこの値を書き出す指定。
        // サーバー側でダメージ計算をするときに同じ設定値を使うため。
        [Header("Setup")]
        [SerializeField, PluginCodeExportSettings(PluginExportOptions.Export)]
        private int _baseHealth = 100;
        [SerializeField, PluginCodeExportSettings(PluginExportOptions.Export)]
        private int _healthPerLevel = 10;
        [SerializeField, PluginCodeExportSettings(PluginExportOptions.Export)]
        private float _deathTime = 2f;

        // インスペクターで設定する参照
        [Header("References")]
        [SerializeField]
        private Agent _owner;          // このHPの持ち主（プレイヤーまたは敵）
        [SerializeField]
        private Transform _scalingRoot;
        [SerializeField]
        private GameObject _visualRoot; // 生きているときに表示する見た目
        [SerializeField]
        private GameObject _deathRoot;  // 死んだときに表示する見た目

        // [Networked]：ネットワークで同期される変数。
        // 値を書き換えられるのは「StateAuthority（このオブジェクトの権限を持つ人）」だけで、
        // 他のクライアントには自動で同じ値が届く。
        [Networked]
        private int _currentHealth { get; set; } // 現在のHP
        [Networked]
        private int _hitCount { get; set; }      // これまでに被弾した回数（被弾演出を出すために使う）
        [Networked]
        private TickTimer _deathCooldown { get; set; } // 死亡から復活可能になるまでのタイマー
        [Networked]
        private TickTimer _burnTickTimer { get; set; }
        [Networked]
        private int _burnTicksRemaining { get; set; }
        [Networked]
        private int _burnDamagePerTick { get; set; }
        [Networked]
        private NetworkId _burnInstigator { get; set; }
        [Networked]
        private TickTimer _freezeTimer { get; set; }

        // 自分の画面で、何回目の被弾まで演出を出したかを覚えておく（同期しないローカル変数）
        private int _localHitCount;

        // 公開メソッド

        /// <summary>
        /// ダメージを与える。誰からでも呼べる。
        /// 実際のHP減少は、RPC で StateAuthority（権限を持つ人）に依頼して行う。
        /// </summary>
        public void TakeHit(int damage, NetworkId instigator)
        {
            // すでに死んでいたら何もしない
            if (IsAlive == false)
                return;

            // 権限を持つ人に「ダメージを受けた」と伝える（RPC＝リモート関数呼び出し）
            RPC_TakeHit(damage, instigator);

            if (HasStateAuthority == false)
            {
                // どのクライアントでも被弾リアクションを即座に見せるため、
                // サーバーの確定を待たずにここで被弾イベントを呼び出す。
                HitReceivedRender?.Invoke(_currentHealth - damage > 0);
                // 演出済みの回数を1つ進めておき、後で同期された被弾で二重に演出しないようにする
                _localHitCount++;
            }
        }

        /// <summary>
        /// HPを回復する。最大HPを超えないようにする。
        /// （[Networked] を書き換えるので、権限を持つ側で呼ぶ想定）
        /// </summary>
        public void Heal(int healAmount)
        {
            // 死んでいる相手は回復できない
            if (IsAlive == false)
                return;

            // 現在HP＋回復量 と 最大HP の小さいほうを採用する
            _currentHealth = (int)Math.Min((long)_currentHealth + Math.Max(0, healAmount), MaxHealth);
        }

        /// <summary>
        /// 復活させる。HPを最大まで戻し、死亡タイマーをリセットする。
        /// </summary>
        public void Revive()
        {
            _currentHealth = MaxHealth;
            // default を入れると TickTimer は「未使用」の状態に戻る
            _deathCooldown = default;
            ClearBurn();
            _freezeTimer = default;
        }

        /// <summary>
        /// HPを直接指定した値にする（セーブデータの復元やセッション移動時などに使う）。
        /// </summary>
        public void SetHealth(int health)
        {
            // 死んでいる状態で、1以上のHPを設定するなら先に復活処理をしておく
            if (IsAlive == false && health > 0)
            {
                Revive();
            }

            _currentHealth = health;
        }

        // NetworkBehaviour の処理

        /// <summary>
        /// Spawned：ネットワーク上にオブジェクトが生成されたときに呼ばれる（Start のネットワーク版）。
        /// </summary>
        public override void Spawned()
        {
            if (HasStateAuthority)
            {
                // スポーン時にHPを初期化する
                Revive();
            }

            // 生成時点までの被弾は演出済み扱いにする（途中参加で古い被弾演出が出ないように）
            _localHitCount = _hitCount;
            IsNetworkSpawned = true;
        }

        public override void FixedUpdateNetwork()
        {
            if (HasStateAuthority == false || _burnTicksRemaining <= 0 || _burnTickTimer.Expired(Runner) == false)
                return;

            if (IsAlive == false)
            {
                ClearBurn();
                return;
            }

            var source = Runner.FindObject(_burnInstigator);
            PlayerRef killer = source != null ? source.InputAuthority : default;
            ApplyDamage(_burnDamagePerTick, _burnInstigator, killer);

            _burnTicksRemaining--;
            if (_burnTicksRemaining > 0 && IsAlive)
            {
                _burnTickTimer = TickTimer.CreateFromSeconds(Runner, 1f);
            }
            else
            {
                ClearBurn();
            }
        }

        /// <summary>
        /// Despawned：ネットワーク上からオブジェクトが削除されるときに呼ばれる（OnDestroy のネットワーク版）。
        /// </summary>
        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            IsNetworkSpawned = false;
            // イベントの登録をすべて解除して、削除後に呼ばれないようにする
            HitReceived = null;
            HitReceivedRender = null;
        }

        /// <summary>
        /// Render：毎フレーム呼ばれる見た目更新用の処理（Update のネットワーク版）。
        /// ここでは同期された値を「表示」するだけで、値の書き換えはしない。
        /// </summary>
        public override void Render()
        {
            // 補間（interpolation）用の道具を作る。
            // 補間＝ネットワークの値の「前の値」と「次の値」の間をなめらかにつなぐこと。
            var interpolator = new NetworkBehaviourBufferInterpolator(this);

            // 被弾やHPの変化は、他の補間された見た目（アニメーションや移動）と
            // タイミングを合わせるため、補間された値を元に表示する
            int interpolatedHealth = interpolator.Int(nameof(_currentHealth));
            int interpolatedHitCount = interpolator.Int(nameof(_hitCount));

            bool isAlive = interpolatedHealth > 0;

            // 生きていれば通常の見た目、死んでいれば死亡時の見た目を表示する
            _visualRoot.SetActive(isAlive);
            _deathRoot.SetActive(isAlive == false);

            // 新しい被弾を検出したら、見た目のフィードバックを発生させる
            if (_localHitCount < interpolatedHitCount)
            {
                HitReceivedRender?.Invoke(isAlive);
                _localHitCount = interpolatedHitCount;
            }
        }

        // MonoBehaviour の処理

        /// <summary>
        /// Awake：オブジェクトが作られた直後に呼ばれる Unity の標準処理。
        /// </summary>
        private void Awake()
        {
            // 最初は死亡時の見た目を隠しておく
            _deathRoot.SetActive(false);
        }

        // IInterestEnter の実装

        /// <summary>
        /// このオブジェクトが自分の関心範囲（AoI）に入ったときに呼ばれる。
        /// 範囲外にいた間の被弾は演出しないよう、カウントを最新に合わせる。
        /// </summary>
        void IInterestEnter.InterestEnter(PlayerRef player)
        {
            _localHitCount = _hitCount;
        }

        // 非公開メソッド

        /// <summary>
        /// ダメージを受けたことを StateAuthority に伝える RPC。
        /// RpcSources.All：誰でも送れる / RpcTargets.StateAuthority：権限を持つ人だけが受け取る。
        /// InvokeLocalMode.ForwardToPlugin：サーバープラグインがある場合はそちらにも転送する。
        /// RpcInfo info：送信者などの情報が自動で入る。
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority, InvokeLocalMode = RpcInvokeLocalMode.ForwardToPlugin)]
        private void RPC_TakeHit(int damage, NetworkId instigator, RpcInfo info = default)
        {
            if (Runner.HasCustomPlugin == true)
            {
                // ダメージ計算はサーバープラグイン側で処理済みなので、状態効果と被弾コールバックだけを扱う。
                if (HasStateAuthority && IsAlive)
                    ApplyElementalEffects(instigator, damage);
                HitReceived?.Invoke(instigator);
                return;
            }

            // 送られてくる間にすでに死んでいたら無視する
            if (IsAlive == false)
                return;

            ApplyDamage(damage, instigator, info.Source);
            if (IsAlive)
                ApplyElementalEffects(instigator, damage);
        }

        private void ApplyDamage(int damage, NetworkId instigator, PlayerRef killer)
        {
            if (IsAlive == false)
                return;

            _currentHealth = Mathf.Max(0, _currentHealth - Mathf.Max(0, damage));
            _hitCount++;

            if (IsAlive == false)
            {
                _deathCooldown = TickTimer.CreateFromSeconds(Runner, _deathTime);
                RPC_ConfirmKill(killer);
            }

            HitReceived?.Invoke(instigator);
        }

        private void ApplyElementalEffects(NetworkId instigator, int hitDamage)
        {
            if (_owner is not Enemy)
                return;

            var attackerObject = Runner.FindObject(instigator);
            if (attackerObject == null || attackerObject.TryGetBehaviour(out Player attacker) == false)
                return;

            int burnRank = attacker.GetSkillRank(SkillNodeId.Burning);
            long burnDurationBonus = SkillTreeRules.GetWeightedRanks(attacker.GetSkillRank(SkillNodeId.BurnDuration));
            long burnDamageBonus = SkillTreeRules.GetWeightedRanks(attacker.GetSkillRank(SkillNodeId.BurnDamage));
            int burnDamagePerTick = burnRank > 0
                ? Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(0, hitDamage) * (0.04f + burnDamageBonus * 0.01f)))
                : 0;
            int burnTicks = burnRank > 0 ? (int)Math.Min(int.MaxValue, 3L + burnDurationBonus) : 0;
            int freezeRank = attacker.GetSkillRank(SkillNodeId.Freezing);
            long freezeDurationBonus = SkillTreeRules.GetWeightedRanks(attacker.GetSkillRank(SkillNodeId.FreezeDuration));
            float freezeDuration = freezeRank > 0
                ? 0.4f + freezeDurationBonus
                : 0f;

            if (burnDamagePerTick > 0 && burnTicks > 0)
            {
                _burnDamagePerTick = Mathf.Max(_burnDamagePerTick, burnDamagePerTick);
                _burnTicksRemaining = burnTicks;
                _burnInstigator = instigator;
                _burnTickTimer = TickTimer.CreateFromSeconds(Runner, 1f);
            }

            if (freezeDuration > 0f)
            {
                float remaining = _freezeTimer.RemainingTime(Runner).GetValueOrDefault();
                if (remaining < freezeDuration)
                    _freezeTimer = TickTimer.CreateFromSeconds(Runner, freezeDuration);
            }
        }

        private void ClearBurn()
        {
            _burnTicksRemaining = 0;
            _burnDamagePerTick = 0;
            _burnInstigator = default;
            _burnTickTimer = default;
        }

        /// <summary>
        /// とどめを刺したプレイヤーに撃破を知らせる RPC。
        /// [RpcTarget] を付けた引数のプレイヤーにだけ届く。
        /// </summary>
        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_ConfirmKill([RpcTarget] PlayerRef instigatorRef)
        {
            // そのプレイヤーのプレイヤーオブジェクトを取得する（いなければ終了）
            if (Runner.TryGetPlayerObject(instigatorRef, out var instigator) == false)
                return;

            // Player コンポーネントを持っていれば、撃破を通知する（経験値の獲得など）
            if (instigator.TryGetBehaviour(out Player player) == true)
            {
                player.OnKillConfirmed(_owner);
            }
        }
    }
}
