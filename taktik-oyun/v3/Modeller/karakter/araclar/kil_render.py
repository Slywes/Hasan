"""Kil (clay) önizleme: OBJ'yi içe al, ön/yan/3-4/yüz yakın çekim Cycles CPU render.
blender -b -P kil_render.py -- --obj x.obj --out klasor [--samples 24] [--res 900]"""
import bpy, sys, math, argparse, os
from mathutils import Vector
a = argparse.ArgumentParser(); a.add_argument("--obj"); a.add_argument("--out"); a.add_argument("--samples", type=int, default=24); a.add_argument("--res", type=int, default=900)
a.add_argument("--blend", default=None); a.add_argument("--clay", action="store_true"); a.add_argument("--subd", type=int, default=0); a.add_argument("--views", default="on,yan,ucdort,yuz,yuz_on")
args = a.parse_args(sys.argv[sys.argv.index("--") + 1:])
os.makedirs(args.out, exist_ok=True)
if args.blend: bpy.ops.wm.open_mainfile(filepath=args.blend)
else: bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
if args.blend and args.clay:
    km = bpy.data.materials.new("Kil"); kb = next(n for n in km.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    kb.inputs["Base Color"].default_value = (0.36, 0.34, 0.32, 1); kb.inputs["Roughness"].default_value = 0.6
    for o in sc.objects:
        if o.type == "MESH" and not o.name.startswith(("Kornea", "Goz")) and not (o.data.materials and o.data.materials[0] and o.data.materials[0].name.startswith("Kil_Detay")):
            o.data.materials.clear(); o.data.materials.append(km)
            for p in o.data.polygons: p.use_smooth = True
            if args.subd: m = o.modifiers.new("SubD", "SUBSURF"); m.levels = m.render_levels = args.subd
import numpy as _np
_dg = bpy.context.evaluated_depsgraph_get(); _zs = []
for o in sc.objects:
    if o.type == "MESH":
        e = o.evaluated_get(_dg); m = e.to_mesh(); c = _np.empty(len(m.vertices) * 3); m.vertices.foreach_get("co", c); c = c.reshape(-1, 3) @ _np.array(o.matrix_world)[:3, :3].T + _np.array(o.matrix_world)[:3, 3]
        print("OLCU", o.name, "z", round(c[:, 2].min(), 3), round(c[:, 2].max(), 3), "x", round(c[:, 0].min(), 3), round(c[:, 0].max(), 3), "y", round(c[:, 1].min(), 3), round(c[:, 1].max(), 3)); e.to_mesh_clear()
if args.obj:
    bpy.ops.wm.obj_import(filepath=args.obj, forward_axis='Y', up_axis='Z')
    for o in bpy.context.selected_objects:
        o.data.shade_smooth() if hasattr(o.data, "shade_smooth") else None
        for p in o.data.polygons: p.use_smooth = True
        m = bpy.data.materials.new("Kil"); b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        b.inputs["Base Color"].default_value = (0.55, 0.52, 0.50, 1); b.inputs["Roughness"].default_value = 0.55
        o.data.materials.append(m)
sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = args.samples; sc.cycles.use_denoising = True
sc.render.resolution_x = args.res; sc.render.resolution_y = int(args.res * 1.25)
w = bpy.data.worlds.new("W"); sc.world = w
bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND"); bg.inputs[0].default_value = (0.20, 0.21, 0.23, 1); bg.inputs[1].default_value = 0.6
def light(name, loc, energy, size):
    L = bpy.data.lights.new(name, "AREA"); L.energy = energy; L.size = size
    o = bpy.data.objects.new(name, L); sc.collection.objects.link(o); o.location = loc
    o.rotation_euler = (Vector((0, 0, 1.2)) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
import os as _os
if _os.environ.get("ISIK") == "portre":       # Rembrandt: ana ışık 45° yan + 40° yukarı, zayıf dolgu, arkadan kenar
    _hz = float(_os.environ.get("BAS_Z", "1.70"))
    def light2(name, loc, energy, size):
        L = bpy.data.lights.new(name, "AREA"); L.energy = energy; L.size = size
        o = bpy.data.objects.new(name, L); sc.collection.objects.link(o); o.location = loc
        o.rotation_euler = (Vector((0, -0.05, _hz)) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    light2("Ana", (-0.9, -0.9, _hz + 0.9), 85, 0.5); light2("Dolgu", (1.2, -1.0, _hz), 12, 1.5); light2("Kenar", (0.7, 0.9, _hz + 0.5), 80, 0.4)
    bg.inputs[1].default_value = 0.15
else:
  light("Ana", (-2.0, -3.0, 3.0), 500, 2.0);   light("Dolgu", (3.0, -2.0, 1.5), 120, 3.0); light("Arka", (0.5, 3.0, 2.8), 400, 1.5)
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); sc.collection.objects.link(cam); sc.camera = cam
def shot(name, az, el, target, dist, lens):
    cam.data.lens = lens
    t = Vector(target); azr = math.radians(az); elr = math.radians(el)
    cam.location = t + Vector((math.sin(azr) * math.cos(elr), -math.cos(azr) * math.cos(elr), math.sin(elr))) * dist
    cam.rotation_euler = (t - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(args.out, name + ".png"); bpy.ops.render.render(write_still=True)
V = {"on": (0, 2, (0, 0, 0.93), 4.6, 50), "yan": (90, 2, (0, 0, 0.93), 4.6, 50), "ucdort": (35, 8, (0, 0, 0.93), 4.6, 50),
     "yuz": (30, 3, (0, -0.02, 1.70), 1.0, 85), "yuz_on": (0, 0, (0, -0.02, 1.70), 1.0, 85), "yuz_yan": (90, 0, (0, -0.02, 1.70), 1.0, 85), "yakin": (28, 4, (0, -0.03, 1.70), 0.55, 85), "yakin_on": (0, 2, (0, -0.03, 1.70), 0.55, 85), "goz": (22, 3, (0.03, -0.125, 1.731), 0.17, 85), "agiz": (28, 4, (0.0, -0.14, 1.662), 0.20, 85), "burun": (40, 2, (0.005, -0.15, 1.69), 0.20, 85), "kulak": (95, 2, (0.075, 0.02, 1.72), 0.22, 85), "tepe": (20, 35, (0.0, -0.02, 1.80), 0.35, 85)}
import os as _o
HZ = float(_o.environ.get("BAS_Z", "1.70"))
for k in args.views.split(","):
    az, el, tg, d, ln = V[k]
    if k.startswith("yuz"): tg = (tg[0], tg[1], HZ)
    shot(k, az, el, tg, d, ln)
print("TAMAM")
