"""The cloth bones' motion for the stretch gate: the steps of HunterCloth.cs, for many poses at once.

settle(rest, poses) takes the bind-pose matrices and F posed frames of the hips and legs
and returns where every cloth_<chain>_<joint> bone comes to rest in each frame. Matrices
are 4x4 with +Y up and the floor at y = floor. Plain numpy; keep it in step with
unity/Assets/Ranksurge/Scripts/Game/HunterCloth.cs and the preview page.
"""

import re

import numpy as np

RING, PASSES, STEPS = 12, 5, 30
HOLD = (1.0, 0.30, 0.17, 0.12, 0.09)
LEGS = ["LeftUpLeg", "LeftLeg", "LeftFoot", "RightUpLeg", "RightLeg", "RightFoot"]


def is_cloth(name):
    return re.fullmatch(r"cloth_\d+_\d+", name) is not None


def quat(M):
    """(...,3,3) rotation, any uniform scale, to (...,4) x y z w."""
    M = M / np.linalg.norm(M, axis=-2, keepdims=True)
    k = np.zeros(M.shape[:-2] + (4, 4))
    m = lambda i, j: M[..., i, j]  # noqa: E731
    k[..., 0, 0] = m(0, 0) - m(1, 1) - m(2, 2)
    k[..., 1, 1] = m(1, 1) - m(0, 0) - m(2, 2)
    k[..., 2, 2] = m(2, 2) - m(0, 0) - m(1, 1)
    k[..., 3, 3] = m(0, 0) + m(1, 1) + m(2, 2)
    for a, b, v in ((0, 1, m(0, 1) + m(1, 0)), (0, 2, m(0, 2) + m(2, 0)), (1, 2, m(1, 2) + m(2, 1)),
                    (0, 3, m(2, 1) - m(1, 2)), (1, 3, m(0, 2) - m(2, 0)), (2, 3, m(1, 0) - m(0, 1))):
        k[..., a, b] = k[..., b, a] = v
    return np.linalg.eigh(k)[1][..., -1]


def mat(q):
    x, y, z, w = np.moveaxis(q / np.linalg.norm(q, axis=-1, keepdims=True), -1, 0)
    return np.stack([1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w),
                     2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w),
                     2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)], -1).reshape(q.shape[:-1] + (3, 3))


def from_to(a, b):
    """Shortest rotation taking a to b, (...,3) each."""
    a, b = (v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12) for v in np.broadcast_arrays(a, b))
    q = np.concatenate([np.cross(a, b), 1 + (a * b).sum(-1, keepdims=True)], -1)
    q[q[..., 3] < 1e-8] = (1, 0, 0, 0)
    return mat(q)


def slerp(a, b, t):
    d = (a * b).sum(-1, keepdims=True)
    b, d = np.where(d < 0, -b, b), np.minimum(np.abs(d), 1)
    o = np.arccos(d)
    s = np.sin(o)
    k = np.where(s < 1e-6, 1 - t, np.sin((1 - t) * o) / np.maximum(s, 1e-9))
    j = np.where(s < 1e-6, t, np.sin(t * o) / np.maximum(s, 1e-9))
    return a * k + b * j


def rot(R, v):
    return np.einsum("...ij,...j->...i", R, v)


