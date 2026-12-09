# Deniz "Dusty" Aksoy — taban: "Joe | Realistic Human 3D Model" (Arjun P Krishna, CC-BY-4.0).
# portre.py içinden exec edilir (DUZEN=…): ten → zeytin/esmer, göz → kahverengi, saç koyu, birkaç günlük sakal (gölge + gerçek tel), sol kaşta yara izi.
import bpy, random, numpy as np
from mathutils import Vector
from mathutils.kdtree import KDTree
random.seed(34); np.random.seed(34)
O = {o.name.split(".")[0]: o for o in bpy.context.scene.objects if o.type == "MESH"}
YUZ = next(o for n, o in O.items() if n.startswith("Face")); GOZ = next(o for n, o in O.items() if n.startswith("Eyes")); SAC = next(o for n, o in O.items() if n.startswith("Hair"))
gv = np.array([GOZ.matrix_world @ v.co for v in GOZ.data.vertices]); cx = gv[:, 0].mean()
gL = gv[gv[:, 0] > cx].mean(0); gR = gv[gv[:, 0] <= cx].mean(0); ez = (gL[2] + gR[2]) / 2; ey = (gL[1] + gR[1]) / 2; ex = abs(gL[0] - gR[0])
print("@@GOZ", gL, gR, "ex", ex)

