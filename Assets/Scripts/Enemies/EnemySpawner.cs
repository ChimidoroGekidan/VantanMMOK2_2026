using System.Linq;
using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// ワールドのエリア内に敵を出現（スポーン）させる。プレイヤー数に応じて出現数を調整する。
    /// 出現のクールダウンや敵の数を管理し、ネットワーク全体で出現と消去が同期されるようにする。
    /// </summary>
    // 補足：スポナーはシーンに置かれたネットワークオブジェクト。権限（StateAuthority）は Shared モードの
    // マスタークライアントが持ち、FixedUpdateNetwork で敵の生成を行う。
    public class EnemySpawner : NetworkBehaviour
    {
        // 定数

        private const int MAX_ENEMIES = 18; // 1つのスポナーが同時に出せる敵の最大数

        // 公開メンバー

        public Area Area { get; set; } // このスポナーが属するエリア（Area.Awake で設定される）
        public NetworkLinkedList<NetworkId> SpawnedEnemies => _spawnedEnemies; // 出現中の敵のID一覧

        // 非公開メンバー

        [SerializeField, Tooltip("Points where enemies can spawn within their respective spawn radius")]
        private SpawnPoint[] _spawnPoints;          // 出現地点
        [SerializeField, Tooltip("Tables used to determine which enemy types to spawn")]
        private RollTable[] _enemySpawnTables;      // どの敵を出すかの抽選テーブル
        [SerializeField, Tooltip("Base number of enemies to maintain by the spawner")]
        private int _baseEnemyCount = 3;            // 基本の敵の数
        [SerializeField, Tooltip("Whether to increase enemy count based on number of players in the area")]
        private bool _scaleEnemyCountWithMorePlayers = true; // 人数に応じて敵を増やすか
        [SerializeField, Tooltip("Base level for spawned enemies (UI displays level + 1)")]
        private int _baseEnemyLevel = 0;            // 敵の基本レベル（画面には +1 して表示）
        [SerializeField, Tooltip("Minimum time between individual enemy spawns")]
        private float _spawnInterval = 1.5f;        // 1体ずつ出す間隔（秒）
        [SerializeField, Tooltip("Time to wait after first enemy death before allowing new spawns")]
        private float _combatInterval = 30f;        // 戦闘が始まってから再出現まで待つ時間（秒）

        // [Networked]：全員に同期される値
        [Networked]
        private TickTimer _spawnCooldown { get; set; }  // 次に出現させるまでのタイマー
        [Networked]
        private TickTimer _combatCooldown { get; set; } // 戦闘中の再出現を止めるタイマー
        // NetworkLinkedList：ネットワーク同期できるリスト。Capacity で最大の要素数を決める必要がある
        [Networked, Capacity(MAX_ENEMIES)]
        private NetworkLinkedList<NetworkId> _spawnedEnemies { get; }
        [Networked]
        private int _enemyRollCount { get; set; }       // これまでに出現処理をした回数

        // 公開メソッド

        /// <summary>
        /// 敵のデスポーン（消去）を要求する。
        /// 安全に消去できる場合は true を返す。
        /// </summary>
        public bool RequestDespawn(NetworkId id)
        {
            // スポナーの権限者に「一覧から外して」と頼む
            RPC_RequestDespawn(id);
            // すでに一覧から外れていれば（＝権限者が処理済み）消去してよい
            return _spawnedEnemies.Contains(id) == false;
        }

        // NetworkBehaviour の処理

        /// <summary>
        /// Spawned：ネットワーク上に生成されたときに呼ばれる。
        /// </summary>
        public override void Spawned()
        {
            // 権限を持つ人だけがタイマーを設定する
            if (HasStateAuthority == false)
                return;

            // 複数のスポナーが同時に出現させないよう、最初の待ち時間をランダムにする
            _spawnCooldown = TickTimer.CreateFromSeconds(Runner, Random.Range(0f, 1f));
        }

        /// <summary>
        /// FixedUpdateNetwork：ティックごとに呼ばれる。敵が足りなければ1体出現させる。
        /// </summary>
        public override void FixedUpdateNetwork()
        {
            // 出現の待ち時間中、または戦闘による待ち時間中なら何もしない
            // （ExpiredOrNotRunning：時間切れ、またはタイマーが動いていなければ true）
            if (_spawnCooldown.Expired(Runner) == false || _combatCooldown.ExpiredOrNotRunning(Runner) == false)
                return;

            // 本来いるべき数より少なければ、1体出現させる
            if (ExpectedEnemyCount() > _spawnedEnemies.Count)
            {
                TrySpawnEnemy(_baseEnemyLevel);
                _enemyRollCount++;
            }

            // 次の出現までの待ち時間を設定し、戦闘タイマーは解除する
            _spawnCooldown = TickTimer.CreateFromSeconds(Runner, _spawnInterval);
            _combatCooldown = default;
        }

        // 非公開メソッド

        /// <summary>
        /// 敵を一覧から外す RPC。誰からでも送れて、スポナーの権限者だけが受け取る。
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestDespawn(NetworkId enemyId)
        {
            _spawnedEnemies.Remove(enemyId);

            if (_combatCooldown.IsRunning == false)
            {
                // 最初の敵が倒れた後に戦闘クールダウンを開始し、すぐに再出現しないようにする
                _combatCooldown = TickTimer.CreateFromSeconds(Runner, _combatInterval);
            }
        }

        /// <summary>
        /// 敵を1体ネットワーク上に生成する。
        /// </summary>
        private void TrySpawnEnemy(int baseLevel)
        {
            // 敵の出現数を使って、出現テーブルを順番に切り替える
            var enemyPrefab = _enemySpawnTables[_enemyRollCount % _enemySpawnTables.Length].Roll();

            // スポーン地点の周囲のランダムな範囲内で出現位置を決める
            // （insideUnitCircle：半径1の円の中のランダムな点）
            var spawnPoint = _spawnPoints[_enemyRollCount % _spawnPoints.Length];
            var randomPositionOffset = Random.insideUnitCircle * spawnPoint.SpawnRadius;
            var spawnPosition = spawnPoint.transform.position + new Vector3(randomPositionOffset.x, 0f, randomPositionOffset.y);

            if (enemyPrefab == null)
                return; // 抽選結果が空だった

            // Runner.Spawn：ネットワークオブジェクトを生成し、全員の画面に出す。
            // onBeforeSpawned：生成直後・Spawned が呼ばれる前に実行される処理。ここで初期値を入れておく。
            var enemyObject = Runner.Spawn(enemyPrefab, spawnPosition, spawnPoint.transform.rotation, onBeforeSpawned: (_, enemyObject) =>
            {
                var enemy = enemyObject.GetComponent<Enemy>();
                enemy.SpawnerId = Object.Id;
                enemy.BaseLevel = baseLevel;
                enemy.AreaLevel = Area != null ? Area.Level : 0;
            });

            // 出現中の一覧に追加する
            _spawnedEnemies.Add(enemyObject.Id);
        }

        /// <summary>
        /// プレイヤー数と調整ルールを元に、本来いるべき敵の数を計算する。
        /// </summary>
        private int ExpectedEnemyCount()
        {
            // 人数で増やさない設定なら、基本の数のまま
            if (_scaleEnemyCountWithMorePlayers == false)
                return _baseEnemyCount;

            // エリアにいるプレイヤー数（エリアがなければセッション全体の人数）
            int playerCount = Area != null ? Area.PlayerCount : Runner.ActivePlayers.Count();

            float expectedEnemyCount = _baseEnemyCount;
            expectedEnemyCount += playerCount * 0.1f; // プレイヤー1人につき敵 0.1 体
            expectedEnemyCount += Mathf.Min(playerCount, 20) * 0.1f; // 最初の20人までは、1人につきさらに +0.1 体
            expectedEnemyCount += Mathf.Min(playerCount, 8) * 0.2f; // 最初の8人までは、1人につきさらに +0.2 体
            expectedEnemyCount += Mathf.Min(playerCount, 4) * 0.2f; // 最初の4人までは、1人につきさらに +0.2 体

            // 小数点以下を切り捨て、最大数を超えないようにする
            return Mathf.Min(Mathf.FloorToInt(expectedEnemyCount), MAX_ENEMIES);
        }
    }
}
