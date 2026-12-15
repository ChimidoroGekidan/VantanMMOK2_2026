using System.Collections;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// AudioSource に、フェードイン・フェードアウト・クロスフェードの機能を追加する拡張メソッド集。
    /// （主に BGM の切り替えに使う）
    /// </summary>
    public static class AudioSourceExtensions
    {
        // 定数

        private const float MIN_DURATION = 0.05f; // これより短いフェードは、フェードせずにすぐ切り替える

        // 公開メソッド

        /// <summary>
        /// 音量 0 から指定の音量まで、だんだん大きくしながら再生する。
        /// behavior：コルーチンを動かすための MonoBehaviour（static メソッドは自分でコルーチンを動かせないため）。
        /// </summary>
        public static Coroutine FadeIn(this AudioSource source, MonoBehaviour behavior, float duration = 1f, float delay = 0f, float volume = 1f)
        {
            // 時間が短く待ち時間もなければ、すぐに再生する
            if (duration < MIN_DURATION && delay <= 0f)
            {
                source.Play();
                source.volume = volume;
                return null;
            }

            // 音量 0 から始めて、コルーチンで少しずつ上げる
            source.volume = 0f;
            return behavior.StartCoroutine(Fade_Coroutine(source, volume, duration, delay));
        }

        /// <summary>
        /// 今の音量から 0 まで、だんだん小さくして止める。
        /// </summary>
        public static Coroutine FadeOut(this AudioSource source, MonoBehaviour behavior, float duration = 1f, float delay = 0f)
        {
            // 時間が短い、または再生していなければ、すぐに止める
            if ((duration < MIN_DURATION && delay <= 0f) || source.isPlaying == false)
            {
                source.Stop();
                source.volume = 0f;
                return null;
            }

            return behavior.StartCoroutine(Fade_Coroutine(source, 0f, duration, delay));
        }

        /// <summary>
        /// 今の曲をフェードアウトしてから、別の曲（clip）をフェードインする。
        /// </summary>
        public static Coroutine CrossFade(this AudioSource source, MonoBehaviour behavior, AudioClip clip, float fadeOut = 1f, float fadeIn = 1f, float fadeOutDelay = 0f, float fadeInDelay = 0f, float volume = 1f)
        {
            // フェードアウトが不要なら、すぐに曲を差し替えてフェードインだけ行う
            if (fadeOut < MIN_DURATION || source.isPlaying == false)
            {
                source.Stop();
                source.clip = clip;
                source.volume = 0f;
                return FadeIn(source, behavior, fadeIn, fadeOutDelay + fadeOut + fadeInDelay, volume);
            }

            return behavior.StartCoroutine(CrossFade_Coroutine(source, clip, fadeOut, fadeIn, fadeOutDelay, fadeInDelay, volume));
        }

        // 非公開メソッド

        /// <summary>
        /// 音量を targetVolume まで、duration 秒かけて変えるコルーチン。
        /// コルーチン：yield return で処理を一時停止し、次のフレームなどで続きから再開できるメソッド。
        /// </summary>
        private static IEnumerator Fade_Coroutine(AudioSource source, float targetVolume, float duration, float delay)
        {
            // 待ち時間があれば、まず待つ
            if (delay > 0f)
            {
                yield return new WaitForSeconds(delay);
            }

            float startVolume = source.volume;
            float time = 0f;

            if (source.isPlaying == false)
            {
                source.Play();
            }

            // 毎フレーム、経過時間の割合に応じて音量を変える（yield return null で1フレーム待つ）
            while (time < duration)
            {
                source.volume = Mathf.Lerp(startVolume, targetVolume, time / duration);
                time += Time.deltaTime;

                yield return null;
            }

            // 最後にぴったり目標の音量にする。0 なら再生を止める
            source.volume = targetVolume;

            if (targetVolume == 0f)
            {
                source.Stop();
            }
        }

        /// <summary>
        /// フェードアウト → 曲の差し替え → フェードイン を順番に行うコルーチン。
        /// </summary>
        private static IEnumerator CrossFade_Coroutine(AudioSource source, AudioClip clip, float fadeOut, float fadeIn, float fadeOutDelay, float fadeInDelay, float volume)
        {
            // yield return で別のコルーチンを呼ぶと、それが終わるまで待つ
            yield return Fade_Coroutine(source, 0f, fadeOut, fadeOutDelay);

            source.clip = clip;

            yield return Fade_Coroutine(source, volume, fadeIn, fadeInDelay);
        }
    }
}
