using Fusion;
using Fusion.Addons.Drawing;
using UnityEngine;
using UnityEngine.AI;

namespace FusionCasualMMO
{
    /// <summary>
    /// 敵AIの行動やターゲット情報を保持し、ネットワーク同期される状態コンテナ（ブラックボード）。
    /// bool 値はビット単位のフラグにまとめて、効率よくネットワーク同期する。
    /// </summary>
    // INetworkStruct：[Networked] で同期できる構造体の印。中身は決まった大きさの値型（int, float など）だけにする必要がある。
    public struct Blackboard : INetworkStruct
    {
        // 3つの bool を、1バイト（_flags）の0〜2ビット目に詰めて保存する（通信量の節約）
        public bool              AtDestination     { get { return _flags.IsBitSet(0); } set { _flags.SetBit(0, value); } } // 目的地に着いているか
        public bool              InAttackRange     { get { return _flags.IsBitSet(1); } set { _flags.SetBit(1, value); } } // 攻撃が届く距離にターゲットがいるか
        public bool              HasLineOfSight    { get { return _flags.IsBitSet(2); } set { _flags.SetBit(2, value); } } // ターゲットが見えているか（間に壁がない）

        // Vector3Compressed：精度を少し落として小さくした Vector3（通信量の節約）
        public Vector3Compressed SpawnPosition;  // 生まれた位置（ここに帰る）
        public Vector3Compressed Destination;    // 向かう目的地
        public float             Rotation;       // 目的地で向く角度（0 なら指定なし）

        public NetworkId         Target;         // 狙っている相手のネットワークID
        public float             Fear;           // 恐怖度（高いと逃げる）

        private byte _flags;                     // 上の bool をまとめたビットフラグ
    }

    /// <summary>
    /// ネットワーク同期される敵エージェント。レベルの動的な調整と NavMesh による移動を行う。
    /// 主な機能：
    /// - エリアに応じたレベル調整と、それに合わせたHPの調整
    /// - 移動とターゲット情報のネットワーク同期
    /// - 細かく制御するための、ステートマシンの手動更新
    /// - 処理を複数のクライアントに分散させるための、権限（Authority）の自動管理
    /// </summary>
    // Agent を継承（HP・移動・センサーなどの共通機能を持つ）。
    // IStateAuthorityChanged：権限の持ち主が変わったときに通知を受ける。
    public class Enemy : Agent, IStateAuthorityChanged
    {
        // 公開メンバー

        // [Networked] な構造体は ref（参照）で返す。こうすると Blackboard.Target = … のように直接書き換えられる。
        // MakeRef<Blackboard>()：ネットワークバッファ上の Blackboard への参照を作る Fusion のメソッド。
        [Networked]
        public ref Blackboard Blackboard      => ref MakeRef<Blackboard>();
        [Networked]
        public NetworkId      SpawnerId       { get; set; }   // この敵を生んだスポナーのID
        [Networked]
        public int            BaseLevel       { get; set; }   // 基本レベル（スポナーが決める）
        [Networked]
        public int            AreaLevel       { get; set; }   // エリアの人数による追加レベル

        public NavMeshAgent   NavMeshAgent    => _navMeshAgent;
        public int            KillXP          => _killXP;     // 倒したときにもらえる経験値
        public override int   Level           => BaseLevel + AreaLevel; // 実際のレベル ＝ 基本 ＋ エリア

        public bool           DebugLog        { get => _debugLog; set => _debugLog = value; }
        public bool           DebugDraw       { get => _debugDraw; set => _debugDraw = value; }

        // 非公開メンバー

        [SerializeField]
        private NavMeshAgent _navMeshAgent;    // Unity の経路探索コンポーネント（道順を計算するのに使う）
        [SerializeField]
        private float _attackRange = 1f;       // 攻撃が届く距離
        [SerializeField][PluginCodeExportSettings(PluginExportOptions.Export)]
        private int _killXP = 10;

        [Header("DEBUG")]
        [SerializeField]
        private bool _debugLog = false;
        [SerializeField]
        private bool _debugDraw = false;

        private int _lastDespawnRequest;       // 最後にデスポーンを要求したティック
        private Vector3 _lastNavMeshDestination; // 最後に NavMeshAgent に設定した目的地

        // 公開メソッド

