using Fusion;
using UnityEditor;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// ゲーム内の敵や敵のスポナーを確認・デバッグするための、独自の Unity エディターウィンドウ。
    /// 選択した敵やスポナーについて、ステータス、ステートマシン、ナビゲーションのデータなどの詳しい情報を表示する。
    /// </summary>
    // EditorWindow：Unity エディターに独自のウィンドウを作るための基底クラス（エディター専用）。
    public class EnemyInspector : EditorWindow
    {
        /// <summary>
        /// メニュー「Tools/Fusion Casual MMO/Enemy Inspector」からウィンドウを開く。
        /// </summary>
        [MenuItem("Tools/Fusion Casual MMO/Enemy Inspector")]
        public static void ShowWindow()
        {
            GetWindow<EnemyInspector>("Enemy Inspector");
        }

        /// <summary>
        /// OnGUI：ウィンドウの中身を描くときに呼ばれる。
        /// 選択中のオブジェクトが敵ならその情報、スポナーならスポナーの情報を表示する。
        /// </summary>
        private void OnGUI()
        {
            // プレイ中でなければ、ネットワークの情報がないので案内だけ出す
            if (Application.isPlaying == false)
            {
                EditorGUILayout.LabelField("Enter Play Mode first.");
                return;
            }

            // シーン内で選択されている最初のオブジェクトを取得する
            if (Selection.activeGameObject != null)
            {
                // 選択したオブジェクト自身か、その親に付いている Enemy / EnemySpawner を探す
                var selectedObject = Selection.activeGameObject;
                var enemy = selectedObject.GetComponentInParent<Enemy>();
                var enemySpawner = selectedObject.GetComponentInParent<EnemySpawner>();

                if (enemy != null)
                {
                    EnemyGUI(enemy);
                }
                else if (enemySpawner != null)
                {
                    EnemySpawnerGUI(enemySpawner);
                }
                else
                {
                    EditorGUILayout.LabelField("Selected object does not have an Enemy or EnemySpawner script attached.");
                }
            }
            else
            {
                EditorGUILayout.LabelField("No enemy object selected.");
            }
        }

        /// <summary>
        /// 敵の詳しい情報を表示する。
        /// </summary>
        private void EnemyGUI(Enemy enemy)
        {
            // ネットワーク上にまだ存在しない（スポーン前）なら何も表示しない
            if (enemy.Object == null)
                return;

            // 基本情報：名前と、誰が権限（StateAuthority）を持っているか
            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Selected Object: {enemy.name}", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"State Authority: {enemy.Object.StateAuthority}");
            EditorGUILayout.LabelField($"Has State Authority: {enemy.HasStateAuthority}");

            // 距離による送信優先度（近いほど高頻度で同期される）
            var sendPriorityByDistance = enemy.GetComponent<SendPriorityByDistance>();
            if (sendPriorityByDistance != null)
            {
                EditorGUILayout.LabelField($"Priority: {sendPriorityByDistance.CurrentPriority}");
            }

            EditorGUILayout.LabelField($"Spawner Id: {enemy.SpawnerId}");
            EditorGUILayout.LabelField($"Area Id: {enemy.AreaId}");
            EditorGUILayout.Space();

            // デバッグ表示の切り替えボタン（押されたら true が返る）
            if (GUILayout.Button(enemy.DebugLog ? "Disable Debug" : "Enable Debug", GUILayout.MaxWidth(170f)))
            {
                // ログ出力と線の描画を同時に切り替え、変更をエディターに知らせる
                enemy.DebugLog = !enemy.DebugLog;
                enemy.DebugDraw = enemy.DebugLog;
                EditorUtility.SetDirty(enemy);
            }
            EditorGUILayout.Space();

            // ステータス：レベル、HP、位置、速さ
            EditorGUILayout.LabelField("Basic Stats", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Level: {enemy.Level}");
            EditorGUILayout.LabelField($"Base Level: {enemy.BaseLevel}");
            EditorGUILayout.LabelField($"Health: {enemy.Health.CurrentHealth}");
            EditorGUILayout.LabelField($"Max Health: {enemy.Health.MaxHealth}");
            EditorGUILayout.LabelField($"Position: {enemy.KCC.Position}");
            EditorGUILayout.LabelField($"Speed: {enemy.KCC.RealSpeed}");
            EditorGUILayout.Space();

            // AI の状態：ステートマシン（FSM）の今のステートと、1つ前のステート
            var previousState =  enemy.StateMachineController.StateMachines[0].PreviousState;
            var previousStateName = previousState != null ? previousState.Name : "None";

            EditorGUILayout.LabelField("AI Control", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Active State: {enemy.StateMachineController.StateMachines[0].ActiveState.Name}");
            EditorGUILayout.LabelField($"Previous State: {previousStateName}");
            EditorGUILayout.Space();

            // ブラックボード：AI が判断に使う情報をまとめた「黒板」（ネットワーク同期される構造体）
            EditorGUILayout.LabelField("Blackboard", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Spawn Position: {(Vector3)enemy.Blackboard.SpawnPosition}");
            EditorGUILayout.LabelField($"Destination: {(Vector3)enemy.Blackboard.Destination}");
            EditorGUILayout.LabelField($"AtDestination: {enemy.Blackboard.AtDestination}");
            EditorGUILayout.LabelField($"Target: {enemy.Blackboard.Target}");
            EditorGUILayout.LabelField($"Distance to Target: {GetDistanceToTarget(enemy)}");
            EditorGUILayout.LabelField($"InAttackRange: {enemy.Blackboard.InAttackRange}");
            EditorGUILayout.LabelField($"HasLineOfSight: {enemy.Blackboard.HasLineOfSight}");
            EditorGUILayout.LabelField($"Fear: {enemy.Blackboard.Fear}");
            EditorGUILayout.Space();

            // NavMeshAgent：Unity の経路探索で移動するコンポーネントの状態
            EditorGUILayout.LabelField("NavMeshAgent", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Speed: {enemy.NavMeshAgent.velocity.magnitude}");
            EditorGUILayout.LabelField($"MaxSpeed: {enemy.NavMeshAgent.speed}");
            EditorGUILayout.LabelField($"IsOnNavMesh: {enemy.NavMeshAgent.isOnNavMesh}");
            EditorGUILayout.LabelField($"IsStopped: {(enemy.NavMeshAgent.isOnNavMesh ? enemy.NavMeshAgent.isStopped : "- (not on NavMesh)")}");
            EditorGUILayout.LabelField($"HasPath: {enemy.NavMeshAgent.hasPath}");
            EditorGUILayout.LabelField($"IsPathStale: {enemy.NavMeshAgent.isPathStale}");
            EditorGUILayout.LabelField($"Destination: {enemy.NavMeshAgent.destination}");
            EditorGUILayout.LabelField($"NextPosition: {enemy.NavMeshAgent.nextPosition}");
            EditorGUILayout.Space();

            // 補間：受け取ったネットワークの値を、どれくらい遅れてなめらかに表示しているか（ミリ秒）
            int interpolationDelay = GetObjectInterpolationDelay(enemy);

            EditorGUILayout.LabelField("Interpolation", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Last Received Tick: {enemy.Object.LastReceiveTick.Raw}");
            EditorGUILayout.LabelField($"Interpolation Window : {GetInterpolationWindow(enemy)} ms");
            EditorGUILayout.LabelField(interpolationDelay >= 0 ? $"Interpolation Delay: {interpolationDelay} ms" : "Interpolation Delay: -");
            EditorGUILayout.LabelField($"RemoteTime Delay: {GetRemoteTimeDelay(enemy.Runner)} ms");
            EditorGUILayout.Space();
        }

        /// <summary>
        /// 敵スポナーの情報と、生み出した敵の一覧を表示する。
        /// </summary>
        private void EnemySpawnerGUI(EnemySpawner spawner)
        {
            if (spawner.Object == null)
                return;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Selected Object: {spawner.name}");
            EditorGUILayout.LabelField($"State Authority: {spawner.Object.StateAuthority}");
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("Basic Stats", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Enemy Count: {spawner.SpawnedEnemies.Count}");
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("Enemies:", EditorStyles.boldLabel);
            for (int i = 0; i < spawner.SpawnedEnemies.Count; i++)
            {
                // 敵の NetworkId から、実際のネットワークオブジェクトを探す（関心範囲外なら見つからない）
                var enemyId = spawner.SpawnedEnemies[i];
                var enemyObject = spawner.Runner.FindObject(enemyId);
                var enemyStateAuthority = enemyObject != null ? enemyObject.StateAuthority.ToString() : "Unknown";

                EditorGUILayout.LabelField($"Enemy Id {enemyId}, Object {enemyObject}, Authority {enemyStateAuthority}");
            }
            EditorGUILayout.Space();
        }

        /// <summary>
        /// 1秒に10回ほど呼ばれる。ウィンドウを描き直して、表示を最新にする。
        /// </summary>
        private void OnInspectorUpdate()
        {
            Repaint();
        }

        /// <summary>
        /// 補間に使っている2つのスナップショット（受信した状態）の時間差をミリ秒で返す。
        /// </summary>
        private int GetInterpolationWindow(Enemy enemy)
        {
            // from（前の状態）と to（次の状態）を取得する。取れなければ -1
            if (enemy.TryGetSnapshotsBuffers(out var from, out var to, out _) == false)
                return -1;

            // ティック数の差 × 1ティックの秒数 × 1000 ＝ ミリ秒
            return Mathf.RoundToInt((to.Tick - from.Tick) * enemy.Runner.DeltaTime * 1000f);
        }

        /// <summary>
        /// 自分の現在時刻と、他人のオブジェクトを表示している時刻（RemoteRenderTime）の差をミリ秒で返す。
        /// </summary>
        private int GetRemoteTimeDelay(NetworkRunner runner)
        {
            // 今の時刻 ＝ （現在のティック ＋ 次のティックまでの進み具合）× 1ティックの秒数
            float currentTime = (runner.Tick + runner.LocalAlpha) * runner.DeltaTime;
            return Mathf.RoundToInt((currentTime - runner.RemoteRenderTime) * 1000f);
        }

        /// <summary>
        /// この敵を、現在時刻からどれだけ遅れた時点の状態で表示しているかをミリ秒で返す。
        /// </summary>
        private int GetObjectInterpolationDelay(Enemy enemy)
        {
            if (enemy.TryGetSnapshotsBuffers(out var from, out var to, out float alpha) == false)
                return -1;

            // if (to.Tick == enemy.Object.LastReceiveTick && to.Tick < enemy.Runner.Tick)
            // 	return -1;

            // 表示しているティック（from と to の間を alpha の割合で補間した位置）と、現在のティックの差を求める
            float interpolationTick = Mathf.Lerp(from.Tick, to.Tick, alpha);
            float currentTick = enemy.Runner.Tick + enemy.Runner.LocalAlpha;
            return Mathf.RoundToInt((currentTick - interpolationTick) * enemy.Runner.DeltaTime * 1000f);
        }

        /// <summary>
        /// 敵と、その攻撃対象との距離を返す（対象がいなければ 0）。
        /// </summary>
        private float GetDistanceToTarget(Enemy enemy)
        {
            if (enemy.Blackboard.Target.IsValid == false)
                return 0f;

            // 対象の NetworkId からオブジェクトを探し、距離を測る
            var targetObject = enemy.Runner.FindObject(enemy.Blackboard.Target);
            return targetObject != null ? Vector3.Distance(targetObject.transform.position, enemy.KCC.Position) : 0f;
        }
    }
}
