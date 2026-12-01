"""Aşama 3 · İnce detay (videodaki 2:45–3:30: milyonlarca poligon, kapak kalınlığı, dudak, burun kanadı, kırışık, cilt damgası).
1) Kafa (z > 1,50) gövdeden ayrılır ve iki kat daha bölünür (kafada ≈ 0,2 mm köşe aralığı); gövde 3. seviyede kalır.
   Ek yeri 1,50 m'de, yakanın altında.
2) Göz açıklığı ışınla ölçülür (cilt, göz küresinin önüne geçtiği ilk yarıçap). Kapak kenarı rulosu, üst kapak kıvrımı,
   alt kapak çizgisi bu kontura göre oyulur.
3) Dudak hacmi ve yuvarlaklığı, burun kanadı oluğu, burun deliği derinliği, kukla çizgisi, kırışıklar.
4) 'gozenek' ve 'dudak' köşe nitelikleri. Cilt mikro dokusu shader'da (araclar/cilt.py).
blender -b kerem.blend -P 03_detay.py"""
import bpy, bmesh, sys, os, math
import numpy as np
from mathutils import Vector
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "araclar"))
import importlib, heykel, cilt
importlib.reload(heykel); importlib.reload(cilt)
from heykel import Heykel

body = bpy.data.objects["Kerem_Yuksek"]
ZCUT = 1.50
if "Kerem_Bas" not in bpy.data.objects:
    me_b = body.data
    head_me = me_b.copy(); head_me.name = "Kerem_Bas"
    head = bpy.data.objects.new("Kerem_Bas", head_me); bpy.context.scene.collection.objects.link(head)
    def cut(me, keep_head):
        bm = bmesh.new(); bm.from_mesh(me)
        dead = [f for f in bm.faces if (min(v.co.z for v in f.verts) > ZCUT) != keep_head]
        bmesh.ops.delete(bm, geom=dead, context="FACES"); bm.to_mesh(me); bm.free()
    cut(head_me, True); cut(me_b, False)
    sd = head.modifiers.new("SubD", "SUBSURF"); sd.levels = sd.render_levels = 2; sd.quality = 3; sd.boundary_smooth = "PRESERVE_CORNERS"
    with bpy.context.temp_override(object=head, active_object=head, selected_objects=[head], selected_editable_objects=[head]):
        bpy.ops.object.modifier_apply(modifier=sd.name)
head = bpy.data.objects["Kerem_Bas"]; me = head.data
print("kafa köşe", len(me.vertices), "gövde köşe", len(body.data.vertices))
H = Heykel(me, head); F = H.F; co = H.co

# ---------- göz açıklığı konturu ----------
eyes = {s: bpy.data.objects["Goz_" + s] for s in "LR"}
R = 0.0125
def contour(ec):
    pts = []
    for th in np.linspace(0, 2 * math.pi, 48, endpoint=False):
        edge = None
        for r in np.arange(0.004, 0.024, 0.0003):
            x, z = ec.x + r * math.cos(th), ec.z + r * math.sin(th)
            h = H.bvh.ray_cast(Vector((x, -0.5, z)), Vector((0, 1, 0)))
            dx, dz = x - ec.x, z - ec.z
            ye = ec.y - math.sqrt(max(R * R - dx * dx - dz * dz, 0)) if dx * dx + dz * dz < R * R else 1.0
            if h[0] is not None and h[0].y < ye - 0.0002: edge = np.array(h[0]); break
        pts.append((th, edge))
    return pts
ecL = eyes["L"].location
C = contour(ecL)
up = [p for th, p in C if p is not None and math.sin(th) > 0.15]
lo = [p for th, p in C if p is not None and math.sin(th) < -0.15]
up.sort(key=lambda p: p[0]); lo.sort(key=lambda p: p[0])
opn = [p for _, p in C if p is not None]
print("göz açıklığı: genişlik mm", round((max(p[0] for p in opn) - min(p[0] for p in opn)) * 1000, 1),
      "yükseklik mm", round((max(p[2] for p in opn) - min(p[2] for p in opn)) * 1000, 1))
def offset(pts, dz, dx_scale=1.0):
    out = []
    for p in pts:
        q = p.copy(); q[2] += dz; q[0] = ecL.x + (q[0] - ecL.x) * dx_scale
        s = H.snap(q[0], q[2]); out.append(s)
    return out