        /// <summary>
        /// 敵の移動を止め、NavMesh の状態を更新する。
        /// 停止時に向きを維持するかクリアするかを選べる。
        /// </summary>
        public void StopMovement(bool clearRotation = false)
        {
            if (Blackboard.AtDestination == false)
            {
                PrintDebugMessage("Stop Movement");
            }

            // 目的地をクリアする
            // （目的地を今の位置にして「着いた」ことにする）
            Blackboard.Destination = KCC.Position;
            Blackboard.AtDestination = true;

            // 経路探索をクリアする
            NavMeshAgent.isStopped = true;
            NavMeshAgent.nextPosition = KCC.Position;
            NavMeshAgent.destination = KCC.Position;

            // 向きもクリアするなら、今向いている角度を記録する
            if (clearRotation)
            {
                Blackboard.Rotation = KCC.TransformRotation.eulerAngles.y;
            }
        }

        /// <summary>
        /// エリアに応じて敵のレベルを更新し、HPを比例して調整する。
        /// 新しいレベルで最大HPが変わっても、現在のHPの割合は維持する。
        /// </summary>
        public void AdjustAreaLevel(int areaLevel)
        {
            // 変化がなければ何もしない
            if (areaLevel == AreaLevel)
                return;

            // 今のHPの割合（0〜1）を覚えておく
            float previousHealthProgress = Health.CurrentHealth / (float)Health.MaxHealth;

            AreaLevel = areaLevel;

            // レベルは敵の最大HPに影響する。HPをスケーリングすることで、
            // 敵のレベルが変わってもHPの残り割合は同じに保たれる。
            Health.SetHealth(Mathf.CeilToInt(previousHealthProgress * Health.MaxHealth));

            PrintDebugMessage($"Level set to {Level}");
        }

        // NetworkBehaviour の処理

        /// <summary>
        /// Spawned：ネットワーク上に生成されたときに呼ばれる（Start のネットワーク版）。
        /// </summary>
        public override void Spawned()
        {
            // 親クラス（Agent）の Spawned も実行する
            base.Spawned();

            // ネットワーク同期した移動を行うため、NavMeshAgent による自動更新を無効にする
            // （NavMeshAgent は「道順の計算」だけに使い、実際の移動は KCC で行う）
            NavMeshAgent.updatePosition = false;
            NavMeshAgent.updateRotation = false;
            NavMeshAgent.Warp(transform.position);

            if (HasStateAuthority)
            {
                // 生成した人（スポナーの権限者）が初期値を設定する
                StopMovement();
                Blackboard.SpawnPosition = transform.position;

                // すぐに権限を手放す。
                // 敵の制御権は、必ず誰かが明示的に取得（Claim）する必要がある。
                Object.ReleaseStateAuthority();
            }

            if (StateMachineController != null)
            {
                // 全員のステートマシンは手動で更新する。
                // こうすることで、更新のタイミング（ブラックボードの更新後、生存中のみ、など）を細かく制御できる。
                StateMachineController.SetManualUpdate(true);
            }
        }

        /// <summary>
        /// FixedUpdateNetwork：ティックごとに呼ばれる。敵の判断と移動を行う。
        /// sealed：派生クラス（MeleeEnemy など）ではこのメソッドを上書きできない。代わりに OnEnemyUpdate を使う。
        /// 補足：FixedUpdateNetwork は基本的に権限を持つ人（とシミュレーションする人）だけで実行される。
        /// </summary>
        public override sealed void FixedUpdateNetwork()
        {
            // 親クラス（Agent）の処理：落下チェック
            base.FixedUpdateNetwork();

            // 死んでいる間は当たり判定・移動を止める
            KCC.SetActive(Health.IsAlive);

            // 死亡後の待ち時間が終わったら、消去する
            if (Health.IsFinished)
            {
                TryDespawn();
                return;
            }

            if (Health.IsAlive == false)
                return;

            if (Health.IsFrozen)
            {
                if (NavMeshAgent.isOnNavMesh)
                    NavMeshAgent.isStopped = true;
                KCC.SetActive(false);
                return;
            }

            // レベルの調整と、センサーによる周囲の確認
            UpdateAreaLevel();
            ProcessSensors();

            // ターゲットが攻撃の届く距離にいるかを調べる
            var target = Runner.FindObject(Blackboard.Target);
            if (target != null)
            {
                Blackboard.InAttackRange = Vector3.SqrMagnitude(target.transform.position - KCC.Position) < _attackRange * _attackRange;
            }
            else
            {
                // ターゲットが無効になった
                Blackboard.Target = default;
                Blackboard.InAttackRange = false;
                Blackboard.HasLineOfSight = false;
            }

            // 敵の種類ごとの追加処理（派生クラスで中身を書く）
            OnEnemyUpdate();

            // ステートマシン（FSM）を1ティック進める：今のステートに応じて次の行動を決める
            StateMachineController.ManualFixedUpdate();

            // 経路を確認してから、実際に移動する
            ValidatePathfinding();
            TryMove();
        }