def ara_dugum(m, giris, kur):
    """Principled'in bir girişine bağlı bağlantının arasına düğüm zinciri ekler: kur(nt, kaynak_soket) → çıkış soketi."""
    p = next(x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED"); L = m.node_tree.links
    if not p.inputs[giris].links: return
    l = p.inputs[giris].links[0]; kaynak = l.from_socket; L.remove(l); L.new(kur(m.node_tree, kaynak), p.inputs[giris])

# --- ten: zeytin, biraz daha esmer (yüz, el, kol, bacak, ayak)
def ten(nt, src):
    h = nt.nodes.new("ShaderNodeHueSaturation"); h.inputs["Hue"].default_value = 0.505; h.inputs["Saturation"].default_value = 1.12; h.inputs["Value"].default_value = 0.86
    nt.links.new(src, h.inputs["Color"])
    mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"; mx.inputs["Factor"].default_value = 1.0
    nt.links.new(h.outputs[0], mx.inputs["A"]); mx.inputs["B"].default_value = (0.95, 0.86, 0.76, 1); return mx.outputs["Result"]
for mn in ("Face", "Hand", "Torso", "Legs", "Feet"):
    if mn in bpy.data.materials: ara_dugum(bpy.data.materials[mn], "Base Color", ten)
# --- göz: kahverengi (mavi-gri iris → koyu ela); sklera doygunluksuz olduğu için etkilenmez
def goz(nt, src):
    bw = nt.nodes.new("ShaderNodeRGBToBW"); nt.links.new(src, bw.inputs[0])
    msk = nt.nodes.new("ShaderNodeMapRange"); nt.links.new(bw.outputs[0], msk.inputs[0]); msk.inputs[1].default_value = 0.42; msk.inputs[2].default_value = 0.30   # koyu → 1 (iris + bebek)
    kahve = nt.nodes.new("ShaderNodeMix"); kahve.data_type = "RGBA"; kahve.blend_type = "MULTIPLY"; kahve.inputs["Factor"].default_value = 1.0
    gri = nt.nodes.new("ShaderNodeCombineColor"); nt.links.new(bw.outputs[0], gri.inputs[0]); nt.links.new(bw.outputs[0], gri.inputs[1]); nt.links.new(bw.outputs[0], gri.inputs[2])
    nt.links.new(gri.outputs[0], kahve.inputs["A"]); kahve.inputs["B"].default_value = (0.62, 0.34, 0.15, 1)
    mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"; nt.links.new(msk.outputs[0], mx.inputs["Factor"]); nt.links.new(src, mx.inputs["A"]); nt.links.new(kahve.outputs["Result"], mx.inputs["B"])
    return mx.outputs["Result"]
ara_dugum(bpy.data.materials["Eyes"], "Base Color", goz)
# --- saç: daha koyu, hafif sıcak siyah-kahve
def sac(nt, src):
    mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"; mx.inputs["Factor"].default_value = 1.0; nt.links.new(src, mx.inputs["A"]); mx.inputs["B"].default_value = (0.38, 0.33, 0.30, 1); return mx.outputs["Result"]
ara_dugum(bpy.data.materials["Hair"], "Base Color", sac)

# --- sakal gölgesi + yara izi (yüz malzemesi, dünya konumu maskeleri)
def maske_kur(nt):
    g = nt.nodes.new("ShaderNodeNewGeometry"); sp = nt.nodes.new("ShaderNodeSeparateXYZ"); nt.links.new(g.outputs["Position"], sp.inputs[0]); return sp
def aralik(nt, deger_soket, a, b, ters=False):
    r = nt.nodes.new("ShaderNodeMapRange"); nt.links.new(deger_soket, r.inputs[0]); r.inputs[1].default_value = a; r.inputs[2].default_value = b
    if ters: r.inputs[3].default_value = 1; r.inputs[4].default_value = 0
    return r.outputs[0]
def carp(nt, a, b):
    m = nt.nodes.new("ShaderNodeMath"); m.operation = "MULTIPLY"; nt.links.new(a, m.inputs[0]); nt.links.new(b, m.inputs[1]); return m.outputs[0]
nt = bpy.data.materials["Face"].node_tree; sp = maske_kur(nt)
# dikey: burun altından (gözün ~0,045 altı) çene altına (~0,135 altı); yanak: göz hizasının 0,028 altından itibaren yanlarda
bas = carp(nt, aralik(nt, sp.outputs[2], ez - 0.056, ez - 0.042, True), aralik(nt, sp.outputs[2], ez - 0.150, ez - 0.128))
ax = nt.nodes.new("ShaderNodeMath"); ax.operation = "ABSOLUTE"; dx = nt.nodes.new("ShaderNodeMath"); dx.operation = "SUBTRACT"; nt.links.new(sp.outputs[0], dx.inputs[0]); dx.inputs[1].default_value = cx; nt.links.new(dx.outputs[0], ax.inputs[0])
yanak = carp(nt, carp(nt, aralik(nt, sp.outputs[2], ez - 0.060, ez - 0.036, True), aralik(nt, ax.outputs[0], 0.028, 0.046)), aralik(nt, sp.outputs[2], ez - 0.150, ez - 0.128))
mk = nt.nodes.new("ShaderNodeMath"); mk.operation = "MAXIMUM"; nt.links.new(bas, mk.inputs[0]); nt.links.new(yanak, mk.inputs[1])
on = aralik(nt, sp.outputs[1], ey + 0.045, ey + 0.035)   # kulak arkasına taşmasın (ön = −Y)
# dudaklar açık kalsın
dz = nt.nodes.new("ShaderNodeMath"); dz.operation = "SUBTRACT"; nt.links.new(sp.outputs[2], dz.inputs[0]); dz.inputs[1].default_value = ez - 0.0725
adz = nt.nodes.new("ShaderNodeMath"); adz.operation = "ABSOLUTE"; nt.links.new(dz.outputs[0], adz.inputs[0])
dudak = carp(nt, aralik(nt, adz.outputs[0], 0.009, 0.013), nt.nodes.new("ShaderNodeValue").outputs[0]); nt.nodes[-1].outputs[0].default_value = 1.0
dudak_x = aralik(nt, ax.outputs[0], 0.022, 0.030)
dk = nt.nodes.new("ShaderNodeMath"); dk.operation = "MAXIMUM"; nt.links.new(dudak, dk.inputs[0]); nt.links.new(dudak_x, dk.inputs[1])
sakal = carp(nt, carp(nt, mk.outputs[0], on), dk.outputs[0])
# kıl dipleri: sık koyu noktalar + genel mavimsi gölge
tc = nt.nodes.new("ShaderNodeTexCoord"); vr = nt.nodes.new("ShaderNodeTexVoronoi"); vr.inputs["Scale"].default_value = 2200; nt.links.new(tc.outputs["Object"], vr.inputs["Vector"])
nok = aralik(nt, vr.outputs["Distance"], 0.32, 0.12)
koyu = nt.nodes.new("ShaderNodeMath"); koyu.operation = "MULTIPLY_ADD"; nt.links.new(nok, koyu.inputs[0]); koyu.inputs[1].default_value = 0.35; koyu.inputs[2].default_value = 0.30
sk = carp(nt, sakal, koyu.outputs[0])
p = next(x for x in nt.nodes if x.type == "BSDF_PRINCIPLED"); l = p.inputs["Base Color"].links[0]; src = l.from_socket; nt.links.remove(l)
mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"; nt.links.new(sk, mx.inputs["Factor"]); nt.links.new(src, mx.inputs["A"]); mx.inputs["B"].default_value = (0.20, 0.19, 0.20, 1)
# yara izi: karakterin sol kaşı (+X), kaşı çapraz kesen ince çizgi; kaş kılları silinir (ten rengi), hafif pembe-soluk iz
kx, kz = gL[0] + 0.004, ez + 0.021
def dogrusal(nt, a_, b_, c_):   # a*x + b*z + c
    m1 = nt.nodes.new("ShaderNodeMath"); m1.operation = "MULTIPLY_ADD"; nt.links.new(sp.outputs[0], m1.inputs[0]); m1.inputs[1].default_value = a_; m1.inputs[2].default_value = c_
    m2 = nt.nodes.new("ShaderNodeMath"); m2.operation = "MULTIPLY_ADD"; nt.links.new(sp.outputs[2], m2.inputs[0]); m2.inputs[1].default_value = b_; nt.links.new(m1.outputs[0], m2.inputs[2]); return m2.outputs[0]
import math
a_ = math.radians(62); dik = dogrusal(nt, math.cos(a_), -math.sin(a_), -(math.cos(a_) * kx - math.sin(a_) * kz))
boy = dogrusal(nt, math.sin(a_), math.cos(a_), -(math.sin(a_) * kx + math.cos(a_) * kz))
adk = nt.nodes.new("ShaderNodeMath"); adk.operation = "ABSOLUTE"; nt.links.new(dik, adk.inputs[0]); abo = nt.nodes.new("ShaderNodeMath"); abo.operation = "ABSOLUTE"; nt.links.new(boy, abo.inputs[0])
yara = carp(nt, aralik(nt, adk.outputs[0], 0.0017, 0.0007), aralik(nt, abo.outputs[0], 0.019, 0.013))
bosluk = carp(nt, aralik(nt, adk.outputs[0], 0.0032, 0.0020), aralik(nt, abo.outputs[0], 0.013, 0.008))
ton_ = nt.nodes.new("ShaderNodeMix"); ton_.data_type = "RGBA"; nt.links.new(bosluk, ton_.inputs["Factor"]); nt.links.new(mx.outputs["Result"], ton_.inputs["A"]); ton_.inputs["B"].default_value = (0.36, 0.22, 0.15, 1)
iz = nt.nodes.new("ShaderNodeMix"); iz.data_type = "RGBA"; nt.links.new(yara, iz.inputs["Factor"]); nt.links.new(ton_.outputs["Result"], iz.inputs["A"]); iz.inputs["B"].default_value = (0.52, 0.30, 0.24, 1)
nt.links.new(iz.outputs["Result"], p.inputs["Base Color"])
if p.inputs["Normal"].links:   # iz hafif çökük
    nl = p.inputs["Normal"].links[0]; ns = nl.from_socket; nt.links.remove(nl)
    bu = nt.nodes.new("ShaderNodeBump"); bu.invert = True; bu.inputs["Strength"].default_value = 0.6; bu.inputs["Distance"].default_value = 0.0006; nt.links.new(yara, bu.inputs["Height"]); nt.links.new(ns, bu.inputs["Normal"]); nt.links.new(bu.outputs[0], p.inputs["Normal"])

# --- gerçek kısa sakal telleri (1,5–3 mm), aynı bölge
mw = YUZ.matrix_world; vs = np.array([mw @ v.co for v in YUZ.data.vertices])
def sakal_ag(p_):
    x, y, z = p_; adx = abs(x - cx)
    b = (z < ez - 0.046 - random.random() * 0.006) and (z > ez - 0.142)
    yk = (z < ez - 0.040 - random.random() * 0.02) and (adx > 0.032) and (z > ez - 0.142)
    if not (b or yk) or y > ey + 0.042: return 0.0
    if abs(z - (ez - 0.0725)) < 0.011 and adx < 0.026: return 0.0
    return 1.0
tri = [(f.index, f.area) for f in YUZ.data.polygons if sakal_ag(mw @ f.center) > 0]
idx = np.array([t[0] for t in tri]); ar = np.array([t[1] for t in tri]); ar /= ar.sum()
N = 38000; sec = np.random.choice(idx, N, p=ar); seg = 3
cd = bpy.data.hair_curves.new("Sakal"); cd.add_curves([seg] * N); pos = np.zeros((N * seg, 3), np.float32); rad = np.zeros(N * seg, np.float32)
for i, fi in enumerate(sec):
    f = YUZ.data.polygons[fi]; v = [mw @ YUZ.data.vertices[j].co for j in f.vertices]; u, w_ = random.random(), random.random()
    if u + w_ > 1: u, w_ = 1 - u, 1 - w_
    q = v[0] + (v[1] - v[0]) * u + (v[2] - v[0]) * w_; n = (mw.to_3x3() @ f.normal).normalized()
    d = (n * 0.55 + Vector((0, 0, -1)) * 0.45 + Vector((random.gauss(0, 0.2), random.gauss(0, 0.2), 0))).normalized(); L_ = 0.0014 + random.random() * 0.0016
    q = q - n * 0.0002
    for s in range(seg):
        pos[i * seg + s] = q + d * (L_ * s / (seg - 1)); rad[i * seg + s] = 0.00003 * (1 - 0.6 * s / (seg - 1))
cd.points.foreach_set("position", pos.ravel()); cd.points.foreach_set("radius", rad)
so = bpy.data.objects.new("Sakal", cd); bpy.context.scene.collection.objects.link(so)
hm = bpy.data.materials.new("SakalKil"); hn = hm.node_tree.nodes
for x in list(hn):
    if x.type == "BSDF_PRINCIPLED": hn.remove(x)
hb = hn.new("ShaderNodeBsdfHairPrincipled"); hb.parametrization = "MELANIN"; hb.inputs["Melanin"].default_value = 0.97; hb.inputs["Melanin Redness"].default_value = 0.12; hb.inputs["Roughness"].default_value = 0.35; hb.inputs["Random Color"].default_value = 0.2
hm.node_tree.links.new(hb.outputs[0], hn["Material Output"].inputs["Surface"]); cd.materials.append(hm)
print("@@DUSTY sakal", N, "yara", (kx, kz))