# kapak kenarı rulosu (kenarın hemen dışında kabarık bant), üst kapak kıvrımı (oluk) ve üstündeki deri katlantısı,
# alt kapak kenar rulosu + alt kapak çizgisi
H.stroke(offset(up, +0.0016), 0.00075, 0.0011, taper=True, normal_gate=None)
H.stroke(offset(lo, -0.0013), 0.00055, 0.0010, taper=True, normal_gate=None)
H.stroke(offset(up, +0.0060, 1.08), -0.00060, 0.00070, taper=True, normal_gate=None, profile="crease")
H.stroke(offset(up, +0.0080, 1.10), 0.00025, 0.0018, taper=True, normal_gate=None)
H.stroke(offset(lo, -0.0045, 1.05), -0.00035, 0.0007, taper=True, normal_gate=None, profile="crease")
# iç köşe: gözyaşı kesesi (caruncula) çukuru
inner = min(opn, key=lambda p: abs(p[0]))
H.stroke([H.snap(inner[0] - 0.0012, inner[2])], -0.0006, 0.0012, normal_gate=None)
r0 = H.apply(); print("kapak mm", [round(x * 1000, 2) for x in r0])

# ---------- dudak, burun, ağız köşesi ----------
H.stroke([F(0.0, 1.6662), F(0.008, 1.6657), F(0.016, 1.6640), F(0.021, 1.6620)], 0.0009, 0.0025)          # üst dudak dolgunluğu
H.stroke([F(0.0, 1.6668)], 0.0005, 0.0018, mirror=False)                                                      # üst dudak tüberkülü
H.stroke([F(0.0, 1.6560), F(0.007, 1.6562), F(0.014, 1.6575), F(0.019, 1.6595)], 0.0012, 0.0030)          # alt dudak yastıkları
H.stroke([F(0.0, 1.6500), F(0.010, 1.6515), F(0.018, 1.6555)], -0.0004, 0.0008, profile="crease", taper=True)  # alt dudak sınırı altı
H.stroke([F(0.0215, 1.6610), F(0.0245, 1.6560), F(0.0265, 1.6470), F(0.0275, 1.6380)], -0.00055, 0.0009, profile="crease", taper=True)  # kukla çizgisi
H.stroke([F(0.0225, 1.6615)], -0.0008, 0.0015)                                                                # ağız köşesi çukuru
H.stroke([F(0.0115, 1.6945), F(0.0165, 1.6925), F(0.0195, 1.6880), F(0.0198, 1.6830), F(0.0170, 1.6795)], -0.0009, 0.0007, profile="crease", taper=True)  # burun kanadı oluğu
H.stroke([F(0.0060, 1.6820)], -0.0010, 0.0016)                                                                # burun deliği derinliği
H.stroke([F(0.0, 1.6900)], 0.0006, 0.0025, mirror=False)                                                      # burun ucu
r1 = H.apply(); print("dudak/burun mm", [round(x * 1000, 2) for x in r1])

# ---------- kırışıklar (artık 0,2 mm çözünürlükte görünür) ----------
for i, z0 in enumerate([1.771, 1.781, 1.792, 1.803]):
    pts = [F(x, z0 + 0.004 * (x / 0.038) ** 2 + 0.0008 * math.sin(x * 160 + i)) for x in np.arange(0.0, 0.0381, 0.002)]
    H.stroke(pts, -0.00038 * (1.0 if i in (1, 2) else 0.7), 0.00045, asym=0.8, profile="crease", wobble=0.65, seed=i, normal_gate=None)
H.stroke([F(0.0050, 1.7440), F(0.0058, 1.7500), F(0.0070, 1.7575)], -0.00040, 0.00035, profile="crease", taper=True, normal_gate=None, asym=0.7)
for k, ang in enumerate([-40, -22, -5, 12, 30]):
    a = math.radians(ang); L = 0.010 + 0.003 * (k % 2); x0, z0 = 0.046, 1.7318
    pts = [F(x0 + 0.002 * math.cos(a) + t * math.cos(a), z0 + 0.002 * math.sin(a) + t * math.sin(a)) for t in np.linspace(0, L, 10)]
    H.stroke(pts, -0.00022, 0.00028, profile="crease", taper=True, wobble=0.35, seed=10 + k, normal_gate=None, asym=0.85)
for j, dz in enumerate([0.0, -0.0028, -0.0052]):                   # göz altı ince çizgileri
    H.stroke([F(0.019, 1.7200 + dz), F(0.030, 1.7168 + dz), F(0.042, 1.7175 + dz)], -0.00014 * (1 - 0.25 * j), 0.00025, profile="crease", taper=True, normal_gate=None, wobble=0.4, seed=30 + j)
