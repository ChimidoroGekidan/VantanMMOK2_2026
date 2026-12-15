using System.Collections;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// 音の再生設定（どの音を・どの音量で・どう鳴らすか）。インスペクターで設定する。
    /// </summary>
    [System.Serializable]
    public class AudioSetup
    {
        public AudioClip[]  Clips; // 鳴らす音（複数あればランダムに選ぶ）
        public float        Volume = 1f; // 音量
        public float        Pitch = 1f; // 音の高さ
        public float        MaxPitchChange; // 音の高さをランダムにずらす幅（同じ音の繰り返しを自然にする）
        public float        Delay; // 鳴らし始めるまでの待ち時間
        public bool         Loop; // 繰り返し鳴らし続けるか
        public float        FadeIn; // だんだん大きくする時間
        public float        FadeOut; // だんだん小さくする時間

        [Space]
        public bool         Repeat; // 決まった回数くり返すか
        public int          RepeatPlayCount; // くり返す回数
        public float        RepeatDelay; // くり返しの間隔

        /// <summary>
        /// 別の設定の内容をコピーする。
        /// </summary>
        public void CopyFrom(AudioSetup other)
        {
            Clips           = other.Clips;
            Volume          = other.Volume;
            MaxPitchChange  = other.MaxPitchChange;
            Delay           = other.Delay;
            Loop            = other.Loop;
            FadeIn          = other.FadeIn;
            FadeOut         = other.FadeOut;

            Repeat          = other.Repeat;
            RepeatPlayCount = other.RepeatPlayCount;
            RepeatDelay     = other.RepeatDelay;
        }
    }

    /// <summary>
    /// すでに音が鳴っているときに、新しい音で上書きするかどうかのルール。
    /// </summary>
    public enum EForceBehaviour
    {
        None, // 上書きしない（鳴っていたら新しい音は鳴らさない）
        ForceAny, // 何が鳴っていても上書きする
        ForceDifferentSetup, // 違う種類の音が鳴っているときだけ上書きする
        ForceSameSetup, // 同じ種類の音が鳴っているときだけ上書きする
    }

    /// <summary>
    /// ゲームプレイ中の効果音やエフェクト音の再生を手助けするユーティリティ。
    /// </summary>
    // RequireComponent：AudioSource（Unity の音を鳴らすコンポーネント）も必ず付くようにする
    [RequireComponent(typeof(AudioSource))]
    public sealed class AudioEffect : MonoBehaviour
    {
        // 公開メンバー

        public AudioSetup  DefaultSetup        => _defaultSetup;
        public AudioSetup  CurrentSetup        => _currentSetup;
        public AudioSource AudioSource         => _audioSource;
        public bool        IsPlaying           => _audioSource.isPlaying == true || _delayedPlayRoutine != null; // 鳴っている、または鳴らす予定がある

        public int         LastPlayedClipIndex { get; set; } // 最後に鳴らした音の番号（同じ音が続かないようにするため）

        // 非公開メンバー

        [SerializeField]
        private AudioSetup  _defaultSetup;

        private AudioSource _audioSource;
        private bool        _playOnAwake; // 最初から鳴らす設定だったか

        private int         _playCount; // くり返しの何回目か
        private Coroutine   _delayedPlayRoutine; // 待ち時間のあとに鳴らす処理（実行中ならここに入る）

        private AudioSetup  _currentSetup; // 今鳴らしている設定

        // 公開メソッド

        /// <summary>
        /// インスペクターで設定した標準の音を鳴らす。
        /// </summary>
        public void Play(EForceBehaviour force = EForceBehaviour.None)
        {
            Play(_defaultSetup, force);
        }

        /// <summary>
        /// 指定した設定で音を鳴らす。force：すでに鳴っているときに上書きするかのルール。
        /// </summary>
        public void Play(AudioSetup setup, EForceBehaviour force = EForceBehaviour.None)
        {
            // サウンドがオフのときは、そもそも再生しようとしない。
            // これにより、バッチモードで複数クライアントの大量テストをするときに、警告メッセージが大量に出るのを防ぐ。
            if (AudioListener.pause)
                return;

            // すでに鳴っているときは、ルールに従って上書きするか決める
            if (IsPlaying)
            {
                if (force == EForceBehaviour.None)
                    return;

                if (force == EForceBehaviour.ForceDifferentSetup && setup == _currentSetup)
                    return;

                if (force == EForceBehaviour.ForceSameSetup && setup != _currentSetup)
                    return;
            }

            if (setup.Clips == null || setup.Clips.Length == 0)
                return;

            StartPlay(setup);
        }

        /// <summary>
        /// 音を止める。フェードアウトの設定があれば、だんだん小さくして止める。
        /// </summary>
        public void Stop(bool forceImmediateStop = false)
        {
            StopDelayedPlay();

            if (forceImmediateStop == false && _currentSetup != null && _currentSetup.FadeOut > 0f)
            {
                _audioSource.FadeOut(this, _currentSetup.FadeOut);
            }
            else
            {
                _audioSource.Stop();
            }
        }

        // MonoBehaviour の処理

        /// <summary>
        /// Awake：AudioSource の設定を読み取り、自動再生を止めて、このクラスで管理するようにする。
        /// </summary>
        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();

            _playOnAwake = _audioSource.playOnAwake;
            _audioSource.playOnAwake = false;
            _audioSource.Stop();

            _defaultSetup.Loop |= _audioSource.loop;

            if (_defaultSetup.Clips.Length == 0 && _audioSource.clip != null)
            {
                _defaultSetup.Clips = new AudioClip[] { _audioSource.clip };
            }
        }

        /// <summary>
        /// 有効になったとき：最初から鳴らす設定なら鳴らす。
        /// </summary>
        private void OnEnable()
        {
            _audioSource.enabled = true;

            if (_playOnAwake == true)
            {
                Play();
            }
        }

        /// <summary>
        /// 無効になったとき：予定していた再生を取り消す。
        /// </summary>
        private void OnDisable()
        {
            StopDelayedPlay();
            _audioSource.enabled = false;
        }

        // 非公開メソッド

        /// <summary>
        /// 再生の準備：音を選び、待ち時間や前の音のフェードアウトがあれば、その後に鳴らす。
        /// </summary>
        private void StartPlay(AudioSetup setup)
        {
            AudioSetup previousSetup = _currentSetup;
            _currentSetup = setup;

            LastPlayedClipIndex = NextClipIndex(setup);

            if (LastPlayedClipIndex < 0)
                return;

            if (_currentSetup.Clips[LastPlayedClipIndex] == null)
                return; // 再生するものがないなら、再生を始めない

            StopDelayedPlay();
            _playCount = 0;

            // 前の音がフェードアウトする設定なら、それが終わるまで待つ
            bool waitForFadeOut = IsPlaying == true && previousSetup != null && previousSetup.FadeOut > 0.01f;

            if (_currentSetup.Delay < 0.01f && waitForFadeOut == false)
            {
                PlayClip(LastPlayedClipIndex);
            }
            else
            {
                float delay = _currentSetup.Delay;

                if (waitForFadeOut == true)
                {
                    delay += previousSetup.FadeOut;
                    _audioSource.FadeOut(this, previousSetup.FadeOut);
                }

                _delayedPlayRoutine = StartCoroutine(PlayDelayed_Coroutine(delay, LastPlayedClipIndex));
            }
        }

        /// <summary>
        /// 実際に音を鳴らす：音量・高さを設定して再生し、くり返す設定なら次の再生を予約する。
        /// </summary>
        private void PlayClip(int clipIndex)
        {
            _audioSource.Stop();
            StopAllCoroutines(); // AudioSource のフェード処理を止める

            LastPlayedClipIndex = clipIndex;

            _audioSource.clip = _currentSetup.Clips[clipIndex];
            _audioSource.volume = _currentSetup.Volume;
            _audioSource.loop = _currentSetup.Loop;
            _audioSource.pitch = _currentSetup.Pitch + Random.Range(-_currentSetup.MaxPitchChange, _currentSetup.MaxPitchChange);

            if (_currentSetup.FadeIn > 0f)
            {
                _audioSource.FadeIn(this, _currentSetup.FadeIn, volume: _currentSetup.Volume);
            }
            else
            {
                _audioSource.Play();
            }

            _playCount++;

            if (_currentSetup.Repeat == true && _playCount < _currentSetup.RepeatPlayCount)
            {
                _delayedPlayRoutine = StartCoroutine(PlayDelayed_Coroutine(_audioSource.clip.length + _currentSetup.RepeatDelay, clipIndex));
            }
        }

        /// <summary>
        /// delay 秒待ってから鳴らすコルーチン。
        /// </summary>
        private IEnumerator PlayDelayed_Coroutine(float delay, int clipIndex)
        {
            if (delay > 0.01f)
            {
                yield return new WaitForSeconds(delay);
            }

            _delayedPlayRoutine = null;

            PlayClip(clipIndex);
        }

        /// <summary>
        /// 予約していた再生を取り消す。
        /// </summary>
        private void StopDelayedPlay()
        {
            if (_delayedPlayRoutine != null)
            {
                StopCoroutine(_delayedPlayRoutine);
                _delayedPlayRoutine = null;
            }
        }

        /// <summary>
        /// 次に鳴らす音の番号をランダムに選ぶ（前回と同じなら次の番号にずらす）。
        /// </summary>
        private int NextClipIndex(AudioSetup setup)
        {
            if (setup.Clips.Length == 0)
            {
                Debug.LogWarningFormat("Cannot play sound on {0} - missing audio clip", gameObject.name);
                return -1;
            }

            int clipIndex = Random.Range(0, setup.Clips.Length);

            if (clipIndex == LastPlayedClipIndex)
            {
                clipIndex = (clipIndex + 1) % setup.Clips.Length;
            }

            return clipIndex;
        }
    }
}
