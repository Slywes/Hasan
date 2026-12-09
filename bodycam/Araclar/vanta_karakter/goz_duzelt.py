# VANTA kadrosu: gözlere canlılık. Yüze (şekle/dokuya) dokunulmaz; yalnız göz bölgesinin malzeme tepkisi değişir.
#  · ayrı göz parçası olanlar (Joe/Dusty, Marcus): ıslak kornea (düşük pürüz + kaplama), sklera parlaklığı biraz kısılır
#  · taranmış tek parça modeller: göz bebekleri yüz dokusundaki en koyu iki kümeden bulunur → "goz" köşe maskesi →
#    yalnız orada pürüz 0,04 + kaplama 1 (ıslak göz yansıması), sklerada hafif gölge (gerçek gözde üst kapak gölgesi)
# blender -b --factory-startup -P goz_duzelt.py -- <karakter.blend>   (dosyanın üstüne kaydeder)
import bpy, sys, numpy as np
from mathutils import Vector
YOL = sys.argv[sys.argv.index("--") + 1:][0]
bpy.ops.wm.open_mainfile(filepath=YOL)
mesh = [o for o in bpy.data.objects if o.type == "MESH" and not o.hide_render]

def principled(m): return next((x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED"), None) if m and m.use_nodes else None
ayri = [o for o in mesh if not any(sl.material and sl.material.name.startswith("VANTA") for sl in o.material_slots) and any(k in (o.name + " ".join(m.name for m in o.data.materials if m)).lower() for k in ("eye", "cornea"))]
if ayri:
    for o in ayri:
        for m in o.data.materials:
            p = principled(m)
            if not p: continue
            p.inputs["Roughness"].default_value = 0.08; p.inputs["Coat Weight"].default_value = 0.8; p.inputs["Coat Roughness"].default_value = 0.03
            if "wetness" in m.name.lower():   # ıslaklık katmanı: saydam, parlak
                p.inputs["Transmission Weight"].default_value = 0.0; p.inputs["Alpha"].default_value = 0.12; p.inputs["Base Color"].default_value = (1, 1, 1, 1); m.blend_method = "BLEND" if hasattr(m, "blend_method") else None
            elif p.inputs["Base Color"].links:   # sklera aşırı beyaz → %88
                nt = m.node_tree; l = p.inputs["Base Color"].links[0]; src = l.from_socket; nt.links.remove(l)
                mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"; mx.inputs["Factor"].default_value = 1.0
                nt.links.new(src, mx.inputs["A"]); mx.inputs["B"].default_value = (0.86, 0.84, 0.83, 1); nt.links.new(mx.outputs["Result"], p.inputs["Base Color"])
    print("@@GOZ ayrı parça", [o.name for o in ayri])
else:
    # yüz ağı: tepe noktası en yüksek olan doku bağlı ağ
    def tepe(o): return max((o.matrix_world @ v.co).z for v in o.data.vertices)
    yuz = max([o for o in mesh if o.data.uv_layers and o.data.materials], key=tepe)
    m = yuz.data.materials[0]; p = principled(m)
    img = next((n.image for n in m.node_tree.nodes if n.type == "TEX_IMAGE" and n.image and p.inputs["Base Color"].links and n == p.inputs["Base Color"].links[0].from_node), None) \
          or next((n.image for n in m.node_tree.nodes if n.type == "TEX_IMAGE" and n.image), None)
    W, H = img.size; px = np.empty(W * H * 4, np.float32); img.pixels.foreach_get(px); px = px.reshape(H, W, 4)
    me = yuz.data; mw = yuz.matrix_world
    co = np.array([mw @ v.co for v in me.vertices]); zmax = co[:, 2].max()
    # köşe → UV (ilk döngü)
    uv = np.zeros((len(me.vertices), 2)); uvl = me.uv_layers.active.data
    for lp in me.loops: uv[lp.vertex_index] = uvl[lp.index].uv
    ix = np.clip((uv[:, 0] % 1) * (W - 1), 0, W - 1).astype(int); iy = np.clip((uv[:, 1] % 1) * (H - 1), 0, H - 1).astype(int)
    lum = (px[iy, ix, :3] * [0.2126, 0.7152, 0.0722]).sum(1)
    ust = co[:, 2] > zmax - 0.16; cx = co[ust, 0].mean(); cy = co[ust, 1].mean(); on_y = co[ust, 1].min()
    # göz bandı: tepeden 7–18 cm aşağı, merkezden 1,8–5 cm yanda, yüzün ön 3,5 cm'si
    band = (co[:, 2] < zmax - 0.07) & (co[:, 2] > zmax - 0.18) & (co[:, 1] < on_y + 0.035)
    merkezler = []
    for yon in (1, -1):
        sec = band & (yon * (co[:, 0] - cx) > 0.018) & (yon * (co[:, 0] - cx) < 0.05)
        idx = np.where(sec)[0]
        if len(idx) < 10: continue
        koyu = idx[np.argsort(lum[idx])[:max(6, len(idx) // 40)]]          # en koyu %2,5 (göz bebeği/iris)
        merkezler.append(co[koyu].mean(0))
    print("@@GOZ merkezler", [np.round(c, 3).tolist() for c in merkezler], "doku", img.name, W, H)
    maske = np.zeros(len(co))
    for c in merkezler:
        d = np.linalg.norm(co - c, axis=1); maske = np.maximum(maske, np.clip(1 - (d - 0.009) / 0.004, 0, 1))
    a = me.color_attributes.get("goz") or me.color_attributes.new("goz", "FLOAT_COLOR", "POINT")
    for i, v in enumerate(maske): a.data[i].color = (v, v, v, 1)
    nt = m.node_tree; at = nt.nodes.new("ShaderNodeAttribute"); at.attribute_name = "goz"
    def karistir(giris, deger):
        mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "FLOAT"; nt.links.new(at.outputs["Fac"], mx.inputs["Factor"])
        if p.inputs[giris].links: nt.links.new(p.inputs[giris].links[0].from_socket, mx.inputs["A"])
        else: mx.inputs["A"].default_value = p.inputs[giris].default_value
        mx.inputs["B"].default_value = deger; nt.links.new(mx.outputs["Result"], p.inputs[giris])
    karistir("Roughness", 0.04); karistir("Coat Weight", 1.0); p.inputs["Coat Roughness"].default_value = 0.02
    karistir("Specular IOR Level", 0.75)
bpy.ops.wm.save_mainfile(); print("@@KAYIT", YOL)
