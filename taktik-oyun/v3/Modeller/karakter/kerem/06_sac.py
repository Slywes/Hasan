"""Aşama 6 · Kıl sistemleri (videodaki 5:45–6:10: saç, kaş, kirpik, sakal; Principled Hair BSDF).
Blender 5 Curves (hair) nesneleri, kafa yüzeyinden alanla orantılı örneklenen köklerden numpy ile büyütülür:
  Sac    : kısa saç (≈ 7 mm, geriye/aşağı taranmış), 'scalp' bölgesi, ≈ 140 bin tel
  Kas    : kaş yayı; iç uçta yukarı, gövdede dışa-aşağı yatık, 6–10 mm, ≈ 4 bin tel
  Kirpik : üst kapak kenarı, öne ve yukarı kıvrık 8–10 mm; alt kapak 4–5 mm
  Sakal  : 3 günlük (1,2–2 mm), 'mavi' bölgesi, ≈ 25 bin tel
Kök yoğunluğu bölge maskesine göre; tel yönü = yüzey normali ile tarama yönü karışımı + rastgelelik.
blender -b kerem.blend -P 06_sac.py"""
import bpy, math, sys
import numpy as np

rng = np.random.default_rng(42)
head = bpy.data.objects["Kerem_Bas"]; me = head.data
for n in ("Sac", "Kas", "Kirpik", "Sakal"):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o)

nv = len(me.vertices)
co = np.empty(nv * 3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
vn = np.empty(nv * 3); me.vertex_normals.foreach_get("vector", vn); vn = vn.reshape(-1, 3)
me.calc_loop_triangles()
tri = np.empty(len(me.loop_triangles) * 3, np.int64); me.loop_triangles.foreach_get("vertices", tri); tri = tri.reshape(-1, 3)
A, B, C = co[tri[:, 0]], co[tri[:, 1]], co[tri[:, 2]]
area = 0.5 * np.linalg.norm(np.cross(B - A, C - A), axis=1)
def attr(name):
    a = me.attributes.get(name); v = np.zeros(nv)
    if a: a.data.foreach_get("value", v)
    return v
def group(name):
    g = head.vertex_groups.get(name); w = np.zeros(nv)
    if g is None: return w
    gi = g.index
    for v in me.vertices:
        for e in v.groups:
            if e.group == gi: w[v.index] = e.weight
    return w


def sample(mask_v, count):
    """Üçgen alanı × maske ile orantılı rastgele kökler (barisentrik)."""
    mt = mask_v[tri].mean(1) * area
    p = mt / mt.sum(); idx = rng.choice(len(tri), size=count, p=p)
    u = rng.random(count); v = rng.random(count); f = u + v > 1; u[f] = 1 - u[f]; v[f] = 1 - v[f]
    P = A[idx] + (B[idx] - A[idx]) * u[:, None] + (C[idx] - A[idx]) * v[:, None]
    N = vn[tri[idx, 0]] + vn[tri[idx, 1]] + vn[tri[idx, 2]]; N /= np.linalg.norm(N, axis=1, keepdims=True)
    return P, N


def unit(v): return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)


def grow(P, N, comb, length, lift, segs, curl=0.0, jitter=0.25):
    """Kök P, normal N, tarama yönü comb (yüzeye teğete izdüşürülür). lift: normale yatma açısı katsayısı."""
    k = len(P)
    t = comb - (comb * N).sum(1, keepdims=True) * N; t = unit(t + rng.normal(0, jitter, (k, 3)) * 0.5)
    pts = np.zeros((k, segs + 1, 3)); pts[:, 0] = P
    d = unit(t * (1 - lift)[:, None] + N * lift[:, None]) if np.ndim(lift) else unit(t * (1 - lift) + N * lift)
    L = length / segs
    for s in range(1, segs + 1):
        # uca doğru tarama yönüne yatar (+ kıvrım: normale doğru büküm)
        bend = s / segs
        dd = unit(d * (1 - 0.35 * bend) + t * 0.35 * bend + N * curl * bend)
        pts[:, s] = pts[:, s - 1] + dd * L[:, None] + N * (0.04 * L)[:, None]   # kavisli kafada deriye gömülmesin
    return pts


