# Göz bulma ve canlandırma (taranmış yüzler): 1) "render": kafayı önden ortografik çizer + eşleme json
# 2) MediaPipe (goz_isaret.py) iris/köşe noktalarını bulur  3) "uygula": noktaları yüzeye izdüşürür, yalnız gözde ıslak parlaklık
# blender -b --factory-startup -P goz_bul.py -- render <karakter.blend> <cikti.png>
# blender -b --factory-startup -P goz_bul.py -- uygula <karakter.blend> <isaret.json>
import bpy, sys, json, math
from mathutils import Vector
A = sys.argv[sys.argv.index("--") + 1:]; MOD, YOL, DOSYA = A[0], A[1], A[2]
bpy.ops.wm.open_mainfile(filepath=YOL); sc = bpy.context.scene
mesh = [o for o in bpy.data.objects if o.type == "MESH" and not o.hide_render]
dg = bpy.context.evaluated_depsgraph_get()
def noktalar():
    out = []
    for o in mesh:
        e = o.evaluated_get(dg); me = e.to_mesh(); out += [o.matrix_world @ me.vertices[j].co for j in range(0, len(me.vertices), 3)]; e.to_mesh_clear()
    return out
P = noktalar(); zmax = max(p.z for p in P); ust = [p for p in P if p.z > zmax - 0.16]
cx = sum(p.x for p in ust) / len(ust); ony = min(p.y for p in ust)
OLC = 0.32; MZ = zmax - 0.13                                    # kamera penceresi: 32 cm, kafa tepesinin 13 cm altı merkez
if MOD == "render":
    cd = bpy.data.cameras.new("O"); cd.type = "ORTHO"; cd.ortho_scale = OLC; co = bpy.data.objects.new("O", cd); sc.collection.objects.link(co)
    co.location = (cx, ony - 1.0, MZ); co.rotation_euler = (math.radians(90), 0, 0); sc.camera = co
    w = bpy.data.worlds.new("W"); sc.world = w; w.node_tree.nodes["Background"].inputs[0].default_value = (0.6, 0.6, 0.6, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 1.2
    l = bpy.data.lights.new("L", "AREA"); l.energy = 60; l.size = 1.0; lo = bpy.data.objects.new("L", l); sc.collection.objects.link(lo); lo.location = (cx, ony - 0.8, MZ + 0.2); lo.rotation_euler = (math.radians(75), 0, 0)
    sc.render.engine = "CYCLES"; sc.cycles.samples = 24; sc.cycles.use_denoising = True; sc.cycles.device = "CPU"
    sc.render.resolution_x = sc.render.resolution_y = 768; sc.render.filepath = DOSYA; sc.view_settings.view_transform = "Standard"
    bpy.ops.render.render(write_still=True)
    json.dump(dict(cx=cx, mz=MZ, olc=OLC, ony=ony), open(DOSYA + ".json", "w")); print("@@RENDER", DOSYA)
else:
    I = json.load(open(DOSYA))
    if not I.get("bulundu"): print("@@ATLA yüz bulunamadı"); sys.exit(0)
    def dunya(u, v):   # görüntü (0–1, sol-üst) → dünya x,z
        return I["cx"] + (u - 0.5) * I["olc"], I["mz"] + (0.5 - v) * I["olc"]
    # ön yüzeye ışın: −Y'den +Y'ye
    from mathutils.bvhtree import BVHTree
    hedefler = []
    for goz in I["gozler"]:
        x, z = dunya(*goz["iris"]); kose = [dunya(*k) for k in goz["koseler"]]; gen = abs(kose[0][0] - kose[1][0])
        en_iyi = None
        for o in mesh:
            e = o.evaluated_get(dg); inv = o.matrix_world.inverted(); bas = Vector((x, I["ony"] - 0.5, z)); yon = Vector((0, 1, 0))
            ok, loc, nor, idx = e.ray_cast(inv @ bas, (inv.to_3x3() @ yon).normalized())
            if ok:
                w = o.matrix_world @ loc
                if en_iyi is None or w.y < en_iyi[0].y: en_iyi = (w, o)
        if en_iyi: hedefler.append((en_iyi[0], float(__import__("os").environ.get("GOZ_R", 0)) or min(max(gen * 0.42, 0.0085), 0.0115), en_iyi[1]))
    print("@@GOZ", [(round(h[0].x, 3), round(h[0].y, 3), round(h[0].z, 3), round(h[1], 4), h[2].name) for h in hedefler])
    for o in {h[2] for h in hedefler}:
        me = o.data; mw = o.matrix_world
        a = me.color_attributes.get("goz") or me.color_attributes.new("goz", "FLOAT_COLOR", "POINT")
        for i, v in enumerate(me.vertices):
            wp = mw @ v.co; val = 0.0
            for (c, r, _) in hedefler:
                d = (wp - c).length; val = max(val, min(1.0, max(0.0, 1 - (d - r * 0.95) / (r * 0.35))))
            a.data[i].color = (val, val, val, 1)
        for m in me.materials:
            if not (m and m.use_nodes): continue
            p = next((x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED"), None)
            if not p: continue
            nt = m.node_tree; at = nt.nodes.new("ShaderNodeAttribute"); at.attribute_name = "goz"
            def kar(giris, deger):
                mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "FLOAT"; nt.links.new(at.outputs["Fac"], mx.inputs["Factor"])
                if p.inputs[giris].links: nt.links.new(p.inputs[giris].links[0].from_socket, mx.inputs["A"])
                else: mx.inputs["A"].default_value = p.inputs[giris].default_value
                mx.inputs["B"].default_value = deger; nt.links.new(mx.outputs["Result"], p.inputs[giris])
            kar("Roughness", 0.14); kar("Coat Weight", 0.8); kar("Specular IOR Level", 0.6); p.inputs["Coat Roughness"].default_value = 0.04
    bpy.ops.wm.save_mainfile(); print("@@KAYIT", YOL)
