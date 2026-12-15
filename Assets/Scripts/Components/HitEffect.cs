using System.Collections.Generic;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// エージェントが被弾・死亡したときの見た目と音のフィードバックを担当する。
    /// 被弾イベントに応じてマテリアルを光らせ、血しぶきのパーティクルを出し、ボイスを再生する。
    /// </summary>
    // 補足：見た目だけの処理なので、ネットワーク同期のない普通の MonoBehaviour で作られている。
    public class HitEffect : MonoBehaviour
    {
        // 非公開メンバー

        [SerializeField]
        private Material _affectedMaterial;      // 光らせる対象のマテリアル
        [SerializeField]
        private Gradient _gradient;              // 時間経過に合わせた発光色の変化
        [SerializeField]
        private ParticleSystem _bloodEffect;     // 血しぶきのエフェクト
        [SerializeField]
        private Transform _bloodSpawnTransform;  // 血しぶきを出す位置
        [SerializeField]
        private float _duration = 0.2f;          // 光る時間（秒）
        [SerializeField]
        private AudioSetup _hitSpeech;           // 被弾したときの声
        [SerializeField]
        private AudioSetup _deathSpeech;         // 死んだときの声

        private Material _materialInstance;      // このキャラ専用に複製したマテリアル
        private float _remainingTime;            // 光り終わるまでの残り時間

        // static：全キャラで使い回す作業用リスト（毎回 new しないことでメモリ確保を減らす）
        private static List<Renderer> _renderers = new(32);
        // シェーダーのプロパティ名を数値IDに変換しておく（文字列で毎回探すより速い）
        private static readonly int _emissionColor = Shader.PropertyToID("_EmissionColor");

        private Agent _agent;

        // MonoBehaviour の処理

        /// <summary>
        /// 有効になったとき：被弾イベントに登録し、マテリアルを準備する。
        /// </summary>
        private void OnEnable()
        {
            _agent = GetComponent<Agent>();
            // += ：Health の「被弾（見た目用）」イベントが起きたら OnHitReceived を呼んでもらう
            _agent.Health.HitReceivedRender += OnHitReceived;

            PrepareMaterialInstance();
        }

        /// <summary>
        /// 毎フレーム、光っている途中なら発光色を更新する。
        /// </summary>
        private void Update()
        {
            // 光っていなければ何もしない
            if (_remainingTime <= 0f)
                return;

            // 残り時間を減らす
            _remainingTime -= Time.deltaTime;

            // 経過割合を計算し、グラデーションに沿って発光色（エミッション）を更新する
            float progress = _remainingTime > 0f ? 1f - _remainingTime / _duration : 1f;
            _materialInstance.SetColor(_emissionColor, _gradient.Evaluate(progress));
        }

        /// <summary>
        /// 無効になったとき：イベントの登録を解除する（-= で外す）。
        /// </summary>
        private void OnDisable()
        {
            _agent.Health.HitReceivedRender -= OnHitReceived;
        }

        /// <summary>
        /// 破棄されるとき：複製したマテリアルも破棄する（残すとメモリが無駄になる）。
        /// </summary>
        private void OnDestroy()
        {
            Destroy(_materialInstance);
            _materialInstance = null;
        }

        // 非公開メソッド

        /// <summary>
        /// 被弾したときに呼ばれる。光る・血しぶき・アニメーション・声・カメラの揺れを出す。
        /// </summary>
        private void OnHitReceived(bool isAlive)
        {
            PrepareMaterialInstance();

            // 光る時間をリセットする（Update で発光が始まる）
            if (_materialInstance != null)
            {
                _remainingTime = _duration;
            }

            if (_bloodEffect != null)
            {
                // 指定した位置に血しぶきエフェクトを生成する
                Instantiate(_bloodEffect, _bloodSpawnTransform.position, Quaternion.identity);
            }

            // 被弾アニメーションを再生し、生きていれば被弾の声、死んでいれば死亡の声を出す
            _agent.Animator.SetTrigger(AnimatorId.Hit);
            _agent.PlaySpeech(isAlive ? _hitSpeech : _deathSpeech);

            // 自分が操作しているプレイヤーが被弾したときだけ、カメラを揺らす
            if (_agent.HasStateAuthority && _agent is Player player)
            {
                player.CameraShake.PlayShake(2f, 0.5f);
            }
        }

        /// <summary>
        /// 光らせる用のマテリアルを複製して、対象のレンダラーに割り当てる（まだなら）。
        /// 複製しないと、同じマテリアルを使う全キャラが一緒に光ってしまう。
        /// </summary>
        private void PrepareMaterialInstance()
        {
            // すでに準備済みなら何もしない
            if (_materialInstance != null)
                return;

            // 対象マテリアルのインスタンスを作り、発光（エミッション）を有効にする
            _materialInstance = Instantiate(_affectedMaterial);
            _materialInstance.EnableKeyword("_EMISSION");

            // エージェント配下にあるすべてのレンダラーを取得する
            GetComponentsInChildren(false, _renderers);

            for (int i = 0; i < _renderers.Count; i++)
            {
                var meshRenderer = _renderers[i];

                // 対象のマテリアルを使っているレンダラーだけ、マテリアルを差し替える
                if (meshRenderer.sharedMaterial == _affectedMaterial)
                {
                    meshRenderer.material = _materialInstance;
                }
            }

            // 作業用リストを空に戻す（次に別のキャラが使うため）
            _renderers.Clear();
        }
    }
}