        /// <summary>
        /// Render：毎フレーム呼ばれる見た目の更新（全員で実行される）。
        /// </summary>
        public override void Render()
        {
            base.Render();

            // ステートマシンの見た目の処理（アニメーションなど）
            StateMachineController.ManualRender();

            // 実際の移動速度をアニメーターに渡す（0.2 秒かけてなめらかに変化させる）
            Animator.SetFloat(AnimatorId.Speed, KCC.RealSpeed, 0.2f, Time.deltaTime);

            // デバッグ表示：この敵の権限を持っているプレイヤーと線で結ぶ
            if (_debugDraw && (HasStateAuthority || NetworkRunner.Instances.Count < 2))
            {
                var playerObject = Runner.GetPlayerObject(Object.StateAuthority);
                if (playerObject != null)
                {
                    Draw.Line(transform.position + Vector3.up, playerObject.transform.position + Vector3.up, Color.magenta);
                }
            }
        }

        // MonoBehaviour の処理

        /// <summary>
        /// 無効になったときに呼ばれる。
        /// </summary>
        private void OnDisable()
        {
            // 敵の Transform を強制的に初期状態に戻す。
            // 復活アニメーションを開始した直後にオブジェクトが無効化されると Transform の状態が壊れる問題への対策。
            Animator.transform.localPosition = Vector3.zero;
            Animator.transform.localScale    = Vector3.one;
        }

        // IStateAuthorityChanged の実装

        /// <summary>
        /// この敵の権限の持ち主が変わったときに呼ばれる。
        /// </summary>
        void IStateAuthorityChanged.StateAuthorityChanged()
        {
            if (HasStateAuthority)
            {
                // 自分が新しく権限を得た：これから自分が動かすので
                // NavMeshAgent を現在位置に合わせる
                NavMeshAgent.nextPosition = KCC.Position;
            }
            else
            {
                // 権限を失った：もう自分は動かさないので
                if (NavMeshAgent.isOnNavMesh)
                {
                    // NavMeshAgent の処理を止める
                    NavMeshAgent.isStopped = true;
                }
            }
        }

        // 派生クラス向けメソッド

        /// <summary>
        /// 敵の種類ごとの追加処理を書くためのメソッド。virtual なので派生クラスで override して使う。
        /// </summary>
        protected virtual void OnEnemyUpdate() {}

        // 非公開メソッド

