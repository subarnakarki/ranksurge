using System.Collections.Generic;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Swings skirts, coats and trains. tools/models/skirt_bones.py hangs the cloth on chains of
    /// bones under the hips, named cloth_&lt;chain&gt;_&lt;joint&gt;, which no clip animates. After the
    /// animation each frame this moves them: they spring toward the modelled shape, keep their
    /// length, and are pushed out of both legs, so cloth no longer sticks to a thigh or boot.
    /// Models without such bones are left alone. tools/models/cloth_sim.py (the stretch gate) and
    /// the preview page run the same steps; change all three together.
    /// </summary>
    [DefaultExecutionOrder(200)] // after HunterRootLock has settled the body
    public sealed class HunterCloth : MonoBehaviour
    {
        const int Ring = 12, Passes = 5, SettleSteps = 30, MaxSteps = 3;
        const float Step = 1f / 60f, Damp = 0.88f, Bend = 0.4f;
        static readonly float[] Hold = { 1f, 0.30f, 0.17f, 0.12f, 0.09f };

        struct Touch { public int Seg; public float Reach; public Vector3 Out; }
        struct Sample { public int A, B; public Touch T0, T1, T2, T3; }

        Transform _hips, _ground;
        readonly Transform[] _leg = new Transform[6];
        readonly Vector3[] _legRest = new Vector3[6], _legNow = new Vector3[6];
        readonly Quaternion[] _segTurn = new Quaternion[4];
        Transform[] _node;
        Vector3[] _rest, _curl, _p, _q, _goal;
        Quaternion[] _restRot;
        float[] _len, _wide;
        int[] _linkA, _linkB;
        Sample[] _samples;
        Quaternion _hipsInv;
        Vector3 _last;
        float _legLen, _scale, _left;
        int _n;
        bool _ready, _settled;

        /// <summary>Call while the model still stands in its bind pose.</summary>
        public static void Attach(GameObject model, Transform ground)
        {
            var bones = new SortedDictionary<int, SortedDictionary<int, Transform>>();
            Transform hips = null;
            var leg = new Transform[6];
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.Substring(t.name.LastIndexOf(':') + 1);
                if (n == "Hips") hips = t;
                else if (n == "LeftUpLeg") leg[0] = t;
                else if (n == "LeftLeg") leg[1] = t;
                else if (n == "LeftFoot") leg[2] = t;
                else if (n == "RightUpLeg") leg[3] = t;
                else if (n == "RightLeg") leg[4] = t;
                else if (n == "RightFoot") leg[5] = t;
                else if (n.StartsWith("cloth_"))
                {
                    var part = n.Split('_');
                    if (part.Length != 3 || !int.TryParse(part[1], out int k) || !int.TryParse(part[2], out int j)) continue;
                    if (!bones.TryGetValue(k, out var chain)) bones[k] = chain = new SortedDictionary<int, Transform>();
                    chain[j] = t;
                }
            }
            if (bones.Count == 0 || hips == null) return;
            foreach (var l in leg) if (l == null) return;
            model.AddComponent<HunterCloth>().Init(hips, leg, bones, ground);
        }

        void Init(Transform hips, Transform[] leg, SortedDictionary<int, SortedDictionary<int, Transform>> bones, Transform ground)
        {
            _hips = hips; _ground = ground;
            _scale = Mathf.Abs(hips.lossyScale.x);
            var h0 = hips.position;
            _hipsInv = Quaternion.Inverse(hips.rotation);
            for (int i = 0; i < 6; i++) { _leg[i] = leg[i]; _legRest[i] = leg[i].position - h0; }
            _legLen = Vector3.Distance(_legRest[0], _legRest[1]) + Vector3.Distance(_legRest[1], _legRest[2]);
            if (_scale < 1e-6f || _legLen < 1e-5f) return;

            var keys = new List<int>(bones.Keys);
            foreach (int k in keys) _n = Mathf.Max(_n, bones[k].Count);
            foreach (int k in keys) if (bones[k].Count != _n) return;
            int count = keys.Count * _n;
            _node = new Transform[count];
            _rest = new Vector3[count]; _curl = new Vector3[count];
            _p = new Vector3[count]; _q = new Vector3[count]; _goal = new Vector3[count];
            _restRot = new Quaternion[count];
            _len = new float[count];
            for (int x = 0, i = 0; x < keys.Count; x++)
                foreach (var t in bones[keys[x]].Values)
                {
                    _node[i] = t; _rest[i] = t.position - h0; _restRot[i] = t.rotation;
                    i++;
                }
            for (int i = 0; i < count; i++)
            {
                int j = i % _n;
                if (j > 0) _len[i] = Vector3.Distance(_rest[i], _rest[i - 1]);
                if (j > 0 && j < _n - 1) _curl[i] = _rest[i] - (_rest[i - 1] + _rest[i + 1]) * 0.5f;
            }

            var a = new List<int>(); var b = new List<int>();
            var s = new List<Sample>();
            for (int x = 0; x < keys.Count; x++)
                for (int j = 1; j < _n; j++)
                {
                    s.Add(MakeSample(x * _n + j, x * _n + j));
                    s.Add(MakeSample(x * _n + j - 1, x * _n + j));
                }
            for (int x = 0; x < keys.Count && keys.Count > 1; x++)
            {
                int y = (x + 1) % keys.Count;
                if ((keys[y] - keys[x] + Ring) % Ring != 1) continue; // an open front: nothing between them
                for (int j = 1; j < _n; j++) { a.Add(x * _n + j); b.Add(y * _n + j); }
            }
            _linkA = a.ToArray(); _linkB = b.ToArray();
            _wide = new float[_linkA.Length];
            for (int e = 0; e < _wide.Length; e++)
            {
                int i = _linkA[e], k = _linkB[e];
                _wide[e] = Vector3.Distance(_rest[i], _rest[k]);
                s.Add(MakeSample(i, k));
                if (k % _n < _n - 1) { s.Add(MakeSample(i, k + 1)); s.Add(MakeSample(i + 1, k)); }
            }
            _samples = s.ToArray();
            _ready = true;
        }

        Sample MakeSample(int a, int b)
        {
            var p = (_rest[a] + _rest[b]) * 0.5f;
            return new Sample { A = a, B = b, T0 = RestTouch(p, 0), T1 = RestTouch(p, 1), T2 = RestTouch(p, 2), T3 = RestTouch(p, 3) };
        }

        Touch RestTouch(Vector3 p, int seg)
        {
            int i = Top(seg);
            Nearest(p, _legRest[i], _legRest[i + 1], out var c);
            var d = p - c;
            float m = d.magnitude;
            return new Touch { Seg = seg, Reach = m * 1.05f, Out = m > 1e-6f ? d / m : Vector3.forward };
        }

        /// <summary>Segments 0..3: left thigh, left shin, right thigh, right shin.</summary>
        static int Top(int seg) => seg / 2 * 3 + seg % 2;

        static float Nearest(Vector3 p, Vector3 a, Vector3 b, out Vector3 c)
        {
            var d = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, d) / Mathf.Max(1e-12f, d.sqrMagnitude));
            c = a + d * t;
            return t;
        }

        void OnEnable() { _settled = false; }

        /// <summary>
        /// Hangs the cloth on the pose the model stands in now, as the first frame in the game does.
        /// For tests and captures, which pose a model with SampleAnimation and draw or bake it at
        /// once, with no LateUpdate between.
        /// </summary>
        public static void PoseNow(GameObject model)
        {
            foreach (var c in model.GetComponentsInChildren<HunterCloth>(true)) { c._settled = false; c.LateUpdate(); }
        }

        void LateUpdate()
        {
            if (!_ready || !_hips) return;
            // Everything runs at the size the model had in Init; k takes it to today's size.
            float k = Mathf.Abs(_hips.lossyScale.x) / _scale;
            if (k < 1e-5f) return;
            var hp = _hips.position / k;
            var turn = _hips.rotation * _hipsInv;
            var yaw = Mathf.Abs(turn.y) + Mathf.Abs(turn.w) > 1e-4f ? new Quaternion(0, turn.y, 0, turn.w).normalized : Quaternion.identity;
            var lean = Quaternion.Slerp(yaw, turn, 0.4f); // cloth keeps hanging down when the hips tip
            for (int i = 0; i < _p.Length; i++)
            {
                int top = i - i % _n;
                _goal[i] = hp + turn * _rest[top] + lean * (_rest[i] - _rest[top]);
            }
            for (int i = 0; i < 6; i++) _legNow[i] = _leg[i].position / k;
            for (int seg = 0; seg < 4; seg++)
            {
                int i = Top(seg);
                _segTurn[seg] = Quaternion.FromToRotation(lean * (_legRest[i + 1] - _legRest[i]), _legNow[i + 1] - _legNow[i]) * lean;
            }
            float floor = (_ground ? _ground.position.y / k : float.NegativeInfinity) + 0.012f * _legLen;

            if (!_settled || (hp - _last).sqrMagnitude > 0.36f * _legLen * _legLen) // new, or moved rather than walked
            {
                for (int i = 0; i < _p.Length; i++) _p[i] = _q[i] = _goal[i];
                Simulate(SettleSteps, lean, floor);
                _left = 0; _settled = true;
            }
            else
            {
                _left = Mathf.Min(_left + Time.deltaTime, MaxSteps * Step + 0.001f);
                int steps = Mathf.FloorToInt(_left / Step);
                _left -= steps * Step;
                Simulate(steps, lean, floor);
            }
            _last = hp;

            for (int i = 0; i < _p.Length; i++)
            {
                int j = i % _n;
                Vector3 was = Vector3.zero, now = Vector3.zero;
                if (j < _n - 1) { was += (_rest[i + 1] - _rest[i]).normalized; now += (_p[i + 1] - _p[i]).normalized; }
                if (j > 0) { was += (_rest[i] - _rest[i - 1]).normalized; now += (_p[i] - _p[i - 1]).normalized; }
                _node[i].SetPositionAndRotation(_p[i] * k, Quaternion.FromToRotation(turn * was, now) * turn * _restRot[i]);
            }
        }

        void Simulate(int steps, Quaternion lean, float floor)
        {
            for (int s = 0; s < steps; s++)
            {
                for (int i = 0; i < _p.Length; i++)
                {
                    int j = i % _n;
                    if (j == 0) { _p[i] = _q[i] = _goal[i]; continue; }
                    var v = (_p[i] - _q[i]) * Damp;
                    _q[i] = _p[i];
                    _p[i] = Vector3.Lerp(_p[i] + v, _goal[i], Hold[Mathf.Min(j, Hold.Length - 1)]);
                }
                for (int it = 0; it < Passes; it++)
                {
                    KeepLength();
                    KeepCurve(lean);
                    KeepWidth();
                    for (int i = 0; i < _samples.Length; i++)
                    {
                        PushOut(_samples[i], _samples[i].T0);
                        PushOut(_samples[i], _samples[i].T1);
                        PushOut(_samples[i], _samples[i].T2);
                        PushOut(_samples[i], _samples[i].T3);
                    }
                    for (int i = 0; i < _p.Length; i++)
                        if (i % _n > 0 && _p[i].y < floor) _p[i].y = floor;
                }
            }
        }

        void KeepLength()
        {
            for (int i = 0; i < _p.Length; i++)
            {
                if (i % _n == 0) continue;
                var d = _p[i] - _p[i - 1];
                float m = d.magnitude;
                if (m < 1e-6f) continue;
                d *= (m - _len[i]) / m;
                if (i % _n == 1) _p[i] -= d;
                else { _p[i] -= d * 0.6f; _p[i - 1] += d * 0.4f; }
            }
        }

        void KeepCurve(Quaternion lean)
        {
            for (int i = 0; i < _p.Length; i++)
            {
                int j = i % _n;
                if (j == 0 || j == _n - 1) continue;
                var d = ((_p[i - 1] + _p[i + 1]) * 0.5f + lean * _curl[i] - _p[i]) * Bend;
                _p[i] += d;
                _p[i + 1] -= d * 0.5f;
                if (j > 1) _p[i - 1] -= d * 0.5f;
            }
        }

        void KeepWidth()
        {
            for (int e = 0; e < _linkA.Length; e++)
            {
                int a = _linkA[e], b = _linkB[e];
                var d = _p[b] - _p[a];
                float m = d.magnitude, w = _wide[e];
                float over = m > 1.12f * w ? m - 1.12f * w : m < 0.7f * w ? m - 0.7f * w : 0;
                if (over == 0 || m < 1e-6f) continue;
                d *= 0.5f * over / m;
                _p[a] += d; _p[b] -= d;
            }
        }

        void PushOut(in Sample s, in Touch t)
        {
            int i = Top(t.Seg);
            var x = (_p[s.A] + _p[s.B]) * 0.5f;
            float at = Nearest(x, _legNow[i], _legNow[i + 1], out var c);
            float thick = t.Seg % 2 == 0 ? Mathf.Lerp(0.102f, 0.077f, at) : Mathf.Lerp(0.077f, 0.066f, at);
            float r = Mathf.Min((thick + 0.028f) * _legLen, t.Reach);
            var d = x - c;
            float m = d.magnitude;
            var side = _segTurn[t.Seg] * t.Out;
            // inside the leg, or the leg has passed right through to the cloth's far side
            if (m >= r && !(Vector3.Dot(d, side) < 0 && m < 3 * r && at > 0 && at < 1)) return;
            d += side * (0.8f * r);
            float l = d.magnitude;
            if (l < 1e-6f) return;
            d = c + d * (r / l) - x;
            if (s.A == s.B) { _p[s.A] += d; return; }
            bool pa = s.A % _n > 0, pb = s.B % _n > 0;
            float u = pa && pb ? 1f : 1.5f;
            if (pa) _p[s.A] += d * u;
            if (pb) _p[s.B] += d * u;
        }
    }
}
