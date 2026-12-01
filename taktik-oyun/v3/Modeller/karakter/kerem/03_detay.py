"""Aşama 3 · İnce detay (videodaki "milyonlarca poligon + gözenek/kırışık damgası").
Kerem_Yuksek bir kat daha bölünür (≈ 3,4 milyon köşe). Dudak hacmi, kırışıklar (alın, kaş arası, kaz ayağı, göz altı,
dudak çizgileri, boyun halkaları) geometriye oyulur. Gözenek yoğunluğu 'gozenek' köşe niteliğine yazılır; gözenekler
shader'da nesne uzayında Voronoi ile çıkarılır (çözünürlükten bağımsız). Kil önizleme malzemesi: Kil_Detay.
blender -b kerem.blend -P 03_detay.py"""
import bpy, sys, os, math
import numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "araclar"))
from heykel import Heykel

hi = bpy.data.objects["Kerem_Yuksek"]; me = hi.data
if len(me.vertices) < 2_000_000:
    sd = hi.modifiers.new("SubD", "SUBSURF"); sd.levels = sd.render_levels = 1; sd.quality = 3
    with bpy.context.temp_override(object=hi, active_object=hi, selected_objects=[hi], selected_editable_objects=[hi]):
        bpy.ops.object.modifier_apply(modifier=sd.name)
print("köşe", len(me.vertices))
H = Heykel(me, hi); F = H.F
co = H.co

# --- dudak hacmi (2. aşamanın eksiği) ---
H.stroke([F(0.0, 1.6655), F(0.009, 1.6650), F(0.017, 1.6630)], 0.0007, 0.0028, taper=False)
H.stroke([F(0.0, 1.6565), F(0.009, 1.6570), F(0.016, 1.6590)], 0.0009, 0.0032)
r1 = H.apply(); print("dudak", r1)

# --- kırışıklar ---
for i, z0 in enumerate([1.771, 1.781, 1.792, 1.803]):          # alın çizgileri: yanlara doğru hafif yukarı kıvrık, kesik kesik
    pts = [F(x, z0 + 0.004 * (x / 0.038) ** 2 + 0.0008 * math.sin(x * 160 + i)) for x in np.arange(0.0, 0.0381, 0.003)]
    H.stroke(pts, -0.00042 * (1.0 if i in (1, 2) else 0.7), 0.00060, asym=0.8, profile="crease", wobble=0.65, seed=i, normal_gate=None)
H.stroke([F(0.0050, 1.7440), F(0.0058, 1.7500), F(0.0070, 1.7575)], -0.00045, 0.00045, profile="crease", taper=True, normal_gate=None, asym=0.7)
for k, ang in enumerate([-38, -14, 10, 32]):                     # kaz ayağı: dış göz köşesinden yelpaze
    a = math.radians(ang); L = 0.012 + 0.002 * (k % 2); x0, z0 = 0.047, 1.7315
    pts = [F(x0 + 0.002 * math.cos(a) + t * math.cos(a), z0 + 0.002 * math.sin(a) + t * math.sin(a)) for t in np.linspace(0, L, 8)]
    H.stroke(pts, -0.00026, 0.00038, profile="crease", taper=True, wobble=0.3, seed=10 + k, normal_gate=None, asym=0.85)
H.stroke([F(0.020, 1.7205), F(0.030, 1.7175), F(0.041, 1.7180)], -0.00016, 0.00030, profile="crease", taper=True, normal_gate=None)
H.stroke([F(0.022, 1.7170), F(0.031, 1.7140), F(0.040, 1.7148)], -0.00010, 0.00030, profile="crease", taper=True, normal_gate=None)
rng = np.random.default_rng(7)
for x in np.arange(-0.0185, 0.0186, 0.0015):                    # dudak dikey çizgileri
    j = rng.normal(0, 0.0003)
    zt = 1.6668 - 0.0030 * (abs(x) / 0.022) ** 2; zb = 1.6545 + 0.0030 * (abs(x) / 0.022) ** 2
    H.stroke([F(x, 1.6622), F(x + j, zt)], -0.00016, 0.00024, mirror=False, profile="crease", taper=True, normal_gate=None)
    H.stroke([F(x, 1.6598), F(x - j, zb)], -0.00014, 0.00024, mirror=False, profile="crease", taper=True, normal_gate=None)
