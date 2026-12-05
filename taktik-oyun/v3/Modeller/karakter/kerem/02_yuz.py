"""Aşama 2 · Yüz formları (videodaki "organları tek tek işle" adımı).
kerem.blend → Kerem_Govde'den yüksek çözünürlüklü kopya (Kerem_Yuksek): şekil anahtarları uygulanır, yardımcılar silinir,
Subdivision 3 (≈ 830 bin köşe), sonra anatomik noktalardan konumlanmış heykel dokunuşları (normal yönünde itme,
çizgiye uzaklıkla Gauss düşüşü). Gözler ayrı nesne: sklera + iris + kornea.
blender -b kerem.blend -P 02_yuz.py -- --levels 3"""
import bpy, bmesh, sys, argparse, math
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

a = argparse.ArgumentParser(); a.add_argument("--levels", type=int, default=3); a.add_argument("--save", default=None)
args = a.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])

low = bpy.data.objects["Kerem_Govde"]
for n in ("Kerem_Yuksek", "Goz_L", "Goz_R", "Kornea_L", "Kornea_R"):
    if n in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects[n])

# ---------- şekil anahtarı karışımı + grup üyeliği (düşük ağ üzerinde) ----------
kb = low.data.shape_keys.key_blocks
nv = len(low.data.vertices)
base = np.empty(nv * 3); kb[0].data.foreach_get("co", base); base = base.reshape(-1, 3)
mix = base.copy()
for b in kb[1:]:
    t = np.empty(nv * 3); b.data.foreach_get("co", t); mix += (t.reshape(-1, 3) - base) * b.value
def members(name):
    gi = low.vertex_groups[name].index
    return np.array([v.index for v in low.data.vertices if any(g.group == gi and g.weight > 0.5 for g in v.groups)])
def centre(name): return mix[members(name)].mean(0)
EYE = {s: centre("helper-%s-eye" % s) for s in "lr"}
eye_r = float(np.mean([np.linalg.norm(mix[members("helper-l-eye")] - EYE["l"], axis=1).mean()]))
MOUTH = centre("joint-mouth")
print("göz", EYE["l"].round(4), "yarıçap", round(eye_r, 4), "ağız", MOUTH.round(4))

# ---------- yüksek ağ: yardımcıları at, karışımı uygula, böl ----------
me = low.data.copy(); me.name = "Kerem_Yuksek"
hi = bpy.data.objects.new("Kerem_Yuksek", me); bpy.context.scene.collection.objects.link(hi)
hi.shape_key_clear() if hasattr(hi, "shape_key_clear") else None
if me.shape_keys:
    with bpy.context.temp_override(object=hi, active_object=hi, selected_objects=[hi]):
        bpy.ops.object.shape_key_remove(all=True, apply_mix=False)
me.vertices.foreach_set("co", mix.ravel()); me.update()
body_idx = set(members("body").tolist())
bm = bmesh.new(); bm.from_mesh(me)
bm.verts.ensure_lookup_table()
bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.index not in body_idx], context="VERTS")
bm.to_mesh(me); bm.free()
for p in me.polygons: p.use_smooth = True
sd = hi.modifiers.new("SubD", "SUBSURF"); sd.levels = sd.render_levels = args.levels; sd.quality = 3
with bpy.context.temp_override(object=hi, active_object=hi, selected_objects=[hi], selected_editable_objects=[hi]):
    bpy.ops.object.modifier_apply(modifier=sd.name)
