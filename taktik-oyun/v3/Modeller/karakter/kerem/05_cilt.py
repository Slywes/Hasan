"""Aşama 5 · Cilt rengi ve shader (videodaki 4:30–5:25: bölgesel renk tabanı, oyuk koyuluğu, SSS, pürüzlülük).
Bölge maskeleri köşe niteliği olarak (numpy): kizil (yanak, burun, kulak), sari (alın), mavi (sakal gölgesi), morkahve (göz çukuru).
Shader: taban ten × bölge tonları × düşük frekanslı lekelenme × oyuk AO (0,2) → Principled (Random Walk SSS, yağlı/mat pürüzlülük, hafif coat).
Ten: Akdeniz / Anadolu, açık buğday. Değerler doğrusal renk uzayında.
blender -b kerem.blend -P 05_cilt.py"""
import bpy, sys, os
import numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "araclar"))
import importlib, cilt
importlib.reload(cilt)

head = bpy.data.objects["Kerem_Bas"]; body = bpy.data.objects["Kerem_Yuksek"]
me = head.data; n = len(me.vertices)
co = np.empty(n * 3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
nor = np.empty(n * 3); me.vertex_normals.foreach_get("vector", nor); nor = nor.reshape(-1, 3)
ax = np.abs(co[:, 0]); z = co[:, 2]; y = co[:, 1]
def g(cx, cz, sx, sz): return np.exp(-0.5 * (((ax - cx) / sx) ** 2 + ((z - cz) / sz) ** 2))
def smooth(e0, e1, v): t = np.clip((v - e0) / (e1 - e0), 0, 1); return t * t * (3 - 2 * t)
front = np.clip(-nor[:, 1], 0, 1)
lip = np.zeros(n); a = me.attributes.get("dudak")
if a: a.data.foreach_get("value", lip)

kizil = np.clip(0.75 * g(0.036, 1.695, 0.016, 0.016) + 0.85 * g(0.0, 1.692, 0.011, 0.012) + 0.9 * g(0.070, 1.715, 0.012, 0.030) * (1 - front) + 0.35 * g(0.0, 1.745, 0.008, 0.008), 0, 1)
sari = np.clip(0.8 * g(0.0, 1.790, 0.040, 0.025) * front, 0, 1)
# sakal bölgesi: kulak memesinden elmacık altına, burun-dudak kıvrımına inen hattın altı; üst dudak, çene, boyun üstü
line = 1.700 - 0.020 * smooth(0.065, 0.030, ax) - 0.012 * smooth(0.030, 0.020, ax)
mavi = smooth(0.003, -0.006, z - line) * smooth(1.575, 1.600, z) * (1 - lip)
mavi = np.maximum(mavi, 0.9 * g(0.0, 1.6735, 0.016, 0.0055) * (1 - lip) * front)                   # üst dudak (bıyık yeri), yumuşak geçiş
mavi *= np.clip(1.6 - 1.6 * smooth(0.075, 0.085, ax) * (y > -0.03), 0, 1)
morkahve = np.clip(g(0.030, 1.727, 0.016, 0.010) + 0.6 * g(0.016, 1.733, 0.006, 0.008), 0, 1)
yag = np.clip(0.9 * g(0.0, 1.700, 0.010, 0.030) + 0.7 * g(0.0, 1.785, 0.035, 0.022) * front + 0.5 * g(0.0, 1.625, 0.015, 0.012), 0, 1)
kemik = np.clip(0.8 * g(0.0, 1.715, 0.006, 0.020) + 0.7 * g(0.050, 1.710, 0.012, 0.008) + 0.6 * g(0.025, 1.752, 0.020, 0.005)
                + 0.5 * g(0.0, 1.625, 0.012, 0.010) + 0.4 * g(0.0, 1.792, 0.040, 0.012) * front, 0, 1)
for name, v in (("kizil", kizil), ("sari", sari), ("mavi", mavi), ("morkahve", morkahve), ("yag", yag), ("kemik", kemik)):
    at = me.attributes.get(name) or me.attributes.new(name, "FLOAT", "POINT"); at.data.foreach_set("value", v.astype(np.float32))
    ab = body.data.attributes.get(name) or body.data.attributes.new(name, "FLOAT", "POINT")
    ab.data.foreach_set("value", np.zeros(len(body.data.vertices), np.float32))
print("bölge köşe sayıları", {k: int((v > 0.5).sum()) for k, v in (("kizil", kizil), ("sari", sari), ("mavi", mavi), ("morkahve", morkahve))})


def N(nt, t, **kw):
    x = nt.nodes.new(t)
    for k, v in kw.items():
        if k in x.inputs: x.inputs[k].default_value = v
        else: setattr(x, k, v)
    return x
def I(x, name): return next(s for s in x.inputs if s.name == name and s.enabled)
def O(x, name): return next(s for s in x.outputs if s.name == name and s.enabled)


def mixc(nt, L, a, col, fac_sock, blend="MIX", fac_scale=1.0):
    m = N(nt, "ShaderNodeMix", data_type="RGBA", blend_type=blend)
    if fac_scale != 1.0:
        s = N(nt, "ShaderNodeMath", operation="MULTIPLY"); s.inputs[1].default_value = fac_scale; L(fac_sock, s.inputs[0]); fac_sock = s.outputs[0]
    L(fac_sock, I(m, "Factor")); L(a, I(m, "A"))
    if isinstance(col, tuple): I(m, "B").default_value = col
    else: L(col, I(m, "B"))
    return O(m, "Result")


m = bpy.data.materials.get("Cilt_Kerem") or bpy.data.materials.new("Cilt_Kerem")
nt = m.node_tree; nt.nodes.clear(); L = nt.links.new
out = N(nt, "ShaderNodeOutputMaterial"); bs = N(nt, "ShaderNodeBsdfPrincipled")
attr = {k: N(nt, "ShaderNodeAttribute", attribute_name=k).outputs["Fac"] for k in ("kizil", "sari", "mavi", "morkahve", "dudak", "gozenek", "yag", "kemik")}
tc = N(nt, "ShaderNodeTexCoord")
base = N(nt, "ShaderNodeRGB"); base.outputs[0].default_value = (0.27, 0.135, 0.080, 1)        # açık buğday ten (doğrusal)
# düşük frekanslı lekelenme (iki ölçek) ve çok ince kılcal damar
blot = N(nt, "ShaderNodeTexNoise"); blot.inputs["Scale"].default_value = 60.0; blot.inputs["Detail"].default_value = 4.0; L(tc.outputs["Object"], blot.inputs["Vector"])
blot2 = N(nt, "ShaderNodeTexNoise"); blot2.inputs["Scale"].default_value = 260.0; blot2.inputs["Detail"].default_value = 2.0; L(tc.outputs["Object"], blot2.inputs["Vector"])
c = base.outputs[0]
c = mixc(nt, L, c, (0.27, 0.17, 0.08, 1), attr["sari"], fac_scale=0.7)                     # alın: sarımsı
c = mixc(nt, L, c, (0.33, 0.075, 0.055, 1), attr["kizil"], fac_scale=0.75)                    # kızarıklık
c = mixc(nt, L, c, (0.105, 0.085, 0.080, 1), attr["mavi"], fac_scale=0.70)                    # sakal gölgesi (mavimsi gri)
c = mixc(nt, L, c, (0.14, 0.065, 0.060, 1), attr["morkahve"], fac_scale=0.65)                 # göz çukuru
c = mixc(nt, L, c, (0.24, 0.075, 0.060, 1), attr["dudak"], fac_scale=0.85)                    # dudak
bl = N(nt, "ShaderNodeMapRange"); bl.inputs["From Min"].default_value = 0.35; bl.inputs["From Max"].default_value = 0.7; L(blot.outputs["Fac"], bl.inputs["Value"])
c = mixc(nt, L, c, (0.40, 0.17, 0.12, 1), bl.outputs["Result"], fac_scale=0.18)             # kırmızımsı lekeler
bl2 = N(nt, "ShaderNodeMapRange"); bl2.inputs["From Min"].default_value = 0.55; bl2.inputs["From Max"].default_value = 0.8; L(blot2.outputs["Fac"], bl2.inputs["Value"])
c = mixc(nt, L, c, (0.24, 0.13, 0.08, 1), bl2.outputs["Result"], fac_scale=0.15)            # koyu benekler
# --- ince renk katmanları (videodaki el boyaması katmanlarının karşılığı) ---
def nz(scale, detail=4.0, kind=None):
    n_ = N(nt, "ShaderNodeTexNoise"); n_.inputs["Scale"].default_value = scale; n_.inputs["Detail"].default_value = detail
    if kind: n_.noise_type = kind
    L(tc.outputs["Object"], n_.inputs["Vector"]); return n_
def rng_(sock, a, b):
    r = N(nt, "ShaderNodeMapRange"); r.inputs["From Min"].default_value = a; r.inputs["From Max"].default_value = b; L(sock, r.inputs["Value"]); return r.outputs["Result"]
def mul(a, b):
    m_ = N(nt, "ShaderNodeMath", operation="MULTIPLY"); L(a, m_.inputs[0]); L(b, m_.inputs[1]); return m_.outputs[0]
c = mixc(nt, L, c, (0.20, 0.155, 0.075, 1), rng_(nz(25.0, 3).outputs["Fac"], 0.4, 0.7), fac_scale=0.25)        # zeytinimsi alt ton
c = mixc(nt, L, c, (0.34, 0.20, 0.12, 1), attr["kemik"], fac_scale=0.40)                                      # kemik çıkıntısı açık
c = mixc(nt, L, c, (0.11, 0.085, 0.10, 1), attr["morkahve"], fac_scale=0.35)                                  # göz altı mavimsi
mot = nz(120.0, 6); c = mixc(nt, L, c, (0.30, 0.12, 0.08, 1), rng_(mot.outputs["Fac"], 0.45, 0.75), fac_scale=0.22)   # orta lekelenme
cap = nz(420.0, 6, "RIDGED_MULTIFRACTAL")
c = mixc(nt, L, c, (0.30, 0.045, 0.035, 1), mul(rng_(cap.outputs["Fac"], 0.80, 0.98), attr["kizil"]), fac_scale=0.55)   # kılcal damar
fr = N(nt, "ShaderNodeTexVoronoi"); fr.inputs["Scale"].default_value = 170.0; L(tc.outputs["Object"], fr.inputs["Vector"])
frc = N(nt, "ShaderNodeSeparateColor"); L(fr.outputs["Color"], frc.inputs[0])
fsel = rng_(frc.outputs[0], 0.955, 0.965); fspot = rng_(fr.outputs["Distance"], 0.16, 0.05)
c = mixc(nt, L, c, (0.12, 0.055, 0.032, 1), mul(fsel, fspot), fac_scale=0.55)                                 # çil / benek
mo = N(nt, "ShaderNodeTexVoronoi"); mo.inputs["Scale"].default_value = 28.0; L(tc.outputs["Object"], mo.inputs["Vector"])
moc = N(nt, "ShaderNodeSeparateColor"); L(mo.outputs["Color"], moc.inputs[0])
c = mixc(nt, L, c, (0.06, 0.03, 0.02, 1), mul(rng_(moc.outputs[0], 0.992, 0.995), rng_(mo.outputs["Distance"], 0.06, 0.03)), fac_scale=0.8)   # ben
# oyuk koyuluğu: yerel AO (3 mm), videodaki gibi 0,2 etkiyle çarp
ao = N(nt, "ShaderNodeAmbientOcclusion", only_local=True, samples=8); ao.inputs["Distance"].default_value = 0.004
aom = N(nt, "ShaderNodeMix", data_type="RGBA", blend_type="MULTIPLY"); I(aom, "Factor").default_value = 0.55
L(c, I(aom, "A")); L(ao.outputs["AO"], I(aom, "B"))
# gözenek/oluk dibi hafif koyu: mikro yükseklik
h = cilt.height(nt, L)
hm = N(nt, "ShaderNodeMapRange"); hm.inputs["From Min"].default_value = -1.0; hm.inputs["From Max"].default_value = 0.0; hm.inputs["To Min"].default_value = 0.82; hm.inputs["To Max"].default_value = 1.0
L(h, hm.inputs["Value"])
cm = N(nt, "ShaderNodeMix", data_type="RGBA", blend_type="MULTIPLY"); I(cm, "Factor").default_value = 1.0
L(O(aom, "Result"), I(cm, "A")); L(hm.outputs["Result"], I(cm, "B"))
L(O(cm, "Result"), bs.inputs["Base Color"])
# pürüzlülük: taban 0,48; burun ve alın yağlı (0,34), dudak 0,38; oluklar daha pürüzlü
rough = N(nt, "ShaderNodeMath", operation="MULTIPLY_ADD"); rough.inputs[1].default_value = -0.14; rough.inputs[2].default_value = 0.50
rough.inputs[1].default_value = -0.20; rough.inputs[2].default_value = 0.55
L(attr["yag"], rough.inputs[0])
rl = N(nt, "ShaderNodeMix", data_type="FLOAT"); L(attr["dudak"], I(rl, "Factor")); L(rough.outputs[0], I(rl, "A")); I(rl, "B").default_value = 0.50
rg = N(nt, "ShaderNodeMath", operation="MULTIPLY_ADD"); rg.inputs[1].default_value = -0.12   # oluk dibi (h<0) → daha pürüzlü
L(h, rg.inputs[0]); L(O(rl, "Result"), rg.inputs[2])
rb = nz(600.0, 3); rbm = N(nt, "ShaderNodeMath", operation="MULTIPLY_ADD"); rbm.inputs[1].default_value = 0.16
rbo = N(nt, "ShaderNodeMath", operation="SUBTRACT"); rbo.inputs[1].default_value = 0.08; L(rb.outputs["Fac"], rbo.inputs[0])
L(rbo.outputs[0], rbm.inputs[0]); rbm.inputs[1].default_value = 1.0; L(rg.outputs[0], rbm.inputs[2])   # ±0,08 mikro kırılma
L(rbm.outputs[0], bs.inputs["Roughness"])
bs.inputs["Subsurface Weight"].default_value = 0.85
bs.subsurface_method = "RANDOM_WALK_SKIN" if "RANDOM_WALK_SKIN" in [e.identifier for e in bs.bl_rna.properties["subsurface_method"].enum_items] else "RANDOM_WALK"
bs.inputs["Subsurface Radius"].default_value = (1.0, 0.37, 0.19); bs.inputs["Subsurface Scale"].default_value = 0.0017
if "Subsurface Anisotropy" in bs.inputs: bs.inputs["Subsurface Anisotropy"].default_value = 0.8
bs.inputs["IOR"].default_value = 1.4
bs.inputs["Coat Weight"].default_value = 0.08; bs.inputs["Coat Roughness"].default_value = 0.35
b = cilt.bump(nt, L, 1.0, 0.00018); L(b.outputs["Normal"], bs.inputs["Normal"])
L(bs.outputs[0], out.inputs[0])
for o in (head, body):
    o.data.materials.clear(); o.data.materials.append(m)
bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath)
print("KAYDEDILDI")
