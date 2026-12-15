using System.Collections.Generic;
using UnityEngine;
using Fusion;
using Fusion.Addons.FSM;
using Unity.Cinemachine;

namespace FusionCasualMMO
{
    /// <summary>
    /// 移動・インタラクト・その他のアクションについて、プレイヤーが「何をしたいか」を保持する。
    /// 入力やステートがここに書き込み、Player が FixedUpdateNetwork でまとめて実行する。
    /// </summary>
    public class PlayerDesires
    {
        public Vector3       MoveVelocity;  // 移動したい速度（向きと速さ）
        public Quaternion    Rotation;      // 向きたい方向
        public bool          Jump;          // ジャンプしたいか
        public bool          Interact;      // 何かを調べたい（宝箱を開けるなど）か
        public IInteractable Interactable;  // 調べる対象

        /// <summary>
        /// 1ティック分の処理が終わったら、使い終わった「したいこと」を消す。
        /// （向き Rotation は次のティックでも使うので消さない）
        /// </summary>
        public void Reset()
        {
            MoveVelocity = Vector3.zero;
            Jump = false;
            Interact = false;
        }
    }

    /// <summary>
    /// プレイヤーキャラクターのメインスクリプト。移動、アビリティ、アニメーション、カメラ操作を担当する。
    /// 同じプレハブが「自分のキャラクター」と「他人のキャラクター（プロキシ）」の両方に使われるので、
    /// HasStateAuthority（自分が持ち主か）で処理を分けている。
    /// </summary>
    // partial：このクラスの残りは PluginShared/Player.Shared.cs に書かれている（サーバープラグインと共有する部分）
    public sealed partial class Player : Agent, IStateMachineOwner, IInterestEnter
    {
        // 公開メンバー

        public string                Nickname      => _nickname;      // ニックネーム（同期変数）
        public PlayerInput           Input         => _playerInput;   // 入力を受け取るコンポーネント
        public GameObject            VisualRoot    => _visualRoot;    // 見た目（モデル）の親オブジェクト

        public AgentBehaviourMachine StateMachine  => _stateMachine;  // 行動を切り替えるステートマシン
        public PlayerDesires         Desires       { get; private set; } = new();  // このティックで「したいこと」
        public Ability[]             Abilities     => _abilities;     // 使えるアビリティ（攻撃など）の一覧
        public CameraShake           CameraShake   => _cameraShake;   // カメラを揺らす演出

        public bool                  HasPlayerData { get; private set; }  // レベルなどのデータを読み込み済みか
        public override int          Level         => _level;         // レベル（0 始まり。表示は +1）
        public int                   XP            => _xp;            // 経験値
        public int                   Coins         => _coins;         // 所持コイン
        public int                   SkillPoints   => _skillPoints;   // 使えるスキルポイント
        public int                   SkillRanksMask => _skillRanksMask; // 能力開放ノードのランクを詰めた同期値
        public int                   SkillTreeRevision => _skillTreeRevision;

        // 非公開メンバー

        // [Header] はインスペクターに見出しを表示するための指定
        [Header("Components")]
        [SerializeField]
        private PlayerInput _playerInput;

        [Header("References")]
        // 頭の上に出る名前とレベルの表示
        [SerializeField]
        private UINameplate _nameplate;
        // アビリティ（左から Fire1, Fire2, Fire3 に対応）
        [SerializeField]
        private Ability[] _abilities;
        // 足元に出る円（自分のキャラクターにだけ表示する）
        [SerializeField]
        private GameObject _playerCircle;
        [SerializeField]
        private GameObject _visualRoot;

        [Header("Movement Setup")]
        // ジャンプの強さ
        [SerializeField]
        private float _jumpImpulse = 10f;
        // 上昇中の重力と、落下中の重力（落下中を強くすると操作感が良くなる）
        [SerializeField]
        private float _upGravity = -25f;
        [SerializeField]
        private float _downGravity = -40f;
        // 地上での加速・減速の速さ
        [SerializeField]
        private float _groundAcceleration = 55f;
        [SerializeField]
        private float _groundDeceleration = 25f;
        // 空中での加速・減速の速さ
        [SerializeField]
        private float _airAcceleration = 25f;
        [SerializeField]
        private float _airDeceleration = 1.3f;

