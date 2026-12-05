"""Aşama 4 · Gözler (videodaki 5:30: iris ayrı, önünde saydam parlak kornea).
Anatomi (yetişkin): göz küresi çapı 24 mm, iris çapı 12 mm, göz bebeği 3,5 mm (loş ışık), kornea eğrilik yarıçapı 7,8 mm,
korneanın skleradan taşması ≈ 1,3 mm, kornea kırılma indisi 1,376.
Nesne uzayında +Z öne bakar (nesne X'te 90° döndürülür → dünya -Y). İris düzlemi hafif içbükey; kornea ayrı kabuk.
blender -b kerem.blend -P 04_goz.py -- --iris 0.20 0.11 0.05"""
import bpy, bmesh, sys, math, argparse
import numpy as np
from mathutils import Vector

a = argparse.ArgumentParser(); a.add_argument("--iris", type=float, nargs=3, default=(0.16, 0.085, 0.035))   # koyu ela
args = a.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
R, RI, RP, RC = 0.0125, 0.0060, 0.00175, 0.0078
ZI = math.sqrt(R * R - RI * RI)                 # iris kenarının z'si (≈ 10,97 mm)
ZC0 = ZI - math.sqrt(RC * RC - RI * RI)         # kornea küresinin merkezi

old = {}
for s in "LR":
    o = bpy.data.objects.get("Goz_" + s)
    if o: old[s] = o.location.copy(); bpy.data.objects.remove(o)
    k = bpy.data.objects.get("Kornea_" + s)
    if k: bpy.data.objects.remove(k)
for m in [m for m in bpy.data.materials if m.name.startswith(("Goz", "Kornea", "Sklera", "Iris"))]: bpy.data.materials.remove(m)


def N(nt, t, **kw):
    n = nt.nodes.new(t)
    for k, v in kw.items():
        if k in n.inputs: n.inputs[k].default_value = v
        else: setattr(n, k, v)
    return n


def I(n, name):   # Mix düğümünde aynı adlı birden çok soket var: etkin olanı seç
    return next(x for x in n.inputs if x.name == name and x.enabled)
def O(n, name):
    return next(x for x in n.outputs if x.name == name and x.enabled)


