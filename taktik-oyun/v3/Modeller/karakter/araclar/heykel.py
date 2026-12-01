"""Kodla heykel: yüzeye oturan çizgi fırçası (videodaki Draw / Crease / Inflate fırçalarının karşılığı).
Heykel(me): co, nor, bvh, disp. stroke(points, amount, sigma, ...) → disp birikir; apply() normal yönünde uygular."""
import math
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree


class Heykel:
    def __init__(self, me, obj=None):
        self.me = me
        n = len(me.vertices)
        self.co = np.empty(n * 3); me.vertices.foreach_get("co", self.co); self.co = self.co.reshape(-1, 3)
        self.nor = np.empty(n * 3); me.vertex_normals.foreach_get("vector", self.nor); self.nor = self.nor.reshape(-1, 3)
        if obj is not None:
            import bpy
            self.bvh = BVHTree.FromObject(obj, bpy.context.evaluated_depsgraph_get())
        else:
            self.bvh = BVHTree.FromPolygons([tuple(v) for v in self.co], [tuple(p.vertices) for p in me.polygons])
        self.disp = np.zeros(n)
        self._sub = np.arange(0, n, 37)

    def snap(self, x, z, side="front", y=None):
        if side == "front": o, d = Vector((x, -0.5, z)), Vector((0, 1, 0))
        else:
            s = 1 if x >= 0 else -1; o, d = Vector((s * 0.5, y, z)), Vector((-s, 0, 0))
        h = self.bvh.ray_cast(o, d)
        return np.array(h[0]) if h[0] is not None else None

    def F(self, x, z): return self.snap(x, z)
    def S(self, x, z, y): return self.snap(x, z, "side", y)

    def stroke(self, pts, amount, sigma, mirror=True, asym=0.88, taper=False, normal_gate=0.55, wobble=0.0, seed=0, profile="gauss"):
        """pts: x>0 tarafındaki yüzey noktaları. profile 'gauss' yumuşak, 'crease' keskin V oluk (kırışık)."""
        rng = np.random.default_rng(seed)
        for side in ([1, -1] if mirror else [1]):
            P = np.array([p * np.array([side, 1, 1]) for p in pts if p is not None])
            if len(P) == 0: continue
            amt = amount * (1.0 if side > 0 else asym)
            lo = P.min(0) - 4 * sigma; hi = P.max(0) + 4 * sigma
            idx = np.nonzero(np.all((self.co > lo) & (self.co < hi), axis=1))[0]
            if len(idx) == 0: continue
            Q = self.co[idx]; best = np.full(len(idx), 1e9); tpar = np.zeros(len(idx)); near = np.zeros(len(idx), int)
            if len(P) == 1:
                best = np.linalg.norm(Q - P[0], axis=1)
            else:
                L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])
                for k in range(len(P) - 1):
                    A, B = P[k], P[k + 1]; AB = B - A; l2 = max(AB @ AB, 1e-12)
                    t = np.clip(((Q - A) @ AB) / l2, 0, 1); d = np.linalg.norm(Q - (A + t[:, None] * AB), axis=1)
                    b = d < best; best[b] = d[b]; tpar[b] = (L[k] + t[b] * math.sqrt(l2)) / max(L[-1], 1e-9)
                    near[b] = np.where(t[b] < 0.5, k, k + 1)
            if profile == "crease": w = np.clip(1 - best / (2.2 * sigma), 0, 1) ** 2.2
            else: w = np.exp(-0.5 * (best / sigma) ** 2)
            if taper: w *= np.sin(np.clip(tpar, 0, 1) * math.pi) ** 0.6
            if wobble > 0:                       # çizgi boyunca derinlik dalgalanması (kırışık kesik kesik olur)
                ph = rng.uniform(0, 6.28, 3)
                w *= np.clip(1 - wobble + wobble * (0.5 + 0.5 * np.sin(tpar * 17 + ph[0]) * np.sin(tpar * 7.3 + ph[1])), 0, 1)
            if normal_gate is not None:
                sub = self._sub
                Pn = np.array([self.nor[sub[np.argmin(np.linalg.norm(self.co[sub] - p_, axis=1))]] for p_ in P])
                if len(P) == 1: near[:] = 0
                dot = np.einsum("ij,ij->i", self.nor[idx], Pn[near])
                w *= np.clip((dot - normal_gate) / 0.35, 0, 1)
            self.disp[idx] += amt * w

    def apply(self, lo=-0.004, hi=0.006):
        d = np.clip(self.disp, lo, hi)
        self.co += self.nor * d[:, None]
        self.me.vertices.foreach_set("co", self.co.ravel()); self.me.update()
        r = (float(d.min()), float(d.max())); self.disp[:] = 0
        return r