        [Header("Camera")]
        // カメラの位置を動かすための持ち手（この親が回転の中心になる）
        [SerializeField]
        private Transform _cameraHandle;
        // カメラとキャラクターの距離（見下ろす角度に応じて x〜y の間で変わる）
        [SerializeField]
        private Vector2 _cameraDistanceRange = new (-10f, -15f);
        // カメラの回転・移動・ズームが目標に追いつく速さ
        [SerializeField]
        private float _cameraRotationChangeSpeed = 12f;
        [SerializeField]
        private float _cameraPositionChangeSpeed = 8f;
        [SerializeField]
        private float _cameraZoomChangeSpeed = 8f;
        [SerializeField]
        private CameraShake _cameraShake;

        [Header("Sounds")]
        // ジャンプしたときの声と、着地したときの音
        [SerializeField]
        private AudioSetup _jumpSpeech;
        [SerializeField]
        private AudioClip _landAudioClip;

        [Header("Progress")]
        // レベルごとの必要経験値の表（サーバープラグインにも書き出される）
        [SerializeField, PluginCodeExportSettings(PluginExportOptions.Export)]
        private ProgressData _progressData;
        // レベルアップしたときのエフェクトと音
        [SerializeField]
        private ParticleSystem _levelUpEffect;
        [SerializeField]
        private AudioSetup _levelUpSound;

        // [Networked]：全員の端末で同じ値になる同期変数。Capacity(24) は最大24文字、
        // OnChangedRender は値が変わったときに指定したメソッドを全員の端末で呼ぶ指定
        [Networked, Capacity(24), OnChangedRender(nameof(OnNicknameChanged))]
        private string _nickname { get; set; }
        // ジャンプ中かどうか（変わったら声や着地音を鳴らす）
        [Networked, OnChangedRender(nameof(OnJumpingChanged))]
        private NetworkBool _isJumping { get; set; }

        // 今の移動速度（加速・減速をなめらかにするために使う）
        private Vector3 _moveVelocity;

        // カメラの今の位置と向き（目標に向かって少しずつ近づける）
        private Vector3 _cameraPosition;
        private Quaternion _cameraRotation;

        // カスタムプラグインを使う場合、一部のプロパティはプラグインだけが変更できるようにしている。
        // 'PluginAuthority = true' を付けることで、クライアントが値を書き換えてレベルや経験値（XP）を不正に操作できないようにしている。
        [Networked(PluginAuthority = true, AllowPrediction = false)]
        private int _level { get; set; }
        [Networked(PluginAuthority = true, AllowPrediction = false)]
        private int _xp { get; set; }
        // コインは保護していない普通の同期変数（持ち主なら直接書き換えられる）
        [Networked]
        private int _coins { get; set;}
        [Networked(PluginAuthority = true, AllowPrediction = false), PluginCodeExportSettings(PluginExportOptions.Export)]
        private int _skillPoints { get; set; }
        [Networked(PluginAuthority = true, AllowPrediction = false), PluginCodeExportSettings(PluginExportOptions.Export)]
        private int _skillRanksMask { get; set; }
        [Networked(PluginAuthority = true, AllowPrediction = false), PluginCodeExportSettings(PluginExportOptions.Export)]
        private int _skillTreeRevision { get; set; }
        [Networked(PluginAuthority = true, AllowPrediction = false), PluginCodeExportSettings(PluginExportOptions.Export)]
        private int _burnDurationRanks { get; set; }
        [Networked(PluginAuthority = true, AllowPrediction = false), PluginCodeExportSettings(PluginExportOptions.Export)]
        private int _burnDamageRanks { get; set; }
        [Networked(PluginAuthority = true, AllowPrediction = false), PluginCodeExportSettings(PluginExportOptions.Export)]
        private int _freezeDurationRanks { get; set; }
        [Networked(PluginAuthority = true, AllowPrediction = false), PluginCodeExportSettings(PluginExportOptions.Export)]
        private int _shatterDamageRanks { get; set; }
        [Networked(PluginAuthority = true, AllowPrediction = false), PluginCodeExportSettings(PluginExportOptions.Export)]
        private int _lifestealPowerRanks { get; set; }
        [Networked(PluginAuthority = true, AllowPrediction = false), PluginCodeExportSettings(PluginExportOptions.Export)]
        private int _bloodlustRanks { get; set; }

