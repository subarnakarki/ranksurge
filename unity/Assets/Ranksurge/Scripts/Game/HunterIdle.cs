using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Mixes a rig model's idle variants (Idle1-3, CombatIdle) into its looping Idle every few
    /// seconds, at a random moment per hunter, so a team never idles in step. The controller plays
    /// variant N once when IdleVariant is N at the end of an Idle loop, then returns to Idle.
    /// </summary>
    public sealed class HunterIdle : MonoBehaviour
    {
        static readonly int VariantId = Animator.StringToHash("IdleVariant");
        static readonly int IdleHash = Animator.StringToHash("Idle");
        Animator _animator;
        int _count;
        float _next;

        public void Init(Animator animator, int variants)
        {
            _animator = animator;
            _count = variants;
            _next = Random.Range(4f, 10f);
            enabled = variants > 0;
        }

        void Update()
        {
            if (_animator == null || _animator.runtimeAnimatorController == null) return;
            bool inIdle = _animator.GetCurrentAnimatorStateInfo(0).shortNameHash == IdleHash;
            if (!inIdle) { _animator.SetInteger(VariantId, 0); return; }
            _next -= Time.deltaTime;
            if (_next > 0) return;
            _animator.SetInteger(VariantId, Random.Range(1, _count + 1));
            _next = Random.Range(7f, 14f);
        }
    }
}