        /// <summary>
        /// NavMeshAgent の位置・向きと、実際の位置・向きがずれないようにする。
        /// 部分的な経路や無効な位置といった特殊なケースにも対応する。
        /// </summary>
        private void ValidatePathfinding()
        {
            var dirToDestination = Blackboard.Destination - KCC.Position;
            dirToDestination.y = 0f; // 高さ（Y）の差を消す

            // すでに目的地に着いているか確認する
            if (dirToDestination.sqrMagnitude < 0.1f)
            {
                StopMovement();
                return;
            }

            // NavMeshAgent の位置と、実際の敵の位置との差
            var dirToAgent = NavMeshAgent.nextPosition - KCC.Position;
            dirToAgent.y = 0f;

            // NavMeshAgent が敵本体から離れすぎているので、敵の位置へ戻す
            if (Vector3.SqrMagnitude(dirToAgent) > 1f)
            {
                // 不具合を避けるため、NavMeshAgent は本体の位置より少し前方に合わせる
                var offset = dirToAgent.normalized * 0.2f;
                NavMeshAgent.nextPosition = new Vector3(KCC.Position.x, NavMeshAgent.nextPosition.y, KCC.Position.z) + offset;
                return;
            }

            // ブラックボードの目的地と、NavMeshAgent に設定済みの目的地が違うか調べる
            var destinationsDiff = Blackboard.Destination - NavMeshAgent.destination;
            destinationsDiff.y = 0f;

            // 目的地が変わった：新しい経路を計算する
            if (Vector3.SqrMagnitude(destinationsDiff) > 0.1f)
            {
                if (NavMeshAgent.pathStatus == NavMeshPathStatus.PathPartial && _lastNavMeshDestination != NavMeshAgent.destination)
                {
                    PrintDebugMessage($"Path status {NavMeshAgent.pathStatus}, destination changed from {(Vector3)Blackboard.Destination} to {NavMeshAgent.destination}");

                    // 経路が途中までしかないが、それで受け入れる
                    Blackboard.Destination = NavMeshAgent.destination;

                    // 部分経路を受け入れるのは1回だけにするため、最後の NavMesh 目的地を更新する
                    _lastNavMeshDestination = NavMeshAgent.destination;
                    return;
                }

                var destination = (Vector3)Blackboard.Destination;

                // 目的地が NavMesh（歩ける地面）から遠すぎるなら、移動をあきらめる
                if (AIUtility.SnapToNavMesh(ref destination, 2f) == false)
                {
                    PrintDebugMessage($"Enemy {gameObject.name}: Target destination {destination} is too far from NavMesh", gameObject);
                    StopMovement();
                    return;
                }

                // 目的地を補正する（NavMesh 上にある必要がある）
                Blackboard.Destination = destination;
                _lastNavMeshDestination = destination;

                // まだ NavMesh 上にいなければ、敵を NavMesh 上に合わせてみる
                if (NavMeshAgent.isOnNavMesh == false)
                {
                    PrintDebugMessage("Trying to snap enemy to NavMesh.");

                    var navMeshAgentPosition = NavMeshAgent.nextPosition;

                    if (AIUtility.SnapToNavMesh(ref navMeshAgentPosition, 2f) == false)
                    {
                        PrintDebugMessage($"NavMeshAgent position {navMeshAgentPosition} is too far from NavMesh", true);
                        StopMovement();
                        return;
                    }

                    // 敵本体と NavMeshAgent を、NavMesh 上の位置へ移す
                    KCC.SetPosition(navMeshAgentPosition);
                    NavMeshAgent.nextPosition = navMeshAgentPosition;
                }

                PrintDebugMessage($"Calculating new path. NavMeshAgent.nextPosition:{NavMeshAgent.nextPosition}, KCC.Position:{KCC.Position}, new destination on NavMesh {destination} (desired destination {(Vector3)Blackboard.Destination})");

                // NavMeshAgent に目的地を設定して、経路の計算を始めさせる
                if (NavMeshAgent.SetDestination(Blackboard.Destination) == false)
                {
                    StopMovement();
                    return;
                }
            }

            // 移動中にする
            Blackboard.AtDestination = false;
            NavMeshAgent.isStopped = false;

            // 経路を計算中なら、結果が出るまで待つ
            if (NavMeshAgent.pathPending)
                return;

            // 経路が見つからなかったら止まる
            if (NavMeshAgent.pathStatus == NavMeshPathStatus.PathInvalid)
            {
                Debug.LogError($"Enemy {gameObject.name}: Path not found. NavMeshAgent.nextPosition:{NavMeshAgent.nextPosition}, NavMeshAgent.destination:{NavMeshAgent.destination}, KCC.Position:{KCC.Position}, Blackboard.Destination:{(Vector3)Blackboard.Destination}.", gameObject);
                StopMovement();
            }
        }

