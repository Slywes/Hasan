# Kafa nakli 1. adım: kafa modelini ya da hedef gövdeyi (orijinal kafasıyla) ölçeklenmiş halde .blend'e kaydeder
# ve yüzü önden ortografik çizer (MediaPipe yüz noktaları için, yuz_isaret.py).
# blender -b --factory-startup -P hazirla.py -- kafa <model.gltf> <boy> <cikti.blend>
# blender -b --factory-startup -P hazirla.py -- govde <swat|rb:Avatar|govde.gltf> <boy> <cikti.blend>
import bpy, os, sys, json, math
from mathutils import Vector
A = sys.argv[sys.argv.index("--") + 1:]; TUR, KAYNAK, BOY, CIKTI = A[0], A[1], float(A[2]), A[3]
KOK = "/home/user/Hasan/bodycam/"; SW = KOK + "Assets/Fab/SWATOperator/Karakter/"
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene

def ice_al(yol):
    once = set(sc.objects)
    if yol.lower().endswith(".fbx"): bpy.ops.import_scene.fbx(filepath=yol, use_anim=False)
    else: bpy.ops.import_scene.gltf(filepath=yol)
    bpy.context.view_layer.update(); return [o for o in sc.objects if o not in once]
def koseler(objs, adim=1):
    dg = bpy.context.evaluated_depsgraph_get(); out = []
    for o in objs:
        if o.type != "MESH" or o.hide_render: continue
        e = o.evaluated_get(dg); me = e.to_mesh(); out += [o.matrix_world @ me.vertices[j].co for j in range(0, len(me.vertices), adim)]; e.to_mesh_clear()
    return out
def kok_olcek(objs, s):
    for o in [o for o in objs if o.parent is None]: o.scale = o.scale * s; o.location = o.location * s
    bpy.context.view_layer.update()
def kok_tasi(objs, d):
    for o in [o for o in objs if o.parent is None]: o.location = o.location + d
    bpy.context.view_layer.update()

bilgi = {"tur": TUR, "kaynak": KAYNAK}
if TUR == "kafa":
    G = ice_al(KAYNAK); kv = koseler(G, 3); zmin = min(p.z for p in kv); zmax = max(p.z for p in kv); boy = zmax - zmin
    derin = max(p.y for p in kv) - min(p.y for p in kv); bust = boy / max(derin, 1e-6) < 2.2
    bilgi["bust"] = bust
    if not bust: kok_olcek(G, BOY / boy)
    elif not (0.2 < boy < 0.7): kok_olcek(G, 0.36 / boy)        # büst/kafa ~36 cm (son ölçek göz arası mesafeden gelir)
    kv = koseler(G, 3); kok_tasi(G, Vector((0, 0, -min(p.z for p in kv))))
elif KAYNAK == "swat":
    G = ice_al(SW + "SWAT_Operator.fbx"); arm = next(o for o in G if o.type == "ARMATURE"); gov = next(o for o in G if o.type == "MESH")
    import bmesh   # kask/göz bandı/kirpik birleştirmede zaten silinir; yüz görünsün diye burada silinir
    sil_mat = {i for i, sl in enumerate(gov.material_slots) if sl.material and sl.material.name in ("HeadGear",)}
    bm = bmesh.new(); bm.from_mesh(gov.data); bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index in sil_mat], context="FACES"); bm.to_mesh(gov.data); bm.free()
    ust = (arm.matrix_world @ arm.data.bones["mixamorig:HeadTop_End"].head_local).z
    kok_olcek(G, (BOY - 0.01) / ust)
    # VANTA kumaşı (çizim içinde değil, ama birleştirmede aynı kalsın diye burada)
    d = SW + "Dokular/VANTA_gece/Body_"
    for sl in gov.material_slots:
        if sl.material and sl.material.name in ("HeadGear",): continue
        m = bpy.data.materials.new("VANTA_Govde_" + (sl.material.name if sl.material else "x")); eski = sl.material; sl.material = m; nt = m.node_tree; p = nt.nodes["Principled BSDF"]; L = nt.links
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(d + "BaseColor.png", check_existing=True); L.new(t.outputs[0], p.inputs["Base Color"])
        t2 = nt.nodes.new("ShaderNodeTexImage"); t2.image = bpy.data.images.load(d + "Normal.png", check_existing=True); t2.image.colorspace_settings.name = "Non-Color"
        nm = nt.nodes.new("ShaderNodeNormalMap"); L.new(t2.outputs[0], nm.inputs["Color"]); L.new(nm.outputs[0], p.inputs["Normal"])
        p.inputs["Metallic"].default_value = 0.0; p.inputs["Roughness"].default_value = 0.82
        m["eski_ad"] = eski.name if eski else ""
