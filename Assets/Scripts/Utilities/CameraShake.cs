using Unity.Cinemachine;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Cinemachine のノイズ機能を使って、カメラの揺れ（シェイク）を制御する。揺れの強さと長さを自由に設定でき、
    /// 揺れの減衰はカーブで調整できる。
    /// </summary>
    // RequireComponent：揺れを作る Cinemachine のノイズ機能も必ず付くようにする
    [RequireComponent(typeof(CinemachineBasicMultiChannelPerlin))]
    public class CameraShake : MonoBehaviour
    {
        // 非公開メンバー

        [SerializeField, Tooltip("Controls how the shake intensity changes over time")]
        private AnimationCurve _shakeCurve;

        private CinemachineBasicMultiChannelPerlin _perlinEffect; // 揺れを作るノイズ機能
        private float _startAmplitude; // 揺れの最大の強さ
        private float _time; // 揺れ始めてからの時間
        private float _duration; // 揺れる時間（0 なら揺れていない）

        // 公開メソッド

        /// <summary>
        /// 指定した強さと長さで、カメラを揺らす。
        /// </summary>
        /// <param name="amplitude">揺れの最大の強さ</param>
        /// <param name="duration">揺れを続ける秒数</param>
        public void PlayShake(float amplitude, float duration)
        {
            // 時間をリセットして、強さと長さを記録する（実際の揺れは Update で作る）
            _time = 0f;
            _startAmplitude = amplitude;
            _duration = duration;
        }

        // MonoBehaviour の処理

        /// <summary>
        /// Awake：ノイズ機能を取得しておく。
        /// </summary>
        private void Awake()
        {
            _perlinEffect = GetComponent<CinemachineBasicMultiChannelPerlin>();
        }

        /// <summary>
        /// 毎フレーム：経過時間に応じて揺れの強さを変える。
        /// </summary>
        private void Update()
        {
            if (_duration == 0f)
                return; // 揺れていない

            _time += Time.deltaTime;

            if (_time <= _duration)
            {
                // アニメーションカーブを元に、現在の揺れの強さを計算する
                float progress = _time / _duration;
                _perlinEffect.AmplitudeGain = _shakeCurve.Evaluate(progress) * _startAmplitude;
            }
            else
            {
                // 時間が終わったら揺れをリセットする
                _perlinEffect.AmplitudeGain = 0f;
                _duration = 0f;
            }
        }
    }
}