def eye_material():
    m = bpy.data.materials.new("Goz_Kure"); nt = m.node_tree; nt.nodes.clear(); L = nt.links.new
    out = N(nt, "ShaderNodeOutputMaterial"); bs = N(nt, "ShaderNodeBsdfPrincipled")
    bs.inputs["Roughness"].default_value = 0.25; bs.inputs["Subsurface Weight"].default_value = 0.35
    bs.inputs["Subsurface Radius"].default_value = (0.004, 0.0015, 0.001); bs.inputs["Subsurface Scale"].default_value = 1.0
    tc = N(nt, "ShaderNodeTexCoord")
    sep = N(nt, "ShaderNodeSeparateXYZ"); L(tc.outputs["Object"], sep.inputs[0])
    # yarıçap (öne dik düzlemde) ve açı
    r = N(nt, "ShaderNodeVectorMath", operation="LENGTH")
    cxy = N(nt, "ShaderNodeCombineXYZ"); L(sep.outputs["X"], cxy.inputs["X"]); L(sep.outputs["Y"], cxy.inputs["Y"]); L(cxy.outputs[0], r.inputs[0])
    ang = N(nt, "ShaderNodeMath", operation="ARCTAN2"); L(sep.outputs["Y"], ang.inputs[0]); L(sep.outputs["X"], ang.inputs[1])
    front = N(nt, "ShaderNodeMath", operation="GREATER_THAN"); front.inputs[1].default_value = 0.0; L(sep.outputs["Z"], front.inputs[0])
    # iris lifleri: (açı × 40, yarıçap × 900) uzayında gürültü → ışınsal çizgiler
    v = N(nt, "ShaderNodeCombineXYZ")
    # dikişsiz: açı yerine birim yön vektörü (cos, sin) × 4 ve yarıçap × 260
    nrm = N(nt, "ShaderNodeVectorMath", operation="NORMALIZE"); L(cxy.outputs[0], nrm.inputs[0])
    sc4 = N(nt, "ShaderNodeVectorMath", operation="SCALE"); sc4.inputs["Scale"].default_value = 4.0; L(nrm.outputs[0], sc4.inputs[0])
    r9 = N(nt, "ShaderNodeMath", operation="MULTIPLY"); r9.inputs[1].default_value = 260.0; L(r.outputs["Value"], r9.inputs[0])
    sx = N(nt, "ShaderNodeSeparateXYZ"); L(sc4.outputs[0], sx.inputs[0])
    L(sx.outputs["X"], v.inputs["X"]); L(sx.outputs["Y"], v.inputs["Y"]); L(r9.outputs[0], v.inputs["Z"])
    nz = N(nt, "ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 6.0; nz.inputs["Detail"].default_value = 8.0; nz.inputs["Roughness"].default_value = 0.65
    L(v.outputs[0], nz.inputs["Vector"])
    nz2 = N(nt, "ShaderNodeTexNoise"); nz2.inputs["Scale"].default_value = 2.5; nz2.inputs["Detail"].default_value = 3.0
    L(v.outputs[0], nz2.inputs["Vector"])
    # iris rengi: koyu ela, göz bebeği çevresinde sıcak/altın halka (collarette), dış kenarda koyu limbal halka
    ramp_f = N(nt, "ShaderNodeValToRGB"); L(nz.outputs["Fac"], ramp_f.inputs["Fac"])
    cr = ramp_f.color_ramp; cr.elements[0].position = 0.3; cr.elements[0].color = (args.iris[0] * 0.35, args.iris[1] * 0.35, args.iris[2] * 0.35, 1)
    cr.elements[1].position = 0.72; cr.elements[1].color = (args.iris[0] * 1.6, args.iris[1] * 1.5, args.iris[2] * 1.3, 1)
    rn = N(nt, "ShaderNodeMath", operation="DIVIDE"); rn.inputs[1].default_value = RI; L(r.outputs["Value"], rn.inputs[0])   # 0..1 iris yarıçapı
    ramp_r = N(nt, "ShaderNodeValToRGB"); L(rn.outputs[0], ramp_r.inputs["Fac"])   # yarıçapa göre ton
    rr = ramp_r.color_ramp; rr.interpolation = "EASE"
    p_ = RP / RI
    rr.elements[0].position = p_; rr.elements[0].color = (0.0, 0.0, 0.0, 1)
    rr.elements[1].position = 0.99; rr.elements[1].color = (0.03, 0.018, 0.012, 1)
    for pos, col in [(p_ * 1.12, (0.05, 0.03, 0.02, 1)), (p_ * 1.6, (1.0, 0.72, 0.38, 1)), (0.55, (0.70, 0.55, 0.40, 1)), (0.86, (0.50, 0.38, 0.28, 1)), (0.94, (0.05, 0.03, 0.02, 1)), (1.06, (0.85, 0.80, 0.74, 1))]:
        e = rr.elements.new(pos); e.color = col
    # sklera: kırık beyaz, kenara doğru kırmızı damar ve sarımsı ton
    vein = N(nt, "ShaderNodeTexNoise"); vein.inputs["Scale"].default_value = 900.0; vein.inputs["Detail"].default_value = 6.0; vein.inputs["Distortion"].default_value = 0.6
    vein.noise_type = "RIDGED_MULTIFRACTAL" if hasattr(vein, "noise_type") else None
    L(tc.outputs["Object"], vein.inputs["Vector"])
    vr = N(nt, "ShaderNodeValToRGB"); L(vein.outputs["Fac"], vr.inputs["Fac"])
    vr.color_ramp.elements[0].position = 0.75; vr.color_ramp.elements[0].color = (0, 0, 0, 1); vr.color_ramp.elements[1].position = 0.95; vr.color_ramp.elements[1].color = (1, 1, 1, 1)
    side = N(nt, "ShaderNodeMapRange"); side.inputs["From Min"].default_value = RI * 1.3; side.inputs["From Max"].default_value = R * 0.95
    L(r.outputs["Value"], side.inputs["Value"])
    vm = N(nt, "ShaderNodeMath", operation="MULTIPLY"); L(vr.outputs["Color"], vm.inputs[0]); L(side.outputs["Result"], vm.inputs[1])
    scl = N(nt, "ShaderNodeMix", data_type="RGBA"); I(scl, "A").default_value = (0.60, 0.53, 0.46, 1); I(scl, "B").default_value = (0.55, 0.12, 0.08, 1)
    L(vm.outputs[0], I(scl, "Factor"))
    # iris maskesi (yarıçap < RI ve önde)
    im = N(nt, "ShaderNodeMath", operation="LESS_THAN"); im.inputs[1].default_value = RI * 1.02; L(r.outputs["Value"], im.inputs[0])
    imf = N(nt, "ShaderNodeMath", operation="MULTIPLY"); L(im.outputs[0], imf.inputs[0]); L(front.outputs[0], imf.inputs[1])
    iris_col = N(nt, "ShaderNodeMix", data_type="RGBA", blend_type="MULTIPLY"); I(iris_col, "Factor").default_value = 1.0
    L(ramp_r.outputs["Color"], I(iris_col, "A")); L(ramp_f.outputs["Color"], I(iris_col, "B"))
    fin = N(nt, "ShaderNodeMix", data_type="RGBA"); L(imf.outputs[0], I(fin, "Factor")); L(O(scl, "Result"), I(fin, "A")); L(O(iris_col, "Result"), I(fin, "B"))
    L(O(fin, "Result"), bs.inputs["Base Color"])
    # iris lif kabartması
    bump = N(nt, "ShaderNodeBump"); bump.inputs["Strength"].default_value = 0.35; bump.inputs["Distance"].default_value = 0.0001
    bm_ = N(nt, "ShaderNodeMath", operation="MULTIPLY"); L(nz.outputs["Fac"], bm_.inputs[0]); L(imf.outputs[0], bm_.inputs[1])
    L(bm_.outputs[0], bump.inputs["Height"]); L(bump.outputs["Normal"], bs.inputs["Normal"])
    L(bs.outputs[0], out.inputs[0])
    return m


def cornea_material():
    m = bpy.data.materials.new("Kornea"); nt = m.node_tree
    b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (1, 1, 1, 1); b.inputs["Roughness"].default_value = 0.0
    b.inputs["Transmission Weight"].default_value = 1.0; b.inputs["IOR"].default_value = 1.376
    return m


mat_e, mat_c = eye_material(), cornea_material()
for s in "LR":
    c = old.get(s) or Vector((0.0297 if s == "L" else -0.0297, -0.1328, 1.7334))
    # göz küresi: UV küre, ön kutupta iris düzlemi hafif içbükey
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=96, v_segments=64, radius=R)
    for v in bm.verts:
        x, y, z = v.co; rr = math.hypot(x, y)
        if z > 0 and rr < RI:
            v.co.z = ZI - 0.00025 * (1 - (rr / RI) ** 2)     # 0,25 mm içbükey iris
    me = bpy.data.meshes.new("Goz_" + s); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    o = bpy.data.objects.new("Goz_" + s, me); bpy.context.scene.collection.objects.link(o)
    o.location = c; o.rotation_euler = (math.radians(90), 0, 0); me.materials.append(mat_e)
    # kornea: RC yarıçaplı kürenin ön kapağı, sklera ile RI çemberinde buluşur (biraz içeri taşar)
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=96, v_segments=64, radius=RC)
    bmesh.ops.translate(bm, verts=bm.verts, vec=(0, 0, ZC0))
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < ZI - 0.0006], context="VERTS")
    me2 = bpy.data.meshes.new("Kornea_" + s); bm.to_mesh(me2); bm.free()
    for p in me2.polygons: p.use_smooth = True
    o2 = bpy.data.objects.new("Kornea_" + s, me2); bpy.context.scene.collection.objects.link(o2)
    o2.location = c; o2.rotation_euler = (math.radians(90), 0, 0); me2.materials.append(mat_c)
    o2.visible_shadow = False
print("göz merkezleri", {k: tuple(round(x, 4) for x in v) for k, v in old.items()}, "kornea taşması mm", round((ZC0 + RC - R) * 1000, 2))
bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath)
print("KAYDEDILDI")
