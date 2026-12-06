# Kadro denetimi: bir karakterin kafa/omuz bölgesini 4 açıdan (ön, 3/4, yan, arka) render eder → <cikti>_<aci>.png
# blender -b --factory-startup -P denetim.py -- <karakter.blend> <cikti_onek> [ornek=32]
import bpy, math, sys
from mathutils import Vector
A = sys.argv[sys.argv.index("--") + 1:]; YOL, OUT = A[0], A[1]; ORNEK = int(A[2]) if len(A) > 2 else 32
bpy.ops.wm.open_mainfile(filepath=YOL); sc = bpy.context.scene
for o in list(sc.objects):
    if o.type in ("CAMERA", "LIGHT"): bpy.data.objects.remove(o)
dg = bpy.context.evaluated_depsgraph_get(); pts = []
for o in sc.objects:
    if o.type == "MESH" and not o.hide_render:
        e = o.evaluated_get(dg); me = e.to_mesh(); pts += [o.matrix_world @ me.vertices[j].co for j in range(0, len(me.vertices), 9)]; e.to_mesh_clear()
zmax = max(p.z for p in pts); ust = [p for p in pts if p.z > zmax - 0.3]
mer = Vector((sum(p.x for p in ust) / len(ust), sum(p.y for p in ust) / len(ust), zmax - 0.2))
w = bpy.data.worlds.new("D"); sc.world = w; w.node_tree.nodes["Background"].inputs[0].default_value = (0.35, 0.36, 0.38, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.6
def alan(ad, konum, guc):
    l = bpy.data.lights.new(ad, "AREA"); l.energy = guc; l.size = 1.2; o = bpy.data.objects.new(ad, l); sc.collection.objects.link(o)
    o.location = konum; o.rotation_euler = (mer - Vector(konum)).to_track_quat("-Z", "Y").to_euler()
alan("A", mer + Vector((-1.2, -1.4, 0.8)), 70); alan("B", mer + Vector((1.4, 1.2, 0.6)), 40)
cd = bpy.data.cameras.new("K"); cd.lens = 70; co = bpy.data.objects.new("K", cd); sc.collection.objects.link(co); sc.camera = co
sc.render.engine = "CYCLES"; sc.cycles.samples = ORNEK; sc.cycles.use_denoising = True; sc.cycles.device = "CPU"
sc.render.resolution_x = 440; sc.render.resolution_y = 520; sc.view_settings.view_transform = "AgX"
for ad, aci in (("on", 0), ("ceyrek", 40), ("yan", 90), ("arka", 180)):
    a = math.radians(aci); co.location = mer + Vector((math.sin(a) * 1.25, -math.cos(a) * 1.25, 0.05))
    co.rotation_euler = (mer - co.location).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = f"{OUT}_{ad}.png"; bpy.ops.render.render(write_still=True)
print("@@BITTI", OUT)
