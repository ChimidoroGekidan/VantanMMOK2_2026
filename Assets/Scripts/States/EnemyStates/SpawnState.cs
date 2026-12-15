using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// 敵の出現アニメーションとエフェクトの一連の流れを担当する。
    /// </summary>
    public class SpawnState : AgentStateBehaviour
    {
        // 非公開メンバー

        [SerializeField, Tooltip("Duration of the spawn animation sequence before transitioning to the next state")]
        private float _spawnTime = 0.5f;        // 出現演出の時間（この間は他の行動をしない）

        [SerializeField, Tooltip("Sound effect played during the spawn sequence")]
        private AudioSetup _spawnSoundEffect;   // 出現の効果音

        [SerializeField, Tooltip("Voice line or speech played during spawn")]
        private AudioSetup _spawnSpeech;        // 出現の声

        [SerializeField, Tooltip("Visual particle effect system played during spawn")]
        private ParticleSystem _spawnParticle;  // 出現のエフェクト

        // StateBehaviour の処理

        /// <summary>
        /// ステートに入ったときの「見た目」の処理（全員の画面で実行される）。
        /// </summary>
        protected override void OnEnterStateRender()
        {
            // 設定されていれば効果音を再生する
            Owner.PlaySoundEffect(_spawnSoundEffect);
            Owner.PlaySpeech(_spawnSpeech);

            // 出現アニメーションを再生する
            Owner.Animator.SetTrigger(AnimatorId.Respawn);

            if (_spawnParticle != null)
            {
                _spawnParticle.Play();
            }
        }

        /// <summary>
        /// ステート中、ティックごとに呼ばれる。出現演出の時間が終わったらステートを終える。
        /// </summary>
        protected override void OnFixedUpdate()
        {
            if (Machine.StateTime > _spawnTime)
            {
                Machine.TryDeactivateState(StateId);
            }
        }
    }
}