elif KAYNAK.lower().endswith((".gltf", ".glb")):   # iskeletli glTF gövde (kendi kafasıyla; birleştirmede kafa nesneleri silinir)
    G = ice_al(KAYNAK)
    for o in [o for o in G if o.type == "MESH" and o.name.lower().startswith("icosphere")]: bpy.data.objects.remove(o); G.remove(o)
    gv = koseler(G, 5); kok_olcek(G, BOY / (max(p.z for p in gv) - min(p.z for p in gv)))
    gv = koseler(G, 5); kok_tasi(G, Vector((0, 0, -min(p.z for p in gv))))
else:   # rb:Avatar
    AV = KAYNAK[3:]; RB = KOK + f"Assets/Fab/Rocketbox/{AV}/"; tx = RB + "Textures/"
    G = ice_al(RB + f"{AV}_facial.fbx"); arm = next(o for o in G if o.type == "ARMATURE")
    for o in [o for o in G if o.type == "MESH"]:
        for sl in o.material_slots:
            m = sl.material
            if not m: continue
            n_ = m.name.lower(); an = "head" if "head" in n_ else ("opacity" if ("opac" in n_ or "lash" in n_) else "body")
            dos = [f for f in os.listdir(tx) if f.lower().endswith(f"{an}_color.png")]
            p = next((x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED"), None)
            if p and dos:
                for l in list(p.inputs["Base Color"].links): m.node_tree.links.remove(l)
                t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(tx + dos[0], check_existing=True); m.node_tree.links.new(t.outputs[0], p.inputs["Base Color"])
                if an == "opacity": m.node_tree.links.new(t.outputs[1], p.inputs["Alpha"])
            if p: p.inputs["Roughness"].default_value = 0.7
    gv = koseler(G, 5); kok_olcek(G, BOY / (max(p.z for p in gv) - min(p.z for p in gv)))
    gv = koseler(G, 5); kok_tasi(G, Vector((0, 0, -min(p.z for p in gv))))

# --- ön ortografik yüz çizimi
mesh = [o for o in sc.objects if o.type == "MESH" and not o.hide_render]
gizli = []
if TUR == "govde" and KAYNAK == "swat":   # kask/maske gizlenir ki yüz görünsün
    pass
P = koseler(mesh, 3); zmax = max(p.z for p in P); ust = [p for p in P if p.z > zmax - 0.16]
cx = sum(p.x for p in ust) / len(ust); ony = min(p.y for p in ust)
OLC = 0.30; MZ = zmax - 0.13
cd = bpy.data.cameras.new("O"); cd.type = "ORTHO"; cd.ortho_scale = OLC; co = bpy.data.objects.new("O", cd); sc.collection.objects.link(co)
co.location = (cx, ony - 1.0, MZ); co.rotation_euler = (math.radians(90), 0, 0); sc.camera = co
w = bpy.data.worlds.new("W"); sc.world = w; w.node_tree.nodes["Background"].inputs[0].default_value = (0.6, 0.6, 0.6, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 1.0
l = bpy.data.lights.new("L", "AREA"); l.energy = 14; l.size = 1.0; lo = bpy.data.objects.new("L", l); sc.collection.objects.link(lo); lo.location = (cx, ony - 0.8, MZ + 0.2); lo.rotation_euler = (math.radians(75), 0, 0)
sc.render.engine = "CYCLES"; sc.cycles.samples = 24; sc.cycles.use_denoising = True; sc.cycles.device = "CPU"
sc.render.resolution_x = sc.render.resolution_y = 768; sc.view_settings.view_transform = "Standard"
sc.render.filepath = CIKTI[:-6] + "_yuz.png"; bpy.ops.render.render(write_still=True)
bilgi.update(cx=cx, mz=MZ, olc=OLC, ony=ony)
json.dump(bilgi, open(CIKTI[:-6] + "_yuz.png.json", "w"))
bpy.data.objects.remove(co); bpy.data.objects.remove(lo)
bpy.ops.wm.save_as_mainfile(filepath=CIKTI); print("@@HAZIR", CIKTI, bilgi)