rng = np.random.default_rng(7)
for x in np.arange(-0.0195, 0.0196, 0.0011):                      # dudak dikey çizgileri (geometri; shader ince olanları ekler)
    j = rng.normal(0, 0.0003); d = 1 - 0.6 * (abs(x) / 0.02) ** 2
    zt = 1.6672 - 0.0030 * (abs(x) / 0.022) ** 2; zb = 1.6535 + 0.0035 * (abs(x) / 0.022) ** 2
    H.stroke([F(x, 1.6625), F(x + j, zt)], -0.00012 * d, 0.00018, mirror=False, profile="crease", taper=True, normal_gate=None)
    H.stroke([F(x, 1.6597), F(x - j, zb)], -0.00011 * d, 0.00018, mirror=False, profile="crease", taper=True, normal_gate=None)
for i, z0 in enumerate([1.586, 1.604, 1.570]):
    H.stroke([F(x, z0 - 0.006 * (x / 0.045) ** 2) for x in np.arange(0, 0.046, 0.003)], -0.00028, 0.0006, wobble=0.5, seed=20 + i, normal_gate=None, asym=0.9, profile="crease")
nl = [F(0.021, 1.685), F(0.025, 1.675), F(0.029, 1.664), F(0.032, 1.652)]
H.stroke(nl, -0.00045, 0.00055, profile="crease", taper=True, normal_gate=None)
r2 = H.apply(); print("kırışık mm", [round(x * 1000, 3) for x in r2])

# ---------- nitelikler ----------
co = H.co
def g(cx, cz, sx, sz):
    return np.exp(-0.5 * (((np.abs(co[:, 0]) - cx) / sx) ** 2 + ((co[:, 2] - cz) / sz) ** 2))
front = np.clip(-H.nor[:, 1] * 1.5, 0, 1)
dens = 0.45 * np.ones(len(co))
dens = np.maximum(dens, 1.0 * g(0.0, 1.695, 0.016, 0.018))
dens = np.maximum(dens, 0.85 * g(0.032, 1.690, 0.016, 0.020))
dens = np.maximum(dens, 0.65 * g(0.0, 1.785, 0.045, 0.025) * front)
dens = np.minimum(dens, 1 - 0.85 * g(0.0297, 1.731, 0.013, 0.008))
lipw = np.zeros(len(co))
gi = head.vertex_groups.get("lips")
if gi is not None:
    w = np.zeros(len(co))
    for v in me.vertices:
        for gg in v.groups:
            if gg.group == gi.index: w[v.index] = gg.weight
    lipw = np.clip((w - 0.2) / 0.6, 0, 1)
dens = dens * (1 - lipw)
dens = np.where(co[:, 2] < 1.62, 0.30, dens)
for name, val in (("gozenek", dens), ("dudak", lipw)):
    for o in (head, body):
        m_ = o.data
        a = m_.attributes.get(name) or m_.attributes.new(name, "FLOAT", "POINT")
        if o is head: a.data.foreach_set("value", val.astype(np.float32))
        else: a.data.foreach_set("value", np.full(len(m_.vertices), 0.3 if name == "gozenek" else 0.0, np.float32))
print("dudak köşe", int((lipw > 0.5).sum()))

# ---------- kil önizleme: sıcak kil + cilt mikro kabartması ----------
m = bpy.data.materials.get("Kil_Detay") or bpy.data.materials.new("Kil_Detay")
nt = m.node_tree; nt.nodes.clear(); L = nt.links.new
out = nt.nodes.new("ShaderNodeOutputMaterial"); bs = nt.nodes.new("ShaderNodeBsdfPrincipled")
bs.inputs["Base Color"].default_value = (0.42, 0.33, 0.26, 1); bs.inputs["Roughness"].default_value = 0.5
bs.inputs["Subsurface Weight"].default_value = 0.15; bs.inputs["Subsurface Radius"].default_value = (0.004, 0.002, 0.001)
b = cilt.bump(nt, L, 0.9, 0.00016); L(b.outputs["Normal"], bs.inputs["Normal"]); L(bs.outputs[0], out.inputs[0])
for o in (head, body):
    o.data.materials.clear(); o.data.materials.append(m)
    for p in o.data.polygons: p.use_smooth = True
bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath)
print("KAYDEDILDI")
