using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// アニメーションカーブを使って、ライトの明るさを時間とともに変化させる。
    /// Unity のインスペクターから、点滅、フェード、独自の光り方などを作れる。
    /// </summary>
    public class LightEffect : MonoBehaviour
    {
        // 非公開メンバー

        [SerializeField]
        private bool _playOnAwake = true; // 有効になったらすぐ光らせるか
        [SerializeField]
        private bool _loop = false; // くり返すか
        [SerializeField]
        private AnimationCurve _intensityCurve; // 時間に対する明るさの変化（カーブ）
        [SerializeField]
        private float _duration = 5f; // 1回の長さ（秒）

        private bool _isPlaying; // 光らせている途中か
        private Light _light;
        private float _time;
        private float _baseIntensity; // 元の明るさ

        // 公開メソッド

        /// <summary>
        /// 最初から光らせる。
        /// </summary>
        public void Play()
        {
            _time = 0f;
            _isPlaying = true;
        }

        // MonoBehaviour の処理

        /// <summary>
        /// Awake：ライトと元の明るさを取得しておく。
        /// </summary>
        private void Awake()
        {
            _light = GetComponent<Light>();
            _baseIntensity = _light.intensity;
        }

        /// <summary>
        /// 有効になったとき：すぐ光らせるか、最初の明るさにしておく。
        /// </summary>
        private void OnEnable()
        {
            if (_playOnAwake == true)
            {
                Play();
            }
            else
            {
                _isPlaying = false;
                // カーブの始点の値を元に、初期の明るさを設定する
                _light.intensity = _baseIntensity * _intensityCurve.Evaluate(0f);
            }
        }

        /// <summary>
        /// 毎フレーム：カーブに従って明るさを変える。
        /// </summary>
        private void Update()
        {
            if (_isPlaying == false)
                return;

            _time += Time.deltaTime;

            // 経過時間の割合とアニメーションカーブから、現在の明るさを計算する
            float progress = Mathf.Clamp01(_time / _duration);
            _light.intensity = _baseIntensity * _intensityCurve.Evaluate(progress);

            if (_time > _duration)
            {
                if (_loop == false)
                {
                    _isPlaying = false;
                }
                else
                {
                    // ループが滑らかになるよう、余った時間は残したまま時間をリセットする
                    _time -= _duration;
                }
            }
        }
    }
}
