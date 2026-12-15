using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// ゲームワールド内の特定の場所（エリア）を表す。エリアは1つ以上の範囲（Bounds）で定義され、敵のスポナーを含むことができる。
    /// エージェントは AreaSensor を使って、自分がどのエリアにいるかを判定する。
    /// この情報は、敵の数や難易度（レベル）の調整に使われる。
    /// </summary>
    // 補足：エリア自体は同期しない普通の MonoBehaviour。シーンに最初から置かれていて、全員が同じものを持っている。
    public class Area : MonoBehaviour
    {
        // 公開メンバー

        public int            AreaId                { get; set; }               // エリア番号（AreaManager が割り当てる）
        public string         Name                  =>  _areaName;              // 画面に表示するエリア名
        public int            PlayerCount           { get; set; }               // 今このエリアにいるプレイヤーの数
        public bool           ShowEntryNotification => _showEntryNotification;  // 入ったときにエリア名を表示するか
        public bool           AllowSprint           => _allowSprint;            // 走ってよいか
        public EnemySpawner[] EnemySpawners         => _enemySpawners;          // このエリアの敵スポナー
        // エリアのレベル：プレイヤー4人ごとに1上がる（FloorToInt は小数点以下切り捨て）。人が多いほど敵が強くなる
        public int            Level                 => Mathf.FloorToInt(PlayerCount * 0.25f);

        // 非公開メンバー

        [SerializeField]
        private string _areaName;
        [SerializeField]
        private bool _showEntryNotification = true;
        [SerializeField]
        private bool _allowSprint = true;
        [SerializeField]
        private Bounds[] _bounds;  // エリアの範囲（箱型）。複数の箱を組み合わせて形を作れる

        private EnemySpawner[] _enemySpawners;

        // 公開メソッド

        /// <summary>
        /// 指定した座標がこのエリアの中にあるかを調べる。
        /// </summary>
        public bool IsPointInArea(Vector3 point)
        {
            // 座標をローカル空間に変換する
            // （範囲はエリアの位置を原点として設定されているため、エリアの位置を引いて合わせる）
            point -= transform.position;

            // 点がいずれかの範囲に含まれているか確認する
            for (int i = 0; i < _bounds.Length; i++)
            {
                if (_bounds[i].Contains(point))
                    return true;
            }

            return false;
        }

        // MonoBehaviour の処理

        /// <summary>
        /// Awake：作られた直後の初期化。
        /// </summary>
        private void Awake()
        {
            // 子にあるすべての EnemySpawner にこのエリアを割り当てる
            _enemySpawners = GetComponentsInChildren<EnemySpawner>();
            for (int i = 0; i < _enemySpawners.Length; i++)
            {
                _enemySpawners[i].Area = this;
            }
        }

        // デバッグ用

        /// <summary>
        /// シーンビューでこのオブジェクトを選択したときに、エリアの範囲を描く。
        /// </summary>
        private void OnDrawGizmosSelected()
        {
            // シーンビューにエリアの範囲を表示する
            for (int i = 0; i < _bounds.Length; i++)
            {
                // 範囲のワールド座標での中心と、大きさ（extents は半分の大きさなので2倍する）
                var center = transform.position + _bounds[i].center;
                var size = _bounds[i].extents * 2f;

                // 半透明の白い箱を塗る
                Gizmos.color = new Color(1f, 1f, 1f, 0.5f);
                Gizmos.DrawCube(center, size);

                // 白い枠線を描く
                Gizmos.color = Color.white;
                Gizmos.DrawWireCube(center, size);
            }
        }
    }
}