for i, z0 in enumerate([1.586, 1.604]):                          # boyun halkaları
    H.stroke([F(x, z0 - 0.006 * (x / 0.045) ** 2) for x in np.arange(0, 0.046, 0.004)], -0.00030, 0.0008, wobble=0.5, seed=20 + i, normal_gate=None, asym=0.9)
nl = [F(0.021, 1.685), F(0.025, 1.675), F(0.029, 1.664), F(0.032, 1.652)]
H.stroke(nl, -0.00040, 0.00060, profile="crease", taper=True, normal_gate=None)
r2 = H.apply(); print("kırışık mm", round(r2[0] * 1000, 3), round(r2[1] * 1000, 3))

# --- gözenek yoğunluğu (köşe niteliği) ---
def g(cx, cz, sx, sz, side_mirror=True):
    x = np.abs(co[:, 0]) if side_mirror else co[:, 0]
    return np.exp(-0.5 * (((x - cx) / sx) ** 2 + ((co[:, 2] - cz) / sz) ** 2))
front = np.clip(-H.nor[:, 1] * 1.5, 0, 1)
dens = 0.45 * np.ones(len(co))
dens = np.maximum(dens, 1.0 * g(0.0, 1.695, 0.016, 0.018))                  # burun
dens = np.maximum(dens, 0.85 * g(0.032, 1.690, 0.016, 0.020))              # yanak (burun yanı)
dens = np.maximum(dens, 0.65 * g(0.0, 1.785, 0.045, 0.025) * front)        # alın
dens = np.minimum(dens, 1 - 0.85 * g(0.0297, 1.731, 0.013, 0.008))         # göz kapağı ince
dens = np.minimum(dens, 1 - 1.0 * g(0.0, 1.661, 0.022, 0.0065))            # dudak gözeneksiz
dens = np.where(co[:, 2] < 1.62, 0.30, dens)                               # boyun
att = me.attributes.get("gozenek") or me.attributes.new("gozenek", "FLOAT", "POINT")
att.data.foreach_set("value", dens.astype(np.float32))

# --- kil önizleme malzemesi: gözenekler shader'da ---
def kil_detay():
    m = bpy.data.materials.get("Kil_Detay") or bpy.data.materials.new("Kil_Detay")
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); bs = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bs.inputs["Base Color"].default_value = (0.36, 0.34, 0.32, 1); bs.inputs["Roughness"].default_value = 0.55
    tc = nt.nodes.new("ShaderNodeTexCoord")
    vo = nt.nodes.new("ShaderNodeTexVoronoi"); vo.feature = "F1"; vo.inputs["Scale"].default_value = 1250.0; vo.inputs["Randomness"].default_value = 0.9
    nt.links.new(tc.outputs["Object"], vo.inputs["Vector"])
    pit = nt.nodes.new("ShaderNodeMapRange"); pit.inputs["From Min"].default_value = 0.0; pit.inputs["From Max"].default_value = 0.28
    pit.inputs["To Min"].default_value = -1.0; pit.inputs["To Max"].default_value = 0.0; pit.interpolation_type = "SMOOTHSTEP"
    nt.links.new(vo.outputs["Distance"], pit.inputs["Value"])
    nz = nt.nodes.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 4000.0; nz.inputs["Detail"].default_value = 2.0
    nt.links.new(tc.outputs["Object"], nz.inputs["Vector"])
    at = nt.nodes.new("ShaderNodeAttribute"); at.attribute_name = "gozenek"
    mul = nt.nodes.new("ShaderNodeMath"); mul.operation = "MULTIPLY"
    nt.links.new(pit.outputs["Result"], mul.inputs[0]); nt.links.new(at.outputs["Fac"], mul.inputs[1])
    add = nt.nodes.new("ShaderNodeMath"); add.operation = "MULTIPLY_ADD"; add.inputs[1].default_value = 0.25
    nt.links.new(nz.outputs["Fac"], add.inputs[0]); nt.links.new(mul.outputs[0], add.inputs[2])
    bump = nt.nodes.new("ShaderNodeBump"); bump.inputs["Strength"].default_value = 1.0; bump.inputs["Distance"].default_value = 0.00025
    nt.links.new(add.outputs[0], bump.inputs["Height"]); nt.links.new(bump.outputs["Normal"], bs.inputs["Normal"])
    nt.links.new(bs.outputs[0], out.inputs[0])
    return m
me.materials.clear(); me.materials.append(kil_detay())
bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath)
print("KAYDEDILDI", len(me.vertices))
