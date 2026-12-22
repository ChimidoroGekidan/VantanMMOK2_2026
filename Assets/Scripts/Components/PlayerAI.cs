using System.Collections.Generic;
using Fusion.Addons.SimpleKCC;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace FusionCasualMMO.PlayerAI
{
    /// <summary>
    /// プレイヤーキャラクターを AI で動かす。移動経路の探索、戦闘、エリアの探索、
    /// 宝箱の回収、アビリティの使用（ダッシュと、必殺技の炎の範囲攻撃）を行う。
    /// 経路探索には NavMesh を使い、行動の切り替えにはシンプルなステートマシンを使っている。
    /// PlayerAI はバッチモードでの負荷テスト用。詳しくは公式のオンラインドキュメントを参照。
    /// </summary>
    [DefaultExecutionOrder(1)] // 通常の入力を上書きするため、PlayerInput より後に実行する必要がある
    public class PlayerAI : MonoBehaviour
    {
        // 非公開メンバー

        // 補足：PlayerAI はネットワーク同期をしない普通の MonoBehaviour。
        // 「人間の代わりに入力を作る」だけで、作った入力は PlayerInput に渡され、通常の操作と同じ流れで処理される。

        [SerializeField]
        private bool _runPlayerAI;                                 // true のとき AI が操作する
        [SerializeField, Tooltip("Areas the AI is allowed to explore (ordered by progression is not required)")]
        private int[] _wanderAreaIds = { 0, 1, 2, 3 };             // 探索してよいエリアの番号

        // 戦闘の設定
        [Header("Combat")]
        [SerializeField, Tooltip("Distance within which the AI breaks off exploring to fight an enemy")]
        private float _engageRange = 12f;                          // この距離内の敵とは戦う
        [SerializeField, Tooltip("How far to stay clear of our own fire AoE - the AI leaves the enemy burning in it, retreats at least this far, and only fights enemies beyond this radius")]
        private float _fireAvoidRadius = 6f;                       // 自分の炎から離れる距離
        [SerializeField, Tooltip("Seconds to keep clear of the fire AoE after casting it")]
        private float _fireDuration = 4f;                          // 炎を避け続ける時間（秒）

        // アビリティ（スキル）の設定
        [Header("Abilities")]
        [SerializeField, Tooltip("Master switch for using Dash and the ultimate ability")]
        private bool _useAbilities = true;                         // ダッシュと必殺技を使うか
        [SerializeField, Tooltip("Random delay range (seconds) between dashes while moving")]
        private Vector2 _dashInterval = new (4f, 9f);              // ダッシュの間隔（最小〜最大秒）
        [SerializeField, Tooltip("Random delay range (seconds) between ultimate casts")]
        private Vector2 _ultimateInterval = new (10f, 18f);        // 必殺技の間隔（最小〜最大秒）
        [SerializeField, Tooltip("Maximum distance to a target to cast the ultimate fire AoE")]
        private float _ultimateRange = 8f;                         // 必殺技を使う最大距離

        // 探索の設定
        [Header("Exploration")]
        [SerializeField, Range(0f, 1f), Tooltip("Chance to head to a nearby chest when choosing a new destination")]
        private float _chestVisitChance = 0.5f;                    // 宝箱へ向かう確率（0〜1）
        [SerializeField, Tooltip("Search radius for chests to visit")]
        private float _chestSearchRadius = 40f;                    // 宝箱を探す半径
        [SerializeField, Range(0f, 1f), Tooltip("Chance to head to a portal and explore the dungeon beyond it when choosing a new destination (only once the dungeon explore cooldown below has elapsed)")]
        private float _dungeonVisitChance = 0.25f;                 // ダンジョンへ向かう確率
        [SerializeField, Tooltip("Minimum distance for an exploration target so the AI travels instead of picking spots right next to it")]
        private float _minTargetDistance = 12f;                    // 探索目標の最低距離
        [SerializeField, Tooltip("Min/max distance for the fallback wander target when no spawner is reachable")]
        private Vector2 _wanderRadius = new (15f, 30f);            // 最後の手段でうろつく距離の範囲
        [SerializeField, Tooltip("Nearest areas always available to explore (so the AI always leaves the starting city)")]
        private int _baseUnlockedAreas = 3;                        // 最初から行けるエリアの数
        [SerializeField, Tooltip("Player levels needed to unlock each additional, farther area to explore")]
        private int _levelsPerAreaUnlock = 3;                      // 何レベルごとに1エリア増やすか
        [SerializeField, Tooltip("Seconds to explore a destination (e.g. a dungeon) before using a portal again, so the AI doesn't teleport straight back")]
        private float _dungeonExploreDuration = 75f;               // ポータルを再び使うまでの探索時間

        [Header("DEBUG")]
        [SerializeField]
        private bool _enableLogging;                               // true ならログを出す

        private Player _player;   // 操作するプレイヤー
        private SimpleKCC _kcc;   // プレイヤーの移動コンポーネント

        private GameplayInput _input; // AI が作る入力

        // ステート（今やっていること）の管理
        private float StateTime => Time.timeSinceLevelLoad - _stateChangeTime; // 今のステートになってからの経過秒
        private EState _state;
        private float _stateChangeTime;

        // 戦う相手の管理
        private bool TargetIsValid => _currentTarget != null && _currentTarget.Object != null && _currentTarget.Health.IsAlive; // ターゲットが存在して生きているか
        private List<Enemy> _enemies = new(124);   // 敵を探すときの作業用リスト
        private Enemy _currentTarget;              // 今戦っている敵
        private float _targetUpdateCooldown;       // ターゲットを選び直すまでの時間
        private float _enemyScanCooldown;          // 次に周囲の敵を探すまでの時間

        // 探索の管理
        private Vector3 _wanderTarget;             // 今向かっている探索目標（zero は「未定」）
        private int _homeAreaId = -1;              // 最初にいたエリア
        private readonly List<int> _areaByDistance = new(8);       // 近い順に並べたエリア番号
        private readonly List<Vector3> _spawnerTargets = new(32);  // 目標候補（敵のスポナーの位置）

        // 自分の炎（必殺技）の管理
        private Vector3 _firePosition;             // 炎を置いた位置
        private float _fireTimer;                  // 炎を避け続ける残り時間

        // ポータルの管理
        private float _portalCooldown;             // ポータルを再び使えるまでの時間
        private PortalState _portalState;          // テレポート中かどうかを調べるためのステート

        private float _lookAroundCooldown;         // 見回しを続ける残り時間

        // 経路（NavMesh で計算した道順）の管理
        private bool HasPath => _pathUpdateCooldown > 0f && _path.corners.Length > 0; // 有効な経路があるか
        private float _pathUpdateCooldown;         // 経路を計算し直すまでの時間
        private int _currentPathCorner;            // 経路の何番目の曲がり角を目指しているか
        private NavMeshPath _path;                 // 計算した経路（曲がり角の点の並び）

        // アビリティ
        // ボタン番号（1始まり）。実際の番号は CacheAbilities でプレハブの設定から決め直す
        private int _meleeButton = 1;
        private int _dashButton = 2;
        private int _ultimateButton = 3;
        private DashAbility _dashAbility;
        private SpawnEffectAbility _ultimateAbility;
        private float _dashCooldown;               // AI が次にダッシュするまでの時間
        private float _ultimateCooldown;           // AI が次に必殺技を使うまでの時間

        // 単発のアビリティボタンは短い時間押しっぱなしにする。AI は描画フレームごとに動くので、
        // こうしないと固定ティックのシミュレーション側で押下を確実に拾えない。
        private int _abilityHoldButton;
        private float _abilityHoldTime;

        // 宝箱
        private List<Chest> _chests = new(32);
        private Chest _chestTarget;

        // ポータル（ダンジョンの入口）
        private List<RemotePortal> _portals = new(16);
        private RemotePortal _portalTarget;

        // MonoBehaviour の処理

        /// <summary>
        /// Awake：作られた直後の初期化。必要な参照を集め、AI を動かすかどうかを決める。
        /// </summary>
        private void Awake()
        {
            _player = GetComponent<Player>();
            _kcc = _player.KCC;
            _path = new NavMeshPath();
            // 起動時の設定（コマンドライン引数など）で AI 実行が指定されていれば有効にする
            _runPlayerAI |= ApplicationSettings.RunPlayerAI;

            // ポータルを使う前に、しばらくは周辺を探索させる。転送されてきたばかりのプレイヤーにも
            // クールダウンを設定する（RemotePortal はプレイヤーを新しいインスタンスとして再スポーンさせるため）。
            // これで、ダンジョンに入った直後にすぐ外へテレポートし直すことがなくなる。
            _portalCooldown = _dungeonExploreDuration;

            CacheAbilities();
        }

        /// <summary>
        /// 毎フレーム、今のステートに応じて「入力」を作り、PlayerInput に渡す。
        /// </summary>
        private void Update()
        {
            // エディター上では、プレイヤーAI のオン/オフを切り替えられる（I キー）
            if (Keyboard.current != null && Keyboard.current.iKey.wasPressedThisFrame && ChatUI.IsChatActive == false)
            {
                // プレイヤーAI を切り替える
                _runPlayerAI = !_runPlayerAI;
            }

            if (_runPlayerAI == false)
            {
                // AI を再びオンにしたときは、探索先を選び直す。
                _wanderTarget = Vector3.zero;
                return;
            }

            // 自分が操作権限（StateAuthority）を持つプレイヤーだけを AI で動かす
            if (_player.HasStateAuthority == false)
                return;

            if (_player.Runner == null || _player.Runner.Exists(_player.Object) == false)
                return; // プレイヤーオブジェクトが無効

            // 最初は探索から始める
            if (_state == EState.None)
            {
                SetState(EState.Explore);
            }

            // 各種の待ち時間を、経過時間ぶん減らす
            _pathUpdateCooldown   -= Time.deltaTime;
            _targetUpdateCooldown -= Time.deltaTime;
            _enemyScanCooldown    -= Time.deltaTime;
            _dashCooldown         -= Time.deltaTime;
            _ultimateCooldown     -= Time.deltaTime;
            _portalCooldown       -= Time.deltaTime;

            // 単発の入力は毎フレーム計算し直す。
            _input.AbilityButton = 0;
            _input.Interact = false;

            // 今のステートに対応する処理を実行する
            switch (_state)
            {
                case EState.LookAround:  LookAround();  break;
                case EState.Explore:     Explore();     break;
                case EState.VisitChest:  VisitChest();  break;
                case EState.VisitPortal: VisitPortal(); break;
                case EState.AttackEnemy: AttackEnemy(); break;
            }

            // 自分の炎の範囲攻撃でダメージを受けないよう、そこから離れる。
            AvoidFire();

            // テレポート中はポータルのクールダウンを満タンに保ち、到着後（例：ダンジョン内）に
            // すぐテレポートで戻らず、まず探索するようにする。
            if (IsTeleporting())
                _portalCooldown = _dungeonExploreDuration;

            // 範囲内の宝箱やアイテムとインタラクトする。ポータルには制限をかけ、再度使う前に行き先を探索させ、
            // 近くで戦闘中に逃げ出さないようにしている。
            var interactable = _player.Desires.Interactable;
            if (interactable is Portal)
            {
                // RemotePortal はセッションをまたぐ転送を行うが、バッチモードではサポートされていない
                // （Runner を管理しているのが ConnectionManager ではなく BatchModeManager のため）。使うとボットが
                // テレポート状態のまま取り残されるので、バッチモードではリモートポータルを使わない。
                bool skipRemotePortal = interactable is RemotePortal && ApplicationSettings.IsBatchMode;

                if (skipRemotePortal == false && _portalCooldown <= 0f && EnemyWithinEngageRange() == false)
                    _input.Interact = true;
            }
            else if (interactable != null)
            {
                _input.Interact = true;
            }

            // 移動中はときどきダッシュして、マップを速く移動する。
            TryUseDash();

            // 単発のアビリティボタンが要求されたら少しの間押しっぱなしにして、
            // 固定ティックのシミュレーション側で確実に拾えるようにする（AI は描画フレームごとに動くため）。
            if (_abilityHoldTime > 0f)
            {
                _abilityHoldTime -= Time.deltaTime;
                _input.AbilityButton = _abilityHoldButton;
            }

            // 通常のプレイヤー入力を上書きする
            _player.Input.OverrideInput(_input);
        }

        // 非公開メソッド

        /// <summary>
        /// 見回しステート：その場で少し立ち止まり、時間が来たら次にやることを決める。
        /// </summary>
        private void LookAround()
        {
            // 停止
            _input.RawMoveDirection = Vector2.zero;

            _lookAroundCooldown -= Time.deltaTime;

            // 見回しの時間がまだ残っていれば待つ
            if (_lookAroundCooldown > 0f)
                return;

            // 敵が近くにいれば戦闘を優先する。
            if (GetClosestEnemy() != null)
            {
                SetState(EState.AttackEnemy);
                return;
            }

            // ときどきポータルへ向かい、その先のダンジョンを探索する。ポータルのクールダウンで制限し、
            // 再び潜る前に周辺を探索させる。リモートポータルの裏にあるセッション間転送はバッチモードでは
            // サポートされないため、バッチモードではスキップする。
            if (ApplicationSettings.IsBatchMode == false && _portalCooldown <= 0f && Random.value < _dungeonVisitChance)
            {
                _portalTarget = FindNearestPortal();
                if (_portalTarget != null)
                {
                    SetState(EState.VisitPortal);
                    return;
                }
            }

            // ときどき近くの宝箱を開けに行く。
            if (Random.value < _chestVisitChance)
            {
                _chestTarget = FindNearestChest();
                if (_chestTarget != null)
                {
                    SetState(EState.VisitChest);
                    return;
                }
            }

            // どれにも当てはまらなければ探索に戻る
            SetState(EState.Explore);
        }

        /// <summary>
        /// 遠くの探索目標（戦闘エリアにある敵のスポナー）へ移動し、途中で戦ったりアイテムを拾ったりする。
        /// これにより、AI が安全な街の中をうろうろするだけでなく、街の外へ出ていくようになる。
        /// </summary>
        private void Explore()
        {
            // 移動中に近づいてきた敵とは戦う。
            if (TryEngageNearbyEnemy())
                return;

            // 経路がなければ、目標を決めて経路を計算する
            if (HasPath == false)
            {
                if (_wanderTarget == Vector3.zero)
                {
                    _wanderTarget = GetExplorationTarget();

                    if (_wanderTarget == Vector3.zero)
                    {
                        // 今は向かう先がないので、少し待ってから再試行する。
                        SetState(EState.LookAround);
                        return;
                    }
                }

                if (CalculatePath(_wanderTarget, 8f) == false)
                {
                    // 目標にたどり着けないので、次回は別の目標を選ぶ。
                    _wanderTarget = Vector3.zero;
                    return;
                }
            }

            // 経路に沿って進む入力を作る
            Move();

            // 目的地の近くに着いたら周りを見回す（戦闘 / アイテム回収 / 新しい目標の選択）。
            // NavMesh 上に補正された目標でも到着とみなせるよう、判定の半径は広めにしている。
            if (Vector3.SqrMagnitude(_wanderTarget - _kcc.Position) < 25f)
            {
                _wanderTarget = Vector3.zero;
                SetState(EState.LookAround);
            }
        }

        /// <summary>
        /// 宝箱へ向かうステート。範囲内に入れば Update のインタラクト処理で宝箱が開けられる。
        /// </summary>
        private void VisitChest()
        {
            // 宝箱へ向かう途中で近づいてきた敵とは戦う。
            if (TryEngageNearbyEnemy())
                return;

            // 宝箱がなくなったか、すでに開いていたら中止する（宝箱は下のインタラクト処理で開けられる）。
            if (_chestTarget == null || _chestTarget.Object == null || _chestTarget.IsOpen)
            {
                SetState(EState.LookAround);
                return;
            }

            // 時間がかかりすぎたらあきらめる（例：宝箱にたどり着けない場合）。
            if (StateTime > 20f)
            {
                SetState(EState.Explore);
                return;
            }

            // 経路がなければ宝箱までの経路を計算する（計算できなければ探索へ戻る）
            if (HasPath == false)
            {
                if (CalculatePath(_chestTarget.transform.position, 5f) == false)
                {
                    SetState(EState.Explore);
                    return;
                }
            }

            Move();
        }

        /// <summary>
        /// ポータルへ移動し、その先のダンジョン（またはシーン）を探索しに行く。テレポート自体は、
        /// ポータルが範囲内に入ったときに Update 内の共通インタラクト処理で行われる。
        /// </summary>
        private void VisitPortal()
        {
            // ポータルへ向かう途中で近づいてきた敵とは戦う。
            if (TryEngageNearbyEnemy())
                return;

            // ポータルがなくなった場合、またはテレポートが始まってクールダウンが戻った場合は中止する。
            // ここから先の転送は、Update 内のポータルのインタラクト処理が進める。
            if (_portalTarget == null || _portalTarget.Object == null || _portalCooldown > 0f)
            {
                SetState(EState.LookAround);
                return;
            }

            // 時間がかかりすぎたらあきらめる（例：ポータルにたどり着けない場合）。
            if (StateTime > 30f)
            {
                SetState(EState.Explore);
                return;
            }

            // 経路がなければポータルまでの経路を計算する（計算できなければ探索へ戻る）
            if (HasPath == false)
            {
                if (CalculatePath(_portalTarget.transform.position, 5f) == false)
                {
                    SetState(EState.Explore);
                    return;
                }
            }

            Move();
        }

        /// <summary>
        /// 戦闘ステート：ターゲットの敵に近づき、近接攻撃や必殺技で攻撃する。
        /// </summary>
        private void AttackEnemy()
        {
            // 必殺技の炎の範囲攻撃を詠唱中なら、配置を最後まで済ませる。
            if (IsCastingUltimate())
            {
                UpdateUltimateCast();
                return;
            }

            // ターゲットを取得・更新する。自分の炎が燃えている間は、炎の中にいない敵を優先し、
            // 待つのではなく他の敵と戦い続けるようにする。
            if (TargetIsValid == false || _targetUpdateCooldown < 0f
                || (_fireTimer > 0f && IsInFire(_currentTarget.KCC.Position)))
            {
                _currentTarget = GetClosestEnemy(avoidFire: true);
                _targetUpdateCooldown = 2f;
            }

            if (TargetIsValid == false)
            {
                // 安全なターゲットがいない。生きている敵が自分の炎の中にしかいないなら、炎が消えるまで
                // 待ってから再び戦う。そうでなければ探索に行く。
                if (_fireTimer > 0f && GetClosestEnemy() != null)
                {
                    _input.RawMoveDirection = Vector2.zero;
                    return;
                }

                SetState(EState.Explore);
                return;
            }

            // 必殺技が発動するまで、立ち止まって狙いを定める。
            if (_abilityHoldTime > 0f && _abilityHoldButton == _ultimateButton)
            {
                _input.RawMoveDirection = Vector2.zero;
                FaceTarget();
                return;
            }

            // 経路がなければ、敵の位置までの経路を計算する
            if (HasPath == false)
            {
                if (_enableLogging)
                {
                    Debug.Log($"PlayerAI (AttackEnemy): Calculating path to enemy {_currentTarget}", _currentTarget.gameObject);
                }

                if (CalculatePath(_currentTarget.KCC.Position, 1f) == false)
                {
                    // 敵にたどり着けないので、しばらく探索する
                    SetState(EState.Explore);
                    return;
                }
            }

            // 敵に向かって進み、敵との距離を測る
            Move();

            float distanceToTarget = Vector3.Distance(_kcc.Position, _currentTarget.KCC.Position);

            // ときどき、ターゲットの足元に必殺技の炎の範囲攻撃を置く。
            if (_useAbilities && _ultimateAbility != null && _ultimateCooldown <= 0f
                && _ultimateAbility.Cooldown <= 0f && distanceToTarget < _ultimateRange)
            {
                PressAbility(_ultimateButton);
                _ultimateCooldown = Random.Range(_ultimateInterval.x, _ultimateInterval.y);
                return;
            }

            // 敵に近ければ近接攻撃する。
            if (distanceToTarget < 2f)
            {
                _input.AbilityButton = _meleeButton;
            }
        }

        /// <summary>
        /// 計算した経路に沿って移動するための入力を作る。
        /// </summary>
        private void Move()
        {
            if (_path.corners.Length < 2)
            {
                // 停止
                _input.RawMoveDirection = Vector2.zero;
                return;
            }

            // 今の曲がり角と、次の曲がり角を取り出す（範囲外なら null）。
            // Vector3? は「値がないこともある Vector3」（null 許容型）。
            Vector3? currentCorner = _path.corners.Length > _currentPathCorner ? _path.corners[_currentPathCorner] : null;
            Vector3? nextCorner = _path.corners.Length > _currentPathCorner + 1 ? _path.corners[_currentPathCorner + 1] : null;

            Vector3 lookDirection = Vector3.zero;
            if (nextCorner.HasValue)
            {
                // 次の曲がり角がある：そこへ向かう
                lookDirection = nextCorner.Value - _kcc.Position;
                lookDirection.y = 0f; // KCC の位置と NavMesh の角（経路点）との高さの差を消す

                if (lookDirection.magnitude < 1f)
                {
                    // 十分近づいたので、目標を次の曲がり角に進める
                    _currentPathCorner++;
                }
                else
                {
                    // 前進する（Vector2.up ＝ 入力の「前」）
                    _input.RawMoveDirection = Vector2.up;
                }
            }
            else if (currentCorner.HasValue)
            {
                // 最後の点（目的地）だけが残っている：近くなければ前進、近ければ止まる
                lookDirection = currentCorner.Value - _kcc.Position;
                lookDirection.y = 0f; // KCC の位置と NavMesh の角（経路点）との高さの差を消す
                _input.RawMoveDirection = lookDirection.magnitude > 1f ? Vector2.up : Vector2.zero;
            }
            else
            {
                Debug.LogError("PlayerAI (Move): Something went terribly wrong", gameObject);
            }

            if (lookDirection.magnitude > 1f)
            {
                // 移動方向は目標の経路点へまっすぐ向ける。移動は LookRotation.y を基準にした相対方向で
                // 表される（GameplayInput.GetMoveDirection を参照）ため、ここで向き（ヨー）を滑らかに補間すると、
                // 古い方向へ前進してしまい、経路点に到達できずにその周りを回り続けてしまう。見た目の振り向きは
                // 後段の LocomotionState で滑らかにしている（敵が Enemy.TryMove で行っているのと同じ方法）。
                FaceDirection(lookDirection);
            }
        }

        /// <summary>
        /// 移動中に、現在の移動方向へ定期的にダッシュする。
        /// </summary>
        private void TryUseDash()
        {
            if (_useAbilities == false || _dashAbility == null)
                return;
            if (_abilityHoldTime > 0f)
                return; // 別のアビリティをすでに発動中
            if (_input.AbilityButton != 0)
                return; // このフレームではすでにアビリティ（例：近接攻撃）が要求されている
            if (_input.RawMoveDirection == Vector2.zero)
                return; // ダッシュは移動中だけ
            if (_dashCooldown > 0f || _dashAbility.Cooldown > 0f)
                return; // AI の間隔待ち中、またはアビリティ自体のクールダウン中

            // ダッシュボタンを押し、次のダッシュまでの間隔をランダムに決める
            PressAbility(_dashButton);
            _dashCooldown = Random.Range(_dashInterval.x, _dashInterval.y);
        }

        /// <summary>
        /// プレイヤーが必殺技の狙いを定めている／配置中の状態なら true。
        /// </summary>
        private bool IsCastingUltimate()
        {
            return _useAbilities && _ultimateAbility != null && _player.StateMachine != null
                && _player.StateMachine.ActiveStateId == _ultimateAbility.StateId;
        }

        /// <summary>
        /// 必殺技の配置を行う。現在のターゲットの足元に炎の範囲攻撃を置く。
        /// </summary>
        private void UpdateUltimateCast()
        {
            // 詠唱中は発動ボタンを押し直さず、立ち止まる。
            _abilityHoldTime = 0f;
            _input.RawMoveDirection = Vector2.zero;

            // ターゲットの足元に範囲攻撃を置く。ターゲットを見失った場合はプレイヤーの少し前に置く。
            var target = TargetIsValid ? _currentTarget.KCC.Position : _kcc.Position + _kcc.TransformDirection * 3f;
            _ultimateAbility.RequestAutoPlace(target);

            // 炎が落ちる場所を覚えておき、その後はそこに近づかないようにする。
            _firePosition = target;
            _fireTimer = _fireDuration;
        }

        /// <summary>
        /// 交戦範囲内に有効な敵がいれば戦闘に切り替える。毎フレーム探索しないよう、頻度を間引いている。
        /// </summary>
        private bool TryEngageNearbyEnemy()
        {
            // 前回の探索から 0.5 秒たっていなければ探さない
            if (_enemyScanCooldown > 0f)
                return false;

            _enemyScanCooldown = 0.5f;

            // 一番近い敵が交戦範囲内（距離の2乗で比較）なら、その敵をターゲットにして戦闘へ
            var enemy = GetClosestEnemy();
            if (enemy != null && Vector3.SqrMagnitude(enemy.KCC.Position - _kcc.Position) < _engageRange * _engageRange)
            {
                _currentTarget = enemy;
                SetState(EState.AttackEnemy);
                return true;
            }

            return false;
        }

        /// <summary>
        /// 探索半径の中で、まだ開いていない一番近い宝箱を探す。
        /// </summary>
        private Chest FindNearestChest()
        {
            // Runner.GetAllBehaviours：このセッションにある指定の型のネットワークコンポーネントをすべて集める
            _chests.Clear();
            _player.Runner.GetAllBehaviours(_chests);

            // 探索半径より近いものだけを候補にする（最初の基準 ＝ 探索半径）
            Chest bestChest = null;
            float bestSqrDistance = _chestSearchRadius * _chestSearchRadius;

            for (int i = 0; i < _chests.Count; i++)
            {
                var chest = _chests[i];

                // 無効な宝箱や、すでに開いている宝箱は飛ばす
                if (chest == null || chest.Object == null || chest.IsOpen)
                    continue;

                // これまでで一番近ければ記録する
                float sqrDistance = Vector3.SqrMagnitude(chest.transform.position - _kcc.Position);
                if (sqrDistance < bestSqrDistance)
                {
                    bestChest = chest;
                    bestSqrDistance = sqrDistance;
                }
            }

            return bestChest;
        }

        /// <summary>
        /// 使用可能な一番近いポータル（ダンジョンの入口／シーンの移動先）を探す。
        /// </summary>
        private RemotePortal FindNearestPortal()
        {
            // セッション内のすべてのリモートポータルを集める
            _portals.Clear();
            _player.Runner.GetAllBehaviours(_portals);

            RemotePortal bestPortal = null;
            float bestSqrDistance = float.MaxValue;

            for (int i = 0; i < _portals.Count; i++)
            {
                var portal = _portals[i];

                // 無効なポータルや、行き先のシーン名が設定されていないポータルは飛ばす
                if (portal == null || portal.Object == null || portal.TargetSceneName.HasValue() == false)
                    continue;

                // これまでで一番近ければ記録する
                float sqrDistance = Vector3.SqrMagnitude(portal.transform.position - _kcc.Position);
                if (sqrDistance < bestSqrDistance)
                {
                    bestPortal = portal;
                    bestSqrDistance = sqrDistance;
                }
            }

            return bestPortal;
        }

        /// <summary>
        /// 遠くの探索目標を選ぶ。近いエリアから選んだ敵のスポナー（戦闘エリアにあり、安全な街の中にはない）を優先する。
        /// 選べるエリアの数はプレイヤーのレベルとともに増えるので、レベル1になったばかりのプレイヤーはスタート地点の近くにとどまり、
        /// Wasteland（荒野）のような遠くのエリアへ走っていくことはない。
        /// 適当な目標が見つからなければゼロを返す。
        /// </summary>
        private Vector3 GetExplorationTarget()
        {
            // 最初にいたエリアを覚えておく。探索はここから外側へ広げていく。
            if (_homeAreaId < 0 && _player.AreaId >= 0)
                _homeAreaId = _player.AreaId;

            // 基準にするエリア（最初のエリア。まだ決まっていなければ今のエリア）を取得する
            var areaManager = _player.Context.AreaManager;
            int homeAreaId = _homeAreaId >= 0 ? _homeAreaId : _player.AreaId;
            var homeArea = areaManager.GetArea(homeAreaId);

            // 徘徊するエリアを、最初のエリアからの距離順に並べる。
            _areaByDistance.Clear();
            _areaByDistance.AddRange(_wanderAreaIds);

            if (homeArea != null)
            {
                // ラムダ式 (a, b) => {...} で並べ方を指定する：基準エリアまでの距離（2乗）が小さい順
                var homePosition = homeArea.transform.position;
                _areaByDistance.Sort((a, b) =>
                {
                    var areaA = areaManager.GetArea(a);
                    var areaB = areaManager.GetArea(b);
                    float sqrA = areaA != null ? (areaA.transform.position - homePosition).sqrMagnitude : float.MaxValue;
                    float sqrB = areaB != null ? (areaB.transform.position - homePosition).sqrMagnitude : float.MaxValue;
                    return sqrA.CompareTo(sqrB);
                });
            }

            // 近いエリアは常に選べる。遠いエリアはプレイヤーのレベルが上がると解放される。
            int unlocked = Mathf.Clamp(_baseUnlockedAreas + _player.Level / Mathf.Max(1, _levelsPerAreaUnlock), _baseUnlockedAreas, _areaByDistance.Count);

            float minSqr = _minTargetDistance * _minTargetDistance;

            // 解放されたエリアの中から、移動する価値がある程度に遠い敵のスポナーを集める。
            _spawnerTargets.Clear();
            for (int i = 0; i < unlocked; i++)
            {
                var area = areaManager.GetArea(_areaByDistance[i]);
                if (area == null)
                    continue;

                var spawners = area.EnemySpawners;
                for (int s = 0; s < spawners.Length; s++)
                {
                    var position = spawners[s].transform.position;
                    if (Vector3.SqrMagnitude(position - _kcc.Position) > minSqr)
                        _spawnerTargets.Add(position);
                }
            }

            // 候補があれば、その中からランダムに1つ選ぶ
            if (_spawnerTargets.Count > 0)
                return _spawnerTargets[Random.Range(0, _spawnerTargets.Count)];

            // 向かう価値のあるスポナーがない（例：安全な街の中にいる）場合は、解放済みのエリアのうち
            // 十分に遠いエリアの中心へ向かい、とにかく街を出るようにする。
            for (int i = 0; i < unlocked; i++)
            {
                var area = areaManager.GetArea(_areaByDistance[i]);
                if (area == null)
                    continue;

                var position = area.transform.position;
                if (Vector3.SqrMagnitude(position - _kcc.Position) > minSqr)
                    return position;
            }

            // 最後の手段：見通しの利く範囲で、遠くのランダムな位置を選ぶ。
            var losTarget = AIUtility.RandomLineOfSightPosition(transform.position, _wanderRadius.x, _wanderRadius.y);
            AIUtility.SnapToNavMesh(ref losTarget, 3f);
            if (Vector3.SqrMagnitude(losTarget - _kcc.Position) > minSqr)
                return losTarget;

            return Vector3.zero;
        }

        /// <summary>
        /// 自分の必殺技の炎（術者自身にもダメージがある）に入らないよう、プレイヤーを遠ざける。
        /// </summary>
        private void AvoidFire()
        {
            if (_fireTimer <= 0f)
                return;

            // 詠唱中は動かない。
            if (IsCastingUltimate())
                return;

            _fireTimer -= Time.deltaTime;

            // 炎の中心から自分へ向かう水平方向のベクトル（この向きに進めば炎から離れられる）
            var fromFire = _kcc.Position - _firePosition;
            fromFire.y = 0f;

            // 実際に炎の中に立っているときだけ介入する。まっすぐ炎の外へ出て、逃げている間は攻撃しない。
            // それ以外は通常の戦闘を続けさせ、近くの他の敵と戦えるようにする
            // （炎の中に立っている敵だけはターゲットにしない）。
            if (fromFire.magnitude < _fireAvoidRadius)
            {
                if (fromFire.sqrMagnitude > 0.01f)
                    FaceDirection(fromFire);

                _input.RawMoveDirection = Vector2.up;
                _input.AbilityButton = 0;
            }
        }

        /// <summary>
        /// 指定した位置が、発動中の自分の炎の範囲内なら true。炎のすぐ外にいる敵は攻撃してよいが、
        /// 炎の中に立っている敵だけは対象外にする（近接攻撃すると自分も炎に入ってしまうため）。
        /// </summary>
        private bool IsInFire(Vector3 position)
        {
            // 炎が消えていれば範囲外
            if (_fireTimer <= 0f)
                return false;

            // 高さを無視した水平距離で、炎の半径より内側かを調べる
            var delta = position - _firePosition;
            delta.y = 0f;

            return delta.sqrMagnitude < _fireAvoidRadius * _fireAvoidRadius;
        }

        /// <summary>
        /// プレイヤーがポータルでテレポート中なら true。
        /// </summary>
        private bool IsTeleporting()
        {
            if (_player.StateMachine == null)
                return false;

            // テレポート用のステートを一度だけ探して覚えておく
            if (_portalState == null)
                _portalState = _player.StateMachine.GetState<PortalState>();

            // 今動いているステートがテレポート用のステートなら、テレポート中
            return _portalState != null && _player.StateMachine.ActiveStateId == _portalState.StateId;
        }

        /// <summary>
        /// 交戦範囲内に有効な敵がいれば true。
        /// </summary>
        private bool EnemyWithinEngageRange()
        {
            var enemy = GetClosestEnemy();
            return enemy != null && Vector3.SqrMagnitude(enemy.KCC.Position - _kcc.Position) < _engageRange * _engageRange;
        }

        /// <summary>
        /// 現在のエリアで一番近い有効な敵を探す。現在のターゲットを優先する。
        /// </summary>
        private Enemy GetClosestEnemy(bool avoidFire = false)
        {
            // セッション内のすべての敵を集める
            // （関心範囲の外の敵は同期されていないので、ここには含まれない）
            _enemies.Clear();
            _player.Runner.GetAllBehaviours(_enemies);

            Enemy bestEnemy = null;
            float bestSqrDistance = float.MaxValue;

            for (int i = 0; i < _enemies.Count; i++)
            {
                var enemy = _enemies[i];

                // 死んでいる敵、別のエリアにいる敵は対象外
                if (enemy.Health.IsAlive == false)
                    continue;
                if (enemy.AreaId != _player.AreaId)
                    continue;
                if (avoidFire && IsInFire(enemy.KCC.Position))
                    continue; // 自分の炎の中に立っている敵とは戦わない

                float sqrDistance = (enemy.KCC.Position - _kcc.Position).sqrMagnitude;

                if (enemy == _currentTarget)
                {
                    // ターゲットが頻繁に切り替わらないよう、現在の敵を優先する。
                    sqrDistance -= 4f;
                }

                // これまでで一番近ければ記録する
                if (sqrDistance < bestSqrDistance)
                {
                    bestEnemy = enemy;
                    bestSqrDistance = sqrDistance;
                }
            }

            return bestEnemy;
        }

        /// <summary>
        /// 現在のターゲットの方を向く（その場で詠唱しているときに使う）。
        /// </summary>
        private void FaceTarget()
        {
            if (TargetIsValid == false)
                return;

            var direction = _currentTarget.KCC.Position - _kcc.Position;
            direction.y = 0f;

            if (direction.sqrMagnitude > 0.01f)
            {
                FaceDirection(direction);
            }
        }

        /// <summary>
        /// 移動／視点の入力を、水平なワールド方向へ向ける。
        /// </summary>
        private void FaceDirection(Vector3 direction)
        {
            // 方向ベクトルから左右の角度（ヨー）を求め、上下の角度は制限の中間にする
            var lookAngleLimit = _player.Input.LookAngleLimit;
            float yaw = Quaternion.LookRotation(direction).eulerAngles.y;
            _input.LookRotation = new Vector2((lookAngleLimit.x + lookAngleLimit.y) * 0.5f, yaw);
        }

        /// <summary>
        /// 単発のアビリティ押下を要求する。シミュレーション側で拾えるよう、少しの間押しっぱなしにする。
        /// </summary>
        private void PressAbility(int button)
        {
            // 0.2 秒間、このボタンを押し続けている扱いにする（Update で毎フレーム入力に入れる）
            _abilityHoldButton = button;
            _abilityHoldTime = 0.2f;
        }

        /// <summary>
        /// 目的地までの NavMesh 経路を計算する。始点と終点の両方が有効な位置になるよう補正する。
        /// </summary>
        private bool CalculatePath(Vector3 destination, float pathUpdateCooldown)
        {
            // 前の経路を捨てる
            StopMovement();

            // 目的地を NavMesh 上に補正する
            if (AIUtility.SnapToNavMesh(ref destination, 10f) == false)
            {
                Debug.LogError($"PlayerAI: Destination {destination} is not close to the NavMesh.");
                return false;
            }

            var startPosition = _kcc.Position;

            // プレイヤーの位置を NavMesh 上に補正する
            if (AIUtility.SnapToNavMesh(ref startPosition, 10f) == false)
            {
                Debug.LogError($"PlayerAI: Player position {startPosition} is not close to the NavMesh.");
                return false;
            }

            // NavMesh で経路を計算する（結果は _path に入る）
            if (NavMesh.CalculatePath(startPosition, destination, NavMesh.AllAreas, _path) == false)
                return false;

            // 目的地まで完全につながっていない経路（途中までしか行けない）は失敗扱い
            if (_path.status != NavMeshPathStatus.PathComplete)
            {
                Debug.LogWarning($"PlayerAI: Path is only partial (from:{startPosition} to:{destination}", gameObject);
                return false;
            }

            // 経路の有効期限を設定する（期限が切れたら HasPath が false になり、計算し直される）
            _pathUpdateCooldown = pathUpdateCooldown;
            return true;
        }

        /// <summary>
        /// 今の経路を破棄して、移動をやめる。
        /// </summary>
        private void StopMovement()
        {
            // 経路を無効にする
            _path.ClearCorners();
            _pathUpdateCooldown = 0f;
            _currentPathCorner = 0;
        }

        /// <summary>
        /// アビリティの参照と、それぞれの入力ボタンを種類ごとにキャッシュする。
        /// これにより、プレハブ上のアビリティ配列の並び順に依存しなくなる。
        /// </summary>
        private void CacheAbilities()
        {
            var abilities = _player.Abilities;
            if (abilities == null)
                return;

            // アビリティの種類を見て、それぞれのボタン番号（配列の位置＋1）を記録する。
            // case DashAbility dash: は「DashAbility 型なら dash という名前で受け取る」という書き方（型パターン）。
            for (int i = 0; i < abilities.Length; i++)
            {
                switch (abilities[i])
                {
                    case MeleeAbility:
                        _meleeButton = i + 1;
                        break;
                    case DashAbility dash:
                        _dashAbility = dash;
                        _dashButton = i + 1;
                        break;
                    case SpawnEffectAbility ultimate:
                        _ultimateAbility = ultimate;
                        _ultimateButton = i + 1;
                        break;
                }
            }
        }

        /// <summary>
        /// AI のステートを切り替え、関連する変数をリセットする
        /// </summary>
        private void SetState(EState state)
        {
            // 同じステートへの切り替えは無視する
            if (state == _state)
                return;

            if (_enableLogging)
            {
                Debug.Log($"PlayerAI ({_player.Runner.LocalPlayer}): Changed state to {state}", _player.gameObject);
            }

            // ステートと、切り替えた時刻を記録する
            _state = state;
            _stateChangeTime = Time.timeSinceLevelLoad;

            // 前のステートの経路は捨てる
            StopMovement();

            // 次の Explore（探索）の処理で、新しい探索目標を選ぶ。
            _wanderTarget = Vector3.zero;
            _input.AbilityButton = 0;

            // 見回しは 2〜10 秒のランダムな時間続ける
            if (state == EState.LookAround)
            {
                _lookAroundCooldown = Random.Range(2f, 10f);
            }
        }

        // データ構造

        /// <summary>
        /// AI が取りうるステートの一覧
        /// </summary>
        private enum EState
        {
            None,        // まだ何もしていない（開始前）
            LookAround,  // その場で見回して、次の行動を決める
            Explore,     // 遠くの探索目標へ移動する
            VisitChest,  // 宝箱へ向かう
            VisitPortal, // ポータルへ向かう
            AttackEnemy, // 敵と戦う
        }
    }
}
