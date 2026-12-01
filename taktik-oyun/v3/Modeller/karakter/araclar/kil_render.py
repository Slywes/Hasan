"""Kil (clay) önizleme: OBJ'yi içe al, ön/yan/3-4/yüz yakın çekim Cycles CPU render.
blender -b -P kil_render.py -- --obj x.obj --out klasor [--samples 24] [--res 900]"""
import bpy, sys, math, argparse, os
from mathutils import Vector
a = argparse.ArgumentParser(); a.add_argument("--obj"); a.add_argument("--out"); a.add_argument("--samples", type=int, default=24); a.add_argument("--res", type=int, default=900)
a.add_argument("--blend", default=None)
args = a.parse_args(sys.argv[sys.argv.index("--") + 1:])
os.makedirs(args.out, exist_ok=True)
if args.blend: bpy.ops.wm.open_mainfile(filepath=args.blend)
else: bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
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
light("Ana", (-2.0, -3.0, 3.0), 900, 2.0); light("Dolgu", (3.0, -2.0, 1.5), 250, 3.0); light("Arka", (0.5, 3.0, 2.8), 600, 1.5)
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); sc.collection.objects.link(cam); sc.camera = cam
def shot(name, az, el, target, dist, lens):
    cam.data.lens = lens
    t = Vector(target); azr = math.radians(az); elr = math.radians(el)
    cam.location = t + Vector((math.sin(azr) * math.cos(elr), -math.cos(azr) * math.cos(elr), math.sin(elr))) * dist
    cam.rotation_euler = (t - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(args.out, name + ".png"); bpy.ops.render.render(write_still=True)
shot("on", 0, 2, (0, 0, 0.93), 6.2, 50)
shot("yan", 90, 2, (0, 0, 0.93), 6.2, 50)
shot("ucdort", 35, 8, (0, 0, 0.93), 6.2, 50)
shot("yuz", 25, 3, (0, -0.02, 1.70), 1.1, 85)
shot("yuz_on", 0, 0, (0, -0.02, 1.70), 1.1, 85)
print("TAMAM")