def settle(rest, poses, floor=0.0):
    names = sorted((n for n in rest if is_cloth(n)), key=lambda n: [int(v) for v in n.split("_")[1:]])
    keys = sorted({int(n.split("_")[1]) for n in names})
    N = len(names) // len(keys)
    F = len(poses["Hips"])
    h0 = rest["Hips"][:3, 3]
    X = np.array([rest[n][:3, 3] - h0 for n in names])
    X0 = [rest[n][:3, :3] for n in names]  # with its scale: some files are in centimetres
    L0 = np.array([rest[n][:3, 3] - h0 for n in LEGS])
    leg = np.linalg.norm(L0[0] - L0[1]) + np.linalg.norm(L0[1] - L0[2])
    hp = poses["Hips"][:, :3, 3]
    unit = lambda M: M / np.linalg.norm(M, axis=-2, keepdims=True)  # noqa: E731
    D = unit(poses["Hips"][:, :3, :3]) @ unit(rest["Hips"][:3, :3]).T
    q = quat(D)
    yaw = q * (0, 1, 0, 1)
    yaw /= np.maximum(np.linalg.norm(yaw, axis=1, keepdims=True), 1e-9)
    lean = mat(slerp(yaw, q, 0.4))
    top = np.arange(len(X)) // N * N
    T = hp[:, None] + rot(D[:, None], X[top][None]) + rot(lean[:, None], (X - X[top])[None])
    L = np.stack([poses[n][:, :3, 3] for n in LEGS], 1)
    first = [0, 1, 3, 4]
    turn = [from_to(rot(lean, (L0[i + 1] - L0[i])[None]), L[:, i + 1] - L[:, i]) @ lean for i in first]
    floor = floor + 0.012 * leg

    def near(p, a, b):
        d = b - a
        t = np.clip(((p - a) * d).sum(-1) / np.maximum((d * d).sum(-1), 1e-12), 0, 1)
        return t, a + d * t[..., None]

    links = [(x * N + j, (x + 1) % len(keys) * N + j) for x, k in enumerate(keys) for j in range(1, N)
             if len(keys) > 1 and (keys[(x + 1) % len(keys)] - k + RING) % RING == 1]
    pairs = [p for x in range(len(keys)) for j in range(1, N) for p in ((x * N + j,) * 2, (x * N + j - 1, x * N + j))]
    for a, b in links:
        pairs += [(a, b)] + ([(a, b + 1), (a + 1, b)] if b % N < N - 1 else [])
    touch = []
    for a, b in pairs:
        for s, i in enumerate(first):
            p = (X[a] + X[b]) / 2
            _, c = near(p, L0[i], L0[i + 1])
            m = np.linalg.norm(p - c)
            touch.append((a, b, s, i, m * 1.05, rot(turn[s], ((p - c) / max(m, 1e-9))[None])))
    P, Q = T.copy(), T.copy()
    size = lambda d: np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-9)  # noqa: E731
    for _ in range(STEPS):
        for i in range(len(X)):
            j = i % N
            if not j:
                P[:, i] = Q[:, i] = T[:, i]
                continue
            v = (P[:, i] - Q[:, i]) * 0.88
            Q[:, i] = P[:, i]
            g = HOLD[min(j, 4)]
            P[:, i] = (P[:, i] + v) * (1 - g) + T[:, i] * g
        for _ in range(PASSES):
            for i in range(len(X)):
                if i % N:
                    d = P[:, i] - P[:, i - 1]
                    m = size(d)
                    d = d * (m - np.linalg.norm(X[i] - X[i - 1])) / m
                    if i % N == 1:
                        P[:, i] -= d
                    else:
                        P[:, i] -= 0.6 * d
                        P[:, i - 1] += 0.4 * d
            for i in range(len(X)):
                j = i % N
                if j and j < N - 1:
                    d = 0.4 * ((P[:, i - 1] + P[:, i + 1]) / 2 + rot(lean, (X[i] - (X[i - 1] + X[i + 1]) / 2)[None]) - P[:, i])
                    P[:, i] += d
                    P[:, i + 1] -= d / 2
                    if j > 1:
                        P[:, i - 1] -= d / 2
            for a, b in links:
                w = np.linalg.norm(X[a] - X[b])
                d = P[:, b] - P[:, a]
                m = size(d)
                d = d * 0.5 * (np.maximum(m - 1.12 * w, 0) + np.minimum(m - 0.7 * w, 0)) / m
                P[:, a] += d
                P[:, b] -= d
            for a, b, s, i, reach, side in touch:
                x = (P[:, a] + P[:, b]) / 2
                t, c = near(x, L[:, i], L[:, i + 1])
                r = 0.102 - 0.025 * t if s % 2 == 0 else 0.077 - 0.011 * t
                r = np.minimum((r + 0.028) * leg, reach)
                d = x - c
                m = np.linalg.norm(d, axis=1)
                hit = (m < r) | (((d * side).sum(1) < 0) & (m < 3 * r) & (t > 0) & (t < 1))
                if not hit.any():
                    continue
                d = d + side * (0.8 * r)[:, None]
                d = (c + d * r[:, None] / size(d) - x) * hit[:, None]
                if a == b:
                    P[:, a] += d
                    continue
                pa, pb = a % N > 0, b % N > 0
                u = 1.0 if pa and pb else 1.5
                if pa:
                    P[:, a] += d * u
                if pb:
                    P[:, b] += d * u
            free = np.arange(len(X)) % N > 0
            P[:, free, 1] = np.maximum(P[:, free, 1], floor)
    out = {}
    n1 = lambda v: v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)  # noqa: E731
    for i, n in enumerate(names):
        was, now = np.zeros(3), np.zeros((F, 3))
        if i % N < N - 1:
            was, now = was + n1(X[i + 1] - X[i]), now + n1(P[:, i + 1] - P[:, i])
        if i % N:
            was, now = was + n1(X[i] - X[i - 1]), now + n1(P[:, i] - P[:, i - 1])
        M = np.tile(np.eye(4), (F, 1, 1))
        M[:, :3, :3] = from_to(rot(D, was[None]), now) @ D @ X0[i]
        M[:, :3, 3] = P[:, i]
        out[n] = M
    return out
