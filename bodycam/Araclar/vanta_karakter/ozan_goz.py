# Ozan modelinde göz küreleri yanlış konumlu göz kemiklerine bağlı (diz hizasında kalıyor).
# Göz yuvaları ön çizimdeki iris noktalarından (goz_bul render + goz_isaret) bulunur; göz kemikleri pozda oraya taşınır ve kalıcı yapılır.
# blender -b --factory-startup -P ozan_goz.py -- <ozan.blend> <ozan.png.json>
import bpy, sys, json
from mathutils import Vector, Matrix
A = sys.argv[sys.argv.index("--") + 1:]; YOL, JS = A
bpy.ops.wm.open_mainfile(filepath=YOL); I = json.load(open(JS))
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
dg = bpy.context.evaluated_depsgraph_get()
def dunya(u, v): return I["cx"] + (u - 0.5) * I["olc"], I["mz"] + (0.5 - v) * I["olc"]
bas = bpy.data.objects["Object_25"]
def yuzey(x, z):
    e = bas.evaluated_get(dg); inv = bas.matrix_world.inverted()
    ok, loc, n, i = e.ray_cast(inv @ Vector((x, I["ony"] - 0.5, z)), (inv.to_3x3() @ Vector((0, 1, 0))).normalized())
    return bas.matrix_world @ loc if ok else None
hedef = {}
for g, taraf in zip(I["gozler"], ("right", "left")):   # 468 = kişinin sağ gözü (görüntüde solda)
    x, z = dunya(*g["iris"]); s = yuzey(x, z); hedef[taraf] = Vector((x, (s.y if s else I["ony"]) + 0.011, z))
print("@@HEDEF", {k: [round(c, 3) for c in v] for k, v in hedef.items()})
# göz küreleri (Object_11) ve kornealar (Object_29): deforme hali sabit ağa çevrilir, her taraf 24 mm'ye ölçeklenip yuvaya taşınır
import numpy as np
olc = {}
for n in ("Object_11", "Object_29"):
    o = bpy.data.objects[n]; e = o.evaluated_get(dg); me = bpy.data.meshes.new_from_object(e, depsgraph=dg)
    me.transform(o.matrix_world)
    gruplar = {g.index: g.name for g in o.vertex_groups}
    taraf_v = []
    for v in o.data.vertices:
        en = max(v.groups, key=lambda g: g.weight, default=None); ad = gruplar.get(en.group, "") if en else ""
        taraf_v.append("right" if "right" in ad else "left")
    co = np.array([v.co for v in me.vertices])
    for t in ("right", "left"):
        m_ = np.array([x == t for x in taraf_v])
        if n == "Object_11": olc[t] = (co[m_].mean(0), (co[m_, 0].max() - co[m_, 0].min()))
        c, gen = olc[t]; k = 0.024 / gen
        co[m_] = np.array(hedef[t]) + (co[m_] - c) * k
    for v, p in zip(me.vertices, co): v.co = p
    yeni = bpy.data.objects.new("Goz_" + n, me); bpy.context.scene.collection.objects.link(yeni)
    yeni.parent = arm; yeni.parent_type = "BONE"; yeni.parent_bone = "Character3_Head_061" if "Character3_Head_061" in arm.data.bones else next(b.name for b in arm.data.bones if "Head" in b.name)
    # kemik ebeveyni kemiğin ucuna göredir → ters matris ile dünya konumu korunur
    yeni.matrix_parent_inverse = (arm.matrix_world @ arm.pose.bones[yeni.parent_bone].matrix @ Matrix.Translation((0, arm.data.bones[yeni.parent_bone].length, 0))).inverted()
    o.hide_render = True; o.hide_viewport = True
    print("@@GOZ", n, {t: round(0.024 / olc[t][1], 2) for t in olc})
# kornea: saydam, parlak
for m in bpy.data.objects["Goz_Object_29"].data.materials:
    p = next((x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED"), None)
    if p:
        for l in list(p.inputs["Base Color"].links): m.node_tree.links.remove(l)
        p.inputs["Transmission Weight"].default_value = 1.0; p.inputs["Roughness"].default_value = 0.02; p.inputs["IOR"].default_value = 1.376; p.inputs["Alpha"].default_value = 1.0
for m in bpy.data.objects["Goz_Object_11"].data.materials:
    p = next((x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED"), None)
    if p: p.inputs["Roughness"].default_value = 0.1; p.inputs["Coat Weight"].default_value = 0.8
bpy.ops.wm.save_mainfile(); print("@@KAYIT")
