using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// 分散型のネットワーク環境で、敵の権限（Authority）をプレイヤー同士で分担させる。
    /// プレイヤーとの距離や現在の負荷の分散状況に応じて、権限を動的に取得・解放し、
    /// 敵の制御が効率よく行われるようにするセンサー。
    /// </summary>
    // 補足：Shared モードには専用サーバーがないので、敵の AI を「誰か」が動かす必要がある。
    // このセンサーで、各プレイヤーが近くの敵の権限（StateAuthority）を取り、遠くなったら手放すことで、
    // 敵の処理をプレイヤー全員で分担する。
    public class AIControlSensor : PlayerSensor
    {
        // 非公開メンバー

        [SerializeField, Tooltip("Distance threshold (in meters) within which free enemies are automatically claimed by the player.")]
        private float _minControlDistance = 30f;    // この距離内の空き敵は必ず取る
        [SerializeField, Tooltip("Maximum distance (in meters) beyond which controlled enemies are released back to the network.")]
        private float _maxControlDistance = 80f;    // この距離より遠い敵は手放す
        [SerializeField, Tooltip("Optimal number of enemies this player should control for balanced gameplay.")]
        private int _idealControlledEnemies = 20;   // 1人が受け持つ理想の数
        [SerializeField, Tooltip("Hard limit on the maximum number of enemies this player can control simultaneously.")]
        private int _maxControlledEnemies = 64;     // 1人が受け持てる上限

        private List<Enemy> _allEnemies;                    // 敵を集める作業用リスト
        private Dictionary<NetworkId, int> _sentRequests;   // 敵ID → このティックまでは再要求しない

        // Sensor の処理

        /// <summary>
        /// 1回の処理で、最大1体を手放し、最大1体を取得する（少しずつ調整する）。
        /// </summary>
        protected override void OnProcess(NetworkRunner runner)
        {
            if (runner.IsSinglePlayer)
                return; // シングルプレイでは権限の変更を行わない

            // 自分（このプレイヤーの持ち主）と、自分の位置
            var playerRef = Owner.Object.StateAuthority;
            var playerPosition = Owner.KCC.Position;

            // 初めてなら作業用の入れ物を作る
            _sentRequests ??= new Dictionary<NetworkId, int>(64);
            _allEnemies ??= new(64);

            // 同期されている（関心範囲内の）敵をすべて集める
            _allEnemies.Clear();
            runner.GetAllBehaviours(_allEnemies);

            // 「自分が動かしている敵のうち一番遠いもの」と「誰も動かしていない敵のうち一番近いもの」を探す
            Enemy furthestControlledEnemy = null;
            float furthestSqrDistance = float.MinValue;

            Enemy closestFreeEnemy = null;
            float closestSqrDistance = float.MaxValue;

            int controlledEnemies = 0;

            for (int i = 0; i < _allEnemies.Count; i++)
            {
                var enemy = _allEnemies[i];
                var enemyAuthority = enemy.Object.StateAuthority;

                // この敵について最近権限を要求/解放したばかりなら、スキップする
                if (_sentRequests.TryGetValue(enemy.Object.Id, out int requestValidUntil) && requestValidUntil > runner.Tick)
                    continue;

                if (enemyAuthority == playerRef)
                {
                    // 自分が動かしている敵：数を数え、一番遠いものを記録する
                    controlledEnemies++;

                    // 権限の解放を検討するのは、生きている敵だけ
                    if (enemy.Health.IsAlive == false)
                        continue;

                    float sqrDistance = Vector3.SqrMagnitude(enemy.transform.position - playerPosition);

                    if (sqrDistance > furthestSqrDistance)
                    {
                        furthestSqrDistance = sqrDistance;
                        furthestControlledEnemy = enemy;
                    }
                }
                else if (enemyAuthority == PlayerRef.None || runner.IsPlayerValid(enemyAuthority) == false)
                {
                    // 誰も動かしていない敵（権限者なし、または権限者がもういない）：一番近いものを記録する
                    float sqrDistance = Vector3.SqrMagnitude(enemy.transform.position - playerPosition);

                    if (sqrDistance < closestSqrDistance)
                    {
                        closestSqrDistance = sqrDistance;
                        closestFreeEnemy = enemy;
                    }
                }
            }

            // 条件を満たしていれば、一番遠い敵の権限を解放する
            if (CanReleaseEnemy(furthestControlledEnemy, furthestSqrDistance, controlledEnemies))
            {
                Debug.Log($"Player {runner.LocalPlayer} - Trying to RELEASE authority of {furthestControlledEnemy.gameObject.name} (Id {furthestControlledEnemy.Object.Id}, Authority {furthestControlledEnemy.Object.Id})", furthestControlledEnemy.gameObject);
                // ReleaseStateAuthority：権限を手放す（誰も動かしていない状態になり、他のプレイヤーが取得できる）
                furthestControlledEnemy.Object.ReleaseStateAuthority();

                // この敵への権限要求を1秒間行わないようにする
                _sentRequests[furthestControlledEnemy.Object.Id] = runner.Tick + runner.TickRate;
            }

            // 条件を満たしていれば、まだ誰も制御していない一番近い敵の権限を要求する
            if (CanRequestEnemy(closestFreeEnemy, closestSqrDistance, controlledEnemies))
            {
                Debug.Log($"Player {runner.LocalPlayer} - Trying to REQUEST authority of {closestFreeEnemy.gameObject.name} (Id {closestFreeEnemy.Object.Id}, Authority {closestFreeEnemy.Object.Id})", closestFreeEnemy.gameObject);
                // RequestStateAuthority：権限をくださいと要求する（結果はすぐには分からず、後で StateAuthority が変わる）
                closestFreeEnemy.Object.RequestStateAuthority();

                // この敵への権限要求を1秒間行わないようにする
                _sentRequests[closestFreeEnemy.Object.Id] = runner.Tick + runner.TickRate;
            }
        }

        // 非公開メソッド

        /// <summary>
        /// 自分が動かしている敵を手放すべきか判定する。
        /// </summary>
        private bool CanReleaseEnemy(Enemy enemy, float sqrDistance, int controlledEnemies)
        {
            if (enemy == null)
                return false;

            // 制御している敵の数が上限を超えていたら、強制的に解放する
            if (controlledEnemies > _maxControlledEnemies)
                return true;

            // 遠すぎる敵は解放する
            return sqrDistance > _maxControlDistance * _maxControlDistance;
        }

        /// <summary>
        /// 誰も動かしていない敵の権限を取りに行くべきか判定する。
        /// </summary>
        private bool CanRequestEnemy(Enemy enemy, float sqrDistance, int controlledEnemies)
        {
            if (enemy == null)
                return false;

            // とても近い敵は必ず権限を取得する
            if (sqrDistance < _minControlDistance * _minControlDistance)
                return true;

            // 理想の数だけ敵を制御していれば、それ以上は取得しない
            if (controlledEnemies >= _idealControlledEnemies)
                return false;

            // 制御距離の中間あたりまでにいる敵の権限を取得する
            float middleDistance = (_minControlDistance + _maxControlDistance) * 0.5f;
            return sqrDistance < middleDistance * middleDistance;
        }

        // デバッグ用

        private void OnDrawGizmosSelected()
        {
            if (Application.isPlaying == false)
                return;

            // エディター上で、最大制御距離を可視化する
            Gizmos.DrawWireSphere(transform.position, _maxControlDistance);
        }
    }
}
