using Fusion;
using System.Collections.Generic;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>自分の周囲に一度だけ範囲効果を発生させるアビリティ。</summary>
    public class RadialAbility : Ability
    {
        [SerializeField, Min(0.1f)] private float _radius = 3f;
        [SerializeField, Min(0)] private int _damage = 10;
        [SerializeField, Min(0)] private int _damagePerLevel = 1;
        [SerializeField, Min(0f)] private float _hitDelay = 0.3f;
        [SerializeField, Min(0.01f)] private float _duration = 1f;
        [SerializeField] private LayerMask _hitMask;
        [SerializeField] private ParticleSystem _effect;

        private bool _pending;
        private readonly Collider[] _hits = new Collider[128];
        private readonly HashSet<Health> _targets = new();

        protected override bool CanExitState(AgentStateBehaviour nextState)
        {
            base.CanExitState(nextState);
            return Machine.StateTime >= _duration;
        }

        protected override void OnEnterState()
        {
            base.OnEnterState();
            _pending = true;
        }

        protected override void OnFixedUpdate()
        {
            base.OnFixedUpdate();
            if (_pending && Machine.StateTime >= _hitDelay)
            {
                _pending = false;
                ApplyAreaEffect();
            }

            if (Machine.StateTime >= _duration)
                Machine.TryDeactivateState(StateId);
        }

        private void ApplyAreaEffect()
        {
            if (!HasStateAuthority)
                return;

            _targets.Clear();
            int count = Runner.GetPhysicsScene().OverlapSphere(
                Owner.KCC.Position + Vector3.up, _radius, _hits,
                _hitMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                if (_hits[i].GetComponentInParent<Enemy>() == null)
                    continue;
                var health = _hits[i].GetComponentInParent<Health>();
                if (health != null && health.Object != null && health.Object.IsValid && _targets.Add(health))
                    health.TakeHit(_damage + _damagePerLevel * Owner.Level, Owner.Object.Id);
            }
        }

        protected override void OnEnterStateRender()
        {
            base.OnEnterStateRender();
            if (_effect != null)
                _effect.Play();
        }

        protected override void OnExitStateRender()
        {
            if (_effect != null)
                _effect.Stop();
            base.OnExitStateRender();
        }
    }
}
