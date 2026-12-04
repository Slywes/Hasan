# Hazır karakter modelini (glTF) sinematik portre ışığında Cycles ile render eder: yüz otomatik bulunur (en üstteki ağın tepesi).
# blender -b --factory-startup -P portre.py -- <model.gltf> <cikti.png> [ornek=128] [genislik=900] [aci=30] [yakinlik=0.62]
import bpy, math, sys, os
from mathutils import Vector
A = sys.argv[sys.argv.index("--") + 1:]
YOL, CIKTI = A[0], A[1]; ORNEK = int(A[2]) if len(A) > 2 else 128; GEN = int(A[3]) if len(A) > 3 else 900
ACI = float(A[4]) if len(A) > 4 else 30; UZ = float(A[5]) if len(A) > 5 else 0.62
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
bpy.ops.import_scene.gltf(filepath=YOL)
mesh = [o for o in sc.objects if o.type == "MESH"]
bpy.context.view_layer.update()
pts = [o.matrix_world @ Vector(c) for o in mesh for c in o.bound_box]
zmin = min(p.z for p in pts); zmax = max(p.z for p in pts); boy = zmax - zmin
derin = max(p.y for p in pts) - min(p.y for p in pts); gen_ = max(p.x for p in pts) - min(p.x for p in pts)
bust = boy / max(derin, 1e-6) < 2.2 and boy / max(gen_, 1e-6) < 2.2 and not (gen_ > boy * 0.8 and derin < boy * 0.25)   # büst/kafa: boy ≈ derinlik
if bust: s = 0.36 / boy if not (0.2 < boy < 0.6) else 1.0      # kafa/büst ~0,36 m
else: s = 1.8 / boy if boy > 2.5 or boy < 1.2 else 1.0     # ölçek düzelt (tam boy ~1,8 m)
if abs(s - 1) > 0.01:
    kok = [o for o in sc.objects if o.parent is None]
    for o in kok: o.scale = o.scale * s
    bpy.context.view_layer.update(); pts = [o.matrix_world @ Vector(c) for o in mesh for c in o.bound_box]; zmax = max(p.z for p in pts); zmin = min(p.z for p in pts)
# yüz yüksekliği: tam boy ise tepeden ~0,12 m aşağı; büst/kafa ise ortası
tam = (zmax - zmin) > 1.2 and not bust
# yüz merkezi: en üst %8'lik dilimdeki köşelerin x,y ortası
dg = bpy.context.evaluated_depsgraph_get(); ust = []
for o in mesh:
    e = o.evaluated_get(dg); me = e.to_mesh()
    for v in me.vertices:
        w = o.matrix_world @ v.co
        if w.z > zmax - (0.25 if tam else (zmax - zmin) * 0.6): ust.append(w)
    e.to_mesh_clear()
cx = sum(p.x for p in ust) / len(ust); cy = sum(p.y for p in ust) / len(ust)
ymin = min(p.y for p in ust)   # yüzün önü (−Y)
yz = zmax - 0.115 if tam else zmin + (zmax - zmin) * 0.6
yuz = Vector((cx, (ymin + cy) / 2, yz))
if os.environ.get("ARKA"):   # model +Y'ye bakıyorsa: kamerayı arkaya al (yüzü 180° döndürmek yerine sahneyi çevir)
    for o in [o for o in sc.objects if o.parent is None]: o.rotation_euler.z += math.pi
    bpy.context.view_layer.update(); yuz = Vector((-yuz.x, -yuz.y, yuz.z)); cx, cy = -cx, -cy   # dünya merkezi etrafında 180°
# cilt malzemesine SSS
for m in bpy.data.materials:
    if not m.use_nodes: continue
    n_ = m.name.lower()
    p = next((x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED"), None)
    if p and any(k in n_ for k in ("skin", "body", "head", "face", "cilt", "material")) and not any(k in n_ for k in ("hair", "eye", "lash", "brow", "cloth", "shirt", "pant", "shoe")):
        p.inputs["Subsurface Weight"].default_value = 0.18; p.inputs["Subsurface Radius"].default_value = (1.0, 0.35, 0.18); p.inputs["Subsurface Scale"].default_value = 0.006
w = bpy.data.worlds.new("D"); sc.world = w; w.node_tree.nodes["Background"].inputs[0].default_value = (0.012, 0.013, 0.016, 1)
def alan(ad, konum, hedef, guc, renk, boy_):
    l = bpy.data.lights.new(ad, "AREA"); l.energy = guc; l.color = renk; l.size = boy_; l.shape = "DISK"
    o = bpy.data.objects.new(ad, l); sc.collection.objects.link(o); o.location = konum; o.rotation_euler = (Vector(hedef) - Vector(konum)).to_track_quat("-Z", "Y").to_euler()
alan("Ana", yuz + Vector((-0.9, -0.9, 0.55)), yuz, 140, (1.0, 0.86, 0.72), 0.9)
alan("Dolgu", yuz + Vector((1.1, -1.0, 0.0)), yuz, 16, (0.75, 0.85, 1.0), 1.2)
alan("Kontur", yuz + Vector((0.7, 0.9, 0.5)), yuz, 110, (0.7, 0.82, 1.0), 0.4)
alan("Sac", yuz + Vector((-0.4, 0.7, 0.9)), yuz, 60, (1.0, 0.9, 0.8), 0.5)
bpy.ops.mesh.primitive_plane_add(size=5, location=(cx, cy + 1.3, yz - 0.4), rotation=(math.radians(90), 0, 0)); pb = bpy.context.object
pm = bpy.data.materials.new("Perde"); pm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.05, 0.055, 0.065, 1); pb.data.materials.append(pm)
cd = bpy.data.cameras.new("K"); cd.lens = 85; cd.dof.use_dof = True; cd.dof.aperture_fstop = 4.0
co = bpy.data.objects.new("K", cd); sc.collection.objects.link(co)
a = math.radians(ACI); co.location = yuz + Vector((-math.sin(a) * UZ, -math.cos(a) * UZ, 0.02))
co.rotation_euler = (yuz - co.location).to_track_quat("-Z", "Y").to_euler(); sc.camera = co; cd.dof.focus_distance = (co.location - yuz).length - 0.04
sc.render.engine = "CYCLES"; sc.cycles.samples = ORNEK; sc.cycles.use_denoising = True; sc.cycles.denoiser = "OPENIMAGEDENOISE"; sc.cycles.device = "CPU"
sc.render.resolution_x = GEN; sc.render.resolution_y = int(GEN * 1.25)
sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"; sc.render.filepath = CIKTI
print("@@YUZ", yuz, "olcek", s, "malz", [m.name for m in bpy.data.materials][:12])
bpy.ops.render.render(write_still=True); print("@@BITTI", CIKTI)
