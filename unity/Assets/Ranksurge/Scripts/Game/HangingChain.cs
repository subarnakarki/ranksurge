using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Kai's chain hangs from the pommel and swings: a verlet rope run after the animation. The links
    /// used to sit at fixed offsets from the wrist, so the chain stuck out stiffly whichever way the
    /// hand turned.
    /// </summary>
    public sealed class HangingChain : MonoBehaviour
    {
        const float Gravity = 9f, Damp = 0.965f, Step = 1f / 60f;

        Transform _pommel, _hips;
        Transform[] _links;
        Vector3 _local;
        Vector3[] _p, _q;
        float _seg, _u, _left;

        /// <summary>1 at rest; the chain pays out as an attack reaches.</summary>
        public float Reach = 1f;

        public void Init(Transform hand, Vector3 local, Transform hips, Transform[] links, float length, float u)
        {
            _pommel = hand; _local = local; _hips = hips; _links = links; _u = u;
            _seg = length / Mathf.Max(1, links.Length);
            _p = new Vector3[links.Length + 1];
            _q = new Vector3[links.Length + 1];
            Settle();
        }

        void OnEnable() { if (_p != null) Settle(); }

        void Settle()
        {
            var a = _pommel.TransformPoint(_local);
            for (int i = 0; i < _p.Length; i++) _p[i] = _q[i] = a + Vector3.down * (_seg * i);
        }

        void LateUpdate()
        {
            if (_p == null || !_pommel) return;
            var a = _pommel.TransformPoint(_local);
            if ((a - _p[0]).sqrMagnitude > 9f * _u * _u) Settle(); // the hunter was moved, not swung
            _left = Mathf.Min(_left + Time.deltaTime, 0.1f);
            float g = Gravity * _u * Step * Step, seg = _seg * Mathf.Max(0.2f, Reach);
            var from = _p[0];
            int steps = Mathf.FloorToInt(_left / Step);
            for (int s = 1; s <= steps; s++)
            {
                _left -= Step;
                _p[0] = Vector3.Lerp(from, a, s / (float)steps);
                for (int i = 1; i < _p.Length; i++)
                {
                    var v = (_p[i] - _q[i]) * Damp;
                    _q[i] = _p[i];
                    _p[i] += v + Vector3.down * g;
                }
                for (int k = 0; k < 12; k++)
                    for (int i = 1; i < _p.Length; i++)
                    {
                        var d = _p[i] - _p[i - 1];
                        float m = d.magnitude;
                        if (m < 1e-5f) continue;
                        d *= (m - seg) / m;
                        if (i == 1) _p[i] -= d;
                        else { _p[i] -= d * 0.5f; _p[i - 1] += d * 0.5f; }
                    }
                KeepOut();
            }
            for (int i = 0; i < _links.Length; i++)
            {
                if (!_links[i]) continue;
                var d = _p[i + 1] - _p[i];
                _links[i].position = (_p[i] + _p[i + 1]) * 0.5f;
                if (d.sqrMagnitude > 1e-8f)
                    _links[i].rotation = Quaternion.FromToRotation(Vector3.up, d) * Quaternion.Euler(0, i % 2 == 0 ? 90 : 0, 0) * _rest;
            }
        }

        /// <summary>The link prop's own import rotation (its long axis stands on +Y after it).</summary>
        public Quaternion Rest { set => _rest = value; }
        Quaternion _rest = Quaternion.identity;

        void KeepOut()
        {
            if (!_hips) return;
            var c = _hips.position;
            float r = 0.34f * _u, floor = c.y - 1.72f * _u;
            for (int i = 1; i < _p.Length; i++)
            {
                var d = new Vector3(_p[i].x - c.x, 0, _p[i].z - c.z);
                float m = d.magnitude;
                if (m < r && m > 1e-5f && _p[i].y < c.y + 0.9f * _u) _p[i] += d * ((r - m) / m);
                if (_p[i].y < floor) { _p[i].y = floor; _q[i] = Vector3.Lerp(_q[i], _p[i], 0.4f); }
            }
        }
    }
}
