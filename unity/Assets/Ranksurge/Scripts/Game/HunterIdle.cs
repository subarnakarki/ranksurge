using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Keeps a team from idling in step (2026-12-14 polish pass). Each hunter starts in a random one
    /// of its model's idle clips (Idle, Idle1-3, CombatIdle where the model has them) at a random
    /// point and speed, then blends to another random idle every one to three loops. It also keeps
    /// IdlePhase rolling, so a one-shot (attack, hit, victory) returns to a random point of Idle and
    /// a team hit by one sweep doesn't settle back in step. Models with only Idle still get the random
    /// start, speed and return point. See plans/2026-12-14-animation-polish.md.
    /// </summary>
    public sealed class HunterIdle : MonoBehaviour
    {
        static readonly int SpeedId = Animator.StringToHash("IdleSpeed");
        static readonly int PhaseId = Animator.StringToHash("IdlePhase");
        public const int Phases = 4;
        const float Blend = 0.35f;

        Animator _animator;
        string[] _states;
        int[] _hashes;
        int _current = -1;
        float _switchAt;

        /// <summary>The idle states for a model: Idle first, then the variants it has.</summary>
        public void Init(Animator animator, string[] variants)
        {
            _animator = animator;
            _states = new string[1 + (variants?.Length ?? 0)];
            _states[0] = "Idle";
            for (int i = 1; i < _states.Length; i++) _states[i] = variants[i - 1];
            _hashes = new int[_states.Length];
            for (int i = 0; i < _states.Length; i++) _hashes[i] = Animator.StringToHash(_states[i]);
            if (_animator == null || _animator.runtimeAnimatorController == null) { enabled = false; return; }
            int start = Random.Range(0, _states.Length);
            if (!_animator.HasState(0, _hashes[start])) start = 0;
            _animator.SetFloat(SpeedId, Random.Range(0.88f, 1.12f));
            _animator.Play(_hashes[start], 0, start == 0 ? Random.value : Random.Range(0f, 0.6f));
        }

        void Update()
        {
            if (_animator == null || _animator.runtimeAnimatorController == null) return;
            // Whatever is playing, the next return to Idle lands at a fresh random point.
            _animator.SetInteger(PhaseId, Random.Range(0, Phases));
            if (_animator.IsInTransition(0)) return;
            var st = _animator.GetCurrentAnimatorStateInfo(0);
            int k = System.Array.IndexOf(_hashes, st.shortNameHash);
            if (k < 0) { _current = -1; return; }
            if (k != _current)
            {
                // Just arrived: Idle loops one to three more times, a variant plays most of the way.
                _current = k;
                _switchAt = k == 0 ? st.normalizedTime + Random.Range(1f, 3f) : Random.Range(0.78f, 0.9f);
            }
            if (_states.Length < 2 || st.normalizedTime < _switchAt) return;
            int next = Random.Range(0, _states.Length - 1);
            if (next >= k) next++;
            if (!_animator.HasState(0, _hashes[next])) next = 0;
            if (next == k) return;
            _animator.SetFloat(SpeedId, Random.Range(0.88f, 1.12f));
            _animator.CrossFadeInFixedTime(_hashes[next], Blend, 0, next == 0 ? Random.value * 0.5f : 0f);
            _current = -1;
        }
    }

    /// <summary>
    /// Swallows root motion on a hunter model, so no clip can move or turn the unit: the body's turn
    /// and the locomotion steps that leave the pose go nowhere, and every clip ends facing the enemy.
    /// The battle moves units itself (lunges, knock-backs, the intro walk).
    /// </summary>
    public sealed class HunterRootLock : MonoBehaviour
    {
        void OnAnimatorMove() { }
    }
}
