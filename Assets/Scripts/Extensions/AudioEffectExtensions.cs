namespace FusionCasualMMO
{
    /// <summary>
    /// AudioEffect の配列に「PlaySound」メソッドを追加する拡張メソッド集。
    /// </summary>
    // 拡張メソッド：static クラスの static メソッドの最初の引数に this を付けると、
    // その型のメソッドのように「effects.PlaySound(…)」と呼べるようになる。
    public static class AudioEffectExtensions
    {
        /// <summary>
        /// AudioEffect コンポーネントの配列を使って、指定したオーディオ設定で音の再生を試みる。
        /// </summary>
        /// <param name="effects">再生に使う AudioEffect コンポーネントの配列</param>
        /// <param name="setup">クリップや設定を含むオーディオ設定</param>
        /// <param name="force">空いている AudioEffect がないときの振る舞い</param>
        /// <returns>再生できた場合は true、それ以外は false</returns>
        public static bool PlaySound(this AudioEffect[] effects, AudioSetup setup, EForceBehaviour force = EForceBehaviour.None)
        {
            // 再生する道具や音がなければ何もしない
            if (effects == null)
                return false;

            if (setup.Clips == null || setup.Clips.Length == 0)
                return false;

            // 強制的に再生する場合に備えて、一番ふさわしい候補を記録しておく
            // （0.5 秒以上再生した音だけを中断の候補にする）
            AudioEffect bestPlayingEffect = null;
            float bestTime = 0.5f;

            for (int i = 0; i < effects.Length; i++)
            {
                var audioEffect = effects[i];

                // 再生中でない最初の AudioEffect を使う
                if (audioEffect.IsPlaying == false)
                {
                    audioEffect.Play(setup);
                    return true;
                }

                bool chooseAudioEffect = false;

                // 強制再生の設定に従って、中断させるのに一番ふさわしい再生中の AudioEffect を選ぶ
                // （再生時間が長いもの＝そろそろ終わってもよい音ほど選ばれる）
                switch (force)
                {
                    case EForceBehaviour.ForceDifferentSetup: // 別の種類の音を中断してよい
                        chooseAudioEffect = audioEffect.AudioSource.time > bestTime && audioEffect.CurrentSetup != setup;
                        break;
                    case EForceBehaviour.ForceSameSetup:      // 同じ種類の音だけ中断してよい
                        chooseAudioEffect = audioEffect.AudioSource.time > bestTime && audioEffect.CurrentSetup == setup;
                        break;
                    case EForceBehaviour.ForceAny:            // どの音を中断してもよい
                        chooseAudioEffect = audioEffect.AudioSource.time > bestTime;
                        break;
                }

                // 今までの候補より長く再生していれば、候補を入れ替える
                if (chooseAudioEffect)
                {
                    bestPlayingEffect = audioEffect;
                    bestTime = audioEffect.AudioSource.time;
                }
            }

            if (force == EForceBehaviour.None)
                return false; // 空いている AudioEffect がない

            // 候補が見つかったら、それを中断して再生する
            if (bestPlayingEffect != null)
            {
                bestPlayingEffect.Play(setup, force);
                return true;
            }

            return false;
        }
    }
}
