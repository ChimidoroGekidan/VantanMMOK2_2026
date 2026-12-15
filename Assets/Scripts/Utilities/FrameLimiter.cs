using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// テストやパフォーマンス分析のために、フレームレートとCPU負荷を制御する。
    /// 目標フレームレートの変更や、指定した範囲での人工的なCPU負荷の追加を、実行中に行える。
    /// Unity エディター上でのみ動作する。
    /// </summary>
    public sealed class FrameLimiter : MonoBehaviour
    {
        // 非公開メンバー

        [SerializeField] Limiter _targetFrameRate; // フレームレートの制限の設定
        [SerializeField] Limiter _processorLoad; // わざとかける CPU 負荷の設定

    // ここから #endif までは、エディターで実行したときだけコンパイルされる
    #if UNITY_EDITOR

        private int _originalTargetFrameRate;
        private int _originalVSyncCount;

        private bool _frameRateModified;

        // MonoBehaviour の処理

        /// <summary>
        /// 有効になったとき：元の設定を保存して、制限をリセットする。
        /// </summary>
        private void OnEnable()
        {
            // 無効にしたときに元に戻せるよう、元の設定を保存しておく
            _originalTargetFrameRate = Application.targetFrameRate;
            _originalVSyncCount      = QualitySettings.vSyncCount;

            _targetFrameRate.Reset();
            _processorLoad.Reset();
        }

        /// <summary>
        /// 毎フレーム：設定に従ってフレームレートを変え、CPU 負荷をかける。
        /// </summary>
        private void Update()
        {
            // フレームレートの制限を処理する
            if (_targetFrameRate.Enabled == true)
            {
                _targetFrameRate.Update(Time.deltaTime);
                SetTargetFrameRate(_targetFrameRate.CurrentValue);
                _frameRateModified = true;
            }
            else if (_frameRateModified == true)
            {
                SetTargetFrameRate(_originalTargetFrameRate);
                _frameRateModified = false;
            }

            // 有効になっていれば、人工的なCPU負荷をかける
            if (_processorLoad.Enabled == true)
            {
                _processorLoad.Update(Time.deltaTime);
                ExecuteLoad(_processorLoad.CurrentValue);
            }
        }

        /// <summary>
        /// 無効になったとき：元の設定に戻す。
        /// </summary>
        private void OnDisable()
        {
            // 無効にしたら、元のフレームレート設定に戻す
            if (_frameRateModified == true)
            {
                SetTargetFrameRate(_originalTargetFrameRate);
            }
        }

        // 非公開メソッド

        /// <summary>
        /// 目標のフレームレートを設定する（0 以下なら制限なし）。
        /// </summary>
        private void SetTargetFrameRate(int frameRate)
        {
            if (Application.targetFrameRate != frameRate)
            {
                Application.targetFrameRate = frameRate;
            }

            // フレームレートを制限するときは、正確に制御できるよう垂直同期（VSync）を無効にする
            QualitySettings.vSyncCount = frameRate <= 0 ? _originalVSyncCount : 0;
        }

        /// <summary>
        /// 意味のない計算をくり返して、わざと CPU に負荷をかける（重い端末の再現用）。
        /// </summary>
        private void ExecuteLoad(int load)
        {
            int value = load * 10000;

            for (int i = 0; i < value; i++)
            {
                float r = Mathf.Pow(10, 15) / Mathf.Tan(45f / 1500f);
            }
        }
    #endif

        // 補助メソッド

        /// <summary>
        /// 値（フレームレートや負荷）を、最小〜最大の間でランダムに、なめらかに変化させる設定と処理。
        /// </summary>
        [System.Serializable]
        public sealed class Limiter
        {
            public bool   Enabled; // 有効か
            public int    MinValue; // 最小値
            public int    MaxValue; // 最大値
            public float  MinChangeTime; // 値を変える間隔の最短（秒）
            public float  MaxChangeTime; // 値を変える間隔の最長（秒）

            public int    CurrentValue { get; private set; } // 今の値

            private int   _targetValue;
            private int   _previousValue;
            private float _totalChangeTime;
            private float _changeTime;

            /// <summary>
            /// 時間を進めて、今の値を計算する。
            /// </summary>
            public void Update(float deltaTime)
            {
                // 変化の時間が終わったら、次の目標値と変化にかける時間をランダムに決める
                if (_changeTime <= 0f)
                {
                    if (MinChangeTime >= 0f)
                    {
                        _changeTime = MinChangeTime < MaxChangeTime ? Random.Range(MinChangeTime, MaxChangeTime) : MinChangeTime;
                        _totalChangeTime = _changeTime;
                    }
                    else
                    {
                        _changeTime = 0f;
                        _totalChangeTime = 0f;
                    }

                    _previousValue = _targetValue;
                    _targetValue = MinValue < MaxValue ? Random.Range(MinValue, MaxValue + 1) : MinValue;
                }
                else
                {
                    _changeTime -= deltaTime;
                }

                // 前の値から目標値へ、経過時間の割合でなめらかに近づける
                if (_totalChangeTime > 0f)
                {
                    float progress = 1f - _changeTime / _totalChangeTime;
                    CurrentValue = (int)Mathf.Lerp(_previousValue, _targetValue, progress);
                }
                else
                {
                    CurrentValue = _targetValue;
                }
            }

            /// <summary>
            /// 最小値に戻す。
            /// </summary>
            public void Reset()
            {
                CurrentValue     = MinValue;
                _targetValue     = CurrentValue;
                _previousValue   = CurrentValue;

                _changeTime      = 0f;
                _totalChangeTime = 0f;
            }
        }
    }
}