n = len(me.vertices); print("yüksek köşe", n)
co = np.empty(n * 3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
nor = np.empty(n * 3); me.vertex_normals.foreach_get("vector", nor) if hasattr(me, "vertex_normals") else None
nor = nor.reshape(-1, 3)

bvh = BVHTree.FromPolygons([tuple(v.co) for v in me.vertices], [tuple(p.vertices) for p in me.polygons])
def snap(x, z, side="front", y=None):
    """Yüzeye oturt: önden (-y'den +y'ye) ya da yandan (x işaretine göre dışarıdan içe) ışın."""
    if side == "front": o, d = Vector((x, -0.5, z)), Vector((0, 1, 0))
    else: s = 1 if x >= 0 else -1; o, d = Vector((s * 0.5, y, z)), Vector((-s, 0, 0))
    hit = bvh.ray_cast(o, d)
    return np.array(hit[0]) if hit[0] is not None else None

disp = np.zeros(n)
def stroke(pts, amount, sigma, mirror=True, asym=0.88, along=None):
    """pts: yüzey noktaları listesi (sağ/sol x>0 tarafı). Çizgiye 3B uzaklık → Gauss. along: uç noktalarda incelme."""
    for side in ([1, -1] if mirror else [1]):
        P = [p * np.array([side, 1, 1]) for p in pts if p is not None]
        if len(P) < 1: continue
        P = np.array(P); amt = amount * (1.0 if side > 0 else asym)
        lo = P.min(0) - 4 * sigma; hi_ = P.max(0) + 4 * sigma
        m = np.all((co > lo) & (co < hi_), axis=1); idx = np.nonzero(m)[0]
        if len(idx) == 0: continue
        Q = co[idx]; best = np.full(len(idx), 1e9); tpar = np.zeros(len(idx))
        if len(P) == 1: best = np.linalg.norm(Q - P[0], axis=1)
        L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]) if len(P) > 1 else [0]
        for k in range(len(P) - 1):
            A, B = P[k], P[k + 1]; AB = B - A; l2 = max(AB @ AB, 1e-12)
            t = np.clip(((Q - A) @ AB) / l2, 0, 1); d = np.linalg.norm(Q - (A + t[:, None] * AB), axis=1)
            better = d < best; best[better] = d[better]; tpar[better] = (L[k] + t[better] * math.sqrt(l2)) / max(L[-1], 1e-9)
        w = np.exp(-0.5 * (best / sigma) ** 2)
        # en yakın çizgi noktasının yüzey normali ile benzerlik (burun yanından yanağa taşmayı keser)
        _, _, nn_idx = None, None, None
        Pn = np.array([nor[np.argmin(np.linalg.norm(co[::50] - p_, axis=1)) * 50] for p_ in P])
        near = np.argmin(np.linalg.norm(Q[:, None, :] - P[None, :, :], axis=2), axis=1)
        dot = np.einsum("ij,ij->i", nor[idx], Pn[near])
        w *= np.clip((dot - 0.55) / 0.35, 0, 1)
        if along == "taper": w *= np.sin(np.clip(tpar, 0, 1) * math.pi) ** 0.6
        disp[idx] += amt * w