def make(name, pts, r_root, r_tip, mat):
    k, n1, _ = pts.shape
    cv = bpy.data.hair_curves.new(name)
    cv.add_curves([n1] * k)
    cv.attributes["position"].data.foreach_set("vector", pts.reshape(-1).astype(np.float32))
    rad = np.linspace(r_root, r_tip, n1)[None, :].repeat(k, 0).reshape(-1).astype(np.float32)
    ra = cv.attributes.get("radius") or cv.attributes.new("radius", "FLOAT", "POINT")
    ra.data.foreach_set("value", rad)
    cv.materials.append(mat)
    o = bpy.data.objects.new(name, cv); bpy.context.scene.collection.objects.link(o)
    o.matrix_world = head.matrix_world
    print(name, "tel", k, "nokta/tel", n1)
    return o


def hair_mat(name, melanin, red, rough, coat=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    h = nt.nodes.new("ShaderNodeBsdfHairPrincipled")
    try: h.parametrization = "MELANIN"
    except Exception: pass
    h.inputs["Melanin"].default_value = melanin; h.inputs["Melanin Redness"].default_value = red
    h.inputs["Roughness"].default_value = rough; h.inputs["Radial Roughness"].default_value = 0.4
    if "Coat" in h.inputs: h.inputs["Coat"].default_value = coat
    if "Random Color" in h.inputs: h.inputs["Random Color"].default_value = 0.08
    if "Random Roughness" in h.inputs: h.inputs["Random Roughness"].default_value = 0.1
    nt.links.new(h.outputs[0], out.inputs[0]); return m


x, y, z = co[:, 0], co[:, 1], co[:, 2]; ax = np.abs(x)
def g(cx, cz, sx, sz): return np.exp(-0.5 * (((ax - cx) / sx) ** 2 + ((z - cz) / sz) ** 2))
mat_s = hair_mat("Kil_Sac", 0.96, 0.20, 0.28, 0.0)
mat_k = hair_mat("Kil_Kas", 0.90, 0.25, 0.32)
mat_b = hair_mat("Kil_Sakal", 0.99, 0.15, 0.40)

# ---------- saç: scalp grubu, alın çizgisi yumuşak ----------
sig = lambda v, w: 1.0 / (1.0 + np.exp(-v / w))
z_front = 1.790 + 0.008 * (ax / 0.05) ** 2                       # alın saç çizgisi (şakakta hafif geri)
t = np.clip((y + 0.045) / 0.035, 0, 1)                            # önden yana geçiş
zline = (1 - t) * z_front + t * 1.738                             # favori / şakak
zline = np.where(y > 0.012, 1.700 + 0.02 * np.clip((ax - 0.04) / 0.03, 0, 1), zline)   # ense
mask_s = sig(z - zline, 0.0022)
ear = (ax > 0.064) & (y > -0.006) & (y < 0.046) & (z < 1.757)
mask_s *= ~ear
mask_s *= sig(y + 0.098, 0.002)                                   # yüzün önüne taşmasın
P, N = sample(mask_s, 160000)
comb = np.zeros_like(P); comb[:, 1] = 0.6; comb[:, 2] = -0.5; comb[:, 0] = np.sign(P[:, 0]) * 0.35
comb[:, 1] = 0.85; comb[:, 2] = -0.25                    # hepsi geriye taranmış (kısa asker tıraşı), ayrım çizgisi yok
L = 0.0085 * (0.75 + 0.5 * rng.random(len(P)))
pts = grow(P, N, comb, L, 0.45, 4, curl=0.0, jitter=0.45)
make("Sac", pts, 0.000036, 0.000014, mat_s)

# ---------- kaşlar ----------
EZ = 1.731
bx = np.clip((ax - 0.010) / 0.042, 0, 1)                 # 0 = iç uç, 1 = dış uç
bz = 1.750 + 0.008 * np.sin(bx * math.pi * 0.85) - 0.003 * bx
mask_b = np.exp(-0.5 * ((z - bz) / (0.0034 - 0.0016 * bx)) ** 2) * (ax > 0.009) * (ax < 0.054) * (y < -0.04)
mask_b *= np.clip(1.2 - bx * 0.6, 0, 1)
P, N = sample(mask_b, 4200)
pbx = np.clip((np.abs(P[:, 0]) - 0.010) / 0.042, 0, 1)
comb = np.stack([np.sign(P[:, 0]) * (0.2 + 0.9 * pbx), np.zeros(len(P)), 0.9 * (1 - pbx) ** 2 - 0.15 * pbx], 1)
L = (0.0065 + 0.003 * rng.random(len(P))) * (1.0 - 0.3 * pbx)
make("Kas", grow(P, N, comb, L, 0.18, 4, curl=-0.15, jitter=0.25), 0.00005, 0.00002, mat_k)

# ---------- kirpikler: göz açıklığı önden ızgara ışınlarıyla ölçülür ----------
# Her x sütununda göz küresinin cilde göre önde (görünür) olduğu z aralığı → üst/alt kapak kenarı.
from mathutils import Vector
from mathutils.bvhtree import BVHTree
bvh = BVHTree.FromObject(head, bpy.context.evaluated_depsgraph_get())
lash_pts = []
for s_ in (1, -1):
    eye = bpy.data.objects.get("Goz_" + ("L" if s_ > 0 else "R")); c = np.array(eye.location); R = 0.0125
    edges = []
    for xo in np.arange(-0.0165, 0.0166, 0.0004):
        vis = []
        for zo in np.arange(-0.010, 0.0101, 0.00015):
            x_, z_ = c[0] + xo, c[2] + zo
            if xo * xo + zo * zo >= R * R: continue
            ye = c[1] - math.sqrt(R * R - xo * xo - zo * zo)
            h = bvh.ray_cast(Vector((x_, -0.5, z_)), Vector((0, 1, 0)))
            if h[0] is None or h[0].y > ye: vis.append(zo)
        if vis: edges.append((xo, max(vis), min(vis)))
    if not edges: continue
    xs_ = np.array([e[0] for e in edges]); w = xs_.max() - xs_.min()
    print("göz", s_, "açıklık genişliği mm", round(w * 1000, 1), "yüksekliği mm", round(max(e[1] - e[2] for e in edges) * 1000, 1))
    for (xo, zt, zb) in edges:
        u = (xo - xs_.min()) / max(w, 1e-6)                          # 0..1 iç→dış (ya da dış→iç)
        mid = math.sin(u * math.pi)
        for upper, zo, length, n_ in ((True, zt, 0.0082, 2), (False, zb, 0.0034, 1)):
            for k_ in range(n_):
                xj = xo + rng.uniform(-0.0002, 0.0002)
                zr = c[2] + zo + (0.00035 if upper else -0.00030)
                h = bvh.ray_cast(Vector((c[0] + xj, -0.5, zr)), Vector((0, 1, 0)))
                if h[0] is None: continue
                root = np.array(h[0]) + np.array([0, -0.0002, 0])
                up = np.array([0, 0, 1.0 if upper else -1.0]); side = np.array([np.sign(xo) * 0.15, 0, 0])
                Lr = length * (0.35 + 0.65 * mid) * (0.85 + 0.3 * rng.random())
                d = unit(np.array([0, -1.0, 0]) * 0.9 + up * (0.12 if upper else 0.25) + side)
                seg = []; p = root.copy()
                for _ in range(6):
                    seg.append(p.copy()); d = unit(d + up * (0.17 if upper else 0.05)); p = p + d * (Lr / 5)
                lash_pts.append(seg)
make("Kirpik", np.array(lash_pts), 0.000050, 0.000010, hair_mat("Kil_Kirpik", 0.99, 0.10, 0.35))

# ---------- sakal (3 günlük) ----------
mavi = attr("mavi")
P, N = sample(np.clip(mavi * 1.2, 0, 1), 26000)
comb = np.zeros_like(P); comb[:, 2] = -1.0; comb[:, 0] = np.sign(P[:, 0]) * 0.15
L = 0.0012 + 0.0008 * rng.random(len(P))
make("Sakal", grow(P, N, comb, L, 0.55, 2, jitter=0.5), 0.000038, 0.000022, mat_b)

# göz akı: kırık beyaz (fazla beyazdı)
m = bpy.data.materials.get("Goz_Kure")
if m:
    for n_ in m.node_tree.nodes:
        if n_.type == "MIX":
            for sck in n_.inputs:
                if sck.name == "A" and sck.enabled and sck.type == "RGBA":
                    v = tuple(sck.default_value)
                    if v[0] > 0.7 and v[1] > 0.65: sck.default_value = (0.58, 0.51, 0.45, 1)
bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath)
print("KAYDEDILDI")
