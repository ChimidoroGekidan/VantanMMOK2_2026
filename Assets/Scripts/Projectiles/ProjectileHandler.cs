using System;
using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// データバッファを使って、物理演算に頼らない（キネマティックな）弾を扱う。初期データを元に、命中するか時間切れになるまで弾を更新する。
    /// 基本的な実装のみ。さらに多くの機能が必要なら、Projectiles Essentials / Advanced のサンプルを参照。
    /// </summary>
    // 仕組み：「撃った時刻・位置・速度」だけを同期し、各クライアントがその式から弾の位置を計算する。
    // 弾を1発ずつネットワークオブジェクトにするより、ずっと通信量が少なくて済む。
    public class ProjectileHandler : NetworkBehaviour
    {
        // 定数

        private const int CAPACITY = 4; // 同時に飛ばせる弾の数（古い弾から上書きされる）

        // 公開メンバー

        // 弾が何かに当たったときに呼ばれるイベント（ダメージ処理などを登録する）
        public Action<RaycastHit> ProcessHit;

        // 非公開メンバー

        [SerializeField]
        private Projectile _projectilePrefab; // 弾の見た目のプレハブ

        // [Networked]：全員に同期される値
        [Networked]
        private int _projectileCount { get; set; }  // これまでに撃った弾の数
        // NetworkArray：ネットワーク同期できる固定長の配列（Capacity で長さを決める）
        [Networked, Capacity(CAPACITY)]
        private NetworkArray<ProjectileData> _projectileData { get; }

        private Projectile[] _projectiles = new Projectile[CAPACITY]; // 画面に出している弾の見た目
        private int _localProjectileCount;          // 自分の画面で見た目を作り終えた弾の数

        // 公開メソッド

        /// <summary>
        /// 弾を撃つ。発射データを配列の空き（または一番古い場所）に書き込む。
        /// </summary>
        public void Fire(Vector3 position, Vector3 velocity)
        {
            // % （割った余り）で配列の位置を決めるので、0,1,2,3,0,1,... とぐるぐる使い回す（リングバッファ）
            _projectileData.Set(_projectileCount % _projectileData.Length, new ProjectileData()
            {
                FireTick = Runner.Tick,      // 撃ったティック
                FirePosition = position,     // 撃った位置
                FireVelocity = velocity,     // 撃った速度（向き × 速さ）
                // 消えるティック ＝ 今のティック ＋ 寿命の秒数をティック数に直したもの
                FinishTick = Runner.Tick + Mathf.RoundToInt(_projectilePrefab.Lifetime / Runner.DeltaTime),
            });

            _projectileCount++;
        }

        // NetworkBehaviour の処理

        /// <summary>
        /// Spawned：生成されたときに呼ばれる。それまでに撃たれた弾は表示済み扱いにする。
        /// </summary>
        public override void Spawned()
        {
            _localProjectileCount = _projectileCount;
        }

        /// <summary>
        /// FixedUpdateNetwork：ティックごとに、飛んでいる弾の当たり判定を行う。
        /// </summary>
        public override void FixedUpdateNetwork()
        {
            int tick = Runner.Tick;

            // 弾の更新を処理する
            for (int i = 0; i < _projectileData.Length; i++)
            {
                var data = _projectileData[i];

                // 使われていない、または寿命が終わった弾は飛ばす
                if (data.IsActive == false)
                    continue;
                if (data.FinishTick <= tick)
                    continue;

                // 当たり判定をして、結果を配列に書き戻す
                // （構造体はコピーされるので、変更したら Set で戻す必要がある）
                UpdateProjectile(ref data, tick);

                _projectileData.Set(i, data);
            }
        }

        /// <summary>
        /// Despawned：削除されるとき、イベントの登録を解除する。
        /// </summary>
        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            ProcessHit = null;
        }

        /// <summary>
        /// Render：毎フレーム、弾の見た目を作成・移動・削除する。
        /// </summary>
        public override void Render()
        {
            // まだ生成されていない弾のオブジェクトを生成する
            for (int i = _localProjectileCount; i < _projectileCount; i++)
            {
                int index = i % _projectileData.Length;
                var data = _projectileData[index];

                var previousProjectile = _projectiles[index];
                if (previousProjectile != null)
                {
                    // 前の弾のインスタンスを破棄する
                    Destroy(previousProjectile.gameObject);
                }

                // 撃った位置に、撃った向きで弾の見た目を作る
                var projectile = Instantiate(_projectilePrefab, data.FirePosition, Quaternion.LookRotation(data.FireVelocity));
                _projectiles[index] = projectile;
            }

            // プロキシ（他人の画面）ではリモートの時間軸で弾を動かし、状態権限を持つ側ではローカルの時間軸を使う
            // （RenderTime を1ティックの秒数で割って、小数つきのティック数にする）
            float floatTick = Object.RenderTime / Runner.DeltaTime;

            // 弾の見た目を更新する
            for (int i = 0; i < _projectiles.Length; i++)
            {
                var projectile = _projectileData[i];
                var projectileObject = _projectiles[i];

                // 使われていない、または寿命が終わった弾
                if (projectile.IsActive == false || projectile.FinishTick < floatTick)
                {
                    if (projectileObject != null)
                    {
                        // 終了した弾のインスタンスを破棄する
                        Destroy(projectileObject.gameObject);
                    }

                    continue;
                }

                if (projectileObject == null)
                    continue;

                if (projectile.HitPosition != default)
                {
                    // 当たった弾：当たった位置に置いて、命中エフェクトを出す
                    projectileObject.transform.position = projectile.HitPosition;
                    projectileObject.ShowHitEffect();
                }
                else
                {
                    // 飛んでいる弾：今の時刻での位置を計算して置く
                    projectileObject.transform.position = GetMovePosition(ref projectile, floatTick);
                }
            }

            _localProjectileCount = _projectileCount;
        }

        // 非公開メソッド

        /// <summary>
        /// 1ティック分の弾の移動で、何かに当たったかを調べる。
        /// ref：構造体のコピーではなく、元の変数そのものを書き換える。
        /// </summary>
        private void UpdateProjectile(ref ProjectileData projectileData, int tick)
        {
            // すでに当たっていれば何もしない
            if (projectileData.HitPosition != default)
                return;

            // 前のティックの位置と、今のティックの位置
            var previousPosition = GetMovePosition(ref projectileData, tick - 1f);
            var nextPosition = GetMovePosition(ref projectileData, tick);

            var direction = nextPosition - previousPosition;

            float distance = direction.magnitude;
            direction /= distance; // 正規化する

            float radius = _projectilePrefab.Radius;

            // SphereCast：球を移動させて、途中で何かにぶつかるかを調べる（太いレイキャスト）。
            // Runner.GetPhysicsScene()：この Runner のシーンの物理空間を使う。
            if (Runner.GetPhysicsScene().SphereCast(previousPosition - direction * radius, radius,
                    direction, out RaycastHit hit, distance + radius, _projectilePrefab.HitMask))
            {
                // 当たった：イベントを呼び、当たった位置を記録して、少しだけ寿命を延ばす（エフェクト用）
                ProcessHit?.Invoke(hit);

                projectileData.HitPosition = hit.point;
                projectileData.FinishTick = tick + Mathf.RoundToInt(_projectilePrefab.LifetimeAfterHit / Runner.DeltaTime);
            }
        }

        /// <summary>
        /// 指定したティックでの弾の位置を計算する（放物線の式）。
        /// 位置 ＝ 撃った位置 ＋ 速度 × 時間 ＋ 1/2 × 重力 × 時間²
        /// </summary>
        private Vector3 GetMovePosition(ref ProjectileData data, float currentTick)
        {
            // 撃ってからの経過秒数
            float time = (currentTick - data.FireTick) * Runner.DeltaTime;

            // まだ撃っていない時刻なら、撃った位置
            if (time <= 0f)
                return data.FirePosition;

            var gravity = new Vector3(0f, -_projectilePrefab.Gravity, 0f);
            return data.FirePosition + (Vector3)data.FireVelocity * time + gravity * time * time * 0.5f;
        }

        // データ構造

        /// <summary>
        /// 弾1発ぶんの同期データ。
        /// INetworkStruct：ネットワーク同期できる構造体の印。
        /// </summary>
        private struct ProjectileData : INetworkStruct
        {
            // 撃ったティックが入っていれば使用中
            public bool IsActive => FireTick > 0;

            public int FireTick;   // 撃ったティック
            public int FinishTick; // 消えるティック

            // Vector3Compressed：精度を少し落として小さくした Vector3（通信量の節約）
            public Vector3Compressed FirePosition; // 撃った位置
            public Vector3Compressed FireVelocity; // 撃った速度
            public Vector3Compressed HitPosition;  // 当たった位置（当たっていなければ 0）
        }
    }
}