# Ölçülen yer işaretleri (önden derinlik haritası, cikti/derinlik.png): göz merkezi x 0,0297 z 1,731 (açıklık x 0,017–0,043),
# burun ucu z 1,689, burun kanadı ±0,017, burun altı z 1,680, ağız çizgisi z 1,661 (köşeler ±0,022), kaş z 1,755
EZ, MZ, NB = 1.731, 1.661, 1.680
F = lambda x, z: snap(x, z)
S = lambda x, z, y: snap(x, z, "side", y)
# alın
stroke([F(0.026, 1.790)], 0.0012, 0.016)
stroke([F(0.010, 1.752), F(0.022, 1.756), F(0.036, 1.754), F(0.048, 1.747)], 0.0020, 0.0055, along="taper")
stroke([F(0.0, 1.750)], -0.0008, 0.005, mirror=False)
stroke([F(0.004, 1.748), F(0.005, 1.758)], -0.0004, 0.0014)
# göz
stroke([F(0.018, 1.739), F(0.030, 1.742), F(0.043, 1.738)], -0.0007, 0.0016, along="taper")
stroke([F(0.019, 1.722), F(0.030, 1.716), F(0.045, 1.716)], -0.0010, 0.0030, along="taper")
stroke([F(0.024, 1.722), F(0.038, 1.720)], 0.0005, 0.0030, along="taper")
# elmacık, altı çöküntü, şakak
stroke([F(0.045, 1.708), F(0.057, 1.712)], 0.0016, 0.0085)
stroke([F(0.045, 1.676), F(0.054, 1.668)], -0.0018, 0.010)
stroke([S(0.07, 1.750, -0.06)], -0.0015, 0.012)
# burun-dudak kıvrımı: burun kanadının dışından ağız köşesinin dışına
nl = [F(0.021, 1.685), F(0.025, 1.675), F(0.029, 1.664), F(0.032, 1.652)]
stroke(nl, -0.0012, 0.0020, along="taper")
stroke([p + np.array([0.007, 0, 0.001]) if p is not None else None for p in nl], 0.0010, 0.0055, along="taper")
# ağız
stroke([F(0.0048, 1.679), F(0.0052, 1.6675)], 0.0006, 0.0013)
stroke([F(0.0, 1.679), F(0.0, 1.6675)], -0.0004, 0.0014, mirror=False)
stroke([F(0.0, 1.6665), F(0.006, 1.6675), F(0.014, 1.665), F(0.021, 1.6615)], 0.0005, 0.0009)
stroke([F(0.0, 1.6535), F(0.008, 1.654), F(0.017, 1.657)], 0.0004, 0.0010)
stroke([F(0.0, 1.643), F(0.010, 1.645)], -0.0014, 0.0032)
stroke([F(0.023, 1.660)], -0.0010, 0.0022)
# çene
stroke([F(0.009, 1.627)], 0.0010, 0.0065)
stroke([S(0.06, 1.630, -0.02), S(0.05, 1.610, -0.06)], 0.0012, 0.006)
# boyun
stroke([F(0.0, 1.565), F(0.0, 1.550)], 0.0035, 0.0070, mirror=False)
scm = [S(0.06, 1.655, 0.0), S(0.05, 1.610, -0.035), F(0.020, 1.540), F(0.012, 1.500)]
stroke(scm, 0.0025, 0.0075, along="taper")
stroke([F(0.0, 1.485)], -0.0030, 0.010, mirror=False)

disp = np.clip(disp, -0.004, 0.006)
co += nor * disp[:, None]
me.vertices.foreach_set("co", co.ravel()); me.update()
print("dokunuş aralığı mm", round(disp.min() * 1000, 2), round(disp.max() * 1000, 2))

# ---------- gözler ----------
def mat(name, rgb, rough, **kw):
    m = bpy.data.materials.new(name); b = next(x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*rgb, 1); b.inputs["Roughness"].default_value = rough
    for k, v in kw.items(): b.inputs[k].default_value = v
    return m
er = 0.0125
for s in "lr":
    c = EYE[s]
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=48, v_segments=32, radius=er)
    m_ = bpy.data.meshes.new("Goz_" + s.upper()); bm.to_mesh(m_); bm.free()
    for p in m_.polygons: p.use_smooth = True
    o = bpy.data.objects.new("Goz_" + s.upper(), m_); bpy.context.scene.collection.objects.link(o)
    c = c + np.array([0, -(eye_r - er) - 0.0004, 0]); o.location = c; o.rotation_euler = (math.radians(90), 0, 0)       # kutup öne (-y) bakar
    o.data.materials.append(mat("Goz_Kil", (0.80, 0.78, 0.75), 0.35))
    # kornea: öne şişkin küçük kapak
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=48, v_segments=24, radius=er * 0.62)
    m2 = bpy.data.meshes.new("Kornea_" + s.upper()); bm.to_mesh(m2); bm.free()
    for p in m2.polygons: p.use_smooth = True
    o2 = bpy.data.objects.new("Kornea_" + s.upper(), m2); bpy.context.scene.collection.objects.link(o2)
    o2.location = c + np.array([0, -er * 0.50, 0])
    o2.data.materials.append(mat("Kornea", (1, 1, 1), 0.0, **{"Transmission Weight": 1.0, "IOR": 1.376}))
print("göz yarıçapı", round(er, 4))
low.hide_render = True; low.hide_set(True)
bpy.ops.wm.save_as_mainfile(filepath=args.save or bpy.data.filepath)
print("KAYDEDILDI")