        /// <summary>
        /// NavMeshAgent が目指す位置へ、敵を滑らかに移動させる。
        /// 向きの補間と速度の制限も行う。
        /// </summary>
        private void TryMove()
        {
            // NavMeshAgent（の次の位置）へ向かう水平方向
            var lookRotation = KCC.LookRotation;
            var dirToAgent = NavMeshAgent.nextPosition - KCC.Position;
            dirToAgent.y = 0f;

            // 向く方向を決める：NavMeshAgent の方向、それがなければ NavMeshAgent が進みたい方向
            var lookDirection = dirToAgent == Vector3.zero ? NavMeshAgent.desiredVelocity : dirToAgent;
            if (lookDirection != Vector3.zero)
            {
                lookRotation = Quaternion.LookRotation(lookDirection);
            }
            else if (Blackboard.AtDestination && Blackboard.Rotation != 0f)
            {
                // 目的地に着いているときは、ブラックボードの値で向きを制御できる
                lookRotation = Quaternion.Euler(0f, Blackboard.Rotation, 0f);
            }

            // 今の向きから目標の向きへ、少しずつ回す（Lerp＝線形補間）
            KCC.SetLookRotation(Quaternion.Lerp(KCC.LookRotation, lookRotation, Runner.DeltaTime * 8f));

            if (dirToAgent != Vector3.zero)
            {
                // 距離で割って、長さ1の方向ベクトルにする
                float distance = dirToAgent.magnitude;
                dirToAgent /= distance;

                // 速度を NavMeshAgent.speed までに制限する。（何かの不具合で）移動速度が大きすぎると
                // パフォーマンスが非常に悪くなるため。
                // （1ティックで distance だけ進むには、速度 ＝ 距離 × 1秒あたりのティック数）
                float speed = distance * Runner.TickRate;
                KCC.Move(Mathf.Min(speed, NavMeshAgent.speed) * dirToAgent);
            }
            else
            {
                // 移動しない場合でも Move を呼んでおく。こうすることで、例えばキャラクターが落下できる
                KCC.Move(Vector3.zero);
            }
        }

        /// <summary>
        /// 後片付けを正しく行うため、元のスポナーを通して消去（デスポーン）を試みる。
        /// スポナーが一時的に使えない場合は、定期的に再試行する。
        /// </summary>
        private void TryDespawn()
        {
            // スポナーから生まれていない敵は、そのまま消去する
            if (SpawnerId.IsValid == false)
            {
                Runner.Despawn(Object);
                return;
            }

            // 1秒ごとにデスポーンを要求する
            // （TickRate＝1秒あたりのティック数。前回から TickRate ティック以上たったら）
            if (_lastDespawnRequest + Runner.TickRate < Runner.Tick)
            {
                // スポナーを探し、「この敵を一覧から消してよいか」を尋ねる。OK なら消去する
                var spawnerObject = Runner.FindObject(SpawnerId);
                if (spawnerObject != null)
                {
                    var spawner = spawnerObject.GetComponent<EnemySpawner>();
                    if (spawner.RequestDespawn(Object.Id))
                    {
                        Runner.Despawn(Object);
                        return;
                    }
                }

                _lastDespawnRequest = Runner.Tick;
            }
        }

        /// <summary>
        /// 戦闘中でなければ、現在いるエリアに応じて敵のレベルを更新する。
        /// </summary>
        private void UpdateAreaLevel()
        {
            if (Area == null)
                return;

            if (Blackboard.InAttackRange)
                return; // 戦闘中の敵はレベルを変えない

            AdjustAreaLevel(Area.Level);
        }

        // デバッグ用

        /// <summary>
        /// シーンビューに、目的地（赤）と NavMeshAgent の位置（緑）を描く。
        /// </summary>
        private void OnDrawGizmos()
        {
            if (Application.isPlaying == false)
                return;

            if (!IsNetworkSpawned || Object == null || !Object.IsValid)
                return; // 敵がまだスポーンしていない

            // 移動中なら、目的地までの線と球を赤で描く
            if (Blackboard.AtDestination == false)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawLine(transform.position, Blackboard.Destination);
                Gizmos.DrawSphere(Blackboard.Destination, 0.5f);
            }

            // NavMeshAgent が動いているなら、次の位置を緑で描く
            if (NavMeshAgent.isOnNavMesh == true && NavMeshAgent.isStopped == false)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawLine(transform.position, NavMeshAgent.nextPosition);
                Gizmos.DrawSphere(NavMeshAgent.nextPosition, 0.1f);
            }
        }

        /// <summary>
        /// デバッグ用のメッセージを出す。
        /// [Conditional("UNITY_EDITOR")]：エディター以外のビルドでは、このメソッドの呼び出し自体が消える。
        /// </summary>
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private void PrintDebugMessage(string message, bool warning = false)
        {
            // ログが無効で、警告でもなければ何もしない
            if (_debugLog == false && warning == false)
                return;

            if (warning)
            {
                Debug.LogWarning($"Enemy {gameObject.name}: {message}", gameObject);
            }
            else
            {
                Debug.Log($"Enemy {gameObject.name}: {message}", gameObject);
            }
        }
    }
}