        // アビリティなどの行動を切り替えるステートマシン
        private AgentBehaviourMachine _stateMachine;

        // 最後に画面に反映したレベル（これより上がったらレベルアップ演出を出す）
        private int _lastVisibleLevel;

        // 公開メソッド

        /// <summary>
        /// コインを増やす（コインを拾ったときに呼ばれる）。
        /// </summary>
        public void AddCoins(int coins)
        {
            _coins += coins;
        }

        /// <summary>Returns the replicated rank for one skill node.</summary>
        public int GetSkillRank(SkillNodeId skillId)
        {
            if (skillId == SkillNodeId.BurnDuration)
                return _burnDurationRanks;
            if (skillId == SkillNodeId.BurnDamage)
                return _burnDamageRanks;
            if (skillId == SkillNodeId.FreezeDuration)
                return _freezeDurationRanks;
            if (skillId == SkillNodeId.ShatterDamage)
                return _shatterDamageRanks;
            if (skillId == SkillNodeId.LifestealPower)
                return _lifestealPowerRanks;
            if (skillId == SkillNodeId.Bloodlust)
                return _bloodlustRanks;

            int shift = (int)skillId * 2;
            return (_skillRanksMask >> shift) & 0x3;
        }

        /// <summary>Checks whether the local player can buy the next rank of a node.</summary>
        public bool CanUpgradeSkill(SkillNodeId skillId)
        {
            int skillIndex = (int)skillId;
            if (HasPlayerData == false || skillIndex < 0 || skillIndex >= SkillTreeRules.NodeCount)
                return false;

            if (_skillPoints < SkillTreeRules.PointsPerRank || GetSkillRank(skillId) >= SkillTreeRules.GetMaxRank(skillIndex))
                return false;

            int prerequisiteIndex = SkillTreeRules.GetPrerequisiteIndex(skillIndex);
            if (prerequisiteIndex >= 0 && GetSkillRank((SkillNodeId)prerequisiteIndex) == 0)
                return false;

            return true;
        }

        /// <summary>Sends an upgrade request for validation by the state authority/server plugin.</summary>
        public void RequestSkillUpgrade(SkillNodeId skillId)
        {
            if (HasInputAuthority && CanUpgradeSkill(skillId))
                RPC_UpgradeSkill((int)skillId);
        }

        /// <summary>
        /// キャラクターを指定の位置・向きへ瞬間移動させる（ポータルなどで使う）。
        /// </summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            // KCC（キャラクターコントローラー）の位置と向きをリセットする
            KCC.SetPosition(position);
            KCC.SetLookRotation(rotation);
            Desires.Rotation = rotation;

            // カメラと入力をリセットする
            Input.ResetLookRotation(true);
            _cameraRotation = Quaternion.Euler(_playerInput.CurrentInput.LookRotation.x, _playerInput.CurrentInput.LookRotation.y, 0f);
            _cameraPosition = position;
        }

        /// <summary>
        /// 別のセッションへ持っていくため、今のプレイヤーの状態をまとめて返す。
        /// </summary>
        public PlayerTransferData GetPlayerData()
        {
            // 各アビリティのクールダウンの残り秒数を配列にまとめる
            float[] abilityCooldowns = new float[_abilities.Length];

            for (int i = 0; i < _abilities.Length; i++)
            {
                abilityCooldowns[i] = _abilities[i].Cooldown;
            }

            // レベル・経験値・HP・コイン・スキルツリー・クールダウンをまとめて返す
            return new PlayerTransferData()
            {
                Level = _level,
                XP = _xp,
                CurrentHealth = Health.CurrentHealth,
                Coins = _coins,
                SkillPoints = _skillPoints,
                SkillRanksMask = _skillRanksMask,
                BurnDurationRanks = _burnDurationRanks,
                BurnDamageRanks = _burnDamageRanks,
                FreezeDurationRanks = _freezeDurationRanks,
                ShatterDamageRanks = _shatterDamageRanks,
                LifestealPowerRanks = _lifestealPowerRanks,
                BloodlustRanks = _bloodlustRanks,
                AbilityCooldowns = abilityCooldowns,
            };
        }

