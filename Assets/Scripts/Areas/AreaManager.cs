using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// シーン内のすべてのエリアを管理する。各エリアに何人プレイヤーがいるかを集計・更新し、
    /// 位置やIDからエリアを検索するメソッドを提供する。
    /// </summary>
    public class AreaManager : MonoBehaviour
    {
        // 非公開メンバー

        [SerializeField]
        private GameManager _gameManager; // プレイヤー情報の一覧を持っている管理クラス

        private Area[] _areas;          // 子にあるすべてのエリア（配列の位置＝エリア番号）
        private float _updateCooldown;  // 次にプレイヤー数を数え直すまでの時間

        // 公開メンバー

        /// <summary>
        /// エリア番号からエリアを取得する。範囲外の番号なら null。
        /// </summary>
        public Area GetArea(int areaId)
        {
            // 配列の範囲外（-1 など）なら「エリアなし」
            if (areaId < 0 || areaId >= _areas.Length)
                return null;

            return _areas[areaId];
        }

        /// <summary>
        /// 座標からエリアを取得する。どのエリアにも入っていなければ null。
        /// </summary>
        public Area GetArea(Vector3 position)
        {
            // 最初に見つかった、その座標を含むエリアを返す
            for (int i = 0; i < _areas.Length; i++)
            {
                if (_areas[i].IsPointInArea(position))
                    return _areas[i];
            }

            return null;
        }

        // MonoBehaviour の処理

        /// <summary>
        /// Awake：子にあるエリアを集めて、番号を振る。
        /// </summary>
        private void Awake()
        {
            _areas = GetComponentsInChildren<Area>();

            // 各エリアに一意のIDを割り当てる
            // （全員が同じシーンを使うので、どのクライアントでも同じ番号になる）
            for (int i = 0; i < _areas.Length; i++)
            {
                _areas[i].AreaId = i;
            }
        }

        /// <summary>
        /// 1秒ごとに、各エリアにいるプレイヤーの人数を数え直す。
        /// </summary>
        private void Update()
        {
            _updateCooldown -= Time.deltaTime;
            if (_updateCooldown < 0f)
            {
                // 全エリアのプレイヤー数をリセットする
                for (int i = 0; i < _areas.Length; i++)
                {
                    _areas[i].PlayerCount = 0;
                }

                // 各プレイヤーのエリアIDを元に、プレイヤー数を更新する
                // （GameManager がネットワーク上に存在しているときだけ。
                //   AllPlayerInfos は PlayerInfo の一覧なので、関心範囲の外のプレイヤーも数えられる）
                if (_gameManager.Runner != null && _gameManager.Runner.Exists(_gameManager.Object))
                {
                    foreach (var playerPair in _gameManager.AllPlayerInfos)
                    {
                        int areaId = playerPair.Value.AreaId;
                        if (areaId >= 0)
                        {
                            _areas[areaId].PlayerCount++;
                        }
                    }
                }

                // クールダウンを1秒にリセットする
                _updateCooldown = 1f;
            }
        }
    }
}