        /// <summary>
        /// 別のセッションから持ってきたプレイヤーの状態を読み込む。
        /// </summary>
        public void LoadPlayerData(PlayerTransferData playerData)
        {
            // 読み込みが終わるまで「データなし」にしておく（RPC_LoadPlayerProgress で true に戻る）
            HasPlayerData = false;

            // アビリティのクールダウンを転送前の状態に戻す
            for (int i = 0; i < _abilities.Length; i++)
            {
                _abilities[i].SetCooldown(playerData.AbilityCooldowns[i]);
            }

            // HP を転送前の値に戻す
            Health.SetHealth(playerData.CurrentHealth);

            // コインは 'PluginAuthority' で保護されていないので、クライアントから直接設定できる。
            _coins = playerData.Coins;

            // カスタムプラグインを使う場合、成長データはプラグイン権限なので RPC で送る。
            RPC_LoadSkillBranchRanks1(playerData.BurnDurationRanks, playerData.BurnDamageRanks);
            RPC_LoadSkillBranchRanks2(playerData.FreezeDurationRanks, playerData.ShatterDamageRanks);
            RPC_LoadSkillBranchRanks3(playerData.LifestealPowerRanks, playerData.BloodlustRanks);
            RPC_LoadPlayerProgress(playerData.Level, playerData.XP, playerData.SkillPoints, playerData.SkillRanksMask);
        }

        // NetworkBehaviour の処理

        /// <summary>
        /// ネットワーク上にプレイヤーが用意できたときに呼ばれる（Start のネットワーク版）。
        /// 全員の端末で呼ばれるので、自分のキャラクターか他人のキャラクターかで処理を分ける。
        /// </summary>
        public override void Spawned()
        {
            base.Spawned();

            // ヒエラルキーで見分けやすいよう、オブジェクト名を操作しているプレイヤーの番号にする
            name = Object.InputAuthority.ToString();

            _lastVisibleLevel = _level;

            // プレイヤーの足元の円はローカルプレイヤーにだけ表示する
            _playerCircle.SetActive(HasStateAuthority);

            // HasStateAuthority：このキャラクターの持ち主（＝自分のキャラクター）なら true
            if (HasStateAuthority)
            {
                if (ApplicationSettings.IsBatchMode && ApplicationSettings.HasPlayerNamePrefix)
                {
                    // バッチモードでのテスト中は、接頭辞＋ランダムな部分からプレイヤー名を生成する。
                    _nickname = ApplicationSettings.PlayerNamePrefix + Object.StateAuthority;
                }
                else
                {
                    // UIGameMenu で保存されたプレイヤー名を設定する
                    _nickname = PlayerPrefs.GetString("PlayerName");
                }

                // ローカルプレイヤー自身にはネームプレートを表示しない
                _nameplate.gameObject.SetActive(false);

                // 出現した位置で復活処理をする（転送されてきたときは出現エフェクトを出さない）
                Respawn(KCC.Position, KCC.LookRotation, ConnectionManager.Instance.TransferData == null);
            }
            else
            {
                // 他人のプレイヤー（プロキシ）では、ローカルプレイヤーのカメラを上書きしないように、仮想カメラをすべて無効にする
                var cameras = _cameraHandle.GetComponentsInChildren<CinemachineCamera>();
                for (int i = 0; i < cameras.Length; i++)
                {
                    cameras[i].enabled = false;
                }
            }

            if (StateMachineController != null)
            {
                // 全員のステートマシンは手動で更新する。
                // こうすることで、更新のタイミング（ブラックボードの更新後、生存中のみ、など）を細かく制御できる。
                StateMachineController.SetManualUpdate(true);
            }

            HasPlayerData = true;

            // ニックネームがすでに変更済みの場合に備えて、
            // 変更時の処理を手動で呼び出しておく
            OnNicknameChanged();
        }

        /// <summary>
        /// ティック（ネットワークの1コマ）ごとに呼ばれる。ゲームのルールに関わる処理はここに書く。
        /// 共有モードでは、このキャラクターの持ち主の端末でだけ実行される。
        /// </summary>
        public override void FixedUpdateNetwork()
        {
            base.FixedUpdateNetwork();

            if (KCC.Position.y < -15f || Health.IsFinished)
            {
                // プレイヤーが落下した、または倒されたので復活させる
                var spawnData = Context.GameManager.GetSpawnData();
                Respawn(spawnData.Position, spawnData.Rotation);
                return;
            }

            // 生きている間だけ KCC（移動処理）を有効にする
            KCC.SetActive(Health.IsAlive);

            // 倒れている間は、これ以降の処理をしない
            if (Health.IsAlive == false)
                return;

            // 周りの状況を調べ（センサー）→ 行動を決め（ステートマシン）→ 移動する
            ProcessSensors();
            RunStateMachine();
            ProcessMovement(Desires);

            // 「調べる」操作をしていて対象があれば、その対象を調べる（宝箱を開けるなど）
            if (Desires.Interact && Desires.Interactable != null)
            {
                Desires.Interactable.Interact(this);
                Desires.Interactable = null;
            }

            if (KCC.IsGrounded)
            {
                // ジャンプ終了
                _isJumping = false;
            }

            // このティックの「したいこと」を消して、次のティックに備える
            Desires.Reset();
        }

        /// <summary>
        /// 画面のフレームごとに呼ばれる。見た目だけの処理（アニメーションや演出）はここに書く。
        /// 全員の端末で呼ばれる。
        /// </summary>
        public override void Render()
        {
            base.Render();

            // アニメーションの基本パラメーターを設定する
            Animator.SetFloat(AnimatorId.Speed, KCC.RealSpeed, 0.2f, Time.deltaTime);
            Animator.SetBool(AnimatorId.Grounded, KCC.IsGrounded);

            // ステートマシンの見た目の処理を更新する
            StateMachineController.ManualRender();

            if (HasPlayerData)
            {
                // レベルが上がっていたら、レベルアップ演出を再生する
                if (_level > _lastVisibleLevel)
                {
                    _levelUpEffect.Play();
                    PlaySoundEffect(_levelUpSound, EForceBehaviour.ForceAny);
                }

                _lastVisibleLevel = _level;

            // #if UNITY_EDITOR 〜 #endif の間は、エディターで実行したときだけ有効になる
            #if UNITY_EDITOR
                // デバッグ用：自分のキャラクターで L キーを押すとレベルが上がる
                UnityEngine.InputSystem.Keyboard keyboard = UnityEngine.InputSystem.Keyboard.current;
                if (keyboard != null && keyboard.lKey.wasPressedThisFrame && HasStateAuthority)
                {
                    RPC_LevelUp();
                }
            #endif
            }
        }

        // IStateMachineOwner の実装

        /// <summary>
        /// FSM アドオンが、このキャラクターの持つステートマシンを集めるときに呼ぶ。
        /// </summary>
        void IStateMachineOwner.CollectStateMachines(List<IStateMachine> stateMachines)
        {
            // 子オブジェクトにあるステート（アビリティなど）をすべて集めて、ステートマシンを作る
            _stateMachine = new AgentBehaviourMachine("Player", this, GetComponentsInChildren<AgentStateBehaviour>());
            stateMachines.Add(_stateMachine);
        }

        // MonoBehaviour の処理

        /// <summary>
        /// すべての Update の後に毎フレーム呼ばれる。カメラはキャラクターが動いた後に動かしたいのでここで処理する。
        /// </summary>
        private void LateUpdate()
        {
            // カメラの更新が必要なのはローカルプレイヤーだけ
            if (HasStateAuthority == false)
                return;

            if (Health.IsAlive == false)
                return;

            // カメラを更新する

            // 上下の視点角度を 0〜1 の割合に直す（見下ろすほど 1 に近づく）
            float verticalLookProgress = MathUtility.Map(_playerInput.LookAngleLimit, new Vector2(0f, 1f), _playerInput.CurrentInput.LookRotation.x);

            // 視点角度に応じて、カメラとキャラクターの距離を少しずつ変える（Lerp：2つの値の間をなめらかにつなぐ）
            var handlePosition = _cameraHandle.localPosition;
            float targetDistance = Mathf.Lerp(_cameraDistanceRange.x, _cameraDistanceRange.y, verticalLookProgress);
            handlePosition.z = Mathf.Lerp(handlePosition.z, targetDistance, Time.deltaTime * _cameraZoomChangeSpeed);
            _cameraHandle.localPosition = handlePosition;

            // カメラの向きと位置を、目標（入力された視点とキャラクターの位置）に少しずつ近づける
            var cameraRotation = Quaternion.Euler(_playerInput.CurrentInput.LookRotation.x, _playerInput.CurrentInput.LookRotation.y, 0f);
            _cameraRotation = Quaternion.Lerp(_cameraRotation, cameraRotation, Time.deltaTime * _cameraRotationChangeSpeed);
            _cameraPosition = Vector3.Lerp(_cameraPosition, transform.position, Time.deltaTime * _cameraPositionChangeSpeed);

            // カメラの回転の中心（持ち手の親）に反映する
            var cameraPivot = _cameraHandle.parent;
            cameraPivot.rotation = _cameraRotation;
            cameraPivot.position = _cameraPosition;
        }

        // IInterestEnter の実装

        /// <summary>
        /// このプレイヤーが、自分の関心範囲（情報が届く範囲）に入ってきたときに呼ばれる。
        /// </summary>
        void IInterestEnter.InterestEnter(PlayerRef player)
        {
            // 範囲に入った瞬間にレベルアップ演出が出ないよう、今のレベルを「表示済み」にしておく
            _lastVisibleLevel = _level;
        }

        // 非公開メソッド

        // 状態権限（State Authority）を持っていても、'PluginAuthority' 付きのネットワークプロパティは直接変更できないため、サーバープラグイン経由の RPC を使う必要がある。
        // サーバープラグインを使っていない場合は、このメソッドがその場ですぐ呼ばれる。
        [Rpc(RpcSources.StateAuthority, RpcTargets.StateAuthority, InvokeLocalMode = RpcInvokeLocalMode.ForwardToPlugin)]
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        private void RPC_LoadPlayerProgress(int level, int xp, int skillPoints, int skillRanksMask)
        {
            _level = level;
            _xp    = xp;
            _skillPoints = skillPoints;
            _skillRanksMask = skillRanksMask;
            _skillTreeRevision++;

            // プレイヤーデータを読み込んだ直後に、レベルアップ演出が出てしまわないようにする。
            _lastVisibleLevel = _level;

            HasPlayerData = true;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.StateAuthority, InvokeLocalMode = RpcInvokeLocalMode.ForwardToPlugin)]
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        private void RPC_LoadSkillBranchRanks1(int burnDurationRanks, int burnDamageRanks)
        {
            _burnDurationRanks = burnDurationRanks;
            _burnDamageRanks = burnDamageRanks;
            _skillTreeRevision++;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.StateAuthority, InvokeLocalMode = RpcInvokeLocalMode.ForwardToPlugin)]
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        private void RPC_LoadSkillBranchRanks2(int freezeDurationRanks, int shatterDamageRanks)
        {
            _freezeDurationRanks = freezeDurationRanks;
            _shatterDamageRanks = shatterDamageRanks;
            _skillTreeRevision++;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.StateAuthority, InvokeLocalMode = RpcInvokeLocalMode.ForwardToPlugin)]
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        private void RPC_LoadSkillBranchRanks3(int lifestealPowerRanks, int bloodlustRanks)
        {
            _lifestealPowerRanks = lifestealPowerRanks;
            _bloodlustRanks = bloodlustRanks;
            _skillTreeRevision++;
        }

        /// <summary>Validates and applies a skill upgrade on the state authority.</summary>
        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority, InvokeLocalMode = RpcInvokeLocalMode.ForwardToPlugin)]
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        private void RPC_UpgradeSkill(int skillIndex)
        {
            TryUpgradeSkill(skillIndex);
        }

        // デバッグ用のレベルアップ。レベルは PluginAuthority で守られているので、これも RPC 経由で変更する
        [Rpc(RpcSources.StateAuthority, RpcTargets.StateAuthority, InvokeLocalMode = RpcInvokeLocalMode.ForwardToPlugin)]
        private void RPC_LevelUp()
        {
            ++_level;
            _skillPoints += SkillTreeRules.PointsPerRank;
        }

        /// <summary>
        /// 入力に応じてアビリティを発動し、ステートマシンを1ティック分進める。
        /// </summary>
        private void RunStateMachine()
        {
            // 押されたアビリティボタンの番号（押されていなければ -1）
            int abilityIndex = Input.CurrentInput.AbilityIndex;

            // 番号が正しい範囲なら、そのアビリティのステートに切り替えを試みる（クールダウン中なら切り替わらない）
            if (abilityIndex >= 0 && abilityIndex < _abilities.Length)
            {
                _stateMachine.TryActivateState(_abilities[abilityIndex]);
            }

            // ステートマシンを手動で1ティック分更新する
            StateMachineController.ManualFixedUpdate();
        }

        /// <summary>
        /// 指定の位置・向きでプレイヤーを復活させる。
        /// </summary>
        private void Respawn(Vector3 position, Quaternion rotation, bool playEffects = true)
        {
            // HP を戻し、KCC の位置と向きを設定する
            Health.Revive();
            KCC.SetPosition(position);
            KCC.SetLookRotation(rotation);

            // 視点と「向きたい方向」も合わせてリセットする
            Input.ResetLookRotation();
            Desires.Rotation = KCC.TransformRotation;

            _moveVelocity = Vector3.zero;

            // スポーン時のエフェクトを再生する
            if (playEffects)
            {
                _stateMachine.ForceActivateState<SpawnState>();
            }
        }

        /// <summary>
        /// 「したいこと」に従ってキャラクターを動かす（1ティック分）。
        /// </summary>
        private void ProcessMovement(PlayerDesires desires)
        {
            float jumpImpulse = 0f;

            if (desires.Jump)
            {
                // ワールド空間でのジャンプのベクトルを設定する
                jumpImpulse = _jumpImpulse;
                _isJumping = true;
            }

            // 落下は速めにしたほうが操作感が良い
            KCC.SetGravity(KCC.RealVelocity.y >= 0f ? _upGravity : _downGravity);

            // キャラクターを向きたい方向へ向ける
            KCC.SetLookRotation(desires.Rotation.eulerAngles);

            // 今の速度を目標の速度へ少しずつ近づける（Runner.DeltaTime：1ティックの秒数）
            bool isMoving = desires.MoveVelocity != Vector3.zero;
            _moveVelocity = Vector3.Lerp(_moveVelocity, desires.MoveVelocity, GetAcceleration(isMoving) * Runner.DeltaTime);

            // KCC に移動を任せる。位置の同期と補間は KCC が行う
            KCC.Move(_moveVelocity, jumpImpulse);
        }

        /// <summary>
        /// 状況に応じた加速・減速の強さを返す。
        /// </summary>
        private float GetAcceleration(bool isMoving)
        {
            // 動こうとしているときは、地上か空中かで加速の強さを変える
            if (isMoving)
                return KCC.IsGrounded ? _groundAcceleration : _airAcceleration;

            // 停止中（減速中）
            float deceleration = KCC.IsGrounded ? _groundDeceleration : _airDeceleration;

            // アビリティ開始時は減速をゆるやかにして、急に止まらないようにする。
            // これにより、滑り込みながら攻撃するような動きになる。
            return IsAbilityActive() ? deceleration * 0.3f : deceleration;
        }

        /// <summary>
        /// いずれかのアビリティを使っている最中かを返す。
        /// </summary>
        private bool IsAbilityActive()
        {
            // 今のステートがアビリティのどれかと一致すれば「使用中」
            for (int i = 0; i < _abilities.Length; i++)
            {
                if (_stateMachine.ActiveStateId == _abilities[i].StateId)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// _isJumping が変わったときに全員の端末で呼ばれる（OnChangedRender）。
        /// </summary>
        private void OnJumpingChanged()
        {
            if (_isJumping)
            {
                // ジャンプした → 声を出す
                PlaySpeech(_jumpSpeech);
            }
            else
            {
                // 着地した → 着地音を鳴らす
                AudioSource.PlayClipAtPoint(_landAudioClip, KCC.Position, 1f);
            }
        }

        /// <summary>
        /// _nickname が変わったときに全員の端末で呼ばれる（OnChangedRender）。頭の上の名前を更新する。
        /// </summary>
        private void OnNicknameChanged()
        {
            _nameplate.SetName(Nickname);
        }
    }
}
